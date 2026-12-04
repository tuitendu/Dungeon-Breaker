using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Truyện mở đầu: mỗi cảnh (StoryPageConfig) gom sẵn ảnh, audio đọc lồng tiếng,
/// âm lượng và thời gian chờ riêng ngay trong Inspector.
/// Khi bật Auto Advance, cảnh có audio sẽ chờ phát hết audio + nghỉ nhịp rồi mới chuyển sang cảnh tiếp.
/// </summary>
public class StoryIntroController : MonoBehaviour
{
    [Serializable]
    public class StoryPageConfig
    {
        [Tooltip("Ảnh minh họa của cảnh này")]
        public Sprite image;

        [Tooltip("Audio giọng đọc riêng cho cảnh này (để trống nếu dùng thời gian thuần)")]
        public AudioClip voiceClip;

        [Tooltip("Âm lượng giọng đọc của cảnh này")]
        [Range(0f, 1f)] public float voiceVolume = 1f;

        [Tooltip("Thời gian hiển thị tối thiểu (giây) của cảnh này. Đặt <= 0 để tự theo thời lượng Audio hoặc Default Page Duration.")]
        public float duration = 5f;

        [Tooltip("Khoảng nghỉ thêm (giây) sau khi phát xong Audio rồi mới tự chuyển cảnh.")]
        [Range(0f, 5f)] public float delayAfterAudio = 0.6f;

        [Tooltip("Bật để luôn chờ phát hết Audio của cảnh này rồi mới tự chuyển cảnh (kể cả audio dài hơn Duration).")]
        public bool waitForAudioFinish = true;

        [Tooltip("Chỉ số hộp thoại (0..4) mở thêm ở bước này. Đặt -1 nếu bước này không mở thêm hộp thoại mới.")]
        public int revealNarrationIndex = -1;

        [Tooltip("Bật để giữ nguyên Audio đang đọc dở từ bước trước (dùng khi 1 câu thoại vắt qua 2 cảnh tranh).")]
        public bool continuePreviousVoice = false;
    }

    [Header("Cấu hình từng cảnh (Ảnh + Audio + Thời gian riêng)")]
    [SerializeField] private StoryPageConfig[] storyPages = new StoryPageConfig[6];

    [Header("Tham chiếu Giao diện")]
    [SerializeField] private Image pageImage;
    [SerializeField] private CanvasGroup pageCanvasGroup;
    [SerializeField] private TMP_Text pageCounter;
    [SerializeField] private TMP_Text continueButtonText;
    [SerializeField] private Button continueButton;
    [SerializeField] private Button skipButton;
    [SerializeField] private TMP_FontAsset narrationFont;

    [Header("Nội dung thoại hiển thị trên khung chữ")]
    [TextArea(2, 6)]
    [SerializeField] private string[] narrationTexts = new string[]
    {
        "Thuở xa xưa, Hắc Nguyệt Vương gieo bóng tối lên khắp thế giới. Sinh linh chìm trong hỗn loạn.",
        "Một vị anh hùng đã hy sinh để phong ấn hắn, trả lại hàng trăm năm bình yên.",
        "Giờ đây, phong ấn suy yếu. Rừng cây hóa quái, bóng tối trong sa mạc cũng dần thức tỉnh...",
        "Giữa những lời đồn bất an, một nhà mạo hiểm trẻ rời quê hương, lên đường tìm kiếm sự thật.",
        "Hành trình bắt đầu tại Làng Tân Thủ. Những nhiệm vụ và bí ẩn đầu tiên đang chờ đợi bạn..."
    };

    [Header("Tự động chuyển cảnh (Treo Auto)")]
    [Tooltip("Bật để tự động chuyển từng cảnh và tự vào làng sau cảnh cuối.")]
    [SerializeField] private bool autoAdvance = true;

    [Tooltip("Thời gian mặc định (giây) nếu cảnh không gắn Audio và Duration <= 0.")]
    [SerializeField] private float defaultPageDuration = 5f;

