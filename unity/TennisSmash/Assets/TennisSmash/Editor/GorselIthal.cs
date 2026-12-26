// Marka görsellerinin içe aktarma ayarı (2026-12-08). Neden kodda: .meta dosyaları depoda yok (Birdie düzeni), Unity
// varsayılanı NPOT dokuyu 2'nin kuvvetine çeker (1290×2796 → 1024×2048: oran bozulur) ve 2048'e küçültür.
// Simge: sıkıştırmasız 1024, alfa yok (App Store 1024'lük simgede alfa kabul etmez). Açılış: oran korunur, mip yok
// (tam ekran tek boy), yüksek kaliteli sıkıştırma (iOS'ta ASTC).
using UnityEditor;

namespace TennisSmash.EditorTools
{
    public class GorselIthal : AssetPostprocessor
    {
        public override uint GetVersion() { return 6; }   // 6: uygulama boyu (2026-12-26); 5: Blender kesimlerinin normal ve ten dokuları (2026-12-26); 4: ürün resimleri ASTC 6×6; 3: skin baskıları (2026-12-26); 2: kumaş dokuları (2026-12-24); 1: karakter atlası okunur (2026-12-22); ayar değişince artır
        void OnPreprocessTexture()
        {
            bool simge = assetPath == CiBuild.Icon, acilis = assetPath.StartsWith("Assets/Resources/acilis/");
            // Menü simgeleri ve eşya küçük resimleri (2026-12-11): alfa korunur, oran bozulmaz, küçültülerek çizildiği için mip açık.
            if (assetPath.StartsWith("Assets/Resources/ui/") && assetPath.EndsWith(".png"))
            {
                var u = (TextureImporter)assetImporter; u.npotScale = TextureImporterNPOTScale.None; u.mipmapEnabled = true; u.sRGBTexture = true;
                u.alphaSource = TextureImporterAlphaSource.FromInput; u.alphaIsTransparency = true; u.wrapMode = UnityEngine.TextureWrapMode.Clamp;
                u.maxTextureSize = 512; u.textureCompression = TextureImporterCompression.CompressedHQ;
                // Ürün ve takım resimleri (2026-12-26): iPhone'da ASTC 8×8 (kartta ~340 piksel çizilir; 6×6 ile yan yana ayırt edilmedi). 90 resim HQ'da (4×4) ~12,5 MB idi, şimdi 123 resim ~2,7 MB.
                if (assetPath.Contains("/esya_") || assetPath.Contains("/takim_")) u.SetPlatformTextureSettings(new TextureImporterPlatformSettings { name = "iPhone", overridden = true, maxTextureSize = 512, format = TextureImporterFormat.ASTC_8x8, compressionQuality = 100 }); return;
            }
            // Kumaş, ayakkabı ve raket dokuları (2026-12-24, tool/karakter/kumas.py, kort_ayakkabisi.py, raket_agi.py): _kumas ve raket_doku gri çarpan
            // (gölge, dikiş, örgü), _kivrim normal harita. Sıkıştırılmış; kıvrım yarı boyda yeter (dikiş gri dokuda).
            if (assetPath.StartsWith("Assets/Resources/karakter/") && (assetPath.EndsWith("_kumas.png") || assetPath.EndsWith("_kivrim.png") || assetPath.EndsWith("raket_doku.png")))
            {
                var d = (TextureImporter)assetImporter; bool nrm = assetPath.EndsWith("_kivrim.png"); d.textureType = nrm ? TextureImporterType.NormalMap : TextureImporterType.Default;
                d.npotScale = TextureImporterNPOTScale.None; d.mipmapEnabled = true; d.sRGBTexture = !nrm; d.alphaSource = TextureImporterAlphaSource.None; d.wrapMode = UnityEngine.TextureWrapMode.Clamp;
                d.filterMode = UnityEngine.FilterMode.Trilinear; d.anisoLevel = 2; d.maxTextureSize = nrm ? 512 : 1024; d.textureCompression = TextureImporterCompression.Compressed; d.isReadable = false; return;
            }
            // Skin baskıları (2026-12-26, tool/skin/takimlar.py): renk ve maske. Maske veri (sRGB değil); kordaj alfalı. Kare olmayan boy korunur.
            if ((assetPath.StartsWith("Assets/Resources/skin/") || assetPath.StartsWith("Assets/Resources/kesim/")) && assetPath.EndsWith(".png"))
            {
                var d = (TextureImporter)assetImporter; bool nor = assetPath.EndsWith("_n.png"), mas = nor || assetPath.EndsWith("_m.png") || assetPath.EndsWith("ak_arma.png") || assetPath.EndsWith("ak_bandana.png"), kor = assetPath.EndsWith("_kordaj.png"), alfali = kor || assetPath.EndsWith("sac_n.png") || assetPath.EndsWith("temel_ayk.png") || assetPath.EndsWith("deri_e.png") || assetPath.EndsWith("deri_k.png"), fn = assetPath.EndsWith("_forma_n.png"); int boy = fn ? 512 : 1024;   // _n: RG normal, B gölge (veri)
                d.npotScale = TextureImporterNPOTScale.None; d.mipmapEnabled = true; d.sRGBTexture = !mas; d.isReadable = false;
                d.alphaSource = alfali ? TextureImporterAlphaSource.FromInput : TextureImporterAlphaSource.None; d.alphaIsTransparency = kor; d.wrapMode = assetPath.EndsWith("sac_n.png") || assetPath.EndsWith("ak_kumas_n.png") || assetPath.EndsWith("ak_bandana.png") ? UnityEngine.TextureWrapMode.Repeat : UnityEngine.TextureWrapMode.Clamp; d.filterMode = UnityEngine.FilterMode.Trilinear; d.anisoLevel = 2; d.maxTextureSize = boy;
                d.textureCompression = TextureImporterCompression.Compressed;
                // iPhone (2026-12-26, astcenc ile ölçüldü): renk, maske, ten 8×8 (tişört 36–43 dB, ten 49 dB). Forma kıvrımı yarı boyda 6×6: yumuşak yüzey, 8×8 tam
                // boyla 1–2 dB fark, yarısından az yer. Şort, etek ve ayakkabı normali 10×10. Kıyafet dokuları toplam ~20 MB'den ~15 MB'ye indi.
                bool on10 = nor && !fn && assetPath.StartsWith("Assets/Resources/skin/") || kor;
                d.SetPlatformTextureSettings(new TextureImporterPlatformSettings { name = "iPhone", overridden = true, maxTextureSize = boy, format = fn ? TextureImporterFormat.ASTC_6x6 : on10 ? TextureImporterFormat.ASTC_10x10 : TextureImporterFormat.ASTC_8x8, compressionQuality = 100 });
                // Masaüstü (yalnız CI ekran turu): yazılım ekran kartı BC7'yi işlemcide açar (çim notu, r249); telefonda ASTC'yi donanım açar.
                d.SetPlatformTextureSettings(new TextureImporterPlatformSettings { name = "Standalone", overridden = true, maxTextureSize = boy, format = TextureImporterFormat.RGBA32 }); return;
            }
            // Karakter renk atlası (2026-12-12): 8×8 düz renk hücresi, yüzler hücre ortasından okur. Mip açık (hücre 64 px, uzak
            // kamerada komşu renge taşmaz). 2026-12-22 (ten ve kaş seçimi, SporcuView.GovdeMalzeme): kod hücre renklerini okur; bunun
            // için okunur ve sıkıştırmasız, 64 piksele küçültülür (hücre 8 px, 16 KB; hücre düz renk olduğundan görünüş aynı).
            if (assetPath.StartsWith("Assets/Resources/karakter/") && assetPath.EndsWith(".png"))
            {
                var k = (TextureImporter)assetImporter; k.npotScale = TextureImporterNPOTScale.None; k.mipmapEnabled = true; k.sRGBTexture = true;
                k.alphaSource = TextureImporterAlphaSource.None; k.wrapMode = UnityEngine.TextureWrapMode.Clamp; k.maxTextureSize = 64;
                k.textureCompression = TextureImporterCompression.Uncompressed; k.isReadable = true; return;
            }
            // Çim dokuları (2026-12-24, Game/CimKort.cs): tel.png dört kanalı ayrı veri taşır (alfa saydamlık değil tel yüksekliği); tekrar
            // eder, uzakta kaynamasın diye mip + trilinear + anizotropi. Kaiser süzgeci tel keskinliğini küçük mip'lerde korur.
            if (assetPath.StartsWith("Assets/Resources/cim/"))
            {
                var c = (TextureImporter)assetImporter; bool tel = assetPath.EndsWith("/tel.png"); c.npotScale = TextureImporterNPOTScale.None; c.mipmapEnabled = true; c.sRGBTexture = true;
                c.mipmapFilter = TextureImporterMipFilter.KaiserFilter; c.filterMode = UnityEngine.FilterMode.Trilinear; c.anisoLevel = tel ? 2 : 1; c.wrapMode = tel ? UnityEngine.TextureWrapMode.Repeat : UnityEngine.TextureWrapMode.Clamp;
                c.alphaSource = TextureImporterAlphaSource.FromInput; c.alphaIsTransparency = false; c.maxTextureSize = 1024; c.textureCompression = TextureImporterCompression.CompressedHQ;
                // Masaüstü (yalnız CI ekran turu): yazılım ekran kartı BC7'yi işlemcide açar, tur üç kat uzuyordu (r249); telefonda ASTC'yi donanım açar.
                c.SetPlatformTextureSettings(new TextureImporterPlatformSettings { name = "Standalone", overridden = true, maxTextureSize = 1024, format = TextureImporterFormat.RGBA32 }); return;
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
