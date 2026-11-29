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

        [Header("Web Length")]
        [Tooltip("Длина паутины в момент выстрела (если 0 — берётся текущая дистанция)")]
        [SerializeField] private float _webLength = 0f;
        [SerializeField] private float _minWebLength = 2f;
        [SerializeField] private float _maxWebLength = 50f;

        [Header("Constraint (Spring-Damper)")]
        [Tooltip("Жёсткость натяжения. Больше — жёстче верёвка")]
        [SerializeField] private float _springStiffness = 120f;
        [Tooltip("Демпфирование радиальной скорости. Больше — меньше раскачки/осцилляций")]
        [SerializeField] private float _springDamping = 12f;
        [Tooltip("Максимальная сила натяжения (защита от взрыва физики)")]
        [SerializeField] private float _maxTensionForce = 400f;
        [Tooltip("Порог растяжения (м), ниже которого верёвка не тянет")]
        [SerializeField] private float _slackTolerance = 0.05f;

        [Header("Swing Control")]
        [Tooltip("Сила, толкающая игрока по направлению ввода (касательная)")]
        [SerializeField] private float _swingForce = 20f;
        [Tooltip("Сила буста (Пробел)")]
        [SerializeField] private float _boostForce = 15f;
        [SerializeField] private float _boostCooldown = 1.5f;

        [Header("Rotation")]
        [SerializeField] private float _rotationSmooth = 8f;

        [Header("Safety")]
        [SerializeField] private float _maxSpeed = 60f;

        [Header("Ground Check")]
        [SerializeField] private float _groundCheckDistance = 0.6f;
        [SerializeField] private LayerMask _groundLayer = ~0;
        [Tooltip("Нельзя прикрепиться, стоя на земле")]
        [SerializeField] private bool _requireAirborne = true;

        private Rigidbody _rb;
        private Camera _camera;

        private bool _isSwinging;
        private Vector3 _anchorPoint;
        private float _activeWebLength;
        private float _boostTimer;

        private Vector2 _moveInput;
        private bool _boostPressed;

        public bool IsSwinging => _isSwinging;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody>();
            _rb.interpolation = RigidbodyInterpolation.Interpolate;
            _camera = Camera.main;

            if (_webLine != null)
            {
                _webLine.enabled = false;
            }
        }

        private void Update()
        {
            _moveInput = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
            _boostPressed = Input.GetKeyDown(KeyCode.Space);

            if (Input.GetMouseButtonDown(0) && !_isSwinging && CanAttach())
            {
                Vector3 forward = GetShootCamera().forward;
                Vector3? anchor = _anchorFinder != null ? _anchorFinder.FindBestAnchorPoint(_rb.position, forward) : null;

                if (anchor.HasValue)
                {
                    Attach(anchor.Value);
                }
            }

            if (Input.GetMouseButtonUp(0) && _isSwinging)
            {
                Detach();
            }

            if (_boostPressed && _isSwinging && _boostTimer <= 0f)
            {
                ApplyBoost();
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

            if (!IsAnchorValid())
            {
                Detach();
                return;
            }

            Vector3 toAnchor = _anchorPoint - _rb.position;
            float distance = toAnchor.magnitude;

            if (distance < 0.001f)
            {
                Detach();
                return;
            }

            Vector3 dirToAnchor = toAnchor / distance;

            if (distance > _activeWebLength + _slackTolerance)
            {
                float stretch = distance - _activeWebLength;

                float radialSpeed = Vector3.Dot(_rb.velocity, dirToAnchor);

                float springForce = stretch * _springStiffness;
                float dampingForce = radialSpeed * _springDamping;

                float totalForce = Mathf.Clamp(springForce + dampingForce,  -_maxTensionForce, _maxTensionForce);

                totalForce = Mathf.Max(0f, totalForce);

                _rb.AddForce(dirToAnchor * totalForce, ForceMode.Force);
            }

            Transform cam = GetShootCamera();
            Vector3 thrustDir = cam.forward * _moveInput.y + cam.right * _moveInput.x;
            thrustDir.y = 0f;

            if (thrustDir.sqrMagnitude > 0.01f)
            {
                Vector3 radial = Vector3.Dot(thrustDir, dirToAnchor) * dirToAnchor;
                Vector3 tangential = thrustDir - radial;

                if (tangential.sqrMagnitude > 0.01f)
                {
                    _rb.AddForce(tangential.normalized * _swingForce, ForceMode.Acceleration);
                }
            }

            if (_rb.velocity.magnitude > _maxSpeed)
            {
                _rb.velocity = _rb.velocity.normalized * _maxSpeed;
            }

            Vector3 desiredUp = Vector3.Slerp(Vector3.up, dirToAnchor, 0.3f).normalized;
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

        private void ApplyBoost()
        {
            Vector3 toAnchor = _anchorPoint - _rb.position;
            if (toAnchor.sqrMagnitude < 0.01f)
            {
                return;
            }

            Vector3 boostDir = toAnchor.normalized;
            boostDir.y = Mathf.Max(boostDir.y, 0.2f);

            _rb.AddForce(boostDir * _boostForce, ForceMode.VelocityChange);
            _boostTimer = _boostCooldown;

            Debug.Log("[Swing] Boost!");
        }

        private bool CanAttach()
        {
            if (_requireAirborne && IsGrounded())
            {
                return false;
            }
            return true;
        }

        private bool IsGrounded()
        {
            return Physics.Raycast(
                transform.position,
                Vector3.down,
                _groundCheckDistance,
                _groundLayer,
                QueryTriggerInteraction.Ignore);
        }

        private bool IsAnchorValid()
        {
            if (float.IsNaN(_anchorPoint.x) || float.IsNaN(_anchorPoint.y) || float.IsNaN(_anchorPoint.z))
            {
                return false;
            }

            float distance = Vector3.Distance(_rb.position, _anchorPoint);
            return distance < _maxWebLength * 1.5f;
        }

        private Transform GetShootCamera()
        {
            if (_cameraTransform != null)
            {
                return _cameraTransform;
            }
            if (_camera != null)
            {
                return _camera.transform;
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

            float distance = Vector3.Distance(_rb.position, _anchorPoint);

            _activeWebLength = _webLength > 0f ? _webLength : distance;
            _activeWebLength = Mathf.Clamp(_activeWebLength, _minWebLength, _maxWebLength);

            if (_webLine != null)
            {
                _webLine.enabled = true;
            }

            Debug.Log($"[Swing] Attached. Length: {_activeWebLength:F1}, Distance: {distance:F1}");
        }

        public void Detach()
        {
            _isSwinging = false;

            if (_webLine != null)
            {
                _webLine.enabled = false;
            }
        }


        private void OnDrawGizmosSelected()
        {
            if (!_isSwinging)
            {
                return;
            }

            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(_anchorPoint, _activeWebLength);
            Gizmos.DrawLine(transform.position, _anchorPoint);
        }
    }
}