    [Tooltip("Nếu tắt, tới cảnh cuối sẽ dừng lại chờ người chơi bấm nút 'Vào làng'.")]
    [SerializeField] private bool autoEnterGameOnLastPage = true;

    [Header("Audio Source & Nhạc Nền Story")]
    [Tooltip("AudioSource phát giọng đọc cho từng cảnh (tự tìm hoặc tự tạo nếu để trống).")]
    [SerializeField] private AudioSource voiceAudioSource;

    [Tooltip("AudioSource riêng cho nhạc nền Story (tùy chọn).")]
    [SerializeField] private AudioSource bgmAudioSource;

    [Tooltip("Nhạc nền nhẹ chạy xuyên suốt scene Story (tùy chọn).")]
    [SerializeField] private AudioClip storyBgmClip;

    [SerializeField, Range(0f, 1f)] private float bgmVolume = 0.4f;

    [Tooltip("Tự giảm nhẹ âm lượng nhạc nền khi có giọng đọc để nghe thoại rõ hơn.")]
    [SerializeField] private bool duckBgmDuringVoice = true;

    [SerializeField, Range(0.1f, 1f)] private float bgmDuckMultiplier = 0.55f;

    [Header("Chuyển cảnh sang Gameplay")]
    [SerializeField] private string gameplaySceneName = "MainHome";
    [SerializeField, Range(0f, 1f)] private float transitionDuration = 0.28f;

    public const string StoryWatchedPrefsKey = "HasWatchedStory";

    private GameObject[] narrationPanels;
    private int currentPage;
    private bool isAnimating;
    private bool isLeavingStory;
    private Coroutine autoAdvanceCoroutine;

    private void Start()
    {
        Time.timeScale = 1f;
        EnsureAudioSources();
        StartStoryBgmIfConfigured();
        SetupFullScreenAndCaptions();
        currentPage = 0;
        if (pageCanvasGroup != null) pageCanvasGroup.alpha = 1f;
        DisplayCurrentPage();
    }

    private void Update()
    {
        if (bgmAudioSource == null || !bgmAudioSource.isPlaying)
            return;

        bool voicePlaying = voiceAudioSource != null && voiceAudioSource.isPlaying;
        float targetVol = (duckBgmDuringVoice && voicePlaying)
            ? bgmVolume * bgmDuckMultiplier
            : bgmVolume;

        if (!Mathf.Approximately(bgmAudioSource.volume, targetVol))
            bgmAudioSource.volume = Mathf.MoveTowards(bgmAudioSource.volume, targetVol, Time.unscaledDeltaTime * 1.5f);
    }

    private void OnDisable()
    {
        StopAutoAdvanceTimer();
        StopAllStoryAudio();
    }

    private void EnsureAudioSources()
    {
        if (voiceAudioSource == null)
            voiceAudioSource = GetComponent<AudioSource>();

        if (voiceAudioSource == null)
            voiceAudioSource = gameObject.AddComponent<AudioSource>();

        voiceAudioSource.playOnAwake = false;
        voiceAudioSource.loop = false;
        voiceAudioSource.spatialBlend = 0f;

        if (storyBgmClip != null && (bgmAudioSource == null || bgmAudioSource == voiceAudioSource))
        {
            GameObject bgmObj = new GameObject("StoryBGM_AudioSource");
            bgmObj.transform.SetParent(transform, false);
            bgmAudioSource = bgmObj.AddComponent<AudioSource>();
        }

        if (bgmAudioSource != null && bgmAudioSource != voiceAudioSource)
        {
            bgmAudioSource.playOnAwake = false;
            bgmAudioSource.loop = true;
            bgmAudioSource.spatialBlend = 0f;
        }
    }

    private void StartStoryBgmIfConfigured()
    {
        if (bgmAudioSource != null && storyBgmClip != null)
        {
            bgmAudioSource.clip = storyBgmClip;
            bgmAudioSource.loop = true;
            bgmAudioSource.volume = bgmVolume;
            bgmAudioSource.Play();
        }
    }

