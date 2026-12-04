/*  ──────────────────────────────────────────────────────────────────────────
 *  ProfilePanelCreator.cs  —  Tools ▶ Create Profile Panel UI
 *  Tạo toàn bộ cấu trúc UI khớp chính xác 2 ảnh minh họa:
 *    Tab 1 "Thông Tin": Left=Character Card | Right=Điểm Chỉ Số ScrollView (gọn 52px) + Chỉ Số Chi Tiết
 *    Tab 2 "Linh Thú" : Left=Pet Card       | Mid=Chỉ Số Tăng Thêm + Đồng Hành | Right=Danh Sách Linh Thú
 *  ────────────────────────────────────────────────────────────────────────── */
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using RPG.UI.Profile;
using RPG.SkillTree;
using RPG.UI.SkillTree;

namespace RPG.UI.EditorTools
{
    public static class ProfilePanelCreator
    {
        // ── Colour palette ──────────────────────────────────────────────
        static readonly Color BG        = Hex("0D1220F5");
        static readonly Color PANEL     = Hex("141E36F0");
        static readonly Color HEADER    = Hex("0A0F1EFF");
        static readonly Color SIDEBAR   = Hex("111828FF");
        static readonly Color ROW       = Hex("1C2445EB");
        static readonly Color ROWALT    = Hex("16203AEB");
        static readonly Color BLUE      = Hex("2A6EC8FF");
        static readonly Color RED       = Hex("A02E2EFF");
        static readonly Color GOLD      = Hex("FFD700FF");
        static readonly Color DIM       = Hex("00000099");
        static readonly Color SCROLL_BG = Hex("0A0E1A99");

        static Color Hex(string h)
        {
            ColorUtility.TryParseHtmlString("#" + h, out Color c);
            return c;
        }

        // ── Menu entry ──────────────────────────────────────────────────
        [MenuItem("Tools/Create Profile Panel UI")]
        public static void Create()
        {
            Canvas cv = Object.FindFirstObjectByType<Canvas>();
            if (cv == null)
            {
                var cGO = new GameObject("Canvas");
                cv = cGO.AddComponent<Canvas>();
                cv.renderMode = RenderMode.ScreenSpaceOverlay;
                var s = cGO.AddComponent<CanvasScaler>();
                s.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                s.referenceResolution = new Vector2(1920, 1080);
                cGO.AddComponent<GraphicRaycaster>();
                Undo.RegisterCreatedObjectUndo(cGO, "Create Canvas");
            }

            UIProfilePanel existingScript = Object.FindFirstObjectByType<UIProfilePanel>();
            if (existingScript != null)
            {
                if (!EditorUtility.DisplayDialog("Tồn tại Profile UI", "Tìm thấy UI_ProfilePanel đã có trong Scene. Bạn có muốn làm mới và thay thế giao diện cũ không?", "Thay thế ngay", "Hủy"))
                    return;
                Undo.DestroyObjectImmediate(existingScript.gameObject);
            }

            // ── Root ──────────────────────────────────────────────────
            var root = MakeGO("UI_ProfilePanel", cv.transform);
            Undo.RegisterCreatedObjectUndo(root, "Create Profile Panel");
            Stretch(root.RT());
            var panelScript = root.AddComponent<UIProfilePanel>();

            // BackgroundDim
            Img("BackgroundDim", root.T(), DIM, stretch: true);

            // MainContainer (4%~96% horiz, 3%~97% vert)
            var main = Img("MainContainer", root.T(), BG);
            SetAnchors(main.RT(), 0.04f, 0.03f, 0.96f, 0.97f);

            // ── Header ────────────────────────────────────────────────
            var (closeBtn, _) = BuildHeader(main.T());

            // ── Sidebar (230px wide, below header) ────────────────────
            var (infoBtn, infoHL, petBtn, petHL, eggBtn, eggHL, skillTreeBtn, skillTreeHL) = BuildSidebar(main.T());

            // ── ContentArea (right of sidebar, below header) ──────────
            var content = MakeGO("ContentArea", main.T());
            var cRT = content.RT();
            cRT.anchorMin = new Vector2(0, 0);
            cRT.anchorMax = new Vector2(1, 1);
            cRT.offsetMin = new Vector2(230, 0);
            cRT.offsetMax = new Vector2(0, -75);

            // ── Info Panel ────────────────────────────────────────────
            var infoGO = MakeGO("InfoPanel", content.T());
            Stretch(infoGO.RT());
            var infoScript = infoGO.AddComponent<UIProfileInfoPanel>();
            WireInfoPanel(infoGO.T(), infoScript);

            // ── Pet Panel ─────────────────────────────────────────────
            var petGO = MakeGO("PetPanel", content.T());
            Stretch(petGO.RT());
            var petScript = petGO.AddComponent<UIPetPanel>();
            WirePetPanel(petGO.T(), petScript);
            petGO.SetActive(false);

            // ── Egg Incubator Panel (Tab 3) ───────────────────────────
            var eggGO = MakeGO("EggPanel", content.T());
            Stretch(eggGO.RT());
            var eggScript = eggGO.AddComponent<RPG.UI.PetEgg.UIPetEggPanel>();
            WireEggPanel(eggGO.T(), eggScript);
            eggGO.SetActive(false);

            // ── Skill Tree Panel (Tab 4) ──────────────────────────────
            var skillTreeGO = MakeGO("SkillTreePanel", content.T());
            Stretch(skillTreeGO.RT());
            var skillTreeScript = skillTreeGO.AddComponent<RPG.UI.SkillTree.UISkillTreePanel>();
            WireSkillTreePanel(skillTreeGO.T(), skillTreeScript);
            skillTreeGO.SetActive(false);

            // ── Wire UIProfilePanel ────────────────────────────────────
            var so = new SerializedObject(panelScript);
            Set(so, "profilePanelRoot", root);
            Set(so, "closeButton",      closeBtn);
            Set(so, "infoTabBtn",       infoBtn);
            Set(so, "petTabBtn",        petBtn);
            Set(so, "eggTabBtn",        eggBtn);
            Set(so, "skillTreeTabBtn",  skillTreeBtn);
            Set(so, "infoTabHL",        infoHL);
            Set(so, "petTabHL",         petHL);
            Set(so, "eggTabHL",         eggHL);
            Set(so, "skillTreeTabHL",   skillTreeHL);
            Set(so, "infoPanel",        infoScript);
            Set(so, "petPanel",         petScript);
            Set(so, "eggPanel",         eggScript);
            Set(so, "skillTreePanel",   skillTreeScript);
            so.ApplyModifiedProperties();

            // Save Prefab Asset to overwrite old prefab file and sync Scene with Prefab
            const string prefabPath = "Assets/Prefabs/TuitenDu/Profiel/UI_ProfilePanel.prefab";
            EnsureFolder("Assets/Prefabs/TuitenDu/Profiel");
            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);

            Selection.activeGameObject = root;
            EditorUtility.DisplayDialog("✅ Thành Công", "Đã khởi tạo & đồng bộ Prefab UI Profile Panel chuẩn thành công!", "OK");
        }

        /* ═══════════════════════════════════════════════════════════════
         *  HEADER
         * ═════════════════════════════════════════════════════════════ */
        static (Button closeBtn, TMP_Text title) BuildHeader(Transform parent)
        {
            var hdr = Img("Header", parent, HEADER);
            var rt  = hdr.RT();
            rt.anchorMin = new Vector2(0, 1); rt.anchorMax = new Vector2(1, 1);
            rt.pivot     = new Vector2(0.5f, 1);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(0, 75);

            // Title
            var title = TMP("TitleText", hdr.T(), "THÔNG TIN NHÂN VẬT", 36, GOLD, bold: true, align: TextAlignmentOptions.Center);
            Stretch(title.GetComponent<RectTransform>());

            // Close button
            var closeGO = Btn("CloseButton", hdr.T(), "✕", RED, 32);
            var cRT = closeGO.RT();
            cRT.anchorMin = new Vector2(1, 0.5f); cRT.anchorMax = new Vector2(1, 0.5f);
            cRT.pivot     = new Vector2(1, 0.5f);
            cRT.anchoredPosition = new Vector2(-12, 0);
            cRT.sizeDelta = new Vector2(64, 64);

            return (closeGO.GetComponent<Button>(), title);
        }

        /* ═══════════════════════════════════════════════════════════════
         *  SIDEBAR — 4 tabs
         * ═════════════════════════════════════════════════════════════ */
        static (Button infoBtn, Image infoHL, Button petBtn, Image petHL, Button eggBtn, Image eggHL, Button skillTreeBtn, Image skillTreeHL) BuildSidebar(Transform parent)
        {
            var sb = Img("Sidebar", parent, SIDEBAR);
            var rt = sb.RT();
            rt.anchorMin = new Vector2(0, 0); rt.anchorMax = new Vector2(0, 1);
            rt.pivot     = new Vector2(0, 0.5f);
            rt.anchoredPosition = new Vector2(0, -37.5f);
            rt.sizeDelta = new Vector2(230, -75);

            var vlg = sb.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(12, 12, 20, 20);
            vlg.spacing = 16;
            vlg.childControlWidth = true;
            vlg.childControlHeight = false;
            vlg.childForceExpandWidth = true;

            var (infoBtn, infoHL)           = TabBtn("InfoTabBtn",      sb.T(), "  Thông Tin", BLUE,    active: true);
            var (petBtn,  petHL)            = TabBtn("PetTabBtn",       sb.T(), "  Linh Thú",  SIDEBAR, active: false);
            var (eggBtn,  eggHL)            = TabBtn("EggTabBtn",       sb.T(), "  Ấp Trứng",  SIDEBAR, active: false);
            var (skillTreeBtn, skillTreeHL) = TabBtn("SkillTreeTabBtn", sb.T(), "  Kỹ Năng",   SIDEBAR, active: false);

            return (infoBtn, infoHL, petBtn, petHL, eggBtn, eggHL, skillTreeBtn, skillTreeHL);
        }

        static (Button btn, Image highlight) TabBtn(string name, Transform parent, string label, Color bg, bool active)
        {
            var go = Btn(name, parent, label, bg, 24);
            var le = go.AddComponent<LayoutElement>();
            le.preferredHeight = 74; le.minHeight = 74;
            var txt = go.GetComponentInChildren<TMP_Text>();
            if (txt != null) txt.alignment = TextAlignmentOptions.Left;

            if (active)
            {
                var dot = MakeGO("ActiveDot", go.T());
                var dRT = dot.RT();
                dRT.anchorMin = new Vector2(1, 0.5f); dRT.anchorMax = new Vector2(1, 0.5f);
                dRT.pivot = new Vector2(1, 0.5f);
                dRT.anchoredPosition = new Vector2(-12, 0); dRT.sizeDelta = new Vector2(10, 10);
                var dImg = dot.AddComponent<Image>();
                dImg.color = GOLD;
            }
            return (go.GetComponent<Button>(), go.GetComponent<Image>());
        }

