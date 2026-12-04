using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering.Universal;
using TMPro;

namespace RPG.UI.Minimap
{
    /// <summary>
    /// Giao diện Bản đồ mở to (Expanded / Full Map) khi người chơi bấm vào Minimap góc trên-phải.
    /// Hiển thị toàn bộ bản đồ Map 1 hoặc Map 2, vị trí Player trực tiếp, và tất cả điểm mốc kèm nhãn tiếng Việt.
    /// </summary>
    public class FullMapPanelUI : MonoBehaviour
    {
        public static event Action OnHelpReplayRequested;

        [Header("UI Tham chiếu")]
        [SerializeField] private GameObject    panelRoot;
        [SerializeField] private TMP_Text      titleText;
        [SerializeField] private RawImage      mapRawImage;
        [SerializeField] private RectTransform markersContainer;
        [SerializeField] private Button        closeButton;
        [SerializeField] private Button        backdropButton;
        [SerializeField] private Button        replayGuideButton;
        [SerializeField] private TMP_FontAsset uiFont;

        private MinimapController _owner;
        private RenderTexture     _snapshotRT;
        private bool              _snapshotCaptured;
        private Vector2           _mapCenterWorld;
        private float             _halfWorldW;
        private float             _halfWorldH;

        private bool          _pausedTimeScale;
        private int           _savedParentSiblingIndex = -1;
        private Transform     _playerTransform;
        private PlayerMove    _playerMove;
        private RectTransform _playerPinRect;
        private Image         _playerPinArrow;
        private Image         _playerPulseRing;

        private struct FullPinEntry
        {
            public MinimapMarker Marker;
            public RectTransform Rect;
            public Image         Icon;
            public Image         HighlightRing;
        }

        private readonly List<FullPinEntry> _pins = new();

        public bool IsOpen => panelRoot != null && panelRoot.activeSelf;

        /// <summary>Gán tham chiếu UI khi dựng bằng Factory/Editor.</summary>
        public void BindUIReferences(
            GameObject root,
            TMP_Text title,
            RawImage mapImage,
            RectTransform markersParent,
            Button closeBtn,
            Button backdropBtn,
            Button guideBtn,
            TMP_FontAsset font)
        {
            panelRoot         = root;
            titleText         = title;
            mapRawImage       = mapImage;
            markersContainer  = markersParent;
            closeButton       = closeBtn;
            backdropButton    = backdropBtn;
            replayGuideButton = guideBtn;
            uiFont            = font;
        }

        public void Initialize(MinimapController owner)
        {
            _owner = owner;
            SetupButtons();
            EnsureLegendSprites();
            if (panelRoot != null) panelRoot.SetActive(false);
        }

        private void Awake()
        {
            SetupButtons();
            EnsureLegendSprites();
            if (panelRoot != null) panelRoot.SetActive(false);
        }

        private void EnsureLegendSprites()
        {
            Transform legendPanel = transform.Find("Window/LegendPanel");
            if (legendPanel == null) return;

            Sprite[] sprites =
            {
                MinimapIconSprites.GetPlayerArrow(),
                MinimapIconSprites.GetForType(MinimapMarkerType.GuildHall),
                MinimapIconSprites.GetForType(MinimapMarkerType.Blacksmith),
                MinimapIconSprites.GetForType(MinimapMarkerType.QuestBoard),
                MinimapIconSprites.GetForType(MinimapMarkerType.TeleportMapNPC),
                MinimapIconSprites.GetForType(MinimapMarkerType.TeleportLocalNPC),
                MinimapIconSprites.GetForType(MinimapMarkerType.ClassAdvancement),
                MinimapIconSprites.GetForType(MinimapMarkerType.EnemyZone),
                MinimapIconSprites.GetForType(MinimapMarkerType.Boss)
            };

            int rowIdx = 0;
            for (int i = 0; i < legendPanel.childCount && rowIdx < sprites.Length; i++)
            {
                Transform row = legendPanel.GetChild(i);
                if (row.name != "LegendRow") continue;

                Transform iconTf = row.Find("Icon");
                Image iconImg = iconTf != null ? iconTf.GetComponent<Image>() : null;
                if (iconImg != null && iconImg.sprite == null)
                    iconImg.sprite = sprites[rowIdx];

                rowIdx++;
            }
        }

