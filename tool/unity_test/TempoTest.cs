// Rakip temposu testi (2026-12-28, Core/Tempo.cs; yasin: "kazanma kaybetme oranlarını oyuncunun oyunda tutulacağı şekilde güncelle").
//   mcs -main:TempoTest -out:/tmp/ts_tempo.exe tool/unity_test/TempoTest.cs tool/unity_test/BotMac.cs unity/TennisSmash/Assets/TennisSmash/Core/*.cs && mono /tmp/ts_tempo.exe
// 1) Kurallar, kişilik, kayıt ve oyuncuya söylenen metin. 2) Denge: BotMac'in botu baştan bir kariyer oynar (yetenek yükselterek).
// Oyuncular yapaydır, gerçek oyuncu verisi yok: zamanlama sapması σ (sn), topu kaçırma payı, vuruşların açık köşeye oynanan payı.
//   acemi ,12 %12 0 · yeni ,09 %7 0 · orta ,06 %3 0 · iyi ,05 %2 %50 · usta ,04 %1 %100 (üst sınır: hep doğru köşe)
// Ölçüm (28 Ara 2026, 60 kariyer × 25 maç, aynı tohumlar; önce = ilk galibiyette biten destek → sonra):
//               kazanma %   | 2. maç %  | 25 maçta 5+ kayıp serisi % | final %90 dilim dk | 4 dk'yı aşan final %
//   Yardımlı acemi  22 → 57 | 28 → 60   | 93 → 3                     | 3,57 → 3,12        |  4 → 0
//            yeni   42 → 63 | 32 → 83   | 58 → 2                     | 3,97 → 3,55        | 10 → 4
//            orta   67 → 75 | 45 → 95   |  3 → 0                     | 4,53 → 4,23        | 24 → 15
//            iyi    96 → 93 | 95 → 100  |  0 → 0                     | 4,45 → 4,18        | 19 → 12
//   Yarı     acemi  11 → 51 |  8 → 58   | 100 → 12                   | 2,53 → 2,98        |  0 → 0
//            yeni   29 → 58 | 20 → 70   | 87 → 3                     | 3,85 → 3,43        |  5 → 1
//            orta   55 → 67 | 38 → 92   | 18 → 0                     | 4,47 → 3,82        | 22 → 6
//            iyi    90 → 86 | 82 → 100  |  0 → 0                     | 4,43 → 4,17        | 21 → 13
//   Pro      acemi   7 → 20 |  8 → 13   | 100 → 95                   | 2,75 → 2,83        |  0 → 0
//            yeni   18 → 38 |  8 → 27   | 97 → 57                    | 3,18 → 3,05        |  2 → 1
//            orta   41 → 58 | 25 → 55   | 47 → 3                     | 4,25 → 3,72        | 14 → 5
//            iyi    81 → 76 | 80 → 87   |  0 → 0                     | 4,52 → 3,87        | 21 → 8
//   Turlarda 4 dk'yı aşan maç (Yardımlı): orta 24 → 14, iyi 15 → 16. Yeni servisle birlikte (aynı gün, ayrı iş) kazanma ±3 puan içinde aynı.
//   usta (her vuruşu açık köşeye) her zorlukta %97–100 kazanıyor, önce de öyleydi.
// CI'da küçük örnek koşar, sınırlar örnek payıyla geniş tutuldu.
using System;
using System.Collections.Generic;
using System.Linq;
using TennisSmash.Core;

public static class TempoTest
{
    static int hata, adet;
    static void Kontrol(string ad, bool ok, string olcum) { adet++; if (!ok) hata++; Console.WriteLine((ok ? "PASS  " : "FAIL  ") + ad.PadRight(72) + olcum); }
    static readonly Surface[] ZEM = { Surface.Toprak, Surface.Sert, Surface.Cim };
    static readonly float[] SIGMA = { .12f, .09f, .06f, .05f, .04f }, ISKA = { .12f, .07f, .03f, .02f, .01f }; static readonly double[] KOSE = { 0, 0, 0, .5, 1 };

