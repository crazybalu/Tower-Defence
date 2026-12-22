using System;
using UnityEngine;

namespace Prototype
{
    /// <summary>
    /// 近战拦截单元（策划案 §4.4）：防御型灵兽与神兽英雄共用。
    /// 以驻守点 Home 为圆心、LeashRadius 为半径索敌 → 追近 → 近战攻击并拦截目标前进；
    /// 生命归零后撤回驻守点休整，休整结束满血恢复。
    /// </summary>
    public class MeleeUnit : MonoBehaviour
    {
        private enum Phase { Active, Down }

        private const float Hysteresis = 0.5f;      // 追击目标时允许超出索敌半径的距离
        private const float ArriveEpsilon = 0.05f;  // 归位判定距离

        /// <summary>当前生命值</summary>
        public float Hp { get; private set; }

        /// <summary>最大生命值</summary>
        public float MaxHp { get; private set; }

        /// <summary>是否处于休整/重生中</summary>
        public bool IsDown => phase == Phase.Down;

        /// <summary>休整剩余时间（秒）</summary>
        public float RestRemaining => phase == Phase.Down ? Mathf.Max(0f, timer) : 0f;

        /// <summary>驻守点：索敌圆心与归位点</summary>
        public Vector3 Home { get; set; }

        /// <summary>索敌半径（以 Home 为圆心）</summary>
        public float LeashRadius { get; set; }

        /// <summary>受命移动途中的遇敌交战半径（以自身为圆心，仅神兽使用）</summary>
        public float EngageRadius { get; set; }

        /// <summary>休整时间（秒）</summary>
        public float RestTime { get; set; }

        /// <summary>移速（格/秒）</summary>
        public float Speed { get; set; } = Balance.GuardianSpeed;

        /// <summary>倒下瞬间是否直接传送回驻守点（神兽阵亡回祭坛重生用）</summary>
        public bool TeleportHomeOnDown { get; set; }

        /// <summary>单击伤害取值（由持有者提供，含职业/等级/光环倍率）</summary>
        public Func<float> attackPower;

        /// <summary>攻击五行取值（由持有者提供）</summary>
        public Func<Element> element;

        /// <summary>攻击间隔取值（由持有者提供）</summary>
        public Func<float> interval;

        /// <summary>倒下回调（持有者刷新视觉）</summary>
        public Action onDowned;

        /// <summary>休整结束恢复回调</summary>
        public Action onRecovered;

        private Phase phase = Phase.Active;
        private float timer;         // 休整倒计时
        private float cooldown;     // 攻击冷却
        private Enemy target;       // 当前交战目标
        private bool commanded;     // 是否正在执行移动指令
        private Transform hpFill;   // 血条前景（缩放 X 表示血量）
        private SpriteRenderer body;  // 本体渲染器（走路朝向翻转用）
        private FrameAnimator anim;   // 帧动画播放器
        private Vector3 prevPos;      // 上一帧位置（判定是否移动）
        private Enemy pendingHit;     // 攻击出手帧待结算目标
        private Action hitCallback;   // 出手帧回调缓存（避免每次攻击分配委托）

        /// <summary>角色帧组（由持有者赋值；缺失则不播动画）</summary>
        public BeastFrames frames;

        /// <summary>是否正在与指定敌人近战交战（供妖物判定"被拦截"）</summary>
        public bool IsEngaging(Enemy enemy)
        {
            if (phase != Phase.Active || target != enemy || enemy == null) return false;
            float d = Balance.MeleeRange + 0.2f;
            return (enemy.transform.position - transform.position).sqrMagnitude <= d * d;
        }

        /// <summary>初始化生命与驻守参数并构建血条</summary>
        public void Setup(float maxHp, Vector3 home, float leashRadius, float restTime)
        {
            MaxHp = Hp = maxHp;
            Home = home;
            LeashRadius = leashRadius;
            RestTime = restTime;
            // 血条高度按世界语义换算（灵兽根=1 / 神兽根=HeroScale 共用），宽度随体型缩小
            float inv = 1f / Mathf.Max(0.01f, transform.localScale.y);
            hpFill = CreateHpBar(transform, new Vector3(0f, Balance.MeleeHpBarY * inv, 0f));
            hpFill.parent.localScale = Vector3.one * (Balance.MeleeHpBarScale * inv);

            // 帧动画：绑定本体渲染器，LateUpdate 按移动/交战状态切换走路/待机
            body = GetComponent<SpriteRenderer>();
            anim = gameObject.AddComponent<FrameAnimator>();
            if (body != null) anim.Init(body);
            hitCallback = ResolveHit;
            prevPos = transform.position;
        }

