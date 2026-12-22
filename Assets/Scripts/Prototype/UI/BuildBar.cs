using UnityEngine;

namespace Prototype
{
    /// <summary>底部按钮命中组件（由 BuildBar 输入分发器识别并回调）</summary>
    public class BarButton : MonoBehaviour
    {
        public int kind;              // 0~5=建造槽；6=神兽技能；7=升级；8=拆除
        public SpiritBeast tower;     // 升级/拆除按钮所属灵兽（预留：菜单作用于当前选中灵兽）
    }

    /// <summary>
    /// 底部建造栏 + 全局点击分发（策划案 §4.3/§4.4/§11.2）：
    /// 神兽头像/技能键、建造栏（上阵灵兽 6 格）、灵力条、操作提示；
    /// 同时统一处理棋盘交互：选灵兽 → 点空阵眼建造 / 点已建灵兽 → 升级·拆除菜单 / 点神兽 → 点棋盘移动。
    /// </summary>
    public class BuildBar : MonoBehaviour
    {
        private const int KindSkill = 6, KindUpgrade = 7, KindDemolish = 8;
        private const float RowY = -2.6f;      // 底栏中线（横屏 zoom 后）
        private const float SlotX0 = -2.6f;    // 首个建造槽 X
        private const float SlotDx = 0.75f;   // 建造槽间距
        private const float QiBarLeft = 1.9f, QiBarWidth = 1.7f; // 灵力条几何
        private const float QiBarY = -2.8f;    // 灵力条中线 Y
        private const float HintX = 4.3f;      // 提示文字锚点 X
        private const int UiOrder = 5;         // 底栏精灵排序层（面板为 4）
        private const int MenuOrder = 22;     // 灵兽菜单排序层（高于妖物 10 与灵兽 12）

        private const string DefaultHint = "点灵兽 → 点空阵眼建造\n点神兽 → 点棋盘移动";

        [SerializeField] private Sprite slotSprite;   // 槽位底图
        [SerializeField] private Sprite buttonSprite; // 按钮底图

        private static readonly Color OkColor = new Color(0.35f, 0.9f, 0.5f, 0.8f);        // 可建造落点
        private static readonly Color BlockedColor = new Color(0.8f, 0.25f, 0.25f, 0.8f);  // 不可建造落点
        private static readonly Color DisabledColor = new Color(0.45f, 0.45f, 0.45f);     // 不可用按钮
        private static readonly Color HintColor = new Color(0.85f, 0.9f, 0.95f);          // 提示文字
        private static readonly Color WarnColor = new Color(1f, 0.62f, 0.3f);             // 缺口提示文字
        private static readonly Color LackColor = new Color(1f, 0.45f, 0.4f);             // 灵力不足数字

        private SpriteRenderer[] frames;   // 建造槽底
        private SpriteRenderer[] icons;    // 建造槽灵兽图标
        private TextMesh[] costTexts;      // 建造消耗/缺口
        private int selectedBuild = -1;   // 当前选中的建造槽
        private int hoverKey = -1;        // 悬停高亮的阵眼 index

        private SpiritBeast selectedTower; // 当前选中（弹出菜单）的灵兽
        private GameObject upButton;       // 升级按钮
        private GameObject deButton;       // 拆除按钮
        private SpriteRenderer upFrame;
        private TextMesh upText;
        private TextMesh deText;

        private bool heroSelected;         // 神兽是否选中待指挥
        private TextMesh heroText;         // 技能按钮文字（就绪/冷却/重生）
        private SpriteRenderer skillFrame;
        private SpriteRenderer heroPortrait; // 神兽头像图标（阵亡置灰）

        private TextMesh qiText;
        private SpriteRenderer qiFill;

        private TextMesh hint;
        private string hintBase = DefaultHint;
        private float warnTimer;           // 临时警示提示剩余时间
        private int lastQiInt = -1;        // 上次刷新 UI 的灵力整数值
        private int lastHeroSec = -1;      // 上次显示的技能/重生整秒

