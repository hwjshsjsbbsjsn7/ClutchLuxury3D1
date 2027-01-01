using System;
using UnityEngine;

namespace ClutchLuxury3D.Physics
{
    public enum TransmissionType { ManualClutch, SemiAuto, Automatic }

    /// <summary>
    /// Authentic Clutch-inspired 6-speed vehicle controller with manual clutch engagement,
    /// torque curve, turbo boost + backfire triggers, handbrake drifting, lights, wipers,
    /// and live 3D cockpit steering wheel & gauge synchronization.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class ClutchCarController : MonoBehaviour
    {
        [Header("Wheel Colliders & Visual Meshes")]
        public WheelCollider wheelFL, wheelFR, wheelRL, wheelRR;
        public Transform meshFL, meshFR, meshRL, meshRR;

        [Header("3D Interactive Cockpit")]
        public Transform steeringWheelMesh;
        public Transform rpmNeedleMesh;
        public Transform speedNeedleMesh;
        public float maxSteeringWheelDeg = 420f;

        [Header("Engine & 6-Speed Gearbox")]
        public TransmissionType transmission = TransmissionType.ManualClutch;
        public float maxMotorTorque = 1850f;
        public float maxBrakeTorque = 3600f;
        public float maxSteerAngle = 34f;
        public float idleRpm = 850f;
        public float redlineRpm = 7800f;
        public float[] gearRatios = { -3.1f, 0f, 3.35f, 2.24f, 1.62f, 1.24f, 0.96f, 0.78f }; // [0]=R, [1]=N, [2..7]=1..6
        public float finalDriveRatio = 3.42f;
        public AnimationCurve torqueCurve = AnimationCurve.EaseInOut(0f, 0.45f, 1f, 1.0f);

        [Header("Turbo & Exhaust")]
        [Range(1f, 1.6f)] public float ecuTurboMultiplier = 1.25f;
        public ParticleSystem[] exhaustBackfireVfx;
        public ParticleSystem[] rearTireSmokeVfx;

        [Header("Vehicle Systems")]
        public bool engineRunning = true;
        public bool headlightsOn = true;
        public bool leftSignalOn;
        public bool rightSignalOn;
        public bool hazardsOn;
        public bool wipersOn;

        // Public Telemetry for HUD & Audio
        public float SpeedKmh { get; private set; }
        public float CurrentRpm { get; private set; }
        public float TurboBoost01 { get; private set; }
        public int CurrentGearIndex { get; private set; } = 2; // 0=R, 1=N, 2=1st...
        public event Action OnExhaustBackfire;

        // Runtime Inputs (feed from Mobile UI or Input System)
        public float ThrottleInput { get; set; }
        public float BrakeInput { get; set; }
        public float SteerInput { get; set; }
        public float ClutchInput { get; set; } // 0 = engaged, 1 = pedal fully pressed
        public bool HandbrakeInput { get; set; }

        private Rigidbody _rb;
        private float _baseRearSidewaysStiffness = 1.6f;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody>();
            _rb.centerOfMass = new Vector3(0f, -0.35f, 0.1f);
            if (wheelRL != null) _baseRearSidewaysStiffness = wheelRL.sidewaysFriction.stiffness;
        }

        private void Update()
        {
            ReadKeyboardFallback();
            UpdateCockpitVisuals();
        }

        private void FixedUpdate()
        {
            SpeedKmh = _rb.velocity.magnitude * 3.6f;
            HandleTransmissionLogic();
            ApplyMotorAndBrakes();
            ApplySteeringAndDrift();
            SyncWheelVisuals();
        }

        private void ReadKeyboardFallback()
        {
            if (Input.anyKey)
            {
                ThrottleInput = Mathf.Max(0f, Input.GetAxis("Vertical"));
                BrakeInput = Mathf.Max(0f, -Input.GetAxis("Vertical"));
                SteerInput = Input.GetAxis("Horizontal");
                HandbrakeInput = Input.GetKey(KeyCode.Space);
                ClutchInput = Input.GetKey(KeyCode.LeftShift) ? 1f : 0f;

                if (Input.GetKeyDown(KeyCode.E)) ShiftUp();
                if (Input.GetKeyDown(KeyCode.Q)) ShiftDown();
            }
        }

        public void ShiftUp()
        {
            if (transmission == TransmissionType.ManualClutch && ClutchInput < 0.65f && SpeedKmh > 5f) return;
            if (CurrentGearIndex < gearRatios.Length - 1)
            {
                if (CurrentRpm > redlineRpm * 0.68f) TriggerBackfire();
                CurrentGearIndex++;
            }
        }

        public void ShiftDown()
        {
            if (transmission == TransmissionType.ManualClutch && ClutchInput < 0.65f && SpeedKmh > 5f) return;
            if (CurrentGearIndex > 0)
            {
                if (CurrentRpm > redlineRpm * 0.55f) TriggerBackfire();
                CurrentGearIndex--;
            }
        }

        private void TriggerBackfire()
        {
            if (exhaustBackfireVfx != null)
            {
                foreach (ParticleSystem ps in exhaustBackfireVfx)
                {
                    if (ps != null) ps.Play();
                }
            }
            OnExhaustBackfire?.Invoke();
        }

