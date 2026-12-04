using System;
using System.IO;
using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEngine;

// This importer changes ONLY the 18 new images; all original ThirdParty/UI and gameplay images stay intact.
public sealed class ProfileMissingV3Importer : AssetPostprocessor
{
    internal const string Root = "Assets/Sprites/UI_ProfilePanel/MissingAssets_V3/";
    internal static readonly Dictionary<string, Vector4> Borders =
        new Dictionary<string, Vector4>(StringComparer.OrdinalIgnoreCase)
        {
            {"Icon_Skill_Strength_32x32.png", Vector4.zero},
            {"Icon_Skill_Sword_Mastery_32x32.png", Vector4.zero},
            {"Icon_Skill_Critical_32x32.png", Vector4.zero},
            {"Icon_Skill_Blade_32x32.png", Vector4.zero},
            {"Icon_Skill_Defense_32x32.png", Vector4.zero},
            {"Icon_Skill_Speed_32x32.png", Vector4.zero},
            {"Icon_Skill_Mystic_32x32.png", Vector4.zero},
            {"Icon_Skill_Luck_32x32.png", Vector4.zero},
            {"Skill_Info_Frame_256x320.png", new Vector4(24, 24, 24, 24)},
            {"Upgrade_Button_Normal_160x48.png", new Vector4(12, 10, 12, 10)},
            {"Upgrade_Button_Disabled_160x48.png", new Vector4(12, 10, 12, 10)},
            {"Skill_Point_Coin_16x16.png", Vector4.zero},
            {"Egg_Slot_Normal_64x64.png", new Vector4(16, 16, 16, 16)},
            {"Egg_Slot_Selected_64x64.png", new Vector4(16, 16, 16, 16)},
            {"Egg_Slot_Empty_64x64.png", new Vector4(16, 16, 16, 16)},
            {"Egg_Place_Button_128x32.png", new Vector4(12, 8, 12, 8)},
            {"Egg_Collect_Button_128x32.png", new Vector4(12, 8, 12, 8)},
            {"Incubator_Frame_128x160.png", new Vector4(16, 16, 16, 16)}
        };

    private void OnPreprocessTexture()
    {
        string name = Path.GetFileName(assetPath);
        if (!assetPath.StartsWith(Root, StringComparison.OrdinalIgnoreCase) ||
            !Borders.TryGetValue(name, out Vector4 border)) return;
        var importer = (TextureImporter)assetImporter;
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.spritePixelsPerUnit = 16f;
        importer.spriteBorder = border;
        importer.filterMode = FilterMode.Point;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.crunchedCompression = false;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.npotScale = TextureImporterNPOTScale.None;
        var settings = new TextureImporterSettings();
        importer.ReadTextureSettings(settings);
        settings.spriteAlignment = (int)SpriteAlignment.Center;
        importer.SetTextureSettings(settings);
    }

    [MenuItem("Tools/Dungeon Breaker/Profile V3/01 Import 18 Sprites and Verify")]
    public static void ApplyAndVerify()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Cannot modify assets while in Play Mode.");
        var log = new StringBuilder("PROFILE V3 - 18 isolated sprites import verification\n");
        int pass = 0, fail = 0;
        foreach (var item in Borders)
        {
            var folder = item.Key.StartsWith("Icon_Skill_", StringComparison.OrdinalIgnoreCase)
                ? "01_SkillIcons/" : item.Key.StartsWith("Skill_Info_", StringComparison.OrdinalIgnoreCase)
                || item.Key.StartsWith("Upgrade_Button_", StringComparison.OrdinalIgnoreCase)
                || item.Key.StartsWith("Skill_Point_", StringComparison.OrdinalIgnoreCase)
                ? "02_SkillDetails/" : "03_EggUI/";
            string path = Root + folder + item.Key;
            if (!File.Exists(path)) { fail++; log.AppendLine("MISSING " + path); continue; }
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            bool ok = importer != null && sprite != null &&
                importer.textureType == TextureImporterType.Sprite &&
                importer.spriteImportMode == SpriteImportMode.Single &&
                Mathf.Approximately(importer.spritePixelsPerUnit, 16f) &&
                Mathf.Approximately(sprite.pixelsPerUnit, 16f) &&
                importer.filterMode == FilterMode.Point &&
                importer.textureCompression == TextureImporterCompression.Uncompressed &&
                !importer.mipmapEnabled && importer.wrapMode == TextureWrapMode.Clamp &&
                importer.spriteBorder == item.Value && sprite.border == item.Value;
            if (ok) pass++; else fail++;
            log.AppendLine((ok ? "PASS " : "FAIL ") + path +
                " border=" + item.Value + " PPU=" +
                (importer != null ? importer.spritePixelsPerUnit.ToString() : "MISSING"));
        }
        log.AppendLine("SUMMARY=" + pass + " PASS, " + fail + " FAIL");
        const string report = "Assets/Sprites/UI_ProfilePanel/MissingAssets_V3/IMPORT_QA.txt";
        File.WriteAllText(report, log.ToString(), new UTF8Encoding(false));
        Debug.Log("[ProfileMissingV3Importer] " + pass + "/18 PASS; report=" + report);
        if (fail != 0 || pass != 18)
            throw new InvalidOperationException("Profile V3 sprite import failed. Read " + report);
    }
}

// Explicit one-shot request; no implicit recurring edit of the project.
[InitializeOnLoad]
public static class ProfileMissingV3AutoImport
{
    private const string RequestPath = "ProjectSettings/ProfileV3ImportRequested.txt";
    static ProfileMissingV3AutoImport()
    {
        if (File.Exists(RequestPath)) EditorApplication.delayCall += Run;
    }
    private static void Run()
    {
        if (!File.Exists(RequestPath)) return;
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (EditorApplication.isCompiling || EditorApplication.isUpdating)
        { EditorApplication.delayCall += Run; return; }
        try
        {
            ProfileMissingV3Importer.ApplyAndVerify();
            File.Delete(RequestPath);
            Debug.Log("[ProfileV3] One-shot import and QA finished.");
        }
        catch (Exception ex)
        {
            File.WriteAllText("ProjectSettings/ProfileV3ImportFailed.txt", ex.ToString());
            File.Delete(RequestPath);
            Debug.LogError("[ProfileV3] Import failed, see ProjectSettings/ProfileV3ImportFailed.txt: " + ex.Message);
        }
    }
}
