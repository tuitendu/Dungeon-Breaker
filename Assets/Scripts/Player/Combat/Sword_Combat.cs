using UnityEngine;
using System.Collections;

/// <summary>
/// Sword Combat — bộ chiêu thức dùng kiếm cho Player.
/// Khi isTransformed = false (Bình thường):
///   Basic: Chém cận chiến, Skill1: Chém bán nguyệt, Skill2: Buff ATK/DEF, Skill3: Kiếm xoay + bản lập
/// Khi isTransformed = true (Hiệp Sĩ Cao Cấp sau khi Chuyển Dạng):
///   Basic: Chém mạnh hơn 1.3x, Skill1: Sóng Kích Hoàng Kim (Projectile tầm xa)
///   Skill2: Cuồng Nổ & Buff Hoàng Kim (+100% ATK, +50% tốc chạy & giáp ảo 8s)
///   Skill3: Thánh Kiếm Giáng Thế — Cự kiếm từ trời cắm xuống đất nổ 500% ATK
/// </summary>
public class Sword_Combat : Player_CombatBase
{
    [Header("Sword Settings")]
    public float range = 1.5f;

    // ── Skill 3 bình thường (Kiếm Xoay) ─────────────────────────────────────
    [Header("Skill 3 Normal - Spinning Sword")]
    [Tooltip("Prefab chứa SpinningSwordEffect")]
    public GameObject spinningSwordPrefab;
    [Tooltip("Thời gian kiếm xoay tồn tại (giây)")]
    public float spinDuration = 4f;
    [Tooltip("Sát thương mỗi lần hit của kiếm xoay (x ATK của player)")]
    public float spinDamageMultiplier = 0.8f;
    private bool isSpinning = false;

    [Header("Buff Settings (Skill 2 Normal)")]
    public float buffDuration = 5f;
    public float atkBuffMultiplier = 1.5f;
    public float defBuffMultiplier = 1.5f;
    private bool isBuffing;
    private int originalATK;
    private int originalDEF;

    // ── Skill mới sau Chuyển Dạng ────────────────────────────────────────────
    [Header("=== TRANSFORMED SKILLS (Hiệp Sĩ Cao Cấp) ===")]

    [Header("Skill 1 Transformed — Sóng Kích Hoàng Kim")]
    [Tooltip("Prefab đạn Sóng Kích Hoàng Kim (Skill 1 Transformed)")]
    public GameObject goldenCrescentPrefab;
    [Tooltip("Tốc độ bay của đạn sóng kiếm vàng")]
    public float goldenWaveSpeed = 12f;

    [Header("Skill 2 Transformed — Buff Hoàng Kim")]
    [Tooltip("Thời gian Buff Hoàng Kim (giây)")]
    public float holyBuffDuration = 8f;
    [Tooltip("Prefab Vòng Tròn Phép xuất hiện dưới chân khi Buff Hoàng Kim.\n" +
             "Để trống → tự tạo vòng tròn LineRenderer vàng khi test.")]
    public GameObject holyBuffAuraPrefab;
    private bool isHolyBuffing;
    public override bool IsSkill2BuffActive => isHolyBuffing;
    private int originalATKHoly;
    private int originalDEFHoly;
    private float originalSpeedHoly;
    private HolyBuffAuraEffect _activeAura; // tham chiếu aura đang chạy để hủy nếu cần

    [Header("Skill 3 Transformed — Cự Kiếm Giáng Thế")]
    [Tooltip("Prefab Cự Kiếm Giáng Thế (Skill 3 Transformed Ultimate)")]
    public GameObject holyGiantSwordPrefab;
    [Tooltip("Bán kính nổ của Cự Kiếm Giáng Thế")]
    public float holyExplosionRadius = 4f;
    [Tooltip("Multiplier Dame của Cự Kiếm Giáng Thế (x ATK)")]
    public float holyDamageMultiplier = 5f;
    [Tooltip("Thời gian choáng quái sau Cự Kiếm Giáng Thế (giây)")]
    public float holyStunDuration = 2f;

    private PlayerStats  _playerStats;
    private PlayerAudio  _playerAudio;

