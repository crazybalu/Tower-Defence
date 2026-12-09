using System;
using UnityEngine;

namespace Prototype
{
    /// <summary>
    /// 帧动画播放器（策划案 §11.2 视觉表现）：按帧率循环/单次切换 SpriteRenderer.sprite。
    /// PlayLoop 对相同帧组引用不重置进度，供状态机每帧安全调用；Update 无 GC 分配（AGENTS §6）。
    /// </summary>
    public class FrameAnimator : MonoBehaviour
    {
        private SpriteRenderer sr;      // 目标渲染器
        private Sprite[] frames;        // 当前帧组
        private Sprite[] fallback;      // 单次播放结束后的回落循环帧组
        private float fps = 6f;         // 当前帧率
        private float t;                // 累计时间
        private bool once;              // 是否单次播放
        private int hitIndex = -1;      // 单次播放出手帧索引（-1=无出手回调）
        private Action onHit;           // 出手帧回调（伤害结算与动作同步）
        private bool hitFired;          // 本次单次播放是否已触发出手回调

        /// <summary>绑定目标渲染器</summary>
        public void Init(SpriteRenderer renderer)
        {
            sr = renderer;
        }

        /// <summary>循环播放帧组；相同引用不重置（避免每帧调用导致动画卡帧）</summary>
        public void PlayLoop(Sprite[] f, float rate)
        {
            if (f == null || f.Length == 0 || sr == null) return;
            if (once) return; // 单次播放（攻击）进行中，不被每帧循环调用打断
            // 同一帧组循环中：仅更新帧率，不重置进度
            if (frames == f) { fps = rate; return; }
            frames = f;
            fallback = null;
            once = false;
            fps = rate;
            t = 0f;
            sr.sprite = f[0];
        }

        /// <summary>单次播放帧组（如攻击），结束后回落 fallback 循环帧组。
        /// hitFrame 为出手帧索引（0 起），到达时触发一次 onHit（伤害与动作同步）；未到达即播完则在结尾补触发。</summary>
        public void PlayOnce(Sprite[] f, float rate, Sprite[] then, int hitFrame = -1, Action onHit = null)
        {
            if (f == null || f.Length == 0 || sr == null) return;
            frames = f;
            fallback = then;
            once = true;
            fps = rate;
            t = 0f;
            hitIndex = onHit != null ? Mathf.Clamp(hitFrame, 0, f.Length - 1) : -1;
            this.onHit = onHit;
            hitFired = false;
            sr.sprite = f[0];
        }

        /// <summary>按时间推进帧索引；单次播完回落循环帧组（无回落则停末帧）</summary>
        private void Update()
        {
            if (sr == null || frames == null || frames.Length == 0) return;
            t += Time.deltaTime;
            int idx = Mathf.FloorToInt(t * fps);
            // 出手帧回调：到达出手帧触发一次；单次播完仍未到达则补触发，保证伤害必定结算
            if (once && !hitFired && hitIndex >= 0 && (idx >= hitIndex || idx >= frames.Length))
            {
                hitFired = true;
                onHit.Invoke();
            }
            if (idx >= frames.Length)
            {
                if (!once)
                {
                    idx %= frames.Length; // 循环取模
                }
                else
                {
                    once = false;
                    if (fallback != null && fallback.Length > 0)
                    {
                        frames = fallback; // 回落待机循环
                        t = 0f;
                        idx = 0;
                    }
                    else
                    {
                        idx = frames.Length - 1; // 无回落：停在末帧
                        t = idx / fps;
                    }
                }
            }
            if (sr.sprite != frames[idx]) sr.sprite = frames[idx];
        }
    }
}
