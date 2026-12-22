using UnityEngine;

namespace Prototype
{
    /// <summary>
    /// 妖物：沿蛇形路径行进，受击结算五行克制，抵达祭坛扣除灵韵；
    /// 被防御型灵兽/神兽近战拦截时停下并反击拦截者。
    /// 灰盒视觉：单张贴图 + 元素色 tint；精英/首领用缩放与血条区分。
    /// </summary>
    public class Enemy : MonoBehaviour
    {
        /// <summary>妖物类别（决定漏怪伤害与击杀灵力）</summary>
        public enum Grade { Normal, Elite, Boss }

        public float MaxHp { get; private set; }
        public float Hp { get; private set; }
        public Element Element { get; private set; }
        public Grade grade { get; private set; }

        /// <summary>路径进度（0=入口，1=抵达祭坛），用于仇恨选择</summary>
        public float Progress { get { return waypointIndex / (float)(totalWaypoints - 1); } }

        private float speed;
        private int branch;           // 出生支路（0=左上界隙 / 1=右上界隙）
        private int waypointIndex;
        private int totalWaypoints;
        private float slowTimer;      // 减速剩余时间
        private float slowFactor = 1f;
        private float attack;         // 每次近战伤害（对被拦截方）
        private float attackTimer;    // 近战攻击间隔计时
        private MeleeUnit blocker;    // 当前拦截者（防御型灵兽/神兽）

        /// <summary>是否可被近战拦截（首领默认不可，策划案未定义）</summary>
        public bool CanBeBlocked => grade != Grade.Boss || Balance.BossCanBeBlocked;

        /// <summary>登记拦截者（不可拦截的妖物直接忽略）</summary>
        public void SetBlocker(MeleeUnit unit)
        {
            if (CanBeBlocked) blocker = unit;
        }

        /// <summary>拦截者放弃目标时解除（仅当登记的仍是该单元时）</summary>
        public void ClearBlocker(MeleeUnit unit)
        {
            if (blocker == unit) blocker = null;
        }

        /// <summary>是否正被拦截（拦截者仍在近战距离内）</summary>
        private bool IsBlocked(out MeleeUnit by)
        {
            // 拦截者失效（倒下/被拆除/转移目标）时清除引用
            if (blocker == null || !blocker.IsEngaging(this))
            {
                blocker = null;
                by = null;
                return false;
            }
            by = blocker;
            return true;
        }

        private SpriteRenderer body;
        private Transform hpBar;      // 血条前景（缩放 X 表示血量）
        private BeastFrames frames;   // 角色帧组
        private FrameAnimator anim;   // 帧动画播放器

        /// <summary>初始化妖物属性（由 WaveManager 刷怪时调用）；atk 为单次近战伤害，branch 为出生支路</summary>
        public void Init(float hp, Element element, Grade g, float atk, int branch)
        {
            this.branch = branch;
            MaxHp = Hp = hp;
            Element = element;
            grade = g;
            attack = atk;
            speed = Balance.EnemySpeed;

            // 分级体型（横屏缩小占比，策划案 §11.2）：首领 / 精英 / 普通
            float scale = g == Grade.Boss ? Balance.EnemyScaleBoss
                        : g == Grade.Elite ? Balance.EnemyScaleElite : Balance.EnemyScaleNormal;
            transform.localScale = Vector3.one * scale;

            // 帧图首帧覆盖静态贴图；元素色轻 tint 保留原画色彩
            body = GetComponent<SpriteRenderer>();
            frames = PrototypeAssets.GetBeastFrames(g == Grade.Boss ? "yaowang" : g == Grade.Elite ? "yaojing" : "yao");
            if (body != null)
            {
                var first = frames != null && frames.walk != null && frames.walk.Length > 0 ? frames.walk[0]
                          : frames != null && frames.idle != null && frames.idle.Length > 0 ? frames.idle[0] : null;
                if (first != null) body.sprite = first;
                body.color = Color.Lerp(Color.white, ElementUtil.GetColor(element), 0.15f);
            }
            anim = gameObject.AddComponent<FrameAnimator>();
            if (body != null) anim.Init(body);

            BuildHpBar(g);

            totalWaypoints = BoardManager.Instance.WaypointCount(branch);
            waypointIndex = 0;
            // 出生点：门内路点沿行进反方向退半格，从门中走出（双入口通用）
            Vector3 p0 = BoardManager.Instance.GetWaypoint(branch, 0);
            Vector3 dir = (BoardManager.Instance.GetWaypoint(branch, 1) - p0).normalized;
            transform.position = p0 - dir * 0.35f;
        }

        /// <summary>构建头顶血条（仅精英/首领显示；背景暗条 + 元素色前景）</summary>
        private void BuildHpBar(Grade g)
        {
            var barGo = new GameObject("HPBar");
            barGo.transform.SetParent(transform, false);
            barGo.transform.localPosition = new Vector3(0f, Balance.EnemyHpBarY, 0f);

            var bg = barGo.AddComponent<SpriteRenderer>();
            bg.sprite = PrototypeAssets.Circle;
            bg.color = new Color(0.1f, 0.1f, 0.1f, 0.8f);
            bg.sortingOrder = 11;
            bg.transform.localScale = new Vector3(0.9f, 0.12f, 1f);

            var fillGo = new GameObject("Fill");
            fillGo.transform.SetParent(barGo.transform, false);
            var fill = fillGo.AddComponent<SpriteRenderer>();
            fill.sprite = PrototypeAssets.Circle;
            fill.color = ElementUtil.GetColor(Element);
            fill.sortingOrder = 12;
            fill.transform.localScale = new Vector3(0.88f, 0.1f, 1f);

            hpBar = fillGo.transform;
            barGo.SetActive(g != Grade.Normal);
        }

