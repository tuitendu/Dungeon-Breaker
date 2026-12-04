using System.Collections;
using UnityEngine;

/// <summary>
/// Component quản lý dịch chuyển cho NPC.
/// Kết nối trực tiếp với NPCData và DialogueManager để tự động hiển thị Tên NPC, Avatar và Nút bấm chuẩn của game.
/// Inspector siêu gọn gàng: Chỉ cần kéo điểm đến Teleport Destination!
/// </summary>
public class NPCTeleportInteraction : MonoBehaviour
{
    [Header("===== THIẾT LẬP DỊCH CHUYỂN =====")]
    [Tooltip("Tên Scene đích (dùng khi dịch chuyển sang Scene khác, ví dụ: Desert_Map2_Dunef). Để trống nếu dịch chuyển cùng Scene.")]
    [SerializeField] private string targetSceneName = "";

    [Tooltip("Mã ID của điểm xuất hiện (SceneSpawnPoint) trong Scene đích (Ví dụ: Map2_Entrance).")]
    [SerializeField] private string targetSpawnPointID = "";

    [Tooltip("Vị trí dịch chuyển đến (Transform/Collider đích) — dùng khi dịch chuyển cùng Scene.")]
    [SerializeField] private Transform teleportDestination;

    [Tooltip("Dữ liệu NPC. Tự động lấy từ NPCController cùng GameObject nếu để trống.")]
    [SerializeField] private NPCData npcData;

    [Header("===== HIỆU ỨNG =====")]
    [Tooltip("Sử dụng hiệu ứng Fade tối màn hình khi dịch chuyển.")]
    [SerializeField] private bool useFadeEffect = true;

    private GameObject playerInstance;
    private PlayerMove playerMoveComponent;
    private Rigidbody2D playerRigidbody;

