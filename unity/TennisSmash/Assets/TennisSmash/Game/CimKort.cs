// Çim turnuva kortu (2026-12-23, yasin: "çim saha da ekleyelim"; toprağın gün batımı ve sert kortun ışıklı karelerinden hemen sonra).
// Çim zemin zaten vardı ama iki düz yeşil yüzeydi ve menünün arkasındaki kulüp kortuyla aynıydı. Sahne.Cim ona kendi görünümünü verir:
//  • Biçim şeritleri: gerçek turnuva çiminde biçme makinesi kortun boyunca gidip gelir, çimin yatış yönü şeritleri açık ve koyu gösterir.
//    Şerit CW / 8 (1,03 m): tekler kortuna tam sekiz şerit düşer, yan çizgiler ve orta çizgi hep şerit sınırında durur. Şeritler fileye
//    dik gider; topun gidiş yönüyle aynı oldukları için top bir vuruşta şerit değiştirip titreşmez.
//  • Arka çizgi aşınması: çim en çok servis ve dip vuruşlarının yapıldığı yerde, arka çizginin hemen gerisinde kurur; yama yama saman
//    rengi, orta işaretin iki yanında en yoğun. Çizginin içine çok az taşar.
//  • Çevre (Cevre.Cim.cs): çitin önünde budanmış çalı ve çiçekler, tribünün arkasında ağaç tepeleri; renkler oyunun kendi kulüp paleti
//    (orman yeşili, altın, krem). Gerçek bir turnuvanın adı, logosu ya da renk düzeni kullanılmaz.
// Fizik Surface.Cim'den gelir ve değişmedi; Core bu dosyayı bilmez.
// Neden zemine pişmiş doku, saydam örtü değil: Sprites/Default gölge almaz, aşınma lekesi oyuncunun gölgesini silerdi. Burada her yüzey
// Standard ile aydınlanır. Ayrıntı dokusu (_DetailAlbedoMap) kullanılmadı: anahtar kelime ister, cihaz yapısında ayıklanabilir.
// Maliyet: iki doku (256×512 ve 512×160, mip'li, ~1,1 MB) ve üç mesh, kort kurulurken bir kez; karede iş yok. Dokular kortla silinir
// (CourtView.OnDestroy). Rastgelelik tamsayı karmasından: her açılışta aynı kort.
using System.Collections.Generic;
using TennisSmash.Core;
using UnityEngine;

namespace TennisSmash.Game
{
    public static class CimKort
    {
        public const float SERIT = Court.CW / 8f;                       // şerit eni (m)
        const float TU = SERIT * 4f, TV = Court.CW;                     // karo: 4 şerit × 8,23 m (texel ~1,6 cm)
        const int TW = 256, TH = 512, AW = 512, AH = 160;               // karo ve aşınma dokusu (px)
        const float AX = SERIT * 2f, A0 = -2.6f, A1 = 1.0f;             // aşınma yaması: x −AX … CW + AX, arka çizgiden A0 (dışarı) … A1 (içeri)
        const float ASINMA = .85f;                                      // en yoğun yerde kuru rengin payı
        static readonly Color32 ACIK = new Color32(0x47, 0x8a, 0x2a, 255), KOYU = new Color32(0x39, 0x75, 0x22, 255);
        static readonly Color32 KURU = new Color32(0x92, 0x88, 0x42, 255), TOPRAK = new Color32(0x74, 0x66, 0x36, 255);
        static readonly Color DIS = new Color(.88f, .93f, .90f);        // kort çizgisinin dışı biraz koyu ve soğuk: oyun alanı seçilsin

