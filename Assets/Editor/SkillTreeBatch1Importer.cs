using System;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

// Scoped to SkillTree_Batch1 only; will not alter any pre-existing sprites/prefabs.
public sealed class SkillTreeBatch1Importer : AssetPostprocessor
{
    private const string Folder = "Assets/Sprites/UI_ProfilePanel/SkillTree_Batch1/Sprites/";
    private const string ReportPath = "Assets/Sprites/UI_ProfilePanel/SkillTree_Batch1/UNITY_IMPORT_QA.txt";
    private static readonly string[] Files = {
        "Branch_Warrior_32x32.png", "Branch_Luck_32x32.png",
        "Branch_Defense_32x32.png", "Branch_Mystic_32x32.png",
        "Node_Locked_64x64.png", "Node_Available_64x64.png",
        "Node_Unlocked_64x64.png", "Node_Selected_64x64.png",
        "Node_Maxed_64x64.png", "Lock_Overlay_32x32.png"
    };

    private void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith(Folder, StringComparison.OrdinalIgnoreCase)) return;
        string name = Path.GetFileName(assetPath);
        if (Array.FindIndex(Files, x => string.Equals(x, name, StringComparison.OrdinalIgnoreCase)) < 0)
            return;
        TextureImporter t = (TextureImporter)assetImporter;
        t.textureType = TextureImporterType.Sprite;
        t.spriteImportMode = SpriteImportMode.Single;
        t.spritePixelsPerUnit = 16f;
        t.spriteBorder = Vector4.zero;
        t.filterMode = FilterMode.Point;
        t.textureCompression = TextureImporterCompression.Uncompressed;
        t.crunchedCompression = false;
        t.mipmapEnabled = false;
        t.alphaIsTransparency = true;
        t.wrapMode = TextureWrapMode.Clamp;
        t.npotScale = TextureImporterNPOTScale.None;
        t.maxTextureSize = 2048;
    }

    [MenuItem("Tools/Dungeon Breaker/Skill Tree Batch 1/Apply and Verify")]
    public static void ApplyAndVerify()
    {
        int pass = 0, fail = 0;
        var sb = new StringBuilder("Skill Tree Batch 1 — Unity Sprite Import QA\n");
        sb.AppendLine("Sprite Single | Point | PPU 16 | Compression None | MipMaps Off | Clamp | Border zero");
        foreach (string name in Files)
        {
            string path = Folder + name;
            if (!File.Exists(path))
            {
                fail++;
                sb.AppendLine("FAIL MISSING " + name);
                continue;
            }
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            TextureImporter t = AssetImporter.GetAtPath(path) as TextureImporter;
            Sprite s = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            int expected = name.StartsWith("Node_", StringComparison.OrdinalIgnoreCase) ? 64 : 32;
            bool ok = t != null && s != null
                && t.textureType == TextureImporterType.Sprite
                && t.spriteImportMode == SpriteImportMode.Single
                && Mathf.Approximately(t.spritePixelsPerUnit, 16f)
                && t.filterMode == FilterMode.Point
                && t.textureCompression == TextureImporterCompression.Uncompressed
                && !t.crunchedCompression
                && !t.mipmapEnabled
                && t.wrapMode == TextureWrapMode.Clamp
                && t.alphaIsTransparency
                && t.spriteBorder == Vector4.zero
                && s.border == Vector4.zero
                && Mathf.Approximately(s.pixelsPerUnit, 16f)
                && (int)s.rect.width == expected
                && (int)s.rect.height == expected;
            if (ok) pass++; else fail++;
            sb.AppendLine((ok ? "PASS " : "FAIL ") + name
                + " | expected " + expected + "x" + expected
                + " | sprite " + (s == null ? "MISSING" : s.rect.width + "x" + s.rect.height));
        }
        sb.AppendLine("SUMMARY: " + pass + " PASS / " + fail + " FAIL (10 expected)");
        File.WriteAllText(ReportPath, sb.ToString(), Encoding.UTF8);
        Debug.Log("[SkillTreeBatch1] " + pass + "/10 PASS; " + fail + " FAIL | " + ReportPath);
        if (pass != 10 || fail > 0)
            throw new InvalidOperationException("Skill Tree Batch 1 import QA failed; see " + ReportPath);
    }
}