    private void Reset()
    {
        // ── Cooldown dạng thường
        basicCooldown  = 0.5f;
        skill1Cooldown = 2.5f;
        skill2Cooldown = 8f;
        skill3Cooldown = 6f;
        skill4Cooldown = 15f;
        // ── Cooldown dạng Chuyển Dạng
        basicCooldownTransformed  = 0.4f;
        skill1CooldownTransformed = 3.0f;
        skill2CooldownTransformed = 12.0f;
        skill3CooldownTransformed = 15.0f;
        skill4CooldownTransformed = 20.0f;
    }

    protected override void Awake()
    {
        base.Awake();
        _playerStats = GetComponent<PlayerStats>();
        _playerAudio = GetComponent<PlayerAudio>();
    }

    // ===== BASIC ATTACK =====
    public override bool BasicAttack()
    {
        Collider2D[] hits = GetEnemiesInRange(range);
        if (hits.Length == 0) return false;

        // Sau Chuyển Dạng: dame cơ bản tăng 30%
        float multiplier = isTransformed ? 1.3f : 1f;
        int damage = Mathf.RoundToInt(stats.ATK * multiplier);

        foreach (var hit in hits)
        {
            EnemyStats enemy = hit.GetComponent<EnemyStats>();
            if (enemy != null) enemy.TakeDamage(damage);
        }

        Debug.Log(isTransformed ? "⚡ Knight Basic Slash +30%" : "Sword: Basic Slash");
        return true;
    }

    // ===== SKILL 1 =====
    public override bool Skill1()
    {
        // Dạng thường: chạy được trực tiếp
        // Dạng chuyển dạng: Player_Combat dùng CanSkill1() + FireSkill1Projectile() để tách animation và spawn
        if (isTransformed) return Skill1_GoldenWave(); // fallback nếu gọi trực tiếp
        return Skill1_CrescentSlash();
    }

    /// <summary>
    /// Kiểm tra và trừ mana cho Skill 1 Transformed (không spawn đạn).
    /// Gọi trước khi bắt đầu animation. Trả false nếu không đủ điều kiện.
    /// </summary>
    public override bool CanSkill1()
    {
        if (goldenCrescentPrefab == null)
        {
            Debug.LogWarning("[Sword_Combat] Chưa gán goldenCrescentPrefab!");
            return false;
        }
        return UseMana(20); // trừ mana ngay khi confirm skill
    }

    /// <summary>
    /// Spawn đạn sóng kiếm Hoàng Kim — gọi sau delay từ DelayThenFireSkill1().
    /// Không kiểm tra mana lần 2 (mã đã được trừ ở CanSkill1).
    /// </summary>
    public override void FireSkill1Projectile()
    {
        if (goldenCrescentPrefab == null) return;

        Vector2 dir = GetFacingDirection();
        GameObject go = Instantiate(goldenCrescentPrefab, transform.position, Quaternion.identity);
        GoldenCrescentProjectile proj = go.GetComponent<GoldenCrescentProjectile>();
        if (proj != null)
        {
            int damage = Mathf.RoundToInt(stats.ATK * 2.5f);
            proj.Init(dir, goldenWaveSpeed, damage, stats.range + 6f);
        }
        Debug.Log($"[Knight Skill 1] Sóng Kích Hoàng Kim → hướng: {dir}");
    }

    // Skill 1 bình thường: Chém bán nguyệt
    private bool Skill1_CrescentSlash()
    {
        if (!UseMana(10)) return false;

        Collider2D[] hits = GetEnemiesInRange(range * 2f);
        foreach (var hit in hits)
        {
            EnemyStats enemy = hit.GetComponent<EnemyStats>();
            if (enemy != null) enemy.TakeDamage(stats.ATK * 2);
        }

        Debug.Log("Sword Skill 1: Crescent Slash");
        return true;
    }

    // Skill 1 Transformed: Fallback khi gọi trực tiếp (CanSkill1 + FireSkill1Projectile gộp lại)
    private bool Skill1_GoldenWave()
    {
        if (!CanSkill1()) return false;
        FireSkill1Projectile();
        return true;
    }

    // ── Helper: Lấy hướng mặt đang nhìn (dùng chung cho các skill) ────────────────────
    private Vector2 GetFacingDirection()
    {
        PlayerMove pm = GetComponent<PlayerMove>();
        if (pm != null && pm.MoveInput.sqrMagnitude > 0.01f)
        {
            Vector2 input = pm.MoveInput;
            return Mathf.Abs(input.x) >= Mathf.Abs(input.y)
                ? new Vector2(Mathf.Sign(input.x), 0f)
                : new Vector2(0f, Mathf.Sign(input.y));
        }
        Animator anim = GetComponent<Animator>();
        if (anim != null)
        {
            float mx = anim.GetFloat("MoveX");
            float my = anim.GetFloat("MoveY");
            Vector2 facing = new Vector2(mx, my);
            if (facing.sqrMagnitude > 0.01f) return facing.normalized;
        }
        return Vector2.right;
    }

