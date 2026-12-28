// Arkadaş maçı testi (2026-12-22, Core/Tarz.cs, Core/ArkadasKod.cs, Core/Arkadas.cs). Unity'siz:
//   mcs -out:/tmp/ts_arkadas.exe tool/unity_test/ArkadasTest.cs unity/TennisSmash/Assets/TennisSmash/Core/*.cs && mono /tmp/ts_arkadas.exe
// Kontroller: kod gidip gelir, mesajın içinde bulunur, bozuk ve kötü niyetli kod sınırda kalır; defter ekleme, yenileme, silme, iCloud
// birleştirmesi; tarz gerçekten taşınır (kesen, sert, drop'çu, hep çapraz oynayan botların rakibi aynı alışkanlığı gösterir); denge:
// her tarz yenilebilir ve yenebilir; maç online kuralıyla hiç yavaşlamaz, durmaz, taraf arası vermez ve biter.
// Bot BotMac'teki Yardımlı botun kısa halidir (aynı zamanlama dağılımı); vuruş payları profile göre değişir.
using System;
using System.Collections.Generic;
using TennisSmash.Core;

public static class ArkadasTest
{
    static int hata, adet;
    static void Kontrol(string ad, bool ok, string olcum) { adet++; if (!ok) hata++; Console.WriteLine((ok ? "PASS  " : "FAIL  ") + ad.PadRight(66) + olcum); }

    // Vuruş payları (Güvenli, Topspin, Sert, Slice, Drop, Lob), yön: −1 hep sola, +1 hep sağa, 0 karışık; çapraz: elin çaprazına.
    class Profil { public string ad; public double[] pay; public bool capraz; public double servisHiz = 1.8; public int servisDis; }
    static readonly Profil Dengeli = new Profil { ad = "Dengeli", pay = new[] { .2, .5, .15, .1, .03, .02 } };
    static readonly Profil[] PR = {
        Dengeli,
        new Profil { ad = "Kesen", pay = new[] { .1, .3, .05, .5, .03, .02 } },
        new Profil { ad = "Sert", pay = new[] { .05, .4, .5, .03, .01, .01 }, servisHiz = 2.6 },
        new Profil { ad = "Dropçu", pay = new[] { .15, .45, .1, .05, .22, .03 } },
        new Profil { ad = "Lobcu", pay = new[] { .3, .3, .05, .05, .02, .28 }, servisHiz = 1.1 },
        new Profil { ad = "Çapraz", pay = new[] { .1, .75, .1, .05, 0, 0 }, capraz = true, servisDis = 1 },
        new Profil { ad = "Güvenli", pay = new[] { .95, .05, 0, 0, 0, 0 }, servisHiz = 1.0 },
    };
    static double Gauss(Random r) { return Math.Sqrt(-2 * Math.Log(1 - r.NextDouble())) * Math.Cos(2 * Math.PI * r.NextDouble()); }

