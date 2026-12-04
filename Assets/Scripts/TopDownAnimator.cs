using UnityEngine;
using Pathfinding;

[RequireComponent(typeof(AIPath))]
[RequireComponent(typeof(Animator))]
public class TopDownAnimator : MonoBehaviour
{
    private AIPath aiPath;
    private Animator anim;

    private Vector2 lastMoveDir = Vector2.down;

    // Thoi gian cho truoc khi chuyen sang Idle (tranh nhap nhay khi A* tinh lai duong)
    [SerializeField] private float idleDelay = 0.15f;
    private float idleTimer = 0f;
    private bool wasMoving = false;

    private EnemyStats enemyStats;
    private bool _hasIsAttacking; // cache: Animator có parameter IsAttacking không

    private void Awake()
    {
        aiPath      = GetComponent<AIPath>();
        anim        = GetComponent<Animator>();
        enemyStats  = GetComponent<EnemyStats>();

        // Kiểm tra 1 lần xem Animator có parameter 'IsAttacking' không
        _hasIsAttacking = false;
        if (anim != null)
        {
            foreach (var p in anim.parameters)
            {
                if (p.type == AnimatorControllerParameterType.Bool && p.name == "IsAttacking")
                {
                    _hasIsAttacking = true;
                    break;
                }
            }
        }
    }

    // Nguong de chuyen huong: truc nay phai > truc kia it nhat [threshold]%
    // Keep serialized threshold compatible with existing enemy prefabs.
    // Direction selection currently uses a fixed 0.1f dead-zone;
    // changing it would require animation gameplay regression tests.
#pragma warning disable CS0414
    [SerializeField] private float directionThreshold = 0.3f;
#pragma warning restore CS0414

    private void Update()
    {
        // ── Không update khi đã chết ──────────────────────────
        if (enemyStats != null && enemyStats.IsDead) return;
        if (!aiPath.enabled) return;  // aiPath bị tắt khi chết

        Vector2 velocity = aiPath.velocity;
        bool isMovingNow = aiPath.canMove && !aiPath.isStopped && velocity.sqrMagnitude > 0.1f;

        if (isMovingNow)
        {
            // Neu dang trong trang thai tan cong -> bo qua, de EnemyAttackController xu ly
            if (_hasIsAttacking && anim.GetBool("IsAttacking")) return;

            idleTimer = 0f;
            wasMoving = true;

            anim.SetBool("IsMoving", true);

            float absX = Mathf.Abs(velocity.x);
            float absY = Mathf.Abs(velocity.y);

            // Gán cả 2 trục độc lập. Nếu vận tốc trên trục đủ lớn thì coi như có đi hướng đó (cho phép đi chéo 8 hướng)
            float moveX = (absX > 0.1f) ? Mathf.Sign(velocity.x) : 0f;
            float moveY = (absY > 0.1f) ? Mathf.Sign(velocity.y) : 0f;

            lastMoveDir = new Vector2(moveX, moveY);
            if (lastMoveDir == Vector2.zero) lastMoveDir = Vector2.down; // Mac dinh quay xuong

            anim.SetFloat("MoveX", lastMoveDir.x);
            anim.SetFloat("MoveY", lastMoveDir.y);
        }
        else
        {
            if (wasMoving)
            {
                idleTimer += Time.deltaTime;
                if (idleTimer >= idleDelay)
                {
                    wasMoving = false;
                    anim.SetBool("IsMoving", false);
                }
                anim.SetFloat("MoveX", lastMoveDir.x);
                anim.SetFloat("MoveY", lastMoveDir.y);
            }
            else
            {
                anim.SetFloat("MoveX", lastMoveDir.x);
                anim.SetFloat("MoveY", lastMoveDir.y);
            }
        }
    }
}