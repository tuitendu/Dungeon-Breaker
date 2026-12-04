using UnityEngine;

/// <summary>
/// Skill 2 — Phún Nhựa Cây:
/// Bắn orbCount viên nhựa theo hình rẻ quạt về phía Player.
/// Mỗi viên nhựa (SapProjectile) khi chạm đất → spawn SapHazard (vùng làm chậm).
/// Gắn lên prefab Boss_TreeEnt cùng TreeBossController.
/// </summary>
public class Skill2_SapSpray : MonoBehaviour
{
    [Header("Prefab")]
    [Tooltip("Prefab viên nhựa bay — có SapProjectile script.")]
    public GameObject sapProjectilePrefab;

    [Header("Fan Shot")]
    [Tooltip("Số viên nhựa bắn mỗi lần (thường là 3).")]
    [Range(1, 7)]
    public int orbCount = 3;

    [Tooltip("Góc lệch (độ) giữa mỗi viên. VD: 20 → bắn tại -20, 0, +20.")]
    [Range(5f, 45f)]
    public float spreadAngle = 20f;

    [Header("Projectile Stats")]
    public float projectileSpeed = 6f;
    public int   damage          = 15;
    public float maxRange        = 12f;
    public float lifetime        = 3f;

    // ─── Gọi từ TreeBossController ────────────────────────────────────────────
    public void Execute(Transform playerTransform, bool isEnraged = false)
    {
        if (sapProjectilePrefab == null)
        {
            Debug.LogError("[Skill2_SapSpray] Chưa gán sapProjectilePrefab!");
            return;
        }
        if (playerTransform == null)
        {
            Debug.LogWarning("[Skill2_SapSpray] playerTransform null, không bắn.");
            return;
        }

        GetComponent<BossAudio>()?.PlaySkill2Start();

        int targetCount = isEnraged ? orbCount * 2 : orbCount;

        // Tính hướng boss → player
        Vector2 baseDir = (playerTransform.position - transform.position).normalized;
        float baseAngle = Mathf.Atan2(baseDir.y, baseDir.x) * Mathf.Rad2Deg;

        // Tính góc bắt đầu để các viên được căn giữa về phía player
        float startAngle = baseAngle - spreadAngle * (targetCount - 1) / 2f;

        for (int i = 0; i < targetCount; i++)
        {
            float   angle = startAngle + spreadAngle * i;
            float   rad   = angle * Mathf.Deg2Rad;
            Vector2 dir   = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));

            GameObject proj = Instantiate(sapProjectilePrefab, transform.position, Quaternion.identity);
            SapProjectile sp = proj.GetComponent<SapProjectile>();
            if (sp != null)
            {
                sp.direction = dir;
                sp.speed     = projectileSpeed;
                sp.damage    = damage;
                sp.maxRange  = maxRange;
                sp.lifetime  = lifetime;
            }
        }

        Debug.Log($"[Skill2_SapSpray] Bắn {targetCount} viên nhựa {(isEnraged ? "(⚡ Phase 2: x2 Đạn)" : "")}, spread={spreadAngle}°");
    }

    // ─── Gizmos ───────────────────────────────────────────────────────────────
    void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(0.8f, 0.5f, 0.1f, 0.6f);
        float baseAngle = 0f; // preview thẳng phải
        float startAngle = baseAngle - spreadAngle * (orbCount - 1) / 2f;

        for (int i = 0; i < orbCount; i++)
        {
            float angle = startAngle + spreadAngle * i;
            float rad   = angle * Mathf.Deg2Rad;
            Vector3 dir = new Vector3(Mathf.Cos(rad), Mathf.Sin(rad));
            Gizmos.DrawRay(transform.position, dir * 3f);
        }
    }
}
