using UnityEngine;
using RPG.UI.Minimap;

namespace RPG.Tutorial
{
    /// <summary>
    /// Mũi tên chỉ đường 2D bay quanh chân Player trong thế giới thực để dẫn tới NPC, cửa phòng hoặc Bãi Quái.
    /// Tự ẩn khi Player tới sát mục tiêu hoặc khi đang mở Bản đồ / UI modal.
    /// </summary>
    public class TutorialWaypointArrow : MonoBehaviour
    {
        [SerializeField] private float orbitRadius     = 1.45f;
        [SerializeField] private float hideDistance    = 1.85f;
        [SerializeField] private float pulseAmplitude  = 0.14f;
        [SerializeField] private float pulseSpeed      = 6.5f;
        [SerializeField] private Color arrowColor      = new Color(1f, 0.90f, 0.22f, 0.96f);

        private SpriteRenderer _spriteRenderer;
        private Transform      _playerTransform;
        private Transform      _targetTransform;
        private Vector3        _fixedWorldPos;
        private bool           _hasTarget;
        private bool           _useFixedPos;
        private bool           _suppressed;

        private void Awake()
        {
            EnsureRenderer();
        }

        private void EnsureRenderer()
        {
            if (_spriteRenderer != null) return;

            _spriteRenderer = GetComponent<SpriteRenderer>();
            if (_spriteRenderer == null)
                _spriteRenderer = gameObject.AddComponent<SpriteRenderer>();

            _spriteRenderer.sprite           = MinimapIconSprites.GetEdgeArrow();
            _spriteRenderer.color            = arrowColor;
            _spriteRenderer.sortingLayerName = "Entities";
            _spriteRenderer.sortingOrder     = 500;
            transform.localScale             = new Vector3(0.95f, 0.95f, 1f);
            _spriteRenderer.enabled          = false;
        }

        public void SetPlayer(Transform player)
        {
            _playerTransform = player;
        }

        public void SetTarget(Transform target)
        {
            _targetTransform = target;
            _useFixedPos     = false;
            _hasTarget       = target != null;
            EnsureRenderer();
        }

        public void SetWorldPosition(Vector3 worldPos)
        {
            _targetTransform = null;
            _fixedWorldPos   = worldPos;
            _useFixedPos     = true;
            _hasTarget       = true;
            EnsureRenderer();
        }

        public void ClearTarget()
        {
            _hasTarget       = false;
            _targetTransform = null;
            if (_spriteRenderer != null)
                _spriteRenderer.enabled = false;
        }

        public void SetSuppressed(bool suppressed)
        {
            _suppressed = suppressed;
            if (suppressed && _spriteRenderer != null)
                _spriteRenderer.enabled = false;
        }

        private void LateUpdate()
        {
            EnsureRenderer();

            if (_suppressed || !_hasTarget || _playerTransform == null)
            {
                _spriteRenderer.enabled = false;
                return;
            }

            if (MinimapController.Instance != null && MinimapController.Instance.IsFullMapOpen)
            {
                _spriteRenderer.enabled = false;
                return;
            }

            if (!_useFixedPos && _targetTransform == null)
            {
                _spriteRenderer.enabled = false;
                return;
            }

            Vector3 targetPos = _useFixedPos ? _fixedWorldPos : _targetTransform.position;
            Vector2 delta     = new Vector2(targetPos.x - _playerTransform.position.x,
                                            targetPos.y - _playerTransform.position.y);
            float dist = delta.magnitude;

            if (dist <= hideDistance || dist < 0.01f)
            {
                _spriteRenderer.enabled = false;
                return;
            }

            Vector2 dir = delta / dist;
            float pulse = Mathf.Sin(Time.unscaledTime * pulseSpeed) * pulseAmplitude;
            float r     = orbitRadius + pulse;

            transform.position = new Vector3(
                _playerTransform.position.x + dir.x * r,
                _playerTransform.position.y + dir.y * r,
                0f
            );

            float angleDeg = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg - 90f;
            transform.rotation = Quaternion.Euler(0f, 0f, angleDeg);

            float alpha = 0.78f + 0.22f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * pulseSpeed));
            _spriteRenderer.color   = new Color(arrowColor.r, arrowColor.g, arrowColor.b, alpha);
            _spriteRenderer.enabled = true;
        }
    }
}

