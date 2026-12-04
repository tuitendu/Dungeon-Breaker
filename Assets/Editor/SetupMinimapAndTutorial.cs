#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;
using RPG.UI.Minimap;
using RPG.Tutorial;
using Object = UnityEngine.Object;

namespace RPG.UI.EditorTools
{
    /// <summary>
    /// Công cụ 1-click cài đặt toàn bộ hệ thống Minimap (MainHome & Desert_Map2) và Hướng Dẫn Tân Thủ CTUT:
    /// 1. Import chuẩn Pixel Art cho chân dung NPC Hướng Dẫn (NPC_HuongDan_Portrait.png)
    /// 2. Tạo Prefab Assets/Resources/Minimap/PF_MinimapHUD.prefab
    /// 3. Tạo Prefab Assets/Resources/Tutorial/PF_TutorialHUD.prefab
    /// 4. Gắn TutorialManager vào GameManeger.prefab
    /// 5. Cài đặt PF_MinimapHUD & MinimapMarker vào ĐÚNG 2 map chính: MainHome.unity và Desert_Map2.unity
    ///    (Không đụng tới MainMenu, Story hay các phòng Interior_*)
    /// </summary>
    public static class SetupMinimapAndTutorial
    {
        private const string PORTRAIT_PATH       = "Assets/Database/NPCS/ImgAvt/NPC_HuongDan_Portrait.png";
        private const string DIALOGUE_BG_PATH    = "Assets/Sprites/UI_DIALOGUE/V2/DialoguePanel_BG_DungeonBreaker_V2_2108x464.png";
        private const string PORTRAIT_FRAME_PATH = "Assets/Sprites/UI_DIALOGUE/dialogue_portrait_frame.png";

        private const string CARD_FRAME_PATH     = "Assets/Sprites/UI_ProfilePanel/BaseUI_V2/CardFrame_9Slice.png";
        private const string WINDOW_FRAME_PATH   = "Assets/Sprites/UI_ProfilePanel/BaseUI_V2/Window_9Slice.png";
        private const string BTN_PRIMARY_PATH    = "Assets/Sprites/UI_ProfilePanel/BaseUI_V2/Button_Primary.png";
        private const string BTN_SECONDARY_PATH  = "Assets/Sprites/UI_ProfilePanel/BaseUI_V2/Button_Secondary.png";
        private const string BTN_CLOSE_PATH      = "Assets/Sprites/UI_ProfilePanel/BaseUI_V2/Button_Close.png";
        private const string HEADER_STRIP_PATH   = "Assets/Sprites/UI_ProfilePanel/BaseUI_V2/Header_Strip.png";

        private const string FONT_VN_PATH        = "Assets/TextMesh Pro/Examples & Extras/Fonts/Roboto-Bold-VN.asset";
        private const string GAMEMANAGER_PREFAB  = "Assets/Prefabs/TuitenDu/GameManeger/GameManeger.prefab";

        private const string MINIMAP_PREFAB_PATH  = "Assets/Resources/Minimap/PF_MinimapHUD.prefab";
        private const string TUTORIAL_PREFAB_PATH = "Assets/Resources/Tutorial/PF_TutorialHUD.prefab";

        private static readonly string[] MAIN_MAP_SCENES =
        {
            "Assets/Scenes/MainHome.unity",
            "Assets/Scenes/Desert_Map2.unity"
        };

        [MenuItem("Tools/Dungeon Breaker/Setup Minimap & Tutorial", false, 10)]
        public static void RunSetup()
        {
            ExecuteSetup(interactive: true);
        }

        /// <summary>Chạy không hộp thoại để dùng trong Unity -batchmode -executeMethod.</summary>
        public static void RunSetupBatch()
        {
            ExecuteSetup(interactive: false);
        }

