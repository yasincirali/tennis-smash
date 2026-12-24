// Canlı maç testi (2026-12-23, Core/Canli.cs, Match.Canli.cs, CanliOturum.cs). Unity'siz:
//   mcs -out:/tmp/ts_canli.exe tool/unity_test/CanliTest.cs unity/TennisSmash/Assets/TennisSmash/Core/*.cs && mono /tmp/ts_canli.exe
// İki sahte telefon (her birinin kendi saati, kare süresi ve botu) sahte bir ağ üstünde maç oynar. Ağ: tek yön gecikme, dalgalanma
// (üstel kuyruk), paket kaybı, sıra bozulması, kesinti. Ölçülen: iki telefonda aynı sayı dizisi ve skor; gelen topun tam hızda
// başlaması; arkadaşın vuruşunda topun çizimdeki sıçraması; yanıtın geç kalma oranı; kopma, arka plan, rövanş, eski sürüm, bozuk paket.
using System;
using System.Collections.Generic;
using System.Linq;
using TennisSmash.Core;

public static class CanliTest
{
    static int hata, adet;
    static void Kontrol(string ad, bool ok, string olcum = "") { adet++; if (!ok) hata++; Console.WriteLine((ok ? "PASS  " : "FAIL  ") + ad.PadRight(62) + olcum); }
    static double Gauss(Random r) { double u = 1.0 - r.NextDouble(), v = r.NextDouble(); return Math.Sqrt(-2.0 * Math.Log(u)) * Math.Cos(2.0 * Math.PI * v); }

    class Ag
    {
        public double yon = .03, dalga = 0, kayip = 0; public double kesBas = -1, kesSon = -1; public Random r; public long bayt; public int paket;
        readonly List<KeyValuePair<double, byte[]>>[] yol = { new List<KeyValuePair<double, byte[]>>(), new List<KeyValuePair<double, byte[]>>() };
        public bool Kesik(double t) { return t >= kesBas && t < kesSon; }
        public void Yolla(int kime, byte[] d, double t)
        {
            bayt += d.Length; paket++; if (d.Length > Canli.PAKET_MAX) throw new Exception("paket büyük " + d.Length);
            if (Kesik(t) || r.NextDouble() < kayip) return;
            double g = yon + (dalga > 0 ? -Math.Log(1 - r.NextDouble()) * dalga : 0); yol[kime].Add(new KeyValuePair<double, byte[]>(t + g, d));
        }
        public IEnumerable<byte[]> Al(int kim, double t)
        { var l = yol[kim]; var v = l.Where(p => p.Key <= t).OrderBy(p => p.Key).ToList(); foreach (var p in v) l.Remove(p); return v.Select(p => p.Value).ToList(); }
    }

    class Telefon
    {
        public CanliOturum ot; public Match M; public int no, macNo = -1; public double saatFark, kare, sonraki, arkaSon = -1, arkaBas; public Random r; public Ag ag;
        public readonly List<int> sayilar = new List<int>(); public readonly List<float> sicrama = new List<float>(), kalanlar = new List<float>(), kararBekle = new List<float>(), oyuncuFark = new List<float>(), nefesFark = new List<float>();
        public int gecYanit, yanit, tekrar, yavas; public double hizFazla; public bool bosDur, kayitli; int uz0; float topOlu; bool karar, vuracak; float zHedef, sHedef; public List<long> iz = new List<long>();
        public bool servisAtma;

