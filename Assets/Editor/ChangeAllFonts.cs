#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using TMPro;
using System.IO;

/// <summary>
/// Script Editor nâng cấp: Đổi Font toàn bộ Scene VÀ tất cả Prefabs trong dự án.
/// </summary>
public class ChangeAllFonts : EditorWindow
{
    [MenuItem("Tools/Đổi Tất Cả Font (Cả Scene & Prefabs)")]
    public static void ChangeAllFontsEverywhere()
    {
        // 1. Tìm Font Asset Tiếng Việt (Roboto-Bold-VN hoặc Roboto-Bold SDF)
        TMP_FontAsset targetFont = null;

        string[] guids = AssetDatabase.FindAssets("t:TMP_FontAsset Roboto-Bold-VN");
        if (guids.Length == 0)
        {
            guids = AssetDatabase.FindAssets("t:TMP_FontAsset Roboto-Bold");
        }

        if (guids.Length > 0)
        {
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
                if (font != null)
                {
                    targetFont = font;
                    break;
                }
            }
        }

        if (targetFont == null)
        {
            EditorUtility.DisplayDialog("Lỗi", "Không tìm thấy file Font Asset Tiếng Việt trong Project!\nHãy tạo file Font Asset trước.", "OK");
            return;
        }

        int sceneCount = 0;
        int prefabCount = 0;

        // 2. Đổi Font cho tất cả ô Text trong Scene hiện tại
        TMP_Text[] sceneTexts = Object.FindObjectsByType<TMP_Text>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (var text in sceneTexts)
        {
            Undo.RecordObject(text, "Change Font");
            text.font = targetFont;
            EditorUtility.SetDirty(text);
            sceneCount++;
        }
        UnityEditor.SceneManagement.EditorSceneManager.MarkAllScenesDirty();

        // 3. Đổi Font cho tất cả Prefabs trong dự án (Assets/Prefabs...)
        string[] prefabGuids = AssetDatabase.FindAssets("t:Prefab");
        foreach (string prefabGuid in prefabGuids)
        {
            string prefabPath = AssetDatabase.GUIDToAssetPath(prefabGuid);
            GameObject prefabObj = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (prefabObj == null) continue;

            TMP_Text[] prefabTexts = prefabObj.GetComponentsInChildren<TMP_Text>(true);
            if (prefabTexts.Length > 0)
            {
                bool modified = false;
                foreach (var text in prefabTexts)
                {
                    if (text.font != targetFont)
                    {
                        text.font = targetFont;
                        EditorUtility.SetDirty(text);
                        modified = true;
                        prefabCount++;
                    }
                }
                if (modified)
                {
                    PrefabUtility.SavePrefabAsset(prefabObj);
                }
            }
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        EditorUtility.DisplayDialog("Thành công Rực Rỡ!", 
            $"Đã đổi Font sang '{targetFont.name}':\n- Trong Scene: {sceneCount} ô Text\n- Trong Prefabs: {prefabCount} ô Text\n\nBây giờ khi Play Game các ô UI sinh ra sẽ KHÔNG BAO GIỜ bị đổi về LiberationSans nữa!", "OK");
        
        Debug.Log($"[ChangeAllFonts] Done! Scene: {sceneCount}, Prefabs: {prefabCount}.");
    }
}
#endif
