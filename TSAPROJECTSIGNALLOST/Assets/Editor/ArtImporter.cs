using UnityEditor;

namespace SignalLost.EditorTools
{
    /// <summary>Painted UI art (icons, portraits): keep alpha edges clean and the art sharp at every UI size.</summary>
    public class ArtImporter : AssetPostprocessor
    {
        public override uint GetVersion() { return 2; }

        private void OnPreprocessTexture()
        {
            if (!assetPath.Replace('\\', '/').Contains("/Resources/Art/")) return;
            TextureImporter t = (TextureImporter)assetImporter;
            t.textureType = TextureImporterType.Default;
            t.alphaIsTransparency = true;
            t.mipmapEnabled = true;
            t.wrapMode = UnityEngine.TextureWrapMode.Clamp;
            t.filterMode = UnityEngine.FilterMode.Trilinear;
            t.textureCompression = TextureImporterCompression.Uncompressed; // compression streaks the soft glows; all art is ~3 MB raw
            t.maxTextureSize = 256;
        }
    }
}
