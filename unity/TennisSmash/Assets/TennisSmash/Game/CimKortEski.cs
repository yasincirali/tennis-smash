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
// Maliyet: iki doku (256×512 ve 768×224, mip'li, ~1,6 MB) ve üç mesh, kort kurulurken bir kez; karede iş yok. Dokular kortla silinir
// (CourtView.OnDestroy). Rastgelelik tamsayı karmasından: her açılışta aynı kort.
using System.Collections.Generic;
using TennisSmash.Core;
using UnityEngine;

namespace TennisSmash.Game
{
    public static class CimKortEski
    {
        public const float SERIT = Court.CW / 8f;                       // şerit eni (m)
        const float TU = SERIT * 4f, TV = Court.CW;                     // karo: 4 şerit × 8,23 m (texel ~1,6 cm)
        const int TW = 256, TH = 512; const float TX = TV / TH;         // karo (px) ve texel boyu (m; iki eksende de 1,6 cm)
        // Aşınma yaması: x −AX … CW + AX, arka çizgiden A0 (dışarı, −2,57 m) … A1 (içeri, 1,03 m). Texel'leri karonunkilerle aynı boyda ve
        // hizada: ilk turda (r231, 512×160) yamanın çimi daha bulanıktı, kenarı kortu boydan boya kesen bir çizgi gibi görünüyordu.
        const int AW = 768, AI = 64, AD = 160, AH = AI + AD; const float AX = SERIT * 2f, A0 = -AD * TX, A1 = AI * TX;
        const float ASINMA = .85f;                                      // en yoğun yerde kuru rengin payı
        static readonly Color32 ACIK = new Color32(0x3f, 0x87, 0x3b, 255), KOYU = new Color32(0x33, 0x72, 0x32, 255);   // sarıya kaçmaz: ilk yeşilde (r233, #478a2a) topun gölgeli yanı açık şeride yaklaşıyordu
        static readonly Color32 KURU = new Color32(0x80, 0x80, 0x4a, 255), TOPRAK = new Color32(0x6a, 0x60, 0x40, 255);   // sıcak güneşte kızarmasın diye yeşile yakın saman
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
            var t = new Texture2D(w, h, TextureFormat.RGBA32, true) { wrapMode = sar, filterMode = FilterMode.Trilinear, anisoLevel = 4 };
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
        // Aynı gürültünün hazır kafesli hali (karo 131 bin texel; her texelde karma hesaplamak kort kurulurken 90 ms ek süre alıyordu, r231).
        static float[] Kafes(int sx, int sy, int t) { var k = new float[sx * sy]; for (int y = 0; y < sy; y++) for (int x = 0; x < sx; x++) k[y * sx + x] = Karma(x, y, t); return k; }
        static float Ara(float[] k, int sx, int sy, int px, int py, int ax, int ay)
        {   // piksel (px, py), hücre ax × ay piksel; sx, sy ikinin kuvveti
            int xi = px / ax, yi = py / ay, x1 = (xi + 1) & (sx - 1); float fx = (float)(px - xi * ax) / ax, fy = (float)(py - yi * ay) / ay; fx = fx * fx * (3f - 2f * fx); fy = fy * fy * (3f - 2f * fy);
            int r0 = yi * sx, r1 = ((yi + 1) & (sy - 1)) * sx; float a = k[r0 + xi], c = k[r1 + xi]; a += (k[r0 + x1] - a) * fx; c += (k[r1 + x1] - c) * fx; return a + (c - a) * fy;
        }
        static byte B(float f) { return (byte)Mathf.Clamp(f, 0f, 255f); }

