/*  ─────────────────────────────────────────────────────────────────────────
 *  SetupPlayerStatusUI.cs  —  Tools ▶ Setup Player Status UI
 *
 *  Tự động tạo và tích hợp toàn bộ hệ thống UI hiển thị trạng thái (Buff / Debuff / Pet)
 *  cho Player và HUD của dự án:
 *    1. Re-import chuẩn Pixel Art toàn bộ bộ icon & glow frame tại Assets/Sprites/UI_Status/
 *    2. Tạo Prefab PF_StatusIcon  (Assets/Prefabs/TuitenDu/Status/PF_StatusIcon.prefab)
 *    3. Tạo Prefab PF_StatusPanel (Assets/Prefabs/TuitenDu/Status/PF_StatusPanel.prefab)
 *       và tự động gắn đủ 9/9 sprite (6 buff/pet + 3 debuff)
 *    4. Gắn UI_StatusPanel vào cụm PanelBar (góc trên-trái, dưới thanh HP/MP/EXP)
 *       trong Prefab Canvas_EDM.prefab (MainHome) và Canvas.prefab (các map khác)
 *    5. Gắn PlayerStatusManager vào Player.prefab và Player trong Scene đang mở
 *
 *  Lưu ý: Tuân thủ quy tắc tách hàm theo trách nhiệm tại QUY_DINH_CODE.md.
 *  ───────────────────────────────────────────────────────────────────────── */
#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Object = UnityEngine.Object;

namespace RPG.UI.EditorTools
{
    public static class SetupPlayerStatusUI
    {
        // ── Đường dẫn Asset & Prefab ──────────────────────────────────────
        private const string PREFAB_FOLDER         = "Assets/Prefabs/TuitenDu/Status";
        private const string ICON_PREFAB_PATH      = PREFAB_FOLDER + "/PF_StatusIcon.prefab";
        private const string PANEL_PREFAB_PATH     = PREFAB_FOLDER + "/PF_StatusPanel.prefab";

        private const string CANVAS_EDM_PREFAB_PATH = "Assets/AIGenerate/ProfileV3/Canvas_EDM.prefab";
        private const string CANVAS_STD_PREFAB_PATH = "Assets/Prefabs/TuitenDu/Canvas/Canvas.prefab";
        private const string PLAYER_PREFAB_PATH     = "Assets/Prefabs/TuitenDu/Player/Player.prefab";

        private const string DEFAULT_TMP_FONT_PATH  = "Assets/TextMesh Pro/Examples & Extras/Fonts/Roboto-Bold-VN.asset";
        private const string ICON_SLOT_BG_PATH      = "Assets/Sprites/UI_ProfilePanel/BaseUI_V2/Item_Slot.png";
        private const string GLOW_FRAME_SPRITE_PATH = "Assets/Sprites/UI_Status/Status_Glow_Frame.png";
        private const string BUILTIN_UI_SPRITE_PATH = "UI/Skin/UISprite.psd";

        // ── Đường dẫn Bộ 9 Icon Status UI ─────────────────────────────────
        private const string SPRITE_BATTLE_SPIRIT   = "Assets/Sprites/UI_Status/Icon_Status_BattleSpirit.png";
        private const string SPRITE_HOLY_BUFF       = "Assets/Sprites/UI_Status/Icon_Status_HolyBuff.png";
        private const string SPRITE_SHIELD          = "Assets/Sprites/UI_Status/Icon_Status_Shield.png";
        private const string SPRITE_HP_REGEN        = "Assets/Sprites/UI_Status/Icon_Status_HPRegen.png";
        private const string SPRITE_TRANSFORMED     = "Assets/Sprites/UI_Status/Icon_Status_Transformed.png";
        private const string SPRITE_PET_FALLBACK    = "Assets/Sprites/UI_Status/Icon_Status_PetFallback.png";
        private const string SPRITE_POISON          = "Assets/Sprites/UI_Status/Icon_Status_Poison.png";
        private const string SPRITE_SLOW            = "Assets/Sprites/UI_Status/Icon_Status_Slow.png";
        private const string SPRITE_BLOOD_DRAIN     = "Assets/Sprites/UI_Status/Icon_Status_BloodDrain.png";

