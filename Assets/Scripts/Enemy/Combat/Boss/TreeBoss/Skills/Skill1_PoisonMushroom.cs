using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// Skill 1 — Triệu Hồi Nấm Độc:
/// Spawn 2–3 nấm tại vị trí ngẫu nhiên quanh boss (vành khăn).
/// Mỗi nấm tự đếm giờ → nổ → spawn vùng khí độc DoT.
/// Gắn lên prefab Boss_TreeEnt cùng TreeBossController.
/// </summary>
public class Skill1_PoisonMushroom : MonoBehaviour
{
    [Header("Prefab")]
    [Tooltip("Prefab nấm độc — có PoisonMushroomEntity script.")]
    public GameObject mushroomPrefab;

    [Header("Spawn")]
    [Tooltip("Số nấm spawn mỗi lần dùng skill.")]
    [Range(1, 6)]
    public int mushroomCount = 3;

    [Tooltip("Khoảng cách tối thiểu từ boss → nấm không spawn sát chân.")]
    public float minSpawnDist = 1.8f;

    [Tooltip("Bán kính tối đa spawn nấm quanh boss.")]
    public float spawnRadius = 5f;

    [Tooltip("Khoảng cách tối thiểu giữa 2 nấm (tránh chồng lên nhau).")]
    public float minDistBetween = 1.5f;

    // ─── Gọi từ TreeBossController ────────────────────────────────────────────
    public void Execute(bool isEnraged = false)
    {
        if (mushroomPrefab == null)
        {
            Debug.LogError("[Skill1_PoisonMushroom] Chưa gán mushroomPrefab!");
            return;
        }

        GetComponent<BossAudio>()?.PlaySkill1Start();

        int targetCount = isEnraged ? mushroomCount * 2 : mushroomCount;

        List<Vector3> spawnedPos = new();
        int maxAttempts = targetCount * 6;
        int attempts    = 0;
        int spawned     = 0;

        while (spawned < targetCount && attempts < maxAttempts)
        {
            attempts++;

            float   dist   = Random.Range(minSpawnDist, spawnRadius);
            Vector2 dir    = Random.insideUnitCircle.normalized;
            Vector3 spawnPos = transform.position + (Vector3)(dir * dist);

            // Kiểm tra cách nấm khác đủ xa
            bool tooClose = false;
            foreach (Vector3 existing in spawnedPos)
            {
                if (Vector3.Distance(spawnPos, existing) < minDistBetween)
                {
                    tooClose = true;
                    break;
                }
            }
            if (tooClose) continue;

            spawnedPos.Add(spawnPos);
            Instantiate(mushroomPrefab, spawnPos, Quaternion.identity);
            spawned++;
        }

        Debug.Log($"[Skill1_PoisonMushroom] Spawn {spawned}/{targetCount} nấm {(isEnraged ? "(⚡ Phase 2: x2 Nấm)" : "")}");
    }

    // ─── Gizmos ───────────────────────────────────────────────────────────────
    void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(0.6f, 0.2f, 0.8f, 0.4f);
        Gizmos.DrawWireSphere(transform.position, spawnRadius);

        Gizmos.color = new Color(1f, 0.8f, 0f, 0.5f);
        Gizmos.DrawWireSphere(transform.position, minSpawnDist);
    }
}
