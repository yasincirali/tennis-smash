// Kadraj ölçümü (2026-12-13, yasin: "tennis smash de kamera açılarında ... bir sorun var"). Game/Kadraj.cs saf matematik;
// Unity'siz derlenir. Beklenen sınırlar kuralın kendisinden (skor bandı, Güç bandı, güvenli alan), kod kopyalanmadı.
// Ölçülen oranlar: iPhone 390x845 (çentikli, güvenli alan üst 47 alt 34 pt), 9:16, 9:21, iPad 3:4.
// Her durumda: çözüm var; uzak çizgi ve rakibin başı skor bandının altında; yakın oyuncunun ayağı ve başı güvenli alanda;
// arka çizginin 3 m gerisi Güç bandının üstünde; dikey boşluklar dengeli (üst ve alt fark ≤ %3 ekran). 390x845'te yakın oyuncu
// ≥ 64 pt (r42'deki boy; kort büyümüş olmalı).
using System;
using TennisSmash.Game;

public static class KadrajTest
{
    const float UST_PT = 88f, ALT_PT = 76f, EK_PAY = .04f;   // Hud.UST_PT, Hud.ALT_PT, Kamera.EK_PAY (Unity'li dosyalar; elle eşlendi)
    static int hata;
    static void Kontrol(bool ok, string ad) { Console.WriteLine((ok ? "  ok   " : "  FAIL ") + ad); if (!ok) hata++; }

    static void Olc(string ad, float W, float H, float ustG, float altG)
    {
        float sl = -1f, sg = 1f, al = 2f * altG / H - 1f, us = 1f - 2f * ustG / H;
        float ustBos = 2f * Math.Min(UST_PT, H * .2f) / H, altBos = 2f * Math.Min(ALT_PT, H * .15f) / H, a = W / H;
        var k = Kadraj.Hesapla(a, sl, sg, al, us, ustBos, EK_PAY, altBos);
        Console.WriteLine(ad + ": ok=" + k.ok + " y=" + k.y.ToString("0.00") + " z=" + k.z.ToString("0.00"));
        Kontrol(k.ok, ad + " çözüm var");
        if (!k.ok) return;
        float hz = 23.77f * .5f, hx = 8.23f * .5f, zp = -hz - Kadraj.OYUNCU_GERI, nx, ny, y1 = us - ustBos, y0 = al;
        float enUst = float.MinValue, enAlt = float.MaxValue;
        Kadraj.Izdus(k, a, hx, 0, hz, out nx, out ny); enUst = Math.Max(enUst, ny); Kontrol(ny <= y1 + 1e-3f, ad + " uzak çizgi skor bandının altında");
        Kadraj.Izdus(k, a, 0, Kadraj.OYUNCU_BOY, -zp, out nx, out ny); enUst = Math.Max(enUst, ny); Kontrol(ny <= y1 + 1e-3f, ad + " rakibin başı skor bandının altında");
        Kadraj.Izdus(k, a, 0, Kadraj.OYUNCU_BOY, zp, out nx, out ny); float bas = ny; Kontrol(ny <= y1 && ny >= y0, ad + " yakın oyuncunun başı güvenli alanda");
        Kadraj.Izdus(k, a, Kadraj.OYUNCU_YAN, 0, zp, out nx, out ny); float ayak = ny; Kontrol(nx <= 1f && ny >= y0 - 1e-3f, ad + " yakın oyuncunun ayağı güvenli alanda");
        Kadraj.Izdus(k, a, 0, 0, -hz - Kadraj.GERI_ALT, out nx, out ny); enAlt = Math.Min(enAlt, ny); Kontrol(ny >= y0 + altBos - 1e-3f, ad + " 3 m geri Güç bandının üstünde");
        Kadraj.Izdus(k, a, -hx, 0, -hz, out nx, out ny); Kontrol(nx >= -1f - Kadraj.KOSE_TABAN - 1e-3f, ad + " yakın köşe taşması ≤ KOSE_TABAN");
        float ustFark = y1 - enUst, altFark = enAlt - (y0 + altBos);
        Kontrol(Math.Abs(ustFark - altFark) * .5f <= .03f || ustFark < .01f || altFark < .01f, ad + " dikey denge (üst " + (ustFark * H * .5f).ToString("0") + " pt, alt " + (altFark * H * .5f).ToString("0") + " pt)");
        float boy = (bas - ayak) * H * .5f;
        Console.WriteLine("    yakın oyuncu " + boy.ToString("0") + " pt");
        if (W == 390f) Kontrol(boy >= 64f, ad + " yakın oyuncu ≥ 64 pt (r42 boyu)");
    }

    public static int Main()
    {
        Olc("iPhone 390x845", 390f, 845f, 47f, 34f);
        Olc("9:16", 360f, 640f, 20f, 0f);
        Olc("9:21", 360f, 840f, 44f, 34f);
        Olc("iPad 3:4", 768f, 1024f, 24f, 20f);
        Console.WriteLine(hata == 0 ? "Kadraj: tüm kontroller geçti" : "Kadraj: " + hata + " FAIL");
        return hata == 0 ? 0 : 1;
    }
}
