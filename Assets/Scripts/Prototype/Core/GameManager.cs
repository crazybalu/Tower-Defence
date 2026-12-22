using System.Collections.Generic;
using UnityEngine;

namespace Prototype
{
    /// <summary>
    /// 战斗总控：状态机（准备/刷怪/清场/波间/胜负）、灵韵值、活跃敌人登记、顶部 UI。
    /// 流程对应策划案 §4.6：10 波 → 第 5 波精英、第 10 波首领 → 胜利/失败结算。
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        public BattleState State { get; private set; } = BattleState.Prepare;
        public int CurrentWave { get; private set; } = 0;
        public int ShrineQi { get; private set; } = Balance.ShrineQi;
        public bool IsOver => State == BattleState.Victory || State == BattleState.Defeat;

        /// <summary>场上活跃敌人（索敌/结算遍历用）</summary>
        public List<Enemy> ActiveEnemies { get; } = new List<Enemy>();

        [Header("贴图（场景搭建器赋值）")]
        [SerializeField] private Sprite buttonSprite; // 加速按钮底图
        [SerializeField] private Sprite panelSprite;  // 顶栏背板（seedream 祥云面板）
        [SerializeField] private Sprite flashSprite;  // 漏怪红闪全屏白底图

        private WaveManager waveManager;
        private float stateTimer;
        private TextMesh waveText;
        private TextMesh shrineText;
        private TextMesh stateText;
        private SpriteRenderer speedButton;
        private TextMesh speedLabel;
        private TextMesh restartLabel;
        private TextMesh bannerText;          // 波次开始横幅
        private float bannerTimer;            // 横幅剩余显示时间
        private SpriteRenderer bannerPanel;   // 横幅背板（seedream 按钮牌）
        private SpriteRenderer flashRenderer; // 漏怪红闪层
        private Camera mainCam;
        private Vector3 camBasePos;           // 相机初始位置（震屏基准）
        private float shakeTimer;             // 漏怪震屏剩余时间

        // 横屏设计视野：宽 10.67 / 高 6（对应 16:9，策划案 §11.2 / §12.3）
        private const float DesignHalfWidth = 5.335f;
        private const float BaseOrthoSize = 3f;
        private int lastScreenW;
        private int lastScreenH;

        private void Awake()
        {
            Instance = this;
            waveManager = GetComponent<WaveManager>();
        }

        /// <summary>运行时构建顶部 UI 并进入首波准备</summary>
        private void Start()
        {
            mainCam = Camera.main;
            if (mainCam != null) camBasePos = mainCam.transform.position;
            FitCamera();
            BuildUI();
            // 战斗背景音乐（WebGL 下由 AudioManager 等待首次交互后起播，策划案 §11.3）
            if (AudioManager.Instance != null) AudioManager.Instance.PlayBgm(BgmId.Battle);
            // 神兽（英雄）开局现身于祭坛旁（策划案 §4.4）
            HeroBeast.Spawn();
            EnterPrepare(Balance.FirstPrep);
        }

        /// <summary>
        /// 按当前画布宽高比调整正交相机视野：
        /// 保证 16:9 设计宽度（10.67 世界单位）完整可见，窄屏时自动增大上下视野，避免顶/底栏被裁切。
        /// </summary>
        private void FitCamera()
        {
            if (mainCam == null || !mainCam.orthographic) return;
            float aspect = mainCam.aspect;
            if (aspect <= 0f) return;
            // 宽屏（≥16:9）保持基准半高 3；窄屏按设计半宽反推半高
            mainCam.orthographicSize = Mathf.Max(BaseOrthoSize, DesignHalfWidth / aspect);
        }

        /// <summary>进入波前准备阶段</summary>
        private void EnterPrepare(float duration)
        {
            State = BattleState.Prepare;
            stateTimer = duration;
            RefreshUI();
        }