    /// <summary>
    /// Lấy NPCData của NPC này (tự tìm nếu chưa gán thủ công).
    /// </summary>
    public NPCData GetNPCData()
    {
        if (npcData != null) return npcData;

        NPCController controller = GetComponent<NPCController>();
        if (controller != null && controller.Data != null) return controller.Data;

        ClassAdvancementNPC classNPC = GetComponent<ClassAdvancementNPC>();
        if (classNPC != null && classNPC.NPCData != null) return classNPC.NPCData;

        return null;
    }



    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.CompareTag("Player"))
        {
            playerInstance = collision.gameObject;
            playerMoveComponent = playerInstance.GetComponent<PlayerMove>();
            playerRigidbody = playerInstance.GetComponent<Rigidbody2D>();

            // Đăng ký NPC này với Player_Combat để nút Đánh thường chuyển thành nút Tương tác
            Player_Combat playerCombat = playerInstance.GetComponent<Player_Combat>();
            if (playerCombat != null)
            {
                playerCombat.RegisterNearbyTeleportNPC(this);
            }
        }
    }

    private void OnTriggerExit2D(Collider2D collision)
    {
        if (collision.CompareTag("Player"))
        {

            if (playerInstance != null)
            {
                Player_Combat playerCombat = playerInstance.GetComponent<Player_Combat>();
                if (playerCombat != null)
                {
                    playerCombat.UnregisterNearbyTeleportNPC(this);
                }
            }

            CloseDialogue();
        }
    }

    /// <summary>
    /// Kích hoạt đối thoại dịch chuyển (Được gọi khi bấm phím E hoặc bấm nút Tương tác UI)
    /// </summary>
    public void Interact()
    {
        if (SceneTransitionManager.Instance != null && SceneTransitionManager.Instance.IsTransitioning)
        {
            Debug.LogWarning("[NPCTeleportInteraction] Đang trong quá trình chuyển cảnh, bỏ qua tương tác NPC!");
            return;
        }

        NPCData data = GetNPCData();

        bool isLocal = (teleportDestination != null && string.IsNullOrEmpty(targetSceneName)) || (data != null && data.npcType == NPCType.TeleportLocal);
        int requiredMapID = (data != null && !isLocal) ? data.requiredMapID : 0;

        string promptMsg;
        if (isLocal)
        {
            promptMsg = data != null && !string.IsNullOrEmpty(data.localTeleportPromptMessage)
                ? data.localTeleportPromptMessage
                : "Bạn có muốn dịch chuyển đến vị trí này không?";
        }
        else
        {
            promptMsg = data != null && !string.IsNullOrEmpty(data.teleportPromptMessage)
                ? data.teleportPromptMessage
                : "Chào chiến binh, bạn có muốn dịch chuyển đến khu vực tiếp theo không?";
        }

        string lockedMsg = data != null && !string.IsNullOrEmpty(data.lockedMapMessage)
            ? data.lockedMapMessage 
            : "Khu vực này hiện đang bị phong ấn! Bạn cần đánh bại Boss ở khu vực trước và hoàn thành nhiệm vụ để mở khóa.";

        bool isLocked = !isLocal && requiredMapID > 1 && QuestManager.Instance != null && !QuestManager.Instance.IsMapUnlocked(requiredMapID);

        if (DialogueManager.Instance != null)
        {
            if (isLocked)
            {
                Debug.Log($"[NPCTeleportInteraction] Map {requiredMapID} đang bị khóa. Mở đối thoại báo phong ấn.");
                DialogueManager.Instance.OpenRaw(data, lockedMsg);
            }
            else
            {
                Debug.Log($"[NPCTeleportInteraction] Mở đối thoại dịch chuyển (IsLocal: {isLocal}) với nút Có/Không.");
                var choices = new (string label, System.Action callback)[]
                {
                    ("Có", () => {
                        SetPlayerMovementActive(false);
                        if (playerInstance != null)
                        {
                            Player_Combat playerCombat = playerInstance.GetComponent<Player_Combat>();
                            if (playerCombat != null) playerCombat.UnregisterNearbyTeleportNPC(this);
                        }
                        if (DialogueManager.Instance != null) DialogueManager.Instance.Close();
                        StartCoroutine(TeleportRoutine());
                    }),
                    ("Không", () => {
                        CloseDialogue();
                    })
                };
                DialogueManager.Instance.OpenWithChoices(data, promptMsg, choices);
            }
        }
        else
        {
            SetPlayerMovementActive(false);
            StartCoroutine(TeleportRoutine());
        }
    }

    private void CloseDialogue()
    {
        if (DialogueManager.Instance != null)
        {
            DialogueManager.Instance.Close();
        }
        SetPlayerMovementActive(true);
    }

    private IEnumerator TeleportRoutine()
    {
        NPCData data = GetNPCData();
        int requiredMapID = data != null ? data.requiredMapID : 0;
        string sceneTarget = !string.IsNullOrEmpty(targetSceneName) ? targetSceneName : (data != null ? data.targetSceneName : "");

        if (requiredMapID > 1 && QuestManager.Instance != null && !QuestManager.Instance.IsMapUnlocked(requiredMapID))
        {
            Debug.LogWarning($"[NPCTeleportInteraction] CHẶN DỊCH CHUYỂN: Map {requiredMapID} chưa được mở khóa!");
            CloseDialogue();
            yield break;
        }

        if (string.IsNullOrEmpty(sceneTarget) && teleportDestination == null)
        {
            Debug.LogWarning($"[NPCTeleportInteraction] Chưa thiết lập targetSceneName hoặc teleportDestination trên NPC {gameObject.name}!");
            CloseDialogue();
            yield break;
        }

        // 1. Chuyển sang Scene khác: Ủy quyền HOÀN TOÀN cho SceneTransitionManager xử lý
        if (!string.IsNullOrEmpty(sceneTarget))
        {
            string spawnID = !string.IsNullOrEmpty(targetSpawnPointID) ? targetSpawnPointID : (data != null ? data.targetSpawnPointID : "");
            Debug.Log($"[NPCTeleportInteraction] Chuyển sang Scene: {sceneTarget} qua SceneTransitionManager...");
            
            // Tự động khởi tạo SceneTransitionManager nếu chưa có trong Scene
            if (SceneTransitionManager.Instance == null)
            {
                Debug.Log("[NPCTeleportInteraction] Tự động tạo mới GameObject SceneTransitionManager...");
                GameObject transitionGO = new GameObject("SceneTransitionManager");
                transitionGO.AddComponent<SceneTransitionManager>();
            }

            if (SceneTransitionManager.Instance != null)
            {
                SceneTransitionManager.Instance.TransitionToScene(sceneTarget, spawnID);
            }
            else if (SceneLoader.Instance != null)
            {
                SceneLoader.Instance.LoadSceneAsync(sceneTarget);
            }
            else
            {
                UnityEngine.SceneManagement.SceneManager.LoadScene(sceneTarget);
            }
            yield break;
        }

        // 2. Dịch chuyển vị trí trong cùng Scene hiện tại (Local Teleport)
        SetPlayerMovementActive(false);

        if (useFadeEffect && SceneFadeManager.Instance != null)
        {
            yield return StartCoroutine(SceneFadeManager.Instance.FadeRoutine(1f, 0.3f));
        }

        if (playerInstance != null && teleportDestination != null)
        {
            playerInstance.transform.position = teleportDestination.position;
            Debug.Log($"[NPCTeleportInteraction] Đã dịch chuyển Player tới {teleportDestination.name} ({teleportDestination.position})");
        }

        yield return null;

        if (useFadeEffect && SceneFadeManager.Instance != null)
        {
            yield return StartCoroutine(SceneFadeManager.Instance.FadeRoutine(0f, 0.3f));
        }

        SetPlayerMovementActive(true);
    }

    private void SetPlayerMovementActive(bool active)
    {
        if (playerMoveComponent != null)
        {
            playerMoveComponent.enabled = active;
            if (!active && playerRigidbody != null)
            {
                playerRigidbody.linearVelocity = Vector2.zero;
            }
        }
    }
}
