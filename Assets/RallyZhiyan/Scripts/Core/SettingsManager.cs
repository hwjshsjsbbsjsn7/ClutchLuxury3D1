using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace RallyZhiyan.Core
{
    public class SettingsManager : MonoBehaviour
    {
        public static SettingsManager Instance { get; private set; }

        [Header("Post-Processing Volume (URP)")]
        public Volume globalVolume;

        public bool SoundEnabled { get; private set; } = true;
        public bool VibrationEnabled { get; private set; } = true;
        public bool HighQualityEnabled { get; private set; } = true;
        public bool ShadowsEnabled { get; private set; } = true;
        public bool ReflectionsEnabled { get; private set; } = true;
        public bool FogEnabled { get; private set; } = true;
        public bool MotionBlurEnabled { get; private set; } = true;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            LoadSettings();
            ApplyAll();
        }

        public void LoadSettings()
        {
            SoundEnabled = PlayerPrefs.GetInt("SET_SOUND", 1) == 1;
            VibrationEnabled = PlayerPrefs.GetInt("SET_VIB", 1) == 1;
            HighQualityEnabled = PlayerPrefs.GetInt("SET_HQ", 1) == 1;
            ShadowsEnabled = PlayerPrefs.GetInt("SET_SHADOWS", 1) == 1;
            ReflectionsEnabled = PlayerPrefs.GetInt("SET_REFL", 1) == 1;
            FogEnabled = PlayerPrefs.GetInt("SET_FOG", 1) == 1;
            MotionBlurEnabled = PlayerPrefs.GetInt("SET_MBLUR", 1) == 1;
        }

        public void SetSound(bool on) { SoundEnabled = on; PlayerPrefs.SetInt("SET_SOUND", on ? 1 : 0); ApplyAll(); }
        public void SetVibration(bool on) { VibrationEnabled = on; PlayerPrefs.SetInt("SET_VIB", on ? 1 : 0); PlayerPrefs.Save(); }
        public void SetHighQuality(bool on) { HighQualityEnabled = on; PlayerPrefs.SetInt("SET_HQ", on ? 1 : 0); ApplyAll(); }
        public void SetShadows(bool on) { ShadowsEnabled = on; PlayerPrefs.SetInt("SET_SHADOWS", on ? 1 : 0); ApplyAll(); }
        public void SetReflections(bool on) { ReflectionsEnabled = on; PlayerPrefs.SetInt("SET_REFL", on ? 1 : 0); ApplyAll(); }
        public void SetFog(bool on) { FogEnabled = on; PlayerPrefs.SetInt("SET_FOG", on ? 1 : 0); ApplyAll(); }
        public void SetMotionBlur(bool on) { MotionBlurEnabled = on; PlayerPrefs.SetInt("SET_MBLUR", on ? 1 : 0); ApplyAll(); }

        public void TriggerHapticFeedback()
        {
            if (VibrationEnabled)
            {
#if UNITY_ANDROID && !UNITY_EDITOR
                Handheld.Vibrate();
#endif
            }
        }

        public void ApplyAll()
        {
            AudioListener.volume = SoundEnabled ? 1f : 0f;
            QualitySettings.SetQualityLevel(HighQualityEnabled ? 2 : 0, true);
            QualitySettings.shadows = ShadowsEnabled ? UnityEngine.ShadowQuality.All : UnityEngine.ShadowQuality.Disable;
            RenderSettings.fog = FogEnabled;

            if (globalVolume != null && globalVolume.profile != null)
            {
                if (globalVolume.profile.TryGet(out MotionBlur mb))
                    mb.active = MotionBlurEnabled;
                if (globalVolume.profile.TryGet(out Tonemapping tm))
                {
                    tm.active = true;
                    tm.mode.value = TonemappingMode.ACES;
                }
                if (globalVolume.profile.TryGet(out Bloom bloom))
                {
                    bloom.active = HighQualityEnabled;
                    bloom.threshold.value = 1.15f; // Emissive lights & nitro only
                }
            }
            PlayerPrefs.Save();
        }
    }
}
