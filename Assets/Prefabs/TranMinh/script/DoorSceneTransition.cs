using UnityEngine;
using UnityEngine.SceneManagement;

public class DoorSceneTransition : MonoBehaviour
{
    [Header("Cấu hình Chuyển Cảnh")]
    [Tooltip("Tên của Scene đích cần tải (ví dụ: InsideHouse, MainHome).")]
    [SerializeField] private string targetSceneName;

    [Header("Thiết lập Kích Hoạt")]
    [Tooltip("Nếu tích chọn, việc chuyển cảnh sẽ tự động diễn ra ngay khi Player chạm vào vùng Trigger của cửa. Nếu bỏ tích, Player phải nhấn phím tương tác.")]
    [SerializeField] private bool autoTransition = true;

    [Tooltip("Phím bấm dùng để tương tác chuyển cảnh nếu autoTransition là false (mặc định là phím E).")]
    [SerializeField] private KeyCode interactKey = KeyCode.E;

    [Tooltip("Tag của đối tượng người chơi.")]
    [SerializeField] private string playerTag = "Player";

    [Header("Giao diện Gợi ý (Tùy chọn)")]
    [Tooltip("UI thông báo (ví dụ: GameObject chứa Text 'Nhấn E để vào nhà') sẽ hiện lên khi Player ở gần cửa.")]
    [SerializeField] private GameObject interactionPrompt;

    private bool isPlayerInTrigger = false;

    private void Start()
    {
        if (interactionPrompt != null)
        {
            interactionPrompt.SetActive(false);
        }
    }

    private void Update()
    {
        if (!autoTransition && isPlayerInTrigger)
        {
            if (Input.GetKeyDown(interactKey))
            {
                TriggerTransition();
            }
        }
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.CompareTag(playerTag))
        {
            isPlayerInTrigger = true;

            if (autoTransition)
            {
                TriggerTransition();
            }
            else if (interactionPrompt != null)
            {
                interactionPrompt.SetActive(true);
            }
        }
    }

    private void OnTriggerExit2D(Collider2D collision)
    {
        if (collision.CompareTag(playerTag))
        {
            isPlayerInTrigger = false;

            if (interactionPrompt != null)
            {
                interactionPrompt.SetActive(false);
            }
        }
    }

    /// <summary>
    /// Thực hiện chuyển đổi sang Scene đích.
    /// </summary>
    public void TriggerTransition()
    {
        if (string.IsNullOrEmpty(targetSceneName))
        {
            Debug.LogWarning($"[DoorSceneTransition] Chưa thiết lập tên Scene đích trên GameObject: {gameObject.name}");
            return;
        }

        if (interactionPrompt != null)
        {
            interactionPrompt.SetActive(false);
        }

        // Ưu tiên sử dụng hệ thống SceneLoader của dự án để có hiệu ứng Fade/Loading mượt mà
        if (SceneLoader.Instance != null)
        {
            if (!SceneLoader.Instance.IsTransitioning)
            {
                Debug.Log($"[DoorSceneTransition] Đang chuyển sang Scene '{targetSceneName}' bằng SceneLoader.");
                SceneLoader.Instance.LoadSceneAsync(targetSceneName);
            }
        }
        else
        {
            Debug.Log($"[DoorSceneTransition] Đang chuyển sang Scene '{targetSceneName}' bằng SceneManager (Không tìm thấy SceneLoader).");
            SceneManager.LoadScene(targetSceneName);
        }
    }
}
