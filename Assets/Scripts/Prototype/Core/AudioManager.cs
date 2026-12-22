using UnityEngine;
using UnityEngine.InputSystem;

namespace Prototype
{
    /// <summary>
    /// 音效标识：枚举值即 AudioManager.sfxClips 数组下标（顺序不可调整，策划案 §11.3）。
    /// </summary>
    public enum SfxId
    {
        Build, Upgrade, Demolish, Deny,
        AttackRanged, AttackMelee,
        Hit, Counter, EnemyDie, Leak,
        WaveStart, BossWave,
        HeroSkill, HeroDown, HeroRespawn,
        Click, Select,
        Count // 哨兵：音效总数（节流表长度用，不对应音频）
    }

    /// <summary>背景音乐标识：Battle/Boss/Victory/Defeat 依次对应 bgmClips 下标 0~3（策划案 §11.3）</summary>
    public enum BgmId { None, Battle, Boss, Victory, Defeat }

    /// <summary>
    /// 音频总控（策划案 §11.3）：BGM 双源交叉淡入淡出、SFX 复用音源池 + 同音效节流、
    /// 静音状态持久化、WebGL 首次用户交互后解锁播放。参数统一取自 Balance，无每帧 GC。
    /// 音频片段由场景搭建器按固定顺序注入 bgmClips / sfxClips 数组。
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        private const string MutePrefKey = "shanhai_audio_muted"; // 静音状态本地持久化键

        [Header("背景音乐（顺序：Battle/Boss/Victory/Defeat，场景搭建器赋值）")]
        [SerializeField] private AudioClip[] bgmClips;

        [Header("音效（顺序与 SfxId 枚举一致，场景搭建器赋值）")]
        [SerializeField] private AudioClip[] sfxClips;

        /// <summary>当前是否静音</summary>
        public bool Muted => muted;

        private AudioSource[] bgmSources;   // 双 BGM 源（交叉淡入淡出）
        private AudioSource[] sfxSources;   // SFX 复用音源池
        private AudioSource bgmOld;         // 正在淡出的旧 BGM 源
        private int bgmIndex;               // 当前 BGM 源下标
        private int sfxCursor;              // SFX 池轮转游标
        private float fadeElapsed;          // 淡入已进行时间
        private bool fading;                // 是否处于 BGM 交叉淡入
        private BgmId currentBgm = BgmId.None;
        private BgmId pendingBgm = BgmId.None; // 解锁前暂存的待播 BGM
        private bool unlocked;              // WebGL 首次交互前不解锁音频
        private bool muted;
        private float[] lastPlayTime;       // 每个音效上次播放时间（节流用）

        /// <summary>初始化音源池、静音状态与 WebGL 解锁标记</summary>
        private void Awake()
        {
            Instance = this;
            muted = PlayerPrefs.GetInt(MutePrefKey, 0) == 1;
            AudioListener.volume = muted ? 0f : 1f;

            // 节流时间表按枚举数量预分配，运行时不再扩容
            lastPlayTime = new float[(int)SfxId.Count];
            for (int i = 0; i < lastPlayTime.Length; i++) lastPlayTime[i] = -999f;

            // 双 BGM 源：循环由播放时按曲目类型决定
            bgmSources = new AudioSource[2];
            for (int i = 0; i < bgmSources.Length; i++)
                bgmSources[i] = CreateSource("BgmSource" + i);

            // SFX 池：固定数量复用，避免战斗中动态创建/销毁
            sfxSources = new AudioSource[Balance.SfxPoolSize];
            for (int i = 0; i < sfxSources.Length; i++)
            {
                var s = CreateSource("SfxSource" + i);
                s.loop = false;
                s.volume = Balance.SfxVolume;
                sfxSources[i] = s;
            }

            // 非 WebGL 平台无自动播放限制，直接解锁；WebGL 等待首次用户交互
            unlocked = Application.platform != RuntimePlatform.WebGLPlayer;
        }

        /// <summary>创建 2D 子音源（关闭自动播放与空间衰减）</summary>
        private AudioSource CreateSource(string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var s = go.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.spatialBlend = 0f;
            s.volume = 0f;
            return s;
        }

        /// <summary>每帧推进：WebGL 首次交互解锁 + BGM 交叉淡入淡出</summary>
        private void Update()
        {
            // WebGL 自动播放策略：首次点击/触摸/按键后才允许出声（策划案 §11.3）
            if (!unlocked)
            {
                bool pressed = PointerUtil.PressedThisFrame(out _);
                bool keyDown = Keyboard.current != null && Keyboard.current.anyKey.wasPressedThisFrame;
                if (pressed || keyDown)
                {
                    unlocked = true;
                    // 解锁后补播等待中的 BGM（如开局战斗曲）
                    if (pendingBgm != BgmId.None)
                    {
                        BgmId id = pendingBgm;
                        pendingBgm = BgmId.None;
                        PlayBgm(id);
                    }
                }
            }

            // BGM 交叉淡入：新源 0→基准音量，旧源 基准音量→0 后停止
            if (fading)
            {
                fadeElapsed += Time.unscaledDeltaTime;
                float t = Balance.BgmFadeTime > 0f ? Mathf.Clamp01(fadeElapsed / Balance.BgmFadeTime) : 1f;
                bgmSources[bgmIndex].volume = Balance.BgmVolume * t;
                if (bgmOld != null) bgmOld.volume = Balance.BgmVolume * (1f - t);
                if (t >= 1f)
                {
                    if (bgmOld != null)
                    {
                        bgmOld.Stop();
                        bgmOld.volume = 0f;
                        bgmOld = null;
                    }
                    fading = false;
                }
            }
        }