        public static void Zemin(Transform kort)
        {
            var px = Karo(); var karo = Doku(px, TW, TH, TextureWrapMode.Repeat); var asinma = Doku(Asinma(px), AW, AH, TextureWrapMode.Clamp);
            var v = new List<Vector3>(); var ix = new List<int>(); var uv = new List<Vector2>();
            Dortgen(v, ix, uv, -30f, Court.CW + 30f, -60f, Court.L + 12f, 0f); Yuzey(kort, "cevre", v, ix, uv, DIS, karo, .05f);
            // İç kort aşınma yamalarının arasında biter; yamalar aynı yükseklikte ve bitişik (üst üste binen iki yüzey uzakta titrerdi).
            Dortgen(v, ix, uv, 0f, Court.CW, A1, Court.L - A1, .002f); Yuzey(kort, "kort_ic", v, ix, uv, Color.white, karo, .05f);
            for (int s = 0; s < 2; s++)
            {
                // Uzak yama yalnız boyuna aynalanır: enine de dönse açık ve koyu şeritler yer değiştirirdi.
                float y0 = s == 0 ? A0 : Court.L - A1, y1 = s == 0 ? A1 : Court.L - A0; Kit.Rect(v, ix, -AX, Court.CW + AX, y0, y1, .002f);
                uv.Add(new Vector2(0, s)); uv.Add(new Vector2(0, 1 - s)); uv.Add(new Vector2(1, 1 - s)); uv.Add(new Vector2(1, s));
            }
            Yuzey(kort, "asinma", v, ix, uv, Color.white, asinma, .05f);
        }
        // Kit.Rect köşe sırası: (x0,y0) (x0,y1) (x1,y1) (x1,y0).
        static void Dortgen(List<Vector3> v, List<int> ix, List<Vector2> uv, float x0, float x1, float y0, float y1, float h)
        {
            Kit.Rect(v, ix, x0, x1, y0, y1, h);
            uv.Add(new Vector2(x0 / TU, y0 / TV)); uv.Add(new Vector2(x0 / TU, y1 / TV)); uv.Add(new Vector2(x1 / TU, y1 / TV)); uv.Add(new Vector2(x1 / TU, y0 / TV));
        }
        static void Yuzey(Transform kort, string ad, List<Vector3> v, List<int> ix, List<Vector2> uv, Color renk, Texture2D doku, float parlak)
        {
            var m = Kit.Lit(renk, parlak); m.mainTexture = doku;
            Kit.MeshObj(ad, kort, Kit.FromLists(ad, v, ix, uv), m, true).GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            v.Clear(); ix.Clear(); uv.Clear();
        }
        public static Texture2D Doku(Color32[] px, int w, int h, TextureWrapMode sar)
        {
            // Trilinear + anizotropi: kort uzağa doğru incelir, şerit kenarı ve çim dokusu kamera oynarken kaynamasın.
            var t = new Texture2D(w, h, TextureFormat.RGBA32, true) { wrapMode = sar, filterMode = FilterMode.Trilinear, anisoLevel = 8 };
            t.SetPixels32(px); t.Apply(true, true); return t;
        }

        // ---------- gürültü ----------
        static float Karma(int x, int y, int t)
        {
            unchecked { uint n = (uint)x * 374761393u + (uint)y * 668265263u + (uint)t * 1274126177u; n = (n ^ (n >> 13)) * 1274126177u; return ((n ^ (n >> 16)) & 0xffff) / 65535f; }
        }
        // Değer gürültüsü; kafes sx × sy'de sarar (karo dikişsiz tekrar etsin).
        public static float Gurultu(float x, float y, int sx, int sy, int t)
        {
            int xi = Mathf.FloorToInt(x), yi = Mathf.FloorToInt(y); float fx = x - xi, fy = y - yi; fx = fx * fx * (3f - 2f * fx); fy = fy * fy * (3f - 2f * fy);
            int x0 = ((xi % sx) + sx) % sx, x1 = (x0 + 1) % sx, y0 = ((yi % sy) + sy) % sy, y1 = (y0 + 1) % sy;
            float a = Karma(x0, y0, t), b = Karma(x1, y0, t), c = Karma(x0, y1, t), d = Karma(x1, y1, t);
            return (a + (b - a) * fx) * (1f - fy) + (c + (d - c) * fx) * fy;
        }
        static byte B(float f) { return (byte)Mathf.Clamp(f, 0f, 255f); }