    struct Olcum { public double kazanma, ikinci, seri5; public double finalOrta; public int yavas, sert, n; }
    static Olcum Kos(int tip, Kip kip, int kariyer, int mac)
    {
        var o = new Olcum(); var fin = new List<double>(); int g = 0, ik = 0, s5 = 0; BotMac.botAkilliPay = KOSE[tip];
        for (int k = 0; k < kariyer; k++)
        {
            var P = new Ilerleme(); var K = new Kariyer(); int en = 0;
            for (int m = 0; m < mac; m++)
            {
                BotMac.botYetenek = P.KademeKopya(); BotMac.botSkor = K.SimdiBicim; bool f = Kariyer.FinalMi(K.tur); int t = Tempo.Gecerli(K.tempo, kip); if (t < 0) o.yavas++; else if (t > 0) o.sert++;
                var R = BotMac.Oyna(500000 + tip * 100000 + k * 100 + m, Tempo.Uygula(K.SimdiRakip, K.tempo, kip), ZEM[K.Simdi.zemin % 3], kip, ISKA[tip], SIGMA[tip], false);
                int gun = 20261220 + m / 4; var od = P.Hesapla(R.M, gun); P.Uygula(ref od, gun); P.top += K.MacBitti(od.kazandi).ekTop; o.n++;
                if (od.kazandi) { g++; if (m == 1) ik++; } if (f) fin.Add(R.gercekSn / 60.0); en = Math.Max(en, -K.seri);
                for (bool al = true; al;) { al = false; int e = -1; for (int y = 0; y < 5; y++) if (P.YukseltDurum((Yetenek)y) == Ilerleme.Durum.Alinabilir && (e < 0 || P.kademe[y] < P.kademe[e])) e = y; if (e >= 0) al = P.Yukselt((Yetenek)e); }
            }
            if (en >= 5) s5++;
        }
        BotMac.botAkilliPay = 0; BotMac.botYetenek = null; BotMac.botSkor = null; fin.Sort();
        o.kazanma = 100.0 * g / o.n; o.ikinci = 100.0 * ik / kariyer; o.seri5 = 100.0 * s5 / kariyer; o.finalOrta = fin.Count > 0 ? fin[fin.Count / 2] : 0; return o;
    }

