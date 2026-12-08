// Unity'siz doğrulama: Core'u mono ile derleyip bot maçları koşar (Birdie tool/unity_test/BotMac.cs ile aynı yöntem).
//   mcs -out:/tmp/botmac.exe tool/unity_test/BotMac.cs unity/TennisSmash/Assets/TennisSmash/Core/*.cs && mono /tmp/botmac.exe
// Kontroller (2026-12-08, ilk dilim): maçlar biter ve skor kurala uyar; NaN yok; aynı tohum aynı maçı verir; ralli
// uzunluğu, ilk servis yüzdesi, çift hata ve ace oranı gerçek tenisin kaba bantlarında (ATP ortalamaları: ilk servis
// ~%60–65 içeri, sayı başına ~4–5 vuruş, ace ~%8–10, çift hata ~%3–4; yaklaşık, kaynak doğrulanmadı: bantlar geniş tutuldu);
// zayıf rakip yenilir, güçlü rakip zorlar; aynı taraf üst üste vurmaz; oyuncu ışınlanmaz (kare başı yol ≤ hız × dt);
// ağır çekim tabanın altına inmez, tek karede sıçramaz ve vuruşlarımın çoğunda temastan önce tabana iner.
// Yeni kural = Core değişikliği + buraya kontrol satırı (tarihle).
using System;
using TennisSmash.Core;

public static class BotMac
{
    static int hata, adet;
    static void Kontrol(string ad, bool ok, string olcum)
    { adet++; if (!ok) hata++; Console.WriteLine((ok ? "PASS  " : "FAIL  ") + ad.PadRight(58) + olcum); }

    class Sonuc
    {
        public bool bitti, nan, ustUste, isinlanma, pencereBozuk; public int kazanan, vurusBen, pencereTam; public Match M; public string skor;
    }

    // Bot: Yardımlı kipte koşuyu yardım yapar; bot yalnız kaydırır. pIska: vuruşu kaçırma olasılığı (insan hatası).
    static Sonuc Oyna(int seed, Style stil, Surface zemin, Kip kip, float pIska)
    {
        var rng = new Random(seed * 7919 + 13);
        var M = new Match(seed, new MatchOptions { kip = kip, zemin = zemin, stil = stil, skor = new SkorAyar { ciftler = false, kazanilacakSet = 1 } });
        var S = new Sonuc { M = M }; const float dt = 1f / 60f; int sonVuran = -1; float taban = kip == Kip.Yardimli ? .45f : kip == Kip.YariYardimli ? .55f : .7f;
        bool karar = false, vuracak = false;
        for (int kare = 0; kare < 60 * 60 * 40 && M.faz != Faz.Bitti; kare++)
        {
            float mx = M.me.x, my = M.me.y, ox = M.op.x, oy = M.op.y, zk = M.zamanK;
            if (M.faz == Faz.Servis && M.Servisci == 0 && M.ServisHazir)
                M.SwipeServe(new SwipeInput { dx = (float)(rng.NextDouble() * 160 - 80), dy = -120, speed = .7f + (float)rng.NextDouble() * 1.3f, dist = 140 });
            if (M.faz == Faz.Ralli && M.sonVuran == 1)
            {
                if (kip == Kip.Pro && M.gelenTaraf == 0 && M.gelen.gecerli) M.RunTo(M.gelen.sx, M.gelen.sy, .2f);
                float k = M.BenKalan;
                if (!karar && M.gelenTaraf == 0) { karar = true; vuracak = rng.NextDouble() >= pIska; }
                if (vuracak && M.HitWindow() && (float.IsNaN(k) || k <= .03f))
                {
                    double r = rng.NextDouble(); var sw = new SwipeInput { dx = (float)(rng.NextDouble() * 200 - 100), dy = -110, speed = 1f, dist = 150 };
                    if (r < .2) sw.tap = true; else if (r < .35) sw.speed = 1.9f; else if (r < .45) { sw.dy = 90; sw.dx *= .3f; } else if (r < .5) { sw.dist = 40; sw.speed = .3f; sw.dy = -40; }
                    if (M.zamanK <= taban + .02f) S.pencereTam++;
                    if (M.SwipeShot(sw)) S.vurusBen++;
                }
            }
            else karar = false;
            M.Update(dt);
            for (int i = 0; i < M.evN; i++)
            {
                var e = M.ev[i];
                if (e.tip == Ev.Vurus || e.tip == Ev.Servis) { if (e.tip == Ev.Vurus && sonVuran == e.taraf) S.ustUste = true; sonVuran = e.taraf; }
                if (e.tip == Ev.Sayi || e.tip == Ev.Hata || e.tip == Ev.Let) sonVuran = -1;
            }
            if (float.IsNaN(M.b.x + M.b.y + M.b.z + M.b.vx + M.b.wx + M.me.x + M.me.y + M.op.x + M.op.y + M.zamanK)) { S.nan = true; break; }
            float lim = (dt + 1f / 240f) * 1.01f;   // biriktirici bir karede 5 Tik koşabilir
            if (Math.Sqrt((M.me.x - mx) * (M.me.x - mx) + (M.me.y - my) * (M.me.y - my)) > M.me.hiz * lim || Math.Sqrt((M.op.x - ox) * (M.op.x - ox) + (M.op.y - oy) * (M.op.y - oy)) > M.op.hiz * lim) S.isinlanma = true;
            if (M.zamanK < taban - 1e-4f || M.zamanK > 1.0001f || Math.Abs(M.zamanK - zk) > (1 - taban) / .12f * dt + 1e-4f) S.pencereBozuk = true;
        }
        S.bitti = M.faz == Faz.Bitti && M.skor.MacBitti; S.kazanan = M.skor.MacKazanan;
        S.skor = S.bitti ? M.skor.SetSkoru(0, 0) + "-" + M.skor.SetSkoru(1, 0) : "?";
        return S;
    }

