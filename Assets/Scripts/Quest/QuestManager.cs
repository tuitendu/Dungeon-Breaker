using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Singleton quan ly toan bo quest: state, progress, reset timer.
/// Tu dong lang nghe event OnEnemyKilled tu EnemyStats.Die().
///
/// [Mo rong]:
///   - Them CollectItem: lang nghe event tu InventoryManager.OnItemAdded
///   - Them ReachLocation: lang nghe event tu LocationTrigger
///   - Them Daily Quest: questType moi reset luc 0:00 moi ngay
///   - Them Quest chain: sau khi hoan thanh quest A thi unlock quest B
/// </summary>
public class QuestManager : MonoBehaviour
{
    public static QuestManager Instance { get; private set; }

    // Event bao QuestBoardUI refresh lai danh sach
    public event Action OnQuestStateChanged;

    // Event enemy bi giet – EnemyStats.Die() goi ReportEnemyKill() de fire
    public static event Action<string> OnEnemyKilled;

    // [Mo rong] Event them neu can: item collect, location reached, v.v.
    // public static event Action<string, int> OnItemCollected;

    [Header("Tat ca quest trong game (keo tat ca QuestData .asset vao day)")]
    [SerializeField] private QuestData[] allQuests;

    // Runtime state cua tung quest, key = questID
    private Dictionary<string, QuestRuntimeState> runtimeStates = new();

