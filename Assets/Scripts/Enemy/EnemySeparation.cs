using UnityEngine;

/// <summary>
/// Gan script nay vao Prefab cua Enemy (cung cho voi EnemyPatrol)
/// Script nay tao ra mot luc day nhe giua cac Enemy voi nhau de chung khong chum lai thanh 1 cuc.
/// </summary>
public class EnemySeparation : MonoBehaviour
{
    [Tooltip("Ban kinh phat hien cac con quai khac xung quanh")]
    public float separationRadius = 0.8f;

    [Tooltip("Luc day dat ra (cang cao day cang manh)")]
    public float separationForce = 1.5f;

    [Tooltip("Layer chua Enemy (thuong la Default hoac Enemy)")]
    public LayerMask enemyLayer;

    private Rigidbody2D rb;
    private Pathfinding.AIPath aiPath;

    private static Collider2D[] results = new Collider2D[10]; // Dung chung mang cap phat san, Zero GC
    private float checkTimer = 0f;
    private const float CHECK_INTERVAL = 0.15f; // Khong can quet vat ly moi frame (0.15s/lan la du)

    // Luu lai target push tu frame truoc de lam muot
    private Vector2 currentPushVelocity = Vector2.zero; 

    private void Awake()
    {
        rb     = GetComponent<Rigidbody2D>();
        aiPath = GetComponent<Pathfinding.AIPath>();
    }

    private void Update() 
    {
        checkTimer += Time.deltaTime;
        
        // Cứ 0.15 giây mới quét Collider xung quanh 1 lần để tối ưu Game
        if (checkTimer >= CHECK_INTERVAL)
        {
            checkTimer = 0f;
            CalculateSeparation();
        }

        if (currentPushVelocity != Vector2.zero && aiPath != null)
        {
            // Tránh xuyên tường bằng cách truyền vận tốc đẩy sang A* Pathfinding
            // AIPath sẽ thu thập lực này và thực hiện di chuyển một cách đồng bộ không bị rách frame vật lý.
            aiPath.Move(currentPushVelocity * Time.deltaTime);
            
            // Giảm dần lực (Damping)
            currentPushVelocity = Vector2.Lerp(currentPushVelocity, Vector2.zero, Time.deltaTime * 5f);
        }
    }

    private void CalculateSeparation()
    {
        // Dung NonAlloc -> KHONG GAY RAC BO NHO (No GC Spikes)
        // Reuse the existing Collider2D[10]; preserve LayerMask and trigger-query behavior.
        ContactFilter2D contactFilter = new ContactFilter2D();
        contactFilter.SetLayerMask(enemyLayer);
        contactFilter.useTriggers = Physics2D.queriesHitTriggers;
        int hitCount = Physics2D.OverlapCircle(transform.position, separationRadius, contactFilter, results);
        
        Vector2 separationVector = Vector2.zero;
        int count = 0;

        for (int i = 0; i < hitCount; i++)
        {
            Collider2D hit = results[i];

            // Bo qua chinh ban than no
            if (hit.gameObject != this.gameObject && hit.CompareTag(this.tag))
            {
                // Tinh toan huong day ra xa con quai kia
                Vector2 direction = transform.position - hit.transform.position;
                
                // Cang o gan thi luc day cang manh
                float distance = direction.magnitude;
                
                if (distance == 0)
                {
                    // Dang vo tinh dung long dung y xi toa do 0,0 cua nhau -> day random ra
                    Vector2 randomDir = new Vector2(Random.Range(-1f, 1f), Random.Range(-1f, 1f)).normalized;
                    separationVector += randomDir * 2f;
                    count++;
                }
                else if (distance < separationRadius)
                {
                    // Trong vung can thiet -> tinh separation
                    separationVector += (direction.normalized / distance);
                    count++;
                }
            }
        }

        // Áp dụng lực dạt ra cho Transform
        if (count > 0)
        {
            separationVector /= count; // Chia trung bình
            currentPushVelocity = separationVector * separationForce;
        }
    }

    // Ve vong tron vang trong Editor de de chinh ban kinh
    private void OnDrawGizmosSelected()
    {
        // Vong tron separation chinh (vang)
        Gizmos.color = new Color(1f, 0.9f, 0f, 0.4f);
        Gizmos.DrawWireSphere(transform.position, separationRadius);
    }
}

