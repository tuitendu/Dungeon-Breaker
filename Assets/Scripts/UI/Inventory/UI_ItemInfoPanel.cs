using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Panel hiển thị thông tin chi tiết item khi người chơi tap vào ô bất kỳ.
/// - Ẩn khi khởi động.
/// - Tap ô có item → Show() cập nhật thông tin ngay.
/// - Tap ô khác có item → Show() ghi đè thông tin item mới.
/// - Tap ô trống → Hide().
///
/// Cấu trúc GameObject gợi ý trong Canvas (con của InventoryPanel):
///   ItemInfoPanel  ← gắn script này
///   └── BG (Image)
///       ├── ItemIcon        (Image)
///       ├── ItemNameText    (TextMeshProUGUI)
///       ├── ItemTypeText    (TextMeshProUGUI)
///       ├── RarityText      (TextMeshProUGUI)
///       ├── StatsText       (TextMeshProUGUI) ← chỉ active với Equipment
///       ├── DescriptionText (TextMeshProUGUI)
///       └── SellPriceText   (TextMeshProUGUI)
/// </summary>
public class UI_ItemInfoPanel : MonoBehaviour
{
    public static UI_ItemInfoPanel Instance { get; private set; }

    [Header("Panel Root")]
    [Tooltip("GameObject chứa toàn bộ panel — sẽ được SetActive ẩn/hiện")]
    [SerializeField] private GameObject panelRoot;

    [Header("Header")]
    [SerializeField] private Image           itemIcon;
    [SerializeField] private TextMeshProUGUI itemNameText;
    [SerializeField] private TextMeshProUGUI itemTypeText;
    [SerializeField] private TextMeshProUGUI rarityText;

    [Header("Body")]
    [SerializeField] private TextMeshProUGUI statsText;        // Chỉ số bonus, chỉ hiện với Equipment
    [SerializeField] private TextMeshProUGUI descriptionText;

    [Header("Footer")]
    [SerializeField] private TextMeshProUGUI sellPriceText;

    [Header("Rarity Colors")]
    [SerializeField] private Color colorCommon    = new Color(0.85f, 0.85f, 0.85f);
    [SerializeField] private Color colorUncommon  = new Color(0.20f, 0.80f, 0.20f);
    [SerializeField] private Color colorRare      = new Color(0.20f, 0.50f, 1.00f);
    [SerializeField] private Color colorEpic      = new Color(0.70f, 0.20f, 1.00f);
    [SerializeField] private Color colorLegendary = new Color(1.00f, 0.60f, 0.00f);

    // ─────────────────────────────────────────────
    private void Awake()
    {
        if (Instance == null) Instance = this;
        else { Destroy(gameObject); return; }

        Hide(); // Ẩn ngay khi bắt đầu
    }

    // ─────────────────────────────────────────────
    //  PUBLIC API
    // ─────────────────────────────────────────────

    /// <summary>
    /// Hiển thị thông tin item — gọi từ cả Inventory slot lẫn Equipment slot.
    /// Luôn ghi đè nội dung cũ ngay lập tức.
    /// </summary>
    public void Show(ItemData item)
    {
        if (item == null) { Hide(); return; }

        FillUI(item);
        if (panelRoot != null) panelRoot.SetActive(true);
    }

    /// <summary>
    /// Ẩn panel.
    /// </summary>
    public void Hide()
    {
        if (panelRoot != null) panelRoot.SetActive(false);
    }

    // ─────────────────────────────────────────────
    //  PRIVATE
    // ─────────────────────────────────────────────

    private void FillUI(ItemData item)
    {
        Color rarityColor = GetRarityColor(item.rarity);

        // Icon
        if (itemIcon != null)
        {
            itemIcon.sprite = item.icon;
            itemIcon.color  = item.icon != null ? Color.white : Color.clear;
        }

        // Tên (màu theo độ hiếm)
        if (itemNameText != null)
        {
            itemNameText.text  = item is EquipmentItemData ? item.itemName.ToUpperInvariant() : item.itemName;
            itemNameText.color = rarityColor;
        }

        // Loại vật phẩm
        if (itemTypeText != null)
            itemTypeText.text = GetTypeLabel(item);

        // Độ hiếm
        if (rarityText != null)
        {
            rarityText.text  = GetRarityLabel(item.rarity);
            rarityText.color = rarityColor;
        }

        // Chỉ số — chỉ với Equipment
        if (statsText != null)
        {
            if (item is EquipmentItemData equip)
            {
                string bonus = equip.GetBonusStatsText();
                statsText.text = string.IsNullOrEmpty(bonus) ? "Không có chỉ số đặc biệt" : bonus;
                statsText.gameObject.SetActive(true);
            }
            else
            {
                statsText.gameObject.SetActive(false);
            }
        }

        // Mô tả
        if (descriptionText != null)
            descriptionText.text = string.IsNullOrEmpty(item.description)
                ? "Không có mô tả."
                : item.description;

        // Giá bán
        if (sellPriceText != null)
            sellPriceText.text = $"Giá bán: {item.sellPrice} Vàng";
    }

    // ─────────────────────────────────────────────
    //  HELPERS
    // ─────────────────────────────────────────────

    private string GetTypeLabel(ItemData item)
    {
        if (item is EquipmentItemData eq)
        {
            return eq.equipSlot switch
            {
                EquipmentSlot.Weapon    => "Vũ Khí",
                EquipmentSlot.Armor     => "Áo Giáp",
                EquipmentSlot.Pants     => "Quần",
                EquipmentSlot.Boots     => "Giày",
                EquipmentSlot.Accessory => "Phụ Kiện",
                _                       => "Trang Bị"
            };
        }

        return item.itemType switch
        {
            ItemType.Consumable => "Tiêu Hao",
            ItemType.Material   => "Nguyên Liệu",
            ItemType.QuestItem  => "Nhiệm Vụ",
            _                   => "Vật Phẩm"
        };
    }

    private string GetRarityLabel(ItemRarity rarity)
    {
        return rarity switch
        {
            ItemRarity.Common    => "Phổ Thông",
            ItemRarity.Uncommon  => "Không Phổ Biến",
            ItemRarity.Rare      => "Hiếm",
            ItemRarity.Epic      => "Sử Thi",
            ItemRarity.Legendary => "Huyền Thoại",
            _                    => "Phổ Thông"
        };
    }

    private Color GetRarityColor(ItemRarity rarity)
    {
        return rarity switch
        {
            ItemRarity.Common    => colorCommon,
            ItemRarity.Uncommon  => colorUncommon,
            ItemRarity.Rare      => colorRare,
            ItemRarity.Epic      => colorEpic,
            ItemRarity.Legendary => colorLegendary,
            _                    => colorCommon
        };
    }
}
