using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering.Universal;
using TMPro;

namespace RPG.UI.Minimap
{
    /// <summary>
    /// Quản lý Minimap góc trên-phải (chỉ hoạt động ở 2 map chính: MainHome và Desert_Map2).
    /// Camera Minimap luôn bám theo tọa độ Player để Player luôn nằm ở chính giữa Minimap.
    /// Hiển thị các điểm mốc (Guild Hall, Nhà Thợ Rèn, Bãi Quái, Boss, NPC Chuyển Map) và hỗ trợ mở to bản đồ.
    /// </summary>
    public class MinimapController : MonoBehaviour
    {
        public static MinimapController Instance { get; private set; }

        public static event Action OnFullMapOpened;
        public static event Action OnFullMapClosed;

        public const string SCENE_MAP_1 = "MainHome";
        public const string SCENE_MAP_2 = "Desert_Map2";

        [Header("UI Tham chiếu")]
        [SerializeField] private RectTransform minimapRoot;
        [SerializeField] private RectTransform viewportRect;
        [SerializeField] private RawImage      minimapRawImage;
        [SerializeField] private RectTransform markerContainer;
        [SerializeField] private RectTransform playerArrowRect;
        [SerializeField] private Image         playerArrowImage;
        [SerializeField] private TMP_Text      areaNameText;
        [SerializeField] private Image         pulseBorderImage;
        [SerializeField] private Button        expandButton;
        [SerializeField] private Button        zoomInButton;
        [SerializeField] private Button        zoomOutButton;
        [SerializeField] private FullMapPanelUI fullMapPanel;

        [Header("Cấu hình Camera Minimap")]
        [SerializeField] private float defaultOrthoSize = 20f;
        [SerializeField] private float minOrthoSize     = 12f;
        [SerializeField] private float maxOrthoSize     = 36f;
        [SerializeField] private float zoomStep         = 4f;
        [SerializeField] private int   renderTexSize    = 256;
        [SerializeField] private Color cameraBgColor    = new Color(0.06f, 0.09f, 0.16f, 1f);

        private Camera          _minimapCamera;
        private RenderTexture   _renderTexture;
        private Transform       _playerTransform;
        private PlayerMove      _playerMove;
        private Vector3         _lastPlayerWorldPos;
        private float           _currentFacingAngleDeg = 180f;
        private float           _currentOrthoSize;
        private bool            _pulseFrameActive;

        private string             _highlightMarkerID = "";
        private MinimapMarkerType? _highlightMarkerType;

        private struct MarkerIconEntry
        {
            public RectTransform Rect;
            public Image         Icon;
            public Image         HighlightRing;
            public RectTransform EdgeArrow;
        }

        private readonly Dictionary<MinimapMarker, MarkerIconEntry> _markerIcons = new();

        public bool IsFullMapOpen => fullMapPanel != null && fullMapPanel.IsOpen;
        public Camera MinimapCamera => _minimapCamera;
        public string HighlightMarkerID => _highlightMarkerID;
        public MinimapMarkerType? HighlightMarkerType => _highlightMarkerType;

        /// <summary>Kiểm tra scene có thuộc 2 map chính được phép hiển thị Minimap hay không.</summary>
        public static bool IsSupportedScene(string sceneName)
        {
            return sceneName == SCENE_MAP_1 || sceneName == SCENE_MAP_2;
        }

        /// <summary>Tên tiếng Việt thân thiện của 2 map chính.</summary>
        public static string GetMapDisplayName(string sceneName)
        {
            if (sceneName == SCENE_MAP_1) return "Làng Tân Thủ";
            if (sceneName == SCENE_MAP_2) return "Sa Mạc";
            return sceneName;
        }

        /// <summary>Gán đầy đủ tham chiếu UI khi khởi tạo bằng Script/Builder.</summary>
        public void BindUIReferences(
            RectTransform root,
            RectTransform viewport,
            RawImage rawImage,
            RectTransform markersParent,
            RectTransform playerArrow,
            Image playerImg,
            TMP_Text areaLabel,
            Image frameHighlight,
            Button expandBtn,
            Button zoomInBtn,
            Button zoomOutBtn,
            FullMapPanelUI fullMap)
        {
            minimapRoot      = root;
            viewportRect     = viewport;
            minimapRawImage  = rawImage;
            markerContainer  = markersParent;
            playerArrowRect  = playerArrow;
            playerArrowImage = playerImg;
            areaNameText     = areaLabel;
            pulseBorderImage = frameHighlight;
            expandButton     = expandBtn;
            zoomInButton     = zoomInBtn;
            zoomOutButton    = zoomOutBtn;
            fullMapPanel     = fullMap;
        }