        /* ═══════════════════════════════════════════════════════════════
         *  INFO PANEL WIRING
         *  Left 39%  : Character Card
         *  Right 61% : Points Header + Stat Allocation ScrollView + Detail Grid
         * ═════════════════════════════════════════════════════════════ */
        static void WireInfoPanel(Transform parent, UIProfileInfoPanel script)
        {
            var so = new SerializedObject(script);

            /* ─── Left: Character Card (0..39%) ───────────────────────── */
            var left = Img("CharCard", parent, PANEL);
            SetAnchors(left.RT(), 0f, 0f, 0.39f, 1f, pad: new RectOffset(10, 5, 10, 10));

            // TopRow: Class Icon + Name + Level + Class Badge
            var topRow = MakeGO("TopRow", left.T());
            var topRT  = topRow.RT();
            topRT.anchorMin = new Vector2(0, 1); topRT.anchorMax = new Vector2(1, 1);
            topRT.pivot = new Vector2(0.5f, 1);
            topRT.anchoredPosition = new Vector2(0, -10); topRT.sizeDelta = new Vector2(0, 54);
            var topHlg = topRow.AddComponent<HorizontalLayoutGroup>();
            topHlg.padding = new RectOffset(10, 10, 0, 0);
            topHlg.spacing = 10; topHlg.childForceExpandHeight = true;

            var classIconGO = Img("ClassIcon", topRow.T(), new Color(0.3f,0.35f,0.55f,1));
            var ciLE = classIconGO.AddComponent<LayoutElement>(); ciLE.preferredWidth = 48; ciLE.minWidth = 48;

            var nameCol = MakeGO("NameCol", topRow.T());
            nameCol.AddComponent<LayoutElement>().flexibleWidth = 1;
            var nameVlg = nameCol.AddComponent<VerticalLayoutGroup>();
            nameVlg.childControlHeight = false; nameVlg.childForceExpandWidth = true;
            nameVlg.spacing = 2;

            var charName = TMP("CharNameText", nameCol.T(), "Nhân Vật", 26, Color.white, bold: true);
            charName.gameObject.AddComponent<LayoutElement>().preferredHeight = 30;

            var levelTxt = TMP("LevelText", nameCol.T(), "Lv. 1", 20, new Color(0.7f,0.9f,1f,1));
            levelTxt.gameObject.AddComponent<LayoutElement>().preferredHeight = 24;

            var classBadge = Img("ClassBadge", topRow.T(), new Color(0.25f,0.5f,0.85f,1));
            var cbLE = classBadge.AddComponent<LayoutElement>(); cbLE.preferredWidth = 100; cbLE.minWidth = 70;
            var classNameTxt = TMP("ClassText", classBadge.T(), "Swordsman", 18, Color.white, bold: true, align: TextAlignmentOptions.Center);
            Stretch(classNameTxt.GetComponent<RectTransform>());

            Set(so, "charNameText",  charName);
            Set(so, "levelText",     levelTxt);
            Set(so, "classText",     classNameTxt);

            // EXP row
            var expRow = MakeGO("ExpRow", left.T());
            var expRT  = expRow.RT();
            expRT.anchorMin = new Vector2(0, 1); expRT.anchorMax = new Vector2(1, 1);
            expRT.pivot = new Vector2(0.5f, 1);
            expRT.anchoredPosition = new Vector2(0, -68); expRT.sizeDelta = new Vector2(-20, 36);

            var expLabel = TMP("ExpLabel", expRow.T(), "EXP", 18, new Color(0.85f,0.85f,0.85f,1));
            var expLRT = expLabel.GetComponent<RectTransform>();
            expLRT.anchorMin = Vector2.zero; expLRT.anchorMax = new Vector2(0.14f, 1);
            expLRT.offsetMin = expLRT.offsetMax = Vector2.zero;

            var expSliderGO = MakeSlider("ExpSlider", expRow.T(), new Color(0.25f,0.75f,0.4f,1));
            var esRT = expSliderGO.GetComponent<RectTransform>();
            esRT.anchorMin = new Vector2(0.15f, 0.2f); esRT.anchorMax = new Vector2(0.70f, 0.8f);
            esRT.offsetMin = esRT.offsetMax = Vector2.zero;

            var expTxt = TMP("ExpText", expRow.T(), "0 / 100", 18, new Color(0.85f,0.85f,0.85f,1), align: TextAlignmentOptions.Right);
            var etRT = expTxt.GetComponent<RectTransform>();
            etRT.anchorMin = new Vector2(0.71f, 0); etRT.anchorMax = Vector2.one;
            etRT.offsetMin = etRT.offsetMax = Vector2.zero;

            Set(so, "expText",   expTxt);
            Set(so, "expSlider", expSliderGO.GetComponent<Slider>());

            // Avatar (large art)
            var avatar = Img("AvatarImage", left.T(), new Color(0.2f,0.25f,0.4f,1));
            var avRT   = avatar.RT();
            avRT.anchorMin = new Vector2(0, 0.32f); avRT.anchorMax = new Vector2(1, 0.86f);
            avRT.offsetMin = new Vector2(10, 0); avRT.offsetMax = new Vector2(-10, 0);
            Set(so, "avatarImage", avatar.GetComponent<Image>());

            // Combat Power row
            var cpRow = MakeGO("CombatPowerRow", left.T());
            var cpRT  = cpRow.RT();
            cpRT.anchorMin = new Vector2(0, 0.29f); cpRT.anchorMax = new Vector2(1, 0.29f);
            cpRT.pivot = new Vector2(0.5f, 1); cpRT.anchoredPosition = Vector2.zero; cpRT.sizeDelta = new Vector2(-20, 38);

            var cpLabel = TMP("CpLabel", cpRow.T(), "⚔ Lực Chiến", 22, new Color(1f,0.85f,0.3f,1), bold: true);
            var cpLRT = cpLabel.GetComponent<RectTransform>();
            cpLRT.anchorMin = Vector2.zero; cpLRT.anchorMax = new Vector2(0.55f, 1); cpLRT.offsetMin = cpLRT.offsetMax = Vector2.zero;

            var cpVal = TMP("CombatPowerText", cpRow.T(), "0", 28, GOLD, bold: true, align: TextAlignmentOptions.Right);
            var cpVRT = cpVal.GetComponent<RectTransform>();
            cpVRT.anchorMin = new Vector2(0.56f, 0); cpVRT.anchorMax = Vector2.one; cpVRT.offsetMin = cpVRT.offsetMax = Vector2.zero;
            Set(so, "combatPowerText", cpVal);

            // HP bar
            var hpRow = StatBar("HpRow", left.T(), "❤ HP", new Color(0.85f,0.25f,0.25f,1),
                anchorY: 0.21f, rowH: 34, out TMP_Text hpTxt, out Slider hpSlider);
            Set(so, "hpText",   hpTxt);
            Set(so, "hpSlider", hpSlider);

            // MP bar
            var mpRow = StatBar("MpRow", left.T(), "⚡ MP", new Color(0.25f,0.45f,0.9f,1),
                anchorY: 0.10f, rowH: 34, out TMP_Text mpTxt, out Slider mpSlider);
            Set(so, "mpText",   mpTxt);
            Set(so, "mpSlider", mpSlider);

            /* ─── Right: Stat Alloc ScrollView + Detail Grid (39%..100%) ─ */
            var right = Img("RightPanel", parent, PANEL);
            SetAnchors(right.RT(), 0.39f, 0f, 1f, 1f, pad: new RectOffset(5, 10, 10, 10));

            // Points Header
            var phRow = MakeGO("PointsHeader", right.T());
            var phRT  = phRow.RT();
            phRT.anchorMin = new Vector2(0, 1); phRT.anchorMax = new Vector2(1, 1);
            phRT.pivot = new Vector2(0.5f, 1); phRT.anchoredPosition = new Vector2(0, -8); phRT.sizeDelta = new Vector2(-10, 48);

            var phIcon = Img("PointsIcon", phRow.T(), GOLD);
            var piRT = phIcon.RT();
            piRT.anchorMin = new Vector2(0, 0.1f); piRT.anchorMax = new Vector2(0, 0.9f);
            piRT.pivot = new Vector2(0, 0.5f); piRT.anchoredPosition = new Vector2(4, 0); piRT.sizeDelta = new Vector2(32, 0);

            var phLabel = TMP("PointsLabel", phRow.T(), "Điểm Chỉ Số", 24, new Color(1f,0.9f,0.5f,1), bold: true);
            var plRT = phLabel.GetComponent<RectTransform>();
            plRT.anchorMin = Vector2.zero; plRT.anchorMax = new Vector2(0.45f, 1);
            plRT.offsetMin = new Vector2(42, 0); plRT.offsetMax = Vector2.zero;

            var pointsVal = TMP("AvailablePointsText", phRow.T(), "0", 34, GOLD, bold: true, align: TextAlignmentOptions.Center);
            var pvRT = pointsVal.GetComponent<RectTransform>();
            pvRT.anchorMin = new Vector2(0.46f, 0); pvRT.anchorMax = new Vector2(0.64f, 1);
            pvRT.offsetMin = pvRT.offsetMax = Vector2.zero;
            Set(so, "availablePointsText", pointsVal);

            var resetBtnGO = Btn("ResetButton", phRow.T(), "↺ Đặt Lại", new Color(0.2f,0.3f,0.55f,1), 18);
            var rbRT = resetBtnGO.RT();
            rbRT.anchorMin = new Vector2(0.64f, 0.05f); rbRT.anchorMax = new Vector2(0.81f, 0.95f);
            rbRT.offsetMin = rbRT.offsetMax = Vector2.zero;
            Set(so, "resetButton", resetBtnGO.GetComponent<Button>());

            var confirmBtnGO = Btn("ConfirmButton", phRow.T(), "✓ Xác Nhận", new Color(0.15f,0.55f,0.25f,1), 18);
            var cbRT = confirmBtnGO.RT();
            cbRT.anchorMin = new Vector2(0.82f, 0.05f); cbRT.anchorMax = new Vector2(1f, 0.95f);
            cbRT.offsetMin = cbRT.offsetMax = Vector2.zero;
            Set(so, "confirmButton", confirmBtnGO.GetComponent<Button>());

            // Stat Allocation ScrollView (Top-Right: anchor 0.44 to 1.0)
            var (allocSV, allocContent) = MakeScrollView("AllocScroll", right.T(),
                anchorMin: new Vector2(0, 0.44f), anchorMax: new Vector2(1, 1f),
                offsetMin: new Vector2(6, 0),    offsetMax: new Vector2(-6, -60));

            var allocPrefab = EnsureAllocRowPrefab();
            Set(so, "allocContainer", allocContent.transform);
            Set(so, "allocRowPrefab", allocPrefab);

            // Section "Chỉ Số Chi Tiết" (Bottom-Right: anchor 0 to 0.44)
            var detailHdr = TMP("DetailHeader", right.T(), "Chỉ Số Chi Tiết", 22, GOLD, bold: true);
            var dhRT = detailHdr.GetComponent<RectTransform>();
            dhRT.anchorMin = new Vector2(0, 0.44f); dhRT.anchorMax = new Vector2(1, 0.44f);
            dhRT.pivot = new Vector2(0.5f, 1);
            dhRT.anchoredPosition = new Vector2(0, -4); dhRT.sizeDelta = new Vector2(-10, 30);

            // 2-column Grid Container
            var gridGO = MakeGO("DetailGrid", right.T());
            var gridRT = gridGO.RT();
            gridRT.anchorMin = new Vector2(0, 0); gridRT.anchorMax = new Vector2(1, 0.44f);
            gridRT.offsetMin = new Vector2(6, 48); gridRT.offsetMax = new Vector2(-6, -34);

            var glg = gridGO.AddComponent<GridLayoutGroup>();
            glg.cellSize       = new Vector2(430, 48);
            glg.constraint     = GridLayoutGroup.Constraint.FixedColumnCount;
            glg.constraintCount = 2;
            glg.spacing        = new Vector2(16, 8);
            glg.childAlignment = TextAnchor.UpperLeft;

            var detailPrefab = EnsureDetailRowPrefab();
            Set(so, "detailContainer", gridGO.transform);
            Set(so, "detailRowPrefab", detailPrefab);

            // Info Note at bottom
            var noteGO = Img("InfoNote", right.T(), new Color(0.1f,0.15f,0.28f,0.8f));
            var noteRT = noteGO.RT();
            noteRT.anchorMin = new Vector2(0, 0); noteRT.anchorMax = new Vector2(1, 0);
            noteRT.pivot = new Vector2(0.5f, 0); noteRT.anchoredPosition = new Vector2(0, 6); noteRT.sizeDelta = new Vector2(-10, 40);
            var noteTxt = TMP("NoteText", noteGO.T(),
                "ℹ  Điểm chỉ số nhận được khi lên cấp. Cuộn danh sách trên để phân bổ điểm.", 15,
                new Color(0.75f,0.8f,0.9f,1), align: TextAlignmentOptions.Left);
            noteTxt.textWrappingMode = TextWrappingModes.NoWrap;
            noteTxt.overflowMode = TextOverflowModes.Ellipsis;
            Stretch(noteTxt.GetComponent<RectTransform>());

            so.ApplyModifiedProperties();
        }

