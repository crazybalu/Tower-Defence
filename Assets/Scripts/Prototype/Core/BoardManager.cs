using System.Collections.Generic;
using UnityEngine;

namespace Prototype
{
    /// <summary>
    /// 棋盘管理器：8×5 横屏逻辑布点坐标系（不再渲染格子），双入口汇合样条路径 + 12 阵眼（策划案 §4.1）。
    /// 上方左右两座界隙门各出一条支路，中段汇合后直通下方祭坛（防守点）；
    /// 控制点按背景画中路像素位置换算，Catmull-Rom 采样为密集路点（SamplePath(branch)）；
    /// 阵眼按 index 索引，视觉为「石台 + 鎏金呼吸环」，空阵眼呼吸发光引导建造（§4.4）。
    /// </summary>
    public class BoardManager : MonoBehaviour
    {
        public static BoardManager Instance { get; private set; }

        [Header("由场景搭建器赋值")]
        public Sprite nodePlatform; // 阵眼石台贴图

        // ---- 路径控制点（横屏布点坐标 col-row；按 bgwide_v2 画中路像素位置换算）----
        // 左支路：左上界隙门内 → 台阶底 → 斜路中段 → 汇合点 → 中路 → 下方祭坛
        private static readonly Vector2[] PathControlLeft =
        {
            new Vector2(-1.03f, -0.14f), // 左上界隙门内（出生路点）
            new Vector2(-0.06f, 1.07f),  // 左台阶底
            new Vector2(1.26f, 1.93f),   // 左斜路中段
            new Vector2(3.5f, 2.96f),    // 汇合点
            new Vector2(3.5f, 3.4f),     // 中路中段
            new Vector2(3.5f, 3.6f),     // 下方祭坛（城门前广场，防守点）
        };

        // 右支路：与左支路镜像，汇合点之后共用同一段中路
        private static readonly Vector2[] PathControlRight =
        {
            new Vector2(8.03f, -0.14f),  // 右上界隙门内（出生路点）
            new Vector2(7.06f, 1.07f),   // 右台阶底
            new Vector2(5.74f, 1.93f),   // 右斜路中段
            new Vector2(3.5f, 2.96f),    // 汇合点
            new Vector2(3.5f, 3.4f),     // 中路中段
            new Vector2(3.5f, 3.6f),     // 下方祭坛（城门前广场，防守点）
        };

        // ---- 阵眼 12 个（横屏布点坐标；贴路两侧，到道路中心线 ≥ NodeRoadMinDist）----
        private static readonly Vector2[] NodePoints =
        {
            new Vector2(0.3f, 0.5f),   // 左斜路上侧·近门
            new Vector2(1.6f, 1.25f),  // 左斜路上侧·中段
            new Vector2(0.9f, 2.35f),  // 左斜路下侧·近门
            new Vector2(2.0f, 3.0f),   // 左斜路下侧·近汇合
            new Vector2(2.7f, 3.6f),   // 中路左侧
            new Vector2(1.9f, 0.4f),   // 左上场坪
            new Vector2(6.7f, 0.5f),   // 右斜路上侧·近门
            new Vector2(5.4f, 1.25f),  // 右斜路上侧·中段
            new Vector2(6.1f, 2.35f),  // 右斜路下侧·近门
            new Vector2(5.0f, 3.0f),   // 右斜路下侧·近汇合
            new Vector2(4.3f, 3.6f),   // 中路右侧
            new Vector2(5.1f, 0.4f),   // 右上场坪
        };

        private Vector3[] waypointsLeft;  // 左支路样条路点（含共用中路）
        private Vector3[] waypointsRight; // 右支路样条路点（含共用中路）
        private Vector3[] nodePositions;  // 阵眼世界坐标
        private SpriteRenderer[] nodeRings;
        private readonly SpiritBeast[] nodeBeasts = new SpiritBeast[NodePoints.Length];
        private int highlightedIndex = -1; // 悬停高亮中的阵眼（跳过呼吸）
        private SpriteRenderer rangeRing;  // 射程指示环

        /// <summary>已建造灵兽列表（供索敌遍历复用，避免每帧分配）</summary>
        public readonly List<SpiritBeast> Beasts = new List<SpiritBeast>();

        private static readonly Color NodeColor = new Color(1f, 0.85f, 0.4f); // 鎏金

        private void Awake()
        {
            Instance = this;
            EnsureLayout();
        }

        /// <summary>布点坐标 → 世界坐标（col 0..7 → x -3.5..3.5；row 0..4 → y 2..-2）</summary>
        public static Vector3 CellToWorld(float col, float row)
        {
            return new Vector3(col - (Balance.Cols - 1) * 0.5f, (Balance.Rows - 1) * 0.5f - row, 0f);
        }

        /// <summary>懒构建双支路采样与阵眼坐标（Awake 与编辑器 Gizmos 共用）</summary>
        private void EnsureLayout()
        {
            if (waypointsLeft == null) waypointsLeft = SamplePath(0);
            if (waypointsRight == null) waypointsRight = SamplePath(1);
            if (nodePositions == null)
            {
                nodePositions = new Vector3[NodePoints.Length];
                for (int i = 0; i < NodePoints.Length; i++)
                    nodePositions[i] = CellToWorld(NodePoints[i].x, NodePoints[i].y);
            }
        }

