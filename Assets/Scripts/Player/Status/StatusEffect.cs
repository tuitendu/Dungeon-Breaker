using UnityEngine;

/// <summary>
/// Phân loại tất cả trạng thái mà player có thể nhận.
/// Buff có thời hạn, buff vĩnh viễn (passive/pet) và debuff từ boss.
/// </summary>
public enum StatusEffectType
{
    // ── Buff có thời hạn ────────────────────────────────────────────
    BattleSpirit,   // Sword Skill 2 thường  — ATK ×1.5, DEF ×1.5
    HolyBuff,       // Sword Skill 2 Hiệp Sĩ — ATK ×2, DEF ×1.5, Speed ×1.5, Shield
    Shield,         // Sword Skill 3 thường  — chặn hoàn toàn dame vật lý

    // ── Buff vĩnh viễn / passive ────────────────────────────────────
    PetBonus,       // Linh thú đồng hành — icon dùng Sprite con pet
    HPRegen,        // Skill Tree passive   — hồi HP/5 giây
    Transformed,    // Class advancement   — Hiệp Sĩ Cao Cấp

    // ── Debuff từ boss (zone-based) ─────────────────────────────────
    Poison,         // TreeBoss Skill 1 — sát thương độc theo tick
    Slow,           // TreeBoss Skill 2 — tốc độ ×0.4
    BloodDrain,     // Vampire Boss Skill 2 — hút máu theo tick
}

/// <summary>
/// Lưu trữ dữ liệu runtime của một trạng thái đang hoạt động trên player.
/// </summary>
public class StatusEffect
{
    /// <summary>Loại trạng thái.</summary>
    public StatusEffectType type;

    /// <summary>
    /// Tổng thời gian hiệu lực tính bằng giây khi được áp dụng.
    /// Dùng PERMANENT_DURATION (-1) cho buff vĩnh viễn / zone-based.
    /// </summary>
    public float duration;

    /// <summary>Giây còn lại. Chỉ có ý nghĩa khi không phải vĩnh viễn.</summary>
    public float timeRemaining;

    /// <summary>
    /// Sprite ghi đè mặc định — dùng cho PetBonus để hiện icon con pet.
    /// Null = dùng sprite cứng được gán trong UIPlayerStatusPanel.
    /// </summary>
    public Sprite overrideIcon;

    // ── Hằng số ─────────────────────────────────────────────────────

    /// <summary>Giá trị duration đại diện cho trạng thái không có hạn.</summary>
    public const float PERMANENT_DURATION = -1f;

    // ── Thuộc tính tiện ích ──────────────────────────────────────────

    /// <summary>True nếu trạng thái không có thời hạn hết (passive, zone, pet).</summary>
    public bool IsPermanent => duration < 0f;

    /// <summary>True nếu trạng thái vẫn còn hiệu lực.</summary>
    public bool IsActive => IsPermanent || timeRemaining > 0f;
}