        /// <summary>构建底部栏全部视觉元素</summary>
        private void Start()
        {
            var team = BeastDatabase.Team;

            // ---- 神兽区：头像槽 + 名称 + 技能按钮 ----
            // 头像槽上移收小，名称留足底边距，避免 ortho3 视野下贴底裁切
            MakeSprite("HeroFrame", transform, new Vector3(-4.6f, -2.55f, 0f), new Vector3(0.6f, 0.6f, 1f), Color.white, slotSprite, UiOrder);
            heroPortrait = MakeSprite("HeroPortrait", transform, new Vector3(-4.6f, -2.55f, 0f), new Vector3(0.44f, 0.44f, 1f), Color.white,
                PrototypeAssets.GetBeastSprite(BeastDatabase.Hero.spriteKey), UiOrder);
            MakeText("HeroName", transform, new Vector3(-4.6f, -2.9f, 0f), 16, 0.06f, HintColor, TextAnchor.MiddleCenter, 0).text = "玄武·英雄";

            var skill = MakeButton("SkillButton", transform, new Vector3(-3.6f, RowY, 0f), new Vector2(0.9f, 0.65f), UiOrder);
            skill.kind = KindSkill;
            skillFrame = skill.GetComponent<SpriteRenderer>();
            heroText = MakeText("SkillText", transform, new Vector3(-3.6f, RowY, 0f), 20, 0.08f, Color.white, TextAnchor.MiddleCenter, 0);
            heroText.text = "技能";

            // ---- 建造槽：品阶色底 + 灵兽图标 + 防/攻角标 + 消耗 ----
            frames = new SpriteRenderer[team.Length];
            icons = new SpriteRenderer[team.Length];
            costTexts = new TextMesh[team.Length];
            for (int i = 0; i < team.Length; i++)
            {
                Vector3 p = new Vector3(SlotX0 + i * SlotDx, RowY, 0f);
                frames[i] = MakeSprite("Slot" + i, transform, p, new Vector3(0.66f, 0.66f, 1f), Color.white, slotSprite);
                icons[i] = MakeSprite("Icon" + i, transform, p, new Vector3(0.46f, 0.46f, 1f), Color.white,
                    PrototypeAssets.GetBeastSprite(team[i].spriteKey));
                bool defensive = team[i].beastType == BeastType.Defensive;
                MakeText("Type" + i, transform, p + new Vector3(-0.21f, 0.24f, 0f), 18, 0.06f,
                    defensive ? new Color(1f, 0.78f, 0.35f) : new Color(0.55f, 0.8f, 1f), TextAnchor.MiddleCenter).text = defensive ? "防" : "攻";
                costTexts[i] = MakeText("Cost" + i, transform, p + new Vector3(0f, -0.26f, 0f), 18, 0.06f, Color.white, TextAnchor.MiddleCenter);
                // 命中盒（视觉由底图承担，按钮贴图隐藏）
                var slot = MakeButton("SlotHit" + i, transform, p, new Vector2(0.7f, 0.7f), UiOrder);
                slot.kind = i;
                slot.GetComponent<SpriteRenderer>().enabled = false;
            }

            // ---- 灵力条与文字 ----
            Vector3 qiCenter = new Vector3(QiBarLeft + QiBarWidth * 0.5f, QiBarY, 0f);
            MakeSprite("QiBg", transform, qiCenter, new Vector3(QiBarWidth + 0.16f, 0.2f, 1f),
                new Color(0.1f, 0.12f, 0.15f, 0.9f), PrototypeAssets.Circle);
            qiFill = MakeSprite("QiFill", transform, qiCenter, new Vector3(QiBarWidth, 0.14f, 1f),
                new Color(0.45f, 0.85f, 1f), PrototypeAssets.Circle);
            qiText = MakeText("QiText", transform, new Vector3(QiBarLeft, -2.35f, 0f), 20, 0.08f, Color.white, TextAnchor.MiddleLeft);

            // ---- 提示文字 ----
            hint = MakeText("Hint", transform, new Vector3(HintX, RowY, 0f), 18, 0.06f, HintColor, TextAnchor.MiddleCenter);
            hint.text = DefaultHint;

            // ---- 灵兽菜单（升级/拆除），默认隐藏 ----
            var up = MakeButton("MenuUpgrade", transform, Vector3.zero, new Vector2(1.6f, 0.5f), MenuOrder);
            up.kind = KindUpgrade;
            upButton = up.gameObject;
            upFrame = up.GetComponent<SpriteRenderer>();
            upText = MakeText("MenuUpgradeText", up.transform, Vector3.zero, 20, 0.07f, Color.white, TextAnchor.MiddleCenter, MenuOrder + 1);
            var de = MakeButton("MenuDemolish", transform, Vector3.zero, new Vector2(1.6f, 0.5f), MenuOrder);
            de.kind = KindDemolish;
            deButton = de.gameObject;
            deText = MakeText("MenuDemolishText", de.transform, Vector3.zero, 20, 0.07f, Color.white, TextAnchor.MiddleCenter, MenuOrder + 1);
            upButton.SetActive(false);
            deButton.SetActive(false);

            ApplySlotStates();
        }

