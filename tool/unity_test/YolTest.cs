// Tur yolu, ödüllü video ve paket kuralları (2026-12-22, yol haritası madde 12 ve 15). Unity'siz (tool/core_test.sh):
//   mcs -out:/tmp/ts_yol.exe tool/unity_test/YolTest.cs unity/TennisSmash/Assets/TennisSmash/Core/*.cs && mono /tmp/ts_yol.exe
// Kontroller: basamak eşikleri artar ve ara ödül seviyenin ortasındadır; hiçbir ödül kaçmaz, ikinci kez verilmez; ekonomi payı
// (bot ölçümü 237 Top/maç); video günlük tavanı, ret kuralı ve yeni oyuncu; paket Top'u yetenek almaz, tekrar teslim Top vermez.
using System;
using System.Collections.Generic;
using TennisSmash.Core;

public static class YolTest
{
    static int hata, adet;
    static void Kontrol(string ad, bool ok, string olcum)
    { adet++; if (!ok) hata++; Console.WriteLine((ok ? "PASS  " : "FAIL  ") + ad.PadRight(72) + olcum); }
    const float MAC_TOP = 237f, MAC_XP = 150f;   // BotMac 60 kariyer maçı ölçümü (2026-12-22, KatalogTest ile aynı)

    public static int Main()
    {
        // ---------- tur yolu ----------
        bool artar = true, orta = true; int once = -1;
        for (int a = 0; a < TurYolu.ARA_N + 30; a++)
        {
            int e = TurYolu.Esik(a); if (e <= once) artar = false; once = e;
            if (!TurYolu.Sampiyon(a)) { int n = TurYolu.AraSeviye(a); var I = new Ilerleme { xp = e }; if (I.Seviye != n) orta = false; }
        }
        Kontrol("Yol: eşikler hep artar, ara ödül kendi seviyesinin ortasında", artar && orta, TurYolu.ARA_N + " ara ödül, ilki " + TurYolu.Esik(0) + " XP");
        var I30 = new Ilerleme { xp = TurYolu.SeviyeBasi(Ilerleme.SEVIYE_MAX) }; var I29 = new Ilerleme { xp = I30.xp - 1 };
        Kontrol("Yol: seviye başı XP'si seviye hesabıyla aynı; 30'dan sonra şampiyon basamağı", I30.Seviye == 30 && I29.Seviye == 29 && TurYolu.Gecilen(I30.xp) == TurYolu.ARA_N && TurYolu.Gecilen(I30.xp + TurYolu.SAMPIYON_XP) == TurYolu.ARA_N + 1 && TurYolu.Gecilen(I30.xp + TurYolu.SAMPIYON_XP - 1) == TurYolu.ARA_N, "30. seviye " + I30.xp + " XP");
        bool tutar = true; for (int x = 0; x < 80000; x += 37) { int g = TurYolu.Gecilen(x); if ((g > 0 && TurYolu.Esik(g - 1) > x) || TurYolu.Esik(g) <= x) tutar = false; }
        Kontrol("Yol: geçilen basamak sayısı eşiklerle tutarlı (0–80.000 XP)", tutar, "");
        // Parçalar: Tur şampiyonu takımının beşi de bir kez gelir, forma en sonda; hepsi satılmaz ve seviyesizdir.
        var par = new List<int>(); for (int a = 0; a < TurYolu.ARA_N + 60; a++) if (TurYolu.Parca(a) >= 0) par.Add(TurYolu.Parca(a));
        bool pk = par.Count == 5 && Katalog.P[par[4]].kat == Kategori.Forma; var gor = new HashSet<int>(par); pk &= gor.Count == 5;
        foreach (int p in par) if (Katalog.P[p].kaynak != Kaynak.TurYolu || Katalog.P[p].fiyat != 0 || Katalog.P[p].seviye != 0 || Katalog.P[p].takim != 8) pk = false;
        for (int i = 0; i < Katalog.P.Length; i++) if (Katalog.P[i].kaynak == Kaynak.TurYolu && !gor.Contains(i)) pk = false;
        Kontrol("Yol: Tur şampiyonu takımının beş parçası da birer kez gelir, forma sonda", pk && TurYolu.ParcaSampiyon(par[0]) == 2 && TurYolu.ParcaSampiyon(par[4]) == 10 && TurYolu.ParcaSampiyon(0) == 0, "şampiyon 2–10");
        // Toplama: parça parça ya da birikmiş toplansa da aynı; ikinci basış 0.
        var A = new Ilerleme(); var ya = new TurYolu(); var B = new Ilerleme(); var yb = new TurYolu(); int pa = 0, pb = 0; var r = new Random(3);
        for (int m = 0; m < 400; m++) { int x = 100 + r.Next(100); A.xp += x; B.xp += x; ya.Topla(A, p => pa++); if (r.Next(40) == 0) yb.Topla(B, p => pb++); }
        yb.Topla(B, p => pb++); int ht, hp; yb.HazirToplam(B.xp, out ht, out hp);
        Kontrol("Yol: ödül bekler, birikince de aynısı verilir, ikinci kez verilmez", A.top == B.top && A.top > 0 && pa == pb && pa == 5 && yb.Topla(B, null) == 0 && ht == 0 && hp == 0 && yb.Hazir(B.xp) == 0, "400 maç: " + A.top + " Top, " + pa + " parça");
        var yk = new TurYolu(); Kontrol("Yol: kayıt gidip gelir, birleşince geri gitmez", yk.Yukle(ya.Kaydet()) && yk.alinan == ya.alinan && TurYolu.Birlestir("1;4", "1;9") == "1;9" && TurYolu.Birlestir("1;9", "") == "1;9" && TurYolu.Birlestir("", "bozuk") == "", ya.Kaydet());
        int ara = 0; for (int a = 0; a < TurYolu.ARA_N; a++) ara += TurYolu.Top(a);
        float mac30 = I30.xp / MAC_XP, pay = ara / (mac30 * MAC_TOP);
        Kontrol("Yol: 30. seviyeye kadar ara ödül maç gelirinin en çok %6'sı", pay > .01f && pay <= .06f, ara + " Top / ~" + mac30.ToString("0") + " maç = %" + (pay * 100).ToString("0.0"));

        // ---------- ödüllü video ----------
        const int G = 20261222; var V = new OdulluVideo(); int ek = OdulluVideo.Ek(110);
        Kontrol("Video: SDK hazır değilse, yeni oyuncuda ve küçük ödülde teklif yok", !V.MacUygun(G, 10, ek, false) && !V.MacUygun(G, OdulluVideo.ILK_GALIBIYET - 1, ek, true) && !V.MacUygun(G, 10, OdulluVideo.ESIK - 1, true) && V.MacUygun(G, 3, ek, true), "110 Top'a ek +" + ek);
        int izle = 0; for (int i = 0; i < 20; i++) if (V.MacUygun(G, 10, ek, true)) { V.MacIzlendi(G); V.PanelKapandi(true, true); izle++; }
        bool hed = V.HediyeUygun(G, 10, true, true) && !V.HediyeUygun(G, 10, false, true); V.HediyeSay(G);
        Kontrol("Video: günlük tavan maç sonunda 4, hediyeyle toplam 5; ertesi gün yeniden", izle == OdulluVideo.MAC_GUNLUK && hed && V.Kalan(G) == 0 && !V.HediyeUygun(G, 10, true, true) && V.HediyeIzlendi(G) && V.MacUygun(G + 1, 10, ek, true) && !V.HediyeIzlendi(G + 1), izle + " + 1");
        var S = new OdulluVideo(); for (int i = 0; i < 3; i++) S.PanelKapandi(true, false); int sus = 0; while (!S.MacUygun(G, 10, ek, true) && sus < 10) { sus++; S.PanelKapandi(false, false); }
        Kontrol("Video: üst üste 3 maç basılmazsa 3 maç susar", sus == OdulluVideo.SUS_MAC, sus + " maç");
        var Vk = new OdulluVideo(); Kontrol("Video: kayıt gidip gelir, bozuk kayıt sıfırdan", Vk.Yukle(V.Kaydet()) && Vk.Kaydet() == V.Kaydet() && !new OdulluVideo().Yukle("1;x;0;0;0;0;0"), V.Kaydet());
        var o = new Ilerleme().Hesapla(true, 12, 1, 6, 5, G); float gunluk = 6 * MAC_TOP + 73f, vid = OdulluVideo.MAC_GUNLUK * OdulluVideo.Ek(OdulluVideo.Taban(o)) + OdulluVideo.HEDIYE_TOP;
        Kontrol("Video: günde 6 maç oynayanda en çok gelirin %25'i (oynamak ana kaynak)", vid / gunluk <= .25f && OdulluVideo.Taban(o) == o.top - o.topGun, vid + " / " + gunluk + " Top = %" + (100 * vid / gunluk).ToString("0"));

        // ---------- paketler ----------
        var K = new Ilerleme { xp = 5000, top = 100 }; var D = new PaketDefter(); string kucuk = PaketDefter.P[0].id;
        int t1 = D.Teslim(kucuk, "1001", false, K), t2 = D.Teslim(kucuk, "1001", false, K), t3 = D.Teslim("baska.urun", "1002", false, K);
        Kontrol("Paket: bir kez teslim edilir, aynı işlem ve tanınmayan ürün Top vermez", t1 == 1500 && t2 == 0 && t3 == 0 && K.top == 1600 && K.paketTop == 1500, K.top + " Top, paketten " + K.paketTop);
        bool guc = K.YukseltDurum(Yetenek.Servis) == Ilerleme.Durum.TopYetmez && !K.Yukselt(Yetenek.Servis);   // 150 ister, kazanılan 100
        K.top += 60; bool guc2 = K.Yukselt(Yetenek.Servis);
        Kontrol("Paket Top'u yetenek almaz (güç satılmaz); kazanılan Top alır", guc && guc2 && K.top == 1510 && K.paketTop == 1500 && K.YetenekTop == 10, "yetenekte geçen " + K.YetenekTop);
        K.Harca(1400); bool hr = K.paketTop == 100 && K.top == 110; K.Harca(110);
        Kontrol("Görünüm alırken önce paket Top'u harcanır, kasa eksiye düşmez", hr && K.paketTop == 0 && K.top == 0, "");
        int d1 = D.Teslim(PaketDefter.DESTEK, "1003", false, K), d2 = D.Teslim(PaketDefter.DESTEK, "1004", false, K); var D2 = new PaketDefter(); int d3 = D2.Teslim(PaketDefter.DESTEK, "9", true, K);
        Kontrol("Destekçi paketi: Top bir kez, geri yükleme yalnız parçaları verir", d1 == PaketDefter.DESTEK_TOP && d2 == 0 && d3 == 0 && D.destek && D2.destek, "");
        D.kasa.Hesapla("a", K.paketTop); var Dk = new PaketDefter(); bool ky = Dk.Yukle(D.Kaydet()) && Dk.Kaydet() == D.Kaydet() && Dk.destek && Dk.islem.Contains("1001");
        var E1 = new PaketDefter(); E1.kasa.Hesapla("b", 700); E1.islem.Add("77"); var bir = new PaketDefter(); bir.Yukle(PaketDefter.Birlestir(D.Kaydet(), E1.Kaydet()));
        Kontrol("Paket defteri: kayıt gidip gelir; iki telefon birleşir, sıradan bağımsız", ky && bir.destek && bir.islem.Contains("77") && bir.islem.Contains("1001") && bir.kasa.Bakiye == 2200 && PaketDefter.Birlestir(D.Kaydet(), E1.Kaydet()) == PaketDefter.Birlestir(E1.Kaydet(), D.Kaydet()) && PaketDefter.Birlestir("", "") == "", bir.Kaydet());
        // Bulut paketi: yeni satırlar gidip gelir, eski paket okunur.
        var bp = new BulutPaket { yol = "1;7", paket = D.Kaydet() }; var bo = BulutPaket.Oku(bp.Yaz()); var be = BulutPaket.Oku("v=1\nz=3\ni=\nl=");
        Kontrol("iCloud: yol ve paket satırları gidip gelir, eski paket okunur", bo != null && bo.Ayni(bp) && be != null && be.yol == "" && be.paket == "" && Bulut.Birlestir(bp, be).yol == "1;7", "");
        // Paketler ve destekçi parçaları güç vermez, satılmaz; ürün kimlikleri tek.
        var kim = new HashSet<string> { PaketDefter.DESTEK }; bool ur = true; int ot = 0; foreach (var p in PaketDefter.P) { if (!kim.Add(p.id) || p.top <= ot) ur = false; ot = p.top; }
        for (int i = 0; i < Katalog.DESTEK_N; i++) if (Katalog.P[Katalog.DESTEK_ILK + i].kaynak != Kaynak.Destek || Katalog.Satilir(Katalog.DESTEK_ILK + i)) ur = false;
        Kontrol("Paket tanımları: kimlik tek, miktar artar, destekçi parçaları Top'la satılmaz", ur, PaketDefter.P.Length + " paket + destekçi");

        Console.WriteLine(hata == 0 ? "YOL OK (" + adet + " kontrol)" : "YOL FAIL " + hata + "/" + adet);
        return hata == 0 ? 0 : 1;
    }
}
