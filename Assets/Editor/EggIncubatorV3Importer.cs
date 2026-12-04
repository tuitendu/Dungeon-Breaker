using System;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

// Scoped to the approved Egg Incubator V3 only; no existing prefabs or gameplay scripts changed.
public sealed class EggIncubatorV3Importer : AssetPostprocessor
{
    private const string Root = "Assets/Sprites/UI_ProfilePanel/EggIncubator_V3/";
    private const string QA = Root + "UNITY_IMPORT_QA.txt";

    private static bool Target(string path) =>
        path.StartsWith(Root, StringComparison.OrdinalIgnoreCase) &&
        (path.Contains("/01_Master_Eggs/") || path.Contains("/02_Egg_Animations/") ||
         path.Contains("/03_Incubator/") || path.Contains("/04_Effects/")) &&
        path.EndsWith(".png", StringComparison.OrdinalIgnoreCase);

    private static Vector4 Border(string path) =>
        path.EndsWith("/Incubator_Progress_Frame_96x16.png", StringComparison.OrdinalIgnoreCase)
        ? new Vector4(12, 4, 12, 4) : Vector4.zero;

    private void OnPreprocessTexture()
    {
        if (!Target(assetPath)) return;
        var importer = (TextureImporter)assetImporter;
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.spritePixelsPerUnit = 16f;
        var spriteSettings = new TextureImporterSettings();
        importer.ReadTextureSettings(spriteSettings);
        spriteSettings.spriteAlignment = (int)SpriteAlignment.Center;
        importer.SetTextureSettings(spriteSettings);
        importer.spriteBorder = Border(assetPath);
        importer.filterMode = FilterMode.Point;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.crunchedCompression = false;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.npotScale = TextureImporterNPOTScale.None;
        importer.maxTextureSize = 2048;
    }

    [MenuItem("Tools/Dungeon Breaker/Egg Incubator V3/Apply & Verify")]
    public static void ApplyAndVerify()
    {
        string[] ids = AssetDatabase.FindAssets("t:Texture2D", new[] { Root });
        var report = new StringBuilder("Egg Incubator V3 | Unity sprite import verification\n");
        report.AppendLine("Expected 36 PNG: 3 approved masters, 21 animation frames, 8 incubator sprites, 4 effects.");
        int passed = 0, failed = 0;
        foreach (string guid in ids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (!Target(path)) continue;
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            Vector4 expected = Border(path);
            bool ok = importer != null && sprite != null &&
                      importer.textureType == TextureImporterType.Sprite &&
                      importer.spriteImportMode == SpriteImportMode.Single &&
                      Mathf.Approximately(importer.spritePixelsPerUnit, 16f) &&
                      importer.filterMode == FilterMode.Point &&
                      importer.textureCompression == TextureImporterCompression.Uncompressed &&
                      !importer.mipmapEnabled && !importer.crunchedCompression &&
                      importer.wrapMode == TextureWrapMode.Clamp &&
                      Mathf.Approximately(sprite.pivot.x, sprite.rect.width * 0.5f) &&
                      Mathf.Approximately(sprite.pivot.y, sprite.rect.height * 0.5f) &&
                      Same(importer.spriteBorder, expected) && Same(sprite.border, expected) &&
                      Mathf.RoundToInt(sprite.rect.width) % 16 == 0 &&
                      Mathf.RoundToInt(sprite.rect.height) % 16 == 0;
            if (ok) passed++; else failed++;
            report.AppendLine((ok ? "PASS " : "FAIL ") + path +
                  " | border L/B/R/T=" + expected.x + "/" + expected.y + "/" + expected.z + "/" + expected.w);
        }
        report.AppendLine("SUMMARY: " + passed + " PASS / " + failed + " FAIL (36 expected)");
        File.WriteAllText(QA, report.ToString(), Encoding.UTF8);
        Debug.Log("[EggIncubatorV3] " + passed + "/36 PASS; " + failed + " FAIL; report: " + QA);
        if (passed != 36 || failed != 0)
            throw new InvalidOperationException("Egg Incubator V3 import verification failed. See " + QA);
    }

    private static bool Same(Vector4 a, Vector4 b) =>
        Mathf.Approximately(a.x,b.x) && Mathf.Approximately(a.y,b.y) &&
        Mathf.Approximately(a.z,b.z) && Mathf.Approximately(a.w,b.w);
}
