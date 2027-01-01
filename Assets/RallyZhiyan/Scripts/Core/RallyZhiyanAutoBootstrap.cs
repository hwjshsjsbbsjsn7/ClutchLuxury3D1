using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace RallyZhiyan.Core
{
    public class RallyZhiyanAutoBootstrap : MonoBehaviour
    {
        private static RallyZhiyanAutoBootstrap _instance;

        private enum Mode { Garage, Drive }
        private enum CarKind { Pride131, LamborghiniV12 }

        private Mode _mode = Mode.Garage;
        private CarKind _carKind = CarKind.Pride131;

        private Camera _cam;
        private Transform _carRoot;
        private Transform _carBodyPivot;
        private readonly List<Transform> _wheels = new List<Transform>();
        private readonly List<Renderer> _paintRenderers = new List<Renderer>();
        private readonly List<Transform> _roadChunks = new List<Transform>();
        private readonly List<TrafficItem> _traffic = new List<TrafficItem>();

        private Shader _cachedShader;
        private float _orbitAngle = 32f;
        private float _rideHeight = 0.0f;
        private int _paintIndex = 0;

        // Driving physics
        private float _speedMs = 0f;
        private float _carX = 2.0f;
        private float _carZ = 0f;
        private float _wheelSpin = 0f;
        private float _nitro = 1f;
        private bool _nitroActive = false;
        private float _distanceMeters = 0f;
        private long _tomans = 25000000L;
        private float _hitFlash = 0f;

        // UI scaling (virtual 1280x720)
        private const float VW = 1280f;
        private const float VH = 720f;
        private float _scaleX = 1f;
        private float _scaleY = 1f;

        // Multi-touch controls
        private bool _btnLeft;
        private bool _btnRight;
        private bool _btnGas;
        private bool _btnBrake;
        private bool _btnNitro;

        private static readonly Color[] PaintColors =
        {
            new Color(0.42f, 0.06f, 0.11f), // Dark Burgundy (Pride 131 default)
            new Color(0.95f, 0.36f, 0.04f), // Lamborghini Orange
            new Color(0.08f, 0.20f, 0.45f), // Midnight Blue
            new Color(0.92f, 0.94f, 0.97f), // Pearl White
            new Color(0.10f, 0.56f, 0.32f), // Emerald Green
            new Color(0.12f, 0.13f, 0.16f)  // Matte Graphite
        };

        private static readonly float[] LaneX = { -6.0f, -2.0f, 2.0f, 6.0f };
        private const float CHUNK_LEN = 60f;
        private const int CHUNK_COUNT = 8;

        private class TrafficItem
        {
            public Transform transform;
            public float speedMs;
            public bool oncoming;
            public int lane;
        }

        // [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Init()
        {
            if (_instance != null) return;
            var go = new GameObject("RallyZhiyanAutoBootstrap");
            DontDestroyOnLoad(go);
            _instance = go.AddComponent<RallyZhiyanAutoBootstrap>();
        }

        private void Awake()
        {
            Screen.fullScreen = true;
            Screen.autorotateToPortrait = false;
            Screen.autorotateToPortraitUpsideDown = false;
            Screen.autorotateToLandscapeLeft = true;
            Screen.autorotateToLandscapeRight = true;
            Screen.orientation = ScreenOrientation.LandscapeLeft;
            Application.targetFrameRate = 60;

            _cachedShader = Shader.Find("Universal Render Pipeline/Lit")
                         ?? Shader.Find("Standard")
                         ?? Shader.Find("Mobile/Diffuse")
                         ?? Shader.Find("Unlit/Color");

            SetupCameraAndLighting();
            BuildEnvironment();
            RebuildCar(_carKind);
            SpawnInitialTraffic();
        }

        private Material MakeMat(Color color, float smoothness = 0.35f, float metallic = 0.0f)
        {
            var mat = new Material(_cachedShader != null ? _cachedShader : Shader.Find("Unlit/Color"));
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
            mat.color = color;
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", smoothness);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
            return mat;
        }

        private Material MakeEmissiveMat(Color color)
        {
            var mat = MakeMat(color, 0.9f, 0.0f);
            if (mat.HasProperty("_EmissionColor"))
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", color * 1.8f);
            }
            return mat;
        }

        private GameObject AddBox(Transform parent, string name, Vector3 pos, Vector3 scale, Material mat, Vector3 euler = default)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(euler);
            go.transform.localScale = scale;
            var col = go.GetComponent<Collider>();
            if (col != null) Destroy(col);
            var r = go.GetComponent<Renderer>();
            if (r != null) r.sharedMaterial = mat;
            return go;
        }

        private GameObject AddCyl(Transform parent, string name, Vector3 pos, Vector3 scale, Material mat, Vector3 euler = default)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(euler);
            go.transform.localScale = scale;
            var col = go.GetComponent<Collider>();
            if (col != null) Destroy(col);
            var r = go.GetComponent<Renderer>();
            if (r != null) r.sharedMaterial = mat;
            return go;
        }

        private void SetupCameraAndLighting()
        {
            _cam = Camera.main;
            if (_cam == null)
            {
                var camGo = new GameObject("Main Camera");
                camGo.tag = "MainCamera";
                _cam = camGo.AddComponent<Camera>();
                if (FindObjectOfType<AudioListener>() == null)
                    camGo.AddComponent<AudioListener>();
            }
            _cam.clearFlags = CameraClearFlags.SolidColor;
            _cam.backgroundColor = new Color(0.46f, 0.70f, 0.92f); // Bright sky blue, never black
            _cam.nearClipPlane = 0.2f;
            _cam.farClipPlane = 500f;
            _cam.fieldOfView = 60f;

            // Remove duplicate directional lights only? Better: add our own key + fill if none exist
            var keyGo = new GameObject("RZ_KeySunLight");
            var key = keyGo.AddComponent<Light>();
            key.type = LightType.Directional;
            key.color = new Color(1.0f, 0.96f, 0.88f);
            key.intensity = 1.35f;
            key.shadows = LightShadows.Soft;
            keyGo.transform.rotation = Quaternion.Euler(42f, -35f, 0f);

            var fillGo = new GameObject("RZ_FillLight");
            var fill = fillGo.AddComponent<Light>();
            fill.type = LightType.Directional;
            fill.color = new Color(0.70f, 0.84f, 1.0f);
            fill.intensity = 0.55f;
            fill.shadows = LightShadows.None;
            fillGo.transform.rotation = Quaternion.Euler(28f, 145f, 0f);

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.62f, 0.78f, 0.96f);
            RenderSettings.ambientEquatorColor = new Color(0.55f, 0.60f, 0.66f);
            RenderSettings.ambientGroundColor = new Color(0.28f, 0.34f, 0.26f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.68f, 0.82f, 0.94f);
            RenderSettings.fogDensity = 0.0042f;
        }

        private void BuildEnvironment()
        {
            var envRoot = new GameObject("RZ_Environment").transform;
            var matAsphalt = MakeMat(new Color(0.14f, 0.15f, 0.17f), 0.22f);
            var matYellow = MakeMat(new Color(0.95f, 0.78f, 0.12f), 0.3f);
            var matWhite = MakeMat(new Color(0.92f, 0.93f, 0.95f), 0.3f);
            var matCurb = MakeMat(new Color(0.62f, 0.64f, 0.66f), 0.25f);
            var matRail = MakeMat(new Color(0.74f, 0.77f, 0.82f), 0.55f, 0.5f);
            var matGrass = MakeMat(new Color(0.24f, 0.48f, 0.22f), 0.15f);
            var matTrunk = MakeMat(new Color(0.36f, 0.24f, 0.15f), 0.1f);
            var matLeafA = MakeMat(new Color(0.18f, 0.46f, 0.16f), 0.18f);
            var matLeafB = MakeMat(new Color(0.24f, 0.56f, 0.20f), 0.18f);
            var matHill = MakeMat(new Color(0.34f, 0.50f, 0.46f), 0.1f);

            for (int i = 0; i < CHUNK_COUNT; i++)
            {
                var chunk = new GameObject($"RoadChunk_{i}").transform;
                chunk.SetParent(envRoot, false);
                chunk.localPosition = new Vector3(0f, 0f, (i - 1) * CHUNK_LEN);

                // Wide ground grass
                AddBox(chunk, "Grass", new Vector3(0f, -0.14f, CHUNK_LEN * 0.5f), new Vector3(160f, 0.2f, CHUNK_LEN + 0.5f), matGrass);
                // 4-lane asphalt highway
                AddBox(chunk, "Asphalt", new Vector3(0f, -0.05f, CHUNK_LEN * 0.5f), new Vector3(16.4f, 0.1f, CHUNK_LEN + 0.2f), matAsphalt);

                // Double yellow center line
                AddBox(chunk, "CenterLineL", new Vector3(-0.18f, 0.01f, CHUNK_LEN * 0.5f), new Vector3(0.14f, 0.02f, CHUNK_LEN), matYellow);
                AddBox(chunk, "CenterLineR", new Vector3(0.18f, 0.01f, CHUNK_LEN * 0.5f), new Vector3(0.14f, 0.02f, CHUNK_LEN), matYellow);

                // Dashed white lane dividers
                for (float z = 3f; z < CHUNK_LEN; z += 8f)
                {
                    AddBox(chunk, "DashL", new Vector3(-4.0f, 0.01f, z), new Vector3(0.14f, 0.02f, 3.6f), matWhite);
                    AddBox(chunk, "DashR", new Vector3(4.0f, 0.01f, z), new Vector3(0.14f, 0.02f, 3.6f), matWhite);
                }

                // Curbs & guardrails
                AddBox(chunk, "CurbL", new Vector3(-8.4f, 0.09f, CHUNK_LEN * 0.5f), new Vector3(0.55f, 0.22f, CHUNK_LEN), matCurb);
                AddBox(chunk, "CurbR", new Vector3(8.4f, 0.09f, CHUNK_LEN * 0.5f), new Vector3(0.55f, 0.22f, CHUNK_LEN), matCurb);
                AddBox(chunk, "RailL", new Vector3(-8.9f, 0.65f, CHUNK_LEN * 0.5f), new Vector3(0.16f, 0.28f, CHUNK_LEN), matRail);
                AddBox(chunk, "RailR", new Vector3(8.9f, 0.65f, CHUNK_LEN * 0.5f), new Vector3(0.16f, 0.28f, CHUNK_LEN), matRail);

                for (float z = 4f; z < CHUNK_LEN; z += 10f)
                {
                    AddBox(chunk, "PostL", new Vector3(-8.9f, 0.35f, z), new Vector3(0.12f, 0.7f, 0.12f), matRail);
                    AddBox(chunk, "PostR", new Vector3(8.9f, 0.35f, z), new Vector3(0.12f, 0.7f, 0.12f), matRail);
                }

                // Lush green trees along both sides
                for (float z = 6f; z < CHUNK_LEN; z += 12f)
                {
                    float xOff = ((int)(z + i * 7) % 3) * 1.4f;
                    BuildTree(chunk, new Vector3(-13.5f - xOff, 0f, z), matTrunk, ((i + (int)z) % 2 == 0) ? matLeafA : matLeafB);
                    BuildTree(chunk, new Vector3(13.5f + xOff, 0f, z + 3f), matTrunk, ((i + (int)z) % 2 == 1) ? matLeafA : matLeafB);
                }

                // Distant stylized hills
                AddBox(chunk, "HillL", new Vector3(-56f, 5f, CHUNK_LEN * 0.5f), new Vector3(26f, 12f + (i % 3) * 4f, CHUNK_LEN), matHill);
                AddBox(chunk, "HillR", new Vector3(56f, 5f, CHUNK_LEN * 0.5f), new Vector3(26f, 14f + ((i + 1) % 3) * 4f, CHUNK_LEN), matHill);

                _roadChunks.Add(chunk);
            }
        }

        private void BuildTree(Transform parent, Vector3 pos, Material trunk, Material leaf)
        {
            var t = new GameObject("Tree").transform;
            t.SetParent(parent, false);
            t.localPosition = pos;
            AddCyl(t, "Trunk", new Vector3(0f, 1.5f, 0f), new Vector3(0.55f, 1.5f, 0.55f), trunk);
            AddBox(t, "Canopy1", new Vector3(0f, 3.6f, 0f), new Vector3(2.9f, 2.4f, 2.9f), leaf, new Vector3(0f, 22f, 0f));
            AddBox(t, "Canopy2", new Vector3(0f, 5.1f, 0f), new Vector3(2.0f, 1.8f, 2.0f), leaf, new Vector3(0f, 58f, 0f));
        }

        private void RebuildCar(CarKind kind)
        {
            _carKind = kind;
            if (_carRoot != null) Destroy(_carRoot.gameObject);
            _wheels.Clear();
            _paintRenderers.Clear();

            _carRoot = new GameObject("RZ_PlayerCar").transform;
            _carRoot.position = new Vector3(_carX, 0f, _carZ);

            _carBodyPivot = new GameObject("BodyPivot").transform;
            _carBodyPivot.SetParent(_carRoot, false);
            _carBodyPivot.localPosition = new Vector3(0f, _rideHeight, 0f);

            var bodyMat = MakeMat(PaintColors[_paintIndex], 0.85f, 0.35f);
            var glassMat = MakeMat(new Color(0.10f, 0.16f, 0.24f), 0.95f, 0.4f);
            var darkTrimMat = MakeMat(new Color(0.12f, 0.13f, 0.15f), 0.35f, 0.2f);
            var tireMat = MakeMat(new Color(0.08f, 0.08f, 0.09f), 0.2f);
            var rimMat = MakeMat(kind == CarKind.LamborghiniV12 ? new Color(0.88f, 0.72f, 0.24f) : new Color(0.80f, 0.82f, 0.86f), 0.85f, 0.8f);
            var headMat = MakeEmissiveMat(new Color(1.0f, 0.96f, 0.82f));
            var tailMat = MakeEmissiveMat(new Color(1.0f, 0.10f, 0.10f));

            if (kind == CarKind.Pride131)
            {
                // Boxy classic sedan silhouette
                _paintRenderers.Add(AddBox(_carBodyPivot, "Chassis", new Vector3(0f, 0.62f, 0f), new Vector3(1.74f, 0.56f, 3.92f), bodyMat).GetComponent<Renderer>());
                _paintRenderers.Add(AddBox(_carBodyPivot, "Cabin", new Vector3(0f, 1.14f, -0.18f), new Vector3(1.52f, 0.52f, 1.95f), bodyMat).GetComponent<Renderer>());
                AddBox(_carBodyPivot, "Windshield", new Vector3(0f, 1.13f, 0.74f), new Vector3(1.38f, 0.40f, 0.12f), glassMat, new Vector3(-22f, 0f, 0f));
                AddBox(_carBodyPivot, "RearGlass", new Vector3(0f, 1.13f, -1.10f), new Vector3(1.38f, 0.38f, 0.12f), glassMat, new Vector3(20f, 0f, 0f));
                AddBox(_carBodyPivot, "SideGlassL", new Vector3(-0.77f, 1.14f, -0.18f), new Vector3(0.04f, 0.36f, 1.55f), glassMat);
                AddBox(_carBodyPivot, "SideGlassR", new Vector3(0.77f, 1.14f, -0.18f), new Vector3(0.04f, 0.36f, 1.55f), glassMat);
                AddBox(_carBodyPivot, "BumperF", new Vector3(0f, 0.34f, 1.98f), new Vector3(1.78f, 0.22f, 0.22f), darkTrimMat);
                AddBox(_carBodyPivot, "BumperR", new Vector3(0f, 0.34f, -1.98f), new Vector3(1.78f, 0.22f, 0.22f), darkTrimMat);
                AddBox(_carBodyPivot, "Grille", new Vector3(0f, 0.58f, 1.97f), new Vector3(0.95f, 0.18f, 0.06f), darkTrimMat);
                AddBox(_carBodyPivot, "HeadL", new Vector3(-0.62f, 0.60f, 1.98f), new Vector3(0.32f, 0.16f, 0.06f), headMat);
                AddBox(_carBodyPivot, "HeadR", new Vector3(0.62f, 0.60f, 1.98f), new Vector3(0.32f, 0.16f, 0.06f), headMat);
                AddBox(_carBodyPivot, "TailL", new Vector3(-0.60f, 0.64f, -1.98f), new Vector3(0.36f, 0.16f, 0.06f), tailMat);
                AddBox(_carBodyPivot, "TailR", new Vector3(0.60f, 0.64f, -1.98f), new Vector3(0.36f, 0.16f, 0.06f), tailMat);

                AddWheel(-0.88f, 0.32f, 1.24f, 0.64f, 0.24f, tireMat, rimMat);
                AddWheel(0.88f, 0.32f, 1.24f, 0.64f, 0.24f, tireMat, rimMat);
                AddWheel(-0.88f, 0.32f, -1.24f, 0.64f, 0.24f, tireMat, rimMat);
                AddWheel(0.88f, 0.32f, -1.24f, 0.64f, 0.24f, tireMat, rimMat);
            }
            else
            {
                // Low aerodynamic V12 supercar wedge
                _paintRenderers.Add(AddBox(_carBodyPivot, "MainBody", new Vector3(0f, 0.48f, 0f), new Vector3(2.04f, 0.42f, 4.46f), bodyMat).GetComponent<Renderer>());
                _paintRenderers.Add(AddBox(_carBodyPivot, "FrontSlope", new Vector3(0f, 0.45f, 1.72f), new Vector3(1.94f, 0.28f, 1.15f), bodyMat, new Vector3(10f, 0f, 0f)).GetComponent<Renderer>());
                _paintRenderers.Add(AddBox(_carBodyPivot, "Cockpit", new Vector3(0f, 0.86f, 0.05f), new Vector3(1.56f, 0.38f, 1.95f), bodyMat).GetComponent<Renderer>());
                AddBox(_carBodyPivot, "Windshield", new Vector3(0f, 0.84f, 1.02f), new Vector3(1.44f, 0.32f, 0.14f), glassMat, new Vector3(-56f, 0f, 0f));
                AddBox(_carBodyPivot, "EngineCover", new Vector3(0f, 0.78f, -1.30f), new Vector3(1.46f, 0.22f, 1.25f), darkTrimMat, new Vector3(12f, 0f, 0f));
                AddBox(_carBodyPivot, "SideIntakeL", new Vector3(-1.03f, 0.52f, -0.35f), new Vector3(0.08f, 0.24f, 1.05f), darkTrimMat);
                AddBox(_carBodyPivot, "SideIntakeR", new Vector3(1.03f, 0.52f, -0.35f), new Vector3(0.08f, 0.24f, 1.05f), darkTrimMat);
                AddBox(_carBodyPivot, "Splitter", new Vector3(0f, 0.24f, 2.24f), new Vector3(2.08f, 0.08f, 0.28f), darkTrimMat);
                AddBox(_carBodyPivot, "Diffuser", new Vector3(0f, 0.26f, -2.24f), new Vector3(2.00f, 0.18f, 0.24f), darkTrimMat);
                AddBox(_carBodyPivot, "WingPostL", new Vector3(-0.68f, 0.90f, -2.02f), new Vector3(0.10f, 0.42f, 0.24f), darkTrimMat);
                AddBox(_carBodyPivot, "WingPostR", new Vector3(0.68f, 0.90f, -2.02f), new Vector3(0.10f, 0.42f, 0.24f), darkTrimMat);
                AddBox(_carBodyPivot, "RearWing", new Vector3(0f, 1.12f, -2.08f), new Vector3(2.02f, 0.07f, 0.42f), darkTrimMat, new Vector3(8f, 0f, 0f));
                AddBox(_carBodyPivot, "HeadL", new Vector3(-0.72f, 0.48f, 2.24f), new Vector3(0.42f, 0.09f, 0.06f), headMat);
                AddBox(_carBodyPivot, "HeadR", new Vector3(0.72f, 0.48f, 2.24f), new Vector3(0.42f, 0.09f, 0.06f), headMat);
                AddBox(_carBodyPivot, "TailBar", new Vector3(0f, 0.56f, -2.24f), new Vector3(1.80f, 0.08f, 0.06f), tailMat);

                AddWheel(-1.02f, 0.35f, 1.38f, 0.70f, 0.30f, tireMat, rimMat);
                AddWheel(1.02f, 0.35f, 1.38f, 0.70f, 0.30f, tireMat, rimMat);
                AddWheel(-1.04f, 0.37f, -1.36f, 0.74f, 0.34f, tireMat, rimMat);
                AddWheel(1.04f, 0.37f, -1.36f, 0.74f, 0.34f, tireMat, rimMat);
            }
        }

        private void AddWheel(float x, float y, float z, float diam, float width, Material tireMat, Material rimMat)
        {
            var pivot = new GameObject("Wheel").transform;
            pivot.SetParent(_carRoot, false);
            pivot.localPosition = new Vector3(x, y, z);
            AddCyl(pivot, "Tire", Vector3.zero, new Vector3(diam, width * 0.5f, diam), tireMat, new Vector3(0f, 0f, 90f));
            AddCyl(pivot, "Rim", new Vector3(x < 0 ? -0.02f : 0.02f, 0f, 0f), new Vector3(diam * 0.62f, width * 0.52f, diam * 0.62f), rimMat, new Vector3(0f, 0f, 90f));
            _wheels.Add(pivot);
        }

        private void ApplyPaint(int idx)
        {
            _paintIndex = Mathf.Clamp(idx, 0, PaintColors.Length - 1);
            Color c = PaintColors[_paintIndex];
            foreach (var r in _paintRenderers)
            {
                if (r == null) continue;
                var m = r.material;
                if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
                if (m.HasProperty("_Color")) m.SetColor("_Color", c);
                m.color = c;
            }
        }

        private void SpawnInitialTraffic()
        {
            Color[] colors =
            {
                new Color(0.85f, 0.87f, 0.90f),
                new Color(0.18f, 0.42f, 0.78f),
                new Color(0.82f, 0.16f, 0.16f),
                new Color(0.22f, 0.62f, 0.36f),
                new Color(0.90f, 0.72f, 0.12f)
            };
            var root = new GameObject("RZ_Traffic").transform;
            var darkMat = MakeMat(new Color(0.12f, 0.13f, 0.15f), 0.3f);
            for (int i = 0; i < 8; i++)
            {
                int lane = i % 4;
                bool oncoming = lane < 2;
                var car = new GameObject($"Traffic_{i}").transform;
                car.SetParent(root, false);
                var bodyMat = MakeMat(colors[i % colors.Length], 0.65f, 0.2f);
                AddBox(car, "Body", new Vector3(0f, 0.6f, 0f), new Vector3(1.75f, 0.6f, 3.8f), bodyMat);
                AddBox(car, "Cab", new Vector3(0f, 1.12f, -0.15f), new Vector3(1.48f, 0.5f, 1.85f), darkMat);

                float z = 35f + i * 32f;
                car.position = new Vector3(LaneX[lane], 0f, z);
                car.rotation = oncoming ? Quaternion.Euler(0f, 180f, 0f) : Quaternion.identity;

                _traffic.Add(new TrafficItem
                {
                    transform = car,
                    lane = lane,
                    oncoming = oncoming,
                    speedMs = Random.Range(14f, 22f)
                });
            }
        }

        private void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            if (_hitFlash > 0f) _hitFlash -= dt * 2.5f;

            // Update ride height smoothly
            if (_carBodyPivot != null)
            {
                _carBodyPivot.localPosition = new Vector3(0f, _rideHeight, 0f);
            }

            if (_mode == Mode.Garage)
            {
                _orbitAngle += dt * 18f;
                float rad = _orbitAngle * Mathf.Deg2Rad;
                Vector3 target = _carRoot.position + new Vector3(0f, 0.85f, 0f);
                Vector3 camPos = target + new Vector3(Mathf.Sin(rad) * 6.4f, 2.15f, Mathf.Cos(rad) * 6.4f);
                _cam.transform.position = Vector3.Lerp(_cam.transform.position, camPos, dt * 6f);
                _cam.transform.LookAt(target);
                _cam.fieldOfView = Mathf.Lerp(_cam.fieldOfView, 52f, dt * 4f);
                UpdateTraffic(dt);
                return;
            }

            // Drive mode inputs (touch buttons + keyboard fallback)
            float steer = (_btnRight ? 1f : 0f) - (_btnLeft ? 1f : 0f);
            bool gas = _btnGas || Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow);
            bool brake = _btnBrake || Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow);
            bool nitroKey = _btnNitro || Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.Space);
            if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) steer -= 1f;
            if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) steer += 1f;
            steer = Mathf.Clamp(steer, -1f, 1f);

            float maxSpeedMs = (_carKind == CarKind.LamborghiniV12 ? 96f : 56f);
            float accel = (_carKind == CarKind.LamborghiniV12 ? 30f : 17f);

            if (nitroKey && _nitro > 0.05f && gas)
            {
                _nitroActive = true;
                _nitro = Mathf.Max(0f, _nitro - dt * 0.34f);
                maxSpeedMs *= 1.25f;
                accel *= 1.65f;
            }
            else
            {
                _nitroActive = false;
                _nitro = Mathf.Min(1f, _nitro + dt * 0.14f);
            }

            if (gas) _speedMs = Mathf.MoveTowards(_speedMs, maxSpeedMs, accel * dt);
            else if (brake) _speedMs = Mathf.MoveTowards(_speedMs, 0f, 38f * dt);
            else _speedMs = Mathf.MoveTowards(_speedMs, 0f, 7f * dt);

            float lateralSpeed = steer * 11.5f * Mathf.Clamp01(_speedMs / 6f);
            _carX = Mathf.Clamp(_carX + lateralSpeed * dt, -6.7f, 6.7f);
            _carZ += _speedMs * dt;
            _distanceMeters += _speedMs * dt;
            _tomans += (long)(_speedMs * dt * 25000f);

            _carRoot.position = new Vector3(_carX, 0f, _carZ);
            float targetYaw = steer * 10f * Mathf.Clamp01(_speedMs / 10f);
            _carRoot.rotation = Quaternion.Slerp(_carRoot.rotation, Quaternion.Euler(0f, targetYaw, 0f), dt * 9f);

            // Spin wheels
            _wheelSpin = (_wheelSpin + (_speedMs / 0.34f) * Mathf.Rad2Deg * dt) % 360f;
            for (int i = 0; i < _wheels.Count; i++)
            {
                float steerDeg = (i < 2) ? steer * 24f : 0f;
                _wheels[i].localRotation = Quaternion.Euler(_wheelSpin, steerDeg, 0f);
            }

            // Recycle road chunks ahead of player
            for (int i = 0; i < _roadChunks.Count; i++)
            {
                var c = _roadChunks[i];
                if (c.position.z < _carZ - CHUNK_LEN * 1.6f)
                {
                    float maxZ = float.MinValue;
                    for (int j = 0; j < _roadChunks.Count; j++)
                        if (_roadChunks[j].position.z > maxZ) maxZ = _roadChunks[j].position.z;
                    c.position = new Vector3(0f, 0f, maxZ + CHUNK_LEN);
                }
            }

            // Traffic + simple collision
            UpdateTraffic(dt);

            // Chase camera with dynamic FOV
            Vector3 desiredCam = _carRoot.position + new Vector3(0f, 3.1f, -7.8f);
            _cam.transform.position = Vector3.Lerp(_cam.transform.position, desiredCam, dt * 8f);
            _cam.transform.LookAt(_carRoot.position + new Vector3(0f, 1.0f, 9f));
            float speedNorm = Mathf.Clamp01(_speedMs / 85f);
            float targetFov = Mathf.Lerp(60f, 80f, speedNorm) + (_nitroActive ? 6f : 0f);
            _cam.fieldOfView = Mathf.Lerp(_cam.fieldOfView, targetFov, dt * 5f);
        }

        private void UpdateTraffic(float dt)
        {
            for (int i = 0; i < _traffic.Count; i++)
            {
                var t = _traffic[i];
                float dir = t.oncoming ? -1f : 1f;
                t.transform.position += Vector3.forward * (t.speedMs * dir * dt);

                if (t.transform.position.z < _carZ - 35f || t.transform.position.z > _carZ + 290f)
                {
                    int newLane = Random.Range(0, 4);
                    t.lane = newLane;
                    t.oncoming = newLane < 2;
                    t.speedMs = Random.Range(14f, 22f);
                    t.transform.position = new Vector3(LaneX[newLane], 0f, _carZ + Random.Range(140f, 260f));
                    t.transform.rotation = t.oncoming ? Quaternion.Euler(0f, 180f, 0f) : Quaternion.identity;
                }

                if (_mode == Mode.Drive)
                {
                    float dx = Mathf.Abs(t.transform.position.x - _carX);
                    float dz = Mathf.Abs(t.transform.position.z - _carZ);
                    if (dx < 1.65f && dz < 3.4f)
                    {
                        _speedMs *= 0.45f;
                        _hitFlash = 1f;
                        t.transform.position += new Vector3(0f, 0f, -12f * (t.oncoming ? 1f : -1f));
                    }
                }
            }
        }

        private bool IsTouchInRect(Rect virtualRect)
        {
            // Check real multi-touch first
            for (int i = 0; i < Input.touchCount; i++)
            {
                var touch = Input.GetTouch(i);
                if (touch.phase == TouchPhase.Ended || touch.phase == TouchPhase.Canceled) continue;
                Vector2 guiPos = new Vector2(touch.position.x / _scaleX, (Screen.height - touch.position.y) / _scaleY);
                if (virtualRect.Contains(guiPos)) return true;
            }
            // Mouse fallback for Editor/desktop
            if (Input.GetMouseButton(0))
            {
                Vector2 guiPos = new Vector2(Input.mousePosition.x / _scaleX, (Screen.height - Input.mousePosition.y) / _scaleY);
                if (virtualRect.Contains(guiPos)) return true;
            }
            return false;
        }

        private void OnGUI()
        {
            _scaleX = Screen.width / VW;
            _scaleY = Screen.height / VH;
            var prevMatrix = GUI.matrix;
            GUI.matrix = Matrix4x4.Scale(new Vector3(_scaleX, _scaleY, 1f));

            var titleStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 42,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleLeft
            };
            titleStyle.normal.textColor = Color.white;

            var hudStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 24,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter
            };
            hudStyle.normal.textColor = Color.white;

            var btnStyle = new GUIStyle(GUI.skin.button)
            {
                fontSize = 22,
                fontStyle = FontStyle.Bold
            };

            if (_mode == Mode.Garage)
            {
                // Top bar
                DrawPanel(new Rect(24f, 18f, 440f, 70f), new Color(0.06f, 0.09f, 0.14f, 0.72f));
                GUI.Label(new Rect(42f, 22f, 400f, 60f), "RALLY ZHIYAN", titleStyle);

                DrawPanel(new Rect(930f, 18f, 326f, 64f), new Color(0.06f, 0.09f, 0.14f, 0.76f));
                GUI.Label(new Rect(940f, 22f, 306f, 56f), $"Balance: {_tomans / 1000000.0:0.0}M T", hudStyle);

                // Left customization panel
                DrawPanel(new Rect(24f, 120f, 320f, 460f), new Color(0.06f, 0.09f, 0.14f, 0.74f));
                GUI.Label(new Rect(36f, 134f, 296f, 36f), "SELECT CAR", hudStyle);

                GUI.backgroundColor = _carKind == CarKind.Pride131 ? new Color(0.96f, 0.48f, 0.10f) : new Color(0.28f, 0.34f, 0.44f);
                if (GUI.Button(new Rect(44f, 180f, 280f, 54f), "Pride 131", btnStyle))
                {
                    _paintIndex = 0;
                    RebuildCar(CarKind.Pride131);
                }

                GUI.backgroundColor = _carKind == CarKind.LamborghiniV12 ? new Color(0.96f, 0.48f, 0.10f) : new Color(0.28f, 0.34f, 0.44f);
                if (GUI.Button(new Rect(44f, 246f, 280f, 54f), "Lamborghini V12", btnStyle))
                {
                    _paintIndex = 1;
                    RebuildCar(CarKind.LamborghiniV12);
                }

                GUI.backgroundColor = Color.white;
                GUI.Label(new Rect(36f, 322f, 296f, 32f), "PAINT COLOR", hudStyle);
                for (int i = 0; i < PaintColors.Length; i++)
                {
                    float bx = 44f + (i % 3) * 96f;
                    float by = 362f + (i / 3) * 54f;
                    GUI.backgroundColor = PaintColors[i];
                    if (GUI.Button(new Rect(bx, by, 84f, 44f), i == _paintIndex ? "ON" : ""))
                    {
                        ApplyPaint(i);
                    }
                }

                GUI.backgroundColor = Color.white;
                GUI.Label(new Rect(36f, 480f, 296f, 30f), $"RIDE HEIGHT: {_rideHeight * 100f:0} cm", hudStyle);
                _rideHeight = GUI.HorizontalSlider(new Rect(48f, 520f, 272f, 30f), _rideHeight, -0.08f, 0.24f);

                // Start Race button
                GUI.backgroundColor = new Color(0.96f, 0.44f, 0.06f);
                if (GUI.Button(new Rect(890f, 594f, 360f, 96f), "START RACE", new GUIStyle(GUI.skin.button) { fontSize = 34, fontStyle = FontStyle.Bold }))
                {
                    _mode = Mode.Drive;
                    _speedMs = 0f;
                    _carX = 2.0f;
                }
                GUI.backgroundColor = Color.white;
            }
            else
            {
                // Brief collision tint
                if (_hitFlash > 0.02f)
                {
                    DrawPanel(new Rect(0f, 0f, VW, VH), new Color(1f, 0.1f, 0.1f, _hitFlash * 0.28f));
                }

                // Top HUD
                DrawPanel(new Rect(24f, 18f, 320f, 84f), new Color(0.05f, 0.08f, 0.12f, 0.72f));
                int kmh = Mathf.RoundToInt(_speedMs * 3.6f);
                int gear = Mathf.Clamp(1 + kmh / 45, 1, 6);
                GUI.Label(new Rect(36f, 22f, 296f, 44f), $"{kmh} km/h  |  G{gear}", new GUIStyle(hudStyle) { fontSize = 28 });
                DrawPanel(new Rect(46f, 72f, 276f, 16f), new Color(0.18f, 0.22f, 0.28f, 0.9f));
                DrawPanel(new Rect(46f, 72f, 276f * _nitro, 16f), _nitroActive ? new Color(1f, 0.55f, 0.08f) : new Color(0.12f, 0.78f, 1f));

                DrawPanel(new Rect(480f, 18f, 320f, 64f), new Color(0.05f, 0.08f, 0.12f, 0.72f));
                GUI.Label(new Rect(488f, 22f, 304f, 56f), $"{Mathf.FloorToInt(_distanceMeters)} m  |  {_tomans / 1000000.0:0.0}M T", hudStyle);

                GUI.backgroundColor = new Color(0.22f, 0.28f, 0.36f, 0.95f);
                if (GUI.Button(new Rect(1070f, 20f, 184f, 60f), "GARAGE", btnStyle))
                {
                    _mode = Mode.Garage;
                    _speedMs = 0f;
                    _carRoot.rotation = Quaternion.identity;
                }

                // Multi-touch drive buttons
                Rect rectLeft = new Rect(28f, 548f, 148f, 136f);
                Rect rectRight = new Rect(192f, 548f, 148f, 136f);
                Rect rectNitro = new Rect(756f, 548f, 146f, 136f);
                Rect rectBrake = new Rect(918f, 548f, 152f, 136f);
                Rect rectGas = new Rect(1086f, 548f, 166f, 136f);

                _btnLeft = IsTouchInRect(rectLeft);
                _btnRight = IsTouchInRect(rectRight);
                _btnNitro = IsTouchInRect(rectNitro);
                _btnBrake = IsTouchInRect(rectBrake);
                _btnGas = IsTouchInRect(rectGas);

                GUI.backgroundColor = _btnLeft ? new Color(0.95f, 0.55f, 0.1f) : new Color(0.14f, 0.19f, 0.26f, 0.85f);
                GUI.Button(rectLeft, "LEFT", btnStyle);

                GUI.backgroundColor = _btnRight ? new Color(0.95f, 0.55f, 0.1f) : new Color(0.14f, 0.19f, 0.26f, 0.85f);
                GUI.Button(rectRight, "RIGHT", btnStyle);

                GUI.backgroundColor = _btnNitro ? new Color(1.0f, 0.42f, 0.05f) : new Color(0.08f, 0.46f, 0.78f, 0.90f);
                GUI.Button(rectNitro, "NITRO", btnStyle);

                GUI.backgroundColor = _btnBrake ? new Color(0.95f, 0.20f, 0.18f) : new Color(0.62f, 0.14f, 0.14f, 0.90f);
                GUI.Button(rectBrake, "BRAKE", btnStyle);

                GUI.backgroundColor = _btnGas ? new Color(0.24f, 0.88f, 0.34f) : new Color(0.12f, 0.58f, 0.22f, 0.92f);
                GUI.Button(rectGas, "GAS", btnStyle);

                GUI.backgroundColor = Color.white;
            }

            GUI.matrix = prevMatrix;
        }

        private void DrawPanel(Rect r, Color c)
        {
            Color old = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = old;
        }
    }
}