        private void Awake()
        {
            string sceneName = SceneManager.GetActiveScene().name;
            if (!IsSupportedScene(sceneName))
            {
                gameObject.SetActive(false);
                return;
            }

            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            _currentOrthoSize = Mathf.Clamp(defaultOrthoSize, minOrthoSize, maxOrthoSize);
        }

        private void Start()
        {
            if (!IsSupportedScene(SceneManager.GetActiveScene().name))
            {
                gameObject.SetActive(false);
                return;
            }

            SetupButtons();
            ApplyPreferredMinimapLayoutSize();
            SetupPlayerArrowVisual();
            SetupCameraAndRenderTexture();
            DiscoverSceneMarkersIfNeeded();
            UpdateAreaTitle();
            ResolvePlayer();

            if (_playerTransform != null)
            {
                _lastPlayerWorldPos = _playerTransform.position;
                SyncCameraToPlayerCenter();
            }

            if (fullMapPanel != null)
            {
                fullMapPanel.Initialize(this);
            }
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;

            ClearMarkerIcons();

            if (_minimapCamera != null)
            {
                _minimapCamera.targetTexture = null;
                Destroy(_minimapCamera.gameObject);
                _minimapCamera = null;
            }

            if (_renderTexture != null)
            {
                _renderTexture.Release();
                Destroy(_renderTexture);
                _renderTexture = null;
            }
        }

        private void LateUpdate()
        {
            if (_playerTransform == null)
            {
                ResolvePlayer();
            }

            if (_minimapCamera != null)
            {
                // Tắt camera minimap nhỏ khi Full Map đang mở để tiết kiệm GPU
                bool shouldCamRender = !IsFullMapOpen;
                if (_minimapCamera.enabled != shouldCamRender)
                    _minimapCamera.enabled = shouldCamRender;
            }

            if (_playerTransform == null) return;

            // Player LUÔN nằm ở chính giữa Minimap
            SyncCameraToPlayerCenter();
            UpdatePlayerArrowRotation();
            UpdateMarkerOverlays();
            UpdateMinimapFramePulse();
        }

        // ── Public API cho Tutorial & UI ─────────────────────────────────────────

        /// <summary>Mở bản đồ toàn cảnh khi bấm vào Minimap.</summary>
        public void OpenFullMap()
        {
            if (fullMapPanel == null) return;
            fullMapPanel.Open();
            OnFullMapOpened?.Invoke();
        }

        /// <summary>Đóng bản đồ toàn cảnh.</summary>
        public void CloseFullMap()
        {
            if (fullMapPanel == null) return;
            fullMapPanel.Close();
            OnFullMapClosed?.Invoke();
        }

        public void ToggleFullMap()
        {
            if (IsFullMapOpen) CloseFullMap();
            else OpenFullMap();
        }

        public void ZoomIn()
        {
            _currentOrthoSize = Mathf.Clamp(_currentOrthoSize - zoomStep, minOrthoSize, maxOrthoSize);
            if (_minimapCamera != null) _minimapCamera.orthographicSize = _currentOrthoSize;
        }

        public void ZoomOut()
        {
            _currentOrthoSize = Mathf.Clamp(_currentOrthoSize + zoomStep, minOrthoSize, maxOrthoSize);
            if (_minimapCamera != null) _minimapCamera.orthographicSize = _currentOrthoSize;
        }

        /// <summary>Nhấp nháy đánh dấu một điểm mốc đang là mục tiêu Tutorial trên Minimap.</summary>
        public void SetTutorialHighlight(string markerID, MinimapMarkerType? fallbackType = null)
        {
            _highlightMarkerID   = markerID ?? "";
            _highlightMarkerType = fallbackType;
        }

        public void ClearTutorialHighlight()
        {
            _highlightMarkerID   = "";
            _highlightMarkerType = null;
            _pulseFrameActive    = false;
            if (pulseBorderImage != null) pulseBorderImage.enabled = false;
        }