        // ── Tên các node HUD trong Canvas_EDM / Canvas ────────────────────
        private const string STATUS_PANEL_OBJECT_NAME = "UI_StatusPanel";
        private const string PANEL_BAR_NODE_NAME      = "PanelBar";
        private static readonly string[] HUD_PARENT_CANDIDATES =
        {
            PANEL_BAR_NODE_NAME, "HUD", "GameplayUI", "HUDCanvas", "InGameUI", "GameplayHUD"
        };

        // ── Tọa độ đặt UI_StatusPanel trong PanelBar (khớp Canvas_EDM 1920x1080) ─
        // Mép trái HP_Selection & MP_Selection nằm ở x ≈ -775; đáy MP/EXP ở y ≈ 355.7; đáy Avt ở y ≈ 298
        private static readonly Vector2 PANEL_BAR_ANCHOR      = new Vector2(0.5f, 0.5f);
        private static readonly Vector2 PANEL_BAR_PIVOT       = new Vector2(0f, 1f);
        private static readonly Vector2 PANEL_BAR_POSITION    = new Vector2(-775f, 300f);
        private static readonly Vector2 FALLBACK_ANCHOR       = new Vector2(0f, 1f);
        private static readonly Vector2 FALLBACK_PIVOT        = new Vector2(0f, 1f);
        private static readonly Vector2 FALLBACK_POSITION     = new Vector2(20f, -150f);

        // ── Màu sắc & Kích thước ──────────────────────────────────────────
        private static readonly Color COLOR_BG_ICON         = parseHex("1A2440E8");
        private static readonly Color COLOR_BG_SLOT_TINT    = new Color(0.85f, 0.88f, 0.96f, 0.92f);
        private static readonly Color COLOR_OVERLAY         = parseHex("000000A6");
        private static readonly Color COLOR_GLOW_BUFF       = new Color(0.29f, 0.87f, 0.50f, 0.85f);
        private static readonly Color COLOR_PANEL_BG        = new Color(0f, 0f, 0f, 0f);
        private static readonly Color COLOR_TIMER_TEXT      = new Color(1f, 0.95f, 0.6f, 1f);
        private static readonly Color COLOR_WHITE           = Color.white;

        private const float ICON_SIZE        = 80f;
        private const float INNER_ICON_SIZE  = 60f;
        private const float PANEL_WIDTH      = 440f;
        private const float PANEL_HEIGHT     = 88f;
        private const float ICON_SPACING     = 8f;
        private const int   PANEL_PADDING    = 2;
        private const float TIMER_FONT_SIZE  = 20f;
        private const float GLOW_OUTSET      = 6f;

        // ── Menu Entries ──────────────────────────────────────────────────

        /// <summary>
        /// Mô tả: Entry menu chính trong Unity Editor để chuẩn hóa bộ ảnh Status, tạo Prefab
        /// và tích hợp vào Canvas_EDM.prefab, Canvas.prefab, Player.prefab cùng Scene hiện tại.
        /// Tham số: Không.
        /// Trả về: Không.
        /// Lỗi: Log Error nếu lưu Prefab thất bại hoặc thiếu sprite.
        /// Tác dụng phụ: Re-import sprites, tạo/ghi đè Prefab Status và cập nhật Prefab HUD/Player.
        /// </summary>
        [MenuItem("Tools/Setup Player Status UI")]
        public static void ExecuteFullSetup()
        {
            bool confirmed = EditorUtility.DisplayDialog(
                "Setup Player Status UI",
                "Tool sẽ thực hiện các bước sau:\n" +
                "1. Chuẩn hóa bộ ảnh icon tại Assets/Sprites/UI_Status/\n" +
                "2. Tạo/Cập nhật PF_StatusIcon & PF_StatusPanel (gắn sẵn đủ 9/9 icon)\n" +
                "3. Gắn UI_StatusPanel vào PanelBar của Canvas_EDM.prefab & Canvas.prefab\n" +
                "4. Gắn PlayerStatusManager vào Player.prefab & Scene đang mở\n\n" +
                "Tiếp tục?",
                "Thực Hiện", "Hủy");

            if (!confirmed) return;

            ensureFolder(PREFAB_FOLDER);

            // Đảm bảo tất cả ảnh mới đã được import đúng dạng Sprite Single + Point filter
            StatusUISpriteImporter.ReimportAllStatusSprites();

            GameObject iconPrefab  = buildStatusIconPrefab();
            GameObject panelPrefab = buildStatusPanelPrefab(iconPrefab);

            var summaryLogs = new List<string>
            {
                $"• Icon Prefab: {ICON_PREFAB_PATH}",
                $"• Panel Prefab: {PANEL_PREFAB_PATH}"
            };

            // Tích hợp vào Canvas_EDM.prefab (MainHome) và Canvas.prefab (các map khác)
            installPanelIntoCanvasPrefab(CANVAS_EDM_PREFAB_PATH, panelPrefab, summaryLogs);
            installPanelIntoCanvasPrefab(CANVAS_STD_PREFAB_PATH, panelPrefab, summaryLogs);

            // Gắn PlayerStatusManager vào Player.prefab
            ensureStatusManagerOnPlayerPrefab(summaryLogs);

            // Đồng bộ Scene hiện tại
            syncOpenScene(panelPrefab, summaryLogs);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Selection.activeObject = panelPrefab;

            EditorUtility.DisplayDialog(
                "✅ Hoàn Tất Setup Status UI",
                string.Join("\n", summaryLogs) +
                "\n\n🎨 Đã tự động gắn đầy đủ 9/9 sprite Buff/Debuff/Pet và khung Glow!",
                "OK");
        }

