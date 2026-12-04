using UnityEngine;
using Pathfinding;

/// <summary>
/// Tree Boss Controller — Boss Ma Cây xoay vòng 3 kỹ năng combo vô cùng khó chịu:
///   Skill 1: Triệu Hồi Nấm Độc — Spawn nấm ngẫu nhiên quanh boss (x2 khi HP <= 50%)
///   Skill 2: Phún Nhựa Cây   — Bắn đạn nhựa rẻ quạt làm chậm 60% (x2 khi HP <= 50%)
///   Skill 3: Ám Sát Cận Chiến — Vung đòn quật đánh thường gây 50+ sát thương khi áp sát Player
///
/// Hỗ trợ cả TopDownAnimator + AIPath lẫn tự di chuyển trực tiếp qua Transform.
/// </summary>
public class TreeBossController : MonoBehaviour
{
    // ─── State ────────────────────────────────────────────────────────────────
    private enum BossState { Idle, Casting }
    private BossState state = BossState.Idle;

    // ─── References ───────────────────────────────────────────────────────────
    [Header("Target")]
    [Tooltip("Để trống — tự tìm theo tag Player.")]
    public Transform targetPlayer;

    [Header("Range")]
    [Tooltip("Player bước vào phạm vi này → boss bắt đầu kích hoạt & tung skill.")]
    public float activationRange   = 10f;

    [Tooltip("Player ra khỏi phạm vi này → boss dừng về Idle.")]
    public float deactivationRange = 13f;

    [Header("Movement (Di Chuyển)")]
    [Tooltip("Tick chọn để cho phép Boss vừa di chuyển vừa tung chiêu. Bỏ tích nếu muốn Boss đứng yên.")]
    public bool allowMovement = true;

    [Tooltip("Khoảng cách dừng lại để đứng từ xa bắn skill (m). Đứng ngoài khoảng này sẽ di chuyển lại gần.")]
    public float stoppingDistance = 3.5f;

    [Tooltip("Tốc độ di chuyển (0 = tự đọc từ EnemyStatsData.moveSpeed).")]
    public float customMoveSpeed = 0f;

    [Header("Melee Basic Attack (Đánh Thường Cận Chiến)")]
    [Tooltip("Tick chọn để Boss tung đòn đánh thường quật cận chiến khi áp sát Player.")]
    public bool enableMeleeAttack = true;

    [Tooltip("Khoảng cách tối đa để tung đòn đánh thường cận chiến (m).")]
    public float meleeRange = 2.2f;

    [Tooltip("Sát thương đòn đánh thường (0 = tự đọc từ EnemyStats.Attack = 50 HP).")]
    public int meleeDamage = 0;

    [Tooltip("Thời gian phát animation đòn đánh thường (giây).")]
    public float meleeAnimDuration = 0.8f;

    [Header("Skill Timing")]
    [Tooltip("Thời gian mỗi skill kéo dài (giây).")]
    public float skillDuration = 3.5f;

    [Tooltip("Khoảng dừng ngắn giữa các skill (giây).")]
    public float betweenSkillPause = 0.8f;

    [Header("Animation Duration Per Skill")]
    [Tooltip("Skill 1: animation Attack giữ trong bao lâu.")]
    public float skill1AnimDuration = 1.2f;
    [Tooltip("Skill 2: animation Attack ngắn rồi về Idle.")]
    public float skill2AnimDuration = 0.8f;

    // ─── Components ───────────────────────────────────────────────────────────
    private Animator               anim;
    private Skill1_PoisonMushroom  skill1;
    private Skill2_SapSpray        skill2;
    private BossAudio              _audio;
    private EnemyStats             _stats;
    private AIPath                 _aiPath;
    private TopDownAnimator        _topDownAnim;

    // ─── Runtime ──────────────────────────────────────────────────────────────
    private int   currentSkillIndex   = 0;
    private float skillTimer          = 0f;
    private bool  isBetweenSkill      = false;
    private float pauseTimer          = 0f;
    private bool  skillFiredThisCycle = false;
    private float attackAnimTimer     = 0f;

    // ─── Unity Lifecycle ──────────────────────────────────────────────────────
    void Start()
    {
        anim         = GetComponent<Animator>();
        skill1       = GetComponent<Skill1_PoisonMushroom>();
        skill2       = GetComponent<Skill2_SapSpray>();
        _audio       = GetComponent<BossAudio>();
        _stats       = GetComponent<EnemyStats>();
        _aiPath      = GetComponent<AIPath>();
        _topDownAnim = GetComponent<TopDownAnimator>();

        // Tắt script tấn công quái thường (vì Boss dùng hệ thống skill riêng)
        var normalAtk = GetComponent<EnemyAttackController>();
        if (normalAtk != null) normalAtk.enabled = false;

        // Tự động chống trôi vật lý (Drifting) & chống xoay nghiêng Sprite 2D
        var rb = GetComponent<Rigidbody2D>();
        if (rb != null)
        {
            rb.freezeRotation = true;
            rb.angularDamping = 10f;
            rb.linearDamping  = 10f;
        }

        if (_aiPath != null)
        {
            _aiPath.enableRotation = false;           // Tắt AIPath tự xoay Z axis trong 2D
            _aiPath.slowWhenNotFacingTarget = false;  // Tắt hãm phanh khi không xoay đúng hướng 3D
            _aiPath.orientation = OrientationMode.YAxisForward; // Chuyển sang 2D mode
        }

        if (targetPlayer == null)
        {
            GameObject p = GameObject.FindGameObjectWithTag("Player");
            if (p != null) targetPlayer = p.transform;
        }
    }

