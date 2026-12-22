using System.IO;
using Prototype;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace PrototypeEditor
{
    /// <summary>
    /// 灰盒原型场景搭建器：
    /// 1) 烘焙程序化基础贴图（圆/环/白底）；
    /// 2) seedream 白底 JPG → 透明 PNG（单图裁边 / 四帧精灵图全格切帧）；
    /// 3) 横屏背景烘焙：画中含路原图拉伸到世界矩形，路径控制点按画中路像素换算保证重合；
    /// 4) 搭建 Prototype 横屏场景（相机/背景/管理器/建造栏/祭坛/界隙）并保存。
    /// </summary>
    public static class PrototypeSceneBuilder
    {
        private const string ArtDir = "Assets/Art/Prototype";
        private const string RawDir = "Assets/Art/Prototype/Raw";
        private const string AudioDir = "Assets/Audio";
        private const string ScenePath = "Assets/Scenes/Prototype.unity";

        [MenuItem("Prototype/Build Scene")]
        public static void Build()
        {
            // 防止丢弃用户未保存的当前场景
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            EnsureFolders();
            BuildScene();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[PrototypeSceneBuilder] Scene built: " + ScenePath);
        }

        /// <summary>确保输出目录存在</summary>
        private static void EnsureFolders()
        {
            if (!Directory.Exists(RawDir)) Directory.CreateDirectory(RawDir);
            AssetDatabase.Refresh();
        }

        // ---------------- 场景搭建 ----------------

        /// <summary>搭建场景：加载贴图 → 相机/背景/地图 + 各管理器 + 装饰 → 保存</summary>
        private static void BuildScene()
        {
            // 基础贴图（幂等：存在则复用）
            Sprite circle = BakeCircle("circle");
            Sprite ring = BakeRing("ring");
            Sprite white = Bake("white", 64, 64, (ax, ay) => 1f); // 漏怪红闪全屏底图

            // seedream 白底单图转透明（UI 图标 / 祭坛 / 界隙 / 面板 / 石台）
            Sprite mushu = ConvertSeedream("mushu");
            Sprite qingniao = ConvertSeedream("qingniao");
            Sprite pixiu = ConvertSeedream("pixiu");
            Sprite huoxi = ConvertSeedream("huoxi");
            Sprite bifang = ConvertSeedream("bifang");
            Sprite chiru = ConvertSeedream("chiru");
            Sprite xuanwu = ConvertSeedream("xuanwu");
            Sprite yao = ConvertSeedream("yao");
            Sprite yaojing = ConvertSeedream("yaojing");
            Sprite yaowang = ConvertSeedream("yaowang");
            Sprite altar = ConvertSeedream("altar");
            Sprite rift = ConvertSeedream("rift");
            Sprite panel = ConvertSeedream("panel");
            Sprite uibutton = ConvertSeedream("uibutton");
            Sprite uislot = ConvertSeedream("uislot");
            Sprite nodeplatform = ConvertSeedream("nodeplatform");

            // 不透明横屏背景：画中含双入口石板路，控制点按像素换算与运行时样条重合
            Sprite bg = BakeBackground(out Color bgColor);

            // 任一关键素材缺失则中止
            if (mushu == null || qingniao == null || pixiu == null || huoxi == null || bifang == null
                || chiru == null || xuanwu == null || yao == null || yaojing == null || yaowang == null
                || altar == null || rift == null || panel == null || bg == null
                || uibutton == null || uislot == null || nodeplatform == null)
            {
                Debug.LogError("[PrototypeSceneBuilder] Missing seedream raw assets in " + RawDir);
                return;
            }

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // 相机：正交，清屏色取背景四角均值（视野超出背景时与背景边缘无缝衔接）
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 3f; // 横屏视野 10.67×6：棋盘+背景铺满画面，提升地图利用率（策划案 §11.2 / §12.3）
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = bgColor;
            cam.transform.position = new Vector3(0f, 0f, -10f);
            camGo.AddComponent<AudioListener>();

            // 全屏横屏背景：bounds 即世界矩形 14.2×8，scale=1 保证烘焙路带与运行时路径重合
            MakeSpriteObject("Background", bg, Vector3.zero, Vector3.one, -10);

            // 底栏背板：祥云面板横向拉伸（神兽区 + 建造栏 + 灵力条 + 提示）
            var dockPanelGo = new GameObject("DockPanel");
            dockPanelGo.transform.position = new Vector3(0f, -2.6f, 0f);
            dockPanelGo.transform.localScale = new Vector3(10.7f, 0.8f, 1f);
            var dpSr = dockPanelGo.AddComponent<SpriteRenderer>();
            dpSr.sprite = panel;
            dpSr.sortingOrder = 4;
            dpSr.color = new Color(0.18f, 0.23f, 0.28f, 0.78f);

            // 资产引用中心（所有运行时脚本从这里取贴图与帧组）
            var assetsGo = new GameObject("PrototypeAssets");
            var assets = assetsGo.AddComponent<PrototypeAssets>();
            assets.circle = circle;
            assets.ring = ring;
            assets.mushu = mushu;
            assets.qingniao = qingniao;
            assets.pixiu = pixiu;
            assets.huoxi = huoxi;
            assets.bifang = bifang;
            assets.chiru = chiru;
            assets.xuanwu = xuanwu;
            assets.yao = yao;
            assets.yaojing = yaojing;
            assets.yaowang = yaowang;
            assets.altar = altar;
            assets.rift = rift;
            assets.bg = bg;
            assets.panel = panel;
            assets.nodePlatform = nodeplatform;
            assets.font = AssetDatabase.LoadAssetAtPath<Font>(ArtDir + "/Font/NotoSansSC.ttf");

            // 角色动画帧组：行走组 idle 单帧静立 + walk 双帧；固定组 idle 双帧悬停、无 walk
            assets.mushuFrames = MakeFrames(ConvertSheet("mushu"), true);
            assets.pixiuFrames = MakeFrames(ConvertSheet("pixiu"), true);
            assets.xuanwuFrames = MakeXuanwuFrames();
            assets.huoxiFrames = MakeFrames(ConvertSheet("huoxi"), false);
            assets.qingniaoFrames = MakeFrames(ConvertSheet("qingniao"), false);
            assets.bifangFrames = MakeFrames(ConvertSheet("bifang"), false);
            assets.chiruFrames = MakeFrames(ConvertSheet("chiru"), false);
            assets.yaoFrames = MakeFrames(ConvertSheet("yao"), true);
            assets.yaojingFrames = MakeFrames(ConvertSheet("yaojing"), true);
            assets.yaowangFrames = MakeFrames(ConvertSheet("yaowang"), true);

            // 棋盘（运行时 Start 自建阵眼石台+呼吸环，不再渲染格子）
            var boardGo = new GameObject("Board");
            var board = boardGo.AddComponent<BoardManager>();
            board.nodePlatform = nodeplatform;

            // 管理器三件套
            var mgrGo = new GameObject("Managers");
            var gm = mgrGo.AddComponent<GameManager>();
            AssignSprite(gm, "buttonSprite", uibutton);
            AssignSprite(gm, "panelSprite", panel);
            AssignSprite(gm, "flashSprite", white);
            mgrGo.AddComponent<WaveManager>();
            mgrGo.AddComponent<EconomyManager>();

            // 音频总控（独立对象）：BGM/SFX 数组顺序与 AudioManager 枚举严格一致（策划案 §11.3）
            var audioGo = new GameObject("AudioManager");
            var audio = audioGo.AddComponent<AudioManager>();
            AssignClips(audio, "bgmClips", new[]
            {
                AudioDir + "/Bgm/bgm_battle.wav", AudioDir + "/Bgm/bgm_boss.wav",
                AudioDir + "/Bgm/bgm_victory.wav", AudioDir + "/Bgm/bgm_defeat.wav"
            });
            AssignClips(audio, "sfxClips", new[]
            {
                AudioDir + "/Sfx/sfx_build.wav", AudioDir + "/Sfx/sfx_upgrade.wav",
                AudioDir + "/Sfx/sfx_demolish.wav", AudioDir + "/Sfx/sfx_deny.wav",
                AudioDir + "/Sfx/sfx_attack_ranged.wav", AudioDir + "/Sfx/sfx_attack_melee.wav",
                AudioDir + "/Sfx/sfx_hit.wav", AudioDir + "/Sfx/sfx_counter.wav",
                AudioDir + "/Sfx/sfx_enemy_die.wav", AudioDir + "/Sfx/sfx_leak.wav",
                AudioDir + "/Sfx/sfx_wave_start.wav", AudioDir + "/Sfx/sfx_boss_wave.wav",
                AudioDir + "/Sfx/sfx_hero_skill.wav", AudioDir + "/Sfx/sfx_hero_down.wav",
                AudioDir + "/Sfx/sfx_hero_respawn.wav", AudioDir + "/Sfx/sfx_click.wav",
                AudioDir + "/Sfx/sfx_select.wav"
            });

            // 建造栏（含神兽技能键、灵力条与全局点击分发）
            var dockGo = new GameObject("BuildBar");
            var dock = dockGo.AddComponent<BuildBar>();
            AssignSprite(dock, "slotSprite", uislot);
            AssignSprite(dock, "buttonSprite", uibutton);

            // 祭坛（双支路汇合终点，下方城门防守点前）
            MakeSpriteObject("Altar", altar, BoardManager.AltarWorld, Vector3.one * 0.6f, 3);
            // 界隙门 ×2（上方左右入口，与背景山门重合）
            MakeSpriteObject("RiftLeft", rift, BoardManager.CellToWorld(-1.03f, -0.14f), new Vector3(0.5f, 0.65f, 1f), 3);
            MakeSpriteObject("RiftRight", rift, BoardManager.CellToWorld(8.03f, -0.14f), new Vector3(0.5f, 0.65f, 1f), 3);

            EditorSceneManager.SaveScene(scene, ScenePath);
        }

        /// <summary>创建纯视觉 Sprite 对象</summary>
        private static void MakeSpriteObject(string name, Sprite sprite, Vector3 pos, Vector3 scale, int order)
        {
            var go = new GameObject(name);
            go.transform.position = pos;
            go.transform.localScale = scale;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = order;
        }

        /// <summary>通过 SerializedObject 给私有 [SerializeField] 字段赋贴图引用</summary>
        private static void AssignSprite(Object target, string fieldName, Sprite sprite)
        {
            var so = new SerializedObject(target);
            so.FindProperty(fieldName).objectReferenceValue = sprite;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>按资源路径批量加载音频并赋给目标组件的 [SerializeField] 数组字段（缺失时记录警告）</summary>
        private static void AssignClips(Object target, string fieldName, string[] assetPaths)
        {
            var so = new SerializedObject(target);
            var prop = so.FindProperty(fieldName);
            if (prop == null) { Debug.LogWarning("[PrototypeSceneBuilder] Missing audio field: " + fieldName); return; }
            prop.arraySize = assetPaths.Length;
            for (int i = 0; i < assetPaths.Length; i++)
            {
                var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(assetPaths[i]);
                if (clip == null) Debug.LogWarning("[PrototypeSceneBuilder] Missing audio clip: " + assetPaths[i]);
                prop.GetArrayElementAtIndex(i).objectReferenceValue = clip;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>由四帧切片构建帧组：行走组 idle={f0}/walk={f0,f1}；固定组 idle={f0,f1}/walk=null；attack={f2,f3}</summary>
        private static BeastFrames MakeFrames(Sprite[] f, bool walking)
        {
            if (f == null) return null;
            return new BeastFrames
            {
                idle = walking ? new[] { f[0] } : new[] { f[0], f[1] },
                walk = walking ? new[] { f[0], f[1] } : null,
                attack = new[] { f[2], f[3] }
            };
        }

        /// <summary>
        /// 玄武精细帧组：四帧走路循环 + 四帧攻击序列（两张 2×2 精灵表）。
        /// 攻击表每帧带细边框，SliceSheet 以边缘清除带去除。
        /// </summary>
        private static BeastFrames MakeXuanwuFrames()
        {
            var walk = SliceSheet(RawDir + "/xuanwu_walk_sheet.jpg", "xuanwu_walk", 0f);
            var attack = SliceSheet(RawDir + "/xuanwu_attack_sheet.jpg", "xuanwu_attack", 0.03f);
            if (walk == null || attack == null) return null;
            return new BeastFrames
            {
                idle = new[] { walk[0] },
                walk = walk,
                attack = attack
            };
        }

        // ---------------- 程序化贴图烘焙 ----------------

        /// <summary>烘焙通用贴图（存在即复用，返回导入后的 Sprite）</summary>
        private static Sprite Bake(string name, int w, int h, System.Func<float, float, float> alpha)
        {
            string path = ArtDir + "/" + name + ".png";
            if (!File.Exists(path))
            {
                var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
                var px = new Color[w * h];
                for (int y = 0; y < h; y++)
                {
                    for (int x = 0; x < w; x++)
                    {
                        float u = (x + 0.5f) / w * 2f - 1f;
                        float v = (y + 0.5f) / h * 2f - 1f;
                        px[y * w + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(alpha(Mathf.Abs(u), Mathf.Abs(v))));
                    }
                }
                tex.SetPixels(px);
                tex.Apply();
                File.WriteAllBytes(path, tex.EncodeToPNG());
            }
            return ImportSprite(path, 64, 64);
        }

        /// <summary>实心圆（弹道/光环/血条）</summary>
        private static Sprite BakeCircle(string name)
        {
            return Bake(name, 64, 64, (ax, ay) =>
            {
                float d = Mathf.Sqrt(ax * ax + ay * ay);
                return (1f - d) * 12f;
            });
        }

        /// <summary>圆环（特效/阵眼/射程指示）</summary>
        private static Sprite BakeRing(string name)
        {
            return Bake(name, 64, 64, (ax, ay) =>
            {
                float d = Mathf.Sqrt(ax * ax + ay * ay);
                return (0.14f - Mathf.Abs(d - 0.72f)) * 10f;
            });
        }

        // ---------------- seedream 素材转换 ----------------

        /// <summary>白底 JPG → 透明 PNG → 导入 Sprite（裁边补正方形，存在 PNG 则复用）</summary>
        private static Sprite ConvertSeedream(string name)
        {
            string src = RawDir + "/" + name + ".jpg";
            string dst = ArtDir + "/" + name + ".png";
            if (!File.Exists(src)) return null;
            if (!File.Exists(dst))
            {
                var tex = new Texture2D(2, 2);
                if (!tex.LoadImage(File.ReadAllBytes(src))) return null;

                int w = tex.width, h = tex.height;
                var px = tex.GetPixels();
                Color bg = (px[0] + px[w - 1] + px[(h - 1) * w] + px[h * w - 1]) * 0.25f;

                // 与背景色的最大分量差决定 alpha（软阈值抗锯齿）
                for (int i = 0; i < px.Length; i++)
                {
                    float d = Mathf.Max(Mathf.Abs(px[i].r - bg.r),
                                Mathf.Max(Mathf.Abs(px[i].g - bg.g),
                                          Mathf.Abs(px[i].b - bg.b)));
                    px[i].a = d < 0.03f ? 0f : d < 0.15f ? (d - 0.03f) / 0.12f : 1f;
                }

                // 自动裁白边 + 补边成正方形（主体居中，bounds≈1×1）
                int minX = w, minY = h, maxX = -1, maxY = -1;
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                        if (px[y * w + x].a > 0.05f)
                        {
                            if (x < minX) minX = x;
                            if (x > maxX) maxX = x;
                            if (y < minY) minY = y;
                            if (y > maxY) maxY = y;
                        }
                if (maxX < 0) return null;
                int cw = maxX - minX + 1, ch = maxY - minY + 1;
                int side = Mathf.Max(cw, ch);
                var square = new Color[side * side];
                int ox = (side - cw) / 2, oy = (side - ch) / 2;
                for (int y = 0; y < ch; y++)
                    for (int x = 0; x < cw; x++)
                        square[(oy + y) * side + (ox + x)] = px[(minY + y) * w + (minX + x)];
                var outTex = new Texture2D(side, side, TextureFormat.RGBA32, false);
                outTex.SetPixels(square);
                outTex.Apply();
                File.WriteAllBytes(dst, outTex.EncodeToPNG());
                Object.DestroyImmediate(outTex);
            }
            var dim = new Texture2D(2, 2);
            dim.LoadImage(File.ReadAllBytes(dst));
            int pw = dim.width;
            Object.DestroyImmediate(dim);
            return ImportSprite(dst, 512, pw);
        }

        /// <summary>
        /// 四帧精灵图（正方形 2×2）→ 去白底 → 全格切 4 帧（不裁边，保持帧间对齐）。
        /// 帧序：f0 左上（走/待机A）、f1 右上（走/待机B）、f2 左下（攻击前摇）、f3 右下（攻击出手）。
        /// 输出统一 512²、PPU=512 → 每帧世界尺寸 1×1，实体侧再按 FrameScale 放大补偿主体占比。
        /// </summary>
        private static Sprite[] ConvertSheet(string name)
        {
            return SliceSheet(RawDir + "/" + name + "_sheet.jpg", name, 0f);
        }

        /// <summary>
        /// 2×2 白底精灵表切 4 帧透明 PNG（存在缓存则复用）。
        /// edgeMargin 为格宽比例的边缘清除带，用于去除表内每帧细边框（0=不清除）。
        /// </summary>
        private static Sprite[] SliceSheet(string src, string outPrefix, float edgeMargin)
        {
            if (!File.Exists(src)) return null;
            string dst0 = ArtDir + "/" + outPrefix + "_f0.png";
            if (!File.Exists(dst0))
            {
                var tex = new Texture2D(2, 2);
                if (!tex.LoadImage(File.ReadAllBytes(src))) return null;
                int w = tex.width, h = tex.height;
                var px = tex.GetPixels();
                // 四角采样白底，软阈值去背
                Color bgc = (px[0] + px[w - 1] + px[(h - 1) * w] + px[h * w - 1]) * 0.25f;
                for (int i = 0; i < px.Length; i++)
                {
                    float d = Mathf.Max(Mathf.Abs(px[i].r - bgc.r),
                                Mathf.Max(Mathf.Abs(px[i].g - bgc.g), Mathf.Abs(px[i].b - bgc.b)));
                    px[i].a = d < 0.03f ? 0f : d < 0.15f ? (d - 0.03f) / 0.12f : 1f;
                }

                int cw = w / 2, ch = h / 2;
                int margin = Mathf.RoundToInt(cw * edgeMargin);
                // 纹理 y=0 在底部：上半行 qy=ch，下半行 qy=0
                for (int q = 0; q < 4; q++)
                {
                    int qx = (q % 2) * cw;
                    int qy = q < 2 ? ch : 0;
                    var cell = new Color[cw * ch];
                    for (int y = 0; y < ch; y++)
                        for (int x = 0; x < cw; x++)
                        {
                            var c = px[(qy + y) * w + (qx + x)];
                            // 边缘清除带：去除精灵表细边框（顺带清掉贴边杂点）
                            if (margin > 0 && (x < margin || x >= cw - margin || y < margin || y >= ch - margin)) c.a = 0f;
                            cell[y * cw + x] = c;
                        }
                    // 大格双线性降采样到 512，与导入 maxSize 一致，保证 PPU 口径唯一
                    if (cw != 512 || ch != 512) cell = Downsample(cell, cw, ch, 512);
                    var outTex = new Texture2D(512, 512, TextureFormat.RGBA32, false);
                    outTex.SetPixels(cell);
                    outTex.Apply();
                    File.WriteAllBytes(ArtDir + "/" + outPrefix + "_f" + q + ".png", outTex.EncodeToPNG());
                    Object.DestroyImmediate(outTex);
                }
                Object.DestroyImmediate(tex);
            }

            var sprites = new Sprite[4];
            for (int q = 0; q < 4; q++)
            {
                string path = ArtDir + "/" + outPrefix + "_f" + q + ".png";
                sprites[q] = ImportSprite(path, 512, 512f);
            }
            return sprites;
        }

        /// <summary>像素块双线性降采样到目标边长（正方形）</summary>
        private static Color[] Downsample(Color[] src, int sw, int sh, int dst)
        {
            var outPx = new Color[dst * dst];
            float sx = (float)sw / dst, sy = (float)sh / dst;
            for (int y = 0; y < dst; y++)
                for (int x = 0; x < dst; x++)
                {
                    // 目标像素中心映射回源坐标，取四邻双线性插值
                    float u = (x + 0.5f) * sx - 0.5f, v = (y + 0.5f) * sy - 0.5f;
                    int x0 = Mathf.Clamp(Mathf.FloorToInt(u), 0, sw - 1), y0 = Mathf.Clamp(Mathf.FloorToInt(v), 0, sh - 1);
                    int x1 = Mathf.Min(x0 + 1, sw - 1), y1 = Mathf.Min(y0 + 1, sh - 1);
                    float fx = Mathf.Clamp01(u - x0), fy = Mathf.Clamp01(v - y0);
                    outPx[y * dst + x] = Color.Lerp(
                        Color.Lerp(src[y0 * sw + x0], src[y0 * sw + x1], fx),
                        Color.Lerp(src[y1 * sw + x0], src[y1 * sw + x1], fx), fy);
                }
            return outPx;
        }

        /// <summary>
        /// 横屏背景烘焙：bgwide_v2（画中含上方双入口石板路）拉伸到世界矩形（x±7.1 / y±4）→ 不透明 PNG。
        /// 运行时路径控制点按画中路像素位置换算（BoardManager.PathControlLeft/Right），保证妖物走在画中路面上；
        /// 存在缓存则复用（换背景需先删 bg_baked.png）。
        /// </summary>
        private static Sprite BakeBackground(out Color cornerColor)
        {
            string src = RawDir + "/bgwide_v2.jpg";
            string dst = ArtDir + "/bg_baked.png";
            cornerColor = new Color(0.078f, 0.102f, 0.137f);
            if (!File.Exists(src)) return null;

            const float worldW = 14.2f; // 世界矩形宽（高 8 由拉伸比例隐含）
            const int w = 2048, h = 1152;
            if (!File.Exists(dst))
            {
                var raw = new Texture2D(2, 2);
                if (!raw.LoadImage(File.ReadAllBytes(src))) return null;
                var px = new Color[w * h];
                // 原图双线性拉伸铺满目标分辨率
                for (int y = 0; y < h; y++)
                {
                    float v = (y + 0.5f) / h;
                    for (int x = 0; x < w; x++)
                        px[y * w + x] = raw.GetPixelBilinear((x + 0.5f) / w, v);
                }
                Object.DestroyImmediate(raw);

                var outTex = new Texture2D(w, h, TextureFormat.RGBA32, false);
                outTex.SetPixels(px);
                outTex.Apply();
                File.WriteAllBytes(dst, outTex.EncodeToPNG());
                Object.DestroyImmediate(outTex);
            }

            // 采样烘焙图四角均值色供相机清屏（宽屏留白无缝衔接）
            var dim = new Texture2D(2, 2);
            dim.LoadImage(File.ReadAllBytes(dst));
            var cpx = dim.GetPixels();
            int dw = dim.width, dh = dim.height;
            cornerColor = (cpx[0] + cpx[dw - 1] + cpx[(dh - 1) * dw] + cpx[dw * dh - 1]) * 0.25f;
            cornerColor.a = 1f;
            Object.DestroyImmediate(dim);
            return ImportSprite(dst, 2048, w / worldW);
        }

        /// <summary>导入贴图为 Sprite 并返回引用</summary>
        private static Sprite ImportSprite(string path, int maxSize, float pixelsPerUnit = 100f)
        {
            AssetDatabase.ImportAsset(path);
            var ti = (TextureImporter)AssetImporter.GetAtPath(path);
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.mipmapEnabled = false;
            ti.filterMode = FilterMode.Bilinear;
            ti.maxTextureSize = maxSize;
            ti.alphaIsTransparency = true;
            ti.spritePixelsPerUnit = pixelsPerUnit;
            ti.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }
    }
}