        // ── BƯỚC 1: Tạo Prefab PF_StatusIcon ─────────────────────────────

        /// <summary>
        /// Mô tả: Tạo hoặc ghi đè Prefab của một icon trạng thái đơn lẻ.
        /// Bao gồm: nền BG, Glow viền cho passive/debuff, Icon chính, CooldownOverlay (Radial360) và TimerText.
        /// Tham số: Không.
        /// Trả về: GameObject asset của Prefab vừa lưu.
        /// Lỗi: Log Error nếu không lưu được asset Prefab.
        /// Tác dụng phụ: Ghi file asset tại ICON_PREFAB_PATH.
        /// </summary>
        private static GameObject buildStatusIconPrefab()
        {
            GameObject root = new GameObject("PF_StatusIcon");
            RectTransform rootRT = root.AddComponent<RectTransform>();
            rootRT.sizeDelta = new Vector2(ICON_SIZE, ICON_SIZE);

            // Nền khung ô icon (tắt raycast để không cản thao tác bấm di chuyển / skill)
            Image bgImage = addImage(root, "BG", COLOR_BG_ICON);
            Sprite slotSprite = AssetDatabase.LoadAssetAtPath<Sprite>(ICON_SLOT_BG_PATH);
            if (slotSprite != null)
            {
                bgImage.sprite = slotSprite;
                bgImage.type   = Image.Type.Sliced;
                bgImage.color  = COLOR_BG_SLOT_TINT;
            }
            stretchRT(bgImage.GetComponent<RectTransform>());

            // Glow viền — hiện khi trạng thái không có thời hạn (Pet, HPRegen, Transformed, Debuff Zone)
            Image glowImage = addImage(root, "Glow", COLOR_GLOW_BUFF);
            Sprite glowFrameSprite = AssetDatabase.LoadAssetAtPath<Sprite>(GLOW_FRAME_SPRITE_PATH);
            Sprite builtinSprite   = loadBuiltinUISprite();
            if (glowFrameSprite != null)
            {
                glowImage.sprite = glowFrameSprite;
                glowImage.type   = Image.Type.Sliced;
            }
            else if (builtinSprite != null)
            {
                glowImage.sprite = builtinSprite;
                glowImage.type   = Image.Type.Sliced;
            }

            RectTransform glowRT = glowImage.GetComponent<RectTransform>();
            glowRT.anchorMin = Vector2.zero;
            glowRT.anchorMax = Vector2.one;
            glowRT.offsetMin = new Vector2(-GLOW_OUTSET, -GLOW_OUTSET);
            glowRT.offsetMax = new Vector2(GLOW_OUTSET, GLOW_OUTSET);
            glowImage.gameObject.SetActive(false);

            // Icon chính (nằm giữa khung, kích thước theo INNER_ICON_SIZE)
            Image iconImage = addImage(root, "Icon", COLOR_WHITE);
            iconImage.preserveAspect = true;
            RectTransform iconRT = iconImage.GetComponent<RectTransform>();
            iconRT.anchorMin = new Vector2(0.5f, 0.5f);
            iconRT.anchorMax = new Vector2(0.5f, 0.5f);
            iconRT.pivot     = new Vector2(0.5f, 0.5f);
            iconRT.anchoredPosition = Vector2.zero;
            iconRT.sizeDelta = new Vector2(INNER_ICON_SIZE, INNER_ICON_SIZE);

            // Overlay Radial360 đếm ngược — bắt buộc có Sprite để Unity UI vẽ được Fill Radial360
            Image overlayImage = addImage(root, "CooldownOverlay", COLOR_OVERLAY);
            overlayImage.sprite        = builtinSprite;
            overlayImage.type          = Image.Type.Filled;
            overlayImage.fillMethod    = Image.FillMethod.Radial360;
            overlayImage.fillOrigin    = (int)Image.Origin360.Top;
            overlayImage.fillClockwise = true;
            overlayImage.fillAmount    = 1f;
            stretchRT(overlayImage.GetComponent<RectTransform>());
            overlayImage.gameObject.SetActive(false);

            // Text đếm ngược "Xs"
            TextMeshProUGUI timerText = addTMP(
                root, "TimerText", string.Empty,
                TIMER_FONT_SIZE, COLOR_TIMER_TEXT, bold: true, align: TextAlignmentOptions.Bottom);
            RectTransform timerRT = timerText.GetComponent<RectTransform>();
            timerRT.anchorMin = new Vector2(0f, 0f);
            timerRT.anchorMax = new Vector2(1f, 0.45f);
            timerRT.offsetMin = new Vector2(0f, 1f);
            timerRT.offsetMax = Vector2.zero;
            timerText.gameObject.SetActive(false);

            // Gắn và wire script UIStatusIcon
            UIStatusIcon iconScript = root.AddComponent<UIStatusIcon>();
            SerializedObject so = new SerializedObject(iconScript);
            setObjectField(so, "iconImage",       iconImage);
            setObjectField(so, "cooldownOverlay", overlayImage);
            setObjectField(so, "timerText",       timerText);
            setObjectField(so, "glowObject",      glowImage.gameObject);
            so.ApplyModifiedPropertiesWithoutUndo();

            GameObject savedPrefab = PrefabUtility.SaveAsPrefabAsset(root, ICON_PREFAB_PATH, out bool isSuccess);
            Object.DestroyImmediate(root);

            if (!isSuccess || savedPrefab == null)
                Debug.LogError($"[SetupPlayerStatusUI] Lỗi khi lưu Prefab Icon tại: {ICON_PREFAB_PATH}");
            else
                Debug.Log($"[SetupPlayerStatusUI] ✅ Đã tạo/cập nhật Prefab Icon: {ICON_PREFAB_PATH}");

            return savedPrefab;
        }

