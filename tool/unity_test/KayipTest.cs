// Kayıp kartının sözleri (2026-12-31, Core/KayipSoz.cs). Unity'siz (tool/core_test.sh):
//   mcs -out:/tmp/ts_kayip.exe tool/unity_test/KayipTest.cs unity/TennisSmash/Assets/TennisSmash/Core/*.cs && mono /tmp/ts_kayip.exe
// Kontroller: neden maçta sayılandan gelir, belirgin değilse yazılmaz; hedef yarıyı geçmiş ve en yakın olandır, biten ya da ödülü hazır
// görev hedef olmaz; her sözün İngilizcesi var, suçlayan ve kaçanı sayan söz yok.
using System;
using TennisSmash.Core;

public static class KayipTest
{
    static int hata, adet;
    static void Kontrol(string ad, bool ok, string olcum = "") { adet++; if (!ok) hata++; Console.WriteLine((ok ? "PASS  " : "FAIL  ") + ad.PadRight(72) + olcum); }
    static MacIstat M(int gec, int uzan, int cift, int file, int aut) { var m = new MacIstat(); m.neden[MacIstat.N_GEC] = gec; m.neden[2] = uzan; m.ciftHata[0] = cift; m.hataFile = file; m.hataAut = aut; return m; }

    public static int Main()
    {
        int n; Kontrol("Neden: en çok sayı götüren etiket", KayipSoz.Sec(M(5, 2, 1, 4, 5), out n) == MacIstat.N_GEC && n == 5);
        Kontrol("Neden: çift hata öndeyse o yazılır", KayipSoz.Sec(M(1, 1, 3, 2, 2), out n) == KayipSoz.CIFT && n == 3);
        Kontrol("Neden: etiket belirgin değilse file ya da aut", KayipSoz.Sec(M(1, 1, 0, 6, 3), out n) == KayipSoz.FILE && n == 6 && KayipSoz.Sec(M(0, 0, 0, 1, 4), out n) == KayipSoz.AUT && n == 4);
        Kontrol("Neden: tek sayı ya da veri yoksa teşhis yok", KayipSoz.Sec(M(1, 0, 0, 1, 0), out n) == -1 && n == 0 && KayipSoz.Sec(new MacIstat(), out n) == -1 && KayipSoz.Sec(null, out n) == -1);
        Kontrol("Neden: bütün hataların dörtte birinden azsa yazılmaz", KayipSoz.Sec(M(2, 2, 0, 6, 6), out n) != MacIstat.N_GEC, "file " + n);

        var g = new Gorev(); var I = new Ilerleme(); Kontrol("Hedef: yeni oyuncuda az kaldı uydurulmaz", KayipSoz.Hedef(g, I).tur == KayipSoz.HedefTur.Yok);
        g.sayac[1] = 13; g.alinan[1] = 1; var h = KayipSoz.Hedef(g, I); Kontrol("Hedef: yarıyı geçmiş görev, sayılar kayıttan", h.tur == KayipSoz.HedefTur.Gorev && h.sira == 1 && h.var_ == 13 && h.hedef == 15);
        I.top = 140; h = KayipSoz.Hedef(g, I); Kontrol("Hedef: daha yakın yetenek öne geçer", h.tur == KayipSoz.HedefTur.Yetenek && h.Kalan == Ilerleme.Bedel(1) - 140, h.Kalan + " top");
        I.paketTop = 140; h = KayipSoz.Hedef(g, I); Kontrol("Hedef: paketten gelen top yeteneğe yaklaştırmaz", h.tur == KayipSoz.HedefTur.Gorev);
        g.sayac[1] = 15; Kontrol("Hedef: ödülü hazır görev hedef değildir", KayipSoz.Hedef(g, I).tur == KayipSoz.HedefTur.Yok);

        bool en = true, dil = true; var eski = Dil.Secili; Dil.Secili = Lisan.Ingilizce; int uz = 0; string enUzun = "";
        for (int i = 0; i < KayipSoz.N; i++) { string a = Dil.F(KayipSoz.NEDEN[i], 7), c = Dil.T(KayipSoz.CARE[i]); if (a == string.Format(KayipSoz.NEDEN[i], 7) || !a.Contains("7") || c == KayipSoz.CARE[i]) en = false; foreach (var s in new[] { KayipSoz.NEDEN[i], KayipSoz.CARE[i], a, c }) if (s.Length > uz) { uz = s.Length; enUzun = s; } }
        Dil.Secili = eski; foreach (var s in KayipSoz.NEDEN) foreach (var k in new[] { "kaçır", "berbat", "kötü", "başarısız" }) if (s.ToLowerInvariant().Contains(k)) dil = false;
        Kontrol("Sözler: her nedenin çaresi ve İngilizcesi var", en && KayipSoz.NEDEN.Length == KayipSoz.N && KayipSoz.CARE.Length == KayipSoz.N); Kontrol("Sözler: suçlayan söz yok, en uzunu iki satıra sığar", dil && uz <= 80, uz + " harf: " + enUzun);
        Console.WriteLine(hata == 0 ? "KAYIP OK (" + adet + ")" : "KAYIP HATA " + hata); return hata == 0 ? 0 : 1;
    }
}
