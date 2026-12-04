using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

public class SceneLoader : MonoBehaviour
{
    public static SceneLoader Instance { get; private set; }

    [Header("Transition Config")]
    [Tooltip("Màu sắc của màn hình chuyển cảnh.")]
    [SerializeField] private Color fadeColor = Color.black;

    [Tooltip("Thời gian làm mờ màn hình mặc định.")]
    [SerializeField] private float defaultFadeDuration = 0.6f;

    [Tooltip("Thời gian hiển thị màn hình load tối thiểu (tránh chớp tắt quá nhanh nếu máy mạnh).")]
    [SerializeField] private float minLoadingScreenTime = 1.0f;

    [Header("Custom UI Prefab (Optional)")]
    [Tooltip("Nếu muốn tự thiết kế UI chuyển cảnh, hãy kéo thả Prefab UI vào đây. Nếu bỏ trống, hệ thống sẽ tự động tạo UI cơ bản khi chạy game.")]
    [SerializeField] private GameObject customUIPrefab;
    [SerializeField] private CanvasGroup customCanvasGroup;
    [SerializeField] private Image customProgressBarFill;
    [SerializeField] private TextMeshProUGUI customProgressText;

    // Các thành phần UI tự động tạo (nếu không có Prefab)
    private GameObject transitionCanvasGO;
    private CanvasGroup canvasGroup;
    private CanvasGroup loadingGroup;
    private Image progressBarFill;
    private TextMeshProUGUI progressText;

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

