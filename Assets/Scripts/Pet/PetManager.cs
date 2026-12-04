using System;
using System.Collections.Generic;
using UnityEngine;

namespace RPG.Pet
{
    public class PetManager : MonoBehaviour
    {
        public static PetManager Instance { get; private set; }

        [SerializeField] private List<PetData> availablePetDatas = new List<PetData>();

        [Header("Testing & Debug")]
        [SerializeField] private bool unlockAllPetsOnStart = true;

        private PetData activePetData;
        private List<PetType> ownedPetTypes = new List<PetType>();
        private GameObject spawnedPetInstance;
        private global::PlayerStats playerStats;

        public event Action OnPetChanged;

        public PetData ActivePetData => activePetData;
        public IReadOnlyList<PetType> OwnedPetTypes => ownedPetTypes;
        public IReadOnlyList<PetData> AvailablePetDatas => availablePetDatas;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        private void Start()
        {
            playerStats = FindFirstObjectByType<global::PlayerStats>();

            if (unlockAllPetsOnStart)
            {
                UnlockAllPets();
            }
        }

        [ContextMenu("Debug: Unlock All Pets")]
        public void UnlockAllPets()
        {
            foreach (var pet in availablePetDatas)
            {
                if (pet != null && !ownedPetTypes.Contains(pet.PetType))
                {
                    ownedPetTypes.Add(pet.PetType);
                }
            }
            OnPetChanged?.Invoke();
        }

        [ContextMenu("Debug: Reset Owned Pets to Active Only")]
        public void ResetOwnedPetsToActiveOnly()
        {
            ownedPetTypes.Clear();
            if (activePetData != null && activePetData.PetType != PetType.None)
            {
                ownedPetTypes.Add(activePetData.PetType);
            }
            OnPetChanged?.Invoke();
            Debug.Log("[PetManager] Đã làm sạch danh sách pet sở hữu (chỉ giữ pet đang đồng hành)!");
        }

        [ContextMenu("Debug: Clear All Owned Pets")]
        public void ClearAllOwnedPets()
        {
            UnequipPet();
            ownedPetTypes.Clear();
            OnPetChanged?.Invoke();
            Debug.Log("[PetManager] Đã xóa toàn bộ pet sở hữu!");
        }

        public bool IsPetOwned(PetType petType)
        {
            return ownedPetTypes.Contains(petType);
        }

        public void AddOwnedPet(PetType petType)
        {
            if (!ownedPetTypes.Contains(petType))
            {
                ownedPetTypes.Add(petType);
                OnPetChanged?.Invoke();
            }
        }

        public void EquipPet(PetData petData)
        {
            if (petData == null) return;
            
            if (!IsPetOwned(petData.PetType))
            {
                Debug.LogWarning($"[PetManager] Không thể đồng hành vì chưa sở hữu linh thú {petData.PetName}!");
                return;
            }

            UnequipPet(true);

            activePetData = petData;

            if (playerStats == null)
            {
                playerStats = FindFirstObjectByType<global::PlayerStats>();
            }

            if (playerStats != null && petData.Prefab != null)
            {
                spawnedPetInstance = Instantiate(petData.Prefab, playerStats.transform.position, Quaternion.identity);
                var follower = spawnedPetInstance.GetComponent<PetFollower>();
                if (follower == null)
                {
                    follower = spawnedPetInstance.AddComponent<PetFollower>();
                }
                follower.Initialize(petData);
            }

            if (playerStats != null)
            {
                playerStats.RecomputeStats();
            }

            // Thông báo UI: linh thú đang đồng hành — dùng icon của con pet
            PlayerStatusManager.Instance?.ApplyEffect(
                StatusEffectType.PetBonus,
                StatusEffect.PERMANENT_DURATION,
                petData.Icon);

            OnPetChanged?.Invoke();
        }

        public void UnequipPet(bool isSilent = false)
        {
            if (spawnedPetInstance != null)
            {
                Destroy(spawnedPetInstance);
                spawnedPetInstance = null;
            }

            activePetData = null;

            if (playerStats == null)
            {
                playerStats = FindFirstObjectByType<global::PlayerStats>();
            }

            if (playerStats != null)
            {
                playerStats.RecomputeStats();
            }

            // Tắt icon linh thú khi gỡ pet
            PlayerStatusManager.Instance?.RemoveEffect(StatusEffectType.PetBonus);

            if (!isSilent)
            {
                OnPetChanged?.Invoke();
            }
        }

        public PetData GetPetDataByType(PetType petType)
        {
            foreach (var petData in availablePetDatas)
            {
                if (petData != null && petData.PetType == petType)
                {
                    return petData;
                }
            }
            return null;
        }

        public void LoadSaveData(PetType activeType, List<PetType> ownedList)
        {
            ownedPetTypes = ownedList != null ? new List<PetType>(ownedList) : new List<PetType>();
            if (unlockAllPetsOnStart)
            {
                foreach (var pet in availablePetDatas)
                {
                    if (pet != null && !ownedPetTypes.Contains(pet.PetType))
                    {
                        ownedPetTypes.Add(pet.PetType);
                    }
                }
            }

            if (activeType != PetType.None)
            {
                PetData data = GetPetDataByType(activeType);
                if (data != null)
                {
                    EquipPet(data);
                    return;
                }
            }
            UnequipPet(true);
            OnPetChanged?.Invoke();
        }
    }
}
