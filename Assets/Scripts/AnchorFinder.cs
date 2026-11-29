using UnityEngine;

namespace Scripts
{
    public class AnchorFinder : MonoBehaviour
    {
        [Header("Anchor Search")]
        [SerializeField] private LayerMask _anchorLayer;
        [SerializeField] private float _minDistance = 0.5f;
        [SerializeField] private float _maxDistance = 35f;
        [SerializeField] private float _maxAngleFromCamera = 60f;
        [SerializeField] private float _minHeightAbovePlayer = 0.5f;
        [SerializeField] private float _maxHeightAbovePlayer = 25f;

        [SerializeField] private int _raysPerDirection = 16;

        [Header("Scoring")]
        [SerializeField] private float _forwardBias = 0.4f;
        [SerializeField] private float _heightBias = 0.05f;
        [SerializeField] private float _distancePenalty = 0.01f;

        [Header("Gizmos")]
        [SerializeField] private bool _drawGizmos = true;
        [SerializeField] private float _gizmoConeDistance = 10f;
        [SerializeField] private Color _gizmoConeColor = new Color(1f, 1f, 0f, 0.2f);
        [SerializeField] private Color _gizmoBestColor = Color.green;
        [SerializeField] private Color _gizmoCandidateColor = new Color(1f, 1f, 1f, 0.25f);

        public Vector3? FindBestAnchorPoint(Vector3 playerPos, Vector3 forward)
        {
            Vector3? best = null;
            float bestScore = -1f;

            for (int i = 0; i < _raysPerDirection; i++)
            {
                float angleY = (i / (float)_raysPerDirection) * 360f;

                Vector3 dir = Quaternion.Euler(0, angleY, 0) * forward;
                dir.y = 0.2f;
                dir.Normalize();

                if (Physics.Raycast(playerPos, dir, out RaycastHit hit, _maxDistance, _anchorLayer))
                {
                    Vector3 candidate = hit.point;
                    Vector3 toAnchor = candidate - playerPos;
                    float distance = toAnchor.magnitude;

                    if (distance < _minDistance || distance > _maxDistance)
                    {
                        continue;
                    }

                    if (candidate.y < playerPos.y + _minHeightAbovePlayer)
                    {
                        continue;
                    }

                    if (candidate.y > playerPos.y + _maxHeightAbovePlayer)
                    {
                        continue;
                    }

                    Vector3 dirToAnchor = toAnchor.normalized;
                    float angleToCam = Vector3.Angle(forward, dirToAnchor);

                    if (angleToCam > _maxAngleFromCamera)
                    {
                        continue;
                    }

                    float forwardScore = Mathf.Cos(angleToCam * Mathf.Deg2Rad) * _forwardBias;
                    float heightScore = (candidate.y - playerPos.y) * _heightBias;
                    float distancePenalty = -distance * _distancePenalty;

                    float score = forwardScore + heightScore + distancePenalty;

                    if (score > bestScore)
                    {
                        bestScore = score;
                        best = candidate;
                    }
                }
            }

            return best;
        }

        // ==================== GIZMOS ====================

        private void OnDrawGizmosSelected()
        {
            if (!_drawGizmos)
            {
                return;
            }

            Vector3 playerPos = transform.position;
            Vector3 forward = Camera.main != null ? Camera.main.transform.forward : transform.forward;

            Gizmos.color = _gizmoConeColor;
            DrawCone(playerPos, forward, _gizmoConeDistance, _maxAngleFromCamera);

            Gizmos.color = new Color(0f, 1f, 1f, 0.1f);
            DrawCircleOnGround(playerPos, _maxDistance);

            Vector3? best = null;
            float bestScore = -1f;

            for (int i = 0; i < _raysPerDirection; i++)
            {
                float angleY = (i / (float)_raysPerDirection) * 360f;
                Vector3 dir = Quaternion.Euler(0, angleY, 0) * forward;
                dir.y = 0.2f;
                dir.Normalize();

                if (Physics.Raycast(playerPos, dir, out RaycastHit hit, _maxDistance, _anchorLayer))
                {
                    Vector3 candidate = hit.point;
                    Vector3 toAnchor = candidate - playerPos;
                    float distance = toAnchor.magnitude;

                    if (distance < _minDistance || distance > _maxDistance)
                    {
                        continue;
                    }

                    if (candidate.y < playerPos.y + _minHeightAbovePlayer)
                    {
                        continue;
                    }

                    if (candidate.y > playerPos.y + _maxHeightAbovePlayer)
                    {
                        continue;
                    }

                    Vector3 dirToAnchor = toAnchor.normalized;
                    float angleToCam = Vector3.Angle(forward, dirToAnchor);
                    if (angleToCam > _maxAngleFromCamera)
                    {
                        continue;
                    }

                    float forwardScore = Mathf.Cos(angleToCam * Mathf.Deg2Rad) * _forwardBias;
                    float heightScore = (candidate.y - playerPos.y) * _heightBias;
                    float distancePenalty = -distance * _distancePenalty;
                    float score = forwardScore + heightScore + distancePenalty;

                    Gizmos.color = _gizmoCandidateColor;
                    Gizmos.DrawSphere(candidate, 0.2f);
                    Gizmos.DrawLine(playerPos, candidate);

                    if (score > bestScore)
                    {
                        bestScore = score;
                        best = candidate;
                    }
                }
            }

            if (best.HasValue)
            {
                Gizmos.color = _gizmoBestColor;
                Gizmos.DrawSphere(best.Value, 0.4f);
                Gizmos.DrawLine(playerPos, best.Value);
            }
        }

        private void DrawCone(Vector3 origin, Vector3 forward, float distance, float angleDeg)
        {
            int segments = 20;
            float halfAngle = angleDeg * 0.5f * Mathf.Deg2Rad;
            float radius = Mathf.Tan(halfAngle) * distance;
            Vector3 up = Vector3.up;
            Vector3 right = Vector3.Cross(forward, up).normalized;
            up = Vector3.Cross(right, forward).normalized;
            Vector3 endCenter = origin + forward * distance;

            for (int i = 0; i < segments; i++)
            {
                float a1 = (i / (float)segments) * Mathf.PI * 2f;
                float a2 = ((i + 1) / (float)segments) * Mathf.PI * 2f;
                Vector3 p1 = endCenter + (right * Mathf.Cos(a1) + up * Mathf.Sin(a1)) * radius;
                Vector3 p2 = endCenter + (right * Mathf.Cos(a2) + up * Mathf.Sin(a2)) * radius;
                Gizmos.DrawLine(p1, p2);
                Gizmos.DrawLine(origin, p1);
            }
        }

        private void DrawCircleOnGround(Vector3 center, float radius)
        {
            int segments = 32;
            Vector3 prev = center + new Vector3(radius, 0f, 0f);
            for (int i = 1; i <= segments; i++)
            {
                float angle = (i / (float)segments) * Mathf.PI * 2f;
                Vector3 next = center + new Vector3(Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius);
                Gizmos.DrawLine(prev, next);
                prev = next;
            }
        }
    }
}