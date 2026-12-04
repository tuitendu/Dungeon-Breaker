using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;
using RPG.UI.Avatar;
using RPG.UI.Minimap;
using RPG.UI.Profile;

namespace RPG.Tutorial
{
    /// <summary>
    /// Quản lý luồng hướng dẫn tân thủ xuyên suốt các Scene (MainHome ➔ Interior_GuildHall ➔ Interior_Blacksmith ➔ Profile ➔ Bãi Quái ➔ Mây rinh ➔ Desert_Map2).
    /// Dùng trực tiếp DialoguePanel có sẵn trên Canvas thông qua DialogueManager để đồng bộ UI toàn game.
    /// </summary>
    public class TutorialManager : MonoBehaviour
    {
        public static TutorialManager Instance { get; private set; }

        private const string TUTORIAL_HUD_RESOURCE     = "Tutorial/PF_TutorialHUD";
        private const string TUTORIAL_JSON_FILENAME    = "tutorial_state.json";
        private const string SCENE_MAIN_HOME           = MinimapController.SCENE_MAP_1;
        private const string SCENE_DESERT_MAP2         = MinimapController.SCENE_MAP_2;
        private const string SCENE_GUILD_HALL          = "Interior_GuildHall";
        private const string SCENE_BLACKSMITH          = "Interior_Blacksmith";
        private const float  MONSTER_ZONE_ARRIVE_DIST  = 16f;

        [Header("Cấu hình Hướng Dẫn")]
        [Tooltip("Tắt (false) để lưu trạng thái hoàn thành Tutorial vào file JSON (tutorial_state.json + SaveData), tránh lặp lại lần 2. Chỉ tick (true) khi cần test lặp lại liên tục.")]
        [SerializeField] private bool   disableSaveForTesting = false;
        [SerializeField] private int    starterGoldAmount     = 500;
        [SerializeField] private Sprite defaultGuidePortrait;

        public bool ShouldSaveProgress => !disableSaveForTesting;

        [Serializable]
        private class TutorialJsonState
        {
            public int  stepIndex;
            public bool completed;
            public bool skipped;
            public bool starterGift;
            public bool map2Shown;
        }

        // ── Trạng thái lưu vào SaveData ──
        private TutorialStep _currentStep = TutorialStep.IntroOpenMinimap;
        private bool         _completed;
        private bool         _skipped;
        private bool         _starterGiftGranted;
        private bool         _map2Shown;
        private bool         _hasLoadedFromJson;

        // ── Trạng thái phiên chơi ──
        private TutorialHUD           _hud;
        private TutorialWaypointArrow _waypointArrow;
        private Transform             _playerTransform;
        private Transform             _cachedMageNpc;
        private Transform             _cachedLocalMonsterTeleportNpc;
        private NPCData               _guideNpcData;

        private bool   _openedFullMapInStep0;
        private bool   _questBoardWasOpenInStep2;
        private bool   _shopWasOpenInStep4;
        private bool   _boughtItemInStep4;
        private bool   _profileWasOpenInStep5;
        private bool   _nearMageInStep7;
        private bool   _monsterZoneSubTargetIsEnemy;

        private bool   _openingOwnDialogue;
        private bool   _ownDialogueOpen;
        private bool   _otherNpcDialogueOpen;
        private int    _dialogShownForKey = -1;

        private bool   _hasPendingDialog;
        private string _pendingBody;
        private string _pendingPrimaryLabel   = "Đã hiểu";
        private string _pendingSecondaryLabel = "Bỏ qua";
        private bool   _pendingShowSkip       = true;
        private int    _pendingActionId;

        private QuestManager     _boundQuestMgr;
        private DialogueManager  _boundDialogueMgr;
        private EquipmentManager _boundEquipMgr;
        private Coroutine        _sceneInitCoroutine;

        private enum DialogAction
        {
            None = 0,
            OpenFullMap = 1,
            AdvanceFromShop = 2,
            OpenPlayerProfile = 3,
            CompleteTutorial = 4
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoCreateIfMissing()
        {
            if (Instance != null) return;
            GameObject existingManager = GameObject.Find("GameManeger");
            if (existingManager != null)
            {
                if (existingManager.GetComponent<TutorialManager>() == null)
                    existingManager.AddComponent<TutorialManager>();
                return;
            }

            GameObject go = new GameObject("TutorialManager", typeof(TutorialManager));
            DontDestroyOnLoad(go);
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;
            if (transform.parent == null)
                DontDestroyOnLoad(gameObject);
        }

        private void OnEnable()
        {
            SceneManager.sceneLoaded             += OnSceneLoaded;
            MinimapController.OnFullMapOpened    += HandleFullMapOpened;
            MinimapController.OnFullMapClosed    += HandleFullMapClosed;
            FullMapPanelUI.OnHelpReplayRequested += HandleReplayRequested;
            ShopBuyButton.OnItemPurchased        += HandleItemPurchased;
            ShopUI.OnItemPurchased               += HandleItemPurchased;
            QuestManager.OnEnemyKilled           += HandleEnemyKilled;
            EnemyStats.OnAnyEnemyDied            += HandleAnyEnemyDied;

            BindSingletonEvents();
        }

        private void OnDisable()
        {
            SceneManager.sceneLoaded             -= OnSceneLoaded;
            MinimapController.OnFullMapOpened    -= HandleFullMapOpened;
            MinimapController.OnFullMapClosed    -= HandleFullMapClosed;
            FullMapPanelUI.OnHelpReplayRequested -= HandleReplayRequested;
            ShopBuyButton.OnItemPurchased        -= HandleItemPurchased;
            ShopUI.OnItemPurchased               -= HandleItemPurchased;
            QuestManager.OnEnemyKilled           -= HandleEnemyKilled;
            EnemyStats.OnAnyEnemyDied            -= HandleAnyEnemyDied;

            UnbindSingletonEvents();
        }

        private void Start()
        {
            BindSingletonEvents();
            ScheduleSceneRefresh(SceneManager.GetActiveScene().name);
        }

