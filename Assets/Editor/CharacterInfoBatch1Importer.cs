using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

// Import only the ten new native sprites; existing game assets are untouched.
public sealed class CharacterInfoBatch1Importer : AssetPostprocessor
{
    private const string Folder = "Assets/Sprites/UI_ProfilePanel/CharacterInfo_Batch1/Sprites/";
    private const string ReportPath = "Assets/Sprites/UI_ProfilePanel/CharacterInfo_Batch1/UNITY_IMPORT_QA.txt";

    // Order: Left, Bottom, Right, Top, in ORIGINAL pixels.
    private static readonly Dictionary<string, Vector4> Borders =
        new Dictionary<string, Vector4>(StringComparer.OrdinalIgnoreCase)
        {
            { "Character_Portrait_Frame_192x256.png", Vector4.zero },
            { "Avatar_Border_64x64.png", Vector4.zero },
            { "Avatar_Selected_64x64.png", Vector4.zero },
            { "Class_Swordsman_32x32.png", Vector4.zero },
            { "Class_Archer_32x32.png", Vector4.zero },
            { "Class_Mage_32x32.png", Vector4.zero },
            { "Icon_EXP_32x32.png", Vector4.zero },
            { "Icon_CombatPower_32x32.png", Vector4.zero },
            { "Icon_StatPoints_32x32.png", Vector4.zero },
            { "Stat_Row_320x48.png", new Vector4(16, 12, 16, 12) }
        };

    private void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith(Folder, StringComparison.OrdinalIgnoreCase) ||
            !Borders.TryGetValue(Path.GetFileName(assetPath), out var border))
            return;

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

    [MenuItem("Tools/Dungeon Breaker/Character Info Batch 1/Apply & Verify")]
    public static void ApplyAndVerify()
    {
        var report = new StringBuilder("Character Info Batch 1 - native pixel sprite QA\n");
        int passed = 0;
        int failed = 0;
        foreach (var entry in Borders)
        {
            string path = Folder + entry.Key;
            if (!File.Exists(path))
            {
                failed++;
                report.AppendLine("FAIL MISSING " + entry.Key);
                continue;
            }

            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            bool ok = importer != null && sprite != null &&
                importer.textureType == TextureImporterType.Sprite &&
                importer.spriteImportMode == SpriteImportMode.Single &&
                Mathf.Approximately(importer.spritePixelsPerUnit, 16f) &&
                importer.filterMode == FilterMode.Point &&
                !importer.mipmapEnabled &&
                importer.textureCompression == TextureImporterCompression.Uncompressed &&
                importer.wrapMode == TextureWrapMode.Clamp &&
                importer.spriteBorder == entry.Value &&
                sprite.border == entry.Value &&
                ((int)sprite.rect.width) % 16 == 0 &&
                ((int)sprite.rect.height) % 16 == 0;
            if (ok) passed++; else failed++;
            report.AppendLine((ok ? "PASS " : "FAIL ") + entry.Key +
                " | " + (sprite != null ? sprite.rect.width + "x" + sprite.rect.height : "missing") +
                " | border L/B/R/T " + entry.Value.ToString("F0"));
        }
        report.AppendLine("TOTAL " + passed + " PASS / " + failed + " FAIL");
        File.WriteAllText(ReportPath, report.ToString(), Encoding.UTF8);
        Debug.Log("[CharacterInfoBatch1] " + passed + "/10 PASS | " + failed + " FAIL | " + ReportPath);
        if (failed > 0 || passed != 10)
            throw new InvalidOperationException("CharacterInfoBatch1 import verification failed.");
    }
}
