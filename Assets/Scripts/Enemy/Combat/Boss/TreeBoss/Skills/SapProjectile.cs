using UnityEngine;

/// <summary>
/// Projectile nhựa cây của Skill2_SapSpray.
/// Bay theo hướng được gán, tự hủy khi: chạm Player (gây dame) | bay quá maxRange | hết lifetime.
/// Khi chạm đất (Ground/Obstacle) hoặc hết lifetime → spawn SapHazard (vùng làm chậm).
///
/// Prefab setup:
///   - SpriteRenderer + Animator (4 frame fly loop)
///   - CircleCollider2D (isTrigger = true, radius ~0.2)
///   - Rigidbody2D (Kinematic)
///   - SapProjectile (script này)
/// </summary>
public class SapProjectile : MonoBehaviour
{
    [Header("Prefab")]
    [Tooltip("Prefab vùng nhựa làm chậm — spawn tại điểm chạm đất.")]
    public GameObject sapHazardPrefab;

    // Gán từ Skill2_SapSpray
    [HideInInspector] public Vector2 direction = Vector2.right;
    [HideInInspector] public float   speed     = 6f;
    [HideInInspector] public int     damage    = 15;
    [HideInInspector] public float   maxRange  = 12f;
    [HideInInspector] public float   lifetime  = 3f;

    private bool    initialized = false;
    private Vector3 spawnPos;
    private bool    hasLanded   = false; // tránh spawn hazard 2 lần

    void Awake()
    {
        // Đảm bảo có Rigidbody2D Kinematic để tránh lag physics
        Rigidbody2D rb = GetComponent<Rigidbody2D>();
        if (rb == null)
        {
            rb = gameObject.AddComponent<Rigidbody2D>();
            rb.bodyType  = RigidbodyType2D.Kinematic;
            rb.simulated = true;
        }
    }

    void Start()
    {
        initialized = true;
        spawnPos    = transform.position;

        // Xoay sprite theo hướng bay
        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        transform.rotation = Quaternion.Euler(0f, 0f, angle);

        // Hủy sau lifetime (nếu không chạm gì thì cũng spawn hazard)
        Invoke(nameof(LandAndSpawnHazard), lifetime);
    }

    void Update()
    {
        if (!initialized || hasLanded) return;

        transform.Translate(direction.normalized * speed * Time.deltaTime, Space.World);

        // Tự hủy khi bay quá maxRange
        if (maxRange > 0f && Vector3.Distance(transform.position, spawnPos) >= maxRange)
            LandAndSpawnHazard();
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (hasLanded) return;

        if (other.CompareTag("Player"))
        {
            // Chạm player → gây dame, không spawn hazard
            PlayerStats ps = other.GetComponent<PlayerStats>();
            if (ps != null) ps.TakeDamage(damage);
            hasLanded = true;
            CancelInvoke();
            Destroy(gameObject);
        }
        else if (other.CompareTag("Ground") || other.CompareTag("Obstacle"))
        {
            LandAndSpawnHazard();
        }
    }

    /// <summary> Nhựa chạm đất → spawn vùng làm chậm rồi tự hủy. </summary>
    private void LandAndSpawnHazard()
    {
        if (hasLanded) return;
        hasLanded = true;
        CancelInvoke();

        if (sapHazardPrefab != null)
            Instantiate(sapHazardPrefab, transform.position, Quaternion.identity);
        else
            Debug.LogWarning("[SapProjectile] Chưa gán sapHazardPrefab!");

        Destroy(gameObject);
    }

    // ─── Gizmos ───────────────────────────────────────────────────────────────
    void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(0.8f, 0.5f, 0.1f, 0.7f);
        Gizmos.DrawRay(transform.position, (Vector3)direction.normalized * 1.5f);

        if (maxRange > 0f)
        {
            Gizmos.color = new Color(0.8f, 0.5f, 0.1f, 0.25f);
            Gizmos.DrawWireSphere(transform.position, maxRange);
        }
    }
}
