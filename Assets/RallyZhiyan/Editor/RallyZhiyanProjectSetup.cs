#if UNITY_EDITOR
using System;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using RallyZhiyan.Core;
using RallyZhiyan.UI;
using RallyZhiyan.Vehicles;
using RallyZhiyan.World;

namespace RallyZhiyan.EditorTools
{
    public static class RallyZhiyanProjectSetup
    {
        private const string SettingsDir = "Assets/RallyZhiyan/Settings";
        private const string ScenesDir = "Assets/RallyZhiyan/Scenes";
        private const string ModelsDir = "Assets/RallyZhiyan/Models";
        private const string AppIconPath = "Assets/RallyZhiyan/UI/RallyZhiyan_AppIcon.png";

        private const string RendererDataPath = SettingsDir + "/RallyZhiyan_RendererData.asset";
        private const string UrpAssetPath = SettingsDir + "/RallyZhiyan_URP_Asset.asset";
        private const string VolumeProfilePath = SettingsDir + "/RallyZhiyan_VolumeProfile.asset";

        private const string GarageScenePath = ScenesDir + "/GarageScene.unity";
        private const string RaceScenePath = ScenesDir + "/RaceScene.unity";

        private const string PrideGlbPath = ModelsDir + "/Pride131_MidPoly.glb";
        private const string SupercarGlbPath = ModelsDir + "/SupercarV12_MidPoly.glb";
        private const string HighwayGlbPath = ModelsDir + "/Highway4Lane_Modular_MidPoly.glb";

        private const string ApkOutputPath = "build/Android/RallyZhiyan.apk";

        [MenuItem("Rally Zhiyan/Configure Android Landscape URP Settings")]
        public static void ConfigureAndroidSettings()
        {
            PlayerSettings.productName = "Rally Zhiyan";
            PlayerSettings.companyName = "RallyZhiyanStudio";
            PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, "com.rallyzhiyan.game");
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel24;
            PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;

            ApplyAndroidAppIcon();
            Debug.Log("[Rally Zhiyan] Android Landscape-only URP settings applied.");
        }

