using UnityEngine;

public class SceneTransitionTrigger : MonoBehaviour
{
    [Header("Transition Target")]
    [Tooltip("Tên của Scene đích cần tải (ví dụ: MainHome, Forest-Dungeon).")]
    [SerializeField] private string targetSceneName;

    [Header("Transition Settings")]
    [Tooltip("Sử dụng chế độ tải bất đồng bộ (có màn hình loading và thanh tiến trình) hay chỉ Fade màn hình đơn thuần.")]
    [SerializeField] private bool useAsyncLoading = true;

    [Tooltip("Thời gian làm mờ màn hình chuyển cảnh (Giữ <= 0 để sử dụng mặc định của SceneLoader).")]
    [SerializeField] private float fadeDuration = -1f;

    [Tooltip("Tag của đối tượng người chơi dùng để kích hoạt chuyển cảnh.")]
    [SerializeField] private string playerTag = "Player";

    [Header("Map Unlock Requirement (Điều kiện mở khóa Map)")]
    [Tooltip("ID của Map đích (ví dụ: 2 = Map 2). Nếu > 1, bắt buộc phải đánh bại Boss map trước đó và nhận thưởng nhiệm vụ mới được chuyển cảnh. (0 = Không yêu cầu).")]
    [SerializeField] private int requiredMapID = 0;

    [Tooltip("Thông báo hiển thị khi người chơi chưa mở khóa được Map.")]
    [SerializeField, TextArea(2, 4)] private string lockedNotice = "Cổng dịch chuyển đã bị phong ấn! Bạn cần đánh bại Boss của Map trước và hoàn thành nhiệm vụ để mở khóa khu vực này.";

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.CompareTag(playerTag))
        {
            TriggerTransition();
        }
    }

    /// <summary>
    /// Kích hoạt chuyển cảnh thủ công (có thể gọi từ Event, Button hoặc code khác).
    /// </summary>
    public void TriggerTransition()
    {
        if (string.IsNullOrEmpty(targetSceneName))
        {
            Debug.LogWarning($"[SceneTransitionTrigger] Chưa thiết lập targetSceneName trên GameObject: {gameObject.name}");
            return;
        }

        // KIỂM TRA ĐIỀU KIỆN MỞ KHÓA MAP (ĐÁNH BẠI BOSS & NHẬN THƯỞNG QUEST)
        if (requiredMapID > 1 && QuestManager.Instance != null)
        {
            if (!QuestManager.Instance.IsMapUnlocked(requiredMapID))
            {
                Debug.LogWarning($"[SceneTransitionTrigger] KHÔNG THỂ CHUYỂN MAP: Map {requiredMapID} ('{targetSceneName}') chưa được mở khóa! Bạn chưa đánh bại Boss map trước đó.");
                
                // Mở hộp thoại thông báo nếu có DialogueManager
                if (DialogueManager.Instance != null)
                {
                    DialogueManager.Instance.OpenRaw(null, lockedNotice);
                }
                return; // CHẶN CHUYỂN MAP
            }
        }

        if (SceneLoader.Instance == null)
        {
            Debug.LogError("[SceneTransitionTrigger] Không tìm thấy SceneLoader.Instance trong cảnh!");
            return;
        }

        if (SceneLoader.Instance.IsTransitioning) return;

        Debug.Log($"[SceneTransitionTrigger] Kích hoạt chuyển cảnh sang: {targetSceneName} (Map ID: {requiredMapID})");
        
        if (useAsyncLoading)
        {
            SceneLoader.Instance.LoadSceneAsync(targetSceneName, fadeDuration);
        }
        else
        {
            SceneLoader.Instance.LoadScene(targetSceneName, fadeDuration);
        }
    }
}
