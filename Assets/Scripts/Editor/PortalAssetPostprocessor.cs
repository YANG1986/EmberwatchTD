using UnityEditor;
using UnityEngine;

namespace Emberwatch.EditorTools
{
    /// <summary>
    /// Import settings for the user-supplied Tuff Ash Portal (left spawn gate). Base colour
    /// stays sRGB; its tangent-space normal map is a real Unity normal map; the combined
    /// metallic-smoothness map stays linear for URP/Lit.
    /// </summary>
    public sealed class PortalAssetPostprocessor : AssetPostprocessor
    {
        public override uint GetVersion()
        {
            return 1;
        }

        private void OnPreprocessTexture()
        {
            string path = assetPath.Replace('\\', '/');
            if (!path.StartsWith("Assets/Resources/Props/TuffAshPortal/"))
            {
                return;
            }

            TextureImporter importer = assetImporter as TextureImporter;
            if (importer == null)
            {
                return;
            }

            importer.mipmapEnabled = true;
            importer.anisoLevel = 4;
            importer.maxTextureSize = 2048;
            string lower = path.ToLowerInvariant();
            if (lower.EndsWith("/normal.png"))
            {
                importer.textureType = TextureImporterType.NormalMap;
                importer.sRGBTexture = false;
            }
            else if (lower.EndsWith("/metallic_smoothness.png"))
            {
                importer.textureType = TextureImporterType.Default;
                importer.sRGBTexture = false;
                importer.alphaSource = TextureImporterAlphaSource.FromInput;
            }
            else
            {
                importer.textureType = TextureImporterType.Default;
                importer.sRGBTexture = true;
            }
        }
    }
}