    // ===== SKILL 2 =====
    public override bool Skill2()
    {
        if (isTransformed) return Skill2_HolyBuff();
        return Skill2_BattleBuff();
    }

    // Skill 2 bình thường: Buff ATK + DEF
    private bool Skill2_BattleBuff()
    {
        if (isBuffing) return false;
        if (!UseMana(20)) return false;
        StartCoroutine(BuffCoroutine());
        Debug.Log("Sword Skill 2: Battle Spirit (Buff)");
        return true;
    }

    private IEnumerator BuffCoroutine()
    {
        isBuffing   = true;
        originalATK = stats.ATK;
        originalDEF = stats.DEF;

        stats.ATK = Mathf.RoundToInt(stats.ATK * atkBuffMultiplier);
        stats.DEF = Mathf.RoundToInt(stats.DEF * defBuffMultiplier);

        PlayerStatusManager.Instance?.ApplyEffect(StatusEffectType.BattleSpirit, buffDuration);

        yield return new WaitForSeconds(buffDuration);

        stats.ATK = originalATK;
        stats.DEF = originalDEF;

        PlayerStatusManager.Instance?.RemoveEffect(StatusEffectType.BattleSpirit);
        isBuffing = false;
    }

    // Skill 2 Transformed: Cuồng Nổ & Buff Hoàng Kim
    private bool Skill2_HolyBuff()
    {
        if (isHolyBuffing) return false;
        if (!UseMana(35)) return false;
        StartCoroutine(HolyBuffCoroutine());
        Debug.Log("⚡ Knight Skill 2: Cuồng Nổ Hoàng Kim!");
        return true;
    }

    private IEnumerator HolyBuffCoroutine()
    {
        isHolyBuffing     = true;
        originalATKHoly   = stats.ATK;
        originalDEFHoly   = stats.DEF;
        originalSpeedHoly = stats.speed;

        // +100% ATK, +50% DEF & Tốc chạy, bản lập giáp ảo
        stats.ATK   = Mathf.RoundToInt(stats.ATK * 2f);
        stats.DEF   = Mathf.RoundToInt(stats.DEF * 1.5f);
        stats.speed = stats.speed * 1.5f;
        if (_playerStats != null) _playerStats.IsShielded = true;

        PlayerStatusManager.Instance?.ApplyEffect(StatusEffectType.HolyBuff, holyBuffDuration);

        // Spawn Vòng Tròn Phép dưới chân Player
        if (holyBuffAuraPrefab != null)
        {
            GameObject auraGo = Instantiate(holyBuffAuraPrefab, transform.position, Quaternion.identity);
            _activeAura = auraGo.GetComponent<HolyBuffAuraEffect>();
            if (_activeAura != null)
                _activeAura.Init(transform, holyBuffDuration);
        }
        else
        {
            // Fallback: tạo vòng tròn procedural (LineRenderer vàng) khi chưa có Prefab
            _activeAura = HolyBuffAuraEffect.CreateProcedural(transform, holyBuffDuration);
        }

        Debug.Log($"[Holy Buff] BẬT — ATK x2, DEF +50%, Speed +50%, Bản lập ON, Aura ON");

        yield return new WaitForSeconds(holyBuffDuration);

        stats.ATK   = originalATKHoly;
        stats.DEF   = originalDEFHoly;
        stats.speed = originalSpeedHoly;
        if (_playerStats != null) _playerStats.IsShielded = false;

        PlayerStatusManager.Instance?.RemoveEffect(StatusEffectType.HolyBuff);
        _activeAura   = null; // Aura tự hủy sau holyBuffDuration, chỉ cần clear ref
        isHolyBuffing = false;

        Debug.Log("[Holy Buff] TẮT — Chỉ số về bình thường, Aura tan biến");
    }

    // ===== SKILL 3 =====
    public override bool Skill3()
    {
        if (isTransformed) return Skill3_HolyGiantSword();
        return Skill3_SpinningSword();
    }

