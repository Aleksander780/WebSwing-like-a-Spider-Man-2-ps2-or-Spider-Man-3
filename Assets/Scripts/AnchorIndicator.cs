using UnityEngine;

namespace Scripts
{

    public class AnchorIndicator : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private AnchorFinder _anchorFinder;
        [SerializeField] private SwingController _swingController;
        [SerializeField] private Transform _cameraTransform;
        [SerializeField] private GameObject _indicatorVisual;

        [Header("Settings")]
        [SerializeField] private float _updateRate = 0.05f;
        [SerializeField] private float _scaleSpeed = 10f;  
        [SerializeField] private float _minScale = 0.1f;
        [SerializeField] private float _maxScale = 1f;

        private float _nextSearchTime;
        private Vector3? _currentAnchor;
        private float _currentScale;

        private void Start()
        {
            if (_indicatorVisual != null)
            {
                _indicatorVisual.SetActive(false);
            }
        }

        private void Update()
        {
            if (_swingController != null && _swingController.IsSwinging)
            {
                HideIndicator();
                return;
            }

            if (Time.time >= _nextSearchTime)
            {
                _nextSearchTime = Time.time + _updateRate;
                SearchForAnchor();
            }

            UpdateVisual();
        }

        private void SearchForAnchor()
        {
            if (_anchorFinder == null || _cameraTransform == null)
            {
                return;
            }

            Transform cam = _cameraTransform;
            Vector3 forward = cam.forward;

            Vector3 playerPos = _swingController != null ? _swingController.transform.position : transform.position;

            _currentAnchor = _anchorFinder.FindBestAnchorPoint(playerPos, forward);
        }

        private void UpdateVisual()
        {
            if (_indicatorVisual == null)
            {
                return;
            }

            if (_currentAnchor.HasValue)
            {
                _indicatorVisual.SetActive(true);

                _indicatorVisual.transform.position = Vector3.Lerp(_indicatorVisual.transform.position,_currentAnchor.Value,Time.deltaTime * 20f);

                _currentScale = Mathf.Lerp(_currentScale, _maxScale, Time.deltaTime * _scaleSpeed);
                _indicatorVisual.transform.localScale = Vector3.one * _currentScale;
            }
            else
            {
                HideIndicator();
            }
        }

        private void HideIndicator()
        {
            if (_indicatorVisual == null || !_indicatorVisual.activeSelf)
            {
                return;
            }

            _currentScale = Mathf.Lerp(_currentScale, _minScale, Time.deltaTime * _scaleSpeed);
            _indicatorVisual.transform.localScale = Vector3.one * _currentScale;

            if (_currentScale <= _minScale + 0.01f)
            {
                _indicatorVisual.SetActive(false);
                _currentAnchor = null;
            }
        }
    }
}