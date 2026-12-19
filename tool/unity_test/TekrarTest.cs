// Sayı klibi testi (2026-12-19, Core/SayiKlibi.cs). Unity'siz:
//   mcs -out:/tmp/ts_tekrar.exe tool/unity_test/TekrarTest.cs unity/TennisSmash/Assets/TennisSmash/Core/*.cs && mono /tmp/ts_tekrar.exe
// Kontroller: kaydedilen maç aynı tohum ve girdilerle KARE KARE aynı oynar (top, oyuncular, saat, skor, olaylar birebir);
// değişken kare süresi (1/120–1/24 sn), Hareketi Azalt maç ortasında açılıp kapanırken de; Onizle maçı değiştirmez
// (özgün koşuda her kare çağrılır, tekrarda çağrılmaz). Sayı listesi maçın sayı adedine eşit; her klibin sınırları sıralı,
// süresi 1 sn ile KLIP_EN_UZUN arasında; en iyi sayı benim kazandığım bir sayı (kazandığım sayı varsa); ileri sarma süresi.
using System;
using System.Diagnostics;
using TennisSmash.Core;

public static class TekrarTest
{
    static int hata, adet;
    static void Kontrol(string ad, bool ok, string olcum)
    { adet++; if (!ok) hata++; Console.WriteLine((ok ? "PASS  " : "FAIL  ") + ad.PadRight(58) + olcum); }

    static double Gauss(Random r) { double u = 1.0 - r.NextDouble(), v = r.NextDouble(); return Math.Sqrt(-2.0 * Math.Log(u)) * Math.Cos(2.0 * Math.PI * v); }

    // Karenin izi: sonucu belirleyen her şey (bit düzeyinde eşit olmalı).
    static long Iz(Match M)
    {
        unchecked
        {
            long h = 17;
            Action<float> f = v => { h = h * 31 + BitConverter.ToInt32(BitConverter.GetBytes(v), 0); };
            f(M.b.x); f(M.b.y); f(M.b.z); f(M.b.vx); f(M.b.vy); f(M.b.vz); f(M.gbx); f(M.gby); f(M.gbz);
            f(M.me.x); f(M.me.y); f(M.op.x); f(M.op.y); f(M.me.gx); f(M.op.gy); f(M.me.klipT); f(M.t); f(M.zamanK); f(M.araT); f(M.guc01);
            h = h * 31 + (int)M.faz; h = h * 31 + M.ralli; h = h * 31 + M.skor.PuanHam(0) * 7 + M.skor.PuanHam(1); h = h * 31 + M.skor.SetOyunu(0) * 11 + M.skor.SetOyunu(1);
            h = h * 31 + M.evN; for (int i = 0; i < M.evN; i++) h = h * 31 + (int)M.ev[i].tip * 3 + M.ev[i].taraf;
            h = h * 31 + M.me.klip.GetHashCode();
            return h;
        }
    }