    // Skill 3 bình thường: Kiếm Xoay + Bản Lập
    private bool Skill3_SpinningSword()
    {
        if (isSpinning) return false;
        if (!UseMana(25)) return false;
        if (spinningSwordPrefab == null)
        {
            Debug.LogError("Sword_Combat: Chưa gán spinningSwordPrefab!");
            return false;
        }

        int damage = Mathf.RoundToInt(stats.ATK * spinDamageMultiplier);
        SpinningSwordEffect effect = SpinningSwordEffect.Spawn(spinningSwordPrefab, transform, damage, enemyLayer);
        if (effect != null)
        {
            effect.duration = spinDuration;
            StartCoroutine(SpinCooldownRoutine());
        }

        Debug.Log($"Sword Skill 3: Spinning Sword (damage/hit: {damage})");
        return true;
    }

    private IEnumerator SpinCooldownRoutine()
    {
        isSpinning = true;
        if (_playerStats != null) _playerStats.IsShielded = true;

        PlayerStatusManager.Instance?.ApplyEffect(StatusEffectType.Shield, spinDuration);
        Debug.Log("[Skill3] Bản lập BẬT — player miễn dame!");

        yield return new WaitForSeconds(spinDuration);

        if (_playerStats != null) _playerStats.IsShielded = false;
        PlayerStatusManager.Instance?.RemoveEffect(StatusEffectType.Shield);
        Debug.Log("[Skill3] Bản lập TẮT.");

        _playerAudio?.StopSkill3();
        isSpinning = false;
    }

    // Skill 3 Transformed: Thánh Kiếm Giáng Thế (Ultimate)
    private bool Skill3_HolyGiantSword()
    {
        if (!UseMana(60)) return false;

        int damage = Mathf.RoundToInt(stats.ATK * holyDamageMultiplier);

        if (holyGiantSwordPrefab != null)
        {
            // Tìm quái gần nhất làm điểm giáng thế, fallback về vị trí Player
            Vector3 spawnPos = transform.position;
            Collider2D[] nearbyEnemies = GetEnemiesInRange(8f);
            if (nearbyEnemies.Length > 0)
            {
                float minDist = float.MaxValue;
                foreach (var e in nearbyEnemies)
                {
                    float d = Vector2.Distance(transform.position, e.transform.position);
                    if (d < minDist) { minDist = d; spawnPos = e.transform.position; }
                }
            }

            GameObject go = Instantiate(holyGiantSwordPrefab, spawnPos, Quaternion.identity);
            HolyGiantSwordEffect effect = go.GetComponent<HolyGiantSwordEffect>();
            if (effect != null)
                effect.Init(damage, holyExplosionRadius, holyStunDuration, enemyLayer);
        }
        else
        {
            // Fallback: gây dame trực tiếp vào quái trong bán kính nếu chưa có Prefab
            Debug.LogWarning("[Sword_Combat] Chưa gán holyGiantSwordPrefab — Dùng Fallback AoE!");
            Collider2D[] hits = GetEnemiesInRange(holyExplosionRadius);
            foreach (var hit in hits)
            {
                EnemyStats enemy = hit.GetComponent<EnemyStats>();
                if (enemy != null) enemy.TakeDamage(damage);
            }
        }

        Debug.Log($"⚡ Knight Skill 3: THÁNH KIẾM GIÁNG THẾ! Dame AoE: {damage}");
        return true;
    }

    // ===== SKILL 4: TRẢM KÍCH (ULTIMATE — KHÔNG ĐỔI) =====
    public override bool Skill4()
    {
        if (!UseMana(40)) return false;

        // Sau chuyển dạng: Trảm Kích cũng mạnh hơn
        float mult = isTransformed ? UnityEngine.Random.Range(6f, 8f) : UnityEngine.Random.Range(4f, 5f);

        Collider2D[] hits = GetEnemiesInRange(range * 3f);
        foreach (var hit in hits)
        {
            EnemyStats enemy = hit.GetComponent<EnemyStats>();
            if (enemy != null)
                enemy.TakeDamage(Mathf.RoundToInt(stats.ATK * mult));
        }

        Debug.Log(isTransformed ? "⚡ Knight Ultimate: Siêu Trảm Kích!" : "Sword Ultimate: Trảm Kích!");
        return true;
    }
}
