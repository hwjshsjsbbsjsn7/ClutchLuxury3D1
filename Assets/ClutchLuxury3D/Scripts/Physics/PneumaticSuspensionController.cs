using UnityEngine;

namespace ClutchLuxury3D.Physics
{
    /// <summary>
    /// 4-Wheel Independent Pneumatic Air Suspension & Stance Controller.
    /// Supports live front/rear/4-wheel height adjustment, Slammed (کف‌خواب),
    /// Air Bounce (رقص ماشین), Wheel Camber, and Wheel Offset.
    /// </summary>
    public class PneumaticSuspensionController : MonoBehaviour
    {
        [Header("Wheel Colliders")]
        public WheelCollider wheelFL, wheelFR, wheelRL, wheelRR;
        public Transform camberPivotFL, camberPivotFR, camberPivotRL, camberPivotRR;

        [Header("Pneumatic Travel (Meters)")]
        [Range(0.05f, 0.42f)] public float frontTargetDistance = 0.22f;
        [Range(0.05f, 0.42f)] public float rearTargetDistance = 0.22f;
        public float airValveSpeed = 2.8f;

        [Header("Stance & Geometry")]
        [Range(0f, 15f)] public float camberAngleDeg = 2f;
        [Range(-0.08f, 0.14f)] public float wheelOffsetMeters = 0.02f;

        [Header("Air Bounce (رقص ماشین)")]
        public bool bounceModeActive;
        public float bounceFrequency = 5.5f;
        public float bounceAmplitude = 0.09f;

        private float _baseXFL, _baseXFR, _baseXRL, _baseXRR;

        private void Awake()
        {
            if (wheelFL) _baseXFL = wheelFL.transform.localPosition.x;
            if (wheelFR) _baseXFR = wheelFR.transform.localPosition.x;
            if (wheelRL) _baseXRL = wheelRL.transform.localPosition.x;
            if (wheelRR) _baseXRR = wheelRR.transform.localPosition.x;
        }

        private void Update()
        {
            float bounceF = bounceModeActive ? Mathf.Sin(Time.time * bounceFrequency) * bounceAmplitude : 0f;
            float bounceR = bounceModeActive ? Mathf.Sin(Time.time * bounceFrequency + 1.5f) * bounceAmplitude : 0f;

            ApplySuspension(wheelFL, Mathf.Clamp(frontTargetDistance + bounceF, 0.05f, 0.42f));
            ApplySuspension(wheelFR, Mathf.Clamp(frontTargetDistance + bounceF, 0.05f, 0.42f));
            ApplySuspension(wheelRL, Mathf.Clamp(rearTargetDistance + bounceR, 0.05f, 0.42f));
            ApplySuspension(wheelRR, Mathf.Clamp(rearTargetDistance + bounceR, 0.05f, 0.42f));

            ApplyStanceGeometry();
        }

        public void SetPresetSlammed()
        {
            frontTargetDistance = 0.06f;
            rearTargetDistance = 0.06f;
            camberAngleDeg = 8f;
        }

        public void SetPresetNormal()
        {
            frontTargetDistance = 0.22f;
            rearTargetDistance = 0.22f;
            camberAngleDeg = 1.5f;
        }

        public void SetPresetHigh()
        {
            frontTargetDistance = 0.36f;
            rearTargetDistance = 0.36f;
            camberAngleDeg = 0f;
        }

        private void ApplySuspension(WheelCollider col, float targetDist)
        {
            if (col == null) return;
            col.suspensionDistance = Mathf.Lerp(col.suspensionDistance, targetDist, Time.deltaTime * airValveSpeed);
        }

        private void ApplyStanceGeometry()
        {
            ApplyWheelOffset(wheelFL, _baseXFL - wheelOffsetMeters);
            ApplyWheelOffset(wheelFR, _baseXFR + wheelOffsetMeters);
            ApplyWheelOffset(wheelRL, _baseXRL - wheelOffsetMeters);
            ApplyWheelOffset(wheelRR, _baseXRR + wheelOffsetMeters);

            ApplyCamber(camberPivotFL, -camberAngleDeg);
            ApplyCamber(camberPivotFR, camberAngleDeg);
            ApplyCamber(camberPivotRL, -camberAngleDeg);
            ApplyCamber(camberPivotRR, camberAngleDeg);
        }

        private static void ApplyWheelOffset(WheelCollider col, float targetX)
        {
            if (col == null) return;
            Vector3 p = col.transform.localPosition;
            p.x = targetX;
            col.transform.localPosition = p;
        }

        private static void ApplyCamber(Transform pivot, float angleZ)
        {
            if (pivot == null) return;
            pivot.localRotation = Quaternion.Euler(0f, 0f, angleZ);
        }
    }
}