        // Çim karosu: şerit + biçim yönünde uzayan ince çim dokusu (8 cm'lik teller) + yumuşak ton dalgası (düz boya gibi durmasın).
        static Color32[] Karo()
        {
            var px = new Color32[TW * TH];
            for (int y = 0; y < TH; y++)
            {
                float oyna = (Gurultu(0f, y / 8f, 1, TH / 8, 5) * 2f - 1f) * 1.2f;   // şerit kenarı cetvelle çizilmiş gibi olmasın (±2 cm)
                for (int x = 0; x < TW; x++)
                {
                    float u = Mathf.Repeat((x + .5f + oyna) / 64f, 2f), kenar = .5f - Mathf.Abs(Mathf.Repeat(u, 1f) - .5f);   // kenara uzaklık (şerit birimi)
                    float k = Mathf.Clamp01(kenar * 64f / 3f) * .5f, a = u < 1f ? .5f + k : .5f - k;
                    float ince = Gurultu(x, y / 4f, TW, TH / 4, 1), orta = Gurultu(x / 4f, y / 16f, TW / 4, TH / 16, 2), genis = Gurultu(x / 32f, y / 64f, TW / 32, TH / 64, 3);
                    float ton = 1f + .16f * (ince - .5f) + .10f * (orta - .5f) + .09f * (genis - .5f);
                    px[y * TW + x] = new Color32(B((KOYU.r + (ACIK.r - KOYU.r) * a) * ton + 9f * (genis - .5f)), B((KOYU.g + (ACIK.g - KOYU.g) * a) * ton), B((KOYU.b + (ACIK.b - KOYU.b) * a) * ton), 255);
                }
            }
            return px;
        }

        // Aşınma miktarı (0..1): x kort enine (m), y arka çizgiden (içeri +). n: yama gürültüsü.
        static float Asinma(float x, float y, out float n)
        {
            n = 0f; float dx = x - Court.MID, e = (y + .45f) / .8f, f = (y + .35f) / .55f, p = dx - 1.3f, q = dx + 1.3f;
            float g = .60f * Mathf.Exp(-e * e - dx * dx / 9f) + .42f * (Mathf.Exp(-p * p) + Mathf.Exp(-q * q)) * Mathf.Exp(-f * f);
            if (g < .03f) return 0f;   // çarpan en çok 2,05: eşiğin altında kalır
            n = .40f * Gurultu(x / .60f + 50f, y / .42f + 50f, 997, 997, 7) + .35f * Gurultu(x / .20f + 90f, y / .15f + 90f, 997, 997, 8) + .25f * Gurultu(x / .07f + 30f, y / .06f + 30f, 997, 997, 9);
            float w = Mathf.Clamp01((g * (2.3f * n - .25f) - .06f) / .95f); w = w * w * (3f - 2f * w);
            return w * ASINMA * Mathf.Clamp01((y - A0) / .5f) * Mathf.Clamp01((A1 - y) / .3f);   // yama kenarında tam çim: ek yeri görünmez
        }
        // Yama dokusu: karonun aynı yerdeki rengi (dışarıda DIS tonuyla) + kuru çim ve toprak.
        static Color32[] Asinma(Color32[] karo)
        {
            var px = new Color32[AW * AH]; float en = Court.CW + 2f * AX, boy = A1 - A0;
            for (int j = 0; j < AH; j++) for (int i = 0; i < AW; i++)
            {
                float x = -AX + (i + .5f) / AW * en, y = A0 + (j + .5f) / AH * boy;
                int tx = Mathf.FloorToInt(x / TU * TW), ty = Mathf.FloorToInt(y / TV * TH); float r = 0f, g = 0f, b = 0f;
                for (int k = 0; k < 4; k++) { var c = karo[(((ty + k / 2) % TH + TH) % TH) * TW + ((tx + k % 2) % TW + TW) % TW]; r += c.r; g += c.g; b += c.b; }
                r *= .25f; g *= .25f; b *= .25f; if (x < 0f || x > Court.CW || y < 0f) { r *= DIS.r; g *= DIS.g; b *= DIS.b; }
                float n, w = Asinma(x, y, out n);
                px[j * AW + i] = new Color32(B(r + (KURU.r + (TOPRAK.r - KURU.r) * n - r) * w), B(g + (KURU.g + (TOPRAK.g - KURU.g) * n - g) * w), B(b + (KURU.b + (TOPRAK.b - KURU.b) * n - b) * w), 255);
            }
            return px;
        }
    }
}
