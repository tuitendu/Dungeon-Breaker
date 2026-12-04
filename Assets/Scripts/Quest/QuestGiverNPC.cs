using UnityEngine;

/// <summary>
/// Gan vao QuestBoard object trong scene.
/// Player buoc vao vung trigger → nut danh thuong se mo bang quest.
/// Dung y chang pattern cua NPC_Shop.
///
/// Luu y: Script tu dong them CircleCollider2D neu chua co.
/// Neu muon dung BoxCollider2D hoac CapsuleCollider2D thi them tay truoc.
/// </summary>
public class QuestGiverNPC : MonoBehaviour
{
    [Header("Config")]
    [Tooltip("Map này thuộc bảng quest số mấy (1–5)?\n* Đặt = 0 nếu đây là NPC Tổng Quản (tự động hiển thị toàn bộ nhiệm vụ của tất cả các Map ĐÃ MỞ KHÓA).")]
    [SerializeField] private int mapID = 1;

    [Header("UI Hint (tuy chon)")]
    [Tooltip("GameObject hien chu 'Nhan de tuong tac' khi player den gan")]
    [SerializeField] private GameObject interactHint;

    // ─────────────────────────────────────────────────────────────────────────

    private void Awake()
    {
        // Tu dong them CircleCollider2D neu chua co Collider2D nao
        var col = GetComponent<Collider2D>();
        if (col == null)
        {
            col = gameObject.AddComponent<CircleCollider2D>();
            ((CircleCollider2D)col).radius = 2f;
            Debug.Log("[QuestGiverNPC] Tu dong them CircleCollider2D radius=2");
        }
        col.isTrigger = true;
    }

    private void Start()
    {
        if (interactHint) interactHint.SetActive(false);
    }

    // ─── Trigger: player buoc vao vung tuong tac ────────────────────────────

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;

        // Dang ky voi Player_Combat (y het NPC_Shop)
        var combat = other.GetComponent<Player_Combat>();
        combat?.RegisterNearbyQuestBoard(this);

        if (interactHint) interactHint.SetActive(true);

        Debug.Log("[QuestGiverNPC] Player da vao vung quest board map " + mapID);
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;

        // Huy dang ky
        var combat = other.GetComponent<Player_Combat>();
        combat?.UnregisterNearbyQuestBoard(this);

        if (interactHint) interactHint.SetActive(false);

        // Dong bang neu dang mo
        QuestBoardUI.Instance?.Close();

        Debug.Log("[QuestGiverNPC] Player da roi vung quest board map " + mapID);
    }

    // ─── Goi tu Player_Combat.BtnBasic() hoac UI Button ────────────────────

    /// <summary>
    /// Duoc goi khi player bam nut danh thuong hoac click truc tiep.
    /// </summary>
    public void OnClickInteract()
    {
        if (QuestBoardUI.Instance == null)
        {
            Debug.LogWarning("[QuestGiverNPC] Khong tim thay QuestBoardUI trong scene!");
            return;
        }
        QuestBoardUI.Instance.Open(mapID);
    }

    // ─── Gizmo de thay vung trigger trong Scene View ────────────────────────

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0.84f, 0f, 0.3f); // vang nhat
        var col = GetComponent<Collider2D>();
        if (col is CircleCollider2D cc)
            Gizmos.DrawWireSphere(transform.position, cc.radius);
        else
            Gizmos.DrawWireCube(transform.position, Vector3.one * 2f);
    }
}