        private void Update()
        {
            BindSingletonEvents();

            string sceneName = SceneManager.GetActiveScene().name;
            if (!IsActiveGameplayScene(sceneName))
                return;

            EnsurePlayerReference();

            // Bước 3 (Guild Hall): theo dõi khi người chơi mở Bảng Nhiệm Vụ
            if (!_completed && !_skipped && _currentStep == TutorialStep.AcceptFirstQuest && sceneName == SCENE_GUILD_HALL)
            {
                bool questOpen = QuestBoardUI.Instance != null && QuestBoardUI.Instance.IsOpen;
                if (questOpen)
                {
                    _questBoardWasOpenInStep2 = true;
                    CloseOwnDialogueIfOpen();
                }
                else if (_questBoardWasOpenInStep2 && !HasAnyAvailableQuest())
                {
                    _questBoardWasOpenInStep2 = false;
                    GrantStarterGoldIfNeeded();
                    SetStep(TutorialStep.GoToBlacksmith, save: true);
                    ApplyCurrentStateToScene(sceneName, allowDialog: false);
                    QueueOrShowDialog(
                        "Bạn đã xem Bảng Nhiệm Vụ! Hãy đi xuống cửa ra và ghé Nhà Thợ Rèn (Cái Đe cam) để sắm trang bị nhé!",
                        "Đi tiếp",
                        true,
                        DialogAction.None
                    );
                }
            }

            // Bước 5 (Lò Rèn): phát hiện người chơi mở rồi đóng Shop nhưng chưa mua
            if (!_completed && !_skipped && _currentStep == TutorialStep.VisitBlacksmithShop)
            {
                bool shopOpen = IsShopOpen();
                if (shopOpen)
                {
                    _shopWasOpenInStep4 = true;
                    CloseOwnDialogueIfOpen();
                }
                else if (_shopWasOpenInStep4 && !_boughtItemInStep4 && !_hasPendingDialog)
                {
                    _shopWasOpenInStep4 = false;
                    QueueOrShowDialog(
                        "Bạn vừa xem Shop Thợ Rèn! Hãy mua 1 món đồ rồi mở Túi Đồ mặc vào, hoặc bấm Đi tiếp sang bước Profile Player nhé.",
                        "Đi tiếp",
                        true,
                        DialogAction.AdvanceFromShop
                    );
                }
            }

            // Bước 6 (Profile Player): theo dõi mở/đóng UIProfilePanel
            if (!_completed && !_skipped && _currentStep == TutorialStep.ExplorePlayerProfile)
            {
                bool profileOpen = IsProfilePanelOpen();
                if (profileOpen)
                {
                    _profileWasOpenInStep5 = true;
                    CloseOwnDialogueIfOpen();
                    _hud?.HideHandPointer();
                    _hud?.ShowTracker("Bước 6/8 • Xem Profile", "Thử tab Chỉ số, Pet, Ấp Trứng, Skill Tree rồi Đóng");
                }
                else if (_profileWasOpenInStep5)
                {
                    _profileWasOpenInStep5 = false;
                    SetStep(TutorialStep.GoToMonsterZone, save: true);
                    ApplyCurrentStateToScene(sceneName, allowDialog: true);
                }
            }

            // Bước 7 (Bãi Quái ở MainHome): chuyển từ dẫn tới NPC Người Lính sang Bãi Quái khi tới vùng quái
            if (!_completed && !_skipped && _currentStep == TutorialStep.GoToMonsterZone && sceneName == SCENE_MAIN_HOME)
            {
                UpdateStepMonsterTargetIfArrived();
            }

            // Bước 8: Lại gần NPC Mây rinh để nghe giải thích hệ thống NPC Dịch chuyển
            if (!_completed && !_skipped && _currentStep == TutorialStep.ExplainTeleportNPCs && !_nearMageInStep7)
            {
                if (_playerTransform != null && _cachedMageNpc != null)
                {
                    float dist = Vector2.Distance(_playerTransform.position, _cachedMageNpc.position);
                    if (dist <= 3.6f && !IsAnyGameModalOpen())
                    {
                        TriggerNpcTeleportExplanation();
                    }
                }
            }

            if (_hasPendingDialog && !IsAnyGameModalOpen() && !IsSceneTransitioning())
            {
                FlushPendingDialog();
            }

            if (_waypointArrow != null)
            {
                bool hideArrow = IsAnyGameModalOpen() || IsSceneTransitioning();
                _waypointArrow.SetSuppressed(hideArrow);
            }
        }

        // ── Save / Load API (gọi từ GameSaveManager & file tutorial_state.json) ─

        public static string GetTutorialJsonPath()
        {
            return Path.Combine(Application.persistentDataPath, TUTORIAL_JSON_FILENAME);
        }

