using UnityEngine;
using System.Collections;

/// <summary>
/// Gắn lên prefab PoisonMushroom.
/// Nấm đứng yên → warningDuration giây (cảnh báo) → nổ → spawn PoisonZone.
///
/// Prefab setup:
///   - SpriteRenderer + Animator (states: Idle, Explode)
///   - PoisonMushroomEntity (script này)
/// </summary>
public class PoisonMushroomEntity : MonoBehaviour
{
    [Header("Prefab")]
    [Tooltip("Prefab vùng khí độc spawn sau khi nấm nổ.")]
    public GameObject poisonZonePrefab;

    [Header("Timing")]
    [Tooltip("Thời gian nấm đứng (có thể nhấp nháy cảnh báo) trước khi nổ.")]
    public float warningDuration = 1.5f;

    [Tooltip("Thời gian animation nổ trước khi spawn zone.")]
    public float explodeAnimDuration = 0.5f;

    // Animator trigger names
    private const string ANIM_EXPLODE = "Explode";

    private Animator anim;

    void Start()
    {
        anim = GetComponent<Animator>();
        StartCoroutine(LifeCycleRoutine());
    }

    private IEnumerator LifeCycleRoutine()
    {
        // Phase 1: Nấm đứng idle (warning)
        yield return new WaitForSeconds(warningDuration);

        // Phase 2: Trigger animation nổ
        if (anim != null)
            anim.SetTrigger(ANIM_EXPLODE);

        yield return new WaitForSeconds(explodeAnimDuration);

        // Phase 3: Spawn vùng khí độc tại vị trí nấm
        if (poisonZonePrefab != null)
            Instantiate(poisonZonePrefab, transform.position, Quaternion.identity);
        else
            Debug.LogWarning("[PoisonMushroomEntity] Chưa gán poisonZonePrefab!");

        // Hủy nấm
        Destroy(gameObject);
    }
}