    private void SetupFullScreenAndCaptions()
    {
        if (pageImage == null) return;

        // Ảnh Story phủ kín chính xác cùng RectTransform với Background.
        RectTransform rect = pageImage.rectTransform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        rect.localScale = Vector3.one;
        pageImage.preserveAspect = false;
        pageImage.raycastTarget = false;

        Transform canvasParent = pageImage.transform.parent;
        if (canvasParent == null) return;

        // Giữ nguyên nút nhưng trong suốt thanh footer để không che hình.
        Transform footer = canvasParent.Find("BottomControls");
        if (footer != null)
        {
            Image footerImage = footer.GetComponent<Image>();
            if (footerImage != null)
            {
                footerImage.color = new Color(0.05f, 0.05f, 0.07f, 0f);
                footerImage.raycastTarget = false;
            }
            if (skipButton == null)
            {
                Transform skipTransform = footer.Find("Btn_Skip");
                if (skipTransform != null)
                    skipButton = skipTransform.GetComponent<Button>();
            }
            if (skipButton != null)
            {
                skipButton.onClick.AddListener(SkipStory);
                skipButton.interactable = true;
                RectTransform skipRect = skipButton.transform as RectTransform;
                if (skipRect != null)
                {
                    skipRect.sizeDelta = new Vector2(160f, 68f);
                    skipRect.anchoredPosition = new Vector2(-99f, 0f);
                }
                skipButton.transform.SetAsLastSibling();
                Image skipGraphic = skipButton.GetComponent<Image>();
                if (skipGraphic != null) skipGraphic.raycastTarget = true;
            }
            else Debug.LogError("[Story] Missing Btn_Skip; cannot bind SkipStory.");
        }

        Transform overlay = canvasParent.Find("StoryNarrationOverlay");
        if (overlay == null)
        {
            Debug.LogError("[Story] StoryNarrationOverlay is missing from the saved Story scene.");
            return;
        }

        if (footer != null) overlay.transform.SetSiblingIndex(footer.GetSiblingIndex());
        else overlay.transform.SetAsLastSibling();

        narrationPanels = new GameObject[5];
        TMP_FontAsset font = narrationFont != null
            ? narrationFont
            : (continueButtonText != null ? continueButtonText.font : null);
        if (font == null)
            Debug.LogError("[Story] Narration TMP font is not assigned.");
        for (int i = 0; i < narrationPanels.Length; i++)
        {
            Transform panel = overlay.Find("Narration_" + (i + 1).ToString("00") +
                new[] { "_HacNguyet", "_PhongAn", "_DiemBao", "_NguoiLuHanh", "_LangTanThu" }[i]);
            if (panel == null)
            {
                Debug.LogError("[Story] Missing saved narration panel " + (i + 1));
                continue;
            }
            narrationPanels[i] = panel.gameObject;
            TextMeshProUGUI textMesh = panel.GetComponentInChildren<TextMeshProUGUI>(true);
            if (textMesh != null)
            {
                if (font != null) textMesh.font = font;
                if (narrationTexts != null && i < narrationTexts.Length)
                    textMesh.text = narrationTexts[i];
                textMesh.raycastTarget = false;
            }
        }
    }

    public void NextPage()
    {
        if (isAnimating || isLeavingStory) return;

        StopAutoAdvanceTimer();

        bool keepVoiceForNext = storyPages != null
            && currentPage + 1 < storyPages.Length
            && storyPages[currentPage + 1] != null
            && storyPages[currentPage + 1].continuePreviousVoice
            && storyPages[currentPage + 1].voiceClip == null;
        if (!keepVoiceForNext)
            StopVoiceAudio();

        if (storyPages == null || storyPages.Length == 0 || currentPage >= storyPages.Length - 1)
        {
            EnterGame();
            return;
        }
        StartCoroutine(AnimateNextPage());
    }

