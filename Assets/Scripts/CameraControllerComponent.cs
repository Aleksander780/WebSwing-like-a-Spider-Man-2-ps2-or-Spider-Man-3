using UnityEngine;

namespace Scripts
{
    public class CameraControllerComponent : MonoBehaviour
    {
        [Header("Target")]
        [SerializeField] private Transform _target;
        [SerializeField] private Vector3 _targetOffset = new Vector3(0f, 1.6f, 0f);

        [Header("Orbit")]
        [SerializeField] private float _distance = 4f;
        [SerializeField] private float _mouseSensitivity = 3f;
        [SerializeField] private float _minPitch = -20f;
        [SerializeField] private float _maxPitch = 70f;

        [Header("Collision")]
        [SerializeField] private LayerMask _collisionMask = ~0;
        [SerializeField] private float _collisionRadius = 0.2f;
        [SerializeField] private float _minDistance = 0.5f;

        private float _yaw;
        private float _pitch = 20f;

        private void Awake()
        {
            Cursor.lockState = CursorLockMode.Locked;
        }

        private void LateUpdate()
        {
            if (_target == null)
            {
                return;
            }

            float mouseX = Input.GetAxis("Mouse X") * _mouseSensitivity;
            float mouseY = Input.GetAxis("Mouse Y") * _mouseSensitivity;

            _yaw += mouseX;
            _pitch -= mouseY;
            _pitch = Mathf.Clamp(_pitch, _minPitch, _maxPitch);

            Vector3 pivot = _target.position + _targetOffset;

            Quaternion rotation = Quaternion.Euler(_pitch, _yaw, 0f);
            Vector3 dir = rotation * Vector3.back;
            float dist = _distance;

            if (Physics.SphereCast(pivot, _collisionRadius, dir, out RaycastHit hit, _distance, _collisionMask, QueryTriggerInteraction.Ignore))
            {
                dist = Mathf.Max(hit.distance - _collisionRadius, _minDistance);
            }

            dist = Mathf.Max(dist, _minDistance);

            transform.position = pivot + dir * dist;

            Vector3 lookDir = pivot - transform.position;
            if (lookDir.sqrMagnitude > 0.0001f)
            {
                transform.rotation = Quaternion.LookRotation(lookDir.normalized, Vector3.up);
            }
        }
    }
}