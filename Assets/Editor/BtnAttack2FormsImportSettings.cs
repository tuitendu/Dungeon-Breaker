using UnityEditor;
using UnityEngine;

// Import only the generated circular basic-attack button sprites.
public sealed class BtnAttack2FormsImportSettings : AssetPostprocessor
{
    private void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith("Assets/Resources/BtnAttack_2Forms/"))
            return;

        TextureImporter texture = (TextureImporter)assetImporter;
        texture.textureType = TextureImporterType.Sprite;
        texture.spriteImportMode = SpriteImportMode.Single;
        texture.spritePixelsPerUnit = 16f;
        texture.filterMode = FilterMode.Point;
        texture.mipmapEnabled = false;
        texture.alphaIsTransparency = true;
        texture.textureCompression = TextureImporterCompression.Uncompressed;
        texture.npotScale = TextureImporterNPOTScale.None;
    }
}