        public static void DeleteTutorialJsonFile()
        {
            try
            {
                string path = GetTutorialJsonPath();
                if (File.Exists(path))
                {
                    File.Delete(path);
                    Debug.Log($"[TutorialManager] Đã xóa file JSON tutorial: {path}");
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[TutorialManager] Lỗi xóa tutorial_state.json: {ex.Message}");
            }
        }

        public void WriteSaveData(SaveData data)
        {
            if (data == null || !ShouldSaveProgress) return;
            data.tutorialStepIndex   = (int)_currentStep;
            data.tutorialCompleted   = _completed;
            data.tutorialSkipped     = _skipped;
            data.tutorialStarterGift = _starterGiftGranted;
            data.tutorialMap2Shown   = _map2Shown;
        }

        public void LoadSaveData(SaveData data)
        {
            if (data == null || !ShouldSaveProgress) return;

            MergeSaveData(data);
            TryReadStandaloneTutorialJson();
            _hasLoadedFromJson = true;
            _dialogShownForKey = -1;
            _hasPendingDialog  = false;

            if (!IsSceneTransitioning())
            {
                string sceneName = SceneManager.GetActiveScene().name;
                HandleSceneTransitionRules(sceneName);
                ApplyCurrentStateToScene(sceneName, allowDialog: true);
            }
        }

        private void MergeSaveData(SaveData data)
        {
            int maxStep = (int)TutorialStep.Completed;
            int loadedStep = Mathf.Clamp(data.tutorialStepIndex, 0, maxStep);
            if (loadedStep > (int)_currentStep)
                _currentStep = (TutorialStep)loadedStep;

            _completed          |= data.tutorialCompleted || _currentStep == TutorialStep.Completed;
            _skipped            |= data.tutorialSkipped;
            _starterGiftGranted |= data.tutorialStarterGift;
            _map2Shown          |= data.tutorialMap2Shown;

            if (_completed)
                _currentStep = TutorialStep.Completed;
        }

        private void TryReadStandaloneTutorialJson()
        {
            try
            {
                string path = GetTutorialJsonPath();
                if (!File.Exists(path)) return;

                string json = File.ReadAllText(path);
                TutorialJsonState state = JsonUtility.FromJson<TutorialJsonState>(json);
                if (state == null) return;

                int maxStep = (int)TutorialStep.Completed;
                int loadedStep = Mathf.Clamp(state.stepIndex, 0, maxStep);
                if (loadedStep > (int)_currentStep)
                    _currentStep = (TutorialStep)loadedStep;

                _completed          |= state.completed || _currentStep == TutorialStep.Completed;
                _skipped            |= state.skipped;
                _starterGiftGranted |= state.starterGift;
                _map2Shown          |= state.map2Shown;

                if (_completed)
                    _currentStep = TutorialStep.Completed;
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[TutorialManager] Lỗi đọc tutorial_state.json: {ex.Message}");
            }
        }

        private void TryEnsureLoadedFromSaveJson()
        {
            if (!ShouldSaveProgress || _hasLoadedFromJson) return;

            TryReadStandaloneTutorialJson();

            int slot = GameSaveManager.Instance != null ? GameSaveManager.Instance.SaveSlot : 0;
            SaveData existing = SaveSystem.Load(slot);
            if (existing != null)
            {
                MergeSaveData(existing);
            }

            _hasLoadedFromJson = true;
            Debug.Log($"[TutorialManager] Load JSON -> step={_currentStep}, completed={_completed}, skipped={_skipped}");
        }

        private void PersistTutorialProgress()
        {
            if (!ShouldSaveProgress) return;

            try
            {
                var state = new TutorialJsonState
                {
                    stepIndex   = (int)_currentStep,
                    completed   = _completed,
                    skipped     = _skipped,
                    starterGift = _starterGiftGranted,
                    map2Shown   = _map2Shown
                };
                string path = GetTutorialJsonPath();
                File.WriteAllText(path, JsonUtility.ToJson(state, prettyPrint: true));
                Debug.Log($"[TutorialManager] Đã lưu file JSON ({path}) -> step={_currentStep}, completed={_completed}, skipped={_skipped}");
            }
            catch (Exception ex)
            {
                Debug.LogError($"[TutorialManager] Không ghi được tutorial_state.json: {ex.Message}");
            }

            GameSaveManager.Instance?.SaveTutorialOnly();
        }

        public void ResetTutorialState(bool saveImmediately = false)
        {
            _currentStep        = TutorialStep.IntroOpenMinimap;
            _completed          = false;
            _skipped            = false;
            _starterGiftGranted = false;
            _map2Shown          = false;
            _hasLoadedFromJson  = true;

            _openedFullMapInStep0        = false;
            _questBoardWasOpenInStep2    = false;
            _shopWasOpenInStep4          = false;
            _boughtItemInStep4           = false;
            _profileWasOpenInStep5       = false;
            _nearMageInStep7             = false;
            _monsterZoneSubTargetIsEnemy = false;
            _hasPendingDialog            = false;
            _pendingActionId             = (int)DialogAction.None;
            _dialogShownForKey           = -1;

            CloseOwnDialogueIfOpen();
            DeleteTutorialJsonFile();

            if (saveImmediately)
                PersistTutorialProgress();

            ApplyCurrentStateToScene(SceneManager.GetActiveScene().name, allowDialog: true);
        }

        // ── Quản lý Scene & HUD ──────────────────────────────────────────────────

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            _playerTransform               = null;
            _cachedMageNpc                 = null;
            _cachedLocalMonsterTeleportNpc = null;
            _monsterZoneSubTargetIsEnemy   = false;
            _questBoardWasOpenInStep2      = false;
            _shopWasOpenInStep4            = false;
            _profileWasOpenInStep5         = false;
            _ownDialogueOpen               = false;
            _otherNpcDialogueOpen          = false;
            _hasPendingDialog              = false;
            _pendingBody                   = null;
            _pendingActionId               = (int)DialogAction.None;

            ScheduleSceneRefresh(scene.name);
        }

        private void ScheduleSceneRefresh(string sceneName)
        {
            if (_sceneInitCoroutine != null)
                StopCoroutine(_sceneInitCoroutine);
            _sceneInitCoroutine = StartCoroutine(InitializeSceneRoutine(sceneName));
        }

        private IEnumerator InitializeSceneRoutine(string sceneName)
        {
            if (!IsActiveGameplayScene(sceneName))
            {
                HideAllVisuals();
                yield break;
            }

            // Chờ SceneTransitionManager / SceneFadeManager hoàn tất chuyển cảnh mới hiện thoại
            yield return new WaitForSecondsRealtime(0.45f);

            while (IsSceneTransitioning())
                yield return null;

            BindSingletonEvents();
            TryEnsureLoadedFromSaveJson();
            EnsureSceneVisualHelpers();
            HandleSceneTransitionRules(sceneName);
            ApplyCurrentStateToScene(sceneName, allowDialog: true);
        }

        private void EnsureSceneVisualHelpers()
        {
            EnsurePlayerReference();
            EnsureWaypointArrow();
            EnsureTutorialHUD();
        }

        private void EnsurePlayerReference()
        {
            if (_playerTransform != null) return;
            GameObject p = GameObject.FindGameObjectWithTag("Player");
            if (p != null)
            {
                _playerTransform = p.transform;
                if (_waypointArrow != null)
                    _waypointArrow.SetPlayer(_playerTransform);
            }
        }

        private void EnsureWaypointArrow()
        {
            if (_waypointArrow != null) return;
            _waypointArrow = FindFirstObjectByType<TutorialWaypointArrow>(FindObjectsInactive.Include);
            if (_waypointArrow == null)
            {
                GameObject go = new GameObject("TutorialWaypointArrow");
                _waypointArrow = go.AddComponent<TutorialWaypointArrow>();
            }
            if (_playerTransform != null)
                _waypointArrow.SetPlayer(_playerTransform);
        }

        private void EnsureTutorialHUD()
        {
            if (_hud != null)
            {
                _hud.OrderAboveMinimapBelowModals();
                return;
            }

            _hud = FindFirstObjectByType<TutorialHUD>(FindObjectsInactive.Include);
            if (_hud == null)
            {
                Canvas targetCanvas = MinimapSceneBootstrap.FindGameplayHudCanvas();
                if (targetCanvas == null) return;

                GameObject prefab = Resources.Load<GameObject>(TUTORIAL_HUD_RESOURCE);
                GameObject inst = prefab != null
                    ? Instantiate(prefab, targetCanvas.transform, false)
                    : TutorialUIBuilder.BuildTutorialHUD(targetCanvas.transform, default);
                inst.name = "PF_TutorialHUD";
                _hud = inst.GetComponent<TutorialHUD>();
            }

            if (_hud != null)
            {
                _hud.OnSkipClicked    -= HandleHudSkipClicked;
                _hud.OnSkipClicked    += HandleHudSkipClicked;
                _hud.OnTrackerClicked -= HandleHudTrackerClicked;
                _hud.OnTrackerClicked += HandleHudTrackerClicked;

                _hud.OrderAboveMinimapBelowModals();
            }
        }