        /* ═══════════════════════════════════════════════════════════════
         *  PET PANEL WIRING
         * ═════════════════════════════════════════════════════════════ */
        static void WirePetPanel(Transform parent, UIPetPanel script)
        {
            var so = new SerializedObject(script);

            /* ─── Left 32%: Pet Card ──────────────────────────────────── */
            var leftCard = Img("PetCard", parent, PANEL);
            SetAnchors(leftCard.RT(), 0f, 0f, 0.32f, 1f, pad: new RectOffset(10, 5, 10, 10));

            var ptRow = MakeGO("PetTopRow", leftCard.T());
            var ptRT  = ptRow.RT();
            ptRT.anchorMin = new Vector2(0, 1); ptRT.anchorMax = new Vector2(1, 1);
            ptRT.pivot = new Vector2(0.5f, 1); ptRT.anchoredPosition = new Vector2(0, -8); ptRT.sizeDelta = new Vector2(-12, 60);
            var ptHlg = ptRow.AddComponent<HorizontalLayoutGroup>();
            ptHlg.spacing = 10; ptHlg.childControlHeight = true; ptHlg.childForceExpandHeight = false;
            ptHlg.padding = new RectOffset(4, 4, 0, 0);

            var thumb = Img("PetThumb", ptRow.T(), new Color(0.2f,0.25f,0.45f,1));
            var thLE = thumb.AddComponent<LayoutElement>(); thLE.preferredWidth = 58; thLE.minWidth = 58;
            Set(so, "petThumb", thumb.GetComponent<Image>());

            var nameCol = MakeGO("PetNameCol", ptRow.T());
            nameCol.AddComponent<LayoutElement>().flexibleWidth = 1;
            var ncVlg = nameCol.AddComponent<VerticalLayoutGroup>();
            ncVlg.childControlHeight = false; ncVlg.childForceExpandWidth = true; ncVlg.spacing = 4;

            var petNameTxt = TMP("PetNameText", nameCol.T(), "Tiểu Băng Long", 22, Color.white, bold: true);
            petNameTxt.gameObject.AddComponent<LayoutElement>().preferredHeight = 28;
            Set(so, "petNameText", petNameTxt);

            var badgeRow = MakeGO("BadgeRow", nameCol.T());
            badgeRow.AddComponent<LayoutElement>().preferredHeight = 24;
            var brHlg = badgeRow.AddComponent<HorizontalLayoutGroup>();
            brHlg.spacing = 6; brHlg.childControlHeight = true; brHlg.childForceExpandHeight = false;

            var rarityBg = Img("RarityBg", badgeRow.T(), new Color(0.1f,0.65f,0.65f,1));
            rarityBg.AddComponent<LayoutElement>().preferredWidth = 58;
            var rarityTxt = TMP("RarityText", rarityBg.T(), "Hiếm", 15, Color.white, bold: true, align: TextAlignmentOptions.Center);
            Stretch(rarityTxt.GetComponent<RectTransform>());
            Set(so, "petRarityText", rarityTxt);

            var levelBg = Img("LevelBg", badgeRow.T(), new Color(0.3f,0.35f,0.55f,1));
            levelBg.AddComponent<LayoutElement>().preferredWidth = 58;
            var levelTxt = TMP("PetLevelText", levelBg.T(), "Cấp 1", 15, Color.white, bold: true, align: TextAlignmentOptions.Center);
            Stretch(levelTxt.GetComponent<RectTransform>());
            Set(so, "petLevelText", levelTxt);

            var art = Img("PetLargeImage", leftCard.T(), new Color(0.15f,0.2f,0.38f,1));
            var artRT = art.RT();
            artRT.anchorMin = new Vector2(0, 0.35f); artRT.anchorMax = new Vector2(1, 0.85f);
            artRT.offsetMin = new Vector2(8, 0); artRT.offsetMax = new Vector2(-8, 0);
            Set(so, "petLargeImage", art.GetComponent<Image>());

            var descTxt = TMP("PetDescText", leftCard.T(),
                "Linh thú mang trong mình sức mạnh băng tuyết, luôn đồng hành và hỗ trợ chủ nhân.",
                16, new Color(0.78f,0.82f,0.92f,1), align: TextAlignmentOptions.Left);
            descTxt.textWrappingMode = TextWrappingModes.Normal;
            var deRT = descTxt.GetComponent<RectTransform>();
            deRT.anchorMin = new Vector2(0, 0.20f); deRT.anchorMax = new Vector2(1, 0.34f);
            deRT.offsetMin = new Vector2(8, 0); deRT.offsetMax = new Vector2(-8, 0);
            Set(so, "petDescText", descTxt);

            var skillSect = Img("SkillSection", leftCard.T(), new Color(0.1f,0.14f,0.28f,1));
            var ssRT = skillSect.RT();
            ssRT.anchorMin = new Vector2(0, 0); ssRT.anchorMax = new Vector2(1, 0.19f);
            ssRT.offsetMin = new Vector2(8, 8); ssRT.offsetMax = new Vector2(-8, 0);

            var skillHdr = TMP("SkillHeader", skillSect.T(), "⊙ Kỹ Năng Linh Thú", 17, new Color(1f,0.85f,0.4f,1), bold: true);
            var shRT = skillHdr.GetComponent<RectTransform>();
            shRT.anchorMin = new Vector2(0, 1); shRT.anchorMax = new Vector2(1, 1);
            shRT.pivot = new Vector2(0.5f, 1); shRT.anchoredPosition = new Vector2(0, -4); shRT.sizeDelta = new Vector2(-8, 24);

            var skillNameTxt = TMP("SkillNameText", skillSect.T(), "Lời Chúc Băng Tuyết", 18, Color.white, bold: true);
            var snRT = skillNameTxt.GetComponent<RectTransform>();
            snRT.anchorMin = new Vector2(0, 0.5f); snRT.anchorMax = new Vector2(0.65f, 1f);
            snRT.offsetMin = new Vector2(8, 0); snRT.offsetMax = Vector2.zero;
            Set(so, "skillNameText", skillNameTxt);

            var activeTag = Img("ActiveTag", skillSect.T(), new Color(0.1f,0.6f,0.2f,1));
            var atRT = activeTag.RT();
            atRT.anchorMin = new Vector2(0.66f, 0.52f); atRT.anchorMax = new Vector2(1f, 1f);
            atRT.offsetMin = new Vector2(0, 2); atRT.offsetMax = new Vector2(-6, -2);
            var atTxt = TMP("ActiveTagText", activeTag.T(), "Đang hoạt động", 14, Color.white, align: TextAlignmentOptions.Center);
            Stretch(atTxt.GetComponent<RectTransform>());
            Set(so, "skillActiveTag", activeTag);

            var skillDescTxt = TMP("SkillDescText", skillSect.T(), "Tăng chỉ số chủ nhân khi đồng hành.", 15, new Color(0.75f,0.8f,0.9f,1));
            skillDescTxt.textWrappingMode = TextWrappingModes.Normal;
            var sdRT = skillDescTxt.GetComponent<RectTransform>();
            sdRT.anchorMin = new Vector2(0, 0); sdRT.anchorMax = new Vector2(1, 0.5f);
            sdRT.offsetMin = new Vector2(8, 2); sdRT.offsetMax = new Vector2(-8, 0);
            Set(so, "skillDescText", skillDescTxt);

            /* ─── Middle 36%: Chỉ Số Tăng Thêm + Đồng Hành ──────────── */
            var mid = Img("MidPanel", parent, PANEL);
            SetAnchors(mid.RT(), 0.32f, 0f, 0.67f, 1f, pad: new RectOffset(5, 5, 10, 10));

            var bonusHdr = TMP("BonusHeader", mid.T(), "Chỉ Số Tăng Thêm", 22, GOLD, bold: true);
            var bhRT = bonusHdr.GetComponent<RectTransform>();
            bhRT.anchorMin = new Vector2(0, 1); bhRT.anchorMax = new Vector2(1, 1);
            bhRT.pivot = new Vector2(0.5f, 1); bhRT.anchoredPosition = new Vector2(0, -6); bhRT.sizeDelta = new Vector2(-8, 28);

            var (_, bonusContent) = MakeScrollView("BonusScroll", mid.T(),
                anchorMin: new Vector2(0, 0.38f), anchorMax: new Vector2(1, 1f),
                offsetMin: new Vector2(4, -38),  offsetMax: new Vector2(-4, -38));
            Set(so, "bonusContent",   bonusContent.transform);
            Set(so, "bonusRowPrefab", EnsureBonusRowPrefab());

            var bonusNote = Img("BonusNote", mid.T(), new Color(0.1f,0.14f,0.26f,0.9f));
            var bnRT = bonusNote.RT();
            bnRT.anchorMin = new Vector2(0, 0.27f); bnRT.anchorMax = new Vector2(1, 0.37f);
            bnRT.offsetMin = new Vector2(4, 0); bnRT.offsetMax = new Vector2(-4, 0);
            var bnTxt = TMP("BonusNoteText", bonusNote.T(),
                "ℹ  Chỉ số cộng thêm từ Linh Thú sẽ áp dụng khi linh thú đang đồng hành.", 14,
                new Color(0.75f,0.8f,0.9f,1), align: TextAlignmentOptions.Left);
            bnTxt.textWrappingMode = TextWrappingModes.Normal;
            Stretch(bnTxt.GetComponent<RectTransform>());

            var dhSect = Img("DongHanhSection", mid.T(), new Color(0.1f,0.14f,0.26f,0.9f));
            var dhRT = dhSect.RT();
            dhRT.anchorMin = new Vector2(0, 0.12f); dhRT.anchorMax = new Vector2(1, 0.26f);
            dhRT.offsetMin = new Vector2(4, 0); dhRT.offsetMax = new Vector2(-4, 0);

            var dhHdr = TMP("DongHanhHeader", dhSect.T(), "Đồng Hành", 20, GOLD, bold: true);
            var dhhRT = dhHdr.GetComponent<RectTransform>();
            dhhRT.anchorMin = new Vector2(0, 1); dhhRT.anchorMax = new Vector2(1, 1);
            dhhRT.pivot = new Vector2(0.5f, 1); dhhRT.anchoredPosition = new Vector2(0, -4); dhhRT.sizeDelta = new Vector2(-8, 24);

            var dhIcon = Img("DongHanhPetIcon", dhSect.T(), new Color(0.2f,0.25f,0.45f,1));
            var dhiRT = dhIcon.RT();
            dhiRT.anchorMin = new Vector2(0, 0.05f); dhiRT.anchorMax = new Vector2(0, 0.95f);
            dhiRT.pivot = new Vector2(0, 0.5f); dhiRT.anchoredPosition = new Vector2(8, 0); dhiRT.sizeDelta = new Vector2(54, 0);
            Set(so, "dongHanhPetIcon", dhIcon.GetComponent<Image>());

            var dhStatus = TMP("DongHanhStatusText", dhSect.T(), "Hiện đang đồng hành  ✓", 18, new Color(0.3f,0.9f,0.5f,1), bold: true);
            var dhsRT = dhStatus.GetComponent<RectTransform>();
            dhsRT.anchorMin = new Vector2(0, 0.05f); dhsRT.anchorMax = new Vector2(1, 0.95f);
            dhsRT.offsetMin = new Vector2(70, 0); dhsRT.offsetMax = new Vector2(-6, 0);
            Set(so, "dongHanhStatusText", dhStatus);

            var doiBtn = Btn("DoiLinhThuButton", mid.T(), "Đổi Linh Thú", BLUE, 24);
            var dbRT   = doiBtn.RT();
            dbRT.anchorMin = new Vector2(0, 0); dbRT.anchorMax = new Vector2(1, 0.11f);
            dbRT.offsetMin = new Vector2(4, 4); dbRT.offsetMax = new Vector2(-4, 0);
            Set(so, "doiLinhThuButton", doiBtn.GetComponent<Button>());

            /* ─── Right 33%: Danh Sách Linh Thú ──────────────────────── */
            var right = Img("PetListPanel", parent, PANEL);
            SetAnchors(right.RT(), 0.67f, 0f, 1f, 1f, pad: new RectOffset(5, 10, 10, 10));

            var listHdrRow = MakeGO("ListHdrRow", right.T());
            var lhRT = listHdrRow.RT();
            lhRT.anchorMin = new Vector2(0, 1); lhRT.anchorMax = new Vector2(1, 1);
            lhRT.pivot = new Vector2(0.5f, 1); lhRT.anchoredPosition = new Vector2(0, -6); lhRT.sizeDelta = new Vector2(-8, 30);
            var lhHlg = listHdrRow.AddComponent<HorizontalLayoutGroup>();
            lhHlg.childForceExpandWidth = false; lhHlg.childForceExpandHeight = true;

            var listHdrTxt = TMP("ListHeader", listHdrRow.T(), "Danh Sách Linh Thú", 20, GOLD, bold: true);
            listHdrTxt.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;

            var countTxt = TMP("PetCountText", listHdrRow.T(), "0/0", 18, new Color(0.75f,0.8f,0.9f,1), align: TextAlignmentOptions.Right);
            countTxt.gameObject.AddComponent<LayoutElement>().preferredWidth = 44;
            Set(so, "petCountText", countTxt);

            var (_, listContent) = MakeScrollView("PetListScroll", right.T(),
                anchorMin: new Vector2(0, 0), anchorMax: new Vector2(1, 1f),
                offsetMin: new Vector2(4, 4),  offsetMax: new Vector2(-4, -40));
            Set(so, "petListContent",  listContent.transform);
            Set(so, "petSlotPrefab",   EnsurePetSlotPrefab());

            so.ApplyModifiedProperties();
        }