        /// <summary>
        /// 构建头顶血条（背景暗条 + 元素色前景，左对齐缩放）。
        /// 防御型/神兽常显，用于读判拦截承伤状态。
        /// </summary>
        public static Transform CreateHpBar(Transform parent, Vector3 localPos)
        {
            var barGo = new GameObject("HPBar");
            barGo.transform.SetParent(parent, false);
            barGo.transform.localPosition = localPos;

            var bg = barGo.AddComponent<SpriteRenderer>();
            bg.sprite = PrototypeAssets.Circle;
            bg.color = new Color(0.1f, 0.1f, 0.1f, 0.8f);
            bg.sortingOrder = 11;
            bg.transform.localScale = new Vector3(0.9f, 0.12f, 1f);

            var fillGo = new GameObject("Fill");
            fillGo.transform.SetParent(barGo.transform, false);
            var fill = fillGo.AddComponent<SpriteRenderer>();
            fill.sprite = PrototypeAssets.Circle;
            fill.color = new Color(0.35f, 0.95f, 0.5f);
            fill.sortingOrder = 12;
            fill.transform.localScale = new Vector3(0.88f, 0.1f, 1f);
            return fillGo.transform;
        }

        /// <summary>受击：结算五行克制 → 血条刷新 → 归零倒下</summary>
        public void TakeDamage(float rawDamage, Element from)
        {
            if (phase != Phase.Active) return;
            Hp -= rawDamage * ElementUtil.GetCounterMultiplier(from, element());
            RefreshHpBar();
            if (Hp <= 0f) GoDown();
        }

        /// <summary>治疗（不超过最大生命）</summary>
        public void Heal(float amount)
        {
            if (phase != Phase.Active) return;
            Hp = Mathf.Min(Hp + amount, MaxHp);
            RefreshHpBar();
        }

        /// <summary>提升生命上限并回满（战斗内升级用）</summary>
        public void RestoreMaxHp(float multiplier)
        {
            MaxHp *= multiplier;
            Hp = MaxHp;
            RefreshHpBar();
        }

        /// <summary>下达移动指令（仅神兽）：走到目标点并以之为新驻守点，途中遇敌交战</summary>
        public void Command(Vector3 destination)
        {
            if (phase != Phase.Active) return;
            ReleaseTarget();
            Home = destination;
            commanded = true;
        }

        /// <summary>停止当前交战并释放对目标的拦截</summary>
        public void Stop()
        {
            ReleaseTarget();
            commanded = false;
        }

        /// <summary>状态机推进：休整倒计时 / 目标校验 / 索敌 / 追击·攻击·归位</summary>
        private void Update()
        {
            if (GameManager.Instance == null || GameManager.Instance.IsOver) return;

            // 休整：倒计时结束满血恢复；神兽直接回到驻守点，防御型自行走回
            if (phase == Phase.Down)
            {
                timer -= Time.deltaTime;
                if (TeleportHomeOnDown) transform.position = Home;
                else StepToward(Home, Speed * 3f);
                if (timer <= 0f)
                {
                    Hp = MaxHp;
                    phase = Phase.Active;
                    RefreshHpBar();
                    onRecovered?.Invoke();
                }
                return;
            }

            // 受命移动时以自身为圆心小范围遇敌；平时以驻守点为圆心索敌
            bool moving = commanded;
            Vector3 center = moving ? transform.position : Home;
            float radius = moving ? EngageRadius : LeashRadius;

            // 目标已死亡或逃出索敌范围（含滞回）→ 放弃
            if (target != null && (target.Hp <= 0f
                || Vector3.Distance(target.transform.position, center) > radius + Hysteresis))
                ReleaseTarget();
            if (target == null) target = FindTarget(center, radius);

            if (target != null)
            {
                // 进入近战距离则攻击并保持拦截，否则继续追近
                float d = Vector3.Distance(target.transform.position, transform.position);
                if (d > Balance.MeleeRange) StepToward(target.transform.position, Speed);
                else Fight(target);
            }
            else if (StepToward(Home, Speed))
            {
                commanded = false; // 抵达指令目标点，恢复驻守索敌
            }
        }