        /// <summary>状态机推进：准备倒计时 → 刷怪 → 清场 → 波间 → 下一波/胜利</summary>
        private void Update()
        {
            // 窗口尺寸变化（浏览器缩放/全屏切换）时重新适配相机视野
            if (Screen.width != lastScreenW || Screen.height != lastScreenH)
            {
                lastScreenW = Screen.width;
                lastScreenH = Screen.height;
                FitCamera();
            }
            UpdateFeedback();
            switch (State)
            {
                case BattleState.Prepare:
                case BattleState.Intermission:
                    // 准备期倒计时结束（或被加速按钮跳过）→ 开始下一波
                    stateTimer -= Time.deltaTime;
                    if (stateTimer <= 0f) StartNextWave();
                    break;

                case BattleState.Spawning:
                    // 刷怪中：由 WaveManager 推进；刷完后转入清场等待
                    if (waveManager.IsSpawnComplete)
                    {
                        State = BattleState.WaitClear;
                        RefreshUI();
                    }
                    break;

                case BattleState.WaitClear:
                    // 判断清场：波内敌人全部消灭 → 胜利或进入波间
                    if (ActiveEnemies.Count == 0)
                    {
                        if (CurrentWave >= Balance.TotalWaves) EnterVictory();
                        else
                        {
                            State = BattleState.Intermission;
                            stateTimer = Balance.WaveGap;
                            RefreshUI();
                        }
                    }
                    break;
            }
            RefreshUI();
        }

        /// <summary>每帧 UI 反馈：横幅淡入淡出、红闪衰减、相机震屏（策划案 §11.2，无 GC 分配）</summary>
        private void UpdateFeedback()
        {
            // 波次横幅：前 20% 淡入、后 30% 淡出、中段全显；背板同步淡入淡出
            if (bannerTimer > 0f) bannerTimer -= Time.deltaTime;
            float bt = Mathf.Clamp01(bannerTimer / Balance.WaveBannerTime);
            float alpha = bannerTimer > 0f ? (bt > 0.8f ? (1f - bt) / 0.2f : bt < 0.3f ? bt / 0.3f : 1f) : 0f;
            if (bannerText != null) bannerText.color = new Color(1f, 0.9f, 0.5f, alpha);
            if (bannerPanel != null) bannerPanel.color = new Color(1f, 1f, 1f, alpha * 0.85f);
            // 漏怪红闪：alpha 线性衰减至 0
            if (flashRenderer != null && flashRenderer.color.a > 0f)
            {
                float a = Mathf.Max(0f, flashRenderer.color.a - Time.deltaTime * (0.35f / Balance.LeakFlashTime));
                flashRenderer.color = new Color(0.9f, 0.15f, 0.1f, a);
            }
            // 漏怪相机震屏：幅度随时间衰减，结束归位
            if (shakeTimer > 0f && mainCam != null)
            {
                shakeTimer -= Time.deltaTime;
                float k = Mathf.Clamp01(shakeTimer / Balance.LeakShakeTime);
                mainCam.transform.position = camBasePos + (Vector3)(Random.insideUnitCircle * Balance.LeakShakeMagnitude * k);
                if (shakeTimer <= 0f) mainCam.transform.position = camBasePos;
            }
        }

        /// <summary>开始下一波（WaveManager 构建刷怪队列）并触发波次横幅</summary>
        private void StartNextWave()
        {
            CurrentWave++;
            waveManager.StartWave(CurrentWave);
            State = BattleState.Spawning;
            // 波次开始横幅（策划案 §11.2 打磨清单；中文文案 + 开源中文字体）
            if (bannerText != null)
            {
                string tag = CurrentWave == Balance.EliteWave ? " 精英!"
                           : CurrentWave == Balance.BossWave ? " 首领!" : "";
                bannerText.text = "第 " + CurrentWave + " 波" + tag;
                bannerTimer = Balance.WaveBannerTime;
            }
            // 波次音效与首领曲切换（精英波用升调波次号角区分，策划案 §11.3）
            if (AudioManager.Instance != null)
            {
                if (CurrentWave == Balance.BossWave)
                {
                    AudioManager.Instance.PlayBgm(BgmId.Boss);
                    AudioManager.Instance.PlaySfx(SfxId.BossWave);
                }
                else if (CurrentWave == Balance.EliteWave)
                {
                    AudioManager.Instance.PlaySfx(SfxId.WaveStart, 1.15f);
                }
                else
                {
                    AudioManager.Instance.PlaySfx(SfxId.WaveStart);
                }
            }
            RefreshUI();
        }

        /// <summary>注册敌人入场（WaveManager 调用）</summary>
        public void RegisterEnemy(Enemy e) => ActiveEnemies.Add(e);

