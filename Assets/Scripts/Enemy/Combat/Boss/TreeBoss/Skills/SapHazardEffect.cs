using UnityEngine;

/// <summary>
/// Gắn lên prefab SapHazard (vùng nhựa cây làm chậm).
/// Player bước vào → tốc độ giảm còn slowMultiplier.
/// Player bước ra → tốc độ phục hồi bình thường.
/// Tự Destroy sau hazardDuration giây.
///
/// Prefab setup:
///   - SpriteRenderer + Animator (4 frame bubble loop)
///   - CircleCollider2D (isTrigger = true, radius ~1.0)
///   - SapHazardEffect (script này)
/// </summary>
public class SapHazardEffect : MonoBehaviour
{
    [Header("Slow")]
    [Tooltip("Hệ số tốc độ khi đứng trong vùng nhựa. 0.4 = chậm 60%.")]
    [Range(0.1f, 0.9f)]
    public float slowMultiplier = 0.4f;

    [Header("Duration")]
    [Tooltip("Vùng nhựa tồn tại bao lâu (giây) rồi tan.")]
    public float hazardDuration = 4f;

    // Cache để khôi phục đúng player đang bị slow
    private PlayerMove _playerMove;

    void Start()
    {
        Destroy(gameObject, hazardDuration);
    }

    void OnDestroy()
    {
        // Đảm bảo khôi phục speed khi zone bị destroy (hết giờ hoặc bị xóa sớm)
        _playerMove?.SetSpeedMultiplier(1f);
    }

    // ─── Vào vùng nhựa ───────────────────────────────────────────────────────
    void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;

        _playerMove = other.GetComponent<PlayerMove>();
        _playerMove?.SetSpeedMultiplier(slowMultiplier);

        PlayerStatusManager.Instance?.ApplyEffect(
            StatusEffectType.Slow,
            StatusEffect.PERMANENT_DURATION);

        Debug.Log($"[SapHazard] Player bước vào nhựa — tốc độ x{slowMultiplier}");
    }

    // ─── Ra khỏi vùng nhựa ───────────────────────────────────────────────────
    void OnTriggerExit2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;

        _playerMove?.SetSpeedMultiplier(1f);
        _playerMove = null;

        PlayerStatusManager.Instance?.RemoveEffect(StatusEffectType.Slow);
        Debug.Log("[SapHazard] Player ra khỏi nhựa — tốc độ phục hồi.");
    }

    // ─── Gizmos ──────────────────────────────────────────────────────────────
    void OnDrawGizmos()
    {
        Gizmos.color = new Color(0.8f, 0.5f, 0.1f, 0.3f);
        CircleCollider2D col = GetComponent<CircleCollider2D>();
        if (col != null)
            Gizmos.DrawSphere(transform.position, col.radius);
    }
}
