// iCloud kaydı testi (2026-12-20, Core/Bulut.cs). Unity'siz:
//   mcs -out:/tmp/ts_bulut.exe tool/unity_test/BulutTest.cs unity/TennisSmash/Assets/TennisSmash/Core/*.cs && mono /tmp/ts_bulut.exe
// Kontroller: paket yaz/oku; telefon değişimi (boş telefon buluttakini aynen alır); ilerleme asla geri gitmez (2000 rastgele çift,
// her alan iki taraftan birinin gerisinde kalmaz, parçalar birleşir); birleştirme sıradan bağımsız ve ikinci kez değiştirmez;
// Top cüzdanı: iki telefonda kazanılan toplanır, harcanan geri gelmez, aynı kayıt iki kez sayılmaz; seçim alanları öndekinden.
using System;
using System.Collections.Generic;
using TennisSmash.Core;

public static class BulutTest
{
    static int hata, adet;
    static void Kontrol(string ad, bool ok, string olcum)
    { adet++; if (!ok) hata++; Console.WriteLine((ok ? "PASS  " : "FAIL  ") + ad.PadRight(62) + olcum); }

    // Bir telefonun durumu: Core nesneleri + dolap + antrenman + cüzdan.
    class Tel
    {
        public string cihaz; public long zaman;
        public Ilerleme I = new Ilerleme(); public Kariyer K = new Kariyer(); public Gorev G = new Gorev(); public Cuzdan C = new Cuzdan();
        public SortedSet<int> sahip = new SortedSet<int> { 0, 6, 10, 14, 18, 24 }; public string giyili = "0,6,10,14,18,24";
        public SortedDictionary<string, int> ant = new SortedDictionary<string, int>(StringComparer.Ordinal);
        public Tel(string cihaz) { this.cihaz = cihaz; }
        public BulutPaket Paket()
        {
            C.Hesapla(cihaz, I.top);
            return new BulutPaket { zaman = zaman, ilerleme = I.Kaydet(), dolap = string.Join(",", new List<int>(sahip).ConvertAll(v => v.ToString()).ToArray()) + ";" + giyili,
                kariyer = K.Kaydet(), gorev = G.Kaydet(), cuzdan = C.Kaydet(), antrenman = Bulut.AntrenmanYaz(ant) };
        }
        // Birleşmiş paketi bu telefona uygula (Game/Kayit.BulutEsitle'nin karşılığı).
        public void Uygula(BulutPaket p)
        {
            I.Yukle(p.ilerleme); K.Yukle(p.kariyer); G.Yukle(p.gorev); C.Yukle(p.cuzdan); I.top = C.Bakiye;
            var d = p.dolap.Split(';'); sahip.Clear(); foreach (var s in d[0].Split(',')) { int v; if (int.TryParse(s, out v)) sahip.Add(v); } giyili = d[1];
            ant = Bulut.AntrenmanOku(p.antrenman); zaman = p.zaman;
        }
    }

