using UnityEngine;
using TMPro;
using RallyZhiyan.Core;
using RallyZhiyan.Vehicles;

namespace RallyZhiyan.UI
{
    public class SplitScreenManager : MonoBehaviour
    {
        public Camera player1Camera;
        public Camera player2Camera;
        public CarController player1Car;
        public CarController player2Car;
        public TextMeshProUGUI winnerBannerText;

        private bool _raceFinished = false;

        private void Start()
        {
            bool split = GameManager.Instance != null && GameManager.Instance.IsSplitScreenMode;
            if (player2Camera) player2Camera.gameObject.SetActive(split);
            if (player2Car) player2Car.gameObject.SetActive(split);

            if (split && player1Camera && player2Camera)
            {
                player1Camera.rect = new Rect(0f, 0.5f, 1f, 0.5f); // Top half
                player2Camera.rect = new Rect(0f, 0f, 1f, 0.5f);   // Bottom half
            }
            else if (player1Camera)
            {
                player1Camera.rect = new Rect(0f, 0f, 1f, 1f);
            }
        }

        private void Update()
        {
            if (_raceFinished || GameManager.Instance == null || !GameManager.Instance.IsSplitScreenMode) return;
            float target = GameManager.SPLIT_SCREEN_TARGET_METERS;

            if (player1Car && player1Car.distanceDrivenMeters >= target)
                DeclareWinner("PLAYER 1 WINS! (1000m)");
            else if (player2Car && player2Car.distanceDrivenMeters >= target)
                DeclareWinner("PLAYER 2 WINS! (1000m)");
        }

        private void DeclareWinner(string msg)
        {
            _raceFinished = true;
            if (winnerBannerText)
            {
                winnerBannerText.gameObject.SetActive(true);
                winnerBannerText.text = msg;
            }
            GameManager.Instance?.AwardDistanceEarnings(GameManager.SPLIT_SCREEN_TARGET_METERS);
        }
    }
}
