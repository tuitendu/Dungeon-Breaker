using UnityEngine;
using UnityEngine.SceneManagement;

public class MainMenu : MonoBehaviour
{
    [Header("=== Cấu Hình Chuyển Cảnh ===")]
    [Tooltip("Scene cốt truyện mở đầu (phát ở lần chơi đầu tiên).")]
    [SerializeField] private string firstSceneName = "Story";

    [Tooltip("Scene gameplay chính sẽ vào thẳng ở các lần chơi sau (hoặc khi đã xem cốt truyện).")]
    [SerializeField] private string gameplaySceneName = "MainHome";

    [Tooltip("Bật để chỉ chiếu Cốt truyện 1 lần duy nhất; từ lần bấm Play thứ 2 sẽ vào thẳng Gameplay.")]
    [SerializeField] private bool playStoryOnlyOnce = true;

    /// <summary>
    /// Bắt đầu game: nếu chưa xem cốt truyện thì mở Story, các lần sau vào thẳng MainHome.
    /// </summary>
    public void StartGame()
    {
        string storyScene = !string.IsNullOrEmpty(firstSceneName) ? firstSceneName : "Story";
        string nextScene = !string.IsNullOrEmpty(gameplaySceneName) ? gameplaySceneName : "MainHome";

        bool skipStory = playStoryOnlyOnce && StoryIntroController.HasWatchedStory();
        LoadTargetScene(skipStory ? nextScene : storyScene);
    }

    [ContextMenu("Reset trạng thái đã xem Cốt truyện")]
    private void ResetStoryWatched()
    {
        StoryIntroController.ResetStoryWatched();
        Debug.Log("[MainMenu] Đã reset cờ đã xem Story — lần bấm Play tiếp theo sẽ chiếu lại cốt truyện.");
    }

    /// <summary>
    /// Bắt đầu game với Scene tùy chỉnh (có thể điền chuỗi trực tiếp trong sự kiện Button OnClick).
    /// </summary>
    public void StartGame(string sceneName)
    {
        string targetScene = !string.IsNullOrEmpty(sceneName) ? sceneName : firstSceneName;
        if (string.IsNullOrEmpty(targetScene)) targetScene = "MainHome";
        LoadTargetScene(targetScene);
    }

    private void LoadTargetScene(string sceneName)
    {
        Debug.Log($"[MainMenu] Đang khởi động game và tải Scene: '{sceneName}'...");

        if (SceneLoader.Instance != null)
        {
            SceneLoader.Instance.LoadSceneAsync(sceneName);
        }
        else
        {
            SceneManager.LoadScene(sceneName);
        }
    }

    /// <summary>
    /// Thoát game.
    /// </summary>
    public void QuitGame()
    {
        Debug.Log("[MainMenu] Đang thoát game...");
        Application.Quit();
    }
}

