using System.Collections.Generic;
using UnityEngine;

namespace ClutchLuxury3D.Optimization
{
    public enum GraphicsPreset { Low, Medium, High, Ultra }

    /// <summary>
    /// Enforces silky-smooth 60-120 FPS on mid-range & flagship Android devices:
    /// 4-level LOD bias, dynamic resolution scaling, adaptive thermal/FPS throttling,
    /// and zero-GC generic object pooling.
    /// </summary>
    public class PerformanceAndThermalManager : MonoBehaviour
    {
        [Header("Frame Rate & Thermal Guard")]
        [SerializeField] private int targetFpsHighRefresh = 90;
        [SerializeField] private float fpsSampleWindow = 4.0f;

        public GraphicsPreset CurrentPreset { get; private set; } = GraphicsPreset.High;

        private int _frames;
        private float _elapsed;

        private void Awake()
        {
            QualitySettings.vSyncCount = 0;
            ApplyGraphicsPreset(CurrentPreset);
        }

        private void Update()
        {
            _frames++;
            _elapsed += Time.unscaledDeltaTime;

            if (_elapsed >= fpsSampleWindow)
            {
                float avgFps = _frames / _elapsed;
                _frames = 0;
                _elapsed = 0f;

                // Adaptive thermal/FPS protection: step down gracefully if sustained FPS < 46
                if (avgFps < 46f && CurrentPreset > GraphicsPreset.Low)
                {
                    ApplyGraphicsPreset(CurrentPreset - 1);
                }
            }
        }

        public void CycleGraphicsPreset()
        {
            int next = ((int)CurrentPreset + 1) % 4;
            ApplyGraphicsPreset((GraphicsPreset)next);
        }

        public void ApplyGraphicsPreset(GraphicsPreset preset)
        {
            CurrentPreset = preset;
            switch (preset)
            {
                case GraphicsPreset.Low:
                    Application.targetFrameRate = 60;
                    QualitySettings.lodBias = 0.65f;
                    QualitySettings.antiAliasing = 0;
                    ScalableBufferManager.ResizeBuffers(0.75f, 0.75f);
                    break;
                case GraphicsPreset.Medium:
                    Application.targetFrameRate = 60;
                    QualitySettings.lodBias = 0.9f;
                    QualitySettings.antiAliasing = 2;
                    ScalableBufferManager.ResizeBuffers(0.88f, 0.88f);
                    break;
                case GraphicsPreset.High:
                    Application.targetFrameRate = targetFpsHighRefresh;
                    QualitySettings.lodBias = 1.25f;
                    QualitySettings.antiAliasing = 4;
                    ScalableBufferManager.ResizeBuffers(1.0f, 1.0f);
                    break;
                case GraphicsPreset.Ultra:
                    Application.targetFrameRate = 120;
                    QualitySettings.lodBias = 1.65f;
                    QualitySettings.antiAliasing = 4;
                    ScalableBufferManager.ResizeBuffers(1.0f, 1.0f);
                    break;
            }
        }
    }

    /// <summary>
    /// Zero-GC Object Pool for traffic vehicles, tire smoke, sparks, and rain splashes.
    /// </summary>
    public class ZeroGcObjectPool<T> where T : Component
    {
        private readonly Queue<T> _pool = new Queue<T>();
        private readonly T _prefab;
        private readonly Transform _parent;

        public ZeroGcObjectPool(T prefab, int initialCapacity, Transform parent = null)
        {
            _prefab = prefab;
            _parent = parent;
            for (int i = 0; i < initialCapacity; i++)
            {
                T inst = Object.Instantiate(_prefab, _parent);
                inst.gameObject.SetActive(false);
                _pool.Enqueue(inst);
            }
        }

        public T Rent(Vector3 position, Quaternion rotation)
        {
            T item = _pool.Count > 0 ? _pool.Dequeue() : Object.Instantiate(_prefab, _parent);
            item.transform.SetPositionAndRotation(position, rotation);
            item.gameObject.SetActive(true);
            return item;
        }

        public void Return(T item)
        {
            if (item == null) return;
            item.gameObject.SetActive(false);
            _pool.Enqueue(item);
        }
    }
}