    public void SkipStory()
    {
        if (isLeavingStory) return;
        StopAutoAdvanceTimer();
        StopAllStoryAudio();
        Debug.Log("[Story] Skip clicked -> loading " + gameplaySceneName);
        StartCoroutine(LoadGameplayDirectly());
    }

    private IEnumerator LoadGameplayDirectly()
    {
        isLeavingStory = true;
        StopAutoAdvanceTimer();
        StopAllStoryAudio();

        if (skipButton != null) skipButton.interactable = false;
        if (continueButton != null) continueButton.interactable = false;

        if (!Application.CanStreamedLevelBeLoaded(gameplaySceneName))
        {
            Debug.LogError("[Story] Scene " + gameplaySceneName + " missing from Build Settings.");
            isLeavingStory = false;
            if (skipButton != null) skipButton.interactable = true;
            if (continueButton != null) continueButton.interactable = true;
            yield break;
        }

        yield return null;
        MarkStoryWatched();
        SceneManager.LoadScene(gameplaySceneName, LoadSceneMode.Single);
    }

    private IEnumerator AnimateNextPage()
    {
        isAnimating = true;
        if (continueButton != null) continueButton.interactable = false;

        Sprite nextSprite = (storyPages != null && currentPage + 1 < storyPages.Length && storyPages[currentPage + 1] != null)
            ? storyPages[currentPage + 1].image
            : null;
        bool shouldFade = pageCanvasGroup != null
            && transitionDuration > 0.001f
            && (pageImage == null || pageImage.sprite != nextSprite);

        if (shouldFade)
        {
            float elapsed = 0f;
            while (elapsed < transitionDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                pageCanvasGroup.alpha = 1f - Mathf.Clamp01(elapsed / transitionDuration);
                yield return null;
            }
            pageCanvasGroup.alpha = 0f;
        }

        currentPage++;
        DisplayCurrentPage();

        if (shouldFade)
        {
            float elapsed = 0f;
            while (elapsed < transitionDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                pageCanvasGroup.alpha = Mathf.Clamp01(elapsed / transitionDuration);
                yield return null;
            }
            pageCanvasGroup.alpha = 1f;
        }
        else if (pageCanvasGroup != null)
        {
            pageCanvasGroup.alpha = 1f;
        }

        isAnimating = false;
        if (continueButton != null) continueButton.interactable = true;
    }

    private void DisplayCurrentPage()
    {
        if (storyPages == null || storyPages.Length == 0)
        {
            Debug.LogError("[Story] Chưa gán đủ cảnh trong Story Pages.");
            return;
        }

        currentPage = Mathf.Clamp(currentPage, 0, storyPages.Length - 1);
        StoryPageConfig cfg = storyPages[currentPage];
        if (pageImage != null && cfg != null)
            pageImage.sprite = cfg.image;

        UpdateNarrationVisibility(currentPage);

        if (pageCounter != null)
            pageCounter.text = $"Trang {currentPage + 1} / {storyPages.Length}";

        if (continueButtonText != null)
            continueButtonText.text = currentPage == storyPages.Length - 1
                ? "Vào làng" : "Tiếp tục";

        bool playedAudio = PlayPageVoice(cfg);
        RestartAutoAdvanceTimer(currentPage, cfg, playedAudio);
    }

    private void UpdateNarrationVisibility(int pageIndex)
    {
        if (narrationPanels == null || storyPages == null) return;

        for (int n = 0; n < narrationPanels.Length; n++)
        {
            if (narrationPanels[n] == null) continue;
            bool visible = false;
            for (int p = 0; p <= pageIndex && p < storyPages.Length; p++)
            {
                if (storyPages[p] != null && storyPages[p].revealNarrationIndex == n)
                {
                    visible = true;
                    break;
                }
            }
            narrationPanels[n].SetActive(visible);
        }
    }

