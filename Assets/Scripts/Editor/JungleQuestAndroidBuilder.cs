#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;

namespace JungleQuest.EditorTools
{
    public static class JungleQuestAndroidBuilder
    {
        private static readonly string[] RequiredScenes = new string[]
        {
            "Assets/Scenes/" + GameConstants.SceneMainMenu + ".unity",
            "Assets/Scenes/" + GameConstants.SceneZone1 + ".unity",
            "Assets/Scenes/" + GameConstants.SceneZone2 + ".unity",
            "Assets/Scenes/" + GameConstants.SceneZone3 + ".unity",
            "Assets/Scenes/" + GameConstants.SceneZone4 + ".unity"
        };

        [MenuItem("Jungle Quest/Configure Android Build Settings", false, 20)]
        public static void ConfigureAndroidSettings()
        {
            PlayerSettings.companyName = "JungleQuestStudios";
            PlayerSettings.productName = "Jungle Quest";
            PlayerSettings.bundleVersion = "1.0.0";
            PlayerSettings.Android.bundleVersionCode = 1;
            PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, "com.junglequest.adventure");

            // Landscape orientation only
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;

            // IL2CPP + ARM64 for Google Play & performance
            PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel24;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevel34;

            // Rendering & performance
            PlayerSettings.MTRendering = true;
            PlayerSettings.stripEngineCode = true;
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new GraphicsDeviceType[]
            {
                GraphicsDeviceType.OpenGLES3,
                GraphicsDeviceType.Vulkan
            });

            EditorUserBuildSettings.androidBuildSubtarget = MobileTextureSubtarget.ASTC;
            EditorUserBuildSettings.buildAppBundle = false;

            EnsureBuildScenesRegistered();
            AssetDatabase.SaveAssets();
            Debug.Log("[JungleQuest] Android build settings configured (Landscape, IL2CPP, ARM64, ASTC, Linear, OpenGLES3/Vulkan).");
        }

        [MenuItem("Jungle Quest/Validate Project Setup", false, 30)]
        public static void ValidateSetup()
        {
            int missing = 0;
            for (int i = 0; i < RequiredScenes.Length; i++)
            {
                if (!File.Exists(RequiredScenes[i]))
                {
                    Debug.LogWarning("[JungleQuest Validate] Missing scene: " + RequiredScenes[i]);
                    missing++;
                }
            }

            string[] requiredPrefabs = new string[]
            {
                "Assets/Prefabs/Player/Aarav.prefab",
                "Assets/Prefabs/Environment/CeibaTree.prefab",
                "Assets/Prefabs/Environment/PalmTree.prefab",
                "Assets/Prefabs/Environment/CanopyTree.prefab",
                "Assets/Prefabs/Collectibles/GoldCoin.prefab",
                "Assets/Prefabs/Collectibles/AncientRelic.prefab"
            };
            for (int i = 0; i < requiredPrefabs.Length; i++)
            {
                if (!File.Exists(requiredPrefabs[i]))
                {
                    Debug.LogWarning("[JungleQuest Validate] Missing prefab: " + requiredPrefabs[i]);
                    missing++;
                }
            }

            if (GraphicsSettings.defaultRenderPipeline == null)
            {
                Debug.LogWarning("[JungleQuest Validate] URP Pipeline Asset is not assigned in Graphics Settings yet.");
                missing++;
            }

            if (missing == 0)
            {
                Debug.Log("[JungleQuest Validate] Project setup PASSED with 0 missing assets/scenes.");
            }
            else
            {
                Debug.LogWarning("[JungleQuest Validate] Found " + missing + " item(s) to generate. Run 'Jungle Quest -> Build Complete Game'.");
            }
        }

        [MenuItem("Jungle Quest/Build Android APK", false, 40)]
        public static void BuildApk()
        {
            ConfigureAndroidSettings();
            EditorUserBuildSettings.buildAppBundle = false;
            BuildPlayer("Builds/JungleQuest.apk");
        }

        [MenuItem("Jungle Quest/Build Android App Bundle (AAB)", false, 41)]
        public static void BuildAab()
        {
            ConfigureAndroidSettings();
            EditorUserBuildSettings.buildAppBundle = true;
            BuildPlayer("Builds/JungleQuest.aab");
        }

        public static void EnsureBuildScenesRegistered()
        {
            EditorBuildSettingsScene[] scenes = new EditorBuildSettingsScene[RequiredScenes.Length];
            for (int i = 0; i < RequiredScenes.Length; i++)
            {
                scenes[i] = new EditorBuildSettingsScene(RequiredScenes[i], File.Exists(RequiredScenes[i]));
            }
            EditorBuildSettings.scenes = scenes;
        }

        private static void BuildPlayer(string outputPath)
        {
            string dir = Path.GetDirectoryName(outputPath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
            {
                Directory.CreateDirectory(dir);
            }

            BuildPlayerOptions opts = new BuildPlayerOptions();
            opts.scenes = RequiredScenes;
            opts.locationPathName = outputPath;
            opts.target = BuildTarget.Android;
            opts.options = BuildOptions.None;

            BuildReport report = BuildPipeline.BuildPlayer(opts);
            if (report.summary.result == BuildResult.Succeeded)
            {
                Debug.Log("[JungleQuest] Android build succeeded: " + outputPath + " (" + report.summary.totalSize + " bytes)");
            }
            else
            {
                Debug.LogError("[JungleQuest] Android build failed: " + report.summary.result);
            }
        }
    }
}
#endif