        // ── BƯỚC 2: Tạo Prefab PF_StatusPanel ────────────────────────────

        /// <summary>
        /// Mô tả: Tạo hoặc ghi đè Prefab UI_StatusPanel với HorizontalLayoutGroup,
        /// ContentSizeFitter và component UIPlayerStatusPanel đã wire sẵn Icon Prefab + đủ 9 Sprites.
        /// Tham số:
        ///   - iconPrefab: Prefab PF_StatusIcon dùng để spawn từng icon trạng thái.
        /// Trả về: GameObject asset của Prefab Panel vừa lưu.
        /// Lỗi: Log Error nếu lưu Prefab thất bại.
        /// Tác dụng phụ: Ghi file asset tại PANEL_PREFAB_PATH.
        /// </summary>
        private static GameObject buildStatusPanelPrefab(GameObject iconPrefab)
        {
            GameObject panelRoot = new GameObject(STATUS_PANEL_OBJECT_NAME);
            RectTransform panelRT = panelRoot.AddComponent<RectTransform>();
            configurePanelPlacement(panelRT, hasPanelBarParent: true);

            // Ảnh nền trong suốt + tắt raycastTarget để không chặn input vùng trên-trái
            Image panelBG = panelRoot.AddComponent<Image>();
            panelBG.color         = COLOR_PANEL_BG;
            panelBG.raycastTarget = false;

            // Container chứa các icon sắp xếp ngang từ trái sang phải
            GameObject iconContainer = new GameObject("IconContainer");
            iconContainer.transform.SetParent(panelRoot.transform, false);
            RectTransform containerRT = iconContainer.AddComponent<RectTransform>();
            stretchRT(containerRT);

            HorizontalLayoutGroup hlg = iconContainer.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing                = ICON_SPACING;
            hlg.childControlWidth      = false;
            hlg.childControlHeight     = false;
            hlg.childForceExpandWidth  = false;
            hlg.childForceExpandHeight = false;
            hlg.childAlignment         = TextAnchor.MiddleLeft;
            hlg.padding                = new RectOffset(PANEL_PADDING, PANEL_PADDING, PANEL_PADDING, PANEL_PADDING);

            ContentSizeFitter panelFitter = panelRoot.AddComponent<ContentSizeFitter>();
            panelFitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            panelFitter.verticalFit   = ContentSizeFitter.FitMode.MinSize;

            UIPlayerStatusPanel panelScript = panelRoot.AddComponent<UIPlayerStatusPanel>();
            wireStatusPanelFields(panelScript, iconPrefab, iconContainer.transform);

            GameObject savedPrefab = PrefabUtility.SaveAsPrefabAsset(panelRoot, PANEL_PREFAB_PATH, out bool isSuccess);
            Object.DestroyImmediate(panelRoot);

            if (!isSuccess || savedPrefab == null)
                Debug.LogError($"[SetupPlayerStatusUI] Lỗi khi lưu Prefab Panel tại: {PANEL_PREFAB_PATH}");
            else
                Debug.Log($"[SetupPlayerStatusUI] ✅ Đã tạo/cập nhật Prefab Panel: {PANEL_PREFAB_PATH}");

            return savedPrefab;
        }

