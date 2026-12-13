#if UNITY_EDITOR
using UnityEditor;

namespace ResonanceStorm.Editor
{
    /// <summary>
    /// Automatically imports pixel fonts under Assets/ResonanceStorm/Resources/Fonts/
    /// with crisp un-antialiased Raster rendering.
    /// </summary>
    public class PixelFontImporter : AssetPostprocessor
    {
        private void OnPreprocessAsset()
        {
            if (!assetPath.Contains("ResonanceStorm/Resources/Fonts/")) return;
            if (assetImporter is TrueTypeFontImporter ttf)
            {
                ttf.fontRenderingMode = FontRenderingMode.HintedRaster;
                ttf.fontTextureCase = FontTextureCase.Dynamic;
                ttf.includeFontData = true;
            }
        }
    }
}
#endif