    public static int Main()
    {
        Console.OutputEncoding = System.Text.Encoding.UTF8;
        // ---------- kurallar ----------
        Func<string, Kariyer> oyna = s => { var K = new Kariyer(); foreach (char c in s) K.MacBitti(c == 'G'); return K; };
        Kontrol("Yeni oyuncu yavaş rakiple başlar, her galibiyette bir kademe hızlanır", new Kariyer().tempo == -3 && oyna("G").tempo == -2 && oyna("GG").tempo == -1 && oyna("GGG").tempo == 0, "");
        Kontrol("Kayıp yavaşlatır, üst üste ikincisi iki kademe, alt sınır −4", oyna("GGGK").tempo == -1 && oyna("GGGKK").tempo == -3 && oyna("GGGKKKKK").tempo == -4 && oyna("K").tempo == -4, oyna("GGGK").tempo + " " + oyna("GGGKK").tempo + " " + oyna("GGGKKKKK").tempo);
        var kS = new Kariyer { tempo = 0, seri = 0 }; var iz = new List<int>(); foreach (char c in "GGGGGGGGKK") { kS.MacBitti(c == 'G'); iz.Add(kS.tempo); }
        Kontrol("Kendi hızından sonra ancak üçüncü üst üste galibiyette sertleşir, kayıpta gevşer", string.Join(",", iz) == "0,0,1,2,3,4,4,4,2,0", string.Join(",", iz));
        Kontrol("Zorluk sınırı: Yarı yardımlı'da en çok −3, Pro'da −1, sert yön üçünde aynı", Tempo.Gecerli(-4, Kip.YariYardimli) == -3 && Tempo.Gecerli(-4, Kip.Pro) == -1 && Tempo.Gecerli(-4, Kip.Yardimli) == -4 && Tempo.Gecerli(3, Kip.Pro) == 3 && Tempo.Gecerli(9, Kip.Yardimli) == Tempo.UST, "");
        // ---------- kişilik ----------
        string kis = "";
        foreach (var ham in Kadro.U)
        {
            float h = ham.hata, z = ham.hiz, hc = ham.hucum, sv = ham.servis; Style once = null;
            if (Tempo.Uygula(ham, 0, Kip.Yardimli) != ham || Tempo.Uygula(ham, -3, Kip.Pro).hata != Tempo.Uygula(ham, -1, Kip.Yardimli).hata) kis += ham.ad + " sıfır; ";
            for (int t = -4; t <= Tempo.UST; t++)
            {
                var s = Tempo.Uygula(ham, t, Kip.Yardimli);
                if (s.tip != ham.tip || s.tamAd != ham.tamAd || s.ipucu != ham.ipucu || s.kesme != ham.kesme || s.kisa != ham.kisa || s.efor != ham.efor || s.fileci != ham.fileci || (t < 0 && s.hucum != ham.hucum)) kis += ham.ad + " kişilik; ";
                if (once != null && (s.hata >= once.hata || s.kose + s.hucum * Match.KOSE_HUCUM < once.kose + once.hucum * Match.KOSE_HUCUM - 1e-4f || s.hiz < once.hiz || s.tepki > once.tepki || s.servis < once.servis || s.hucum < once.hucum)) kis += ham.ad + " " + t + " sıra; ";   // her kademe öncekinden güçlü
                once = s;
            }
            if (ham.hata != h || ham.hiz != z || ham.hucum != hc || ham.servis != sv) kis += ham.ad + " bozuldu; ";
        }
        Kontrol("21 rakip: kişilik aynı, her kademe bir öncekinden güçlü, asıl kadro bozulmaz", kis == "", kis);
        float topcu = Kadro.U.Where(u => u.tip == 1).Min(u => u.hucum), kesen = Kadro.U.Where(u => u.tip != 1).Max(u => Tempo.Uygula(u, Tempo.UST, Kip.Yardimli).hucum);
        Kontrol("En sert Kesici ve Duvar bile en az saldıran Topçu'yu geçmez", kesen <= topcu + .01f, kesen.ToString("0.00") + " / " + topcu.ToString("0.00"));
        var yf = Kadro.U.Select((u, i) => new { u, t = Kadro.Turnuva(i), k = i % 3 }).Where(q => { var a = Kariyer.Rakip(q.t, 2, (q.k + 1) % 3); return a.tamAd != q.u.tamAd || a.kose != Kariyer.FINAL_KOSE || a.hucum <= q.u.hucum || a.hucum > q.u.hucum + Kariyer.FINAL_HUCUM_EK + Kariyer.FINAL_SABIR + 1e-4f || q.u.kose != 0f || Kariyer.Rakip(q.t, 1, (q.k + 2) % 3).kose != Kariyer.TUR_KOSE || Kariyer.Rakip(q.t, 1, (q.k + 2) % 3).hucum >= a.hucum; }).Select(q => q.u.ad).ToArray();
        Kontrol("Finalde rakip turdakinden atak, kadro bozulmaz", yf.Length == 0, string.Join(",", yf));
        // Duvar her turda, her kademede aynı koşuldaki Topçu'dan ve Kesici'den az saldırır; final dışında maç içi planı hiç değişmez (hücum eşiğin altında).
        Func<int, int, int, float[]> hu = (tip, tur, t) => Kadro.U.Select((u, i) => new { u, t = Kadro.Turnuva(i), k = i % 3 }).Where(q => q.u.tip == tip).Select(q => Tempo.Uygula(Kariyer.Rakip(q.t, tur, (q.k + 3 - tur) % 3), t, Kip.Yardimli)).Where(s => s.tip == tip).Select(s => s.hucum).ToArray();
        string dv = ""; for (int tur = 0; tur < Kariyer.TUR_N; tur++) for (int t = -4; t <= Tempo.UST; t++) { float d = hu(0, tur, t).Max(); if (hu(0, tur, t).Length != 7 || d > hu(1, tur, t).Min() || d > hu(2, tur, t).Min() || (!Kariyer.FinalMi(tur) && d >= Match.TAKTIK_HUCUM)) dv += tur + "/" + t + " " + d.ToString("0.00") + " "; }
        Kontrol("Duvar her turda en az saldıran rakip, final dışında planı aynı", dv == "", dv);
        // ---------- kayıt ----------
        var k1 = oyna("GGGKK"); var k2 = new Kariyer(); bool kay = k2.Yukle(k1.Kaydet()) && k2.tempo == k1.tempo && k2.seri == -2;
        var kE = new Kariyer(); bool eski = kE.Yukle("2;0;1;0;0;0,0,0,0,0,0,0;p=;r=0;d=0;g=1:0:2:1") && kE.tempo == 0;   // eski kayıt, galibiyeti var
        var kY = new Kariyer(); bool eskiYeni = kY.Yukle("2;0;0;0;0;0,0,0,0,0,0,0;p=;r=0;d=1;g=0:1:0:2") && kY.tempo == Tempo.ILK;   // eski kayıt, hiç kazanmamış
        var kB = new Kariyer(); bool bozuk = kB.Yukle("2;0;0;0;0;0,0,0,0,0,0,0;h=99,x") && kB.tempo == Tempo.UST && kB.seri == 0;
        Kontrol("Kayıt gidip gelir, eski kayıt okunur, bozuk alan sınırda kalır", kay && eski && eskiYeni && bozuk, "");
        var kk = new Kariyer(); var oz = new OzelKupa(); var or = oz.MacBitti(0, true, false, kk); Kontrol("Özel kupa maçı da sayılır", kk.tempo == -2 && or.seri == 1 && or.tempoOnce == -3, "");
        // ---------- metin ----------
        Dil.Secili = Lisan.Ingilizce; Dil.Eksik.Clear(); var met = new HashSet<string>(); int bosluk = 0;
        foreach (Kip kip in new[] { Kip.Yardimli, Kip.YariYardimli, Kip.Pro })
            for (int t0 = -4; t0 <= Tempo.UST; t0++)
            {
                met.Add(Tempo.Durum(t0, kip));
                foreach (int s0 in new[] { -4, -2, -1, 0, 1, 2, 4, 9 }) foreach (bool g in new[] { true, false })
                    { int s = g ? Math.Max(0, s0) + 1 : Math.Min(0, s0) - 1, t1 = Tempo.Sonra(t0, s, g); string y = Tempo.MacSonu(t0, t1, s, kip); met.Add(y); if (y == "" && Tempo.Gecerli(t0, kip) != Tempo.Gecerli(t1, kip)) bosluk++; }
            }
        met.Remove(""); Kontrol("Rakibin temposu değişince oyuncuya hep söylenir; her metnin İngilizcesi var", bosluk == 0 && Dil.Eksik.Count == 0 && met.Count >= 10, met.Count + " metin, söylenmeyen " + bosluk + ", eksik " + Dil.Eksik.Count);
        Dil.Secili = Lisan.Turkce;
        // ---------- denge ----------
        var yeni = Kos(1, Kip.Yardimli, 40, 12); var iyi = Kos(3, Kip.Yardimli, 16, 25);
        Console.WriteLine("     yeni oyuncu (40 kariyer × 12 maç): kazanma %" + yeni.kazanma.ToString("0") + ", 2. maç %" + yeni.ikinci.ToString("0") + ", 5+ kayıp serisi %" + yeni.seri5.ToString("0") + ", final " + yeni.finalOrta.ToString("0.0") + " dk");
        Console.WriteLine("     iyi oyuncu (16 kariyer × 25 maç): kazanma %" + iyi.kazanma.ToString("0") + ", sert rakip payı %" + (100 * iyi.sert / iyi.n) + ", final " + iyi.finalOrta.ToString("0.0") + " dk");
        Kontrol("Denge: yeni oyuncu maçlarının yarısından çoğunu alır, ikinci maç çakılmaz", yeni.kazanma >= 50 && yeni.kazanma <= 78 && yeni.ikinci >= 65, "");
        Kontrol("Denge: yeni oyuncuda beş maçlık kayıp serisi olağan değil", yeni.seri5 <= 10, "");
        Kontrol("Denge: iyi oyuncu sert rakip görür, kazanır ama hepsini değil", iyi.sert * 2 >= iyi.n && iyi.kazanma >= 78 && iyi.kazanma <= 97, "");
        Kontrol("Final ortancası 4 dakikayı aşmaz", yeni.finalOrta <= 4 && iyi.finalOrta <= 4, "");
        Console.WriteLine((adet - hata) + "/" + adet + (hata == 0 ? " TEMPO OK" : " TEMPO HATALI")); return hata == 0 ? 0 : 1;
    }
}