        // Çim karosu: şerit + biçim yönünde uzayan ince çim dokusu (8 cm'lik teller) + yumuşak ton dalgası (düz boya gibi durmasın).
        static Color32[] Karo()
        {
            var px = new Color32[TW * TH]; float[] k1 = Kafes(TW, TH / 4, 1), k2 = Kafes(TW / 4, TH / 16, 2), k3 = Kafes(TW / 32, TH / 64, 3);
            for (int y = 0; y < TH; y++)
            {
                float oyna = (Gurultu(0f, y / 8f, 1, TH / 8, 5) * 2f - 1f) * 1.2f;   // şerit kenarı cetvelle çizilmiş gibi olmasın (±2 cm)
                for (int x = 0; x < TW; x++)
                {
                    float u = Mathf.Repeat((x + .5f + oyna) / 64f, 2f), kenar = .5f - Mathf.Abs(Mathf.Repeat(u, 1f) - .5f);   // kenara uzaklık (şerit birimi)
                    float k = Mathf.Clamp01(kenar * 64f / 3f) * .5f, a = u < 1f ? .5f + k : .5f - k;
                    float ince = Ara(k1, TW, TH / 4, x, y, 1, 4), orta = Ara(k2, TW / 4, TH / 16, x, y, 4, 16), genis = Ara(k3, TW / 32, TH / 64, x, y, 32, 64);
                    float ton = 1f + .16f * (ince - .5f) + .10f * (orta - .5f) + .06f * (genis - .5f);
                    px[y * TW + x] = new Color32(B((KOYU.r + (ACIK.r - KOYU.r) * a) * ton + 5f * (genis - .5f)), B((KOYU.g + (ACIK.g - KOYU.g) * a) * ton), B((KOYU.b + (ACIK.b - KOYU.b) * a) * ton), 255);
                }
            }
            return px;
        }

        // Aşınma miktarı (0..1) ve yama gürültüsü n: x kort enine (m), y arka çizgiden (içeri +). Orta işaretin iki yanında (servis ve dip
        // vuruşu yeri) en yoğun, iki ucuna doğru seyrelir. Yamanın kenarında tam çim kalır: ek yeri görünmez.
        static float Asinma(float x, float y, out float n)
        {
            n = 0f; float dx = x - Court.MID, e = (y + .45f) / .8f, f = (y + .35f) / .55f, p = dx - 1.3f, q = dx + 1.3f, ee = e * e + dx * dx / 9f; if (ee > 6f) return 0f;
            float g = .60f * Mathf.Exp(-ee) + .42f * (Mathf.Exp(-p * p) + Mathf.Exp(-q * q)) * Mathf.Exp(-f * f);
            if (g < .03f) return 0f;   // çarpan en çok 2,05: eşiğin altında kalır
            n = .40f * Gurultu(x / .60f + 50f, y / .42f + 50f, 997, 997, 7) + .35f * Gurultu(x / .20f + 90f, y / .15f + 90f, 997, 997, 8) + .25f * Gurultu(x / .07f + 30f, y / .06f + 30f, 997, 997, 9);
            float w = Mathf.Clamp01((g * (2.3f * n - .25f) - .06f) / .95f); w = w * w * (3f - 2f * w);
            return w * ASINMA * Mathf.Clamp01((y - A0) / .5f) * Mathf.Clamp01((A1 - y) / .3f);
        }
        // Yama dokusu: karonun aynı yerdeki rengi (dışarıda DIS tonuyla) + kuru çim ve toprak.
        static Color32[] Asinma(Color32[] karo)
        {
            // Aşınma iki texelde bir hesaplanır, arası doğrusal (en ince gürültü 4 texel); çim teli karodan bire bir gelir.
            var px = new Color32[AW * AH]; const int GW = AW / 2 + 1, GH = AH / 2 + 1; var w = new float[GW * GH]; var nn = new float[GW * GH];
            for (int j = 0; j < GH; j++) for (int i = 0; i < GW; i++) w[j * GW + i] = Asinma(-AX + i * 2f * TX, A0 + j * 2f * TX, out nn[j * GW + i]);
            for (int j = 0; j < AH; j++)
            {
                int cj = ((j - AD) & (TH - 1)) * TW, g0 = (j >> 1) * GW, g1 = ((j + 1) >> 1) * GW;
                for (int i = 0; i < AW; i++)
                {
                    var c = karo[cj + ((i - AW / 6) & (TW - 1))]; float r = c.r, g = c.g, b = c.b; if (j < AD || i < AW / 6 || i >= AW - AW / 6) { r *= DIS.r; g *= DIS.g; b *= DIS.b; }
                    int i0 = i >> 1, i1 = (i + 1) >> 1; float a = .25f * (w[g0 + i0] + w[g0 + i1] + w[g1 + i0] + w[g1 + i1]);
                    if (a > 0f)
                    {
                        float n = .25f * (nn[g0 + i0] + nn[g0 + i1] + nn[g1 + i0] + nn[g1 + i1]);
                        r += (KURU.r + (TOPRAK.r - KURU.r) * n - r) * a; g += (KURU.g + (TOPRAK.g - KURU.g) * n - g) * a; b += (KURU.b + (TOPRAK.b - KURU.b) * n - b) * a;
                    }
                    px[j * AW + i] = new Color32(B(r), B(g), B(b), 255);
                }
            }
            return px;
        }
    }
}
