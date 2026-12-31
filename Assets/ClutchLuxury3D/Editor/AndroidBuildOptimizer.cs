#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;

namespace ClutchLuxury3D.EditorTools
{
    /// <summary>
    /// One-click Android ARM64-v8a + Vulkan/OpenGLES3 + ASTC APK/AAB optimizer & builder.
    /// </summary>
    public static class AndroidBuildOptimizer
    {
        [MenuItem("ClutchLuxury3D/Configure Android 60-120 FPS (ARM64 + Vulkan + ASTC)")]
        public static void ConfigureAndroidSettings()
        {
            PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevel34;

            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[]
            {
                GraphicsDeviceType.Vulkan,
                GraphicsDeviceType.OpenGLES3
            });

            EditorUserBuildSettings.androidBuildSubtarget = MobileTextureSubtarget.ASTC;
            PlayerSettings.stripEngineCode = true;
            PlayerSettings.gcIncremental = true;

            Debug.Log("[ClutchLuxury3D] Android ARM64 + Vulkan + ASTC + Incremental GC configured successfully.");
        }

        [MenuItem("ClutchLuxury3D/Build Optimized Android APK")]
        public static void BuildOptimizedApk()
        {
            ConfigureAndroidSettings();
            EditorUserBuildSettings.buildAppBundle = false;

            string[] scenes = EditorBuildSettingsScene.GetActiveSceneList(EditorBuildSettings.scenes);
            if (scenes.Length == 0)
            {
                Debug.LogError("[ClutchLuxury3D] Add your MainMenu & City scenes in File -> Build Settings first!");
                return;
            }

            BuildPlayerOptions opts = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = "Builds/Android/ClutchLuxury3D_ARM64_Vulkan.apk",
                target = BuildTarget.Android,
                options = BuildOptions.CompressWithLz4HC
            };

            BuildReport report = BuildPipeline.BuildPlayer(opts);
            Debug.Log($"[ClutchLuxury3D] APK Build Result: {report.summary.result} | Size: {report.summary.totalSize / (1024f * 1024f):0.0} MB");
        }
    }
}
#endif
