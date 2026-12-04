using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// Gắn lên prefab PoisonZone.
/// Vùng khí độc tồn tại zoneDuration giây, gây sát thương DoT cho Player đứng trong đó.
/// Tự Destroy sau zoneDuration.
///
/// Prefab setup:
///   - SpriteRenderer + Animator (loop idle)
///   - CircleCollider2D (isTrigger = true, radius ~1.2)
///   - PoisonZoneEffect (script này)
/// </summary>
public class PoisonZoneEffect : MonoBehaviour
{
    [Header("Damage")]
    [Tooltip("Sát thương mỗi tick khi player đứng trong vùng độc.")]
    public int damagePerTick = 5;

    [Tooltip("Giây giữa 2 tick damage liên tiếp.")]
    public float tickInterval = 0.5f;

    [Header("Duration")]
    [Tooltip("Vùng khí độc tồn tại bao lâu (giây) rồi tự tan.")]
    public float zoneDuration = 3f;

    // Theo dõi thời điểm hit cuối của từng collider (chống spam damage)
    private readonly Dictionary<Collider2D, float> hitTimers = new();

    void Start()
    {
        Destroy(gameObject, zoneDuration);
    }

    // ─── Damage khi player đứng trong trigger ────────────────────────────────
    void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;

        // Thông báo UI: player đang trong vùng độc
        PlayerStatusManager.Instance?.ApplyEffect(
            StatusEffectType.Poison,
            StatusEffect.PERMANENT_DURATION);
    }

    void OnTriggerStay2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;

        float now = Time.time;
        if (hitTimers.TryGetValue(other, out float lastHit) && now - lastHit < tickInterval)
            return;

        PlayerStats ps = other.GetComponent<PlayerStats>();
        if (ps != null)
        {
            ps.TakeDamage(damagePerTick);
            Debug.Log($"[PoisonZone] Gây độc player: {damagePerTick} dmg/tick");
        }

        hitTimers[other] = now;
    }

    void OnTriggerExit2D(Collider2D other)
    {
        hitTimers.Remove(other);

        if (!other.CompareTag("Player")) return;

        // Player ra khỏi vùng độc → tắt icon
        PlayerStatusManager.Instance?.RemoveEffect(StatusEffectType.Poison);
    }

    // ─── Gizmos ──────────────────────────────────────────────────────────────
    void OnDrawGizmos()
    {
        Gizmos.color = new Color(0.5f, 0f, 0.8f, 0.3f);
        CircleCollider2D col = GetComponent<CircleCollider2D>();
        if (col != null)
            Gizmos.DrawSphere(transform.position, col.radius);
    }
}
