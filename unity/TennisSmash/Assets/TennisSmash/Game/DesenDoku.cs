// Forma ve şort deseni dokusu (2026-12-22, yasin: "Marketi de dolduralım kaliteli skinlerle"). Birdie Game/Desen.cs yöntemi:
// doku kodla üretilir (paket boyutu sıfır), (desen, kategori, üç renk) başına bir kez ve paylaşılır. Koordinatlar
// Editor/KarakterImport'un desen uv'si: u = 0 göğüs ortası … 1 sırt ortası (sağ ve sol yan aynı u, desen simetrik), v = 0 etek
// … 1 yaka (şortta paça … bel). Oyuncu ve rakip aynı ağı kullanır; desen yalnız malzemenin dokusudur, ek katman yok.
// Kenarlar 2×2 alt örnekle yumuşatılır (128 pikselde şerit merdivenlenmesin). Kumaşa çok hafif dikey gölge (etek biraz koyu)
// eklenir: düz renkte de vardı (Standard ışık), dokuda kaybolmasın diye. Düz desen null döner: çağıran eski düz rengi kurar.
// Ekran ölçümü: Game/EkranTuru "desen_olcum" satırı (forma alanında ikinci rengin payı, kamera başına).
using System.Collections.Generic;
using TennisSmash.Core;
using UnityEngine;

namespace TennisSmash.Game
{
    public static class DesenDoku
    {
        const int W = 128, H = 128;
        static readonly Dictionary<string, Texture2D> onbellek = new Dictionary<string, Texture2D>();

        public static Texture2D Doku(Desen d, bool sort, Color a, Color b, Color c)
        {
            if (d == Desen.Duz) return null;
            string k = (int)d + (sort ? "s" : "f") + ColorUtility.ToHtmlStringRGB(a) + ColorUtility.ToHtmlStringRGB(b) + ColorUtility.ToHtmlStringRGB(c); Texture2D t;
            if (onbellek.TryGetValue(k, out t) && t != null) return t;
            t = new Texture2D(W, H, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear, anisoLevel = 2, name = "desen_" + d + (sort ? "_sort" : "_forma") };
            t.SetPixels32(Ciz(d, sort, a, b, c, W, H)); t.Apply(true, true); onbellek[k] = t; return t;
        }

        // Dükkan kartı yedeği (resim yoksa): aynı desen, düz kare (önden görünüş: u 0 → .5 soldan sağa). Mip yok, küçük.
        static readonly Dictionary<string, Texture2D> kart = new Dictionary<string, Texture2D>();
        public static Texture2D Kart(Parca p)
        {
            if (p.desen == Desen.Duz) return null; string k = p.ad + p.kat; Texture2D t;
            if (kart.TryGetValue(k, out t) && t != null) return t;
            t = new Texture2D(96, 64, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, name = "desen_kart" };
            t.SetPixels32(Ciz(p.desen, p.kat == Kategori.Sort, Kit.Hex(p.renk), Kit.Hex(p.renk2 ?? p.renk), Kit.Hex(p.renk3 ?? p.renk2 ?? p.renk), 96, 64, true));
            t.Apply(false, true); kart[k] = t; return t;
        }

        static Color32[] Ciz(Desen d, bool sort, Color a, Color b, Color c, int w, int h, bool on = false)
        {
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    Color s = Color.clear;
                    for (int sy = 0; sy < 2; sy++) for (int sx = 0; sx < 2; sx++)
                    {
                        float u = (x + .25f + .5f * sx) / w, v = (y + .25f + .5f * sy) / h;
                        if (on) { u = Mathf.Abs(u - .5f) * .9f; v = .15f + v * .8f; }   // kart: göğsün önü, ortası ekranın ortasında
                        s += Renk(d, sort, u, v, a, b, c);
                    }
                    s *= .25f; float g = Mathf.Lerp(.9f, 1f, Mathf.SmoothStep(0f, 1f, (y + .5f) / h)); s.r *= g; s.g *= g; s.b *= g; s.a = 1f;
                    px[y * w + x] = s;
                }
            return px;
        }

        static bool Ara(float x, float a, float b) { return x >= a && x < b; }

        // Tek nokta. a = ana renk, b = desen rengi, c = ince vurgu.
        public static Color Renk(Desen d, bool sort, float u, float v, Color a, Color b, Color c)
        {
            switch (d)
            {
                case Desen.Bant:
                    // Formada göğüs bandı (v ~ .5), şortta paça bandı: geniş şerit b, iki yanında ince c.
                    if (sort) return Ara(v, .07f, .15f) ? b : Ara(v, .17f, .20f) ? c : a;
                    return Ara(v, .50f, .59f) ? b : Ara(v, .61f, .64f) || Ara(v, .46f, .48f) ? c : a;
                case Desen.Cizgili:
                    // Yatay çizgiler; formada yaka bandı c.
                    if (!sort && v > .955f) return c;
                    return Mathf.Repeat(v * 7f, 1f) < .42f ? b : a;
                case Desen.Ince:
                    // İnce yatay çizgi; formada yaka c. Dikey çizgi denendi (2026-12-22, ağın Python ön izlemesi): silindirik u göğüs
                    // ortasında ve V yakada toplanıp kırılıyordu; yatay çizgi ağın her yerinde düzgün.
                    if (!sort && v > .955f) return c;
                    return Mathf.Repeat(v * 16f, 1f) < .16f ? b : a;
                case Desen.Panel:
                    // Formada omuz ve kol paneli (üst), şortta bel bandı; arada ince c biye.
                    if (sort) return v > .86f ? b : Ara(v, .83f, .86f) ? c : a;
                    return v > .71f ? b : Ara(v, .685f, .71f) ? c : a;
                case Desen.YanSerit:
                    // Yan şerit (u = .5 yan çizgi), kenarlarında ince c.
                    { float m = Mathf.Abs(u - .5f); return m < .055f ? b : m < .075f ? c : a; }
                case Desen.Degrade:
                    // Aşağıdan yukarı a → b; formada yaka c ve göğüste ince c çizgisi.
                    if (!sort && (v > .955f || Ara(v, .40f, .415f))) return c;
                    return Color.Lerp(a, b, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.08f, .92f, v)));
                case Desen.Sevron:
                    // Göğüste V (ortada alçak, yanlara yükselir), çevresinde ince c; sırt düz. Şortta yan şerit gibi davranır.
                    if (sort) { float m = Mathf.Abs(u - .5f); return m < .055f ? b : m < .075f ? c : a; }
                    // u < .3: yan dikişte durur (kol ve omuz u ~ .3–.5; ön izlemede V omuza taşıyordu).
                    if (u < .3f) { float e = Mathf.Abs(v - (.46f + u)); if (e < .055f) return b; if (e < .075f) return c; }
                    return a;
            }
            return a;
        }
    }
}