        private static void ExecuteSetup(bool interactive)
        {
            if (interactive && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            string previousScenePath = SceneManager.GetActiveScene().path;

            try
            {
                EnsureFolders();
                ImportGuidePortrait();

                MinimapThemeAssets minimapTheme   = LoadMinimapTheme();
                TutorialThemeAssets tutorialTheme = LoadTutorialTheme(minimapTheme);

                GameObject minimapPrefab = BuildAndSaveMinimapPrefab(minimapTheme);
                BuildAndSaveTutorialPrefab(tutorialTheme);
                PatchGameManagerPrefab(tutorialTheme.GuidePortrait);

                foreach (string scenePath in MAIN_MAP_SCENES)
                {
                    if (File.Exists(scenePath))
                        InstallMinimapIntoMainScene(scenePath, minimapPrefab);
                    else
                        Debug.LogWarning($"[SetupMinimapAndTutorial] Không tìm thấy Scene: {scenePath}");
                }

                if (!string.IsNullOrEmpty(previousScenePath) && File.Exists(previousScenePath))
                    EditorSceneManager.OpenScene(previousScenePath, OpenSceneMode.Single);

                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
                Debug.Log("[SetupMinimapAndTutorial] Setup completed successfully!");

                if (interactive)
                {
                    EditorUtility.DisplayDialog(
                        "Setup Minimap & Tutorial",
                        "Cài đặt hoàn tất!\n\n" +
                        "• Đã tạo PF_MinimapHUD & PF_TutorialHUD trong Assets/Resources/\n" +
                        "• Đã gắn TutorialManager vào GameManeger.prefab\n" +
                        "• Đã cài Minimap + Marker vào 2 map chính: MainHome & Desert_Map2\n" +
                        "• Các phòng Interior_*, MainMenu, Story được giữ sạch không có Minimap.",
                        "Tuyệt vời"
                    );
                }
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
                if (interactive)
                    EditorUtility.DisplayDialog("Lỗi Setup", ex.Message, "Đóng");
                else
                    EditorApplication.Exit(1);
            }
        }

        [MenuItem("Tools/Dungeon Breaker/Reset Tutorial State Only (Test Tân Thủ)", false, 25)]
        public static void ResetTutorialOnlyInSaveFile()
        {
            if (Application.isPlaying && TutorialManager.Instance != null)
            {
                TutorialManager.Instance.ResetTutorialState(saveImmediately: true);
                Debug.Log("[SetupMinimapAndTutorial] Đã reset Tutorial trong phiên Play hiện tại!");
                return;
            }

            TutorialManager.DeleteTutorialJsonFile();

            string dir = Application.persistentDataPath;
            string[] saveFiles = Directory.Exists(dir)
                ? Directory.GetFiles(dir, "save_slot_*.json")
                : Array.Empty<string>();

            int updatedCount = 0;
            foreach (string filePath in saveFiles)
            {
                try
                {
                    string json = File.ReadAllText(filePath);
                    SaveData data = JsonUtility.FromJson<SaveData>(json);
                    if (data == null) continue;

                    data.tutorialStepIndex   = 0;
                    data.tutorialCompleted   = false;
                    data.tutorialSkipped     = false;
                    data.tutorialStarterGift = false;
                    data.tutorialMap2Shown   = false;

                    File.WriteAllText(filePath, JsonUtility.ToJson(data, prettyPrint: true));
                    updatedCount++;
                }
                catch (Exception ex)
                {
                    Debug.LogWarning($"[SetupMinimapAndTutorial] Không reset được {filePath}: {ex.Message}");
                }
            }

            string msg = updatedCount > 0
                ? $"Đã đặt lại trạng thái Hướng Dẫn Tân Thủ trong {updatedCount} file Save JSON."
                : "Chưa có file Save JSON nào. Vào game sẽ tự chạy Hướng Dẫn Tân Thủ từ đầu!";
            EditorUtility.DisplayDialog("Reset Tutorial", msg, "OK");
        }

        // ── Bước 1 & 2: Import & Load Theme ──────────────────────────────────────

        private static void EnsureFolders()
        {
            EnsureDir("Assets/Resources");
            EnsureDir("Assets/Resources/Minimap");
            EnsureDir("Assets/Resources/Tutorial");
        }

        private static void EnsureDir(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace("\\", "/");
            string folder = Path.GetFileName(path);
            AssetDatabase.CreateFolder(parent, folder);
        }

        private static void ImportGuidePortrait()
        {
            TextureImporter ti = AssetImporter.GetAtPath(PORTRAIT_PATH) as TextureImporter;
            if (ti == null) return;

            bool dirty = false;
            if (ti.textureType != TextureImporterType.Sprite)        { ti.textureType = TextureImporterType.Sprite; dirty = true; }
            if (ti.spriteImportMode != SpriteImportMode.Single)      { ti.spriteImportMode = SpriteImportMode.Single; dirty = true; }
            if (ti.filterMode != FilterMode.Point)                   { ti.filterMode = FilterMode.Point; dirty = true; }
            if (ti.mipmapEnabled)                                    { ti.mipmapEnabled = false; dirty = true; }
            if (!ti.alphaIsTransparency)                             { ti.alphaIsTransparency = true; dirty = true; }
            if (ti.textureCompression != TextureImporterCompression.Uncompressed)
            {
                ti.textureCompression = TextureImporterCompression.Uncompressed;
                dirty = true;
            }

            if (dirty) ti.SaveAndReimport();
        }

        private static MinimapThemeAssets LoadMinimapTheme()
        {
            return new MinimapThemeAssets
            {
                CardFrame9Slice = AssetDatabase.LoadAssetAtPath<Sprite>(CARD_FRAME_PATH),
                Window9Slice    = AssetDatabase.LoadAssetAtPath<Sprite>(WINDOW_FRAME_PATH),
                ButtonPrimary   = AssetDatabase.LoadAssetAtPath<Sprite>(BTN_PRIMARY_PATH),
                ButtonClose     = AssetDatabase.LoadAssetAtPath<Sprite>(BTN_CLOSE_PATH),
                HeaderStrip     = AssetDatabase.LoadAssetAtPath<Sprite>(HEADER_STRIP_PATH),
                FontVN          = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FONT_VN_PATH)
            };
        }