        /// <summary>
        /// 全局点击分发：重开 → 底部按钮 → 顶栏加速 → 已建灵兽 → 神兽 → 阵眼 → 棋盘空白。
        /// 优先级固定，避免重叠碰撞体（灵兽压在阵眼上）导致误触。
        /// </summary>
        private void Update()
        {
            RefreshDynamic();
            if (!PointerUtil.PressedThisFrame(out Vector2 screenPos)) return;
            Vector3 world = PointerUtil.ScreenToWorld(screenPos);
            var hits = Physics2D.OverlapPointAll(world); // 仅点击帧分配，不在每帧路径上
            GameManager gm = GameManager.Instance;

            // 结算后只响应重开/静音按钮
            for (int i = 0; i < hits.Length; i++)
            {
                var restart = hits[i].GetComponent<RestartButton>();
                if (restart != null) { restart.Press(); return; }
                var mute = hits[i].GetComponent<MuteButton>();
                if (mute != null) { mute.Press(); return; }
            }
            if (gm == null || gm.IsOver) return;

            for (int i = 0; i < hits.Length; i++)
            {
                Collider2D c = hits[i];
                var bar = c.GetComponent<BarButton>();
                if (bar != null) { OnBarButton(bar); return; }
                var speed = c.GetComponent<SpeedUpButton>();
                if (speed != null) { speed.Press(); return; }
                var tower = c.GetComponent<SpiritBeast>();
                if (tower != null) { SelectTower(tower); return; }
                var hero = c.GetComponent<HeroBeast>();
                if (hero != null) { SelectHero(hero); return; }
                var node = c.GetComponent<NodeHit>();
                if (node != null) { OnNodeClick(node.index); return; }
            }

            // 未命中任何对象：落在棋盘内则指挥神兽或取消选择
            BoardManager board = BoardManager.Instance;
            if (board != null && board.Contains(world)) OnGroundClick(world);
        }

        /// <summary>底部按钮回调：建造槽切换 / 神兽技能 / 升级 / 拆除</summary>
        private void OnBarButton(BarButton b)
        {
            if (b.kind == KindSkill)
            {
                HeroBeast hero = HeroBeast.Instance;
                // 阵亡或冷却中不可释放（拒绝提示音，技能释放音由 HeroBeast 播放）
                if (hero == null || !hero.TryCastSkill())
                {
                    if (AudioManager.Instance != null) AudioManager.Instance.PlaySfx(SfxId.Deny);
                    Hint("神兽技能尚未就绪", 1.2f);
                }
                return;
            }
            if (b.kind == KindUpgrade)
            {
                // 资源不足：保持菜单并提示缺口（升级成功音由 SpiritBeast 播放）
                if (selectedTower == null || selectedTower.IsMaxLevel) return;
                if (!selectedTower.TryUpgrade())
                {
                    if (AudioManager.Instance != null) AudioManager.Instance.PlaySfx(SfxId.Deny);
                    Hint("灵力不足，还差 " + Lack(selectedTower.UpgradeCost), 1.5f);
                }
                return;
            }
            if (b.kind == KindDemolish)
            {
                if (selectedTower != null) selectedTower.Demolish();
                CloseAll();
                return;
            }
            ToggleBuild(b.kind);
        }

