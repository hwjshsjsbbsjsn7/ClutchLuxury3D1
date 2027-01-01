using UnityEngine;

namespace ClutchLuxury3D.UI
{
    public enum ShowroomCameraPreset
    {
        HeroThreeQuarter,
        FrontAerodynamicNose,
        RimAndCaliperCloseUp,
        RearDiffuserExhaust,
        InteriorCockpit,
        TopStudioOverview
    }

    /// <summary>
    /// Smooth 360-degree damped orbit camera for the AAA Main Menu & Tuning Garage.
    /// Supports touch drag, pinch zoom, mouse wheel, and cinematic preset transitions.
    /// </summary>
    public class ShowroomCameraRig : MonoBehaviour
    {
        [Header("Target")]
        [SerializeField] private Transform targetVehicle;
        [SerializeField] private Vector3 focusOffset = new Vector3(0f, 0.72f, 0f);

        [Header("Orbit & Damping")]
        [SerializeField] private float distance = 5.4f;
        [SerializeField] private float minDistance = 3.2f;
        [SerializeField] private float maxDistance = 8.5f;
        [SerializeField] private float yaw = 38f;
        [SerializeField] private float pitch = 14f;
        [SerializeField] private float minPitch = 4f;
        [SerializeField] private float maxPitch = 52f;
        [SerializeField] private float smoothTime = 0.14f;
        [SerializeField] private float autoOrbitSpeed = 7.5f;

        [Header("Input Sensitivity")]
        [SerializeField] private float dragSensitivity = 0.24f;
        [SerializeField] private float zoomSensitivity = 2.0f;

        private float _targetYaw;
        private float _targetPitch;
        private float _targetDistance;
        private Vector3 _targetOffset;
        private float _yawVel, _pitchVel, _distVel;
        private Vector3 _offsetVel;
        private bool _autoOrbit = true;
        private float _lastInputTime;

        private void Awake()
        {
            _targetYaw = yaw;
            _targetPitch = pitch;
            _targetDistance = distance;
            _targetOffset = focusOffset;
        }

        public void SetPreset(ShowroomCameraPreset preset)
        {
            _lastInputTime = Time.unscaledTime;
            switch (preset)
            {
                case ShowroomCameraPreset.HeroThreeQuarter:
                    _targetYaw = 38f; _targetPitch = 14f; _targetDistance = 5.4f;
                    _targetOffset = new Vector3(0f, 0.72f, 0f);
                    _autoOrbit = true;
                    break;
                case ShowroomCameraPreset.FrontAerodynamicNose:
                    _targetYaw = 14f; _targetPitch = 9f; _targetDistance = 4.3f;
                    _targetOffset = new Vector3(0f, 0.58f, 0.6f);
                    _autoOrbit = false;
                    break;
                case ShowroomCameraPreset.RimAndCaliperCloseUp:
                    _targetYaw = 86f; _targetPitch = 7f; _targetDistance = 3.2f;
                    _targetOffset = new Vector3(0f, 0.42f, 0.95f);
                    _autoOrbit = false;
                    break;
                case ShowroomCameraPreset.RearDiffuserExhaust:
                    _targetYaw = 152f; _targetPitch = 10f; _targetDistance = 4.6f;
                    _targetOffset = new Vector3(0f, 0.56f, -0.5f);
                    _autoOrbit = false;
                    break;
                case ShowroomCameraPreset.InteriorCockpit:
                    _targetYaw = -22f; _targetPitch = 16f; _targetDistance = 2.6f;
                    _targetOffset = new Vector3(-0.32f, 1.05f, 0.1f);
                    _autoOrbit = false;
                    break;
                case ShowroomCameraPreset.TopStudioOverview:
                    _targetYaw = 45f; _targetPitch = 44f; _targetDistance = 7.4f;
                    _targetOffset = new Vector3(0f, 0.6f, 0f);
                    _autoOrbit = true;
                    break;
            }
        }

        private void LateUpdate()
        {
            if (targetVehicle == null) return;

            HandlePointerInput();

            if (_autoOrbit && Time.unscaledTime - _lastInputTime > 3.5f)
            {
                _targetYaw += autoOrbitSpeed * Time.unscaledDeltaTime;
            }

            yaw = Mathf.SmoothDampAngle(yaw, _targetYaw, ref _yawVel, smoothTime);
            pitch = Mathf.SmoothDamp(pitch, _targetPitch, ref _pitchVel, smoothTime);
            distance = Mathf.SmoothDamp(distance, _targetDistance, ref _distVel, smoothTime);
            focusOffset = Vector3.SmoothDamp(focusOffset, _targetOffset, ref _offsetVel, smoothTime);

            Quaternion rot = Quaternion.Euler(pitch, yaw, 0f);
            Vector3 pivot = targetVehicle.position + focusOffset;
            transform.position = pivot - (rot * Vector3.forward * distance);
            transform.LookAt(pivot);
        }

        private void HandlePointerInput()
        {
            if (Input.touchCount == 1 && Input.GetTouch(0).phase == TouchPhase.Moved)
            {
                Vector2 delta = Input.GetTouch(0).deltaPosition;
                _targetYaw += delta.x * dragSensitivity;
                _targetPitch = Mathf.Clamp(_targetPitch - delta.y * dragSensitivity * 0.7f, minPitch, maxPitch);
                _lastInputTime = Time.unscaledTime;
            }
            else if (Input.touchCount == 2)
            {
                Touch t0 = Input.GetTouch(0);
                Touch t1 = Input.GetTouch(1);
                float prevDist = ((t0.position - t0.deltaPosition) - (t1.position - t1.deltaPosition)).magnitude;
                float currDist = (t0.position - t1.position).magnitude;
                _targetDistance = Mathf.Clamp(_targetDistance - (currDist - prevDist) * 0.01f, minDistance, maxDistance);
                _lastInputTime = Time.unscaledTime;
            }
            else if (Input.GetMouseButton(0))
            {
                _targetYaw += Input.GetAxis("Mouse X") * 4.2f;
                _targetPitch = Mathf.Clamp(_targetPitch - Input.GetAxis("Mouse Y") * 3.0f, minPitch, maxPitch);
                _lastInputTime = Time.unscaledTime;
            }

            float scroll = Input.GetAxis("Mouse ScrollWheel");
            if (Mathf.Abs(scroll) > 0.001f)
            {
                _targetDistance = Mathf.Clamp(_targetDistance - scroll * zoomSensitivity, minDistance, maxDistance);
                _lastInputTime = Time.unscaledTime;
            }
        }
    }
}