    // Bot (BotMac'in sade hali): servis atar ve tepede kaydırır, gelen topa Gauss zamanlamayla kaydırır, Pro'da koşar.
    static Match Oyna(int seed, Style stil, Kip kip, SkorAyar skor, bool azaltOyna, out System.Collections.Generic.List<long> iz, out int kareN)
    {
        var rng = new Random(seed * 101 + 3); var drng = new Random(seed * 7 + 1);
        var M = new Match(seed, new MatchOptions { kip = kip, zemin = Surface.Toprak, stil = stil, skor = skor });
        M.KaydiBaslat(); iz = new System.Collections.Generic.List<long>();
        bool karar = false, vuracak = false; float zHedef = 0f, sHedef = 0f; int kare = 0;
        for (; kare < 120 * 60 * 12 && M.faz != Faz.Bitti; kare++)
        {
            float dt = (float)(1.0 / (24 + drng.Next(0, 97)));   // 1/120–1/24 sn
            if (azaltOyna) M.hitStopKapali = (kare / 900) % 2 == 1;   // Hareketi Azalt her ~10 sn değişir (His her kare yazar)
            if (M.DegisimGoster && rng.NextDouble() < .02) M.OnTouchDown();
            if (M.faz == Faz.Servis && M.Servisci == 0 && M.ServisHazir)
            {
                if (M.atisT < 0f) { M.OnTouchDown(); sHedef = (float)(Gauss(rng) * .07); }
                else if (M.AtisKalan <= sHedef) M.SwipeShot(new SwipeInput { dx = (float)(rng.NextDouble() * 213 - 106), dy = -160, speed = .95f + (float)rng.NextDouble() * 1.75f, dist = 186 });
            }
            if (M.faz == Faz.Ralli && M.sonVuran == 1)
            {
                if (kip == Kip.Pro && M.gelenTaraf == 0 && M.gelen.gecerli) M.RunTo(M.gelen.sx, M.gelen.sy, .2f);
                float k = M.BenKalan;
                if (!karar && M.gelenTaraf == 0) { karar = true; vuracak = rng.NextDouble() >= .08; zHedef = .02f + (float)(Gauss(rng) * .06); }
                var sw = new SwipeInput { dx = (float)(rng.NextDouble() * 266 - 133), dy = -146, speed = 1.05f + (float)rng.NextDouble(), dist = 200, ms = 180 };
                Vurus vt; float vx, vy; M.Onizle(sw, out vt, out vx, out vy);   // görünüm her kare önizler: maçı değiştirmemeli
                if (vuracak && (M.HitWindow() || (!float.IsNaN(k) && k <= .3f)) && (float.IsNaN(k) || k <= zHedef))
                {
                    double r = rng.NextDouble();
                    if (r < .15) sw.tap = true; else if (r < .3) sw.speed = 2.6f; else if (r < .4) { sw.dy = 120; sw.dx *= .3f; } else if (r < .46) { sw.dist = 50; sw.speed = .4f; sw.dy = -50; }
                    M.SwipeShot(sw); vuracak = false;
                }
            }
            else karar = false;
            M.Update(dt); iz.Add(Iz(M));
        }
        kareN = kare; return M;
    }

