using System;
using System.IO;
using System.Text;
using RPG.UI.SkillTree;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

public static class SkillTreeBatch1CanvasValidation
{
    private const string CanvasPath = "Assets/Prefabs/TuitenDu/Canvas/Canvas.prefab";
    private const string Report = "Assets/Sprites/UI_ProfilePanel/SkillTree_Batch1/CANVAS_INTEGRATION_QA.txt";

    [MenuItem("Tools/Dungeon Breaker/Skill Tree Batch 1/Verify In-Game Canvas")]
    public static void Verify()
    {
        var sb = new StringBuilder();
        sb.AppendLine("SkillTree Batch 1 | In-Game Canvas Nested Prefab QA");
        sb.AppendLine("Source Canvas: " + CanvasPath);
        GameObject root = PrefabUtility.LoadPrefabContents(CanvasPath);
        int failures = 0;
        try
        {
            var panel = root.GetComponentInChildren<UISkillTreePanel>(true);
            if (panel == null)
            {
                sb.AppendLine("FAIL: nested UISkillTreePanel not found");
                failures++;
            }
            else
            {
                var so = new SerializedObject(panel);
                var branchButtons = so.FindProperty("branchButtons");
                string[] names = { "Branch_Warrior_32x32", "Branch_Luck_32x32",
                    "Branch_Defense_32x32", "Branch_Mystic_32x32" };
                for (int i = 0; i < 4; ++i)
                {
                    Button button = branchButtons != null && branchButtons.arraySize == 4
                        ? branchButtons.GetArrayElementAtIndex(i).objectReferenceValue as Button
                        : null;
                    Image icon = button == null ? null : button.transform.Find("PixelBranchIcon")?.GetComponent<Image>();
                    bool ok = icon != null && icon.sprite != null && icon.sprite.name == names[i];
                    if (!ok) failures++;
                    sb.AppendLine((ok ? "PASS " : "FAIL ") + "Nested Branch " + i + " -> " +
                        (icon != null && icon.sprite != null ? icon.sprite.name : "missing"));
                }
            }

            var nodes = root.GetComponentsInChildren<UISkillTreeNode>(true);
            if (nodes.Length != 33)
            {
                failures++;
                sb.AppendLine("FAIL: expected 33 static nodes, found " + nodes.Length);
            }
            foreach (var node in nodes)
            {
                var so = new SerializedObject(node);
                Image frame = so.FindProperty("pixelNodeFrame")?.objectReferenceValue as Image;
                var icon = so.FindProperty("iconImage")?.objectReferenceValue as Image;
                Button button = so.FindProperty("nodeButton")?.objectReferenceValue as Button;
                bool ok = frame != null && frame.sprite != null &&
                    frame.sprite.name.StartsWith("Node_") && icon != null && button != null
                    && so.FindProperty("pixelSelected")?.objectReferenceValue != null;
                if (!ok) failures++;
                sb.AppendLine((ok ? "PASS " : "FAIL ") + node.name +
                    " | status frame=" + (frame == null || frame.sprite == null ? "missing" : frame.sprite.name));
            }

            sb.AppendLine("SUMMARY: " + failures + " ERRORS; " +
                nodes.Length + " nodes in in-game Canvas nested UI_ProfilePanel");
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }

        File.WriteAllText(Report, sb.ToString(), Encoding.UTF8);
        AssetDatabase.ImportAsset(Report);
        Debug.Log("[SkillTreeBatch1Canvas] " + failures + " errors. Report: " + Report);
        if (failures > 0)
            throw new InvalidOperationException("Nested Canvas skill-tree validation failed.");
    }
}