        // ── BƯỚC 3: Tích hợp vào Canvas_EDM.prefab & Canvas.prefab ────────

        /// <summary>
        /// Mô tả: Mở trực tiếp asset Canvas Prefab (Canvas_EDM.prefab hoặc Canvas.prefab),
        /// tìm node PanelBar và gắn instance của PF_StatusPanel vào đúng vị trí dưới cụm thanh HP/MP/EXP.
        /// Tham số:
        ///   - canvasPrefabPath: Đường dẫn asset tới Canvas Prefab mục tiêu.
        ///   - panelPrefab: Prefab PF_StatusPanel sẽ được gắn vào Canvas.
        ///   - summaryLogs: Danh sách log kết quả để hiển thị cho người dùng.
        /// Trả về: Không.
        /// Lỗi: Cảnh báo nếu không tìm thấy file Prefab hoặc không lưu được Prefab.
        /// Tác dụng phụ: Sửa trực tiếp file Prefab tại canvasPrefabPath.
        /// </summary>
        private static void installPanelIntoCanvasPrefab(
            string canvasPrefabPath,
            GameObject panelPrefab,
            List<string> summaryLogs)
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(canvasPrefabPath) == null)
            {
                Debug.LogWarning($"[SetupPlayerStatusUI] Bỏ qua vì không tìm thấy: {canvasPrefabPath}");
                return;
            }

            GameObject prefabRoot = PrefabUtility.LoadPrefabContents(canvasPrefabPath);
            if (prefabRoot == null)
            {
                Debug.LogError($"[SetupPlayerStatusUI] Không thể mở nội dung Prefab: {canvasPrefabPath}");
                return;
            }

