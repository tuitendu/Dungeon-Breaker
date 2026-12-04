using UnityEngine;

public class MapTransitionPoint : MonoBehaviour
{
    [Header("Transition Config")]
    [Tooltip("Tên của Scene Unity đích cần tải (Ví dụ: Forest-Dungeon).")]
    [SerializeField] private string targetSceneName;

    [Tooltip("ID của điểm xuất hiện (SceneSpawnPoint) trong Scene đích.")]
    [SerializeField] private string targetSpawnPointID;

    private void OnTriggerEnter2D(Collider2D collision)
    {
        // Chỉ kích hoạt khi Player đi vào vùng trigger và SceneTransitionManager đang không chuyển cảnh
        if (collision.CompareTag("Player"))
        {
            if (SceneTransitionManager.Instance != null)
            {
                // Kiểm tra nếu đang không ở giữa quá trình chuyển cảnh thì mới gọi
                if (!SceneTransitionManager.Instance.IsTransitioning)
                {
                    SceneTransitionManager.Instance.TransitionToScene(targetSceneName, targetSpawnPointID);
                }
            }
            else
            {
                Debug.LogError("[MapTransitionPoint] Không tìm thấy Instance của SceneTransitionManager trong cảnh!");
            }
        }
    }
}

