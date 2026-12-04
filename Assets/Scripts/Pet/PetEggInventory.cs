using System;
using System.Collections.Generic;
using UnityEngine;

namespace RPG.Pet
{
    // Chạy sau GameSaveManager (100) để nếu GameManager bị trùng khi chuyển Scene thì Map ID/Respawn được đồng bộ trước khi Destroy
    [DefaultExecutionOrder(150)]
    public class PetEggInventory : MonoBehaviour
    {
        public static PetEggInventory Instance { get; private set; }

        public const int MAX_INCUBATOR_SLOTS = 3;

        [Header("Danh sách trứng chưa ấp")]
        [SerializeField] private List<PetEggData> eggInventory = new List<PetEggData>();

        [Header("Tất cả loại trứng trong Game (để Save/Load)")]
        [SerializeField] private List<PetEggData> registeredEggDatas = new List<PetEggData>();

        [Header("3 Máy ấp trứng")]
        [SerializeField] private PetIncubatorSlot[] incubatorSlots = new PetIncubatorSlot[MAX_INCUBATOR_SLOTS];

        public event Action OnInventoryChanged;
        public event Action<int> OnIncubatorUpdated; // Index máy ấp vừa thay đổi
        public event Action<PetData> OnEggHatched;  // Báo khi pet nở (truyền PetData)

        public IReadOnlyList<PetEggData> EggInventory => eggInventory;
        public PetIncubatorSlot[] IncubatorSlots => incubatorSlots;

        public PetEggData GetEggDataByName(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            foreach (var egg in registeredEggDatas)
            {
                if (egg != null && (egg.name == name || egg.EggName == name)) return egg;
            }
            return null;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);

            // Khởi tạo các slot máy ấp nếu null
            if (incubatorSlots == null || incubatorSlots.Length != MAX_INCUBATOR_SLOTS)
            {
                incubatorSlots = new PetIncubatorSlot[MAX_INCUBATOR_SLOTS];
            }
            for (int i = 0; i < MAX_INCUBATOR_SLOTS; i++)
            {
                if (incubatorSlots[i] == null)
                {
                    incubatorSlots[i] = new PetIncubatorSlot();
                }
            }
        }

        /// <summary>
        /// Mô tả: Đảm bảo PetEggInventory.Instance luôn tồn tại kể cả khi Scene test hiện tại chưa gắn sẵn vào GameManager.
        /// Tham số: Không.
        /// Trả về: Instance đang hoạt động của PetEggInventory.
        /// Lỗi: Không.
        /// Tác dụng phụ: Nếu chưa có trong Scene, tìm theo FindFirstObjectByType hoặc tạo mới trên GameSaveManager/GameObject độc lập.
        /// </summary>
        public static PetEggInventory EnsureInstance()
        {
            if (Instance != null) return Instance;

            PetEggInventory existing = FindFirstObjectByType<PetEggInventory>(FindObjectsInactive.Include);
            if (existing != null)
            {
                Instance = existing;
                return Instance;
            }

            GameObject host = GameSaveManager.Instance != null
                ? GameSaveManager.Instance.gameObject
                : new GameObject("PetEggInventory");
            Instance = host.AddComponent<PetEggInventory>();
            DontDestroyOnLoad(host);
            Debug.LogWarning("[PetEggInventory] Tự khởi tạo PetEggInventory vì Scene hiện tại chưa cấu hình sẵn.");
            return Instance;
        }

        /// <summary>
        /// Thêm trứng mới vào túi đồ trứng
        /// </summary>
        public bool AddEgg(PetEggData eggData)
        {
            if (eggData == null) return false;
            if (!registeredEggDatas.Contains(eggData))
            {
                registeredEggDatas.Add(eggData);
            }
            eggInventory.Add(eggData);
            Debug.Log($"[PetEggInventory] Đã nhặt được trứng: {eggData.EggName}");
            OnInventoryChanged?.Invoke();
            return true;
        }

