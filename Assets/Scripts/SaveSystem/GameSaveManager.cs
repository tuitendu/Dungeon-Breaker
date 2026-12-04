using System.Collections.Generic;
using UnityEngine;
using RPG.Tutorial;

/// <summary>
/// Singleton MonoBehaviour that coordinates between game systems and the save file.
/// Attach this to a persistent GameManager object in the scene.
/// DefaultExecutionOrder(100) đảm bảo Start() chạy SAU PlayerLevel, PlayerWallet.
/// </summary>
[DefaultExecutionOrder(100)]
public class GameSaveManager : MonoBehaviour
{
    public static GameSaveManager Instance { get; private set; }

    [Header("Save Settings")]
    [SerializeField] private int saveSlot = 0;
    [SerializeField] private float autoSaveInterval = 30f; // giây, đặt 0 để tắt
    [Tooltip("Tick để tự động load file save khi vừa vào game. Tắt đi khi muốn test trực tiếp Scene hiện tại.")]
    [SerializeField] private bool autoLoadOnStart = true;

    // References to game systems - assigned via Inspector or auto-found in Awake.
    [Header("References")]
    [SerializeField] private PlayerStats    playerStats;
    [SerializeField] private PlayerLevel    playerLevel;
    [SerializeField] private PlayerWallet   playerWallet;
    [SerializeField] private InventoryManager  inventoryManager;
    [SerializeField] private EquipmentManager  equipmentManager;

    // Reference to the item database so we can look up ItemData by name on load.
    [SerializeField] private ItemDatabase itemDatabase;

    [Header("Class Advancement")]
    [Tooltip("RuntimeAnimatorController của dạng đã Chuyển Dạng (Hiệp Sĩ Cao Cấp). " +
             "Gán cùng giá trị với field transformedAnimator trong ClassAdvancementNPC.")]
    [SerializeField] private RuntimeAnimatorController transformedAnimatorController;

    [Header("Map Config")]
    public string currentMapID = "MainMap";

    [Header("Respawn Config (Điểm hồi sinh khi chết)")]
    [Tooltip("ID của Map nơi người chơi sống dậy. Ví dụ: MainMap")]
    public string respawnMapID = "MainMap";
    [Tooltip("Toạ độ X,Y trên bản đồ (lấy tọa độ của 1 cái giường/lửa trại)")]
    public Vector2 respawnPosition = Vector2.zero;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            // Cập nhật cấu hình của Map mới (tọa độ Respawn, Map ID) từ Inspector của Scene này vào Singleton đang chạy
            if (this.respawnPosition != Vector2.zero)
            {
                Instance.respawnPosition = this.respawnPosition;
            }
            if (!string.IsNullOrEmpty(this.respawnMapID))
            {
                Instance.respawnMapID = this.respawnMapID;
            }
            if (!string.IsNullOrEmpty(this.currentMapID))
            {
                Instance.currentMapID = this.currentMapID;
            }

