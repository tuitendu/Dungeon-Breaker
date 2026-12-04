using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

// Only affects isolated CharacterInfo_Batch3 PNGs; existing game UI is unchanged.
public sealed class CharacterInfoBatch3Importer : AssetPostprocessor
{
    private const string Folder = "Assets/Sprites/UI_ProfilePanel/CharacterInfo_Batch3/Sprites/";
    private const string Report = "Assets/Sprites/UI_ProfilePanel/CharacterInfo_Batch3/UNITY_IMPORT_QA.txt";
    // Left, Bottom, Right, Top — original native pixels.
    private static readonly Dictionary<string, Vector4> Borders =
        new Dictionary<string, Vector4>(StringComparer.OrdinalIgnoreCase)
        {
            {"Button_Plus_32x32.png", Vector4.zero},
            {"Button_Confirm_160x48.png", new Vector4(40, 12, 16, 12)},
            {"Button_Reset_160x48.png", new Vector4(40, 12, 16, 12)}
        };

    private void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith(Folder, StringComparison.OrdinalIgnoreCase) ||
            !Borders.TryGetValue(Path.GetFileName(assetPath), out Vector4 border))
            return;

        TextureImporter importer = (TextureImporter)assetImporter;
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

    [MenuItem("Tools/Dungeon Breaker/Character Info Batch 3/Apply & Verify")]
    public static void ApplyAndVerify()
    {
        var report = new StringBuilder();
        report.AppendLine("Dungeon Breaker | Character Info Batch 3 | Unity import QA");
        report.AppendLine("Expected: 3 native RGBA PNG, Point, PPU16, Single, No Compression, No MipMaps");
        report.AppendLine("Border order L/B/R/T");
        int passed = 0, failed = 0;

        foreach (var item in Borders)
        {
            string path = Folder + item.Key;
            if (!File.Exists(path))
            {
                failed++;
                report.AppendLine("FAIL MISSING " + item.Key);
                continue;
            }
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            bool ok = importer != null && sprite != null
                && importer.textureType == TextureImporterType.Sprite
                && importer.spriteImportMode == SpriteImportMode.Single
                && Mathf.Approximately(importer.spritePixelsPerUnit, 16f)
                && importer.filterMode == FilterMode.Point
                && !importer.mipmapEnabled
                && importer.textureCompression == TextureImporterCompression.Uncompressed
                && importer.wrapMode == TextureWrapMode.Clamp
                && importer.alphaIsTransparency
                && Same(importer.spriteBorder, item.Value)
                && Same(sprite.border, item.Value)
                && (int)sprite.rect.width % 16 == 0
                && (int)sprite.rect.height % 16 == 0;
            if (ok) passed++; else failed++;
            report.AppendLine((ok ? "PASS " : "FAIL ") + item.Key
                + " | border L/B/R/T=" + item.Value.x + "/"
                + item.Value.y + "/" + item.Value.z + "/" + item.Value.w
                + " | dimensions=" + (sprite == null ? "MISSING" :
                    sprite.rect.width + "x" + sprite.rect.height));
        }
        report.AppendLine("SUMMARY: " + passed + " PASS / " + failed + " FAIL (3 expected)");
        File.WriteAllText(Report, report.ToString(), Encoding.UTF8);
        Debug.Log("[CharacterInfoBatch3] " + passed + "/3 PASS; " + failed + " FAIL; report=" + Report);
        if (passed != 3 || failed != 0)
            throw new InvalidOperationException("Batch3 Unity import verification failed; read " + Report);
    }

    private static bool Same(Vector4 a, Vector4 b) =>
        Mathf.Approximately(a.x,b.x) && Mathf.Approximately(a.y,b.y) &&
        Mathf.Approximately(a.z,b.z) && Mathf.Approximately(a.w,b.w);
}
