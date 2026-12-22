// Maç sonu çekimi ölçümü (2026-12-22, Game/SonCekim.cs; yasin kuralı: farklı ekranlarda ölç, üst üste binen gösterge yok, maç sonu
// kısa). Unity'siz: dört ekran oranı × oyuncunun durabileceği yerler (iki yarı, kenarlar, file önü) × bütün planlar, zamanda taranır.
//  • Kadraj: baş ekranda; yakın planlarda "MAÇ" bandının altında (ekran turunda ölçülen alt kenar 283 pt); bütün boy planlarında
//    ayak ve göğe kalkan raket ekranda.
//  • Kamera zeminin üstünde, file düzleminden ve yan çitlerden uzak; plan içinde sıçramıyor (oyuncu kayarken de).
//  • Kurgu: her plan en az 1 sn; süreler Core sabitleriyle uyumlu; Hareketi azalt'ta plan içinde hareket yok.
using System;
using TennisSmash.Core;
using TennisSmash.Game;

public static class SonCekimTest
{
    static int hata, adet;
    static void Kontrol(string ad, bool ok, string olcum) { adet++; if (!ok) hata++; Console.WriteLine((ok ? "PASS  " : "FAIL  ") + ad.PadRight(62) + olcum); }

    public static int Main()
    {
        float[] W = { 390, 375, 440, 768 }, H = { 845, 667, 956, 1024 }; string[] ad = { "390x845", "SE", "Pro Max", "iPad" };
        float[] xs = { -7.4f, -3f, 0f, 3f, 7.4f }, zs = { .7f, 2.5f, 5f, 6.4f, 7.3f, 9f, 12f, 16.5f };
        SonPlan[] pl = { SonPlan.Yakin, SonPlan.Kahraman, SonPlan.Selam, SonPlan.RakipYakin, SonPlan.Kaybeden };
        float[] bas = { SonCekim.KES, SonCekim.SEV, SonCekim.SELAM, SonCekim.KES, SonCekim.KAYBEDEN }, son = { SonCekim.SEV, Match.MAC_SONU_SURE, Match.MAC_SONU_FINAL, SonCekim.KAYBEDEN, Match.MAC_SONU_KAYIP };
        const float BANT_ALT = 283f, FILE_PAY = .8f, CIT_X = 8.23f * .5f + 7f;
        for (int e = 0; e < W.Length; e++)
        {
            float oran = W[e] / H[e], kafa = SonCekim.Kafa(BANT_ALT / H[e]);
            for (int p = 0; p < pl.Length; p++)
            {
                bool rakip = pl[p] == SonPlan.RakipYakin; float basUst = 9, basAlt = -9, ayak = 9, raket = -9, yan = 0, yEn = 99, file = 99, xEn = 0, sic = 0, eg = 0, enBuyuk = 99, enKucuk = 0;
                for (int tur = 0; tur < 6; tur++) foreach (float x0 in xs) foreach (float z in zs)
                {
                    if (rakip && tur > 0) continue;
                    float z0 = rakip ? z : -z; SonPoz o = new SonPoz(); bool ilk = true;
                    for (float t = bas[p]; t <= son[p] + 1e-4f; t += 1f / 60f)
                    {
                        float kay = .35f * (1f - (float)Math.Exp(-6 * (t - bas[p]))), x = x0 + kay, zz = z0 + kay * (rakip ? 1f : -1f);   // sayıdan sonra yavaşlayıp duran oyuncu
                        var k = SonCekim.Poz(pl[p], t, x, zz, x0, z0, oran, tur, false, kafa); float nx, ny;
                        SonCekim.Izdus(k, oran, x, SonCekim.BOY, zz, out nx, out ny); basUst = Math.Min(basUst, 1f - ny); basAlt = Math.Max(basAlt, 1f - ny); yan = Math.Max(yan, Math.Abs(nx));
                        SonCekim.Izdus(k, oran, x, 0f, zz, out nx, out ny); ayak = Math.Min(ayak, ny);
                        SonCekim.Izdus(k, oran, x - .45f, SonCekim.RAKET_TEPE, zz, out nx, out ny); raket = Math.Max(raket, ny);
                        yEn = Math.Min(yEn, k.y); file = Math.Min(file, Math.Abs(k.z)); xEn = Math.Max(xEn, Math.Abs(k.x)); enBuyuk = Math.Min(enBuyuk, k.fov); enKucuk = Math.Max(enKucuk, k.fov);
                        if (!ilk) { sic = Math.Max(sic, (float)Math.Sqrt((k.x - o.x) * (k.x - o.x) + (k.y - o.y) * (k.y - o.y) + (k.z - o.z) * (k.z - o.z)) * 60f); eg = Math.Max(eg, Math.Abs(k.fov - o.fov) * 60f); }
                        o = k; ilk = false;
                    }
                }
                string n = ad[e] + " " + pl[p];
                float bu = basUst * .5f, ba = BANT_ALT / H[e];
                bool bantli = pl[p] == SonPlan.Yakin || rakip, boyda = pl[p] == SonPlan.Kahraman || pl[p] == SonPlan.Selam;
                Kontrol(n + ": baş ekranda" + (bantli ? ", bandın altında" : ""), yan < .3f && basAlt < 1.2f && bu > (bantli ? ba : .05f), "%" + (bu * 100).ToString("0") + (bantli ? " (bant %" + (ba * 100).ToString("0") + ")" : ""));
                if (boyda) Kontrol(n + ": ayak ve kalkan raket ekranda", ayak > -.98f && raket < .97f, "ayak " + ayak.ToString("0.00") + " raket " + raket.ToString("0.00"));
                if (rakip) Kontrol(n + ": kalkan raket ekranda", raket < 1.02f, raket.ToString("0.00"));
                Kontrol(n + ": kamera zemin, file ve çitten uzak", yEn > .3f && file > FILE_PAY && xEn < CIT_X - .5f || !rakip && pl[p] != SonPlan.Kaybeden && yEn > .3f && xEn < CIT_X - .5f, "y " + yEn.ToString("0.00") + " file " + file.ToString("0.0") + " x " + xEn.ToString("0.0") + " fov " + enBuyuk.ToString("0") + "–" + enKucuk.ToString("0"));
                Kontrol(n + ": plan içinde sıçrama yok", sic < 7f && eg < 40f, sic.ToString("0.0") + " m/sn, " + eg.ToString("0") + " derece/sn");
            }
        }
        // Kurgu
        Kontrol("Plan sırası: galibiyet", SonCekim.Plan(.1f, true, false) == SonPlan.Genel && SonCekim.Plan(.5f, true, false) == SonPlan.Yakin && SonCekim.Plan(1.2f, true, false) == SonPlan.Kahraman && SonCekim.Plan(Match.MAC_SONU_SURE, true, false) == SonPlan.Kahraman, "");
        Kontrol("Plan sırası: final galibiyeti selamla biter", SonCekim.Plan(2f, true, true) == SonPlan.Kahraman && SonCekim.Plan(Match.MAC_SONU_FINAL, true, true) == SonPlan.Selam, "");
        Kontrol("Plan sırası: kayıp (final olsa da)", SonCekim.Plan(1f, false, true) == SonPlan.RakipYakin && SonCekim.Plan(Match.MAC_SONU_KAYIP, false, true) == SonPlan.Kaybeden, "");
        Kontrol("Her plan en az .85 oyun sn", SonCekim.SEV - SonCekim.KES >= .85f && Match.MAC_SONU_SURE - SonCekim.SEV >= .85f && SonCekim.SELAM - SonCekim.SEV >= .85f && Match.MAC_SONU_FINAL - SonCekim.SELAM >= .85f && Match.MAC_SONU_KAYIP - SonCekim.KAYBEDEN >= .85f, "");
        bool ayni = false; for (int k = 0; k < 6; k++) { int a = SonCekim.Hareket(k, 0), b = SonCekim.Hareket(k, 1), c = SonCekim.Hareket(k, 2); if (a != k || a == b || b == c || a == c) ayni = true; }
        Kontrol("Sevinç sırası: aynı hareket iki kez yok", !ayni, "");
        float oy = 0; foreach (var p in pl) { var a = SonCekim.Poz(p, .3f, 1, -12, 1, -12, .46f, 0, true); var b = SonCekim.Poz(p, 4f, 1, -12, 1, -12, .46f, 0, true); oy = Math.Max(oy, Math.Abs(a.fov - b.fov) + Math.Abs(a.x - b.x) + Math.Abs(a.y - b.y) + Math.Abs(a.z - b.z)); }
        Kontrol("Hareketi azalt: plan içinde kamera durur", oy < 1e-3f, oy.ToString("0.000"));
        Console.WriteLine((adet - hata) + "/" + adet + " maç sonu çekimi kontrolü geçti"); return hata == 0 ? 0 : 1;
    }
}