        /// <summary>敌人死亡反注册</summary>
        public void OnEnemyKilled(Enemy e) => ActiveEnemies.Remove(e);

        /// <summary>漏怪：扣灵韵 → 归零判负（策划案 §4.2）</summary>
        public void EnemyLeak(Enemy e)
        {
            ActiveEnemies.Remove(e);
            int dmg = e.grade == Enemy.Grade.Boss ? Balance.LeakDamageBoss
                    : e.grade == Enemy.Grade.Elite ? Balance.LeakDamageElite
                    : Balance.LeakDamageNormal;
            ShrineQi -= dmg;
            // 漏怪反馈：祭坛文字红闪
            if (shrineText != null)
            {
                shrineText.color = Color.red;
                Invoke(nameof(RestoreShrineColor), 0.35f);
            }
            // 漏怪反馈：全屏红闪 + 相机震屏 + 警报音（策划案 §11.2 / §11.3）
            if (flashRenderer != null) flashRenderer.color = new Color(0.9f, 0.15f, 0.1f, 0.35f);
            shakeTimer = Balance.LeakShakeTime;
            if (AudioManager.Instance != null) AudioManager.Instance.PlaySfx(SfxId.Leak);
            if (ShrineQi <= 0)
            {
                ShrineQi = 0;
                EnterDefeat();
            }
            RefreshUI();
        }

        /// <summary>恢复灵韵文字颜色</summary>
        private void RestoreShrineColor()
        {
            if (shrineText != null) shrineText.color = Color.white;
        }

        /// <summary>胜利结算（灰盒：显示结果 + 重开入口 + 胜利乐句）</summary>
        private void EnterVictory()
        {
            State = BattleState.Victory;
            if (AudioManager.Instance != null) AudioManager.Instance.PlayBgm(BgmId.Victory);
            RefreshUI();
        }

        /// <summary>失败结算（切入失败乐句）</summary>
        private void EnterDefeat()
        {
            State = BattleState.Defeat;
            if (AudioManager.Instance != null) AudioManager.Instance.PlayBgm(BgmId.Defeat);
            RefreshUI();
        }

        /// <summary>妖潮加速：准备/波间时立即开始下一波（策划案 §4.2）</summary>
        public void SpeedUp()
        {
            if (State == BattleState.Prepare || State == BattleState.Intermission)
            {
                stateTimer = 0.01f;
                if (AudioManager.Instance != null) AudioManager.Instance.PlaySfx(SfxId.Click);
            }
        }

