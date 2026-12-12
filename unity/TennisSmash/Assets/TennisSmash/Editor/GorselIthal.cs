// Marka görsellerinin içe aktarma ayarı (2026-12-08). Neden kodda: .meta dosyaları depoda yok (Birdie düzeni), Unity
// varsayılanı NPOT dokuyu 2'nin kuvvetine çeker (1290×2796 → 1024×2048: oran bozulur) ve 2048'e küçültür.
// Simge: sıkıştırmasız 1024, alfa yok (App Store 1024'lük simgede alfa kabul etmez). Açılış: oran korunur, mip yok
// (tam ekran tek boy), yüksek kaliteli sıkıştırma (iOS'ta ASTC).
using UnityEditor;

namespace TennisSmash.EditorTools
{
    public class GorselIthal : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            bool simge = assetPath == CiBuild.Icon, acilis = assetPath.StartsWith("Assets/Resources/acilis/");
            // Menü simgeleri ve eşya küçük resimleri (2026-12-11): alfa korunur, oran bozulmaz, küçültülerek çizildiği için mip açık.
            if (assetPath.StartsWith("Assets/Resources/ui/") && assetPath.EndsWith(".png"))
            {
                var u = (TextureImporter)assetImporter; u.npotScale = TextureImporterNPOTScale.None; u.mipmapEnabled = true; u.sRGBTexture = true;
                u.alphaSource = TextureImporterAlphaSource.FromInput; u.alphaIsTransparency = true; u.wrapMode = UnityEngine.TextureWrapMode.Clamp;
                u.maxTextureSize = 512; u.textureCompression = TextureImporterCompression.CompressedHQ; return;
            }
            // Karakter renk atlası (2026-12-12): 8×8 düz renk hücresi, yüzler hücre ortasından okur. Mip açık (hücre 64 px, uzak
            // kamerada komşu renge taşmaz), sıkıştırma düz renkte kayıpsız sayılır.
            if (assetPath.StartsWith("Assets/Resources/karakter/") && assetPath.EndsWith(".png"))
            {
                var k = (TextureImporter)assetImporter; k.npotScale = TextureImporterNPOTScale.None; k.mipmapEnabled = true; k.sRGBTexture = true;
                k.alphaSource = TextureImporterAlphaSource.None; k.wrapMode = UnityEngine.TextureWrapMode.Clamp; k.maxTextureSize = 512;
                k.textureCompression = TextureImporterCompression.CompressedHQ; return;
            }
            if (!simge && !acilis) return;
            var t = (TextureImporter)assetImporter;
            t.npotScale = TextureImporterNPOTScale.None; t.mipmapEnabled = false; t.sRGBTexture = true;
            bool alfa = assetPath.EndsWith(".png") && !simge;   // top.png alfalıdır; simge ve jpg açılış alfasız
            t.alphaSource = alfa ? TextureImporterAlphaSource.FromInput : TextureImporterAlphaSource.None; t.alphaIsTransparency = alfa; t.wrapMode = UnityEngine.TextureWrapMode.Clamp;
            t.maxTextureSize = simge ? 1024 : 4096;
            t.textureCompression = simge ? TextureImporterCompression.Uncompressed : TextureImporterCompression.CompressedHQ;
        }
    }
}