        /// <summary>灵力缺口（向上取整）</summary>
        private static int Lack(float cost)
        {
            return Mathf.CeilToInt(cost - EconomyManager.Instance.Qi);
        }

        /// <summary>切换建造槽选中态（再点同槽取消）</summary>
        private void ToggleBuild(int index)
        {
            bool same = selectedBuild == index;
            CloseAll();
            // 相同槽位：仅取消，不重新选中
            if (same)
            {
                if (AudioManager.Instance != null) AudioManager.Instance.PlaySfx(SfxId.Click);
                return;
            }
            selectedBuild = index;
            if (AudioManager.Instance != null) AudioManager.Instance.PlaySfx(SfxId.Select);
            BeastData d = BeastDatabase.Team[index];
            Hint("点击空阵眼建造「" + d.beastName + "」\n再点建造槽可取消", 0f);
            ApplySlotStates();
        }

        /// <summary>点击阵眼：有选中灵兽则建造（index 索引）</summary>
        private void OnNodeClick(int index)
        {
            if (selectedBuild < 0) return;
            BoardManager board = BoardManager.Instance;
            // 非空阵眼不建造（点已建灵兽会优先命中灵兽本体）
            if (!board.IsNodeEmpty(index)) return;

            BeastData d = BeastDatabase.Team[selectedBuild];
            // 资源不足：不弹付费引导，只提示缺口（策划案 §8 三段式）
            if (!EconomyManager.Instance.TrySpend(d.BuildCost))
            {
                if (AudioManager.Instance != null) AudioManager.Instance.PlaySfx(SfxId.Deny);
                Hint("灵力不足，还差 " + Lack(d.BuildCost), 1.5f);
                return;
            }
            SpiritBeast.Create(d, index);
            EffectFactory.UpgradePulse(board.GetNodePosition(index));
            hoverKey = -1; // 强制刷新悬停高亮与射程圈
        }

        /// <summary>点击棋盘空白：神兽选中态下移动，否则取消全部选择</summary>
        private void OnGroundClick(Vector3 world)
        {
            if (heroSelected && HeroBeast.Instance != null)
            {
                if (HeroBeast.Instance.Command(world) && AudioManager.Instance != null)
                    AudioManager.Instance.PlaySfx(SfxId.Click);
                CloseAll();
                return;
            }
            CloseAll();
        }

        /// <summary>选中已建灵兽：显示射程圈 + 升级/拆除菜单</summary>
        private void SelectTower(SpiritBeast tower)
        {
            CloseAll();
            if (tower == null) return;
            selectedTower = tower;
            if (AudioManager.Instance != null) AudioManager.Instance.PlaySfx(SfxId.Select);
            tower.ShowRange();
            Vector3 p = tower.Home;
            upButton.transform.position = p + new Vector3(-0.9f, 0.7f, 0f);
            deButton.transform.position = p + new Vector3(0.9f, 0.7f, 0f);
            upButton.SetActive(true);
            deButton.SetActive(true);
            RefreshMenu();
        }

        /// <summary>选中神兽：显示选中环与活动范围，等待移动指令</summary>
        private void SelectHero(HeroBeast hero)
        {
            CloseAll();
            // 阵亡期间不可指挥
            if (hero.IsDown) return;
            heroSelected = true;
            hero.IsSelected = true;
            if (AudioManager.Instance != null) AudioManager.Instance.PlaySfx(SfxId.Select);
            BoardManager.Instance.ShowRange(hero.Home, Balance.HeroAggroRange, Color.white);
            Hint("点击棋盘移动玄武", 0f);
        }