    class Sonuc { public Match M; public bool bitti; public int yavas; public double sn; public int[] rakip = new int[9]; public int rakipCapraz, rakipParalel, rakipDis, rakipT; }
    static SwipeInput Vurus_(Random rng, Profil p, Match M)
    {
        double r = rng.NextDouble(); int t = 0; while (t < 5 && (r -= p.pay[t]) >= 0) t++;
        float dx = (float)(rng.NextDouble() * 266 - 133);
        if (p.capraz) { bool bh = M.gelen.gecerli && M.gelen.bh; dx = (bh ? 1 : -1) * (60 + 60 * (float)rng.NextDouble()); }
        switch (t)
        {
            case 0: return new SwipeInput { tap = true };
            case 2: return new SwipeInput { dx = dx, dy = -146, speed = 2.6f, dist = 200, ms = 80 };
            case 3: return new SwipeInput { dx = dx * .3f, dy = 120, speed = 1.3f, dist = 140, ms = 120 };
            case 4: return new SwipeInput { dx = dx * .2f, dy = -50, speed = .4f, dist = 50, ms = 120 };
            case 5: return new SwipeInput { dx = dx * .3f, dy = -150, speed = .5f, dist = 160, ms = 320, bekle = 150 };
            default: return new SwipeInput { dx = dx, dy = -146, speed = 1.05f + .95f * (float)rng.NextDouble(), dist = 200, ms = 180 };
        }
    }
    static Sonuc Oyna(int seed, Style stil, Profil p, bool online, Kip kip = Kip.Yardimli, int[] yetenek = null)
    {
        var rng = new Random(seed * 7919 + 13);
        var M = new Match(seed, new MatchOptions { kip = kip, zemin = seed % 3 == 0 ? Surface.Toprak : seed % 3 == 1 ? Surface.Sert : Surface.Cim, stil = stil, yetenek = yetenek, skor = Kariyer.Bicim(0, 0), online = online, degisimArasi = !online });
        var S = new Sonuc { M = M }; const float dt = 1f / 60f; bool karar = false, vuracak = false; float zH = 0, sH = 0;
        for (int kare = 0; kare < 60 * 60 * 25 && M.faz != Faz.Bitti; kare++)
        {
            if (M.faz == Faz.Servis && M.Servisci == 0 && M.ServisHazir)
            {
                if (M.atisT < 0f) { M.OnTouchDown(); sH = (float)(Gauss(rng) * .07); }
                else if (M.AtisKalan <= sH) { float dx = (float)(rng.NextDouble() * 213 - 106); if (p.servisDis != 0) dx = (M.skor.ServisSagdan ? -1 : 1) * p.servisDis * (70 + 30 * (float)rng.NextDouble()); M.SwipeServe(new SwipeInput { dx = dx, dy = -160, speed = (float)(p.servisHiz - .5 + rng.NextDouble()), dist = 186 }); }
            }
            if (M.faz == Faz.Ralli && M.sonVuran == 1)
            {
                float k = M.BenKalan; if (!karar && M.gelenTaraf == 0) { karar = true; vuracak = rng.NextDouble() >= .03; zH = .02f + (float)(Gauss(rng) * .06); }
                if (vuracak && (M.HitWindow() || (!float.IsNaN(k) && k <= .3f)) && (float.IsNaN(k) || k <= zH)) { M.SwipeShot(Vurus_(rng, p, M)); vuracak = false; }
            }
            else karar = false;
            M.Update(dt); S.sn += dt; if (M.zamanK != 1f || M.Donma > 0f || M.Degisim) S.yavas++;
            for (int i = 0; i < M.evN; i++)
            {
                var e = M.ev[i]; if (e.taraf != 1) continue;
                if (e.tip == Ev.Vurus) { S.rakip[(int)e.vurus]++; var sim = Court.Simulate(M.b, M.zemin, true); if ((int)e.vurus < TarzOzet.YER && sim.sekti && Math.Abs(sim.x - Court.MID) > .8f) { bool capraz = (sim.x > Court.MID) != M.op.bh; if (capraz) S.rakipCapraz++; else S.rakipParalel++; } }   // rakibin sağı −x: forehand çaprazı kendi soluna, yani +x tarafına düşer
                if (e.tip == Ev.Servis && e.servisK != 1) { var sim = Court.Simulate(M.b, M.zemin, true); bool sg = M.skor.ServisSagdan; float dis = (sg ? 1f : -1f) * (sim.x - Court.MID * (sg ? 1.5f : .5f)); if (dis > 0f) S.rakipDis++; else S.rakipT++; }
            }
        }
        S.bitti = M.faz == Faz.Bitti; return S;
    }

