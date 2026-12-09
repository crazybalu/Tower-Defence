using UnityEngine;

namespace Prototype
{
    /// <summary>灵兽静态数据（灰盒版：纯 C# 类，正式版换 ScriptableObject + 配置表）</summary>
    [System.Serializable]
    public class BeastData
    {
        public string id;             // 唯一标识
        public string beastName;      // 展示名（中文字体已内置）
        public Element element;       // 五行
        public BeastType beastType;   // 类型：防御型（可移动拦截）/ 进攻型（固定远程）
        public BeastClass beastClass; // 职业
        public Rarity rarity;         // 品阶
        public float baseDps;         // 1 级基准每秒伤害
        public float interval;        // 攻击间隔（秒）
        public float range;           // 射程（格）；防御型为活动半径、神兽为索敌范围
        public string spriteKey;      // 贴图资源键（Assets/Art/Prototype/ 下同名）

        /// <summary>建造灵力消耗（按品阶，策划案 §4.3）</summary>
        public float BuildCost => RarityUtil.GetBuildCost(rarity);

        /// <summary>是否英雄单位（神兽品阶，策划案 §5.1）</summary>
        public bool IsHero => rarity == Rarity.Divine;
    }

    /// <summary>灰盒灵兽图鉴（对应策划案 §5.1 矩阵：6 只上阵灵兽 + 1 只神兽英雄）</summary>
    public static class BeastDatabase
    {
        /// <summary>木魈：木·防御·戍卫·荒兽——近战拦截</summary>
        public static readonly BeastData Woodling = new BeastData
        {
            id = "mushu", beastName = "木魈",
            element = Element.Wood, beastType = BeastType.Defensive, beastClass = BeastClass.Guardian, rarity = Rarity.Wild,
            baseDps = 5.6f, interval = 1.0f, range = Balance.GuardianMoveRadius, spriteKey = "mushu" // 荒御攻 8 × 戍卫 0.7
        };

        /// <summary>火蜥：火·进攻·御攻·荒兽——快速单体打击</summary>
        public static readonly BeastData FireSalamander = new BeastData
        {
            id = "huoxi", beastName = "火蜥",
            element = Element.Fire, beastType = BeastType.Offensive, beastClass = BeastClass.Assault, rarity = Rarity.Wild,
            baseDps = 8f, interval = 0.8f, range = 3.5f, spriteKey = "huoxi" // 单击 6.4 = 8 × 0.8
        };

        /// <summary>青鸟：木·进攻·缚灵·灵兽——减速弹</summary>
        public static readonly BeastData AzureBird = new BeastData
        {
            id = "qingniao", beastName = "青鸟",
            element = Element.Wood, beastType = BeastType.Offensive, beastClass = BeastClass.Bind, rarity = Rarity.Spirit,
            baseDps = 7.7f, interval = 1.0f, range = 3f, spriteKey = "qingniao" // 灵御攻 14 × 缚灵 0.55
        };

        /// <summary>毕方：火·进攻·荡魔·灵兽——范围溅射</summary>
        public static readonly BeastData Bifang = new BeastData
        {
            id = "bifang", beastName = "毕方",
            element = Element.Fire, beastType = BeastType.Offensive, beastClass = BeastClass.Sweep, rarity = Rarity.Spirit,
            baseDps = 9.1f, interval = 1.5f, range = 2.5f, spriteKey = "bifang" // 单击 13.65 = 9.1 × 1.5；灵御攻 14 × 荡魔 0.65
        };

        /// <summary>赤鱬：水·进攻·辅灵·灵兽——攻击光环增益</summary>
        public static readonly BeastData Chiru = new BeastData
        {
            id = "chiru", beastName = "赤鱬",
            element = Element.Water, beastType = BeastType.Offensive, beastClass = BeastClass.Support, rarity = Rarity.Spirit,
            baseDps = 5.6f, interval = 1.0f, range = 2f, spriteKey = "chiru" // 灵御攻 14 × 辅灵 0.4
        };

        /// <summary>貔貅：金·防御·戍卫·灵兽——近战拦截</summary>
        public static readonly BeastData Pixiu = new BeastData
        {
            id = "pixiu", beastName = "貔貅",
            element = Element.Metal, beastType = BeastType.Defensive, beastClass = BeastClass.Guardian, rarity = Rarity.Spirit,
            baseDps = 9.8f, interval = 1.0f, range = Balance.GuardianMoveRadius, spriteKey = "pixiu" // 灵御攻 14 × 戍卫 0.7
        };

        /// <summary>玄武：水·防御·戍卫·神兽——英雄单位（策划案 §5.5：第 1 章首领关赠送）</summary>
        public static readonly BeastData Xuanwu = new BeastData
        {
            id = "xuanwu", beastName = "玄武",
            element = Element.Water, beastType = BeastType.Defensive, beastClass = BeastClass.Guardian, rarity = Rarity.Divine,
            baseDps = 45f, interval = 1.0f, range = Balance.HeroAggroRange, spriteKey = "xuanwu" // 神兽英雄 DPS 45 起步（策划案 §12.1）
        };

        /// <summary>灰盒上阵阵容（策划案 §5.5：灵兽 6 只构成建造栏）+ 神兽 1 只（英雄位）</summary>
        public static readonly BeastData[] Team = { Woodling, FireSalamander, AzureBird, Bifang, Chiru, Pixiu };
        public static readonly BeastData Hero = Xuanwu;
    }
}