        /// <summary>关闭全部选择态（建造选中/灵兽菜单/神兽选中/高亮/射程圈）</summary>
        private void CloseAll()
        {
            selectedBuild = -1;
            selectedTower = null;
            heroSelected = false;
            if (HeroBeast.Instance != null) HeroBeast.Instance.IsSelected = false;
            if (upButton != null) upButton.SetActive(false);
            if (deButton != null) deButton.SetActive(false);
            if (BoardManager.Instance != null)
            {
                BoardManager.Instance.HideRange();
                BoardManager.Instance.ClearHighlight();
            }
            hoverKey = -1;
            Hint(DefaultHint, 0f);
            ApplySlotStates();
        }

        /// <summary>刷新灵兽菜单：升级按钮置灰规则与缺口、拆除返还</summary>
        private void RefreshMenu()
        {
            if (selectedTower == null) return;
            bool affordable = !selectedTower.IsMaxLevel && EconomyManager.Instance.Qi >= selectedTower.UpgradeCost;
            upFrame.color = affordable ? Color.white : DisabledColor;
            upText.text = selectedTower.IsMaxLevel
                ? "已满级"
                : "升级 " + selectedTower.UpgradeCost.ToString("0") + (affordable ? "" : "  缺" + Lack(selectedTower.UpgradeCost));
            deText.text = "拆除 +" + Mathf.RoundToInt(selectedTower.Refund);
        }

        /// <summary>建造槽选中态与可负担态</summary>
        private void ApplySlotStates()
        {
            if (frames == null) return;
            float qi = EconomyManager.Instance != null ? EconomyManager.Instance.Qi : 0f;
            for (int i = 0; i < frames.Length; i++)
            {
                BeastData d = BeastDatabase.Team[i];
                bool selected = i == selectedBuild;
                bool affordable = qi >= d.BuildCost;
                frames[i].color = selected ? Color.white : RarityUtil.GetColor(d.rarity) * 0.75f;
                frames[i].transform.localScale = Vector3.one * (selected ? 0.74f : 0.66f);
                // 灵力不足：图标置灰 + 显示缺口
                icons[i].color = affordable ? Color.white : new Color(0.4f, 0.4f, 0.4f);
                costTexts[i].text = affordable ? d.BuildCost.ToString("0") : "缺" + Mathf.CeilToInt(d.BuildCost - qi);
                costTexts[i].color = affordable ? Color.white : LackColor;
            }
        }

        /// <summary>每帧刷新：灵力条/建造槽可负担态/技能冷却/提示回落/悬停预览（数值仅在变化时改字符串）</summary>
        private void RefreshDynamic()
        {
            // 灵力整数变化时才刷新相关 UI
            float qi = EconomyManager.Instance != null ? EconomyManager.Instance.Qi : 0f;
            int qiInt = Mathf.FloorToInt(qi);
            if (qiInt != lastQiInt)
            {
                lastQiInt = qiInt;
                qiText.text = "灵力 " + qiInt + "  +" + Balance.QiRegen.ToString("0.#") + "/秒";
                float r = Mathf.Clamp01(qi / Balance.QiBarFull);
                qiFill.transform.localScale = new Vector3(Mathf.Max(0.001f, QiBarWidth * r), 0.14f, 1f);
                qiFill.transform.localPosition = new Vector3(QiBarLeft + QiBarWidth * r * 0.5f, QiBarY, 0f);
                ApplySlotStates();
                if (selectedTower != null) RefreshMenu();
            }

            // 神兽按钮：重生倒计时 > 技能冷却 > 就绪
            HeroBeast hero = HeroBeast.Instance;
            if (hero != null && heroText != null)
            {
                int sec = hero.IsDown ? Mathf.CeilToInt(hero.Melee.RestRemaining) : Mathf.CeilToInt(hero.SkillCooldown);
                if (sec != lastHeroSec)
                {
                    lastHeroSec = sec;
                    if (hero.IsDown)
                    {
                        heroText.text = "重生 " + sec;
                        skillFrame.color = DisabledColor;
                        SetHeroPortraitColor(new Color(0.4f, 0.4f, 0.4f)); // 头像置灰
                    }
                    else
                    {
                        heroText.text = sec > 0 ? "技能 " + sec + "s" : "技能";
                        skillFrame.color = sec > 0 ? DisabledColor : Color.white;
                        SetHeroPortraitColor(Color.white);
                    }
                }
            }

            // 警示提示到期后回落到基础提示
            if (warnTimer > 0f)
            {
                warnTimer -= Time.deltaTime;
                if (warnTimer <= 0f) SetHint(hintBase, HintColor);
            }

            UpdateHover();
        }

