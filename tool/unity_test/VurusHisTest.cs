// Temas anı ölçümü (2026-12-28, Core/VurusHis.cs): bot maçında benim vuruşlarımın kare sırası ve çizilen topun çıkış hızı.
// BallView'ın çizim adımı burada birebir yürütülür (temas noktasında bekle → donma bitince TopPay). Çalıştır: bash tool/core_test.sh
using System;
using System.Collections.Generic;
using System.Linq;
using TennisSmash.Core;

static class VurusHisTest
{
    static int gecti, kaldi;
    static void Kontrol(string ad, bool ok, string not) { if (ok) gecti++; else kaldi++; Console.WriteLine((ok ? "PASS  " : "FAIL  ") + ad + "   " + not); }
    static float Med(IEnumerable<float> x) { var a = x.OrderBy(v => v).ToArray(); return a.Length == 0 ? 0f : a[a.Length / 2]; }

    class Temas { public Vurus tur; public TemasSinif sinif; public float hiz, ilkHiz, enBuyukGeri, bekle, donma; public bool erkenDonma, bitti; }

    static List<Temas> Oyna(float dt, float sigma, bool online, int mac)
    {
        var L = new List<Temas>();
        for (int seed = 1; seed <= mac; seed++)
        {
            var rng = new Random(seed * 77);
            Func<double> G = () => { double u = 1 - rng.NextDouble(), v = rng.NextDouble(); return Math.Sqrt(-2 * Math.Log(u)) * Math.Cos(2 * Math.PI * v); };
            var M = new Match(seed, new MatchOptions { kip = Kip.Yardimli, zemin = Surface.Sert, stil = Style.Rakipler[seed % 3], online = online });
            int plan = -1; bool atildi = false, birakti = false; float sapma = 0, gecen = 0, geri = 0, sonra = 0; Temas T = null; float[] yer = null, once = null;
            for (int k = 0; k < 300 / dt && M.faz != Faz.Bitti; k++)
            {
                if (M.faz == Faz.Servis && M.Servisci == 0 && M.ServisHazir && M.atisT < 0) M.SwipeServe(new SwipeInput { dx = 30, dy = -160, speed = 2f, dist = 180, ms = 120 });
                if (M.faz == Faz.Ralli && M.sonVuran == 1 && M.gelenTaraf == 0 && M.gelen.gecerli)
                {
                    if (plan != M.ralli) { plan = M.ralli; atildi = false; sapma = (float)G() * sigma; }
                    if (!atildi && M.t >= M.gelen.t + sapma)
                    {
                        atildi = true; int r = rng.Next(5); float dx = rng.Next(-90, 90);
                        M.SwipeShot(r < 2 ? new SwipeInput { dx = dx, dy = -146, speed = 1.33f, dist = 200, ms = 150 } : r == 2 ? new SwipeInput { dx = dx, dy = -150, speed = 2.7f, dist = 210, ms = 78 }
                            : r == 3 ? new SwipeInput { dx = dx * .4f, dy = 130, speed = 1.2f, dist = 140, ms = 120 } : new SwipeInput { tap = true, dist = 4, ms = 60 });
                    }
                }
                M.Update(dt);
                for (int i = 0; i < M.evN; i++) if (M.ev[i].tip == Ev.Vurus && M.ev[i].taraf == 0)
                    { var e = M.ev[i]; T = new Temas { tur = e.vurus, sinif = VurusHis.Sinif(e), hiz = e.hiz }; L.Add(T); yer = new[] { e.x, e.y, e.z }; gecen = 0; birakti = false; once = yer; }
                if (T == null) continue;
                if (M.sonVuran != 0 || M.faz != Faz.Ralli) { T = null; continue; }
                float[] p = { M.gbx, M.gby, M.gbz };
                if (!birakti)
                {
                    gecen += dt; bool degdi = gecen >= VurusHis.GIRIS - 1e-4f; if (M.Donma > 0f) { T.donma += dt; if (!degdi) T.erkenDonma = true; }
                    if (degdi && M.Donma <= 0f) { birakti = true; geri = M.VurusGecen; sonra = 0; T.bekle = gecen; }
                    p = yer;
                }
                else
                {
                    sonra += dt; float u = VurusHis.TopPay(M.VurusGecen, geri, sonra); for (int j = 0; j < 3; j++) p[j] = yer[j] + (p[j] - yer[j]) * u;
                    if (T.ilkHiz == 0f) T.ilkHiz = Uzak(p, once) / dt;
                    if (sonra >= VurusHis.AK) { T.enBuyukGeri = 1f - u; T.bitti = true; T = null; }
                }
                once = p;
            }
        }
        return L;
    }
    static float Uzak(float[] a, float[] b) { float s = 0; for (int j = 0; j < 3; j++) s += (a[j] - b[j]) * (a[j] - b[j]); return (float)Math.Sqrt(s); }