    static Tel Rastgele(Random r, string cihaz)
    {
        var t = new Tel(cihaz); t.zaman = r.Next(1, 1000000);
        t.I.xp = r.Next(0, 20000); t.I.mac = r.Next(0, 200); t.I.galibiyet = r.Next(0, t.I.mac + 1); t.I.top = r.Next(0, 5000);
        t.I.sonGun = 20261200 + r.Next(1, 31); t.I.hediyeGun = 20261200 + r.Next(1, 31); t.I.hediyeSira = r.Next(0, Ilerleme.HEDIYE.Length);
        for (int i = 0; i < Ilerleme.YETENEK_N; i++) t.I.kademe[i] = r.Next(1, Ilerleme.KADEME_MAX + 1);
        t.K.acik = r.Next(0, Kariyer.T.Length); t.K.turnuva = r.Next(0, t.K.acik + 1); t.K.tur = r.Next(0, Kariyer.TUR_N);
        int kupa = 0; for (int i = 0; i < Kariyer.T.Length; i++) { t.K.kupaT[i] = r.Next(0, 4); t.K.proKupaT[i] = r.Next(0, t.K.kupaT[i] + 1); kupa += t.K.kupaT[i]; t.K.deneme[i] = r.Next(0, Kadro.TURNUVA_BASI); }
        t.K.kupa = kupa;
        for (int i = 0; i < Kariyer.T.Length; i++) t.K.enIyi[i] = r.Next(0, Kariyer.ASAMA.Length);
        for (int i = 0; i < Kadro.N; i++) { t.K.gal[i] = r.Next(0, 9); t.K.yen[i] = r.Next(0, 9); t.K.sonBen[i] = r.Next(-1, 3); t.K.sonO[i] = r.Next(-1, 3); }
        for (int i = 0; i < Gorev.T.Length; i++) { t.G.sayac[i] = r.Next(0, 300); t.G.alinan[i] = r.Next(0, Gorev.KADEME + 1); }
        t.G.enUzunRalli = r.Next(0, 40);
        for (int i = 0; i < 30; i++) if (r.Next(3) == 0) t.sahip.Add(i);
        t.giyili = r.Next(0, 6) + ",6,10,14,18,24";
        if (r.Next(2) == 0) t.ant["karisik"] = r.Next(0, 50); for (int v = 0; v < 9; v++) if (r.Next(2) == 0) t.ant[v.ToString()] = r.Next(0, 50);
        t.K.Yukle(t.K.Kaydet());   // Kariyer'in kendi kuralları (kupa → en iyi aşama vb.) uygulansın: telefondaki gerçek hali
        return t;
    }