        private void HandleSceneTransitionRules(string sceneName)
        {
            if (_completed || _skipped) return;

            if (sceneName == SCENE_GUILD_HALL)
            {
                if (_currentStep == TutorialStep.IntroOpenMinimap || _currentStep == TutorialStep.GoToGuildHall)
                    SetStep(TutorialStep.AcceptFirstQuest, save: true);

                if (_currentStep == TutorialStep.AcceptFirstQuest && _starterGiftGranted)
                {
                    SetStep(TutorialStep.GoToBlacksmith, save: true);
                }
            }
            else if (sceneName == SCENE_BLACKSMITH)
            {
                if (_currentStep <= TutorialStep.GoToBlacksmith)
                    SetStep(TutorialStep.VisitBlacksmithShop, save: true);
            }
            else if (sceneName == SCENE_DESERT_MAP2)
            {
                if (_currentStep < TutorialStep.Completed)
                {
                    SetStep(TutorialStep.Completed, save: true);
                    _completed = true;
                }
            }
        }

        // ── Áp dụng UI & Mũi tên theo Bước hiện tại ─────────────────────────────

        private void ApplyCurrentStateToScene(string sceneName, bool allowDialog)
        {
            if (!IsActiveGameplayScene(sceneName))
            {
                HideAllVisuals();
                return;
            }

            EnsureSceneVisualHelpers();

            if (sceneName == SCENE_DESERT_MAP2 && !_map2Shown)
            {
                _map2Shown = true;
                PersistTutorialProgress();

                MinimapController.Instance?.ClearTutorialHighlight();
                _waypointArrow?.ClearTarget();
                _hud?.HideTracker();
                _hud?.HideHandPointer();

                if (allowDialog)
                {
                    QueueOrShowDialog(
                        "Chào mừng tới Map 2 - Sa Mạc! Trên Minimap có: Bãi Quái (Đỏ), Boss Vampire (Đầu lâu), Phòng Chuyển Chức (Ngọc) và Mây rinh về Làng!",
                        "Đã hiểu",
                        false,
                        DialogAction.None
                    );
                }
                return;
            }

            if (_completed || _skipped)
            {
                HideAllVisuals();
                return;
            }

            ApplyStepVisuals(sceneName, allowDialog);
        }

        private void ApplyStepVisuals(string sceneName, bool allowDialog)
        {
            MinimapController mm = MinimapController.Instance;
            int stepSceneKey = ((int)_currentStep * 31) + sceneName.GetHashCode();

            switch (_currentStep)
            {
                case TutorialStep.IntroOpenMinimap:
                    _waypointArrow?.ClearTarget();
                    if (mm != null)
                    {
                        mm.SetMinimapFramePulse(true);
                        mm.SetTutorialHighlight("guild_hall", MinimapMarkerType.GuildHall);
                    }
                    _hud?.ShowHandPointerAtMinimap(true);
                    _hud?.ShowTracker("Bước 1/8 • Mở Minimap", "Bấm Minimap góc trên-phải tìm Guild Hall");
                    if (allowDialog && sceneName == SCENE_MAIN_HOME && _dialogShownForKey != stepSceneKey)
                    {
                        _dialogShownForKey = stepSceneKey;
                        QueueOrShowDialog(
                            "Mình là Phúc Du! Hãy bấm Minimap góc trên-phải để mở Bản đồ xem Guild Hall, rồi đóng lại để đi nhận nhiệm vụ nhé.",
                            "Mở Map",
                            true,
                            DialogAction.OpenFullMap
                        );
                    }
                    break;

                case TutorialStep.GoToGuildHall:
                    _hud?.HideHandPointer();
                    if (mm != null)
                    {
                        mm.SetMinimapFramePulse(false);
                        mm.SetTutorialHighlight("guild_hall", MinimapMarkerType.GuildHall);
                    }
                    PointArrowToPortalOrExit("guild");
                    _hud?.ShowTracker("Bước 2/8 • Tới Guild Hall", "Theo mũi tên vàng vào cửa Guild Hall");
                    if (allowDialog && sceneName == SCENE_MAIN_HOME && _dialogShownForKey != stepSceneKey)
                    {
                        _dialogShownForKey = stepSceneKey;
                        QueueOrShowDialog(
                            "Bạn luôn đứng ở tâm Minimap! Hãy đi theo mũi tên vàng (icon Khiên Vàng) để vào Guild Hall nhận nhiệm vụ đầu tiên nhé.",
                            "Đã hiểu",
                            true,
                            DialogAction.None
                        );
                    }
                    break;

                case TutorialStep.AcceptFirstQuest:
                    _hud?.HideHandPointer();
                    mm?.ClearTutorialHighlight();
                    if (sceneName == SCENE_GUILD_HALL)
                    {
                        var guildMaster = FindFirstObjectByType<QuestGiverNPC>();
                        if (guildMaster != null) _waypointArrow?.SetTarget(guildMaster.transform);
                        _hud?.ShowTracker("Bước 3/8 • Nhận Nhiệm Vụ", "Lại sát Hội Trưởng & bấm nút Đánh để nhận Quest");
                        if (allowDialog && _dialogShownForKey != stepSceneKey)
                        {
                            _dialogShownForKey = stepSceneKey;
                            QueueOrShowDialog(
                                "Đây là Guild Hall! Hãy tiến lại sát Hội Trưởng phía trên và bấm nút Đánh để mở Bảng Nhiệm Vụ nhận quest nhé!",
                                "Đã hiểu",
                                true,
                                DialogAction.None
                            );
                        }
                    }
                    else
                    {
                        PointArrowToPortalOrExit("guild");
                        _hud?.ShowTracker("Bước 3/8 • Vào Guild Hall", "Quay vào Guild Hall gặp Hội Trưởng nhận Quest");
                    }
                    break;

                case TutorialStep.GoToBlacksmith:
                    _hud?.HideHandPointer();
                    if (sceneName == SCENE_GUILD_HALL)
                    {
                        PointArrowToFirstPortalInScene();
                        _hud?.ShowTracker("Bước 4/8 • Ra ngoài Làng", "Đi xuống cửa ra để tới Nhà Thợ Rèn");
                    }
                    else
                    {
                        if (mm != null)
                        {
                            mm.SetMinimapFramePulse(false);
                            mm.SetTutorialHighlight("blacksmith", MinimapMarkerType.Blacksmith);
                        }
                        PointArrowToPortalOrExit("blacksmith");
                        _hud?.ShowTracker("Bước 4/8 • Nhà Thợ Rèn", "Theo mũi tên vào Nhà Thợ Rèn (Cái Đe cam)");
                        if (allowDialog && sceneName == SCENE_MAIN_HOME && _dialogShownForKey != stepSceneKey)
                        {
                            _dialogShownForKey = stepSceneKey;
                            QueueOrShowDialog(
                                "Hãy đi theo mũi tên vàng tới Nhà Thợ Rèn (icon Cái Đe cam trên Minimap) để dùng 500 Vàng mua trang bị tân thủ nhé!",
                                "Đã hiểu",
                                true,
                                DialogAction.None
                            );
                        }
                    }
                    break;

                case TutorialStep.VisitBlacksmithShop:
                    _hud?.HideHandPointer();
                    mm?.ClearTutorialHighlight();
                    if (sceneName == SCENE_BLACKSMITH)
                    {
                        var shopNpc = FindFirstObjectByType<NPC_Shop>();
                        if (shopNpc != null) _waypointArrow?.SetTarget(shopNpc.transform);
                        _hud?.ShowTracker("Bước 5/8 • Sắm Trang Bị", "Lại sát Thợ Rèn bấm nút Đánh mở Shop & mặc ở Túi Đồ");
                        if (allowDialog && _dialogShownForKey != stepSceneKey)
                        {
                            _dialogShownForKey = stepSceneKey;
                            QueueOrShowDialog(
                                "Đây là Nhà Thợ Rèn! Hãy tiến lại sát Thợ Rèn Thoren và bấm nút Đánh để mở Shop mua đồ, rồi mở Túi Đồ mặc vào nhé!",
                                "Đã hiểu",
                                true,
                                DialogAction.None
                            );
                        }
                    }
                    else
                    {
                        PointArrowToPortalOrExit("blacksmith");
                        _hud?.ShowTracker("Bước 5/8 • Vào Lò Rèn", "Bước vào Nhà Thợ Rèn để sắm trang bị");
                    }
                    break;

                case TutorialStep.ExplorePlayerProfile:
                    _waypointArrow?.ClearTarget();
                    mm?.ClearTutorialHighlight();
                    _hud?.ShowHandPointerAtAvatar(true);
                    _hud?.ShowTracker("Bước 6/8 • Profile Player", "Bấm Avatar góc trên-trái (hoặc phím P) mở Profile");
                    if (allowDialog && _dialogShownForKey != stepSceneKey)
                    {
                        _dialogShownForKey = stepSceneKey;
                        QueueOrShowDialog(
                            "Nhớ mở Túi Đồ mặc trang bị! Bấm Avatar góc trên-trái mở Profile để cộng chỉ số, chọn Pet, ấp trứng và nâng Skill Tree nhé!",
                            "Mở Profile",
                            true,
                            DialogAction.OpenPlayerProfile
                        );
                    }
                    break;

                case TutorialStep.GoToMonsterZone:
                    _hud?.HideHandPointer();
                    if (sceneName == SCENE_BLACKSMITH || sceneName == SCENE_GUILD_HALL)
                    {
                        PointArrowToFirstPortalInScene();
                        _hud?.ShowTracker("Bước 7/8 • Ra Làng", "Ra cửa để tới NPC Dịch Chuyển qua Bãi Quái");
                    }
                    else
                    {
                        ApplyStepMonsterZoneGuidance(allowDialog, stepSceneKey);
                    }
                    break;

                case TutorialStep.ExplainTeleportNPCs:
                    _hud?.HideHandPointer();
                    if (mm != null)
                    {
                        mm.SetMinimapFramePulse(false);
                        mm.SetTutorialHighlight("teleport_map", MinimapMarkerType.TeleportMapNPC);
                    }
                    _cachedMageNpc = FindMapTransferNpc();
                    if (_cachedMageNpc != null)
                        _waypointArrow?.SetTarget(_cachedMageNpc);
                    else
                        _waypointArrow?.ClearTarget();

                    _hud?.ShowTracker("Bước 8/8 • NPC Dịch Chuyển", "Gặp NPC Mây rinh (Cổng Tím) để hoàn tất");
                    if (allowDialog && sceneName == SCENE_MAIN_HOME && _dialogShownForKey != stepSceneKey)
                    {
                        _dialogShownForKey = stepSceneKey;
                        QueueOrShowDialog(
                            "Hạ quái rất tốt! Giờ hãy gặp NPC Mây rinh (icon Cổng Tím trên Minimap) để xem cách dùng hệ thống NPC Dịch Chuyển nhé.",
                            "Đi tiếp",
                            true,
                            DialogAction.None
                        );
                    }
                    break;
            }
        }