        /* ═══════════════════════════════════════════════════════════════
         *  EGG PANEL WIRING (Tab 3)
         * ═════════════════════════════════════════════════════════════ */
        static void WireEggPanel(Transform parent, RPG.UI.PetEgg.UIPetEggPanel script)
        {
            var panelSO = new SerializedObject(script);

            // Khung 3 máy ấp (Top 65%)
            var incBox = Img("IncubationContainer", parent, PANEL);
            SetAnchors(incBox.RT(), 0f, 0.35f, 1f, 1f, pad: new RectOffset(10, 10, 10, 10));

            var incHdr = TMP("IncHeader", incBox.T(), "MÁY ẤP TRỨNG LINH THÚ", 24, GOLD, bold: true);
            var ihRT = incHdr.GetComponent<RectTransform>();
            ihRT.anchorMin = new Vector2(0, 1); ihRT.anchorMax = new Vector2(1, 1);
            ihRT.pivot = new Vector2(0.5f, 1); ihRT.anchoredPosition = new Vector2(0, -6); ihRT.sizeDelta = new Vector2(-10, 30);

            var slotsRow = MakeGO("SlotsRow", incBox.T());
            var srRT = slotsRow.RT();
            srRT.anchorMin = new Vector2(0, 0); srRT.anchorMax = new Vector2(1, 1);
            srRT.offsetMin = new Vector2(10, 10); srRT.offsetMax = new Vector2(-10, -40);

            var hlg = slotsRow.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 20; hlg.childControlWidth = true; hlg.childControlHeight = true; hlg.childForceExpandWidth = true; hlg.childForceExpandHeight = true;

            RPG.UI.PetEgg.UIPetEggSlot[] slots = new RPG.UI.PetEgg.UIPetEggSlot[3];
            for (int i = 0; i < 3; i++)
            {
                slots[i] = CreateIncubatorSlotUI(slotsRow.transform, i);
            }

            // Khung Túi Trứng Chưa Ấp (Bottom 35%)
            var invBox = Img("EggInventoryBox", parent, PANEL);
            SetAnchors(invBox.RT(), 0f, 0f, 1f, 0.35f, pad: new RectOffset(10, 10, 10, 5));

            var invHdr = TMP("InvHeader", invBox.T(), "TÚI TRỨNG CHƯA ẤP (Click trứng để đặt vào máy ấp)", 20, GOLD, bold: true);
            var invhRT = invHdr.GetComponent<RectTransform>();
            invhRT.anchorMin = new Vector2(0, 1); invhRT.anchorMax = new Vector2(1, 1);
            invhRT.pivot = new Vector2(0.5f, 1); invhRT.anchoredPosition = new Vector2(0, -6); invhRT.sizeDelta = new Vector2(-10, 26);

            var listContainer = MakeGO("EggListContainer", invBox.T());
            var lcRT = listContainer.RT();
            lcRT.anchorMin = Vector2.zero; lcRT.anchorMax = Vector2.one;
            lcRT.offsetMin = new Vector2(10, 10); lcRT.offsetMax = new Vector2(-10, -35);

            var listHlg = listContainer.AddComponent<HorizontalLayoutGroup>();
            listHlg.spacing = 12; listHlg.childControlWidth = false; listHlg.childControlHeight = false;

            var emptyTxt = TMP("EmptyText", invBox.T(), "Chưa có trứng nào trong túi", 18, new Color(0.6f,0.65f,0.75f,1), align: TextAlignmentOptions.Center);
            Stretch(emptyTxt.GetComponent<RectTransform>());

            SerializedProperty slotsProp = panelSO.FindProperty("incubatorSlots");
            slotsProp.ClearArray();
            for (int i = 0; i < 3; i++)
            {
                slotsProp.InsertArrayElementAtIndex(i);
                slotsProp.GetArrayElementAtIndex(i).objectReferenceValue = slots[i];
            }
            panelSO.FindProperty("eggListContainer").objectReferenceValue = listContainer.transform;
            panelSO.FindProperty("emptyEggText").objectReferenceValue = emptyTxt;
            panelSO.ApplyModifiedProperties();
        }

        static RPG.UI.PetEgg.UIPetEggSlot CreateIncubatorSlotUI(Transform parent, int index)
        {
            var slotObj = MakeGO($"IncubatorSlot_{index + 1}", parent);
            var img = slotObj.AddComponent<Image>(); img.color = ROW;

            var titleTxt = TMP("SlotTitle", slotObj.T(), $"Máy Ấp {index + 1}", 20, Color.white, bold: true, align: TextAlignmentOptions.Center);
            var tRT = titleTxt.GetComponent<RectTransform>();
            tRT.anchorMin = new Vector2(0, 1); tRT.anchorMax = new Vector2(1, 1);
            tRT.pivot = new Vector2(0.5f, 1); tRT.anchoredPosition = new Vector2(0, -10); tRT.sizeDelta = new Vector2(0, 30);

            var eggIconGO = Img("EggIcon", slotObj.T(), new Color(0.2f, 0.25f, 0.45f, 1));
            var iconRT = eggIconGO.RT();
            iconRT.anchorMin = new Vector2(0.5f, 0.55f); iconRT.anchorMax = new Vector2(0.5f, 0.55f);
            iconRT.pivot = new Vector2(0.5f, 0.5f); iconRT.sizeDelta = new Vector2(80, 80);
            var eggIcon = eggIconGO.GetComponent<Image>();

            var statusTxt = TMP("StatusText", slotObj.T(), "Trống", 16, new Color(0.6f, 0.65f, 0.75f, 1), align: TextAlignmentOptions.Center);
            var sRT = statusTxt.GetComponent<RectTransform>();
            sRT.anchorMin = new Vector2(0, 0.30f); sRT.anchorMax = new Vector2(1, 0.40f);
            sRT.offsetMin = sRT.offsetMax = Vector2.zero;

            var timerTxt = TMP("TimerText", slotObj.T(), "--:--", 22, GOLD, bold: true, align: TextAlignmentOptions.Center);
            var tmRT = timerTxt.GetComponent<RectTransform>();
            tmRT.anchorMin = new Vector2(0, 0.18f); tmRT.anchorMax = new Vector2(1, 0.28f);
            tmRT.offsetMin = tmRT.offsetMax = Vector2.zero;

            var actBtnGO = Btn("ActionButton", slotObj.T(), "Nở Trứng", BLUE, 18);
            var aRT = actBtnGO.RT();
            aRT.anchorMin = new Vector2(0.15f, 0.04f); aRT.anchorMax = new Vector2(0.85f, 0.16f);
            aRT.offsetMin = aRT.offsetMax = Vector2.zero;
            actBtnGO.SetActive(false);

            var script = slotObj.AddComponent<RPG.UI.PetEgg.UIPetEggSlot>();
            var so = new SerializedObject(script);
            Set(so, "eggIcon", eggIcon);
            Set(so, "slotTitleText", titleTxt);
            Set(so, "timerText", timerTxt);
            Set(so, "statusText", statusTxt);
            Set(so, "actionButton", actBtnGO.GetComponent<Button>());
            Set(so, "buttonText", actBtnGO.GetComponentInChildren<TMP_Text>());
            so.ApplyModifiedProperties();

            return script;
        }

