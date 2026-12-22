using UnityEngine;

namespace Prototype
{
    /// <summary>
    /// 神兽（英雄单位，策划案 §4.4）：开局现身于灵脉祭坛旁，全图可指挥移动，
    /// 未受命时在驻守点周围自动索敌近战拦截；阵亡后 30 秒在祭坛重生；
    /// 拥有手动释放的主动技能（"玄甲震渊"：范围伤害 + 减速 + 自愈）。
    /// </summary>
    public class HeroBeast : MonoBehaviour
    {
        public static HeroBeast Instance { get; private set; }

        private const float SelectRingScale = 0.9f;

        public BeastData Data { get; private set; } = BeastDatabase.Hero;
        public MeleeUnit Melee { get; private set; }

        /// <summary>技能剩余冷却（秒）</summary>
        public float SkillCooldown { get; private set; }

        /// <summary>是否阵亡待重生</summary>
        public bool IsDown => Melee != null && Melee.IsDown;

        /// <summary>当前单次攻击力 = 基准DPS×间隔（全局面板口径，神兽无战斗内等级）</summary>
        public float AttackPower => Data.baseDps * Data.interval;

        /// <summary>神兽出生/重生点（下方祭坛旁）</summary>
        public static Vector3 AltarSide => BoardManager.AltarSide;

        private SpriteRenderer body;
        private SpriteRenderer selectRing;

        /// <summary>当前驻守点</summary>
        public Vector3 Home => Melee != null ? Melee.Home : transform.position;

        /// <summary>是否处于选中态（显示脚下选中环）</summary>
        public bool IsSelected
        {
            get => selectRing != null && selectRing.enabled;
            set { if (selectRing != null) selectRing.enabled = value; }
        }

        /// <summary>生成神兽（由 GameManager 开局调用）</summary>
        public static HeroBeast Spawn()
        {
            var go = new GameObject("Hero_" + BeastDatabase.Hero.id);
            go.transform.position = AltarSide;
            var hero = go.AddComponent<HeroBeast>();
            hero.Setup();
            return hero;
        }

        /// <summary>初始化视觉与近战单元</summary>
        private void Setup()
        {
            Instance = this;
            transform.localScale = Vector3.one * Balance.HeroScale;

            // 选中环（默认隐藏）
            var ringGo = new GameObject("SelectRing");
            ringGo.transform.SetParent(transform, false);
            selectRing = ringGo.AddComponent<SpriteRenderer>();
            selectRing.sprite = PrototypeAssets.Ring;
            selectRing.color = Color.white;
            selectRing.sortingOrder = 9;
            selectRing.transform.localScale = Vector3.one * SelectRingScale;
            selectRing.enabled = false;

            // 元素光环
            var auraGo = new GameObject("Aura");
            auraGo.transform.SetParent(transform, false);
            var aura = auraGo.AddComponent<SpriteRenderer>();
            aura.sprite = PrototypeAssets.Circle;
            aura.color = ElementUtil.GetColor(Data.element) * new Color(1f, 1f, 1f, 0.35f);
            aura.sortingOrder = 10;
            aura.transform.localScale = Vector3.one * Balance.HeroAuraScale;

            // 本体（帧图首帧，缺失回退静态单图）
            var frames = PrototypeAssets.GetBeastFrames(Data.spriteKey);
            body = gameObject.AddComponent<SpriteRenderer>();
            var first = frames != null && frames.walk != null && frames.walk.Length > 0 ? frames.walk[0]
                      : frames != null && frames.idle != null && frames.idle.Length > 0 ? frames.idle[0] : null;
            body.sprite = first != null ? first : PrototypeAssets.GetBeastSprite(Data.spriteKey);
            body.sortingOrder = 14;

            // 点击命中盒
            var col = gameObject.AddComponent<BoxCollider2D>();
            col.size = new Vector2(0.9f, 0.9f);

            // 近战单元：驻守点自动索敌 2 格；阵亡传送回祭坛重生
            Melee = gameObject.AddComponent<MeleeUnit>();
            Melee.frames = frames;
            Melee.Setup(RarityUtil.GetGuardianHp(Data.rarity), AltarSide, Balance.HeroAggroRange, Balance.HeroRespawnTime);
            Melee.EngageRadius = Balance.HeroEngageRange;
            Melee.TeleportHomeOnDown = true;
            Melee.attackPower = () => AttackPower;
            Melee.element = () => Data.element;
            Melee.interval = () => Data.interval;
            Melee.onDowned = OnDowned;
            Melee.onRecovered = OnRecovered;
        }

        /// <summary>阵亡：本体隐藏，驻守点重置到祭坛（倒计时显示在底部神兽按钮）</summary>
        private void OnDowned()
        {
            Melee.Home = AltarSide;
            body.enabled = false;
            IsSelected = false;
            EffectFactory.UpgradePulse(transform.position);
            if (AudioManager.Instance != null) AudioManager.Instance.PlaySfx(SfxId.HeroDown);
        }

        /// <summary>重生：回到祭坛旁并恢复显示</summary>
        private void OnRecovered()
        {
            transform.position = AltarSide;
            body.enabled = true;
            EffectFactory.UpgradePulse(transform.position);
            if (AudioManager.Instance != null) AudioManager.Instance.PlaySfx(SfxId.HeroRespawn);
        }

        /// <summary>下达移动指令（阵亡期间不可指挥）；返回是否受理</summary>
        public bool Command(Vector3 world)
        {
            if (IsDown) return false;
            // 限制在棋盘范围内
            Vector3 p = world;
            p.x = Mathf.Clamp(p.x, -Balance.Cols * 0.5f, Balance.Cols * 0.5f);
            p.y = Mathf.Clamp(p.y, -Balance.Rows * 0.5f, Balance.Rows * 0.5f);
            p.z = 0f;
            Melee.Command(p);
            EffectFactory.MoveMarker(p);
            return true;
        }

        /// <summary>释放主动技能"玄甲震渊"；返回是否释放成功</summary>
        public bool TryCastSkill()
        {
            // 阵亡或冷却中不可释放
            if (IsDown || SkillCooldown > 0f) return false;
            SkillCooldown = Balance.HeroSkillCooldown;

            // 范围伤害 + 减速（倒序遍历，击杀会即时移出 ActiveEnemies）
            float damage = AttackPower * Balance.HeroSkillDamageMult;
            float r2 = Balance.HeroSkillRadius * Balance.HeroSkillRadius;
            Vector3 center = transform.position;
            var enemies = GameManager.Instance.ActiveEnemies;
            for (int i = enemies.Count - 1; i >= 0; i--)
            {
                Enemy e = enemies[i];
                if (e != null && (e.transform.position - center).sqrMagnitude <= r2)
                {
                    e.TakeDamage(damage, Data.element);
                    e.ApplySlow(Balance.SlowFactor, Balance.HeroSkillSlowDuration);
                }
            }
            // 自愈
            Melee.Heal(Melee.MaxHp * Balance.HeroSkillHeal);
            EffectFactory.SweepRing(center, Data.element);
            if (AudioManager.Instance != null) AudioManager.Instance.PlaySfx(SfxId.HeroSkill);
            return true;
        }

        /// <summary>技能冷却推进</summary>
        private void Update()
        {
            if (GameManager.Instance == null || GameManager.Instance.IsOver) return;
            if (SkillCooldown > 0f) SkillCooldown = Mathf.Max(0f, SkillCooldown - Time.deltaTime);
        }
    }
}
