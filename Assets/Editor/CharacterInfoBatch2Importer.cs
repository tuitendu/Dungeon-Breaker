using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

// Scoped strictly to CharacterInfo_Batch2. Does not modify existing scenes or prefabs.
public sealed class CharacterInfoBatch2Importer : AssetPostprocessor
{
    private const string Folder = "Assets/Sprites/UI_ProfilePanel/CharacterInfo_Batch2/Sprites/";
    private const string Report = "Assets/Sprites/UI_ProfilePanel/CharacterInfo_Batch2/UNITY_IMPORT_QA.txt";
    // Vector4 = Left / Bottom / Right / Top, original native pixels.
    private static readonly Dictionary<string, Vector4> Borders =
        new Dictionary<string, Vector4>(StringComparer.OrdinalIgnoreCase)
    {
        { "Icon_MATK_32x32.png", Vector4.zero },
        { "Icon_MDEF_32x32.png", Vector4.zero },
        { "Icon_Speed_32x32.png", Vector4.zero },
        { "Icon_Critical_32x32.png", Vector4.zero },
        { "HP_Bar_Frame_192x32.png", new Vector4(16, 8, 16, 8) },
        { "HP_Bar_Fill_160x16.png", Vector4.zero },
        { "MP_Bar_Frame_192x32.png", new Vector4(16, 8, 16, 8) },
        { "MP_Bar_Fill_160x16.png", Vector4.zero },
        { "EXP_Bar_Frame_192x32.png", new Vector4(16, 8, 16, 8) },
        { "EXP_Bar_Fill_160x16.png", Vector4.zero }
    };

    private void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith(Folder, StringComparison.OrdinalIgnoreCase)
            || !Borders.TryGetValue(Path.GetFileName(assetPath), out var border)) return;

        var importer = (TextureImporter)assetImporter;
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.spritePixelsPerUnit = 16f;
        importer.spriteBorder = border;
        importer.filterMode = FilterMode.Point;
        importer.mipmapEnabled = false;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.crunchedCompression = false;
        importer.npotScale = TextureImporterNPOTScale.None;
        importer.alphaIsTransparency = true;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.maxTextureSize = 2048;
    }

    [MenuItem("Tools/Dungeon Breaker/Character Info Batch 2/Apply & Verify")]
    public static void ApplyAndVerify()
    {
        int passed = 0, failed = 0;
        var report = new StringBuilder();
        report.AppendLine("Character Info Batch 2 - Unity Sprite Import QA");
        report.AppendLine("Sprite Single; Point; PPU16; Uncompressed; No Mipmaps; Clamp");
        report.AppendLine("Border order: Left / Bottom / Right / Top");
        foreach (var entry in Borders)
        {
            string path = Folder + entry.Key;
            if (!File.Exists(path)) { failed++; report.AppendLine("FAIL: MISSING " + path); continue; }
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            var expected = entry.Value;
            bool ok = importer != null && sprite != null &&
                importer.textureType == TextureImporterType.Sprite &&
                importer.spriteImportMode == SpriteImportMode.Single &&
                Mathf.Approximately(importer.spritePixelsPerUnit, 16f) &&
                importer.filterMode == FilterMode.Point &&
                importer.textureCompression == TextureImporterCompression.Uncompressed &&
                !importer.mipmapEnabled &&
                importer.wrapMode == TextureWrapMode.Clamp &&
                importer.alphaIsTransparency &&
                Equal(importer.spriteBorder, expected) &&
                Equal(sprite.border, expected) &&
                ((int)sprite.rect.width) % 16 == 0 && ((int)sprite.rect.height) % 16 == 0;
            if (ok) passed++; else failed++;
            report.AppendLine((ok ? "PASS " : "FAIL ") + entry.Key +
                " | border " + expected.x + "/" + expected.y + "/" + expected.z + "/" + expected.w +
                " | " + (sprite == null ? "NO SPRITE" : sprite.rect.width + "x" + sprite.rect.height));
        }
        report.AppendLine("SUMMARY: " + passed + " PASS / " + failed + " FAIL (10 expected)");
        File.WriteAllText(Report, report.ToString(), Encoding.UTF8);
        Debug.Log("[CharacterInfoBatch2] " + passed + "/10 PASS; " + failed + " FAIL. Report: " + Report);
        if (passed != 10 || failed != 0)
            throw new InvalidOperationException("CharacterInfo Batch 2 failed import check; see " + Report);
    }

    private static bool Equal(Vector4 a, Vector4 b)
    {
        return Mathf.Approximately(a.x, b.x) && Mathf.Approximately(a.y, b.y) &&
               Mathf.Approximately(a.z, b.z) && Mathf.Approximately(a.w, b.w);
    }
}
