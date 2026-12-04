using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class SceneTransitionManager : MonoBehaviour
{
    public static SceneTransitionManager Instance { get; private set; }

    private bool isTransitioning = false;
    public bool IsTransitioning => isTransitioning;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    /// <summary>
    /// Bắt đầu quá trình chuyển cảnh từ Scene hiện tại sang Scene mới.
    /// </summary>
    /// <param name="sceneName">Tên của Scene đích cần tải.</param>
    /// <param name="spawnPointID">Mã định danh điểm xuất hiện trong Scene đích.</param>
    public void TransitionToScene(string sceneName, string spawnPointID)
    {
        if (isTransitioning) return;
        
        if (string.IsNullOrEmpty(sceneName))
        {
            Debug.LogError("[SceneTransitionManager] Tên Scene đích không được để trống!");
            return;
        }

        StartCoroutine(TransitionRoutine(sceneName, spawnPointID));
    }

    private IEnumerator TransitionRoutine(string sceneName, string spawnPointID)
    {
        isTransitioning = true;

        // 1. Làm mờ đen màn hình mượt đẹp (0.3s)
        if (SceneFadeManager.Instance != null)
        {
            yield return StartCoroutine(SceneFadeManager.Instance.FadeRoutine(1f, 0.3f));
        }

        // 2. Lưu trạng thái game hiện tại (Túi đồ, chỉ số, Map ID) trước khi rời Scene cũ
        if (GameSaveManager.Instance != null)
        {
            GameSaveManager.Instance.currentMapID = sceneName;
            GameSaveManager.Instance.SaveGame();
            Debug.Log($"[SceneTransitionManager] Đã lưu game trước khi rời Scene.");
        }

        // 3. Tải bất đồng bộ Scene mới trong nền mượt mà khi màn hình đang đen hoàn toàn
        AsyncOperation asyncLoad = SceneManager.LoadSceneAsync(sceneName);
        asyncLoad.allowSceneActivation = false;

        while (asyncLoad.progress < 0.9f)
        {
            yield return null;
        }

        // Kích hoạt nạp Scene mới khi màn hình đã đen hoàn toàn
        asyncLoad.allowSceneActivation = true;
        while (!asyncLoad.isDone)
        {
            yield return null;
        }

        // 4. Cập nhật lại các tham chiếu mới trong GameSaveManager
        if (GameSaveManager.Instance != null)
        {
            GameSaveManager.Instance.ResolveReferences();
        }

        // 5. Tìm kiếm điểm xuất hiện (SpawnPoint) khớp với ID chỉ định và đưa Player tới đó
        SceneSpawnPoint targetSpawn = FindSpawnPoint(spawnPointID);
        if (targetSpawn != null)
        {
            PlayerStats player = FindFirstObjectByType<PlayerStats>();
            if (player != null)
            {
                player.transform.position = targetSpawn.transform.position;
                Debug.Log($"[SceneTransitionManager] Đã dịch chuyển Player tới SpawnPoint: {spawnPointID} tại toạ độ {targetSpawn.transform.position}");
            }
        }
        else if (!string.IsNullOrEmpty(spawnPointID))
        {
            Debug.LogWarning($"[SceneTransitionManager] Không tìm thấy SceneSpawnPoint với ID: '{spawnPointID}' trong Scene: '{sceneName}'!");
        }

        // 6. Áp dụng lại các chỉ số và khôi phục dữ liệu đã lưu
        try
        {
            if (GameSaveManager.Instance != null)
            {
                GameSaveManager.Instance.LoadGame(restorePosition: false);
                GameSaveManager.Instance.SaveGame();
            }
        }
        catch (System.Exception ex)
        {
            Debug.LogError($"[SceneTransitionManager] Lỗi khi LoadGame: {ex.Message}");
        }

        // Chờ 2 frame để camera và UI định vị ổn định ở vị trí mới
        yield return null;
        yield return null;

        // 7. Mở sáng màn hình trở lại (Đảm bảo 100% không bao giờ bị kẹt màn hình đen)
        if (SceneFadeManager.Instance != null)
        {
            yield return StartCoroutine(SceneFadeManager.Instance.FadeRoutine(0f, 0.3f));
        }

        isTransitioning = false;
    }

    private SceneSpawnPoint FindSpawnPoint(string spawnPointID)
    {
        if (string.IsNullOrEmpty(spawnPointID)) return null;

        SceneSpawnPoint[] spawnPoints = FindObjectsByType<SceneSpawnPoint>(FindObjectsSortMode.None);
        foreach (var sp in spawnPoints)
        {
            if (sp.spawnPointID == spawnPointID)
            {
                return sp;
            }
        }
        return null;
    }
}
