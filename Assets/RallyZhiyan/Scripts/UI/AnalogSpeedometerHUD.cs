using UnityEngine;
using UnityEngine.UI;
using TMPro;
using RallyZhiyan.Vehicles;

namespace RallyZhiyan.UI
{
    public class AnalogSpeedometerHUD : MonoBehaviour
    {
        public CarController targetCar;
        public RectTransform needleTransform;
        public TextMeshProUGUI digitalSpeedText;
        public TextMeshProUGUI gearText;
        public TextMeshProUGUI distanceText;
        public TextMeshProUGUI timerText;
        public Slider nitroBar;

        public float minAngle = 130f;
        public float maxAngle = -130f;
        public float maxDisplaySpeed = 360f;

        private float _elapsedTime;

        private void Update()
        {
            if (targetCar == null) return;
            _elapsedTime += Time.deltaTime;

            float speed = targetCar.currentSpeedKmh;
            float t = Mathf.Clamp01(speed / maxDisplaySpeed);
            if (needleTransform != null)
            {
                float angle = Mathf.Lerp(minAngle, maxAngle, t);
                needleTransform.localRotation = Quaternion.Euler(0f, 0f, angle);
            }

            if (digitalSpeedText) digitalSpeedText.text = $"{Mathf.RoundToInt(speed)}";
            if (gearText) gearText.text = $"G{targetCar.currentGear}";
            if (distanceText) distanceText.text = $"{Mathf.FloorToInt(targetCar.distanceDrivenMeters)} m";
            if (timerText)
            {
                int mins = Mathf.FloorToInt(_elapsedTime / 60f);
                int secs = Mathf.FloorToInt(_elapsedTime % 60f);
                timerText.text = $"{mins:00}:{secs:00}";
            }
            if (nitroBar) nitroBar.value = targetCar.nitroCharge;
        }
    }
}