        public void Adim(double t)
        {
            foreach (var p in ag.Al(no, t)) if (t >= arkaSon || arkaSon < 0) ot.PaketAl(p, t + saatFark);
            if (arkaSon >= 0) { if (t < arkaSon) return; ot.Arkaplan(false, t + saatFark, (float)(arkaSon - arkaBas)); arkaSon = -1; }
            ot.Kare(t + saatFark, M);
            if (ot.Basladi && ot.MacNo != macNo && ot.Durum == CanliDurum.Oynuyor)
            {
                macNo = ot.MacNo; M = new Match(100 + no, ot.MacAyar(new Style { ad = "Arkadaş" }, new[] { Surface.Toprak, Surface.Sert, Surface.Cim }[ot.Zemin])); if (kayitli) M.KaydiBaslat(); sayilar.Clear(); uz0 = 0;
            }
            if (M == null) return;
            if (!bosDur) Bot();
            float oncekiKalan = M.faz == Faz.Ralli && M.sonVuran == 0 && M.gelen.gecerli ? M.gelen.t - M.t : float.NaN; int sv0 = M.sonVuran; bool ral = M.faz == Faz.Ralli;
            float dt = (float)Math.Min(.05, kare * (1 + .15 * Gauss(r) * .3)); float ogx = M.gbx, ogy = M.gby, ogz = M.gbz; M.Update(dt);
            if (ral && M.faz == Faz.Ralli && M.topCanli) { double yol = Math.Sqrt(Math.Pow(M.gbx - ogx, 2) + Math.Pow(M.gby - ogy, 2) + Math.Pow(M.gbz - ogz, 2)); hizFazla = Math.Max(hizFazla, yol / dt); }
            if (M.zamanK != 1f || M.Donma > 0f) yavas++;
            if (kayitli) iz.Add(Iz(M));
            for (int i = 0; i < M.evN; i++)
            {
                if (M.ev[i].tip == Ev.Sayi) sayilar.Add(M.ev[i].taraf);
            }
            if (M.sonNeden == Match.TEKRAR_YAZI && M.faz == Faz.Ara && M.araT > Match.HATA_SURE - dt * 1.5f) tekrar++;
            if (M.uzakVurus > uz0)
            {
                uz0 = M.uzakVurus; nefesFark.Add(Math.Abs(M.sonNefesFark)); if (!M.servis) { sicrama.Add(M.sonSicrama); yanit++; if (!float.IsNaN(oncekiKalan) && oncekiKalan < -.02f) gecYanit++; } if (M.UcusOran != 1f) yavas++;
                if (!float.IsNaN(M.BenKalan)) kalanlar.Add(M.BenKalan);
            }
            // benim topum yerde iki kez sekti ya da fileye takıldı, karar henüz gelmedi: bekleyiş
            if (M.faz == Faz.Ralli && M.sonVuran == 0 && M.sekme >= 2) topOlu += dt; else { if (topOlu > 0) kararBekle.Add(topOlu); topOlu = 0; }
            ot.Sonra(t + saatFark, M);
        }

        void Bot()
        {
            if (M.faz == Faz.Servis && M.Servisci == 0 && M.ServisHazir && !servisAtma)
            {
                if (M.atisT < 0f) { M.OnTouchDown(); sHedef = (float)(Gauss(r) * .07); }
                else if (M.AtisKalan <= sHedef) M.SwipeShot(new SwipeInput { dx = (float)(r.NextDouble() * 213 - 106), dy = -160, speed = .95f + (float)r.NextDouble() * 1.75f, dist = 186 });
            }
            if (M.faz == Faz.Ralli && M.sonVuran == 1)
            {
                float k = M.BenKalan; if (!karar && M.gelenTaraf == 0) { karar = true; vuracak = r.NextDouble() >= .06; zHedef = .02f + (float)(Gauss(r) * .06); }
                if (vuracak && (M.HitWindow() || (!float.IsNaN(k) && k <= .3f)) && (float.IsNaN(k) || k <= zHedef))
                { double u = r.NextDouble(); M.SwipeShot(new SwipeInput { dx = (float)(r.NextDouble() * 266 - 133), dy = u < .12 ? 120 : -146, speed = 1.05f + (float)r.NextDouble() * 1.5f, dist = 200, ms = 180 }); vuracak = false; }
            }
            else karar = false;
        }
    }
    static long Iz(Match M) { unchecked { long h = 17; Action<float> f = v => { h = h * 31 + BitConverter.ToInt32(BitConverter.GetBytes(v), 0); }; f(M.b.x); f(M.b.y); f(M.b.z); f(M.gbx); f(M.gby); f(M.op.gx); f(M.me.x); f(M.t); h = h * 31 + (int)M.faz * 7 + M.ralli; h = h * 31 + M.skor.PuanHam(0) * 9 + M.skor.PuanHam(1); return h; } }

    static ArkadasKod Kod(int kim, Kip kip, params int[] kad) { var k = new ArkadasKod { kimlik = kim, ad = "Oyuncu" + kim, mac = 3, kip = kip, tarz = new TarzSayac().Ozet() }; for (int i = 0; i < kad.Length; i++) k.kademe[i] = kad[i]; return k; }

