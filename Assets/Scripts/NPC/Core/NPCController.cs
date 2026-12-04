using UnityEngine;

/// <summary>
/// Gắn lên mọi NPC có thể tương tác (Villager, Quest NPC...).
/// Tự xử lý Trigger phát hiện Player và đăng ký với InteractionManager.
/// Lưu ý: Collider2D trên GameObject này phải bật IsTrigger = true.
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class NPCController : MonoBehaviour, IInteractable
{
    [SerializeField] private NPCData _data;

    public NPCData Data => _data;
    public string InteractLabel => "Nói chuyện";

    // ── IInteractable ────────────────────────────────────────────────────────

    public void Interact()
    {
        // Ưu tiên 1: Nếu GameObject có NPCTeleportInteraction -> Gọi trực tiếp NPCTeleportInteraction
        NPCTeleportInteraction tele = GetComponent<NPCTeleportInteraction>();
        if (tele != null)
        {
            tele.Interact();
            return;
        }

        if (_data == null)
        {
            Debug.LogWarning($"[NPCController] {gameObject.name}: NPCData chưa được gán!");
            return;
        }

        if (DialogueManager.Instance == null)
        {
            Debug.LogWarning("[NPCController] DialogueManager chưa có trong Scene! Thêm component DialogueManager vào GameObject Managers.");
            return;
        }

        DialogueManager.Instance.Open(_data);
    }

    // ── Trigger ──────────────────────────────────────────────────────────────

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;
        InteractionManager.Instance?.Register(this);
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;
        InteractionManager.Instance?.Unregister(this);
    }

    private void OnDestroy()
    {
        // Đảm bảo không còn tham chiếu stale khi NPC bị destroy (đổi scene)
        InteractionManager.Instance?.Unregister(this);
    }
}
