using System.Collections;
using UnityEngine;

namespace Prototype
{
    /// <summary>
    /// 伤害飘字：上飘 + 淡出。灰盒用 TextMesh（英文/数字），正式版换 TMP+中文字体。
    /// </summary>
    public static class FloatingText
    {
        /// <summary>在指定位置生成一条飘字（颜色按五行克制规则传入）</summary>
        public static void Show(Vector3 pos, string text, Color color)
        {
            var go = new GameObject("FloatText");
            go.transform.position = pos;
            var tm = go.AddComponent<TextMesh>();
            tm.text = text;
            tm.fontSize = 40;
            tm.characterSize = 0.11f;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.color = color;
            PrototypeAssets.ApplyFont(tm);
            var mr = go.GetComponent<MeshRenderer>();
            mr.sortingOrder = 25;

            // 灰盒无对象池，直接协程销毁（由 Runner 挂载驱动）
            var runner = new GameObject("__FloatRoutine");
            runner.AddComponent<FloatRunner>().StartCoroutine(Run(go.transform, tm, runner));
        }

        /// <summary>飘字动画协程：0.7 秒内上飘并淡出</summary>
        private static IEnumerator Run(Transform t, TextMesh tm, GameObject runner)
        {
            float elapsed = 0f;
            Vector3 start = t.position;
            while (elapsed < 0.7f)
            {
                elapsed += Time.deltaTime;
                t.position = start + Vector3.up * (elapsed * 0.9f);
                tm.color = new Color(tm.color.r, tm.color.g, tm.color.b, 1f - elapsed / 0.7f);
                yield return null;
            }
            Object.Destroy(t.gameObject);
            Object.Destroy(runner);
        }

        /// <summary>协程载体（静态类无法 Start 协程）</summary>
        private class FloatRunner : MonoBehaviour { }
    }

    /// <summary>
    /// 简易特效工厂：升级脉冲、AOE 冲击环、移动落点标记（灰盒用 Circle/Ring 贴图 + 缩放淡出）。
    /// </summary>
    public static class EffectFactory
    {
        /// <summary>升级脉冲（白圈扩散；亦用于神兽阵亡/重生）</summary>
        public static void UpgradePulse(Vector3 pos)
        {
            Spawn(PrototypeAssets.Ring, pos, Color.white, 0.4f, 1.6f);
        }

        /// <summary>神兽移动指令落点标记（金色环落定）</summary>
        public static void MoveMarker(Vector3 pos)
        {
            Spawn(PrototypeAssets.Ring, pos, new Color(1f, 0.82f, 0.35f), 0.5f, 0.8f);
        }

        /// <summary>荡魔 AOE 冲击环（元素色）</summary>
        public static void SweepRing(Vector3 pos, Element element)
        {
            Spawn(PrototypeAssets.Ring, pos, ElementUtil.GetColor(element), 0.35f, 2.4f);
        }

        /// <summary>通用环特效：scale up + fade out</summary>
        private static void Spawn(Sprite sprite, Vector3 pos, Color color, float duration, float endScale)
        {
            var go = new GameObject("Effect");
            go.transform.position = pos;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = color;
            sr.sortingOrder = 20;
            var runner = go.AddComponent<EffectRunner>();
            runner.Run(duration, endScale);
        }

        /// <summary>特效动画载体</summary>
        private class EffectRunner : MonoBehaviour
        {
            private float duration;
            private float endScale;
            private SpriteRenderer sr;
            private float elapsed;

            /// <summary>启动扩散淡出动画</summary>
            public void Run(float d, float targetScale)
            {
                duration = d;
                endScale = targetScale;
                sr = GetComponent<SpriteRenderer>();
                transform.localScale = Vector3.one * 0.3f;
            }

            private void Update()
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                transform.localScale = Vector3.one * Mathf.Lerp(0.3f, endScale, t);
                sr.color = new Color(sr.color.r, sr.color.g, sr.color.b, 1f - t);
                if (t >= 1f) Destroy(gameObject);
            }
        }
    }
}
