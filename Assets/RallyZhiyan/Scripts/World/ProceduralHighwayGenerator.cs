using System.Collections.Generic;
using UnityEngine;
using RallyZhiyan.Core;

namespace RallyZhiyan.World
{
    public class ProceduralHighwayGenerator : MonoBehaviour
    {
        [Header("Modular Highway Prefab (Highway4Lane_Modular_MidPoly.glb)")]
        public GameObject modularHighwayTilePrefab;
        public Transform playerTransform;
        public int activeTileCount = 7;
        public float tileLength = 60f;

        [Header("fBm Curve & Hill Modulation")]
        public float curveAmplitude = 4.5f;
        public float hillAmplitude = 1.8f;
        public float fbmFrequency = 0.012f;

        [Header("Theme Lighting & Weather")]
        public Light directionalSun;
        public ParticleSystem snowSprayParticles;

        private readonly Queue<GameObject> _tiles = new Queue<GameObject>();
        private float _nextSpawnZ = -30f;

        private void Start()
        {
            TrackTheme theme = GameManager.Instance != null
                ? (TrackTheme)GameManager.Instance.SaveData.selectedThemeIndex
                : TrackTheme.WinterSnow;

            ApplyThemePreset(theme);

            for (int i = 0; i < activeTileCount; i++)
                SpawnNextTile();
        }

        private void Update()
        {
            if (playerTransform == null || _tiles.Count == 0) return;
            GameObject oldest = _tiles.Peek();
            if (playerTransform.position.z - oldest.transform.position.z > tileLength * 1.5f)
            {
                _tiles.Dequeue();
                Destroy(oldest);
                SpawnNextTile();
            }
        }

        private void SpawnNextTile()
        {
            if (modularHighwayTilePrefab == null) return;
            float fbmX = SampleFbm(_nextSpawnZ * fbmFrequency) * curveAmplitude;
            float fbmY = SampleFbm(_nextSpawnZ * fbmFrequency + 17.3f) * hillAmplitude;
            Vector3 pos = new Vector3(fbmX * 0.15f, Mathf.Max(0f, fbmY * 0.2f), _nextSpawnZ);

            GameObject tile = Instantiate(modularHighwayTilePrefab, pos, Quaternion.identity, transform);
            _tiles.Enqueue(tile);
            _nextSpawnZ += tileLength;
        }

        private float SampleFbm(float t)
        {
            float val = 0f;
            float amp = 0.5f;
            float freq = 1f;
            for (int o = 0; o < 3; o++)
            {
                val += (Mathf.PerlinNoise(t * freq, 0.35f) - 0.5f) * 2f * amp;
                freq *= 2.05f;
                amp *= 0.5f;
            }
            return val;
        }

        public void ApplyThemePreset(TrackTheme theme)
        {
            bool fogOn = SettingsManager.Instance == null || SettingsManager.Instance.FogEnabled;
            RenderSettings.fog = fogOn;
            RenderSettings.fogMode = FogMode.ExponentialSquared;

            if (snowSprayParticles != null)
                snowSprayParticles.gameObject.SetActive(theme == TrackTheme.WinterSnow);

            switch (theme)
            {
                case TrackTheme.WinterSnow:
                    RenderSettings.fogColor = new Color(0.76f, 0.84f, 0.92f);
                    RenderSettings.fogDensity = 0.008f;
                    RenderSettings.ambientLight = new Color(0.55f, 0.62f, 0.72f);
                    if (directionalSun) { directionalSun.color = new Color(0.95f, 0.97f, 1f); directionalSun.intensity = 1.15f; }
                    break;
                case TrackTheme.Desert:
                    RenderSettings.fogColor = new Color(0.92f, 0.78f, 0.58f);
                    RenderSettings.fogDensity = 0.005f;
                    RenderSettings.ambientLight = new Color(0.72f, 0.60f, 0.45f);
                    if (directionalSun) { directionalSun.color = new Color(1f, 0.88f, 0.68f); directionalSun.intensity = 1.35f; }
                    break;
                case TrackTheme.NorthernMountain:
                    RenderSettings.fogColor = new Color(0.62f, 0.70f, 0.68f);
                    RenderSettings.fogDensity = 0.015f; // Foggy mountain cliffs
                    RenderSettings.ambientLight = new Color(0.42f, 0.50f, 0.48f);
                    if (directionalSun) { directionalSun.color = new Color(0.98f, 0.74f, 0.52f); directionalSun.intensity = 0.95f; }
                    break;
                case TrackTheme.Night:
                    RenderSettings.fogColor = new Color(0.04f, 0.06f, 0.12f);
                    RenderSettings.fogDensity = 0.011f;
                    RenderSettings.ambientLight = new Color(0.10f, 0.14f, 0.24f);
                    if (directionalSun) { directionalSun.color = new Color(0.35f, 0.45f, 0.75f); directionalSun.intensity = 0.25f; }
                    break;
            }
        }
    }
}