    private bool PlayPageVoice(StoryPageConfig cfg)
    {
        if (cfg != null && cfg.continuePreviousVoice && cfg.voiceClip == null)
            return voiceAudioSource != null && voiceAudioSource.isPlaying;

        StopVoiceAudio();
        if (cfg == null || cfg.voiceClip == null || voiceAudioSource == null)
            return false;

        voiceAudioSource.clip = cfg.voiceClip;
        voiceAudioSource.volume = Mathf.Clamp01(cfg.voiceVolume);
        voiceAudioSource.Play();
        return true;
    }

    private void RestartAutoAdvanceTimer(int pageIndex, StoryPageConfig cfg, bool playedAudio)
    {
        StopAutoAdvanceTimer();
        if (!autoAdvance || isLeavingStory || cfg == null) return;

        bool isLastPage = storyPages != null && pageIndex >= storyPages.Length - 1;
        if (isLastPage && !autoEnterGameOnLastPage) return;

        autoAdvanceCoroutine = StartCoroutine(AutoAdvanceRoutine(pageIndex, cfg, playedAudio));
    }

    private IEnumerator AutoAdvanceRoutine(int pageIndex, StoryPageConfig cfg, bool playedAudio)
    {
        while (isAnimating)
            yield return null;

        bool waitForAudio = playedAudio && cfg.waitForAudioFinish && voiceAudioSource != null;
        bool splitMidAudio = playedAudio && !cfg.waitForAudioFinish && cfg.duration > 0f && voiceAudioSource != null;
        float minDuration = cfg.duration > 0f
            ? cfg.duration
            : (waitForAudio ? 0f : Mathf.Max(0.5f, defaultPageDuration));

        float totalElapsed = 0f;
        float postAudioElapsed = 0f;

        while (true)
        {
            if (isLeavingStory || currentPage != pageIndex)
                yield break;

            float dt = Time.unscaledDeltaTime;
            totalElapsed += dt;

            bool durationReady = splitMidAudio
                ? (!voiceAudioSource.isPlaying || voiceAudioSource.time >= minDuration)
                : (totalElapsed >= minDuration);
            bool audioReady = true;

            if (waitForAudio)
            {
                if (voiceAudioSource.isPlaying)
                {
                    postAudioElapsed = 0f;
                    audioReady = false;
                }
                else
                {
                    postAudioElapsed += dt;
                    audioReady = postAudioElapsed >= cfg.delayAfterAudio;
                }
            }

            if (durationReady && audioReady)
                break;

            yield return null;
        }

        autoAdvanceCoroutine = null;

        if (!isLeavingStory && !isAnimating && currentPage == pageIndex)
        {
            NextPage();
        }
    }

    private void StopAutoAdvanceTimer()
    {
        if (autoAdvanceCoroutine != null)
        {
            StopCoroutine(autoAdvanceCoroutine);
            autoAdvanceCoroutine = null;
        }
    }

    private void StopVoiceAudio()
    {
        if (voiceAudioSource != null && voiceAudioSource.isPlaying)
            voiceAudioSource.Stop();
    }

    private void StopAllStoryAudio()
    {
        StopVoiceAudio();
        if (bgmAudioSource != null && bgmAudioSource.isPlaying)
            bgmAudioSource.Stop();
    }

    private void EnterGame()
    {
        if (isLeavingStory) return;
        if (!Application.CanStreamedLevelBeLoaded(gameplaySceneName))
        {
            Debug.LogError($"[Story] Scene '{gameplaySceneName}' chưa có trong Build Settings.");
            return;
        }

        StartCoroutine(LoadGameplayDirectly());
    }

    public static bool HasWatchedStory()
    {
        return PlayerPrefs.GetInt(StoryWatchedPrefsKey, 0) == 1;
    }

    public static void MarkStoryWatched()
    {
        PlayerPrefs.SetInt(StoryWatchedPrefsKey, 1);
        PlayerPrefs.Save();
    }

    public static void ResetStoryWatched()
    {
        PlayerPrefs.DeleteKey(StoryWatchedPrefsKey);
        PlayerPrefs.Save();
    }
}