        /// <summary>Catmull-Rom 样条采样：每段 PathSamplesPerSegment 点，末段补终点。
        /// branch 0=左支路 / 1=右支路；公开静态供编辑器校准与 Gizmos 共用。</summary>
        public static Vector3[] SamplePath(int branch)
        {
            Vector2[] ctrl = branch == 0 ? PathControlLeft : PathControlRight;
            int n = ctrl.Length;
            int samples = Balance.PathSamplesPerSegment;
            var list = new List<Vector3>((n - 1) * samples + 1);
            for (int i = 0; i < n - 1; i++)
            {
                Vector2 p0 = ctrl[Mathf.Max(i - 1, 0)];
                Vector2 p1 = ctrl[i];
                Vector2 p2 = ctrl[i + 1];
                Vector2 p3 = ctrl[Mathf.Min(i + 2, n - 1)];
                for (int s = 0; s < samples; s++)
                {
                    float t = s / (float)samples;
                    list.Add(CellToWorld(Catmull(p0.x, p1.x, p2.x, p3.x, t),
                                         Catmull(p0.y, p1.y, p2.y, p3.y, t)));
                }
            }
            list.Add(CellToWorld(ctrl[n - 1].x, ctrl[n - 1].y));
            return list.ToArray();
        }

        /// <summary>祭坛（防守点）世界坐标：双支路共用终点（城门前广场）</summary>
        public static Vector3 AltarWorld => CellToWorld(3.5f, 3.6f);

        /// <summary>神兽出生/重生驻守点（祭坛右侧场坪，避开阵眼拾取半径）</summary>
        public static Vector3 AltarSide => CellToWorld(5.0f, 3.9f);

        /// <summary>Catmull-Rom 插值基函数</summary>
        private static float Catmull(float a, float b, float c, float d, float t)
        {
            float t2 = t * t, t3 = t2 * t;
            return 0.5f * (2f * b + (-a + c) * t + (2f * a - 5f * b + 4f * c - d) * t2 + (-a + 3f * b - 3f * c + d) * t3);
        }

        /// <summary>生成阵眼视觉（石台+呼吸环+点击碰撞盒），并校验布点距离</summary>
        private void Start()
        {
            nodeRings = new SpriteRenderer[NodePoints.Length];
            for (int i = 0; i < NodePoints.Length; i++)
            {
                var go = new GameObject("Node" + i);
                go.transform.position = nodePositions[i];

                // 鎏金呼吸环（空阵眼建造引导）
                var ring = go.AddComponent<SpriteRenderer>();
                ring.sprite = PrototypeAssets.Ring;
                ring.color = NodeColor;
                ring.sortingOrder = 2;
                ring.transform.localScale = Vector3.one * Balance.NodeRingScale;
                nodeRings[i] = ring;

                var hit = go.AddComponent<NodeHit>();
                hit.index = i;
                var col = go.AddComponent<BoxCollider2D>();
                col.size = Vector2.one * 0.9f;

                // 石台子对象（与呼吸环分层）
                if (nodePlatform != null)
                {
                    var pgo = new GameObject("Platform");
                    pgo.transform.SetParent(go.transform, false);
                    var psr = pgo.AddComponent<SpriteRenderer>();
                    psr.sprite = nodePlatform;
                    psr.sortingOrder = 1;
                    psr.transform.localScale = Vector3.one * Balance.NodePlatformScale;
                }
            }

#if UNITY_EDITOR
            LogLayoutCheck();
#endif
        }

#if UNITY_EDITOR
        /// <summary>编辑器校验：双支路总长 + 各阵眼到两条道路中心线最小距离（须 ≥ NodeRoadMinDist）</summary>
        private void LogLayoutCheck()
        {
            for (int b = 0; b < 2; b++)
            {
                Vector3[] wp = b == 0 ? waypointsLeft : waypointsRight;
                float len = 0f;
                for (int i = 0; i < wp.Length - 1; i++) len += Vector3.Distance(wp[i], wp[i + 1]);
                Debug.Log($"[Board] 支路{b} 样条总长 {len:F2} 世界单位，路点 {wp.Length} 个");
            }
            for (int i = 0; i < nodePositions.Length; i++)
            {
                float min = float.MaxValue;
                // 两条支路都要校验（汇合后中路为共用段）
                for (int b = 0; b < 2; b++)
                {
                    Vector3[] wp = b == 0 ? waypointsLeft : waypointsRight;
                    for (int j = 0; j < wp.Length - 1; j++)
                        min = Mathf.Min(min, PointSegDist(nodePositions[i], wp[j], wp[j + 1]));
                }
                if (min < Balance.NodeRoadMinDist)
                    Debug.LogWarning($"[Board] 阵眼{i} 距道路 {min:F2} < {Balance.NodeRoadMinDist}，需调整布点");
            }
        }

