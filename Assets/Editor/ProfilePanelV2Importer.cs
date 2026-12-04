using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

// Isolated importer: ONLY the new BaseUI_V2 directory is affected.
public sealed class ProfilePanelV2Importer : AssetPostprocessor
{
    private const string Folder = "Assets/Sprites/UI_ProfilePanel/BaseUI_V2/";
    // Unity Sprite border order: LEFT / BOTTOM / RIGHT / TOP, all in native pixels.
    private static readonly Dictionary<string, Vector4> Borders = new Dictionary<string, Vector4>(StringComparer.OrdinalIgnoreCase)
    {
        { "Tab_Normal.png", new Vector4(16, 12, 16, 12) },
        { "Tab_Active.png", new Vector4(16, 12, 16, 12) },
        { "Tab_Hover.png", new Vector4(16, 12, 16, 12) },
        { "Tab_Pressed.png", new Vector4(16, 12, 16, 12) },
        { "Tab_Disabled.png", new Vector4(16, 12, 16, 12) },
        { "Window_9Slice.png", new Vector4(16, 16, 16, 16) },
        { "CardFrame_9Slice.png", new Vector4(16, 16, 16, 16) },
        { "Header_Strip.png", new Vector4(16, 10, 16, 12) },
        { "Corner_TL.png", Vector4.zero },
        { "Corner_TR.png", Vector4.zero },
        { "Corner_BL.png", Vector4.zero },
        { "Corner_BR.png", Vector4.zero },
        { "Stat_Row.png", new Vector4(16, 10, 16, 10) },
        { "Item_Slot.png", new Vector4(12, 12, 12, 12) },
        { "Selection_Overlay.png", Vector4.zero },
        { "Button_Primary.png", new Vector4(16, 12, 16, 12) },
        { "Button_Secondary.png", new Vector4(16, 12, 16, 12) },
        { "Button_Plus.png", Vector4.zero },
        { "Button_Close.png", Vector4.zero }
    };

    private void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith(Folder, StringComparison.OrdinalIgnoreCase) ||
            !Borders.TryGetValue(Path.GetFileName(assetPath), out Vector4 border))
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

    [MenuItem("Tools/Dungeon Breaker/ProfilePanel Base UI V2/Apply & Verify Import Settings")]
    public static void ApplyAndVerify()
    {
        var report = new StringBuilder();
        int ok = 0;
        int failed = 0;
        report.AppendLine("Dungeon Breaker | ProfilePanel BaseUI V2 | Import validation");
        report.AppendLine("Folder: " + Folder);
        report.AppendLine("Expected: 19 RGBA PNG, Point, PPU 16, Sprite Single, Uncompressed, No MipMaps.");
        report.AppendLine("Borders: Left / Bottom / Right / Top (pixels)");
        report.AppendLine();

        foreach (var entry in Borders)
        {
            var path = Folder + entry.Key;
            if (!File.Exists(path))
            {
                failed++;
                report.AppendLine("FAIL MISSING " + path);
                continue;
            }

            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            var expected = entry.Value;
            bool valid = importer != null &&
                sprite != null &&
                importer.textureType == TextureImporterType.Sprite &&
                importer.spriteImportMode == SpriteImportMode.Single &&
                Mathf.Approximately(importer.spritePixelsPerUnit, 16f) &&
                importer.filterMode == FilterMode.Point &&
                importer.textureCompression == TextureImporterCompression.Uncompressed &&
                !importer.mipmapEnabled &&
                importer.wrapMode == TextureWrapMode.Clamp &&
                Same(importer.spriteBorder, expected) &&
                Same(sprite.border, expected) &&
                (int)sprite.rect.width % 16 == 0 &&
                (int)sprite.rect.height % 16 == 0;

            if (valid) ok++; else failed++;
            report.AppendLine((valid ? "PASS " : "FAIL ") + entry.Key +
                " | border " + expected.x + "/" + expected.y + "/" + expected.z + "/" + expected.w +
                " | importer: " + (importer == null ? "MISSING" : importer.filterMode + ", PPU=" + importer.spritePixelsPerUnit +
                ", compression=" + importer.textureCompression) +
                " | sprite: " + (sprite == null ? "MISSING" : sprite.rect.width + "x" + sprite.rect.height +
                ", border=" + sprite.border.ToString("F0")));
        }

        report.AppendLine();
        report.AppendLine("SUMMARY: " + ok + " PASS / " + failed + " FAIL (19 expected)");
        File.WriteAllText(Folder + "IMPORT_QA_REPORT.txt", report.ToString(), Encoding.UTF8);
        AssetDatabase.Refresh();
        Debug.Log("[ProfilePanelV2] " + ok + "/19 passed; " + failed +
            " failed. Report: " + Folder + "IMPORT_QA_REPORT.txt");
        if (failed != 0 || ok != 19)
            throw new InvalidOperationException("ProfilePanelV2 import check failed; read IMPORT_QA_REPORT.txt");
    }

    private static bool Same(Vector4 a, Vector4 b)
    {
        return Mathf.Approximately(a.x, b.x) && Mathf.Approximately(a.y, b.y) &&
               Mathf.Approximately(a.z, b.z) && Mathf.Approximately(a.w, b.w);
    }
}