        /// <summary>
        /// Xóa trứng khỏi túi trứng (nếu hủy hoặc dùng)
        /// </summary>
        public bool RemoveEgg(PetEggData eggData)
        {
            bool result = eggInventory.Remove(eggData);
            if (result) OnInventoryChanged?.Invoke();
            return result;
        }

        /// <summary>
        /// Đặt trứng từ túi vào máy ấp thứ slotIndex (0..2)
        /// </summary>
        public bool PlaceEggInIncubator(int eggInventoryIndex, int slotIndex)
        {
            if (slotIndex < 0 || slotIndex >= MAX_INCUBATOR_SLOTS) return false;
            if (eggInventoryIndex < 0 || eggInventoryIndex >= eggInventory.Count) return false;
            if (incubatorSlots[slotIndex].IsOccupied)
            {
                Debug.LogWarning($"[PetEggInventory] Máy ấp số {slotIndex + 1} đang có trứng!");
                return false;
            }

            PetEggData egg = eggInventory[eggInventoryIndex];
            eggInventory.RemoveAt(eggInventoryIndex);
            incubatorSlots[slotIndex].PlaceEgg(egg);

            Debug.Log($"[PetEggInventory] Đã đặt trứng '{egg.EggName}' vào máy ấp số {slotIndex + 1}.");

            OnInventoryChanged?.Invoke();
            OnIncubatorUpdated?.Invoke(slotIndex);
            return true;
        }

        /// <summary>
        /// Nhận Pet từ máy ấp khi đã đếm ngược xong
        /// </summary>
        public bool ClaimHatchedPet(int slotIndex)
        {
            if (slotIndex < 0 || slotIndex >= MAX_INCUBATOR_SLOTS) return false;
            var slot = incubatorSlots[slotIndex];
            if (!slot.IsOccupied) return false;
            if (!slot.IsReadyToHatch())
            {
                Debug.LogWarning($"[PetEggInventory] Máy ấp số {slotIndex + 1} chưa đủ thời gian ấp!");
                return false;
            }

            PetData hatchedPet = slot.Hatch();
            if (hatchedPet != null)
            {
                Debug.Log($"[PetEggInventory] CHÚC MỪNG! Ấp trứng thành công ra Linh Thú: {hatchedPet.PetName}");
                
                // Mở khóa Pet trong PetManager
                if (PetManager.Instance != null)
                {
                    PetManager.Instance.AddOwnedPet(hatchedPet.PetType);
                }

                // Phát sự kiện để hiển thị UI Popup mở quà Linh Thú
                OnEggHatched?.Invoke(hatchedPet);
            }

            OnIncubatorUpdated?.Invoke(slotIndex);
            return true;
        }

        /// <summary>
        /// Nạp lại dữ liệu túi trứng & máy ấp từ SaveData
        /// </summary>
        public void LoadSaveData(List<PetEggData> loadedEggs, List<PetEggData> incubatorEggs, List<long> endTicks)
        {
            eggInventory.Clear();
            if (loadedEggs != null)
            {
                eggInventory.AddRange(loadedEggs);
            }

            for (int i = 0; i < MAX_INCUBATOR_SLOTS; i++)
            {
                if (incubatorSlots[i] == null) incubatorSlots[i] = new PetIncubatorSlot();

                if (incubatorEggs != null && i < incubatorEggs.Count && incubatorEggs[i] != null)
                {
                    long ticks = (endTicks != null && i < endTicks.Count) ? endTicks[i] : 0;
                    incubatorSlots[i].LoadState(incubatorEggs[i], ticks);
                }
                else
                {
                    incubatorSlots[i].Clear();
                }
            }

            OnInventoryChanged?.Invoke();
            for (int i = 0; i < MAX_INCUBATOR_SLOTS; i++)
            {
                OnIncubatorUpdated?.Invoke(i);
            }
        }
    }
}