    void Update()
    {
        // Tự dừng khi boss chết
        if (_stats != null && _stats.IsDead)
        {
            if (_aiPath != null) _aiPath.canMove = false;
            return;
        }
        if (targetPlayer == null) return;

        float dist = Vector2.Distance(transform.position, targetPlayer.position);

        switch (state)
        {
            case BossState.Idle:    UpdateIdle(dist);    break;
            case BossState.Casting: UpdateCasting(dist); break;
        }
    }

    // ─── State: IDLE ──────────────────────────────────────────────────────────
    void UpdateIdle(float dist)
    {
        if (_aiPath != null) _aiPath.canMove = false;

        if (anim != null && _topDownAnim == null)
        {
            anim.SetBool("IsAttacking", false);
            anim.SetBool("IsMoving", false);
        }

        if (dist <= activationRange)
        {
            state                = BossState.Casting;
            skillTimer           = 0f;
            skillFiredThisCycle  = false;
            isBetweenSkill       = false;
            _audio?.PlayIntro();
            _audio?.PlayBossBGM();
            Debug.Log("[TreeBoss] Player đến gần — Boss xuất chiến!");
        }
    }

    // ─── State: CASTING ───────────────────────────────────────────────────────
    void UpdateCasting(float dist)
    {
        if (dist > deactivationRange)
        {
            state               = BossState.Idle;
            isBetweenSkill      = false;
            skillFiredThisCycle = false;
            skillTimer          = 0f;
            attackAnimTimer     = 0f;

            if (_aiPath != null) _aiPath.canMove = false;

            if (anim != null && _topDownAnim == null)
            {
                anim.SetBool("IsAttacking", false);
                anim.SetBool("IsMoving", false);
            }
            _audio?.RestoreBGM();
            Debug.Log("[TreeBoss] Player ra xa — Boss dừng về Idle.");
            return;
        }

        FaceTarget();

        // 1. Xử lý Di Chuyển đuổi theo Player
        // Nếu ở tầm áp sát (dist <= meleeRange) hoặc đang phát animation tấn công thì dừng lại quật đòn
        bool shouldMove = allowMovement && (dist > (enableMeleeAttack ? meleeRange : stoppingDistance)) && (attackAnimTimer <= 0f);
        float speed = customMoveSpeed > 0f ? customMoveSpeed : (_stats?.baseStats != null ? _stats.baseStats.moveSpeed : 1.8f);

        if (_aiPath != null)
        {
            _aiPath.maxSpeed = speed;
            _aiPath.destination = targetPlayer.position;
            _aiPath.canMove = shouldMove;
            _aiPath.isStopped = !shouldMove;

            if (!shouldMove && anim != null)
            {
                anim.SetBool("IsMoving", false);
            }
        }
        else if (shouldMove)
        {
            Vector2 newPos = Vector2.MoveTowards(transform.position, targetPlayer.position, speed * Time.deltaTime);
            transform.position = new Vector3(newPos.x, newPos.y, transform.position.z);

            if (anim != null) anim.SetBool("IsMoving", true);
        }
        else
        {
            if (anim != null) anim.SetBool("IsMoving", false);
        }

        // 2. Nghỉ ngắn giữa các skill
        if (isBetweenSkill)
        {
            if (anim != null) anim.SetBool("IsAttacking", false);
            pauseTimer -= Time.deltaTime;
            if (pauseTimer <= 0f)
            {
                isBetweenSkill      = false;
                skillTimer          = 0f;
                skillFiredThisCycle = false;
            }
            return;
        }

        // 3. Kích hoạt kỹ năng 1 lần mỗi chu kỳ
        if (!skillFiredThisCycle)
        {
            FireCurrentSkill(dist);
            skillFiredThisCycle = true;
        }

        // 4. Animation Attack
        if (attackAnimTimer > 0f)
        {
            attackAnimTimer -= Time.deltaTime;
            if (anim != null) anim.SetBool("IsAttacking", true);
        }
        else
        {
            if (anim != null) anim.SetBool("IsAttacking", false);
        }

        // 5. Đếm thời gian skill → chuyển chiêu kế tiếp
        skillTimer += Time.deltaTime;
        if (skillTimer >= skillDuration)
        {
            int totalSkills = enableMeleeAttack ? 3 : 2;
            currentSkillIndex = (currentSkillIndex + 1) % totalSkills;
            isBetweenSkill    = true;
            pauseTimer        = betweenSkillPause;
            Debug.Log($"[TreeBoss] ── Chuyển sang Skill {currentSkillIndex + 1} ──");
        }
    }

