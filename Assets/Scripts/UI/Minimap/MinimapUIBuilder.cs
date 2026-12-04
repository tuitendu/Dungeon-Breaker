using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace RPG.UI.Minimap
{
    /// <summary>
    /// Struct tùy chọn chứa sprite pixel & font của dự án (dùng trong Editor hoặc từ Prefab).
    /// Nếu để null lúc runtime, Builder tự fallback sang Sprite tạo sẵn & font tiếng Việt từ Scene.
    /// </summary>
    [System.Serializable]
    public struct MinimapThemeAssets
    {
        public Sprite        CardFrame9Slice;
        public Sprite        Window9Slice;
        public Sprite        ButtonPrimary;
        public Sprite        ButtonClose;
        public Sprite        HeaderStrip;
        public TMP_FontAsset FontVN;
    }

    /// <summary>
    /// Dựng toàn bộ cây UI cho Minimap góc trên-phải + Full Map Popup dùng chung cho cả Editor Setup và Runtime Bootstrap.
    /// </summary>
    public static class MinimapUIBuilder
    {
        public static TMP_FontAsset ResolveVietnameseFont()
        {
            TMP_Text[] texts = Object.FindObjectsByType<TMP_Text>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var t in texts)
            {
                if (t != null && t.font != null && t.font.name.Contains("VN"))
                    return t.font;
            }
            foreach (var t in texts)
            {
                if (t != null && t.font != null)
                    return t.font;
            }
            return TMP_Settings.defaultFontAsset;
        }

        /// <summary>
        /// Tạo cụm PF_MinimapHUD (gắn dưới Canvas) gồm hộp Minimap góc trên-phải và FullMapPanel.
        /// </summary>
        public static GameObject BuildMinimapHUD(Transform canvasParent, MinimapThemeAssets theme, out FullMapPanelUI fullMapOut)
        {
            TMP_FontAsset font = theme.FontVN != null ? theme.FontVN : ResolveVietnameseFont();
            Sprite solid = MinimapIconSprites.GetWhiteSquare();

            // Root chung gắn MinimapController, trải rộng theo Canvas để chứa cả FullMapPanel
            GameObject root = new GameObject("PF_MinimapHUD", typeof(RectTransform), typeof(MinimapController));
            if (canvasParent != null) root.transform.SetParent(canvasParent, false);

            RectTransform rootRT = root.GetComponent<RectTransform>();
            StretchFull(rootRT);
            rootRT.localScale = Vector3.one;

            // ── 1. Khung Minimap góc trên-phải (Anchor 1,1) ────────────────────────
            GameObject miniBox = new GameObject("MinimapFrame", typeof(RectTransform), typeof(Image));
            miniBox.transform.SetParent(rootRT, false);

            RectTransform miniRT = miniBox.GetComponent<RectTransform>();
            miniRT.anchorMin        = new Vector2(1f, 1f);
            miniRT.anchorMax        = new Vector2(1f, 1f);
            miniRT.pivot            = new Vector2(1f, 1f);
            miniRT.anchoredPosition = new Vector2(-24f, -18f);
            miniRT.sizeDelta        = new Vector2(272f, 310f);

            Image frameImg = miniBox.GetComponent<Image>();
            if (theme.CardFrame9Slice != null)
            {
                frameImg.sprite = theme.CardFrame9Slice;
                frameImg.type   = Image.Type.Sliced;
                frameImg.color  = Color.white;
            }
            else
            {
                frameImg.sprite = solid;
                frameImg.color  = new Color(0.11f, 0.14f, 0.24f, 0.96f);
            }

            // Viền sáng nhấp nháy khi Tutorial kêu bấm mở to Minimap
            GameObject pulseGO = new GameObject("PulseBorder", typeof(RectTransform), typeof(Image));
            pulseGO.transform.SetParent(miniRT, false);
            RectTransform pulseRT = pulseGO.GetComponent<RectTransform>();
            pulseRT.anchorMin = Vector2.zero;
            pulseRT.anchorMax = Vector2.one;
            pulseRT.offsetMin = new Vector2(-5f, -5f);
            pulseRT.offsetMax = new Vector2(5f, 5f);
            Image pulseImg = pulseGO.GetComponent<Image>();
            pulseImg.sprite        = theme.CardFrame9Slice != null ? theme.CardFrame9Slice : solid;
            pulseImg.type          = theme.CardFrame9Slice != null ? Image.Type.Sliced : Image.Type.Simple;
            pulseImg.color         = new Color(1f, 0.88f, 0.25f, 0f);
            pulseImg.raycastTarget = false;
            pulseImg.enabled       = false;

            // Vùng hiển thị bản đồ (có RectMask2D + Click mở Full Map)
            GameObject vpGO = new GameObject("Viewport", typeof(RectTransform), typeof(Image), typeof(RectMask2D), typeof(Button));
            vpGO.transform.SetParent(miniRT, false);
            RectTransform vpRT = vpGO.GetComponent<RectTransform>();
            vpRT.anchorMin        = new Vector2(0.5f, 1f);
            vpRT.anchorMax        = new Vector2(0.5f, 1f);
            vpRT.pivot            = new Vector2(0.5f, 1f);
            vpRT.anchoredPosition = new Vector2(0f, -9f);
            vpRT.sizeDelta        = new Vector2(254f, 254f);

            Image vpBg = vpGO.GetComponent<Image>();
            vpBg.sprite = solid;
            vpBg.color  = new Color(0.05f, 0.08f, 0.14f, 1f);

            Button expandBtn = vpGO.GetComponent<Button>();

            // RawImage render địa hình từ MinimapCamera
            GameObject rawGO = new GameObject("MinimapRawImage", typeof(RectTransform), typeof(RawImage));
            rawGO.transform.SetParent(vpRT, false);
            StretchFull(rawGO.GetComponent<RectTransform>());
            RawImage rawImg = rawGO.GetComponent<RawImage>();
            rawImg.raycastTarget = false;

            // Layer chứa tất cả Icon Landmark
            GameObject markersGO = new GameObject("MarkersContainer", typeof(RectTransform));
            markersGO.transform.SetParent(vpRT, false);
            RectTransform markersRT = markersGO.GetComponent<RectTransform>();
            StretchFull(markersRT);

            // Icon Player luôn nằm ở chính giữa (0,0)
            GameObject playerGO = new GameObject("PlayerArrow", typeof(RectTransform), typeof(Image));
            playerGO.transform.SetParent(vpRT, false);
            RectTransform playerRT = playerGO.GetComponent<RectTransform>();
            playerRT.anchorMin = new Vector2(0.5f, 0.5f);
            playerRT.anchorMax = new Vector2(0.5f, 0.5f);
            playerRT.sizeDelta = new Vector2(28f, 28f);
            Image playerImg = playerGO.GetComponent<Image>();
            playerImg.sprite        = MinimapIconSprites.GetPlayerArrow();
            playerImg.raycastTarget = false;

            // Nhãn nhỏ "Mở to" góc dưới phải của Viewport
            GameObject badgeGO = new GameObject("ExpandHintBadge", typeof(RectTransform), typeof(Image));
            badgeGO.transform.SetParent(vpRT, false);
            RectTransform badgeRT = badgeGO.GetComponent<RectTransform>();
            badgeRT.anchorMin        = new Vector2(1f, 0f);
            badgeRT.anchorMax        = new Vector2(1f, 0f);
            badgeRT.pivot            = new Vector2(1f, 0f);
            badgeRT.anchoredPosition = new Vector2(-5f, 5f);
            badgeRT.sizeDelta        = new Vector2(78f, 24f);
            Image badgeImg = badgeGO.GetComponent<Image>();
            badgeImg.sprite        = solid;
            badgeImg.color         = new Color(0.05f, 0.08f, 0.16f, 0.85f);
            badgeImg.raycastTarget = false;
            CreateTMP(badgeRT, "Text", "Mở to", font, 14f, FontStyles.Bold, new Color(1f, 0.9f, 0.45f, 1f), TextAlignmentOptions.Center);

            // Dải tên khu vực bên dưới Viewport
            GameObject labelBar = new GameObject("AreaLabelBar", typeof(RectTransform), typeof(Image));
            labelBar.transform.SetParent(miniRT, false);
            RectTransform barRT = labelBar.GetComponent<RectTransform>();
            barRT.anchorMin        = new Vector2(0f, 0f);
            barRT.anchorMax        = new Vector2(1f, 0f);
            barRT.pivot            = new Vector2(0.5f, 0f);
            barRT.anchoredPosition = new Vector2(0f, 5f);
            barRT.sizeDelta        = new Vector2(-12f, 36f);
            Image barImg = labelBar.GetComponent<Image>();
            barImg.sprite        = theme.HeaderStrip != null ? theme.HeaderStrip : solid;
            barImg.type          = theme.HeaderStrip != null ? Image.Type.Sliced : Image.Type.Simple;
            barImg.color         = theme.HeaderStrip != null ? Color.white : new Color(0.07f, 0.10f, 0.18f, 0.95f);
            barImg.raycastTarget = false;

            TMP_Text areaTxt = CreateTMP(barRT, "AreaNameText", "Làng Tân Thủ", font, 17f, FontStyles.Bold, new Color(1f, 0.95f, 0.82f, 1f), TextAlignmentOptions.Center);

            // 2 nút Zoom (+ / -) gọn ở mép trái khung Minimap
            Button zoomInBtn  = CreateSmallSquareButton(miniRT, "BtnZoomIn", "+", new Vector2(-8f, -12f), new Vector2(36f, 36f), theme.ButtonPrimary, font);
            Button zoomOutBtn = CreateSmallSquareButton(miniRT, "BtnZoomOut", "-", new Vector2(-8f, -56f), new Vector2(36f, 36f), theme.ButtonPrimary, font);

            // ── 2. Full Map Popup (Bấm mở to Minimap) ─────────────────────────────
            fullMapOut = BuildFullMapPanel(rootRT, theme, font);

            MinimapController ctrl = root.GetComponent<MinimapController>();
            ctrl.BindUIReferences(
                rootRT, vpRT, rawImg, markersRT, playerRT, playerImg,
                areaTxt, pulseImg, expandBtn, zoomInBtn, zoomOutBtn, fullMapOut
            );

            return root;
        }

        private static FullMapPanelUI BuildFullMapPanel(RectTransform parent, MinimapThemeAssets theme, TMP_FontAsset font)
        {
            Sprite solid = MinimapIconSprites.GetWhiteSquare();

            GameObject fullRoot = new GameObject("FullMapPanel", typeof(RectTransform), typeof(FullMapPanelUI));
            fullRoot.transform.SetParent(parent, false);
            StretchFull(fullRoot.GetComponent<RectTransform>());

            // Nền tối làm mờ xung quanh (bấm ra ngoài để đóng)
            GameObject backdropGO = new GameObject("Backdrop", typeof(RectTransform), typeof(Image), typeof(Button));
            backdropGO.transform.SetParent(fullRoot.transform, false);
            StretchFull(backdropGO.GetComponent<RectTransform>());
            Image bdImg = backdropGO.GetComponent<Image>();
            bdImg.sprite = solid;
            bdImg.color  = new Color(0.02f, 0.04f, 0.09f, 0.78f);
            Button backdropBtn = backdropGO.GetComponent<Button>();

            // Cửa sổ chính ở giữa màn hình
            GameObject winGO = new GameObject("Window", typeof(RectTransform), typeof(Image));
            winGO.transform.SetParent(fullRoot.transform, false);
            RectTransform winRT = winGO.GetComponent<RectTransform>();
            winRT.anchorMin        = new Vector2(0.5f, 0.5f);
            winRT.anchorMax        = new Vector2(0.5f, 0.5f);
            winRT.anchoredPosition = Vector2.zero;
            winRT.sizeDelta        = new Vector2(1320f, 780f);
            Image winImg = winGO.GetComponent<Image>();
            if (theme.Window9Slice != null)
            {
                winImg.sprite = theme.Window9Slice;
                winImg.type   = Image.Type.Sliced;
                winImg.color  = Color.white;
            }
            else
            {
                winImg.sprite = solid;
                winImg.color  = new Color(0.11f, 0.14f, 0.24f, 0.98f);
            }

            // Thanh tiêu đề
            GameObject headerGO = new GameObject("Header", typeof(RectTransform), typeof(Image));
            headerGO.transform.SetParent(winRT, false);
            RectTransform headerRT = headerGO.GetComponent<RectTransform>();
            headerRT.anchorMin        = new Vector2(0.5f, 1f);
            headerRT.anchorMax        = new Vector2(0.5f, 1f);
            headerRT.pivot            = new Vector2(0.5f, 1f);
            headerRT.anchoredPosition = new Vector2(0f, -16f);
            headerRT.sizeDelta        = new Vector2(1260f, 54f);
            Image headerImg = headerGO.GetComponent<Image>();
            headerImg.sprite = theme.HeaderStrip != null ? theme.HeaderStrip : solid;
            headerImg.type   = theme.HeaderStrip != null ? Image.Type.Sliced : Image.Type.Simple;
            headerImg.color  = theme.HeaderStrip != null ? Color.white : new Color(0.16f, 0.22f, 0.36f, 1f);

            TMP_Text titleTxt = CreateTMP(headerRT, "Title", "BẢN ĐỒ KHU VỰC", font, 26f, FontStyles.Bold, new Color(1f, 0.93f, 0.72f, 1f), TextAlignmentOptions.Center);

            // Nút Đóng X góc trên phải Window
            GameObject closeGO = new GameObject("BtnClose", typeof(RectTransform), typeof(Image), typeof(Button));
            closeGO.transform.SetParent(winRT, false);
            RectTransform closeRT = closeGO.GetComponent<RectTransform>();
            closeRT.anchorMin        = new Vector2(1f, 1f);
            closeRT.anchorMax        = new Vector2(1f, 1f);
            closeRT.pivot            = new Vector2(1f, 1f);
            closeRT.anchoredPosition = new Vector2(-18f, -16f);
            closeRT.sizeDelta        = new Vector2(52f, 52f);
            Image closeImg = closeGO.GetComponent<Image>();
            if (theme.ButtonClose != null)
            {
                closeImg.sprite = theme.ButtonClose;
                closeImg.color  = Color.white;
            }
            else
            {
                closeImg.sprite = solid;
                closeImg.color  = new Color(0.82f, 0.22f, 0.25f, 1f);
                CreateTMP(closeRT, "X", "X", font, 24f, FontStyles.Bold, Color.white, TextAlignmentOptions.Center);
            }
            Button closeBtn = closeGO.GetComponent<Button>();

            // Khung Map bên trái
            GameObject mapBox = new GameObject("FullMapViewport", typeof(RectTransform), typeof(Image), typeof(RectMask2D));
            mapBox.transform.SetParent(winRT, false);
            RectTransform mapRT = mapBox.GetComponent<RectTransform>();
            mapRT.anchorMin        = new Vector2(0f, 0.5f);
            mapRT.anchorMax        = new Vector2(0f, 0.5f);
            mapRT.pivot            = new Vector2(0f, 0.5f);
            mapRT.anchoredPosition = new Vector2(28f, -26f);
            mapRT.sizeDelta        = new Vector2(900f, 650f);
            Image mapBg = mapBox.GetComponent<Image>();
            mapBg.sprite = solid;
            mapBg.color  = new Color(0.05f, 0.08f, 0.14f, 1f);

            GameObject rawGO = new GameObject("FullMapRawImage", typeof(RectTransform), typeof(RawImage));
            rawGO.transform.SetParent(mapRT, false);
            StretchFull(rawGO.GetComponent<RectTransform>());
            RawImage mapRaw = rawGO.GetComponent<RawImage>();
            mapRaw.raycastTarget = false;

            GameObject markersGO = new GameObject("FullMapMarkers", typeof(RectTransform));
            markersGO.transform.SetParent(mapRT, false);
            RectTransform markersRT = markersGO.GetComponent<RectTransform>();
            StretchFull(markersRT);

            // Cột Chú Thích bên phải
            Button guideBtn = BuildLegendPanel(winRT, theme, font);

            FullMapPanelUI ui = fullRoot.GetComponent<FullMapPanelUI>();
            ui.BindUIReferences(fullRoot, titleTxt, mapRaw, markersRT, closeBtn, backdropBtn, guideBtn, font);
            fullRoot.SetActive(false);
            return ui;
        }

        private static Button BuildLegendPanel(RectTransform winRT, MinimapThemeAssets theme, TMP_FontAsset font)
        {
            Sprite solid = MinimapIconSprites.GetWhiteSquare();

            GameObject legendGO = new GameObject("LegendPanel", typeof(RectTransform), typeof(Image));
            legendGO.transform.SetParent(winRT, false);
            RectTransform legRT = legendGO.GetComponent<RectTransform>();
            legRT.anchorMin        = new Vector2(1f, 0.5f);
            legRT.anchorMax        = new Vector2(1f, 0.5f);
            legRT.pivot            = new Vector2(1f, 0.5f);
            legRT.anchoredPosition = new Vector2(-28f, -26f);
            legRT.sizeDelta        = new Vector2(340f, 650f);

            Image legBg = legendGO.GetComponent<Image>();
            legBg.sprite = theme.CardFrame9Slice != null ? theme.CardFrame9Slice : solid;
            legBg.type   = theme.CardFrame9Slice != null ? Image.Type.Sliced : Image.Type.Simple;
            legBg.color  = new Color(0.14f, 0.18f, 0.30f, 0.95f);

            TMP_Text head = CreateTMP(legRT, "LegendTitle", "CHÚ THÍCH BẢN ĐỒ", font, 20f, FontStyles.Bold, new Color(1f, 0.9f, 0.5f, 1f), TextAlignmentOptions.Center);
            RectTransform headRT = head.rectTransform;
            headRT.anchorMin        = new Vector2(0.5f, 1f);
            headRT.anchorMax        = new Vector2(0.5f, 1f);
            headRT.pivot            = new Vector2(0.5f, 1f);
            headRT.anchoredPosition = new Vector2(0f, -14f);
            headRT.sizeDelta        = new Vector2(300f, 34f);

            var items = new (Sprite icon, Color col, string label)[]
            {
                (MinimapIconSprites.GetPlayerArrow(),                        new Color(0.25f, 0.96f, 1f, 1f),                    "Vị trí của Bạn"),
                (MinimapIconSprites.GetForType(MinimapMarkerType.GuildHall), MinimapIconSprites.GetDefaultColor(MinimapMarkerType.GuildHall), "Guild Hall (Nhận Quest)"),
                (MinimapIconSprites.GetForType(MinimapMarkerType.Blacksmith),MinimapIconSprites.GetDefaultColor(MinimapMarkerType.Blacksmith),"Nhà Thợ Rèn (Mua Đồ)"),
                (MinimapIconSprites.GetForType(MinimapMarkerType.QuestBoard),MinimapIconSprites.GetDefaultColor(MinimapMarkerType.QuestBoard),"Bảng Nhiệm Vụ"),
                (MinimapIconSprites.GetForType(MinimapMarkerType.TeleportMapNPC),MinimapIconSprites.GetDefaultColor(MinimapMarkerType.TeleportMapNPC),"Mây rinh (Chuyển Map)"),
                (MinimapIconSprites.GetForType(MinimapMarkerType.TeleportLocalNPC),MinimapIconSprites.GetDefaultColor(MinimapMarkerType.TeleportLocalNPC),"Người Lính (Dịch chuyển)"),
                (MinimapIconSprites.GetForType(MinimapMarkerType.ClassAdvancement),MinimapIconSprites.GetDefaultColor(MinimapMarkerType.ClassAdvancement),"Chuyển Chức (Map 2)"),
                (MinimapIconSprites.GetForType(MinimapMarkerType.EnemyZone), MinimapIconSprites.GetDefaultColor(MinimapMarkerType.EnemyZone), "Bãi Quái Đánh Kinh Nghiệm"),
                (MinimapIconSprites.GetForType(MinimapMarkerType.Boss),      MinimapIconSprites.GetDefaultColor(MinimapMarkerType.Boss),      "Boss Khu Vực")
            };

            float y = -66f;
            foreach (var it in items)
            {
                GameObject row = new GameObject("LegendRow", typeof(RectTransform));
                row.transform.SetParent(legRT, false);
                RectTransform rRT = row.GetComponent<RectTransform>();
                rRT.anchorMin        = new Vector2(0f, 1f);
                rRT.anchorMax        = new Vector2(1f, 1f);
                rRT.pivot            = new Vector2(0.5f, 1f);
                rRT.anchoredPosition = new Vector2(0f, y);
                rRT.sizeDelta        = new Vector2(-28f, 44f);

                GameObject icGO = new GameObject("Icon", typeof(RectTransform), typeof(Image));
                icGO.transform.SetParent(rRT, false);
                RectTransform icRT = icGO.GetComponent<RectTransform>();
                icRT.anchorMin        = new Vector2(0f, 0.5f);
                icRT.anchorMax        = new Vector2(0f, 0.5f);
                icRT.pivot            = new Vector2(0f, 0.5f);
                icRT.anchoredPosition = new Vector2(10f, 0f);
                icRT.sizeDelta        = new Vector2(28f, 28f);
                Image icImg = icGO.GetComponent<Image>();
                icImg.sprite         = it.icon;
                icImg.color          = it.col;
                icImg.preserveAspect = true;

                TMP_Text lbl = CreateTMP(rRT, "Text", it.label, font, 16f, FontStyles.Normal, Color.white, TextAlignmentOptions.Left);
                lbl.rectTransform.offsetMin = new Vector2(48f, 0f);
                lbl.rectTransform.offsetMax = new Vector2(-8f, 0f);

                y -= 50f;
            }

            // Nút "Xem lại Hướng dẫn"
            GameObject btnGO = new GameObject("BtnReplayGuide", typeof(RectTransform), typeof(Image), typeof(Button));
            btnGO.transform.SetParent(legRT, false);
            RectTransform btnRT = btnGO.GetComponent<RectTransform>();
            btnRT.anchorMin        = new Vector2(0.5f, 0f);
            btnRT.anchorMax        = new Vector2(0.5f, 0f);
            btnRT.pivot            = new Vector2(0.5f, 0f);
            btnRT.anchoredPosition = new Vector2(0f, 18f);
            btnRT.sizeDelta        = new Vector2(280f, 54f);
            Image btnImg = btnGO.GetComponent<Image>();
            btnImg.sprite = theme.ButtonPrimary != null ? theme.ButtonPrimary : solid;
            btnImg.type   = theme.ButtonPrimary != null ? Image.Type.Sliced : Image.Type.Simple;
            btnImg.color  = theme.ButtonPrimary != null ? Color.white : new Color(0.22f, 0.52f, 0.85f, 1f);
            CreateTMP(btnRT, "Label", "Xem lại Hướng dẫn", font, 18f, FontStyles.Bold, Color.white, TextAlignmentOptions.Center);

            return btnGO.GetComponent<Button>();
        }

        private static Button CreateSmallSquareButton(
            RectTransform parent,
            string name,
            string label,
            Vector2 anchoredPosTopLeftOutside,
            Vector2 size,
            Sprite bgSprite,
            TMP_FontAsset font)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin        = new Vector2(0f, 1f);
            rt.anchorMax        = new Vector2(0f, 1f);
            rt.pivot            = new Vector2(1f, 1f);
            rt.anchoredPosition = anchoredPosTopLeftOutside;
            rt.sizeDelta        = size;

            Image img = go.GetComponent<Image>();
            img.sprite = bgSprite != null ? bgSprite : MinimapIconSprites.GetWhiteSquare();
            img.type   = bgSprite != null ? Image.Type.Sliced : Image.Type.Simple;
            img.color  = bgSprite != null ? Color.white : new Color(0.14f, 0.20f, 0.34f, 0.95f);

            CreateTMP(rt, "Label", label, font, 18f, FontStyles.Bold, Color.white, TextAlignmentOptions.Center);
            return go.GetComponent<Button>();
        }

        public static void StretchFull(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            rt.pivot     = new Vector2(0.5f, 0.5f);
        }

        public static TMP_Text CreateTMP(
            RectTransform parent,
            string name,
            string text,
            TMP_FontAsset font,
            float size,
            FontStyles style,
            Color color,
            TextAlignmentOptions align)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            StretchFull(go.GetComponent<RectTransform>());
            var tmp = go.GetComponent<TextMeshProUGUI>();
            tmp.text          = text;
            tmp.font          = font;
            tmp.fontSize      = size;
            tmp.fontStyle     = style;
            tmp.color         = color;
            tmp.alignment     = align;
            tmp.raycastTarget = false;
            return tmp;
        }
    }
}