        /// <summary>Làm sáng viền Minimap khi Tutorial kêu người chơi bấm mở to Minimap.</summary>
        public void SetMinimapFramePulse(bool active)
        {
            _pulseFrameActive = active;
            if (pulseBorderImage != null) pulseBorderImage.enabled = active;
        }

        public bool IsMarkerHighlighted(MinimapMarker marker)
        {
            if (marker == null) return false;
            if (!string.IsNullOrEmpty(_highlightMarkerID) &&
                string.Equals(marker.MarkerID, _highlightMarkerID, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
            return _highlightMarkerType.HasValue && marker.MarkerType == _highlightMarkerType.Value;
        }

        /// <summary>
        /// Chiếu tọa độ thế giới về tọa độ UI cục bộ trên một khung hình chữ nhật tâm (0,0).
        /// Dùng chung cho cả Minimap góc trên-phải (kẹp viền) và Bản đồ mở rộng.
        /// </summary>
        public static Vector2 ProjectWorldToMapLocal(
            Vector2 worldPos,
            Vector2 mapCenterWorld,
            float halfWorldW,
            float halfWorldH,
            Rect uiRect,
            bool clampToEdge,
            float edgePadding,
            out bool isClamped,
            out Vector2 clampedDirection)
        {
            isClamped = false;
            float normX = halfWorldW > 0.001f ? (worldPos.x - mapCenterWorld.x) / halfWorldW : 0f;
            float normY = halfWorldH > 0.001f ? (worldPos.y - mapCenterWorld.y) / halfWorldH : 0f;

            float halfUiW = uiRect.width  * 0.5f;
            float halfUiH = uiRect.height * 0.5f;
            Vector2 rawLocal = new Vector2(normX * halfUiW, normY * halfUiH);
            clampedDirection = rawLocal.sqrMagnitude > 0.0001f ? rawLocal.normalized : Vector2.up;

            if (!clampToEdge)
                return rawLocal;

            float maxX = Mathf.Max(4f, halfUiW - edgePadding);
            float maxY = Mathf.Max(4f, halfUiH - edgePadding);

            if (Mathf.Abs(rawLocal.x) > maxX || Mathf.Abs(rawLocal.y) > maxY)
            {
                isClamped = true;
                float scaleX = Mathf.Abs(rawLocal.x) > 0.0001f ? maxX / Mathf.Abs(rawLocal.x) : float.MaxValue;
                float scaleY = Mathf.Abs(rawLocal.y) > 0.0001f ? maxY / Mathf.Abs(rawLocal.y) : float.MaxValue;
                float scale  = Mathf.Min(scaleX, scaleY);
                rawLocal *= scale;
            }

            return rawLocal;
        }

        /// <summary>Tạo layer mask sạch chỉ render địa hình/nhà cửa, bỏ qua Player, Enemy, Item, UI, Minimap.</summary>
        public static int BuildTerrainCullingMask()
        {
            int mask = ~0;
            ExcludeLayer(ref mask, "Player");
            ExcludeLayer(ref mask, "Enemy");
            ExcludeLayer(ref mask, "Item");
            ExcludeLayer(ref mask, "UI");
            ExcludeLayer(ref mask, "Minimap");
            return mask;
        }

        private static void ExcludeLayer(ref int mask, string layerName)
        {
            int idx = LayerMask.NameToLayer(layerName);
            if (idx >= 0) mask &= ~(1 << idx);
        }

        // ── Khởi tạo nội bộ ──────────────────────────────────────────────────────

        private void SetupButtons()
        {
            if (expandButton != null)
            {
                expandButton.onClick.RemoveListener(OpenFullMap);
                expandButton.onClick.AddListener(OpenFullMap);
            }
            if (zoomInButton != null)
            {
                zoomInButton.onClick.RemoveListener(ZoomIn);
                zoomInButton.onClick.AddListener(ZoomIn);
            }
            if (zoomOutButton != null)
            {
                zoomOutButton.onClick.RemoveListener(ZoomOut);
                zoomOutButton.onClick.AddListener(ZoomOut);
            }
        }

        private void ApplyPreferredMinimapLayoutSize()
        {
            Transform miniFrameTf = transform.Find("MinimapFrame");
            if (miniFrameTf is RectTransform miniRT && miniRT.sizeDelta.x < 250f)
            {
                miniRT.anchoredPosition = new Vector2(-24f, -18f);
                miniRT.sizeDelta        = new Vector2(272f, 310f);

                if (viewportRect != null)
                {
                    viewportRect.anchoredPosition = new Vector2(0f, -9f);
                    viewportRect.sizeDelta        = new Vector2(254f, 254f);

                    Transform badgeTf = viewportRect.Find("ExpandHintBadge");
                    if (badgeTf is RectTransform badgeRT)
                    {
                        badgeRT.anchoredPosition = new Vector2(-5f, 5f);
                        badgeRT.sizeDelta        = new Vector2(78f, 24f);
                        TMP_Text badgeTxt = badgeRT.GetComponentInChildren<TMP_Text>();
                        if (badgeTxt != null) badgeTxt.fontSize = 14f;
                    }
                }

                if (playerArrowRect != null)
                    playerArrowRect.sizeDelta = new Vector2(28f, 28f);

                Transform barTf = miniRT.Find("AreaLabelBar");
                if (barTf is RectTransform barRT)
                {
                    barRT.anchoredPosition = new Vector2(0f, 5f);
                    barRT.sizeDelta        = new Vector2(-12f, 36f);
                }
                if (areaNameText != null)
                    areaNameText.fontSize = 17f;

                if (zoomInButton != null && zoomInButton.transform is RectTransform ziRT)
                {
                    ziRT.anchoredPosition = new Vector2(-8f, -12f);
                    ziRT.sizeDelta        = new Vector2(36f, 36f);
                }
                if (zoomOutButton != null && zoomOutButton.transform is RectTransform zoRT)
                {
                    zoRT.anchoredPosition = new Vector2(-8f, -56f);
                    zoRT.sizeDelta        = new Vector2(36f, 36f);
                }
            }
        }

        private void SetupPlayerArrowVisual()
        {
            if (playerArrowRect == null) return;
            playerArrowRect.anchorMin        = new Vector2(0.5f, 0.5f);
            playerArrowRect.anchorMax        = new Vector2(0.5f, 0.5f);
            playerArrowRect.pivot            = new Vector2(0.5f, 0.5f);
            playerArrowRect.anchoredPosition = Vector2.zero;
            playerArrowRect.SetAsLastSibling();

            if (playerArrowImage != null)
            {
                if (playerArrowImage.sprite == null)
                    playerArrowImage.sprite = MinimapIconSprites.GetPlayerArrow();
                playerArrowImage.color          = new Color(0.25f, 0.96f, 1.00f, 1f);
                playerArrowImage.preserveAspect = true;
                playerArrowImage.raycastTarget  = false;
            }
        }

        private void SetupCameraAndRenderTexture()
        {
            int texSize = Mathf.Clamp(renderTexSize, 128, 512);
            _renderTexture = new RenderTexture(texSize, texSize, 16, RenderTextureFormat.ARGB32)
            {
                name       = "RT_Minimap",
                filterMode = FilterMode.Bilinear,
                useMipMap  = false
            };
            _renderTexture.Create();

            // Tạo Camera ở Scene Root (KHÔNG đặt làm con của Canvas có scale nhỏ)
            GameObject camObj = new GameObject("MinimapCamera_Runtime");
            _minimapCamera                  = camObj.AddComponent<Camera>();
            _minimapCamera.orthographic     = true;
            _minimapCamera.orthographicSize = _currentOrthoSize;
            _minimapCamera.aspect           = 1f;
            _minimapCamera.nearClipPlane    = 0.1f;
            _minimapCamera.farClipPlane     = 50f;
            _minimapCamera.depth            = -2;
            _minimapCamera.clearFlags       = CameraClearFlags.SolidColor;
            _minimapCamera.backgroundColor  = cameraBgColor;
            _minimapCamera.cullingMask      = BuildTerrainCullingMask();
            _minimapCamera.targetTexture    = _renderTexture;
            _minimapCamera.allowMSAA        = false;
            _minimapCamera.allowHDR         = false;
            _minimapCamera.useOcclusionCulling = false;

            // Tắt xử lý hậu kỳ & bóng đổ trên Camera Minimap để nhẹ tối đa cho Mobile
            var urpData = camObj.AddComponent<UniversalAdditionalCameraData>();
            urpData.renderPostProcessing = false;
            urpData.renderShadows        = false;
            urpData.antialiasing         = AntialiasingMode.None;
            urpData.requiresDepthOption  = CameraOverrideOption.Off;
            urpData.requiresColorOption  = CameraOverrideOption.Off;

            if (minimapRawImage != null)
            {
                minimapRawImage.texture = _renderTexture;
                minimapRawImage.color   = Color.white;
            }
        }

        private void UpdateAreaTitle()
        {
            if (areaNameText != null)
            {
                areaNameText.text = GetMapDisplayName(SceneManager.GetActiveScene().name);
            }
        }

        private void ResolvePlayer()
        {
            PlayerStats stats = FindFirstObjectByType<PlayerStats>();
            if (stats != null)
            {
                _playerTransform = stats.transform;
                _playerMove      = stats.GetComponent<PlayerMove>();
                return;
            }

            GameObject playerGO = GameObject.FindWithTag("Player");
            if (playerGO != null)
            {
                _playerTransform = playerGO.transform;
                _playerMove      = playerGO.GetComponent<PlayerMove>();
            }
        }

        private void SyncCameraToPlayerCenter()
        {
            if (_minimapCamera == null || _playerTransform == null) return;
            Vector3 p = _playerTransform.position;
            _minimapCamera.transform.position = new Vector3(p.x, p.y, -10f);
            _minimapCamera.orthographicSize   = _currentOrthoSize;
        }

        private void UpdatePlayerArrowRotation()
        {
            if (playerArrowRect == null || _playerTransform == null) return;

            Vector2 dir = _playerMove != null ? _playerMove.MoveInput : Vector2.zero;
            if (dir.sqrMagnitude < 0.01f)
            {
                Vector3 delta = _playerTransform.position - _lastPlayerWorldPos;
                if (delta.sqrMagnitude > 0.0001f)
                    dir = new Vector2(delta.x, delta.y);
            }
            _lastPlayerWorldPos = _playerTransform.position;

            if (dir.sqrMagnitude > 0.01f)
            {
                _currentFacingAngleDeg = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg - 90f;
            }

            playerArrowRect.localRotation = Quaternion.Euler(0f, 0f, _currentFacingAngleDeg);
        }

        // ── Auto-Discovery cho MainHome & Desert_Map2 ────────────────────────────

        /// <summary>Kiểm tra spawner thực sự sinh quái (prefab được gán phải có component EnemyStats).</summary>
        public static bool IsMonsterSpawner(EnemySpawner spawner)
        {
            if (spawner == null || spawner.enemyPrefab == null) return false;
            return spawner.enemyPrefab.GetComponentInChildren<EnemyStats>(true) != null;
        }

        /// <summary>
        /// Tự động gắn MinimapMarker cho các công trình/NPC/bãi quái/Boss hợp lệ trong Map nếu Scene chưa gắn tay.
        /// </summary>
        public void DiscoverSceneMarkersIfNeeded()
        {
            string sceneName = SceneManager.GetActiveScene().name;
            if (!IsSupportedScene(sceneName)) return;

            // Dọn các MinimapMarker gắn nhầm trên spawner không chứa EnemyStats (vd: NPC_Spawner)
            foreach (var sp in FindObjectsByType<EnemySpawner>(FindObjectsSortMode.None))
            {
                MinimapMarker existing = sp.GetComponent<MinimapMarker>();
                if (existing != null && !IsMonsterSpawner(sp))
                    Destroy(existing);
            }

            // Nâng cấp markerID cũ "teleport_local" nếu scene chưa chạy lại Editor Setup
            foreach (var npc in FindObjectsByType<NPCTeleportInteraction>(FindObjectsSortMode.None))
            {
                MinimapMarker existing = npc.GetComponent<MinimapMarker>();
                if (existing != null && existing.MarkerID == "teleport_local")
                {
                    bool isGoBack = npc.gameObject.name.ToLowerInvariant().Contains("goback") ||
                                    npc.gameObject.name.ToLowerInvariant().Contains("back");
                    existing.Configure(
                        MinimapMarkerType.TeleportLocalNPC,
                        isGoBack ? "Người Lính (Về Làng)" : "Người Lính (Ra Bãi Quái)",
                        isGoBack ? "teleport_goback" : "teleport_to_monster",
                        true,
                        !isGoBack,
                        21f
                    );
                }
            }

            Collider2D boundary = MapBoundaryManager.Current != null ? MapBoundaryManager.Current.BoundaryCollider : null;
            PopulateSceneMarkers(sceneName, boundary, false, null);
        }

        /// <summary>
        /// Quét và gắn MinimapMarker cho Scene chính (dùng chung cho cả Runtime và Editor Setup).
        /// </summary>
        public static void PopulateSceneMarkers(
            string sceneName,
            Collider2D boundary,
            bool useBoundsFallback,
            Action<GameObject> onMarkerAdded)
        {
            if (!IsSupportedScene(sceneName)) return;

            // 1. Các cổng vào phòng (Guild Hall, Nhà Thợ Rèn, Phòng Chuyển Chức)
            AutoPortalTrigger[] portals = FindObjectsByType<AutoPortalTrigger>(FindObjectsSortMode.None);
            foreach (var portal in portals)
            {
                if (portal.GetComponent<MinimapMarker>() != null) continue;
                string nameLower = portal.gameObject.name.ToLowerInvariant();
                if (nameLower.Contains("guild"))
                {
                    AddAutoMarker(portal.gameObject, MinimapMarkerType.GuildHall, "Guild Hall", "guild_hall", true, true, 26f, onMarkerAdded);
                }
                else if (nameLower.Contains("blacksmith"))
                {
                    AddAutoMarker(portal.gameObject, MinimapMarkerType.Blacksmith, "Nhà Thợ Rèn", "blacksmith", true, true, 26f, onMarkerAdded);
                }
                else if (nameLower.Contains("up_class") || nameLower.Contains("chuyen"))
                {
                    AddAutoMarker(portal.gameObject, MinimapMarkerType.ClassAdvancement, "Phòng Chuyển Chức", "class_advancement", true, true, 26f, onMarkerAdded);
                }
            }

            // 2. Bảng Nhiệm Vụ thị trấn
            QuestGiverNPC[] questBoards = FindObjectsByType<QuestGiverNPC>(FindObjectsSortMode.None);
            foreach (var qb in questBoards)
            {
                if (qb.GetComponent<MinimapMarker>() != null) continue;
                AddAutoMarker(qb.gameObject, MinimapMarkerType.QuestBoard, "Bảng Nhiệm Vụ", "quest_board", true, true, 22f, onMarkerAdded);
            }

            // 3. NPC Chuyển Map & NPC Dịch chuyển nội bộ
            NPCTeleportInteraction[] teleNpcs = FindObjectsByType<NPCTeleportInteraction>(FindObjectsSortMode.None);
            foreach (var npc in teleNpcs)
            {
                if (npc.GetComponent<MinimapMarker>() != null) continue;
                NPCData data = npc.GetNPCData();
                string goLower = npc.gameObject.name.ToLowerInvariant();
                bool isMapTele = (data != null && (data.npcType == NPCType.TeleportMap || !string.IsNullOrEmpty(data.targetSceneName)))
                                 || goLower.Contains("mage");

                if (isMapTele)
                {
                    string lbl = sceneName == SCENE_MAP_1 ? "Mây rinh (Qua Map 2)" : "Mây rinh (Về Làng)";
                    AddAutoMarker(npc.gameObject, MinimapMarkerType.TeleportMapNPC, lbl, "teleport_map", true, true, 26f, onMarkerAdded);
                }
                else
                {
                    bool isGoBack = goLower.Contains("goback") || goLower.Contains("back");
                    string id  = isGoBack ? "teleport_goback" : "teleport_to_monster";
                    string lbl = isGoBack ? "Người Lính (Về Làng)" : "Người Lính (Ra Bãi Quái)";
                    AddAutoMarker(npc.gameObject, MinimapMarkerType.TeleportLocalNPC, lbl, id, true, !isGoBack, 21f, onMarkerAdded);
                }
            }

            // 4. Bãi Quái & Boss: CHỈ nhận spawner chứa EnemyStats trên enemyPrefab và nằm trong Boundary hợp lệ
            var labeledEnemyClusters = new List<Vector2>();
            EnemySpawner[] spawners = FindObjectsByType<EnemySpawner>(FindObjectsSortMode.None);
            foreach (var sp in spawners)
            {
                if (sp.GetComponent<MinimapMarker>() != null) continue;
                if (!IsMonsterSpawner(sp)) continue;
                if (!IsInsideBoundary(boundary, sp.transform.position, useBoundsFallback)) continue;

                string goLower     = sp.gameObject.name.ToLowerInvariant();
                string prefabLower = sp.enemyPrefab.name.ToLowerInvariant();
                bool isBoss        = goLower.Contains("boss") || prefabLower.Contains("boss");

                if (isBoss)
                {
                    string bossName = sceneName == SCENE_MAP_1 ? "Boss Ma Cây" : "Boss Vampire";
                    AddAutoMarker(sp.gameObject, MinimapMarkerType.Boss, bossName, "boss", true, true, 28f, onMarkerAdded);
                }
                else
                {
                    Vector2 pos2 = sp.transform.position;
                    bool tooCloseToLabeled = false;
                    foreach (var c in labeledEnemyClusters)
                    {
                        if (Vector2.Distance(pos2, c) < 15f) { tooCloseToLabeled = true; break; }
                    }

                    bool showLabel = !tooCloseToLabeled;
                    if (showLabel) labeledEnemyClusters.Add(pos2);

                    AddAutoMarker(sp.gameObject, MinimapMarkerType.EnemyZone, "Bãi Quái", "monster_zone", showLabel, showLabel, 16f, onMarkerAdded);
                }
            }
        }

        private static bool IsInsideBoundary(Collider2D boundary, Vector3 pos, bool useBoundsFallback)
        {
            if (boundary == null) return true;
            if (boundary.OverlapPoint(pos)) return true;
            if (useBoundsFallback)
            {
                Bounds b = boundary.bounds;
                if (b.size.sqrMagnitude > 1f)
                    return pos.x >= b.min.x && pos.x <= b.max.x && pos.y >= b.min.y && pos.y <= b.max.y;
            }
            return false;
        }

        private static void AddAutoMarker(
            GameObject target,
            MinimapMarkerType type,
            string label,
            string id,
            bool showFullMapLabel,
            bool clampEdge,
            float size,
            Action<GameObject> onMarkerAdded)
        {
            var m = target.AddComponent<MinimapMarker>();
            m.Configure(type, label, id, showFullMapLabel, clampEdge, size);
            onMarkerAdded?.Invoke(target);
        }

        // ── Cập nhật UI Blips ────────────────────────────────────────────────────

        private void UpdateMarkerOverlays()
        {
            if (markerContainer == null || _playerTransform == null) return;

            var markers = MinimapMarker.ActiveMarkers;
            // Dọn các marker đã bị hủy hoặc disable
            var toRemove = new List<MinimapMarker>();
            foreach (var kv in _markerIcons)
            {
                if (kv.Key == null || !kv.Key.isActiveAndEnabled)
                    toRemove.Add(kv.Key);
            }
            foreach (var rem in toRemove)
            {
                if (_markerIcons.TryGetValue(rem, out var entry) && entry.Rect != null)
                    Destroy(entry.Rect.gameObject);
                _markerIcons.Remove(rem);
            }

            Rect rect = markerContainer.rect;
            Vector2 playerPos2D = _playerTransform.position;

            for (int i = 0; i < markers.Count; i++)
            {
                MinimapMarker marker = markers[i];
                if (marker == null) continue;

                if (!_markerIcons.TryGetValue(marker, out MarkerIconEntry entry))
                {
                    entry = CreateMarkerIconEntry(marker);
                    _markerIcons[marker] = entry;
                }

                bool highlighted = IsMarkerHighlighted(marker);
                bool clamp = marker.ClampToMinimapEdge || highlighted;

                Vector2 localPos = ProjectWorldToMapLocal(
                    marker.transform.position,
                    playerPos2D,
                    _currentOrthoSize,
                    _currentOrthoSize,
                    rect,
                    clamp,
                    11f,
                    out bool isClamped,
                    out Vector2 dir
                );

                // Nếu marker không clamp và vượt khỏi khung thì ẩn
                bool insideBox = Mathf.Abs(localPos.x) <= rect.width * 0.5f &&
                                 Mathf.Abs(localPos.y) <= rect.height * 0.5f;

                entry.Rect.gameObject.SetActive(insideBox || clamp);
                if (!entry.Rect.gameObject.activeSelf) continue;

                entry.Rect.anchoredPosition = localPos;
                float pulse = highlighted ? (1f + 0.28f * Mathf.Sin(Time.unscaledTime * 7f)) : 1f;
                entry.Rect.localScale = new Vector3(pulse, pulse, 1f);

                if (entry.HighlightRing != null)
                {
                    entry.HighlightRing.gameObject.SetActive(highlighted);
                    if (highlighted)
                    {
                        float ringAlpha = 0.55f + 0.45f * Mathf.Sin(Time.unscaledTime * 7f);
                        entry.HighlightRing.color = new Color(0.3f, 1f, 0.7f, ringAlpha);
                    }
                }

                if (entry.EdgeArrow != null)
                {
                    bool showEdge = isClamped && highlighted;
                    entry.EdgeArrow.gameObject.SetActive(showEdge);
                    if (showEdge)
                    {
                        float deg = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg - 90f;
                        entry.EdgeArrow.localRotation    = Quaternion.Euler(0f, 0f, deg);
                        entry.EdgeArrow.anchoredPosition = dir * 13f;
                    }
                }
            }

            if (playerArrowRect != null)
                playerArrowRect.SetAsLastSibling();
        }

        private void UpdateMinimapFramePulse()
        {
            if (pulseBorderImage == null) return;
            if (!_pulseFrameActive)
            {
                pulseBorderImage.enabled = false;
                return;
            }
            pulseBorderImage.enabled = true;
            float a = 0.45f + 0.55f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 5f));
            pulseBorderImage.color = new Color(1f, 0.88f, 0.25f, a);
        }

