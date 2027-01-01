using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace RallyZhiyan.Core
{
    public enum TrackTheme
    {
        WinterSnow = 0,
        Desert = 1,
        NorthernMountain = 2,
        Night = 3
    }

    [Serializable]
    public class PlayerSaveData
    {
        public long tomansBalance = 25000000; // Starting balance: 25M Tomans
        public int xp = 0;
        public int selectedCarIndex = 0;
        public int selectedThemeIndex = 0;
        public List<int> unlockedCarIndices = new List<int> { 0 };
        public List<string> ownedUpgrades = new List<string>();
        public List<int> ownedDecalIndices = new List<int>();
    }

    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        public const long TOMANS_PER_METER = 100000L;
        public const long DECAL_PRICE_TOMANS = 15000000L;
        public const float SPLIT_SCREEN_TARGET_METERS = 1000f;
        private const string SAVE_KEY = "RALLY_ZHIYAN_SAVE_V1";

        public PlayerSaveData SaveData { get; private set; } = new PlayerSaveData();
        public bool IsSplitScreenMode { get; set; } = false;
        public int Player2CarIndex { get; set; } = 2; // Default Pride 131 for P2

        public event Action OnEconomyChanged;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);

            ConfigureLandscapeFullscreen();
            LoadProgress();
        }

        private void ConfigureLandscapeFullscreen()
        {
            Screen.fullScreen = true;
            Screen.autorotateToPortrait = false;
            Screen.autorotateToPortraitUpsideDown = false;
            Screen.autorotateToLandscapeLeft = true;
            Screen.autorotateToLandscapeRight = true;
            Screen.orientation = ScreenOrientation.AutoRotation;
            Application.targetFrameRate = 60;
        }

        public void LoadProgress()
        {
            if (PlayerPrefs.HasKey(SAVE_KEY))
            {
                string json = PlayerPrefs.GetString(SAVE_KEY);
                SaveData = JsonUtility.FromJson<PlayerSaveData>(json) ?? new PlayerSaveData();
            }
            if (SaveData.unlockedCarIndices == null || SaveData.unlockedCarIndices.Count == 0)
            {
                SaveData.unlockedCarIndices = new List<int> { 0 };
            }
        }

        public void SaveProgress()
        {
            string json = JsonUtility.ToJson(SaveData);
            PlayerPrefs.SetString(SAVE_KEY, json);
            PlayerPrefs.Save();
        }

        public void AwardDistanceEarnings(float metersDriven)
        {
            if (metersDriven <= 0f) return;
            long earned = (long)Mathf.Floor(metersDriven) * TOMANS_PER_METER;
            SaveData.tomansBalance += earned;
            SaveData.xp += Mathf.FloorToInt(metersDriven * 0.5f);
            SaveProgress();
            OnEconomyChanged?.Invoke();
        }

        public bool TrySpendTomans(long amount)
        {
            if (SaveData.tomansBalance < amount) return false;
            SaveData.tomansBalance -= amount;
            SaveProgress();
            OnEconomyChanged?.Invoke();
            return true;
        }

        public bool IsCarUnlocked(int carIndex) => SaveData.unlockedCarIndices.Contains(carIndex);

        public bool TryBuyCar(int carIndex, long price)
        {
            if (IsCarUnlocked(carIndex)) return true;
            if (!TrySpendTomans(price)) return false;
            SaveData.unlockedCarIndices.Add(carIndex);
            SaveData.selectedCarIndex = carIndex;
            SaveProgress();
            OnEconomyChanged?.Invoke();
            return true;
        }

        public void StartRace(bool splitScreen)
        {
            IsSplitScreenMode = splitScreen;
            SceneManager.LoadScene("RaceScene");
        }

        public void ReturnToGarage()
        {
            SceneManager.LoadScene("GarageScene");
        }

        public static string FormatTomans(long tomans)
        {
            if (tomans >= 1000000L)
                return $"{tomans / 1000000.0:0.#}M T";
            return $"{tomans:N0} T";
        }
    }
}
