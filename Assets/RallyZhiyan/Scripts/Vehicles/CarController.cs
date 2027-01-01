using UnityEngine;
using RallyZhiyan.Core;

namespace RallyZhiyan.Vehicles
{
    [RequireComponent(typeof(Rigidbody))]
    public class CarController : MonoBehaviour
    {
        [Header("Player & Spec")]
        public int playerIndex = 0; // 0 = P1, 1 = P2 (Split Screen)
        public int carSpecIndex = 2;

        [Header("Separated Wheel Transforms")]
        public Transform wheelFL;
        public Transform wheelFR;
        public Transform wheelRL;
        public Transform wheelRR;

        [Header("Visual FX & Camera")]
        public ParticleSystem nitroExhaustFlame;
        public Camera followCamera;
        public float baseFov = 62f;
        public float maxSpeedFov = 80f;

        [Header("Touch / Control Inputs")]
        public float steerInput;
        public bool gasPressed;
        public bool brakePressed;
        public bool nitroPressed;

        [Header("Runtime State")]
        public float currentSpeedKmh;
        public float distanceDrivenMeters;
        public int currentGear = 1;
        public float nitroCharge = 1f; // 0..1
        public bool isNitroActive;

        private Rigidbody _rb;
        private CarSpec _spec;
        private ProceduralEngineAudio _engineAudio;
        private float _nitroDuration = 3.0f;
        private float _nitroRefillRate = 0.14f;
        private float _wheelSpinAngle;
        private float _maxRoadHalfWidth = 6.8f;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody>();
            _rb.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
            _engineAudio = GetComponent<ProceduralEngineAudio>();
            ApplyCarSpec(carSpecIndex);
        }

        public void ApplyCarSpec(int index)
        {
            carSpecIndex = Mathf.Clamp(index, 0, CarDatabase.Cars.Length - 1);
            _spec = CarDatabase.Cars[carSpecIndex];
            if (_engineAudio != null) _engineAudio.SetProfile(_spec.engineProfile);
        }

        public void ApplyUpgrades(bool hasTurbo, bool hasLargeNitroTank)
        {
            if (hasTurbo && _spec != null)
            {
                _spec.topSpeedKmh *= 1.12f;
                _spec.acceleration *= 1.18f;
            }
            _nitroDuration = hasLargeNitroTank ? 4.8f : 3.0f;
        }

        private void Update()
        {
            ReadKeyboardFallback();
            UpdateNitro(Time.deltaTime);
            UpdateWheelsVisual(Time.deltaTime);
            UpdateDynamicFov(Time.deltaTime);
        }

        private void FixedUpdate()
        {
            float dt = Time.fixedDeltaTime;
            float speedMs = _rb.velocity.z;
            float targetMaxMs = (_spec.topSpeedKmh / 3.6f) * (isNitroActive ? 1.28f : 1.0f);

            if (gasPressed)
            {
                float accel = _spec.acceleration * (isNitroActive ? 1.65f : 1.0f);
                speedMs = Mathf.MoveTowards(speedMs, targetMaxMs, accel * dt);
            }
            else if (brakePressed)
            {
                speedMs = Mathf.MoveTowards(speedMs, 0f, _spec.acceleration * 2.2f * dt);
            }
            else
            {
                speedMs = Mathf.MoveTowards(speedMs, 0f, 5.5f * dt);
            }

            float lateralSpeed = steerInput * 10.5f * _spec.handling * Mathf.Clamp01(speedMs / 6f);
            Vector3 vel = new Vector3(lateralSpeed, _rb.velocity.y, speedMs);
            _rb.velocity = vel;

            // Clamp smoothly within 4-lane highway guardrails
            Vector3 pos = _rb.position;
            pos.x = Mathf.Clamp(pos.x, -_maxRoadHalfWidth, _maxRoadHalfWidth);
            _rb.position = pos;

            // Subtle body yaw while steering
            float targetYaw = steerInput * 9.5f * Mathf.Clamp01(speedMs / 12f);
            Quaternion targetRot = Quaternion.Euler(0f, targetYaw, 0f);
            _rb.MoveRotation(Quaternion.Slerp(_rb.rotation, targetRot, dt * 8f));

            currentSpeedKmh = Mathf.Max(0f, speedMs * 3.6f);
            distanceDrivenMeters += Mathf.Max(0f, speedMs * dt);
            currentGear = Mathf.Clamp(1 + Mathf.FloorToInt(currentSpeedKmh / (_spec.topSpeedKmh / 6f)), 1, 6);

            if (_engineAudio != null)
            {
                float rpmNorm = Mathf.Clamp01(currentSpeedKmh / _spec.topSpeedKmh);
                _engineAudio.UpdateEngine(rpmNorm, isNitroActive);
            }
        }