        /// <summary>近战攻击：按间隔结算伤害，并每帧维持对目标的拦截</summary>
        private void Fight(Enemy enemy)
        {
            enemy.SetBlocker(this);
            cooldown -= Time.deltaTime;
            if (cooldown > 0f) return;
            cooldown = interval();
            if (AudioManager.Instance != null) AudioManager.Instance.PlaySfx(SfxId.AttackMelee);
            // 攻击动作：伤害在出手帧结算（与蛇扑动作同步）；无帧组时立即结算
            if (anim != null && frames != null && frames.attack != null && frames.attack.Length > 0)
            {
                pendingHit = enemy;
                anim.PlayOnce(frames.attack, Balance.AttackFps, frames.idle, Balance.AttackHitFrame, hitCallback);
            }
            else
            {
                enemy.TakeDamage(attackPower(), element());
            }
        }

        /// <summary>攻击出手帧回调：目标仍在交战且存活才结算伤害，否则视为挥空</summary>
        private void ResolveHit()
        {
            Enemy e = pendingHit;
            pendingHit = null;
            if (e == null || e.Hp <= 0f || !IsEngaging(e)) return;
            e.TakeDamage(attackPower(), element());
        }

        /// <summary>索敌：索敌半径内路径进度最大的敌人（走在最前面的优先）</summary>
        private Enemy FindTarget(Vector3 center, float radius)
        {
            Enemy best = null;
            float bestProgress = -1f;
            var enemies = GameManager.Instance.ActiveEnemies;
            for (int i = 0; i < enemies.Count; i++)
            {
                Enemy e = enemies[i];
                if (e == null || e.Hp <= 0f) continue;
                // 判断是否在索敌范围内且路径进度更深，是则替换当前目标
                if (Vector3.Distance(e.transform.position, center) <= radius && e.Progress > bestProgress)
                {
                    best = e;
                    bestProgress = e.Progress;
                }
            }
            return best;
        }

        /// <summary>朝目标点移动一步；返回是否已抵达</summary>
        private bool StepToward(Vector3 dest, float speed)
        {
            float dist = Vector3.Distance(transform.position, dest);
            if (dist <= ArriveEpsilon)
            {
                transform.position = dest;
                return true;
            }
            // 末段 MoveEaseOutDist 内缓停：步长随距离衰减，平滑收步（策划案 §11.2）
            float step = speed * Time.deltaTime * Mathf.Clamp01(dist / Balance.MoveEaseOutDist);
            transform.position = Vector3.MoveTowards(transform.position, dest, step);
            return false;
        }

        /// <summary>放弃当前目标并解除拦截</summary>
        private void ReleaseTarget()
        {
            if (target != null) target.ClearBlocker(this);
            target = null;
            pendingHit = null;
            cooldown = 0f;
        }

        /// <summary>倒下：解除拦截 → 进入休整计时</summary>
        private void GoDown()
        {
            ReleaseTarget();
            phase = Phase.Down;
            timer = RestTime;
            RefreshHpBar();
            onDowned?.Invoke();
        }

        /// <summary>刷新血条（休整中显示为空）</summary>
        private void RefreshHpBar()
        {
            if (hpFill == null) return;
            float r = phase == Phase.Down ? 0f : Mathf.Clamp01(Hp / MaxHp);
            hpFill.localScale = new Vector3(Mathf.Max(0.001f, 0.88f * r), 0.1f, 1f);
            hpFill.localPosition = new Vector3(-0.44f * (1f - r), 0f, 0f);
        }

        /// <summary>帧动画驱动：移动→走路循环并朝向翻转；静止/休整→待机（攻击由 Fight 单次触发）</summary>
        private void LateUpdate()
        {
            if (anim == null || frames == null) return;
            Vector3 pos = transform.position;
            Vector3 delta = pos - prevPos;
            prevPos = pos;

            // 休整中停步待机
            if (phase == Phase.Down) { anim.PlayLoop(frames.idle, Balance.WalkFps); return; }

            bool moved = delta.sqrMagnitude > 0.0001f;
            if (moved)
            {
                var walk = frames.walk != null && frames.walk.Length > 0 ? frames.walk : frames.idle;
                anim.PlayLoop(walk, Balance.WalkFps);
                if (body != null && Mathf.Abs(delta.x) > 0.001f) body.flipX = delta.x < 0f;
            }
            else
            {
                anim.PlayLoop(frames.idle, Balance.WalkFps);
                // 静止交战时面向目标，避免"背对撕咬"的观感割裂
                if (body != null && target != null)
                {
                    float dx = target.transform.position.x - pos.x;
                    if (Mathf.Abs(dx) > 0.05f) body.flipX = dx < 0f;
                }
            }
        }
    }
}
