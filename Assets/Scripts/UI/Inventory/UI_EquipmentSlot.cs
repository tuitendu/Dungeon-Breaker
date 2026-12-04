using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

/// <summary>
/// UI cho một ô trang bị đang mặc (Vũ khí, Áo giáp, Quần, Giày, Phụ kiện).
/// Mobile: tap vào ô có item → hiện thông tin ngay; tap ô trống → ẩn panel.
/// Kéo thả từ túi đồ vào ô này để trang bị.
/// </summary>
public class UI_EquipmentSlot : MonoBehaviour, IPointerClickHandler, IDropHandler
{
    [Header("Slot Type")]
    [Tooltip("Ô này dành cho loại trang bị nào?")]
    public EquipmentSlot equipType;

    [Header("UI Components")]
    [SerializeField] private Image iconImage;
    [SerializeField] private Image background;

    [Header("Visual Settings")]
    [SerializeField] private Color emptyColor    = new Color(0.2f, 0.2f, 0.2f, 0.5f);
    [SerializeField] private Color filledColor   = new Color(1f,   1f,   1f,   0.8f);
    [SerializeField] private Color selectedColor = new Color(1f,   1f,   0.3f, 1f);

    // Slot đang được chọn (để reset highlight khi chọn slot khác)
    private static UI_EquipmentSlot _selectedSlot;

    // ─────────────────────────────────────────────
    //  UNITY LIFECYCLE
    // ─────────────────────────────────────────────

    private void Start()
    {
        if (iconImage == null)
        {
            Transform t = transform.Find("Icon_Con") ?? transform.Find("Icon");
            if (t != null) iconImage = t.GetComponent<Image>();
        }
        if (background == null) background = GetComponent<Image>();

        if (EquipmentManager.Instance != null)
            EquipmentManager.Instance.OnEquipmentChanged += RefreshUI;

        RefreshUI();
    }

    private void OnDestroy()
    {
        if (EquipmentManager.Instance != null)
            EquipmentManager.Instance.OnEquipmentChanged -= RefreshUI;
    }

    // ─────────────────────────────────────────────
    //  REFRESH ICON
    // ─────────────────────────────────────────────

    private void RefreshUI()
    {
        if (EquipmentManager.Instance == null) return;

        EquipmentItemData item = EquipmentManager.Instance.GetEquippedItem(equipType);

        if (item == null)
        {
            if (iconImage != null)
            {
                iconImage.sprite  = null;
                iconImage.color   = Color.clear;
                iconImage.enabled = false;
                iconImage.gameObject.SetActive(false);
            }
            if (background != null) background.color = emptyColor;
        }
        else
        {
            if (iconImage != null)
            {
                iconImage.gameObject.SetActive(true);
                iconImage.sprite  = item.icon;
                iconImage.color   = Color.white;
                iconImage.enabled = true;
            }
            if (background != null)
                background.color = (_selectedSlot == this) ? selectedColor : filledColor;
        }
    }

    // ─────────────────────────────────────────────
    //  TAP (MOBILE)
    // ─────────────────────────────────────────────

    public void OnPointerClick(PointerEventData eventData)
    {
        if (EquipmentManager.Instance == null) return;

        if (!EquipmentManager.Instance.IsSlotEmpty(equipType))
        {
            // Reset highlight slot cũ
            if (_selectedSlot != null && _selectedSlot != this)
                _selectedSlot.SetHighlight(false);

            // Chọn slot này, highlight vàng
            _selectedSlot = this;
            SetHighlight(true);

            // Hiện thông tin ngay lập tức
            EquipmentItemData item = EquipmentManager.Instance.GetEquippedItem(equipType);
            UI_ItemInfoPanel.Instance?.Show(item);
        }
        else
        {
            // Slot trống → bỏ chọn, ẩn panel
            if (_selectedSlot == this) _selectedSlot = null;
            SetHighlight(false);
            UI_ItemInfoPanel.Instance?.Hide();
        }
    }

    private void SetHighlight(bool on)
    {
        if (background == null) return;
        if (on)
        {
            background.color = selectedColor;
        }
        else
        {
            bool hasItem = EquipmentManager.Instance != null
                           && !EquipmentManager.Instance.IsSlotEmpty(equipType);
            background.color = hasItem ? filledColor : emptyColor;
        }
    }

    // ─────────────────────────────────────────────
    //  KÉO THẢ TỪ TÚI ĐỒ VÀO Ô TRANG BỊ
    // ─────────────────────────────────────────────

    public void OnDrop(PointerEventData eventData)
    {
        GameObject draggedObject = eventData.pointerDrag;
        if (draggedObject == null) return;

        UI_InventorySlot invSlot = draggedObject.GetComponent<UI_InventorySlot>();
        if (invSlot == null) return;

        InventorySlot data = InventoryManager.Instance.GetSlot(invSlot.GetSlotIndex());
        if (data == null || data.IsEmpty()) return;

        if (data.Item is EquipmentItemData equipData)
        {
            if (equipData.equipSlot == this.equipType)
            {
                InventoryManager.Instance.UseItem(invSlot.GetSlotIndex());
                Debug.Log($"Kéo thả: {equipData.itemName} → ô {this.equipType}");
            }
            else
            {
                Debug.LogWarning($"Sai loại: {equipData.itemName} ({equipData.equipSlot}) ≠ ô {this.equipType}");
            }
        }
    }
}
