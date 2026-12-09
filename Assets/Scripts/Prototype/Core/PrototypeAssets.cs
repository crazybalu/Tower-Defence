using UnityEngine;

namespace Prototype
{
    /// <summary>
    /// 场景资产引用中心：由场景搭建器赋值序列化引用（避免 Resources 依赖）。
    /// 程序化贴图（circle/ring）由搭建器烘焙为 PNG 资产。
    /// </summary>
    public class PrototypeAssets : MonoBehaviour
    {
        public static PrototypeAssets Instance { get; private set; }

        [Header("程序化基础贴图")]
        public Sprite circle;    // 白色实心圆（弹道/光环）
        public Sprite ring;      // 白色圆环（特效/阵眼/射程指示）

        [Header("seedream 生成贴图（灵兽=防御塔）")]
        public Sprite mushu;     // 木魈（防御·戍卫）
        public Sprite qingniao; // 青鸟（进攻·缚灵）
        public Sprite pixiu;    // 貔貅（防御·戍卫）
        public Sprite huoxi;    // 火蜥（进攻·御攻）
        public Sprite bifang;   // 毕方（进攻·荡魔）
        public Sprite chiru;    // 赤鱬（进攻·辅灵）
        public Sprite xuanwu;   // 玄武（神兽·英雄）
        public Sprite yao;      // 妖兵
        public Sprite yaojing;  // 精英妖将
        public Sprite yaowang;  // 首领魔王
        public Sprite altar;    // 祭坛
        public Sprite rift;     // 界隙
        public Sprite bg;       // 水墨夜景背景（不透明）
        public Sprite panel;    // 祥云描金面板（顶栏/按钮背板）
        public Sprite nodePlatform; // 阵眼石台（烘焙地图上的落位标记）

        // ---- 角色动画帧组（策划案 §11.2；战场用侧视帧图，UI 图标仍用上方单图）----
        public BeastFrames mushuFrames;
        public BeastFrames qingniaoFrames;
        public BeastFrames pixiuFrames;
        public BeastFrames huoxiFrames;
        public BeastFrames bifangFrames;
        public BeastFrames chiruFrames;
        public BeastFrames xuanwuFrames;
        public BeastFrames yaoFrames;
        public BeastFrames yaojingFrames;
        public BeastFrames yaowangFrames;

        [Header("中文字体（开源 Noto Sans SC，SIL OFL）")]
        public Font font;

        private void Awake() { Instance = this; }

        /// <summary>给 TextMesh 应用中文字体（同步字体材质；字体缺失时保持默认）</summary>
        public static void ApplyFont(TextMesh tm)
        {
            var f = Instance != null ? Instance.font : null;
            if (f == null) return;
            tm.font = f;
            tm.GetComponent<MeshRenderer>().material = f.material;
        }

        /// <summary>静态访问：实心圆贴图</summary>
        public static Sprite Circle => Instance != null ? Instance.circle : null;

        /// <summary>静态访问：圆环贴图</summary>
        public static Sprite Ring => Instance != null ? Instance.ring : null;

        /// <summary>根据资源键取灵兽贴图</summary>
        public static Sprite GetBeastSprite(string key)
        {
            var a = Instance;
            if (a == null) return null;
            switch (key)
            {
                case "mushu": return a.mushu;
                case "qingniao": return a.qingniao;
                case "pixiu": return a.pixiu;
                case "huoxi": return a.huoxi;
                case "bifang": return a.bifang;
                case "chiru": return a.chiru;
                case "xuanwu": return a.xuanwu;
                default: return null;
            }
        }

        /// <summary>按精灵键名取动画帧组（缺失返回 null，调用方回退静态单图）</summary>
        public static BeastFrames GetBeastFrames(string key)
        {
            var a = Instance;
            if (a == null) return null;
            switch (key)
            {
                case "mushu": return a.mushuFrames;
                case "qingniao": return a.qingniaoFrames;
                case "pixiu": return a.pixiuFrames;
                case "huoxi": return a.huoxiFrames;
                case "bifang": return a.bifangFrames;
                case "chiru": return a.chiruFrames;
                case "xuanwu": return a.xuanwuFrames;
                case "yao": return a.yaoFrames;
                case "yaojing": return a.yaojingFrames;
                case "yaowang": return a.yaowangFrames;
                default: return null;
            }
        }
    }

    /// <summary>
    /// 角色动画帧组（策划案 §11.2）：idle 待机循环，walk 走路循环（固定型为 null），attack 攻击两段（前摇/出手）。
    /// 行走组 idle 为单帧静立；固定组 idle 为双帧悬停呼吸。
    /// </summary>
    [System.Serializable]
    public class BeastFrames
    {
        public Sprite[] idle;
        public Sprite[] walk;
        public Sprite[] attack;
    }
}