        /* ═══════════════════════════════════════════════════════════════
         *  PREFAB FACTORIES
         * ═════════════════════════════════════════════════════════════ */
        static UIStatAllocRow EnsureAllocRowPrefab()
        {
            const string path = "Assets/Prefabs/Canvas-UI/PF_StatAllocRow.prefab";
            EnsureFolder("Assets/Prefabs/Canvas-UI");
            var ex = AssetDatabase.LoadAssetAtPath<UIStatAllocRow>(path);
            if (ex != null) return ex;

            var go  = new GameObject("PF_StatAllocRow", typeof(RectTransform));
            var img = go.AddComponent<Image>(); img.color = ROW;
            var le  = go.AddComponent<LayoutElement>(); le.preferredHeight = 52; le.minHeight = 52;
            var row = go.AddComponent<UIStatAllocRow>();

            // Icon (left 36px)
            var icon = Img("IconImage", go.T(), new Color(0.3f,0.35f,0.55f,1));
            var iRT  = icon.RT();
            iRT.anchorMin = new Vector2(0, 0.12f); iRT.anchorMax = new Vector2(0, 0.88f);
            iRT.pivot = new Vector2(0, 0.5f); iRT.anchoredPosition = new Vector2(8, 0); iRT.sizeDelta = new Vector2(36, 0);

            // Name + Desc (left-center)
            var nameCol = MakeGO("NameCol", go.T());
            var ncRT    = nameCol.RT();
            ncRT.anchorMin = new Vector2(0, 0); ncRT.anchorMax = new Vector2(0.58f, 1);
            ncRT.offsetMin = new Vector2(50, 2); ncRT.offsetMax = new Vector2(0, -2);
            var ncVlg = nameCol.AddComponent<VerticalLayoutGroup>();
            ncVlg.childControlHeight = false; ncVlg.childForceExpandWidth = true; ncVlg.spacing = 1;

            var nameTxt = TMP("NameText", nameCol.T(), "Tấn Công Vật Lý (ATK)", 18, Color.white, bold: true);
            nameTxt.textWrappingMode = TextWrappingModes.NoWrap; nameTxt.overflowMode = TextOverflowModes.Ellipsis;
            nameTxt.gameObject.AddComponent<LayoutElement>().preferredHeight = 24;

            var descTxt = TMP("DescText", nameCol.T(), "Tăng +3 Tấn công vật lý", 13, new Color(0.7f,0.75f,0.85f,1));
            descTxt.textWrappingMode = TextWrappingModes.NoWrap; descTxt.overflowMode = TextOverflowModes.Ellipsis;
            descTxt.gameObject.AddComponent<LayoutElement>().preferredHeight = 18;

            // Value (center-right)
            var valTxt = TMP("ValueText", go.T(), "0", 22, GOLD, bold: true, align: TextAlignmentOptions.Right);
            valTxt.textWrappingMode = TextWrappingModes.NoWrap;
            var vRT = valTxt.GetComponent<RectTransform>();
            vRT.anchorMin = new Vector2(0.58f, 0); vRT.anchorMax = new Vector2(0.74f, 1);
            vRT.offsetMin = Vector2.zero; vRT.offsetMax = Vector2.zero;

            // Pending text
            var pendTxt = TMP("PendingText", go.T(), "(+0)", 16, new Color(0.35f,0.9f,0.5f,1), bold: true, align: TextAlignmentOptions.Left);
            pendTxt.textWrappingMode = TextWrappingModes.NoWrap;
            var pRT = pendTxt.GetComponent<RectTransform>();
            pRT.anchorMin = new Vector2(0.74f, 0.1f); pRT.anchorMax = new Vector2(0.87f, 0.9f);
            pRT.offsetMin = new Vector2(4, 0); pRT.offsetMax = Vector2.zero;

            // + Button
            var addBtn = Btn("AddButton", go.T(), "+", BLUE, 24);
            var aRT = addBtn.RT();
            aRT.anchorMin = new Vector2(0.88f, 0.1f); aRT.anchorMax = new Vector2(0.98f, 0.9f);
            aRT.offsetMin = aRT.offsetMax = Vector2.zero;

            var rso = new SerializedObject(row);
            Set(rso, "iconImage",   icon.GetComponent<Image>());
            Set(rso, "nameText",    nameTxt);
            Set(rso, "descText",    descTxt);
            Set(rso, "valueText",   valTxt);
            Set(rso, "pendingText", pendTxt);
            Set(rso, "addButton",   addBtn.GetComponent<Button>());
            rso.ApplyModifiedProperties();

            var pf = PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
            return pf.GetComponent<UIStatAllocRow>();
        }

        static UIStatDetailRow EnsureDetailRowPrefab()
        {
            const string path = "Assets/Prefabs/Canvas-UI/PF_StatDetailRow.prefab";
            EnsureFolder("Assets/Prefabs/Canvas-UI");
            var ex = AssetDatabase.LoadAssetAtPath<UIStatDetailRow>(path);
            if (ex != null) return ex;

            var go  = new GameObject("PF_StatDetailRow", typeof(RectTransform));
            var img = go.AddComponent<Image>(); img.color = ROWALT;
            var le  = go.AddComponent<LayoutElement>(); le.preferredHeight = 48; le.minHeight = 48;
            var row = go.AddComponent<UIStatDetailRow>();

            var iconGO = Img("Icon", go.T(), new Color(0.28f,0.45f,0.75f,1));
            var iRT = iconGO.RT();
            iRT.anchorMin = new Vector2(0, 0.5f); iRT.anchorMax = new Vector2(0, 0.5f);
            iRT.pivot = new Vector2(0, 0.5f); iRT.anchoredPosition = new Vector2(10, 0); iRT.sizeDelta = new Vector2(28, 28);

            var lbl = TMP("LabelText", go.T(), "Stat", 19, new Color(0.85f,0.9f,0.98f,1), bold: true);
            lbl.textWrappingMode = TextWrappingModes.NoWrap;
            lbl.overflowMode = TextOverflowModes.Ellipsis;
            var lRT = lbl.GetComponent<RectTransform>();
            lRT.anchorMin = new Vector2(0, 0); lRT.anchorMax = new Vector2(0.65f, 1);
            lRT.offsetMin = new Vector2(46, 0); lRT.offsetMax = Vector2.zero;

            var val = TMP("ValueText", go.T(), "0", 22, GOLD, bold: true, align: TextAlignmentOptions.Right);
            val.textWrappingMode = TextWrappingModes.NoWrap;
            var vRT = val.GetComponent<RectTransform>();
            vRT.anchorMin = new Vector2(0.65f, 0); vRT.anchorMax = Vector2.one;
            vRT.offsetMin = Vector2.zero; vRT.offsetMax = new Vector2(-8, 0);

            var rso = new SerializedObject(row);
            Set(rso, "iconImage",  iconGO.GetComponent<Image>());
            Set(rso, "labelText",  lbl);
            Set(rso, "valueText",  val);
            rso.ApplyModifiedProperties();

            var pf = PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
            return pf.GetComponent<UIStatDetailRow>();
        }

        static UIPetBonusRow EnsureBonusRowPrefab()
        {
            const string path = "Assets/Prefabs/Canvas-UI/PF_PetBonusRow.prefab";
            EnsureFolder("Assets/Prefabs/Canvas-UI");
            var ex = AssetDatabase.LoadAssetAtPath<UIPetBonusRow>(path);
            if (ex != null) return ex;

            var go  = new GameObject("PF_PetBonusRow", typeof(RectTransform));
            var img = go.AddComponent<Image>(); img.color = ROW;
            var le  = go.AddComponent<LayoutElement>(); le.preferredHeight = 54; le.minHeight = 54;
            var row = go.AddComponent<UIPetBonusRow>();

            var dot = Img("IconDot", go.T(), Color.white);
            var dRT = dot.RT();
            dRT.anchorMin = new Vector2(0, 0.2f); dRT.anchorMax = new Vector2(0, 0.8f);
            dRT.pivot = new Vector2(0, 0.5f); dRT.anchoredPosition = new Vector2(10, 0); dRT.sizeDelta = new Vector2(16, 0);

            var lbl = TMP("LabelText", go.T(), "Stat", 20, Color.white);
            lbl.textWrappingMode = TextWrappingModes.NoWrap;
            var lRT = lbl.GetComponent<RectTransform>();
            lRT.anchorMin = Vector2.zero; lRT.anchorMax = new Vector2(0.70f, 1);
            lRT.offsetMin = new Vector2(34, 0); lRT.offsetMax = Vector2.zero;

            var val = TMP("ValueText", go.T(), "+0", 22, new Color(0.3f,0.9f,0.5f,1), bold: true, align: TextAlignmentOptions.Right);
            val.textWrappingMode = TextWrappingModes.NoWrap;
            var vRT = val.GetComponent<RectTransform>();
            vRT.anchorMin = new Vector2(0.71f, 0); vRT.anchorMax = Vector2.one;
            vRT.offsetMin = Vector2.zero; vRT.offsetMax = new Vector2(-10, 0);

            var rso = new SerializedObject(row);
            Set(rso, "iconDot",    dot.GetComponent<Image>());
            Set(rso, "labelText",  lbl);
            Set(rso, "valueText",  val);
            rso.ApplyModifiedProperties();

            var pf = PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
            return pf.GetComponent<UIPetBonusRow>();
        }

        static UIPetSlot EnsurePetSlotPrefab()
        {
            const string path = "Assets/Prefabs/Canvas-UI/PF_PetSlot.prefab";
            EnsureFolder("Assets/Prefabs/Canvas-UI");
            var ex = AssetDatabase.LoadAssetAtPath<UIPetSlot>(path);
            if (ex != null) return ex;

            var go  = new GameObject("PF_PetSlot", typeof(RectTransform));
            var img = go.AddComponent<Image>(); img.color = ROW;
            var btn = go.AddComponent<Button>();
            var le  = go.AddComponent<LayoutElement>(); le.preferredHeight = 90; le.minHeight = 90;
            var slot = go.AddComponent<UIPetSlot>();

            // Icon (left 76px)
            var ico = Img("PetIconImage", go.T(), new Color(0.25f,0.3f,0.5f,1));
            var iRT = ico.RT();
            iRT.anchorMin = new Vector2(0, 0.06f); iRT.anchorMax = new Vector2(0, 0.94f);
            iRT.pivot = new Vector2(0, 0.5f); iRT.anchoredPosition = new Vector2(8, 0); iRT.sizeDelta = new Vector2(76, 0);

            // Name (top-right)
            var nameTxt = TMP("PetNameText", go.T(), "Linh Thú", 20, Color.white, bold: true);
            nameTxt.textWrappingMode = TextWrappingModes.NoWrap;
            var nRT = nameTxt.GetComponent<RectTransform>();
            nRT.anchorMin = new Vector2(0, 0.55f); nRT.anchorMax = new Vector2(1, 1f);
            nRT.offsetMin = new Vector2(92, 0); nRT.offsetMax = new Vector2(-6, -4);

            // Level (below name)
            var lvlTxt = TMP("PetLevelText", go.T(), "Lv. 1", 16, new Color(0.7f,0.75f,0.85f,1));
            lvlTxt.textWrappingMode = TextWrappingModes.NoWrap;
            var lvRT = lvlTxt.GetComponent<RectTransform>();
            lvRT.anchorMin = new Vector2(0, 0.38f); lvRT.anchorMax = new Vector2(0.5f, 0.55f);
            lvRT.offsetMin = new Vector2(92, 0); lvRT.offsetMax = Vector2.zero;

            // Rarity badge
            var rarBg = Img("RarityBg", go.T(), new Color(0.1f,0.65f,0.65f,1));
            var rbRT  = rarBg.RT();
            rbRT.anchorMin = new Vector2(0, 0.06f); rbRT.anchorMax = new Vector2(0, 0.36f);
            rbRT.pivot = new Vector2(0, 0.5f); rbRT.anchoredPosition = new Vector2(92, 0); rbRT.sizeDelta = new Vector2(58, 0);
            var rarTxt = TMP("RarityText", rarBg.T(), "Thường", 14, Color.white, align: TextAlignmentOptions.Center);
            Stretch(rarTxt.GetComponent<RectTransform>());

            // Status text
            var statusTxt = TMP("StatusText", go.T(), "Chưa đồng hành", 16, new Color(0.6f,0.63f,0.73f,1), align: TextAlignmentOptions.Right);
            statusTxt.textWrappingMode = TextWrappingModes.NoWrap;
            var stRT = statusTxt.GetComponent<RectTransform>();
            stRT.anchorMin = new Vector2(0.5f, 0.06f); stRT.anchorMax = new Vector2(1, 0.45f);
            stRT.offsetMin = Vector2.zero; stRT.offsetMax = new Vector2(-8, 0);

            // Active indicator
            var actInd = Img("ActiveIndicator", go.T(), new Color(0.2f,0.55f,0.95f,0.25f));
            Stretch(actInd.RT());
            actInd.SetActive(false);

            // Lock overlay
            var lockOv = Img("LockOverlay", go.T(), new Color(0, 0, 0, 0.65f));
            Stretch(lockOv.RT());
            lockOv.SetActive(false);

            var rso = new SerializedObject(slot);
            Set(rso, "petIconImage",          ico.GetComponent<Image>());
            Set(rso, "petNameText",           nameTxt);
            Set(rso, "petLevelText",          lvlTxt);
            Set(rso, "rarityText",            rarTxt);
            Set(rso, "rarityBg",              rarBg.GetComponent<Image>());
            Set(rso, "statusText",            statusTxt);
            Set(rso, "lockOverlayObject",     lockOv);
            Set(rso, "activeIndicatorObject", actInd);
            Set(rso, "slotButton",            btn);
            rso.ApplyModifiedProperties();

            var pf = PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
            return pf.GetComponent<UIPetSlot>();
        }

