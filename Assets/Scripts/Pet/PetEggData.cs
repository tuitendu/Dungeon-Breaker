using System.Collections.Generic;
using UnityEngine;

namespace RPG.Pet
{
    [CreateAssetMenu(fileName = "SO_PetEgg_Default", menuName = "Dungeon Breaker/Pet Egg Data", order = 2)]
    public class PetEggData : ScriptableObject
    {
        [Header("Thông tin trứng")]
        [SerializeField] private string eggName = "Trứng Linh Thú";
        [SerializeField] private Sprite eggIcon;
        [TextArea(2, 4)]
        [SerializeField] private string description = "Trứng linh thú có thể ấp để nhận được linh thú đồng hành.";

        [Header("Thời gian ấp (giây)")]
        [SerializeField] private float incubationTimeSeconds = 30f; // Mặc định 30 giây (dễ test)

        [Header("Tỉ lệ ấp ra Pet")]
        [SerializeField] private List<PetData> hatchPool = new List<PetData>();
        [SerializeField] private List<float> hatchWeights = new List<float>();

        public string EggName => eggName;
        public Sprite EggIcon => eggIcon;
        public string Description => description;
        public float IncubationTimeSeconds => incubationTimeSeconds;
        public IReadOnlyList<PetData> HatchPool => hatchPool;
        public IReadOnlyList<float> HatchWeights => hatchWeights;

        /// <summary>
        /// Random ngẫu nhiên 1 PetData từ hatchPool dựa trên hatchWeights (tỉ lệ có trọng số).
        /// </summary>
        public PetData RollPet()
        {
            if (hatchPool == null || hatchPool.Count == 0) return null;

            float totalWeight = 0f;
            for (int i = 0; i < hatchPool.Count; i++)
            {
                float weight = (i < hatchWeights.Count) ? hatchWeights[i] : 1f;
                totalWeight += Mathf.Max(0f, weight);
            }

            if (totalWeight <= 0f)
            {
                return hatchPool[Random.Range(0, hatchPool.Count)];
            }

            float randomValue = Random.Range(0f, totalWeight);
            float currentSum = 0f;

            for (int i = 0; i < hatchPool.Count; i++)
            {
                float weight = (i < hatchWeights.Count) ? hatchWeights[i] : 1f;
                currentSum += Mathf.Max(0f, weight);
                if (randomValue <= currentSum)
                {
                    return hatchPool[i];
                }
            }

            return hatchPool[0];
        }
    }
}