        [MenuItem("Rally Zhiyan/Run Headless Setup and Build APK")]
        public static void RunHeadlessSetupAndBuild()
        {
            try
            {
                Debug.Log("[Rally Zhiyan] === Starting Headless URP Setup & Android APK Build ===");

                EnsureFolder(SettingsDir);
                EnsureFolder(ScenesDir);

                // 1. Create and assign URP Asset + RendererData + Post-Processing VolumeProfile
                var urpAsset = CreateOrLoadUrpAsset();
                var volumeProfile = CreateOrLoadVolumeProfile();
                AssignRenderPipeline(urpAsset);

                // 2. Configure Android PlayerSettings + Icon
                ConfigureAndroidSettings();

                // 3. Build and save real URP scenes expected by GameManager (GarageScene & RaceScene)
                BuildGarageScene(volumeProfile);
                BuildRaceScene(volumeProfile);

                // 4. Register scenes in EditorBuildSettings (GarageScene is entry scene index 0)
                EditorBuildSettings.scenes = new[]
                {
                    new EditorBuildSettingsScene(GarageScenePath, true),
                    new EditorBuildSettingsScene(RaceScenePath, true)
                };

                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();

                // 5. Build directly installable APK (not AAB)
                string outputDir = Path.GetDirectoryName(ApkOutputPath);
                if (!string.IsNullOrEmpty(outputDir) && !Directory.Exists(outputDir))
                {
                    Directory.CreateDirectory(outputDir);
                }

                EditorUserBuildSettings.buildAppBundle = false;
                EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);

                var buildOptions = new BuildPlayerOptions
                {
                    scenes = new[] { GarageScenePath, RaceScenePath },
                    locationPathName = ApkOutputPath,
                    target = BuildTarget.Android,
                    options = BuildOptions.None
                };

                Debug.Log($"[Rally Zhiyan] Building Android APK -> {ApkOutputPath}");
                BuildReport report = BuildPipeline.BuildPlayer(buildOptions);
                BuildSummary summary = report.summary;

                if (summary.result == BuildResult.Succeeded)
                {
                    Debug.Log($"[Rally Zhiyan] BUILD SUCCEEDED! Output: {ApkOutputPath} ({summary.totalSize / (1024f * 1024f):0.00} MB) in {summary.totalTime.TotalSeconds:0.0}s");
                    return;
                }

                string errorMsg = $"[Rally Zhiyan] BUILD FAILED: result={summary.result}, errors={summary.totalErrors}, warnings={summary.totalWarnings}";
                Debug.LogError(errorMsg);
                if (Application.isBatchMode)
                {
                    EditorApplication.Exit(1);
                }
                throw new Exception(errorMsg);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[Rally Zhiyan] Headless setup/build exception: {ex}");
                if (Application.isBatchMode)
                {
                    EditorApplication.Exit(1);
                }
                throw;
            }
        }

        private static void EnsureFolder(string assetPath)
        {
            if (AssetDatabase.IsValidFolder(assetPath)) return;
            string[] parts = assetPath.Split('/');
            string current = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = current + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next))
                {
                    AssetDatabase.CreateFolder(current, parts[i]);
                }
                current = next;
            }
        }

        private static UniversalRenderPipelineAsset CreateOrLoadUrpAsset()
        {
            var existingUrp = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(UrpAssetPath);
            if (existingUrp != null)
            {
                return existingUrp;
            }

            var rendererData = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(RendererDataPath);
            if (rendererData == null)
            {
                rendererData = ScriptableObject.CreateInstance<UniversalRendererData>();
                AssetDatabase.CreateAsset(rendererData, RendererDataPath);
            }

            var urpAsset = UniversalRenderPipelineAsset.Create(rendererData);
            urpAsset.supportsHDR = true;
            urpAsset.shadowDistance = 85f;
            urpAsset.shadowCascadeCount = 2;
            var urpSo = new SerializedObject(urpAsset);
            var shadowResProp = urpSo.FindProperty("m_MainLightShadowmapResolution");
            if (shadowResProp != null)
            {
                shadowResProp.intValue = 2048;
                urpSo.ApplyModifiedPropertiesWithoutUndo();
            }
            urpAsset.msaaSampleCount = 2;
            AssetDatabase.CreateAsset(urpAsset, UrpAssetPath);
            AssetDatabase.SaveAssets();
            Debug.Log($"[Rally Zhiyan] Created URP asset at {UrpAssetPath}");
            return urpAsset;
        }

        private static void AssignRenderPipeline(UniversalRenderPipelineAsset urpAsset)
        {
            GraphicsSettings.renderPipelineAsset = urpAsset;
            QualitySettings.renderPipeline = urpAsset;

            int levelCount = QualitySettings.names != null ? QualitySettings.names.Length : 0;
            int prevLevel = QualitySettings.GetQualityLevel();
            for (int i = 0; i < levelCount; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.renderPipeline = urpAsset;
            }
            if (levelCount > 0)
            {
                QualitySettings.SetQualityLevel(Mathf.Clamp(prevLevel, 0, levelCount - 1), false);
            }
            Debug.Log("[Rally Zhiyan] Assigned URP asset to GraphicsSettings and QualitySettings.");
        }

        private static VolumeProfile CreateOrLoadVolumeProfile()
        {
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(VolumeProfilePath);
            if (profile != null) return profile;

            profile = ScriptableObject.CreateInstance<VolumeProfile>();

            var tonemapping = profile.Add<Tonemapping>(true);
            tonemapping.active = true;
            tonemapping.mode.Override(TonemappingMode.ACES);

            var bloom = profile.Add<Bloom>(true);
            bloom.active = true;
            bloom.threshold.Override(1.15f);
            bloom.intensity.Override(0.65f);

            var motionBlur = profile.Add<MotionBlur>(true);
            motionBlur.active = true;
            motionBlur.intensity.Override(0.25f);

            AssetDatabase.CreateAsset(profile, VolumeProfilePath);
            AssetDatabase.SaveAssets();
            Debug.Log($"[Rally Zhiyan] Created VolumeProfile with ACES/Bloom/MotionBlur at {VolumeProfilePath}");
            return profile;
        }

        private static void ApplyAndroidAppIcon()
        {
            if (!File.Exists(AppIconPath))
            {
                Debug.LogWarning($"[Rally Zhiyan] App icon not found at {AppIconPath}; skipping icon assignment.");
                return;
            }

            var importer = AssetImporter.GetAtPath(AppIconPath) as TextureImporter;
            if (importer != null)
            {
                bool dirty = false;
                if (importer.textureType != TextureImporterType.Default) { importer.textureType = TextureImporterType.Default; dirty = true; }
                if (!importer.isReadable) { importer.isReadable = true; dirty = true; }
                if (importer.mipmapEnabled) { importer.mipmapEnabled = false; dirty = true; }
                if (dirty) importer.SaveAndReimport();
            }

            var iconTex = AssetDatabase.LoadAssetAtPath<Texture2D>(AppIconPath);
            if (iconTex == null)
            {
                Debug.LogWarning($"[Rally Zhiyan] Could not load Texture2D at {AppIconPath}.");
                return;
            }

            int[] sizes = PlayerSettings.GetIconSizesForTargetGroup(BuildTargetGroup.Android);
            if (sizes != null && sizes.Length > 0)
            {
                var icons = new Texture2D[sizes.Length];
                for (int i = 0; i < icons.Length; i++) icons[i] = iconTex;
                PlayerSettings.SetIconsForTargetGroup(BuildTargetGroup.Android, icons);
                Debug.Log($"[Rally Zhiyan] Assigned Android app icon ({sizes.Length} slots) from {AppIconPath}");
            }
        }

        private static void BuildGarageScene(VolumeProfile volumeProfile)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Lighting & Sky
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.28f, 0.34f, 0.44f);
            RenderSettings.ambientEquatorColor = new Color(0.18f, 0.20f, 0.24f);
            RenderSettings.ambientGroundColor = new Color(0.08f, 0.09f, 0.11f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.06f, 0.08f, 0.13f);
            RenderSettings.fogDensity = 0.018f;

            var sunGo = new GameObject("Directional Light");
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1.0f, 0.94f, 0.86f);
            sun.intensity = 1.4f;
            sun.shadows = LightShadows.Soft;
            sunGo.transform.rotation = Quaternion.Euler(42f, -38f, 0f);

            var volumeGo = CreateGlobalVolume(volumeProfile);
            var volume = volumeGo.GetComponent<Volume>();

            // Persistent Core Managers
            var managersGo = new GameObject("RallyZhiyanManagers");
            managersGo.AddComponent<GameManager>();
            var settingsMgr = managersGo.AddComponent<SettingsManager>();
            settingsMgr.globalVolume = volume;

            // Showroom Floor & Podium
            var floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
            floor.name = "ShowroomFloor";
            floor.transform.localScale = new Vector3(4f, 1f, 4f);
            ApplyUrpMaterial(floor.GetComponent<Renderer>(), new Color(0.10f, 0.12f, 0.16f), 0.72f, 0.35f);

            // 3D Turntable + Real GLB Model
            var turntable = new GameObject("CarTurntable");
            turntable.transform.position = Vector3.zero;
            var carModel = InstantiateModelOrFallback(PrideGlbPath, "Pride131_ShowroomModel", turntable.transform, new Color(0.36f, 0.045f, 0.085f));
            var customizer = turntable.AddComponent<CarCustomizer>();
            customizer.bodyRenderer = FindFirstMeshRenderer(carModel);

            // Garage Camera
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.05f, 0.07f, 0.12f);
            cam.fieldOfView = 45f;
            camGo.transform.position = new Vector3(0f, 2.2f, -6.2f);
            camGo.transform.LookAt(new Vector3(0f, 0.8f, 0f));
            camGo.AddComponent<AudioListener>();

            // Mobile UI Canvas (1280x720 ScaleWithScreenSize)
            CreateEventSystem();
            var canvasGo = CreateMobileCanvas("GarageCanvas");
            var garageCtrl = canvasGo.AddComponent<GarageMenuController>();
            garageCtrl.carTurntable = turntable.transform;

            garageCtrl.tomansText = CreateTmpText("TomansText", canvasGo.transform, "25M T", 28,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(160f, -42f), new Vector2(260f, 52f), TextAlignmentOptions.Left);
            garageCtrl.xpText = CreateTmpText("XPText", canvasGo.transform, "XP: 0", 24,
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-140f, -42f), new Vector2(220f, 52f), TextAlignmentOptions.Right);

            garageCtrl.carNameText = CreateTmpText("CarNameText", canvasGo.transform, "Pride 131", 34,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -92f), new Vector2(680f, 56f), TextAlignmentOptions.Center);
            garageCtrl.carPriceOrStatusText = CreateTmpText("CarStatusText", canvasGo.transform, "UNLOCKED", 24,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 140f), new Vector2(400f, 44f), TextAlignmentOptions.Center);

            var buyBtn = CreateButton("BuyButton", canvasGo.transform, "BUY CAR", new Color(0.92f, 0.56f, 0.08f),
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 70f), new Vector2(240f, 64f));
            UnityEventTools.AddPersistentListener(buyBtn.onClick, garageCtrl.OnClickBuySelectedCar);
            garageCtrl.buyButton = buyBtn.gameObject;

            var playBtn = CreateButton("PlaySingleButton", canvasGo.transform, "DRIVE HIGHWAY", new Color(0.14f, 0.72f, 0.34f),
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-145f, 70f), new Vector2(260f, 64f));
            UnityEventTools.AddPersistentListener(playBtn.onClick, garageCtrl.OnClickPlaySinglePlayer);
            garageCtrl.playButton = playBtn.gameObject;

            var splitBtn = CreateButton("PlaySplitButton", canvasGo.transform, "2P SPLIT SCREEN", new Color(0.18f, 0.45f, 0.88f),
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(145f, 70f), new Vector2(260f, 64f));
            UnityEventTools.AddPersistentListener(splitBtn.onClick, garageCtrl.OnClickPlaySplitScreen);

            EditorSceneManager.SaveScene(scene, GarageScenePath);
            Debug.Log($"[Rally Zhiyan] Saved {GarageScenePath}");
        }

        private static void BuildRaceScene(VolumeProfile volumeProfile)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Lighting & Atmosphere
            var sunGo = new GameObject("DirectionalSun");
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(0.96f, 0.97f, 1.0f);
            sun.intensity = 1.25f;
            sun.shadows = LightShadows.Soft;
            sunGo.transform.rotation = Quaternion.Euler(48f, -25f, 0f);

            var volumeGo = CreateGlobalVolume(volumeProfile);
            var volume = volumeGo.GetComponent<Volume>();

            // Ensure Managers exist if RaceScene is launched directly in Editor
            var managersGo = new GameObject("RaceManagers");
            managersGo.AddComponent<GameManager>();
            var settingsMgr = managersGo.AddComponent<SettingsManager>();
            settingsMgr.globalVolume = volume;

            // Player 1 Car
            var p1Car = CreateRaceCar("Player1Car", PrideGlbPath, new Vector3(2.0f, 0.5f, 0f), 0, 2,
                new Color(0.36f, 0.045f, 0.085f), out Camera p1Cam);
            p1Cam.gameObject.AddComponent<AudioListener>();
            p1Cam.tag = "MainCamera";

            // Player 2 Car (Split-Screen)
            var p2Car = CreateRaceCar("Player2Car", SupercarGlbPath, new Vector3(-2.0f, 0.5f, 0f), 1, 8,
                new Color(0.94f, 0.34f, 0.03f), out Camera p2Cam);

            // Procedural 4-Lane Highway Generator
            var highwayGo = new GameObject("ProceduralHighwayGenerator");
            var highwayGen = highwayGo.AddComponent<ProceduralHighwayGenerator>();
            highwayGen.modularHighwayTilePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(HighwayGlbPath);
            highwayGen.playerTransform = p1Car.transform;
            highwayGen.directionalSun = sun;

            // Fallback flat road deck so player never falls even if GLB lacks MeshCollider
            var safetyFloor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            safetyFloor.name = "SafetyRoadCollider";
            safetyFloor.transform.position = new Vector3(0f, -0.5f, 1000f);
            safetyFloor.transform.localScale = new Vector3(22f, 1f, 3000f);
            var sfRenderer = safetyFloor.GetComponent<MeshRenderer>();
            if (highwayGen.modularHighwayTilePrefab != null && sfRenderer != null)
            {
                sfRenderer.enabled = false;
            }
            else
            {
                ApplyUrpMaterial(sfRenderer, new Color(0.18f, 0.19f, 0.22f), 0.35f, 0.0f);
            }

            // Traffic Manager
            var trafficGo = new GameObject("TrafficManager");
            var trafficMgr = trafficGo.AddComponent<TrafficManager>();
            trafficMgr.playerTransform = p1Car.transform;
            var prideAsset = AssetDatabase.LoadAssetAtPath<GameObject>(PrideGlbPath);
            var supercarAsset = AssetDatabase.LoadAssetAtPath<GameObject>(SupercarGlbPath);
            if (prideAsset != null && supercarAsset != null)
                trafficMgr.trafficCarPrefabs = new[] { prideAsset, supercarAsset };
            else if (prideAsset != null)
                trafficMgr.trafficCarPrefabs = new[] { prideAsset };
            else if (supercarAsset != null)
                trafficMgr.trafficCarPrefabs = new[] { supercarAsset };

            // Mobile HUD Canvas
            CreateEventSystem();
            var canvasGo = CreateMobileCanvas("RaceHUDCanvas");

            var hud = canvasGo.AddComponent<AnalogSpeedometerHUD>();
            hud.targetCar = p1Car;
            hud.digitalSpeedText = CreateTmpText("DigitalSpeedText", canvasGo.transform, "0", 48,
                new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-120f, 105f), new Vector2(180f, 64f), TextAlignmentOptions.Center);
            hud.gearText = CreateTmpText("GearText", canvasGo.transform, "G1", 26,
                new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-120f, 52f), new Vector2(120f, 40f), TextAlignmentOptions.Center);
            hud.distanceText = CreateTmpText("DistanceText", canvasGo.transform, "0 m", 28,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(140f, -40f), new Vector2(240f, 46f), TextAlignmentOptions.Left);
            hud.timerText = CreateTmpText("TimerText", canvasGo.transform, "00:00", 28,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -40f), new Vector2(180f, 46f), TextAlignmentOptions.Center);

            var winnerText = CreateTmpText("WinnerBannerText", canvasGo.transform, "", 42,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(680f, 90f), TextAlignmentOptions.Center);
            winnerText.gameObject.SetActive(false);

            // Split-Screen Manager
            var splitGo = new GameObject("SplitScreenManager");
            var splitMgr = splitGo.AddComponent<SplitScreenManager>();
            splitMgr.player1Camera = p1Cam;
            splitMgr.player2Camera = p2Cam;
            splitMgr.player1Car = p1Car;
            splitMgr.player2Car = p2Car;
            splitMgr.winnerBannerText = winnerText;

            // Back to Garage button
            var backBtn = CreateButton("GarageButton", canvasGo.transform, "GARAGE", new Color(0.22f, 0.26f, 0.36f),
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-105f, -42f), new Vector2(160f, 52f));
            var gm = managersGo.GetComponent<GameManager>();
            UnityEventTools.AddPersistentListener(backBtn.onClick, gm.ReturnToGarage);

            EditorSceneManager.SaveScene(scene, RaceScenePath);
            Debug.Log($"[Rally Zhiyan] Saved {RaceScenePath}");
        }

        private static CarController CreateRaceCar(string name, string glbPath, Vector3 spawnPos, int playerIndex, int specIndex, Color fallbackColor, out Camera followCam)
        {
            var carGo = new GameObject(name);
            carGo.transform.position = spawnPos;

            var rb = carGo.AddComponent<Rigidbody>();
            rb.mass = 1200f;
            rb.interpolation = RigidbodyInterpolation.Interpolate;

            var col = carGo.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.65f, 0f);
            col.size = new Vector3(1.85f, 1.3f, 4.2f);

            carGo.AddComponent<AudioSource>();
            carGo.AddComponent<ProceduralEngineAudio>();

            var model = InstantiateModelOrFallback(glbPath, name + "_Model", carGo.transform, fallbackColor);

            var controller = carGo.AddComponent<CarController>();
            controller.playerIndex = playerIndex;
            controller.carSpecIndex = specIndex;
            controller.wheelFL = FindChildContaining(model.transform, "FL");
            controller.wheelFR = FindChildContaining(model.transform, "FR");
            controller.wheelRL = FindChildContaining(model.transform, "RL");
            controller.wheelRR = FindChildContaining(model.transform, "RR");

            var customizer = carGo.AddComponent<CarCustomizer>();
            customizer.bodyRenderer = FindFirstMeshRenderer(model);

            var camGo = new GameObject(name + "_FollowCamera");
            camGo.transform.SetParent(carGo.transform, false);
            camGo.transform.localPosition = new Vector3(0f, 3.1f, -7.2f);
            camGo.transform.localRotation = Quaternion.Euler(14f, 0f, 0f);
            followCam = camGo.AddComponent<Camera>();
            followCam.fieldOfView = 62f;
            followCam.farClipPlane = 500f;
            controller.followCamera = followCam;

            return controller;
        }

        private static GameObject InstantiateModelOrFallback(string glbPath, string name, Transform parent, Color fallbackColor)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(glbPath);
            if (prefab != null)
            {
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
                if (inst != null)
                {
                    inst.name = name;
                    inst.transform.localPosition = Vector3.zero;
                    inst.transform.localRotation = Quaternion.identity;
                    Debug.Log($"[Rally Zhiyan] Wired real GLB model: {glbPath}");
                    return inst;
                }
            }

            Debug.LogWarning($"[Rally Zhiyan] GLB prefab not directly loadable at {glbPath}; creating clean placeholder mesh so scene remains playable.");
            var fallback = GameObject.CreatePrimitive(PrimitiveType.Cube);
            fallback.name = name;
            fallback.transform.SetParent(parent, false);
            fallback.transform.localPosition = new Vector3(0f, 0.7f, 0f);
            fallback.transform.localScale = new Vector3(1.8f, 1.1f, 4.0f);
            var c = fallback.GetComponent<Collider>();
            if (c != null) UnityEngine.Object.DestroyImmediate(c);
            ApplyUrpMaterial(fallback.GetComponent<Renderer>(), fallbackColor, 0.85f, 0.25f);
            return fallback;
        }

        private static Transform FindChildContaining(Transform root, string token)
        {
            if (root == null) return null;
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
            {
                if (t.name.IndexOf(token, StringComparison.OrdinalIgnoreCase) >= 0 &&
                    t.name.IndexOf("wheel", StringComparison.OrdinalIgnoreCase) >= 0)
                    return t;
            }
            return null;
        }

        private static Renderer FindFirstMeshRenderer(GameObject go)
        {
            return go != null ? go.GetComponentInChildren<MeshRenderer>(true) : null;
        }

        private static GameObject CreateGlobalVolume(VolumeProfile profile)
        {
            var go = new GameObject("GlobalVolume");
            var vol = go.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.priority = 1f;
            vol.sharedProfile = profile;
            return go;
        }

        private static void ApplyUrpMaterial(Renderer renderer, Color color, float smoothness, float metallic)
        {
            if (renderer == null) return;
            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var mat = new Material(shader);
            mat.SetColor("_BaseColor", color);
            mat.SetFloat("_Smoothness", smoothness);
            mat.SetFloat("_Metallic", metallic);
            renderer.sharedMaterial = mat;
        }

        private static void CreateEventSystem()
        {
            var es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<StandaloneInputModule>();
        }

        private static GameObject CreateMobileCanvas(string name)
        {
            var canvasGo = new GameObject(name);
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();
            return canvasGo;
        }

        private static TextMeshProUGUI CreateTmpText(string name, Transform parent, string text, int fontSize,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPos, Vector2 size, TextAlignmentOptions align)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;
            var tmp = go.AddComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.color = Color.white;
            tmp.alignment = align;
            return tmp;
        }

        private static Button CreateButton(string name, Transform parent, string label, Color bgColor,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPos, Vector2 size)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;
            var img = go.AddComponent<Image>();
            img.color = bgColor;
            var btn = go.AddComponent<Button>();
            CreateTmpText(name + "_Label", go.transform, label, 22,
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, TextAlignmentOptions.Center);
            return btn;
        }
    }
}
#endif
