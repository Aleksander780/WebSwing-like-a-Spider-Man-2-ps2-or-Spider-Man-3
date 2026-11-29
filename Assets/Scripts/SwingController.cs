using UnityEngine;

namespace Scripts
{
    [RequireComponent(typeof(Rigidbody))]
    public class SwingController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private AnchorFinder _anchorFinder;
        [SerializeField] private LineRenderer _webLine;
        [SerializeField] private Transform _cameraTransform;

        [Header("Swing Parameters")]
        [Tooltip("Длина паутины в момент выстрела")]
        [SerializeField] private float _webLength = 25f;
        [SerializeField] private float _minWebLength = 5f;
        [SerializeField] private float _maxWebLength = 50f;
        [Tooltip("Сила, толкающая игрока по направлению ввода")]
        [SerializeField] private float _swingForce = 25f;
        [Tooltip("Сила буста (Пробел)")]
        [SerializeField] private float _boostForce = 15f;
        [SerializeField] private float _boostCooldown = 1.5f;

        [Header("Rotation")]
        [SerializeField] private float _rotationSmooth = 5f;

        [Header("Safety")]
        [SerializeField] private float _maxSpeed = 60f;

        private Rigidbody _rb;
        private bool _isSwinging = false;
        private Vector3 _anchorPoint;
        private float _boostTimer = 0f;

        public bool IsSwinging => _isSwinging;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody>();

            _rb.interpolation = RigidbodyInterpolation.Interpolate;

            if (_webLine != null)
            {
                _webLine.enabled = false;
            }
        }

        private void Update()
        {
            if (Input.GetMouseButtonDown(0) && !_isSwinging)
            {
                Vector3 forward = GetShootCamera().forward;
                Vector3? anchor = _anchorFinder.FindBestAnchorPoint(_rb.position, forward);

                if (anchor.HasValue)
                {
                    Attach(anchor.Value);
                }
            }

            if (Input.GetMouseButtonUp(0) && _isSwinging)
            {
                Detach();
            }

            if (Input.GetKeyDown(KeyCode.Space) && _isSwinging && _boostTimer <= 0f)
            {
                Vector3 boostDir = (_anchorPoint - _rb.position).normalized;
                boostDir.y = Mathf.Max(boostDir.y, 0.2f);
                _rb.AddForce(boostDir * _boostForce, ForceMode.VelocityChange);
                _boostTimer = _boostCooldown;

                Debug.Log("[Swing] Boost!");
            }

            if (_boostTimer > 0f)
            {
                _boostTimer -= Time.deltaTime;
            }

            if (_isSwinging && _webLine != null)
            {
                _webLine.SetPosition(0, transform.position);
                _webLine.SetPosition(1, _anchorPoint);
            }
        }

        private void FixedUpdate()
        {
            if (!_isSwinging)
            {
                return;
            }

            if (float.IsNaN(_anchorPoint.x) || float.IsNaN(_anchorPoint.y) || float.IsNaN(_anchorPoint.z))
            {
                Detach();
                return;
            }

            Vector3 toAnchor = _anchorPoint - _rb.position;
            float distance = toAnchor.magnitude;

            if (distance > _webLength)
            {
                Vector3 targetPos = _anchorPoint - toAnchor.normalized * _webLength;
                _rb.MovePosition(targetPos);

                Vector3 radialVelocity = Vector3.Dot(_rb.velocity, toAnchor.normalized) * toAnchor.normalized;
                _rb.velocity -= radialVelocity;

                toAnchor = _anchorPoint - _rb.position;
                distance = toAnchor.magnitude;
            }

            Transform cam = GetShootCamera();
            Vector3 thrustDir = (cam.forward * Input.GetAxisRaw("Vertical") + cam.right * Input.GetAxisRaw("Horizontal")).normalized;
            thrustDir.y = 0f;

            if (thrustDir.sqrMagnitude > 0.01f)
            {
                _rb.AddForce(thrustDir * _swingForce, ForceMode.Acceleration);
            }

            if (_rb.velocity.magnitude > _maxSpeed)
            {
                _rb.velocity = _rb.velocity.normalized * _maxSpeed;
            }

            Vector3 desiredUp = Vector3.Slerp(Vector3.up, toAnchor.normalized, 0.3f).normalized;
            Vector3 desiredHeading = Vector3.ProjectOnPlane(_rb.velocity, desiredUp);

            if (desiredHeading.sqrMagnitude < 1f && thrustDir.sqrMagnitude > 0.1f)
            {
                desiredHeading = thrustDir;
            }

            if (desiredHeading.sqrMagnitude > 0.01f)
            {
                desiredHeading.Normalize();
                Quaternion targetRot = Quaternion.LookRotation(desiredHeading, desiredUp);
                _rb.MoveRotation(Quaternion.Slerp(_rb.rotation, targetRot, _rotationSmooth * Time.fixedDeltaTime));
            }
        }

        private Transform GetShootCamera()
        {
            if (_cameraTransform != null)
            {
                return _cameraTransform;
            }

            if (Camera.main != null)
            {
                return Camera.main.transform;
            }

            return transform;
        }

        public void Attach(Vector3 anchor)
        {
            if (float.IsNaN(anchor.x) || float.IsNaN(anchor.y) || float.IsNaN(anchor.z))
            {
                return;
            }

            _anchorPoint = anchor;
            _isSwinging = true;

            _webLength = Vector3.Distance(_rb.position, _anchorPoint);

            if (_webLength < _minWebLength)
            {
                _webLength = _minWebLength;
            }

            if (_webLength > _maxWebLength)
            {
                _webLength = _maxWebLength;
            }

            if (_webLine != null)
            {
                _webLine.enabled = true;
            }

            Debug.Log($"[Swing] Attached. Length: {_webLength}");
        }

        public void Detach()
        {
            _isSwinging = false;

            if (_webLine != null)
            {
                _webLine.enabled = false;
            }
        }
    }
}