using System.Collections.Generic;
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

            // 2. 光照与环境
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.62f, 0.66f, 0.64f);

            GameObject lightObj = new GameObject("Directional Light");
            Light dirLight = lightObj.AddComponent<Light>();
            dirLight.type = LightType.Directional;
            dirLight.color = new Color(1f, 0.96f, 0.88f);
            dirLight.intensity = 1.25f;
            dirLight.shadows = LightShadows.Soft;
            lightObj.transform.rotation = Quaternion.Euler(50f, -32f, 0f);

            // 3. 搭建农场环境
            GameObject envRoot = new GameObject("FarmEnvironment");
            BuildGroundAndPaths(envRoot.transform, matGrass, matDirt);
            BuildFences(envRoot.transform, matWood, matWoodLight);
            BuildCozyCottage(envRoot.transform, new Vector3(-9.5f, 0f, -6.5f), matWall, matRoof, matWood);

            // 4. 创建 4 棵果树与 8 颗可采摘红苹果
            GameObject orchardRoot = new GameObject("AppleOrchard");
            orchardRoot.transform.SetParent(envRoot.transform);
            Vector3[] treePositions =
            {
                new Vector3(-7.2f, 0f, 4.8f),
                new Vector3(-1.2f, 0f, 7.2f),
                new Vector3(5.2f, 0f, 6.2f),
                new Vector3(8.2f, 0f, 0.8f)
            };
            for (int i = 0; i < treePositions.Length; i++)
            {
                BuildAppleTree(orchardRoot.transform, $"AppleTree_{i + 1}", treePositions[i],
                    matWood, matLeaves, matLeavesLight, matApple, i);
            }

            // 5. 创建玩家「小奥」
            PlayerController player = BuildXiaoAo(new Vector3(0f, 0f, -4.6f),
                matSkin, matXiaoAoCloth, matXiaoAoCap, matXiaoAoBag, matDark, uiFont);

            // 6. 创建唯一小伙伴「阿狸」
            AliCompanion ali = BuildAliCompanion(new Vector3(-0.6f, 0f, -1.2f),
                player.transform, matAliOrange, matAliCream, matDark, uiFont);

            // 7. 创建收获果篮（优先使用 Assets/Art/Models/篮子 真实 3D 模型）
            FruitBasket basket = BuildFruitBasket(new Vector3(1.65f, 0f, -1.35f), matWood, matWoodLight, matApple);

            // 8. 创建 45° 斜俯跟随主摄像机
            GameObject camObj = new GameObject("Main Camera");
            camObj.tag = "MainCamera";
            Camera cam = camObj.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.68f, 0.88f, 0.96f);
            cam.fieldOfView = 42f;
            camObj.AddComponent<AudioListener>();
            IsometricCameraFollow camFollow = camObj.AddComponent<IsometricCameraFollow>();
            camFollow.target = player.transform;
            camFollow.offset = new Vector3(0f, 11.5f, -10.5f);
            camFollow.fixedEulerAngles = new Vector3(47f, 0f, 0f);
            camObj.transform.position = player.transform.position + camFollow.offset;
            camObj.transform.rotation = Quaternion.Euler(camFollow.fixedEulerAngles);

            // 9. 核心系统管理器
            GameObject sysObj = new GameObject("GameSystems");
            sysObj.AddComponent<RehabDataManager>();
            AudioSource sfxSource = sysObj.AddComponent<AudioSource>();
            sfxSource.playOnAwake = false;

            // 9.5 布置 Assets/Art/Models 中的 3D 精美道具、种子袋、单水壶、右侧 36 朵繁花栅栏花田、旋转大风车与振翅蝴蝶
            List<Transform> butterflies = BuildImportedArtDecorations(
                envRoot.transform, sfxSource, matWood, matWoodLight, matFlowerSoil, matLeavesLight,
                out Transform seedBagTransform,
                out Transform wateringCanTransform,
                out Transform flowerPatchTransform,
                out Transform windmillTransform,
                out List<Transform> windmillBlades);

            FarmTaskManager taskMgr = sysObj.AddComponent<FarmTaskManager>();
            taskMgr.targetAppleCount = 3;
            taskMgr.playerTransform = player.transform;
            taskMgr.aliCompanion = ali;
            taskMgr.fruitBasket = basket;
            taskMgr.seedBagTransform = seedBagTransform;
            taskMgr.wateringCanTransform = wateringCanTransform;
            taskMgr.flowerPatchTransform = flowerPatchTransform;
            taskMgr.windmillTransform = windmillTransform;
            taskMgr.sfxAudioSource = sfxSource;
            taskMgr.flutteringButterflies = butterflies;
            taskMgr.spinningWindmillBlades = windmillBlades;

            VoiceChatController voiceCtrl = sysObj.AddComponent<VoiceChatController>();
            voiceCtrl.aliCompanion = ali;

            // 10. EventSystem（适配 Unity 6 New Input System）
            GameObject esObj = new GameObject("EventSystem");
            esObj.AddComponent<EventSystem>();
            esObj.AddComponent<InputSystemUIInputModule>();

            // 11. 搭建美化后的圆角中文 HUD Canvas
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
                "已完成「种子袋播种 → 水壶浇水 36 朵繁花盛开 + 分体大风车风叶转动」全面升级！\n\n" +
                "本次升级亮点：\n" +
                "• 花田入口旁放置 1 个花种子袋 + 1 个小水壶，均可按 E 拿在手里\n" +
                "• 右侧栅栏花田已清空绿花丛，仅保留沃土与 36 朵大小不一待开花朵（浇水前不提前开花）\n" +
                "• 完整园艺闭环：拿种子袋按 E 播种冒出 36 颗嫩绿小芽 → 拿水壶按 E 浇水 → 36 朵繁花波浪盛开\n" +
                "• 全部 3 座风车换装「大风车2.0」，风叶持续迎风转动，靠近入口大风车按 E 可加速旋转\n\n" +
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

        private static void BuildGroundAndPaths(Transform parent, Material matGrass, Material matDirt)
        {
            GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ground.name = "FarmGround";
            ground.transform.SetParent(parent);
            ground.transform.position = new Vector3(0f, -0.5f, 0f);
            ground.transform.localScale = new Vector3(34f, 1f, 30f);
            ground.GetComponent<Renderer>().sharedMaterial = matGrass;

            CreateDecorativeBox("Path_Center", parent, new Vector3(0f, 0.01f, -2.5f), new Vector3(6.5f, 0.04f, 6.2f), matDirt);
            CreateDecorativeBox("Path_North", parent, new Vector3(0f, 0.01f, 3.2f), new Vector3(2.4f, 0.04f, 6.5f), matDirt);
            CreateDecorativeBox("Path_West", parent, new Vector3(-3.8f, 0.01f, 4.4f), new Vector3(5.6f, 0.04f, 2.0f), matDirt);
            CreateDecorativeBox("Path_East", parent, new Vector3(4.2f, 0.01f, 3.4f), new Vector3(6.8f, 0.04f, 2.0f), matDirt);
        }

        private static void BuildFences(Transform parent, Material matWood, Material matWoodLight)
        {
            GameObject fenceRoot = new GameObject("WoodenFences");
            fenceRoot.transform.SetParent(parent);

            const float xBound = 14.5f;
            const float zBound = 12.5f;

            for (float x = -xBound; x <= xBound; x += 2.9f)
            {
                CreateFencePost(fenceRoot.transform, new Vector3(x, 0f, zBound), matWood);
                CreateFencePost(fenceRoot.transform, new Vector3(x, 0f, -zBound), matWood);
            }
            for (float z = -zBound; z <= zBound; z += 2.5f)
            {
                CreateFencePost(fenceRoot.transform, new Vector3(-xBound, 0f, z), matWood);
                CreateFencePost(fenceRoot.transform, new Vector3(xBound, 0f, z), matWood);
            }

            CreateDecorativeBox("Rail_North_Top", fenceRoot.transform, new Vector3(0f, 0.85f, zBound), new Vector3(xBound * 2f, 0.12f, 0.12f), matWoodLight);
            CreateDecorativeBox("Rail_North_Mid", fenceRoot.transform, new Vector3(0f, 0.45f, zBound), new Vector3(xBound * 2f, 0.12f, 0.12f), matWoodLight);
            CreateDecorativeBox("Rail_South_Top", fenceRoot.transform, new Vector3(0f, 0.85f, -zBound), new Vector3(xBound * 2f, 0.12f, 0.12f), matWoodLight);
            CreateDecorativeBox("Rail_South_Mid", fenceRoot.transform, new Vector3(0f, 0.45f, -zBound), new Vector3(xBound * 2f, 0.12f, 0.12f), matWoodLight);
            CreateDecorativeBox("Rail_West_Top", fenceRoot.transform, new Vector3(-xBound, 0.85f, 0f), new Vector3(0.12f, 0.12f, zBound * 2f), matWoodLight);
            CreateDecorativeBox("Rail_West_Mid", fenceRoot.transform, new Vector3(-xBound, 0.45f, 0f), new Vector3(0.12f, 0.12f, zBound * 2f), matWoodLight);
            CreateDecorativeBox("Rail_East_Top", fenceRoot.transform, new Vector3(xBound, 0.85f, 0f), new Vector3(0.12f, 0.12f, zBound * 2f), matWoodLight);
            CreateDecorativeBox("Rail_East_Mid", fenceRoot.transform, new Vector3(xBound, 0.45f, 0f), new Vector3(0.12f, 0.12f, zBound * 2f), matWoodLight);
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
            GameObject house = new GameObject("CozyFarmhouse");
            house.transform.SetParent(parent);
            house.transform.position = pos;
            house.transform.rotation = Quaternion.Euler(0f, 22f, 0f);

            CreatePart(PrimitiveType.Cube, "Body", house.transform, new Vector3(0f, 1.5f, 0f), new Vector3(4.2f, 3f, 3.4f), matWall, true);
            CreatePart(PrimitiveType.Cube, "Roof", house.transform, new Vector3(0f, 3.55f, 0f), new Vector3(4.8f, 1.1f, 4.0f), matRoof, false);
            CreatePart(PrimitiveType.Cube, "Door", house.transform, new Vector3(0f, 0.9f, 1.72f), new Vector3(1.0f, 1.8f, 0.15f), matWood, false);
        }

        private static void BuildAppleTree(
            Transform parent, string treeName, Vector3 pos,
            Material matWood, Material matLeaves, Material matLeavesLight, Material matApple, int index)
        {
            GameObject tree = new GameObject(treeName);
            tree.transform.SetParent(parent);
            tree.transform.position = pos;

            CreatePart(PrimitiveType.Cylinder, "Trunk", tree.transform, new Vector3(0f, 1.25f, 0f), new Vector3(0.7f, 1.25f, 0.7f), matWood, true);
            CreatePart(PrimitiveType.Sphere, "CanopyMain", tree.transform, new Vector3(0f, 3.1f, 0f), new Vector3(3.3f, 2.7f, 3.3f), matLeaves, false);
            CreatePart(PrimitiveType.Sphere, "CanopyTop", tree.transform, new Vector3(0.3f, 4.1f, -0.2f), new Vector3(2.2f, 1.8f, 2.2f), matLeavesLight, false);
            CreatePart(PrimitiveType.Sphere, "CanopySide", tree.transform, new Vector3(-1.0f, 2.7f, 0.5f), new Vector3(1.9f, 1.6f, 1.9f), matLeavesLight, false);

            Vector3[] appleOffsets =
            {
                new Vector3(-1.15f, 1.55f, -0.95f),
                new Vector3(1.1f, 1.48f, -0.85f)
            };

            for (int a = 0; a < appleOffsets.Length; a++)
            {
                GameObject appleObj = new GameObject($"RedApple_{index + 1}_{a + 1}");
                appleObj.transform.SetParent(tree.transform);
                appleObj.transform.localPosition = appleOffsets[a];

                CreatePart(PrimitiveType.Sphere, "FruitBody", appleObj.transform, Vector3.zero, new Vector3(0.55f, 0.52f, 0.55f), matApple, false);
                CreatePart(PrimitiveType.Cylinder, "Stem", appleObj.transform, new Vector3(0f, 0.30f, 0f), new Vector3(0.06f, 0.14f, 0.06f), matWood, false);
                CreatePart(PrimitiveType.Sphere, "Leaf", appleObj.transform, new Vector3(0.14f, 0.32f, 0f), new Vector3(0.22f, 0.08f, 0.12f), matLeavesLight, false);

                AppleItem appleItem = appleObj.AddComponent<AppleItem>();
                appleItem.appleLabel = "成熟红苹果";
                appleItem.customRange = 2.9f;
            }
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
                GameObject visApple = CreatePart(PrimitiveType.Sphere, $"BasketApple_{i + 1}", basketObj.transform,
                    slotOffsets[i], new Vector3(0.38f, 0.36f, 0.38f), matApple, false);
                visApple.SetActive(false);
                basket.visualApplesInBasket.Add(visApple);
            }

            return basket;
        }

        private static List<Transform> BuildImportedArtDecorations(
            Transform envParent, AudioSource sfxSource, Material matWood, Material matWoodLight, Material matFlowerSoil, Material matSproutGreen,
            out Transform seedBagTransform, out Transform wateringCanTransform, out Transform flowerPatchTransform,
            out Transform windmillTransform, out List<Transform> windmillBlades)
        {
            GameObject decorRoot = new GameObject("ImportedArtDecorations");
            decorRoot.transform.SetParent(envParent);
            List<Transform> butterflyList = new List<Transform>();
            windmillBlades = new List<Transform>();
            seedBagTransform = null;
            wateringCanTransform = null;
            flowerPatchTransform = null;
            windmillTransform = null;

            // 1. 花种子袋（优先加载 Assets/Art/Models/种子袋，否则复用 树桩 目录中的真实 3D 麻布袋模型）
            string seedFolder = AssetDatabase.IsValidFolder("Assets/Art/Models/种子袋") ? "种子袋" : "树桩";
            GameObject seedBag = InstantiateArtModel(seedFolder, decorRoot.transform, new Vector3(4.1f, 0f, -3.5f), 0.62f, 22f, false, true);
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

            // 2. 唯一可拾取小水壶（与花种子袋一左一右摆放在右侧花田入口外侧）
            GameObject wateringCan = InstantiateArtModel("水壶", decorRoot.transform, new Vector3(4.1f, 0f, -5.5f), 0.56f, -32f, false, true);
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

            // 3. 右侧木栅栏围合的纯花朵茂密花田（无绿色花丛，仅沃土 + 36 朵大小不一待开花朵 + 36 颗播种嫩芽）
            Vector3 patchCenter = new Vector3(8.8f, 0f, -4.8f);
            GameObject patchRoot = BuildFencedFlowerField(
                decorRoot.transform, patchCenter, matWood, matWoodLight, matFlowerSoil, matSproutGreen, sfxSource);
            flowerPatchTransform = patchRoot.transform;

            // 西侧保留 1 座装饰花坛（平衡画面视觉）
            InstantiateArtModel("花坛3.0", decorRoot.transform, new Vector3(-4.8f, 0f, -2.0f), 0.56f, 12f, true, true);

            // 4. 分体式旋转大风车（优先使用「大风车2.0」，风叶持续迎风旋转，左入口大风车按 E 可加速旋转完成任务 6！）
            string windmillFolder = AssetDatabase.IsValidFolder("Assets/Art/Models/大风车2.0") ? "大风车2.0" : "小风车";
            GameObject mainWindmill = InstantiateArtModel(
                windmillFolder, decorRoot.transform, new Vector3(-3.4f, 0f, 1.5f), 2.55f, -72f,
                true, true, null, false, false, true, out Transform blade1);
            if (mainWindmill != null)
            {
                mainWindmill.name = "Interactive_Windmill";
                FarmInteractable wm = mainWindmill.AddComponent<FarmInteractable>();
                wm.propMode = FarmPropMode.Windmill;
                wm.windmillBladePivot = blade1;
                wm.defaultPrompt = "按 E 让果园入口大风车加速转动";
                wm.bonusSfxSource = sfxSource;
                wm.customRange = 3.4f;
                windmillTransform = mainWindmill.transform;
                if (blade1 != null) windmillBlades.Add(blade1);
            }

            InstantiateArtModel(
                windmillFolder, decorRoot.transform, new Vector3(3.6f, 0f, 1.5f), 2.55f, -112f,
                true, true, null, false, false, true, out Transform blade2);
            if (blade2 != null) windmillBlades.Add(blade2);

            InstantiateArtModel(
                windmillFolder, decorRoot.transform, new Vector3(10.5f, 0f, 6.2f), 2.95f, -125f,
                true, true, null, false, false, true, out Transform blade3);
            if (blade3 != null) windmillBlades.Add(blade3);

            // 5. 陶瓷罐（小屋门口与广场角落，直立摆放）
            InstantiateArtModel("陶瓷罐", decorRoot.transform, new Vector3(-6.4f, 0f, -5.2f), 0.78f, 15f, true, true);
            InstantiateArtModel("陶瓷罐", decorRoot.transform, new Vector3(-5.5f, 0f, -5.9f), 0.58f, 60f, false, true);
            InstantiateArtModel("陶瓷罐", decorRoot.transform, new Vector3(3.2f, 0f, -6.9f), 0.70f, -25f, true, true);

            // 6. 远景装饰麻布袋/草坪点缀（避开右侧花田与入口）
            InstantiateArtModel("树桩", decorRoot.transform, new Vector3(-9.2f, 0f, 1.2f), 0.62f, 25f, true, true);
            InstantiateArtModel("树桩", decorRoot.transform, new Vector3(2.4f, 0f, 8.6f), 0.58f, 110f, true, true);

            // 7. 围栏外缘绿意花丛点缀（仅在农场外圈围栏旁，花田内部不放）
            Vector3[] bushPositions =
            {
                new Vector3(-11.2f, 0f, 7.5f),
                new Vector3(-4.2f, 0f, 9.4f),
                new Vector3(2.6f, 0f, 10.2f),
                new Vector3(11.4f, 0f, 3.2f),
                new Vector3(-3.8f, 0f, -8.5f)
            };
            for (int i = 0; i < bushPositions.Length; i++)
            {
                InstantiateArtModel("花丛", decorRoot.transform, bushPositions[i], 0.68f + (i % 2) * 0.12f, i * 57f, false, true);
            }

            // 8. 动态振翅蝴蝶（2 只在右侧阳光花田上空飞舞，1 只在西侧花坛，1 只在果园）
            Vector3[] butterflyCenters =
            {
                new Vector3(8.3f, 1.65f, -4.4f),
                new Vector3(9.6f, 1.95f, -5.3f),
                new Vector3(-4.8f, 1.60f, -2.0f),
                new Vector3(1.8f, 2.05f, 5.2f)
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

            // 2. 低矮木栅栏围栏（高 0.64m，不遮挡 45° 斜俯视线）
            GameObject fenceGroup = new GameObject("FlowerFieldFence");
            fenceGroup.transform.SetParent(patchRoot.transform, false);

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

            // 3. 生成 36 朵茂密、大小不一（0.48m ~ 1.18m）的花朵与对应的 36 颗播种嫩绿小芽
            // 按列（从西侧入口向东）有序排列，播种与浇水绽放时形成漂亮的由近及远波浪动画！
            List<Transform> patchFlowers = new List<Transform>();
            List<Vector3> fullScales = new List<Vector3>();
            List<Transform> patchSprouts = new List<Transform>();

            const int cols = 6;
            const int rows = 6;
            int idx = 0;
            for (int c = 0; c < cols; c++)
            {
                for (int r = 0; r < rows; r++)
                {
                    idx++;
                    float baseX = Mathf.Lerp(-2.22f, 2.22f, c / (float)(cols - 1));
                    float baseZ = Mathf.Lerp(-1.82f, 1.82f, r / (float)(rows - 1));

                    // 确定性自然微偏移与丰富高低错落（避免死板棋盘格）
                    float jitterX = Mathf.Sin(idx * 2.17f + c * 0.9f) * 0.24f;
                    float jitterZ = Mathf.Cos(idx * 1.73f + r * 1.1f) * 0.22f;
                    float localX = Mathf.Clamp(baseX + jitterX, -2.35f, 2.35f);
                    float localZ = Mathf.Clamp(baseZ + jitterZ, -1.95f, 1.95f);

                    float sizeFactor = 0.5f + 0.5f * Mathf.Sin(idx * 1.91f + c * 0.7f);
                    float matureHeight = Mathf.Lerp(0.48f, 1.18f, sizeFactor);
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
                    sproutObj.transform.localScale = Vector3.one * Mathf.Lerp(0.85f, 1.25f, sizeFactor);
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
            scaler.matchWidthOrHeight = 0.5f;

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
            // 1. 左上角：圆角治愈风《今日农场康复任务卡》（含进度条 + 6 条独立任务行）
            // =================================================================
            RectTransform taskPanel = CreatePanel(canvasObj.transform, "TaskPanel",
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(26f, -20f), new Vector2(560f, 428f), cardIvory);
            hud.taskCardBg = taskPanel.GetComponent<Image>();

            RectTransform headerStrip = CreatePanel(taskPanel, "HeaderStrip",
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(14f, -12f), new Vector2(532f, 48f), new Color(0.90f, 0.96f, 0.92f, 1f));
            hud.taskHeaderBg = headerStrip.GetComponent<Image>();

            CreateText(headerStrip, "Title", "阳光小农场 · 康复小任务", uiFont, 23, FontStyle.Bold, accentGreen,
                new Vector2(18f, -6f), new Vector2(360f, 36f), TextAnchor.MiddleLeft);

            RectTransform countBadge = CreatePanel(headerStrip, "CountBadge",
                new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                new Vector2(-12f, 0f), new Vector2(124f, 32f), new Color(0.93f, 0.62f, 0.24f, 1f));
            hud.taskCountBadgeBg = countBadge.GetComponent<Image>();
            hud.taskCountBadgeText = CreateStretchedText(countBadge, "CountText", "0 / 6", uiFont, 17, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter);

            // 进度条轨道 + 填充条
            RectTransform track = CreatePanel(taskPanel, "ProgressTrack",
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(18f, -68f), new Vector2(524f, 10f), new Color(0.85f, 0.90f, 0.87f, 1f));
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

            // 6 条独立彩色任务行
            int taskCount = FarmTaskManager.TotalTaskCount;
            hud.taskRowBgs = new Image[taskCount];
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
                "6. 按 E 让果园入口大风车加速转动"
            };

            for (int i = 0; i < taskCount; i++)
            {
                float y = -88f - i * 45f;
                RectTransform row = CreatePanel(taskPanel, $"TaskRow_{i + 1}",
                    new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                    new Vector2(16f, y), new Vector2(528f, 40f), new Color(0.96f, 0.96f, 0.93f, 0.95f));
                hud.taskRowBgs[i] = row.GetComponent<Image>();

                RectTransform badge = CreatePanel(row, "StatusBadge",
                    new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                    new Vector2(10f, 0f), new Vector2(96f, 26f), new Color(0.93f, 0.62f, 0.24f, 1f));
                hud.taskBadgeBgs[i] = badge.GetComponent<Image>();
                hud.taskBadgeTexts[i] = CreateStretchedText(badge, "BadgeText", "● 待完成", uiFont, 15, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter);

                hud.taskTitleTexts[i] = CreateText(row, "TaskTitle", initTitles[i], uiFont, 18, FontStyle.Bold, darkText,
                    new Vector2(118f, -4f), new Vector2(400f, 32f), TextAnchor.MiddleLeft);
            }

            hud.statsText = CreateText(taskPanel, "Stats", "", uiFont, 16, FontStyle.Normal, new Color(0.38f, 0.45f, 0.42f, 1f),
                new Vector2(18f, -364f), new Vector2(524f, 52f), TextAnchor.UpperLeft);

            // =================================================================
            // 2. 右上角：紧凑 AI 状态与操作卡
            // =================================================================
            RectTransform statusPanel = CreatePanel(canvasObj.transform, "StatusPanel",
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-28f, -24f), new Vector2(476f, 152f), cardIvory);
            hud.statusCardBg = statusPanel.GetComponent<Image>();

            RectTransform dot = CreatePanel(statusPanel, "StatusDot",
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(20f, -24f), new Vector2(16f, 16f), new Color(0.22f, 0.66f, 0.42f, 1f));
            hud.keyStatusDot = dot.GetComponent<Image>();

            hud.keyStatusText = CreateText(statusPanel, "KeyStatus", "AI 状态读取中...", uiFont, 19, FontStyle.Bold, darkText,
                new Vector2(46f, -15f), new Vector2(414f, 34f), TextAnchor.MiddleLeft);

            hud.archiveStatusText = CreateText(statusPanel, "ArchiveStatus", "档案已同步：database/rehab_archive.json", uiFont, 17, FontStyle.Normal, accentGreen,
                new Vector2(20f, -52f), new Vector2(436f, 30f), TextAnchor.MiddleLeft);

            hud.reloadKeysButton = CreateButton(statusPanel, "BtnReloadKeys", "重载密钥", uiFont, 18,
                new Color(0.25f, 0.54f, 0.76f, 1f), Color.white, new Vector2(20f, -92f), new Vector2(210f, 42f));

            hud.restartButton = CreateButton(statusPanel, "BtnRestart", "重新开始本轮", uiFont, 18,
                accentOrange, Color.white, new Vector2(246f, -92f), new Vector2(210f, 42f));

            // =================================================================
            // 3. 中上方：柔和圆角 Toast 鼓励条
            // =================================================================
            RectTransform toastPanel = CreatePanel(canvasObj.transform, "ToastPanel",
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -26f), new Vector2(720f, 56f), new Color(0.18f, 0.56f, 0.37f, 0.96f));
            hud.toastRoot = toastPanel.gameObject;
            hud.toastBg = toastPanel.GetComponent<Image>();
            hud.toastText = CreateStretchedText(toastPanel, "ToastText", "", uiFont, 21, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter);

            // =================================================================
            // 4. 画面中下方：靠近物品交互胶囊提示
            // =================================================================
            RectTransform promptPanel = CreatePanel(canvasObj.transform, "InteractPrompt",
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 326f), new Vector2(540f, 52f), new Color(0.13f, 0.22f, 0.19f, 0.92f));
            hud.interactPromptRoot = promptPanel.gameObject;
            hud.interactPromptBg = promptPanel.GetComponent<Image>();
            hud.interactPromptText = CreateStretchedText(promptPanel, "PromptText", "▸ 按 E 交互", uiFont, 22, FontStyle.Bold, new Color(1f, 0.93f, 0.56f, 1f), TextAnchor.MiddleCenter);

            // =================================================================
            // 5. 底部：阿狸圆角对话卡 + 头像徽章 + 语音状态胶囊 + 快捷求助 + 文字输入
            // =================================================================
            RectTransform chatPanel = CreatePanel(canvasObj.transform, "BottomChatPanel",
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 20f), new Vector2(1140f, 286f), cardIvory);
            hud.chatCardBg = chatPanel.GetComponent<Image>();

            // 圆形头像徽章
            RectTransform avatar = CreatePanel(chatPanel, "SpeakerAvatar",
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(22f, -20f), new Vector2(68f, 68f), accentOrange);
            hud.speakerAvatarBg = avatar.GetComponent<Image>();
            hud.speakerAvatarText = CreateStretchedText(avatar, "AvatarLabel", "阿狸", uiFont, 21, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter);

            hud.dialogueSpeakerText = CreateText(chatPanel, "Speaker", "阿狸（AI 陪伴伙伴）", uiFont, 20, FontStyle.Bold, accentOrange,
                new Vector2(106f, -16f), new Vector2(360f, 30f), TextAnchor.MiddleLeft);

            hud.dialogueBodyText = CreateText(chatPanel, "DialogueBody", "", uiFont, 23, FontStyle.Normal, darkText,
                new Vector2(106f, -48f), new Vector2(1008f, 68f), TextAnchor.UpperLeft);

            // 语音状态胶囊条
            RectTransform voiceBar = CreatePanel(chatPanel, "VoiceStatusBar",
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(22f, -124f), new Vector2(1096f, 42f), new Color(0.19f, 0.45f, 0.35f, 0.96f));
            hud.voiceIndicatorBg = voiceBar.GetComponent<Image>();
            hud.voiceStatusText = CreateText(voiceBar, "VoiceText", "● 语音交互 · 按住 V 键跟阿狸语音说话", uiFont, 19, FontStyle.Bold, Color.white,
                new Vector2(20f, -4f), new Vector2(1056f, 34f), TextAnchor.MiddleLeft);

            // 3 个快捷求助胶囊按钮
            hud.quickGreetButton = CreateButton(chatPanel, "BtnQuickGreet", "快捷 · 跟阿狸打招呼", uiFont, 17,
                new Color(0.94f, 0.55f, 0.24f, 1f), Color.white, new Vector2(22f, -176f), new Vector2(204f, 38f));
            hud.quickWhatToDoButton = CreateButton(chatPanel, "BtnQuickHelp", "快捷 · 我不知道干什么了", uiFont, 17,
                new Color(0.22f, 0.58f, 0.45f, 1f), Color.white, new Vector2(238f, -176f), new Vector2(234f, 38f));
            hud.quickWhereAppleButton = CreateButton(chatPanel, "BtnQuickWhere", "快捷 · 红苹果在哪里？", uiFont, 17,
                new Color(0.84f, 0.34f, 0.30f, 1f), Color.white, new Vector2(484f, -176f), new Vector2(216f, 38f));

            // 备用文字输入框 + 发送按钮
            hud.fallbackInputField = CreateInputField(chatPanel, "FallbackInput", "备用文字输入：点此输入想对阿狸说的话，按回车发送...",
                uiFont, new Vector2(22f, -224f), new Vector2(936f, 44f), out Image inputBg);
            hud.fallbackInputBg = inputBg;

            hud.sendTextButton = CreateButton(chatPanel, "BtnSendText", "发送", uiFont, 19,
                accentGreen, Color.white, new Vector2(972f, -224f), new Vector2(146f, 44f));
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