    public static int Main()
    {
        Style[] st = Style.Rakipler; Kip[] kipler = { Kip.Yardimli, Kip.YariYardimli, Kip.Pro };
        int toplamSayi = 0, kazanilan = 0, enIyiBen = 0, macN = 0; double sarMax = 0; float sureMin = 99f, sureMax = 0f;
        bool hepAyni = true, sinirOk = true, adetOk = true, enIyiOk = true; string ilkFark = "";
        for (int seed = 1; seed <= 9; seed++)
        {
            Kip kip = kipler[seed % 3];
            SkorAyar skor = seed % 2 == 0 ? Kariyer.Bicim(0, seed % 4 == 0 ? Kariyer.TUR_AD.Length - 1 : 0) : new SkorAyar { ciftler = false, kazanilacakSet = 1, setOyun = 4 };
            System.Collections.Generic.List<long> iz; int kareN;
            var M = Oyna(seed, st[seed % 3], kip, skor, seed % 3 == 2, out iz, out kareN);
            var K = M.Kaydi; macN++;
            if (K.KareSayisi != kareN) { hepAyni = false; ilkFark = "kare sayısı " + K.KareSayisi + " ≠ " + kareN; }
            // Bütün maç: son sayının tekrarı baştan sona kare kare (SayiTekrari son sayının sonuna kadar oynar).
            if (K.sayilar.Count > 0)
            {
                var T = new SayiTekrari(K, K.sayilar.Count - 1); float d;
                for (int k = 0; k < iz.Count && hepAyni; k++)
                {
                    if (!T.Adim(out d)) { hepAyni = false; ilkFark = "tohum " + seed + " kayıt erken bitti, kare " + k; break; }
                    if (Iz(T.M) != iz[k]) { hepAyni = false; ilkFark = "tohum " + seed + " kare " + k + " faz " + T.M.faz; }
                }
            }
            if (K.sayilar.Count != M.sayiAdet) { adetOk = false; ilkFark += " sayı " + K.sayilar.Count + "/" + M.sayiAdet; }
            for (int i = 0; i < K.sayilar.Count; i++)
            {
                var s = K.sayilar[i]; toplamSayi++; if (s.kazanan == 0) kazanilan++;
                if (!(s.bas <= s.klipBas && s.klipBas <= s.sayi && s.sayi <= s.son && s.son < K.KareSayisi && s.atis <= s.sayi)) { sinirOk = false; ilkFark += " sınır " + seed + "/" + i; }
                if (s.Sure < 1f || s.Sure > MacKaydi.KLIP_EN_UZUN + .06f) { sinirOk = false; ilkFark += " süre " + s.Sure.ToString("0.0"); }
                sureMin = Math.Min(sureMin, s.Sure); sureMax = Math.Max(sureMax, s.Sure);
            }
            int en = K.EnIyi();
            if (en >= 0)
            {
                bool benVar = false; foreach (var s in K.sayilar) if (s.kazanan == 0) benVar = true;
                if (benVar && K.sayilar[en].kazanan != 0) enIyiOk = false; if (K.sayilar[en].kazanan == 0) enIyiBen++;
                // İleri sarma: en iyi sayının başına kadar, ve klip baştan sona aynı izi verir.
                var sw = Stopwatch.StartNew(); var T = new SayiTekrari(K, en); T.Sar(); sarMax = Math.Max(sarMax, sw.Elapsed.TotalSeconds);
                float d; int k = T.Kare_; while (!T.Bitti && T.Adim(out d)) { if (Iz(T.M) != iz[k]) { hepAyni = false; ilkFark = "klip kare " + k; break; } k++; }
                if (k != K.sayilar[en].son + 1) { hepAyni = false; ilkFark += " klip sonu " + k + "/" + (K.sayilar[en].son + 1); }
                Console.WriteLine("      tohum " + seed + ": " + K.sayilar.Count + " sayı, " + K.KareSayisi + " kare, en iyi #" + en + " " + K.sayilar[en].neden + " ralli " + K.sayilar[en].ralli + " puan " + K.sayilar[en].puan + " süre " + K.sayilar[en].Sure.ToString("0.0") + " sn");
            }
        }
        Kontrol("Tekrar kare kare aynı (değişken dt, Hareketi Azalt, Onizle)", hepAyni, ilkFark.Length > 0 ? ilkFark : macN + " maç");
        Kontrol("Sayı listesi maçın sayı adedine eşit", adetOk, toplamSayi + " sayı");
        Kontrol("Klip sınırları sıralı, süre 1 sn – KLIP_EN_UZUN", sinirOk, sureMin.ToString("0.0") + "–" + sureMax.ToString("0.0") + " sn");
        Kontrol("En iyi sayı benim kazandığım sayı (varsa)", enIyiOk, enIyiBen + "/" + macN + " maç, kazanılan " + kazanilan + "/" + toplamSayi);
        Kontrol("İleri sarma ≤ 1 sn (masaüstü mono)", sarMax <= 1.0, sarMax.ToString("0.000") + " sn");
        // Kayıtsız maç kayıt tutmaz; antrenman kaydı açılmaz.
        var A = new Match(5, new MatchOptions { ant = new AntAyar { kip = AntKip.Drill, tip = Vurus.Topspin } }); A.KaydiBaslat();
        var B = new Match(5, new MatchOptions()); B.Update(.016f);
        Kontrol("Antrenman ve kayıtsız maç kayıt tutmaz", A.Kaydi == null && B.Kaydi == null, "");
        Console.WriteLine(hata == 0 ? "TEKRAR OK (" + adet + " kontrol)" : "TEKRAR FAIL " + hata + "/" + adet);
        return hata == 0 ? 0 : 1;
    }
}
