using System;
using System.IO;
using System.Text;
using RPG.UI.SkillTree;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

public static class SkillTreeBatch1Integration
{
    private const string SpriteFolder = "Assets/Sprites/UI_ProfilePanel/SkillTree_Batch1/Sprites/";
    private const string ProfilePrefab = "Assets/Prefabs/TuitenDu/Profiel/UI_ProfilePanel.prefab";
    private const string DynamicPrefabA = "Assets/Resources/UISkillTreeNode.prefab";
    private const string DynamicPrefabB = "Assets/Database/Skill_Tree/UISkillTreeNode.prefab";
    private const string ReportPath = "Assets/Sprites/UI_ProfilePanel/SkillTree_Batch1/INTEGRATION_QA.txt";
    private static Sprite locked, available, unlocked, selected, maxed, lockBadge;
    private static Sprite[] branchIcons;

    [MenuItem("Tools/Dungeon Breaker/Skill Tree Batch 1/Integrate into UI Profile Panel")]
    public static void Integrate()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Exit Play Mode before editing skill-tree prefabs.");

        LoadSpritesOrThrow();
        int mainNodes = PatchMainPrefab();
        int dynamicNodes = PatchNodePrefab(DynamicPrefabA) + PatchNodePrefab(DynamicPrefabB);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Verify();
        Debug.Log("[SkillTreeBatch1Integration] Integration complete: " +
            mainNodes + " static nodes, " + dynamicNodes + " template nodes, 4 branch badges.");
    }

    [MenuItem("Tools/Dungeon Breaker/Skill Tree Batch 1/Verify Integrated Prefabs")]
    public static void Verify()
    {
        LoadSpritesOrThrow();
        var sb = new StringBuilder();
        sb.AppendLine("Dungeon Breaker Skill Tree Batch 1 | Prefab Integration QA");
        sb.AppendLine("Only branch icons and node visuals changed. Existing TMP & upgrade logic preserved.");
        int errors = 0;
        int staticNodes = 0, dynamicNodes = 0;

        GameObject main = PrefabUtility.LoadPrefabContents(ProfilePrefab);
        try
        {
            var panel = main.GetComponentInChildren<UISkillTreePanel>(true);
            if (panel == null)
            {
                errors++;
                sb.AppendLine("FAIL: UISkillTreePanel missing from UI_ProfilePanel prefab");
            }
            else
            {
                var so = new SerializedObject(panel);
                var prop = so.FindProperty("branchButtons");
                if (prop == null || prop.arraySize != 4)
                {
                    errors++;
                    sb.AppendLine("FAIL: expected 4 branch buttons");
                }
                else
                {
                    for (int i = 0; i < 4; ++i)
                    {
                        Button tab = prop.GetArrayElementAtIndex(i).objectReferenceValue as Button;
                        var badge = tab == null ? null : tab.transform.Find("PixelBranchIcon");
                        Image badgeImage = badge == null ? null : badge.GetComponent<Image>();
                        bool ok = badgeImage != null && badgeImage.sprite == branchIcons[i]
                            && !badgeImage.raycastTarget;
                        sb.AppendLine((ok ? "PASS " : "FAIL ") + "BranchTab " + i + " -> " +
                            (badgeImage != null && badgeImage.sprite != null ? badgeImage.sprite.name : "missing"));
                        if (!ok) errors++;
                    }
                }
            }

            var nodes = main.GetComponentsInChildren<UISkillTreeNode>(true);
            staticNodes = nodes.Length;
            if (staticNodes == 0) { errors++; sb.AppendLine("FAIL: No static skill nodes found"); }
            foreach (var node in nodes)
                if (!VerifyNode(node, sb, "Static")) errors++;
        }
        finally { PrefabUtility.UnloadPrefabContents(main); }

        foreach (string path in new [] { DynamicPrefabA, DynamicPrefabB })
        {
            GameObject go = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var node = go.GetComponentInChildren<UISkillTreeNode>(true);
                if (node == null) { errors++; sb.AppendLine("FAIL: no UISkillTreeNode in " + path); }
                else { dynamicNodes++; if (!VerifyNode(node, sb, path)) errors++; }
            }
            finally { PrefabUtility.UnloadPrefabContents(go); }
        }

        sb.AppendLine("SUMMARY: " + errors + " ERRORS, 4 branch icons, " +
            staticNodes + " static nodes, " + dynamicNodes + " dynamic prefab templates");
        File.WriteAllText(ReportPath, sb.ToString(), Encoding.UTF8);
        AssetDatabase.ImportAsset(ReportPath);
        Debug.Log("[SkillTreeBatch1Integration] " + errors + " errors. Report: " + ReportPath);
        if (errors != 0 || staticNodes == 0 || dynamicNodes != 2)
            throw new InvalidOperationException("SkillTreeBatch1 integration QA failed. See " + ReportPath);
    }

    private static bool VerifyNode(UISkillTreeNode node, StringBuilder sb, string label)
    {
        var so = new SerializedObject(node);
        Image frame = so.FindProperty("pixelNodeFrame")?.objectReferenceValue as Image;
        bool ok = frame != null && frame.sprite != null && frame.sprite.name.StartsWith("Node_")
            && frame.type == Image.Type.Simple && !frame.raycastTarget
            && CheckProp(so, "pixelLocked", locked)
            && CheckProp(so, "pixelAvailable", available)
            && CheckProp(so, "pixelUnlocked", unlocked)
            && CheckProp(so, "pixelSelected", selected)
            && CheckProp(so, "pixelMaxed", maxed);
        Image icon = so.FindProperty("iconImage")?.objectReferenceValue as Image;
        if (icon == null || icon.sprite == null) { // Skill SO icons can be unassigned in template; allow no sprite
            if (icon == null) ok = false;
        }
        var button = so.FindProperty("nodeButton")?.objectReferenceValue as Button;
        if (button == null) ok = false;
        sb.AppendLine((ok ? "PASS " : "FAIL ") + label + " Node " + node.name +
            " frame=" + (frame == null || frame.sprite == null ? "missing" : frame.sprite.name) +
            " button=" + (button == null ? "missing" : "linked"));
        return ok;
    }

    private static bool CheckProp(SerializedObject so, string name, Sprite sprite)
    {
        var p = so.FindProperty(name);
        return p != null && p.objectReferenceValue == sprite;
    }

    private static int PatchMainPrefab()
    {
        var root = PrefabUtility.LoadPrefabContents(ProfilePrefab);
        try
        {
            var panel = root.GetComponentInChildren<UISkillTreePanel>(true);
            if (panel == null) throw new InvalidOperationException("UI_ProfilePanel missing UISkillTreePanel.");

            var so = new SerializedObject(panel);
            var buttons = so.FindProperty("branchButtons");
            if (buttons == null || buttons.arraySize != 4)
                throw new InvalidOperationException("Expected exactly four SkillTree branch tabs.");

            for (int i = 0; i < 4; ++i)
            {
                Button tab = buttons.GetArrayElementAtIndex(i).objectReferenceValue as Button;
                if (tab == null) throw new InvalidOperationException("Null branch button at index " + i);
                Transform child = tab.transform.Find("PixelBranchIcon");
                GameObject go;
                if (child == null)
                {
                    go = new GameObject("PixelBranchIcon", typeof(RectTransform), typeof(Image));
                    go.transform.SetParent(tab.transform, false);
                }
                else go = child.gameObject;

                var rt = (RectTransform)go.transform;
                rt.anchorMin = new Vector2(0, 0.5f);
                rt.anchorMax = new Vector2(0, 0.5f);
                rt.pivot = new Vector2(0, 0.5f);
                rt.anchoredPosition = new Vector2(12, 0);
                rt.sizeDelta = new Vector2(32, 32);
                var image = go.GetComponent<Image>();
                image.sprite = branchIcons[i];
                image.type = Image.Type.Simple;
                image.preserveAspect = true;
                image.raycastTarget = false;
                image.color = Color.white;
            }

            var nodes = root.GetComponentsInChildren<UISkillTreeNode>(true);
            if (nodes.Length == 0) throw new InvalidOperationException("No static skill nodes in UI_ProfilePanel");
            foreach (var node in nodes) PatchNode(node);
            PrefabUtility.SaveAsPrefabAsset(root, ProfilePrefab);
            return nodes.Length;
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }

    private static int PatchNodePrefab(string path)
    {
        var root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            var node = root.GetComponentInChildren<UISkillTreeNode>(true);
            if (node == null)
                throw new InvalidOperationException("UISkillTreeNode absent in prefab: " + path);
            PatchNode(node);
            PrefabUtility.SaveAsPrefabAsset(root, path);
            return 1;
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }

    private static void PatchNode(UISkillTreeNode node)
    {
        var so = new SerializedObject(node);
        Image icon = so.FindProperty("iconImage")?.objectReferenceValue as Image;
        if (icon == null) throw new InvalidOperationException("Node has no iconImage: " + node.name);

        Image frame;
        Transform iconBox = node.transform.Find("IconBox");
        if (iconBox != null)
        {
            frame = iconBox.GetComponent<Image>();
            if (frame == null)
                throw new InvalidOperationException("IconBox missing Image: " + node.name);

            RectTransform rt = (RectTransform)iconBox;
            rt.sizeDelta = new Vector2(64, 64);
            rt.anchoredPosition = new Vector2(12, 0);

            // Keep a separate 32x32 skill icon centered over the 64x64 state frame.
            RectTransform iconRT = icon.rectTransform;
            iconRT.anchorMin = iconRT.anchorMax = new Vector2(0.5f, 0.5f);
            iconRT.pivot = new Vector2(0.5f, 0.5f);
            iconRT.anchoredPosition = Vector2.zero;
            iconRT.sizeDelta = new Vector2(32, 32);
        }
        else
        {
            // The generic node templates do not have IconBox. Add a non-interactive
            // frame as a sibling behind the existing skill icon.
            Transform parent = icon.transform.parent;
            Transform existing = parent.Find("PixelNodeFrame");
            GameObject go;
            if (existing == null)
            {
                go = new GameObject("PixelNodeFrame", typeof(RectTransform), typeof(Image));
                go.transform.SetParent(parent, false);
            }
            else go = existing.gameObject;

            frame = go.GetComponent<Image>();
            var sourceRT = icon.rectTransform;
            var frameRT = (RectTransform)go.transform;
            frameRT.anchorMin = sourceRT.anchorMin;
            frameRT.anchorMax = sourceRT.anchorMax;
            frameRT.pivot = sourceRT.pivot;
            frameRT.anchoredPosition = sourceRT.anchoredPosition;
            frameRT.sizeDelta = new Vector2(64, 64);
            go.transform.SetSiblingIndex(Mathf.Max(0, icon.transform.GetSiblingIndex()));
        }

        frame.sprite = locked;
        frame.type = Image.Type.Simple;
        frame.preserveAspect = true;
        frame.color = Color.white;
        frame.raycastTarget = false;
        icon.color = Color.white;
        icon.preserveAspect = true;
        icon.raycastTarget = false;

        SetObject(so, "pixelNodeFrame", frame);
        SetObject(so, "pixelLocked", locked);
        SetObject(so, "pixelAvailable", available);
        SetObject(so, "pixelUnlocked", unlocked);
        SetObject(so, "pixelSelected", selected);
        SetObject(so, "pixelMaxed", maxed);
        so.ApplyModifiedPropertiesWithoutUndo();

        Transform lockOverlay = node.transform.Find("LockOverlay");
        if (lockOverlay != null && iconBox != null)
        {
            // No changes to lock logic. This badge is a visible child of the
            // same GameObject that UISkillTreeNode activates for locked nodes.
            Transform child = lockOverlay.Find("PixelLockBadge");
            GameObject go;
            if (child == null)
            {
                go = new GameObject("PixelLockBadge", typeof(RectTransform), typeof(Image));
                go.transform.SetParent(lockOverlay, false);
            }
            else go = child.gameObject;
            var rt = (RectTransform)go.transform;
            rt.anchorMin = new Vector2(0, 0.5f);
            rt.anchorMax = new Vector2(0, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(44, 0);
            rt.sizeDelta = new Vector2(32, 32);
            var img = go.GetComponent<Image>();
            img.sprite = lockBadge;
            img.color = Color.white;
            img.raycastTarget = false;
            img.type = Image.Type.Simple;

            // Existing translucent overlay still covers the card and retains
            // text/semantics. Lighten enough for the native pixel frame to show.
            Image darkOverlay = lockOverlay.GetComponent<Image>();
            if (darkOverlay != null) darkOverlay.color = new Color(0.05f, 0.07f, 0.13f, 0.58f);
        }
    }

    private static void SetObject(SerializedObject so, string name, UnityEngine.Object value)
    {
        SerializedProperty prop = so.FindProperty(name);
        if (prop == null) throw new InvalidOperationException("Missing serialized field: " + name);
        prop.objectReferenceValue = value;
    }

    private static void LoadSpritesOrThrow()
    {
        locked = Load("Node_Locked_64x64.png");
        available = Load("Node_Available_64x64.png");
        unlocked = Load("Node_Unlocked_64x64.png");
        selected = Load("Node_Selected_64x64.png");
        maxed = Load("Node_Maxed_64x64.png");
        lockBadge = Load("Lock_Overlay_32x32.png");
        branchIcons = new Sprite[] {
            Load("Branch_Warrior_32x32.png"),
            Load("Branch_Luck_32x32.png"),
            Load("Branch_Defense_32x32.png"),
            Load("Branch_Mystic_32x32.png")
        };
    }

    private static Sprite Load(string filename)
    {
        Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(SpriteFolder + filename);
        if (sprite == null) throw new FileNotFoundException("Missing sprite: " + SpriteFolder + filename);
        return sprite;
    }
}
