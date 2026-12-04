using UnityEngine;

public class Dinh_Nghia_O_Chua_Item : MonoBehaviour
{
    [Header("Cài đặt")]
    public Transform gridContent;   // Cái Khay (Grid_Content)
    public GameObject slotPrefab;   // Cái Khuôn (Slot_Item Prefab)

    [Header("Số lượng muốn tạo")]
    public int soLuongItem = 18;    // Muốn bao nhiêu ô thì nhập số này

    void Start()
    {
        TaoTuiDo();
    }

    public void TaoTuiDo()
    {
        if (gridContent == null || slotPrefab == null) return;

        // Kiểm tra an toàn: Nếu gridContent bị kéo nhầm từ file Prefab trong thư mục Project (Assets)
        if (!gridContent.gameObject.scene.IsValid())
        {
            Debug.LogError("[Dinh_Nghia_O_Chua_Item] LỖI: Ô 'Grid Content' trong Inspector đang bị kéo nhầm từ file Prefab dưới thư mục Assets! Hãy kéo GameObject 'Grid_Content' từ bảng Hierarchy (bên trái) vào ô này.");
            return;
        }

        // 1. Dọn sạch khay trước khi làm (xóa đồ cũ nếu có)
        for (int i = gridContent.childCount - 1; i >= 0; i--)
        {
            GameObject child = gridContent.GetChild(i).gameObject;
            if (Application.isPlaying) Destroy(child); else DestroyImmediate(child);
        }

        // 2. Bắt đầu dập khuôn
        for (int i = 0; i < soLuongItem; i++)
        {
            // Lệnh Instantiate: Tạo ra bản sao từ Prefab, nhét thẳng vào gridContent
            GameObject slotObj = Instantiate(slotPrefab, gridContent, false);
        }
    }
}
