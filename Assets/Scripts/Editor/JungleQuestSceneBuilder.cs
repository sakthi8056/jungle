#if UNITY_EDITOR
using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace JungleQuest.EditorTools
{
    public static class JungleQuestSceneBuilder
    {
        private const string ScenesDir = "Assets/Scenes";

        [MenuItem("Jungle Quest/Build Complete Game (All Assets & 5 Scenes)", false, 0)]
        public static void BuildCompleteGame()
        {
            if (!AssetDatabase.IsValidFolder(ScenesDir))
            {
                AssetDatabase.CreateFolder("Assets", "Scenes");
            }

            JungleQuestAssets assets = JungleQuestAssetGenerator.GenerateAll();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            BuildMainMenuScene(assets);
            BuildZoneScene(0, assets);
            BuildZoneScene(1, assets);
            BuildZoneScene(2, assets);
            BuildZoneScene(3, assets);

            JungleQuestAndroidBuilder.ConfigureAndroidSettings();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            EditorSceneManager.OpenScene(ScenesDir + "/" + GameConstants.SceneMainMenu + ".unity");
            Debug.Log("[JungleQuest] COMPLETE GAME BUILT! Open MainMenu.unity and press Play (or run File -> Build Settings for Android APK).");
        }

        private static Font GetUiFont()
        {
            Font f = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (f == null) f = Resources.GetBuiltinResource<Font>("Arial.ttf");
            return f;
        }

        private static Sprite LoadIcon(string name)
        {
            return AssetDatabase.LoadAssetAtPath<Sprite>("Assets/UI/Icons/Icon_" + name + ".png");
        }

        private static void MarkStatic(GameObject go)
        {
            if (go == null) return;
            StaticEditorFlags flags = StaticEditorFlags.OccluderStatic
                                      | StaticEditorFlags.OccludeeStatic
                                      | StaticEditorFlags.BatchingStatic
                                      | StaticEditorFlags.ContributeGI;
            GameObjectUtility.SetStaticEditorFlags(go, flags);
            Transform t = go.transform;
            for (int i = 0; i < t.childCount; i++)
            {
                GameObjectUtility.SetStaticEditorFlags(t.GetChild(i).gameObject, flags);
            }
        }

        private static Terrain CreateZoneTerrain(int zoneIndex, out Func<float, float, float> sampleHeight)
        {
            TerrainData td = new TerrainData();
            int res = 129;
            td.heightmapResolution = res;
            float sizeX = 120f;
            float sizeY = 18f;
            float sizeZ = 120f;
            td.size = new Vector3(sizeX, sizeY, sizeZ);

            float[,] heights = new float[res, res];
            float[,,] alpha = new float[res - 1, res - 1, 4]; // 0=Grass, 1=Floor, 2=Dirt, 3=RiverBed

            for (int iz = 0; iz < res; iz++)
            {
                float tz = iz / (float)(res - 1);
                float wz = tz * sizeZ - 16f;
                for (int ix = 0; ix < res; ix++)
                {
                    float tx = ix / (float)(res - 1);
                    float wx = tx * sizeX - 60f;

                    float h = 0.14f;
                    // Gentle rolling hills
                    h += (Mathf.PerlinNoise((wx + 50f) * 0.045f + zoneIndex * 7.1f, (wz + 50f) * 0.045f) - 0.5f) * 0.08f;

                    // Natural canyon bowl walls keeping player inside [-38,38] x [0,96]
                    float edgeX = Mathf.Clamp01((Mathf.Abs(wx) - 28f) / 26f);
                    float edgeZ = Mathf.Clamp01((wz < 0f ? -wz : Mathf.Max(0f, wz - 88f)) / 20f);
                    h += (edgeX * edgeX + edgeZ * edgeZ) * 0.65f;

                    // Flatten playable central dirt path slightly
                    float pathX = GetPathCenterX(zoneIndex, wz);
                    float distPath = Mathf.Abs(wx - pathX);
                    float pathMask = 1f - Mathf.Clamp01((distPath - 3.0f) / 5.0f);
                    float basePathH = 0.12f;

                    if (zoneIndex == 2)
                    {
                        // Carve wide river gorge at z in [30..56]
                        float riverDist = Mathf.Abs(wz - 43f);
                        if (riverDist < 14f)
                        {
                            float rv = 1f - Mathf.Clamp01((riverDist - 8.5f) / 5.5f);
                            basePathH = Mathf.Lerp(0.14f, 0.03f, rv);
                            h = Mathf.Lerp(h, 0.03f, rv);
                        }
                    }
                    else if (zoneIndex == 3)
                    {
                        // Flat grand temple courtyard
                        if (Mathf.Abs(wx) < 26f && wz > 6f && wz < 84f)
                        {
                            h = Mathf.Lerp(h, 0.12f, 0.85f);
                        }
                    }

                    h = Mathf.Lerp(h, basePathH, pathMask * 0.72f);
                    heights[iz, ix] = Mathf.Clamp01(h);
                }
            }
            td.SetHeights(0, 0, heights);

            // Terrain Layers
            td.terrainLayers = new TerrainLayer[]
            {
                CreateTerrainLayer("TL_Grass_" + zoneIndex, "Assets/Textures/Environment/JungleGrass_Albedo.png", "Assets/Textures/Environment/JungleGrass_Normal.png", 10f),
                CreateTerrainLayer("TL_Floor_" + zoneIndex, "Assets/Textures/Environment/ForestFloor_Albedo.png", "Assets/Textures/Environment/ForestFloor_Normal.png", 10f),
                CreateTerrainLayer("TL_Dirt_" + zoneIndex, "Assets/Textures/Environment/JungleDirt_Albedo.png", "Assets/Textures/Environment/JungleDirt_Normal.png", 8f),
                CreateTerrainLayer("TL_River_" + zoneIndex, "Assets/Textures/Environment/RiverBed_Albedo.png", "Assets/Textures/Environment/RiverBed_Normal.png", 8f)
            };

            for (int iz = 0; iz < res - 1; iz++)
            {
                float wz = (iz / (float)(res - 2)) * sizeZ - 16f;
                for (int ix = 0; ix < res - 1; ix++)
                {
                    float wx = (ix / (float)(res - 2)) * sizeX - 60f;
                    float pathX = GetPathCenterX(zoneIndex, wz);
                    float dp = Mathf.Abs(wx - pathX);
                    float dirt = 1f - Mathf.Clamp01((dp - 2.4f) / 3.2f);
                    float floorW = zoneIndex == 1 ? 0.65f : 0.30f;
                    float riverW = (zoneIndex == 2) ? (1f - Mathf.Clamp01((Mathf.Abs(wz - 43f) - 9.5f) / 4.5f)) : 0f;
                    if (zoneIndex == 3 && Mathf.Abs(wx) < 18f && wz > 10f && wz < 76f)
                    {
                        dirt = Mathf.Max(dirt, 0.72f);
                    }

                    float grassW = Mathf.Max(0f, 1f - dirt - floorW - riverW);
                    float sum = grassW + floorW + dirt + riverW;
                    if (sum < 0.001f) sum = 1f;
                    alpha[iz, ix, 0] = grassW / sum;
                    alpha[iz, ix, 1] = floorW / sum;
                    alpha[iz, ix, 2] = dirt / sum;
                    alpha[iz, ix, 3] = riverW / sum;
                }
            }
            td.SetAlphamaps(0, 0, alpha);

            AssetDatabase.CreateAsset(td, "Assets/Environment/Terrain_Zone" + zoneIndex + ".asset");
            GameObject tObj = Terrain.CreateTerrainGameObject(td);
            tObj.name = "JungleTerrain";
            tObj.transform.position = new Vector3(-60f, 0f, -16f);
            tObj.layer = GameConstants.LayerGround;
            tObj.tag = GameConstants.TagGround;
            MarkStatic(tObj);

            Terrain terrain = tObj.GetComponent<Terrain>();
            terrain.detailObjectDistance = 50f;
            terrain.treeDistance = 90f;
            terrain.heightmapPixelError = 8f;

            sampleHeight = delegate(float wx, float wz)
            {
                return terrain.SampleHeight(new Vector3(wx, 0f, wz)) + terrain.transform.position.y;
            };
            return terrain;
        }

        private static TerrainLayer CreateTerrainLayer(string name, string albPath, string nrmPath, float tile)
        {
            string path = "Assets/Materials/" + name + ".terrainlayer";
            TerrainLayer layer = AssetDatabase.LoadAssetAtPath<TerrainLayer>(path);
            if (layer == null)
            {
                layer = new TerrainLayer();
                AssetDatabase.CreateAsset(layer, path);
            }
            layer.diffuseTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(albPath);
            layer.normalMapTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(nrmPath);
            layer.tileSize = new Vector2(tile, tile);
            EditorUtility.SetDirty(layer);
            return layer;
        }

        private static float GetPathCenterX(int zoneIndex, float wz)
        {
            float env = Mathf.Clamp01((wz - 3f) / 10f) * Mathf.Clamp01((82f - wz) / 12f);
            switch (zoneIndex)
            {
                case 0: return Mathf.Sin(wz * 0.08f) * 5.5f * env;
                case 1: return Mathf.Sin(wz * 0.11f + 0.8f) * 9.5f * env;
                case 2: return Mathf.Cos(wz * 0.07f) * 4.5f * env;
                default: return 0f;
            }
        }

        private static void SetupLightingAndFog(ZoneDefinition def, JungleQuestAssets a)
        {
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = def.fogColor;
            RenderSettings.fogDensity = def.fogDensity;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = def.sunColor * 0.55f;
            RenderSettings.ambientEquatorColor = def.fogColor * 0.72f;
            RenderSettings.ambientGroundColor = new Color(0.18f, 0.22f, 0.14f);

            Material sky;
            if (a.materials.TryGetValue(def.skyTextureName, out sky) && sky != null)
            {
                RenderSettings.skybox = sky;
            }

            GameObject sunGo = new GameObject("SunDirectionalLight");
            Light sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = def.sunColor;
            sun.intensity = def.sunIntensity;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.78f;
            sunGo.transform.rotation = Quaternion.Euler(def.sunEuler);
            RenderSettings.sun = sun;

            // Mobile-friendly baked GI configuration
            Lightmapping.realtimeGI = false;
            Lightmapping.bakedGI = true;
        }

        private static GameObject Spawn(GameObject prefab, Transform parent, Vector3 pos, float rotY, float scale, bool markStatic)
        {
            if (prefab == null) return null;
            GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0f, rotY, 0f);
            go.transform.localScale = Vector3.one * scale;
            if (markStatic) MarkStatic(go);
            return go;
        }

        private static void PopulateForestBorder(int zoneIndex, Transform envRoot, JungleQuestAssets a, Func<float, float, float> getH)
        {
            System.Random rng = new System.Random(1000 + zoneIndex * 97);
            int treeCount = zoneIndex == 1 ? 82 : (zoneIndex == 3 ? 46 : 64);
            GameObject[] treePool = new GameObject[] { a.ceibaTreePrefab, a.canopyTreePrefab, a.palmTreePrefab };

            for (int i = 0; i < treeCount; i++)
            {
                float wx = (float)(rng.NextDouble() * 82.0 - 41.0);
                float wz = (float)(rng.NextDouble() * 88.0 - 4.0);
                float pathX = GetPathCenterX(zoneIndex, wz);

                // Keep central path, river center, and temple courtyard clear
                if (Mathf.Abs(wx - pathX) < (zoneIndex == 1 ? 5.8f : 7.2f)) continue;
                if (zoneIndex == 2 && wz > 31f && wz < 55f) continue;
                if (zoneIndex == 3 && Mathf.Abs(wx) < 22f && wz > 10f && wz < 82f) continue;

                GameObject prefab = treePool[rng.Next(treePool.Length)];
                float y = getH(wx, wz) - 0.15f;
                float s = 0.85f + (float)rng.NextDouble() * 0.45f;
                Spawn(prefab, envRoot, new Vector3(wx, y, wz), (float)rng.NextDouble() * 360f, s, true);
            }

            // Dense ferns, bushes, grass clumps along path edges
            GameObject[] folPool = new GameObject[] { a.bushPrefab, a.fernPrefab, a.grassPrefab };
            int folCount = zoneIndex == 1 ? 110 : 80;
            for (int i = 0; i < folCount; i++)
            {
                float wz = (float)(rng.NextDouble() * 82.0 + 1.0);
                float pathX = GetPathCenterX(zoneIndex, wz);
                float side = rng.Next(2) == 0 ? -1f : 1f;
                float wx = pathX + side * (3.6f + (float)rng.NextDouble() * 14.0f);
                if (zoneIndex == 2 && wz > 32f && wz < 54f) continue;
                if (zoneIndex == 3 && Mathf.Abs(wx) < 16f && wz > 20f && wz < 76f) continue;

                GameObject prefab = folPool[rng.Next(folPool.Length)];
                float y = getH(wx, wz) - 0.04f;
                float s = 0.8f + (float)rng.NextDouble() * 0.65f;
                Spawn(prefab, envRoot, new Vector3(wx, y, wz), (float)rng.NextDouble() * 360f, s, false);
            }
        }

        private static GameObject CreateManagersObject(int zoneIndex, bool isMainMenu, JungleQuestAssets a)
        {
            // Persistent singletons live on their own dedicated root GameObjects so scene transitions
            // never destroy scene-local managers (LevelManager, PoolManager, MissionManager, Input).
            GameObject perfGo = new GameObject("_PerformanceManager");
            perfGo.AddComponent<PerformanceManager>();

            GameObject audioGo = new GameObject("_AudioManager");
            AudioManager am = audioGo.AddComponent<AudioManager>();
            am.RegisterClips(
                new AudioManager.NamedAudioClip[]
                {
                    MakeAudioEntry("JungleAmbience", "Assets/Audio/Ambience/JungleAmbience.wav"),
                    MakeAudioEntry("RiverAmbience", "Assets/Audio/Ambience/RiverAmbience.wav"),
                    MakeAudioEntry("TempleAmbience", "Assets/Audio/Ambience/TempleAmbience.wav")
                },
                new AudioManager.NamedAudioClip[]
                {
                    MakeAudioEntry("Footstep_Dirt_1", "Assets/Audio/SFX/Footstep_Dirt_1.wav"),
                    MakeAudioEntry("Footstep_Dirt_2", "Assets/Audio/SFX/Footstep_Dirt_2.wav"),
                    MakeAudioEntry("Footstep_Wood_1", "Assets/Audio/SFX/Footstep_Wood_1.wav"),
                    MakeAudioEntry("Jump", "Assets/Audio/SFX/Jump.wav"),
                    MakeAudioEntry("Land", "Assets/Audio/SFX/Land.wav"),
                    MakeAudioEntry("CoinPickup", "Assets/Audio/SFX/CoinPickup.wav"),
                    MakeAudioEntry("RelicPickup", "Assets/Audio/SFX/RelicPickup.wav"),
                    MakeAudioEntry("ChestOpen", "Assets/Audio/SFX/ChestOpen.wav"),
                    MakeAudioEntry("HerbHeal", "Assets/Audio/SFX/HerbHeal.wav"),
                    MakeAudioEntry("Checkpoint", "Assets/Audio/SFX/Checkpoint.wav"),
                    MakeAudioEntry("ClimbGrab", "Assets/Audio/SFX/ClimbGrab.wav"),
                    MakeAudioEntry("PlayerHit", "Assets/Audio/SFX/PlayerHit.wav"),
                    MakeAudioEntry("Splash", "Assets/Audio/SFX/Splash.wav"),
                    MakeAudioEntry("SwitchActivate", "Assets/Audio/SFX/SwitchActivate.wav"),
                    MakeAudioEntry("GateOpen", "Assets/Audio/SFX/GateOpen.wav"),
                    MakeAudioEntry("UIClick", "Assets/Audio/SFX/UIClick.wav"),
                    MakeAudioEntry("GameOver", "Assets/Audio/SFX/GameOver.wav"),
                    MakeAudioEntry("Victory", "Assets/Audio/SFX/Victory.wav")
                }
            );

            GameObject mgr = new GameObject("_GameManagers");
            LevelManager lm = mgr.AddComponent<LevelManager>();
            lm.Configure(zoneIndex, isMainMenu);

            if (!isMainMenu)
            {
                PoolManager pm = mgr.AddComponent<PoolManager>();
                pm.SetEntries(new PoolManager.PoolEntry[]
                {
                    new PoolManager.PoolEntry { key = GameConstants.PoolCoinSparkle, prefab = a.vfxCoinSparkle, prewarmCount = 10, maxCapacity = 24 },
                    new PoolManager.PoolEntry { key = GameConstants.PoolRelicBurst, prefab = a.vfxRelicBurst, prewarmCount = 3, maxCapacity = 8 },
                    new PoolManager.PoolEntry { key = GameConstants.PoolDustPuff, prefab = a.vfxDustPuff, prewarmCount = 8, maxCapacity = 20 },
                    new PoolManager.PoolEntry { key = GameConstants.PoolHitSparks, prefab = a.vfxHitSparks, prewarmCount = 6, maxCapacity = 16 },
                    new PoolManager.PoolEntry { key = GameConstants.PoolHealGlow, prefab = a.vfxHealGlow, prewarmCount = 4, maxCapacity = 10 },
                    new PoolManager.PoolEntry { key = GameConstants.PoolWaterSplash, prefab = a.vfxWaterSplash, prewarmCount = 4, maxCapacity = 12 }
                });
                mgr.AddComponent<DistanceCuller>();
                mgr.AddComponent<TreasureManager>();
                mgr.AddComponent<MissionManager>();
                mgr.AddComponent<MobileInputController>();
            }

            return mgr;
        }

        private static AudioManager.NamedAudioClip MakeAudioEntry(string key, string path)
        {
            AudioManager.NamedAudioClip e = new AudioManager.NamedAudioClip();
            e.key = key;
            e.clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
            return e;
        }

        private static void AddEventSystem()
        {
            if (UnityEngine.Object.FindObjectOfType<EventSystem>() != null) return;
            GameObject es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<StandaloneInputModule>();
        }

        // ---- MAIN MENU SCENE ----
        private static void BuildMainMenuScene(JungleQuestAssets a)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            ZoneDefinition def = ZoneCatalog.GetByIndex(0);
            SetupLightingAndFog(def, a);

            Func<float, float, float> getH;
            CreateZoneTerrain(0, out getH);
            Transform env = new GameObject("Environment").transform;
            PopulateForestBorder(0, env, a, getH);

            // Heroic diorama archway + Aarav standing on sunlit trail
            Spawn(a.templeArchwayPrefab, env, new Vector3(0f, getH(0f, 18f) - 0.1f, 18f), 0f, 1.0f, true);
            GameObject aarav = Spawn(a.aaravPrefab, null, new Vector3(0f, getH(0f, 8f), 8f), 160f, 1.0f, false);
            if (aarav != null)
            {
                // Disable gameplay controller scripts in Main Menu diorama pose
                PlayerController pc = aarav.GetComponent<PlayerController>();
                if (pc != null) pc.enabled = false;
                CharacterController cc = aarav.GetComponent<CharacterController>();
                if (cc != null) cc.enabled = false;
            }
            Spawn(a.torchBrazierPrefab, env, new Vector3(-3.4f, getH(-3.4f, 16f), 16f), 0f, 1f, true);
            Spawn(a.torchBrazierPrefab, env, new Vector3(3.4f, getH(3.4f, 16f), 16f), 0f, 1f, true);

            GameObject camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            UnityEngine.Camera cam = camGo.AddComponent<UnityEngine.Camera>();
            cam.fieldOfView = 55f;
            cam.nearClipPlane = 0.3f;
            cam.farClipPlane = 180f;
            camGo.AddComponent<AudioListener>();
            MainMenuCameraOrbit orbit = camGo.AddComponent<MainMenuCameraOrbit>();
            orbit.Configure(new Vector3(0f, getH(0f, 10f) + 1.5f, 10f), 11f, 3.6f);

            CreateManagersObject(0, true, a);
            AddEventSystem();
            BuildCanvasUI(true, null);

            EditorSceneManager.SaveScene(scene, ScenesDir + "/" + GameConstants.SceneMainMenu + ".unity");
        }

        // ---- PLAYABLE ZONE SCENES (1..4) ----
        private static void BuildZoneScene(int zoneIndex, JungleQuestAssets a)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            ZoneDefinition def = ZoneCatalog.GetByIndex(zoneIndex);
            SetupLightingAndFog(def, a);

            Func<float, float, float> getH;
            CreateZoneTerrain(zoneIndex, out getH);
            Transform env = new GameObject("Environment").transform;
            Transform gameplay = new GameObject("Gameplay").transform;
            PopulateForestBorder(zoneIndex, env, a, getH);

            GameObject mgrs = CreateManagersObject(zoneIndex, false, a);
            TreasureManager tm = mgrs.GetComponent<TreasureManager>();
            MissionManager mm = mgrs.GetComponent<MissionManager>();
            MobileInputController inputCtrl = mgrs.GetComponent<MobileInputController>();

            // Spawn Aarav at start of trail
            float startY = getH(0f, 4f);
            GameObject aarav = Spawn(a.aaravPrefab, null, new Vector3(0f, startY + 0.1f, 4f), 0f, 1f, false);

            // Third-person camera
            GameObject camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            UnityEngine.Camera cam = camGo.AddComponent<UnityEngine.Camera>();
            cam.fieldOfView = 60f;
            cam.nearClipPlane = 0.25f;
            cam.farClipPlane = 170f;
            camGo.AddComponent<AudioListener>();
            CameraController camCtrl = camGo.AddComponent<CameraController>();
            int camMask = (1 << GameConstants.LayerGround) | (1 << GameConstants.LayerEnvironment);
            camCtrl.SetTarget(aarav.transform, camMask);

            aarav.GetComponent<PlayerController>().BindReferences(aarav.GetComponent<AnimationController>(), camGo.transform);

            // Ambient drifting fireflies/leaves particle rig following Aarav
            CreateAmbientMotes(aarav.transform);

            // Build bespoke zone layout
            int placedCoins = 0;
            int placedRelics = 0;
            int requiredSwitches = 0;

            if (zoneIndex == 0) BuildZone1Entrance(env, gameplay, a, getH, out placedCoins, out placedRelics);
            else if (zoneIndex == 1) BuildZone2DeepForest(env, gameplay, a, getH, out placedCoins, out placedRelics);
            else if (zoneIndex == 2) BuildZone3RiverCrossing(env, gameplay, a, getH, out placedCoins, out placedRelics);
            else BuildZone4AncientTemple(env, gameplay, a, getH, out placedCoins, out placedRelics, out requiredSwitches);

            tm.ConfigureTotals(placedCoins, placedRelics);
            mm.Configure(def.requiredRelicsToExit, requiredSwitches, def.isFinalZone);

            AddEventSystem();
            BuildCanvasUI(false, inputCtrl);

            EditorSceneManager.SaveScene(scene, ScenesDir + "/" + def.sceneName + ".unity");
        }

        private static void PlaceCoinLine(Transform parent, JungleQuestAssets a, Func<float, float, float> getH, Vector3 start, Vector3 end, int count, float yLift)
        {
            for (int i = 0; i < count; i++)
            {
                float t = count == 1 ? 0.5f : i / (float)(count - 1);
                Vector3 p = Vector3.Lerp(start, end, t);
                p.y = getH(p.x, p.z) + yLift;
                Spawn(a.coinPrefab, parent, p, i * 24f, 1f, false);
            }
        }

        private static void PlaceCheckpoint(Transform parent, JungleQuestAssets a, Vector3 pos, string id, string label)
        {
            GameObject cp = Spawn(a.checkpointPrefab, parent, pos, 0f, 1f, false);
            GameObject lObj = new GameObject("BeaconLight");
            lObj.transform.SetParent(cp.transform, false);
            lObj.transform.localPosition = new Vector3(0f, 2.3f, 0f);
            Light l = lObj.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = new Color(1f, 0.78f, 0.25f);
            l.range = 9f;
            l.intensity = 2.8f;
            lObj.AddComponent<TorchFlicker>();

            SphereCollider trig = cp.AddComponent<SphereCollider>();
            trig.isTrigger = true;
            trig.radius = 2.4f;
            trig.center = new Vector3(0f, 1.0f, 0f);

            GameObject anchor = new GameObject("SpawnAnchor");
            anchor.transform.SetParent(cp.transform, false);
            anchor.transform.localPosition = new Vector3(0f, 0.2f, -1.5f);

            Checkpoint comp = cp.AddComponent<Checkpoint>();
            comp.Configure(id, label, l, null, anchor.transform);
        }

        private static void PlaceSignpost(Transform parent, JungleQuestAssets a, Vector3 pos, float rotY, string hint)
        {
            GameObject sp = Spawn(a.signpostPrefab, parent, pos, rotY, 1f, false);
            SphereCollider sc = sp.AddComponent<SphereCollider>();
            sc.isTrigger = true;
            sc.radius = 2.4f;
            sc.center = new Vector3(0f, 1f, 0f);
            Interactable inter = sp.AddComponent<Interactable>();
            inter.Configure(InteractableKind.SignpostClue, "READ", hint, false, null, null);
        }

        private static void PlaceExitGate(Transform parent, JungleQuestAssets a, Vector3 pos, bool triggersFinish)
        {
            GameObject arch = Spawn(a.templeArchwayPrefab, parent, pos, 0f, 1f, true);
            GameObject gateDoor = Spawn(a.woodenGatePrefab, parent, pos, 0f, 1f, false);
            BoxCollider trig = arch.AddComponent<BoxCollider>();
            trig.isTrigger = true;
            trig.size = new Vector3(4.2f, 4.0f, 3.0f);
            trig.center = new Vector3(0f, 2.0f, 0.6f);
            ZoneExitGate exit = arch.AddComponent<ZoneExitGate>();
            exit.Configure(gateDoor.transform, triggersFinish);
        }

        private static void PlaceClimbWall(Transform parent, JungleQuestAssets a, Vector3 pos, float rotY, float climbHeight)
        {
            GameObject wall = Spawn(a.climbVineWallPrefab, parent, pos, rotY, 1f, false);
            BoxCollider trigger = wall.AddComponent<BoxCollider>();
            trigger.isTrigger = true;
            trigger.size = new Vector3(2.8f, climbHeight + 0.5f, 1.9f);
            trigger.center = new Vector3(0f, climbHeight * 0.5f, 0.7f);
            ClimbableSurface cs = wall.AddComponent<ClimbableSurface>();
            cs.Configure(climbHeight, 0.45f, 1.1f);
        }

        private static void PlaceTorch(Transform parent, JungleQuestAssets a, Vector3 pos)
        {
            GameObject b = Spawn(a.torchBrazierPrefab, parent, pos, 0f, 1f, true);
            GameObject lObj = new GameObject("TorchLight");
            lObj.transform.SetParent(b.transform, false);
            lObj.transform.localPosition = new Vector3(0f, 1.8f, 0f);
            Light l = lObj.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = new Color(1f, 0.62f, 0.22f);
            l.range = 10f;
            l.intensity = 2.8f;
            lObj.AddComponent<TorchFlicker>();
        }

        private static void PlaceSwitchAltar(Transform parent, JungleQuestAssets a, Vector3 pos, string message)
        {
            GameObject altar = Spawn(a.altarPedestalPrefab, parent, pos, 0f, 1f, false);
            GameObject gem = GameObject.CreatePrimitive(PrimitiveType.Cube);
            gem.transform.SetParent(altar.transform, false);
            gem.transform.localPosition = new Vector3(0f, 1.72f, 0f);
            gem.transform.localRotation = Quaternion.Euler(45f, 45f, 0f);
            gem.transform.localScale = Vector3.one * 0.42f;
            Renderer gemRend = gem.GetComponent<Renderer>();
            gemRend.sharedMaterial = a.materials["TempleStone"];

            GameObject lObj = new GameObject("AltarLight");
            lObj.transform.SetParent(altar.transform, false);
            lObj.transform.localPosition = new Vector3(0f, 2.1f, 0f);
            Light l = lObj.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = new Color(1f, 0.78f, 0.25f);
            l.range = 8f;
            l.intensity = 2.6f;
            l.enabled = false;

            SphereCollider sc = altar.AddComponent<SphereCollider>();
            sc.isTrigger = true;
            sc.radius = 2.4f;
            sc.center = new Vector3(0f, 1.2f, 0f);
            Interactable inter = altar.AddComponent<Interactable>();
            inter.Configure(InteractableKind.TempleSwitch, "ACTIVATE", message, true, gemRend, l);
        }

        // ---- ZONE 1: JUNGLE ENTRANCE (25 coins, 2 relics) ----
        private static void BuildZone1Entrance(Transform env, Transform gp, JungleQuestAssets a, Func<float, float, float> getH, out int coins, out int relics)
        {
            PlaceSignpost(gp, a, new Vector3(2.8f, getH(2.8f, 8f), 8f), -25f, "Use Joystick to move, drag right side to look around.");
            PlaceCoinLine(gp, a, getH, new Vector3(0, 0, 10), new Vector3(2.5f, 0, 22), 7, 1.0f);

            // Crouch obstacle (raised fallen log)
            float logY = getH(3.2f, 28f) + 1.05f;
            Spawn(a.fallenLogPrefab, env, new Vector3(3.2f, logY, 28f), 8f, 1.15f, true);
            PlaceSignpost(gp, a, new Vector3(-0.8f, getH(-0.8f, 25f), 25f), 20f, "Tap CROUCH (C) to slip under fallen logs!");

            PlaceCheckpoint(gp, a, new Vector3(3.5f, getH(3.5f, 34f), 34f), "Z1_CP1", "Mossy Camp");

            // Jump stepping boulders + Relic 1
            PlaceCoinLine(gp, a, getH, new Vector3(2f, 0, 38), new Vector3(-2f, 0, 50), 6, 1.0f);
            Spawn(a.boulderAPrefab, env, new Vector3(-6f, getH(-6f, 44f) - 0.1f, 44f), 40f, 1.1f, true);
            Spawn(a.relicPrefab, gp, new Vector3(-8.5f, getH(-8.5f, 47f) + 0.65f, 47f), 0f, 1.0f, false).GetComponent<Collectible>().Configure(CollectibleType.Relic, 0, 0f, "Jade Compass", false);
            PlaceCoinLine(gp, a, getH, new Vector3(-5f, 0, 46), new Vector3(-8f, 0, 49), 4, 1.0f);

            // Side chest & herb
            Spawn(a.chestPrefab, gp, new Vector3(9.5f, getH(9.5f, 52f), 52f), -45f, 1.0f, false);
            Spawn(a.herbPrefab, gp, new Vector3(-6f, getH(-6f, 56f), 56f), 0f, 1.0f, false);

            // Climbable vine ledge + Relic 2
            PlaceSignpost(gp, a, new Vector3(2.8f, getH(2.8f, 59f), 59f), -15f, "Approach vines and tap CLIMB (E)!");
            PlaceClimbWall(gp, a, new Vector3(-1f, getH(-1f, 64f), 64f), 180f, 4.0f);
            GameObject topPlatform = GameObject.CreatePrimitive(PrimitiveType.Cube);
            topPlatform.name = "OverlookLedge";
            topPlatform.transform.SetParent(env, false);
            topPlatform.transform.position = new Vector3(-1f, getH(-1f, 64f) + 3.8f, 66.8f);
            topPlatform.transform.localScale = new Vector3(5.6f, 0.6f, 5.2f);
            topPlatform.GetComponent<Renderer>().sharedMaterial = a.materials["MossyRock"];
            topPlatform.layer = GameConstants.LayerGround;
            MarkStatic(topPlatform);

            Spawn(a.relicPrefab, gp, new Vector3(-1f, getH(-1f, 64f) + 4.8f, 67.2f), 0f, 1.0f, false).GetComponent<Collectible>().Configure(CollectibleType.Relic, 0, 0f, "Explorer Tablet", false);
            PlaceCoinLine(gp, a, getH, new Vector3(-1.5f, 0, 69), new Vector3(0.5f, 0, 77), 8, 1.0f);

            PlaceCheckpoint(gp, a, new Vector3(3.2f, getH(3.2f, 72f), 72f), "Z1_CP2", "Entrance Gate");
            PlaceExitGate(gp, a, new Vector3(0f, getH(0f, 82f) - 0.1f, 82f), true);

            coins = 25;
            relics = 2;
        }

        // ---- ZONE 2: DEEP FOREST (35 coins, 3 relics) ----
        private static void BuildZone2DeepForest(Transform env, Transform gp, JungleQuestAssets a, Func<float, float, float> getH, out int coins, out int relics)
        {
            PlaceSignpost(gp, a, new Vector3(2.8f, getH(2.8f, 8f), 8f), -20f, "Explore side alcoves to recover all 3 Forest Relics.");
            PlaceCoinLine(gp, a, getH, new Vector3(0, 0, 9), new Vector3(6.5f, 0, 22), 8, 1.0f);

            // Thorn trap + fallen log hurdle
            GameObject thorns = Spawn(a.spikeTrapPrefab, gp, new Vector3(6.5f, getH(6.5f, 24f), 24f), 0f, 1.1f, false);
            BoxCollider tcol = thorns.AddComponent<BoxCollider>();
            tcol.isTrigger = true;
            tcol.size = new Vector3(2.2f, 1.0f, 2.2f);
            tcol.center = new Vector3(0f, 0.5f, 0f);
            thorns.AddComponent<Hazard>().Configure(HazardType.Thorns, 18f, null, 1f, 0f);

            Spawn(a.relicPrefab, gp, new Vector3(-11f, getH(-11f, 28f) + 0.65f, 28f), 0f, 1.0f, false).GetComponent<Collectible>().Configure(CollectibleType.Relic, 0, 0f, "Emerald Totem", false);
            PlaceCoinLine(gp, a, getH, new Vector3(-4f, 0, 26), new Vector3(-10f, 0, 28), 6, 1.0f);

            PlaceCheckpoint(gp, a, new Vector3(2f, getH(2f, 36f), 36f), "Z2_CP1", "Hollow Log");
            Spawn(a.herbPrefab, gp, new Vector3(-3f, getH(-3f, 38f), 38f), 0f, 1.0f, false);

            // Swinging log hazard across main trail
            GameObject logPivot = new GameObject("SwingingLogHazard");
            logPivot.transform.SetParent(gp, false);
            logPivot.transform.position = new Vector3(-3f, getH(-3f, 46f) + 4.4f, 46f);
            GameObject logMesh = Spawn(a.fallenLogPrefab, logPivot.transform, new Vector3(0f, -3.2f, 0f), 0f, 0.68f, false);
            BoxCollider ltrig = logMesh.AddComponent<BoxCollider>();
            ltrig.isTrigger = true;
            ltrig.size = new Vector3(3.4f, 1.0f, 1.0f);
            logMesh.AddComponent<Hazard>().Configure(HazardType.SwingingLog, 20f, logPivot.transform, 1.6f, 0f);

            PlaceCoinLine(gp, a, getH, new Vector3(-4f, 0, 42), new Vector3(-8f, 0, 56), 9, 1.0f);
            Spawn(a.relicPrefab, gp, new Vector3(11.5f, getH(11.5f, 54f) + 0.65f, 54f), 0f, 1.0f, false).GetComponent<Collectible>().Configure(CollectibleType.Relic, 0, 0f, "Ancient Bark Mask", false);
            Spawn(a.chestPrefab, gp, new Vector3(13f, getH(13f, 58f), 58f), -90f, 1.0f, false);

            PlaceCheckpoint(gp, a, new Vector3(-2f, getH(-2f, 64f), 64f), "Z2_CP2", "Canopy Clearing");
            Spawn(a.herbPrefab, gp, new Vector3(3f, getH(3f, 66f), 66f), 0f, 1.0f, false);
            PlaceCoinLine(gp, a, getH, new Vector3(-2f, 0, 66), new Vector3(1f, 0, 78), 12, 1.0f);

            PlaceClimbWall(gp, a, new Vector3(-9.5f, getH(-9.5f, 70f), 70f), 90f, 4.0f);
            GameObject forestLedge = GameObject.CreatePrimitive(PrimitiveType.Cube);
            forestLedge.name = "CanopyLedge";
            forestLedge.transform.SetParent(env, false);
            forestLedge.transform.position = new Vector3(-12.2f, getH(-9.5f, 70f) + 3.8f, 70f);
            forestLedge.transform.localScale = new Vector3(5.0f, 0.6f, 5.0f);
            forestLedge.GetComponent<Renderer>().sharedMaterial = a.materials["MossyRock"];
            forestLedge.layer = GameConstants.LayerGround;
            MarkStatic(forestLedge);
            Spawn(a.relicPrefab, gp, new Vector3(-12.0f, getH(-9.5f, 70f) + 4.8f, 70f), 0f, 1.0f, false).GetComponent<Collectible>().Configure(CollectibleType.Relic, 0, 0f, "River Map Scroll", false);

            PlaceExitGate(gp, a, new Vector3(0f, getH(0f, 84f) - 0.1f, 84f), true);

            coins = 35;
            relics = 3;
        }

        // ---- ZONE 3: RIVER CROSSING (40 coins, 3 relics) ----
        private static void BuildZone3RiverCrossing(Transform env, Transform gp, JungleQuestAssets a, Func<float, float, float> getH, out int coins, out int relics)
        {
            // Flowing river plane + deep water hazard trigger
            GameObject river = GameObject.CreatePrimitive(PrimitiveType.Plane);
            river.name = "JungleRiverWater";
            river.transform.SetParent(env, false);
            river.transform.position = new Vector3(0f, 1.6f, 43f);
            river.transform.localScale = new Vector3(9.5f, 1f, 2.5f);
            river.layer = GameConstants.LayerWater;
            river.tag = GameConstants.TagWater;
            UnityEngine.Object.DestroyImmediate(river.GetComponent<Collider>());
            river.GetComponent<Renderer>().sharedMaterial = a.materials["Water"];
            river.AddComponent<WaterAnimator>();

            GameObject dw = new GameObject("DeepWaterHazard");
            dw.transform.SetParent(gp, false);
            dw.transform.position = new Vector3(0f, 0.85f, 43f);
            BoxCollider dwc = dw.AddComponent<BoxCollider>();
            dwc.isTrigger = true;
            dwc.size = new Vector3(88f, 1.2f, 21f);
            dw.AddComponent<Hazard>().Configure(HazardType.DeepWater, 18f, null, 1f, 0f);

            PlaceSignpost(gp, a, new Vector3(3.2f, getH(3.2f, 10f), 10f), -20f, "Cross the river via rope bridge, stepping stones, or drifting rafts!");
            PlaceCoinLine(gp, a, getH, new Vector3(2f, 0, 12), new Vector3(0f, 0, 27), 10, 1.0f);
            PlaceCheckpoint(gp, a, new Vector3(-3f, getH(-3f, 26f), 26f), "Z3_CP1", "South Bank");

            // Center Rope Bridge (with fair 2.2m jump gap between north and south spans!)
            float deckY = 2.65f;
            float[] bridgeZs = new float[] { 32.0f, 36.0f, 40.0f, 46.2f, 50.2f };
            for (int i = 0; i < bridgeZs.Length; i++)
            {
                float bz = bridgeZs[i];
                Spawn(a.bridgeSectionPrefab, env, new Vector3(0f, deckY, bz), 0f, 1f, true);
                Spawn(a.coinPrefab, gp, new Vector3(0f, deckY + 1.05f, bz), i * 30f, 1f, false);
            }
            Spawn(a.relicPrefab, gp, new Vector3(0f, deckY + 1.55f, 43.1f), 0f, 1.0f, false).GetComponent<Collectible>().Configure(CollectibleType.Relic, 0, 0f, "Bridge Key", false);

            // West Stepping Stones crossing + Relic 2
            for (int i = 0; i < 6; i++)
            {
                float sz = 32f + i * 4.2f;
                float sx = -10.5f + Mathf.Sin(i * 1.1f) * 1.6f;
                Spawn(a.steppingStonePrefab, env, new Vector3(sx, 1.85f, sz), i * 45f, 1.15f, true);
                Spawn(a.coinPrefab, gp, new Vector3(sx, 2.85f, sz), i * 35f, 1f, false);
            }
            Spawn(a.relicPrefab, gp, new Vector3(-12f, 3.0f, 43f), 0f, 1.0f, false).GetComponent<Collectible>().Configure(CollectibleType.Relic, 0, 0f, "River Pearl", false);

            // East Moving Driftwood Rafts + Chest
            GameObject r1 = Spawn(a.raftPrefab, gp, new Vector3(11f, 1.85f, 36f), 0f, 1.15f, false);
            r1.AddComponent<MovingPlatform>().Configure(new Vector3(5.5f, 0f, 0f), 0.75f, 0f);
            GameObject r2 = Spawn(a.raftPrefab, gp, new Vector3(13f, 1.85f, 46f), 0f, 1.15f, false);
            r2.AddComponent<MovingPlatform>().Configure(new Vector3(-5.5f, 0f, 0f), 0.85f, 1.4f);

            PlaceCheckpoint(gp, a, new Vector3(3f, getH(3f, 58f), 58f), "Z3_CP2", "North Bank");
            Spawn(a.herbPrefab, gp, new Vector3(-4f, getH(-4f, 60f), 60f), 0f, 1.0f, false);
            Spawn(a.chestPrefab, gp, new Vector3(10.5f, getH(10.5f, 60f), 60f), -60f, 1.0f, false);
            Spawn(a.herbPrefab, gp, new Vector3(5f, getH(5f, 70f), 70f), 0f, 1.0f, false);

            PlaceCoinLine(gp, a, getH, new Vector3(0f, 0, 62), new Vector3(0f, 0, 79), 19, 1.0f);
            Spawn(a.relicPrefab, gp, new Vector3(-9f, getH(-9f, 72f) + 0.65f, 72f), 0f, 1.0f, false).GetComponent<Collectible>().Configure(CollectibleType.Relic, 0, 0f, "Canyon Seal", false);

            PlaceExitGate(gp, a, new Vector3(0f, getH(0f, 84f) - 0.1f, 84f), true);

            coins = 40;
            relics = 3;
        }

        // ---- ZONE 4: ANCIENT TEMPLE (50 coins, 3 relics including Final Sun Idol, 2 altar switches) ----
        private static void BuildZone4AncientTemple(Transform env, Transform gp, JungleQuestAssets a, Func<float, float, float> getH, out int coins, out int relics, out int switches)
        {
            PlaceSignpost(gp, a, new Vector3(2.8f, getH(2.8f, 9f), 9f), -20f, "Activate the twin altars, gather both Guardian Idols, and claim the Sun Idol!");

            // Courtyard pillars & flickering torches
            for (int i = 0; i < 4; i++)
            {
                float pz = 16f + i * 11f;
                Spawn(a.templePillarPrefab, env, new Vector3(-9f, getH(-9f, pz) - 0.1f, pz), 0f, 1.0f, true);
                Spawn(a.templePillarPrefab, env, new Vector3(9f, getH(9f, pz) - 0.1f, pz), 0f, 1.0f, true);
                if (i % 2 == 0)
                {
                    PlaceTorch(env, a, new Vector3(-6.2f, getH(-6.2f, pz), pz));
                    PlaceTorch(env, a, new Vector3(6.2f, getH(6.2f, pz), pz));
                }
            }

            PlaceCoinLine(gp, a, getH, new Vector3(0f, 0, 11), new Vector3(0f, 0, 42), 18, 1.0f);

            // Timed spike traps in temple corridor
            for (int i = 0; i < 3; i++)
            {
                float sz = 24f + i * 6.5f;
                GameObject trap = Spawn(a.spikeTrapPrefab, gp, new Vector3(0f, getH(0f, sz), sz), 0f, 1.2f, false);
                BoxCollider tc = trap.AddComponent<BoxCollider>();
                tc.isTrigger = true;
                tc.size = new Vector3(2.3f, 1.0f, 2.3f);
                tc.center = new Vector3(0f, 0.5f, 0f);
                trap.AddComponent<Hazard>().Configure(HazardType.SpikeTrap, 22f, trap.transform.GetChild(0), 2.2f, i * 1.3f);
            }

            // Twin Altar Switches flanking courtyard
            PlaceSwitchAltar(gp, a, new Vector3(-13.5f, getH(-13.5f, 38f), 38f), "West Sun Altar Lit!");
            PlaceSwitchAltar(gp, a, new Vector3(13.5f, getH(13.5f, 38f), 38f), "East Moon Altar Lit!");
            PlaceCoinLine(gp, a, getH, new Vector3(-13.5f, 0, 22), new Vector3(-13.5f, 0, 42), 12, 1.0f);
            PlaceCoinLine(gp, a, getH, new Vector3(13.5f, 0, 22), new Vector3(13.5f, 0, 42), 12, 1.0f);

            // 2 Side Relics + Herbs + Chest
            Spawn(a.relicPrefab, gp, new Vector3(-13.5f, getH(-13.5f, 44f) + 0.65f, 44f), 0f, 1.0f, false).GetComponent<Collectible>().Configure(CollectibleType.Relic, 0, 0f, "West Guardian Idol", false);
            Spawn(a.relicPrefab, gp, new Vector3(13.5f, getH(13.5f, 44f) + 0.65f, 44f), 0f, 1.0f, false).GetComponent<Collectible>().Configure(CollectibleType.Relic, 0, 0f, "East Guardian Idol", false);
            Spawn(a.herbPrefab, gp, new Vector3(-6f, getH(-6f, 46f), 46f), 0f, 1.0f, false);
            Spawn(a.herbPrefab, gp, new Vector3(6f, getH(6f, 46f), 46f), 0f, 1.0f, false);
            Spawn(a.chestPrefab, gp, new Vector3(-15f, getH(-15f, 54f), 54f), 90f, 1.0f, false);

            PlaceCheckpoint(gp, a, new Vector3(0f, getH(0f, 48f), 48f), "Z4_CP1", "Sanctum Steps");

            // Grand Stepped Ancient Temple Pyramid (facing -Z toward player!)
            float pyrY = getH(0f, 68f) - 0.1f;
            Spawn(a.templePyramidPrefab, env, new Vector3(0f, pyrY, 68f), 180f, 1.0f, true);
            PlaceTorch(env, a, new Vector3(-3.8f, pyrY + 0.4f, 54.5f));
            PlaceTorch(env, a, new Vector3(3.8f, pyrY + 0.4f, 54.5f));
            PlaceTorch(env, a, new Vector3(-3.8f, pyrY + 11.2f, 65.5f));
            PlaceTorch(env, a, new Vector3(3.8f, pyrY + 11.2f, 65.5f));

            // Stairs coin trail
            for (int i = 0; i < 8; i++)
            {
                float t = i / 7f;
                Spawn(a.coinPrefab, gp, new Vector3(0f, pyrY + 1.3f + t * 10.6f, 54.5f + t * 8.6f), i * 25f, 1f, false);
            }

            // High Altar + Final Sun Idol Relic (triggers full adventure Victory!)
            Spawn(a.altarPedestalPrefab, env, new Vector3(0f, pyrY + 11.0f, 68.5f), 0f, 1.0f, true);
            GameObject sunIdol = Spawn(a.relicPrefab, gp, new Vector3(0f, pyrY + 12.65f, 68.5f), 0f, 1.35f, false);
            sunIdol.GetComponent<Collectible>().Configure(CollectibleType.Relic, 0, 0f, "THE SUN IDOL", true);

            // Sealed temple sanctum gate + flanking walls at foot of staircase (opens when 2 altars + 2 guardian relics are found!)
            PlaceExitGate(gp, a, new Vector3(0f, pyrY, 52.8f), false);
            Spawn(a.templeWallPrefab, env, new Vector3(-6.4f, pyrY, 52.8f), 0f, 1.0f, true);
            Spawn(a.templeWallPrefab, env, new Vector3(6.4f, pyrY, 52.8f), 0f, 1.0f, true);

            coins = 50;
            relics = 3;
            switches = 2;
        }

        private static void CreateAmbientMotes(Transform player)
        {
            GameObject rig = new GameObject("AmbientJungleMotes");
            rig.AddComponent<AmbientParticleRig>();
            ParticleSystem ps = rig.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule m = ps.main;
            m.loop = true;
            m.startLifetime = 4.5f;
            m.startSpeed = 0.25f;
            m.startSize = 0.14f;
            m.maxParticles = 30;
            m.startColor = new Color(1f, 0.94f, 0.56f, 0.55f);
            ParticleSystem.EmissionModule e = ps.emission;
            e.rateOverTime = 6f;
            ParticleSystem.ShapeModule s = ps.shape;
            s.shapeType = ParticleSystemShapeType.Box;
            s.scale = new Vector3(24f, 6f, 24f);
            Material mat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Mat_SoftParticle.mat");
            if (mat != null) rig.GetComponent<ParticleSystemRenderer>().sharedMaterial = mat;
        }

        // ---- COMPLETE FUNCTIONAL UI CANVAS BUILDER ----
        private static void BuildCanvasUI(bool isMainMenu, MobileInputController inputCtrl)
        {
            Font font = GetUiFont();

            GameObject canvasGo = new GameObject("GameCanvas");
            Canvas canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();

            UIManager ui = canvasGo.AddComponent<UIManager>();
            SerializedObject so = new SerializedObject(ui);

            // Damage flash overlay (behind HUD controls, non-raycast)
            Image dmgFlash = CreatePanel(canvasGo.transform, "DamageFlash", new Color(0.88f, 0.10f, 0.08f, 0f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).GetComponent<Image>();
            dmgFlash.raycastTarget = false;
            SetObj(so, "damageFlashImage", dmgFlash);

            // Shared Settings Panel (used from both Main Menu & Pause!)
            GameObject settingsPanel = BuildSettingsPanel(canvasGo.transform, font, ui, so);
            settingsPanel.SetActive(false);
            SetObj(so, "settingsPanel", settingsPanel);

            // Loading Overlay
            GameObject loadingPanel = CreatePanel(canvasGo.transform, "LoadingOverlay", new Color(0.06f, 0.12f, 0.07f, 0.94f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            CreateText(loadingPanel.transform, "LoadingText", "LOADING JUNGLE...", 48, font, new Color(1f, 0.88f, 0.52f), TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            loadingPanel.SetActive(false);
            SetObj(so, "loadingOverlay", loadingPanel);

            if (isMainMenu)
            {
                BuildMainMenuPanels(canvasGo.transform, font, ui, so);
            }
            else
            {
                BuildGameplayPanels(canvasGo.transform, font, ui, so, inputCtrl);
            }

            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void BuildMainMenuPanels(Transform root, Font font, UIManager ui, SerializedObject so)
        {
            GameObject menuPanel = CreatePanel(root, "MainMenuPanel", new Color(0.04f, 0.09f, 0.05f, 0.40f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            SetObj(so, "mainMenuPanel", menuPanel);

            CreateText(menuPanel.transform, "Title", "JUNGLE QUEST", 94, font, new Color(1f, 0.86f, 0.36f), TextAnchor.MiddleCenter,
                new Vector2(0.1f, 0.68f), new Vector2(0.9f, 0.92f), Vector2.zero, Vector2.zero);
            CreateText(menuPanel.transform, "Subtitle", "AARAV'S 3D ADVENTURE", 34, font, new Color(0.92f, 0.96f, 0.86f), TextAnchor.MiddleCenter,
                new Vector2(0.2f, 0.60f), new Vector2(0.8f, 0.69f), Vector2.zero, Vector2.zero);

            Button contBtn = CreateButton(menuPanel.transform, "ContinueButton", "CONTINUE", font, new Color(0.20f, 0.58f, 0.28f),
                new Vector2(0.36f, 0.46f), new Vector2(0.64f, 0.56f), ui.OnClickContinue);
            SetObj(so, "continueButton", contBtn);

            CreateButton(menuPanel.transform, "PlayButton", "NEW ADVENTURE", font, new Color(0.76f, 0.52f, 0.14f),
                new Vector2(0.36f, 0.34f), new Vector2(0.64f, 0.44f), ui.OnClickPlayNew);
            CreateButton(menuPanel.transform, "LevelsButton", "LEVEL SELECT", font, new Color(0.18f, 0.36f, 0.24f),
                new Vector2(0.36f, 0.23f), new Vector2(0.64f, 0.32f), ui.OnClickOpenLevelSelect);
            CreateButton(menuPanel.transform, "SettingsButton", "SETTINGS", font, new Color(0.22f, 0.28f, 0.24f),
                new Vector2(0.36f, 0.12f), new Vector2(0.51f, 0.21f), ui.OnClickOpenSettingsFromMenu);
            CreateButton(menuPanel.transform, "QuitButton", "QUIT", font, new Color(0.46f, 0.16f, 0.14f),
                new Vector2(0.52f, 0.12f), new Vector2(0.64f, 0.21f), ui.OnClickQuit);

            // Level Select Panel (4 Zone Cards)
            GameObject levelPanel = CreatePanel(root, "LevelSelectPanel", new Color(0.05f, 0.10f, 0.06f, 0.92f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            CreateText(levelPanel.transform, "LevelTitle", "SELECT ZONE", 58, font, new Color(1f, 0.86f, 0.38f), TextAnchor.MiddleCenter,
                new Vector2(0.2f, 0.80f), new Vector2(0.8f, 0.93f), Vector2.zero, Vector2.zero);

            Sprite starOn = LoadIcon("Star");
            Sprite starOff = LoadIcon("StarEmpty");
            SerializedProperty cardsProp = so.FindProperty("levelCards");
            cardsProp.arraySize = 4;

            for (int i = 0; i < 4; i++)
            {
                float x0 = 0.06f + i * 0.225f;
                GameObject card = CreatePanel(levelPanel.transform, "ZoneCard_" + i, new Color(0.12f, 0.20f, 0.14f, 0.96f),
                    new Vector2(x0, 0.24f), new Vector2(x0 + 0.205f, 0.74f), Vector2.zero, Vector2.zero);

                Text sub = CreateText(card.transform, "Sub", "LEVEL " + (i + 1), 24, font, new Color(0.95f, 0.78f, 0.34f), TextAnchor.MiddleCenter,
                    new Vector2(0.05f, 0.80f), new Vector2(0.95f, 0.94f), Vector2.zero, Vector2.zero);
                Text tit = CreateText(card.transform, "Title", ZoneCatalog.GetByIndex(i).displayName, 30, font, Color.white, TextAnchor.MiddleCenter,
                    new Vector2(0.05f, 0.62f), new Vector2(0.95f, 0.80f), Vector2.zero, Vector2.zero);
                Text sts = CreateText(card.transform, "Stats", "Ready", 22, font, new Color(0.82f, 0.90f, 0.80f), TextAnchor.MiddleCenter,
                    new Vector2(0.05f, 0.34f), new Vector2(0.95f, 0.56f), Vector2.zero, Vector2.zero);

                Image[] stars = new Image[3];
                for (int s = 0; s < 3; s++)
                {
                    float sx = 0.22f + s * 0.21f;
                    stars[s] = CreateIcon(card.transform, "Star_" + s, starOff, new Vector2(sx, 0.18f), new Vector2(sx + 0.16f, 0.31f));
                }

                GameObject lockOv = CreatePanel(card.transform, "LockOverlay", new Color(0f, 0f, 0f, 0.55f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                CreateIcon(lockOv.transform, "LockIcon", LoadIcon("Lock"), new Vector2(0.32f, 0.42f), new Vector2(0.68f, 0.66f));

                LevelSelectCard lsc = card.AddComponent<LevelSelectCard>();
                Button btn = CreateButton(card.transform, "PlayBtn", "PLAY", font, new Color(0.24f, 0.56f, 0.28f),
                    new Vector2(0.12f, 0.04f), new Vector2(0.88f, 0.16f), lsc.OnClickSelect);
                lsc.Configure(i, btn, tit, sub, sts, lockOv, stars, starOn, starOff);
                cardsProp.GetArrayElementAtIndex(i).objectReferenceValue = lsc;
            }

            CreateButton(levelPanel.transform, "BackBtn", "BACK", font, new Color(0.32f, 0.34f, 0.30f),
                new Vector2(0.40f, 0.07f), new Vector2(0.60f, 0.16f), ui.OnClickCloseSubPanel);
            levelPanel.SetActive(false);
            SetObj(so, "levelSelectPanel", levelPanel);
        }

        private static void BuildGameplayPanels(Transform root, Font font, UIManager ui, SerializedObject so, MobileInputController inputCtrl)
        {
            GameObject hud = new GameObject("HUDPanel");
            RectTransform hrt = hud.AddComponent<RectTransform>();
            hrt.SetParent(root, false);
            hrt.anchorMin = Vector2.zero;
            hrt.anchorMax = Vector2.one;
            hrt.offsetMin = Vector2.zero;
            hrt.offsetMax = Vector2.zero;
            SetObj(so, "hudPanel", hud);

            // Right-half invisible Touch Look Area (created FIRST so buttons render above it!)
            GameObject lookGo = new GameObject("TouchLookArea");
            RectTransform lrt = lookGo.AddComponent<RectTransform>();
            lrt.SetParent(hud.transform, false);
            lrt.anchorMin = new Vector2(0.35f, 0f);
            lrt.anchorMax = Vector2.one;
            lrt.offsetMin = Vector2.zero;
            lrt.offsetMax = Vector2.zero;
            Image lookImg = lookGo.AddComponent<Image>();
            lookImg.color = new Color(0f, 0f, 0f, 0f);
            TouchLookArea lookArea = lookGo.AddComponent<TouchLookArea>();

            // Top-left Health & Stamina Bars
            GameObject statusBg = CreatePanel(hud.transform, "StatusBg", new Color(0.05f, 0.10f, 0.06f, 0.65f),
                new Vector2(0.02f, 0.84f), new Vector2(0.28f, 0.97f), Vector2.zero, Vector2.zero);
            CreateIcon(statusBg.transform, "HeartIcon", LoadIcon("Heart"), new Vector2(0.03f, 0.42f), new Vector2(0.16f, 0.88f));
            GameObject hpTrack = CreatePanel(statusBg.transform, "HPTrack", new Color(0.18f, 0.18f, 0.18f, 0.9f),
                new Vector2(0.19f, 0.54f), new Vector2(0.95f, 0.84f), Vector2.zero, Vector2.zero);
            Image hpFill = CreatePanel(hpTrack.transform, "HPFill", new Color(0.86f, 0.22f, 0.22f, 1f),
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).GetComponent<Image>();
            hpFill.type = Image.Type.Filled;
            hpFill.fillMethod = Image.FillMethod.Horizontal;
            Text hpText = CreateText(hpTrack.transform, "HPText", "100/100", 20, font, Color.white, TextAnchor.MiddleCenter,
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            SetObj(so, "healthFill", hpFill);
            SetObj(so, "healthText", hpText);

            GameObject stTrack = CreatePanel(statusBg.transform, "StaminaTrack", new Color(0.15f, 0.18f, 0.15f, 0.85f),
                new Vector2(0.19f, 0.20f), new Vector2(0.95f, 0.40f), Vector2.zero, Vector2.zero);
            Image stFill = CreatePanel(stTrack.transform, "StaminaFill", new Color(0.28f, 0.84f, 0.44f, 1f),
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).GetComponent<Image>();
            stFill.type = Image.Type.Filled;
            stFill.fillMethod = Image.FillMethod.Horizontal;
            SetObj(so, "staminaFill", stFill);

            // Top-center Mission & Zone badge
            GameObject missionBg = CreatePanel(hud.transform, "MissionBanner", new Color(0.05f, 0.10f, 0.06f, 0.65f),
                new Vector2(0.31f, 0.86f), new Vector2(0.69f, 0.97f), Vector2.zero, Vector2.zero);
            Text zBadge = CreateText(missionBg.transform, "ZoneBadge", "LEVEL 1 - JUNGLE ENTRANCE", 20, font, new Color(1f, 0.84f, 0.36f), TextAnchor.MiddleCenter,
                new Vector2(0.02f, 0.54f), new Vector2(0.98f, 0.95f), Vector2.zero, Vector2.zero);
            Text mText = CreateText(missionBg.transform, "MissionText", "Mission: Find Relics 0/2", 22, font, Color.white, TextAnchor.MiddleCenter,
                new Vector2(0.02f, 0.08f), new Vector2(0.98f, 0.56f), Vector2.zero, Vector2.zero);
            SetObj(so, "zoneBadgeText", zBadge);
            SetObj(so, "missionText", mText);

            // Top-right Coin, Relic counters & Pause button
            GameObject resBg = CreatePanel(hud.transform, "ResourcesBg", new Color(0.05f, 0.10f, 0.06f, 0.65f),
                new Vector2(0.71f, 0.86f), new Vector2(0.91f, 0.97f), Vector2.zero, Vector2.zero);
            CreateIcon(resBg.transform, "CoinIcon", LoadIcon("Coin"), new Vector2(0.03f, 0.22f), new Vector2(0.18f, 0.78f));
            Text cText = CreateText(resBg.transform, "CoinText", "0 / 25", 24, font, new Color(1f, 0.90f, 0.42f), TextAnchor.MiddleLeft,
                new Vector2(0.20f, 0.1f), new Vector2(0.50f, 0.9f), Vector2.zero, Vector2.zero);
            CreateIcon(resBg.transform, "RelicIcon", LoadIcon("Relic"), new Vector2(0.52f, 0.22f), new Vector2(0.67f, 0.78f));
            Text rText = CreateText(resBg.transform, "RelicText", "0 / 2", 24, font, new Color(0.68f, 0.96f, 0.78f), TextAnchor.MiddleLeft,
                new Vector2(0.69f, 0.1f), new Vector2(0.98f, 0.9f), Vector2.zero, Vector2.zero);
            SetObj(so, "coinText", cText);
            SetObj(so, "relicText", rText);

            Button pauseBtn = CreateIconButton(hud.transform, "PauseButton", LoadIcon("Pause"), new Color(0.08f, 0.14f, 0.09f, 0.75f),
                new Vector2(0.925f, 0.86f), new Vector2(0.98f, 0.97f), ui.OnClickPause);

            // FPS Counter (toggleable in Settings)
            Text fpsTxt = CreateText(hud.transform, "FpsText", "60 FPS", 22, font, new Color(0.8f, 1f, 0.4f), TextAnchor.MiddleLeft,
                new Vector2(0.02f, 0.78f), new Vector2(0.12f, 0.83f), Vector2.zero, Vector2.zero);
            fpsTxt.gameObject.SetActive(false);
            SetObj(so, "fpsText", fpsTxt);

            // Notification Toast
            GameObject toastGo = CreatePanel(hud.transform, "ToastBanner", new Color(0.08f, 0.16f, 0.09f, 0.86f),
                new Vector2(0.28f, 0.74f), new Vector2(0.72f, 0.82f), Vector2.zero, Vector2.zero);
            Text toastTxt = CreateText(toastGo.transform, "ToastText", "", 26, font, new Color(1f, 0.92f, 0.56f), TextAnchor.MiddleCenter,
                new Vector2(0.03f, 0.05f), new Vector2(0.97f, 0.95f), Vector2.zero, Vector2.zero);
            toastGo.SetActive(false);
            SetObj(so, "toastContainer", toastGo);
            SetObj(so, "toastText", toastTxt);

            // Left Virtual Joystick
            GameObject joyBg = CreatePanel(hud.transform, "VirtualJoystick", Color.white,
                new Vector2(0.05f, 0.07f), new Vector2(0.22f, 0.37f), Vector2.zero, Vector2.zero);
            Image joyImg = joyBg.GetComponent<Image>();
            joyImg.sprite = LoadIcon("JoystickBase");
            joyImg.preserveAspect = true;
            GameObject knobGo = CreatePanel(joyBg.transform, "Knob", Color.white,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-56f, -56f), new Vector2(56f, 56f));
            Image knobImg = knobGo.GetComponent<Image>();
            knobImg.sprite = LoadIcon("JoystickKnob");
            knobImg.raycastTarget = false;
            VirtualJoystick joy = joyBg.AddComponent<VirtualJoystick>();
            joy.Setup(joyBg.GetComponent<RectTransform>(), knobGo.GetComponent<RectTransform>(), 86f);

            // Right Touch Action Buttons (Jump, Run, Crouch, Action/Climb)
            HoldButton jumpBtn = CreateTouchHoldButton(hud.transform, "JumpButton", LoadIcon("Jump"), "JUMP", font, new Color(0.20f, 0.52f, 0.28f, 0.78f),
                new Vector2(0.84f, 0.08f), new Vector2(0.95f, 0.26f));
            HoldButton runBtn = CreateTouchHoldButton(hud.transform, "RunButton", LoadIcon("Run"), "RUN", font, new Color(0.76f, 0.52f, 0.14f, 0.78f),
                new Vector2(0.72f, 0.08f), new Vector2(0.82f, 0.24f));
            HoldButton crouchBtn = CreateTouchHoldButton(hud.transform, "CrouchButton", LoadIcon("Crouch"), "DUCK", font, new Color(0.24f, 0.34f, 0.44f, 0.78f),
                new Vector2(0.72f, 0.27f), new Vector2(0.82f, 0.43f));
            HoldButton actBtn = CreateTouchHoldButton(hud.transform, "ActionButton", LoadIcon("Action"), "ACT", font, new Color(0.68f, 0.38f, 0.18f, 0.82f),
                new Vector2(0.84f, 0.29f), new Vector2(0.95f, 0.47f));

            Text actLbl = actBtn.GetComponentInChildren<Text>();
            Image actIcon = actBtn.transform.Find("Icon").GetComponent<Image>();
            SetObj(so, "actionButtonLabel", actLbl);
            SetObj(so, "actionButtonIcon", actIcon);
            SetObj(so, "actionDefaultSprite", LoadIcon("Action"));
            SetObj(so, "actionClimbSprite", LoadIcon("Climb"));

            if (inputCtrl != null)
            {
                inputCtrl.WireControls(joy, lookArea, jumpBtn, runBtn, crouchBtn, actBtn);
            }

            // Pause Panel
            GameObject pausePanel = CreatePanel(root, "PausePanel", new Color(0.04f, 0.08f, 0.05f, 0.86f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            CreateText(pausePanel.transform, "PauseTitle", "PAUSED", 64, font, new Color(1f, 0.86f, 0.38f), TextAnchor.MiddleCenter,
                new Vector2(0.2f, 0.70f), new Vector2(0.8f, 0.84f), Vector2.zero, Vector2.zero);
            CreateButton(pausePanel.transform, "ResumeBtn", "RESUME", font, new Color(0.20f, 0.56f, 0.26f), new Vector2(0.36f, 0.53f), new Vector2(0.64f, 0.63f), ui.OnClickResume);
            CreateButton(pausePanel.transform, "RestartBtn", "RESTART ZONE", font, new Color(0.68f, 0.46f, 0.14f), new Vector2(0.36f, 0.40f), new Vector2(0.64f, 0.50f), ui.OnClickRestartZone);
            CreateButton(pausePanel.transform, "SettingsBtn", "SETTINGS", font, new Color(0.22f, 0.30f, 0.26f), new Vector2(0.36f, 0.27f), new Vector2(0.64f, 0.37f), ui.OnClickOpenSettingsFromPause);
            CreateButton(pausePanel.transform, "MenuBtn", "MAIN MENU", font, new Color(0.46f, 0.18f, 0.16f), new Vector2(0.36f, 0.14f), new Vector2(0.64f, 0.24f), ui.OnClickMainMenu);
            pausePanel.SetActive(false);
            SetObj(so, "pausePanel", pausePanel);

            // Zone Complete Panel
            GameObject zcPanel = CreatePanel(root, "ZoneCompletePanel", new Color(0.05f, 0.12f, 0.06f, 0.90f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            Text zcTitle = CreateText(zcPanel.transform, "ZCTitle", "ZONE COMPLETE!", 58, font, new Color(1f, 0.86f, 0.36f), TextAnchor.MiddleCenter,
                new Vector2(0.15f, 0.74f), new Vector2(0.85f, 0.88f), Vector2.zero, Vector2.zero);
            Image[] zcStars = new Image[3];
            for (int s = 0; s < 3; s++)
            {
                float sx = 0.36f + s * 0.10f;
                zcStars[s] = CreateIcon(zcPanel.transform, "Star_" + s, LoadIcon("Star"), new Vector2(sx, 0.60f), new Vector2(sx + 0.08f, 0.72f));
            }
            Text zcStats = CreateText(zcPanel.transform, "ZCStats", "", 30, font, Color.white, TextAnchor.MiddleCenter,
                new Vector2(0.2f, 0.36f), new Vector2(0.8f, 0.58f), Vector2.zero, Vector2.zero);
            CreateButton(zcPanel.transform, "NextZoneBtn", "NEXT ZONE", font, new Color(0.22f, 0.60f, 0.28f), new Vector2(0.36f, 0.22f), new Vector2(0.64f, 0.32f), ui.OnClickNextZone);
            CreateButton(zcPanel.transform, "ReplayBtn", "REPLAY", font, new Color(0.66f, 0.46f, 0.14f), new Vector2(0.28f, 0.10f), new Vector2(0.49f, 0.19f), ui.OnClickRestartZone);
            CreateButton(zcPanel.transform, "ZCMenuBtn", "MAIN MENU", font, new Color(0.28f, 0.32f, 0.28f), new Vector2(0.51f, 0.10f), new Vector2(0.72f, 0.19f), ui.OnClickMainMenu);
            zcPanel.SetActive(false);
            SetObj(so, "zoneCompletePanel", zcPanel);
            SetObj(so, "completeTitleText", zcTitle);
            SetObj(so, "completeStatsText", zcStats);
            SetObj(so, "starFilledSprite", LoadIcon("Star"));
            SetObj(so, "starEmptySprite", LoadIcon("StarEmpty"));
            SerializedProperty cStarsProp = so.FindProperty("completeStars");
            cStarsProp.arraySize = 3;
            for (int i = 0; i < 3; i++) cStarsProp.GetArrayElementAtIndex(i).objectReferenceValue = zcStars[i];

            // Game Over Panel
            GameObject goPanel = CreatePanel(root, "GameOverPanel", new Color(0.14f, 0.04f, 0.04f, 0.90f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            CreateText(goPanel.transform, "GOTitle", "GAME OVER", 64, font, new Color(1f, 0.38f, 0.30f), TextAnchor.MiddleCenter,
                new Vector2(0.2f, 0.70f), new Vector2(0.8f, 0.85f), Vector2.zero, Vector2.zero);
            Text goStats = CreateText(goPanel.transform, "GOStats", "", 30, font, Color.white, TextAnchor.MiddleCenter,
                new Vector2(0.2f, 0.48f), new Vector2(0.8f, 0.66f), Vector2.zero, Vector2.zero);
            CreateButton(goPanel.transform, "CheckpointBtn", "RETRY CHECKPOINT", font, new Color(0.22f, 0.56f, 0.28f), new Vector2(0.35f, 0.33f), new Vector2(0.65f, 0.43f), ui.OnClickRetryCheckpoint);
            CreateButton(goPanel.transform, "GORestartBtn", "RESTART ZONE", font, new Color(0.68f, 0.44f, 0.14f), new Vector2(0.35f, 0.21f), new Vector2(0.65f, 0.30f), ui.OnClickRestartZone);
            CreateButton(goPanel.transform, "GOMenuBtn", "MAIN MENU", font, new Color(0.30f, 0.26f, 0.26f), new Vector2(0.35f, 0.09f), new Vector2(0.65f, 0.18f), ui.OnClickMainMenu);
            goPanel.SetActive(false);
            SetObj(so, "gameOverPanel", goPanel);
            SetObj(so, "gameOverStatsText", goStats);

            // Victory Panel (Zone 4 Finale)
            GameObject vicPanel = CreatePanel(root, "VictoryPanel", new Color(0.08f, 0.10f, 0.03f, 0.94f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            CreateIcon(vicPanel.transform, "TrophyIcon", LoadIcon("Trophy"), new Vector2(0.45f, 0.72f), new Vector2(0.55f, 0.89f));
            CreateText(vicPanel.transform, "VicTitle", "VICTORY!", 72, font, new Color(1f, 0.86f, 0.30f), TextAnchor.MiddleCenter,
                new Vector2(0.2f, 0.58f), new Vector2(0.8f, 0.72f), Vector2.zero, Vector2.zero);
            Text vicStats = CreateText(vicPanel.transform, "VicStats", "", 30, font, Color.white, TextAnchor.MiddleCenter,
                new Vector2(0.2f, 0.32f), new Vector2(0.8f, 0.56f), Vector2.zero, Vector2.zero);
            CreateButton(vicPanel.transform, "VicReplayBtn", "REPLAY TEMPLE", font, new Color(0.76f, 0.54f, 0.14f), new Vector2(0.28f, 0.14f), new Vector2(0.49f, 0.24f), ui.OnClickRestartZone);
            CreateButton(vicPanel.transform, "VicMenuBtn", "MAIN MENU", font, new Color(0.20f, 0.52f, 0.26f), new Vector2(0.51f, 0.14f), new Vector2(0.72f, 0.24f), ui.OnClickMainMenu);
            vicPanel.SetActive(false);
            SetObj(so, "victoryPanel", vicPanel);
            SetObj(so, "victoryStatsText", vicStats);
        }

        private static GameObject BuildSettingsPanel(Transform root, Font font, UIManager ui, SerializedObject so)
        {
            GameObject p = CreatePanel(root, "SettingsPanel", new Color(0.05f, 0.10f, 0.06f, 0.94f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            CreateText(p.transform, "Title", "SETTINGS", 56, font, new Color(1f, 0.86f, 0.38f), TextAnchor.MiddleCenter,
                new Vector2(0.2f, 0.82f), new Vector2(0.8f, 0.94f), Vector2.zero, Vector2.zero);

            Slider master = CreateLabeledSlider(p.transform, "Master Volume", font, 0.70f, 0f, 1f, ui.OnMasterVolChanged);
            Slider music = CreateLabeledSlider(p.transform, "Ambience Volume", font, 0.60f, 0f, 1f, ui.OnMusicVolChanged);
            Slider sfx = CreateLabeledSlider(p.transform, "SFX Volume", font, 0.50f, 0f, 1f, ui.OnSfxVolChanged);
            Slider sens = CreateLabeledSlider(p.transform, "Look Sensitivity", font, 0.40f, 0.25f, 2.5f, ui.OnSensitivityChanged);

            Toggle mute = CreateLabeledToggle(p.transform, "Mute Audio", font, new Vector2(0.22f, 0.29f), new Vector2(0.46f, 0.36f), ui.OnMuteChanged);
            Toggle invY = CreateLabeledToggle(p.transform, "Invert Look Y", font, new Vector2(0.54f, 0.29f), new Vector2(0.78f, 0.36f), ui.OnInvertYChanged);
            Toggle runTog = CreateLabeledToggle(p.transform, "Toggle Run", font, new Vector2(0.22f, 0.21f), new Vector2(0.46f, 0.28f), ui.OnRunToggleChanged);
            Toggle fpsTog = CreateLabeledToggle(p.transform, "Show FPS", font, new Vector2(0.54f, 0.21f), new Vector2(0.78f, 0.28f), ui.OnShowFpsChanged);

            Button qualBtn = CreateButton(p.transform, "QualityBtn", "BALANCED (60 FPS)", font, new Color(0.22f, 0.42f, 0.28f),
                new Vector2(0.22f, 0.10f), new Vector2(0.49f, 0.18f), ui.OnClickCycleQuality);
            Button resetBtn = CreateButton(p.transform, "ResetBtn", "RESET SAVE", font, new Color(0.52f, 0.18f, 0.16f),
                new Vector2(0.51f, 0.10f), new Vector2(0.66f, 0.18f), ui.OnClickResetSave);
            CreateButton(p.transform, "CloseBtn", "DONE", font, new Color(0.24f, 0.56f, 0.26f),
                new Vector2(0.68f, 0.10f), new Vector2(0.80f, 0.18f), ui.OnClickCloseSubPanel);

            SetObj(so, "masterVolSlider", master);
            SetObj(so, "musicVolSlider", music);
            SetObj(so, "sfxVolSlider", sfx);
            SetObj(so, "sensitivitySlider", sens);
            SetObj(so, "muteToggle", mute);
            SetObj(so, "invertYToggle", invY);
            SetObj(so, "runToggleModeToggle", runTog);
            SetObj(so, "showFpsToggle", fpsTog);
            SetObj(so, "qualityLabelText", qualBtn.GetComponentInChildren<Text>());
            SetObj(so, "resetConfirmText", resetBtn.GetComponentInChildren<Text>());
            return p;
        }

        // ---- UI Creation Helpers ----
        private static void SetObj(SerializedObject so, string propName, UnityEngine.Object target)
        {
            SerializedProperty sp = so.FindProperty(propName);
            if (sp != null) sp.objectReferenceValue = target;
        }

        private static GameObject CreatePanel(Transform parent, string name, Color color, Vector2 aMin, Vector2 aMax, Vector2 oMin, Vector2 oMax)
        {
            GameObject go = new GameObject(name);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = aMin;
            rt.anchorMax = aMax;
            rt.offsetMin = oMin;
            rt.offsetMax = oMax;
            Image img = go.AddComponent<Image>();
            img.color = color;
            return go;
        }

        private static Text CreateText(Transform parent, string name, string text, int size, Font font, Color color, TextAnchor align, Vector2 aMin, Vector2 aMax, Vector2 oMin, Vector2 oMax)
        {
            GameObject go = new GameObject(name);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = aMin;
            rt.anchorMax = aMax;
            rt.offsetMin = oMin;
            rt.offsetMax = oMax;
            Text t = go.AddComponent<Text>();
            t.text = text;
            t.font = font;
            t.fontSize = size;
            t.color = color;
            t.alignment = align;
            t.raycastTarget = false;
            return t;
        }

        private static Image CreateIcon(Transform parent, string name, Sprite sprite, Vector2 aMin, Vector2 aMax)
        {
            GameObject go = new GameObject(name);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = aMin;
            rt.anchorMax = aMax;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            Image img = go.AddComponent<Image>();
            img.sprite = sprite;
            img.preserveAspect = true;
            img.raycastTarget = false;
            return img;
        }

        private static Button CreateButton(Transform parent, string name, string label, Font font, Color bg, Vector2 aMin, Vector2 aMax, UnityEngine.Events.UnityAction onClick)
        {
            GameObject go = CreatePanel(parent, name, bg, aMin, aMax, Vector2.zero, Vector2.zero);
            Button b = go.AddComponent<Button>();
            CreateText(go.transform, "Label", label, 28, font, Color.white, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            if (onClick != null)
            {
                UnityEditor.Events.UnityEventTools.AddPersistentListener(b.onClick, onClick);
            }
            return b;
        }

        private static Button CreateIconButton(Transform parent, string name, Sprite icon, Color bg, Vector2 aMin, Vector2 aMax, UnityEngine.Events.UnityAction onClick)
        {
            GameObject go = CreatePanel(parent, name, bg, aMin, aMax, Vector2.zero, Vector2.zero);
            Button b = go.AddComponent<Button>();
            CreateIcon(go.transform, "Icon", icon, new Vector2(0.18f, 0.18f), new Vector2(0.82f, 0.82f));
            if (onClick != null)
            {
                UnityEditor.Events.UnityEventTools.AddPersistentListener(b.onClick, onClick);
            }
            return b;
        }

        private static HoldButton CreateTouchHoldButton(Transform parent, string name, Sprite icon, string label, Font font, Color bg, Vector2 aMin, Vector2 aMax)
        {
            GameObject go = CreatePanel(parent, name, bg, aMin, aMax, Vector2.zero, Vector2.zero);
            CreateIcon(go.transform, "Icon", icon, new Vector2(0.22f, 0.30f), new Vector2(0.78f, 0.86f));
            CreateText(go.transform, "Label", label, 20, font, Color.white, TextAnchor.MiddleCenter, new Vector2(0.05f, 0.04f), new Vector2(0.95f, 0.30f), Vector2.zero, Vector2.zero);
            return go.AddComponent<HoldButton>();
        }

        private static Slider CreateLabeledSlider(Transform parent, string label, Font font, float yAnchor, float min, float max, UnityEngine.Events.UnityAction<float> callback)
        {
            CreateText(parent, label + "_Txt", label, 26, font, Color.white, TextAnchor.MiddleLeft,
                new Vector2(0.20f, yAnchor), new Vector2(0.42f, yAnchor + 0.07f), Vector2.zero, Vector2.zero);
            GameObject track = CreatePanel(parent, label + "_Slider", new Color(0.18f, 0.24f, 0.18f, 1f),
                new Vector2(0.44f, yAnchor + 0.015f), new Vector2(0.80f, yAnchor + 0.055f), Vector2.zero, Vector2.zero);
            Slider slider = track.AddComponent<Slider>();
            slider.minValue = min;
            slider.maxValue = max;

            GameObject fillArea = new GameObject("Fill Area");
            RectTransform fart = fillArea.AddComponent<RectTransform>();
            fart.SetParent(track.transform, false);
            fart.anchorMin = Vector2.zero;
            fart.anchorMax = Vector2.one;
            fart.offsetMin = Vector2.zero;
            fart.offsetMax = Vector2.zero;
            GameObject fill = CreatePanel(fillArea.transform, "Fill", new Color(0.94f, 0.72f, 0.22f, 1f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            slider.fillRect = fill.GetComponent<RectTransform>();

            GameObject handle = CreatePanel(track.transform, "Handle", Color.white, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-18f, -24f), new Vector2(18f, 24f));
            slider.targetGraphic = handle.GetComponent<Image>();
            slider.handleRect = handle.GetComponent<RectTransform>();

            if (callback != null)
            {
                UnityEditor.Events.UnityEventTools.AddPersistentListener(slider.onValueChanged, callback);
            }
            return slider;
        }

        private static Toggle CreateLabeledToggle(Transform parent, string label, Font font, Vector2 aMin, Vector2 aMax, UnityEngine.Events.UnityAction<bool> callback)
        {
            GameObject row = new GameObject(label + "_Toggle");
            RectTransform rt = row.AddComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = aMin;
            rt.anchorMax = aMax;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            GameObject box = CreatePanel(row.transform, "Bg", new Color(0.20f, 0.26f, 0.20f, 1f), new Vector2(0f, 0.15f), new Vector2(0.18f, 0.85f), Vector2.zero, Vector2.zero);
            Image check = CreateIcon(box.transform, "Check", LoadIcon("Check"), new Vector2(0.1f, 0.1f), new Vector2(0.9f, 0.9f));
            CreateText(row.transform, "Label", label, 24, font, Color.white, TextAnchor.MiddleLeft, new Vector2(0.22f, 0f), Vector2.one, Vector2.zero, Vector2.zero);

            Toggle t = row.AddComponent<Toggle>();
            t.targetGraphic = box.GetComponent<Image>();
            t.graphic = check;
            if (callback != null)
            {
                UnityEditor.Events.UnityEventTools.AddPersistentListener(t.onValueChanged, callback);
            }
            return t;
        }
    }
}
#endif
