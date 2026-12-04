using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using RPG.UI.Minimap;

namespace RPG.Tutorial
{
    /// <summary>
    /// Điều khiển Tracker Card gọn nằm ở khoảng trống bên trái Minimap (hoặc góc trên-phải trong phòng Interior)
    /// và Ngón tay chỉ UI dùng Time.unscaledTime.
    /// Phần hộp thoại hướng dẫn sử dụng trực tiếp DialoguePanel có sẵn trên Canvas.
    /// </summary>
    public class TutorialHUD : MonoBehaviour
    {
        [Header("Tracker Card")]
        [SerializeField] private GameObject    trackerCard;
        [SerializeField] private RectTransform trackerRect;
        [SerializeField] private TMP_Text      trackerTitleText;
        [SerializeField] private TMP_Text      trackerBodyText;
        [SerializeField] private Button        trackerButton;
        [SerializeField] private Button        skipMiniButton;

        [Header("UI Pointer")]
        [SerializeField] private RectTransform handPointerRect;

        public event Action OnSkipClicked;
        public event Action OnTrackerClicked;

        private bool    _buttonsWired;
        private bool    _handVisible;
        private Vector2 _handBasePos = new Vector2(-326f, -148f);

        /// <summary>Gán đầy đủ tham chiếu UI khi dựng bằng TutorialUIBuilder.</summary>
        public void BindUIReferences(
            GameObject tracker,
            RectTransform trackerRT,
            TMP_Text trackerTitle,
            TMP_Text trackerBody,
            Button trackerBtn,
            Button skipMiniBtn,
            RectTransform handRT)
        {
            trackerCard      = tracker;
            trackerRect      = trackerRT;
            trackerTitleText = trackerTitle;
            trackerBodyText  = trackerBody;
            trackerButton    = trackerBtn;
            skipMiniButton   = skipMiniBtn;
            handPointerRect  = handRT;

            WireButtons();
        }

        private void Awake()
        {
            Transform legacyDialog = transform.Find("TutorialDialogBox");
            if (legacyDialog != null)
                Destroy(legacyDialog.gameObject);

            ApplyPreferredTrackerLayout();
            WireButtons();
            EnsureHandSprite();
        }

        private void OnEnable()
        {
            RefreshTrackerPosition();
        }

        private void Update()
        {
            RefreshTrackerPosition();

            if (_handVisible && handPointerRect != null)
            {
                float bobX = Mathf.Sin(Time.unscaledTime * 6f) * 9f;
                handPointerRect.anchoredPosition = new Vector2(_handBasePos.x + bobX, _handBasePos.y);
            }
        }

        private void ApplyPreferredTrackerLayout()
        {
            if (trackerRect != null)
            {
                trackerRect.anchorMin = new Vector2(1f, 1f);
                trackerRect.anchorMax = new Vector2(1f, 1f);
                trackerRect.pivot     = new Vector2(1f, 1f);
                trackerRect.sizeDelta = new Vector2(360f, 96f);
            }
            if (trackerTitleText != null)
            {
                trackerTitleText.fontSize = 15f;
                trackerTitleText.rectTransform.offsetMin = new Vector2(14f, 52f);
                trackerTitleText.rectTransform.offsetMax = new Vector2(-92f, -8f);
            }
            if (trackerBodyText != null)
            {
                trackerBodyText.fontSize = 14f;
                trackerBodyText.rectTransform.offsetMin = new Vector2(14f, 8f);
                trackerBodyText.rectTransform.offsetMax = new Vector2(-14f, -42f);
            }
            if (skipMiniButton != null)
            {
                RectTransform sb = skipMiniButton.GetComponent<RectTransform>();
                if (sb != null)
                {
                    sb.anchoredPosition = new Vector2(-10f, -8f);
                    sb.sizeDelta        = new Vector2(74f, 26f);
                }
                TMP_Text lbl = skipMiniButton.GetComponentInChildren<TMP_Text>();
                if (lbl != null) lbl.fontSize = 13f;
            }
            if (handPointerRect != null)
            {
                handPointerRect.sizeDelta = new Vector2(52f, 52f);
            }
        }

        private void EnsureHandSprite()
        {
            if (handPointerRect == null) return;
            Image handImg = handPointerRect.GetComponent<Image>();
            if (handImg != null && handImg.sprite == null)
            {
                handImg.sprite = MinimapIconSprites.GetEdgeArrow();
                handImg.preserveAspect = true;
            }
        }

        private void WireButtons()
        {
            if (_buttonsWired) return;
            _buttonsWired = true;

            if (skipMiniButton != null)
            {
                skipMiniButton.onClick.RemoveListener(HandleSkipClick);
                skipMiniButton.onClick.AddListener(HandleSkipClick);
            }
            if (trackerButton != null)
            {
                trackerButton.onClick.RemoveListener(HandleTrackerClick);
                trackerButton.onClick.AddListener(HandleTrackerClick);
            }
        }