        /// <summary>
        /// 切换背景音乐（交叉淡入淡出）；WebGL 未解锁时暂存待播。
        /// 战斗/首领曲循环，胜利/失败结算乐句只播一次。
        /// </summary>
        public void PlayBgm(BgmId id)
        {
            if (id == BgmId.None) return;
            if (!unlocked) { pendingBgm = id; return; }
            if (currentBgm == id && bgmSources[bgmIndex].isPlaying) return;

            AudioClip clip = GetBgmClip(id);
            if (clip == null) return;
            currentBgm = id;

            // 若上一次淡出尚未结束，先停掉更早的旧源，避免多个旧源同时残留
            if (bgmOld != null && bgmOld != bgmSources[bgmIndex])
            {
                bgmOld.Stop();
                bgmOld.volume = 0f;
                bgmOld = null;
            }

            AudioSource old = bgmSources[bgmIndex];
            int next = 1 - bgmIndex;
            AudioSource ns = bgmSources[next];

            // 旧曲在播则记录为淡出源，否则新曲直接以基准音量起播
            if (old.isPlaying)
            {
                bgmOld = old;
                fading = true;
                fadeElapsed = 0f;
            }
            else
            {
                old.Stop();
                old.volume = 0f;
                fading = false;
                bgmOld = null;
            }

            bgmIndex = next;
            ns.clip = clip;
            ns.loop = id == BgmId.Battle || id == BgmId.Boss;
            ns.volume = fading ? 0f : Balance.BgmVolume;
            ns.Play();
        }

        /// <summary>
        /// 播放音效：同音效按最短间隔节流，复用空闲音源；pitchScale 用于变调（如精英波/首领死亡）。
        /// </summary>
        public void PlaySfx(SfxId id, float pitchScale = 1f)
        {
            // 未解锁（WebGL 首次交互前）静默丢弃，避免解锁瞬间积压爆音
            if (!unlocked) return;
            AudioClip clip = GetSfxClip(id);
            if (clip == null) return;

            // 同音效节流：防止 40 单位同屏时同类音效叠加爆音与卡顿（策划案 §11.3 / §12.3）
            int idx = (int)id;
            if (idx < 0 || idx >= lastPlayTime.Length) return;
            float now = Time.unscaledTime;
            if (now - lastPlayTime[idx] < GetSfxThrottle(id)) return;
            lastPlayTime[idx] = now;

            // 选一个空闲音源；全部占用则轮转覆盖最早使用的源（池复用不新建对象）
            AudioSource src = null;
            for (int i = 0; i < sfxSources.Length; i++)
            {
                int k = (sfxCursor + i) % sfxSources.Length;
                if (!sfxSources[k].isPlaying)
                {
                    src = sfxSources[k];
                    sfxCursor = (k + 1) % sfxSources.Length;
                    break;
                }
            }
            if (src == null)
            {
                src = sfxSources[sfxCursor];
                sfxCursor = (sfxCursor + 1) % sfxSources.Length;
            }

            // 攻击/受击类音效加随机音高，避免同音色机械重复（策划案 §11.3）
            float pitch = pitchScale;
            if (NeedsPitchVariance(id))
                pitch *= 1f + Random.Range(-Balance.SfxPitchVariance, Balance.SfxPitchVariance);
            src.pitch = Mathf.Clamp(pitch, 0.5f, 2f);
            src.clip = clip;
            src.volume = Balance.SfxVolume;
            src.Play();
        }

        /// <summary>切换全局静音（顶栏按钮调用）</summary>
        public void ToggleMute() => SetMuted(!muted);

        /// <summary>设置静音并写入本地存档</summary>
        public void SetMuted(bool value)
        {
            muted = value;
            AudioListener.volume = muted ? 0f : 1f;
            PlayerPrefs.SetInt(MutePrefKey, muted ? 1 : 0);
            PlayerPrefs.Save();
        }

        /// <summary>按标识取 BGM 音频片段（数组下标 = 枚举值 - 1，越界返回 null）</summary>
        private AudioClip GetBgmClip(BgmId id)
        {
            if (bgmClips == null) return null;
            int index = (int)id - 1;
            return index >= 0 && index < bgmClips.Length ? bgmClips[index] : null;
        }

        /// <summary>按标识取 SFX 音频片段（数组下标 = 枚举值，越界返回 null）</summary>
        private AudioClip GetSfxClip(SfxId id)
        {
            if (sfxClips == null) return null;
            int index = (int)id;
            return index >= 0 && index < sfxClips.Length ? sfxClips[index] : null;
        }

        /// <summary>各音效的最短播放间隔（秒，策划案 §11.3 触发节流）</summary>
        private static float GetSfxThrottle(SfxId id)
        {
            switch (id)
            {
                case SfxId.AttackMelee:
                case SfxId.AttackRanged: return Balance.SfxAttackThrottle;
                case SfxId.Hit: return Balance.SfxHitThrottle;
                case SfxId.Counter: return Balance.SfxCounterThrottle;
                case SfxId.EnemyDie: return Balance.SfxDeathThrottle;
                default: return Balance.SfxDefaultThrottle;
            }
        }

        /// <summary>是否需要随机音高变化（高频战斗音效）</summary>
        private static bool NeedsPitchVariance(SfxId id)
        {
            return id == SfxId.AttackMelee || id == SfxId.AttackRanged
                || id == SfxId.Hit || id == SfxId.Counter || id == SfxId.EnemyDie;
        }

        /// <summary>销毁时释放单例引用（场景重载）</summary>
        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }
    }
}
