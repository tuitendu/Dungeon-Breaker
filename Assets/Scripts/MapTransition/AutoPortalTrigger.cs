using UnityEngine;

/// <summary>
/// Component Cổng Dịch Chuyển Tự Động (Auto Portal Trigger).
/// Gán lên GameObject Cửa/Cổng/Hang động có Collider2D (Bật Is Trigger = true).
/// Khi Player đi vào vùng Trigger, tự động chuyển sang Scene khác tại vị trí targetSpawnPointID chỉ định.
/// Hỗ trợ hoàn hảo cho cả Chiều ĐI (Làng -> Nhà) và Chiều VỀ (Nhà -> Làng).
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class AutoPortalTrigger : MonoBehaviour
{
    [Header("===== CẤU HÌNH ĐÍCH ĐẾN =====")]
    [Tooltip("Tên của Scene Unity đích cần chuyển sang (Ví dụ: Home_Manax, MainHome).")]
    [SerializeField] private string targetSceneName;

    [Tooltip("Mã ID của điểm xuất hiện (SceneSpawnPoint) trong Scene đích (Ví dụ: Home_Inside, Home_Outside).")]
    [SerializeField] private string targetSpawnPointID;

    [Header("===== ĐIỀU KIỆN MỞ KHÓA (TÙY CHỌN) =====")]
    [Tooltip("ID Map yêu cầu mở khóa (0 = Không yêu cầu, ai cũng tự do đi ra/vào).")]
    [SerializeField] private int requiredMapID = 0;

    [Tooltip("Thông báo hiển thị khi cổng bị khóa.")]
    [SerializeField, TextArea(2, 4)] private string lockedNotice = "Khu vực này hiện đang bị phong ấn!";

    [Header("===== CAU HINH KHAC =====")]
    [Tooltip("Tag của đối tượng Player.")]
    [SerializeField] private string playerTag = "Player";

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.CompareTag(playerTag))
        {
            TriggerPortalTransition();
        }
    }

    /// <summary>
    /// Thực hiện nạp chuyển cảnh tự động.
    /// </summary>
    public void TriggerPortalTransition()
    {
        if (string.IsNullOrEmpty(targetSceneName))
        {
            Debug.LogWarning($"[AutoPortalTrigger] '{gameObject.name}' chưa được gán Target Scene Name!", this);
            return;
        }

        // Kiểm tra xem SceneTransitionManager có đang bận chuyển cảnh không
        if (SceneTransitionManager.Instance != null && SceneTransitionManager.Instance.IsTransitioning)
        {
            return;
        }

        // Kiểm tra điều kiện mở khóa Map (nếu có)
        if (requiredMapID > 1 && QuestManager.Instance != null && !QuestManager.Instance.IsMapUnlocked(requiredMapID))
        {
            Debug.LogWarning($"[AutoPortalTrigger] Cổng tới '{targetSceneName}' bị khóa vì Map {requiredMapID} chưa mở!");
            if (DialogueManager.Instance != null)
            {
                DialogueManager.Instance.OpenRaw(null, lockedNotice);
            }
            return;
        }

        // 1. Kiểm tra và tự động khởi tạo SceneTransitionManager nếu chưa có trong Scene
        if (SceneTransitionManager.Instance == null)
        {
            Debug.Log("[AutoPortalTrigger] Tự động tạo mới GameObject SceneTransitionManager...");
            GameObject transitionGO = new GameObject("SceneTransitionManager");
            transitionGO.AddComponent<SceneTransitionManager>();
        }

        // 2. Chuyển cảnh bằng SceneTransitionManager
        if (SceneTransitionManager.Instance != null)
        {
            Debug.Log($"[AutoPortalTrigger] Đang tự động chuyển sang Scene '{targetSceneName}' tại điểm '{targetSpawnPointID}'...");
            SceneTransitionManager.Instance.TransitionToScene(targetSceneName, targetSpawnPointID);
        }
        else if (SceneLoader.Instance != null)
        {
            Debug.Log($"[AutoPortalTrigger] Dự phòng: Tải Scene '{targetSceneName}' bằng SceneLoader.");
            SceneLoader.Instance.LoadSceneAsync(targetSceneName);
        }
        else
        {
            Debug.Log($"[AutoPortalTrigger] Dự phòng: Tải Scene '{targetSceneName}' bằng SceneManager.");
            UnityEngine.SceneManagement.SceneManager.LoadScene(targetSceneName);
        }
    }
}