        private void HandleSkipClick()    => OnSkipClicked?.Invoke();
        private void HandleTrackerClick() => OnTrackerClicked?.Invoke();

        /// <summary>Hiển thị khung nhắc bước hiện tại ở khoảng trống bên trái Minimap (hoặc góc trên-phải).</summary>
        public void ShowTracker(string title, string body, bool showSkip = true)
        {
            WireButtons();
            if (trackerTitleText != null) trackerTitleText.text = string.IsNullOrEmpty(title) ? "HƯỚNG DẪN TÂN THỦ" : title;
            if (trackerBodyText != null)  trackerBodyText.text  = body ?? "";
            if (skipMiniButton != null)   skipMiniButton.gameObject.SetActive(showSkip);

            RefreshTrackerPosition();
            if (trackerCard != null) trackerCard.SetActive(true);
        }

        public void HideTracker()
        {
            if (trackerCard != null)
                trackerCard.SetActive(false);
        }

        public void HideAll()
        {
            HideTracker();
            HideHandPointer();
        }

        /// <summary>Bật/tắt mũi tên chỉ tay nhấp nháy trỏ vào Minimap góc trên-phải.</summary>
        public void ShowHandPointerAtMinimap(bool show)
        {
            if (!show)
            {
                HideHandPointer();
                return;
            }
            ShowHandPointerAnchored(new Vector2(1f, 1f), new Vector2(-326f, -148f), -90f);
        }

        /// <summary>Bật/tắt mũi tên chỉ tay nhấp nháy trỏ vào Avatar mở Profile Player ở góc trên-trái.</summary>
        public void ShowHandPointerAtAvatar(bool show)
        {
            if (!show)
            {
                HideHandPointer();
                return;
            }
            ShowHandPointerAnchored(new Vector2(0f, 1f), new Vector2(215f, -86f), 90f);
        }

        public void HideHandPointer()
        {
            _handVisible = false;
            if (handPointerRect != null)
                handPointerRect.gameObject.SetActive(false);
        }

        private void ShowHandPointerAnchored(Vector2 anchorTopCorner, Vector2 basePos, float rotationZ)
        {
            _handVisible = true;
            if (handPointerRect == null) return;

            EnsureHandSprite();
            handPointerRect.anchorMin        = anchorTopCorner;
            handPointerRect.anchorMax        = anchorTopCorner;
            handPointerRect.pivot            = new Vector2(0.5f, 0.5f);
            _handBasePos                     = basePos;
            handPointerRect.anchoredPosition = _handBasePos;
            handPointerRect.localRotation    = Quaternion.Euler(0f, 0f, rotationZ);
            handPointerRect.gameObject.SetActive(true);
            handPointerRect.SetAsLastSibling();
        }

        /// <summary>Đặt sibling của PF_TutorialHUD nằm trên PF_MinimapHUD nhưng dưới các modal UI lớn.</summary>
        public void OrderAboveMinimapBelowModals()
        {
            Transform canvasRoot = transform.parent;
            if (canvasRoot == null) return;

            int minModalIndex = canvasRoot.childCount;
            int minimapIndex  = -1;

            for (int i = 0; i < canvasRoot.childCount; i++)
            {
                Transform child = canvasRoot.GetChild(i);
                if (child == transform) continue;

                string lower = child.name.ToLowerInvariant();
                if (lower.Contains("pf_minimaphud"))
                    minimapIndex = i;

                if (lower.Contains("questboard") ||
                    lower.Contains("profile") ||
                    lower.Contains("dialogue") ||
                    lower.Contains("shop") ||
                    lower.Contains("inventorypanel"))
                {
                    if (i < minModalIndex) minModalIndex = i;
                }
            }

            int desiredIndex = minimapIndex >= 0
                ? Mathf.Min(minimapIndex + 1, minModalIndex)
                : Mathf.Max(0, minModalIndex - 1);

            desiredIndex = Mathf.Clamp(desiredIndex, 0, Mathf.Max(0, canvasRoot.childCount - 1));
            transform.SetSiblingIndex(desiredIndex);
        }

        private void RefreshTrackerPosition()
        {
            if (trackerRect == null) return;

            bool hasMinimap = MinimapController.Instance != null && MinimapController.Instance.gameObject.activeInHierarchy;
            Vector2 targetPos = hasMinimap ? new Vector2(-356f, -18f) : new Vector2(-24f, -18f);

            if ((trackerRect.anchoredPosition - targetPos).sqrMagnitude > 0.25f)
                trackerRect.anchoredPosition = targetPos;
        }
    }
}
