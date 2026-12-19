#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace JungleQuest.EditorTools
{
    public class JungleQuestAssets
    {
        public Dictionary<string, Material> materials = new Dictionary<string, Material>(StringComparer.OrdinalIgnoreCase);
        public GameObject aaravPrefab;
        public GameObject ceibaTreePrefab;
        public GameObject palmTreePrefab;
        public GameObject canopyTreePrefab;
        public GameObject bushPrefab;
        public GameObject fernPrefab;
        public GameObject grassPrefab;
        public GameObject vinePrefab;
        public GameObject boulderAPrefab;
        public GameObject boulderBPrefab;
        public GameObject fallenLogPrefab;
        public GameObject steppingStonePrefab;
        public GameObject bridgeSectionPrefab;
        public GameObject bridgePostPrefab;
        public GameObject raftPrefab;
        public GameObject templePyramidPrefab;
        public GameObject templePillarPrefab;
        public GameObject templeArchwayPrefab;
        public GameObject templeWallPrefab;
        public GameObject templeStairsPrefab;
        public GameObject altarPedestalPrefab;
        public GameObject torchBrazierPrefab;
        public GameObject coinPrefab;
        public GameObject relicPrefab;
        public GameObject chestPrefab;
        public GameObject herbPrefab;
        public GameObject checkpointPrefab;
        public GameObject woodenGatePrefab;
        public GameObject signpostPrefab;
        public GameObject spikeTrapPrefab;
        public GameObject climbVineWallPrefab;
        public GameObject vfxCoinSparkle;
        public GameObject vfxRelicBurst;
        public GameObject vfxDustPuff;
        public GameObject vfxHitSparks;
        public GameObject vfxHealGlow;
        public GameObject vfxWaterSplash;
    }

    public static class JungleQuestAssetGenerator
    {
        private const string MatDir = "Assets/Materials";
        private const string AnimDir = "Assets/Animations";
        private const string SettingsDir = "Assets/Settings";

        [MenuItem("Jungle Quest/1. Generate URP Assets, Materials & Prefabs", false, 1)]
        public static JungleQuestAssets GenerateAllMenu()
        {
            JungleQuestAssets assets = GenerateAll();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[JungleQuest] All URP assets, PBR materials, LOD prefabs, AnimatorController, and Aarav prefab generated!");
            return assets;
        }

        public static JungleQuestAssets GenerateAll()
        {
            EnsureFolder(MatDir);
            EnsureFolder(AnimDir);
            EnsureFolder(SettingsDir);
            EnsureFolder("Assets/Prefabs/Player");
            EnsureFolder("Assets/Prefabs/Environment");
            EnsureFolder("Assets/Prefabs/Collectibles");
            EnsureFolder("Assets/Prefabs/Hazards");
            EnsureFolder("Assets/Prefabs/VFX");

            EnsureUrpPipelineAsset();

            JungleQuestAssets result = new JungleQuestAssets();
            CreateMaterials(result);
            AnimatorController aaravController = BuildAaravAnimatorController();
            result.aaravPrefab = BuildAaravPrefab(result, aaravController);
            BuildEnvironmentPrefabs(result);
            BuildVfxPrefabs(result);
            return result;
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string[] parts = path.Split('/');
            string cur = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = cur + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next))
                {
                    AssetDatabase.CreateFolder(cur, parts[i]);
                }
                cur = next;
            }
        }

        private static void EnsureUrpPipelineAsset()
        {
            string urpPath = SettingsDir + "/URP_JungleBalanced.asset";
            string rendPath = SettingsDir + "/URP_JungleRenderer.asset";

            UniversalRenderPipelineAsset existing = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(urpPath);
            if (existing != null)
            {
                GraphicsSettings.defaultRenderPipeline = existing;
                QualitySettings.renderPipeline = existing;
                return;
            }

            UniversalRendererData rendererData = ScriptableObject.CreateInstance<UniversalRendererData>();
            AssetDatabase.CreateAsset(rendererData, rendPath);

            UniversalRenderPipelineAsset urpAsset = UniversalRenderPipelineAsset.Create(rendererData);
            urpAsset.shadowDistance = 40f;
            urpAsset.mainLightShadowmapResolution = 1024;
            urpAsset.shadowCascadeCount = 2;
            urpAsset.renderScale = 1.0f;
            urpAsset.msaaSampleCount = 2;
            urpAsset.supportsCameraDepthTexture = false;
            urpAsset.supportsCameraOpaqueTexture = false;
            AssetDatabase.CreateAsset(urpAsset, urpPath);

            GraphicsSettings.defaultRenderPipeline = urpAsset;
            QualitySettings.renderPipeline = urpAsset;
            AssetDatabase.SaveAssets();
        }

        private static void CreateMaterials(JungleQuestAssets a)
        {
            Shader litShader = Shader.Find("Universal Render Pipeline/Lit");
            if (litShader == null) litShader = Shader.Find("Standard");

            Shader foliageShader = Shader.Find("JungleQuest/FoliageWind");
            if (foliageShader == null) foliageShader = litShader;

            Shader waterShader = Shader.Find("JungleQuest/TropicalWater");
            if (waterShader == null) waterShader = litShader;

            Shader skyShader = Shader.Find("Skybox/Panoramic");

            // Environment PBR materials
            a.materials["Bark"] = MakeLitMat("Mat_Bark", litShader, "Assets/Textures/Environment/JungleBark_Albedo.png", "Assets/Textures/Environment/JungleBark_Normal.png", Color.white, 0.0f, 0.22f);
            a.materials["PalmBark"] = MakeLitMat("Mat_PalmBark", litShader, "Assets/Textures/Environment/PalmBark_Albedo.png", "Assets/Textures/Environment/PalmBark_Normal.png", Color.white, 0.0f, 0.20f);
            a.materials["MossyRock"] = MakeLitMat("Mat_MossyRock", litShader, "Assets/Textures/Environment/MossyRock_Albedo.png", "Assets/Textures/Environment/MossyRock_Normal.png", Color.white, 0.0f, 0.28f);
            a.materials["BridgeWood"] = MakeLitMat("Mat_BridgeWood", litShader, "Assets/Textures/Environment/BridgeWood_Albedo.png", "Assets/Textures/Environment/BridgeWood_Normal.png", Color.white, 0.0f, 0.25f);
            a.materials["Rope"] = MakeLitMat("Mat_Rope", litShader, "Assets/Textures/Environment/Rope_Albedo.png", "Assets/Textures/Environment/Rope_Normal.png", Color.white, 0.0f, 0.12f);
            a.materials["TempleStone"] = MakeLitMat("Mat_TempleStone", litShader, "Assets/Textures/Environment/TempleStone_Albedo.png", "Assets/Textures/Environment/TempleStone_Normal.png", Color.white, 0.0f, 0.30f);
            a.materials["Gold"] = MakeLitMat("Mat_Gold", litShader, "Assets/Textures/Environment/GoldMetal_Albedo.png", null, new Color(1f, 0.92f, 0.68f), 0.92f, 0.72f);
            a.materials["Thorns"] = MakeLitMat("Mat_Thorns", litShader, "Assets/Textures/Environment/Thorns_Albedo.png", null, Color.white, 0.0f, 0.18f);
            a.materials["Berry"] = MakeLitMat("Mat_Berry", litShader, null, null, new Color(0.86f, 0.18f, 0.20f), 0.0f, 0.65f);
            a.materials["Foliage"] = MakeLitMat("Mat_FoliageCanopy", litShader, "Assets/Textures/Environment/JungleGrass_Albedo.png", "Assets/Textures/Environment/JungleGrass_Normal.png", new Color(0.76f, 0.92f, 0.70f), 0.0f, 0.16f);

            // Wind-swaying cutout foliage materials
            a.materials["LeafCard"] = MakeFoliageMat("Mat_LeafCard", foliageShader, "Assets/Textures/Environment/TropicalLeaf_Albedo.png", 0.10f);
            a.materials["FernCard"] = MakeFoliageMat("Mat_FernCard", foliageShader, "Assets/Textures/Environment/FernLeaf_Albedo.png", 0.13f);
            a.materials["GrassCard"] = MakeFoliageMat("Mat_GrassCard", foliageShader, "Assets/Textures/Environment/GrassBlade_Albedo.png", 0.16f);

            // Water shader material
            Material waterMat = LoadOrCreateMat("Mat_Water", waterShader);
            Texture2D ripple = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/Environment/WaterRipple_Normal.png");
            if (ripple != null && waterMat.HasProperty("_BumpMap")) waterMat.SetTexture("_BumpMap", ripple);
            waterMat.enableInstancing = true;
            EditorUtility.SetDirty(waterMat);
            a.materials["Water"] = waterMat;

            // Aarav explorer character materials
            a.materials["Shirt"] = MakeLitMat("Mat_AaravShirt", litShader, "Assets/Textures/Character/Aarav_Shirt_Albedo.png", "Assets/Textures/Character/Aarav_Shirt_Normal.png", Color.white, 0.0f, 0.16f);
            a.materials["Trousers"] = MakeLitMat("Mat_AaravTrousers", litShader, "Assets/Textures/Character/Aarav_Trousers_Albedo.png", "Assets/Textures/Character/Aarav_Trousers_Normal.png", Color.white, 0.0f, 0.14f);
            a.materials["Leather"] = MakeLitMat("Mat_AaravLeather", litShader, "Assets/Textures/Character/Aarav_Leather_Albedo.png", "Assets/Textures/Character/Aarav_Leather_Normal.png", Color.white, 0.0f, 0.36f);
            a.materials["Backpack"] = MakeLitMat("Mat_AaravBackpack", litShader, "Assets/Textures/Character/Aarav_Backpack_Albedo.png", null, Color.white, 0.0f, 0.18f);
            a.materials["Skin"] = MakeLitMat("Mat_AaravSkin", litShader, "Assets/Textures/Character/Aarav_Skin_Albedo.png", null, Color.white, 0.0f, 0.28f);
            a.materials["Hair"] = MakeLitMat("Mat_AaravHair", litShader, "Assets/Textures/Character/Aarav_Hair_Albedo.png", null, Color.white, 0.0f, 0.32f);
            a.materials["WatchDial"] = MakeLitMat("Mat_AaravWatch", litShader, "Assets/Textures/Character/Aarav_WatchDial.png", null, Color.white, 0.2f, 0.72f);
            a.materials["Metal"] = MakeLitMat("Mat_AaravMetal", litShader, null, null, new Color(0.76f, 0.68f, 0.44f), 0.9f, 0.70f);

            // Skybox materials per zone
            if (skyShader != null)
            {
                ZoneDefinition[] zones = ZoneCatalog.GetAll();
                for (int i = 0; i < zones.Length; i++)
                {
                    string key = zones[i].skyTextureName;
                    Material sm = LoadOrCreateMat("Mat_" + key, skyShader);
                    Texture2D st = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/Sky/" + key + ".png");
                    if (st != null) sm.SetTexture("_MainTex", st);
                    EditorUtility.SetDirty(sm);
                    a.materials[key] = sm;
                }
            }
        }

        private static Material LoadOrCreateMat(string name, Shader shader)
        {
            string path = MatDir + "/" + name + ".mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            else if (shader != null && mat.shader != shader)
            {
                mat.shader = shader;
            }
            return mat;
        }

        private static Material MakeLitMat(string name, Shader shader, string albedoPath, string normalPath, Color tint, float metallic, float smoothness)
        {
            Material mat = LoadOrCreateMat(name, shader);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", tint);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", tint);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", smoothness);

            if (!string.IsNullOrEmpty(albedoPath))
            {
                Texture2D alb = AssetDatabase.LoadAssetAtPath<Texture2D>(albedoPath);
                if (alb != null)
                {
                    if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", alb);
                    if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", alb);
                }
            }
            if (!string.IsNullOrEmpty(normalPath))
            {
                Texture2D nrm = AssetDatabase.LoadAssetAtPath<Texture2D>(normalPath);
                if (nrm != null && mat.HasProperty("_BumpMap"))
                {
                    mat.SetTexture("_BumpMap", nrm);
                    mat.EnableKeyword("_NORMALMAP");
                }
            }
            mat.enableInstancing = true;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material MakeFoliageMat(string name, Shader shader, string texPath, float windStrength)
        {
            Material mat = LoadOrCreateMat(name, shader);
            Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
            if (tex != null)
            {
                if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
                if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", tex);
            }
            if (mat.HasProperty("_WindStrength")) mat.SetFloat("_WindStrength", windStrength);
            if (mat.HasProperty("_Cutoff")) mat.SetFloat("_Cutoff", 0.42f);
            mat.enableInstancing = true;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        // Reads unique `usemtl` names from an OBJ file in first-appearance order so sub-meshes match exact materials!
        private static string[] ReadObjMaterialOrder(string assetPath)
        {
            List<string> order = new List<string>();
            if (!File.Exists(assetPath)) return order.ToArray();
            string[] lines = File.ReadAllLines(assetPath);
            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i].Trim();
                if (line.StartsWith("usemtl ", StringComparison.Ordinal))
                {
                    string mName = line.Substring(7).Trim();
                    if (!order.Contains(mName))
                    {
                        order.Add(mName);
                    }
                }
            }
            return order.ToArray();
        }

        private static void AssignObjMaterials(GameObject instance, string objPath, JungleQuestAssets a)
        {
            string[] matKeys = ReadObjMaterialOrder(objPath);
            MeshRenderer[] renderers = instance.GetComponentsInChildren<MeshRenderer>(true);
            for (int r = 0; r < renderers.Length; r++)
            {
                MeshRenderer mr = renderers[r];
                MeshFilter mf = mr.GetComponent<MeshFilter>();
                int subCount = (mf != null && mf.sharedMesh != null) ? mf.sharedMesh.subMeshCount : 1;
                Material[] mats = new Material[subCount];
                for (int s = 0; s < subCount; s++)
                {
                    string key = s < matKeys.Length ? matKeys[s] : (matKeys.Length > 0 ? matKeys[0] : "Bark");
                    Material found;
                    if (!a.materials.TryGetValue(key, out found))
                    {
                        found = a.materials["TempleStone"];
                    }
                    mats[s] = found;
                }
                mr.sharedMaterials = mats;
            }
        }

        private static GameObject InstantiateObjPart(string objPath, string name, Transform parent, Vector3 localPos, JungleQuestAssets a)
        {
            GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(objPath);
            if (asset == null)
            {
                Debug.LogWarning("[JungleQuest] Missing mesh: " + objPath);
                return new GameObject(name);
            }
            GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(asset);
            inst.name = name;
            inst.transform.SetParent(parent, false);
            inst.transform.localPosition = localPos;
            inst.transform.localRotation = Quaternion.identity;
            inst.transform.localScale = Vector3.one;
            AssignObjMaterials(inst, objPath, a);
            return inst;
        }

        private static GameObject BuildAaravPrefab(JungleQuestAssets a, AnimatorController controller)
        {
            string prefabPath = "Assets/Prefabs/Player/Aarav.prefab";
            GameObject root = new GameObject("Aarav_Explorer");
            root.tag = GameConstants.TagPlayer;
            root.layer = GameConstants.LayerPlayer;

            CharacterController cc = root.AddComponent<CharacterController>();
            cc.height = 1.78f;
            cc.radius = 0.32f;
            cc.center = new Vector3(0f, 0.89f, 0f);
            cc.slopeLimit = 48f;
            cc.stepOffset = 0.42f;

            // Articulated pivot hierarchy (remember Unity OBJ X-flip -> Left is -X, Right is +X)
            GameObject rigRoot = new GameObject("Rig");
            rigRoot.transform.SetParent(root.transform, false);

            GameObject hips = InstantiateObjPart("Assets/Characters/Parts/Aarav_Hips.obj", "Hips", rigRoot.transform, new Vector3(0f, 0.96f, 0f), a);
            GameObject torso = InstantiateObjPart("Assets/Characters/Parts/Aarav_Torso.obj", "Torso", hips.transform, new Vector3(0f, 0.09f, 0f), a);
            GameObject head = InstantiateObjPart("Assets/Characters/Parts/Aarav_Head.obj", "Head", torso.transform, new Vector3(0f, 0.54f, 0f), a);

            GameObject lUArm = InstantiateObjPart("Assets/Characters/Parts/Aarav_LeftUpperArm.obj", "LeftUpperArm", torso.transform, new Vector3(-0.225f, 0.42f, 0f), a);
            GameObject lFore = InstantiateObjPart("Assets/Characters/Parts/Aarav_LeftForearm.obj", "LeftForearm", lUArm.transform, new Vector3(0f, -0.285f, 0f), a);

            GameObject rUArm = InstantiateObjPart("Assets/Characters/Parts/Aarav_RightUpperArm.obj", "RightUpperArm", torso.transform, new Vector3(0.225f, 0.42f, 0f), a);
            GameObject rFore = InstantiateObjPart("Assets/Characters/Parts/Aarav_RightForearm.obj", "RightForearm", rUArm.transform, new Vector3(0f, -0.285f, 0f), a);

            GameObject lThigh = InstantiateObjPart("Assets/Characters/Parts/Aarav_LeftThigh.obj", "LeftThigh", hips.transform, new Vector3(-0.105f, -0.04f, 0f), a);
            GameObject lShin = InstantiateObjPart("Assets/Characters/Parts/Aarav_LeftShin.obj", "LeftShin", lThigh.transform, new Vector3(0f, -0.43f, 0f), a);
            InstantiateObjPart("Assets/Characters/Parts/Aarav_LeftBoot.obj", "LeftBoot", lShin.transform, new Vector3(0f, -0.37f, 0f), a);

            GameObject rThigh = InstantiateObjPart("Assets/Characters/Parts/Aarav_RightThigh.obj", "RightThigh", hips.transform, new Vector3(0.105f, -0.04f, 0f), a);
            GameObject rShin = InstantiateObjPart("Assets/Characters/Parts/Aarav_RightShin.obj", "RightShin", rThigh.transform, new Vector3(0f, -0.43f, 0f), a);
            InstantiateObjPart("Assets/Characters/Parts/Aarav_RightBoot.obj", "RightBoot", rShin.transform, new Vector3(0f, -0.37f, 0f), a);

            Animator anim = rigRoot.AddComponent<Animator>();
            anim.runtimeAnimatorController = controller;
            anim.applyRootMotion = false;

            AnimationController animCtrl = root.AddComponent<AnimationController>();
            animCtrl.BindBones(anim, hips.transform, torso.transform, head.transform,
                lUArm.transform, lFore.transform, rUArm.transform, rFore.transform,
                lThigh.transform, lShin.transform, rThigh.transform, rShin.transform);

            PlayerController pc = root.AddComponent<PlayerController>();
            pc.BindReferences(animCtrl, null);
            root.AddComponent<HealthManager>();

            // Set layer recursively to Player
            SetLayerRecursive(root, GameConstants.LayerPlayer);

            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            UnityEngine.Object.DestroyImmediate(root);
            return saved;
        }

        private static AnimatorController BuildAaravAnimatorController()
        {
            string ctrlPath = AnimDir + "/AaravAnimator.controller";
            if (AssetDatabase.LoadAssetAtPath<AnimatorController>(ctrlPath) != null)
            {
                AssetDatabase.DeleteAsset(ctrlPath);
            }

            AnimatorController ctrl = AnimatorController.CreateAnimatorControllerAtPath(ctrlPath);
            ctrl.AddParameter(GameConstants.AnimSpeed, AnimatorControllerParameterType.Float);
            ctrl.AddParameter(GameConstants.AnimIsGrounded, AnimatorControllerParameterType.Bool);
            ctrl.AddParameter(GameConstants.AnimIsRunning, AnimatorControllerParameterType.Bool);
            ctrl.AddParameter(GameConstants.AnimIsCrouching, AnimatorControllerParameterType.Bool);
            ctrl.AddParameter(GameConstants.AnimIsClimbing, AnimatorControllerParameterType.Bool);
            ctrl.AddParameter(GameConstants.AnimIsFalling, AnimatorControllerParameterType.Bool);
            ctrl.AddParameter(GameConstants.AnimJump, AnimatorControllerParameterType.Trigger);
            ctrl.AddParameter(GameConstants.AnimCollect, AnimatorControllerParameterType.Trigger);

            AnimatorStateMachine sm = ctrl.layers[0].stateMachine;

            AnimatorState sIdle = sm.AddState("Idle");
            sIdle.motion = CreateClip("Aarav_Idle", true, 1.8f, 0f, 0f, 0f, 0f, 0f, 0f, 2f);
            AnimatorState sWalk = sm.AddState("Walking");
            sWalk.motion = CreateClip("Aarav_Walk", true, 0.9f, 0f, 28f, 34f, 24f, 24f, 4f, 0f);
            AnimatorState sRun = sm.AddState("Running");
            sRun.motion = CreateClip("Aarav_Run", true, 0.56f, -0.04f, 46f, 64f, 44f, 68f, 14f, 0f);
            AnimatorState sJump = sm.AddState("Jumping");
            sJump.motion = CreateStaticPoseClip("Aarav_Jump", 0.04f, -6f, -108f, -35f, -92f, -40f, -42f, 56f, 24f, 24f);
            AnimatorState sFall = sm.AddState("Falling");
            sFall.motion = CreateStaticPoseClip("Aarav_Fall", 0.0f, 10f, -128f, -24f, -128f, -24f, -20f, 34f, -10f, 26f);
            AnimatorState sCrouch = sm.AddState("Crouching");
            sCrouch.motion = CreateStaticPoseClip("Aarav_Crouch", -0.34f, 28f, -24f, -44f, -24f, -44f, -56f, 68f, -56f, 68f);
            AnimatorState sCollect = sm.AddState("Collecting");
            sCollect.motion = CreateStaticPoseClip("Aarav_Collect", -0.26f, 36f, -16f, -14f, -72f, -24f, -42f, 54f, -34f, 44f);
            AnimatorState sClimb = sm.AddState("Climbing");
            sClimb.motion = CreateClimbClip("Aarav_Climb", 0.85f);

            sm.defaultState = sIdle;

            // Core transitions
            AddCond(sIdle, sWalk, 0.1f, AnimatorConditionMode.Greater, GameConstants.AnimSpeed, 0.25f);
            AddCond(sWalk, sIdle, 0.12f, AnimatorConditionMode.Less, GameConstants.AnimSpeed, 0.20f);
            AddCond(sWalk, sRun, 0.1f, AnimatorConditionMode.If, GameConstants.AnimIsRunning, 0f);
            AddCond(sRun, sWalk, 0.12f, AnimatorConditionMode.IfNot, GameConstants.AnimIsRunning, 0f);

            AddBoolTrans(sm, sCrouch, AnimatorConditionMode.If, GameConstants.AnimIsCrouching);
            AddCond(sCrouch, sIdle, 0.12f, AnimatorConditionMode.IfNot, GameConstants.AnimIsCrouching, 0f);

            AddBoolTrans(sm, sClimb, AnimatorConditionMode.If, GameConstants.AnimIsClimbing);
            AddCond(sClimb, sIdle, 0.10f, AnimatorConditionMode.IfNot, GameConstants.AnimIsClimbing, 0f);

            AddTriggerTrans(sm, sJump, GameConstants.AnimJump);
            AddTriggerTrans(sm, sCollect, GameConstants.AnimCollect);
            AddCond(sCollect, sIdle, 0.15f, AnimatorConditionMode.If, GameConstants.AnimIsGrounded, 0f, true);

            AnimatorStateTransition toFall = sm.AddAnyStateTransition(sFall);
            toFall.hasExitTime = false;
            toFall.duration = 0.10f;
            toFall.canTransitionToSelf = false;
            toFall.AddCondition(AnimatorConditionMode.If, 0f, GameConstants.AnimIsFalling);
            toFall.AddCondition(AnimatorConditionMode.IfNot, 0f, GameConstants.AnimIsClimbing);

            AddCond(sJump, sIdle, 0.10f, AnimatorConditionMode.If, GameConstants.AnimIsGrounded, 0f);
            AddCond(sFall, sIdle, 0.10f, AnimatorConditionMode.If, GameConstants.AnimIsGrounded, 0f);

            EditorUtility.SetDirty(ctrl);
            return ctrl;
        }

        private static void AddCond(AnimatorState from, AnimatorState to, float dur, AnimatorConditionMode mode, string param, float threshold, bool hasExit = false)
        {
            AnimatorStateTransition tr = from.AddTransition(to);
            tr.hasExitTime = hasExit;
            if (hasExit) tr.exitTime = 0.88f;
            tr.duration = dur;
            tr.AddCondition(mode, threshold, param);
        }

        private static void AddBoolTrans(AnimatorStateMachine sm, AnimatorState to, AnimatorConditionMode mode, string param)
        {
            AnimatorStateTransition tr = sm.AddAnyStateTransition(to);
            tr.hasExitTime = false;
            tr.duration = 0.10f;
            tr.canTransitionToSelf = false;
            tr.AddCondition(mode, 0f, param);
        }

        private static void AddTriggerTrans(AnimatorStateMachine sm, AnimatorState to, string trigger)
        {
            AnimatorStateTransition tr = sm.AddAnyStateTransition(to);
            tr.hasExitTime = false;
            tr.duration = 0.08f;
            tr.canTransitionToSelf = false;
            tr.AddCondition(AnimatorConditionMode.If, 0f, trigger);
        }

        private static void SetRotXCurve(AnimationClip clip, string path, float t0, float v0, float tMid, float vMid, float t1, float v1)
        {
            AnimationCurve cx = new AnimationCurve(new Keyframe(t0, v0), new Keyframe(tMid, vMid), new Keyframe(t1, v1));
            clip.SetCurve(path, typeof(Transform), "localEulerAngles.x", cx);
        }

        private static AnimationClip CreateClip(string name, bool loop, float dur, float hipsDrop, float legAmp, float kneeAmp, float armAmp, float elbowBend, float torsoLean, float breatheAmp)
        {
            AnimationClip clip = new AnimationClip();
            clip.name = name;
            float mid = dur * 0.5f;

            AnimationCurve hipsY = new AnimationCurve(
                new Keyframe(0f, 0.96f + hipsDrop),
                new Keyframe(dur * 0.25f, 0.96f + hipsDrop + (legAmp > 0f ? 0.04f : breatheAmp * 0.008f)),
                new Keyframe(mid, 0.96f + hipsDrop),
                new Keyframe(dur * 0.75f, 0.96f + hipsDrop + (legAmp > 0f ? 0.04f : -breatheAmp * 0.008f)),
                new Keyframe(dur, 0.96f + hipsDrop)
            );
            clip.SetCurve("Hips", typeof(Transform), "localPosition.y", hipsY);
            SetRotXCurve(clip, "Hips/Torso", 0f, torsoLean, mid, torsoLean + breatheAmp, dur, torsoLean);

            SetRotXCurve(clip, "Hips/LeftThigh", 0f, -legAmp, mid, legAmp, dur, -legAmp);
            SetRotXCurve(clip, "Hips/RightThigh", 0f, legAmp, mid, -legAmp, dur, legAmp);
            SetRotXCurve(clip, "Hips/LeftThigh/LeftShin", 0f, 4f, mid, kneeAmp, dur, 4f);
            SetRotXCurve(clip, "Hips/RightThigh/RightShin", 0f, kneeAmp, mid, 4f, dur, kneeAmp);

            SetRotXCurve(clip, "Hips/Torso/LeftUpperArm", 0f, armAmp, mid, -armAmp, dur, armAmp);
            SetRotXCurve(clip, "Hips/Torso/RightUpperArm", 0f, -armAmp, mid, armAmp, dur, -armAmp);
            SetRotXCurve(clip, "Hips/Torso/LeftUpperArm/LeftForearm", 0f, -elbowBend, mid, -elbowBend * 0.8f, dur, -elbowBend);
            SetRotXCurve(clip, "Hips/Torso/RightUpperArm/RightForearm", 0f, -elbowBend, mid, -elbowBend * 0.8f, dur, -elbowBend);

            if (loop)
            {
                AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
                settings.loopTime = true;
                AnimationUtility.SetAnimationClipSettings(clip, settings);
            }
            AssetDatabase.CreateAsset(clip, AnimDir + "/" + name + ".anim");
            return clip;
        }

        private static AnimationClip CreateStaticPoseClip(string name, float hipsDeltaY, float torsoX, float lArmX, float lForeX, float rArmX, float rForeX, float lThighX, float lShinX, float rThighX, float rShinX)
        {
            AnimationClip clip = new AnimationClip();
            clip.name = name;
            clip.SetCurve("Hips", typeof(Transform), "localPosition.y", AnimationCurve.Constant(0f, 0.5f, 0.96f + hipsDeltaY));
            clip.SetCurve("Hips/Torso", typeof(Transform), "localEulerAngles.x", AnimationCurve.Constant(0f, 0.5f, torsoX));
            clip.SetCurve("Hips/Torso/LeftUpperArm", typeof(Transform), "localEulerAngles.x", AnimationCurve.Constant(0f, 0.5f, lArmX));
            clip.SetCurve("Hips/Torso/LeftUpperArm/LeftForearm", typeof(Transform), "localEulerAngles.x", AnimationCurve.Constant(0f, 0.5f, lForeX));
            clip.SetCurve("Hips/Torso/RightUpperArm", typeof(Transform), "localEulerAngles.x", AnimationCurve.Constant(0f, 0.5f, rArmX));
            clip.SetCurve("Hips/Torso/RightUpperArm/RightForearm", typeof(Transform), "localEulerAngles.x", AnimationCurve.Constant(0f, 0.5f, rForeX));
            clip.SetCurve("Hips/LeftThigh", typeof(Transform), "localEulerAngles.x", AnimationCurve.Constant(0f, 0.5f, lThighX));
            clip.SetCurve("Hips/LeftThigh/LeftShin", typeof(Transform), "localEulerAngles.x", AnimationCurve.Constant(0f, 0.5f, lShinX));
            clip.SetCurve("Hips/RightThigh", typeof(Transform), "localEulerAngles.x", AnimationCurve.Constant(0f, 0.5f, rThighX));
            clip.SetCurve("Hips/RightThigh/RightShin", typeof(Transform), "localEulerAngles.x", AnimationCurve.Constant(0f, 0.5f, rShinX));
            AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = true;
            AnimationUtility.SetAnimationClipSettings(clip, settings);
            AssetDatabase.CreateAsset(clip, AnimDir + "/" + name + ".anim");
            return clip;
        }

        private static AnimationClip CreateClimbClip(string name, float dur)
        {
            AnimationClip clip = new AnimationClip();
            clip.name = name;
            float mid = dur * 0.5f;
            SetRotXCurve(clip, "Hips/Torso", 0f, 8f, mid, 10f, dur, 8f);
            SetRotXCurve(clip, "Hips/Torso/LeftUpperArm", 0f, -155f, mid, -110f, dur, -155f);
            SetRotXCurve(clip, "Hips/Torso/RightUpperArm", 0f, -110f, mid, -155f, dur, -110f);
            SetRotXCurve(clip, "Hips/Torso/LeftUpperArm/LeftForearm", 0f, -35f, mid, -50f, dur, -35f);
            SetRotXCurve(clip, "Hips/Torso/RightUpperArm/RightForearm", 0f, -50f, mid, -35f, dur, -50f);
            SetRotXCurve(clip, "Hips/LeftThigh", 0f, -24f, mid, -58f, dur, -24f);
            SetRotXCurve(clip, "Hips/RightThigh", 0f, -58f, mid, -24f, dur, -58f);
            SetRotXCurve(clip, "Hips/LeftThigh/LeftShin", 0f, 45f, mid, 68f, dur, 45f);
            SetRotXCurve(clip, "Hips/RightThigh/RightShin", 0f, 68f, mid, 45f, dur, 68f);
            AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = true;
            AnimationUtility.SetAnimationClipSettings(clip, settings);
            AssetDatabase.CreateAsset(clip, AnimDir + "/" + name + ".anim");
            return clip;
        }

        private static GameObject BuildLodPrefab(string prefabName, string[] objPaths, float[] screenHeights, bool addTrunkCollider, float colliderRadius, float colliderHeight, JungleQuestAssets a)
        {
            GameObject root = new GameObject(prefabName);
            root.layer = GameConstants.LayerEnvironment;
            LODGroup lodGroup = root.AddComponent<LODGroup>();
            LOD[] lods = new LOD[objPaths.Length];

            for (int i = 0; i < objPaths.Length; i++)
            {
                GameObject child = InstantiateObjPart(objPaths[i], prefabName + "_LOD" + i, root.transform, Vector3.zero, a);
                Renderer[] rends = child.GetComponentsInChildren<Renderer>(true);
                lods[i] = new LOD(screenHeights[i], rends);
            }
            lodGroup.SetLODs(lods);
            lodGroup.RecalculateBounds();

            if (addTrunkCollider)
            {
                CapsuleCollider cap = root.AddComponent<CapsuleCollider>();
                cap.radius = colliderRadius;
                cap.height = colliderHeight;
                cap.center = new Vector3(0f, colliderHeight * 0.5f, 0f);
            }
            else
            {
                BoxCollider bc = root.AddComponent<BoxCollider>();
                bc.size = new Vector3(2.4f, 1.5f, 2.1f);
                bc.center = new Vector3(0f, 0.75f, 0f);
            }

            string savePath = "Assets/Prefabs/Environment/" + prefabName + ".prefab";
            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, savePath);
            UnityEngine.Object.DestroyImmediate(root);
            return saved;
        }

        private static GameObject BuildSimplePrefab(string folder, string prefabName, string objPath, int layer, string tag, bool addMeshCollider, JungleQuestAssets a)
        {
            GameObject root = new GameObject(prefabName);
            root.layer = layer;
            if (!string.IsNullOrEmpty(tag)) root.tag = tag;
            GameObject mesh = InstantiateObjPart(objPath, "Model", root.transform, Vector3.zero, a);
            if (addMeshCollider)
            {
                MeshFilter mf = mesh.GetComponentInChildren<MeshFilter>();
                if (mf != null && mf.sharedMesh != null)
                {
                    MeshCollider mc = mesh.AddComponent<MeshCollider>();
                    mc.sharedMesh = mf.sharedMesh;
                }
            }
            string path = folder + "/" + prefabName + ".prefab";
            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, path);
            UnityEngine.Object.DestroyImmediate(root);
            return saved;
        }

        private static void BuildEnvironmentPrefabs(JungleQuestAssets a)
        {
            // LOD Trees & Rocks
            a.ceibaTreePrefab = BuildLodPrefab("CeibaTree", new string[] {
                "Assets/Environment/Trees/CeibaTree_LOD0.obj",
                "Assets/Environment/Trees/CeibaTree_LOD1.obj",
                "Assets/Environment/Trees/CeibaTree_LOD2.obj"
            }, new float[] { 0.45f, 0.20f, 0.05f }, true, 0.95f, 8.0f, a);

            a.palmTreePrefab = BuildLodPrefab("PalmTree", new string[] {
                "Assets/Environment/Trees/PalmTree_LOD0.obj",
                "Assets/Environment/Trees/PalmTree_LOD1.obj",
                "Assets/Environment/Trees/PalmTree_LOD2.obj"
            }, new float[] { 0.42f, 0.18f, 0.05f }, true, 0.36f, 7.2f, a);

            a.canopyTreePrefab = BuildLodPrefab("CanopyTree", new string[] {
                "Assets/Environment/Trees/CanopyTree_LOD0.obj",
                "Assets/Environment/Trees/CanopyTree_LOD1.obj",
                "Assets/Environment/Trees/CanopyTree_LOD2.obj"
            }, new float[] { 0.42f, 0.18f, 0.05f }, true, 0.50f, 6.0f, a);

            a.boulderAPrefab = BuildLodPrefab("MossyBoulder_A", new string[] {
                "Assets/Environment/Rocks/MossyBoulder_A_LOD0.obj",
                "Assets/Environment/Rocks/MossyBoulder_A_LOD1.obj"
            }, new float[] { 0.38f, 0.05f }, false, 1.0f, 1.0f, a);

            a.boulderBPrefab = BuildLodPrefab("MossyBoulder_B", new string[] {
                "Assets/Environment/Rocks/MossyBoulder_B_LOD0.obj",
                "Assets/Environment/Rocks/MossyBoulder_B_LOD1.obj"
            }, new float[] { 0.38f, 0.05f }, false, 1.0f, 1.0f, a);

            // Foliage (no colliders for smooth movement & mobile perf)
            a.bushPrefab = BuildSimplePrefab("Assets/Prefabs/Environment", "JungleBush", "Assets/Environment/Foliage/JungleBush.obj", GameConstants.LayerEnvironment, null, false, a);
            a.fernPrefab = BuildSimplePrefab("Assets/Prefabs/Environment", "FernCluster", "Assets/Environment/Foliage/FernCluster.obj", GameConstants.LayerEnvironment, null, false, a);
            a.grassPrefab = BuildSimplePrefab("Assets/Prefabs/Environment", "GrassTuft", "Assets/Environment/Foliage/GrassTuft.obj", GameConstants.LayerEnvironment, null, false, a);
            a.vinePrefab = BuildSimplePrefab("Assets/Prefabs/Environment", "HangingVine", "Assets/Environment/Foliage/HangingVine.obj", GameConstants.LayerEnvironment, null, false, a);

            // Rocks, Logs, Bridge, Raft
            a.fallenLogPrefab = BuildSimplePrefab("Assets/Prefabs/Environment", "FallenLog", "Assets/Environment/Rocks/FallenLog.obj", GameConstants.LayerGround, GameConstants.TagGround, true, a);
            a.steppingStonePrefab = BuildSimplePrefab("Assets/Prefabs/Environment", "SteppingStone", "Assets/Environment/Rocks/SteppingStone.obj", GameConstants.LayerGround, GameConstants.TagGround, true, a);
            a.bridgeSectionPrefab = BuildSimplePrefab("Assets/Prefabs/Environment", "BridgePlankSection", "Assets/Environment/Bridge/BridgePlankSection.obj", GameConstants.LayerGround, GameConstants.TagGround, true, a);
            a.bridgePostPrefab = BuildSimplePrefab("Assets/Prefabs/Environment", "BridgePost", "Assets/Environment/Bridge/BridgePost.obj", GameConstants.LayerEnvironment, null, true, a);
            a.raftPrefab = BuildSimplePrefab("Assets/Prefabs/Environment", "DriftwoodRaft", "Assets/Environment/Bridge/DriftwoodRaft.obj", GameConstants.LayerGround, GameConstants.TagMovingPlatform, true, a);

            // Temple kit
            a.templePyramidPrefab = BuildSimplePrefab("Assets/Prefabs/Environment", "TemplePyramid", "Assets/Environment/Temple/TemplePyramid.obj", GameConstants.LayerGround, GameConstants.TagGround, true, a);
            a.templePillarPrefab = BuildSimplePrefab("Assets/Prefabs/Environment", "TemplePillar", "Assets/Environment/Temple/TemplePillar.obj", GameConstants.LayerEnvironment, null, true, a);
            a.templeArchwayPrefab = BuildSimplePrefab("Assets/Prefabs/Environment", "TempleArchway", "Assets/Environment/Temple/TempleArchway.obj", GameConstants.LayerEnvironment, null, true, a);
            a.templeWallPrefab = BuildSimplePrefab("Assets/Prefabs/Environment", "TempleWall", "Assets/Environment/Temple/TempleWall.obj", GameConstants.LayerEnvironment, null, true, a);
            a.templeStairsPrefab = BuildSimplePrefab("Assets/Prefabs/Environment", "TempleStairs", "Assets/Environment/Temple/TempleStairs.obj", GameConstants.LayerGround, GameConstants.TagGround, true, a);
            a.altarPedestalPrefab = BuildSimplePrefab("Assets/Prefabs/Environment", "AltarPedestal", "Assets/Environment/Temple/AltarPedestal.obj", GameConstants.LayerInteractive, null, true, a);
            a.torchBrazierPrefab = BuildSimplePrefab("Assets/Prefabs/Environment", "TorchBrazier", "Assets/Environment/Temple/TorchBrazier.obj", GameConstants.LayerEnvironment, null, false, a);

            // Collectibles
            a.coinPrefab = BuildCollectiblePrefab("GoldCoin", "Assets/Environment/Props/GoldCoin.obj", CollectibleType.Coin, 1, 0f, "Gold Coin", 0.72f, a);
            a.relicPrefab = BuildCollectiblePrefab("AncientRelic", "Assets/Environment/Props/AncientRelic.obj", CollectibleType.Relic, 0, 0f, "Ancient Relic", 0.95f, a);
            a.chestPrefab = BuildCollectiblePrefab("TreasureChest", "Assets/Environment/Props/TreasureChest.obj", CollectibleType.Chest, 5, 25f, "Treasure Chest", 1.1f, a);
            a.herbPrefab = BuildCollectiblePrefab("HealingHerb", "Assets/Environment/Props/HealingHerb.obj", CollectibleType.HealingHerb, 0, 35f, "Healing Herb", 0.85f, a);

            // Checkpoint, Gate, Signpost, SpikeTrap, ClimbVineWall
            a.checkpointPrefab = BuildSimplePrefab("Assets/Prefabs/Environment", "CheckpointTotem", "Assets/Environment/Props/CheckpointTotem.obj", GameConstants.LayerInteractive, GameConstants.TagCheckpoint, false, a);
            a.woodenGatePrefab = BuildSimplePrefab("Assets/Prefabs/Environment", "WoodenGate", "Assets/Environment/Props/WoodenGate.obj", GameConstants.LayerEnvironment, null, true, a);
            a.signpostPrefab = BuildSimplePrefab("Assets/Prefabs/Environment", "Signpost", "Assets/Environment/Props/Signpost.obj", GameConstants.LayerInteractive, GameConstants.TagInteractable, false, a);
            a.spikeTrapPrefab = BuildSimplePrefab("Assets/Prefabs/Hazards", "SpikeTrap", "Assets/Environment/Props/SpikeTrap.obj", GameConstants.LayerHazard, GameConstants.TagHazard, false, a);
            a.climbVineWallPrefab = BuildSimplePrefab("Assets/Prefabs/Environment", "ClimbVineWall", "Assets/Environment/Props/ClimbVineWall.obj", GameConstants.LayerEnvironment, GameConstants.TagClimbable, true, a);
        }

        private static GameObject BuildCollectiblePrefab(string name, string objPath, CollectibleType type, int coinVal, float healVal, string label, float trigRadius, JungleQuestAssets a)
        {
            GameObject root = new GameObject(name);
            root.tag = GameConstants.TagCollectible;
            root.layer = GameConstants.LayerInteractive;
            InstantiateObjPart(objPath, "Model", root.transform, Vector3.zero, a);
            SphereCollider sc = root.AddComponent<SphereCollider>();
            sc.isTrigger = true;
            sc.radius = trigRadius;
            sc.center = new Vector3(0f, type == CollectibleType.Coin ? 0.35f : 0.48f, 0f);
            Collectible c = root.AddComponent<Collectible>();
            c.Configure(type, coinVal, healVal, label, false);
            string path = "Assets/Prefabs/Collectibles/" + name + ".prefab";
            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, path);
            UnityEngine.Object.DestroyImmediate(root);
            return saved;
        }

        private static void BuildVfxPrefabs(JungleQuestAssets a)
        {
            Texture2D soft = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/Environment/SoftParticle.png");
            Shader pShader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (pShader == null) pShader = Shader.Find("Particles/Standard Unlit");
            Material pMat = LoadOrCreateMat("Mat_SoftParticle", pShader);
            if (soft != null)
            {
                if (pMat.HasProperty("_BaseMap")) pMat.SetTexture("_BaseMap", soft);
                if (pMat.HasProperty("_MainTex")) pMat.SetTexture("_MainTex", soft);
            }
            EditorUtility.SetDirty(pMat);

            a.vfxCoinSparkle = CreateBurstVfx("VFX_CoinSparkle", new Color(1f, 0.86f, 0.22f, 1f), 12, 2.8f, 0.45f, pMat);
            a.vfxRelicBurst = CreateBurstVfx("VFX_RelicBurst", new Color(1f, 0.94f, 0.45f, 1f), 26, 4.4f, 0.95f, pMat);
            a.vfxDustPuff = CreateBurstVfx("VFX_DustPuff", new Color(0.76f, 0.68f, 0.54f, 0.65f), 8, 1.5f, 0.50f, pMat);
            a.vfxHitSparks = CreateBurstVfx("VFX_HitSparks", new Color(0.95f, 0.26f, 0.18f, 1f), 12, 3.2f, 0.40f, pMat);
            a.vfxHealGlow = CreateBurstVfx("VFX_HealGlow", new Color(0.32f, 0.96f, 0.48f, 1f), 16, 2.2f, 0.85f, pMat);
            a.vfxWaterSplash = CreateBurstVfx("VFX_WaterSplash", new Color(0.74f, 0.94f, 0.98f, 0.85f), 18, 3.8f, 0.65f, pMat);
        }

        private static GameObject CreateBurstVfx(string name, Color color, int burstCount, float speed, float lifetime, Material mat)
        {
            GameObject go = new GameObject(name);
            ParticleSystem ps = go.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = lifetime;
            main.startLifetime = lifetime;
            main.startSpeed = speed;
            main.startSize = 0.28f;
            main.startColor = color;
            main.gravityModifier = 0.35f;
            main.maxParticles = burstCount + 4;

            ParticleSystem.EmissionModule em = ps.emission;
            em.rateOverTime = 0f;
            em.SetBursts(new ParticleSystem.Burst[] { new ParticleSystem.Burst(0f, (short)burstCount) });

            ParticleSystem.ShapeModule sh = ps.shape;
            sh.shapeType = ParticleSystemShapeType.Sphere;
            sh.radius = 0.25f;

            ParticleSystemRenderer rend = go.GetComponent<ParticleSystemRenderer>();
            rend.sharedMaterial = mat;

            string path = "Assets/Prefabs/VFX/" + name + ".prefab";
            GameObject saved = PrefabUtility.SaveAsPrefabAsset(go, path);
            UnityEngine.Object.DestroyImmediate(go);
            return saved;
        }

        private static void SetLayerRecursive(GameObject obj, int layer)
        {
            obj.layer = layer;
            Transform t = obj.transform;
            for (int i = 0; i < t.childCount; i++)
            {
                SetLayerRecursive(t.GetChild(i).gameObject, layer);
            }
        }
    }
}
#endif
