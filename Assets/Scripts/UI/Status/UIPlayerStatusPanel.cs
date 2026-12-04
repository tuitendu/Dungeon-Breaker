using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Quản lý hàng icon trạng thái của player trên HUD.
///
/// Tự động spawn icon mới khi trạng thái được thêm vào PlayerStatusManager,
/// làm mới khi trạng thái được gia hạn/đổi pet, và xóa icon khi trạng thái kết thúc.
///
/// Setup trong Inspector:
///   1. Gán statusIconPrefab (Prefab chứa UIStatusIcon.cs).
///   2. Gán iconContainer (Transform có HorizontalLayoutGroup).
///   3. Gán từng sprite cho các loại trạng thái.
///
/// Lưu ý: Buff PetBonus dùng Sprite từ PetData.Icon (truyền qua overrideIcon),
/// nhưng vẫn gán spritePetBonus làm fallback đề phòng pet không có icon.
/// </summary>
public class UIPlayerStatusPanel : MonoBehaviour
{
    [Header("Prefab")]
    [SerializeField] private GameObject statusIconPrefab;
    [SerializeField] private Transform iconContainer;

    [Header("Buff Sprites")]
    [SerializeField] private Sprite spriteBattleSpirit;
    [SerializeField] private Sprite spriteHolyBuff;
    [SerializeField] private Sprite spriteShield;
    [SerializeField] private Sprite spriteHPRegen;
    [SerializeField] private Sprite spriteTransformed;

    [Header("Pet Sprite (Fallback)")]
    [Tooltip("Sprite dự phòng cho PetBonus khi PetData không có icon.")]
    [SerializeField] private Sprite spritePetBonus;

    [Header("Debuff Sprites")]
    [SerializeField] private Sprite spritePoison;
    [SerializeField] private Sprite spriteSlow;
    [SerializeField] private Sprite spriteBloodDrain;

    // Key = loại trạng thái, Value = icon đang hiển thị
    private readonly Dictionary<StatusEffectType, UIStatusIcon> activeIcons = new();
    private bool isSubscribed;

    // ── Unity lifecycle ──────────────────────────────────────────────────────

    private void OnEnable()
    {
        trySubscribe();
    }

    private void Start()
    {
        // Đề phòng UIPlayerStatusPanel.OnEnable chạy trước PlayerStatusManager.Awake
        trySubscribe();
        onStatusChanged();
    }

    private void Update()
    {
        if (isSubscribed) return;

        // Thử kết nối lại nếu PlayerStatusManager được khởi tạo trễ hơn
        if (trySubscribe())
            onStatusChanged();
    }

    private void OnDisable()
    {
        unsubscribe();
    }

    // ── Event subscription ───────────────────────────────────────────────────

    /// <summary>
    /// Mô tả: Đăng ký lắng nghe sự kiện OnStatusChanged từ PlayerStatusManager nếu chưa đăng ký.
    /// Tham số: Không.
    /// Trả về: True nếu đã đăng ký thành công hoặc đã đăng ký từ trước; False nếu Manager chưa sẵn sàng.
    /// Lỗi: Không.
    /// Tác dụng phụ: Gắn handler onStatusChanged vào PlayerStatusManager.Instance.OnStatusChanged.
    /// </summary>
    private bool trySubscribe()
    {
        if (isSubscribed) return true;
        if (PlayerStatusManager.Instance == null) return false;

        PlayerStatusManager.Instance.OnStatusChanged += onStatusChanged;
        isSubscribed = true;
        return true;
    }

    /// <summary>Hủy đăng ký sự kiện OnStatusChanged để tránh rò rỉ bộ nhớ.</summary>
    private void unsubscribe()
    {
        if (!isSubscribed) return;

        if (PlayerStatusManager.Instance != null)
            PlayerStatusManager.Instance.OnStatusChanged -= onStatusChanged;

        isSubscribed = false;
    }

    // ── Event handler ────────────────────────────────────────────────────────

    /// <summary>
    /// Mô tả: Đồng bộ danh sách icon hiển thị với trạng thái hiện tại trên PlayerStatusManager.
    /// Tham số: Không.
    /// Trả về: Không.
    /// Lỗi: Không thực hiện nếu PlayerStatusManager.Instance là null.
    /// Tác dụng phụ: Tạo mới, làm mới hoặc hủy GameObject icon con trong iconContainer.
    /// </summary>
    private void onStatusChanged()
    {
        if (PlayerStatusManager.Instance == null) return;

        removeExpiredIcons();
        syncActiveIcons();
    }