        private void HandleTransmissionLogic()
        {
            if (!engineRunning)
            {
                CurrentRpm = Mathf.Lerp(CurrentRpm, 0f, Time.fixedDeltaTime * 5f);
                TurboBoost01 = 0f;
                return;
            }

            if (transmission == TransmissionType.Automatic)
            {
                if (BrakeInput > 0.2f && SpeedKmh < 2f) CurrentGearIndex = 0; // Reverse
                else if (ThrottleInput > 0.1f && CurrentGearIndex <= 1) CurrentGearIndex = 2; // 1st
                else if (CurrentGearIndex >= 2)
                {
                    if (CurrentRpm > redlineRpm * 0.9f && CurrentGearIndex < gearRatios.Length - 1) ShiftUp();
                    else if (CurrentRpm < 2400f && CurrentGearIndex > 2) CurrentGearIndex--;
                }
            }

            float wheelRpm = (wheelRL.rpm + wheelRR.rpm) * 0.5f;
            float gearRatio = gearRatios[CurrentGearIndex];
            bool disengaged = CurrentGearIndex == 1 || (transmission == TransmissionType.ManualClutch && ClutchInput > 0.75f);

            float targetRpm = disengaged
                ? Mathf.Lerp(idleRpm, redlineRpm, ThrottleInput)
                : Mathf.Clamp(idleRpm + Mathf.Abs(wheelRpm * gearRatio * finalDriveRatio), idleRpm, redlineRpm);

            CurrentRpm = Mathf.Lerp(CurrentRpm, targetRpm, Time.fixedDeltaTime * 8f);
            float targetBoost = (ThrottleInput > 0.4f && CurrentRpm > 2800f) ? ThrottleInput : 0f;
            TurboBoost01 = Mathf.Lerp(TurboBoost01, targetBoost, Time.fixedDeltaTime * 4f);
        }

        private void ApplyMotorAndBrakes()
        {
            float clutchEngage = transmission == TransmissionType.ManualClutch ? (1f - ClutchInput) : 1f;
            float gearRatio = gearRatios[CurrentGearIndex];
            float normRpm = Mathf.InverseLerp(idleRpm, redlineRpm, CurrentRpm);
            float curveFactor = torqueCurve.Evaluate(normRpm);

            float driveTorque = engineRunning
                ? ThrottleInput * maxMotorTorque * ecuTurboMultiplier * curveFactor * gearRatio * clutchEngage * 0.5f
                : 0f;

            wheelRL.motorTorque = driveTorque;
            wheelRR.motorTorque = driveTorque;

            float brake = HandbrakeInput ? maxBrakeTorque * 1.4f : BrakeInput * maxBrakeTorque;
            wheelFL.brakeTorque = HandbrakeInput ? 0f : brake;
            wheelFR.brakeTorque = HandbrakeInput ? 0f : brake;
            wheelRL.brakeTorque = brake;
            wheelRR.brakeTorque = brake;
        }

        private void ApplySteeringAndDrift()
        {
            float speedFactor = Mathf.Lerp(1f, 0.35f, SpeedKmh / 240f);
            float steer = SteerInput * maxSteerAngle * speedFactor;
            wheelFL.steerAngle = steer;
            wheelFR.steerAngle = steer;

            // Handbrake drift sideways grip reduction
            float targetStiffness = HandbrakeInput ? _baseRearSidewaysStiffness * 0.42f : _baseRearSidewaysStiffness;
            SetSidewaysStiffness(wheelRL, targetStiffness);
            SetSidewaysStiffness(wheelRR, targetStiffness);

            bool drifting = HandbrakeInput && SpeedKmh > 25f && Mathf.Abs(SteerInput) > 0.2f;
            if (rearTireSmokeVfx != null)
            {
                foreach (ParticleSystem ps in rearTireSmokeVfx)
                {
                    if (ps == null) continue;
                    var em = ps.emission;
                    em.enabled = drifting;
                }
            }
        }

        private static void SetSidewaysStiffness(WheelCollider col, float stiffness)
        {
            WheelFrictionCurve curve = col.sidewaysFriction;
            curve.stiffness = Mathf.Lerp(curve.stiffness, stiffness, Time.fixedDeltaTime * 8f);
            col.sidewaysFriction = curve;
        }

        private void SyncWheelVisuals()
        {
            SyncSingleWheel(wheelFL, meshFL);
            SyncSingleWheel(wheelFR, meshFR);
            SyncSingleWheel(wheelRL, meshRL);
            SyncSingleWheel(wheelRR, meshRR);
        }

        private static void SyncSingleWheel(WheelCollider col, Transform mesh)
        {
            if (col == null || mesh == null) return;
            col.GetWorldPose(out Vector3 pos, out Quaternion rot);
            mesh.position = pos;
            mesh.rotation = rot;
        }

        private void UpdateCockpitVisuals()
        {
            if (steeringWheelMesh != null)
            {
                float targetZ = -SteerInput * maxSteeringWheelDeg * 0.5f;
                Vector3 e = steeringWheelMesh.localEulerAngles;
                steeringWheelMesh.localRotation = Quaternion.Lerp(
                    steeringWheelMesh.localRotation,
                    Quaternion.Euler(e.x, e.y, targetZ),
                    Time.deltaTime * 10f
                );
            }

            if (rpmNeedleMesh != null)
            {
                float rpmNorm = Mathf.Clamp01(CurrentRpm / redlineRpm);
                rpmNeedleMesh.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(130f, -130f, rpmNorm));
            }

            if (speedNeedleMesh != null)
            {
                float spdNorm = Mathf.Clamp01(SpeedKmh / 340f);
                speedNeedleMesh.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(130f, -130f, spdNorm));
            }
        }
    }
}