    public static int Main()
    {
        // 1. Paket yaz / oku.
        var A0 = Rastgele(new Random(1), "a"); var p0 = A0.Paket(); var p0b = BulutPaket.Oku(p0.Yaz());
        Kontrol("Paket yaz/oku aynı", p0b != null && p0b.Ayni(p0) && p0b.zaman == p0.zaman, p0.Yaz().Length + " karakter");
        Kontrol("Boş, bozuk ya da bilinmeyen sürüm okunmaz", BulutPaket.Oku("") == null && BulutPaket.Oku("çöp") == null && BulutPaket.Oku("v=9\ni=1;0") == null, "");
        var p0c = BulutPaket.Oku(p0.Yaz() + "\nyeni=alan");
        Kontrol("Bilinmeyen satır atlanır (yeni alan eski build'i bozmaz)", p0c != null && p0c.Ayni(p0), "");

        // 1b. Takım ödülleri (2026-12-22, Core/Katalog.cs): dolabın "t=" alanı iki cihazda birleşir (OR), eski iki alanlı dolap aynen kalır.
        string dt = Bulut.DolapBirlestir("1,31;0,6,10,14,18,24;t=5", "2,40;1,6,10,14,18,24;t=2"), d2 = Bulut.DolapBirlestir("1,2;0,6,10,14,18,24", "3;0,6,10,14,18,24");
        Kontrol("Dolap: takım ödülü alanı birleşir, eski biçim değişmez", dt == "1,2,31,40;0,6,10,14,18,24;t=7" && Bulut.DolapTakim(dt) == 7 && d2 == "1,2,3;0,6,10,14,18,24" && Bulut.DolapTakim(d2) == 0 && Bulut.DolapTakim("1;0;t=x") == 0, dt + " | " + d2);

        // 2. Telefon değişimi: yeni telefon boş (kayıt yok, zaman 0), buluttaki eski telefonun kaydı.
        var eski = Rastgele(new Random(2), "eski"); var bulut = eski.Paket();
        var yeni = new Tel("yeni"); var bos = yeni.Paket(); bos.zaman = 0; bos.ilerleme = ""; bos.kariyer = ""; bos.gorev = ""; bos.dolap = ""; bos.antrenman = "";
        var son = Bulut.Birlestir(bos, bulut); yeni.Uygula(son);
        var eskiIl = new Ilerleme(); eskiIl.Yukle(bulut.ilerleme);
        Kontrol("Yeni telefon: ilerleme, kariyer, görev, dolap aynen gelir", son.ilerleme == bulut.ilerleme && son.kariyer == bulut.kariyer && son.gorev == bulut.gorev && son.dolap == bulut.dolap && son.antrenman == bulut.antrenman,
            "xp " + yeni.I.xp + ", seviye " + yeni.I.Seviye);
        Kontrol("Yeni telefon: Top bakiyesi aynen gelir", yeni.I.top == eskiIl.top, yeni.I.top + " Top");
        // Yeni telefon bulut gelmeden önce bir maç oynadıysa: o maç da kalır (XP'de büyüğü, Top'ta toplam).
        var yeni2 = new Tel("yeni2"); yeni2.I.xp = 180; yeni2.I.mac = 1; yeni2.I.top = 90; yeni2.zaman = 5;
        var son2 = Bulut.Birlestir(yeni2.Paket(), bulut); var i2 = new Ilerleme(); i2.Yukle(son2.ilerleme);
        Kontrol("Bulut geç gelirse: yeni telefonda kazanılan Top da kalır", i2.top == eskiIl.top + 90 && i2.xp == Math.Max(180, eskiIl.xp), i2.top + " = " + eskiIl.top + " + 90");

        // 3. İlerleme asla geri gitmez: rastgele çiftler.
        var r = new Random(7); int geri = 0, sira = 0, ikinci = 0; string ilkGeri = "";
        for (int n = 0; n < 2000; n++)
        {
            var a = Rastgele(r, "a"); var b = Rastgele(r, "b"); if (r.Next(4) == 0) b.I.mac = a.I.mac;   // eşit maçta zaman karar verir
            if (b.zaman == a.zaman) b.zaman++;
            var pa = a.Paket(); var pb = b.Paket(); var m = Bulut.Birlestir(pa, pb);
            var x = new Tel("x"); x.Uygula(m);
            string neden = Geride(x, a) ?? Geride(x, b);
            if (neden != null) { geri++; if (ilkGeri.Length == 0) ilkGeri = neden; }
            if (!Bulut.Birlestir(pb, pa).Ayni(m)) sira++;
            if (!Bulut.Birlestir(m, pa).Ayni(m) || !Bulut.Birlestir(m, pb).Ayni(m) || !Bulut.Birlestir(pa, m).Ayni(m)) ikinci++;
        }
        Kontrol("2000 çift: birleşen kayıt hiçbir alanda geride değil", geri == 0, geri == 0 ? "0 geri" : geri + " geri, ilki: " + ilkGeri);
        Kontrol("Birleştirme sıradan bağımsız (a+b = b+a)", sira == 0, sira + " fark");
        Kontrol("İkinci birleştirme değiştirmez (aynı kayıt iki kez sayılmaz)", ikinci == 0, ikinci + " fark");

        // 4. Top cüzdanı: harcanan geri gelmez, iki telefonda kazanılan toplanır.
        var A = new Tel("A"); A.I.top = 1000; A.zaman = 10; var pA = A.Paket();
        var B = new Tel("B"); B.zaman = 1; B.Uygula(Bulut.Birlestir(B.Paket(), pA));
        Kontrol("İlk eşitleme: mevcut bakiye bu telefonun kazancı olur", B.I.top == 1000, B.I.top + " Top");
        A.I.top -= 500; A.zaman = 20; var pA2 = A.Paket();   // A'da 500 Top harcandı
        var eskiB = B.Paket();                               // B'de eski bakiye (1000) duruyor
        var mH = Bulut.Birlestir(eskiB, pA2); var iH = new Ilerleme(); iH.Yukle(mH.ilerleme);
        Kontrol("Bir telefonda harcanan Top öbüründen geri gelmez", iH.top == 500, iH.top + " Top (1000 değil)");
        B.Uygula(mH); B.I.top += 120; A.I.top += 80;         // iki telefon ayrı ayrı kazandı (çevrimdışı)
        var mK = Bulut.Birlestir(A.Paket(), B.Paket()); var iK = new Ilerleme(); iK.Yukle(mK.ilerleme);
        Kontrol("Ayrı ayrı kazanılan Top toplanır", iK.top == 700, iK.top + " = 500 + 120 + 80");
        var mK2 = Bulut.Birlestir(mK, B.Paket()); var iK2 = new Ilerleme(); iK2.Yukle(mK2.ilerleme);
        Kontrol("Aynı telefonun kaydı tekrar gelince Top çoğalmaz", iK2.top == 700, iK2.top + " Top");
        var C0 = new Cuzdan(); C0.Hesapla("x", 300); C0.Hesapla("x", 300);
        Kontrol("Fark yoksa defter değişmez", C0.Bakiye == 300 && C0.Kaydet() == "x:300:0", C0.Kaydet());

        // 5. Seçim alanları öndekinden: daha çok maç oynamış, eşitse daha yeni.
        var O1 = Rastgele(new Random(3), "o1"); var O2 = Rastgele(new Random(4), "o2");
        O1.I.mac = 50; O2.I.mac = 40; O1.zaman = 1; O2.zaman = 999; O1.giyili = "3,6,10,14,18,24"; O2.giyili = "1,6,10,14,18,24";
        O1.K.acik = 3; O1.K.turnuva = 2; O1.K.tur = 1; O2.K.acik = 3; O2.K.turnuva = 1; O2.K.tur = 2;
        O1.K.tempo = -2; O1.K.seri = -1; O2.K.tempo = 3; O2.K.seri = 5;   // 2026-12-28 rakip temposu (Core/Tempo.cs)
        var mO = Bulut.Birlestir(O2.Paket(), O1.Paket()); var kO = new Kariyer(); kO.Yukle(mO.kariyer);
        // 2026-12-26: eski sürüm yalnız altı yuva yazar; aksesuar seçimi ve sahipliği öbür kayıttan kalır, sıra fark etmez.
        string yeniD = "0,90,95;0,6,10,14,18,24,95,101,106,113;b=0,2,8,6,0", eskiD = "0,1;1,6,10,14,18,24";
        Kontrol("Aksesuarlar eski sürümle birleşince kaybolmaz", Bulut.DolapBirlestir(eskiD, yeniD) == "0,1,90,95;1,6,10,14,18,24,95,101,106,113;b=0,2,8,6,0" && Bulut.DolapBirlestir(yeniD, eskiD).Split(';')[1] == "0,6,10,14,18,24,95,101,106,113", Bulut.DolapBirlestir(eskiD, yeniD));
        Kontrol("Daha çok maç oynamış kayıt önde (giyili, turnuva, tur)", mO.dolap.EndsWith(";3,6,10,14,18,24") && kO.turnuva == 2 && kO.tur == 1, "turnuva " + kO.turnuva + ", tur " + kO.tur);
        Kontrol("Rakip temposu öndeki kayıttan gelir", kO.tempo == -2 && kO.seri == -1, "tempo " + kO.tempo + ", seri " + kO.seri);
        O2.I.mac = 50; var mO2 = Bulut.Birlestir(O1.Paket(), O2.Paket()); kO.Yukle(mO2.kariyer);
        Kontrol("Maç eşitse daha yeni yazılan önde", mO2.dolap.EndsWith(";1,6,10,14,18,24") && kO.turnuva == 1 && kO.tur == 2, "turnuva " + kO.turnuva + ", tur " + kO.tur);

        // 6. Görev ikisinde de yoksa boş kalır (Kayit ilk açılıştaki gibi Tohum'lar).
        var g1 = new BulutPaket { gorev = "" }; var g2 = new BulutPaket { gorev = "" };
        Kontrol("Görev iki tarafta da yoksa boş", Bulut.Birlestir(g1, g2).gorev == "", "");

        // İlk adımlar (2026-12-20, Core/IlkAdim.cs): iki telefonda alınan adım geri gitmez, işaretler birleşir, ödül iki kez alınmaz;
        // paketin "l" satırı yaz/oku ile gelir, eski paket (satırsız) okunur.
        {
            string ilIa = "1;3;15", ilIb = "1;5;96"; var ilPa = new BulutPaket { zaman = 5, ilk = ilIa }; var ilPb = new BulutPaket { zaman = 9, ilk = ilIb };
            var ilRr = Bulut.Birlestir(ilPa, ilPb); var ilRr2 = Bulut.Birlestir(ilPb, ilPa); var ilPo = BulutPaket.Oku(ilPa.Yaz());
            var ilEski = BulutPaket.Oku("v=1\nz=3\ni=\nd=\nk=\ng=\nc=\na=");
            Kontrol("İlk adımlar: alınan geri gitmez, işaretler birleşir, sıradan bağımsız", ilRr.ilk == "1;5;111" && ilRr2.ilk == ilRr.ilk && IlkAdim.Birlestir("", ilIa) == ilIa && IlkAdim.Birlestir(ilIa, "bozuk") == ilIa,
                ilRr.ilk + " / " + ilRr2.ilk);
            Kontrol("İlk adımlar: paket satırı gidip gelir, eski paket okunur", ilPo != null && ilPo.ilk == ilIa && ilPo.Ayni(ilPa) && ilEski != null && ilEski.ilk == "", ilPo == null ? "okunmadı" : ilPo.ilk);
        }
        Console.WriteLine(hata == 0 ? "BULUT OK (" + adet + " kontrol)" : "BULUT FAIL " + hata + "/" + adet);
        return hata == 0 ? 0 : 1;
    }

