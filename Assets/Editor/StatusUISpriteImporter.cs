/*  ─────────────────────────────────────────────────────────────────────────
 *  StatusUISpriteImporter.cs
 *
 *  Tự động cấu hình TextureImporter chuẩn Pixel Art cho toàn bộ ảnh UI Status
 *  trong thư mục Assets/Sprites/UI_Status/:
 *    - Sprite Single, FilterMode.Point, Uncompressed, không Mipmap
 *    - Alpha Is Transparency = true
 *    - 9-slice border cho Status_Glow_Frame.png
 *  ───────────────────────────────────────────────────────────────────────── */
#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace RPG.UI.EditorTools
{
    public sealed class StatusUISpriteImporter : AssetPostprocessor
    {
        public const string STATUS_SPRITE_ROOT    = "Assets/Sprites/UI_Status/";
        private const string GLOW_FRAME_FILE_NAME = "Status_Glow_Frame.png";
        private static readonly Vector4 GLOW_FRAME_BORDER = new Vector4(16f, 16f, 16f, 16f);
        private const float PIXELS_PER_UNIT = 16f;

        /// <summary>
        /// Mô tả: Hook của Unity AssetPostprocessor chạy trước khi import texture trong Assets/Sprites/UI_Status/.
        /// Tham số: Không.
        /// Trả về: Không.
        /// Lỗi: Không.
        /// Tác dụng phụ: Cấu hình TextureImporter sang Sprite Single, Point filter và không nén.
        /// </summary>
        private void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(STATUS_SPRITE_ROOT, StringComparison.OrdinalIgnoreCase))
                return;

            TextureImporter importer = assetImporter as TextureImporter;
            if (importer == null) return;

            string fileName = Path.GetFileName(assetPath);
            bool isGlowFrame = string.Equals(fileName, GLOW_FRAME_FILE_NAME, StringComparison.OrdinalIgnoreCase);

            importer.textureType         = TextureImporterType.Sprite;
            importer.spriteImportMode    = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = PIXELS_PER_UNIT;
            importer.spriteBorder        = isGlowFrame ? GLOW_FRAME_BORDER : Vector4.zero;
            importer.filterMode          = FilterMode.Point;
            importer.textureCompression  = TextureImporterCompression.Uncompressed;
            importer.crunchedCompression = false;
            importer.mipmapEnabled       = false;
            importer.alphaIsTransparency = true;
            importer.wrapMode            = TextureWrapMode.Clamp;
            importer.npotScale           = TextureImporterNPOTScale.None;

            TextureImporterSettings settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteAlignment = (int)SpriteAlignment.Center;
            importer.SetTextureSettings(settings);
        }

        /// <summary>
        /// Mô tả: Ép re-import toàn bộ ảnh trong Assets/Sprites/UI_Status/ theo cấu hình chuẩn.
        /// Tham số: Không.
        /// Trả về: Không.
        /// Lỗi: Không.
        /// Tác dụng phụ: Gọi AssetDatabase.ImportAsset cho tất cả file PNG trong thư mục UI_Status.
        /// </summary>
        public static void ReimportAllStatusSprites()
        {
            if (!Directory.Exists(STATUS_SPRITE_ROOT)) return;

            string[] pngFiles = Directory.GetFiles(STATUS_SPRITE_ROOT, "*.png", SearchOption.TopDirectoryOnly);
            foreach (string filePath in pngFiles)
            {
                string assetPathNormalized = filePath.Replace('\\', '/');
                AssetDatabase.ImportAsset(assetPathNormalized, ImportAssetOptions.ForceUpdate);
            }
        }
    }
}
#endif

