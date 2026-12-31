using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using ClutchLuxury3D.Customization;
using ClutchLuxury3D.Environment;
using ClutchLuxury3D.Optimization;

namespace ClutchLuxury3D.Core
{
    public enum GameMode
    {
        MainMenu,
        Garage360,
        FreeRoamCity,
        DragRace400m,
        DriftArena,
        OnlineCruise
    }

    /// <summary>
    /// Central singleton orchestrating game modes, showroom transitions,
    /// active vehicle spawning, and Android lifecycle optimization.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [Header("Core References")]
        [SerializeField] private CarCustomizationManager customizationManager;
        [SerializeField] private DynamicWeatherController weatherController;
        [SerializeField] private PerformanceAndThermalManager performanceManager;

        [Header("Scene Names")]
        [SerializeField] private string openWorldSceneName = "TehranModernCity_URP";
        [SerializeField] private string dragStripSceneName = "DragAndDrift_URP";

        public GameMode CurrentMode { get; private set; } = GameMode.MainMenu;
        public event Action<GameMode> OnModeChanged;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
        }

        private void Start()
        {
            if (performanceManager != null)
            {
                performanceManager.ApplyGraphicsPreset(performanceManager.CurrentPreset);
            }

            if (customizationManager != null)
            {
                TuningProfile loaded = TuningPersistenceJSON.LoadActiveProfile();
                customizationManager.ApplyFullProfile(loaded);
            }

            SetMode(GameMode.MainMenu);
        }

        public void SetMode(GameMode mode)
        {
            CurrentMode = mode;
            OnModeChanged?.Invoke(mode);

            switch (mode)
            {
                case GameMode.FreeRoamCity:
                case GameMode.OnlineCruise:
                    LoadSceneIfPresent(openWorldSceneName);
                    break;
                case GameMode.DragRace400m:
                case GameMode.DriftArena:
                    LoadSceneIfPresent(dragStripSceneName);
                    break;
            }
        }

        private void LoadSceneIfPresent(string sceneName)
        {
            if (string.IsNullOrEmpty(sceneName)) return;
            if (Application.CanStreamedLevelBeLoaded(sceneName))
            {
                SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Single);
            }
            else
            {
                Debug.Log($"[GameManager] Scene '{sceneName}' not added to Build Settings yet. Staying in active showroom/world scene.");
            }
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused && customizationManager != null)
            {
                TuningPersistenceJSON.SaveActiveProfile(customizationManager.CurrentProfile);
            }
        }
    }
}