        private static TutorialThemeAssets LoadTutorialTheme(MinimapThemeAssets minimapTheme)
        {
            return new TutorialThemeAssets
            {
                DialoguePanelBG = AssetDatabase.LoadAssetAtPath<Sprite>(DIALOGUE_BG_PATH),
                PortraitFrame   = AssetDatabase.LoadAssetAtPath<Sprite>(PORTRAIT_FRAME_PATH),
                GuidePortrait   = AssetDatabase.LoadAssetAtPath<Sprite>(PORTRAIT_PATH),
                CardFrame9Slice = minimapTheme.CardFrame9Slice,
                ButtonPrimary   = minimapTheme.ButtonPrimary,
                ButtonSecondary = AssetDatabase.LoadAssetAtPath<Sprite>(BTN_SECONDARY_PATH),
                FontVN          = minimapTheme.FontVN
            };
        }

        // ── Bước 3 & 4: Build Prefabs ────────────────────────────────────────────

        private static GameObject BuildAndSaveMinimapPrefab(MinimapThemeAssets theme)
        {
            GameObject tempRoot = MinimapUIBuilder.BuildMinimapHUD(null, theme, out _);
            ClearNonAssetRuntimeSprites(tempRoot);

            GameObject saved = PrefabUtility.SaveAsPrefabAsset(tempRoot, MINIMAP_PREFAB_PATH);
            Object.DestroyImmediate(tempRoot);
            return saved;
        }

        private static void BuildAndSaveTutorialPrefab(TutorialThemeAssets theme)
        {
            GameObject tempRoot = TutorialUIBuilder.BuildTutorialHUD(null, theme);
            ClearNonAssetRuntimeSprites(tempRoot);

            PrefabUtility.SaveAsPrefabAsset(tempRoot, TUTORIAL_PREFAB_PATH);
            Object.DestroyImmediate(tempRoot);
        }