    // x, t'nin herhangi bir ilerleme alanında gerisindeyse nedeni, değilse null.
    static string Geride(Tel x, Tel t)
    {
        if (x.I.xp < t.I.xp) return "xp"; if (x.I.mac < t.I.mac) return "maç"; if (x.I.galibiyet < t.I.galibiyet) return "galibiyet";
        if (x.I.Seviye < t.I.Seviye) return "seviye"; if (x.I.sonGun < t.I.sonGun) return "sonGun"; if (x.I.hediyeGun < t.I.hediyeGun) return "hediyeGun";
        for (int i = 0; i < Ilerleme.YETENEK_N; i++) if (x.I.kademe[i] < t.I.kademe[i]) return "yetenek " + i;
        if (x.K.acik < t.K.acik) return "açık turnuva"; if (x.K.kupa < t.K.kupa) return "kupa";
        for (int i = 0; i < Kariyer.T.Length; i++) { if (x.K.kupaT[i] < t.K.kupaT[i]) return "kupaT " + i; if (x.K.proKupaT[i] < t.K.proKupaT[i]) return "proKupaT " + i; if (x.K.enIyi[i] < t.K.enIyi[i]) return "en iyi aşama " + i; }
        if (x.K.Puan < t.K.Puan) return "sıralama puanı";
        for (int i = 0; i < Kadro.N; i++) { if (x.K.gal[i] < t.K.gal[i]) return "rakip galibiyet " + i; if (x.K.yen[i] < t.K.yen[i]) return "rakip yenilgi " + i; }
        for (int i = 0; i < Gorev.T.Length; i++) { if (x.G.sayac[i] < t.G.sayac[i]) return "görev sayaç " + i; if (x.G.alinan[i] < t.G.alinan[i]) return "görev kademe " + i; }
        if (x.G.enUzunRalli < t.G.enUzunRalli) return "en uzun ralli";
        foreach (var s in t.sahip) if (!x.sahip.Contains(s)) return "parça " + s;
        foreach (var kv in t.ant) { int v; if (!x.ant.TryGetValue(kv.Key, out v) || v < kv.Value) return "antrenman " + kv.Key; }
        return null;
    }
}
