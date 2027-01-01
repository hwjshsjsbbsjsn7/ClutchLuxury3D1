using System;
using UnityEngine;
using UnityEngine.UIElements;
using ClutchLuxury3D.Core;
using ClutchLuxury3D.Customization;
using ClutchLuxury3D.Environment;
using ClutchLuxury3D.Optimization;

namespace ClutchLuxury3D.UI
{
    [Serializable]
    public struct CarCatalogEntry
    {
        public string carId;
        public string persianTitle;
        public string classSubtitle;
        public int topSpeedKmh;
        public float zeroToHundredSec;
        public int horsepower;
        public float handlingScore; // 0..100
    }

    /// <summary>
    /// AAA Dark-Luxury Main Menu Controller built on Unity UI Toolkit.
    /// Drives live 3D showroom camera cinematics, car roster selection,
    /// animated telemetry bars, weather preview, and graphics preset controls.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public class MainMenuController : MonoBehaviour
    {
        [Header("Scene Systems")]
        [SerializeField] private ShowroomCameraRig cameraRig;
        [SerializeField] private CarCustomizationManager customizationManager;
        [SerializeField] private DynamicWeatherController weatherController;
        [SerializeField] private PerformanceAndThermalManager performanceManager;

        [Header("Luxury & Street Roster")]
        [SerializeField] private CarCatalogEntry[] roster = new CarCatalogEntry[]
        {
            new CarCatalogEntry { carId = "hypercar_v12", persianTitle = "هایپرکار آیرودینامیک V12", classSubtitle = "AERODYNAMIC HYPERCAR", topSpeedKmh = 358, zeroToHundredSec = 2.4f, horsepower = 980, handlingScore = 96f },
            new CarCatalogEntry { carId = "gt_coupe", persianTitle = "کوپه لوکس گرند تورر", classSubtitle = "PEARL WHITE GT COUPE", topSpeedKmh = 318, zeroToHundredSec = 3.1f, horsepower = 715, handlingScore = 91f },
            new CarCatalogEntry { carId = "luxury_suv", persianTitle = "شاسی‌بلند اسپرت پرچمدار", classSubtitle = "SATIN OBSIDIAN SUV", topSpeedKmh = 286, zeroToHundredSec = 3.6f, horsepower = 660, handlingScore = 84f },
            new CarCatalogEntry { carId = "iran_sedan_elx", persianTitle = "سدان خیابانی تیونینگ (کف‌خواب)", classSubtitle = "CUSTOM PNEUMATIC SEDAN", topSpeedKmh = 262, zeroToHundredSec = 4.2f, horsepower = 420, handlingScore = 88f }
        };

        private UIDocument _uiDoc;
        private VisualElement _root;
        private Label _carTitleLabel;
        private Label _carClassLabel;
        private Label _statSpeedLabel;
        private Label _statAccelLabel;
        private Label _statPowerLabel;
        private VisualElement _barSpeed;
        private VisualElement _barAccel;
        private VisualElement _barHandling;
        private Label _weatherLabel;
        private Label _qualityLabel;

        private int _selectedIndex;

        private void OnEnable()
        {
            _uiDoc = GetComponent<UIDocument>();
            _root = _uiDoc.rootVisualElement;
            if (_root == null) return;

            BindElements();
            SelectCar(0);
        }

        private void BindElements()
        {
            _carTitleLabel = _root.Q<Label>("car-title");
            _carClassLabel = _root.Q<Label>("car-class");
            _statSpeedLabel = _root.Q<Label>("stat-speed-val");
            _statAccelLabel = _root.Q<Label>("stat-accel-val");
            _statPowerLabel = _root.Q<Label>("stat-power-val");
            _barSpeed = _root.Q<VisualElement>("bar-speed-fill");
            _barAccel = _root.Q<VisualElement>("bar-accel-fill");
            _barHandling = _root.Q<VisualElement>("bar-handling-fill");
            _weatherLabel = _root.Q<Label>("lbl-weather");
            _qualityLabel = _root.Q<Label>("lbl-quality");

            _root.Q<Button>("btn-play-freeroam")?.RegisterCallback<ClickEvent>(_ => GameManager.Instance?.SetMode(GameMode.FreeRoamCity));
            _root.Q<Button>("btn-play-drag")?.RegisterCallback<ClickEvent>(_ => GameManager.Instance?.SetMode(GameMode.DragRace400m));
            _root.Q<Button>("btn-play-drift")?.RegisterCallback<ClickEvent>(_ => GameManager.Instance?.SetMode(GameMode.DriftArena));
            _root.Q<Button>("btn-play-online")?.RegisterCallback<ClickEvent>(_ => GameManager.Instance?.SetMode(GameMode.OnlineCruise));

            _root.Q<Button>("btn-open-garage")?.RegisterCallback<ClickEvent>(_ =>
            {
                cameraRig?.SetPreset(ShowroomCameraPreset.FrontAerodynamicNose);
                GameManager.Instance?.SetMode(GameMode.Garage360);
            });

            _root.Q<Button>("btn-car-prev")?.RegisterCallback<ClickEvent>(_ => SelectCar((_selectedIndex - 1 + roster.Length) % roster.Length));
            _root.Q<Button>("btn-car-next")?.RegisterCallback<ClickEvent>(_ => SelectCar((_selectedIndex + 1) % roster.Length));

            _root.Q<Button>("btn-cam-hero")?.RegisterCallback<ClickEvent>(_ => cameraRig?.SetPreset(ShowroomCameraPreset.HeroThreeQuarter));
            _root.Q<Button>("btn-cam-rim")?.RegisterCallback<ClickEvent>(_ => cameraRig?.SetPreset(ShowroomCameraPreset.RimAndCaliperCloseUp));
            _root.Q<Button>("btn-cam-cockpit")?.RegisterCallback<ClickEvent>(_ => cameraRig?.SetPreset(ShowroomCameraPreset.InteriorCockpit));
            _root.Q<Button>("btn-cam-rear")?.RegisterCallback<ClickEvent>(_ => cameraRig?.SetPreset(ShowroomCameraPreset.RearDiffuserExhaust));

            _root.Q<Button>("btn-cycle-weather")?.RegisterCallback<ClickEvent>(_ =>
            {
                if (weatherController == null) return;
                weatherController.CycleNextWeather();
                if (_weatherLabel != null) _weatherLabel.text = weatherController.CurrentWeather.ToString();
            });

            _root.Q<Button>("btn-cycle-quality")?.RegisterCallback<ClickEvent>(_ =>
            {
                if (performanceManager == null) return;
                performanceManager.CycleGraphicsPreset();
                if (_qualityLabel != null) _qualityLabel.text = performanceManager.CurrentPreset.ToString();
            });
        }

        private void SelectCar(int idx)
        {
            if (roster == null || roster.Length == 0) return;
            _selectedIndex = Mathf.Clamp(idx, 0, roster.Length - 1);
            CarCatalogEntry car = roster[_selectedIndex];

            if (_carTitleLabel != null) _carTitleLabel.text = car.persianTitle;
            if (_carClassLabel != null) _carClassLabel.text = car.classSubtitle;
            if (_statSpeedLabel != null) _statSpeedLabel.text = $"{car.topSpeedKmh} KM/H";
            if (_statAccelLabel != null) _statAccelLabel.text = $"{car.zeroToHundredSec:0.0} s";
            if (_statPowerLabel != null) _statPowerLabel.text = $"{car.horsepower} HP";

            SetBarWidth(_barSpeed, Mathf.Clamp01(car.topSpeedKmh / 380f));
            SetBarWidth(_barAccel, Mathf.Clamp01(1f - (car.zeroToHundredSec - 2.0f) / 4.5f));
            SetBarWidth(_barHandling, Mathf.Clamp01(car.handlingScore / 100f));

            customizationManager?.SelectVehicleById(car.carId);
            cameraRig?.SetPreset(ShowroomCameraPreset.HeroThreeQuarter);
        }

        private void SetBarWidth(VisualElement bar, float normalized)
        {
            if (bar == null) return;
            bar.style.width = new Length(Mathf.Round(normalized * 100f), LengthUnit.Percent);
        }
    }
}
