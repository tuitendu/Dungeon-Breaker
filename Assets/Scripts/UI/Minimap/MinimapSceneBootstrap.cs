using UnityEngine;
using UnityEngine.SceneManagement;

namespace RPG.UI.Minimap
{
    /// <summary>
    /// Tự động khởi tạo Minimap khi vào 2 map chính (MainHome & Desert_Map2) nếu Scene chưa gắn sẵn PF_MinimapHUD.
    /// Không tác động đến MainMenu, Story hoặc các phòng Interior_*.
    /// </summary>
    public static class MinimapSceneBootstrap
    {
        private const string MINIMAP_RESOURCES_PATH = "Minimap/PF_MinimapHUD";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Init()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            EnsureMinimapInCurrentScene();
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            EnsureMinimapInCurrentScene();
        }

        public static void EnsureMinimapInCurrentScene()
        {
            string sceneName = SceneManager.GetActiveScene().name;
            if (!MinimapController.IsSupportedScene(sceneName))
                return;

            // Đã có MinimapController đặt sẵn trong Scene
            if (Object.FindFirstObjectByType<MinimapController>(FindObjectsInactive.Include) != null)
                return;

            Canvas targetCanvas = FindGameplayHudCanvas();
            if (targetCanvas == null)
            {
                Debug.LogWarning($"[MinimapSceneBootstrap] Không tìm thấy HUD Canvas trong scene '{sceneName}'!");
                return;
            }

            GameObject prefab = Resources.Load<GameObject>(MINIMAP_RESOURCES_PATH);
            GameObject instance;
            FullMapPanelUI fullMap = null;

            if (prefab != null)
            {
                instance = Object.Instantiate(prefab, targetCanvas.transform, false);
                instance.name = "PF_MinimapHUD";
            }
            else
            {
                instance = MinimapUIBuilder.BuildMinimapHUD(targetCanvas.transform, default, out fullMap);
            }

            PlaceBelowModalPanels(instance.transform, targetCanvas.transform);
        }

        /// <summary>Tìm Canvas HUD chính (Canvas_EDM hoặc Canvas) đang chứa thanh máu/joystick.</summary>
        public static Canvas FindGameplayHudCanvas()
        {
            Canvas[] canvases = Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var c in canvases)
            {
                if (c == null) continue;
                string n = c.gameObject.name;
                if (n.Contains("Canvas_EDM") || n == "Canvas")
                    return c;
            }

            foreach (var c in canvases)
            {
                if (c != null && c.isRootCanvas && !c.gameObject.name.Contains("SceneLoader"))
                    return c;
            }

            return null;
        }

        /// <summary>Đặt sibling của Minimap nằm trên HUD thường nhưng dưới các panel modal (Dialogue, Shop, Quest, Profile).</summary>
        private static void PlaceBelowModalPanels(Transform hudElement, Transform canvasRoot)
        {
            int insertIndex = canvasRoot.childCount - 1;
            for (int i = 0; i < canvasRoot.childCount; i++)
            {
                string childLower = canvasRoot.GetChild(i).name.ToLowerInvariant();
                if (childLower.Contains("questboard") ||
                    childLower.Contains("profile") ||
                    childLower.Contains("dialogue") ||
                    childLower.Contains("shop") ||
                    childLower.Contains("inventorypanel"))
                {
                    insertIndex = Mathf.Min(insertIndex, i);
                }
            }
            hudElement.SetSiblingIndex(insertIndex);
        }
    }
}

