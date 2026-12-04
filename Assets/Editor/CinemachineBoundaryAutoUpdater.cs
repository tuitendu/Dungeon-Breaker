using UnityEngine;
using UnityEditor;
using Unity.Cinemachine;

/// <summary>
/// Tool chạy ngầm trong Unity Editor:
/// Mỗi khi bạn chỉnh sửa đỉnh của PolygonCollider2D, kéo scale hoặc di chuyển GameObject Boundary trong Scene View,
/// tool sẽ tự động gọi InvalidateBoundingShapeCache() ngay lập tức để Camera cập nhật kích thước mới mà không bị dính cache cũ.
/// </summary>
[InitializeOnLoad]
public static class CinemachineBoundaryAutoUpdater
{
    static CinemachineBoundaryAutoUpdater()
    {
        Selection.selectionChanged += OnSelectionOrSceneChanged;
        Undo.undoRedoPerformed += ForceRefreshAllConfiners;
    }

    private static void OnSelectionOrSceneChanged()
    {
        if (Selection.activeGameObject != null)
        {
            Collider2D col = Selection.activeGameObject.GetComponent<Collider2D>();
            if (col != null)
            {
                string nameLower = Selection.activeGameObject.name.ToLower();
                if (nameLower.Contains("boundary") || nameLower.Contains("confiner") || nameLower.Contains("border"))
                {
                    ForceRefreshAllConfiners();
                }
            }
        }
    }

    [MenuItem("Tools/Map Boundary/🔄 Refresh Camera Confiners Cache %#r")]
    public static void ForceRefreshAllConfiners()
    {
        CinemachineConfiner2D[] confiners = Object.FindObjectsByType<CinemachineConfiner2D>(FindObjectsSortMode.None);
        foreach (var confiner in confiners)
        {
            if (confiner != null)
            {
                confiner.InvalidateBoundingShapeCache();
            }
        }

        MapBoundaryManager boundaryManager = Object.FindFirstObjectByType<MapBoundaryManager>();
        if (boundaryManager != null)
        {
            boundaryManager.ApplyConfinerInstant();
        }
    }
}
