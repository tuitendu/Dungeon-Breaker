using UnityEngine;
using UnityEngine.UI;
using TMPro;
using RPG.UI.Minimap;

namespace RPG.Tutorial
{
    [System.Serializable]
    public struct TutorialThemeAssets
    {
        public Sprite        DialoguePanelBG;
        public Sprite        PortraitFrame;
        public Sprite        GuidePortrait;
        public Sprite        CardFrame9Slice;
        public Sprite        ButtonPrimary;
        public Sprite        ButtonSecondary;
        public TMP_FontAsset FontVN;
    }

    /// <summary>
    /// Dựng giao diện PF_TutorialHUD gồm Tracker Card gọn góc trên-phải và Ngón tay chỉ UI.
    /// Phần hộp thoại dùng trực tiếp DialoguePanel có sẵn trên Canvas thông qua DialogueManager.
    /// </summary>
    public static class TutorialUIBuilder
    {
        public static GameObject BuildTutorialHUD(Transform canvasParent, TutorialThemeAssets theme)
        {
            TMP_FontAsset font = theme.FontVN != null ? theme.FontVN : MinimapUIBuilder.ResolveVietnameseFont();
            Sprite solid = MinimapIconSprites.GetWhiteSquare();

            GameObject root = new GameObject("PF_TutorialHUD", typeof(RectTransform), typeof(TutorialHUD));
            if (canvasParent != null) root.transform.SetParent(canvasParent, false);
            RectTransform rootRT = root.GetComponent<RectTransform>();
            MinimapUIBuilder.StretchFull(rootRT);
            rootRT.localScale = Vector3.one;

            // ── 1. Tracker Card thu gọn (dưới Minimap ở map chính, hoặc sát góc trên-phải ở interior) ──
            GameObject trackerGO = new GameObject("TutorialTrackerCard", typeof(RectTransform), typeof(Image), typeof(Button));
            trackerGO.transform.SetParent(rootRT, false);
            RectTransform trackerRT = trackerGO.GetComponent<RectTransform>();
            trackerRT.anchorMin        = new Vector2(1f, 1f);
            trackerRT.anchorMax        = new Vector2(1f, 1f);
            trackerRT.pivot            = new Vector2(1f, 1f);
            trackerRT.anchoredPosition = new Vector2(-356f, -18f);
            trackerRT.sizeDelta        = new Vector2(360f, 96f);

            Image trackerImg = trackerGO.GetComponent<Image>();
            if (theme.CardFrame9Slice != null)
            {
                trackerImg.sprite = theme.CardFrame9Slice;
                trackerImg.type   = Image.Type.Sliced;
                trackerImg.color  = new Color(0.92f, 0.95f, 1f, 0.96f);
            }
            else
            {
                trackerImg.sprite = solid;
                trackerImg.color  = new Color(0.08f, 0.12f, 0.22f, 0.92f);
            }

            TMP_Text trackerTitle = MinimapUIBuilder.CreateTMP(
                trackerRT, "StepTitle", "HƯỚNG DẪN TÂN THỦ", font, 15f, FontStyles.Bold,
                new Color(1f, 0.88f, 0.35f, 1f), TextAlignmentOptions.TopLeft
            );
            trackerTitle.rectTransform.offsetMin = new Vector2(14f, 52f);
            trackerTitle.rectTransform.offsetMax = new Vector2(-92f, -8f);

            TMP_Text trackerBody = MinimapUIBuilder.CreateTMP(
                trackerRT, "StepBody", "Bấm Minimap để xem Guild Hall", font, 14f, FontStyles.Normal,
                Color.white, TextAlignmentOptions.TopLeft
            );
            trackerBody.rectTransform.offsetMin = new Vector2(14f, 8f);
            trackerBody.rectTransform.offsetMax = new Vector2(-14f, -42f);
            trackerBody.textWrappingMode        = TextWrappingModes.Normal;

            Button trackerBtn = trackerGO.GetComponent<Button>();

            // Nút Skip nhỏ gọn góc phải của Tracker
            Button skipMiniBtn = CreateButton(
                trackerRT, "BtnSkipMini", "Bỏ qua",
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-10f, -8f), new Vector2(74f, 26f),
                theme.ButtonSecondary, new Color(0.28f, 0.32f, 0.44f, 0.95f), font, 13f
            );

            // ── 2. Ngón tay / Mũi tên chỉ UI nhấp nháy (trỏ tới Minimap ở Bước 0) ──
            GameObject handGO = new GameObject("UIHandPointer", typeof(RectTransform), typeof(Image));
            handGO.transform.SetParent(rootRT, false);
            RectTransform handRT = handGO.GetComponent<RectTransform>();
            handRT.anchorMin        = new Vector2(1f, 1f);
            handRT.anchorMax        = new Vector2(1f, 1f);
            handRT.pivot            = new Vector2(0.5f, 0.5f);
            handRT.anchoredPosition = new Vector2(-326f, -148f);
            handRT.sizeDelta        = new Vector2(52f, 52f);
            handRT.localRotation    = Quaternion.Euler(0f, 0f, -90f);

            Image handImg = handGO.GetComponent<Image>();
            handImg.sprite        = MinimapIconSprites.GetEdgeArrow();
            handImg.color         = new Color(1f, 0.92f, 0.25f, 1f);
            handImg.raycastTarget = false;
            handGO.SetActive(false);

            TutorialHUD hud = root.GetComponent<TutorialHUD>();
            hud.BindUIReferences(trackerGO, trackerRT, trackerTitle, trackerBody, trackerBtn, skipMiniBtn, handRT);

            trackerGO.SetActive(false);
            return root;
        }

        private static Button CreateButton(
            RectTransform parent,
            string name,
            string label,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 pivot,
            Vector2 anchoredPos,
            Vector2 size,
            Sprite bgSprite,
            Color fallbackColor,
            TMP_FontAsset font,
            float fontSize)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin        = anchorMin;
            rt.anchorMax        = anchorMax;
            rt.pivot            = pivot;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta        = size;

            Image img = go.GetComponent<Image>();
            if (bgSprite != null)
            {
                img.sprite = bgSprite;
                img.type   = Image.Type.Sliced;
                img.color  = Color.white;
            }
            else
            {
                img.sprite = MinimapIconSprites.GetWhiteSquare();
                img.color  = fallbackColor;
            }

            MinimapUIBuilder.CreateTMP(rt, "Label", label, font, fontSize, FontStyles.Bold, Color.white, TextAlignmentOptions.Center);
            return go.GetComponent<Button>();
        }
    }
}
