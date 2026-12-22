using UnityEngine;

namespace Prototype
{
    /// <summary>
    /// 灵兽（防御塔）：建造于固定阵眼，战斗内 1~3 级（策划案 §4.3）。
    /// 进攻型：固定阵眼远程攻击，无生命值，待机呼吸 + 开火攻击动作；
    /// 防御型：由 MeleeUnit 驱动移动拦截（走路/攻击动作），有独立生命值，败退休整。
    /// 实际属性 = 全局面板 × 1.8^(级-1)（§5.4），战斗内等级不写回全局。
    /// </summary>
    public class SpiritBeast : MonoBehaviour
    {
        public BeastData Data { get; private set; }
        public int NodeIndex { get; private set; }      // 所在阵眼索引
        public int Level { get; private set; } = 1;     // 战斗内等级
        public float Invested { get; private set; }     // 累计投入灵力（拆除返还 50%）

        /// <summary>防御型败退休整中</summary>
        public bool IsResting => Melee != null && Melee.IsDown;

        /// <summary>是否已满级（策划案 §4.3 上限 3 级）</summary>
        public bool IsMaxLevel => Level >= Balance.MaxBattleLevel;

        /// <summary>阵眼位置（防御型归位点）</summary>
        public Vector3 Home => BoardManager.Instance.GetNodePosition(NodeIndex);

        /// <summary>近战单元（仅防御型挂载）</summary>
        public MeleeUnit Melee { get; private set; }

        /// <summary>单击攻击力 = 基准DPS×间隔×升级倍率×辅灵光环（策划案 §4.5/§5.4）</summary>
        public float AttackPower => Data.baseDps * Data.interval
            * Mathf.Pow(Balance.UpgradeMultiplier, Level - 1) * AuraMult();

        /// <summary>升级费用（策划案 §4.3：升 2 级 ×1.5、升 3 级 ×2.5 建造价）</summary>
        public float UpgradeCost => Data.BuildCost * (Level == 1 ? Balance.UpgradeCostMultLv2 : Balance.UpgradeCostMultLv3);

        /// <summary>拆除返还（累计投入 50%，策划案 §4.3）</summary>
        public float Refund => Invested * Balance.DemolishRefund;

        private float cooldown;
        private SpriteRenderer body;
        private TextMesh levelText;
        private FrameAnimator anim;       // 帧动画（仅进攻型自驱；防御型由 MeleeUnit 驱动）
        private BeastFrames frames;       // 当前角色帧组

        /// <summary>创建灵兽并落位阵眼（由 BuildBar 调用）；帧图缺失回退静态单图</summary>
        public static SpiritBeast Create(BeastData data, int nodeIndex)
        {
            var go = new GameObject("Beast_" + data.id);
            var beast = go.AddComponent<SpiritBeast>();
            beast.Setup(data, nodeIndex);
            BoardManager.Instance.PlaceBeast(beast, nodeIndex);
            if (AudioManager.Instance != null) AudioManager.Instance.PlaySfx(SfxId.Build);
            return beast;
        }

        /// <summary>初始化视觉与属性；防御型挂近战拦截，进攻型挂帧动画自驱</summary>
        private void Setup(BeastData data, int nodeIndex)
        {
            Data = data;
            NodeIndex = nodeIndex;
            Level = 1;
            Invested = data.BuildCost;
            transform.position = Home;

            // 元素光环（底层）
            var auraGo = new GameObject("Aura");
            auraGo.transform.SetParent(transform, false);
            var aura = auraGo.AddComponent<SpriteRenderer>();
            aura.sprite = PrototypeAssets.Circle;
            aura.color = WithAlpha(ElementUtil.GetColor(data.element), 0.25f);
            aura.sortingOrder = 11;
            aura.transform.localScale = Vector3.one * Balance.BeastAuraScale;

            // 本体（帧图首帧，缺失回退静态单图）
            frames = PrototypeAssets.GetBeastFrames(data.spriteKey);
            body = gameObject.AddComponent<SpriteRenderer>();
            body.sprite = FirstFrame(frames) ?? PrototypeAssets.GetBeastSprite(data.spriteKey);
            body.sortingOrder = 12;
            body.transform.localScale = Vector3.one * Balance.BeastFrameScale;

            // 等级字
            var txtGo = new GameObject("Level");
            txtGo.transform.SetParent(transform, false);
            txtGo.transform.localPosition = new Vector3(0f, Balance.BeastLevelY, 0f);
            levelText = txtGo.AddComponent<TextMesh>();
            levelText.text = "Lv1";
            levelText.fontSize = 28;
            levelText.characterSize = Balance.BeastLevelCharSize;
            levelText.anchor = TextAnchor.MiddleCenter;
            levelText.alignment = TextAlignment.Center;
            levelText.color = Color.white;
            PrototypeAssets.ApplyFont(levelText);
            txtGo.GetComponent<MeshRenderer>().sortingOrder = 13;

            // 点击命中盒
            var col = gameObject.AddComponent<BoxCollider2D>();
            col.size = Vector2.one * 0.9f;

            if (data.beastType == BeastType.Defensive)
            {
                // 防御型：近战拦截组件驱动移动/攻击/休整，帧动画由其 LateUpdate 播放
                Melee = gameObject.AddComponent<MeleeUnit>();
                Melee.frames = frames;
                Melee.Setup(RarityUtil.GetGuardianHp(data.rarity), Home, Balance.GuardianMoveRadius, Balance.GuardianRestTime);
                Melee.attackPower = () => AttackPower;
                Melee.element = () => Data.element;
                Melee.interval = () => Data.interval;
                Melee.onDowned = () => body.color = Color.gray;
                Melee.onRecovered = () => body.color = Color.white;
            }
            else
            {
                // 进攻型：待机循环；开火时单次攻击动作播完回落待机
                anim = gameObject.AddComponent<FrameAnimator>();
                anim.Init(body);
                if (frames != null && frames.idle != null) anim.PlayLoop(frames.idle, Balance.WalkFps);
            }
        }