        private void ApplyStepMonsterZoneGuidance(bool allowDialog, int stepSceneKey)
        {
            _cachedLocalMonsterTeleportNpc = FindLocalMonsterTeleportNpc();
            bool nearMonsterZone = IsPlayerNearValidMonsterZone();

            MinimapController mm = MinimapController.Instance;
            if (!nearMonsterZone && _cachedLocalMonsterTeleportNpc != null)
            {
                _monsterZoneSubTargetIsEnemy = false;
                if (mm != null)
                {
                    mm.SetMinimapFramePulse(false);
                    mm.SetTutorialHighlight("teleport_to_monster");
                }
                _waypointArrow?.SetTarget(_cachedLocalMonsterTeleportNpc);
                _hud?.ShowTracker("Bước 7/8 • Tới Bãi Quái", "Lại sát Người Lính (Xanh lam) bấm nút Đánh dịch chuyển");

                if (allowDialog && _dialogShownForKey != stepSceneKey)
                {
                    _dialogShownForKey = stepSceneKey;
                    QueueOrShowDialog(
                        "Bãi Quái ở phía Đông! Tiến lại sát NPC Người Lính (icon Xanh lam) rồi bấm nút Đánh để dịch chuyển ra Bãi Quái nhé. Né Boss Ma Cây ở Đông-Nam!",
                        "Đã hiểu",
                        true,
                        DialogAction.None
                    );
                }
            }
            else
            {
                SwitchStepTargetToNearestEnemy();
                if (allowDialog && _dialogShownForKey != stepSceneKey)
                {
                    _dialogShownForKey = stepSceneKey;
                    QueueOrShowDialog(
                        "Bạn đã tới Bãi Quái! Hãy đi theo mũi tên vàng và đánh hạ 1 con quái vật đầu tiên. Lưu ý né Boss Ma Cây (đầu lâu đỏ) nếu chưa đủ mạnh nhé!",
                        "Đã hiểu",
                        true,
                        DialogAction.None
                    );
                }
            }
        }

        private void UpdateStepMonsterTargetIfArrived()
        {
            bool nearMonsterZone = IsPlayerNearValidMonsterZone();
            if (nearMonsterZone && !_monsterZoneSubTargetIsEnemy)
            {
                SwitchStepTargetToNearestEnemy();
            }
            else if (!nearMonsterZone && _monsterZoneSubTargetIsEnemy && _cachedLocalMonsterTeleportNpc != null)
            {
                _monsterZoneSubTargetIsEnemy = false;
                MinimapController.Instance?.SetTutorialHighlight("teleport_to_monster");
                _waypointArrow?.SetTarget(_cachedLocalMonsterTeleportNpc);
                _hud?.ShowTracker("Bước 7/8 • Tới Bãi Quái", "Lại sát Người Lính (Xanh lam) bấm nút Đánh dịch chuyển");
            }
        }

