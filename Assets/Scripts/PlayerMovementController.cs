using UnityEngine;

namespace Scripts
{
    public class PlayerMovementController : MonoBehaviour
    {
        [Header("Movement")]
        [SerializeField] private float _speed = 2f;
        [SerializeField] private float _airControl = 2f; 
        [SerializeField] private float _groundCheckDistance = 0.6f;
        [SerializeField] private LayerMask _groundLayer = ~0; 

        [Header("References")]
        [SerializeField] private SwingController _swingController;

        private Rigidbody _rb;
        private Camera _camera;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody>();
            _camera = Camera.main;

            if (_swingController == null)
            {
                _swingController = GetComponent<SwingController>();
            }
        }

        private void Update()
        {
            if (_swingController != null && _swingController.IsSwinging)
            {
                return;
            }

            HandleMovement();
        }

        private void HandleMovement()
        {
            if (_rb == null)
            {
                Debug.LogError($"На объекте {gameObject.name} не найден компонент Rigidbody");
                return;
            }

            if (_camera == null)
            {
                Debug.LogError($"На сцене не найден объект Camera");
                return;
            }

            float forwardInput = Input.GetAxisRaw("Vertical");
            float rightInput = Input.GetAxisRaw("Horizontal");

            Vector3 forwardDirection = _camera.transform.forward;
            Vector3 rightDirection = _camera.transform.right;

            forwardDirection.y = 0f;
            rightDirection.y = 0f;

            if (forwardDirection.sqrMagnitude < 0.001f || rightDirection.sqrMagnitude < 0.001f)
            {
                return;
            }

            forwardDirection.Normalize();
            rightDirection.Normalize();

            Vector3 inputDir = (forwardDirection * forwardInput + rightDirection * rightInput);
            if (inputDir.sqrMagnitude > 1f) inputDir.Normalize();

            Vector3 targetHorizontal = inputDir * _speed;

            if (IsGrounded())
            {
                _rb.velocity = new Vector3(targetHorizontal.x, _rb.velocity.y, targetHorizontal.z);
            }
            else
            {
                Vector3 currentHorizontal = new Vector3(_rb.velocity.x, 0f, _rb.velocity.z);
                Vector3 blended = Vector3.Lerp(currentHorizontal, targetHorizontal, Time.deltaTime * _airControl);
                _rb.velocity = new Vector3(blended.x, _rb.velocity.y, blended.z);
            }
        }

        private bool IsGrounded()
        {
            return Physics.Raycast(transform.position, Vector3.down, _groundCheckDistance, _groundLayer, QueryTriggerInteraction.Ignore);
        }
    }
}