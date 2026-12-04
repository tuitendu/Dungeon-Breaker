using UnityEngine;
using RPG.Pet;

namespace RPG.Enemy
{
    public class BossEggDropper : MonoBehaviour
    {
        [Header("Cấu hình Rơi Trứng Linh Thú")]
        [Range(0f, 1f)]
        [SerializeField] private float dropChance = 0.5f; // Tỉ lệ 50% rơi trứng
        [SerializeField] private PetEggData eggData;
        [SerializeField] private GameObject eggPrefab;
        [SerializeField] private float dropForce = 2.5f;

        public void TryDropEgg()
        {
            if (eggData == null || eggPrefab == null)
            {
                Debug.LogWarning($"[BossEggDropper] {gameObject.name}: Chưa gán eggData hoặc eggPrefab!");
                return;
            }

            float roll = Random.value;
            Debug.Log($"[BossEggDropper] {gameObject.name} kiểm tra rơi trứng: roll={roll:F2}, chance={dropChance:F2}");

            if (roll <= dropChance)
            {
                Vector3 spawnPos = transform.position + new Vector3(Random.Range(-0.3f, 0.3f), Random.Range(-0.3f, 0.3f), 0f);
                GameObject droppedEgg = Instantiate(eggPrefab, spawnPos, Quaternion.identity);

                PetEggItem eggItem = droppedEgg.GetComponent<PetEggItem>();
                if (eggItem != null)
                {
                    eggItem.Initialize(eggData);
                }

                Rigidbody2D rb = droppedEgg.GetComponent<Rigidbody2D>();
                if (rb != null)
                {
                    Vector2 randomDir = Random.insideUnitCircle.normalized;
                    rb.AddForce(randomDir * dropForce, ForceMode2D.Impulse);
                }

                Debug.Log($"[BossEggDropper] RỚI TRỨNG THÀNH CÔNG: {eggData.EggName}");
            }
        }
    }
}
