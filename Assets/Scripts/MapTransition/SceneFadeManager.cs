using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Quản lý hiệu ứng Fade (mờ đen / sáng màn hình) khi chuyển cảnh.
/// Tự động tạo Canvas phủ màn hình đen ở sortingOrder cao nhất (99999) nếu chưa có UI.
/// </summary>
public class SceneFadeManager : MonoBehaviour
{
    private static SceneFadeManager _instance;
    public static SceneFadeManager Instance
    {
        get
        {
            if (_instance == null)
            {
                _instance = FindFirstObjectByType<SceneFadeManager>();
                if (_instance == null)
                {
                    GameObject go = new GameObject("SceneFadeManager");
                    _instance = go.AddComponent<SceneFadeManager>();
                }
            }
            return _instance;
        }
    }

    [SerializeField] private CanvasGroup canvasGroup;

    private void Awake()
    {
        if (_instance != null && _instance != this)
        {
            Destroy(gameObject);
            return;
        }

        _instance = this;
        DontDestroyOnLoad(gameObject);

        EnsureCanvasGroup();
    }

    /// <summary>
    /// Tự động sinh ra Canvas phủ đen toàn màn hình nếu chưa gán trong Inspector
    /// </summary>
    private void EnsureCanvasGroup()
    {
        if (canvasGroup != null) return;

        GameObject fadeCanvasGO = new GameObject("SceneFadeCanvas");
        fadeCanvasGO.transform.SetParent(transform, false);

        Canvas canvas = fadeCanvasGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 99999; // Luôn nằm trên tất cả UI và game

        CanvasScaler scaler = fadeCanvasGO.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);

        canvasGroup = fadeCanvasGO.AddComponent<CanvasGroup>();
        canvasGroup.alpha = 0f;
        canvasGroup.interactable = false;
        canvasGroup.blocksRaycasts = false;

        GameObject blackImgGO = new GameObject("BlackImage");
        blackImgGO.transform.SetParent(fadeCanvasGO.transform, false);

        Image img = blackImgGO.AddComponent<Image>();
        img.color = Color.black;

        RectTransform rect = blackImgGO.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    /// <summary>
    /// Thực hiện Coroutine Fade mờ đen (targetAlpha = 1) hoặc mở sáng (targetAlpha = 0)
    /// </summary>
    public IEnumerator FadeRoutine(float targetAlpha, float duration)
    {
        EnsureCanvasGroup();

        if (canvasGroup == null)
        {
            yield break;
        }

        if (targetAlpha > 0)
        {
            canvasGroup.interactable = true;
            canvasGroup.blocksRaycasts = true;
        }

        float startAlpha = canvasGroup.alpha;
        float timer = 0f;

        // Tránh duration quá ngắn hoặc <= 0
        float actualDuration = Mathf.Max(duration, 0.05f);

        while (timer < actualDuration)
        {
            timer += Time.unscaledDeltaTime; // Dùng unscaledDeltaTime để không bị ảnh hưởng bởi Time.timeScale
            canvasGroup.alpha = Mathf.Lerp(startAlpha, targetAlpha, timer / actualDuration);
            yield return null;
        }

        canvasGroup.alpha = targetAlpha;

        if (targetAlpha <= 0)
        {
            canvasGroup.interactable = false;
            canvasGroup.blocksRaycasts = false;
        }
    }
}