        /* ═══════════════════════════════════════════════════════════════
         *  LOW-LEVEL HELPERS
         * ═════════════════════════════════════════════════════════════ */
        static (GameObject scrollGO, GameObject contentGO) MakeScrollView(string name, Transform parent,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
        {
            var svGO = MakeGO(name, parent);
            var svRT = svGO.RT();
            svRT.anchorMin = anchorMin; svRT.anchorMax = anchorMax;
            svRT.offsetMin = offsetMin; svRT.offsetMax = offsetMax;

            var bgImg = svGO.AddComponent<Image>();
            bgImg.color = SCROLL_BG;

            var sv = svGO.AddComponent<ScrollRect>();
            sv.horizontal = false;
            sv.vertical = true;

            var vp = MakeGO("Viewport", svGO.T());
            var vpRT = vp.RT();
            Stretch(vpRT);
            var vpImg = vp.AddComponent<Image>();
            vpImg.color = Color.white;
            var mask = vp.AddComponent<Mask>();
            mask.showMaskGraphic = false;

            var content = MakeGO("Content", vp.T());
            var cRT = content.RT();
            cRT.anchorMin = new Vector2(0, 1);
            cRT.anchorMax = new Vector2(1, 1);
            cRT.pivot = new Vector2(0.5f, 1);
            cRT.anchoredPosition = Vector2.zero;
            cRT.sizeDelta = new Vector2(0, 0);

            var vlg = content.AddComponent<VerticalLayoutGroup>();
            vlg.childControlWidth = true;
            vlg.childControlHeight = false;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;
            vlg.spacing = 4;
            vlg.padding = new RectOffset(4, 4, 4, 4);

            var csf = content.AddComponent<ContentSizeFitter>();
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            sv.viewport = vpRT;
            sv.content = cRT;

            return (svGO, content);
        }

        static (GameObject scrollGO, GameObject contentGO) MakeTreeCanvasScrollView(string name, Transform parent,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
        {
            var svGO = MakeGO(name, parent);
            var svRT = svGO.RT();
            svRT.anchorMin = anchorMin; svRT.anchorMax = anchorMax;
            svRT.offsetMin = offsetMin; svRT.offsetMax = offsetMax;

            var bgImg = svGO.AddComponent<Image>();
            bgImg.color = SCROLL_BG;

            var sv = svGO.AddComponent<ScrollRect>();
            sv.horizontal = true;
            sv.vertical = true;

            var vp = MakeGO("Viewport", svGO.T());
            var vpRT = vp.RT();
            Stretch(vpRT);
            var vpImg = vp.AddComponent<Image>();
            vpImg.color = Color.white;
            var mask = vp.AddComponent<Mask>();
            mask.showMaskGraphic = false;

            var content = MakeGO("Content", vp.T());
            var cRT = content.RT();
            cRT.anchorMin = new Vector2(0.5f, 0.5f);
            cRT.anchorMax = new Vector2(0.5f, 0.5f);
            cRT.pivot = new Vector2(0.5f, 0.5f);
            cRT.anchoredPosition = Vector2.zero;
            cRT.sizeDelta = new Vector2(940, 580);

            sv.viewport = vpRT;
            sv.content = cRT;

            return (svGO, content);
        }

        static GameObject MakeGO(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return go;
        }

        static GameObject Img(string name, Transform parent, Color color, bool stretch = false)
        {
            var go  = MakeGO(name, parent);
            var img = go.AddComponent<Image>();
            img.color = color;
            if (stretch) Stretch(go.RT());
            return go;
        }

        static GameObject Btn(string name, Transform parent, string label, Color bg, int fontSize)
        {
            var go  = MakeGO(name, parent);
            var img = go.AddComponent<Image>(); img.color = bg;
            go.AddComponent<Button>();
            var txt = TMP("Text", go.T(), label, fontSize, Color.white, bold: true, align: TextAlignmentOptions.Center);
            Stretch(txt.GetComponent<RectTransform>());
            return go;
        }

        private static TMP_FontAsset cachedFontAsset;
        static TMP_FontAsset GetDefaultFontAsset()
        {
            if (cachedFontAsset != null) return cachedFontAsset;
            string[] guids = AssetDatabase.FindAssets("t:TMP_FontAsset");
            if (guids != null && guids.Length > 0)
            {
                foreach (var g in guids)
                {
                    string p = AssetDatabase.GUIDToAssetPath(g);
                    var f = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(p);
                    if (f != null)
                    {
                        cachedFontAsset = f;
                        return cachedFontAsset;
                    }
                }
            }
            return null;
        }

        static TMP_Text TMP(string name, Transform parent, string text, int size, Color color,
                            bool bold = false, TextAlignmentOptions align = TextAlignmentOptions.Left)
        {
            var go = MakeGO(name, parent);
            var tmp = go.AddComponent<TextMeshProUGUI>();
            var font = GetDefaultFontAsset();
            if (font != null) tmp.font = font;
            tmp.text = text;
            tmp.fontSize = size;
            tmp.color = color;
            tmp.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
            tmp.alignment = align;
            return tmp;
        }

        static Vector2 GetNodePosition(string nodeId)
        {
            switch (nodeId)
            {
                // -- CHIEN BINH (War) --
                case "war_t1_cobap":        return new Vector2(-215, 175);
                case "war_t1_luyenkiem":    return new Vector2(55, 175);
                case "war_t1_nhanchien":     return new Vector2(325, 175);
                case "war_t2_chimangsau":    return new Vector2(-215, 0);
                case "war_t2_luoisacben":    return new Vector2(55, 0);
                case "war_t2_thoibay":       return new Vector2(325, 0);
                case "war_t3_tuyetkyst":     return new Vector2(-80, -175);
                case "war_t3_bannangchien":  return new Vector2(325, -175);

                // -- VAN MAY (Luck) --
                case "luck_t1_nhatvang":      return new Vector2(-215, 175);
                case "luck_t1_nhatexp":       return new Vector2(55, 175);
                case "luck_t1_conmatloi":     return new Vector2(325, 175);
                case "luck_t2_tayvang":       return new Vector2(-215, 0);
                case "luck_t2_hochoinhanh":   return new Vector2(55, 0);
                case "luck_t2_vanhoi":        return new Vector2(325, 0);
                case "luck_t3_phuquy":        return new Vector2(-215, -175);
                case "luck_t3_thientai":      return new Vector2(55, -175);
                case "luck_t3_haoquangmayman":return new Vector2(325, -175);

                // -- PHONG THU (Defense) --
                case "def_t1_thechat":       return new Vector2(-215, 175);
                case "def_t1_giapday":        return new Vector2(55, 175);
                case "def_t1_giapphep":       return new Vector2(325, 175);
                case "def_t2_ychisat":        return new Vector2(-215, 0);
                case "def_t2_daday":          return new Vector2(55, 0);
                case "def_t2_hoiphuc":        return new Vector2(325, 0);
                case "def_t3_battu":          return new Vector2(-80, -175);
                case "def_t3_thanhdong":       return new Vector2(325, -175);

                // -- THAN BI (Mystic) --
                case "mystic_t1_tritue":         return new Vector2(-215, 175);
                case "mystic_t1_phepthuat":      return new Vector2(55, 175);
                case "mystic_t1_linhhonpet":     return new Vector2(325, 175);
                case "mystic_t2_dongchaymana":   return new Vector2(-215, 0);
                case "mystic_t2_phepthuatsau":   return new Vector2(55, 0);
                case "mystic_t2_ketnoilinhhon":   return new Vector2(325, 0);
                case "mystic_t3_thanphap":       return new Vector2(55, -175);
                case "mystic_t3_incubatorslot":  return new Vector2(325, -175);

                default: return Vector2.zero;
            }
        }

        static void MakeConnectorLine(string name, Transform parent, Vector2 startPos, Vector2 endPos)
        {
            var go = MakeGO(name, parent);
            var img = go.AddComponent<Image>();
            img.color = new Color(0.25f, 0.5f, 0.85f, 0.7f); // Glowing blue connector line

            var rt = go.RT();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0f, 0.5f);
            rt.anchoredPosition = startPos;

            Vector2 dir = endPos - startPos;
            float distance = dir.magnitude;
            float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;

            rt.sizeDelta = new Vector2(distance, 4);
            rt.localRotation = Quaternion.Euler(0, 0, angle);
        }

        static GameObject[] CreateBranchTreeStructure(Transform treeCanvas)
        {
            // 1. Tier Row Badges on Far Left (X = -410)
            CreateTierRowBadge("Tier1_Badge", treeCanvas, "BAC 1", "SO CAP", new Vector2(-410, 175));
            CreateTierRowBadge("Tier2_Badge", treeCanvas, "BAC 2", "TRUNG CAP", new Vector2(-410, 0));
            CreateTierRowBadge("Tier3_Badge", treeCanvas, "BAC 3", "CAO CAP", new Vector2(-410, -175));

            // 2. Create 4 Branch Groups for Connectors & Isolated Rendering
            GameObject[] branchGroups = new GameObject[4];

            // Branch 0: War (Chien Binh)
            var warGroup = MakeGO("BranchGroup_0_War", treeCanvas);
            Stretch(warGroup.RT());
            MakeConnectorLine("Line_War_1", warGroup.T(), new Vector2(-215, 120), new Vector2(-215, 55));
            MakeConnectorLine("Line_War_2", warGroup.T(), new Vector2(55, 120), new Vector2(55, 55));
            MakeConnectorLine("Line_War_3", warGroup.T(), new Vector2(325, 120), new Vector2(325, 55));
            MakeConnectorLine("Line_War_4", warGroup.T(), new Vector2(-215, -55), new Vector2(-125, -120));
            MakeConnectorLine("Line_War_5", warGroup.T(), new Vector2(55, -55), new Vector2(-35, -120));
            MakeConnectorLine("Line_War_6", warGroup.T(), new Vector2(325, -55), new Vector2(325, -120));
            branchGroups[0] = warGroup;

            // Branch 1: Luck (Van May)
            var luckGroup = MakeGO("BranchGroup_1_Luck", treeCanvas);
            Stretch(luckGroup.RT());
            MakeConnectorLine("Line_Luck_1", luckGroup.T(), new Vector2(-215, 120), new Vector2(-215, 55));
            MakeConnectorLine("Line_Luck_2", luckGroup.T(), new Vector2(55, 120), new Vector2(55, 55));
            MakeConnectorLine("Line_Luck_3", luckGroup.T(), new Vector2(325, 120), new Vector2(325, 55));
            MakeConnectorLine("Line_Luck_4", luckGroup.T(), new Vector2(-215, -55), new Vector2(-215, -120));
            MakeConnectorLine("Line_Luck_5", luckGroup.T(), new Vector2(55, -55), new Vector2(55, -120));
            MakeConnectorLine("Line_Luck_6", luckGroup.T(), new Vector2(325, -55), new Vector2(325, -120));
            luckGroup.SetActive(false);
            branchGroups[1] = luckGroup;

            // Branch 2: Defense (Phong Thu)
            var defGroup = MakeGO("BranchGroup_2_Def", treeCanvas);
            Stretch(defGroup.RT());
            MakeConnectorLine("Line_Def_1", defGroup.T(), new Vector2(-215, 120), new Vector2(-215, 55));
            MakeConnectorLine("Line_Def_2", defGroup.T(), new Vector2(55, 120), new Vector2(55, 55));
            MakeConnectorLine("Line_Def_3", defGroup.T(), new Vector2(325, 120), new Vector2(325, 55));
            MakeConnectorLine("Line_Def_4", defGroup.T(), new Vector2(-215, -55), new Vector2(-125, -120));
            MakeConnectorLine("Line_Def_5", defGroup.T(), new Vector2(55, -55), new Vector2(-35, -120));
            MakeConnectorLine("Line_Def_6", defGroup.T(), new Vector2(325, -55), new Vector2(325, -120));
            defGroup.SetActive(false);
            branchGroups[2] = defGroup;

            // Branch 3: Mystic (Than Bi)
            var mysticGroup = MakeGO("BranchGroup_3_Mystic", treeCanvas);
            Stretch(mysticGroup.RT());
            MakeConnectorLine("Line_Mystic_1", mysticGroup.T(), new Vector2(-215, 120), new Vector2(-215, 55));
            MakeConnectorLine("Line_Mystic_2", mysticGroup.T(), new Vector2(55, 120), new Vector2(55, 55));
            MakeConnectorLine("Line_Mystic_3", mysticGroup.T(), new Vector2(325, 120), new Vector2(325, 55));
            MakeConnectorLine("Line_Mystic_4", mysticGroup.T(), new Vector2(55, -55), new Vector2(55, -120));
            MakeConnectorLine("Line_Mystic_5", mysticGroup.T(), new Vector2(325, -55), new Vector2(325, -120));
            mysticGroup.SetActive(false);
            branchGroups[3] = mysticGroup;

            return branchGroups;
        }

        static void CreateTierRowBadge(string name, Transform parent, string tierTitle, string tierSub, Vector2 pos)
        {
            var badge = Img(name, parent, new Color(0.08f, 0.12f, 0.22f, 0.95f));
            var bRT = badge.RT();
            bRT.anchorMin = bRT.anchorMax = new Vector2(0.5f, 0.5f);
            bRT.pivot = new Vector2(0.5f, 0.5f);
            bRT.anchoredPosition = pos;
            bRT.sizeDelta = new Vector2(110, 56);

            var t1 = TMP("TierTitle", badge.T(), tierTitle, 15, GOLD, bold: true, align: TextAlignmentOptions.Center);
            var t1RT = t1.GetComponent<RectTransform>();
            t1RT.anchorMin = new Vector2(0, 0.45f); t1RT.anchorMax = new Vector2(1, 0.95f);
            t1RT.offsetMin = t1RT.offsetMax = Vector2.zero;

            var t2 = TMP("TierSub", badge.T(), tierSub, 12, new Color(0.7f, 0.8f, 0.95f, 1f), bold: false, align: TextAlignmentOptions.Center);
            var t2RT = t2.GetComponent<RectTransform>();
            t2RT.anchorMin = new Vector2(0, 0.05f); t2RT.anchorMax = new Vector2(1, 0.45f);
            t2RT.offsetMin = t2RT.offsetMax = Vector2.zero;
        }

        static GameObject StatBar(string name, Transform parent, string labelStr, Color fillColor,
            float anchorY, float rowH, out TMP_Text outText, out Slider outSlider)
        {
            var row = MakeGO(name, parent);
            var rRT = row.RT();
            rRT.anchorMin = new Vector2(0, anchorY); rRT.anchorMax = new Vector2(1, anchorY);
            rRT.pivot = new Vector2(0.5f, 1); rRT.anchoredPosition = Vector2.zero; rRT.sizeDelta = new Vector2(-20, rowH);

            var lbl = TMP(labelStr+"_Lbl", row.T(), labelStr, 18, new Color(0.85f,0.85f,0.85f,1), bold: true);
            var lRT = lbl.GetComponent<RectTransform>();
            lRT.anchorMin = Vector2.zero; lRT.anchorMax = new Vector2(0.22f, 1); lRT.offsetMin = lRT.offsetMax = Vector2.zero;

            var slider = MakeSlider(labelStr+"_Slider", row.T(), fillColor);
            var sRT = slider.GetComponent<RectTransform>();
            sRT.anchorMin = new Vector2(0.23f, 0.2f); sRT.anchorMax = new Vector2(0.62f, 0.8f);
            sRT.offsetMin = sRT.offsetMax = Vector2.zero;

            var txt = TMP(labelStr+"_Val", row.T(), "0 / 0", 18, Color.white, bold: true, align: TextAlignmentOptions.Right);
            var tRT = txt.GetComponent<RectTransform>();
            tRT.anchorMin = new Vector2(0.63f, 0); tRT.anchorMax = Vector2.one; tRT.offsetMin = tRT.offsetMax = Vector2.zero;

            outText   = txt;
            outSlider = slider.GetComponent<Slider>();
            return row;
        }

        static GameObject MakeSlider(string name, Transform parent, Color fillColor)
        {
            var go  = MakeGO(name, parent);
            var bg  = go.AddComponent<Image>(); bg.color = new Color(0.08f, 0.1f, 0.18f, 1);
            var sl  = go.AddComponent<Slider>();

            var fillArea = MakeGO("FillArea", go.T());
            Stretch(fillArea.RT());

            var fill = MakeGO("Fill", fillArea.T());
            Stretch(fill.RT());
            var fi = fill.AddComponent<Image>(); fi.color = fillColor;

            sl.fillRect     = fill.RT();
            sl.targetGraphic = bg;
            sl.minValue     = 0; sl.maxValue = 1; sl.value = 1;
            return go;
        }

        static void SetAnchors(RectTransform rt,
            float aMinX, float aMinY, float aMaxX, float aMaxY,
            RectOffset pad = null)
        {
            rt.anchorMin = new Vector2(aMinX, aMinY);
            rt.anchorMax = new Vector2(aMaxX, aMaxY);
            if (pad != null)
            {
                rt.offsetMin = new Vector2(pad.left,   pad.bottom);
                rt.offsetMax = new Vector2(-pad.right, -pad.top);
            }
            else rt.offsetMin = rt.offsetMax = Vector2.zero;
        }

        static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }

