using UnityEngine;

namespace Prototype
{
    /// <summary>五行枚举（顺序固定为相克循环：金→木→土→水→火→金）</summary>
    public enum Element { Metal, Wood, Earth, Water, Fire }

    /// <summary>灵兽职业：戍卫（防御型近战拦截）/ 御攻（单体）/ 荡魔（AOE）/ 缚灵（减速）/ 辅灵（增益）</summary>
    public enum BeastClass { Guardian, Assault, Sweep, Bind, Support }

    /// <summary>灵兽类型（策划案 §4.4）：防御型可在阵眼周围移动拦截；进攻型固定远程</summary>
    public enum BeastType { Defensive, Offensive }

    /// <summary>品阶：荒兽/灵兽/仙兽/神兽（神兽为英雄单位）</summary>
    public enum Rarity { Wild, Spirit, Immortal, Divine }

    /// <summary>战斗全局状态机</summary>
    public enum BattleState { Prepare, Spawning, WaitClear, Intermission, Victory, Defeat }

    /// <summary>灰盒数值总配置（对应策划案 §12，全部集中便于调参）</summary>
    public static class Balance
    {
        // ---- 战斗内经济（策划案 §4.3）----
        public const float StartQi = 50f;          // 初始灵力
        public const float QiRegen = 1f;            // 灵力自然回复/秒
        public const float KillQiNormal = 2f;       // 击杀普通妖获得灵力
        public const float KillQiElite = 15f;       // 击杀精英获得灵力
        public const float KillQiBoss = 50f;        // 击杀首领获得灵力
        public const float QiCap = 999f;            // 灵力数值上限
        public const float QiBarFull = 100f;        // 灵力条显示满格值（UI 反馈，策划案 §11.2）

        // ---- 棋盘（策划案 §4.1；横屏适配：8 列 × 5 行，双入口上/祭坛下）----
        public const int Cols = 8;
        public const int Rows = 5;
        public const float CellSize = 1f;
        public const int BuildSlots = 6;            // 建造栏槽位（上阵灵兽上限）

        // ---- 波次（策划案 §4.2）----
        public const int ShrineQi = 20;             // 灵脉祭坛灵韵值（本关生命）
        public const int TotalWaves = 10;
        public const float FirstPrep = 10f;          // 首波准备时间
        public const float WaveGap = 8f;             // 波间准备时间
        public const float SpawnInterval = 1.5f;    // 波内刷怪间隔；配合降速后怪间距≈0.83，避免叠影（策划案 §12.1）
        public const int EliteWave = 5;             // 精英波序号
        public const int BossWave = 10;             // 首领波序号
        public const int LeakDamageNormal = 1;      // 漏怪灵韵伤害
        public const int LeakDamageElite = 3;
        public const int LeakDamageBoss = 10;

        // ---- 建造 / 升级 / 拆除（策划案 §4.3 / §4.4）----
        public const float WildBuildCost = 10f;     // 荒兽建造消耗
        public const float SpiritBuildCost = 20f;    // 灵兽建造消耗
        public const float ImmortalBuildCost = 30f;  // 仙兽建造消耗
        public const float UpgradeMultiplier = 1.8f; // 战斗内每级攻击/生命倍率
        public const int MaxBattleLevel = 3;         // 战斗内等级上限
        public const float UpgradeCostMultLv2 = 1.5f; // 升 2 级消耗 = 建造价 ×1.5
        public const float UpgradeCostMultLv3 = 2.5f; // 升 3 级消耗 = 建造价 ×2.5
        public const float DemolishRefund = 0.5f;   // 拆除返还累计投入比例

        // ---- 防御型（戍卫）近战拦截（策划案 §4.4）----
        public const float GuardianMoveRadius = 2f;  // 阵眼周围活动半径（格）
        public const float GuardianSpeed = 1.5f;     // 近战单元移速（格/秒）
        public const float GuardianRestTime = 15f;   // 被击败后休整时间（秒）
        public const float MeleeRange = 0.45f;       // 近战攻击距离（世界单位）
        public const float GuardianBaseHpWild = 120f;      // 荒兽独立生命值（策划案 §12.1）
        public const float GuardianBaseHpSpirit = 216f;    // 灵兽
        public const float GuardianBaseHpImmortal = 384f; // 仙兽
        public const float GuardianBaseHpDivine = 672f;    // 神兽