        InitializeUI();
    }

    private void InitializeUI()
    {
        if (customUIPrefab != null)
        {
            GameObject uiInstance = Instantiate(customUIPrefab);
            uiInstance.transform.SetParent(transform, false);
            DontDestroyOnLoad(uiInstance);

            // Tìm các component cần thiết nếu chưa được gán thủ công
            if (customCanvasGroup == null) customCanvasGroup = uiInstance.GetComponentInChildren<CanvasGroup>();
            
            canvasGroup = customCanvasGroup;
            progressBarFill = customProgressBarFill;
            progressText = customProgressText;

            // Nếu chưa gán trực tiếp, cố gắng tìm kiếm trong prefab đã sinh
            if (progressBarFill == null)
            {
                // Tìm Image nào có tên chứa 'Progress' hoặc 'Fill'
                var images = uiInstance.GetComponentsInChildren<Image>(true);
                foreach (var img in images)
                {
                    if (img.gameObject.name.ToLower().Contains("fill") || img.gameObject.name.ToLower().Contains("progress"))
                    {
                        progressBarFill = img;
                        break;
                    }
                }
            }

            if (progressText == null)
            {
                progressText = uiInstance.GetComponentInChildren<TextMeshProUGUI>(true);
            }
        }
        else
        {
            // Tự động tạo cấu trúc Canvas chuyển cảnh
            CreateDefaultTransitionUI();
        }

        // Đảm bảo ban đầu ẩn màn hình chuyển cảnh đi
        if (canvasGroup != null)
        {
            canvasGroup.alpha = 0f;
            canvasGroup.interactable = false;
            canvasGroup.blocksRaycasts = false;
        }
    }

    private void CreateDefaultTransitionUI()
    {
        // 1. Tạo Canvas chính
        transitionCanvasGO = new GameObject("SceneLoader_Canvas");
        transitionCanvasGO.transform.SetParent(transform);
        
        Canvas canvas = transitionCanvasGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 9999; // Luôn hiển thị trên cùng

        CanvasScaler scaler = transitionCanvasGO.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);

        transitionCanvasGO.AddComponent<GraphicRaycaster>();
        canvasGroup = transitionCanvasGO.AddComponent<CanvasGroup>();

        // 2. Tạo Background Panel (Màn hình tối)
        GameObject bgGO = new GameObject("FadeBackground");
        bgGO.transform.SetParent(transitionCanvasGO.transform, false);
        
        Image bgImage = bgGO.AddComponent<Image>();
        bgImage.color = fadeColor;

        RectTransform bgRect = bgGO.GetComponent<RectTransform>();
        bgRect.anchorMin = Vector2.zero;
        bgRect.anchorMax = Vector2.one;
        bgRect.sizeDelta = Vector2.zero;

        // 3. Tạo container cho các phần tử Loading (để có thể ẩn/hiển thị độc lập)
        GameObject loadContainerGO = new GameObject("LoadingContainer");
        loadContainerGO.transform.SetParent(bgGO.transform, false);
        loadingGroup = loadContainerGO.AddComponent<CanvasGroup>();
        
        RectTransform containerRect = loadContainerGO.GetComponent<RectTransform>();
        containerRect.anchorMin = Vector2.zero;
        containerRect.anchorMax = Vector2.one;
        containerRect.sizeDelta = Vector2.zero;

        // 4. Tạo Text thông báo tiến trình
        GameObject textGO = new GameObject("ProgressText");
        textGO.transform.SetParent(loadContainerGO.transform, false);
        
        progressText = textGO.AddComponent<TextMeshProUGUI>();
        progressText.font = TMP_Settings.defaultFontAsset; // Sử dụng font TMP mặc định của dự án
        progressText.fontSize = 32f;
        progressText.color = Color.white;
        progressText.alignment = TextAlignmentOptions.Center;
        progressText.text = "Đang tải... 0%";

        RectTransform textRect = textGO.GetComponent<RectTransform>();
        textRect.anchoredPosition = new Vector2(0f, 20f);
        textRect.sizeDelta = new Vector2(600f, 60f);

        // 5. Tạo Background của Thanh Tiến trình (ProgressBar Background)
        GameObject barBgGO = new GameObject("ProgressBar_Background");
        barBgGO.transform.SetParent(loadContainerGO.transform, false);
        
        Image barBgImage = barBgGO.AddComponent<Image>();
        barBgImage.color = new Color(0.12f, 0.12f, 0.12f, 0.85f); // Xám đậm thanh lịch

        RectTransform barBgRect = barBgGO.GetComponent<RectTransform>();
        barBgRect.anchoredPosition = new Vector2(0f, -50f);
        barBgRect.sizeDelta = new Vector2(400f, 16f);

        // 6. Tạo Fill của Thanh Tiến trình (ProgressBar Fill)
        GameObject barFillGO = new GameObject("ProgressBar_Fill");
        barFillGO.transform.SetParent(barBgGO.transform, false);
        
        progressBarFill = barFillGO.AddComponent<Image>();
        progressBarFill.color = new Color(0.0f, 0.8f, 0.5f, 1.0f); // Màu xanh ngọc (Cyan Green) cao cấp
        progressBarFill.type = Image.Type.Filled;
        progressBarFill.fillMethod = Image.FillMethod.Horizontal;
        progressBarFill.fillOrigin = 0; // Bắt đầu từ bên trái
        progressBarFill.fillAmount = 0f;

        RectTransform barFillRect = barFillGO.GetComponent<RectTransform>();
        barFillRect.anchorMin = Vector2.zero;
        barFillRect.anchorMax = Vector2.one;
        barFillRect.sizeDelta = Vector2.zero;

        DontDestroyOnLoad(transitionCanvasGO);
    }

    /// <summary>
    /// Chuyển cảnh cơ bản chỉ có hiệu ứng mờ dần (Fade).
    /// </summary>
    public void LoadScene(string sceneName, float duration = -1f)
    {
        if (isTransitioning) return;
        float actualDuration = duration > 0 ? duration : defaultFadeDuration;
        StartCoroutine(LoadSceneRoutine(sceneName, actualDuration));
    }

    /// <summary>
    /// Chuyển cảnh bất đồng bộ hiển thị màn hình tải và thanh tiến trình.
    /// </summary>
    public void LoadSceneAsync(string sceneName, float duration = -1f)
    {
        if (isTransitioning) return;
        float actualDuration = duration > 0 ? duration : defaultFadeDuration;
        StartCoroutine(LoadSceneAsyncRoutine(sceneName, actualDuration));
    }

    private IEnumerator LoadSceneRoutine(string sceneName, float fadeDuration)
    {
        isTransitioning = true;

        // Ẩn thanh tiến trình đi vì đây chỉ là chuyển cảnh Fade nhanh
        if (loadingGroup != null) loadingGroup.alpha = 0f;
        else if (progressBarFill != null) progressBarFill.gameObject.transform.parent.gameObject.SetActive(false);

        // 1. Fade In (Làm đen màn hình)
        yield return StartCoroutine(FadeCanvasGroup(0f, 1f, fadeDuration));

        // 2. Tải Scene mới đồng bộ
        SceneManager.LoadScene(sceneName);

        // Chờ 1 frame để cảnh mới khởi tạo xong
        yield return null;

        // 3. Fade Out (Mở sáng màn hình)
        yield return StartCoroutine(FadeCanvasGroup(1f, 0f, fadeDuration));

        isTransitioning = false;
    }

    private IEnumerator LoadSceneAsyncRoutine(string sceneName, float fadeDuration)
    {
        isTransitioning = true;

        // Reset và hiển thị UI Loading
        if (loadingGroup != null) loadingGroup.alpha = 1f;
        else if (progressBarFill != null) progressBarFill.gameObject.transform.parent.gameObject.SetActive(true);

        if (progressBarFill != null) progressBarFill.fillAmount = 0f;
        if (progressText != null) progressText.text = "Đang tải... 0%";

        // 1. Fade In màn hình đen
        yield return StartCoroutine(FadeCanvasGroup(0f, 1f, fadeDuration));

        float startTime = Time.time;

        // 2. Bắt đầu tải Scene bất đồng bộ trong nền
        AsyncOperation asyncLoad = SceneManager.LoadSceneAsync(sceneName);
        asyncLoad.allowSceneActivation = false; // Ngăn không cho kích hoạt cảnh mới ngay lập tức

        float progress = 0f;
        while (!asyncLoad.isDone)
        {
            // asyncLoad.progress chỉ chạy từ 0 đến 0.9. Khi đạt 0.9 nghĩa là đã tải xong tài nguyên, chờ allowSceneActivation = true.
            float targetProgress = Mathf.Clamp01(asyncLoad.progress / 0.9f);
            
            // Nội suy mượt mà tiến trình hiển thị
            progress = Mathf.MoveTowards(progress, targetProgress, Time.deltaTime * 1.5f);

            if (progressBarFill != null) progressBarFill.fillAmount = progress;
            if (progressText != null) progressText.text = $"Đang tải... {Mathf.RoundToInt(progress * 100)}%";

            // Nếu đã tải xong tài nguyên và thời gian chờ tối thiểu đã đạt
            if (asyncLoad.progress >= 0.9f && (Time.time - startTime) >= minLoadingScreenTime && progress >= 0.99f)
            {
                progress = 1.0f;
                if (progressBarFill != null) progressBarFill.fillAmount = 1.0f;
                if (progressText != null) progressText.text = "Đang tải... 100%";

                yield return new WaitForSeconds(0.2f); // Chờ 1 nhịp ngắn để người chơi thấy 100%
                asyncLoad.allowSceneActivation = true; // Kích hoạt cảnh mới
            }

            yield return null;
        }

        // Chờ 1 frame để cảnh mới hiển thị hoàn toàn
        yield return null;

        // 3. Fade Out mở màn hình sáng trở lại
        yield return StartCoroutine(FadeCanvasGroup(1f, 0f, fadeDuration));

        isTransitioning = false;
    }

    private IEnumerator FadeCanvasGroup(float start, float end, float duration)
    {
        if (canvasGroup == null) yield break;

        if (end > 0f)
        {
            canvasGroup.interactable = true;
            canvasGroup.blocksRaycasts = true;
        }

        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime; // Dùng unscaled để không bị ảnh hưởng bởi Time.timeScale (ví dụ khi game Pause)
            canvasGroup.alpha = Mathf.Lerp(start, end, elapsed / duration);
            yield return null;
        }

        canvasGroup.alpha = end;

        if (end <= 0f)
        {
            canvasGroup.interactable = false;
            canvasGroup.blocksRaycasts = false;
        }
    }
}