        /// <summary>取帧组首帧（优先走路帧，其次待机帧）</summary>
        private static Sprite FirstFrame(BeastFrames f)
        {
            if (f == null) return null;
            if (f.walk != null && f.walk.Length > 0) return f.walk[0];
            if (f.idle != null && f.idle.Length > 0) return f.idle[0];
            return null;
        }

        /// <summary>保留 RGB 仅改 alpha</summary>
        private static Color WithAlpha(Color c, float a) => new Color(c.r, c.g, c.b, a);

        /// <summary>进攻型索敌开火；防御型由 MeleeUnit 处理</summary>
        private void Update()
        {
            if (Data.beastType == BeastType.Defensive) return;
            if (GameManager.Instance == null || GameManager.Instance.IsOver) return;

            cooldown -= Time.deltaTime;
            if (cooldown > 0f) return;

            var target = FindTarget();
            if (target == null) return;
            cooldown = Data.interval;
            Fire(target);
        }

        /// <summary>射程内取路径进度最靠前的妖物（复用 ActiveEnemies 缓存列表，无每帧分配）</summary>
        private Enemy FindTarget()
        {
            Enemy best = null;
            float bestProgress = -1f;
            float r2 = Data.range * Data.range;
            var enemies = GameManager.Instance.ActiveEnemies;
            for (int i = 0; i < enemies.Count; i++)
            {
                var e = enemies[i];
                if (e == null || e.Hp <= 0f) continue;
                if ((e.transform.position - transform.position).sqrMagnitude > r2) continue;
                if (e.Progress > bestProgress) { bestProgress = e.Progress; best = e; }
            }
            return best;
        }

        /// <summary>发射弹道并播放攻击动作（缚灵减速 / 荡魔溅射，策划案 §4.5）</summary>
        private void Fire(Enemy target)
        {
            // 朝向攻击目标：本体按目标所在水平方向翻转，保证"头朝被打对象"（策划案 §11.2 表现）
            if (body != null && target != null)
            {
                float dx = target.transform.position.x - transform.position.x;
                if (Mathf.Abs(dx) > 0.01f) body.flipX = dx < 0f;
            }

            bool slow = Data.beastClass == BeastClass.Bind;
            float splash = Data.beastClass == BeastClass.Sweep ? Balance.SweepRadius : 0f;
            Projectile.Create(transform.position, target, this, slow, splash);
            if (AudioManager.Instance != null) AudioManager.Instance.PlaySfx(SfxId.AttackRanged);
            if (anim != null && frames != null && frames.attack != null)
                anim.PlayOnce(frames.attack, Balance.AttackFps, frames.idle);
        }

        /// <summary>辅灵光环倍率：半径内每只辅灵 +15%（策划案 §4.5，遍历复用列表无分配）</summary>
        private float AuraMult()
        {
            float m = 1f;
            var beasts = BoardManager.Instance.Beasts;
            float r2 = Balance.SupportAuraRadius * Balance.SupportAuraRadius;
            for (int i = 0; i < beasts.Count; i++)
            {
                var b = beasts[i];
                if (b == null || b == this || b.Data.beastClass != BeastClass.Support) continue;
                if ((b.transform.position - transform.position).sqrMagnitude <= r2)
                    m += Balance.SupportAuraBonus;
            }
            return m;
        }

        /// <summary>战斗内升级（≤3 级，攻击/生命 ×1.8，策划案 §4.3）；灵力不足返回 false</summary>
        public bool TryUpgrade()
        {
            if (IsMaxLevel) return false;
            float cost = UpgradeCost;
            if (!EconomyManager.Instance.TrySpend(cost)) return false;
            Invested += cost;
            Level++;
            // 防御型升级同步提升生命上限并回满
            if (Melee != null) Melee.RestoreMaxHp(Balance.UpgradeMultiplier);
            levelText.text = "Lv" + Level;
            EffectFactory.UpgradePulse(transform.position);
            if (AudioManager.Instance != null) AudioManager.Instance.PlaySfx(SfxId.Upgrade);
            return true;
        }

        /// <summary>拆除：返还累计投入 50%（策划案 §4.3）</summary>
        public void Demolish()
        {
            EconomyManager.Instance.Add(Refund);
            BoardManager.Instance.RemoveBeast(this);
            if (Melee != null) Melee.Stop();
            if (AudioManager.Instance != null) AudioManager.Instance.PlaySfx(SfxId.Demolish);
            Destroy(gameObject);
        }

        /// <summary>显示射程/活动范围指示环（元素色；防御型显示活动半径）</summary>
        public void ShowRange()
        {
            float r = Data.beastType == BeastType.Defensive ? Balance.GuardianMoveRadius : Data.range;
            BoardManager.Instance.ShowRange(Home, r, ElementUtil.GetColor(Data.element));
        }
    }
}