    // Profili n maç oynatıp tarz kodunu çıkarır (gerçek yol: sayaç → özet → metin → özet).
    static ArkadasKod Kodla(Profil p, int n, int[] kademe, int seviye, Kip kip)
    {
        // Tarz sabit rakiplerden öğrenilir (2026-12-28): Kariyer.Rakip'in maç kısaltma payı (Kariyer.Atak) değişince bu ölçüm oynamasın.
        var t = new TarzSayac(); for (int s = 1; s <= n; s++) t.MacEkle(Oyna(900 + s, Kariyer.Guclendir(Kadro.U[Kadro.No(1, s % 3, 0)], Kariyer.T[1].guc + s % 3 * .25f), p, false, kip, kademe).M.TarzTopla());
        var k = new ArkadasKod { kimlik = 77 + n, mac = t.mac, ad = p.ad, seviye = seviye, kip = kip, tarz = t.Ozet() }; Array.Copy(kademe, k.kademe, 5);
        ArkadasKod o; ArkadasKod.Bul("Selam " + k.Yaz() + " hadi", out o); return o;
    }

    public static int Main(string[] arg)
    {
        // ---------- kod ----------
        var r = new Random(5); int tam = 0, bulunan = 0, reddedilen = 0, denenen = 0; string ornek = "";
        for (int i = 0; i < 400; i++)
        {
            var k = new ArkadasKod { kimlik = r.Next(1, 1 << 24), mac = r.Next(0, 5000), seviye = r.Next(1, 31), kip = (Kip)r.Next(3), kisi = r.Next(4096) };
            for (int j = r.Next(1, 14); j > 0; j--) k.ad += ArkadasKod.ABECE[r.Next(ArkadasKod.ABECE.Length)];
            for (int j = 0; j < 5; j++) k.kademe[j] = r.Next(1, 6); for (int j = 0; j < TarzOzet.YER; j++) k.tarz.vurus[j] = r.Next(32);
            for (int e = 0; e < 2; e++) for (int j = 0; j < TarzOzet.SERIT; j++) k.tarz.serit[e, j] = r.Next(32); for (int j = 0; j < 3; j++) k.tarz.servisYon[j] = r.Next(32);
            for (int j = 0; j < 6; j++) { int v; do v = r.Next(Katalog.P.Length); while ((int)Katalog.P[v].kat != j); k.giyili[j] = v; }
            for (int j = 0; j < ArkadasKod.AKS_N; j++) { int v; do v = r.Next(Katalog.P.Length); while ((int)Katalog.P[v].kat != Katalog.AKSESUAR_ILK + j); k.aksesuar[j] = v; }
            k.tarz.acik = r.Next(32); k.tarz.servisGuc = r.Next(32); k.tarz.servisSlice = r.Next(32); k.tarz.file = r.Next(32); k.tarz.hata = r.Next(32);
            string s = k.Yaz(); ornek = s; ArkadasKod o;
            if (ArkadasKod.Bul(s, out o) == ArkadasKod.Sonuc.Tamam && o.Yaz() == s && o.tarz.Ayni(k.tarz) && o.ad == ArkadasKod.Temizle(k.ad) && o.kimlik == k.kimlik && o.kisi == k.kisi && o.seviye == k.seviye) tam++;
            string mesaj = "Ahmet seni Tennis Smash'te maça çağırıyor.\n\n" + s.Substring(0, 20).ToLowerInvariant() + "\n" + s.Substring(20, 15) + " - " + s.Substring(35) + "\nTS iyi";
            if (ArkadasKod.Bul(mesaj, out o) == ArkadasKod.Sonuc.Tamam && o.Yaz() == s) bulunan++;
            var c = s.ToCharArray(); int y = r.Next(3, 3 + ArkadasKod.UZUN); char yeni; do yeni = "0123456789ABCDEFGHJKMNPQRSTVWXYZ"[r.Next(32)]; while (yeni == c[y]); c[y] = yeni; denenen++;
            if (ArkadasKod.Bul(new string(c), out o) == ArkadasKod.Sonuc.Bozuk && o == null) reddedilen++;
        }
        Kontrol("Kod: gidip gelir (400 rastgele oyuncu)", tam == 400, tam + "/400, uzunluk " + ornek.Length);
        Kontrol("Kod: bölünmüş, küçük harfli mesajın içinde bulunur", bulunan == 400, bulunan + "/400");
        // Aksesuar eki (2026-12-26): eski sürümün okuduğu baş kısım aynı; ek yoksa ya da bozuksa kod yine geçer, yuvalar başlangıçta.
        {
            var k = new ArkadasKod { kimlik = 7, ad = "Ada" }; for (int j = 0; j < ArkadasKod.AKS_N; j++) for (int v = 0; v < Katalog.P.Length; v++) if ((int)Katalog.P[v].kat == Katalog.AKSESUAR_ILK + j) k.aksesuar[j] = v;
            string s = k.Yaz(); ArkadasKod o, e, b; bool gel = ArkadasKod.Bul(s, out o) == ArkadasKod.Sonuc.Tamam, eski = ArkadasKod.Bul(s.Substring(0, 3 + ArkadasKod.UZUN) + " merhaba", out e) == ArkadasKod.Sonuc.Tamam; int bozuk = 0;
            for (int y = 3 + ArkadasKod.UZUN; y < s.Length; y++) { var c = s.ToCharArray(); c[y] = c[y] == '7' ? '8' : '7'; if (ArkadasKod.Bul(new string(c), out b) == ArkadasKod.Sonuc.Tamam && b.kimlik == 7) bozuk++; }
            bool ayni = true, bas = true; for (int j = 0; j < ArkadasKod.AKS_N; j++) { ayni &= o.aksesuar[j] == k.aksesuar[j] && o.Giyim()[Katalog.AKSESUAR_ILK + j] == k.aksesuar[j]; bas &= Katalog.P[e.aksesuar[j]].bastan; }
            Kontrol("Kod: aksesuar eki gidip gelir; eksiz ya da bozuk ekli kod da geçer", gel && eski && ayni && bas && bozuk == ArkadasKod.EK, "ek " + ArkadasKod.EK + " harf, uzunluk " + s.Length);
        }
        Kontrol("Kod: tek harfi değişen reddedilir", reddedilen == denenen, reddedilen + "/" + denenen);
        ArkadasKod x; Kontrol("Kod: yok, yarım ve yeni sürüm ayrı söylenir", ArkadasKod.Bul("Tennis Smash oynayalım", out x) == ArkadasKod.Sonuc.Yok && ArkadasKod.Bul(null, out x) == ArkadasKod.Sonuc.Yok && ArkadasKod.Bul(ornek.Substring(0, 40), out x) == ArkadasKod.Sonuc.Bozuk && ArkadasKod.Bul("TS2" + ornek.Substring(3), out x) == ArkadasKod.Sonuc.YeniSurum, "");
        // Sağlaması doğru ama değerleri uçta kod: Yaz her değeri olduğu gibi yazar, okuyan kırpar.
        var kotu = new ArkadasKod { kimlik = 9, ad = "<b>x|;:=\n", seviye = 31, kip = (Kip)3 }; for (int j = 0; j < 5; j++) kotu.kademe[j] = 7; for (int j = 0; j < 6; j++) kotu.giyili[j] = 255; for (int j = 0; j < TarzOzet.YER; j++) kotu.tarz.vurus[j] = 0; kotu.tarz.hata = 0; kotu.tarz.servisGuc = 31; kotu.tarz.vurus[2] = 31; kotu.tarz.file = 31;
        ArkadasKod.Bul(kotu.Yaz(), out x); var ks = x.Stil(); bool gy = true; for (int j = 0; j < 6; j++) gy &= (int)Katalog.P[x.giyili[j]].kat == j;
        Kontrol("Kod: uç değer kırpılır, ad temizlenir, bilinmeyen parça başlangıca döner", x.seviye <= 30 && (int)x.kip <= 2 && x.kademe[0] <= 5 && gy && x.ad == "bx" && ks.hata >= Tarz.HATA_ALT && ks.hiz <= Tarz.HIZ_UST && ks.hucum <= Tarz.HUCUM_UST && ks.servis <= Tarz.SERVIS_UST, "ad '" + x.ad + "', hata " + ks.hata + ", hız " + ks.hiz);

        // ---------- defter ----------
        var D = new ArkadasDefter { kimlik = 500, ad = "Yasin" }; Arkadas a;
        var k1 = new ArkadasKod { kimlik = 1, mac = 5, ad = "Ali" }; var k1b = new ArkadasKod { kimlik = 1, mac = 9, ad = "Ali" }; var ben = new ArkadasKod { kimlik = 500, mac = 3, ad = "Yasin" };
        bool e1 = D.Ekle(k1.Yaz(), out a) == ArkadasDefter.EkleSonuc.Eklendi; ArkadasDefter.MacYaz(a, true, 2, 1); ArkadasDefter.MacYaz(a, false, 0, 2);
        bool e2 = D.Ekle(k1b.Yaz(), out a) == ArkadasDefter.EkleSonuc.Yenilendi && a.gal == 1 && a.kod.mac == 9, e3 = D.Ekle(k1.Yaz(), out a) == ArkadasDefter.EkleSonuc.Eski && a.kod.mac == 9, e4 = D.Ekle(ben.Yaz(), out a) == ArkadasDefter.EkleSonuc.Kendin, e5 = D.Ekle(k1b.Yaz(), out a) == ArkadasDefter.EkleSonuc.Ayni && D.liste.Count == 1;
        Kontrol("Defter: ekle, yenile, eski, aynı, kendin", e1 && e2 && e3 && e4 && e5, e1 + " " + e2 + " " + e3 + " " + e4 + " " + e5);
        D.tarz.vurus[1] = 12.3f; D.tarz.mac = 4; var D2 = new ArkadasDefter(); D2.Yukle(D.Kaydet());
        Kontrol("Defter: kayıt gidip gelir, bozuk kayıt düşürmez", D2.Kaydet() == D.Kaydet() && !new ArkadasDefter().Yukle("bozuk") && new ArkadasDefter().Yukle("1;x;;,,;a|b:c"), D.Kaydet().Length + " harf");
        // İki telefon: birinde silindi, öbüründe maç oynandı ve yeni arkadaş eklendi.
        D.Sil(D.Bul(1)); ArkadasDefter.MacYaz(D2.Bul(1), true, 2, 0); D2.Ekle(new ArkadasKod { kimlik = 2, ad = "Ece" }.Yaz(), out a); string b1 = ArkadasDefter.Birlestir(D.Kaydet(), D2.Kaydet()), b2 = ArkadasDefter.Birlestir(D2.Kaydet(), D.Kaydet());
        var B = new ArkadasDefter(); B.Yukle(b1); var B2 = new ArkadasDefter(); B2.Yukle(b2);
        Kontrol("Defter: iCloud birleşimi geri gitmez, silinen dirilmez, sıradan bağımsız", B.Bul(1).gal == 2 && B.Bul(1).yen == 1 && B.Bul(1).silindi && B.Bul(2) != null && B.kimlik == 500 && B2.Bul(1).silindi && B2.Bul(1).gal == 2 && ArkadasDefter.Birlestir(b1, b1) == b1 && ArkadasDefter.Birlestir("", b1) == b1 && ArkadasDefter.Birlestir(b1, "") == b1, "");
        Kontrol("Defter: silinen kod yeniden eklenince aradaki skor geri gelir", B.Ekle(k1b.Yaz(), out a) == ArkadasDefter.EkleSonuc.Eklendi && a.gal == 2 && B.Gorunen().Count == 2, "");
        for (int i = 0; i < 30; i++) B.Ekle(new ArkadasKod { kimlik = 100 + i, ad = "A" }.Yaz(), out a); Kontrol("Defter: liste sınırı", B.Gorunen().Count == ArkadasDefter.MAX && B.Ekle(new ArkadasKod { kimlik = 999 }.Yaz(), out a) == ArkadasDefter.EkleSonuc.Dolu, B.Gorunen().Count + "");
        var pk = new BulutPaket { zaman = 1, arkadas = b1 }; var po = BulutPaket.Oku(pk.Yaz()); Kontrol("iCloud paketi arkadaş satırını taşır, eski paket okunur", po != null && po.arkadas == b1 && BulutPaket.Oku("v=1\nz=5\ni=") != null, "");

        // ---------- tarz taşınır mı, denge ----------
        // 2026-12-28: tarz 5 yerine 20 maçtan özetlenir, sınırlar aynı. Özetin kendisi 5 maçta oynaktı: çapraz farkı aynı kuralla +.07 ile +.16 arası çıkıyor,
        // maç sayısını (N) büyütmek bunu düzeltmiyordu; 20 maçta beş ayrı dalda +.14 ile +.18.
        if (arg.Length > 1) { for (int t = 0; t < 7; t += 2) for (int tur = 0; tur < 3; tur++) { int w = 0, w2 = 0, m = int.Parse(arg[0]); for (int s = 0; s < m; s++) { if (Oyna(100 + s, Kariyer.Rakip(t, tur), Dengeli, true).M.skor.MacKazanan == 0) w++; if (Oyna(100 + s, Kariyer.Rakip(t, tur), Dengeli, false).M.skor.MacKazanan == 0) w2++; } Console.WriteLine("      kariyer " + t + "/" + tur + " online " + w + "/" + m + ", normal " + w2 + "/" + m); } }
        int N = arg.Length > 0 ? int.Parse(arg[0]) : 24; int[] bir = { 1, 1, 1, 1, 1 }, bes = { 4, 4, 4, 4, 4 };
        var kodlar = new ArkadasKod[PR.Length]; var ols = new Sonuc[PR.Length][];
        for (int p = 0; p < PR.Length; p++) { kodlar[p] = Kodla(PR[p], 20, bir, 5, Kip.Yardimli); ols[p] = new Sonuc[N]; for (int s = 0; s < N; s++) ols[p][s] = Oyna(100 + s, kodlar[p].Stil(), Dengeli, true); }
        Func<int, Vurus, double> pay = (p, v) => { double n = 0, t = 0; foreach (var o in ols[p]) { n += o.rakip[(int)v]; for (int i = 0; i < TarzOzet.YER; i++) t += o.rakip[i]; } return n / Math.Max(1, t); };
        for (int p = 0; p < PR.Length; p++)
        {
            int kaz = 0, dis = 0, te = 0, cp = 0, pr = 0, bit = 0, yav = 0; double sn = 0; foreach (var o in ols[p]) { if (o.bitti) bit++; if (o.M.skor.MacKazanan == 0) kaz++; dis += o.rakipDis; te += o.rakipT; cp += o.rakipCapraz; pr += o.rakipParalel; yav += o.yavas; sn += o.sn; }
            var st = kodlar[p].Stil();
            Console.WriteLine("      " + PR[p].ad.PadRight(9) + " bot " + kaz + "/" + N + " kazandı, " + (sn / N / 60).ToString("0.0") + " dk; rakip güvenli %" + (100 * pay(p, Vurus.Guvenli)).ToString("0") + " topspin %" + (100 * pay(p, Vurus.Topspin)).ToString("0") + " sert %" + (100 * pay(p, Vurus.Sert)).ToString("0") + " slice %" + (100 * pay(p, Vurus.Slice)).ToString("0") + " drop %" + (100 * pay(p, Vurus.Kisa)).ToString("0") + " lob %" + (100 * pay(p, Vurus.Lob)).ToString("0") + "; çapraz %" + (100 * cp / Math.Max(1, cp + pr)) + ", servis dışa %" + (100 * dis / Math.Max(1, dis + te)) + " | hız " + st.hiz.ToString("0.00") + " hata " + st.hata.ToString("0.00") + " hücum " + st.hucum.ToString("0.00") + " servis " + st.servis.ToString("0.00"));
            Kontrol(PR[p].ad + ": maçlar biter, oyun hiç durmaz; yenilir ve yener", bit == N && yav == 0 && kaz >= N * .25 && kaz <= N * .85, kaz + "/" + N + ", yavaş kare " + yav);
        }
        Kontrol("Tarz taşınır: kesen, sert, drop'çu ve lobcu kendini belli eder", pay(1, Vurus.Slice) > pay(0, Vurus.Slice) + .15 && pay(2, Vurus.Sert) > pay(0, Vurus.Sert) + .08 && pay(3, Vurus.Kisa) > pay(0, Vurus.Kisa) + .05 && pay(4, Vurus.Lob) > pay(0, Vurus.Lob) + .05, "slice +" + (pay(1, Vurus.Slice) - pay(0, Vurus.Slice)).ToString("0.00") + ", sert +" + (pay(2, Vurus.Sert) - pay(0, Vurus.Sert)).ToString("0.00") + ", drop +" + (pay(3, Vurus.Kisa) - pay(0, Vurus.Kisa)).ToString("0.00") + ", lob +" + (pay(4, Vurus.Lob) - pay(0, Vurus.Lob)).ToString("0.00"));
        double c0 = 0, c1 = 0, d0 = 0, d1 = 0; foreach (var o in ols[0]) { c0 += o.rakipCapraz; c1 += o.rakipParalel; d0 += o.rakipDis; d1 += o.rakipT; } double q0 = c0 / (c0 + c1), s0 = d0 / (d0 + d1); c0 = c1 = d0 = d1 = 0; foreach (var o in ols[5]) { c0 += o.rakipCapraz; c1 += o.rakipParalel; d0 += o.rakipDis; d1 += o.rakipT; }
        Kontrol("Tarz taşınır: hep çapraz ve dışa servis atan arkadaş öyle oynar", c0 / (c0 + c1) > q0 + .1 && d0 / (d0 + d1) > s0 + .1, "çapraz " + q0.ToString("0.00") + " → " + (c0 / (c0 + c1)).ToString("0.00") + ", dışa " + s0.ToString("0.00") + " → " + (d0 / (d0 + d1)).ToString("0.00"));
        // Gelişmiş arkadaş: yetenekleri 4. kademe, 20. seviye, Pro. Yeni oyuncuyu zorlar ama yenilmez değildir.
        var gk = Kodla(Dengeli, 5, bes, 20, Kip.Pro); int gz = 0, gg = 0, N2 = N * 5;   // 2026-12-28: örnek 24 → 120 maç, sınırlar aynı. 24 maçta sonuç, dengeye dokunmayan bir kare kaymasıyla 9 ile 16 arası oynuyordu (480 maçta 186 ve 198)
        for (int s = 0; s < N2; s++) { if (Oyna(300 + s, gk.Stil(), Dengeli, true).M.skor.MacKazanan == 0) gz++; if (Oyna(300 + s, gk.Stil(), Dengeli, true, Kip.Yardimli, bes).M.skor.MacKazanan == 0) gg++; }
        Kontrol("Güçlü arkadaş zorlar, yenilmez değil; eşit yetenekle dengeli", gz >= N2 * .1 && gz <= N2 * .7 && gg >= N2 * .25 && gg <= N2 * .85 && gg >= gz, "yeni oyuncu " + gz + "/" + N2 + ", gelişmiş oyuncu " + gg + "/" + N2);
        // Aynı tohum aynı maç (sayı klibi arkadaş maçında da çalışır) ve tarz alanı kişilikli rakibi değiştirmez.
        var t1 = Oyna(41, kodlar[1].Stil(), Dengeli, true); var t2 = Oyna(41, kodlar[1].Stil(), Dengeli, true); Kontrol("Aynı tohum aynı maç", t1.sn == t2.sn && t1.M.kazanan[0] == t2.M.kazanan[0], t1.sn.ToString("0.0") + " sn");
        Console.WriteLine((hata == 0 ? "Arkadaş testi: tamam (" : "Arkadaş testi: " + hata + " hata (") + adet + " kontrol)"); return hata == 0 ? 0 : 1;
    }
}