        /// <summary>点到线段最短距离</summary>
        private static float PointSegDist(Vector3 p, Vector3 a, Vector3 b)
        {
            Vector3 ab = b - a;
            float t = Mathf.Clamp01(Vector3.Dot(p - a, ab) / ab.sqrMagnitude);
            return Vector3.Distance(p, a + ab * t);
        }

        /// <summary>编辑器 Gizmos：双支路折线 + 阵眼球，用于与背景画中路描点校准</summary>
        private void OnDrawGizmos()
        {
            EnsureLayout();
            Gizmos.color = Color.yellow;
            for (int i = 0; i < waypointsLeft.Length - 1; i++) Gizmos.DrawLine(waypointsLeft[i], waypointsLeft[i + 1]);
            Gizmos.color = Color.green;
            for (int i = 0; i < waypointsRight.Length - 1; i++) Gizmos.DrawLine(waypointsRight[i], waypointsRight[i + 1]);
            Gizmos.color = Color.cyan;
            for (int i = 0; i < nodePositions.Length; i++) Gizmos.DrawWireSphere(nodePositions[i], 0.3f);
        }
#endif

        /// <summary>空阵眼呼吸发光；被高亮/已占用阵眼跳过呼吸</summary>
        private void Update()
        {
            float breath = Mathf.Lerp(0.35f, 0.9f, (Mathf.Sin(Time.time * Balance.NodeBreathSpeed) + 1f) * 0.5f);
            for (int i = 0; i < nodeRings.Length; i++)
            {
                if (i == highlightedIndex) continue; // 悬停高亮优先
                if (nodeBeasts[i] != null)
                {
                    nodeRings[i].color = new Color(NodeColor.r, NodeColor.g, NodeColor.b, 0.12f);
                }
                else
                {
                    nodeRings[i].color = new Color(NodeColor.r, NodeColor.g, NodeColor.b, breath);
                }
            }
        }

        // ---- 路径查询（Enemy 行进用；branch 0=左 / 1=右）----
        public int WaypointCount(int branch) => branch == 0 ? waypointsLeft.Length : waypointsRight.Length;
        public Vector3 GetWaypoint(int branch, int i) => branch == 0 ? waypointsLeft[i] : waypointsRight[i];

        // ---- 阵眼查询（index 索引）----
        public int NodeCount => NodePoints.Length;
        public Vector3 GetNodePosition(int index) => nodePositions[index];
        public bool IsNodeEmpty(int index) => nodeBeasts[index] == null;
        public SpiritBeast GetBeastAt(int index) => nodeBeasts[index];

        /// <summary>世界坐标拾取最近阵眼（半径 NodePickRadius 内）</summary>
        public bool TryGetNodeFromWorld(Vector3 world, out int index)
        {
            index = -1;
            float best = Balance.NodePickRadius * Balance.NodePickRadius;
            for (int i = 0; i < nodePositions.Length; i++)
            {
                float d = (nodePositions[i] - world).sqrMagnitude;
                if (d <= best) { best = d; index = i; }
            }
            return index >= 0;
        }

        /// <summary>建造落位</summary>
        public void PlaceBeast(SpiritBeast beast, int index)
        {
            nodeBeasts[index] = beast;
            Beasts.Add(beast);
        }

        /// <summary>拆除离位</summary>
        public void RemoveBeast(SpiritBeast beast)
        {
            nodeBeasts[beast.NodeIndex] = null;
            Beasts.Remove(beast);
        }

        /// <summary>悬停高亮阵眼环（可建绿/不可建红）</summary>
        public void HighlightNode(int index, Color color)
        {
            highlightedIndex = index;
            nodeRings[index].color = color;
        }

        /// <summary>清除高亮（下一帧恢复呼吸）</summary>
        public void ClearHighlight()
        {
            highlightedIndex = -1;
        }

        /// <summary>射程指示环：ring 贴图亮环位于半径 RingSpriteRadius 处，按目标半径换算缩放（元素色）</summary>
        public void ShowRange(Vector3 center, float radius, Color color)
        {
            if (rangeRing == null)
            {
                var go = new GameObject("RangeRing");
                rangeRing = go.AddComponent<SpriteRenderer>();
                rangeRing.sprite = PrototypeAssets.Ring;
                rangeRing.sortingOrder = 3;
            }
            rangeRing.transform.position = center;
            rangeRing.transform.localScale = Vector3.one * (radius / Balance.RingSpriteRadius);
            rangeRing.color = new Color(color.r, color.g, color.b, 0.35f);
            rangeRing.gameObject.SetActive(true);
        }

        public void HideRange()
        {
            if (rangeRing != null) rangeRing.gameObject.SetActive(false);
        }

        /// <summary>世界坐标是否在棋盘范围内</summary>
        public bool Contains(Vector3 world)
        {
            return Mathf.Abs(world.x) <= Balance.Cols * 0.5f && Mathf.Abs(world.y) <= Balance.Rows * 0.5f;
        }
    }

    /// <summary>阵眼点击命中组件（携带 index，供 BuildBar 分发）</summary>
    public class NodeHit : MonoBehaviour
    {
        public int index;
    }
}
