using UnityEngine;
using TMPro;
using RallyZhiyan.Core;
using RallyZhiyan.Vehicles;

namespace RallyZhiyan.UI
{
    public class GarageMenuController : MonoBehaviour
    {
        [Header("3D Turntable")]
        public Transform carTurntable;
        public float rotateSpeed = 22f;

        [Header("Top Bar UI")]
        public TextMeshProUGUI tomansText;
        public TextMeshProUGUI xpText;

        [Header("Selected Car Info")]
        public TextMeshProUGUI carNameText;
        public TextMeshProUGUI carPriceOrStatusText;
        public GameObject buyButton;
        public GameObject playButton;

        private int _browsingIndex = 0;

        private void Start()
        {
            if (GameManager.Instance != null)
            {
                _browsingIndex = GameManager.Instance.SaveData.selectedCarIndex;
                GameManager.Instance.OnEconomyChanged += RefreshUI;
            }
            RefreshUI();
        }

        private void OnDestroy()
        {
            if (GameManager.Instance != null)
                GameManager.Instance.OnEconomyChanged -= RefreshUI;
        }

        private void Update()
        {
            if (carTurntable != null)
                carTurntable.Rotate(Vector3.up, rotateSpeed * Time.deltaTime, Space.World);
        }

        public void SelectCarIndex(int idx)
        {
            _browsingIndex = Mathf.Clamp(idx, 0, CarDatabase.Cars.Length - 1);
            if (GameManager.Instance != null && GameManager.Instance.IsCarUnlocked(_browsingIndex))
            {
                GameManager.Instance.SaveData.selectedCarIndex = _browsingIndex;
                GameManager.Instance.SaveProgress();
            }
            RefreshUI();
        }

        public void OnClickBuySelectedCar()
        {
            var spec = CarDatabase.Cars[_browsingIndex];
            if (GameManager.Instance != null && GameManager.Instance.TryBuyCar(_browsingIndex, spec.priceTomans))
            {
                RefreshUI();
            }
        }

        public void OnClickSelectTheme(int themeIndex)
        {
            if (GameManager.Instance == null) return;
            GameManager.Instance.SaveData.selectedThemeIndex = Mathf.Clamp(themeIndex, 0, 3);
            GameManager.Instance.SaveProgress();
        }

        public void OnClickPlaySinglePlayer() => GameManager.Instance?.StartRace(false);
        public void OnClickPlaySplitScreen() => GameManager.Instance?.StartRace(true);

        private void RefreshUI()
        {
            var gm = GameManager.Instance;
            var spec = CarDatabase.Cars[_browsingIndex];
            if (tomansText && gm != null) tomansText.text = GameManager.FormatTomans(gm.SaveData.tomansBalance);
            if (xpText && gm != null) xpText.text = $"XP: {gm.SaveData.xp:N0}";
            if (carNameText) carNameText.text = $"{spec.displayNameEn} ({spec.displayNameFa})";

            bool unlocked = gm == null || gm.IsCarUnlocked(_browsingIndex);
            if (carPriceOrStatusText)
                carPriceOrStatusText.text = unlocked ? "UNLOCKED" : GameManager.FormatTomans(spec.priceTomans);
            if (buyButton) buyButton.SetActive(!unlocked);
            if (playButton) playButton.SetActive(unlocked);
        }
    }
}