    // ─── Xoay vòng kỹ năng ────────────────────────────────────────────────────
    void FireCurrentSkill(float distToPlayer)
    {
        // Kiểm tra Boss còn <= 50% máu (Nổ điên / Phase 2)
        bool isEnraged = false;
        if (_stats != null && _stats.baseStats != null && _stats.baseStats.maxHP > 0)
        {
            isEnraged = ((float)_stats.currentHP / _stats.baseStats.maxHP) <= 0.5f;
        }

        // Nếu Player đứng ngay sát rạt (dist <= meleeRange) và bật đánh thường -> ưu tiên quật cận chiến!
        if (enableMeleeAttack && distToPlayer <= meleeRange)
        {
            ExecuteMeleeAttack(isEnraged);
            return;
        }

        switch (currentSkillIndex)
        {
            case 0: // Skill 1: Triệu Hồi Nấm Độc (DoT)
                attackAnimTimer = skill1AnimDuration;
                if (skill1 != null) skill1.Execute(isEnraged);
                else Debug.LogWarning("[TreeBoss] Thiếu Skill1_PoisonMushroom!");
                break;

            case 1: // Skill 2: Phún Nhựa Cây (Làm Chậm)
                attackAnimTimer = skill2AnimDuration;
                if (skill2 != null) skill2.Execute(targetPlayer, isEnraged);
                else Debug.LogWarning("[TreeBoss] Thiếu Skill2_SapSpray!");
                break;

            case 2: // Skill 3: Ám Sát / Đánh Thường Cận Chiến
                ExecuteMeleeAttack(isEnraged);
                break;
        }
    }

    // ─── Đánh Thường Cận Chiến ─────────────────────────────────────────────
    void ExecuteMeleeAttack(bool isEnraged)
    {
        attackAnimTimer = isEnraged ? (meleeAnimDuration * 0.7f) : meleeAnimDuration;

        if (anim != null)
        {
            anim.SetBool("IsAttacking", true);
            anim.SetTrigger("Attack");       // Trigger chuẩn trong Animator
            anim.SetTrigger("AttackBasic");  // Trigger đánh thường
            anim.SetTrigger("MeleeAttack");  // Trigger phụ
            anim.SetTrigger("IsAttacking");  // Trigger dạng IsAttacking
        }

        _audio?.PlayTakeDamage(); // SFX vung đòn quật

        // Kích hoạt EnemyHitbox nếu có gắn child Hitbox
        var hitbox = GetComponentInChildren<EnemyHitbox>();
        if (hitbox != null)
        {
            hitbox.EnableHitbox();
            Invoke(nameof(DisableBossHitbox), 0.4f);
        }
        else
        {
            // Hoãn 0.3s để chờ Boss vung tay đánh rồi mới trừ máu Player (khớp Animation)
            StartCoroutine(DealMeleeDamageDelayed(isEnraged, 0.3f));
        }
    }

    private System.Collections.IEnumerator DealMeleeDamageDelayed(bool isEnraged, float delay)
    {
        yield return new WaitForSeconds(delay);

        if (targetPlayer != null)
        {
            float dist = Vector2.Distance(transform.position, targetPlayer.position);
            if (dist <= meleeRange + 1.2f)
            {
                int dmg = meleeDamage > 0 ? meleeDamage : (_stats != null ? _stats.Attack : 50);
                if (isEnraged) dmg = Mathf.RoundToInt(dmg * 1.5f); // Phase 2: +50% sát thương cận chiến!

                PlayerStats ps = targetPlayer.GetComponent<PlayerStats>();
                ps?.TakeDamage(dmg);
                Debug.Log($"[TreeBoss] ⚔️ ĐÁNH THƯỜNG CẬN CHIẾN: Quật Player {dmg} HP! {(isEnraged ? "(⚡ Phase 2: +50% Dame)" : "")}");
            }
        }
    }

    void DisableBossHitbox()
    {
        var hitbox = GetComponentInChildren<EnemyHitbox>();
        hitbox?.DisableHitbox();
    }

    // ─── Quay mặt về phía Player ──────────────────────────────────────────────
    void FaceTarget()
    {
        if (anim == null || targetPlayer == null) return;
        Vector2 dir = (targetPlayer.position - transform.position).normalized;
        anim.SetFloat("MoveX", dir.x);
        anim.SetFloat("MoveY", dir.y);
    }

    // ─── Gizmos ───────────────────────────────────────────────────────────────
    void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(0.2f, 0.8f, 0.2f, 0.8f);
        Gizmos.DrawWireSphere(transform.position, activationRange);

        Gizmos.color = new Color(1f, 0.2f, 0.2f, 0.4f);
        Gizmos.DrawWireSphere(transform.position, deactivationRange);

        Gizmos.color = new Color(1f, 0.8f, 0f, 0.6f);
        Gizmos.DrawWireSphere(transform.position, stoppingDistance);

        Gizmos.color = new Color(1f, 0f, 0f, 0.8f);
        Gizmos.DrawWireSphere(transform.position, meleeRange);
    }
}