        /// <summary>构建顶部 UI（波次/灵韵/状态文字、加速按钮、重开按钮）</summary>
        private void BuildUI()
        {
            // 顶栏背板：seedream 祥云面板横向拉伸（策划案 §11.1 UI 风格）
            if (panelSprite != null)
            {
                var barGo = new GameObject("TopBarPanel");
                barGo.transform.position = new Vector3(0f, 2.6f, 0f);
                var barSr = barGo.AddComponent<SpriteRenderer>();
                barSr.sprite = panelSprite;
                barSr.sortingOrder = 4;
                barSr.transform.localScale = new Vector3(10.7f, 0.8f, 1f);
            }

            // 漏怪红闪层（全屏白底图染红，初始全透明）
            if (flashSprite != null)
            {
                var flashGo = new GameObject("LeakFlash");
                flashGo.transform.position = Vector3.zero;
                flashRenderer = flashGo.AddComponent<SpriteRenderer>();
                flashRenderer.sprite = flashSprite;
                flashRenderer.sortingOrder = 28;
                flashRenderer.transform.localScale = new Vector3(10.8f, 6.2f, 1f);
                flashRenderer.color = new Color(0.9f, 0.15f, 0.1f, 0f);
            }

            // 波次横幅背板（seedream 按钮牌横向拉伸，初始全透明，随横幅同步淡入淡出）
            if (buttonSprite != null)
            {
                var bpGo = new GameObject("BannerPanel");
                bpGo.transform.position = new Vector3(0f, 0.6f, 0f);
                bannerPanel = bpGo.AddComponent<SpriteRenderer>();
                bannerPanel.sprite = buttonSprite;
                bannerPanel.sortingOrder = 25;
                bannerPanel.transform.localScale = new Vector3(5.5f, 1.8f, 1f);
                bannerPanel.color = new Color(1f, 1f, 1f, 0f);
            }

            // 波次横幅（初始全透明，波次开始时触发淡入淡出）
            bannerText = MakeText(new Vector3(0f, 0.6f, 0f), "", 44);
            bannerText.color = new Color(1f, 0.9f, 0.5f, 0f);
            bannerText.GetComponent<MeshRenderer>().sortingOrder = 26;

            // 顶栏布局：波次（左）→ 灵韵（中左）→ 状态（右对齐）→ RUSH 按钮（最右）
            waveText = MakeText(new Vector3(-5.2f, 2.6f, 0f), "波次 0/" + Balance.TotalWaves, 28);
            waveText.anchor = TextAnchor.MiddleLeft;
            shrineText = MakeText(new Vector3(-2.9f, 2.6f, 0f), "灵韵 " + Balance.ShrineQi, 28);
            shrineText.anchor = TextAnchor.MiddleLeft;
            // 顶栏文字描金色，与祥云面板金边呼应
            waveText.color = new Color(1f, 0.92f, 0.7f);
            shrineText.color = new Color(1f, 0.92f, 0.7f);
            stateText = MakeText(new Vector3(3.9f, 2.6f, 0f), "", 24);
            stateText.anchor = TextAnchor.MiddleRight;
            stateText.color = new Color(1f, 0.85f, 0.4f);

            // 妖潮加速按钮（右上）
            var btnGo = new GameObject("SpeedButton");
            btnGo.transform.position = new Vector3(4.7f, 2.6f, 0f);
            speedButton = btnGo.AddComponent<SpriteRenderer>();
            speedButton.sprite = buttonSprite;
            speedButton.color = Color.white; // seedream 按钮牌原色（navy+gold），不再 tint
            speedButton.sortingOrder = 6;
            // uibutton 裁边后宽高比约 0.52，1.2×1.2 → 可见按钮约 1.2×0.62
            speedButton.transform.localScale = new Vector3(1.2f, 1.2f, 1f);
            var col = btnGo.AddComponent<BoxCollider2D>();
            col.size = new Vector2(0.7f, 0.35f); // 世界命中盒匹配可见按钮
            var speedBtn = btnGo.AddComponent<SpeedUpButton>();
            speedBtn.gm = this;
            // 按钮标签创建在按钮世界位置，SetParent(true) 保持世界坐标不再叠加
            var lbl = MakeText(new Vector3(4.7f, 2.6f, 0f), "加速", 20);
            lbl.transform.SetParent(btnGo.transform, true);

            // 静音切换按钮（顶栏中部空位，状态持久化，策划案 §11.3）
            var muteGo = new GameObject("MuteButton");
            muteGo.transform.position = new Vector3(0.3f, 2.6f, 0f);
            var muteSr = muteGo.AddComponent<SpriteRenderer>();
            muteSr.sprite = buttonSprite;
            muteSr.sortingOrder = 6;
            muteSr.transform.localScale = new Vector3(1.2f, 1.2f, 1f);
            var muteCol = muteGo.AddComponent<BoxCollider2D>();
            muteCol.size = new Vector2(0.7f, 0.35f);
            var muteLabel = MakeText(new Vector3(0.3f, 2.6f, 0f), "声音", 20);
            muteLabel.transform.SetParent(muteGo.transform, true);
            var muteBtn = muteGo.AddComponent<MuteButton>();
            muteBtn.sr = muteSr;
            muteBtn.label = muteLabel;
            muteBtn.Refresh();

            // 胜负后重开按钮（初始隐藏）
            var rsGo = new GameObject("Restart");
            rsGo.transform.position = new Vector3(0f, -0.5f, 0f);
            restartLabel = MakeText(new Vector3(0f, -0.5f, 0f), "", 36);
            restartLabel.transform.SetParent(rsGo.transform, true);
            var rsCol = rsGo.AddComponent<BoxCollider2D>();
            rsCol.size = new Vector2(4f, 1f);
            var rsBtn = rsGo.AddComponent<RestartButton>();
            rsGo.SetActive(false);
            restartLabel.gameObject.SetActive(false);
        }