        private MarkerIconEntry CreateMarkerIconEntry(MinimapMarker marker)
        {
            GameObject go = new GameObject($"Blip_{marker.MarkerType}_{marker.name}", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(markerContainer, false);

            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot     = new Vector2(0.5f, 0.5f);
            float sz     = Mathf.Clamp(marker.IconSize, 12f, 34f);
            rt.sizeDelta = new Vector2(sz, sz);

            Image iconImg = go.GetComponent<Image>();
            iconImg.sprite         = marker.IconSprite;
            iconImg.color          = marker.IconColor;
            iconImg.preserveAspect = true;
            iconImg.raycastTarget  = false;

            // Vòng sáng highlight cho mục tiêu Tutorial
            GameObject ringGO = new GameObject("HighlightRing", typeof(RectTransform), typeof(Image));
            ringGO.transform.SetParent(rt, false);
            RectTransform ringRT = ringGO.GetComponent<RectTransform>();
            ringRT.anchorMin = new Vector2(0.5f, 0.5f);
            ringRT.anchorMax = new Vector2(0.5f, 0.5f);
            ringRT.sizeDelta = new Vector2(sz + 14f, sz + 14f);
            Image ringImg = ringGO.GetComponent<Image>();
            ringImg.sprite        = MinimapIconSprites.GetRing();
            ringImg.raycastTarget = false;
            ringGO.SetActive(false);

            // Mũi tên chỉ ra mép viền khi mục tiêu ở xa
            GameObject edgeGO = new GameObject("EdgeArrow", typeof(RectTransform), typeof(Image));
            edgeGO.transform.SetParent(rt, false);
            RectTransform edgeRT = edgeGO.GetComponent<RectTransform>();
            edgeRT.anchorMin = new Vector2(0.5f, 0.5f);
            edgeRT.anchorMax = new Vector2(0.5f, 0.5f);
            edgeRT.sizeDelta = new Vector2(14f, 14f);
            Image edgeImg = edgeGO.GetComponent<Image>();
            edgeImg.sprite        = MinimapIconSprites.GetEdgeArrow();
            edgeImg.raycastTarget = false;
            edgeGO.SetActive(false);

            return new MarkerIconEntry
            {
                Rect          = rt,
                Icon          = iconImg,
                HighlightRing = ringImg,
                EdgeArrow     = edgeRT
            };
        }

        private void ClearMarkerIcons()
        {
            foreach (var kv in _markerIcons)
            {
                if (kv.Value.Rect != null) Destroy(kv.Value.Rect.gameObject);
            }
            _markerIcons.Clear();
        }
    }
}