        // ---- 神兽英雄（策划案 §4.4）----
        public const float HeroAggroRange = 2f;      // 自动索敌范围（格），以驻守点为圆心
        public const float HeroEngageRange = 1f;      // 受命移动途中遇敌交战距离（格）
        public const float HeroRespawnTime = 30f;     // 阵亡后重生时间（秒）
        public const float HeroSkillCooldown = 25f;  // 手动技能冷却（策划案 20~30 秒区间）
        public const float HeroSkillRadius = 1.5f;    // 玄武"玄甲震渊"作用半径（格）
        public const float HeroSkillDamageMult = 2f;  // 技能伤害 = 攻击 ×200%
        public const float HeroSkillHeal = 0.5f;     // 技能回复最大生命 50%
        public const float HeroSkillSlowDuration = 2f; // 技能减速持续时间（秒）

        // ---- 职业系数（策划案 §4.5）----
        public const float SlowFactor = 0.7f;         // 缚灵减速：移速 ×0.7（减速 30%）
        public const float SlowDuration = 2f;         // 减速持续时间（秒）
        public const float SupportAuraRadius = 2f;    // 辅灵光环半径（格）
        public const float SupportAuraBonus = 0.15f;  // 辅灵光环攻击加成 +15%
        public const float SweepRadius = 1.2f;       // 荡魔溅射半径（格）

        // ---- 五行克制（策划案 §4.5）----
        public const float CounterMult = 1.5f;       // 克制伤害倍率
        public const float ResistedMult = 0.75f;     // 被克伤害倍率

        // ---- 敌人数值（灰盒基于 §12.1 微调，待 playtest 校准）----
        public const float EnemyBaseHp = 40f;
        public const float EnemyHpGrowth = 1.08f;    // 波次 HP 成长
        public const float EnemySpeed = 0.55f;       // 移速（世界单位/秒）；双入口样条单程约6.6单位，~12s走完（策划案 §12.1，新布局单程缩短）
        public const float EnemyAttack = 6f;         // 妖物单次近战伤害（对被拦截方）
        public const float EnemyAttackInterval = 1f; // 妖物近战攻击间隔（秒）
        public const int EnemyBaseCount = 4;         // 每波基础数量
        public const float EnemyEliteHpMult = 6f;    // 精英 HP 倍率
        public const float EnemyBossHpMult = 30f;    // 首领 HP 倍率
        public const bool BossCanBeBlocked = false; // 首领不可被拦截（策划案未定义，灰盒假设，待确认）

        // ---- UI 反馈（策划案 §11.2 打磨清单）----
        public const float WaveBannerTime = 1.8f;      // 波次开始横幅显示时长（秒）
        public const float LeakShakeTime = 0.3f;       // 漏怪相机震屏时长（秒）
        public const float LeakShakeMagnitude = 0.12f; // 漏怪相机震屏幅度（世界单位）
        public const float LeakFlashTime = 0.3f;       // 漏怪红闪衰减时长（秒）
        public const float NodeBreathSpeed = 3f;       // 空阵眼呼吸光效角速度
        public const float RingSpriteRadius = 0.72f;   // ring 贴图圆环所在半径（scale=1 时的世界单位）
        public const float WalkFps = 6f;               // 走路/待机帧率（策划案 §11.2 视觉表现）
        public const float AttackFps = 8f;             // 攻击帧率（策划案 §11.2）
        public const int AttackHitFrame = 2;           // 攻击序列出手帧索引（0 起；短帧组自动钳到末帧）（策划案 §11.2）
        public const float MoveEaseOutDist = 0.25f;    // 移动缓停缓冲距离（世界单位，末段步长随距离衰减）（策划案 §11.2）
        public const float NodePickRadius = 0.6f;      // 点击/悬停拾取阵眼半径（世界单位）
        public const int PathSamplesPerSegment = 8;    // 样条每段采样数（路径精细化）
        public const float NodeRoadMinDist = 0.55f;    // 阵眼到道路中心线最小距离（布点校验）

        // ---- 视觉占比（策划案 §11.2；横屏二次缩小单位体型，提升地图利用率）----
        public const float BeastFrameScale = 0.3f;     // 灵兽本体帧图缩放
        public const float BeastAuraScale = 0.3f;      // 灵兽元素光环缩放
        public const float BeastLevelY = 0.22f;        // 灵兽等级字高度
        public const float BeastLevelCharSize = 0.06f; // 灵兽等级字字号
        public const float EnemyScaleNormal = 0.3f;    // 普通妖体型
        public const float EnemyScaleElite = 0.42f;    // 精英妖体型
        public const float EnemyScaleBoss = 0.65f;     // 首领妖体型
        public const float EnemyHpBarY = 0.45f;        // 妖物血条高度（随根节点缩放）
        public const float HeroScale = 1.0f;           // 神兽体型（放大一倍，突出英雄单位）
        public const float HeroAuraScale = 0.7f;       // 神兽光环缩放
        public const float MeleeHpBarY = 0.24f;        // 近战血条世界高度（除以根缩放换算局部坐标）
        public const float MeleeHpBarScale = 0.5f;     // 近战血条世界宽度缩放（匹配缩小后体型）
        public const float NodePlatformScale = 0.5f;   // 阵眼石台缩放
        public const float NodeRingScale = 0.42f;      // 阵眼呼吸环缩放