        private void OnDestroy()
        {
            if (_pausedTimeScale)
            {
                Time.timeScale = 1f;
                _pausedTimeScale = false;
            }

            if (_snapshotRT != null)
            {
                _snapshotRT.Release();
                Destroy(_snapshotRT);
                _snapshotRT = null;
            }
        }

        private void Update()
        {
            if (!IsOpen) return;

            if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.M))
            {
                if (_owner != null) _owner.CloseFullMap();
                else Close();
                return;
            }

            UpdateLivePins();
        }

        public void Open()
        {
            if (panelRoot == null) return;

            if (transform.parent != null && transform.parent.name == "PF_MinimapHUD")
            {
                _savedParentSiblingIndex = transform.parent.GetSiblingIndex();
                transform.parent.SetAsLastSibling();
            }

            panelRoot.SetActive(true);
            transform.SetAsLastSibling();

            if (Time.timeScale > 0f)
            {
                Time.timeScale = 0f;
                _pausedTimeScale = true;
            }

            if (titleText != null)
            {
                string mapName = MinimapController.GetMapDisplayName(SceneManager.GetActiveScene().name);
                titleText.text = $"BẢN ĐỒ KHU VỰC — {mapName.ToUpperInvariant()}";
            }

            ComputeMapWorldBounds();
            if (!_snapshotCaptured)
            {
                StartCoroutine(CaptureFullMapSnapshotRoutine());
            }

            RebuildStaticPins();
            UpdateLivePins();
        }

        public void Close()
        {
            if (panelRoot != null) panelRoot.SetActive(false);

            if (transform.parent != null && transform.parent.name == "PF_MinimapHUD" && _savedParentSiblingIndex >= 0)
            {
                transform.parent.SetSiblingIndex(_savedParentSiblingIndex);
                _savedParentSiblingIndex = -1;
            }

            if (_pausedTimeScale)
            {
                Time.timeScale = 1f;
                _pausedTimeScale = false;
            }
        }

        private void SetupButtons()
        {
            if (closeButton != null)
            {
                closeButton.onClick.RemoveAllListeners();
                closeButton.onClick.AddListener(() =>
                {
                    if (_owner != null) _owner.CloseFullMap();
                    else Close();
                });
            }

            if (backdropButton != null)
            {
                backdropButton.onClick.RemoveAllListeners();
                backdropButton.onClick.AddListener(() =>
                {
                    if (_owner != null) _owner.CloseFullMap();
                    else Close();
                });
            }

            if (replayGuideButton != null)
            {
                replayGuideButton.onClick.RemoveAllListeners();
                replayGuideButton.onClick.AddListener(() =>
                {
                    if (_owner != null) _owner.CloseFullMap();
                    else Close();
                    OnHelpReplayRequested?.Invoke();
                });
            }
        }

        private void ComputeMapWorldBounds()
        {
            Bounds b;
            Collider2D col = MapBoundaryManager.Current != null ? MapBoundaryManager.Current.BoundaryCollider : null;

            if (col != null)
            {
                b = col.bounds;
            }
            else if (SceneManager.GetActiveScene().name == MinimapController.SCENE_MAP_2)
            {
                b = new Bounds(new Vector3(-202.6f, -46.57f, 0f), new Vector3(166.7f, 125.4f, 1f));
            }
            else
            {
                b = new Bounds(new Vector3(-213.34f, -24.79f, 0f), new Vector3(146f, 80.5f, 1f));
            }

            float pad = 4f;
            float boundsW = Mathf.Max(20f, b.size.x + pad * 2f);
            float boundsH = Mathf.Max(20f, b.size.y + pad * 2f);

            float aspect = 1.4f;
            if (mapRawImage != null)
            {
                Rect r = mapRawImage.rectTransform.rect;
                if (r.width > 10f && r.height > 10f)
                    aspect = r.width / r.height;
            }

            _mapCenterWorld = new Vector2(b.center.x, b.center.y);
            _halfWorldH     = Mathf.Max(boundsH * 0.5f, (boundsW * 0.5f) / aspect);
            _halfWorldW     = _halfWorldH * aspect;
        }

        private IEnumerator CaptureFullMapSnapshotRoutine()
        {
            _snapshotCaptured = true;

            int rtH = 512;
            float aspect = _halfWorldH > 0.01f ? _halfWorldW / _halfWorldH : 1.4f;
            int rtW = Mathf.Clamp(Mathf.RoundToInt(rtH * aspect), 512, 896);

            if (_snapshotRT != null)
            {
                _snapshotRT.Release();
                Destroy(_snapshotRT);
            }

            _snapshotRT = new RenderTexture(rtW, rtH, 16, RenderTextureFormat.ARGB32)
            {
                name       = "RT_FullMapSnapshot",
                filterMode = FilterMode.Bilinear,
                useMipMap  = false
            };
            _snapshotRT.Create();

            GameObject camObj = new GameObject("FullMapSnapshotCam_Temp");
            Camera cam = camObj.AddComponent<Camera>();
            cam.orthographic     = true;
            cam.orthographicSize = _halfWorldH;
            cam.aspect           = aspect;
            cam.transform.position = new Vector3(_mapCenterWorld.x, _mapCenterWorld.y, -10f);
            cam.nearClipPlane    = 0.1f;
            cam.farClipPlane     = 50f;
            cam.depth            = -3;
            cam.clearFlags       = CameraClearFlags.SolidColor;
            cam.backgroundColor  = new Color(0.06f, 0.09f, 0.16f, 1f);
            cam.cullingMask      = MinimapController.BuildTerrainCullingMask();
            cam.targetTexture    = _snapshotRT;
            cam.allowMSAA        = false;
            cam.allowHDR         = false;
            cam.useOcclusionCulling = false;

            var urpData = camObj.AddComponent<UniversalAdditionalCameraData>();
            urpData.renderPostProcessing = false;
            urpData.renderShadows        = false;
            urpData.antialiasing         = AntialiasingMode.None;

            if (mapRawImage != null)
            {
                mapRawImage.texture = _snapshotRT;
                mapRawImage.color   = Color.white;
            }

            // Chờ đúng 1 frame render thực (không phụ thuộc Time.timeScale)
            yield return null;

            if (cam != null) cam.targetTexture = null;
            Destroy(camObj);
        }

        private void RebuildStaticPins()
        {
            if (markersContainer == null) return;

            for (int i = markersContainer.childCount - 1; i >= 0; i--)
            {
                Destroy(markersContainer.GetChild(i).gameObject);
            }
            _pins.Clear();

            var markers = MinimapMarker.ActiveMarkers;
            for (int i = 0; i < markers.Count; i++)
            {
                MinimapMarker m = markers[i];
                if (m == null) continue;
                CreateFullMapPin(m);
            }

            CreatePlayerPin();
        }

        private void CreateFullMapPin(MinimapMarker marker)
        {
            GameObject go = new GameObject($"FullPin_{marker.MarkerType}", typeof(RectTransform));
            go.transform.SetParent(markersContainer, false);

            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            float sz = marker.MarkerType == MinimapMarkerType.EnemyZone ? 20f : 32f;
            rt.sizeDelta = new Vector2(sz, sz);

            // Vòng sáng highlight nếu đang là mục tiêu Tutorial
            GameObject ringGO = new GameObject("HighlightRing", typeof(RectTransform), typeof(Image));
            ringGO.transform.SetParent(rt, false);
            RectTransform ringRT = ringGO.GetComponent<RectTransform>();
            ringRT.sizeDelta = new Vector2(sz + 18f, sz + 18f);
            Image ringImg = ringGO.GetComponent<Image>();
            ringImg.sprite        = MinimapIconSprites.GetRing();
            ringImg.color         = new Color(0.25f, 1f, 0.7f, 0.9f);
            ringImg.raycastTarget = false;
            ringGO.SetActive(false);

            GameObject iconGO = new GameObject("Icon", typeof(RectTransform), typeof(Image));
            iconGO.transform.SetParent(rt, false);
            RectTransform iconRT = iconGO.GetComponent<RectTransform>();
            iconRT.anchorMin = Vector2.zero;
            iconRT.anchorMax = Vector2.one;
            iconRT.offsetMin = Vector2.zero;
            iconRT.offsetMax = Vector2.zero;
            Image iconImg = iconGO.GetComponent<Image>();
            iconImg.sprite         = marker.IconSprite;
            iconImg.color          = marker.IconColor;
            iconImg.preserveAspect = true;
            iconImg.raycastTarget  = false;

            if (marker.ShowLabelOnFullMap && !string.IsNullOrEmpty(marker.MarkerLabel))
            {
                CreatePinLabel(rt, marker.MarkerLabel, Color.white, -24f);
            }

            _pins.Add(new FullPinEntry
            {
                Marker        = marker,
                Rect          = rt,
                Icon          = iconImg,
                HighlightRing = ringImg
            });
        }

        private void CreatePlayerPin()
        {
            GameObject go = new GameObject("FullPin_Player", typeof(RectTransform));
            go.transform.SetParent(markersContainer, false);
            _playerPinRect = go.GetComponent<RectTransform>();
            _playerPinRect.anchorMin = new Vector2(0.5f, 0.5f);
            _playerPinRect.anchorMax = new Vector2(0.5f, 0.5f);
            _playerPinRect.sizeDelta = new Vector2(34f, 34f);

            GameObject pulseGO = new GameObject("PlayerPulse", typeof(RectTransform), typeof(Image));
            pulseGO.transform.SetParent(_playerPinRect, false);
            RectTransform pulseRT = pulseGO.GetComponent<RectTransform>();
            pulseRT.sizeDelta = new Vector2(52f, 52f);
            _playerPulseRing = pulseGO.GetComponent<Image>();
            _playerPulseRing.sprite        = MinimapIconSprites.GetRing();
            _playerPulseRing.color         = new Color(0.25f, 0.96f, 1f, 0.9f);
            _playerPulseRing.raycastTarget = false;

            GameObject arrowGO = new GameObject("Arrow", typeof(RectTransform), typeof(Image));
            arrowGO.transform.SetParent(_playerPinRect, false);
            RectTransform arrowRT = arrowGO.GetComponent<RectTransform>();
            arrowRT.anchorMin = Vector2.zero;
            arrowRT.anchorMax = Vector2.one;
            arrowRT.offsetMin = Vector2.zero;
            arrowRT.offsetMax = Vector2.zero;
            _playerPinArrow = arrowGO.GetComponent<Image>();
            _playerPinArrow.sprite         = MinimapIconSprites.GetPlayerArrow();
            _playerPinArrow.color          = new Color(0.25f, 0.96f, 1f, 1f);
            _playerPinArrow.preserveAspect = true;
            _playerPinArrow.raycastTarget  = false;

            CreatePinLabel(_playerPinRect, "Bạn (Player)", new Color(0.45f, 0.98f, 1f, 1f), -26f);
        }

        private void CreatePinLabel(RectTransform parent, string text, Color color, float offsetY)
        {
            GameObject bgGO = new GameObject("LabelBG", typeof(RectTransform), typeof(Image));
            bgGO.transform.SetParent(parent, false);
            RectTransform bgRT = bgGO.GetComponent<RectTransform>();
            bgRT.anchorMin        = new Vector2(0.5f, 0.5f);
            bgRT.anchorMax        = new Vector2(0.5f, 0.5f);
            bgRT.anchoredPosition = new Vector2(0f, offsetY);
            bgRT.sizeDelta        = new Vector2(Mathf.Max(90f, text.Length * 9f + 16f), 22f);

            Image bgImg = bgGO.GetComponent<Image>();
            bgImg.sprite        = MinimapIconSprites.GetWhiteSquare();
            bgImg.color         = new Color(0.05f, 0.08f, 0.15f, 0.85f);
            bgImg.raycastTarget = false;

            GameObject txtGO = new GameObject("LabelText", typeof(RectTransform), typeof(TextMeshProUGUI));
            txtGO.transform.SetParent(bgRT, false);
            RectTransform txtRT = txtGO.GetComponent<RectTransform>();
            txtRT.anchorMin = Vector2.zero;
            txtRT.anchorMax = Vector2.one;
            txtRT.offsetMin = new Vector2(4f, 0f);
            txtRT.offsetMax = new Vector2(-4f, 0f);

            var tmp = txtGO.GetComponent<TextMeshProUGUI>();
            tmp.text          = text;
            tmp.font          = uiFont != null ? uiFont : MinimapUIBuilder.ResolveVietnameseFont();
            tmp.fontSize      = 14f;
            tmp.fontStyle     = FontStyles.Bold;
            tmp.alignment     = TextAlignmentOptions.Center;
            tmp.color         = color;
            tmp.raycastTarget = false;
            tmp.overflowMode  = TextOverflowModes.Overflow;
        }

        private void UpdateLivePins()
        {
            if (markersContainer == null) return;
            Rect r = markersContainer.rect;

            for (int i = 0; i < _pins.Count; i++)
            {
                var entry = _pins[i];
                if (entry.Marker == null || entry.Rect == null) continue;

                Vector2 pos = MinimapController.ProjectWorldToMapLocal(
                    entry.Marker.transform.position,
                    _mapCenterWorld,
                    _halfWorldW,
                    _halfWorldH,
                    r,
                    true,
                    16f,
                    out _,
                    out _
                );
                entry.Rect.anchoredPosition = pos;

                bool highlighted = _owner != null && _owner.IsMarkerHighlighted(entry.Marker);
                if (entry.HighlightRing != null)
                {
                    entry.HighlightRing.gameObject.SetActive(highlighted);
                    if (highlighted)
                    {
                        float s = 1f + 0.25f * Mathf.Sin(Time.unscaledTime * 6f);
                        entry.HighlightRing.rectTransform.localScale = new Vector3(s, s, 1f);
                    }
                }
            }

            if (_playerTransform == null)
            {
                PlayerStats stats = FindFirstObjectByType<PlayerStats>();
                if (stats != null)
                {
                    _playerTransform = stats.transform;
                    _playerMove      = stats.GetComponent<PlayerMove>();
                }
            }

            if (_playerTransform != null && _playerPinRect != null)
            {
                Vector2 pPos = MinimapController.ProjectWorldToMapLocal(
                    _playerTransform.position,
                    _mapCenterWorld,
                    _halfWorldW,
                    _halfWorldH,
                    r,
                    true,
                    16f,
                    out _,
                    out _
                );
                _playerPinRect.anchoredPosition = pPos;
                _playerPinRect.SetAsLastSibling();

                if (_playerPinArrow != null && _playerMove != null && _playerMove.MoveInput.sqrMagnitude > 0.01f)
                {
                    Vector2 d = _playerMove.MoveInput;
                    float deg = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg - 90f;
                    _playerPinArrow.rectTransform.localRotation = Quaternion.Euler(0f, 0f, deg);
                }

                if (_playerPulseRing != null)
                {
                    float s = 0.9f + 0.25f * Mathf.Sin(Time.unscaledTime * 5f);
                    _playerPulseRing.rectTransform.localScale = new Vector3(s, s, 1f);
                }
            }
        }
    }
}
