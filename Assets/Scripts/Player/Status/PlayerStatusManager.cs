using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Quản lý tập trung tất cả trạng thái (buff / debuff) đang hoạt động trên player.
///
/// Cách dùng:
///   - Gắn script này vào cùng GameObject với PlayerStats.
///   - Gọi ApplyEffect() để bật trạng thái, RemoveEffect() để tắt.
///   - Subscribe OnStatusChanged để UI tự refresh khi danh sách thay đổi.
///
/// Quy ước duration:
///   - duration > 0  : trạng thái có thời hạn, tự xóa sau đó.
///   - duration = -1 : vĩnh viễn (passive / pet / zone-based); phải gọi RemoveEffect() thủ công.
/// </summary>
public class PlayerStatusManager : MonoBehaviour
{
    public static PlayerStatusManager Instance { get; private set; }

    private readonly List<StatusEffect> activeEffects = new();

    /// <summary>Danh sách chỉ đọc các trạng thái đang hoạt động — dành cho UI.</summary>
    public IReadOnlyList<StatusEffect> ActiveEffects => activeEffects;

    /// <summary>Phát khi danh sách trạng thái thay đổi (thêm, xóa hoặc hết giờ).</summary>
    public event Action OnStatusChanged;

    // ── Unity lifecycle ──────────────────────────────────────────────────────

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }
        Instance = this;
    }

    private void Update()
    {
        tickTimedEffects();
    }

    // ── Public API ───────────────────────────────────────────────────────────

    /// <summary>
    /// Áp dụng hoặc làm mới một trạng thái.
    /// Nếu trạng thái cùng loại đã tồn tại thì chỉ cập nhật duration và icon, không tạo bản sao.
    ///
    /// Tham số:
    ///   effectType   — loại trạng thái cần áp dụng.
    ///   durationSeconds — thời gian hiệu lực (giây). Dùng StatusEffect.PERMANENT_DURATION cho vĩnh viễn.
    ///   overrideIcon — sprite ghi đè (dùng cho PetBonus). Null = dùng sprite mặc định.
    ///
    /// Tác dụng phụ: phát OnStatusChanged.
    /// </summary>
    public void ApplyEffect(
        StatusEffectType effectType,
        float durationSeconds,
        Sprite overrideIcon = null)
    {
        StatusEffect existing = findEffect(effectType);

        if (existing != null)
        {
            existing.duration      = durationSeconds;
            existing.timeRemaining = durationSeconds;
            existing.overrideIcon  = overrideIcon;
        }
        else
        {
            activeEffects.Add(new StatusEffect
            {
                type          = effectType,
                duration      = durationSeconds,
                timeRemaining = durationSeconds,
                overrideIcon  = overrideIcon,
            });
        }

        OnStatusChanged?.Invoke();
    }

    /// <summary>
    /// Xóa trạng thái theo loại.
    /// Không làm gì nếu loại đó không tồn tại.
    ///
    /// Tác dụng phụ: phát OnStatusChanged nếu thực sự xóa được.
    /// </summary>
    public void RemoveEffect(StatusEffectType effectType)
    {
        int removedCount = activeEffects.RemoveAll(e => e.type == effectType);

        if (removedCount > 0)
            OnStatusChanged?.Invoke();
    }

    /// <summary>
    /// Trả về true nếu trạng thái đang hoạt động.
    /// </summary>
    public bool HasEffect(StatusEffectType effectType)
    {
        StatusEffect effect = findEffect(effectType);
        return effect != null && effect.IsActive;
    }

    /// <summary>
    /// Trả về giây còn lại của trạng thái. 0 nếu không tồn tại hoặc vĩnh viễn.
    /// </summary>
    public float GetTimeRemaining(StatusEffectType effectType)
    {
        StatusEffect effect = findEffect(effectType);
        if (effect == null || effect.IsPermanent) return 0f;
        return effect.timeRemaining;
    }

    /// <summary>
    /// Xóa toàn bộ trạng thái đang hoạt động (dùng khi player chết / hồi sinh).
    ///
    /// Tác dụng phụ: phát OnStatusChanged nếu danh sách có thay đổi.
    /// </summary>
    public void ClearAllEffects()
    {
        if (activeEffects.Count == 0) return;
        activeEffects.Clear();
        OnStatusChanged?.Invoke();
    }

    // ── Private helpers ──────────────────────────────────────────────────────

    /// <summary>Tìm effect trong danh sách theo loại. Trả null nếu không có.</summary>
    private StatusEffect findEffect(StatusEffectType effectType)
    {
        foreach (StatusEffect e in activeEffects)
        {
            if (e.type == effectType) return e;
        }
        return null;
    }

    /// <summary>
    /// Đếm ngược thời gian của các trạng thái có hạn.
    /// Xóa và phát sự kiện nếu có trạng thái nào hết giờ.
    /// </summary>
    private void tickTimedEffects()
    {
        bool anyExpired = false;

        for (int i = activeEffects.Count - 1; i >= 0; i--)
        {
            StatusEffect effect = activeEffects[i];
            if (effect.IsPermanent) continue;

            effect.timeRemaining -= Time.deltaTime;

            if (effect.timeRemaining <= 0f)
            {
                activeEffects.RemoveAt(i);
                anyExpired = true;
            }
        }

        if (anyExpired)
            OnStatusChanged?.Invoke();
    }
}