        /// <summary>设置神兽头像颜色</summary>
        private void SetHeroPortraitColor(Color c)
        {
            if (heroPortrait != null) heroPortrait.color = c;
        }

        /// <summary>选中建造槽后：悬停阵眼显示落点高亮与射程/活动范围预览</summary>
        private void UpdateHover()
        {
            if (selectedBuild < 0 || BoardManager.Instance == null) return;
            BoardManager board = BoardManager.Instance;
            Vector3 w = PointerUtil.ScreenToWorld(PointerUtil.Position);
            int key = -1;
            if (board.Contains(w) && board.TryGetNodeFromWorld(w, out int index))
                key = index;
            if (key == hoverKey) return;
            hoverKey = key;
            board.ClearHighlight();
            if (key < 0) { board.HideRange(); return; }

            BeastData d = BeastDatabase.Team[selectedBuild];
            bool empty = board.IsNodeEmpty(key);
            bool ok = empty && EconomyManager.Instance.Qi >= d.BuildCost;
            board.HighlightNode(key, ok ? OkColor : BlockedColor);
            if (empty)
                board.ShowRange(board.GetNodePosition(key),
                    d.beastType == BeastType.Defensive ? Balance.GuardianMoveRadius : d.range,
                    ElementUtil.GetColor(d.element));
            else board.HideRange();
        }

        /// <summary>设置提示文字（warnSeconds>0 时橙色临时显示，到期回落到上次的基础提示）</summary>
        private void Hint(string text, float warnSeconds)
        {
            if (hint == null) return;
            if (warnSeconds > 0f) { SetHint(text, WarnColor); warnTimer = warnSeconds; }
            else SetHint(text, HintColor);
            hintBase = warnSeconds > 0f ? hintBase : text;
        }

        /// <summary>写入提示文字与颜色</summary>
        private void SetHint(string text, Color color)
        {
            hint.text = text;
            hint.color = color;
        }

        // ---------------- 视觉构建辅助 ----------------

        /// <summary>创建纯视觉精灵（order=0 时使用底栏默认排序层）</summary>
        private SpriteRenderer MakeSprite(string name, Transform parent, Vector3 pos, Vector3 scale, Color color, Sprite sprite, int order = 0)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.localScale = scale;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = color;
            sr.sortingOrder = order > 0 ? order : UiOrder + 1;
            return sr;
        }

        /// <summary>创建世界空间中文文字（order=0 时使用底栏默认排序层）</summary>
        private TextMesh MakeText(string name, Transform parent, Vector3 pos, int fontSize, float charSize, Color color, TextAnchor anchor, int order = 0)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos; // 父对象位于原点或按钮自身，局部坐标即落点
            var tm = go.AddComponent<TextMesh>();
            tm.fontSize = fontSize;
            tm.characterSize = charSize;
            tm.anchor = anchor;
            tm.alignment = TextAlignment.Center;
            tm.color = color;
            PrototypeAssets.ApplyFont(tm);
            go.GetComponent<MeshRenderer>().sortingOrder = order > 0 ? order : UiOrder + 3;
            return tm;
        }

        /// <summary>创建带碰撞体的按钮（按钮贴图 + BarButton，由输入分发器回调）</summary>
        private BarButton MakeButton(string name, Transform parent, Vector3 pos, Vector2 size, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = buttonSprite;
            sr.sortingOrder = order;
            sr.transform.localScale = new Vector3(size.x, size.y, 1f);
            var col = go.AddComponent<BoxCollider2D>();
            col.size = new Vector2(size.x, size.y * 0.8f);
            return go.AddComponent<BarButton>();
        }
    }
}