    // ── Private helpers ──────────────────────────────────────────────────────

    /// <summary>
    /// Duyệt qua các icon hiện có, xóa những icon không còn trong danh sách active.
    /// </summary>
    private void removeExpiredIcons()
    {
        IReadOnlyList<StatusEffect> currentEffects = PlayerStatusManager.Instance.ActiveEffects;
        var expiredTypes = new List<StatusEffectType>();

        foreach (StatusEffectType type in activeIcons.Keys)
        {
            if (!isEffectStillActive(type, currentEffects))
                expiredTypes.Add(type);
        }

        foreach (StatusEffectType type in expiredTypes)
        {
            if (activeIcons[type] != null)
                Destroy(activeIcons[type].gameObject);

            activeIcons.Remove(type);
        }
    }

    /// <summary>
    /// Spawn icon mới cho trạng thái chưa có icon, hoặc làm mới icon đã tồn tại
    /// (phòng trường hợp buff được gia hạn thời gian hoặc đổi Pet mới).
    /// </summary>
    private void syncActiveIcons()
    {
        IReadOnlyList<StatusEffect> currentEffects = PlayerStatusManager.Instance.ActiveEffects;

        foreach (StatusEffect effect in currentEffects)
        {
            Sprite defaultSprite = getDefaultSprite(effect.type);

            if (activeIcons.TryGetValue(effect.type, out UIStatusIcon existingIcon) && existingIcon != null)
            {
                existingIcon.Init(effect, defaultSprite);
                continue;
            }

            UIStatusIcon newIcon = spawnIcon(effect, defaultSprite);
            if (newIcon != null)
                activeIcons[effect.type] = newIcon;
        }
    }

    /// <summary>
    /// Instantiate một icon và khởi tạo nó với dữ liệu trạng thái.
    /// Trả null nếu thiếu prefab hoặc container.
    /// </summary>
    private UIStatusIcon spawnIcon(StatusEffect effect, Sprite defaultSprite)
    {
        if (statusIconPrefab == null)
        {
            Debug.LogError("[UIPlayerStatusPanel] Chưa gán statusIconPrefab!");
            return null;
        }

        if (iconContainer == null)
        {
            Debug.LogError("[UIPlayerStatusPanel] Chưa gán iconContainer!");
            return null;
        }

        GameObject iconObject = Instantiate(statusIconPrefab, iconContainer);
        UIStatusIcon icon = iconObject.GetComponent<UIStatusIcon>();

        if (icon == null)
        {
            Debug.LogError("[UIPlayerStatusPanel] Prefab thiếu component UIStatusIcon!");
            Destroy(iconObject);
            return null;
        }

        icon.Init(effect, defaultSprite);
        return icon;
    }

    /// <summary>
    /// Kiểm tra xem loại trạng thái có còn trong danh sách active không.
    /// </summary>
    private bool isEffectStillActive(StatusEffectType type, IReadOnlyList<StatusEffect> currentEffects)
    {
        foreach (StatusEffect e in currentEffects)
        {
            if (e.type == type) return true;
        }
        return false;
    }

    /// <summary>
    /// Trả về sprite mặc định tương ứng với loại trạng thái.
    /// Với PetBonus, đây chỉ là fallback — overrideIcon từ PetData.Icon được ưu tiên.
    ///
    /// Trả về: Sprite phù hợp, hoặc null nếu chưa gán.
    /// </summary>
    private Sprite getDefaultSprite(StatusEffectType type)
    {
        return type switch
        {
            StatusEffectType.BattleSpirit => spriteBattleSpirit,
            StatusEffectType.HolyBuff     => spriteHolyBuff,
            StatusEffectType.Shield       => spriteShield,
            StatusEffectType.HPRegen      => spriteHPRegen,
            StatusEffectType.Transformed  => spriteTransformed,
            StatusEffectType.PetBonus     => spritePetBonus,
            StatusEffectType.Poison       => spritePoison,
            StatusEffectType.Slow         => spriteSlow,
            StatusEffectType.BloodDrain   => spriteBloodDrain,
            _                             => null,
        };
    }
}
