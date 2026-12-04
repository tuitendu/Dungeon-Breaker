using UnityEngine;

public class Item_Roi : MonoBehaviour
{
    public ItemData item;
    public int amount = 1;
    public float pickupDelay = 0.05f; // Delay ngắn để tránh pickup ngay khi spawn
    public float stopDelay = 0.5f; // Thời gian để tự động dừng physics

    private bool canPickup;
    private bool isPickedUp;
    private Rigidbody2D rb;

    private void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        Invoke(nameof(EnablePickup), pickupDelay);
        
        // Tự động dừng physics sau khi rơi
        if (rb != null)
        {
            Invoke(nameof(StopPhysics), stopDelay);
        }
        
        // Gán icon từ ItemData vào sprite (QUAN TRỌNG!)
        if (item != null && item.icon != null)
        {
            SpriteRenderer spriteRenderer = GetComponent<SpriteRenderer>();
            UnityEngine.UI.Image imageComponent = GetComponent<UnityEngine.UI.Image>();
            
            if (spriteRenderer != null)
            {
                spriteRenderer.sprite = item.icon;
                Debug.Log($"[Item_Roi] Set SpriteRenderer icon: {item.icon.name}");
            }
            else if (imageComponent != null)
            {
                imageComponent.sprite = item.icon;
                Debug.Log($"[Item_Roi] Set Image icon: {item.icon.name}");
            }
            else
            {
                Debug.LogWarning("[Item_Roi] No SpriteRenderer or Image component found!");
            }
        }
        
        Debug.Log($"[Item_Roi] Spawned: {(item != null ? item.itemName : "NULL ITEM")}");
    }

    private void EnablePickup()
    {
        canPickup = true;
        Debug.Log("[Item_Roi] Pickup enabled!");
    }

    private void StopPhysics()
    {
        if (rb != null)
        {
            rb.linearVelocity = Vector2.zero;
            rb.angularVelocity = 0f;
            rb.bodyType = RigidbodyType2D.Kinematic; // Dừng hẳn physics
        }
        canPickup = true; // Cho phép pickup ngay khi dừng
        Debug.Log("[Item_Roi] Physics stopped!");
    }

    /// <summary>
    /// Mô tả: Xử lý khi Player chạm vào item rơi trên đất để nhặt vào túi đồ.
    /// Tham số:
    ///   - other: Collider2D đi vào vùng trigger của item.
    /// Trả về: Không.
    /// Lỗi: Log lỗi nếu thiếu ItemData hoặc InventoryManager chưa khởi tạo.
    /// Tác dụng phụ: Thêm item vào InventoryManager, khóa pickup chống nhặt trùng và hủy GameObject khi nhặt thành công.
    /// </summary>
    private void OnTriggerEnter2D(Collider2D other)
    {
        if (isPickedUp)
        {
            return;
        }

        Debug.Log($"[Item_Roi] TRIGGER! Name: {other.name}, Tag: '{other.tag}', canPickup: {canPickup}");

        if (!canPickup)
        {
            Debug.LogWarning("[Item_Roi] Cannot pickup - still in delay");
            return;
        }

        if (!other.CompareTag("Player"))
        {
            Debug.LogWarning($"[Item_Roi] Not Player! Tag is: '{other.tag}'");
            return;
        }

        if (item == null)
        {
            Debug.LogError("[Item_Roi] ItemData is NULL! Cannot pickup.");
            return;
        }

        if (InventoryManager.Instance == null)
        {
            Debug.LogError("[Item_Roi] InventoryManager.Instance is NULL!");
            return;
        }

        Debug.Log("[Item_Roi] Player detected! Attempting pickup...");
        Debug.Log($"[Item_Roi] Adding {amount}x {item.itemName}...");

        // Khóa trước khi AddItem để chặn re-trigger cùng frame hoặc nhân bản nếu xảy ra ngoại lệ
        isPickedUp = true;
        bool success = InventoryManager.Instance.AddItem(item, amount);

        if (success)
        {
            Collider2D triggerCollider = GetComponent<Collider2D>();
            if (triggerCollider != null)
            {
                triggerCollider.enabled = false;
            }

            Debug.Log($"[Item_Roi] SUCCESS! Picked up {amount}x {item.itemName}");
            Destroy(gameObject);
        }
        else
        {
            // Mở khóa lại nếu túi đầy để người chơi có thể nhặt sau khi dọn ô trống
            isPickedUp = false;
            Debug.LogWarning($"[Item_Roi] FAILED! Inventory full!");
        }
    }
}