        // ---- 音频（策划案 §11.3）----
        public const float BgmVolume = 0.35f;          // BGM 基准音量
        public const float SfxVolume = 0.7f;           // SFX 基准音量
        public const float BgmFadeTime = 0.8f;         // BGM 交叉淡入淡出时长（秒）
        public const float SfxPitchVariance = 0.05f;   // 战斗音效随机音高幅度（±5%）
        public const float SfxAttackThrottle = 0.06f;  // 攻击音效最短间隔（秒）
        public const float SfxHitThrottle = 0.07f;     // 受击音效最短间隔（秒）
        public const float SfxCounterThrottle = 0.12f; // 五行克制音效最短间隔（秒）
        public const float SfxDeathThrottle = 0.08f;   // 死亡音效最短间隔（秒）
        public const float SfxDefaultThrottle = 0.03f; // 其他音效最短间隔（秒）
        public const int SfxPoolSize = 8;              // SFX 复用音源池大小
    }

    /// <summary>五行工具函数</summary>
    public static class ElementUtil
    {
        /// <summary>返回攻击方对防御方的伤害倍率（五行相克环：金→木→土→水→火→金）</summary>
        public static float GetCounterMultiplier(Element attacker, Element defender)
        {
            // 枚举顺序即环序：(attacker+1)%5 == defender 表示攻方克防方
            if (((int)attacker + 1) % 5 == (int)defender) return Balance.CounterMult;
            if (((int)defender + 1) % 5 == (int)attacker) return Balance.ResistedMult;
            return 1f;
        }

        /// <summary>五行对应的主题色（用于飘字/光环/血条）</summary>
        public static Color GetColor(Element e)
        {
            switch (e)
            {
                case Element.Metal: return new Color(0.95f, 0.85f, 0.45f); // 鎏金
                case Element.Wood: return new Color(0.35f, 0.85f, 0.45f);  // 青翠
                case Element.Earth: return new Color(0.80f, 0.60f, 0.35f); // 赭黄
                case Element.Water: return new Color(0.35f, 0.60f, 0.90f); // 黛蓝
                case Element.Fire: return new Color(0.95f, 0.40f, 0.30f);  // 赤霞
                default: return Color.white;
            }
        }
    }

    /// <summary>品阶工具函数</summary>
    public static class RarityUtil
    {
        /// <summary>品阶对应主题色（建造槽描边等，策划案 §5.1 品质分级）</summary>
        public static Color GetColor(Rarity r)
        {
            switch (r)
            {
                case Rarity.Wild: return new Color(0.72f, 0.76f, 0.80f);     // 荒·素银
                case Rarity.Spirit: return new Color(0.35f, 0.75f, 0.95f);   // 灵·青碧
                case Rarity.Immortal: return new Color(0.78f, 0.45f, 0.98f); // 仙·紫霞
                case Rarity.Divine: return new Color(1f, 0.82f, 0.35f);      // 神·鎏金
                default: return Color.white;
            }
        }

        /// <summary>品阶对应的建造灵力消耗（策划案 §4.3：荒 10 / 灵 20 / 仙 30）</summary>
        public static float GetBuildCost(Rarity r)
        {
            switch (r)
            {
                case Rarity.Wild: return Balance.WildBuildCost;
                case Rarity.Immortal: return Balance.ImmortalBuildCost;
                default: return Balance.SpiritBuildCost;
            }
        }

        /// <summary>品阶对应的近战独立生命值（仅防御型/神兽使用，策划案 §12.1）</summary>
        public static float GetGuardianHp(Rarity r)
        {
            switch (r)
            {
                case Rarity.Wild: return Balance.GuardianBaseHpWild;
                case Rarity.Immortal: return Balance.GuardianBaseHpImmortal;
                case Rarity.Divine: return Balance.GuardianBaseHpDivine;
                default: return Balance.GuardianBaseHpSpirit;
            }
        }
    }
}