    class Mac
    {
        public Telefon[] T = new Telefon[2]; public Ag ag; public double t;
        public Mac(int tohum, double yon, double dalga, double kayip, double fps0 = 60, double fps1 = 60, Kip k0 = Kip.Yardimli, Kip k1 = Kip.Yardimli, bool kayit = false)
        {
            ag = new Ag { yon = yon, dalga = dalga, kayip = kayip, r = new Random(tohum * 31 + 5) }; var r = new Random(tohum);
            for (int i = 0; i < 2; i++)
            {
                int kim = i; var tl = new Telefon { no = i, ag = ag, r = new Random(tohum * 77 + i), kare = 1.0 / (i == 0 ? fps0 : fps1), saatFark = 1000 * i + 3.7, kayitli = kayit }; T[i] = tl; tl.sonraki = i * .004;
                tl.ot = new CanliOturum(Kod(10 + i, i == 0 ? k0 : k1, i == 0 ? new[] { 3, 1, 2, 1, 4 } : new[] { 1, 2, 5, 1, 1 }), r.Next(), i, i == 0, d => ag.Yolla(1 - kim, d, t));
            }
        }
        public void Kos(double sn, Func<bool> dur)
        {
            double son = t + sn;
            while (t < son && !dur()) { var a = T[0].sonraki <= T[1].sonraki ? T[0] : T[1]; t = a.sonraki; a.Adim(t); a.sonraki += a.kare; }
        }
        public bool Bitti { get { return T[0].ot.Durum >= CanliDurum.Bitti && T[1].ot.Durum >= CanliDurum.Bitti; } }
        public bool Ayni { get { var a = T[0].sayilar; var b = T[1].sayilar; if (a.Count != b.Count) return false; for (int i = 0; i < a.Count; i++) if (a[i] != 1 - b[i]) return false; return true; } }
    }
    static float Yuzde(List<float> l, double p) { if (l.Count == 0) return 0; var s = l.OrderBy(x => x).ToList(); return s[Math.Min(s.Count - 1, (int)(s.Count * p))]; }

    static void Kosul(string ad, int n, double yon, double dalga, double kayip, double fps0, double fps1, float sicramaMax)
    {
        double hizF = 0; int bitti = 0, ayni = 0, uyumsuz = 0, kaz0 = 0, yavas = 0, gec = 0, yanit = 0; var s = new List<float>(); var kal = new List<float>(); var bek = new List<float>(); var nf = new List<float>(); double sure = 0, bps = 0; double rtt = 0; float gecik = 0;
        for (int i = 0; i < n; i++)
        {
            var m = new Mac(i + 1, yon, dalga, kayip, fps0, fps1); m.Kos(900, () => m.Bitti);
            if (m.T[0].ot.Durum == CanliDurum.Bitti && m.T[1].ot.Durum == CanliDurum.Bitti) bitti++; if (m.Ayni) ayni++; if (m.T.Any(x => x.M == null || x.M.Uyumsuz)) uyumsuz++;
            if (m.T[0].M.skor.MacKazanan == 0) kaz0++; foreach (var x in m.T) { hizF = Math.Max(hizF, x.hizFazla); yavas += x.yavas; gec += x.gecYanit; yanit += x.yanit; s.AddRange(x.sicrama); kal.AddRange(x.kalanlar); bek.AddRange(x.kararBekle); nf.AddRange(x.nefesFark); }
            sure += m.t; bps += m.ag.bayt / m.t / 2; rtt += m.T[0].ot.kanal.Rtt; gecik += m.T[0].ot.kanal.Gecikme;
        }
        Console.WriteLine("      " + ad + ": maç " + (sure / n).ToString("0") + " sn, ölçülen rtt " + (rtt / n * 1000).ToString("0") + " ms, uçuşa eklenen " + (gecik / n * 1000).ToString("0") + " ms, " + (bps / n / 1000).ToString("0.0") + " kB/sn; sıçrama ortanca " + Yuzde(s, .5).ToString("0.00") + " m, %90 " + Yuzde(s, .9).ToString("0.00") + " m; geç yanıt %" + (100.0 * gec / Math.Max(1, yanit)).ToString("0") + "; karar bekleme %90 " + Yuzde(bek, .9).ToString("0.00") + " sn; gelen topta temasa kalan ortanca " + Yuzde(kal, .5).ToString("0.00") + " sn; ilk telefon " + kaz0 + "/" + n);
        Kontrol(ad + ": " + n + " maç biter, sayılar iki telefonda aynı", bitti == n && ayni == n && uyumsuz == 0, bitti + " bitti, " + ayni + " aynı, " + uyumsuz + " uyumsuz");
        // Nefes (2026-12-24): arkadaşın nefesi yerelde öngörülür, vuruşunda gerçeği gelir; fark küçükse gösterge zıplamaz.
        Kontrol(ad + ": arkadaşın nefesi iki telefonda aynı", Yuzde(nf, .9) <= .06, "öngörü farkı ortanca " + Yuzde(nf, .5).ToString("0.000") + ", %90 " + Yuzde(nf, .9).ToString("0.000") + ", en çok " + Yuzde(nf, 1).ToString("0.000"));
        Kontrol(ad + ": çizilen top ışınlanmaz", hizF < 130, "en hızlı " + hizF.ToString("0") + " m/sn");   // en hızlı servis ~58 m/sn; 60 kare/sn'de 130 m/sn = 2,2 m
        Kontrol(ad + ": saat ve gelen top hiç yavaşlamaz", yavas == 0, yavas + " kare");
        Kontrol(ad + ": arkadaşın vuruşunda top sıçramaz", Yuzde(s, .9) <= sicramaMax, "%90 " + Yuzde(s, .9).ToString("0.00") + " m ≤ " + sicramaMax);
    }

