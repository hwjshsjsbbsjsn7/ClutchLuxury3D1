using UnityEngine;

namespace ClutchLuxury3D.Environment
{
    public enum WeatherPreset { GoldenSunset, NeonNight, SunnyDay, RainyNight }

    /// <summary>
    /// Controls dynamic Day/Sunset/Night/Rain lighting, fog, rain VFX,
    /// and global _RoadWetness shader property for planar wet-asphalt reflections.
    /// </summary>
    public class DynamicWeatherController : MonoBehaviour
    {
        [SerializeField] private Light directionalSun;
        [SerializeField] private ParticleSystem rainParticleSystem;

        public WeatherPreset CurrentWeather { get; private set; } = WeatherPreset.GoldenSunset;

        private static readonly int RoadWetnessId = Shader.PropertyToID("_RoadWetness");

        private void Start()
        {
            ApplyWeather(CurrentWeather);
        }

        public void CycleNextWeather()
        {
            int next = ((int)CurrentWeather + 1) % 4;
            ApplyWeather((WeatherPreset)next);
        }

        public void ApplyWeather(WeatherPreset preset)
        {
            CurrentWeather = preset;
            RenderSettings.fog = true;

            switch (preset)
            {
                case WeatherPreset.GoldenSunset:
                    SetLighting(new Color(1f, 0.64f, 0.36f), 1.9f, new Color(0.22f, 0.14f, 0.24f), 0.0045f, 0.15f, false);
                    break;
                case WeatherPreset.NeonNight:
                    SetLighting(new Color(0.32f, 0.48f, 0.95f), 0.55f, new Color(0.03f, 0.05f, 0.12f), 0.0065f, 0.65f, false);
                    break;
                case WeatherPreset.SunnyDay:
                    SetLighting(new Color(1f, 0.96f, 0.88f), 2.2f, new Color(0.58f, 0.78f, 0.94f), 0.0025f, 0.0f, false);
                    break;
                case WeatherPreset.RainyNight:
                    SetLighting(new Color(0.45f, 0.62f, 0.85f), 0.65f, new Color(0.04f, 0.08f, 0.15f), 0.009f, 1.0f, true);
                    break;
            }
        }

        private void SetLighting(Color sunColor, float intensity, Color fogColor, float fogDensity, float wetness, bool rain)
        {
            if (directionalSun != null)
            {
                directionalSun.color = sunColor;
                directionalSun.intensity = intensity;
            }
            RenderSettings.fogColor = fogColor;
            RenderSettings.fogDensity = fogDensity;
            Shader.SetGlobalFloat(RoadWetnessId, wetness);

            if (rainParticleSystem != null)
            {
                if (rain && !rainParticleSystem.isPlaying) rainParticleSystem.Play();
                else if (!rain && rainParticleSystem.isPlaying) rainParticleSystem.Stop();
            }
        }
    }
}
