using UnityEditor;
using UnityEngine;

namespace Shade.EditorTools
{
    /// <summary>Import rules for generated pixel art: 32 PPU, point filtering, no compression, per-folder pivots.</summary>
    public class ArtImporter : AssetPostprocessor
    {
        private const string ArtRoot = "Assets/Shade/Art/";

        /// <summary>Bump when the rules below change so Unity re-imports the art.</summary>
        public override uint GetVersion() => 3;

        /// <summary>Pixel font: hinted raster keeps glyph edges crisp.</summary>
        private void OnPreprocessAsset()
        {
            if (!assetPath.StartsWith("Assets/Shade/Fonts/") || !(assetImporter is TrueTypeFontImporter fi)) return;
            fi.fontTextureCase = FontTextureCase.Dynamic;
            fi.fontRenderingMode = FontRenderingMode.HintedRaster;
            fi.includeFontData = true;
        }

        private void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(ArtRoot)) return;
            var ti = (TextureImporter)assetImporter;
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.spritePixelsPerUnit = 32;
            ti.filterMode = FilterMode.Point;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.mipmapEnabled = false;
            ti.alphaIsTransparency = true;

            var settings = new TextureImporterSettings();
            ti.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            settings.spriteAlignment = (int)SpriteAlignment.Center;
            settings.wrapMode = TextureWrapMode.Clamp;

            string file = System.IO.Path.GetFileNameWithoutExtension(assetPath);
            if (assetPath.Contains("/Art/UI/"))
            {
                settings.spritePixelsPerUnit = 100f / 3f; // 1 sprite pixel = 3 canvas units at the 1920x1080 reference
                if (file == "panel") settings.spriteBorder = new Vector4(14, 14, 14, 14);
                else if (file == "keycap") settings.spriteBorder = new Vector4(6, 6, 6, 6);
            }
            else if (assetPath.Contains("/Characters/"))
            {
                settings.spriteAlignment = (int)SpriteAlignment.Custom;
                settings.spritePivot = new Vector2(0.5f, 2f / 48f); // feet
            }
            else if (assetPath.Contains("/Background/"))
            {
                settings.wrapModeU = TextureWrapMode.Repeat; // tile sideways only, no bleed from the bottom row
                settings.wrapModeV = TextureWrapMode.Clamp;
                settings.spriteAlignment = (int)SpriteAlignment.BottomCenter;
                if (file == "sky") settings.spriteAlignment = (int)SpriteAlignment.Center;
            }
            else if (file.StartsWith("lantern") || file == "torii" || file == "sign" || file == "grass" || file == "spikes" || file.StartsWith("trap"))
            {
                settings.spriteAlignment = (int)SpriteAlignment.BottomCenter;
            }
            else if (file == "paper_lantern")
            {
                settings.spriteAlignment = (int)SpriteAlignment.TopCenter;
            }

            if (assetPath.Contains("/FX/")) ti.filterMode = FilterMode.Bilinear;
            if (file == "glow") ti.filterMode = FilterMode.Bilinear;
            ti.SetTextureSettings(settings);
        }
    }
}
