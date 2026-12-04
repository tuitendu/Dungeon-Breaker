using UnityEngine;

public enum NPCType { Villager, QuestNPC, ClassMaster, TeleportLocal, TeleportMap, TeleportNPC }

/// <summary>
/// ScriptableObject chứa toàn bộ dữ liệu của 1 NPC.
/// Tạo bằng chuột phải trong Project → NPC → NPCData.
/// Mỗi NPC Quest chỉ liên kết đúng 1 questID.
/// </summary>
[CreateAssetMenu(fileName = "NPCData", menuName = "NPC/NPCData")]
public class NPCData : ScriptableObject
{
    [Header("Thông tin chung")]
    public string  npcID;
    public string  npcName;
    public Sprite  portrait;
    public NPCType npcType;

    [Header("Villager — Các dòng thoại (hiển thị lần lượt)")]
    [TextArea(2, 4)]
    public string[] villagerLines;

    [Header("Quest NPC — Quest ID")]
    [Tooltip("Phải khớp với questID trong QuestData ScriptableObject")]
    public string questID;

    [Header("Quest NPC — Nội dung theo từng State")]
    [Tooltip("Các dòng thoại hiện lần lượt trước khi hỏi xác nhận (bẳt buộc có ít nhất 1 dòng)")]
    [TextArea(2, 4)] public string[] lineAvailableIntro;
    [TextArea(2, 4)] public string lineConfirm    = "Bạn có muốn nhận nhiệm vụ này không?";
    [TextArea(2, 4)] public string lineAccepted   = "Cảm ơn bạn! Hãy cố lên nhé.";
    [TextArea(2, 4)] public string lineRefused    = "Không sao, khi nào cần tôi sẽ chờ.";
    [TextArea(2, 4)] public string lineInProgress = "Bạn đã hoàn thành chưa? Tôi vẫn đang chờ.";
    [TextArea(2, 4)] public string lineCompleted  = "Cảm ơn bạn rất nhiều! Đây là phần thưởng.";
    [TextArea(2, 4)] public string lineClaimed    = "Cảm ơn bạn đã giúp đỡ tôi!";

    [Header("Teleport Local — Dịch chuyển trong Map (Tự do)")]
    [TextArea(2, 4)]
    public string localTeleportPromptMessage = "Bạn có muốn dịch chuyển đến vị trí này không?";

    [Header("Teleport Map — Dịch chuyển qua Map mới (Điều kiện Boss)")]
    [Tooltip("ID của Map đích cần mở khóa (Ví dụ: 2 = Cần hạ Boss Map 1 để mở Map 2).")]
    public int requiredMapID = 0;

    [Tooltip("Tên Scene đích nếu dịch chuyển sang Scene khác (Ví dụ: Desert_Map2_Dunef). Để trống nếu dịch chuyển cùng Scene.")]
    public string targetSceneName = "";

    [Tooltip("Mã ID của điểm xuất hiện (SceneSpawnPoint) trong Scene đích (Ví dụ: Map2_Entrance).")]
    public string targetSpawnPointID = "";

    [TextArea(2, 4)]
    public string teleportPromptMessage = "Chào chiến binh, bạn có muốn dịch chuyển đến khu vực tiếp theo không?";

    [TextArea(2, 4)]
    public string lockedMapMessage = "Khu vực này hiện đang bị phong ấn! Bạn cần đánh bại Boss ở khu vực trước và hoàn thành nhiệm vụ để mở khóa.";
}
