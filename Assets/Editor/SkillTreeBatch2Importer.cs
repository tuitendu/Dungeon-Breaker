using System;
using System.IO;
using UnityEditor;
using UnityEngine;

public sealed class SkillTreeBatch2Importer : AssetPostprocessor
{
    private const string Folder = "Assets/Sprites/UI_ProfilePanel/SkillTree_Batch2/Sprites/";
    private static readonly string[] Names = {
        "Connector_Horizontal_Locked_32x32.png", "Connector_Horizontal_Unlocked_32x32.png",
        "Connector_Vertical_Locked_32x32.png", "Connector_Vertical_Unlocked_32x32.png",
        "Connector_Corner_Locked_32x32.png", "Connector_Corner_Unlocked_32x32.png",
        "Connector_Branch_Locked_32x32.png", "Connector_Branch_Unlocked_32x32.png",
        "Upgrade_Plus_32x32.png", "Tier_Badge_32x32.png"
    };
    private void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith(Folder, StringComparison.OrdinalIgnoreCase) ||
            Array.FindIndex(Names, x => assetPath.EndsWith("/"+x, StringComparison.OrdinalIgnoreCase)) < 0) return;
        var i = (TextureImporter)assetImporter;
        i.textureType = TextureImporterType.Sprite;
        i.spriteImportMode = SpriteImportMode.Single;
        i.spritePixelsPerUnit = 16f;
        i.spriteBorder = Vector4.zero;
        i.filterMode = FilterMode.Point;
        i.mipmapEnabled = false;
        i.textureCompression = TextureImporterCompression.Uncompressed;
        i.crunchedCompression = false;
        i.alphaIsTransparency = true;
        i.wrapMode = TextureWrapMode.Clamp;
        i.npotScale = TextureImporterNPOTScale.None;
        i.maxTextureSize = 2048;
    }
    [MenuItem("Tools/Dungeon Breaker/Skill Tree Batch 2/Apply and Verify Imports")]
    public static void Verify()
    {
        int ok = 0;
        var report = new System.Text.StringBuilder();
        foreach (var name in Names)
        {
            var path = Folder + name;
            if (!File.Exists(path)) throw new FileNotFoundException(path);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            bool pass = importer != null && sprite != null &&
                importer.textureType == TextureImporterType.Sprite &&
                importer.spriteImportMode == SpriteImportMode.Single &&
                importer.filterMode == FilterMode.Point &&
                importer.textureCompression == TextureImporterCompression.Uncompressed &&
                !importer.mipmapEnabled &&
                Mathf.Approximately(importer.spritePixelsPerUnit, 16) &&
                (int)sprite.rect.width == 32 && (int)sprite.rect.height == 32;
            if(pass) ok++;
            report.AppendLine((pass ? "PASS " : "FAIL ") + name);
        }
        report.AppendLine("SUMMARY: "+ok+"/10 PASS");
        File.WriteAllText("Assets/Sprites/UI_ProfilePanel/SkillTree_Batch2/IMPORT_QA.txt",report.ToString());
        Debug.Log("[SkillTreeBatch2Importer] "+ok+"/10 PASS");
        if(ok!=10) throw new InvalidOperationException("SkillTreeBatch2 import validation failed");
    }
}