    static void Durumlar()
    {
        // Ortak ayar iki telefonda aynı: kort, zorluk, yetenek; ilk servis zıt (biri ben, öteki o)
        bool ok = true; int ilk0 = 0, N = 200;
        for (int i = 0; i < N; i++)
        {
            var m = new Mac(1000 + i, .02, 0, 0, 60, 60, (Kip)(i % 3), (Kip)(i / 3 % 3)); m.Kos(5, () => m.T[0].ot.Basladi && m.T[1].ot.Basladi && m.T[0].M != null && m.T[1].M != null); var a = m.T[0].ot; var b = m.T[1].ot;
            ok &= a.Basladi && b.Basladi && a.Zemin == b.Zemin && a.Zemin == 0 && a.Kip == b.Kip && a.IlkServis == 1 - b.IlkServis && a.kademe.SequenceEqual(b.kademe) && a.kademe.SequenceEqual(new[] { 3, 2, 5, 1, 4 }) && a.O.ad == "Oyuncu11" && b.O.ad == "Oyuncu10"; ilk0 += a.IlkServis == 0 ? 1 : 0;
        }
        Kontrol("Tanışma: kort, zorluk, yetenek aynı; ilk servis tek kişide", ok && ilk0 > N * .35 && ilk0 < N * .65, "ilk servis kuranda " + ilk0 + "/" + N);

        // Kısa kesinti: maçın ortasında 6 sn hiç paket geçmez, maç kaldığı yerden sürer
        int iyi = 0; for (int i = 0; i < 10; i++) { var m = new Mac(300 + i, .04, .005, .02); m.ag.kesBas = 12 + i * 1.3; m.ag.kesSon = m.ag.kesBas + 6; m.Kos(900, () => m.Bitti); if (m.T.All(x => x.ot.Durum == CanliDurum.Bitti) && m.Ayni && !m.T.Any(x => x.M.Uyumsuz)) iyi++; }
        Kontrol("6 sn kesinti: maç kaldığı sayıdan sürer", iyi == 10, iyi + "/10");
        // Uzun kesinti: iki telefon da maçı yarım bitirir
        { var m = new Mac(41, .04, .005, .02); m.ag.kesBas = 20; m.ag.kesSon = 1e9; m.Kos(60, () => m.T.All(x => x.ot.Durum == CanliDurum.Koptu)); Kontrol("Kopan bağlantı: iki telefon da " + CanliOturum.KOPMA + " sn sonra bitirir", m.T.All(x => x.ot.Durum == CanliDurum.Koptu) && m.t < 20 + CanliOturum.KOPMA + 1.5, "t " + m.t.ToString("0.0")); }
        // Yok göstergesi: kesintide SESSIZ sn sonra yanar, dönünce söner
        { var m = new Mac(42, .04, 0, 0); m.ag.kesBas = 10; m.ag.kesSon = 14; m.Kos(12, () => false); bool y = m.T.All(x => x.ot.KarsiYok); m.Kos(3, () => false); Kontrol("Zayıf bağlantı göstergesi yanar ve söner", y && m.T.All(x => !x.ot.KarsiYok)); }

        // Arka plan: top bana gelirken 5 sn çıkan oyuncu dönünce sayı tekrar; servis o yokken atılmaz
        int tk = 0, tamam = 0, servisYok = 0;
        for (int i = 0; i < 12; i++)
        {
            var m = new Mac(500 + i, .04, .004, .01); var k = m.T[i % 2]; var o = m.T[1 - i % 2]; m.Kos(8 + i, () => false); m.Kos(30, () => k.M != null && k.M.faz == Faz.Ralli && k.M.sonVuran == 1 && k.M.ralli >= 1);
            int s0 = k.sayilar.Count; k.ot.Arkaplan(true, m.t + k.saatFark, 0); k.arkaBas = m.t; k.arkaSon = m.t + 5; double t0 = m.t; int vur0 = o.M.uzakVurus; m.Kos(4.5, () => false); if (o.ot.KarsiYok && o.sayilar.Count - s0 <= 1) servisYok++;
            m.Kos(3, () => false); if (k.tekrar > 0 && o.tekrar > 0) tk++; m.Kos(900, () => m.Bitti); if (m.T.All(x => x.ot.Durum == CanliDurum.Bitti) && m.Ayni && !m.T.Any(x => x.M.Uyumsuz)) tamam++;
        }
        Kontrol("Arka plan 5 sn: iki telefonda sayı tekrar, maç tamamlanır", tk == 12 && tamam == 12 && servisYok == 12, "tekrar " + tk + "/12, tamam " + tamam + "/12, oyun beklemede " + servisYok + "/12");
        { var m = new Mac(43, .04, 0, 0); m.Kos(10, () => false); m.T[0].ot.Arkaplan(true, m.t + m.T[0].saatFark, 0); m.T[0].arkaBas = m.t; m.T[0].arkaSon = 1e9; m.Kos(40, () => m.T[1].ot.Durum == CanliDurum.Koptu); Kontrol("Dönmeyen arkadaş: bekleyen " + CanliOturum.KOPMA + " sn sonra çıkar", m.T[1].ot.Durum == CanliDurum.Koptu && m.t < 10 + CanliOturum.KOPMA + 1.5, "t " + m.t.ToString("0.0")); }

        // Ayrılma iletisi hemen ulaşır (kayıpta da)
        int ay = 0; for (int i = 0; i < 20; i++) { var m = new Mac(700 + i, .05, .01, .1); m.Kos(10, () => false); m.T[0].ot.Ayril(m.t + m.T[0].saatFark); m.Kos(1, () => m.T[1].ot.Durum == CanliDurum.Ayrildi); if (m.T[1].ot.Durum == CanliDurum.Ayrildi) ay++; }
        Kontrol("Ayrılan oyuncu 1 sn içinde öbür telefonda görünür", ay == 20, ay + "/20");

        // Rövanş: ikisi de isteyince yeni maç, ilk servis öbüründe; biri isteyince başlamaz
        { int rv = 0; bool tek = true; for (int i = 0; i < 6; i++) { var m = new Mac(800 + i, .06, .01, .05); m.Kos(900, () => m.Bitti); int s0 = m.T[0].M.o.ilkServis; m.T[0].ot.Rovans(); m.Kos(2, () => false); tek &= m.T[0].macNo == 0 && m.T[1].macNo == 0 && m.T[1].ot.ORovans; m.T[1].ot.Rovans(); m.Kos(3, () => m.T.All(x => x.macNo == 1)); m.Kos(900, () => m.Bitti); if (m.T.All(x => x.macNo == 1 && x.ot.Durum == CanliDurum.Bitti && !x.M.Uyumsuz) && m.Ayni && m.T[0].M.o.ilkServis == 1 - s0 && m.T[1].M.o.ilkServis == s0) rv++; }
          Kontrol("Rövanş: iki istekle başlar, ilk servis değişir", rv == 6 && tek, rv + "/6"); }

        // Servis saati: servisi hiç atmayan oyuncu maçı durduramaz
        { var m = new Mac(44, .04, 0, 0); m.T[0].servisAtma = true; m.Kos(900, () => m.Bitti); Kontrol("Servisi atmayan oyuncuda servis kendiliğinden atılır", m.T.All(x => x.ot.Durum == CanliDurum.Bitti) && m.Ayni, "maç " + m.t.ToString("0") + " sn"); }

        // Sürüm: başlıktaki protokol farklıysa iki taraf da kimin eski olduğunu bilir
        { var m = new Mac(45, .04, 0, 0); var y = m.T[0].ot; byte[] p = null; var kn = new CanliKanal(d => p = d); kn.HemenYolla(1); p[2] = (byte)(Canli.PROTOKOL + 1); y.PaketAl(p, 1); y.Kare(1, null); var e = new Mac(46, .04, 0, 0).T[0].ot; p[2] = 0; e.PaketAl(p, 1); e.Kare(1, null);
          Kontrol("Eski sürüm: yeni ve eski taraf ayırt edilir", y.Durum == CanliDurum.SurumEski && e.Durum == CanliDurum.SurumYeni, y.Durum + " / " + e.Durum); }

        // Bozuk ve yabancı paketler: hiçbiri istisna atmaz, maçı bozmaz
        { var r = new Random(9); var m = new Mac(47, .03, .004, 0); int atilan = 0; m.Kos(5, () => false); byte[] ornek = null; var kn = new CanliKanal(d => ornek = d); kn.Gonder(new CanliOlay { op = CanliOp.Vurus, x = float.NaN }); kn.HemenYolla(3);
          bool dur = false; while (m.t < 900 && !m.Bitti && !dur) { m.Kos(.2, () => m.Bitti); foreach (var x in m.T) { var d = r.Next(3) == 0 ? new byte[r.Next(0, 80)] : (byte[])ornek.Clone(); if (d.Length > 4) { for (int j = 0; j < 1 + r.Next(5); j++) d[r.Next(d.Length)] = (byte)r.Next(256); d[0] = (byte)'T'; d[1] = (byte)'C'; d[2] = Canli.PROTOKOL; } x.ot.PaketAl(d, m.t + x.saatFark); atilan++; } }
          Kontrol("Bozuk paketler: maç etkilenmez", m.T.All(x => x.ot.Durum == CanliDurum.Bitti) && m.Ayni, atilan + " bozuk paket");
          Kontrol("Sayı olmayan vuruş okunmaz", CanliOlay.Oku(new CanliOlay { op = CanliOp.Vurus, x = float.NaN }.Yaz()) == null && CanliOlay.Oku(new byte[0]) == null && CanliOlay.Oku(new byte[] { 200 }) == null); }

        // Sayı klibi: ağdan gelen olaylar da kayıtta, canlı maç kare kare aynı tekrar oynar
        { var m = new Mac(48, .05, .01, .02, 60, 120, Kip.Yardimli, Kip.Yardimli, true); m.Kos(900, () => m.Bitti); bool es = true; int kare = 0, bes = 0;
          foreach (var x in m.T) { var kd = x.M.Kaydi; if (kd.EnIyi() < 0) { es = false; continue; } var tk2 = new SayiTekrari(kd, kd.sayilar.Count - 1); float dt; int n = 0; while (tk2.Adim(out dt)) { if (n < x.iz.Count && Iz(tk2.M) != x.iz[n]) { es = false; break; } n++; } kare += n; bes += kd.sayilar.Count; }
          Kontrol("Sayı klibi canlı maçta da aynısını oynar", es && kare > 1000, kare + " kare, " + bes + " sayı"); }

        // Oda kodu
        Kontrol("Oda kodu: 5 hane okunur, öbürleri reddedilir", Canli.OdaOku("48 213") == 48213 && Canli.OdaOku("4821") == -1 && Canli.OdaOku("01234") == -1 && Canli.OdaOku("Kod: 99999") == 99999 && Canli.OdaOku(null) == -1 && Canli.OdaGrup(Canli.ODA_MIN) != Canli.DAVET_GRUP);
    }

    public static int Main(string[] a)
    {
        int n = a.Length > 0 ? int.Parse(a[0]) : 12;
        Kosul("Aynı ev (10 ms)", n, .005, .001, 0, 120, 60, .6f);
        Kosul("Şehir içi (60 ms, %1 kayıp)", n, .03, .004, .01, 60, 60, .7f);
        Kosul("Mobil (140 ms, %3 kayıp, dalgalı)", n, .06, .015, .03, 120, 60, 1.2f);
        Kosul("Zor (300 ms, %8 kayıp, çok dalgalı)", n, .13, .03, .08, 60, 30, 2f);
        Durumlar();
        Console.WriteLine(hata == 0 ? "CANLI OK " + adet + "/" + adet : "CANLI FAIL " + hata + "/" + adet); return hata == 0 ? 0 : 1;
    }
}
