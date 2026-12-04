using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Điều khiển một icon trạng thái đơn lẻ trong hàng Status UI.
///
/// Mỗi icon gồm:
///   - Sprite icon chính (buff/debuff/pet).
///   - Overlay radial đếm ngược thời gian (ẩn nếu vĩnh viễn).
///   - Text hiển thị giây còn lại (ẩn nếu vĩnh viễn).
///   - Hiệu ứng Glow (hiện nếu vĩnh viễn — passive / pet / zone).
///
/// Gọi Init() ngay sau khi Instantiate prefab.
/// </summary>
public class UIStatusIcon : MonoBehaviour
{
    private static readonly Color COLOR_GLOW_BUFF   = new Color(0.29f, 0.87f, 0.50f, 0.35f);
    private static readonly Color COLOR_GLOW_DEBUFF = new Color(0.94f, 0.27f, 0.27f, 0.45f);

    [Header("UI References")]
    [SerializeField] private Image iconImage;
    [SerializeField] private Image cooldownOverlay;   // Fill Method = Radial360, Fill Origin = Top
    [SerializeField] private TextMeshProUGUI timerText;
    [SerializeField] private GameObject glowObject;   // Hiệu ứng glow cho passive / zone

    private StatusEffect trackedEffect;
    private float initialDuration;

    /// <summary>Loại trạng thái mà icon này đại diện — dùng để tra cứu khi refresh UI.</summary>
    public StatusEffectType EffectType => trackedEffect != null ? trackedEffect.type : default;

    // ── Public API ───────────────────────────────────────────────────────────

    /// <summary>
    /// Mô tả: Khởi tạo hoặc làm mới icon với dữ liệu trạng thái đang hoạt động.
    /// Tham số:
    ///   - effect: Đối tượng StatusEffect đang theo dõi (tham chiếu sống).
    ///   - defaultSprite: Sprite dự phòng nếu effect không có overrideIcon.
    /// Trả về: Không.
    /// Lỗi: Bỏ qua nếu effect bị null.
    /// Tác dụng phụ: Cập nhật sprite, hiển thị overlay/timer/glow của icon.
    /// </summary>
    public void Init(StatusEffect effect, Sprite defaultSprite)
    {
        if (effect == null) return;

        trackedEffect   = effect;
        initialDuration = effect.duration;

        applyIcon(effect.overrideIcon != null ? effect.overrideIcon : defaultSprite);
        applyVisibilityByDurationType(effect.IsPermanent);
        applyGlowColor(effect.type);
        updateTimerDisplay();
    }

    // ── Unity lifecycle ──────────────────────────────────────────────────────

    private void Update()
    {
        if (trackedEffect == null || trackedEffect.IsPermanent) return;
        updateTimerDisplay();
    }

    // ── Private helpers ──────────────────────────────────────────────────────

    /// <summary>Gán sprite cho icon chính.</summary>
    private void applyIcon(Sprite sprite)
    {
        if (iconImage == null) return;

        iconImage.sprite = sprite;
        iconImage.enabled = sprite != null;
    }

    /// <summary>
    /// Hiện/ẩn các phần tử UI tùy theo loại duration.
    /// isPermanent = true  → glow sáng, không timer.
    /// isPermanent = false → overlay radial + text timer, không glow.
    /// </summary>
    private void applyVisibilityByDurationType(bool isPermanent)
    {
        if (cooldownOverlay != null) cooldownOverlay.gameObject.SetActive(!isPermanent);
        if (timerText       != null) timerText.gameObject.SetActive(!isPermanent);
        if (glowObject      != null) glowObject.SetActive(isPermanent);
    }

    /// <summary>Đổi màu glow để phân biệt rõ buff thụ động (xanh) và debuff từ boss (đỏ).</summary>
    private void applyGlowColor(StatusEffectType effectType)
    {
        if (glowObject == null) return;

        Image glowImage = glowObject.GetComponent<Image>();
        if (glowImage == null) return;

        glowImage.color = isDebuffType(effectType) ? COLOR_GLOW_DEBUFF : COLOR_GLOW_BUFF;
    }

    /// <summary>Xác định loại trạng thái có phải debuff hay không.</summary>
    private static bool isDebuffType(StatusEffectType effectType)
    {
        return effectType == StatusEffectType.Poison
            || effectType == StatusEffectType.Slow
            || effectType == StatusEffectType.BloodDrain;
    }

    /// <summary>Cập nhật fill overlay và text đếm ngược giây còn lại.</summary>
    private void updateTimerDisplay()
    {
        if (trackedEffect == null || trackedEffect.IsPermanent || initialDuration <= 0f) return;

        float ratio = Mathf.Clamp01(trackedEffect.timeRemaining / initialDuration);

        if (cooldownOverlay != null)
            cooldownOverlay.fillAmount = ratio;

        if (timerText != null)
            timerText.text = Mathf.CeilToInt(trackedEffect.timeRemaining) + "s";
    }
}