        static RectTransform RT(this GameObject go) =>
            go.GetComponent<RectTransform>() ?? go.AddComponent<RectTransform>();
        static Transform T(this GameObject go) => go.transform;

        static void Set(SerializedObject so, string prop, Object value)
        {
            var p = so.FindProperty(prop);
            if (p != null) p.objectReferenceValue = value;
        }

        static void SetArray<T>(SerializedObject so, string prop, T[] values) where T : Object
        {
            var p = so.FindProperty(prop);
            if (p == null) return;
            p.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++)
            {
                p.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            }
        }

        /* ═══════════════════════════════════════════════════════════════
         *  SKILL TREE PANEL WIRING (Tab 4)
         * ═════════════════════════════════════════════════════════════ */
        static void WireSkillTreePanel(Transform parent, RPG.UI.SkillTree.UISkillTreePanel script)
        {
            var panelSO = new SerializedObject(script);

            // 1. Top Branch Selector Bar (Height 50px)
            var branchBar = Img("BranchHeaderBar", parent, HEADER);
            var bbRT = branchBar.RT();
            bbRT.anchorMin = new Vector2(0, 1); bbRT.anchorMax = new Vector2(1, 1);
            bbRT.pivot = new Vector2(0.5f, 1); bbRT.anchoredPosition = Vector2.zero;
            bbRT.sizeDelta = new Vector2(0, 50);

            var hlg = branchBar.AddComponent<HorizontalLayoutGroup>();
            hlg.padding = new RectOffset(8, 8, 4, 4);
            hlg.spacing = 10;
            hlg.childControlWidth = true; hlg.childControlHeight = true;
            hlg.childForceExpandWidth = true; hlg.childForceExpandHeight = true;

            string[] branchNames = { "CHIẾN BINH", "VẬN MAY", "PHÒNG THỦ", "THẦN BÍ" };
            Button[] branchBtns = new Button[4];
            Image[] branchHLs = new Image[4];

            for (int i = 0; i < 4; i++)
            {
                var (bBtn, bHL) = BranchTabBtn($"BranchTab_{i}", branchBar.T(), branchNames[i], i == 0 ? BLUE : SIDEBAR, i == 0);
                branchBtns[i] = bBtn;
                branchHLs[i] = bHL;
            }

            SetArray(panelSO, "branchButtons", branchBtns);
            SetArray(panelSO, "branchHighlights", branchHLs);

            // 2. Main Content Area (below branch header)
            var contentGO = MakeGO("SkillTreeContent", parent);
            var cRT = contentGO.RT();
            cRT.anchorMin = new Vector2(0, 0); cRT.anchorMax = new Vector2(1, 1);
            cRT.offsetMin = new Vector2(0, 0); cRT.offsetMax = new Vector2(0, -55);

            // Left (65% width) - Tree Canvas
            var leftTree = Img("LeftTreePanel", contentGO.T(), PANEL);
            SetAnchors(leftTree.RT(), 0f, 0f, 0.65f, 1f, pad: new RectOffset(10, 5, 10, 10));

            var treeHdr = TMP("TreeHeader", leftTree.T(), "CÂY KỸ NĂNG", 20, GOLD, bold: true);
            var thRT = treeHdr.GetComponent<RectTransform>();
            thRT.anchorMin = new Vector2(0, 1); thRT.anchorMax = new Vector2(1, 1);
            thRT.pivot = new Vector2(0.5f, 1); thRT.anchoredPosition = new Vector2(0, -6); thRT.sizeDelta = new Vector2(-12, 28);

            var (treeSV, treeScrollContent) = MakeTreeCanvasScrollView("TreeScroll", leftTree.T(),
                anchorMin: new Vector2(0, 0), anchorMax: new Vector2(1, 1f),
                offsetMin: new Vector2(6, 6), offsetMax: new Vector2(-6, -38));

            Set(panelSO, "treeNodeContainer", treeScrollContent.transform);

            // Build Tier headers & connector lines in 4 isolated branch groups
            GameObject[] branchGroups = CreateBranchTreeStructure(treeScrollContent.transform);
            SetArray(panelSO, "branchContainers", branchGroups);

            // Tự động tạo sẵn các ô UI tĩnh cho tất cả node kỹ năng trên Prefab (vào đúng BranchGroup tương ứng)
            var staticNodes = new System.Collections.Generic.List<UISkillTreeNode>();
            string[] nodeGuids = AssetDatabase.FindAssets("t:SkillTreeNodeData", new string[] { "Assets/Resources/SkillTree" });
            if (nodeGuids != null && nodeGuids.Length > 0)
            {
                foreach (string guid in nodeGuids)
                {
                    string assetPath = AssetDatabase.GUIDToAssetPath(guid);
                    SkillTreeNodeData data = AssetDatabase.LoadAssetAtPath<SkillTreeNodeData>(assetPath);
                    if (data != null)
                    {
                        int bIdx = (int)data.branch;
                        Transform targetParent = (bIdx >= 0 && bIdx < branchGroups.Length) ? branchGroups[bIdx].transform : treeScrollContent.transform;
                        UISkillTreeNode nodeUI = CreateStaticNodeUI(targetParent, data);
                        staticNodes.Add(nodeUI);
                    }
                }
            }
            SetArray(panelSO, "nodeInstances", staticNodes.ToArray());

            // Right (35% width) - Node Detail Panel
            var rightDetail = Img("RightDetailPanel", contentGO.T(), PANEL);
            SetAnchors(rightDetail.RT(), 0.65f, 0f, 1f, 1f, pad: new RectOffset(5, 10, 10, 10));

            // Detail Title Header
            var detailHdr = TMP("DetailHeader", rightDetail.T(), "THÔNG TIN KỸ NĂNG", 20, GOLD, bold: true);
            var dhRT = detailHdr.GetComponent<RectTransform>();
            dhRT.anchorMin = new Vector2(0, 1); dhRT.anchorMax = new Vector2(1, 1);
            dhRT.pivot = new Vector2(0.5f, 1); dhRT.anchoredPosition = new Vector2(0, -6); dhRT.sizeDelta = new Vector2(-12, 28);

            // Icon + Name + Level Box
            var infoBox = Img("NodeInfoBox", rightDetail.T(), ROW);
            var ibRT = infoBox.RT();
            ibRT.anchorMin = new Vector2(0, 0.72f); ibRT.anchorMax = new Vector2(1, 0.93f);
            ibRT.offsetMin = new Vector2(8, 0); ibRT.offsetMax = new Vector2(-8, 0);

            var detailIcon = Img("NodeDetailIcon", infoBox.T(), Hex("1E293B"));
            var diRT = detailIcon.RT();
            diRT.anchorMin = new Vector2(0, 0.5f); diRT.anchorMax = new Vector2(0, 0.5f);
            diRT.pivot = new Vector2(0, 0.5f); diRT.anchoredPosition = new Vector2(10, 0); diRT.sizeDelta = new Vector2(68, 68);
            Set(panelSO, "nodeDetailIcon", detailIcon.GetComponent<Image>());

            var nameTxt = TMP("NodeNameText", infoBox.T(), "Cơ Bắp", 22, Color.white, bold: true);
            var nRT = nameTxt.GetComponent<RectTransform>();
            nRT.anchorMin = new Vector2(0, 0.55f); nRT.anchorMax = new Vector2(1, 0.95f);
            nRT.offsetMin = new Vector2(90, 0); nRT.offsetMax = new Vector2(-10, 0);
            Set(panelSO, "nodeNameText", nameTxt);

            var levelTxt = TMP("NodeLevelText", infoBox.T(), "Bậc: 0 / 5", 18, GOLD, bold: true);
            var lRT = levelTxt.GetComponent<RectTransform>();
            lRT.anchorMin = new Vector2(0, 0.10f); lRT.anchorMax = new Vector2(1, 0.50f);
            lRT.offsetMin = new Vector2(90, 0); lRT.offsetMax = new Vector2(-10, 0);
            Set(panelSO, "nodeLevelText", levelTxt);

            // Status Text
            var statusTxt = TMP("NodeStatusText", rightDetail.T(), "Trạng thái: Đã mở khóa", 16, new Color(0.4f, 0.9f, 0.5f, 1));
            var stRT = statusTxt.GetComponent<RectTransform>();
            stRT.anchorMin = new Vector2(0, 0.65f); stRT.anchorMax = new Vector2(1, 0.71f);
            stRT.offsetMin = new Vector2(12, 0); stRT.offsetMax = new Vector2(-12, 0);
            Set(panelSO, "nodeStatusText", statusTxt);

            // Description Box
            var descBox = Img("NodeDescBox", rightDetail.T(), ROWALT);
            var dbRT = descBox.RT();
            dbRT.anchorMin = new Vector2(0, 0.28f); dbRT.anchorMax = new Vector2(1, 0.64f);
            dbRT.offsetMin = new Vector2(8, 0); dbRT.offsetMax = new Vector2(-8, 0);

            var descTxt = TMP("NodeDescText", descBox.T(), "Chọn một kỹ năng trong cây bên trái để xem mô tả hiệu ứng.", 16, new Color(0.85f, 0.9f, 0.95f, 1));
            descTxt.textWrappingMode = TextWrappingModes.Normal;
            descTxt.alignment = TextAlignmentOptions.TopLeft;
            var dtRT = descTxt.GetComponent<RectTransform>();
            dtRT.anchorMin = Vector2.zero; dtRT.anchorMax = Vector2.one;
            dtRT.offsetMin = new Vector2(12, 12); dtRT.offsetMax = new Vector2(-12, -12);
            Set(panelSO, "nodeDescText", descTxt);

            // Bottom Section: Player Gold + Cost + Upgrade Button
            var goldTxt = TMP("PlayerGoldText", rightDetail.T(), "Vàng hiện có: 0 Vàng", 17, GOLD, bold: true);
            var gRT = goldTxt.GetComponent<RectTransform>();
            gRT.anchorMin = new Vector2(0, 0.20f); gRT.anchorMax = new Vector2(1, 0.26f);
            gRT.offsetMin = new Vector2(12, 0); gRT.offsetMax = new Vector2(-12, 0);
            Set(panelSO, "playerGoldText", goldTxt);

            var costTxt = TMP("NodeCostText", rightDetail.T(), "Chi phí: 200 Vàng", 17, Color.white, bold: true);
            var cstRT = costTxt.GetComponent<RectTransform>();
            cstRT.anchorMin = new Vector2(0, 0.12f); cstRT.anchorMax = new Vector2(0.55f, 0.18f);
            cstRT.offsetMin = new Vector2(12, 0); cstRT.offsetMax = new Vector2(0, 0);
            Set(panelSO, "nodeCostText", costTxt);

            Color AMBER_GOLD = Hex("D97706");
            var upgradeBtnGO = Btn("UpgradeButton", rightDetail.T(), "NÂNG CẤP ▲", AMBER_GOLD, 20);
            var ubRT = upgradeBtnGO.RT();
            ubRT.anchorMin = new Vector2(0.55f, 0.03f); ubRT.anchorMax = new Vector2(0.98f, 0.18f);
            ubRT.offsetMin = ubRT.offsetMax = Vector2.zero;
            Set(panelSO, "upgradeButton", upgradeBtnGO.GetComponent<Button>());

            var upBtnTxt = upgradeBtnGO.GetComponentInChildren<TMP_Text>();
            upBtnTxt.color = Hex("FFFDDF");
            Set(panelSO, "upgradeButtonText", upBtnTxt);

            panelSO.ApplyModifiedProperties();
        }

        static (Button btn, Image highlight) BranchTabBtn(string name, Transform parent, string label, Color bg, bool active)
        {
            var go = MakeGO(name, parent);
            var img = go.AddComponent<Image>(); img.color = bg;
            var btn = go.AddComponent<Button>();
            btn.targetGraphic = img;

            var le = go.AddComponent<LayoutElement>();
            le.preferredHeight = 42;
            le.minHeight = 42;
            le.flexibleWidth = 1f;

            var txt = TMP("Text", go.T(), label, 18, active ? GOLD : Color.white, bold: true, align: TextAlignmentOptions.Center);
            Stretch(txt.GetComponent<RectTransform>());

            var hl = Img("HighlightLine", go.T(), GOLD);
            var hlRT = hl.RT();
            hlRT.anchorMin = new Vector2(0, 0); hlRT.anchorMax = new Vector2(1, 0);
            hlRT.pivot = new Vector2(0.5f, 0); hlRT.anchoredPosition = Vector2.zero;
            hlRT.sizeDelta = new Vector2(0, 4);
            hl.SetActive(active);

            return (btn, hl.GetComponent<Image>());
        }

        static UISkillTreeNode CreateStaticNodeUI(Transform parent, SkillTreeNodeData data)
        {
            var go = MakeGO($"NodeUI_{data.nodeId}", parent);
            var rt = go.RT();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = GetNodePosition(data.nodeId); // Exact absolute position!
            rt.sizeDelta = new Vector2(228, 110);               // Spacious card dimensions (228x110px)!

            var frameImg = go.AddComponent<Image>();
            frameImg.color = Hex("141D33"); // Sleek dark slate blue card frame

            var btn = go.AddComponent<Button>();
            btn.targetGraphic = frameImg;

            // Left Icon Frame (68x68px at x=10)
            var iconBox = Img("IconBox", go.T(), Hex("0B101D"));
            var ibRT = iconBox.RT();
            ibRT.anchorMin = new Vector2(0, 0.5f); ibRT.anchorMax = new Vector2(0, 0.5f);
            ibRT.pivot = new Vector2(0, 0.5f); ibRT.anchoredPosition = new Vector2(10, 0);
            ibRT.sizeDelta = new Vector2(68, 68);

            var iconGO = MakeGO("IconImage", iconBox.T());
            Stretch(iconGO.RT());
            var iconImg = iconGO.AddComponent<Image>();
            if (data.icon != null) iconImg.sprite = data.icon;

            // Right Container for Name and Tier/Level
            var infoGO = MakeGO("InfoContainer", go.T());
            var infoRT = infoGO.RT();
            infoRT.anchorMin = Vector2.zero; infoRT.anchorMax = Vector2.one;
            infoRT.offsetMin = new Vector2(86, 6); infoRT.offsetMax = new Vector2(-6, -6);

            // Name Text (Top)
            var nameTxt = TMP("NameText", infoGO.T(), data.nodeName, 16, Color.white, bold: true, align: TextAlignmentOptions.Left);
            nameTxt.textWrappingMode = TextWrappingModes.Normal;
            var nRT = nameTxt.GetComponent<RectTransform>();
            nRT.anchorMin = new Vector2(0, 0.45f); nRT.anchorMax = new Vector2(1, 0.98f);
            nRT.offsetMin = nRT.offsetMax = Vector2.zero;

            // Tier / Level Text (Bottom)
            string tierStr = data.tier == 1 ? "BẬC 1" : data.tier == 2 ? "BẬC 2" : "BẬC 3";
            var levelTxt = TMP("LevelText", infoGO.T(), $"{tierStr} • 0/{data.maxLevel}", 14, GOLD, bold: true, align: TextAlignmentOptions.Left);
            var lRT = levelTxt.GetComponent<RectTransform>();
            lRT.anchorMin = new Vector2(0, 0.05f); lRT.anchorMax = new Vector2(1, 0.42f);
            lRT.offsetMin = lRT.offsetMax = Vector2.zero;

            // Lock Overlay
            var lockGO = MakeGO("LockOverlay", go.T());
            Stretch(lockGO.RT());
            var lockImg = lockGO.AddComponent<Image>();
            lockImg.color = new Color(0.05f, 0.05f, 0.08f, 0.82f);

            var lockTxt = TMP("LockText", lockGO.T(), "LOCKED", 15, RED, bold: true, align: TextAlignmentOptions.Center);
            Stretch(lockTxt.GetComponent<RectTransform>());

            // Selection Highlight
            var hlGO = MakeGO("SelectionHighlight", go.T());
            Stretch(hlGO.RT());
            var hlImg = hlGO.AddComponent<Image>();
            hlImg.color = new Color(1f, 0.84f, 0f, 0.35f);
            hlGO.SetActive(false);

            // Script Setup
            var script = go.AddComponent<UISkillTreeNode>();
            var so = new SerializedObject(script);
            Set(so, "nodeData", data);
            Set(so, "nameText", nameTxt);
            Set(so, "iconImage", iconImg);
            Set(so, "frameImage", frameImg);
            Set(so, "selectionHighlight", hlImg);
            Set(so, "levelText", levelTxt);
            Set(so, "lockOverlay", lockGO);
            Set(so, "nodeButton", btn);
            so.ApplyModifiedProperties();

            return script;
        }

        static void EnsureFolder(string path)
        {
            if (!System.IO.Directory.Exists(path))
            { System.IO.Directory.CreateDirectory(path); AssetDatabase.Refresh(); }
        }
    }
}
