using UnityEditor;

namespace SweetSpot.ViewEditor
{
    /// <summary>
    /// Resources/Art altındaki dokuların içe aktarma ayarları tek yerde: kodla yüklenen oyun sanatı hep aynı biçimde gelsin
    /// (Default doku, sRGB, sıkıştırmasız, kenar kıvrımı yok; arka plan dışında mipmap açık: küçük gösterimde tırtıklanma olmasın).
    /// </summary>
    public sealed class ArtImportSettings : AssetPostprocessor
    {
        public const string ArtRoot = "Assets/SweetSpot/View/Resources/Art/";

        private void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(ArtRoot, System.StringComparison.Ordinal)) return;
            TextureImporter importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Default;
            importer.textureShape = TextureImporterShape.Texture2D;
            importer.sRGBTexture = true;
            importer.alphaSource = TextureImporterAlphaSource.FromInput;
            importer.alphaIsTransparency = true;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.isReadable = false;
            importer.mipmapEnabled = !assetPath.Contains("/Background/");
            importer.filterMode = UnityEngine.FilterMode.Bilinear;
            importer.wrapMode = UnityEngine.TextureWrapMode.Clamp;
            importer.maxTextureSize = 4096;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.spriteImportMode = SpriteImportMode.None;
        }
    }
}