    // ─────────────────────────────────────────────────────────────────────────

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
        InitRuntimeStates();
    }

    private void OnEnable()  => OnEnemyKilled += HandleEnemyKilled;
    private void OnDisable() => OnEnemyKilled -= HandleEnemyKilled;

    // ── Khoi tao runtime state tu allQuests ──────────────────────────────────
    private void InitRuntimeStates()
    {
        runtimeStates.Clear();
        if (allQuests == null) return;

        foreach (var quest in allQuests)
        {
            if (quest == null) continue;

            if (string.IsNullOrEmpty(quest.questID))
            {
                Debug.LogError($"[QuestManager] Quest '{quest.questName}' chưa có Quest ID! Hãy điền Quest ID duy nhất trong Inspector cho file QuestData này.");
                continue;
            }

            if (runtimeStates.ContainsKey(quest.questID))
            {
                Debug.LogError($"[QuestManager] TRÙNG QUEST ID: '{quest.questID}' trên quest '{quest.questName}'! Tất cả QuestData phải có questID KHÁC NHAU. Hãy đổi questID trong Inspector.");
            }
            else
            {
                runtimeStates[quest.questID] = new QuestRuntimeState(quest.questID);
            }
        }
    }

    // Map Unlock tracking - mặc định Map 1 luôn mở
    private HashSet<int> unlockedMapIDs = new HashSet<int> { 1 };

    // ─── Map Unlock API ──────────────────────────────────────────────────────

    public bool IsMapUnlocked(int mapID)
    {
        return unlockedMapIDs.Contains(mapID);
    }

    public void UnlockMap(int mapID)
    {
        if (!unlockedMapIDs.Contains(mapID))
        {
            unlockedMapIDs.Add(mapID);
            Debug.Log($"[QuestManager] *** ĐÃ MỞ KHÓA MAP {mapID}! ***");
            OnQuestStateChanged?.Invoke();
            GameSaveManager.Instance?.SaveQuestOnly();
        }
    }

    public List<int> GetUnlockedMapIDs()
    {
        return new List<int>(unlockedMapIDs);
    }

    public void SetUnlockedMapIDs(List<int> mapIDs)
    {
        if (mapIDs == null || mapIDs.Count == 0)
        {
            unlockedMapIDs = new HashSet<int> { 1 };
            return;
        }
        unlockedMapIDs = new HashSet<int>(mapIDs);
        if (!unlockedMapIDs.Contains(1)) unlockedMapIDs.Add(1);
    }

    // ─── Public API ──────────────────────────────────────────────────────────

    /// <summary>
    /// Lay tat ca quest thuoc mapID.
    /// Ho tro quest hien thi tren nhieu map neu minMapID <= mapID <= maxMapID.
    /// Tu dong check va reset neu Repeatable da het gio.
    /// Sap xep theo QuestData.sortOrder.
    /// </summary>
    public List<QuestData> GetQuestsByMap(int mapID)
    {
        var result = new List<QuestData>();
        if (allQuests == null) return result;

        foreach (var quest in allQuests)
        {
            if (quest == null) continue;
            // Bỏ qua nhiệm vụ riêng của NPC (không hiển thị trên Bảng Nhiệm Vụ)
            if (!quest.showOnQuestBoard) continue;

            // Nếu mapID > 0: lọc theo Map ID chỉ định
            if (mapID > 0)
            {
                if (mapID < quest.minMapID || mapID > quest.maxMapID) continue;
            }
            else
            {
                // Nếu mapID <= 0: Hiển thị tất cả quest của các Map ĐÃ ĐƯỢC MỞ KHÓA
                if (!IsMapUnlocked(quest.minMapID)) continue;
            }

            TryResetQuest(quest.questID);

            var state = GetState(quest.questID);
            if (state == QuestState.Hidden) continue; // OneTime da xong, an vinh vien

            result.Add(quest);
        }

        // Sap xep theo sortOrder de de mo rong sau
        result.Sort((a, b) => a.sortOrder.CompareTo(b.sortOrder));
        return result;
    }

    public QuestState GetState(string questID)
    {
        if (runtimeStates.TryGetValue(questID, out var rs)) return rs.state;
        return QuestState.Available;
    }

    public int GetProgress(string questID)
    {
        if (runtimeStates.TryGetValue(questID, out var rs)) return rs.currentProgress;
        return 0;
    }

    /// <summary>Player nhan "Nhan Nhiem Vu"</summary>
    public bool AcceptQuest(string questID)
    {
        if (string.IsNullOrEmpty(questID)) return false;
        if (GetState(questID) != QuestState.Available) return false;

        // Tự động tạo RuntimeState nếu chưa có (tránh lỗi khi quên kéo QuestData vào allQuests)
        if (!runtimeStates.ContainsKey(questID))
        {
            Debug.LogWarning($"[QuestManager] QuestID '{questID}' không có trong allQuests! Tự động tạo runtime state. Hãy kéo QuestData vào allQuests trong Inspector.");
            runtimeStates[questID] = new QuestRuntimeState(questID);
        }

        runtimeStates[questID].state           = QuestState.InProgress;
        runtimeStates[questID].currentProgress = 0;

        Debug.Log($"[QuestManager] Nhan nhiem vu thanh cong: {GetQuestData(questID)?.questName ?? questID}");
        OnQuestStateChanged?.Invoke();
        // Dùng SaveQuestOnly để luôn lưu được quest dù ValidateReferences() fail
        GameSaveManager.Instance?.SaveQuestOnly();
        return true;
    }

    /// <summary>Player nhan "Thu Thuong" khi quest o trang thai Completed.</summary>
    public bool ClaimReward(string questID)
    {
        var quest = GetQuestData(questID);
        if (quest == null) return false;
        if (GetState(questID) != QuestState.Completed) return false;

        // Phat thuong
        GiveRewards(quest);

        // Doi state
        var rs = runtimeStates[questID];
        if (quest.questType == QuestType.OneTime)
        {
            rs.state = QuestState.Hidden;
        }
        else // Repeatable
        {
            rs.state           = QuestState.Claimed;
            rs.claimedTime     = DateTimeOffset.UtcNow.ToString("O"); // ISO 8601 UTC string
            rs.currentProgress = 0;
        }

        // CHỈ khi nhận thưởng quest tiêu diệt boss (unlocksMapID > 0) mới tự động mở khóa map mới!
        if (quest.unlocksMapID > 0)
        {
            UnlockMap(quest.unlocksMapID);
            Debug.Log($"[QuestManager] Đã nhận thưởng quest Boss '{quest.questName}' ➔ Mở khóa Map {quest.unlocksMapID} thành công!");
        }

        Debug.Log($"[QuestManager] Da nhan thuong: {quest.questName}");
        OnQuestStateChanged?.Invoke();
        // Dùng SaveQuestOnly để luôn lưu được quest dù ValidateReferences() fail
        GameSaveManager.Instance?.SaveQuestOnly();
        return true;
    }

    // ─── Xu ly event kill ────────────────────────────────────────────────────

    private void HandleEnemyKilled(string enemyID)
    {
        bool anyChanged = false;
        Debug.Log($"[QuestManager] HandleEnemyKilled: enemyID='{enemyID}' | Tổng quest trong allQuests: {(allQuests != null ? allQuests.Length : 0)}");

        HashSet<string> processedQuestIDs = new HashSet<string>();

        foreach (var quest in allQuests)
        {
            if (quest == null || string.IsNullOrEmpty(quest.questID)) continue;
            // Bỏ qua nếu questID này đã được xử lý trong lượt kill này (tránh lặp do allQuests chứa phần tử trùng)
            if (processedQuestIDs.Contains(quest.questID)) continue;

            if (quest.goalType != QuestGoalType.KillEnemy) continue;

            QuestState state = GetState(quest.questID);
            Debug.Log($"[QuestManager] → Quest '{quest.questName}' | targetID='{quest.targetID}' | state={state} | khớp ID: {quest.targetID == enemyID}");

            if (quest.targetID != enemyID) continue;
            if (state != QuestState.InProgress) continue;

            processedQuestIDs.Add(quest.questID);

            var rs = runtimeStates[quest.questID];
            rs.currentProgress = Mathf.Min(rs.currentProgress + 1, quest.requiredAmount);

            Debug.Log($"[QuestManager] {quest.questName}: {rs.currentProgress}/{quest.requiredAmount}");

            if (rs.currentProgress >= quest.requiredAmount)
            {
                rs.state = QuestState.Completed;
                Debug.Log($"[QuestManager] Hoan thanh: {quest.questName}");
                NotifyQuestCompleted(quest);
            }
            anyChanged = true;
        }

        if (anyChanged) OnQuestStateChanged?.Invoke();
    }

    // [Mo rong] Them handler cho CollectItem
    // private void HandleItemCollected(string itemID, int amount) { ... }

    // [Mo rong] Them handler cho ReachLocation
    // private void HandleLocationReached(string locationID) { ... }

    // ─── Reset timer ─────────────────────────────────────────────────────────

    private void TryResetQuest(string questID)
    {
        var quest = GetQuestData(questID);
        if (quest == null || quest.questType != QuestType.Repeatable) return;

        var rs = runtimeStates[questID];
        if (rs.state != QuestState.Claimed) return;
        if (string.IsNullOrEmpty(rs.claimedTime)) return;

        if (DateTimeOffset.TryParse(rs.claimedTime, out DateTimeOffset claimed))
        {
            double hoursElapsed = (DateTimeOffset.UtcNow - claimed).TotalHours;
            if (hoursElapsed >= quest.resetAfterHours)
            {
                rs.state           = QuestState.Available;
                rs.currentProgress = 0;
                rs.claimedTime     = null;
                Debug.Log($"[QuestManager] Reset: {quest.questName}");
            }
        }
    }

    /// <summary>Thoi gian con lai den khi reset (TimeSpan.Zero neu da reset hoac khong phai Claimed).</summary>
    public TimeSpan GetResetTimeRemaining(string questID)
    {
        var quest = GetQuestData(questID);
        if (quest == null) return TimeSpan.Zero;

        if (!runtimeStates.TryGetValue(questID, out var rs)) return TimeSpan.Zero;
        if (rs.state != QuestState.Claimed || string.IsNullOrEmpty(rs.claimedTime))
            return TimeSpan.Zero;

        if (DateTimeOffset.TryParse(rs.claimedTime, out DateTimeOffset claimed))
        {
            TimeSpan remaining = claimed.AddHours(quest.resetAfterHours) - DateTimeOffset.UtcNow;
            return remaining > TimeSpan.Zero ? remaining : TimeSpan.Zero;
        }
        return TimeSpan.Zero;
    }

    // ─── Save / Load ─────────────────────────────────────────────────────────

    /// <summary>Goi tu GameSaveManager.SaveGame() – lay du lieu de ghi file.</summary>
    public List<QuestSaveEntry> GetSaveData()
    {
        var list = new List<QuestSaveEntry>();
        foreach (var kv in runtimeStates)
            list.Add(new QuestSaveEntry
            {
                questID         = kv.Key,
                state           = kv.Value.state,
                currentProgress = kv.Value.currentProgress,
                claimedTime     = kv.Value.claimedTime
            });
        return list;
    }

    /// <summary>Goi tu GameSaveManager.LoadGame() – khoi phuc state.</summary>
    public void LoadSaveData(List<QuestSaveEntry> entries)
    {
        if (entries == null) return;
        foreach (var e in entries)
        {
            if (!runtimeStates.ContainsKey(e.questID))
                runtimeStates[e.questID] = new QuestRuntimeState(e.questID);

            runtimeStates[e.questID].state           = e.state;
            runtimeStates[e.questID].currentProgress = e.currentProgress;
            runtimeStates[e.questID].claimedTime     = e.claimedTime;
        }
    }

    // ─── Helpers ─────────────────────────────────────────────────────────────

    public QuestData GetQuestData(string questID)
    {
        if (allQuests == null) return null;
        foreach (var q in allQuests)
            if (q != null && q.questID == questID) return q;
        return null;
    }

    private void GiveRewards(QuestData quest)
    {
        // Vang
        if (quest.goldReward > 0)
            PlayerWallet.Instance?.AddGold(quest.goldReward);

        // EXP
        if (quest.expReward > 0)
            FindFirstObjectByType<PlayerLevel>()?.AddExp(quest.expReward);

        // Item
        if (quest.itemRewards != null)
        {
            var inv = FindFirstObjectByType<InventoryManager>();
            if (inv != null)
                foreach (var reward in quest.itemRewards)
                    if (reward?.item != null)
                        inv.AddItem(reward.item, reward.quantity);
        }
    }

    private void NotifyQuestCompleted(QuestData quest)
    {
        // TODO: Ket noi voi FloatingText hoac NotificationBanner
        // Hien tai chi debug log
        Debug.Log($"[QuestManager] Quest hoan thanh: {quest.questName}");
    }

    // ─── Static helper de EnemyStats goi ─────────────────────────────────────

    /// <summary>
    /// Goi trong EnemyStats.Die() de bao kill.
    /// Vi du: QuestManager.ReportEnemyKill(enemyID);
    /// </summary>
    public static void ReportEnemyKill(string enemyID)
    {
        if (string.IsNullOrEmpty(enemyID)) return;
        OnEnemyKilled?.Invoke(enemyID);
    }

    // [Mo rong] Them khi co CollectItem quest
    // public static void ReportItemCollected(string itemID, int amount)
    // {
    //     OnItemCollected?.Invoke(itemID, amount);
    // }
}

// ─── Runtime State (chi ton tai trong RAM, dong bo voi save file) ─────────────

[Serializable]
public class QuestRuntimeState
{
    public string     questID;
    public QuestState state           = QuestState.Available;
    public int        currentProgress = 0;
    public string     claimedTime     = null; // ISO 8601 UTC string

    public QuestRuntimeState(string id) { questID = id; }
}

// ─── Save Entry (serialize vao SaveData.questSaves) ──────────────────────────

[Serializable]
public class QuestSaveEntry
{
    public string     questID;
    public QuestState state;
    public int        currentProgress;
    public string     claimedTime;
}