        /// <summary>沿路径移动；被减速时按比例降速；抵达终点造成灵韵伤害</summary>
        private void Update()
        {
            if (GameManager.Instance == null || GameManager.Instance.IsOver) return;

            // 减速状态倒计时
            if (slowTimer > 0f)
            {
                slowTimer -= Time.deltaTime;
                if (slowTimer <= 0f) slowFactor = 1f;
            }

            // 被近战拦截：停下与拦截者交战，不前进（策划案 §4.4 防御型拦截）
            if (IsBlocked(out MeleeUnit interceptor))
            {
                // 朝向拦截者：保证"头朝被攻击对象"，避免背对着对手出手
                if (body != null && interceptor != null)
                {
                    float dx = interceptor.transform.position.x - transform.position.x;
                    if (Mathf.Abs(dx) > 0.01f) body.flipX = dx < 0f;
                }

                attackTimer -= Time.deltaTime;
                if (attackTimer <= 0f)
                {
                    attackTimer = Balance.EnemyAttackInterval;
                    interceptor.TakeDamage(attack, Element);
                    // 反击动作（单次播完回落待机）
                    if (anim != null && frames != null && frames.attack != null)
                        anim.PlayOnce(frames.attack, Balance.AttackFps, frames.idle);
                }
                else if (anim != null && frames != null)
                {
                    anim.PlayLoop(frames.idle, Balance.WalkFps);
                }
                return;
            }

            // 行进中播放走路循环（无走路帧则待机）
            if (anim != null && frames != null)
            {
                var walk = frames.walk != null && frames.walk.Length > 0 ? frames.walk : frames.idle;
                anim.PlayLoop(walk, Balance.WalkFps);
            }

            float step = speed * slowFactor * Time.deltaTime;
            float remaining = step;
            while (remaining > 0f && waypointIndex < totalWaypoints)
            {
                Vector3 target = BoardManager.Instance.GetWaypoint(branch, waypointIndex);
                float dist = Vector3.Distance(transform.position, target);

                // 判断是否足够走到下一个路点；不足则本帧移动部分距离
                if (dist > remaining)
                {
                    transform.position = Vector3.MoveTowards(transform.position, target, remaining);
                    remaining = 0f;
                }
                else
                {
                    transform.position = target;
                    remaining -= dist;
                    waypointIndex++;

                    // 抵达最后一个路点：漏怪，扣灵韵并销毁
                    if (waypointIndex >= totalWaypoints)
                    {
                        GameManager.Instance.EnemyLeak(this);
                        Destroy(gameObject);
                        return;
                    }
                }
            }

            // 面向行进方向（轻微翻转，增强"走向"读感）
            if (waypointIndex < totalWaypoints)
            {
                Vector3 dir = BoardManager.Instance.GetWaypoint(branch, waypointIndex) - transform.position;
                if (Mathf.Abs(dir.x) > 0.01f)
                    body.flipX = dir.x < 0f;
            }
        }

        /// <summary>受击：结算五行克制 → 飘字 → 血条刷新 → 死亡结算</summary>
        public void TakeDamage(float rawDamage, Element attackerElement)
        {
            if (Hp <= 0f) return;

            float mult = ElementUtil.GetCounterMultiplier(attackerElement, Element);
            float final = rawDamage * mult;
            Hp -= final;

            // 命中音效：五行克制用独立音色强化压制反馈（节流由 AudioManager 统一处理）
            if (AudioManager.Instance != null)
                AudioManager.Instance.PlaySfx(mult > 1f ? SfxId.Counter : SfxId.Hit);

            // 克制伤害用攻击方元素色高亮显示（策划案 §4.5 手感要求）
            Color c = mult > 1f ? ElementUtil.GetColor(attackerElement) * 1.4f : Color.white;
            FloatingText.Show(transform.position + Vector3.up * 0.5f, Mathf.RoundToInt(final).ToString(), c);

            if (hpBar != null)
                hpBar.localScale = new Vector3(Mathf.Clamp01(Hp / MaxHp), 1f, 1f);

            if (Hp <= 0f) Die();
        }

        /// <summary>死亡：灵力奖励 + 缩小消散动画</summary>
        private void Die()
        {
            float reward = grade == Grade.Boss ? Balance.KillQiBoss
                         : grade == Grade.Elite ? Balance.KillQiElite
                         : Balance.KillQiNormal;
            EconomyManager.Instance?.Add(reward);
            GameManager.Instance?.OnEnemyKilled(this);
            if (AudioManager.Instance != null)
                AudioManager.Instance.PlaySfx(SfxId.EnemyDie, grade == Grade.Boss ? 0.8f : 1f);
            Destroy(gameObject);
        }

        /// <summary>施加减速（缚灵职业技能）</summary>
        public void ApplySlow(float factor, float duration)
        {
            slowFactor = Mathf.Min(slowFactor, factor);
            slowTimer = Mathf.Max(slowTimer, duration);
        }
    }
}