    static bool SkorGecerli(Match M)
    {
        int a = M.skor.SetSkoru(0, 0), b = M.skor.SetSkoru(1, 0), hi = Math.Max(a, b), lo = Math.Min(a, b);
        return (hi == 6 && lo <= 4) || (hi == 7 && (lo == 5 || lo == 6));
    }

    public static int Main()
    {
        Console.OutputEncoding = System.Text.Encoding.UTF8;
        var orta = new Style { ad = "Orta" };
        var zayif = new Style { ad = "Zayıf", hiz = 4.2f, hata = 1.7f, hucum = .2f, tepki = .32f, servis = .45f };
        var guclu = new Style { ad = "Güçlü", hiz = 6.0f, hata = .55f, hucum = .6f, tepki = .15f, servis = .8f };
        Surface[] zeminler = { Surface.Sert, Surface.Toprak, Surface.Cim };

        // 1) Genel sağlık: 3 zemin × 12 maç, orta rakip
        int bitti = 0, gecerli = 0, nan = 0, ust = 0, isin = 0, pb = 0, N = 0, vurus = 0, tam = 0;
        long ralliT = 0, sayi = 0, ilkA = 0, ilkI = 0, cift = 0, ace = 0, servisSayi = 0; int[] kaz = new int[2]; float[] ralliZ = new float[3];
        for (int z = 0; z < 3; z++)
        {
            long rt = 0, sn = 0;
            for (int s = 1; s <= 12; s++)
            {
                var r = Oyna(s + z * 100, orta, zeminler[z], Kip.Yardimli, .03f); N++;
                if (r.bitti) { bitti++; if (SkorGecerli(r.M)) gecerli++; kaz[r.kazanan]++; }
                if (r.nan) nan++; if (r.ustUste) ust++; if (r.isinlanma) isin++; if (r.pencereBozuk) pb++;
                var M = r.M; rt += M.ralliToplam; sn += M.sayiAdet; ilkA += M.ilkServisAtilan; ilkI += M.ilkServisIceri; cift += M.ciftHata[0] + M.ciftHata[1]; ace += M.ace[0] + M.ace[1];
                vurus += r.vurusBen; tam += r.pencereTam;
            }
            ralliT += rt; sayi += sn; ralliZ[z] = (float)rt / Math.Max(1, sn);
        }
        servisSayi = sayi;
        Kontrol("Maçlar biter (36)", bitti == N, bitti + "/" + N);
        Kontrol("Set skoru kurala uyar (6-x, 7-5, 7-6)", gecerli == bitti, gecerli + "/" + bitti);
        Kontrol("NaN yok", nan == 0, nan.ToString());
        Kontrol("Aynı taraf üst üste vurmaz", ust == 0, ust.ToString());
        Kontrol("Oyuncu ışınlanmaz (kare yolu ≤ hız × dt)", isin == 0, isin.ToString());
        Kontrol("Ağır çekim: taban altı yok, tek karede sıçrama yok", pb == 0, pb.ToString());
        float ro = (float)ralliT / sayi, ilk = 100f * ilkI / Math.Max(1, ilkA), cf = 100f * cift / servisSayi, ac = 100f * ace / servisSayi, pt = 100f * tam / Math.Max(1, vurus);
        Kontrol("Sayı başına vuruş (servis hariç) 2–8", ro >= 2f && ro <= 8f, ro.ToString("0.00") + "  (sert " + ralliZ[0].ToString("0.0") + ", toprak " + ralliZ[1].ToString("0.0") + ", çim " + ralliZ[2].ToString("0.0") + ")");
        Kontrol("İlk servis içeri %50–75", ilk >= 50 && ilk <= 75, ilk.ToString("0.0") + "%");
        Kontrol("Çift hata sayıların %1–8'i", cf >= 1 && cf <= 8, cf.ToString("0.0") + "%");
        Kontrol("Ace sayıların %2–15'i", ac >= 2 && ac <= 15, ac.ToString("0.0") + "%");
        Kontrol("Vuruşlarımın ≥ %85'inde ağır çekim tabanda", pt >= 85, pt.ToString("0.0") + "%");
        Kontrol("Orta rakip: iki taraf da maç kazanır", kaz[0] >= 6 && kaz[1] >= 4, "ben " + kaz[0] + " rakip " + kaz[1]);

        // 2) Denge: zayıf rakip yenilir, güçlü rakip zorlar
        int kz = 0, kg = 0;
        for (int s = 1; s <= 16; s++) { if (Oyna(500 + s, zayif, Surface.Sert, Kip.Yardimli, .03f).kazanan == 0) kz++; if (Oyna(700 + s, guclu, Surface.Sert, Kip.Yardimli, .03f).kazanan == 0) kg++; }
        Kontrol("Zayıf rakibe karşı ≥ 13/16", kz >= 13, kz + "/16");
        Kontrol("Güçlü rakibe karşı ≤ 8/16", kg <= 8, kg + "/16");

        // 3) Kipler: Yarı ve Pro'da da maç biter, sağlık kontrolleri tutar
        int kb = 0, kk = 0;
        for (int s = 1; s <= 6; s++) foreach (Kip k in new[] { Kip.YariYardimli, Kip.Pro }) { var r = Oyna(900 + s, orta, Surface.Sert, k, .03f); kk++; if (r.bitti && !r.nan && !r.ustUste && !r.isinlanma && !r.pencereBozuk) kb++; }
        Kontrol("Yarı yardımlı ve Pro: maç biter, sağlık tutar", kb == kk, kb + "/" + kk);

        // 4) Belirlenim: aynı tohum aynı maç
        var a1 = Oyna(42, orta, Surface.Sert, Kip.Yardimli, .03f); var a2 = Oyna(42, orta, Surface.Sert, Kip.Yardimli, .03f);
        Kontrol("Aynı tohum aynı maç", a1.skor == a2.skor && a1.M.sayiAdet == a2.M.sayiAdet && a1.M.t == a2.M.t, a1.skor + " / " + a2.skor + ", " + a1.M.sayiAdet + " sayı");

        Console.WriteLine("\n" + (adet - hata) + "/" + adet + " geçti");
        return hata == 0 ? 0 : 1;
    }
}