        private void UpdateNitro(float dt)
        {
            if (nitroPressed && nitroCharge > 0.05f && gasPressed)
            {
                isNitroActive = true;
                nitroCharge = Mathf.Max(0f, nitroCharge - dt / _nitroDuration);
                if (nitroCharge <= 0.01f) isNitroActive = false;
            }
            else
            {
                isNitroActive = false;
                nitroCharge = Mathf.Min(1f, nitroCharge + _nitroRefillRate * dt);
            }

            if (nitroExhaustFlame != null)
            {
                if (isNitroActive && !nitroExhaustFlame.isPlaying) nitroExhaustFlame.Play();
                else if (!isNitroActive && nitroExhaustFlame.isPlaying) nitroExhaustFlame.Stop();
            }
        }

        private void UpdateWheelsVisual(float dt)
        {
            float speedMs = currentSpeedKmh / 3.6f;
            float degPerSec = (speedMs / Mathf.Max(0.15f, _spec.wheelRadius)) * Mathf.Rad2Deg;
            _wheelSpinAngle = (_wheelSpinAngle + degPerSec * dt) % 360f;
            float steerDeg = steerInput * 26f;

            if (wheelFL) wheelFL.localRotation = Quaternion.Euler(_wheelSpinAngle, steerDeg, 0f);
            if (wheelFR) wheelFR.localRotation = Quaternion.Euler(_wheelSpinAngle, steerDeg, 0f);
            if (wheelRL) wheelRL.localRotation = Quaternion.Euler(_wheelSpinAngle, 0f, 0f);
            if (wheelRR) wheelRR.localRotation = Quaternion.Euler(_wheelSpinAngle, 0f, 0f);
        }

        private void UpdateDynamicFov(float dt)
        {
            if (followCamera == null) return;
            float t = Mathf.Clamp01(currentSpeedKmh / 260f);
            float targetFov = Mathf.Lerp(baseFov, maxSpeedFov, t) + (isNitroActive ? 6f : 0f);
            followCamera.fieldOfView = Mathf.Lerp(followCamera.fieldOfView, targetFov, dt * 6f);
        }

        public void OnTrafficCollision()
        {
            _rb.velocity = new Vector3(_rb.velocity.x * 0.3f, _rb.velocity.y, _rb.velocity.z * 0.42f);
            if (SettingsManager.Instance != null) SettingsManager.Instance.TriggerHapticFeedback();
        }

        private void ReadKeyboardFallback()
        {
            if (Application.isMobilePlatform) return;
            if (playerIndex == 0)
            {
                steerInput = (Input.GetKey(KeyCode.D) ? 1f : 0f) - (Input.GetKey(KeyCode.A) ? 1f : 0f);
                gasPressed = Input.GetKey(KeyCode.W);
                brakePressed = Input.GetKey(KeyCode.S);
                nitroPressed = Input.GetKey(KeyCode.LeftShift);
            }
            else
            {
                steerInput = (Input.GetKey(KeyCode.RightArrow) ? 1f : 0f) - (Input.GetKey(KeyCode.LeftArrow) ? 1f : 0f);
                gasPressed = Input.GetKey(KeyCode.UpArrow);
                brakePressed = Input.GetKey(KeyCode.DownArrow);
                nitroPressed = Input.GetKey(KeyCode.RightShift);
            }
        }
    }
}