        /// <summary>Xóa tham chiếu Sprite sinh ra trong RAM (không phải asset trên đĩa) để Prefab không báo Missing Sprite.</summary>
        private static void ClearNonAssetRuntimeSprites(GameObject root)
        {
            UnityEngine.UI.Image[] images = root.GetComponentsInChildren<UnityEngine.UI.Image>(true);
            foreach (var img in images)
            {
                if (img.sprite != null && !AssetDatabase.Contains(img.sprite))
                    img.sprite = null;
            }
        }

        // ── Bước 5: Gắn TutorialManager vào GameManeger.prefab ───────────────────

        private static void PatchGameManagerPrefab(Sprite guidePortrait)
        {
            GameObject prefabRoot = PrefabUtility.LoadPrefabContents(GAMEMANAGER_PREFAB);
            if (prefabRoot == null)
            {
                Debug.LogWarning($"[SetupMinimapAndTutorial] Không load được {GAMEMANAGER_PREFAB}");
                return;
            }

            try
            {
                TutorialManager mgr = prefabRoot.GetComponent<TutorialManager>();
                if (mgr == null)
                    mgr = prefabRoot.AddComponent<TutorialManager>();

                SerializedObject so = new SerializedObject(mgr);
                SerializedProperty portProp = so.FindProperty("defaultGuidePortrait");
                if (portProp != null && guidePortrait != null)
                    portProp.objectReferenceValue = guidePortrait;
                SerializedProperty testProp = so.FindProperty("disableSaveForTesting");
                if (testProp != null)
                    testProp.boolValue = false;
                so.ApplyModifiedPropertiesWithoutUndo();

                PrefabUtility.SaveAsPrefabAsset(prefabRoot, GAMEMANAGER_PREFAB);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(prefabRoot);
            }
        }

        // ── Bước 6: Cài Minimap & Marker vào đúng 2 Map chính ────────────────────

        private static void InstallMinimapIntoMainScene(string scenePath, GameObject minimapPrefab)
        {
            Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            Canvas canvas = MinimapSceneBootstrap.FindGameplayHudCanvas();
            if (canvas == null)
            {
                Debug.LogWarning($"[SetupMinimapAndTutorial] Không thấy HUD Canvas trong {scene.name}");
                return;
            }

            MinimapController[] olds = Object.FindObjectsByType<MinimapController>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var old in olds)
            {
                if (old != null) Object.DestroyImmediate(old.gameObject);
            }

            GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(minimapPrefab, canvas.transform);
            inst.name = "PF_MinimapHUD";

            int insertIdx = canvas.transform.childCount - 1;
            for (int i = 0; i < canvas.transform.childCount; i++)
            {
                Transform c = canvas.transform.GetChild(i);
                if (c == inst.transform) continue;
                string lower = c.name.ToLowerInvariant();
                if (lower.Contains("questboard") ||
                    lower.Contains("profile") ||
                    lower.Contains("dialogue") ||
                    lower.Contains("shop") ||
                    lower.Contains("inventorypanel"))
                {
                    insertIdx = Mathf.Min(insertIdx, i);
                }
            }
            inst.transform.SetSiblingIndex(insertIdx);

            DiscoverAndPersistMarkers(scene.name);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log($"[SetupMinimapAndTutorial] Đã cài Minimap & Marker vào Scene {scene.name}");
        }

        private static void DiscoverAndPersistMarkers(string sceneName)
        {
            Physics2D.SyncTransforms();

            // Xóa toàn bộ MinimapMarker cũ trước khi quét lại để loại sạch các spawner không có EnemyStats
            MinimapMarker[] oldMarkers = Object.FindObjectsByType<MinimapMarker>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var oldMarker in oldMarkers)
            {
                if (oldMarker == null) continue;
                GameObject go = oldMarker.gameObject;
                Object.DestroyImmediate(oldMarker);
                EditorUtility.SetDirty(go);
            }

            MapBoundaryManager boundaryMgr = Object.FindFirstObjectByType<MapBoundaryManager>();
            Collider2D boundary = boundaryMgr != null ? boundaryMgr.BoundaryCollider : null;

            MinimapController.PopulateSceneMarkers(
                sceneName,
                boundary,
                useBoundsFallback: true,
                onMarkerAdded: EditorUtility.SetDirty
            );
        }
    }
}
#endif
