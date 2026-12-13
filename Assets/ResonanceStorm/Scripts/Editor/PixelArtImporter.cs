#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace ResonanceStorm.Editor
{
    /// <summary>
    /// Automatically imports bespoke pixel-art images in Assets/ResonanceStorm/Resources/Art/
    /// as crisp uncompressed Sprites with proper 9-slice borders.
    /// </summary>
    public class PixelArtImporter : AssetPostprocessor
    {
        private void OnPreprocessTexture()
        {
            if (!assetPath.Contains("ResonanceStorm/Resources/Art/")) return;
            var importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.filterMode = FilterMode.Point;
            importer.mipmapEnabled = false;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.alphaIsTransparency = true;
            importer.maxTextureSize = 2048;

            if (assetPath.EndsWith("ui_panel_frame.png"))
            {
                importer.spriteBorder = new Vector4(120f, 96f, 120f, 96f);
            }
            if (assetPath.EndsWith("anim_plasma_wave.png"))
            {
                importer.wrapMode = TextureWrapMode.Repeat;
            }
        }
    }
}
#endif
