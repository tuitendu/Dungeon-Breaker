using UnityEngine;

namespace RPG.Pet
{
    public class PetEggItem : MonoBehaviour
    {
        [SerializeField] private PetEggData eggData;
        [SerializeField] private float pickupDelay = 0.2f;
        [SerializeField] private float stopDelay = 0.5f;

        private bool canPickup;
        private bool isPickedUp;
        private Rigidbody2D rb;
        private SpriteRenderer spriteRenderer;

        public PetEggData EggData => eggData;

        public void Initialize(PetEggData data)
        {
            eggData = data;
            UpdateVisual();
        }

        private void Start()
        {
            rb = GetComponent<Rigidbody2D>();
            spriteRenderer = GetComponent<SpriteRenderer>();

            UpdateVisual();

            Invoke(nameof(EnablePickup), pickupDelay);
            if (rb != null)
            {
                Invoke(nameof(StopPhysics), stopDelay);
            }
        }

        private void UpdateVisual()
        {
            if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
            if (eggData != null && eggData.EggIcon != null && spriteRenderer != null)
            {
                spriteRenderer.sprite = eggData.EggIcon;
            }
        }

        private void EnablePickup()
        {
            canPickup = true;
        }

        private void StopPhysics()
        {
            if (rb != null)
            {
                rb.linearVelocity = Vector2.zero;
                rb.angularVelocity = 0f;
                rb.bodyType = RigidbodyType2D.Kinematic;
            }
            canPickup = true;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            TryPickup(other);
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            // Hỗ trợ trường hợp trứng rơi trùng lên Player trong 0.2s đầu khi canPickup còn false
            TryPickup(other);
        }

        /// <summary>
        /// Mô tả: Kiểm tra va chạm với Player và thêm trứng vào PetEggInventory khi đủ điều kiện nhặt.
        /// Tham số:
        ///   - other: Collider2D đi vào hoặc đang nằm trong vùng trigger của trứng.
        /// Trả về: Không.
        /// Lỗi: Log lỗi nếu eggData bị null.
        /// Tác dụng phụ: Thêm eggData vào PetEggInventory, khóa trigger và hủy GameObject sau khi nhặt.
        /// </summary>
        private void TryPickup(Collider2D other)
        {
            if (isPickedUp || !canPickup) return;
            if (!IsPlayerCollider(other)) return;

            if (eggData == null)
            {
                Debug.LogError($"[PetEggItem] {gameObject.name}: eggData bị NULL nên không thể nhặt!");
                return;
            }

            PetEggInventory inventory = PetEggInventory.EnsureInstance();
            if (inventory == null) return;

            isPickedUp = true;
            bool added = inventory.AddEgg(eggData);
            if (added)
            {
                Collider2D col = GetComponent<Collider2D>();
                if (col != null) col.enabled = false;

                Debug.Log($"[PetEggItem] Người chơi đã nhặt {eggData.EggName}!");
                Destroy(gameObject);
            }
            else
            {
                isPickedUp = false;
            }
        }

        private static bool IsPlayerCollider(Collider2D other)
        {
            if (other == null) return false;
            if (other.CompareTag("Player")) return true;
            return other.attachedRigidbody != null && other.attachedRigidbody.CompareTag("Player");
        }
    }
}
