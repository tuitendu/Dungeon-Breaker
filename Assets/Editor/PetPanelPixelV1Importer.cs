using System;
using System.IO;
using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEngine;

// Applies only to the new PetPanel_Pixel_V1 sprite folder.
public sealed class PetPanelPixelV1Importer : AssetPostprocessor
{
    private const string Folder = "Assets/Sprites/UI_ProfilePanel/PetPanel_Pixel_V1/Sprites/";
    private const string ReportPath = "Assets/Sprites/UI_ProfilePanel/PetPanel_Pixel_V1/UNITY_IMPORT_QA.txt";
    private static readonly string[] SpriteNames = {
        "Pet_Portrait_Frame_160x160.png",
        "Pet_Empty_Portrait_160x160.png",
        "Pet_List_Slot_Normal_64x64.png",
        "Pet_List_Slot_Selected_64x64.png",
        "Pet_List_Slot_Locked_64x64.png",
        "Companion_Active_32x32.png",
        "Companion_Inactive_32x32.png",
        "Icon_Pet_Level_32x32.png",
        "Icon_Pet_Skill_32x32.png",
        "Icon_Stat_Bonus_32x32.png",
        "Rarity_Common_Frame_64x64.png",
        "Rarity_Rare_Frame_64x64.png",
        "Rarity_Epic_Frame_64x64.png",
        "Rarity_Legendary_Frame_64x64.png",
        "Switch_Pet_Normal_160x48.png",
        "Switch_Pet_Pressed_160x48.png",
        "Pet_Stat_Bonus_Panel_192x160.png"
    };

    // Unity order: left / bottom / right / top, measured in original pixels.
    private static readonly Dictionary<string, Vector4> Borders =
        new Dictionary<string, Vector4>(StringComparer.OrdinalIgnoreCase)
        {
            {"Switch_Pet_Normal_160x48.png", new Vector4(42, 12, 16, 12)},
            {"Switch_Pet_Pressed_160x48.png", new Vector4(42, 12, 16, 12)},
            {"Pet_Stat_Bonus_Panel_192x160.png", new Vector4(16, 16, 16, 16)}
        };

    private static bool TryGetBorder(string path, out Vector4 border)
    {
        border = Vector4.zero;
        if (!path.StartsWith(Folder, StringComparison.OrdinalIgnoreCase)) return false;
        string name = Path.GetFileName(path);
        if (Array.FindIndex(SpriteNames, n => string.Equals(n, name, StringComparison.OrdinalIgnoreCase)) < 0)
            return false;
        if (Borders.TryGetValue(name, out Vector4 b)) border = b;
        return true;
    }

    private void OnPreprocessTexture()
    {
        if (!TryGetBorder(assetPath, out Vector4 border)) return;
        TextureImporter i = (TextureImporter)assetImporter;
        i.textureType = TextureImporterType.Sprite;
        i.spriteImportMode = SpriteImportMode.Single;
        i.spritePixelsPerUnit = 16f;
        i.spriteBorder = border;
        i.filterMode = FilterMode.Point;
        i.mipmapEnabled = false;
        i.textureCompression = TextureImporterCompression.Uncompressed;
        i.crunchedCompression = false;
        i.alphaIsTransparency = true;
        i.wrapMode = TextureWrapMode.Clamp;
        i.npotScale = TextureImporterNPOTScale.None;
        i.maxTextureSize = 2048;
    }

    [MenuItem("Tools/Dungeon Breaker/Pet Panel Pixel V1/Apply & Verify")]
    public static void ApplyAndVerify()
    {
        var report = new StringBuilder("Pet Panel Pixel V1 — Unity import QA\n");
        report.AppendLine("Expected: 17 PNG | Single / Point / PPU16 / Uncompressed / No MipMaps / Clamp");
        report.AppendLine("Border L/B/R/T in source pixels.");
        int passed = 0, failed = 0;
        foreach (string name in SpriteNames)
        {
            string path = Folder + name;
            if (!File.Exists(path))
            {
                report.AppendLine("FAIL MISSING " + name);
                failed++; continue;
            }
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            TextureImporter i = AssetImporter.GetAtPath(path) as TextureImporter;
            Sprite sp = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            Vector4 border = Borders.TryGetValue(name, out Vector4 b) ? b : Vector4.zero;
            bool valid = i != null && sp != null
                && i.textureType == TextureImporterType.Sprite
                && i.spriteImportMode == SpriteImportMode.Single
                && Mathf.Approximately(i.spritePixelsPerUnit, 16f)
                && i.filterMode == FilterMode.Point
                && !i.mipmapEnabled
                && i.textureCompression == TextureImporterCompression.Uncompressed
                && !i.crunchedCompression
                && i.alphaIsTransparency
                && i.wrapMode == TextureWrapMode.Clamp
                && Same(i.spriteBorder, border) && Same(sp.border, border)
                && ((int)sp.rect.width)%16 == 0 && ((int)sp.rect.height)%16 == 0;
            if (valid) passed++; else failed++;
            report.AppendLine((valid ? "PASS " : "FAIL ") + name
                + " | size=" + (sp == null ? "MISSING" : sp.rect.width+"x"+sp.rect.height)
                + " | Border="+border.x+"/"+border.y+"/"+border.z+"/"+border.w);
        }
        report.AppendLine("SUMMARY: "+passed+" PASS / "+failed+" FAIL (17 expected)");
        File.WriteAllText(ReportPath, report.ToString(), Encoding.UTF8);
        Debug.Log("[PetPanelPixelV1] "+passed+"/17 PASS, "+failed+" FAIL, "+ReportPath);
        if (passed != 17 || failed != 0)
            throw new InvalidOperationException("PetPanelPixelV1 QA failed. Check "+ReportPath);
    }

    private static bool Same(Vector4 a, Vector4 b)
    {
        return Mathf.Approximately(a.x,b.x) && Mathf.Approximately(a.y,b.y)
            && Mathf.Approximately(a.z,b.z) && Mathf.Approximately(a.w,b.w);
    }
}