        private void SwitchStepTargetToNearestEnemy()
        {
            _monsterZoneSubTargetIsEnemy = true;
            MinimapController mm = MinimapController.Instance;
            if (mm != null)
            {
                mm.SetMinimapFramePulse(false);
                mm.SetTutorialHighlight("monster_zone", MinimapMarkerType.EnemyZone);
            }
            PointArrowToNearestValidEnemySpawner();
            _hud?.ShowTracker("Bước 7/8 • Đánh Quái", "Hạ 1 con quái ở Bãi Quái (Đỏ) để hoàn thành");
        }

        // ── Handlers & Events ────────────────────────────────────────────────────

        private void HandleFullMapOpened()
        {
            if (_completed || _skipped) return;
            if (_currentStep == TutorialStep.IntroOpenMinimap)
            {
                _openedFullMapInStep0 = true;
                CloseOwnDialogueIfOpen();
                _hud?.HideHandPointer();
                _hud?.ShowTracker("Bước 1/8 • Xem Bản Đồ", "Tìm icon Khiên Vàng (Guild Hall) rồi Đóng bản đồ");
            }
        }

        private void HandleFullMapClosed()
        {
            if (_completed || _skipped) return;
            if (_currentStep == TutorialStep.IntroOpenMinimap && _openedFullMapInStep0)
            {
                _openedFullMapInStep0 = false;
                MinimapController.Instance?.SetMinimapFramePulse(false);
                SetStep(TutorialStep.GoToGuildHall, save: true);
                ApplyCurrentStateToScene(SceneManager.GetActiveScene().name, allowDialog: true);
            }
        }

        private void HandleQuestStateChanged()
        {
            if (_completed || _skipped) return;
            if (_currentStep == TutorialStep.AcceptFirstQuest && HasAnyAcceptedQuest())
            {
                GrantStarterGoldIfNeeded();
                SetStep(TutorialStep.GoToBlacksmith, save: true);
                ApplyCurrentStateToScene(SceneManager.GetActiveScene().name, allowDialog: false);
                QueueOrShowDialog(
                    $"Nhận nhiệm vụ xong rồi! Tặng bạn {starterGoldAmount} Vàng Tân Thủ để mua đồ. Giờ hãy ra cửa Guild Hall và ghé Nhà Thợ Rèn (Cái Đe cam) nhé!",
                    "Đi tiếp",
                    true,
                    DialogAction.None
                );
            }
        }

        private void HandleItemPurchased(ItemData item, int price)
        {
            if (_completed || _skipped) return;
            if (_currentStep == TutorialStep.VisitBlacksmithShop)
            {
                _boughtItemInStep4 = true;
                CompleteBlacksmithStep();
            }
        }

        private void HandleEquipmentChanged()
        {
            if (_completed || _skipped) return;
            if (_currentStep == TutorialStep.VisitBlacksmithShop)
            {
                _boughtItemInStep4 = true;
                CompleteBlacksmithStep();
            }
        }

        private void CompleteBlacksmithStep()
        {
            SetStep(TutorialStep.ExplorePlayerProfile, save: true);
            ApplyCurrentStateToScene(SceneManager.GetActiveScene().name, allowDialog: true);
        }

        private void HandleEnemyKilled(string enemyID)
        {
            CompleteMonsterKillStep();
        }

        private void HandleAnyEnemyDied(EnemyStats stats)
        {
            CompleteMonsterKillStep();
        }

        private void CompleteMonsterKillStep()
        {
            if (_completed || _skipped) return;
            if (_currentStep == TutorialStep.GoToMonsterZone)
            {
                SetStep(TutorialStep.ExplainTeleportNPCs, save: true);
                ApplyCurrentStateToScene(SceneManager.GetActiveScene().name, allowDialog: true);
            }
        }

        private void TriggerNpcTeleportExplanation()
        {
            _nearMageInStep7 = true;
            _waypointArrow?.ClearTarget();
            MinimapController.Instance?.ClearTutorialHighlight();
            _hud?.ShowTracker("Bước 8/8 • Hoàn Tất", "Xem công dụng 2 loại NPC Dịch Chuyển & bấm Hoàn tất");
            QueueOrShowDialog(
                "Mây rinh (Tím) để chuyển Map sau khi diệt Boss Ma Cây, Người Lính (Xanh lam) giúp dịch chuyển nhanh. Lại gần NPC bấm nút đánh thường để trò chuyện. Chúc bạn chơi game vui vẻ!",
                "Hoàn tất",
                false,
                DialogAction.CompleteTutorial
            );
        }

        private void HandleHudSkipClicked()
        {
            CloseOwnDialogueIfOpen();
            _skipped   = true;
            _completed = true;
            _hasPendingDialog = false;
            _currentStep = TutorialStep.Completed;

            PersistTutorialProgress();
            HideAllVisuals();
        }

        private void HandleHudTrackerClicked()
        {
            string sceneName = SceneManager.GetActiveScene().name;
            if (_currentStep == TutorialStep.ExplorePlayerProfile)
            {
                OpenPlayerProfileUI();
                return;
            }
            if (MinimapController.IsSupportedScene(sceneName) && MinimapController.Instance != null)
            {
                MinimapController.Instance.OpenFullMap();
                return;
            }

            _dialogShownForKey = -1;
            ApplyCurrentStateToScene(sceneName, allowDialog: true);
        }

        private void HandleReplayRequested()
        {
            string sceneName = SceneManager.GetActiveScene().name;
            _completed                   = false;
            _skipped                     = false;
            _openedFullMapInStep0        = false;
            _questBoardWasOpenInStep2    = false;
            _shopWasOpenInStep4          = false;
            _boughtItemInStep4           = false;
            _profileWasOpenInStep5       = false;
            _nearMageInStep7             = false;
            _monsterZoneSubTargetIsEnemy = false;
            _hasPendingDialog            = false;
            _dialogShownForKey           = -1;

            if (sceneName == SCENE_DESERT_MAP2)
            {
                _completed = true;
                _map2Shown = false;
                ApplyCurrentStateToScene(sceneName, allowDialog: true);
                return;
            }

            if (sceneName == SCENE_GUILD_HALL)      _currentStep = TutorialStep.AcceptFirstQuest;
            else if (sceneName == SCENE_BLACKSMITH) _currentStep = TutorialStep.VisitBlacksmithShop;
            else                                    _currentStep = TutorialStep.IntroOpenMinimap;

            PersistTutorialProgress();
            ApplyCurrentStateToScene(sceneName, allowDialog: true);
        }

        private void CompleteTutorial()
        {
            CloseOwnDialogueIfOpen();
            _completed = true;
            _currentStep = TutorialStep.Completed;
            PersistTutorialProgress();
            HideAllVisuals();
        }

