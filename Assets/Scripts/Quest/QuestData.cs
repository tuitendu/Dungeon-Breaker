using System;
using UnityEngine;

// ─── Enums ───────────────────────────────────────────────────────────────────

public enum QuestType
{
    OneTime,    // Boss: chỉ làm 1 lần, không bao giờ reset
    Repeatable  // Slime/Orc: reset sau X giờ
}

public enum QuestGoalType
{
    KillEnemy,      // Tiêu diệt X enemy theo enemyID
    CollectItem,    // [Mở rộng] Nhặt X item từ túi đồ
    ReachLocation,  // [Mở rộng] Đến một vị trí / zone cụ thể
    EscortNPC,      // [Mở rộng] Bảo vệ NPC đến đích
    SurviveWave     // [Mở rộng] Sống sót qua X đợt wave
}

public enum QuestState
{
    Available,  // Có thể nhận
    InProgress, // Đang thực hiện (đã nhận, đang đếm tiến trình)
    Completed,  // Đủ điều kiện – chờ player bấm "Thu Thưởng"
    Claimed,    // Đã nhận thưởng – đang đếm ngược reset (Repeatable)
    Hidden      // OneTime đã hoàn thành – ẩn vĩnh viễn khỏi bảng
}

// ─── Reward Item ─────────────────────────────────────────────────────────────

[Serializable]
public class QuestItemReward
{
    [Tooltip("Kéo file ItemData .asset vào đây (không phải Prefab)")]
    public ItemData item;

    [Min(1)]
    public int quantity = 1;
}

// ─── Main ScriptableObject ───────────────────────────────────────────────────

[CreateAssetMenu(fileName = "Quest_New", menuName = "Game/Quest/QuestData")]
public class QuestData : ScriptableObject
{
    // ── ID & Map ────────────────────────────────────────────────────────────
    [Header("ID va Map")]
    [Tooltip("Key unique dung cho save/load. Vi du: map1_kill_slime. KHONG duoc trung!")]
    public string questID;

    [Tooltip("Map tối thiểu xuất hiện quest này (1-5)")]
    [Range(1, 5)]
    public int minMapID = 1;

    [Tooltip("Map tối đa xuất hiện quest này (1-5). Ví dụ min=1, max=2 thì quest xuất hiện ở cả Map 1 và Map 2.")]
    [Range(1, 5)]
    public int maxMapID = 1;

    [Tooltip("Dùng để tương thích code cũ. Trả về minMapID.")]
    public int mapID => minMapID;

    [Header("Mo Khoa Map Khi Nhan Thuong")]
    [Tooltip("Nếu > 0, khi người chơi BẤM NHẬN THƯỞNG quest này sẽ tự động mở khóa MapID tương ứng (VD: 2 để mở Map 2).")]
    public int unlocksMapID = 0;

    [Header("Giao Dien Hien Thi")]
    [Tooltip("Tick chọn để hiển thị nhiệm vụ này trên Bảng Nhiệm Vụ (QuestBoardUI). Bỏ tích (false) nếu muốn quest này CHỈ dành riêng cho NPC giao qua đối thoại.")]
    public bool showOnQuestBoard = true;

    // ── Thông tin hiển thị ──────────────────────────────────────────────────
    [Header("Thong Tin Hien Thi")]
    public string questName;

    [TextArea(2, 4)]
    public string description;

    [Tooltip("Sprite icon rieng cho nhiem vu nay (Hien thi khi Chua nhan va Dang lam)")]
    public Sprite questIcon;

    // ── Loại quest ──────────────────────────────────────────────────────────
    [Header("Loai Quest")]
    public QuestType questType = QuestType.Repeatable;

    [Tooltip("Chi dung khi questType = Repeatable. So gio cho truoc khi reset ve Available (0 = reset ngay khi mo game lai).")]
    [Min(0f)]
    public float resetAfterHours = 2f;

    // ── Điều kiện hoàn thành ─────────────────────────────────────────────────
    [Header("Dieu Kien Hoan Thanh")]
    public QuestGoalType goalType = QuestGoalType.KillEnemy;

    [Tooltip("KillEnemy: phai khop EnemyStats.enemyID (vi du: Slime, Orc, VampireBoss)\n" +
             "CollectItem: phai khop ItemData.id\n" +
             "ReachLocation: ten cua LocationTrigger")]
    public string targetID;

    [Min(1)]
    public int requiredAmount = 10;

    // ── Phần thưởng ─────────────────────────────────────────────────────────
    [Header("Phan Thuong")]
    [Min(0)] public int goldReward = 100;
    [Min(0)] public int expReward  = 150;
    public QuestItemReward[] itemRewards;

    // ── [Mo rong] Priority & Category ────────────────────────────────────────
    [Header("Mo Rong (tuy chon)")]
    [Tooltip("Thu tu hien thi trong bang (so nho hien truoc). Mac dinh = 0.")]
    public int sortOrder = 0;

    [Tooltip("Nhom nhiem vu. Vi du: Main, Side, Daily, Boss.")]
    public string category = "Side";
}
