using System.Collections.Generic;
using System.IO;
using GuduRehab.AI;
using GuduRehab.Companion;
using GuduRehab.Core;
using GuduRehab.Data;
using GuduRehab.Farm;
using GuduRehab.Player;
using GuduRehab.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace GuduRehab.EditorTools
{
    /// <summary>
    /// Unity 6 URP 一键生成阳光农场康复演示场景（含圆角治愈系 UI、小奥、阿狸、果树、苹果、果篮、45°视角与 AI 语音）。
    /// 使用方式：在 Unity 顶部菜单点击「孤独症康复平台 -> 一键生成农场演示场景」。
    /// </summary>
    public static class FarmSceneBuilder
    {
        private const string ScenePath = "Assets/Scenes/FarmRehabScene.unity";
        private const string MaterialDir = "Assets/GeneratedMaterials";
        private const string VolumeProfilePath = "Assets/Settings/FarmVolumeProfile.asset";
        private const string LowPolyPrefabRoot = "Assets/LowPolyNaturePack/Prefabs";
        private const string FarmPropModelRoot = "Assets/Art/Models/农场物品模型";

        [MenuItem("孤独症康复平台/一键生成农场演示场景", false, 1)]
        public static void BuildFarmScene()
        {
            EnsureFolders();

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Font uiFont = ChineseFontHelper.GetChineseFont(26);

            // 1. 准备 URP 材质
            Material matGrass = GetOrCreateMat("Mat_Grass", new Color(0.55f, 0.78f, 0.42f), 0.12f);
            Material matDirt = GetOrCreateMat("Mat_DirtPath", new Color(0.84f, 0.73f, 0.56f), 0.1f);
            Material matFlowerSoil = GetOrCreateMat("Mat_FlowerSoil", new Color(0.46f, 0.32f, 0.21f), 0.08f);
            Material matWood = GetOrCreateMat("Mat_Wood", new Color(0.56f, 0.37f, 0.22f), 0.18f);
            Material matWoodLight = GetOrCreateMat("Mat_WoodLight", new Color(0.75f, 0.56f, 0.36f), 0.18f);
            Material matLeaves = GetOrCreateMat("Mat_Leaves", new Color(0.28f, 0.63f, 0.31f), 0.15f);
            Material matLeavesLight = GetOrCreateMat("Mat_LeavesLight", new Color(0.42f, 0.74f, 0.35f), 0.15f);
            Material matApple = GetOrCreateMat("Mat_AppleRed", new Color(0.90f, 0.20f, 0.18f), 0.55f);
            Material matRoof = GetOrCreateMat("Mat_CottageRoof", new Color(0.82f, 0.36f, 0.26f), 0.2f);
            Material matWall = GetOrCreateMat("Mat_CottageWall", new Color(0.96f, 0.92f, 0.82f), 0.12f);

            Material matSkin = GetOrCreateMat("Mat_Skin", new Color(0.98f, 0.84f, 0.72f), 0.15f);
            Material matXiaoAoCloth = GetOrCreateMat("Mat_XiaoAoBlue", new Color(0.25f, 0.56f, 0.85f), 0.2f);
            Material matXiaoAoCap = GetOrCreateMat("Mat_XiaoAoYellow", new Color(0.98f, 0.78f, 0.24f), 0.25f);
            Material matXiaoAoBag = GetOrCreateMat("Mat_XiaoAoBag", new Color(0.26f, 0.65f, 0.48f), 0.2f);

            Material matAliOrange = GetOrCreateMat("Mat_AliOrange", new Color(0.94f, 0.47f, 0.24f), 0.22f);
            Material matAliCream = GetOrCreateMat("Mat_AliCream", new Color(0.99f, 0.94f, 0.84f), 0.18f);
            Material matDark = GetOrCreateMat("Mat_DarkEyes", new Color(0.14f, 0.12f, 0.12f), 0.4f);

            // 2. 光照、大气雾与 URP 全局后处理（动森治愈系暖阳三段环境光）
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.68f, 0.84f, 0.96f);
            RenderSettings.ambientEquatorColor = new Color(0.87f, 0.86f, 0.77f);
            RenderSettings.ambientGroundColor = new Color(0.36f, 0.45f, 0.30f);

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.75f, 0.90f, 0.96f);
            RenderSettings.fogStartDistance = 30f;
            RenderSettings.fogEndDistance = 72f;

            GameObject lightObj = new GameObject("Directional Light");
            Light dirLight = lightObj.AddComponent<Light>();
            dirLight.type = LightType.Directional;
            dirLight.color = new Color(1f, 0.95f, 0.84f);
            dirLight.intensity = 1.30f;
            dirLight.shadows = LightShadows.Soft;
            dirLight.shadowStrength = 0.72f;
            lightObj.transform.rotation = Quaternion.Euler(46f, -34f, 0f);

            BuildGlobalPostProcessVolume();

            // 3. 搭建农场环境（严格对标概念效果图：手绘渐变草地 + 柔边弯曲泥土小径 + 石板汀步 + 低模围栏 + 木屋/红谷仓 + 丰收角）
            GameObject envRoot = new GameObject("FarmEnvironment");
            GameObject sysObj = new GameObject("GameSystems");
            sysObj.AddComponent<RehabDataManager>();
            AudioSource sfxSource = sysObj.AddComponent<AudioSource>();
            sfxSource.playOnAwake = false;

            BuildGroundAndPaths(envRoot.transform, matGrass, matDirt);
            BuildFences(envRoot.transform, matWood, matWoodLight);
            BuildCozyCottage(envRoot.transform, new Vector3(-9.8f, 0f, -3.2f), matWall, matRoof, matWood);
            BuildLowPolyNatureEnvironment(envRoot.transform, sfxSource);

            // 4. 创建 4 棵果树（2×2 夹道对称排列在北向泥土主路两侧，每棵挂 3 颗贴叶 3D 红苹果）
            GameObject orchardRoot = new GameObject("AppleOrchard");
            orchardRoot.transform.SetParent(envRoot.transform);
            Vector3[] treePositions =
            {
                new Vector3(-2.9f, 0f, 4.2f),
                new Vector3(2.9f, 0f, 4.2f),
                new Vector3(-2.8f, 0f, 8.6f),
                new Vector3(2.8f, 0f, 8.6f)
            };
            for (int i = 0; i < treePositions.Length; i++)
            {
                BuildAppleTree(orchardRoot.transform, $"AppleTree_{i + 1}", treePositions[i],
                    matWood, matLeaves, matLeavesLight, matApple, i);
            }

            // 5. 创建玩家「小奥」（位于中央十字路口路牌左侧，与效果图构图一致）
            PlayerController player = BuildXiaoAo(new Vector3(-1.55f, 0f, -2.3f),
                matSkin, matXiaoAoCloth, matXiaoAoCap, matXiaoAoBag, matDark, uiFont);

            // 6. 创建唯一小伙伴「阿狸」（位于中央十字路口路牌右侧迎候小奥）
            AliCompanion ali = BuildAliCompanion(new Vector3(1.55f, 0f, -2.3f),
                player.transform, matAliOrange, matAliCream, matDark, uiFont);

            // 7. 创建收获果篮（紧邻阿狸右侧，与效果图一致）
            FruitBasket basket = BuildFruitBasket(new Vector3(2.75f, 0f, -2.65f), matWood, matWoodLight, matApple);

            // 8. 创建 45° 斜俯跟随主摄像机（开启 URP 后处理与抗锯齿）
            GameObject camObj = new GameObject("Main Camera");
            camObj.tag = "MainCamera";
            Camera cam = camObj.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.72f, 0.89f, 0.97f);
            cam.fieldOfView = 42f;
            UniversalAdditionalCameraData camData = camObj.AddComponent<UniversalAdditionalCameraData>();
            camData.renderPostProcessing = true;
            camData.renderShadows = true;
            camData.antialiasing = AntialiasingMode.FastApproximateAntialiasing;
            camObj.AddComponent<AudioListener>();
            IsometricCameraFollow camFollow = camObj.AddComponent<IsometricCameraFollow>();
            camFollow.target = player.transform;
            camFollow.offset = new Vector3(0f, 11.5f, -10.5f);
            camFollow.fixedEulerAngles = new Vector3(47f, 0f, 0f);
            camObj.transform.position = player.transform.position + camFollow.offset;
            camObj.transform.rotation = Quaternion.Euler(camFollow.fixedEulerAngles);

            // 9. 核心系统管理器 + 布置 3D 精美道具、花田、风车、蝴蝶与东侧「果蔬颜色分类台」
            List<Transform> butterflies = BuildImportedArtDecorations(
                envRoot.transform, sfxSource, matWood, matWoodLight, matFlowerSoil, matLeavesLight, uiFont,
                out Transform seedBagTransform,
                out Transform wateringCanTransform,
                out Transform flowerPatchTransform,
                out Transform windmillTransform,
                out Transform sortingStationTransform,
                out List<Transform> windmillBlades);

            FarmTaskManager taskMgr = sysObj.AddComponent<FarmTaskManager>();
            taskMgr.targetAppleCount = 3;
            taskMgr.targetSortCount = 4;
            taskMgr.playerTransform = player.transform;
            taskMgr.aliCompanion = ali;
            taskMgr.fruitBasket = basket;
            taskMgr.seedBagTransform = seedBagTransform;
            taskMgr.wateringCanTransform = wateringCanTransform;
            taskMgr.flowerPatchTransform = flowerPatchTransform;
            taskMgr.windmillTransform = windmillTransform;
            taskMgr.sortingStationTransform = sortingStationTransform;
            taskMgr.sfxAudioSource = sfxSource;
            taskMgr.flutteringButterflies = butterflies;
            taskMgr.spinningWindmillBlades = windmillBlades;

            VoiceChatController voiceCtrl = sysObj.AddComponent<VoiceChatController>();
            voiceCtrl.aliCompanion = ali;

            // 10. EventSystem（适配 Unity 6 New Input System）
            GameObject esObj = new GameObject("EventSystem");
            esObj.AddComponent<EventSystem>();
            esObj.AddComponent<InputSystemUIInputModule>();

            // 11. 配置自定义 UI 贴图导入为 Sprite 并搭建手绘治愈中文 HUD Canvas
            ConfigureUISpriteImporters();
            BuildHUDCanvas(player, taskMgr, voiceCtrl, uiFont);

            // 12. 保存场景并加入 Build Settings
            EditorSceneManager.SaveScene(scene, ScenePath);
            AddSceneToBuildSettings(ScenePath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Selection.activeGameObject = camObj;
            Debug.Log($"[FarmSceneBuilder] 已更新美化后的阳光农场演示场景：{ScenePath}");

            EditorUtility.DisplayDialog(
                "场景更新成功",
                "已完成阶段 A5「果蔬颜色分类台 + 景物 Q 弹科普彩蛋 + 蝴蝶好奇环绕」全场景升级！\n\n" +
                "本次新增亮点：\n" +
                "• 东侧草地果蔬颜色分类台（第 7 项康复任务）：红苹果、红彩椒、黄香蕉、甜橙子按颜色归入「红色果蔬篮 / 黄橙果蔬篮」，放对欢呼落篮、放错无惩罚温和颜色引导，记录执行功能数据\n" +
                "• 景物 Q 弹科普小彩蛋：走近路边红蘑菇、木屋前陶瓷罐、十字路口路牌按 E 触发 Q 弹跳动 + 专属清脆音效 + 阿狸趣味小科普\n" +
                "• 彩翼蝴蝶好奇环绕：小奥走近蝴蝶时，蝴蝶会好奇飞到肩头上方温柔绕飞半圈再轻盈飞回花丛\n\n" +
                "现在可以直接点击顶部 ▶ Play 按钮体验！",
                "好的，马上体验");
        }

        private static void EnsureFolders()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Scenes"))
                AssetDatabase.CreateFolder("Assets", "Scenes");
            if (!AssetDatabase.IsValidFolder(MaterialDir))
                AssetDatabase.CreateFolder("Assets", "GeneratedMaterials");
        }

        private static Material GetOrCreateMat(string matName, Color color, float smoothness)
        {
            string path = $"{MaterialDir}/{matName}.mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            Shader shader = Shader.Find("Universal Render Pipeline/Lit")
                            ?? Shader.Find("Universal Render Pipeline/Simple Lit")
                            ?? Shader.Find("Standard");

            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            else if (shader != null && mat.shader != shader)
            {
                mat.shader = shader;
            }

            mat.color = color;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void BuildGlobalPostProcessVolume()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Settings"))
            {
                AssetDatabase.CreateFolder("Assets", "Settings");
            }

            VolumeProfile profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(VolumeProfilePath);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, VolumeProfilePath);
            }

            Tonemapping tonemapping = GetOrAddVolumeOverride<Tonemapping>(profile);
            tonemapping.mode.Override(TonemappingMode.ACES);

            Bloom bloom = GetOrAddVolumeOverride<Bloom>(profile);
            bloom.threshold.Override(1.08f);
            bloom.intensity.Override(0.24f);
            bloom.scatter.Override(0.55f);

            Vignette vignette = GetOrAddVolumeOverride<Vignette>(profile);
            vignette.intensity.Override(0.16f);
            vignette.smoothness.Override(0.35f);

            ColorAdjustments colorAdj = GetOrAddVolumeOverride<ColorAdjustments>(profile);
            colorAdj.saturation.Override(10f);
            colorAdj.contrast.Override(6f);

            WhiteBalance whiteBalance = GetOrAddVolumeOverride<WhiteBalance>(profile);
            whiteBalance.temperature.Override(6f);

            EditorUtility.SetDirty(profile);

            GameObject volObj = new GameObject("GlobalPostVolume");
            Volume volume = volObj.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 1f;
            volume.sharedProfile = profile;
        }

        private static T GetOrAddVolumeOverride<T>(VolumeProfile profile) where T : VolumeComponent
        {
            if (profile.TryGet(out T existing))
            {
                existing.active = true;
                return existing;
            }

            T created = profile.Add<T>(true);
            created.name = typeof(T).Name;
            AssetDatabase.AddObjectToAsset(created, profile);
            return created;
        }

        private const float GroundWorldWidth = 78f;
        private const float GroundWorldDepth = 70f;

        /// <summary>
        /// 评估世界坐标 (wx, wz) 到农场弯曲泥土小径的有符号距离（<= 0 在泥土路内，> 0 在草地内）。
        /// 同时用于生成 2D 手绘地面贴图与 3D 草簇/野花的避让与贴边排布，确保二者严丝合缝！
        /// </summary>
        private static float EvaluatePathSignedDistance(float wx, float wz)
        {
            Vector2 p = new Vector2(wx, wz);

            // 1. 中央十字路口柔和圆形广场（小奥、阿狸、路牌与 4 盏路灯环绕）
            float d = Vector2.Distance(p, new Vector2(0f, -2.5f)) - 2.70f;

            // 2. 南北主路（南入口 -> 中央广场 -> 正北 2×2 苹果树林荫大道）
            d = Mathf.Min(d, DistToSegment(p, new Vector2(0f, -13.2f), new Vector2(0f, -2.5f)) - 1.50f);
            d = Mathf.Min(d, DistToSegment(p, new Vector2(0f, -2.5f), new Vector2(0.15f, 4.0f)) - 1.48f);
            d = Mathf.Min(d, DistToSegment(p, new Vector2(0.15f, 4.0f), new Vector2(0f, 12.2f)) - 1.42f);

            // 3. 西侧弯曲支路（中央广场 -> 小屋门前，再向北弯向左侧风车与红顶谷仓）
            d = Mathf.Min(d, DistToSegment(p, new Vector2(0f, -2.5f), new Vector2(-3.8f, -3.5f)) - 1.28f);
            d = Mathf.Min(d, DistToSegment(p, new Vector2(-3.8f, -3.5f), new Vector2(-7.2f, -3.9f)) - 1.18f);
            d = Mathf.Min(d, DistToSegment(p, new Vector2(-3.8f, -3.5f), new Vector2(-5.4f, -0.4f)) - 1.05f);
            d = Mathf.Min(d, DistToSegment(p, new Vector2(-5.4f, -0.4f), new Vector2(-7.8f, 3.2f)) - 1.05f);
            d = Mathf.Min(d, DistToSegment(p, new Vector2(-7.8f, 3.2f), new Vector2(-9.2f, 5.6f)) - 1.15f);

            // 4. 东侧弯曲支路（中央广场 -> 右侧花田入口，再向东北弯向右中风车与右上大风车）
            d = Mathf.Min(d, DistToSegment(p, new Vector2(0f, -2.5f), new Vector2(3.6f, -3.5f)) - 1.28f);
            d = Mathf.Min(d, DistToSegment(p, new Vector2(3.6f, -3.5f), new Vector2(6.5f, -4.3f)) - 1.22f);
            d = Mathf.Min(d, DistToSegment(p, new Vector2(3.6f, -3.5f), new Vector2(5.4f, -0.3f)) - 1.02f);
            d = Mathf.Min(d, DistToSegment(p, new Vector2(5.4f, -0.3f), new Vector2(7.8f, 3.6f)) - 1.02f);
            d = Mathf.Min(d, DistToSegment(p, new Vector2(7.8f, 3.6f), new Vector2(10.0f, 6.2f)) - 1.15f);

            return d;
        }

        private static float DistToSegment(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float lenSq = ab.sqrMagnitude;
            if (lenSq < 0.0001f) return Vector2.Distance(p, a);
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / lenSq);
            return Vector2.Distance(p, a + ab * t);
        }

        /// <summary>
        /// 生成 1024×1024 手绘动森风草地 + 柔边弯曲泥土小径贴图（Tex_FarmGround.png）：
        /// 多层暖阳草绿渐变 + 细密笔触草纹 + 自然羽化泥土小路 + 建筑/树木脚下接触柔影。
        /// </summary>
        private static Material GetOrCreatePainterlyGroundMaterial()
        {
            const int res = 1024;
            string texPath = $"{MaterialDir}/Tex_FarmGround.png";
            string matPath = $"{MaterialDir}/Mat_FarmGround.mat";

            Texture2D tex = new Texture2D(res, res, TextureFormat.RGBA32, false);
            Color32[] pixels = new Color32[res * res];

            // 调色板严格对齐概念效果图（暖阳嫩绿、清新春绿、深苔绿、暖奶油沙土、柔和赭石土）
            Color grassSunlit = new Color(0.66f, 0.81f, 0.36f);
            Color grassFresh = new Color(0.51f, 0.72f, 0.29f);
            Color grassShade = new Color(0.39f, 0.61f, 0.24f);
            Color dirtCenter = new Color(0.87f, 0.76f, 0.57f);
            Color dirtEdge = new Color(0.79f, 0.64f, 0.44f);
            Color dirtPebble = new Color(0.70f, 0.56f, 0.38f);

            // 关键地标脚下的柔和环境接触影（让建筑与大树更自然扎根于草地）
            Vector3[] contactShadows =
            {
                new Vector3(-9.8f, -3.2f, 3.6f),  // 木屋
                new Vector3(-10.2f, 7.2f, 3.4f),  // 红谷仓
                new Vector3(-6.3f, 2.0f, 2.1f),   // 左风车
                new Vector3(6.2f, 2.0f, 2.1f),    // 右中风车
                new Vector3(10.6f, 7.6f, 2.4f),   // 右上风车
                new Vector3(-2.9f, 4.2f, 2.0f),   // 苹果树 1
                new Vector3(2.9f, 4.2f, 2.0f),    // 苹果树 2
                new Vector3(-2.8f, 8.6f, 2.0f),   // 苹果树 3
                new Vector3(2.8f, 8.6f, 2.0f),    // 苹果树 4
                new Vector3(-14.2f, 3.0f, 2.2f),  // 粉花树 1
                new Vector3(-6.4f, 10.6f, 2.2f),  // 粉花树 2
                new Vector3(6.4f, 10.6f, 2.2f),   // 粉花树 3
                new Vector3(14.3f, 3.2f, 2.2f)    // 粉花树 4
            };

            for (int py = 0; py < res; py++)
            {
                float v = (py + 0.5f) / res;
                float wz = (v - 0.5f) * GroundWorldDepth;

                for (int px = 0; px < res; px++)
                {
                    float u = (px + 0.5f) / res;
                    float wx = (u - 0.5f) * GroundWorldWidth;

                    // 1. 多尺度手绘草地渐变（暖阳斑块 + 草坪纹理 + 细密笔触）
                    float nMacro = Mathf.PerlinNoise(wx * 0.085f + 13.7f, wz * 0.085f + 29.3f);
                    float nMid = Mathf.PerlinNoise(wx * 0.38f + 51.1f, wz * 0.38f + 17.9f);
                    float nFine = Mathf.PerlinNoise(wx * 1.95f + 7.2f, wz * 1.95f + 83.4f);
                    float nBlade = Mathf.PerlinNoise(wx * 4.6f + 3.1f, wz * 2.4f + 19.7f);

                    Color gCol = Color.Lerp(grassShade, grassFresh, Mathf.SmoothStep(0.18f, 0.72f, nMacro));
                    gCol = Color.Lerp(gCol, grassSunlit, Mathf.SmoothStep(0.45f, 0.88f, nMacro * 0.65f + nMid * 0.35f));

                    // 手绘草叶小笔触明暗微调
                    float strokeDelta = (nFine - 0.5f) * 0.075f + (nBlade - 0.5f) * 0.045f;
                    gCol.r = Mathf.Clamp01(gCol.r + strokeDelta * 0.9f);
                    gCol.g = Mathf.Clamp01(gCol.g + strokeDelta * 1.1f);
                    gCol.b = Mathf.Clamp01(gCol.b + strokeDelta * 0.6f);

                    // 2. 柔边弯曲泥土小径（带自然草缘波浪噪点）
                    float pathDist = EvaluatePathSignedDistance(wx, wz);
                    float edgeNoise = (Mathf.PerlinNoise(wx * 0.72f + 41.3f, wz * 0.72f + 11.8f) - 0.5f) * 0.62f
                                    + (Mathf.PerlinNoise(wx * 2.1f + 9.4f, wz * 2.1f + 63.2f) - 0.5f) * 0.22f;
                    float perturbed = pathDist + edgeNoise;
                    float dirtMask = 1f - Mathf.SmoothStep(-0.18f, 0.52f, perturbed);

                    Color finalCol = gCol;
                    if (dirtMask > 0.001f)
                    {
                        float nDirt = Mathf.PerlinNoise(wx * 0.55f + 102.5f, wz * 0.55f + 44.1f);
                        float nGrain = Mathf.PerlinNoise(wx * 3.1f + 15.2f, wz * 3.1f + 77.6f);
                        Color dCol = Color.Lerp(dirtEdge, dirtCenter, Mathf.Clamp01(0.35f + nDirt * 0.55f - Mathf.Max(0f, perturbed) * 0.35f));
                        if (nGrain > 0.78f)
                        {
                            dCol = Color.Lerp(dCol, dirtPebble, (nGrain - 0.78f) * 2.2f);
                        }
                        else
                        {
                            float dMicro = (nGrain - 0.5f) * 0.06f;
                            dCol.r = Mathf.Clamp01(dCol.r + dMicro);
                            dCol.g = Mathf.Clamp01(dCol.g + dMicro * 0.9f);
                            dCol.b = Mathf.Clamp01(dCol.b + dMicro * 0.7f);
                        }

                        // 草路交界处淡淡一圈暖绿亮边，模拟手绘草叶压在泥土边缘的层次感
                        float rim = Mathf.Sin(dirtMask * Mathf.PI);
                        Color rimGrass = Color.Lerp(gCol, grassSunlit, 0.30f);
                        finalCol = Color.Lerp(rimGrass, dCol, dirtMask);
                        finalCol *= (1f - rim * 0.04f);
                    }

                    // 3. 地标脚下接触柔影
                    float ao = 1f;
                    for (int s = 0; s < contactShadows.Length; s++)
                    {
                        float dx = wx - contactShadows[s].x;
                        float dz = wz - contactShadows[s].y;
                        float r = contactShadows[s].z;
                        float distSq = dx * dx + dz * dz;
                        if (distSq < r * r)
                        {
                            float t = 1f - Mathf.Sqrt(distSq) / r;
                            ao = Mathf.Min(ao, 1f - t * t * 0.19f);
                        }
                    }
                    finalCol.r *= ao;
                    finalCol.g *= ao;
                    finalCol.b *= ao;
                    finalCol.a = 1f;

                    pixels[py * res + px] = (Color32)finalCol;
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply();

            byte[] pngBytes = tex.EncodeToPNG();
            Object.DestroyImmediate(tex);

            string absPath = Path.Combine(Directory.GetParent(Application.dataPath).FullName, texPath);
            File.WriteAllBytes(absPath, pngBytes);
            AssetDatabase.ImportAsset(texPath, ImportAssetOptions.ForceUpdate);

            TextureImporter importer = AssetImporter.GetAtPath(texPath) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = TextureImporterType.Default;
                importer.sRGBTexture = true;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.filterMode = FilterMode.Bilinear;
                importer.maxTextureSize = 2048;
                importer.mipmapEnabled = true;
                importer.anisoLevel = 8;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.SaveAndReimport();
            }

            Texture2D savedTex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            Shader shader = Shader.Find("Universal Render Pipeline/Lit")
                            ?? Shader.Find("Universal Render Pipeline/Simple Lit")
                            ?? Shader.Find("Standard");
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, matPath);
            }
            else if (shader != null && mat.shader != shader)
            {
                mat.shader = shader;
            }

            mat.color = Color.white;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.06f);
            if (savedTex != null)
            {
                mat.mainTexture = savedTex;
                if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", savedTex);
            }
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void BuildGroundAndPaths(Transform parent, Material matGrass, Material matDirt)
        {
            // 1. 生成手绘渐变草地 + 柔边弯曲泥土路一体地面（Quad 旋转 90° 使 UV 与世界 X/Z 精确 1:1 对应）
            Material painterlyMat = GetOrCreatePainterlyGroundMaterial();

            GameObject groundVisual = GameObject.CreatePrimitive(PrimitiveType.Quad);
            groundVisual.name = "FarmGround";
            groundVisual.transform.SetParent(parent, false);
            groundVisual.transform.position = Vector3.zero;
            groundVisual.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            groundVisual.transform.localScale = new Vector3(GroundWorldWidth, GroundWorldDepth, 1f);
            groundVisual.GetComponent<Renderer>().sharedMaterial = painterlyMat != null ? painterlyMat : matGrass;
            Collider quadCol = groundVisual.GetComponent<Collider>();
            if (quadCol != null) Object.DestroyImmediate(quadCol);

            // 独立平整地面物理碰撞层
            GameObject groundColObj = new GameObject("FarmGroundCollider");
            groundColObj.transform.SetParent(parent, false);
            BoxCollider groundBox = groundColObj.AddComponent<BoxCollider>();
            groundBox.center = new Vector3(0f, -0.5f, 0f);
            groundBox.size = new Vector3(GroundWorldWidth, 1f, GroundWorldDepth);

            // 2. 沿泥土小径自然铺设 LowPolyNaturePack 石板汀步（无碰撞体，不绊脚，与效果图一致）
            GameObject tileRoot = new GameObject("SteppingStoneTiles");
            tileRoot.transform.SetParent(parent, false);
            string[] tileNames = { "Tile_01", "Tile_02", "Tile_03", "Tile_04", "Tile_05", "Tile_06", "Tile_07" };
            Vector3[] stonePositions =
            {
                // 南入口主路石板
                new Vector3(-0.35f, 0.015f, -10.4f), new Vector3(0.45f, 0.015f, -9.2f),
                new Vector3(-0.25f, 0.015f, -7.8f),  new Vector3(0.40f, 0.015f, -6.5f),
                new Vector3(-0.30f, 0.015f, -5.2f),
                // 正北苹果树大道石板
                new Vector3(-0.35f, 0.015f, 0.1f),   new Vector3(0.45f, 0.015f, 1.3f),
                new Vector3(-0.20f, 0.015f, 2.7f),   new Vector3(0.40f, 0.015f, 4.1f),
                new Vector3(-0.35f, 0.015f, 5.6f),   new Vector3(0.35f, 0.015f, 7.1f),
                new Vector3(-0.20f, 0.015f, 8.8f),   new Vector3(0.30f, 0.015f, 10.3f),
                // 西侧通向小屋石板
                new Vector3(-3.3f, 0.015f, -3.4f),   new Vector3(-4.6f, 0.015f, -3.7f),
                new Vector3(-5.9f, 0.015f, -3.8f),   new Vector3(-7.0f, 0.015f, -3.9f),
                // 西北通向红谷仓支路石板
                new Vector3(-5.3f, 0.015f, -0.5f),   new Vector3(-6.8f, 0.015f, 1.6f),
                new Vector3(-8.0f, 0.015f, 3.6f),    new Vector3(-9.0f, 0.015f, 5.2f),
                // 东侧通向花田石板
                new Vector3(3.3f, 0.015f, -3.4f),    new Vector3(4.5f, 0.015f, -3.8f),
                new Vector3(5.6f, 0.015f, -4.1f),
                // 东北通向大风车支路石板
                new Vector3(5.2f, 0.015f, -0.4f),    new Vector3(6.8f, 0.015f, 1.8f),
                new Vector3(8.3f, 0.015f, 4.1f)
            };

            for (int i = 0; i < stonePositions.Length; i++)
            {
                string tileName = tileNames[i % tileNames.Length];
                float targetSpan = (i % 3 == 0) ? 0.92f : 0.70f;
                float yaw = (i * 53f + 12f) % 360f;
                InstantiateLowPolyPrefab(
                    $"Props/{tileName}", tileRoot.transform, stonePositions[i],
                    targetSpan, yaw, false, true, true);
            }
        }

        private static void BuildFences(Transform parent, Material matWood, Material matWoodLight)
        {
            GameObject fenceRoot = new GameObject("WoodenFences");
            fenceRoot.transform.SetParent(parent);

            const float xBound = 14.8f;
            const float zNorth = 12.2f;
            const float zSouth = -11.8f;
            const float southGateHalf = 2.3f; // 南侧主路留出 4.6m 敞开入口，贴合效果图视角

            GameObject fencePrefab = LoadLowPolyPrefab("Props/Fence_01");
            if (fencePrefab != null)
            {
                // 北侧完整围栏
                const int northSegs = 9;
                float northStep = (xBound * 2f) / northSegs;
                for (int i = 0; i < northSegs; i++)
                {
                    float x = -xBound + northStep * (i + 0.5f);
                    InstantiateLowPolyFenceSegment("Props/Fence_01", fenceRoot.transform, new Vector3(x, 0f, zNorth), northStep + 0.12f, 1.12f, 0f, true);
                }

                // 南侧左右两段围栏（中间敞开南向泥土大道）
                float southWingLen = xBound - southGateHalf;
                const int wingSegs = 4;
                float wingStep = southWingLen / wingSegs;
                for (int i = 0; i < wingSegs; i++)
                {
                    float lx = -xBound + wingStep * (i + 0.5f);
                    float rx = southGateHalf + wingStep * (i + 0.5f);
                    InstantiateLowPolyFenceSegment("Props/Fence_01", fenceRoot.transform, new Vector3(lx, 0f, zSouth), wingStep + 0.12f, 1.12f, 180f, true);
                    InstantiateLowPolyFenceSegment("Props/Fence_01", fenceRoot.transform, new Vector3(rx, 0f, zSouth), wingStep + 0.12f, 1.12f, 180f, true);
                }
                InstantiateLowPolyPrefab("Props/Fence_02", fenceRoot.transform, new Vector3(-southGateHalf, 0f, zSouth), 1.24f, 0f, true, true, false);
                InstantiateLowPolyPrefab("Props/Fence_02", fenceRoot.transform, new Vector3(southGateHalf, 0f, zSouth), 1.24f, 0f, true, true, false);

                // 东西两侧完整围栏
                const int zSegs = 8;
                float zTotal = zNorth - zSouth;
                float zStep = zTotal / zSegs;
                for (int i = 0; i < zSegs; i++)
                {
                    float z = zSouth + zStep * (i + 0.5f);
                    InstantiateLowPolyFenceSegment("Props/Fence_01", fenceRoot.transform, new Vector3(-xBound, 0f, z), zStep + 0.12f, 1.12f, 90f, true);
                    InstantiateLowPolyFenceSegment("Props/Fence_01", fenceRoot.transform, new Vector3(xBound, 0f, z), zStep + 0.12f, 1.12f, -90f, true);
                }

                // 四角立柱收口
                Vector3[] corners =
                {
                    new Vector3(-xBound, 0f, zNorth),
                    new Vector3(xBound, 0f, zNorth),
                    new Vector3(-xBound, 0f, zSouth),
                    new Vector3(xBound, 0f, zSouth)
                };
                for (int i = 0; i < corners.Length; i++)
                {
                    InstantiateLowPolyPrefab("Props/Fence_02", fenceRoot.transform, corners[i], 1.26f, i * 90f, false, true, false);
                }
                return;
            }

            // 回退方案：基础几何木栅栏
            for (float x = -xBound; x <= xBound; x += 2.9f)
            {
                CreateFencePost(fenceRoot.transform, new Vector3(x, 0f, zNorth), matWood);
                CreateFencePost(fenceRoot.transform, new Vector3(x, 0f, zSouth), matWood);
            }
            for (float z = zSouth; z <= zNorth; z += 2.5f)
            {
                CreateFencePost(fenceRoot.transform, new Vector3(-xBound, 0f, z), matWood);
                CreateFencePost(fenceRoot.transform, new Vector3(xBound, 0f, z), matWood);
            }
        }

        private static void CreateFencePost(Transform parent, Vector3 pos, Material mat)
        {
            GameObject post = GameObject.CreatePrimitive(PrimitiveType.Cube);
            post.name = "FencePost";
            post.transform.SetParent(parent);
            post.transform.position = pos + new Vector3(0f, 0.55f, 0f);
            post.transform.localScale = new Vector3(0.22f, 1.1f, 0.22f);
            post.GetComponent<Renderer>().sharedMaterial = mat;
        }

        private static void BuildCozyCottage(Transform parent, Vector3 pos, Material matWall, Material matRoof, Material matWood)
        {
            // 1. 西侧温馨田园木屋（正门朝东南方中央十字路口，与效果图一致）
            GameObject cottage = InstantiateLowPolyPrefab("Props/House_01", parent, pos, 4.85f, 48f, true, true, false);
            if (cottage != null)
            {
                cottage.name = "CozyFarmhouse";
            }
            else
            {
                GameObject house = new GameObject("CozyFarmhouse");
                house.transform.SetParent(parent);
                house.transform.position = pos;
                house.transform.rotation = Quaternion.Euler(0f, 38f, 0f);

                CreatePart(PrimitiveType.Cube, "Body", house.transform, new Vector3(0f, 1.5f, 0f), new Vector3(4.2f, 3f, 3.4f), matWall, true);
                CreatePart(PrimitiveType.Cube, "Roof", house.transform, new Vector3(0f, 3.55f, 0f), new Vector3(4.8f, 1.1f, 4.0f), matRoof, false);
                CreatePart(PrimitiveType.Cube, "Door", house.transform, new Vector3(0f, 0.9f, 1.72f), new Vector3(1.0f, 1.8f, 0.15f), matWood, false);
            }

            // 2. 西北角精致红顶谷仓（面向东南弯曲支路，与效果图左上角谷仓一致）
            GameObject barn = InstantiateFarmPropModel("16. farm barn.fbx", parent, new Vector3(-10.2f, 0f, 7.2f), 4.45f, 138f, true, true);
            if (barn != null) barn.name = "CozyFarmBarn";

            // 3. 左下小屋门前丰收角：木制手推车 + 大小南瓜 + 西瓜 + 橙子（1:1 对标效果图左下角）
            GameObject harvestRoot = new GameObject("FarmHarvestCorner");
            harvestRoot.transform.SetParent(parent, false);

            GameObject cart = InstantiateFarmPropModel("14. cart.fbx", harvestRoot.transform, new Vector3(-11.8f, 0f, -6.2f), 1.15f, 32f, true, true);
            if (cart != null) cart.name = "FarmCart";

            GameObject pumpkin1 = InstantiateFarmPropModel("2. Pumpkin.fbx", harvestRoot.transform, new Vector3(-10.3f, 0f, -6.7f), 0.58f, 18f, false, true);
            if (pumpkin1 != null) pumpkin1.name = "Decor_Pumpkin_Large";

            GameObject pumpkin2 = InstantiateFarmPropModel("2. Pumpkin.fbx", harvestRoot.transform, new Vector3(-11.4f, 0f, -5.6f), 0.42f, -38f, false, true);
            if (pumpkin2 != null) pumpkin2.name = "Decor_Pumpkin_Small";

            GameObject watermelon = InstantiateFarmPropModel("9. watermelom.fbx", harvestRoot.transform, new Vector3(-10.8f, 0f, -7.5f), 0.48f, 25f, false, true);
            if (watermelon != null) watermelon.name = "Decor_Watermelon";

            GameObject orange = InstantiateFarmPropModel("8. Orange.fbx", harvestRoot.transform, new Vector3(-9.5f, 0f, -7.1f), 0.34f, 10f, false, true);
            if (orange != null) orange.name = "Decor_Orange";

            // 右下花田西南栅栏角旁斜放一把园艺小铲子（1:1 对标效果图右下角）
            GameObject shovel = InstantiateFarmPropModel("13. shovel.fbx", harvestRoot.transform, new Vector3(6.8f, 0f, -7.2f), 1.16f, -24f, false, true);
            if (shovel != null) shovel.name = "Decor_GardenShovel";
        }

        private static void BuildAppleTree(
            Transform parent, string treeName, Vector3 pos,
            Material matWood, Material matLeaves, Material matLeavesLight, Material matApple, int index)
        {
            GameObject tree = new GameObject(treeName);
            tree.transform.SetParent(parent);
            tree.transform.position = pos;

            // 优先选用 LowPolyNaturePack 翠绿圆润阔叶树（Tree_12/10/11/06），避免枯树/针叶树
            string[] orchardTrees = { "Nature/Tree_12", "Nature/Tree_10", "Nature/Tree_11", "Nature/Tree_06" };
            float[] treeHeights = { 5.2f, 5.5f, 5.1f, 5.3f };
            float treeYaw = index * 73f + 15f;
            GameObject treeVisual = InstantiateLowPolyPrefab(
                orchardTrees[index % orchardTrees.Length], tree.transform, pos,
                treeHeights[index % treeHeights.Length], treeYaw, false, true, false);

            if (treeVisual != null)
            {
                treeVisual.name = "TreeModel";
                // 仅在树干添加细圆柱碰撞体，方便小奥走到树冠下轻松采摘苹果
                CapsuleCollider trunkCol = tree.AddComponent<CapsuleCollider>();
                trunkCol.center = new Vector3(0f, 1.25f, 0f);
                trunkCol.radius = 0.52f;
                trunkCol.height = 2.5f;
            }
            else
            {
                CreatePart(PrimitiveType.Cylinder, "Trunk", tree.transform, new Vector3(0f, 1.25f, 0f), new Vector3(0.7f, 1.25f, 0.7f), matWood, true);
                CreatePart(PrimitiveType.Sphere, "CanopyMain", tree.transform, new Vector3(0f, 3.1f, 0f), new Vector3(3.3f, 2.7f, 3.3f), matLeaves, false);
                CreatePart(PrimitiveType.Sphere, "CanopyTop", tree.transform, new Vector3(0.3f, 4.1f, -0.2f), new Vector3(2.2f, 1.8f, 2.2f), matLeavesLight, false);
                CreatePart(PrimitiveType.Sphere, "CanopySide", tree.transform, new Vector3(-1.0f, 2.7f, 0.5f), new Vector3(1.9f, 1.6f, 1.9f), matLeavesLight, false);
            }

            // 通过临时 MeshCollider 射线检测将每颗红苹果精准贴挂在树冠南侧绿叶表面，绝不悬空
            List<Vector3> appleWorldPositions = FindAppleCanopyPositions(treeVisual, pos);

            for (int a = 0; a < appleWorldPositions.Count; a++)
            {
                GameObject appleObj = new GameObject($"RedApple_{index + 1}_{a + 1}");
                appleObj.transform.SetParent(tree.transform);
                appleObj.transform.position = appleWorldPositions[a];

                // 优先使用真实 3D 苹果模型（农场物品模型/6. aple.fbx），否则回退基础球体
                GameObject appleModel = InstantiateFarmPropModel(
                    "6. aple.fbx", appleObj.transform, appleObj.transform.position,
                    0.48f, (index * 45f + a * 110f), false, false);
                if (appleModel == null)
                {
                    CreatePart(PrimitiveType.Sphere, "FruitBody", appleObj.transform, Vector3.zero, new Vector3(0.50f, 0.48f, 0.50f), matApple, false);
                    CreatePart(PrimitiveType.Cylinder, "Stem", appleObj.transform, new Vector3(0f, 0.28f, 0f), new Vector3(0.06f, 0.14f, 0.06f), matWood, false);
                    CreatePart(PrimitiveType.Sphere, "Leaf", appleObj.transform, new Vector3(0.14f, 0.30f, 0f), new Vector3(0.22f, 0.08f, 0.12f), matLeavesLight, false);
                }

                AppleItem appleItem = appleObj.AddComponent<AppleItem>();
                appleItem.appleLabel = "成熟红苹果";
                appleItem.customRange = 3.2f;
            }
        }

        /// <summary>
        /// 沿树冠面向 45° 镜头（南侧 -Z）的三个方向做 MeshCollider 射线检测，
        /// 让红苹果自然嵌挂在绿叶树冠表面（约 1/3 嵌入叶丛、2/3 探出），彻底消除悬空。
        /// </summary>
        private static List<Vector3> FindAppleCanopyPositions(GameObject treeVisual, Vector3 treeRootPos)
        {
            List<Vector3> results = new List<Vector3>();
            if (treeVisual == null)
            {
                results.Add(treeRootPos + new Vector3(-1.15f, 2.75f, -0.95f));
                results.Add(treeRootPos + new Vector3(1.10f, 2.95f, -0.85f));
                results.Add(treeRootPos + new Vector3(0.10f, 3.55f, -1.05f));
                return results;
            }

            List<MeshCollider> tempCols = new List<MeshCollider>();
            MeshFilter[] mfs = treeVisual.GetComponentsInChildren<MeshFilter>(true);
            for (int i = 0; i < mfs.Length; i++)
            {
                if (mfs[i].sharedMesh == null) continue;
                MeshCollider mc = mfs[i].gameObject.AddComponent<MeshCollider>();
                mc.sharedMesh = mfs[i].sharedMesh;
                tempCols.Add(mc);
            }

            Physics.SyncTransforms();

            Renderer[] renderers = treeVisual.GetComponentsInChildren<Renderer>(true);
            Bounds treeBounds = renderers.Length > 0 ? renderers[0].bounds : new Bounds(treeRootPos + Vector3.up * 2.5f, new Vector3(3f, 5f, 3f));
            for (int i = 1; i < renderers.Length; i++) treeBounds.Encapsulate(renderers[i].bounds);

            float minY = treeBounds.min.y;
            float totalH = Mathf.Max(treeBounds.size.y, 2.5f);
            Vector3 centerXZ = new Vector3(treeBounds.center.x, 0f, treeBounds.center.z);

            // 3 个面向镜头的方位角（以南向 -Z 为 0°）：左前、右前、中上
            float[] azimuthDegs = { -38f, 36f, 5f };
            float[][] heightCandidates =
            {
                new[] { 0.58f, 0.64f, 0.52f, 0.70f },
                new[] { 0.64f, 0.58f, 0.70f, 0.52f },
                new[] { 0.74f, 0.68f, 0.80f, 0.60f }
            };

            for (int s = 0; s < azimuthDegs.Length; s++)
            {
                float rad = azimuthDegs[s] * Mathf.Deg2Rad;
                // 南侧方向：-Z 为正南，+X 为东
                Vector3 outwardDir = new Vector3(Mathf.Sin(rad), 0f, -Mathf.Cos(rad)).normalized;
                bool placed = false;

                for (int hIdx = 0; hIdx < heightCandidates[s].Length && !placed; hIdx++)
                {
                    float y = minY + totalH * heightCandidates[s][hIdx];
                    Vector3 target = new Vector3(centerXZ.x, y, centerXZ.z);
                    Vector3 origin = target + outwardDir * 5.0f;
                    Ray ray = new Ray(origin, -outwardDir);

                    bool hitAny = false;
                    RaycastHit bestHit = default;
                    float bestDist = float.MaxValue;

                    for (int c = 0; c < tempCols.Count; c++)
                    {
                        if (tempCols[c].Raycast(ray, out RaycastHit hit, 8.0f))
                        {
                            float horizFromCenter = Vector2.Distance(
                                new Vector2(hit.point.x, hit.point.z),
                                new Vector2(centerXZ.x, centerXZ.z));
                            // 排除细树干，只取外层饱满绿叶树冠表面
                            if (horizFromCenter >= 0.55f && hit.distance < bestDist)
                            {
                                bestDist = hit.distance;
                                bestHit = hit;
                                hitAny = true;
                            }
                        }
                    }

                    if (hitAny)
                    {
                        // 沿法线微微向外偏移 0.08m，让苹果 1/3 嵌在绿叶里、2/3 饱满露在外面
                        Vector3 applePos = bestHit.point + bestHit.normal * 0.08f;
                        results.Add(applePos);
                        placed = true;
                    }
                }

                if (!placed)
                {
                    float fallbackY = minY + totalH * 0.64f;
                    results.Add(new Vector3(centerXZ.x, fallbackY, centerXZ.z) + outwardDir * 1.15f);
                }
            }

            for (int i = 0; i < tempCols.Count; i++)
            {
                if (tempCols[i] != null) Object.DestroyImmediate(tempCols[i]);
            }

            return results;
        }

        private static PlayerController BuildXiaoAo(
            Vector3 pos, Material matSkin, Material matCloth, Material matCap, Material matBag, Material matDark, Font uiFont)
        {
            GameObject playerObj = new GameObject("Player_XiaoAo");
            playerObj.transform.position = pos;

            CharacterController cc = playerObj.AddComponent<CharacterController>();
            cc.height = 1.65f;
            cc.radius = 0.42f;
            cc.center = new Vector3(0f, 0.85f, 0f);

            GameObject visual = new GameObject("Visual");
            visual.transform.SetParent(playerObj.transform);
            visual.transform.localPosition = Vector3.zero;

            CreatePart(PrimitiveType.Capsule, "Body", visual.transform, new Vector3(0f, 0.68f, 0f), new Vector3(0.62f, 0.55f, 0.58f), matCloth, false);
            CreatePart(PrimitiveType.Sphere, "Head", visual.transform, new Vector3(0f, 1.48f, 0f), new Vector3(0.68f, 0.68f, 0.68f), matSkin, false);
            CreatePart(PrimitiveType.Sphere, "Cap", visual.transform, new Vector3(0f, 1.72f, -0.02f), new Vector3(0.72f, 0.35f, 0.72f), matCap, false);
            CreatePart(PrimitiveType.Cube, "CapBrim", visual.transform, new Vector3(0f, 1.64f, 0.32f), new Vector3(0.45f, 0.08f, 0.28f), matCap, false);
            CreatePart(PrimitiveType.Sphere, "EyeL", visual.transform, new Vector3(-0.14f, 1.50f, 0.31f), new Vector3(0.09f, 0.11f, 0.06f), matDark, false);
            CreatePart(PrimitiveType.Sphere, "EyeR", visual.transform, new Vector3(0.14f, 1.50f, 0.31f), new Vector3(0.09f, 0.11f, 0.06f), matDark, false);
            CreatePart(PrimitiveType.Cube, "Backpack", visual.transform, new Vector3(0f, 0.78f, -0.35f), new Vector3(0.44f, 0.52f, 0.24f), matBag, false);

            // 精简圆角胶囊铭牌（始终面向摄像机）
            Color tagColor = new Color(0.20f, 0.52f, 0.82f, 0.94f);
            Transform tagRoot = CreateWorldLabel(playerObj.transform, new Vector3(0f, 2.30f, 0f),
                new Vector2(128f, 44f), "小奥", 22, tagColor, uiFont, out Image tagBg, out _);
            WorldBillboard bb = tagRoot.gameObject.AddComponent<WorldBillboard>();
            bb.backgroundImage = tagBg;
            bb.pillColor = tagColor;

            PlayerController ctrl = playerObj.AddComponent<PlayerController>();
            ctrl.visualRoot = visual.transform;
            return ctrl;
        }

        private static AliCompanion BuildAliCompanion(
            Vector3 pos, Transform playerTransform, Material matOrange, Material matCream, Material matDark, Font uiFont)
        {
            GameObject aliObj = new GameObject("Companion_Ali");
            aliObj.transform.position = pos;

            GameObject visual = new GameObject("Visual");
            visual.transform.SetParent(aliObj.transform);
            visual.transform.localPosition = Vector3.zero;

            CreatePart(PrimitiveType.Capsule, "Body", visual.transform, new Vector3(0f, 0.62f, 0f), new Vector3(0.58f, 0.50f, 0.56f), matOrange, false);
            CreatePart(PrimitiveType.Sphere, "Belly", visual.transform, new Vector3(0f, 0.62f, 0.22f), new Vector3(0.38f, 0.45f, 0.25f), matCream, false);
            CreatePart(PrimitiveType.Sphere, "Head", visual.transform, new Vector3(0f, 1.38f, 0f), new Vector3(0.72f, 0.66f, 0.68f), matOrange, false);
            CreatePart(PrimitiveType.Sphere, "Snout", visual.transform, new Vector3(0f, 1.28f, 0.30f), new Vector3(0.32f, 0.22f, 0.22f), matCream, false);

            GameObject earL = CreatePart(PrimitiveType.Cube, "EarL", visual.transform, new Vector3(-0.24f, 1.78f, 0f), new Vector3(0.18f, 0.36f, 0.14f), matOrange, false);
            earL.transform.localRotation = Quaternion.Euler(0f, 0f, 18f);
            GameObject earR = CreatePart(PrimitiveType.Cube, "EarR", visual.transform, new Vector3(0.24f, 1.78f, 0f), new Vector3(0.18f, 0.36f, 0.14f), matOrange, false);
            earR.transform.localRotation = Quaternion.Euler(0f, 0f, -18f);

            CreatePart(PrimitiveType.Sphere, "EyeL", visual.transform, new Vector3(-0.15f, 1.43f, 0.32f), new Vector3(0.09f, 0.11f, 0.06f), matDark, false);
            CreatePart(PrimitiveType.Sphere, "EyeR", visual.transform, new Vector3(0.15f, 1.43f, 0.32f), new Vector3(0.09f, 0.11f, 0.06f), matDark, false);
            CreatePart(PrimitiveType.Sphere, "Nose", visual.transform, new Vector3(0f, 1.32f, 0.41f), new Vector3(0.09f, 0.08f, 0.08f), matDark, false);

            GameObject tail = CreatePart(PrimitiveType.Capsule, "Tail", visual.transform, new Vector3(0f, 0.55f, -0.45f), new Vector3(0.26f, 0.38f, 0.26f), matOrange, false);
            tail.transform.localRotation = Quaternion.Euler(-48f, 0f, 0f);
            CreatePart(PrimitiveType.Sphere, "TailTip", visual.transform, new Vector3(0f, 0.78f, -0.68f), new Vector3(0.24f, 0.24f, 0.24f), matCream, false);

            Color bubbleColor = new Color(0.90f, 0.43f, 0.22f, 0.94f);
            Transform bubbleRoot = CreateWorldLabel(aliObj.transform, new Vector3(0f, 2.38f, 0f),
                new Vector2(310f, 52f), "阿狸（按住 V 跟我说话）", 21, bubbleColor, uiFont, out Image bubbleBg, out Text bubbleText);

            AudioSource voiceSource = aliObj.AddComponent<AudioSource>();
            voiceSource.playOnAwake = false;
            voiceSource.spatialBlend = 0f;

            AliCompanion ali = aliObj.AddComponent<AliCompanion>();
            ali.playerTransform = playerTransform;
            ali.visualBody = visual.transform;
            ali.worldBubbleRoot = bubbleRoot;
            ali.worldBubbleBg = bubbleBg;
            ali.worldBubbleText = bubbleText;
            ali.voiceAudioSource = voiceSource;
            return ali;
        }

        private static FruitBasket BuildFruitBasket(Vector3 pos, Material matWood, Material matWoodLight, Material matApple)
        {
            GameObject basketObj = new GameObject("FruitBasket");
            basketObj.transform.position = pos;

            GameObject modelInstance = InstantiateArtModel("篮子", basketObj.transform, pos, 0.78f, 18f, true, true);
            float appleHeightY = 0.62f;
            if (modelInstance == null)
            {
                // 若未找到自定义篮子模型则自动回退到基础几何体
                CreatePart(PrimitiveType.Cylinder, "BasketBody", basketObj.transform, new Vector3(0f, 0.38f, 0f), new Vector3(1.15f, 0.38f, 1.15f), matWood, true);
                CreatePart(PrimitiveType.Cylinder, "BasketRim", basketObj.transform, new Vector3(0f, 0.72f, 0f), new Vector3(1.26f, 0.08f, 1.26f), matWoodLight, false);
                appleHeightY = 0.86f;
            }

            FruitBasket basket = basketObj.AddComponent<FruitBasket>();
            basket.visualApplesInBasket = new List<GameObject>();

            Vector3[] slotOffsets =
            {
                new Vector3(-0.20f, appleHeightY, 0.12f),
                new Vector3(0.20f, appleHeightY, 0.10f),
                new Vector3(0f, appleHeightY + 0.06f, -0.16f)
            };

            for (int i = 0; i < slotOffsets.Length; i++)
            {
                GameObject visApple = InstantiateFarmPropModel(
                    "6. aple.fbx", basketObj.transform, pos + slotOffsets[i],
                    0.38f, i * 115f, false, false);
                if (visApple != null)
                {
                    visApple.name = $"BasketApple_{i + 1}";
                }
                else
                {
                    visApple = CreatePart(PrimitiveType.Sphere, $"BasketApple_{i + 1}", basketObj.transform,
                        slotOffsets[i], new Vector3(0.38f, 0.36f, 0.38f), matApple, false);
                }
                visApple.SetActive(false);
                basket.visualApplesInBasket.Add(visApple);
            }

            return basket;
        }

        private static List<Transform> BuildImportedArtDecorations(
            Transform envParent, AudioSource sfxSource, Material matWood, Material matWoodLight, Material matFlowerSoil, Material matSproutGreen, Font uiFont,
            out Transform seedBagTransform, out Transform wateringCanTransform, out Transform flowerPatchTransform,
            out Transform windmillTransform, out Transform sortingStationTransform, out List<Transform> windmillBlades)
        {
            GameObject decorRoot = new GameObject("ImportedArtDecorations");
            decorRoot.transform.SetParent(envParent);
            List<Transform> butterflyList = new List<Transform>();
            windmillBlades = new List<Transform>();
            seedBagTransform = null;
            wateringCanTransform = null;
            flowerPatchTransform = null;
            windmillTransform = null;
            sortingStationTransform = null;

            // 1. 花种子袋（使用 农场物品模型/24. fertilizer.fbx 可爱暖黄绿叶种子袋，置于右下花田西南外侧，对标效果图）
            GameObject seedBag = InstantiateFarmPropModel("24. fertilizer.fbx", decorRoot.transform, new Vector3(5.4f, 0f, -5.5f), 0.72f, 162f, false, true);
            if (seedBag == null)
            {
                string seedFolder = AssetDatabase.IsValidFolder("Assets/Art/Models/种子袋") ? "种子袋" : "树桩";
                seedBag = InstantiateArtModel(seedFolder, decorRoot.transform, new Vector3(5.4f, 0f, -5.5f), 0.62f, 22f, false, true);
            }
            if (seedBag != null)
            {
                seedBag.name = "Pickup_SeedBag";
                FarmInteractable bag = seedBag.AddComponent<FarmInteractable>();
                bag.propMode = FarmPropMode.SeedBag;
                bag.defaultPrompt = "按 E 拿起花种子袋";
                bag.bonusSfxSource = sfxSource;
                bag.customRange = 2.8f;
                seedBagTransform = seedBag.transform;
            }

            // 2. 唯一可拾取小水壶（紧挨花种子袋摆放在右侧花田西南角，与园艺铲组成完整园艺工具角）
            GameObject wateringCan = InstantiateArtModel("水壶", decorRoot.transform, new Vector3(6.1f, 0f, -6.6f), 0.56f, -30f, false, true);
            if (wateringCan != null)
            {
                wateringCan.name = "Pickup_WateringCan";
                FarmInteractable can = wateringCan.AddComponent<FarmInteractable>();
                can.propMode = FarmPropMode.WateringCan;
                can.defaultPrompt = "按 E 拿起小水壶";
                can.bonusSfxSource = sfxSource;
                can.customRange = 2.8f;
                wateringCanTransform = wateringCan.transform;
            }

            // 3. 右下木栅栏围合的纯花朵茂密花田（无绿色花丛，仅沃土 + 36 朵待开花朵 + 36 颗播种嫩芽）
            Vector3 patchCenter = new Vector3(9.4f, 0f, -4.4f);
            GameObject patchRoot = BuildFencedFlowerField(
                decorRoot.transform, patchCenter, matWood, matWoodLight, matFlowerSoil, matSproutGreen, sfxSource);
            flowerPatchTransform = patchRoot.transform;

            // 4. 分体式旋转大风车（严格对齐效果图 3 座风车三角布局：左中交互风车、右中风车、右上高耸风车）
            string windmillFolder = AssetDatabase.IsValidFolder("Assets/Art/Models/大风车2.0") ? "大风车2.0" : "小风车";
            GameObject mainWindmill = InstantiateArtModel(
                windmillFolder, decorRoot.transform, new Vector3(-6.3f, 0f, 2.0f), 3.55f, -62f,
                true, true, null, false, false, true, out Transform blade1);
            if (mainWindmill != null)
            {
                mainWindmill.name = "Interactive_Windmill";
                FarmInteractable wm = mainWindmill.AddComponent<FarmInteractable>();
                wm.propMode = FarmPropMode.Windmill;
                wm.windmillBladePivot = blade1;
                wm.defaultPrompt = "按 E 让果园入口大风车加速转动";
                wm.bonusSfxSource = sfxSource;
                wm.customRange = 3.6f;
                windmillTransform = mainWindmill.transform;
                if (blade1 != null) windmillBlades.Add(blade1);
            }

            InstantiateArtModel(
                windmillFolder, decorRoot.transform, new Vector3(6.2f, 0f, 2.0f), 3.55f, -118f,
                true, true, null, false, false, true, out Transform blade2);
            if (blade2 != null) windmillBlades.Add(blade2);

            InstantiateArtModel(
                windmillFolder, decorRoot.transform, new Vector3(10.6f, 0f, 7.6f), 4.25f, -124f,
                true, true, null, false, false, true, out Transform blade3);
            if (blade3 != null) windmillBlades.Add(blade3);

            // 5. 小屋门前台阶两侧陶瓷花盆（直立摆放，贴合效果图小屋门廊花盆，挂载按 E 敲击 Q 弹 + 科普彩蛋）
            GameObject jar1 = InstantiateArtModel("陶瓷罐", decorRoot.transform, new Vector3(-7.7f, 0f, -4.4f), 0.62f, 15f, false, true);
            AttachScenicCurio(jar1, ScenicCurioKind.CeramicJar, "陶瓷罐", sfxSource, 2.5f);
            GameObject jar2 = InstantiateArtModel("陶瓷罐", decorRoot.transform, new Vector3(-8.5f, 0f, -5.6f), 0.54f, 60f, false, true);
            AttachScenicCurio(jar2, ScenicCurioKind.CeramicJar, "小陶罐", sfxSource, 2.5f);

            // 5.5 东侧开阔草地「果蔬颜色分类台」（放大版宽敞小摊：花田北侧、两座东侧大风车与小红蘑菇之间的开阔绿坪）
            GameObject sortingStation = BuildProduceSortingStation(
                decorRoot.transform, new Vector3(10.7f, 0f, 1.55f), matWood, matWoodLight, sfxSource, uiFont);
            if (sortingStation != null) sortingStationTransform = sortingStation.transform;

            // 6. 动态振翅蝴蝶（2 只在右侧阳光花田上空飞舞，1 只在小屋门前，1 只在苹果树林荫大道）
            Vector3[] butterflyCenters =
            {
                new Vector3(8.8f, 1.75f, -3.5f),
                new Vector3(10.1f, 2.00f, -4.9f),
                new Vector3(-6.8f, 1.65f, -4.5f),
                new Vector3(0.2f, 2.15f, 6.2f)
            };
            Quaternion butterflyFixRot = Quaternion.Euler(-90f, 180f, 0f);
            for (int i = 0; i < butterflyCenters.Length; i++)
            {
                GameObject bf = InstantiateArtModel(
                    "蝴蝶", decorRoot.transform, butterflyCenters[i], 0.72f, i * 90f,
                    false, false, butterflyFixRot, true, true, false, out _);
                if (bf != null)
                {
                    bf.name = $"Butterfly_{i + 1}";
                    bf.transform.position = butterflyCenters[i];
                    butterflyList.Add(bf.transform);
                }
            }

            return butterflyList;
        }

        private static void AttachScenicCurio(
            GameObject target, ScenicCurioKind kind, string displayName, AudioSource sfxSource, float range)
        {
            if (target == null) return;
            FarmInteractable curio = target.GetComponent<FarmInteractable>();
            if (curio == null) curio = target.AddComponent<FarmInteractable>();
            curio.propMode = FarmPropMode.ScenicCurio;
            curio.curioKind = kind;
            curio.curioDisplayName = displayName;
            curio.bonusSfxSource = sfxSource;
            curio.customRange = range;
            curio.highlightScaleMultiplier = 1.12f;
        }

        /// <summary>
        /// 在东侧开阔草地（(11.0, 0, 1.55)）建造「果蔬颜色分类台」（执行功能 + 规则理解训练）：
        /// - 暖木地垫 + 矮木展示台 + 绘本风摊位顶牌
        /// - 4 枚复用 3D 果蔬（红苹果、黄香蕉、红彩椒、甜橙子，红/黄交错摆放锻炼颜色识别）
        /// - 2 组高辨识度色标分类篮（红色果蔬篮 / 黄橙果蔬篮），各带色标底座与悬浮标识牌
        /// </summary>
        private static GameObject BuildProduceSortingStation(
            Transform parent, Vector3 center, Material matWood, Material matWoodLight, AudioSource sfxSource, Font uiFont)
        {
            GameObject stationRoot = new GameObject("ProduceSortingStation");
            stationRoot.transform.SetParent(parent, false);
            stationRoot.transform.position = center;
            stationRoot.transform.rotation = Quaternion.Euler(0f, -16f, 0f);

            Material matRedTag = GetOrCreateMat("Mat_SortRedBadge", new Color(0.92f, 0.28f, 0.24f), 0.25f);
            Material matYellowTag = GetOrCreateMat("Mat_SortYellowBadge", new Color(0.96f, 0.72f, 0.16f), 0.25f);
            Material matCreamBoard = GetOrCreateMat("Mat_SortCreamDeck", new Color(0.95f, 0.90f, 0.78f), 0.12f);

            // 1. 宽敞暖木小摊地垫（4.65m × 3.25m，无碰撞体，中间留出宽阔通道方便走近木台拿果蔬）
            CreatePart(PrimitiveType.Cube, "WoodenDeckBase", stationRoot.transform,
                new Vector3(0f, 0.025f, 0f), new Vector3(4.65f, 0.05f, 3.25f), matWoodLight, false);
            CreatePart(PrimitiveType.Cube, "CreamRunnerMat", stationRoot.transform,
                new Vector3(0f, 0.052f, 0f), new Vector3(4.32f, 0.012f, 2.92f), matCreamBoard, false);

            // 2. 加宽矮木果蔬展示台（靠北侧，宽 3.65m，桌面高 0.56m，45° 视角清晰大气）
            GameObject tableRoot = new GameObject("SortingDisplayTable");
            tableRoot.transform.SetParent(stationRoot.transform, false);
            tableRoot.transform.localPosition = new Vector3(0f, 0.05f, 0.96f);

            CreatePart(PrimitiveType.Cube, "TableTop", tableRoot.transform,
                new Vector3(0f, 0.52f, 0f), new Vector3(3.65f, 0.11f, 0.94f), matWoodLight, true);
            CreatePart(PrimitiveType.Cube, "TableTrimFront", tableRoot.transform,
                new Vector3(0f, 0.45f, -0.44f), new Vector3(3.60f, 0.08f, 0.07f), matWood, false);
            Vector3[] legOffsets =
            {
                new Vector3(-1.62f, 0.25f, -0.34f), new Vector3(1.62f, 0.25f, -0.34f),
                new Vector3(-1.62f, 0.25f, 0.34f),  new Vector3(1.62f, 0.25f, 0.34f)
            };
            for (int i = 0; i < legOffsets.Length; i++)
            {
                CreatePart(PrimitiveType.Cube, $"TableLeg_{i + 1}", tableRoot.transform,
                    legOffsets[i], new Vector3(0.14f, 0.50f, 0.14f), matWood, false);
            }

            // 摊位背板立柱与高挂绘本招牌（抬高至 1.80m，绝不遮挡桌面果蔬）
            CreatePart(PrimitiveType.Cube, "SignPostL", tableRoot.transform,
                new Vector3(-1.26f, 1.04f, 0.40f), new Vector3(0.10f, 1.18f, 0.10f), matWood, false);
            CreatePart(PrimitiveType.Cube, "SignPostR", tableRoot.transform,
                new Vector3(1.26f, 1.04f, 0.40f), new Vector3(0.10f, 1.18f, 0.10f), matWood, false);
            CreatePart(PrimitiveType.Cube, "SignBeam", tableRoot.transform,
                new Vector3(0f, 1.60f, 0.40f), new Vector3(2.74f, 0.11f, 0.12f), matWood, false);

            Color stallColor = new Color(0.22f, 0.56f, 0.38f, 0.95f);
            Transform stallLabel = CreateWorldLabel(
                tableRoot.transform, new Vector3(0f, 1.78f, 0.40f), new Vector2(276f, 52f),
                "☀ 果蔬颜色分类台", 23, stallColor, uiFont, out Image stallBg, out _);
            stallLabel.localScale = Vector3.one * 0.0086f;
            WorldBillboard stallBb = stallLabel.gameObject.AddComponent<WorldBillboard>();
            stallBb.backgroundImage = stallBg;
            stallBb.pillColor = stallColor;

            // 3. 在加宽桌面上交错摆放 4 枚更大更醒目的 3D 果蔬（红 / 黄橙 / 红 / 黄橙，拾取半径扩至 3.25m）
            string[] fbxNames = { "6. aple.fbx", "7. Banana.fbx", "5. paprika.fbx", "8. Orange.fbx" };
            string[] produceNames = { "红苹果", "黄香蕉", "红彩椒", "甜橙子" };
            ProduceColorCategory[] produceCats =
            {
                ProduceColorCategory.Red,
                ProduceColorCategory.YellowOrange,
                ProduceColorCategory.Red,
                ProduceColorCategory.YellowOrange
            };
            float[] produceHeights = { 0.56f, 0.62f, 0.58f, 0.56f };
            float[] produceXs = { -1.28f, -0.43f, 0.43f, 1.28f };
            float[] produceYaws = { 12f, -25f, 22f, -12f };

            for (int i = 0; i < fbxNames.Length; i++)
            {
                Vector3 localTablePos = new Vector3(produceXs[i], 0.575f, -0.02f);
                Vector3 worldPos = tableRoot.transform.TransformPoint(localTablePos);
                GameObject produce = InstantiateFarmPropModel(
                    fbxNames[i], tableRoot.transform, worldPos, produceHeights[i],
                    stationRoot.transform.eulerAngles.y + produceYaws[i], false, true);

                if (produce == null)
                {
                    Material fallbackMat = produceCats[i] == ProduceColorCategory.Red ? matRedTag : matYellowTag;
                    produce = CreatePart(PrimitiveType.Sphere, $"FallbackProduce_{i + 1}", tableRoot.transform,
                        localTablePos + new Vector3(0f, 0.24f, 0f), Vector3.one * 0.46f, fallbackMat, false);
                }

                produce.name = $"SortProduce_{i + 1}_{produceNames[i]}";
                FarmInteractable pi = produce.AddComponent<FarmInteractable>();
                pi.propMode = FarmPropMode.SortableProduce;
                pi.produceCategory = produceCats[i];
                pi.produceDisplayName = produceNames[i];
                pi.bonusSfxSource = sfxSource;
                pi.customRange = 3.25f;
                pi.highlightScaleMultiplier = 1.24f;
            }

            // 4. 在地垫前侧左右摆放 2 组加大色标果蔬分类篮（间距拉宽至 2.96m，中间直通木台拿水果零阻挡）
            BuildSingleSortingBasket(
                stationRoot.transform, new Vector3(-1.48f, 0.055f, -0.92f),
                ProduceColorCategory.Red, "红色果蔬篮", "● 红色果蔬篮",
                matRedTag, new Color(0.88f, 0.27f, 0.24f, 0.95f), sfxSource, uiFont);

            BuildSingleSortingBasket(
                stationRoot.transform, new Vector3(1.48f, 0.055f, -0.92f),
                ProduceColorCategory.YellowOrange, "黄橙果蔬篮", "● 黄橙果蔬篮",
                matYellowTag, new Color(0.90f, 0.62f, 0.14f, 0.96f), sfxSource, uiFont);

            return stationRoot;
        }

        private static void BuildSingleSortingBasket(
            Transform stationRoot, Vector3 localPos, ProduceColorCategory category,
            string basketName, string badgeLabel, Material colorPadMat, Color badgeColor,
            AudioSource sfxSource, Font uiFont)
        {
            GameObject basketRoot = new GameObject($"SortingBasket_{category}");
            basketRoot.transform.SetParent(stationRoot, false);
            basketRoot.transform.localPosition = localPos;
            basketRoot.transform.localRotation = Quaternion.identity;

            // 醒目加大色标圆垫，低龄儿童一眼区分颜色归属
            CreatePart(PrimitiveType.Cylinder, "ColorBasePad", basketRoot.transform,
                new Vector3(0f, 0.025f, 0f), new Vector3(1.42f, 0.028f, 1.42f), colorPadMat, false);

            GameObject artBasket = InstantiateArtModel(
                "篮子", basketRoot.transform, basketRoot.transform.position + Vector3.up * 0.05f,
                0.88f, stationRoot.eulerAngles.y, true, true);
            if (artBasket == null)
            {
                CreatePart(PrimitiveType.Cylinder, "FallbackBasketBody", basketRoot.transform,
                    new Vector3(0f, 0.36f, 0f), new Vector3(0.96f, 0.34f, 0.96f), colorPadMat, true);
            }

            // 2 个篮内落点锚点（加大果蔬并排稳稳坐在篮子中）
            List<Transform> slotAnchors = new List<Transform>();
            Vector3[] slotLocalPositions =
            {
                new Vector3(-0.22f, 0.56f, -0.05f),
                new Vector3(0.22f, 0.56f, 0.07f)
            };
            for (int i = 0; i < slotLocalPositions.Length; i++)
            {
                GameObject slot = new GameObject($"SortSlot_{i + 1}");
                slot.transform.SetParent(basketRoot.transform, false);
                slot.transform.localPosition = slotLocalPositions[i];
                slotAnchors.Add(slot.transform);
            }

            // 精致小巧色标牌（略微前置并缩小比例，绝不遮挡后方桌面上的果蔬）
            Transform labelTr = CreateWorldLabel(
                basketRoot.transform, new Vector3(0f, 1.18f, -0.22f), new Vector2(188f, 40f),
                badgeLabel, 20, badgeColor, uiFont, out Image badgeBg, out _);
            labelTr.localScale = Vector3.one * 0.0070f;
            WorldBillboard badgeBb = labelTr.gameObject.AddComponent<WorldBillboard>();
            badgeBb.backgroundImage = badgeBg;
            badgeBb.pillColor = badgeColor;

            FarmInteractable bi = basketRoot.AddComponent<FarmInteractable>();
            bi.propMode = FarmPropMode.SortingBasket;
            bi.produceCategory = category;
            bi.basketDisplayName = basketName;
            bi.basketSlotAnchors = slotAnchors;
            bi.bonusSfxSource = sfxSource;
            bi.customRange = 2.85f;
            bi.highlightScaleMultiplier = 1.12f;
        }

        /// <summary>
        /// 在右侧空地建造木栅栏围合的纯花朵茂密花田：
        /// - 低矮木栅栏（西侧留 2.0m 入口）+ 深色松软沃土床（不放绿色花丛）
        /// - 36 颗播种小芽 + 36 朵大小不一（0.48m~1.18m）、高低错落、密密麻麻的待开花朵
        /// - 播种前全隐藏；播完种冒出 36 颗嫩绿小芽；提水壶浇完水后 36 朵繁花波浪式盛开满整片花田！
        /// </summary>
        private static GameObject BuildFencedFlowerField(
            Transform parent, Vector3 center, Material matWood, Material matWoodLight, Material matSoil, Material matSproutGreen, AudioSource sfxSource)
        {
            GameObject patchRoot = new GameObject("SunnyFlowerPatch");
            patchRoot.transform.SetParent(parent, false);
            patchRoot.transform.position = center;

            const float halfW = 2.8f; // 总宽 5.6m
            const float halfD = 2.4f; // 总深 4.8m
            const float gateHalf = 1.0f; // 西侧入口宽 2.0m

            // 1. 深色松软沃土床
            CreatePart(PrimitiveType.Cube, "FlowerSoilBed", patchRoot.transform,
                new Vector3(0f, 0.02f, 0f), new Vector3(halfW * 2f - 0.22f, 0.06f, halfD * 2f - 0.22f), matSoil, false);

            // 2. 低矮木栅栏围栏（优先使用 LowPolyNaturePack Fence_05 + Fence_02 门柱，高 0.66m 不遮挡 45° 视线）
            GameObject fenceGroup = new GameObject("FlowerFieldFence");
            fenceGroup.transform.SetParent(patchRoot.transform, false);

            if (LoadLowPolyPrefab("Props/Fence_05") != null)
            {
                float wingLen = halfD - gateHalf;
                float wingCenterZ = gateHalf + wingLen * 0.5f;

                // 北侧 & 南侧（各 2 段拼接，总宽 5.6m）
                for (int i = 0; i < 2; i++)
                {
                    float x = (i == 0) ? -halfW * 0.5f : halfW * 0.5f;
                    InstantiateLowPolyFenceSegment("Props/Fence_05", fenceGroup.transform, center + new Vector3(x, 0f, halfD), halfW + 0.08f, 0.66f, 0f, true);
                    InstantiateLowPolyFenceSegment("Props/Fence_05", fenceGroup.transform, center + new Vector3(x, 0f, -halfD), halfW + 0.08f, 0.66f, 180f, true);
                }

                // 东侧（2 段拼接，总深 4.8m）
                for (int i = 0; i < 2; i++)
                {
                    float z = (i == 0) ? -halfD * 0.5f : halfD * 0.5f;
                    InstantiateLowPolyFenceSegment("Props/Fence_05", fenceGroup.transform, center + new Vector3(halfW, 0f, z), halfD + 0.08f, 0.66f, -90f, true);
                }

                // 西侧两翼（中间留 2.0m 敞开入口）
                InstantiateLowPolyFenceSegment("Props/Fence_05", fenceGroup.transform, center + new Vector3(-halfW, 0f, wingCenterZ), wingLen + 0.08f, 0.66f, 90f, true);
                InstantiateLowPolyFenceSegment("Props/Fence_05", fenceGroup.transform, center + new Vector3(-halfW, 0f, -wingCenterZ), wingLen + 0.08f, 0.66f, 90f, true);

                // 西侧入口双门柱与四角立柱
                InstantiateLowPolyPrefab("Props/Fence_02", fenceGroup.transform, center + new Vector3(-halfW, 0f, gateHalf), 0.84f, 0f, true, true, false);
                InstantiateLowPolyPrefab("Props/Fence_02", fenceGroup.transform, center + new Vector3(-halfW, 0f, -gateHalf), 0.84f, 0f, true, true, false);
                InstantiateLowPolyPrefab("Props/Fence_02", fenceGroup.transform, center + new Vector3(halfW, 0f, halfD), 0.76f, 0f, false, true, false);
                InstantiateLowPolyPrefab("Props/Fence_02", fenceGroup.transform, center + new Vector3(halfW, 0f, -halfD), 0.76f, 0f, false, true, false);
                InstantiateLowPolyPrefab("Props/Fence_02", fenceGroup.transform, center + new Vector3(-halfW, 0f, halfD), 0.76f, 0f, false, true, false);
                InstantiateLowPolyPrefab("Props/Fence_02", fenceGroup.transform, center + new Vector3(-halfW, 0f, -halfD), 0.76f, 0f, false, true, false);
            }
            else
            {
                for (int i = 0; i <= 4; i++)
                {
                    float x = Mathf.Lerp(-halfW, halfW, i / 4f);
                    CreatePart(PrimitiveType.Cube, $"Post_N_{i}", fenceGroup.transform, new Vector3(x, 0.32f, halfD), new Vector3(0.16f, 0.64f, 0.16f), matWood, false);
                    CreatePart(PrimitiveType.Cube, $"Post_S_{i}", fenceGroup.transform, new Vector3(x, 0.32f, -halfD), new Vector3(0.16f, 0.64f, 0.16f), matWood, false);
                }
                CreatePart(PrimitiveType.Cube, "Rail_N_Top", fenceGroup.transform, new Vector3(0f, 0.50f, halfD), new Vector3(halfW * 2f, 0.09f, 0.09f), matWoodLight, true);
                CreatePart(PrimitiveType.Cube, "Rail_N_Mid", fenceGroup.transform, new Vector3(0f, 0.26f, halfD), new Vector3(halfW * 2f, 0.09f, 0.09f), matWoodLight, false);
                CreatePart(PrimitiveType.Cube, "Rail_S_Top", fenceGroup.transform, new Vector3(0f, 0.50f, -halfD), new Vector3(halfW * 2f, 0.09f, 0.09f), matWoodLight, true);
                CreatePart(PrimitiveType.Cube, "Rail_S_Mid", fenceGroup.transform, new Vector3(0f, 0.26f, -halfD), new Vector3(halfW * 2f, 0.09f, 0.09f), matWoodLight, false);

                for (int i = 1; i <= 2; i++)
                {
                    float z = Mathf.Lerp(-halfD, halfD, i / 3f);
                    CreatePart(PrimitiveType.Cube, $"Post_E_{i}", fenceGroup.transform, new Vector3(halfW, 0.32f, z), new Vector3(0.16f, 0.64f, 0.16f), matWood, false);
                }
                CreatePart(PrimitiveType.Cube, "Rail_E_Top", fenceGroup.transform, new Vector3(halfW, 0.50f, 0f), new Vector3(0.09f, 0.09f, halfD * 2f), matWoodLight, true);
                CreatePart(PrimitiveType.Cube, "Rail_E_Mid", fenceGroup.transform, new Vector3(halfW, 0.26f, 0f), new Vector3(0.09f, 0.09f, halfD * 2f), matWoodLight, false);

                float wingLen = halfD - gateHalf;
                float wingCenterZ = gateHalf + wingLen * 0.5f;
                CreatePart(PrimitiveType.Cube, "GatePost_N", fenceGroup.transform, new Vector3(-halfW, 0.38f, gateHalf), new Vector3(0.20f, 0.76f, 0.20f), matWood, true);
                CreatePart(PrimitiveType.Cube, "GatePost_S", fenceGroup.transform, new Vector3(-halfW, 0.38f, -gateHalf), new Vector3(0.20f, 0.76f, 0.20f), matWood, true);
                CreatePart(PrimitiveType.Cube, "Rail_WN_Top", fenceGroup.transform, new Vector3(-halfW, 0.50f, wingCenterZ), new Vector3(0.09f, 0.09f, wingLen), matWoodLight, true);
                CreatePart(PrimitiveType.Cube, "Rail_WN_Mid", fenceGroup.transform, new Vector3(-halfW, 0.26f, wingCenterZ), new Vector3(0.09f, 0.09f, wingLen), matWoodLight, false);
                CreatePart(PrimitiveType.Cube, "Rail_WS_Top", fenceGroup.transform, new Vector3(-halfW, 0.50f, -wingCenterZ), new Vector3(0.09f, 0.09f, wingLen), matWoodLight, true);
                CreatePart(PrimitiveType.Cube, "Rail_WS_Mid", fenceGroup.transform, new Vector3(-halfW, 0.26f, -wingCenterZ), new Vector3(0.09f, 0.09f, wingLen), matWoodLight, false);
            }

            // 3. 生成 72 朵娇俏茂密、大小错落（0.28m ~ 0.62m）的花朵与对应的 72 颗播种嫩绿小芽
            // 按列（从西侧入口向东）有序排列，播种与浇水绽放时形成漂亮的由近及远波浪花海动画！
            List<Transform> patchFlowers = new List<Transform>();
            List<Vector3> fullScales = new List<Vector3>();
            List<Transform> patchSprouts = new List<Transform>();

            const int cols = 9;
            const int rows = 8;
            int idx = 0;
            for (int c = 0; c < cols; c++)
            {
                for (int r = 0; r < rows; r++)
                {
                    idx++;
                    float baseX = Mathf.Lerp(-2.34f, 2.34f, c / (float)(cols - 1));
                    float baseZ = Mathf.Lerp(-1.94f, 1.94f, r / (float)(rows - 1));

                    // 确定性自然微偏移与丰富高低错落（避免死板棋盘格）
                    float jitterX = Mathf.Sin(idx * 2.17f + c * 0.9f) * 0.16f;
                    float jitterZ = Mathf.Cos(idx * 1.73f + r * 1.1f) * 0.14f;
                    float localX = Mathf.Clamp(baseX + jitterX, -2.44f, 2.44f);
                    float localZ = Mathf.Clamp(baseZ + jitterZ, -2.04f, 2.04f);

                    float sizeFactor = 0.5f + 0.5f * Mathf.Sin(idx * 1.91f + c * 0.7f);
                    float matureHeight = Mathf.Lerp(0.28f, 0.62f, sizeFactor);
                    float yaw = (idx * 53f + r * 29f) % 360f;

                    Vector3 worldPos = center + new Vector3(localX, 0.04f, localZ);

                    // 3a. 播种阶段冒出的嫩绿小芽苗（双叶小嫩芽，不含粉色花瓣）
                    GameObject sproutObj = new GameObject($"PatchSprout_{idx}");
                    sproutObj.transform.SetParent(patchRoot.transform, false);
                    sproutObj.transform.position = worldPos;
                    sproutObj.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
                    CreatePart(PrimitiveType.Cylinder, "Stem", sproutObj.transform, new Vector3(0f, 0.07f, 0f), new Vector3(0.045f, 0.07f, 0.045f), matSproutGreen, false);
                    GameObject leafL = CreatePart(PrimitiveType.Sphere, "LeafL", sproutObj.transform, new Vector3(-0.07f, 0.14f, 0f), new Vector3(0.14f, 0.045f, 0.08f), matSproutGreen, false);
                    leafL.transform.localRotation = Quaternion.Euler(0f, 0f, 26f);
                    GameObject leafR = CreatePart(PrimitiveType.Sphere, "LeafR", sproutObj.transform, new Vector3(0.07f, 0.14f, 0f), new Vector3(0.14f, 0.045f, 0.08f), matSproutGreen, false);
                    leafR.transform.localRotation = Quaternion.Euler(0f, 0f, -26f);
                    sproutObj.transform.localScale = Vector3.one * Mathf.Lerp(0.62f, 0.92f, sizeFactor);
                    patchSprouts.Add(sproutObj.transform);
                    sproutObj.SetActive(false);

                    // 3b. 浇水盛开的真实 3D 花朵（场景生成即隐藏，绝不提前盛开！）
                    GameObject flowerObj = InstantiateArtModel("花朵", patchRoot.transform, worldPos, matureHeight, yaw, false, true);
                    if (flowerObj != null)
                    {
                        flowerObj.name = $"PatchFlower_{idx}";
                        patchFlowers.Add(flowerObj.transform);
                        fullScales.Add(flowerObj.transform.localScale);

                        flowerObj.transform.localScale = Vector3.zero;
                        flowerObj.SetActive(false);
                    }
                }
            }

            FarmInteractable patchInteract = patchRoot.AddComponent<FarmInteractable>();
            patchInteract.propMode = FarmPropMode.FlowerPatch;
            patchInteract.patchFlowers = patchFlowers;
            patchInteract.flowerFullScales = fullScales;
            patchInteract.patchSprouts = patchSprouts;
            patchInteract.maxGrowthStage = 2;
            patchInteract.bonusSfxSource = sfxSource;
            patchInteract.customRange = 4.8f;

            return patchRoot;
        }

        /// <summary>
        /// 严格对标概念效果图布置 LowPolyNaturePack 村落道具与植被：
        /// - 中央十字路牌（小奥与阿狸之间）+ 4 盏对称暖光路灯
        /// - 左下与左中木桩 + 可爱红顶蘑菇
        /// - 沿弯曲泥土小径边缘自动密布 110+ 簇 3D 青草与小雏菊野花（通过 EvaluatePathSignedDistance 严格避开泥土路与花田内部）
        /// - 4 棵标志性粉色花树 + 北/西/东三面层次丰富的翠绿森林（南侧完全通透不遮挡镜头）
        /// </summary>
        private static void BuildLowPolyNatureEnvironment(Transform envParent, AudioSource sfxSource)
        {
            if (!AssetDatabase.IsValidFolder(LowPolyPrefabRoot)) return;

            GameObject lpRoot = new GameObject("LowPolyNatureEnvironment");
            lpRoot.transform.SetParent(envParent, false);

            // 1. 中央十字路口木质路牌（置于小奥与阿狸中间，箭头指向东侧花田；挂载 Q 弹科普彩蛋）
            GameObject pointer = InstantiateLowPolyPrefab(
                "Props/Pointer_01", lpRoot.transform, new Vector3(0.0f, 0f, -2.65f),
                1.65f, 0f, false, true, false);
            if (pointer != null)
            {
                pointer.name = "VillageSignpost";
                AttachScenicCurio(pointer, ScenicCurioKind.WoodenSignpost, "十字路口小路牌", sfxSource, 2.75f);
            }

            // 2. 四盏对称暖光木质路灯（环抱中央十字路口，与效果图构图 1:1 一致）
            Vector3[] lanternPositions =
            {
                new Vector3(-2.85f, 0f, -0.35f),
                new Vector3(2.85f, 0f, -0.35f),
                new Vector3(-2.85f, 0f, -5.05f),
                new Vector3(2.85f, 0f, -5.05f)
            };
            float[] lanternYaws = { 10f, 170f, 15f, 165f };
            for (int i = 0; i < lanternPositions.Length; i++)
            {
                GameObject lantern = InstantiateLowPolyPrefab(
                    "Props/Lantern_01", lpRoot.transform, lanternPositions[i],
                    2.45f, lanternYaws[i], true, true, false);
                if (lantern != null)
                {
                    lantern.name = $"FarmLantern_{i + 1}";
                    GameObject glowObj = new GameObject("WarmGlow");
                    glowObj.transform.SetParent(lantern.transform, false);
                    glowObj.transform.localPosition = new Vector3(0.42f, 2.08f, 0f);
                    Light pt = glowObj.AddComponent<Light>();
                    pt.type = LightType.Point;
                    pt.color = new Color(1f, 0.85f, 0.56f);
                    pt.intensity = 1.45f;
                    pt.range = 5.5f;
                    pt.shadows = LightShadows.None;
                }
            }

            // 3. 效果图标志性木桩与红顶小蘑菇（全部 4 朵路边红蘑菇挂载按 E Q 弹 + 阿狸趣味小科普彩蛋）
            InstantiateLowPolyPrefab("Nature/Stump_01", lpRoot.transform, new Vector3(-6.2f, 0f, -7.8f), 0.72f, 18f, true, true, false);
            GameObject m1 = InstantiateLowPolyPrefab("Nature/Mushroom_06", lpRoot.transform, new Vector3(-5.15f, 0f, -8.35f), 0.42f, 25f, false, true, false);
            AttachScenicCurio(m1, ScenicCurioKind.RedMushroom, "红伞小蘑菇", sfxSource, 2.4f);
            GameObject m2 = InstantiateLowPolyPrefab("Nature/Mushroom_06", lpRoot.transform, new Vector3(-4.55f, 0f, -7.85f), 0.36f, 110f, false, true, false);
            AttachScenicCurio(m2, ScenicCurioKind.RedMushroom, "小红蘑菇", sfxSource, 2.4f);

            InstantiateLowPolyPrefab("Nature/Stump_02", lpRoot.transform, new Vector3(-12.6f, 0f, 1.3f), 0.62f, 80f, true, true, false);
            GameObject m3 = InstantiateLowPolyPrefab("Nature/Mushroom_06", lpRoot.transform, new Vector3(-13.6f, 0f, -0.6f), 0.34f, 40f, false, true, false);
            AttachScenicCurio(m3, ScenicCurioKind.RedMushroom, "林边小红蘑菇", sfxSource, 2.4f);
            GameObject m4 = InstantiateLowPolyPrefab("Nature/Mushroom_06", lpRoot.transform, new Vector3(13.6f, 0f, 0.9f), 0.36f, -35f, false, true, false);
            AttachScenicCurio(m4, ScenicCurioKind.RedMushroom, "东侧小红蘑菇", sfxSource, 2.4f);

            // 4. 翠绿灌木丛（点缀南侧围栏底角与外围边缘，增加画面前景层次）
            GameObject bushRoot = new GameObject("MeadowBushes");
            bushRoot.transform.SetParent(lpRoot.transform, false);
            string[] bushPrefabs = { "Nature/Bush_01", "Nature/Bush_02", "Nature/Bush_03", "Nature/Bush_04" };
            Vector3[] bushCoords =
            {
                new Vector3(-13.8f, 0f, -10.8f), new Vector3(-11.4f, 0f, -11.2f),
                new Vector3(13.8f, 0f, -10.8f),  new Vector3(11.6f, 0f, -11.3f),
                new Vector3(-13.6f, 0f, 9.6f),   new Vector3(-7.6f, 0f, 11.4f),
                new Vector3(7.4f, 0f, 11.4f),    new Vector3(13.5f, 0f, 9.8f),
                new Vector3(-13.5f, 0f, -2.0f),  new Vector3(13.6f, 0f, -1.2f)
            };
            for (int i = 0; i < bushCoords.Length; i++)
            {
                float h = 0.88f + (i % 3) * 0.22f;
                InstantiateLowPolyPrefab(bushPrefabs[i % bushPrefabs.Length], bushRoot.transform, bushCoords[i], h, i * 51f, false, true, false);
            }

            // 5. 高密度立体草地：沿弯曲泥土路边缘与空地自然密布 3D 低模青草簇（自动避开道路、花田与建筑）
            GameObject grassRoot = new GameObject("MeadowGrassTufts");
            grassRoot.transform.SetParent(lpRoot.transform, false);
            string[] grassPrefabs =
            {
                "Nature/Grass_01", "Nature/Grass_02", "Nature/Grass_03", "Nature/Grass_04",
                "Nature/Grass_05", "Nature/Grass_06", "Nature/Grass_07", "Nature/Grass_08",
                "Nature/Grass_09", "Nature/Grass_10", "Nature/Grass_11", "Nature/Grass_12"
            };

            GameObject wildFlowerRoot = new GameObject("PerimeterWildflowers");
            wildFlowerRoot.transform.SetParent(lpRoot.transform, false);
            string[] wildFlowerPrefabs =
            {
                "Nature/Flower_01", "Nature/Flower_02", "Nature/Flower_03", "Nature/Flower_04",
                "Nature/Flower_05", "Nature/Flower_06", "Nature/Flower_08", "Nature/Flower_10"
            };

            int grassIdx = 0;
            int flowerIdx = 0;
            for (float gx = -13.8f; gx <= 13.8f; gx += 1.65f)
            {
                for (float gz = -11.0f; gz <= 11.2f; gz += 1.65f)
                {
                    grassIdx++;
                    float jx = Mathf.Sin(grassIdx * 2.31f + gz * 0.7f) * 0.58f;
                    float jz = Mathf.Cos(grassIdx * 1.87f + gx * 0.9f) * 0.58f;
                    float wx = gx + jx;
                    float wz = gz + jz;

                    // 严格避开：泥土路内部、右下互动花田区域、建筑与风车脚下
                    float pathD = EvaluatePathSignedDistance(wx, wz);
                    if (pathD < 0.42f) continue;
                    if (IsInsideReservedFarmZone(wx, wz)) continue;

                    // 紧贴泥土路边缘（0.42~1.8m）生成率更高，营造效果图里“草叶轻拂泥路”的毛茸茸手感
                    bool nearPath = pathD < 1.85f;
                    float hash = Mathf.Abs(Mathf.Sin(wx * 12.9898f + wz * 78.233f) * 43758.5453f) % 1f;
                    if (!nearPath && hash > 0.52f) continue;
                    if (nearPath && hash > 0.80f) continue;

                    float h = nearPath
                        ? Mathf.Lerp(0.24f, 0.38f, (grassIdx % 5) / 4f)
                        : Mathf.Lerp(0.28f, 0.46f, (grassIdx % 5) / 4f);
                    InstantiateLowPolyPrefab(
                        grassPrefabs[grassIdx % grassPrefabs.Length], grassRoot.transform,
                        new Vector3(wx, 0f, wz), h, (grassIdx * 43f) % 360f, false, true, false);

                    // 约 22% 的草丛旁点缀 1 簇精致小白/小黄/浅蓝野花（绝不进花田）
                    if (hash < 0.20f)
                    {
                        flowerIdx++;
                        float fh = 0.32f + (flowerIdx % 3) * 0.08f;
                        InstantiateLowPolyPrefab(
                            wildFlowerPrefabs[flowerIdx % wildFlowerPrefabs.Length], wildFlowerRoot.transform,
                            new Vector3(wx + 0.28f, 0f, wz - 0.22f), fh, (flowerIdx * 67f) % 360f, false, true, false);
                    }
                }
            }

            // 效果图重点野花丛点缀（左下草坪、右下角花田外、东北大风车草地）
            Vector3[] accentWildflowers =
            {
                new Vector3(-8.2f, 0f, -7.8f), new Vector3(-7.4f, 0f, -7.3f),
                new Vector3(4.2f, 0f, -8.2f),  new Vector3(5.0f, 0f, -8.6f),
                new Vector3(11.8f, 0f, 3.6f),  new Vector3(12.5f, 0f, 4.3f)
            };
            for (int i = 0; i < accentWildflowers.Length; i++)
            {
                InstantiateLowPolyPrefab(
                    wildFlowerPrefabs[i % wildFlowerPrefabs.Length], wildFlowerRoot.transform,
                    accentWildflowers[i], 0.42f, i * 55f, false, true, false);
            }

            // 6. 效果图圆润装饰山石（右下花田前、左侧围栏外、远景角落）
            GameObject rockRoot = new GameObject("ScenicRocks");
            rockRoot.transform.SetParent(lpRoot.transform, false);
            InstantiateLowPolyPrefab("Nature/Rock_03", rockRoot.transform, new Vector3(7.4f, 0f, -8.6f), 0.72f, 22f, false, true, false);
            InstantiateLowPolyPrefab("Nature/Rock_02", rockRoot.transform, new Vector3(6.4f, 0f, -9.0f), 0.38f, 80f, false, true, false);
            InstantiateLowPolyPrefab("Nature/Rock_03", rockRoot.transform, new Vector3(-14.2f, 0f, -1.2f), 0.66f, 45f, false, true, false);
            InstantiateLowPolyPrefab("Nature/Rock_01", rockRoot.transform, new Vector3(-12.8f, 0f, 10.8f), 0.75f, 15f, false, true, false);
            InstantiateLowPolyPrefab("Nature/Rock_04", rockRoot.transform, new Vector3(13.2f, 0f, 10.6f), 0.85f, -35f, false, true, false);
            InstantiateLowPolyPrefab("Nature/BigRock_01", rockRoot.transform, new Vector3(-18.2f, 0f, 12.6f), 3.0f, 25f, false, true, false);
            InstantiateLowPolyPrefab("Nature/BigRock_02", rockRoot.transform, new Vector3(18.5f, 0f, 11.8f), 2.9f, -45f, false, true, false);

            // 7. 效果图 4 棵标志性粉色樱花/花树 + 北/西/东三面层次丰富的翠绿远景森林（南侧不放高树，绝不挡镜头）
            GameObject forestRoot = new GameObject("OuterWoodlandBackdrop");
            forestRoot.transform.SetParent(lpRoot.transform, false);

            // 4 棵浪漫粉色花树（1:1 对标效果图左中、左上、右上、右中四个视觉焦点！）
            InstantiateLowPolyPrefab("Nature/Tree_04", forestRoot.transform, new Vector3(-14.2f, 0f, 3.0f), 5.6f, 25f, false, true, false);
            InstantiateLowPolyPrefab("Nature/Tree_04", forestRoot.transform, new Vector3(-6.4f, 0f, 10.6f), 5.4f, 110f, false, true, false);
            InstantiateLowPolyPrefab("Nature/Tree_04", forestRoot.transform, new Vector3(6.4f, 0f, 10.6f), 5.4f, -45f, false, true, false);
            InstantiateLowPolyPrefab("Nature/Tree_05", forestRoot.transform, new Vector3(14.3f, 0f, 3.2f), 5.5f, -80f, false, true, false);

            // 松树与圆冠阔叶树交错排布（贴合效果图天际线的松树+圆树节奏，彻底排除枯树）
            string[] pineAndLeafTrees =
            {
                "Nature/Tree_18", "Nature/Tree_10", "Nature/Tree_19", "Nature/Tree_06",
                "Nature/Tree_20", "Nature/Tree_12", "Nature/Tree_01", "Nature/Tree_22",
                "Nature/Tree_07", "Nature/Tree_11", "Nature/Tree_23"
            };
            Vector3[] backdropTreeCoords =
            {
                // 北侧天际线第一排（z = 14.5 ~ 16.5）
                new Vector3(-16.8f, 0f, 14.8f), new Vector3(-13.0f, 0f, 15.2f), new Vector3(-9.2f, 0f, 15.6f),
                new Vector3(-5.0f, 0f, 15.8f),  new Vector3(5.0f, 0f, 15.8f),   new Vector3(9.2f, 0f, 15.4f),
                new Vector3(13.2f, 0f, 15.2f),  new Vector3(16.8f, 0f, 14.8f),
                // 北侧天际线第二排远山层次（z = 19.2 ~ 20.8）
                new Vector3(-15.0f, 0f, 19.6f), new Vector3(-10.4f, 0f, 20.4f), new Vector3(-5.8f, 0f, 20.0f),
                new Vector3(-1.8f, 0f, 20.8f),  new Vector3(2.2f, 0f, 20.6f),   new Vector3(6.4f, 0f, 20.0f),
                new Vector3(11.0f, 0f, 20.4f),  new Vector3(15.2f, 0f, 19.6f),
                // 西侧林带（x = -16.8 ~ -21.0）
                new Vector3(-16.8f, 0f, 10.6f), new Vector3(-17.4f, 0f, 6.2f),  new Vector3(-17.6f, 0f, 0.8f),
                new Vector3(-17.8f, 0f, -4.6f), new Vector3(-17.2f, 0f, -9.8f),
                new Vector3(-20.8f, 0f, 8.2f),  new Vector3(-21.0f, 0f, -1.6f),
                // 东侧林带（x = 16.8 ~ 21.0）
                new Vector3(16.8f, 0f, 10.6f),  new Vector3(17.4f, 0f, 6.2f),   new Vector3(17.6f, 0f, 0.6f),
                new Vector3(17.8f, 0f, -4.8f),  new Vector3(17.2f, 0f, -9.8f),
                new Vector3(20.8f, 0f, 8.0f),   new Vector3(21.0f, 0f, -1.8f)
            };
            for (int i = 0; i < backdropTreeCoords.Length; i++)
            {
                float h = 5.6f + (i % 4) * 1.1f;
                InstantiateLowPolyPrefab(pineAndLeafTrees[i % pineAndLeafTrees.Length], forestRoot.transform, backdropTreeCoords[i], h, i * 47f, false, true, false);
            }
        }

        /// <summary>
        /// 判断坐标是否位于建筑、互动花田、风车、手推车或角色出生区等保留区域，避免草簇穿模。
        /// </summary>
        private static bool IsInsideReservedFarmZone(float wx, float wz)
        {
            // 右下互动花田及入口工具区（含围栏缓冲区）
            if (wx >= 4.6f && wx <= 13.0f && wz >= -8.0f && wz <= -1.2f) return true;
            // 东侧果蔬颜色分类台草坪缓冲区（适配放大版 4.65×3.25m 木地垫，防止野草穿模）
            if (wx >= 7.8f && wx <= 13.4f && wz >= -0.9f && wz <= 3.9f) return true;
            // 西侧温馨木屋 & 左下丰收手推车区
            if (wx >= -13.2f && wx <= -6.8f && wz >= -8.0f && wz <= -0.2f) return true;
            // 西北红顶谷仓
            if (wx >= -13.2f && wx <= -7.2f && wz >= 4.5f && wz <= 10.2f) return true;
            // 3 座大风车基座
            if (Vector2.Distance(new Vector2(wx, wz), new Vector2(-6.3f, 2.0f)) < 2.2f) return true;
            if (Vector2.Distance(new Vector2(wx, wz), new Vector2(6.2f, 2.0f)) < 2.2f) return true;
            if (Vector2.Distance(new Vector2(wx, wz), new Vector2(10.6f, 7.6f)) < 2.5f) return true;
            // 4 棵苹果树树干
            if (Vector2.Distance(new Vector2(wx, wz), new Vector2(-2.9f, 4.2f)) < 1.3f) return true;
            if (Vector2.Distance(new Vector2(wx, wz), new Vector2(2.9f, 4.2f)) < 1.3f) return true;
            if (Vector2.Distance(new Vector2(wx, wz), new Vector2(-2.8f, 8.6f)) < 1.3f) return true;
            if (Vector2.Distance(new Vector2(wx, wz), new Vector2(2.8f, 8.6f)) < 1.3f) return true;
            // 4 盏路灯与左下木桩
            if (Vector2.Distance(new Vector2(wx, wz), new Vector2(-6.2f, -7.8f)) < 1.8f) return true;
            return false;
        }

        private static GameObject LoadLowPolyPrefab(string relativePathNoExt)
        {
            string fullPath = $"{LowPolyPrefabRoot}/{relativePathNoExt}.prefab";
            return AssetDatabase.LoadAssetAtPath<GameObject>(fullPath);
        }

        /// <summary>
        /// 实例化 LowPolyNaturePack 预制体：自动剥离自带 MeshCollider（防卡脚），
        /// 按目标高度或水平跨度均匀缩放并精准落地，按需生成简洁 BoxCollider。
        /// </summary>
        private static GameObject InstantiateLowPolyPrefab(
            string relativePathNoExt, Transform parent, Vector3 pos, float targetSize,
            float yawDegrees, bool addBoxCollider, bool alignToGround, bool scaleByHorizontalSpan)
        {
            GameObject prefab = LoadLowPolyPrefab(relativePathNoExt);
            if (prefab == null) return null;

            string shortName = System.IO.Path.GetFileName(relativePathNoExt);
            GameObject wrapper = new GameObject($"LP_{shortName}");
            wrapper.transform.SetParent(parent, false);
            wrapper.transform.position = pos;
            wrapper.transform.rotation = Quaternion.identity;

            GameObject inst = PrefabUtility.InstantiatePrefab(prefab, wrapper.transform) as GameObject;
            if (inst == null)
            {
                Object.DestroyImmediate(wrapper);
                return null;
            }

            // 解包并移除低模自带的 MeshCollider，避免草丛/石板/树冠绊脚
            if (PrefabUtility.IsAnyPrefabInstanceRoot(inst))
            {
                PrefabUtility.UnpackPrefabInstance(inst, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            }
            Collider[] existingCols = inst.GetComponentsInChildren<Collider>(true);
            for (int i = 0; i < existingCols.Length; i++)
            {
                Object.DestroyImmediate(existingCols[i]);
            }

            inst.transform.localPosition = Vector3.zero;
            inst.transform.localRotation = prefab.transform.localRotation;
            inst.transform.localScale = prefab.transform.localScale;

            Renderer[] renderers = inst.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length > 0)
            {
                Bounds bounds = renderers[0].bounds;
                for (int i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);

                float refDim = scaleByHorizontalSpan
                    ? Mathf.Max(bounds.size.x, bounds.size.z, 0.001f)
                    : Mathf.Max(bounds.size.y, 0.001f);
                float scaleFactor = targetSize / refDim;
                inst.transform.localScale = prefab.transform.localScale * scaleFactor;

                Bounds scaledBounds = renderers[0].bounds;
                for (int i = 1; i < renderers.Length; i++) scaledBounds.Encapsulate(renderers[i].bounds);

                Vector3 delta = new Vector3(
                    pos.x - scaledBounds.center.x,
                    alignToGround ? (pos.y - scaledBounds.min.y) : (pos.y - scaledBounds.center.y),
                    pos.z - scaledBounds.center.z);
                inst.transform.position += delta;

                if (addBoxCollider)
                {
                    BoxCollider box = wrapper.AddComponent<BoxCollider>();
                    box.size = new Vector3(
                        Mathf.Max(0.45f, scaledBounds.size.x * 0.82f),
                        Mathf.Max(0.5f, scaledBounds.size.y),
                        Mathf.Max(0.45f, scaledBounds.size.z * 0.82f));
                    box.center = new Vector3(0f, box.size.y * 0.5f, 0f);
                }
            }

            wrapper.transform.rotation = Quaternion.Euler(0f, yawDegrees, 0f);
            return wrapper;
        }

        /// <summary>
        /// 实例化 LowPolyNaturePack 木栅栏段：分别精准匹配 X 长度与 Y 高度，保证围栏无缝衔接。
        /// </summary>
        private static GameObject InstantiateLowPolyFenceSegment(
            string relativePathNoExt, Transform parent, Vector3 pos, float targetLengthX,
            float targetHeightY, float yawDegrees, bool addBoxCollider)
        {
            GameObject prefab = LoadLowPolyPrefab(relativePathNoExt);
            if (prefab == null) return null;

            GameObject wrapper = new GameObject($"FenceSeg_{System.IO.Path.GetFileName(relativePathNoExt)}");
            wrapper.transform.SetParent(parent, false);
            wrapper.transform.position = pos;
            wrapper.transform.rotation = Quaternion.identity;

            GameObject inst = PrefabUtility.InstantiatePrefab(prefab, wrapper.transform) as GameObject;
            if (inst == null)
            {
                Object.DestroyImmediate(wrapper);
                return null;
            }

            if (PrefabUtility.IsAnyPrefabInstanceRoot(inst))
            {
                PrefabUtility.UnpackPrefabInstance(inst, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            }
            Collider[] cols = inst.GetComponentsInChildren<Collider>(true);
            for (int i = 0; i < cols.Length; i++) Object.DestroyImmediate(cols[i]);

            inst.transform.localPosition = Vector3.zero;
            inst.transform.localRotation = prefab.transform.localRotation;
            inst.transform.localScale = prefab.transform.localScale;

            Renderer[] renderers = inst.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length > 0)
            {
                Bounds bounds = renderers[0].bounds;
                for (int i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);

                float sx = targetLengthX / Mathf.Max(bounds.size.x, 0.001f);
                float sy = targetHeightY / Mathf.Max(bounds.size.y, 0.001f);
                float sz = sy;
                Vector3 baseScl = prefab.transform.localScale;
                inst.transform.localScale = new Vector3(baseScl.x * sx, baseScl.y * sy, baseScl.z * sz);

                Bounds scaled = renderers[0].bounds;
                for (int i = 1; i < renderers.Length; i++) scaled.Encapsulate(renderers[i].bounds);

                inst.transform.position += new Vector3(
                    pos.x - scaled.center.x,
                    pos.y - scaled.min.y,
                    pos.z - scaled.center.z);

                if (addBoxCollider)
                {
                    BoxCollider box = wrapper.AddComponent<BoxCollider>();
                    box.size = new Vector3(targetLengthX, targetHeightY, Mathf.Max(0.24f, scaled.size.z));
                    box.center = new Vector3(0f, targetHeightY * 0.5f, 0f);
                }
            }

            wrapper.transform.rotation = Quaternion.Euler(0f, yawDegrees, 0f);
            return wrapper;
        }

        /// <summary>
        /// 实例化 Assets/Art/Models/农场物品模型 中的 Blender FBX 道具：
        /// 自动保留内置多槽彩色 URP 材质，彻底清除 Blender 导出的多余 Camera / Light 子物体，
        /// 按目标高度精准缩放并贴地对齐。
        /// </summary>
        private static GameObject InstantiateFarmPropModel(
            string fbxFileName, Transform parent, Vector3 pos, float targetHeight,
            float yawDegrees, bool addBoxCollider, bool alignToGround)
        {
            string assetPath = $"{FarmPropModelRoot}/{fbxFileName}";
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
            if (prefab == null) return null;

            string safeName = System.IO.Path.GetFileNameWithoutExtension(fbxFileName).Replace(" ", "_");
            GameObject wrapper = new GameObject($"FarmProp_{safeName}");
            wrapper.transform.SetParent(parent, false);
            wrapper.transform.position = pos;
            wrapper.transform.rotation = Quaternion.identity;

            GameObject inst = PrefabUtility.InstantiatePrefab(prefab, wrapper.transform) as GameObject;
            if (inst == null)
            {
                Object.DestroyImmediate(wrapper);
                return null;
            }

            if (PrefabUtility.IsAnyPrefabInstanceRoot(inst))
            {
                PrefabUtility.UnpackPrefabInstance(inst, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            }

            // 彻底移除 Blender FBX 内置的多余 Camera 与 Light 节点，防止干扰主摄像机和光照
            Camera[] strayCams = inst.GetComponentsInChildren<Camera>(true);
            for (int i = 0; i < strayCams.Length; i++)
            {
                if (strayCams[i] != null && strayCams[i].gameObject != inst)
                    Object.DestroyImmediate(strayCams[i].gameObject);
                else if (strayCams[i] != null)
                    Object.DestroyImmediate(strayCams[i]);
            }
            Light[] strayLights = inst.GetComponentsInChildren<Light>(true);
            for (int i = 0; i < strayLights.Length; i++)
            {
                if (strayLights[i] != null && strayLights[i].gameObject != inst)
                    Object.DestroyImmediate(strayLights[i].gameObject);
                else if (strayLights[i] != null)
                    Object.DestroyImmediate(strayLights[i]);
            }
            AudioListener[] strayListeners = inst.GetComponentsInChildren<AudioListener>(true);
            for (int i = 0; i < strayListeners.Length; i++)
            {
                if (strayListeners[i] != null) Object.DestroyImmediate(strayListeners[i]);
            }

            inst.transform.localPosition = Vector3.zero;
            inst.transform.localRotation = prefab.transform.localRotation;
            inst.transform.localScale = prefab.transform.localScale;

            Renderer[] renderers = inst.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length > 0)
            {
                Bounds bounds = renderers[0].bounds;
                for (int i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);

                float refHeight = Mathf.Max(bounds.size.y, 0.001f);
                float scaleFactor = targetHeight / refHeight;
                inst.transform.localScale = prefab.transform.localScale * scaleFactor;

                Bounds scaledBounds = renderers[0].bounds;
                for (int i = 1; i < renderers.Length; i++) scaledBounds.Encapsulate(renderers[i].bounds);

                Vector3 delta = new Vector3(
                    pos.x - scaledBounds.center.x,
                    alignToGround ? (pos.y - scaledBounds.min.y) : (pos.y - scaledBounds.center.y),
                    pos.z - scaledBounds.center.z);
                inst.transform.position += delta;

                if (addBoxCollider)
                {
                    BoxCollider box = wrapper.AddComponent<BoxCollider>();
                    box.size = new Vector3(
                        Mathf.Max(0.45f, scaledBounds.size.x * 0.80f),
                        Mathf.Max(0.45f, scaledBounds.size.y),
                        Mathf.Max(0.45f, scaledBounds.size.z * 0.80f));
                    box.center = new Vector3(0f, box.size.y * 0.5f, 0f);
                }
            }

            wrapper.transform.rotation = Quaternion.Euler(0f, yawDegrees, 0f);
            return wrapper;
        }

        private static GameObject InstantiateArtModel(
            string folderName, Transform parent, Vector3 pos, float targetSize,
            float yawDegrees, bool addBoxCollider, bool alignToGround)
        {
            return InstantiateArtModel(
                folderName, parent, pos, targetSize, yawDegrees, addBoxCollider, alignToGround,
                null, false, false, false, out _);
        }

        /// <summary>
        /// 自动从 Assets/Art/Models/<folderName> 加载 FBX 模型，保留模型原有轴向旋转，绑定 .fbm 贴图为 URP Lit 材质，
        /// 按目标尺寸统一缩放并精准落地对齐（alignToGround=true 时底部贴合 pos.y）；
        /// 支持自动解包并创建蝴蝶双翼枢轴（setupButterflyWings）或分体风车风叶枢轴（setupWindmillBlade）。
        /// </summary>
        private static GameObject InstantiateArtModel(
            string folderName, Transform parent, Vector3 pos, float targetSize,
            float yawDegrees, bool addBoxCollider, bool alignToGround,
            Quaternion? extraLocalRotation, bool scaleByHorizontalSpan, bool setupButterflyWings,
            bool setupWindmillBlade, out Transform windmillBladePivot)
        {
            windmillBladePivot = null;
            string folderPath = $"Assets/Art/Models/{folderName}";
            if (!AssetDatabase.IsValidFolder(folderPath))
            {
                return null;
            }

            string[] modelGuids = AssetDatabase.FindAssets("t:Model", new[] { folderPath });
            if (modelGuids == null || modelGuids.Length == 0)
            {
                return null;
            }

            string modelPath = AssetDatabase.GUIDToAssetPath(modelGuids[0]);
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
            if (prefab == null) return null;

            GameObject wrapper = new GameObject($"Art_{folderName}");
            wrapper.transform.SetParent(parent, false);
            wrapper.transform.position = pos;
            wrapper.transform.rotation = Quaternion.identity; // 先保持零旋转，确保包围盒、碰撞体与枢轴轴向精准

            GameObject inst = PrefabUtility.InstantiatePrefab(prefab, wrapper.transform) as GameObject;
            if (inst == null)
            {
                Object.DestroyImmediate(wrapper);
                return null;
            }

            // 保留 FBX Prefab 自带的导入旋转与缩放
            inst.transform.localPosition = Vector3.zero;
            inst.transform.localRotation = (extraLocalRotation ?? Quaternion.identity) * prefab.transform.localRotation;
            inst.transform.localScale = prefab.transform.localScale;

            Material urpMat = GetOrCreateArtModelMaterial(folderName, folderPath);
            Renderer[] renderers = inst.GetComponentsInChildren<Renderer>(true);
            if (urpMat != null)
            {
                for (int i = 0; i < renderers.Length; i++)
                {
                    Material[] mats = new Material[renderers[i].sharedMaterials.Length];
                    for (int m = 0; m < mats.Length; m++) mats[m] = urpMat;
                    renderers[i].sharedMaterials = mats;
                }
            }

            if (renderers.Length > 0)
            {
                Bounds bounds = renderers[0].bounds;
                for (int i = 1; i < renderers.Length; i++)
                {
                    bounds.Encapsulate(renderers[i].bounds);
                }

                float refDim = scaleByHorizontalSpan
                    ? Mathf.Max(bounds.size.x, bounds.size.z, 0.001f)
                    : Mathf.Max(bounds.size.y, 0.001f);
                float scaleFactor = targetSize / refDim;
                inst.transform.localScale = prefab.transform.localScale * scaleFactor;

                Bounds scaledBounds = renderers[0].bounds;
                for (int i = 1; i < renderers.Length; i++)
                {
                    scaledBounds.Encapsulate(renderers[i].bounds);
                }

                Vector3 worldDelta = Vector3.zero;
                worldDelta.x = pos.x - scaledBounds.center.x;
                worldDelta.z = pos.z - scaledBounds.center.z;
                worldDelta.y = alignToGround
                    ? (pos.y - scaledBounds.min.y)
                    : (pos.y - scaledBounds.center.y);
                inst.transform.position += worldDelta;

                if (setupButterflyWings)
                {
                    SetupButterflyWingPivots(wrapper, inst);
                }

                if (setupWindmillBlade)
                {
                    windmillBladePivot = SetupWindmillBladePivot(wrapper, inst);
                }

                if (addBoxCollider)
                {
                    BoxCollider box = wrapper.AddComponent<BoxCollider>();
                    box.size = new Vector3(
                        Mathf.Max(0.4f, scaledBounds.size.x * 0.78f),
                        Mathf.Max(0.4f, scaledBounds.size.y),
                        Mathf.Max(0.4f, scaledBounds.size.z * 0.78f));
                    box.center = new Vector3(0f, box.size.y * 0.5f, 0f);
                }
            }

            wrapper.transform.rotation = Quaternion.Euler(0f, yawDegrees, 0f);
            return wrapper;
        }

        /// <summary>
        /// 为分体风车模型（如 大风车2.0 的 polySurface28 风叶 + polySurface42 塔身）自动解包，
        /// 识别风叶网格并在其几何中心创建 WindmillBladePivot，绕局部 X 轴顺滑旋转。
        /// </summary>
        private static Transform SetupWindmillBladePivot(GameObject wrapper, GameObject inst)
        {
            if (PrefabUtility.IsAnyPrefabInstanceRoot(inst))
            {
                PrefabUtility.UnpackPrefabInstance(inst, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            }

            MeshRenderer[] mrs = inst.GetComponentsInChildren<MeshRenderer>(true);
            if (mrs.Length < 2) return null;

            // 风叶特征：沿 X 轴极薄、在 Y-Z 平面展开（dx / max(dy, dz) 最小），或名称匹配 polySurface28 / blade / 叶
            MeshRenderer bladeMr = null;
            float bestThinRatio = float.MaxValue;
            for (int i = 0; i < mrs.Length; i++)
            {
                MeshRenderer mr = mrs[i];
                string n = mr.name.ToLowerInvariant();
                if (n.Contains("polysurface28") || n.Contains("blade") || n.Contains("fan") || n.Contains("叶"))
                {
                    bladeMr = mr;
                    break;
                }

                Vector3 sz = mr.bounds.size;
                float planeSpan = Mathf.Max(sz.y, sz.z, 0.001f);
                float thinRatio = sz.x / planeSpan;
                if (thinRatio < bestThinRatio)
                {
                    bestThinRatio = thinRatio;
                    bladeMr = mr;
                }
            }

            if (bladeMr == null) return null;

            Vector3 hubLocalPos = wrapper.transform.InverseTransformPoint(bladeMr.bounds.center);
            GameObject pivotObj = new GameObject("WindmillBladePivot");
            pivotObj.transform.SetParent(wrapper.transform, false);
            pivotObj.transform.localPosition = hubLocalPos;
            pivotObj.transform.localRotation = Quaternion.identity;
            pivotObj.transform.localScale = Vector3.one;

            bladeMr.transform.SetParent(pivotObj.transform, true);
            return pivotObj.transform;
        }

        /// <summary>
        /// 为带有独立左右翅膀子网格的蝴蝶模型（如 蝴蝶.fbx 的 polySurface1 / polySurface5 / polySurface6）
        /// 解包并创建贴合躯干中线的 LeftWingPivot / RightWingPivot，供运行时驱动扇动翅膀动画。
        /// </summary>
        private static void SetupButterflyWingPivots(GameObject wrapper, GameObject inst)
        {
            if (PrefabUtility.IsAnyPrefabInstanceRoot(inst))
            {
                PrefabUtility.UnpackPrefabInstance(inst, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            }

            MeshRenderer[] mrs = inst.GetComponentsInChildren<MeshRenderer>(true);
            if (mrs.Length < 2) return;

            Bounds totalBounds = mrs[0].bounds;
            for (int i = 1; i < mrs.Length; i++)
            {
                totalBounds.Encapsulate(mrs[i].bounds);
            }

            float spanThreshold = Mathf.Max(totalBounds.size.x, 0.01f) * 0.08f;
            float bodyLocalY = wrapper.transform.InverseTransformPoint(totalBounds.min).y + totalBounds.size.y * 0.18f;

            // 优先用中心躯干网格确定翅膀铰链高度
            for (int i = 0; i < mrs.Length; i++)
            {
                Vector3 lc = wrapper.transform.InverseTransformPoint(mrs[i].bounds.center);
                if (Mathf.Abs(lc.x) <= spanThreshold)
                {
                    bodyLocalY = lc.y;
                    break;
                }
            }

            for (int i = 0; i < mrs.Length; i++)
            {
                MeshRenderer mr = mrs[i];
                Vector3 localCenter = wrapper.transform.InverseTransformPoint(mr.bounds.center);
                if (Mathf.Abs(localCenter.x) <= spanThreshold) continue;

                bool isLeft = localCenter.x < 0f;
                Vector3 localMin = wrapper.transform.InverseTransformPoint(mr.bounds.min);
                Vector3 localMax = wrapper.transform.InverseTransformPoint(mr.bounds.max);
                float hingeX = isLeft ? Mathf.Min(0f, localMax.x) : Mathf.Max(0f, localMin.x);

                string pivotName = isLeft ? "LeftWingPivot" : "RightWingPivot";
                Transform existing = wrapper.transform.Find(pivotName);
                Transform pivotTransform;
                if (existing != null)
                {
                    pivotTransform = existing;
                }
                else
                {
                    GameObject pivotObj = new GameObject(pivotName);
                    pivotObj.transform.SetParent(wrapper.transform, false);
                    pivotObj.transform.localPosition = new Vector3(hingeX, bodyLocalY, localCenter.z);
                    pivotObj.transform.localRotation = Quaternion.identity;
                    pivotObj.transform.localScale = Vector3.one;
                    pivotTransform = pivotObj.transform;
                }

                mr.transform.SetParent(pivotTransform, true);
            }
        }

        private static Material GetOrCreateArtModelMaterial(string folderName, string folderPath)
        {
            string safeName = folderName.Replace(".", "_").Replace(" ", "_");
            string matPath = $"{MaterialDir}/Mat_Art_{safeName}.mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);

            Shader shader = Shader.Find("Universal Render Pipeline/Lit")
                            ?? Shader.Find("Universal Render Pipeline/Simple Lit")
                            ?? Shader.Find("Standard");

            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, matPath);
            }
            else if (shader != null && mat.shader != shader)
            {
                mat.shader = shader;
            }

            // 查找基础漫反射贴图（排除 normal / metallic / roughness）
            Texture2D albedoTex = null;
            string[] texGuids = AssetDatabase.FindAssets("t:Texture2D", new[] { folderPath });
            for (int i = 0; i < texGuids.Length; i++)
            {
                string texPath = AssetDatabase.GUIDToAssetPath(texGuids[i]);
                string fileName = System.IO.Path.GetFileNameWithoutExtension(texPath).ToLowerInvariant();
                if (fileName.Contains("normal") || fileName.Contains("metallic") ||
                    fileName.Contains("roughness") || fileName.Contains("height") || fileName.Contains("ao"))
                {
                    continue;
                }
                albedoTex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
                if (albedoTex != null) break;
            }

            mat.color = Color.white;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.22f);
            if (albedoTex != null)
            {
                mat.mainTexture = albedoTex;
                if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", albedoTex);
            }

            // 蝴蝶翅膀、花朵、花丛与大风车风叶启用双面渲染（Cull Off）
            if ((folderName == "蝴蝶" || folderName == "花朵" || folderName == "花丛" || folderName == "大风车2.0") && mat.HasProperty("_Cull"))
            {
                mat.SetFloat("_Cull", 0f);
            }

            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Transform CreateWorldLabel(
            Transform parent, Vector3 localPos, Vector2 size, string initialText, int fontSize,
            Color bgColor, Font uiFont, out Image bgImg, out Text labelText)
        {
            GameObject canvasObj = new GameObject("WorldBubble");
            canvasObj.transform.SetParent(parent);
            canvasObj.transform.localPosition = localPos;
            canvasObj.transform.localScale = Vector3.one * 0.0095f;

            Canvas c = canvasObj.AddComponent<Canvas>();
            c.renderMode = RenderMode.WorldSpace;

            RectTransform rt = canvasObj.GetComponent<RectTransform>();
            rt.sizeDelta = size;

            GameObject bgObj = new GameObject("Bg");
            bgObj.transform.SetParent(canvasObj.transform, false);
            bgImg = bgObj.AddComponent<Image>();
            bgImg.color = bgColor;
            RectTransform bgRt = bgObj.GetComponent<RectTransform>();
            bgRt.anchorMin = Vector2.zero;
            bgRt.anchorMax = Vector2.one;
            bgRt.offsetMin = Vector2.zero;
            bgRt.offsetMax = Vector2.zero;

            GameObject txtObj = new GameObject("Label");
            txtObj.transform.SetParent(bgObj.transform, false);
            labelText = txtObj.AddComponent<Text>();
            labelText.font = uiFont;
            labelText.text = initialText;
            labelText.fontSize = fontSize;
            labelText.fontStyle = FontStyle.Bold;
            labelText.color = Color.white;
            labelText.alignment = TextAnchor.MiddleCenter;
            labelText.horizontalOverflow = HorizontalWrapMode.Overflow;
            RectTransform txtRt = txtObj.GetComponent<RectTransform>();
            txtRt.anchorMin = Vector2.zero;
            txtRt.anchorMax = Vector2.one;
            txtRt.offsetMin = new Vector2(14f, 4f);
            txtRt.offsetMax = new Vector2(-14f, -4f);

            return canvasObj.transform;
        }

        private static void ConfigureUISpriteImporters()
        {
            const string uiResFolder = "Assets/Resources/UI";
            if (!AssetDatabase.IsValidFolder(uiResFolder)) return;

            string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { uiResFolder });
            bool anyReimported = false;
            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null) continue;

                bool dirty = false;
                if (importer.textureType != TextureImporterType.Sprite)
                {
                    importer.textureType = TextureImporterType.Sprite;
                    dirty = true;
                }
                if (importer.spriteImportMode != SpriteImportMode.Single)
                {
                    importer.spriteImportMode = SpriteImportMode.Single;
                    dirty = true;
                }
                if (!importer.alphaIsTransparency)
                {
                    importer.alphaIsTransparency = true;
                    dirty = true;
                }
                if (importer.mipmapEnabled)
                {
                    importer.mipmapEnabled = false;
                    dirty = true;
                }
                if (importer.textureCompression != TextureImporterCompression.Uncompressed)
                {
                    importer.textureCompression = TextureImporterCompression.Uncompressed;
                    dirty = true;
                }

                Vector4 desiredBorder = Vector4.zero;
                if (path.EndsWith("ui_panel_farm_card.png")) desiredBorder = new Vector4(54f, 54f, 54f, 54f);
                else if (path.EndsWith("ui_banner_header.png")) desiredBorder = new Vector4(28f, 28f, 28f, 28f);
                else if (path.EndsWith("ui_btn_glossy_pill.png")) desiredBorder = new Vector4(42f, 42f, 42f, 42f);

                if (desiredBorder.sqrMagnitude > 0.1f && (importer.spriteBorder - desiredBorder).sqrMagnitude > 0.5f)
                {
                    importer.spriteBorder = desiredBorder;
                    dirty = true;
                }

                if (dirty)
                {
                    importer.SaveAndReimport();
                    anyReimported = true;
                }
            }

            if (anyReimported)
            {
                AssetDatabase.Refresh();
            }
        }

        private static void BuildHUDCanvas(
            PlayerController player, FarmTaskManager taskMgr, VoiceChatController voiceCtrl, Font uiFont)
        {
            GameObject canvasObj = new GameObject("FarmHUDCanvas");
            Canvas canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;

            CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.0f;

            canvasObj.AddComponent<GraphicRaycaster>();
            FarmHUDController hud = canvasObj.AddComponent<FarmHUDController>();
            hud.playerController = player;
            hud.taskManager = taskMgr;
            hud.voiceChatController = voiceCtrl;

            Color cardIvory = new Color(0.99f, 0.98f, 0.95f, 0.95f);
            Color darkText = new Color(0.18f, 0.23f, 0.20f, 1f);
            Color accentGreen = new Color(0.18f, 0.54f, 0.36f, 1f);
            Color accentOrange = new Color(0.91f, 0.44f, 0.20f, 1f);

            // =================================================================
            // 1. 左上角：紧凑绘本风《今日农场康复任务卡》（7 项独立任务，可一键收起成迷你胶囊，绝不挡画面）
            // =================================================================
            RectTransform taskPanel = CreatePanel(canvasObj.transform, "TaskPanel",
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(18f, -16f), new Vector2(536f, 428f), cardIvory);
            hud.taskCardBg = taskPanel.GetComponent<Image>();
            hud.taskPanelRoot = taskPanel.gameObject;

            RectTransform headerStrip = CreatePanel(taskPanel, "HeaderStrip",
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(18f, -16f), new Vector2(500f, 46f), new Color(0.90f, 0.96f, 0.92f, 1f));
            hud.taskHeaderBg = headerStrip.GetComponent<Image>();

            RectTransform emblemRt = CreatePanel(headerStrip, "FarmEmblem",
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(10f, 0f), new Vector2(34f, 34f), Color.white);
            hud.farmEmblemImage = emblemRt.GetComponent<Image>();

            CreateText(headerStrip, "Title", "阳光小农场 · 康复任务", uiFont, 20, FontStyle.Bold, accentGreen,
                new Vector2(52f, -7f), new Vector2(248f, 32f), TextAnchor.MiddleLeft);

            RectTransform countBadge = CreatePanel(headerStrip, "CountBadge",
                new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                new Vector2(-94f, 0f), new Vector2(96f, 28f), new Color(0.93f, 0.60f, 0.22f, 1f));
            hud.taskCountBadgeBg = countBadge.GetComponent<Image>();
            hud.taskCountBadgeText = CreateStretchedText(countBadge, "CountText", "0 / 7", uiFont, 15, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter);

            // 进度条轨道 + 填充条
            RectTransform track = CreatePanel(taskPanel, "ProgressTrack",
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(22f, -68f), new Vector2(492f, 9f), new Color(0.86f, 0.90f, 0.84f, 1f));
            hud.taskProgressTrack = track.GetComponent<Image>();

            GameObject fillObj = new GameObject("ProgressFill");
            fillObj.transform.SetParent(track, false);
            Image fillImg = fillObj.AddComponent<Image>();
            fillImg.color = new Color(0.22f, 0.66f, 0.42f, 1f);
            RectTransform fillRt = fillObj.GetComponent<RectTransform>();
            fillRt.anchorMin = Vector2.zero;
            fillRt.anchorMax = new Vector2(0f, 1f);
            fillRt.offsetMin = Vector2.zero;
            fillRt.offsetMax = Vector2.zero;
            hud.taskProgressFill = fillImg;

            // 7 条带专属绘本小图标的紧凑独立任务行
            int taskCount = FarmTaskManager.TotalTaskCount;
            hud.taskRowBgs = new Image[taskCount];
            hud.taskIconImages = new Image[taskCount];
            hud.taskBadgeBgs = new Image[taskCount];
            hud.taskBadgeTexts = new Text[taskCount];
            hud.taskTitleTexts = new Text[taskCount];
            string[] initTitles =
            {
                "1. 按住 V 键向阿狸打招呼",
                "2. 拿种子袋去右侧花田按 E 播种",
                "3. 播完种后拿水壶浇水开花",
                "4. 采摘成熟红苹果  0/3",
                "5. 把苹果放进阿狸身旁的果篮  0/3",
                "6. 按 E 让果园入口大风车加速转动",
                "7. 东侧分类台：按颜色整理果蔬  0/4"
            };

            for (int i = 0; i < taskCount; i++)
            {
                float y = -82f - i * 39f;
                RectTransform row = CreatePanel(taskPanel, $"TaskRow_{i + 1}",
                    new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                    new Vector2(18f, y), new Vector2(500f, 35f), new Color(0.98f, 0.96f, 0.91f, 0.94f));
                hud.taskRowBgs[i] = row.GetComponent<Image>();

                RectTransform iconRt = CreatePanel(row, "TaskIcon",
                    new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                    new Vector2(6f, 0f), new Vector2(28f, 28f), Color.white);
                hud.taskIconImages[i] = iconRt.GetComponent<Image>();

                RectTransform badge = CreatePanel(row, "StatusBadge",
                    new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                    new Vector2(40f, 0f), new Vector2(84f, 23f), new Color(0.93f, 0.60f, 0.22f, 1f));
                hud.taskBadgeBgs[i] = badge.GetComponent<Image>();
                hud.taskBadgeTexts[i] = CreateStretchedText(badge, "BadgeText", "● 待完成", uiFont, 13, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter);

                hud.taskTitleTexts[i] = CreateText(row, "TaskTitle", initTitles[i], uiFont, 15, FontStyle.Bold, darkText,
                    new Vector2(132f, -3f), new Vector2(360f, 28f), TextAnchor.MiddleLeft);
            }

            hud.statsText = CreateText(taskPanel, "Stats", "", uiFont, 13, FontStyle.Normal, new Color(0.38f, 0.44f, 0.39f, 1f),
                new Vector2(22f, -360f), new Vector2(492f, 52f), TextAnchor.UpperLeft);

            // =================================================================
            // 2. 右上角：紧凑 AI 状态与操作卡（防裁切、单行自适应防重叠）
            // =================================================================
            RectTransform statusPanel = CreatePanel(canvasObj.transform, "StatusPanel",
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-18f, -16f), new Vector2(436f, 156f), cardIvory);
            hud.statusCardBg = statusPanel.GetComponent<Image>();
            hud.statusPanelRoot = statusPanel.gameObject;

            RectTransform dot = CreatePanel(statusPanel, "StatusDot",
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(20f, -25f), new Vector2(12f, 12f), new Color(0.22f, 0.66f, 0.42f, 1f));
            hud.keyStatusDot = dot.GetComponent<Image>();

            hud.keyStatusText = CreateText(statusPanel, "KeyStatus", "AI 状态读取中...", uiFont, 15, FontStyle.Bold, darkText,
                new Vector2(38f, -17f), new Vector2(298f, 28f), TextAnchor.MiddleLeft);
            hud.keyStatusText.resizeTextForBestFit = true;
            hud.keyStatusText.resizeTextMinSize = 11;
            hud.keyStatusText.resizeTextMaxSize = 15;
            hud.keyStatusText.verticalOverflow = VerticalWrapMode.Truncate;

            hud.archiveStatusText = CreateText(statusPanel, "ArchiveStatus", "档案已同步：rehab_archive.json", uiFont, 13, FontStyle.Normal, accentGreen,
                new Vector2(20f, -54f), new Vector2(396f, 26f), TextAnchor.MiddleLeft);
            hud.archiveStatusText.resizeTextForBestFit = true;
            hud.archiveStatusText.resizeTextMinSize = 10;
            hud.archiveStatusText.resizeTextMaxSize = 13;
            hud.archiveStatusText.verticalOverflow = VerticalWrapMode.Truncate;

            hud.reloadKeysButton = CreateButton(statusPanel, "BtnReloadKeys", "重载密钥", uiFont, 16,
                new Color(0.27f, 0.57f, 0.78f, 1f), Color.white, new Vector2(20f, -96f), new Vector2(190f, 38f));

            hud.restartButton = CreateButton(statusPanel, "BtnRestart", "重新开始本轮", uiFont, 16,
                accentOrange, Color.white, new Vector2(226f, -96f), new Vector2(190f, 38f));

            // =================================================================
            // 3. 中上方：柔和圆角 Toast 鼓励条（单行自适应 + 宽边距防溢出）
            // =================================================================
            RectTransform toastPanel = CreatePanel(canvasObj.transform, "ToastPanel",
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(-32f, -18f), new Vector2(560f, 48f), new Color(0.19f, 0.58f, 0.38f, 0.97f));
            hud.toastRoot = toastPanel.gameObject;
            hud.toastBg = toastPanel.GetComponent<Image>();
            hud.toastText = CreateStretchedText(toastPanel, "ToastText", "", uiFont, 17, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter);
            hud.toastText.rectTransform.offsetMin = new Vector2(26f, 6f);
            hud.toastText.rectTransform.offsetMax = new Vector2(-26f, -6f);
            hud.toastText.resizeTextForBestFit = true;
            hud.toastText.resizeTextMinSize = 12;
            hud.toastText.resizeTextMaxSize = 17;
            hud.toastText.verticalOverflow = VerticalWrapMode.Truncate;

            // =================================================================
            // 4. 画面中下方：靠近物品交互胶囊提示（对话卡收起时自动降到底部）
            // =================================================================
            RectTransform promptPanel = CreatePanel(canvasObj.transform, "InteractPrompt",
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 286f), new Vector2(540f, 50f), new Color(0.14f, 0.25f, 0.20f, 0.94f));
            hud.interactPromptRoot = promptPanel.gameObject;
            hud.interactPromptBg = promptPanel.GetComponent<Image>();
            hud.interactPromptText = CreateStretchedText(promptPanel, "PromptText", "▸ 按 E 交互", uiFont, 21, FontStyle.Bold, new Color(1f, 0.94f, 0.58f, 1f), TextAnchor.MiddleCenter);

            // =================================================================
            // 5. 底部：紧凑阿狸绘本圆角对话卡（支持一键收起成迷你悬浮条）
            // =================================================================
            RectTransform chatPanel = CreatePanel(canvasObj.transform, "BottomChatPanel",
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 14f), new Vector2(980f, 260f), cardIvory);
            hud.chatCardBg = chatPanel.GetComponent<Image>();
            hud.chatPanelRoot = chatPanel.gameObject;

            // 圆形手绘插画头像徽章（阿狸 / 小奥）
            RectTransform avatar = CreatePanel(chatPanel, "SpeakerAvatar",
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(22f, -20f), new Vector2(72f, 72f), Color.white);
            hud.speakerAvatarBg = avatar.GetComponent<Image>();
            hud.speakerAvatarText = CreateStretchedText(avatar, "AvatarLabel", "阿狸", uiFont, 19, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter);

            hud.dialogueSpeakerText = CreateText(chatPanel, "Speaker", "阿狸（AI 陪伴伙伴）", uiFont, 18, FontStyle.Bold, accentOrange,
                new Vector2(106f, -18f), new Vector2(360f, 28f), TextAnchor.MiddleLeft);

            hud.dialogueBodyText = CreateText(chatPanel, "DialogueBody", "", uiFont, 20, FontStyle.Normal, darkText,
                new Vector2(106f, -46f), new Vector2(752f, 56f), TextAnchor.UpperLeft);

            // 语音状态胶囊条
            RectTransform voiceBar = CreatePanel(chatPanel, "VoiceStatusBar",
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(22f, -108f), new Vector2(936f, 38f), new Color(0.20f, 0.49f, 0.37f, 0.96f));
            hud.voiceIndicatorBg = voiceBar.GetComponent<Image>();
            hud.voiceStatusText = CreateText(voiceBar, "VoiceText", "● 语音交互 · 按住 V 键跟阿狸语音说话", uiFont, 17, FontStyle.Bold, Color.white,
                new Vector2(18f, -3f), new Vector2(900f, 32f), TextAnchor.MiddleLeft);

            // 3 个快捷求助胶囊按钮
            hud.quickGreetButton = CreateButton(chatPanel, "BtnQuickGreet", "快捷 · 跟阿狸打招呼", uiFont, 16,
                new Color(0.94f, 0.55f, 0.24f, 1f), Color.white, new Vector2(22f, -154f), new Vector2(194f, 36f));
            hud.quickWhatToDoButton = CreateButton(chatPanel, "BtnQuickHelp", "快捷 · 我不知道干什么了", uiFont, 16,
                new Color(0.23f, 0.59f, 0.46f, 1f), Color.white, new Vector2(228f, -154f), new Vector2(222f, 36f));
            hud.quickWhereAppleButton = CreateButton(chatPanel, "BtnQuickWhere", "快捷 · 红苹果在哪里？", uiFont, 16,
                new Color(0.85f, 0.35f, 0.31f, 1f), Color.white, new Vector2(462f, -154f), new Vector2(206f, 36f));

            // 备用文字输入框 + 发送按钮
            hud.fallbackInputField = CreateInputField(chatPanel, "FallbackInput", "备用文字输入：点此输入想对阿狸说的话，按回车发送...",
                uiFont, new Vector2(22f, -198f), new Vector2(786f, 42f), out Image inputBg);
            hud.fallbackInputBg = inputBg;

            hud.sendTextButton = CreateButton(chatPanel, "BtnSendText", "发送", uiFont, 18,
                accentGreen, Color.white, new Vector2(820f, -198f), new Vector2(138f, 42f));
        }

        private static GameObject CreateDecorativeBox(string name, Transform parent, Vector3 pos, Vector3 scale, Material mat)
        {
            return CreatePart(PrimitiveType.Cube, name, parent, pos, scale, mat, false);
        }

        private static GameObject CreatePart(
            PrimitiveType type, string name, Transform parent, Vector3 localPos, Vector3 localScale, Material mat, bool keepCollider)
        {
            GameObject obj = GameObject.CreatePrimitive(type);
            obj.name = name;
            obj.transform.SetParent(parent, false);
            obj.transform.localPosition = localPos;
            obj.transform.localScale = localScale;
            obj.GetComponent<Renderer>().sharedMaterial = mat;
            if (!keepCollider)
            {
                Collider col = obj.GetComponent<Collider>();
                if (col != null) Object.DestroyImmediate(col);
            }
            return obj;
        }

        private static RectTransform CreatePanel(
            Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot,
            Vector2 anchoredPos, Vector2 size, Color bgColor)
        {
            GameObject obj = new GameObject(name);
            obj.transform.SetParent(parent, false);
            Image img = obj.AddComponent<Image>();
            img.color = bgColor;
            RectTransform rt = obj.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;
            return rt;
        }

        private static Text CreateText(
            Transform parent, string name, string content, Font font, int fontSize, FontStyle style,
            Color color, Vector2 topLeftOffset, Vector2 size, TextAnchor align)
        {
            GameObject obj = new GameObject(name);
            obj.transform.SetParent(parent, false);
            Text txt = obj.AddComponent<Text>();
            txt.font = font;
            txt.text = content;
            txt.fontSize = fontSize;
            txt.fontStyle = style;
            txt.color = color;
            txt.alignment = align;
            txt.horizontalOverflow = HorizontalWrapMode.Wrap;
            txt.verticalOverflow = VerticalWrapMode.Overflow;

            RectTransform rt = obj.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = topLeftOffset;
            rt.sizeDelta = size;
            return txt;
        }

        private static Text CreateStretchedText(
            Transform parent, string name, string content, Font font, int fontSize, FontStyle style,
            Color color, TextAnchor align)
        {
            GameObject obj = new GameObject(name);
            obj.transform.SetParent(parent, false);
            Text txt = obj.AddComponent<Text>();
            txt.font = font;
            txt.text = content;
            txt.fontSize = fontSize;
            txt.fontStyle = style;
            txt.color = color;
            txt.alignment = align;

            RectTransform rt = obj.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(10f, 2f);
            rt.offsetMax = new Vector2(-10f, -2f);
            return txt;
        }

        private static Button CreateButton(
            Transform parent, string name, string label, Font font, int fontSize,
            Color bgColor, Color textColor, Vector2 topLeftOffset, Vector2 size)
        {
            GameObject obj = new GameObject(name);
            obj.transform.SetParent(parent, false);
            Image img = obj.AddComponent<Image>();
            img.color = bgColor;
            Button btn = obj.AddComponent<Button>();

            RectTransform rt = obj.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = topLeftOffset;
            rt.sizeDelta = size;

            CreateStretchedText(obj.transform, "Text", label, font, fontSize, FontStyle.Bold, textColor, TextAnchor.MiddleCenter);
            return btn;
        }

        private static InputField CreateInputField(
            Transform parent, string name, string placeholderText, Font font, Vector2 topLeftOffset, Vector2 size, out Image bgImage)
        {
            GameObject obj = new GameObject(name);
            obj.transform.SetParent(parent, false);
            bgImage = obj.AddComponent<Image>();
            bgImage.color = new Color(0.93f, 0.95f, 0.93f, 1f);

            RectTransform rt = obj.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = topLeftOffset;
            rt.sizeDelta = size;

            GameObject phObj = new GameObject("Placeholder");
            phObj.transform.SetParent(obj.transform, false);
            Text ph = phObj.AddComponent<Text>();
            ph.font = font;
            ph.text = placeholderText;
            ph.fontSize = 18;
            ph.color = new Color(0.46f, 0.52f, 0.49f, 0.92f);
            ph.alignment = TextAnchor.MiddleLeft;
            RectTransform phRt = phObj.GetComponent<RectTransform>();
            phRt.anchorMin = Vector2.zero;
            phRt.anchorMax = Vector2.one;
            phRt.offsetMin = new Vector2(16f, 4f);
            phRt.offsetMax = new Vector2(-16f, -4f);

            GameObject txtObj = new GameObject("Text");
            txtObj.transform.SetParent(obj.transform, false);
            Text txt = txtObj.AddComponent<Text>();
            txt.font = font;
            txt.text = "";
            txt.fontSize = 19;
            txt.color = new Color(0.16f, 0.21f, 0.19f, 1f);
            txt.alignment = TextAnchor.MiddleLeft;
            txt.supportRichText = false;
            RectTransform txtRt = txtObj.GetComponent<RectTransform>();
            txtRt.anchorMin = Vector2.zero;
            txtRt.anchorMax = Vector2.one;
            txtRt.offsetMin = new Vector2(16f, 4f);
            txtRt.offsetMax = new Vector2(-16f, -4f);

            InputField field = obj.AddComponent<InputField>();
            field.textComponent = txt;
            field.placeholder = ph;
            field.lineType = InputField.LineType.SingleLine;
            return field;
        }

        private static void AddSceneToBuildSettings(string path)
        {
            List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            scenes.RemoveAll(s => s.path == path);
            scenes.Insert(0, new EditorBuildSettingsScene(path, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }
}