            Debug.Log($"[GameSaveManager] Đã đồng bộ Respawn Position mới cho Scene '{gameObject.scene.name}': {Instance.respawnPosition}");

            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        ResolveReferences();
    }

    private void OnEnable()
    {
        UnityEngine.SceneManagement.SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDisable()
    {
        UnityEngine.SceneManagement.SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void OnSceneLoaded(UnityEngine.SceneManagement.Scene scene, UnityEngine.SceneManagement.LoadSceneMode mode)
    {
        if (scene.name != "MainMenu")
        {
            currentMapID = scene.name;
            respawnMapID = scene.name;
            Debug.Log($"[GameSaveManager] Đã cập nhật currentMapID & respawnMapID theo Scene hoạt động: {currentMapID}");
        }
    }

    private void Start()
    {
        // Auto-load khi game khởi động (chỉ load khi autoLoadOnStart được bật).
        if (autoLoadOnStart && SaveSystem.HasSave(saveSlot))
        {
            SaveData data = SaveSystem.Load(saveSlot);
            if (data != null && !string.IsNullOrEmpty(data.lastMapID) && data.lastMapID != UnityEngine.SceneManagement.SceneManager.GetActiveScene().name)
            {
                StartCoroutine(LoadSaveSceneRoutine(data.lastMapID, data));
            }
            else
            {
                LoadGame();
            }
        }

        // Bật auto-save định kỳ.
        if (autoSaveInterval > 0f)
        {
            InvokeRepeating(nameof(SaveGame), autoSaveInterval, autoSaveInterval);
            Debug.Log("[GameSaveManager] Auto-save bật, mỗi " + autoSaveInterval + "s.");
        }
    }

    private System.Collections.IEnumerator LoadSaveSceneRoutine(string sceneName, SaveData data)
    {
        // 1. Làm tối màn hình
        if (SceneFadeManager.Instance != null)
            yield return StartCoroutine(SceneFadeManager.Instance.FadeRoutine(1f, 1f));

        // 2. Tải Scene đã lưu
        yield return UnityEngine.SceneManagement.SceneManager.LoadSceneAsync(sceneName);

        // 3. Cập nhật lại các tham chiếu mới trong Scene mới
        ResolveReferences();

        // 4. Áp dụng toàn bộ dữ liệu lưu trữ (bao gồm cả vị trí Player)
        LoadGame(restorePosition: true);

        // 5. Làm sáng màn hình
        if (SceneFadeManager.Instance != null)
            yield return StartCoroutine(SceneFadeManager.Instance.FadeRoutine(0f, 1f));
    }

    // Save khi người chơi tắt game.
    private void OnApplicationQuit()
    {
        SaveGame();
        Debug.Log("[GameSaveManager] Đã lưu khi thoát game.");
    }

    // Save khi app vào background (quan trọng trên mobile).
    private void OnApplicationPause(bool paused)
    {
        if (paused) SaveGame();
    }

    // ── Test trong Editor ────────────────────────────────────────
    // Chuột phải vào component trong Inspector → chọn để test
    [UnityEngine.ContextMenu("💾 Save Game NOW")]
    private void EditorSave() => SaveGame();

    [UnityEngine.ContextMenu("📂 Load Game NOW")]
    private void EditorLoad() => LoadGame();

    [UnityEngine.ContextMenu("🗑️ Delete Save")]
    private void EditorDelete() => DeleteSave();

    // -------------------------------------------------------------------------
    // Public API
    // -------------------------------------------------------------------------

    /// <summary>
    /// Lưu RIÊNG quest state — không cần player references hợp lệ.
    /// Gọi từ QuestManager.AcceptQuest() / ClaimReward() để đảm bảo
    /// quest luôn được lưu dù các system khác chưa sẵn sàng.
    /// </summary>
    public int SaveSlot => saveSlot;

    public void SaveQuestOnly()
    {
        if (QuestManager.Instance == null) return;

        // Load save hiện tại để không xóa mất data player
        SaveData data = SaveSystem.Load(saveSlot) ?? new SaveData();
        data.questSaves = QuestManager.Instance.GetSaveData();
        data.unlockedMapIDs = QuestManager.Instance.GetUnlockedMapIDs();
        SaveSystem.Save(data, saveSlot);
        Debug.Log("[GameSaveManager] Đã lưu quest state & unlocked maps.");
    }

    /// <summary>
    /// Lưu RIÊNG tiến độ Tutorial để không bị mất khi chuyển scene trước khi các hệ thống Player khởi tạo xong.
    /// </summary>
    public void SaveTutorialOnly()
    {
        if (TutorialManager.Instance == null || !TutorialManager.Instance.ShouldSaveProgress) return;

        SaveData data = SaveSystem.Load(saveSlot);
        if (data == null)
        {
            // Lần đầu chơi chưa có file save: ưu tiên lưu đầy đủ để giữ đúng map MainHome & HP/MP ban đầu
            if (ValidateReferences())
            {
                SaveGame();
                return;
            }

            data = new SaveData();
            string sceneName = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
            data.lastMapID = (!string.IsNullOrEmpty(sceneName) && sceneName != "MainMenu" && sceneName != "Story")
                ? sceneName
                : "MainHome";
            data.currentHP   = 100;
            data.currentMana = 50;
        }

        TutorialManager.Instance.WriteSaveData(data);
        SaveSystem.Save(data, saveSlot);
    }

    /// <summary>
    /// Bật/tắt cờ isTransformedClass, đổi Animator sang dạng Hiệp Sĩ Cao Cấp,
    /// và lưu ngay vào file save.
    /// Gọi từ ClassAdvancementNPC sau khi Chuyển Dạng thành công, hoặc từ LoadGame khi khôi phục.
    /// </summary>
    public void SetTransformedClass(bool value)
    {
        // 1. Áp dụng flag lên Player_CombatBase runtime (unlock skill mới)
        var combat = FindFirstObjectByType<Player_CombatBase>();
        if (combat != null) combat.SetTransformed(value);

        // 2. Đổi Animator sang dạng Hiệp Sĩ Cao Cấp nếu đã chuyển dạng
        if (value && transformedAnimatorController != null)
        {
            GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
            Animator playerAnim = playerObj != null ? playerObj.GetComponentInChildren<Animator>() : null;
            if (playerAnim != null)
            {
                playerAnim.runtimeAnimatorController = transformedAnimatorController;
                Debug.Log("[GameSaveManager] Đã khôi phục Animator Hiệp Sĩ Cao Cấp cho Player.");
            }
            else
            {
                Debug.LogWarning("[GameSaveManager] Không tìm thấy Animator trên Player khi khôi phục chuyển dạng!");
            }
        }

        // 3. Lưu trực tiếp vào file save để tránh mất state khi Load lại game
        SaveData data = SaveSystem.Load(saveSlot) ?? new SaveData();
        data.isTransformedClass = value;
        SaveSystem.Save(data, saveSlot);
        Debug.Log($"[GameSaveManager] SetTransformedClass({value}) — Đã lưu.");
    }

    /// <summary>
    /// Collects data from all game systems and writes a save file.
    /// Call this when the player pauses, exits a dungeon, etc.
    /// </summary>
    public void SaveGame()
    {
        if (!ValidateReferences()) return;

        SaveData data = new SaveData();

        // PlayerLevel
        data.level      = playerLevel.CurrentLevel;
        data.currentExp = playerLevel.CurrentExp;

        // PlayerWallet
        data.gold = playerWallet.CurrentGold;

        // PlayerStats
        data.currentHP   = Mathf.Max(0, playerStats.currentHealth); // clamp: không lưu HP âm
        data.currentMana = Mathf.Max(0, playerStats.currentMana);

        // World position & Map ID
        string activeSceneName = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
        if (activeSceneName != "MainMenu")
        {
            currentMapID = activeSceneName;
        }
        data.playerPosX = playerStats.transform.position.x;
        data.playerPosY = playerStats.transform.position.y;
        data.lastMapID = currentMapID;

        // Inventory
        CollectInventoryData(data);

        // Equipment (trang bị đang mặc)
        CollectEquipmentData(data);

        // Quest System
        if (QuestManager.Instance != null)
        {
            data.questSaves = QuestManager.Instance.GetSaveData();
            data.unlockedMapIDs = QuestManager.Instance.GetUnlockedMapIDs();
        }

        // Class Advancement
        var combat = FindFirstObjectByType<Player_CombatBase>();
        data.isTransformedClass = combat != null && combat.isTransformed;

        // Pet & Egg Incubator System
        CollectPetData(data);

        // Skill Tree System
        if (RPG.SkillTree.SkillTreeManager.Instance != null)
        {
            data.skillTreeJson = RPG.SkillTree.SkillTreeManager.Instance.SerializeData();
        }

        // Onboarding / Tutorial System
        if (TutorialManager.Instance != null)
        {
            TutorialManager.Instance.WriteSaveData(data);
        }

        SaveSystem.Save(data, saveSlot);
    }

    /// <summary>
    /// Reads the save file and applies data back to all game systems.
    /// </summary>
    public void LoadGame(bool restorePosition = true)
    {
        if (!ValidateReferences()) return;

        SaveData data = SaveSystem.Load(saveSlot);
        if (data == null) return;

        // PlayerLevel - use reflection-friendly public setter approach.
        playerLevel.SetLevelData(data.level, data.currentExp);

        // PlayerWallet
        playerWallet.SetGold(data.gold);

        // PlayerStats — clamp về [0, MaxHP] để tránh load HP âm hoặc vượt max
        playerStats.currentHealth = Mathf.Clamp(data.currentHP,   0, playerStats.HP);
        playerStats.currentMana   = Mathf.Clamp(data.currentMana, 0, playerStats.MP);
        // Nếu HP = 0 (chết), hồi về 1 để không bị stuck dead state
        if (playerStats.currentHealth <= 0) playerStats.currentHealth = 1;
        playerStats.RefreshUI();

        // Quest System (Load lại trạng thái nhiệm vụ & unlocked maps)
        if (QuestManager.Instance != null)
        {
            if (data.questSaves != null)
                QuestManager.Instance.LoadSaveData(data.questSaves);
            if (data.unlockedMapIDs != null)
                QuestManager.Instance.SetUnlockedMapIDs(data.unlockedMapIDs);
        }

        // Class Advancement — khôi phục trạng thái chuyển dạng (không mất)
        if (data.isTransformedClass)
            SetTransformedClass(true);

        // World position & Camera boundary
        if (restorePosition)
        {
            playerStats.transform.position = new UnityEngine.Vector3(
                data.playerPosX,
                data.playerPosY,
                playerStats.transform.position.z
            );

            currentMapID = data.lastMapID;
            if (string.IsNullOrEmpty(currentMapID)) currentMapID = "MainMap";

            // Tự động sửa lỗi nếu Player ở ngoài giới hạn bản đồ (Auto-Fix out of bounds)
            if (MapBoundaryManager.Current != null && MapBoundaryManager.Current.BoundaryCollider != null)
            {
                UnityEngine.Vector2 playerPos2D = new UnityEngine.Vector2(playerStats.transform.position.x, playerStats.transform.position.y);
                if (!MapBoundaryManager.Current.IsInsideBoundary(playerPos2D))
                {
                    UnityEngine.Vector3 safePos = MapBoundaryManager.Current.DefaultSpawnPoint != null
                        ? MapBoundaryManager.Current.DefaultSpawnPoint.position
                        : new UnityEngine.Vector3(respawnPosition.x, respawnPosition.y, playerStats.transform.position.z);

                    UnityEngine.Debug.LogWarning($"[GameSaveManager] Phát hiện Player ở ngoài giới hạn bản đồ (tại {playerPos2D}). Đưa về vị trí an toàn: {safePos}");
                    playerStats.transform.position = safePos;
                }
            }

            Debug.Log($"[Save/Load] Đang load Map ID: {currentMapID}");
            MapBoundaryManager.Current?.ApplyBoundaryToCamera();
        }
        else
        {
            // Nếu không khôi phục vị trí (chuyển cảnh), kích hoạt cập nhật Camera Confiner cho Scene mới
            MapBoundaryManager.Current?.ApplyBoundaryToCamera();
        }

        // Inventory
        ApplyInventoryData(data);

        // Equipment (trang bị đang mặc) - load SAU inventory để tránh conflict
        ApplyEquipmentData(data);

        // Pet & Incubator System
        ApplyPetData(data);

        // Skill Tree System
        if (RPG.SkillTree.SkillTreeManager.Instance != null && !string.IsNullOrEmpty(data.skillTreeJson))
        {
            RPG.SkillTree.SkillTreeManager.Instance.DeserializeData(data.skillTreeJson);
        }

        // Onboarding / Tutorial System
        if (TutorialManager.Instance != null)
        {
            TutorialManager.Instance.LoadSaveData(data);
        }
    }

    /// <summary>
    /// Deletes the current slot's save file and resets story intro state.
    /// </summary>
    public void DeleteSave()
    {
        SaveSystem.Delete(saveSlot);
        StoryIntroController.ResetStoryWatched();
        if (TutorialManager.Instance != null)
        {
            TutorialManager.Instance.ResetTutorialState(saveImmediately: false);
        }
    }

    // -------------------------------------------------------------------------
    // Internal helpers
    // -------------------------------------------------------------------------

    private void CollectInventoryData(SaveData data)
    {
        data.inventoryItemIDs.Clear();
        data.inventoryItemAmounts.Clear();

        for (int i = 0; i < inventoryManager.SlotCount; i++)
        {
            InventorySlot slot = inventoryManager.GetSlot(i);

            if (slot == null || slot.IsEmpty())
            {
                data.inventoryItemIDs.Add(string.Empty);
                data.inventoryItemAmounts.Add(0);
            }
            else
            {
                // Ưu tiên dùng id, fallback sang itemName hoặc asset name
                string key = !string.IsNullOrEmpty(slot.Item.id)
                    ? slot.Item.id
                    : (!string.IsNullOrEmpty(slot.Item.itemName) ? slot.Item.itemName : slot.Item.name);
                data.inventoryItemIDs.Add(key);
                data.inventoryItemAmounts.Add(slot.Amount);
            }
        }
    }

    private void ApplyInventoryData(SaveData data)
    {
        if (itemDatabase == null)
        {
            Debug.LogWarning("[GameSaveManager] ItemDatabase is not assigned. Inventory will not be restored.");
            return;
        }

        inventoryManager.ClearInventory();

        for (int i = 0; i < data.inventoryItemIDs.Count; i++)
        {
            string id = data.inventoryItemIDs[i];
            if (string.IsNullOrEmpty(id)) continue;

            // Tìm theo id trước, fallback sang itemName (cho save file cũ)
            ItemData item = itemDatabase.GetItemById(id)
                         ?? itemDatabase.GetItemByName(id);

            if (item == null)
            {
                Debug.LogWarning("[GameSaveManager] Item not found (id/name): " + id);
                continue;
            }

            // allowAutoEquip = false: không tự equip khi load save
            // (tránh item trong túi bị đẩy ra equipment slot và mất dần)
            inventoryManager.AddItem(item, data.inventoryItemAmounts[i], false);
        }
    }

    private void CollectEquipmentData(SaveData data)
    {
        data.equipmentSlotNames.Clear();
        data.equipmentItemIDs.Clear();

        if (equipmentManager == null) return;

        System.Array slots = System.Enum.GetValues(typeof(EquipmentSlot));
        foreach (EquipmentSlot slot in slots)
        {
            EquipmentItemData item = equipmentManager.GetEquippedItem(slot);
            if (item != null)
            {
                data.equipmentSlotNames.Add(slot.ToString());
                // ưu tiên dùng id, fallback sang itemName
                string key = !string.IsNullOrEmpty(item.id) ? item.id : item.itemName;
                data.equipmentItemIDs.Add(key);
            }
        }

        Debug.Log($"[GameSaveManager] Đã lưu {data.equipmentSlotNames.Count} trang bị.");
    }

    private void ApplyEquipmentData(SaveData data)
    {
        if (equipmentManager == null)
        {
            Debug.LogWarning("[GameSaveManager] EquipmentManager is null, bỏ qua load equipment.");
            return;
        }
        if (itemDatabase == null)
        {
            Debug.LogWarning("[GameSaveManager] ItemDatabase is null, bỏ qua load equipment.");
            return;
        }

        for (int i = 0; i < data.equipmentSlotNames.Count; i++)
        {
            string key = data.equipmentItemIDs[i];
            // Tìm theo id trước, fallback sang itemName
            ItemData raw = itemDatabase.GetItemById(key)
                        ?? itemDatabase.GetItemByName(key);

            if (raw == null)
            {
                Debug.LogWarning("[GameSaveManager] Equipment not found (id/name): " + key);
                continue;
            }

            if (raw is EquipmentItemData equipItem)
            {
                equipmentManager.EquipFromSave(equipItem);
            }
        }

        Debug.Log($"[GameSaveManager] Đã load {data.equipmentSlotNames.Count} trang bị.");
    }

    public void ResolveReferences()
    {
        if (playerStats == null) playerStats = FindFirstObjectByType<PlayerStats>();
        if (playerLevel == null) playerLevel = FindFirstObjectByType<PlayerLevel>();
        if (playerWallet == null) playerWallet = FindFirstObjectByType<PlayerWallet>();
        if (inventoryManager == null) inventoryManager = FindFirstObjectByType<InventoryManager>();
        if (equipmentManager == null) equipmentManager = FindFirstObjectByType<EquipmentManager>();
    }

    private bool ValidateReferences()
    {
        // Tự động tìm lại các tham chiếu nếu chưa có
        ResolveReferences();

        bool valid = true;

        if (playerStats      == null) { Debug.LogError("[GameSaveManager] Missing PlayerStats.");      valid = false; }
        if (playerLevel      == null) { Debug.LogError("[GameSaveManager] Missing PlayerLevel.");      valid = false; }
        if (playerWallet     == null) { Debug.LogError("[GameSaveManager] Missing PlayerWallet.");     valid = false; }
        if (inventoryManager == null) { Debug.LogError("[GameSaveManager] Missing InventoryManager."); valid = false; }
        // EquipmentManager là optional — chỉ warn, không fail
        if (equipmentManager == null) Debug.LogWarning("[GameSaveManager] EquipmentManager not found, equipment sẽ không được lưu.");

        return valid;
    }

    private void CollectPetData(SaveData data)
    {
        if (RPG.Pet.PetManager.Instance != null)
        {
            var petMgr = RPG.Pet.PetManager.Instance;
            data.activePetType = petMgr.ActivePetData != null ? (int)petMgr.ActivePetData.PetType : 0;
            data.ownedPetTypes.Clear();
            foreach (var type in petMgr.OwnedPetTypes)
            {
                data.ownedPetTypes.Add((int)type);
            }
        }

        if (RPG.Pet.PetEggInventory.Instance != null)
        {
            var eggInv = RPG.Pet.PetEggInventory.Instance;
            data.eggInventoryAssetNames.Clear();
            foreach (var egg in eggInv.EggInventory)
            {
                if (egg != null) data.eggInventoryAssetNames.Add(egg.name);
            }

            data.incubatorEggAssetNames.Clear();
            data.incubatorEndTicks.Clear();
            foreach (var slot in eggInv.IncubatorSlots)
            {
                if (slot != null && slot.IsOccupied && slot.CurrentEggData != null)
                {
                    data.incubatorEggAssetNames.Add(slot.CurrentEggData.name);
                    data.incubatorEndTicks.Add(slot.EndTimeTicks);
                }
                else
                {
                    data.incubatorEggAssetNames.Add(string.Empty);
                    data.incubatorEndTicks.Add(0);
                }
            }
        }
    }

    private void ApplyPetData(SaveData data)
    {
        if (RPG.Pet.PetManager.Instance != null)
        {
            List<RPG.Pet.PetType> ownedList = new List<RPG.Pet.PetType>();
            if (data.ownedPetTypes != null)
            {
                foreach (int t in data.ownedPetTypes)
                {
                    ownedList.Add((RPG.Pet.PetType)t);
                }
            }
            RPG.Pet.PetManager.Instance.LoadSaveData((RPG.Pet.PetType)data.activePetType, ownedList);
        }

        if (RPG.Pet.PetEggInventory.Instance != null)
        {
            var eggInv = RPG.Pet.PetEggInventory.Instance;
            List<RPG.Pet.PetEggData> loadedEggs = new List<RPG.Pet.PetEggData>();
            if (data.eggInventoryAssetNames != null)
            {
                foreach (string name in data.eggInventoryAssetNames)
                {
                    var egg = eggInv.GetEggDataByName(name);
                    if (egg != null) loadedEggs.Add(egg);
                }
            }

            List<RPG.Pet.PetEggData> incubatorEggs = new List<RPG.Pet.PetEggData>();
            if (data.incubatorEggAssetNames != null)
            {
                foreach (string name in data.incubatorEggAssetNames)
                {
                    incubatorEggs.Add(eggInv.GetEggDataByName(name));
                }
            }

            eggInv.LoadSaveData(loadedEggs, incubatorEggs, data.incubatorEndTicks);
        }
    }
}
