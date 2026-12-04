using UnityEngine;

public abstract class Player_CombatBase : MonoBehaviour
{

    protected PlayerStats stats;

    [Header("Target")]
    public LayerMask enemyLayer;

    // ─── Class Advancement ─────────────────────────────────────────────────────
    /// <summary>True sau khi Player đã chuyển dạng thành công qua NPC Chuyển Vị.</summary>
    public bool isTransformed { get; private set; } = false;

    /// <summary>True khi Skill 2 đang bật trạng thái Buff (dùng để hiển thị hiệu ứng HUD).</summary>
    public virtual bool IsSkill2BuffActive => false;

    /// <summary>Gọi từ ClassAdvancementNPC sau khi chuyển dạng thành công.</summary>
    public void SetTransformed(bool value)
    {
        isTransformed = value;

        if (value)
            PlayerStatusManager.Instance?.ApplyEffect(
                StatusEffectType.Transformed,
                StatusEffect.PERMANENT_DURATION);
        else
            PlayerStatusManager.Instance?.RemoveEffect(StatusEffectType.Transformed);
    }

    protected virtual void Awake()
    {
        stats = GetComponent<PlayerStats>();

        if (stats == null)
            Debug.LogError("Thiếu PlayerStats!");
    }
    [Header("Cooldown Dạng Thường")]
    [Tooltip("Hồi chiêu Basic Attack")]
    public float basicCooldown  = 0.8f;
    [Tooltip("Hồi chiêu Skill 1 — Chém Bán Nguyệt")]
    public float skill1Cooldown = 2f;
    [Tooltip("Hồi chiêu Skill 2 — Buff ATK/DEF")]
    public float skill2Cooldown = 5f;
    [Tooltip("Hồi chiêu Skill 3 — Kiếm Xoay + Bản Lập")]
    public float skill3Cooldown = 8f;
    [Tooltip("Hồi chiêu Skill 4 — Trảm Kích")]
    public float skill4Cooldown = 15f;

    [Header("Cooldown Dạng Chuyển Dạng (Hiệp Sĩ Cao Cấp)")]
    [Tooltip("Hồi chiêu Basic Attack sau chuyển dạng")]
    public float basicCooldownTransformed  = 0.5f;
    [Tooltip("Hồi chiêu Skill 1 — Sóng Kích Hoàng Kim")]
    public float skill1CooldownTransformed = 3.0f;
    [Tooltip("Hồi chiêu Skill 2 — Buff Hoàng Kim")]
    public float skill2CooldownTransformed = 12.0f;
    [Tooltip("Hồi chiêu Skill 3 — Cự Kiếm Giáng Thế")]
    public float skill3CooldownTransformed = 15.0f;
    [Tooltip("Hồi chiêu Skill 4 — Siêu Trảm Kích")]
    public float skill4CooldownTransformed = 20.0f;

    // ─── Getter tự chọn cooldown theo trạng thái isTransformed ────────────────
    public float GetBasicCooldown()  => isTransformed ? basicCooldownTransformed  : basicCooldown;
    public float GetSkill1Cooldown() => isTransformed ? skill1CooldownTransformed : skill1Cooldown;
    public float GetSkill2Cooldown() => isTransformed ? skill2CooldownTransformed : skill2Cooldown;
    public float GetSkill3Cooldown() => isTransformed ? skill3CooldownTransformed : skill3Cooldown;
    public float GetSkill4Cooldown() => isTransformed ? skill4CooldownTransformed : skill4Cooldown;

    public abstract bool BasicAttack();
    public abstract bool Skill1();
    public abstract bool Skill2();
    public abstract bool Skill3();
    public abstract bool Skill4();

    // ─── Transformed Skill 1 split API ────────────────────────────────────────
    // Dùng để tách animation khỏi spawn đạn trong dạng Chuyển Dạng.
    // Mặc định: CanSkill1 gọi Skill1() luôn (không tách), FireSkill1Projectile không làm gì.
    // Sword_Combat override 2 method này với logic thực tế.

    /// <summary>Kiểm tra điều kiện + trừ mana trước khi bắt đầu animation Skill 1 Transformed.</summary>
    public virtual bool CanSkill1() => Skill1();

    /// <summary>Spawn đạn/hiệu ứng Skill 1 Transformed — gọi sau delay animation.</summary>
    public virtual void FireSkill1Projectile() { }



    protected Collider2D[] GetEnemiesInRange(float range)
    {
        return Physics2D.OverlapCircleAll(transform.position, range, enemyLayer);
    }

    protected bool UseMana(int amount)
    {
        if (stats.currentMana < amount)
        {
            Debug.Log("Không đủ mana!");
            return false;
        }

        stats.DecreaseMana(amount);
        return true;
    }
}