        /// <summary>生成 TextMesh 文本</summary>
        private TextMesh MakeText(Vector3 pos, string text, int size)
        {
            var go = new GameObject("Text_" + text);
            go.transform.position = pos;
            var tm = go.AddComponent<TextMesh>();
            tm.text = text;
            tm.fontSize = size;
            tm.characterSize = 0.1f;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.color = Color.white;
            PrototypeAssets.ApplyFont(tm);
            go.GetComponent<MeshRenderer>().sortingOrder = 25;
            return tm;
        }

        /// <summary>刷新顶部 UI 文本与重开按钮可见性</summary>
        private void RefreshUI()
        {
            if (waveText == null) return;
            waveText.text = "波次 " + CurrentWave + "/" + Balance.TotalWaves;
            shrineText.text = "灵韵 " + ShrineQi;

            string state = "";
            if (State == BattleState.Prepare || State == BattleState.Intermission)
                state = Mathf.CeilToInt(Mathf.Max(0f, stateTimer)) + " 秒后开波";
            else if (State == BattleState.WaitClear)
                state = "清剿残敌!";
            else if (State == BattleState.Victory)
                state = "胜利!";
            else if (State == BattleState.Defeat)
                state = "失败…";
            stateText.text = state;

            // 胜负后显示大字与重开按钮
            bool over = IsOver;
            if (restartLabel != null)
            {
                restartLabel.text = over ? (State == BattleState.Victory ? "胜利!  [点击重开]" : "失败…  [点击重开]") : "";
                restartLabel.gameObject.SetActive(over);
                restartLabel.transform.parent.gameObject.SetActive(over);
                restartLabel.color = State == BattleState.Victory ? new Color(0.4f, 1f, 0.6f) : new Color(1f, 0.4f, 0.3f);
            }
        }

        /// <summary>重开本局（按场景路径重载；编辑器 PlayMode 下支持未加入 Build Settings 的场景）</summary>
        public void Restart()
        {
            UnityEngine.SceneManagement.SceneManager.LoadScene(
                UnityEngine.SceneManagement.SceneManager.GetActiveScene().path);
        }
    }

    /// <summary>妖潮加速按钮组件</summary>
    public class SpeedUpButton : MonoBehaviour
    {
        public GameManager gm;

        /// <summary>点击跳过准备倒计时</summary>
        private void OnMouseDown() => gm.SpeedUp();

        /// <summary>由底部输入分发器转发点击（项目仅启用 Input System，OnMouseDown 不触发）</summary>
        public void Press() => gm.SpeedUp();
    }

    /// <summary>静音切换按钮组件（顶栏）：切换全局静音并持久化（策划案 §11.3）</summary>
    public class MuteButton : MonoBehaviour
    {
        public SpriteRenderer sr;   // 按钮底图（静音时置灰）
        public TextMesh label;      // 按钮文字（声音/已静音）

        private static readonly Color MutedColor = new Color(0.55f, 0.55f, 0.55f); // 静音态置灰

        /// <summary>点击切换静音（兼容编辑器鼠标事件）</summary>
        private void OnMouseDown() => Press();

        /// <summary>由底部输入分发器转发点击（项目仅启用 Input System，OnMouseDown 不触发）</summary>
        public void Press()
        {
            if (AudioManager.Instance == null) return;
            AudioManager.Instance.ToggleMute();
            Refresh();
            // 取消静音时给出点击反馈（静音状态下由全局音量屏蔽）
            AudioManager.Instance.PlaySfx(SfxId.Click);
        }

        /// <summary>按当前静音状态刷新文字与置灰态</summary>
        public void Refresh()
        {
            bool muted = AudioManager.Instance != null && AudioManager.Instance.Muted;
            if (label != null) label.text = muted ? "静音" : "声音";
            if (sr != null) sr.color = muted ? MutedColor : Color.white;
        }
    }

    /// <summary>重开按钮组件</summary>
    public class RestartButton : MonoBehaviour
    {
        /// <summary>点击重载场景</summary>
        private void OnMouseDown()
        {
            GameManager.Instance.Restart();
        }

        /// <summary>由底部输入分发器转发点击（项目仅启用 Input System，OnMouseDown 不触发）</summary>
        public void Press() => GameManager.Instance.Restart();
    }
}