            try
            {
                removeExistingStatusPanels(prefabRoot);

                Transform targetParent = findHUDParent(prefabRoot.transform);
                bool hasPanelBarParent = targetParent.name == PANEL_BAR_NODE_NAME;

                GameObject panelInstance = PrefabUtility.InstantiatePrefab(panelPrefab, targetParent) as GameObject;
                if (panelInstance == null)
                {
                    Debug.LogError($"[SetupPlayerStatusUI] Không thể instantiate PF_StatusPanel vào: {canvasPrefabPath}");
                    return;
                }

                panelInstance.name = STATUS_PANEL_OBJECT_NAME;
                configurePanelPlacement(panelInstance.GetComponent<RectTransform>(), hasPanelBarParent);

                PrefabUtility.SaveAsPrefabAsset(prefabRoot, canvasPrefabPath, out bool isSaved);
                if (!isSaved)
                {
                    Debug.LogError($"[SetupPlayerStatusUI] Lưu thất bại: {canvasPrefabPath}");
                    return;
                }

                string parentLabel = hasPanelBarParent ? PANEL_BAR_NODE_NAME : prefabRoot.name;
                summaryLogs.Add($"• Đã gắn vào {prefabRoot.name}/{parentLabel}");
                Debug.Log($"[SetupPlayerStatusUI] ✅ Đã tích hợp {STATUS_PANEL_OBJECT_NAME} vào {canvasPrefabPath} (parent: {parentLabel})");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(prefabRoot);
            }
        }

        // ── BƯỚC 4: Gắn PlayerStatusManager vào Player.prefab ─────────────

        /// <summary>
        /// Mô tả: Đảm bảo Player.prefab gốc luôn có component PlayerStatusManager để mọi Scene đều dùng được.
        /// Tham số:
        ///   - summaryLogs: Danh sách log kết quả.
        /// Trả về: Không.
        /// Lỗi: Cảnh báo nếu không tìm thấy Player.prefab hoặc lưu thất bại.
        /// Tác dụng phụ: Thêm component PlayerStatusManager vào Player.prefab nếu chưa có.
        /// </summary>
        private static void ensureStatusManagerOnPlayerPrefab(List<string> summaryLogs)
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(PLAYER_PREFAB_PATH) == null)
            {
                Debug.LogWarning($"[SetupPlayerStatusUI] Không tìm thấy Player.prefab tại: {PLAYER_PREFAB_PATH}");
                return;
            }

            GameObject playerRoot = PrefabUtility.LoadPrefabContents(PLAYER_PREFAB_PATH);
            if (playerRoot == null) return;

            try
            {
                if (playerRoot.GetComponent<PlayerStatusManager>() != null)
                {
                    summaryLogs.Add("• Player.prefab: Đã có PlayerStatusManager");
                    return;
                }

                playerRoot.AddComponent<PlayerStatusManager>();
                PrefabUtility.SaveAsPrefabAsset(playerRoot, PLAYER_PREFAB_PATH, out bool isSaved);

                if (isSaved)
                {
                    summaryLogs.Add("• Player.prefab: Đã gắn PlayerStatusManager");
                    Debug.Log($"[SetupPlayerStatusUI] ✅ Đã thêm PlayerStatusManager vào {PLAYER_PREFAB_PATH}");
                }
                else
                {
                    Debug.LogError($"[SetupPlayerStatusUI] Lỗi khi lưu {PLAYER_PREFAB_PATH}");
                }
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(playerRoot);
            }
        }

        // ── BƯỚC 5: Đồng bộ Scene đang mở ────────────────────────────────

        /// <summary>
        /// Mô tả: Đồng bộ Scene đang mở trong Editor: dọn panel rời cũ nếu trùng với Prefab,
        /// thêm panel nếu Scene dùng Canvas riêng và gắn PlayerStatusManager cho Player trong Scene.
        /// Tham số:
        ///   - panelPrefab: Prefab PF_StatusPanel.
        ///   - summaryLogs: Danh sách log kết quả.
        /// Trả về: Không.
        /// Lỗi: Không.
        /// Tác dụng phụ: Có thể tạo/xóa UI_StatusPanel hoặc thêm component trên Scene đang mở.
        /// </summary>
        private static void syncOpenScene(GameObject panelPrefab, List<string> summaryLogs)
        {
            UIPlayerStatusPanel[] scenePanels = Object.FindObjectsByType<UIPlayerStatusPanel>(
                FindObjectsInactive.Include, FindObjectsSortMode.None);

            foreach (UIPlayerStatusPanel panel in scenePanels)
            {
                if (panel == null) continue;

                GameObject outermostPrefab = PrefabUtility.GetOutermostPrefabInstanceRoot(panel.gameObject);
                bool isInsideUpdatedCanvasPrefab = outermostPrefab != null && isManagedCanvasPrefab(outermostPrefab);
                if (!isInsideUpdatedCanvasPrefab)
                {
                    Undo.DestroyObjectImmediate(panel.gameObject);
                }
            }

            Canvas sceneCanvas = Object.FindFirstObjectByType<Canvas>();
            if (sceneCanvas != null && !isManagedCanvasPrefab(sceneCanvas.gameObject))
            {
                if (sceneCanvas.GetComponentInChildren<UIPlayerStatusPanel>(true) == null)
                {
                    Transform hudParent = findHUDParent(sceneCanvas.transform);
                    GameObject panelInstance = PrefabUtility.InstantiatePrefab(panelPrefab, hudParent) as GameObject;
                    if (panelInstance != null)
                    {
                        Undo.RegisterCreatedObjectUndo(panelInstance, "Create Status Panel In Scene");
                        panelInstance.name = STATUS_PANEL_OBJECT_NAME;
                        configurePanelPlacement(panelInstance.GetComponent<RectTransform>(), hudParent.name == PANEL_BAR_NODE_NAME);
                        summaryLogs.Add($"• Scene hiện tại: Đã thêm vào {sceneCanvas.name}/{hudParent.name}");
                    }
                }
            }

            wirePlayerStatusManagerInScene();
        }

        private static void wirePlayerStatusManagerInScene()
        {
            GameObject playerGO = GameObject.FindGameObjectWithTag("Player");
            if (playerGO == null) return;

            if (playerGO.GetComponent<PlayerStatusManager>() == null)
            {
                Undo.AddComponent<PlayerStatusManager>(playerGO);
                Debug.Log($"[SetupPlayerStatusUI] ✅ Đã thêm PlayerStatusManager vào Player trong Scene: {playerGO.name}");
            }
        }

        // ── Helpers cấu hình & kiểm tra ───────────────────────────────────

        private static void configurePanelPlacement(RectTransform panelRT, bool hasPanelBarParent)
        {
            if (panelRT == null) return;

            panelRT.localScale = Vector3.one;

            if (hasPanelBarParent)
            {
                panelRT.anchorMin        = PANEL_BAR_ANCHOR;
                panelRT.anchorMax        = PANEL_BAR_ANCHOR;
                panelRT.pivot            = PANEL_BAR_PIVOT;
                panelRT.anchoredPosition = PANEL_BAR_POSITION;
            }
            else
            {
                panelRT.anchorMin        = FALLBACK_ANCHOR;
                panelRT.anchorMax        = FALLBACK_ANCHOR;
                panelRT.pivot            = FALLBACK_PIVOT;
                panelRT.anchoredPosition = FALLBACK_POSITION;
            }

            panelRT.sizeDelta = new Vector2(PANEL_WIDTH, PANEL_HEIGHT);
        }

        /// <summary>
        /// Wire toàn bộ field SerializeField cho UIPlayerStatusPanel, gồm đầy đủ 9 sprites Buff/Debuff/Pet.
        /// </summary>
        private static void wireStatusPanelFields(
            UIPlayerStatusPanel panelScript,
            GameObject iconPrefab,
            Transform iconContainer)
        {
            SerializedObject panelSO = new SerializedObject(panelScript);

            setObjectField(panelSO, "statusIconPrefab", iconPrefab);
            setObjectField(panelSO, "iconContainer",    iconContainer);

            setSpriteField(panelSO, "spriteBattleSpirit", SPRITE_BATTLE_SPIRIT);
            setSpriteField(panelSO, "spriteHolyBuff",     SPRITE_HOLY_BUFF);
            setSpriteField(panelSO, "spriteShield",       SPRITE_SHIELD);
            setSpriteField(panelSO, "spriteHPRegen",      SPRITE_HP_REGEN);
            setSpriteField(panelSO, "spriteTransformed",  SPRITE_TRANSFORMED);
            setSpriteField(panelSO, "spritePetBonus",     SPRITE_PET_FALLBACK);
            setSpriteField(panelSO, "spritePoison",       SPRITE_POISON);
            setSpriteField(panelSO, "spriteSlow",         SPRITE_SLOW);
            setSpriteField(panelSO, "spriteBloodDrain",   SPRITE_BLOOD_DRAIN);

            panelSO.ApplyModifiedPropertiesWithoutUndo();
        }

        private static bool isManagedCanvasPrefab(GameObject target)
        {
            string assetPath = PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(target);
            return string.Equals(assetPath, CANVAS_EDM_PREFAB_PATH, StringComparison.OrdinalIgnoreCase)
                || string.Equals(assetPath, CANVAS_STD_PREFAB_PATH, StringComparison.OrdinalIgnoreCase);
        }

        private static void removeExistingStatusPanels(GameObject prefabRoot)
        {
            UIPlayerStatusPanel[] existingPanels = prefabRoot.GetComponentsInChildren<UIPlayerStatusPanel>(true);
            foreach (UIPlayerStatusPanel panel in existingPanels)
            {
                if (panel != null)
                    Object.DestroyImmediate(panel.gameObject);
            }
        }

        private static Transform findHUDParent(Transform canvasTransform)
        {
            foreach (string candidateName in HUD_PARENT_CANDIDATES)
            {
                Transform found = findChildRecursive(canvasTransform, candidateName);
                if (found != null) return found;
            }

            return canvasTransform;
        }

        private static Transform findChildRecursive(Transform parent, string targetName)
        {
            foreach (Transform child in parent)
            {
                if (string.Equals(child.name, targetName, StringComparison.OrdinalIgnoreCase))
                    return child;

                Transform found = findChildRecursive(child, targetName);
                if (found != null) return found;
            }
            return null;
        }

        // ── Helpers tạo UI & Asset ────────────────────────────────────────

        private static Image addImage(GameObject parent, string childName, Color color)
        {
            GameObject go = new GameObject(childName);
            go.transform.SetParent(parent.transform, false);
            go.AddComponent<RectTransform>();

            Image img = go.AddComponent<Image>();
            img.color         = color;
            img.raycastTarget = false;
            return img;
        }

        private static TextMeshProUGUI addTMP(
            GameObject parent,
            string childName,
            string text,
            float fontSize,
            Color color,
            bool bold = false,
            TextAlignmentOptions align = TextAlignmentOptions.Center)
        {
            GameObject go = new GameObject(childName);
            go.transform.SetParent(parent.transform, false);
            go.AddComponent<RectTransform>();

            TextMeshProUGUI tmp = go.AddComponent<TextMeshProUGUI>();
            TMP_FontAsset defaultFont = loadDefaultTMPFont();
            if (defaultFont != null) tmp.font = defaultFont;

            tmp.text          = text;
            tmp.fontSize      = fontSize;
            tmp.color         = color;
            tmp.alignment     = align;
            tmp.fontStyle     = bold ? FontStyles.Bold : FontStyles.Normal;
            tmp.raycastTarget = false;
            return tmp;
        }

        private static TMP_FontAsset loadDefaultTMPFont()
        {
            return AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(DEFAULT_TMP_FONT_PATH);
        }

        private static Sprite loadBuiltinUISprite()
        {
            Sprite sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>(BUILTIN_UI_SPRITE_PATH);
            if (sprite != null) return sprite;

            return AssetDatabase.LoadAssetAtPath<Sprite>(ICON_SLOT_BG_PATH);
        }

        private static void setSpriteField(SerializedObject so, string fieldName, string assetPath)
        {
            Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
            if (sprite != null)
                setObjectField(so, fieldName, sprite);
            else
                Debug.LogWarning($"[SetupPlayerStatusUI] Không tìm thấy sprite cho {fieldName} tại: {assetPath}");
        }

        private static void setObjectField(SerializedObject so, string fieldName, Object value)
        {
            SerializedProperty prop = so.FindProperty(fieldName);
            if (prop != null)
                prop.objectReferenceValue = value;
            else
                Debug.LogWarning($"[SetupPlayerStatusUI] Không tìm thấy field: {fieldName}");
        }

        private static void stretchRT(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        private static Color parseHex(string hex)
        {
            ColorUtility.TryParseHtmlString("#" + hex, out Color color);
            return color;
        }

        private static void ensureFolder(string path)
        {
            string[] parts = path.Split('/');
            string currentPath = parts[0];

            for (int i = 1; i < parts.Length; i++)
            {
                string nextPath = currentPath + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(nextPath))
                    AssetDatabase.CreateFolder(currentPath, parts[i]);
                currentPath = nextPath;
            }
        }
    }
}
#endif