        private void SetStep(TutorialStep nextStep, bool save)
        {
            _currentStep = nextStep;
            if (nextStep == TutorialStep.Completed)
                _completed = true;
            if (save)
                PersistTutorialProgress();
        }

        private void GrantStarterGoldIfNeeded()
        {
            if (_starterGiftGranted) return;
            _starterGiftGranted = true;
            PlayerWallet.Instance?.AddGold(starterGoldAmount);
            PersistTutorialProgress();
        }

        // ── Giao tiếp với DialoguePanel có sẵn trên Canvas ───────────────────────

        private NPCData GetOrCreateGuideNpcData()
        {
            if (_guideNpcData == null)
            {
                _guideNpcData = ScriptableObject.CreateInstance<NPCData>();
                _guideNpcData.hideFlags = HideFlags.HideAndDontSave;
            }
            _guideNpcData.npcName  = "Phúc Du";
            _guideNpcData.npcType  = NPCType.ClassMaster;
            _guideNpcData.portrait = defaultGuidePortrait;
            return _guideNpcData;
        }

        private void QueueOrShowDialog(string body, string primaryLabel, bool showSkip, DialogAction action)
        {
            _pendingBody           = body;
            _pendingPrimaryLabel   = string.IsNullOrEmpty(primaryLabel) ? "Đã hiểu" : primaryLabel;
            _pendingSecondaryLabel = "Bỏ qua";
            _pendingShowSkip       = showSkip;
            _pendingActionId       = (int)action;

            if (IsAnyGameModalOpen() || IsSceneTransitioning() || DialogueManager.Instance == null)
            {
                _hasPendingDialog = true;
                return;
            }

            ShowDialoguePanelNow();
        }

        private void FlushPendingDialog()
        {
            if (DialogueManager.Instance == null) return;
            ShowDialoguePanelNow();
        }

        private void ShowDialoguePanelNow()
        {
            if (DialogueManager.Instance == null) return;
            if (FindFirstObjectByType<DialogueUI>(FindObjectsInactive.Include) == null)
            {
                _hasPendingDialog = false;
                return;
            }

            _hasPendingDialog = false;
            DialogAction act  = (DialogAction)_pendingActionId;

            var choices = new List<(string label, Action callback)>
            {
                (_pendingPrimaryLabel, () => ExecutePrimaryDialogAction(act))
            };
            if (_pendingShowSkip)
            {
                choices.Add((_pendingSecondaryLabel, HandleHudSkipClicked));
            }

            _openingOwnDialogue = true;
            try
            {
                DialogueManager.Instance.OpenWithChoices(GetOrCreateGuideNpcData(), _pendingBody, choices.ToArray());
            }
            finally
            {
                _openingOwnDialogue = false;
            }
        }

        private void ExecutePrimaryDialogAction(DialogAction act)
        {
            CloseOwnDialogueIfOpen();

            switch (act)
            {
                case DialogAction.OpenFullMap:
                    MinimapController.Instance?.OpenFullMap();
                    break;
                case DialogAction.AdvanceFromShop:
                    if (_currentStep == TutorialStep.VisitBlacksmithShop)
                        CompleteBlacksmithStep();
                    break;
                case DialogAction.OpenPlayerProfile:
                    OpenPlayerProfileUI();
                    break;
                case DialogAction.CompleteTutorial:
                    CompleteTutorial();
                    break;
            }
        }

        private void OpenPlayerProfileUI()
        {
            UIProfileManager mgr = FindFirstObjectByType<UIProfileManager>(FindObjectsInactive.Include);
            if (mgr != null)
            {
                mgr.OpenCharacterPanel();
                return;
            }
            UIProfilePanel panel = FindFirstObjectByType<UIProfilePanel>(FindObjectsInactive.Include);
            panel?.OpenPanel();
        }

        private void CloseOwnDialogueIfOpen()
        {
            if (_ownDialogueOpen && DialogueManager.Instance != null)
            {
                DialogueManager.Instance.Close();
            }
            _ownDialogueOpen = false;
        }

        private void HideAllVisuals()
        {
            CloseOwnDialogueIfOpen();
            _hud?.HideAll();
            _waypointArrow?.ClearTarget();
            MinimapController.Instance?.ClearTutorialHighlight();
        }

        // ── Tìm Mục tiêu Thế giới Thực ───────────────────────────────────────────

        private void PointArrowToPortalOrExit(string keywordLower)
        {
            AutoPortalTrigger[] portals = FindObjectsByType<AutoPortalTrigger>(FindObjectsSortMode.None);
            foreach (var p in portals)
            {
                if (p.gameObject.name.ToLowerInvariant().Contains(keywordLower))
                {
                    _waypointArrow?.SetTarget(p.transform);
                    return;
                }
            }
            _waypointArrow?.ClearTarget();
        }

        private void PointArrowToFirstPortalInScene()
        {
            AutoPortalTrigger portal = FindFirstObjectByType<AutoPortalTrigger>();
            if (portal != null)
                _waypointArrow?.SetTarget(portal.transform);
            else
                _waypointArrow?.ClearTarget();
        }

        private EnemySpawner FindNearestValidEnemySpawner(out float minDistance)
        {
            minDistance = float.MaxValue;
            Collider2D boundary = MapBoundaryManager.Current != null
                ? MapBoundaryManager.Current.BoundaryCollider
                : null;

            EnemySpawner[] spawners = FindObjectsByType<EnemySpawner>(FindObjectsSortMode.None);
            EnemySpawner best       = null;
            float bestDistSq        = float.MaxValue;
            Vector2 refPos          = _playerTransform != null ? (Vector2)_playerTransform.position : Vector2.zero;

            foreach (var sp in spawners)
            {
                if (!MinimapController.IsMonsterSpawner(sp))
                    continue;
                if (boundary != null && !boundary.OverlapPoint(sp.transform.position))
                    continue;

                string goLower     = sp.gameObject.name.ToLowerInvariant();
                string prefabLower = sp.enemyPrefab.name.ToLowerInvariant();
                if (goLower.Contains("boss") || prefabLower.Contains("boss"))
                    continue;

                float d2 = ((Vector2)sp.transform.position - refPos).sqrMagnitude;
                if (d2 < bestDistSq)
                {
                    bestDistSq = d2;
                    best = sp;
                }
            }

            if (best != null)
                minDistance = Mathf.Sqrt(bestDistSq);

            return best;
        }

        private bool IsPlayerNearValidMonsterZone()
        {
            if (_playerTransform == null) return false;
            FindNearestValidEnemySpawner(out float minDist);
            return minDist <= MONSTER_ZONE_ARRIVE_DIST;
        }