    static int Main()
    {
        foreach (float fps in new[] { 30f, 60f, 120f })
        {
            var L = Oyna(1f / fps, .05f, false, 10); var B = L.Where(x => x.bitti).ToList();
            Func<TemasSinif, float> pay = s => 100f * L.Count(x => x.sinif == s) / Math.Max(1, L.Count);
            string et = fps.ToString("0") + " kare/sn: ";
            Kontrol(et + "donma raket topa girmeden başlamaz", !L.Any(x => x.erkenDonma), L.Count + " vuruş");
            Kontrol(et + "zayıf temas donmaz, mükemmel temizden uzun tutulur", B.Where(x => x.sinif == TemasSinif.Zayif).All(x => x.donma == 0f)
                && Med(B.Where(x => x.sinif == TemasSinif.Mukemmel && x.tur == Vurus.Topspin).Select(x => x.donma)) >= Med(B.Where(x => x.sinif == TemasSinif.Temiz && x.tur == Vurus.Topspin).Select(x => x.donma)) + .02f,
                "topspin temiz " + Med(B.Where(x => x.sinif == TemasSinif.Temiz && x.tur == Vurus.Topspin).Select(x => x.donma)).ToString("0.000") + ", mükemmel " + Med(B.Where(x => x.sinif == TemasSinif.Mukemmel && x.tur == Vurus.Topspin).Select(x => x.donma)).ToString("0.000") + " sn");
            Kontrol(et + "top raketten ilk karede tam hızla çıkar (hepsi ≥ %80, ortanca ≥ %100)", B.All(x => x.ilkHiz >= x.hiz * .8f) && Med(B.Select(x => x.ilkHiz / x.hiz)) >= 1f, "ortanca %" + (100 * Med(B.Select(x => x.ilkHiz / x.hiz))).ToString("0") + ", en az %" + (100 * B.Min(x => x.ilkHiz / x.hiz)).ToString("0"));
            var S = new[] { Vurus.Topspin, Vurus.Sert, Vurus.Slice }.Select(v => new[] { TemasSinif.Zayif, TemasSinif.Temiz, TemasSinif.Mukemmel }.Select(s => Med(B.Where(x => x.tur == v && x.sinif == s).Select(x => x.ilkHiz))).ToArray()).ToArray();
            Kontrol(et + "mükemmel top temizden ≥ %5 hızlı çıkar, temiz zayıftan yavaş değil", S.All(a => a[1] >= a[0] * .97f && a[2] >= a[1] * 1.05f), "topspin / sert / slice m/sn " + string.Join(" | ", S.Select(a => string.Join(" ", a.Select(v => v.ToString("0"))))));
            Kontrol(et + "çizilen top Core yoluna yetişir", B.All(x => x.enBuyukGeri < 1e-3f), "AK " + VurusHis.AK);
            Kontrol(et + "dakik oyuncuda zayıf temas azınlıkta (≤ %30)", pay(TemasSinif.Zayif) <= 30f, "zayıf %" + pay(TemasSinif.Zayif).ToString("0") + ", temiz %" + pay(TemasSinif.Temiz).ToString("0") + ", mükemmel %" + pay(TemasSinif.Mukemmel).ToString("0"));
        }
        var on = Oyna(1f / 60f, .05f, true, 4);
        Kontrol("Online: donma yok, top yine tam hızla çıkar", on.All(x => x.donma == 0f) && on.Where(x => x.bitti).All(x => x.bekle <= VurusHis.GIRIS + 1f / 60f + 1e-3f) && Med(on.Where(x => x.bitti).Select(x => x.ilkHiz / x.hiz)) >= .9f, on.Count + " vuruş");
        Console.WriteLine(kaldi == 0 ? "VURUS HISSI OK (" + gecti + " kontrol)" : kaldi + " FAIL"); return kaldi == 0 ? 0 : 1;
    }
}
