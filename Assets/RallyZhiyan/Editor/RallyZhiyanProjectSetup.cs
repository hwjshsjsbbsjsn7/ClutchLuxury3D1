#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace RallyZhiyan.EditorTools
{
    public static class RallyZhiyanProjectSetup
    {
        [MenuItem("Rally Zhiyan/Configure Android Landscape URP Settings")]
        public static void ConfigureAndroidSettings()
        {
            PlayerSettings.productName = "Rally Zhiyan";
            PlayerSettings.companyName = "RallyZhiyanStudio";
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel24;
            PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;

            Debug.Log("[Rally Zhiyan] Android Landscape-only URP settings applied! Import the 3 .glb files from Assets/Models using glTFast.");
        }
    }
}
#endif