        private void PointArrowToNearestValidEnemySpawner()
        {
            EnemySpawner best = FindNearestValidEnemySpawner(out _);
            if (best != null)
                _waypointArrow?.SetTarget(best.transform);
            else
                _waypointArrow?.ClearTarget();
        }

        private Transform FindLocalMonsterTeleportNpc()
        {
            NPCTeleportInteraction[] npcs = FindObjectsByType<NPCTeleportInteraction>(FindObjectsSortMode.None);
            Transform fallback = null;

            foreach (var npc in npcs)
            {
                NPCData data = npc.GetNPCData();
                string goLower = npc.gameObject.name.ToLowerInvariant();
                bool isMapTele = (data != null && (data.npcType == NPCType.TeleportMap || !string.IsNullOrEmpty(data.targetSceneName)))
                                 || goLower.Contains("mage");
                if (isMapTele) continue;

                if (!goLower.Contains("goback") && !goLower.Contains("back"))
                    return npc.transform;

                if (fallback == null) fallback = npc.transform;
            }
            return fallback;
        }

        private Transform FindMapTransferNpc()
        {
            NPCTeleportInteraction[] npcs = FindObjectsByType<NPCTeleportInteraction>(FindObjectsSortMode.None);
            foreach (var npc in npcs)
            {
                NPCData data = npc.GetNPCData();
                bool isMapTele = (data != null && (data.npcType == NPCType.TeleportMap || !string.IsNullOrEmpty(data.targetSceneName)))
                                 || npc.gameObject.name.ToLowerInvariant().Contains("mage");
                if (isMapTele)
                    return npc.transform;
            }
            return null;
        }

        // ── Kiểm tra điều kiện & Singleton Binding ───────────────────────────────

        private bool HasAnyAcceptedQuest()
        {
            return HasQuestMatchingState(s =>
                s == QuestState.InProgress ||
                s == QuestState.Completed ||
                s == QuestState.Claimed);
        }

        private bool HasAnyAvailableQuest()
        {
            return HasQuestMatchingState(s => s == QuestState.Available);
        }

        private bool HasQuestMatchingState(Func<QuestState, bool> predicate)
        {
            if (QuestManager.Instance == null || predicate == null) return false;
            List<QuestSaveEntry> states = QuestManager.Instance.GetSaveData();
            if (states == null) return false;

            foreach (var s in states)
            {
                if (predicate(s.state))
                    return true;
            }
            return false;
        }

        private bool IsAnyGameModalOpen()
        {
            if (_ownDialogueOpen || _otherNpcDialogueOpen) return true;
            if (MinimapController.Instance != null && MinimapController.Instance.IsFullMapOpen) return true;
            if (QuestBoardUI.Instance != null && QuestBoardUI.Instance.IsOpen) return true;
            if (IsShopOpen()) return true;
            if (IsProfilePanelOpen()) return true;
            if (FindFirstObjectByType<UI_InventoryPanel>(FindObjectsInactive.Exclude) != null) return true;
            return false;
        }

        private bool IsProfilePanelOpen()
        {
            UIProfilePanel panel = FindFirstObjectByType<UIProfilePanel>(FindObjectsInactive.Include);
            return panel != null && panel.gameObject.activeInHierarchy && panel.IsOpen;
        }

        private bool IsShopOpen()
        {
            if (ShopUI.Instance != null && ShopUI.Instance.shopPanel != null && ShopUI.Instance.shopPanel.activeInHierarchy)
                return true;
            return FindFirstObjectByType<ShopPanelController>(FindObjectsInactive.Exclude) != null;
        }

        private bool IsSceneTransitioning()
        {
            if (SceneTransitionManager.Instance != null && SceneTransitionManager.Instance.IsTransitioning)
                return true;
            if (SceneLoader.Instance != null && SceneLoader.Instance.IsTransitioning)
                return true;
            return false;
        }

        private static bool IsActiveGameplayScene(string sceneName)
        {
            if (string.IsNullOrEmpty(sceneName)) return false;
            return sceneName != "MainMenu" && sceneName != "Story";
        }

        private void BindSingletonEvents()
        {
            if (_boundQuestMgr != QuestManager.Instance)
            {
                if (_boundQuestMgr != null)
                    _boundQuestMgr.OnQuestStateChanged -= HandleQuestStateChanged;
                _boundQuestMgr = QuestManager.Instance;
                if (_boundQuestMgr != null)
                    _boundQuestMgr.OnQuestStateChanged += HandleQuestStateChanged;
            }

            if (_boundDialogueMgr != DialogueManager.Instance)
            {
                if (_boundDialogueMgr != null)
                {
                    _boundDialogueMgr.OnDialogueOpened -= HandleDialogueOpened;
                    _boundDialogueMgr.OnDialogueClosed -= HandleDialogueClosed;
                }
                _boundDialogueMgr = DialogueManager.Instance;
                if (_boundDialogueMgr != null)
                {
                    _boundDialogueMgr.OnDialogueOpened += HandleDialogueOpened;
                    _boundDialogueMgr.OnDialogueClosed += HandleDialogueClosed;
                }
            }

            if (_boundEquipMgr != EquipmentManager.Instance)
            {
                if (_boundEquipMgr != null)
                    _boundEquipMgr.OnEquipmentChanged -= HandleEquipmentChanged;
                _boundEquipMgr = EquipmentManager.Instance;
                if (_boundEquipMgr != null)
                    _boundEquipMgr.OnEquipmentChanged += HandleEquipmentChanged;
            }
        }

        private void UnbindSingletonEvents()
        {
            if (_boundQuestMgr != null)
                _boundQuestMgr.OnQuestStateChanged -= HandleQuestStateChanged;
            if (_boundDialogueMgr != null)
            {
                _boundDialogueMgr.OnDialogueOpened -= HandleDialogueOpened;
                _boundDialogueMgr.OnDialogueClosed -= HandleDialogueClosed;
            }
            if (_boundEquipMgr != null)
                _boundEquipMgr.OnEquipmentChanged -= HandleEquipmentChanged;

            _boundQuestMgr    = null;
            _boundDialogueMgr = null;
            _boundEquipMgr    = null;
        }

        private void HandleDialogueOpened()
        {
            if (_openingOwnDialogue)
            {
                _ownDialogueOpen      = true;
                _otherNpcDialogueOpen = false;
            }
            else
            {
                _ownDialogueOpen      = false;
                _otherNpcDialogueOpen = true;
            }
        }

        private void HandleDialogueClosed()
        {
            bool wasOwnDialogue = _ownDialogueOpen;
            _ownDialogueOpen      = false;
            _otherNpcDialogueOpen = false;

            if (wasOwnDialogue && !_completed && _currentStep == TutorialStep.ExplainTeleportNPCs && _nearMageInStep7)
            {
                CompleteTutorial();
            }
        }
    }
}
