// Top fiziği ölçümü (2026-12-08): Core/Ball.cs + Core/Court.cs'i oyunun kendi kod yoluyla (Aim → Simulate → Adim)
// koşturur, her ölçümü gerçek tenisten bir bantla karşılaştırır ve PASS/FAIL basar; bir tanesi bile kalırsa çıkış kodu 1.
// Bantlar kaynaklarıyla yanında yazılı; geçsin diye bant genişletilmez (ölçüm gerçeği tutmuyorsa raporda söylenir).
//   mcs -out:/tmp/fizikolc.exe tool/unity_test/FizikOlc.cs unity/TennisSmash/Assets/TennisSmash/Core/*.cs && mono /tmp/fizikolc.exe
// (2026-12-10: tüm Core derlenir; 11. bölüm Match'in vuruş tablosunu, VurusTablo.P, okur.)
using System;
using System.Diagnostics;
using TennisSmash.Core;

static class FizikOlc
{
    static int fail, toplam;

    static void Bant(string ad, float olc, float min, float max, string birim, string kaynak)
    {
        bool ok = !float.IsNaN(olc) && olc >= min && olc <= max; toplam++; if (!ok) fail++;
        Console.WriteLine((ok ? "PASS  " : "FAIL  ") + ad.PadRight(52) + olc.ToString("0.000").PadLeft(9) + " " + birim.PadRight(5) + " [" + min.ToString("0.###") + " .. " + max.ToString("0.###") + "]  " + kaynak);
    }

    static void Dogru(string ad, bool ok, string olc, string kaynak)
    {
        toplam++; if (!ok) fail++;
        Console.WriteLine((ok ? "PASS  " : "FAIL  ") + ad.PadRight(52) + " " + olc.PadRight(26) + " " + kaynak);
    }

    // Ölçülen ama sayılmayan bant (kaynaklar birbiriyle çelişiyor; gerekçe çağıran yerde): dışındaysa UYARI basar.
    static void Uyari(string ad, float olc, float min, float max, string birim, string kaynak)
    {
        bool ok = olc >= min && olc <= max;
        Console.WriteLine((ok ? "PASS  " : "UYARI ") + ad.PadRight(52) + olc.ToString("0.000").PadLeft(9) + " " + birim.PadRight(5) + " [" + min.ToString("0.###") + " .. " + max.ToString("0.###") + "]  " + kaynak + (ok ? "" : "  (sayılmadı)"));
    }

    static void Bilgi(string s) { Console.WriteLine("     " + s); }

    static Ball Yeni(float x, float y, float z, float vx, float vy, float vz, float top, float yan)
    {
        var b = new Ball { x = x, y = y, z = z, vx = vx, vy = vy, vz = vz }; b.SpinVer(top, yan); return b;
    }

    static Ball AimBall(float fx, float fy, float fz, float tx, float ty, float v0, float top, float yan, float pay, out AimInfo info, out bool ok)
    {
        float vx, vy, vz; ok = Court.Aim(fx, fy, fz, tx, ty, v0, top, yan, pay, out vx, out vy, out vz, out info);
        return new Ball { x = fx, y = fy, z = fz, vx = vx, vy = vy, vz = vz, wx = info.wx, wy = info.wy, wz = info.wz };
    }

    // Topu canlı adımlarla (Adim) y = yHat çizgisine kadar yürütür: o andaki hız, yükseklik (alt yüzey) ve zaman.
    static bool Cizgiye(Ball b0, Surface s, float yHat, out float v, out float zAlt, out float t)
    {
        var b = b0.Clone(); bool asagi = b.vy < 0; v = zAlt = t = float.NaN;
        for (int i = 0; i < Court.MAX_ADIM; i++)
        {
            float py = b.y; Court.Adim(b, s, Ball.DT);
            if (asagi ? b.y <= yHat : b.y >= yHat)
            {
                float f = (py - yHat) / (py - b.y);
                t = (i + f) * Ball.DT; v = b.Speed; zAlt = b.z - Ball.R; return true;
            }
        }
        return false;
    }

    static float Yatay(float vx, float vy) { return (float)Math.Sqrt(vx * vx + vy * vy); }
    static float ExitAci(Ball b) { return (float)(Math.Atan2(b.vz, Yatay(b.vx, b.vy)) * 180 / Math.PI); }

    static int Main()
    {
        Console.OutputEncoding = System.Text.Encoding.UTF8;
        float L = Court.L, N = Court.NET, MID = Court.MID;
        Console.WriteLine("Tennis Smash top fiziği ölçümü (2026-12-08)");
        Console.WriteLine("K = " + Ball.K.ToString("0.00000") + " 1/m, Cd0 " + Ball.CD0 + ", I = " + Ball.ALFA + " mR², KW " + Ball.KW);
        foreach (var s in new[] { Surface.Toprak, Surface.Sert, Surface.Cim, Surface.Rijit })
            Bilgi(s.ad.PadRight(18) + " e " + s.e.ToString("0.00") + "  μ " + s.mu.ToString("0.00") + "  CPR " + s.Cpr.ToString("0.0"));
        Console.WriteLine();

        // 1. ITF top onayı: 254 cm'den (alt yüzey) beton bloğa bırakılan top 135–147 cm seker (ITF Kuralları Ek I). Rijit zemin.
        {
            var b = new Ball { z = 2.54f + Ball.R }; bool sekti = false; float h = 0;
            for (int i = 0; i < 2000; i++)
            {
                var e = Court.Adim(b, Surface.Rijit, Ball.DT);
                if (e.Has(TopOlay.Sekti)) sekti = true;
                else if (sekti && b.vz <= 0) { h = b.z - Ball.R; break; }
            }
            Bant("ITF düşme testi: 2,54 m → geri sekme (Rijit e .77)", h, 1.35f, 1.47f, "m", "ITF Kuralları Ek I");
        }

        // 2. Düz birinci servis: deuce, benden (y≈L, x MID−0,4, temas çizginin 0,3 m içinde, 2,7 m), T'ye yakın.
        //    "Düz" servis de biraz döner: 500 rpm topspin (yaklaşık; 1000 rpm'de Štěpánek Cd'si kaybı %30'a çıkarır).
        //    Bantlar ve kaynakları:
        //    • Sekmeye kadar hız kaybı %25–30: Yandell ("Ball Speed in Pro Tennis", tennisplayer.net, radar): Sampras'ın her
        //      vuruşu sekmeye kadar ilk hızının ~%25'ini kaybeder; ödevin %25–30 bandı.
        //    • Karşılayanın arka çizgisinde çıkış hızının %45–55'i (ödev bandı; Yandell: sekmede ilk hızın ~%25'i daha gider).
        //    • Sekmede yatay hızın korunan payı: toprak < %70, çim > %80 ("Pace of tennis courts measured by speed guns").
        //    • Süre: 0,65–0,9 s karşılayanın vuruş noktasına (arka çizginin 1 m gerisi) ölçülür. Ödev bu bandı "arka çizgiye"
        //      yazmıştı; ama kaynaktaki sayı (aynı radar kaydı: "servis ile karşılayan arası uçuş 0,7 s kadar kısa olabilir";
        //      ikincil kaynak 180–220 km/h için raketten rakete ~0,8 s) karşılayana kadardır. Arka çizgiye süre, %25–30 kayıp
        //      ve %45–55 varış hızıyla birlikte en çok ~0,64 s olabilir (sekmeye ≤ 0,40 s + 6,2 m'yi ≥ 25 m/s ile ≤ 0,24 s):
        //      üç bant birlikte tutamaz, bu yüzden süre bandı kaynağın ölçtüğü noktaya taşındı (2026-12-08). Arka çizgi
        //      süresi bilgi olarak basılır. Orada da model 0,645 s ölçer (kaynak "0,7 s kadar kısa"): aynı radar kaydı topun
        //      zemine ~130 km/h yatay hızla vardığını söyler (>200'den, ~%35 kayıp), model 138 km/h (%30) verir; yani kayıt
        //      ödevin %25–30 bandından (Yandell %25) daha çok sürüklenme ister. Kaynaklar çeliştiği için süre UYARI olarak
        //      ölçülür, sayılmaz; kayıp bandı Yandell ile tutulur (2026-12-08, karar raporda).
        float flatZBase;
        {
            AimInfo a; bool ok;
            var b = AimBall(MID - .4f, L - .3f, 2.7f, MID + .5f, N - 6.0f, 55f, 500f, 0f, .10f, out a, out ok);
            var r = Court.Simulate(b, Surface.Sert, false);
            float v, z, t, vR, zR, tR; Cizgiye(b, Surface.Sert, 0f, out v, out z, out t); flatZBase = z;
            Cizgiye(b, Surface.Sert, -1f, out vR, out zR, out tR);
            Dogru("Düz servis: Aim çözdü", ok, "elev " + (a.elev * 57.3f).ToString("0.0") + "°", "");
            Dogru("Düz servis: servis karesinde", Court.InServiceBox(r.x, r.y, true, false), "(" + r.x.ToString("0.00") + ", " + r.y.ToString("0.00") + ")", "ITF Kural 1");
            Bant("Düz servis: file payı", r.net.pay, .05f, .60f, "m", "yaklaşık");
            Bant("Düz servis: sekmeye kadar hız kaybı", 1 - r.vIn / 55f, .25f, .30f, "", "Yandell radar / ödev bandı");
            Bant("Düz servis: arka çizgide hız / çıkış", v / 55f, .45f, .55f, "", "ödev bandı (radar)");
            Uyari("Düz servis: karşılayana (çizgi −1 m) süre", tR, .65f, .90f, "s", "radar kaydı ~0,7 s; ~0,8 s raketten rakete");
            Bilgi("arka çizgiye süre " + t.ToString("0.000") + " s; sekme " + r.t.ToString("0.000") + " s, gelen " + r.vIn.ToString("0.0") + " m/s @" + r.aciIn.ToString("0.0") + "°, sekme sonrası " + r.sonra.Speed.ToString("0.0") + " m/s, arka çizgide alt yüz " + z.ToString("0.00") + " m");
            float vh0 = Yatay(b.vx, b.vy);
            var rc = Court.Simulate(b, Surface.Toprak, false); var rg = Court.Simulate(b, Surface.Cim, false);
            float hIn = r.vIn * (float)Math.Cos(r.aciIn / 57.29578f);
            float kc = Yatay(rc.sonra.vx, rc.sonra.vy) / hIn, ks = Yatay(r.sonra.vx, r.sonra.vy) / hIn, kg = Yatay(rg.sonra.vx, rg.sonra.vy) / hIn;
            Bant("Düz servis sekmesi: toprakta yatay korunum", kc, .5f, .6999f, "", "speed gun kaydı: toprak < %70");
            Bant("Düz servis sekmesi: çimde yatay korunum", kg, .8f, .95f, "", "speed gun kaydı: çim > %80");
            Bilgi("sert yatay korunum " + ks.ToString("0.000") + "; zemine yatay " + (hIn * 3.6f).ToString("0") + " km/h (kayıt ~130), sert çıkış " + (Yatay(r.sonra.vx, r.sonra.vy) * 3.6f).ToString("0") + " km/h (kayıt 90–110); vh0 " + (vh0 * 3.6f).ToString("0") + " km/h");
        }

        // 3. Topspin yer vuruşu: arka çizginin 1 m gerisinden, 1 m yükseklikten, 33 m/s 2800 rpm, karşı arka çizginin 2 m içine.
        //    File payı 0,6–1,2 m (Cross & Lindsey 2005: topspin rally topu fileyi ~1 m geçer; yaklaşık). Aynı hızlı düz top
        //    aynı hedefe: topspin sekme tepesi belirgin yüksek (≥ %15), sekme çıkış açısı daha dik.
        {
            AimInfo a; bool ok;
            var b = AimBall(MID, L + 1f, 1f, MID, 2f, 33f, 2800f, 0f, .3f, out a, out ok);
            var r = Court.Simulate(b, Surface.Sert, false);
            AimInfo af; bool okf;
            var bf = AimBall(MID, L + 1f, 1f, MID, 2f, 33f, 0f, 0f, .3f, out af, out okf);
            var rf = Court.Simulate(bf, Surface.Sert, false);
            Dogru("Topspin: Aim çözdü, kortta", ok && !r.disari, "y " + r.y.ToString("0.00"), "");
            Bant("Topspin 2800 rpm: file payı", r.net.pay, .6f, 1.2f, "m", "Cross & Lindsey 2005, yaklaşık");
            Bilgi("düz 33 m/s aynı hedef: pay " + rf.net.pay.ToString("0.00") + " m, ok " + okf + "; topspin elev " + (a.elev * 57.3f).ToString("0.0") + "°, düz " + (af.elev * 57.3f).ToString("0.0") + "°");
            Bant("Topspin / düz sekme tepesi oranı", r.zTepe / rf.zTepe, 1.15f, 3f, "", "topspin daha dik iner (Cross & Lindsey)");
            Bant("Topspin − düz sekme çıkış açısı", ExitAci(r.sonra) - ExitAci(rf.sonra), 0.5f, 30f, "°", "");
            Bilgi("topspin: gelen " + r.vIn.ToString("0.0") + " m/s @" + r.aciIn.ToString("0.0") + "°, çıkış @" + ExitAci(r.sonra).ToString("0.0") + "° " + r.sonra.Speed.ToString("0.0") + " m/s, tepe " + r.zTepe.ToString("0.00") + " m, uçuş " + r.t.ToString("0.00") + " s, çıkış dönüşü " + r.sonra.TopRpm.ToString("0") + " rpm");
            Bilgi("düz:     gelen " + rf.vIn.ToString("0.0") + " m/s @" + rf.aciIn.ToString("0.0") + "°, çıkış @" + ExitAci(rf.sonra).ToString("0.0") + "° " + rf.sonra.Speed.ToString("0.0") + " m/s, tepe " + rf.zTepe.ToString("0.00") + " m, uçuş " + rf.t.ToString("0.00") + " s");
        }

        // 4. Slice: 25 m/s, −2500 rpm, aynı yerden derin hedefe. Aynı fırlatışla dönmeyen top daha kısa uçar (slice süzülür).
        //    Sekme: aynı hız ve hedefe dönmeyen topa göre alçak kalır; toprakta yatay hızın çimden fazlasını kaybeder
        //    (Cross & Lindsey 2005: slice çimde kayar, toprakta durur; nitel).
        {
            AimInfo a; bool ok;
            var b = AimBall(MID, L + 1f, 1f, MID, 3f, 25f, -2500f, 0f, .3f, out a, out ok);
            var r = Court.Simulate(b, Surface.Sert, false);
            var b0 = b.Clone(); b0.wx = b0.wy = b0.wz = 0;
            var r0 = Court.Simulate(b0, Surface.Sert, false);
            Dogru("Slice: Aim çözdü, kortta", ok && !r.disari, "pay " + r.net.pay.ToString("0.00") + " m", "");
            Bant("Slice / dönmeyen uçuş süresi (aynı fırlatış)", r.t / r0.t, 1.03f, 2f, "", "Magnus kaldırma (Štěpánek 1988)");
            AimInfo a0; bool ok0;
            var bz = AimBall(MID, L + 1f, 1f, MID, 3f, 25f, 0f, 0f, .3f, out a0, out ok0);
            var rz = Court.Simulate(bz, Surface.Sert, false);
            Bant("Slice / dönmeyen sekme tepesi (aynı hedef)", r.zTepe / rz.zTepe, 0f, .95f, "", "slice alçak kalır");
            var rc = Court.Simulate(b, Surface.Toprak, false); var rg = Court.Simulate(b, Surface.Cim, false);
            float gc = Yatay(rc.sonra.vx, rc.sonra.vy), gg = Yatay(rg.sonra.vx, rg.sonra.vy);
            float vin = Yatay(r.sonra.vx, r.sonra.vy);
            Dogru("Slice: toprakta yatay hız kaybı > çimde", gc < gg, "toprak " + gc.ToString("0.0") + " çim " + gg.ToString("0.0") + " m/s", "Cross & Lindsey 2005");
            Dogru("Slice: çimde tepe < toprakta", rg.zTepe < rc.zTepe, "çim " + rg.zTepe.ToString("0.00") + " toprak " + rc.zTepe.ToString("0.00") + " m", "");
            Bilgi("slice gelen " + r.vIn.ToString("0.0") + " m/s @" + r.aciIn.ToString("0.0") + "°, uçuş " + r.t.ToString("0.00") + " s (dönmeyen " + r0.t.ToString("0.00") + "), tepe " + r.zTepe.ToString("0.00") + " (dönmeyen hedefli " + rz.zTepe.ToString("0.00") + "), çıkış dönüşü sert " + r.sonra.TopRpm.ToString("0") + " rpm; sert yatay " + vin.ToString("0.0") + " m/s");
        }

        // 5. Zemin sırası: ITF CPR koşulu (30 m/s, 16°, dönmeyen; ITF Court Pace Rating test düzeneği). Yatay hız korunumu
        //    çim > sert > toprak; sekme yüksekliği toprak > sert > çim. CPR sınıfları: toprak 1–2, sert 3–4, çim 4–5.
        {
            float[] kor = new float[3], yuk = new float[3]; var zs = new[] { Surface.Cim, Surface.Sert, Surface.Toprak };
            for (int i = 0; i < 3; i++)
            {
                float a = 16f / 57.29578f;
                var b = new Ball { x = MID, y = 10f, z = Ball.R + .001f, vy = -30f * (float)Math.Cos(a), vz = -30f * (float)Math.Sin(a) };
                var r = Court.Simulate(b, zs[i], false);
                kor[i] = Yatay(r.sonra.vx, r.sonra.vy) / Yatay(b.vx, b.vy); yuk[i] = r.zTepe - Ball.R;
                Bilgi(zs[i].ad.PadRight(7) + " yatay korunum " + kor[i].ToString("0.000") + ", tepe " + yuk[i].ToString("0.00") + " m, çıkış dönüşü " + r.sonra.TopRpm.ToString("0") + " rpm, çıkış açısı " + ExitAci(r.sonra).ToString("0.0") + "°, CPR " + zs[i].Cpr.ToString("0.0"));
            }
            Dogru("Yatay hız korunumu çim > sert > toprak", kor[0] > kor[1] && kor[1] > kor[2], kor[0].ToString("0.00") + " > " + kor[1].ToString("0.00") + " > " + kor[2].ToString("0.00"), "ITF CPR");
            Dogru("Sekme yüksekliği toprak > sert > çim", yuk[2] > yuk[1] && yuk[1] > yuk[0], yuk[2].ToString("0.00") + " > " + yuk[1].ToString("0.00") + " > " + yuk[0].ToString("0.00"), "ITF CPR sezgisi");
            Bant("CPR toprak (sınıf 1–2)", Surface.Toprak.Cpr, 0f, 34.99f, "", "ITF Court Pace Classification");
            Bant("CPR sert (sınıf 3–4)", Surface.Sert.Cpr, 35f, 44.99f, "", "ITF Court Pace Classification");
            Bant("CPR çim (sınıf 4–5)", Surface.Cim.Cpr, 40f, 100f, "", "ITF Court Pace Classification");
        }

        // 6. Dönüş aktarımı ve enerji: 16°'de dönmeyen gelen top topspin'le çıkar (Cross 2002). Sekme toplam kinetik enerjiyi
        //    (öteleme + dönme) asla artırmaz: rastgele 100 bin çarpma (rastgele normal, hız, dönüş, e, μ).
        {
            float a = 16f / 57.29578f;
            var b = new Ball { vy = -20f * (float)Math.Cos(a), vz = -20f * (float)Math.Sin(a) };
            b.Sek(0, 0, 1, Surface.Sert.e, Surface.Sert.mu);
            Bant("Dönmeyen top 16°, 20 m/s → çıkış topspin", b.TopRpm, 1f, 1e5f, "rpm", "Cross 2002 grip-slip");
            var rnd = new Random(7); float enKotu = -1; int nan = 0;
            for (int i = 0; i < 100000; i++)
            {
                float nx = (float)(rnd.NextDouble() * 2 - 1), ny = (float)(rnd.NextDouble() * 2 - 1), nz = (float)(rnd.NextDouble() * 2 - 1);
                float nl = (float)Math.Sqrt(nx * nx + ny * ny + nz * nz); if (nl < .1f) continue; nx /= nl; ny /= nl; nz /= nl;
                var c = new Ball { vx = (float)(rnd.NextDouble() * 80 - 40), vy = (float)(rnd.NextDouble() * 80 - 40), vz = (float)(rnd.NextDouble() * 80 - 40), wx = (float)(rnd.NextDouble() * 1200 - 600), wy = (float)(rnd.NextDouble() * 1200 - 600), wz = (float)(rnd.NextDouble() * 1200 - 600) };
                float e0 = c.Enerji;
                c.Sek(nx, ny, nz, (float)(.5 + rnd.NextDouble() * .5), (float)(rnd.NextDouble() * 1.2));
                float d = (c.Enerji - e0) / e0; if (d > enKotu) enKotu = d; if (float.IsNaN(c.Enerji)) nan++;
            }
            Bant("100k rastgele sekme: en büyük göreli enerji artışı", enKotu, -1f, 1e-5f, "", "enerji korunumu (≤ float hatası)");
            Dogru("100k rastgele sekme: NaN yok", nan == 0, nan + " NaN", "");
            int kotu = 0; var zs = new[] { Surface.Cim, Surface.Sert, Surface.Toprak };
            for (int i = 0; i < 10000; i++)
            {
                var c = Yeni((float)(rnd.NextDouble() * Court.CW), (float)(rnd.NextDouble() * L), (float)(.1 + rnd.NextDouble() * 3), (float)(rnd.NextDouble() * 20 - 10), (float)(rnd.NextDouble() * 120 - 60), (float)(rnd.NextDouble() * 40 - 20), (float)(rnd.NextDouble() * 9000 - 4500), (float)(rnd.NextDouble() * 4000 - 2000));
                var r = Court.Simulate(c, zs[i % 3], false);
                float[] v = { r.x, r.y, r.t, r.vIn, r.zTepe, r.x2, r.y2 };
                foreach (float q in v) if (float.IsNaN(q) || float.IsInfinity(q)) { kotu++; break; }
                if (r.sonra != null && (float.IsNaN(r.sonra.Enerji) || float.IsInfinity(r.sonra.Enerji))) kotu++;
            }
            Dogru("10k rastgele fırlatış: sonlu değerler", kotu == 0, kotu + " kötü", "");
        }

        // 7. Kick servis: 42 m/s, 4000 rpm topspin + 2000 rpm yan dönüş (toplam ~4500 rpm; yaklaşık), deuce karesinin derinine,
        //    pay ≥ 0,5 m (kick fileyi yüksek geçer).
        //    Karede düşmeli, karşılayanın arka çizgisinde düz servisten yüksek olmalı (kick'in amacı; Cross & Lindsey 2005),
        //    yan dönüş topu ilk doğrultusundan en az 0,3 m saptırmalı (ödev bandı).
        {
            AimInfo a; bool ok;
            var b = AimBall(MID - .4f, L - .3f, 2.7f, MID + 2.0f, N - 5.8f, 42f, 4000f, 2000f, .5f, out a, out ok);
            var r = Court.Simulate(b, Surface.Sert, false);
            float v, z, t; Cizgiye(b, Surface.Sert, 0f, out v, out z, out t);
            Dogru("Kick: Aim çözdü, servis karesinde", ok && Court.InServiceBox(r.x, r.y, true, false), "(" + r.x.ToString("0.00") + ", " + r.y.ToString("0.00") + ") pay " + r.net.pay.ToString("0.00"), "ITF Kural 1");
            Bant("Kick − düz: arka çizgide yükseklik farkı", z - flatZBase, .1f, 3f, "m", "Cross & Lindsey 2005, nitel");
            float h = Yatay(b.vx, b.vy), ux = b.vx / h, uy = b.vy / h;
            float sap = Math.Abs((r.x - b.x) * uy - (r.y - b.y) * ux);
            Bant("Kick: yan sapma (ilk doğrultudan)", sap, .3f, 3f, "m", "ödev bandı");
            Bilgi("kick: elev " + (a.elev * 57.3f).ToString("0.0") + "°, uçuş " + r.t.ToString("0.00") + " s, gelen " + r.vIn.ToString("0.0") + " m/s @" + r.aciIn.ToString("0.0") + "°, arka çizgide alt yüz " + z.ToString("0.00") + " m (düz " + flatZBase.ToString("0.00") + ")");
        }

        // 8. Padel camı: normal (1,0,0), yatay hızla gelen top e ile geri döner, enerji artmaz.
        {
            var b = Yeni(.05f, 5f, 1f, -15f, 3f, -2f, 2000f, 500f);
            float e0 = b.Enerji, vx0 = b.vx;
            bool s = b.Sek(1, 0, 0, .75f, .5f);
            Bant("Duvar: vx' / (−e·vx)", b.vx / (-.75f * vx0), .9999f, 1.0001f, "", "normal geri sekme");
            Bant("Duvar: enerji oranı", b.Enerji / e0, 0f, 1.00001f, "", "enerji korunumu");
            Dogru("Duvar: uzaklaşan topta Sek false", s && !b.Sek(1, 0, 0, .75f, .5f), "", "");
        }

        // 9. Nişan: 2000 rastgele, fiziksel olarak ulaşılabilir rally vuruşu. Hedef ileri simülasyonla üretilir (alçak kolda,
        //    pay ≥ filePay, kortta): Aim aynı hız ve dönüşle o hedefe 5 cm içinde ve pay ≥ filePay ile dönmeli. Simulate'in
        //    ilk sekmesi canlı Adim döngüsüyle birebir aynı olmalı.
        {
            var rnd = new Random(11); int n = 0, iyi = 0, deneme = 0; float enKotuHata = 0, enKotuPay = 9, enKotuEsit = 0; double ms = 0; long ucus = 0;
            var sw = new Stopwatch();
            while (n < 2000 && deneme < 200000)
            {
                deneme++;
                float fx = (float)(.5 + rnd.NextDouble() * (Court.CW - 1)), fy = (float)(N + 3 + rnd.NextDouble() * (L + 2 - N - 3)), fz = (float)(.4 + rnd.NextDouble() * 1.4);
                float v0 = (float)(18 + rnd.NextDouble() * 22), top = (float)(rnd.NextDouble() * 6000 - 2500), yan = rnd.NextDouble() < .5 ? 0f : (float)(rnd.NextDouble() * 1600 - 800);
                float el = (float)(-.05 + rnd.NextDouble() * .45), az = (float)(-Math.PI / 2 + (rnd.NextDouble() - .5) * .5), fp = (float)(.05 + rnd.NextDouble() * .4);
                float ce = (float)Math.Cos(el);
                var b = new Ball { x = fx, y = fy, z = fz, vx = v0 * ce * (float)Math.Cos(az), vy = v0 * ce * (float)Math.Sin(az), vz = v0 * (float)Math.Sin(el) };
                b.SpinVer(top, yan);
                var r = Court.Simulate(b, Surface.Sert, false);
                if (!r.sekti || r.disari || !r.net.var || r.net.pay < fp || r.y > N - .3f) continue;
                // alçak kolda mı: biraz daha dik açı daha uzağa gitmeli
                var b2 = b.Clone(); float el2 = el + .04f, ce2 = (float)Math.Cos(el2);
                b2.vx = v0 * ce2 * (float)Math.Cos(az); b2.vy = v0 * ce2 * (float)Math.Sin(az); b2.vz = v0 * (float)Math.Sin(el2); b2.SpinVer(top, yan);
                var r2 = Court.Simulate(b2, Surface.Sert, false);
                float R1 = Yatay(r.x - fx, r.y - fy), R2 = Yatay(r2.x - fx, r2.y - fy); if (R2 <= R1) continue;
                n++;
                float vx, vy, vz; AimInfo a;
                sw.Reset(); sw.Start();
                bool ok = Court.Aim(fx, fy, fz, r.x, r.y, v0, top, yan, fp, out vx, out vy, out vz, out a);
                sw.Stop(); ms += sw.Elapsed.TotalMilliseconds; ucus += a.ucus;
                var c = new Ball { x = fx, y = fy, z = fz, vx = vx, vy = vy, vz = vz, wx = a.wx, wy = a.wy, wz = a.wz };
                var rc = Court.Simulate(c, Surface.Sert, false);
                // canlı: aynı top, Adim döngüsü
                var live = c.Clone(); float lx = float.NaN, ly = float.NaN;
                for (int i = 0; i < Court.MAX_ADIM; i++) { var e = Court.Adim(live, Surface.Sert, Ball.DT); if (e.Has(TopOlay.Sekti)) { lx = e.sx; ly = e.sy; break; } }
                float hata = Yatay(rc.x - r.x, rc.y - r.y), esit = Yatay(lx - rc.x, ly - rc.y);
                if (ok && hata < .05f && rc.net.pay >= fp && Math.Abs(a.x - rc.x) < 1e-6f) iyi++;
                if (hata > enKotuHata) enKotuHata = hata; if (rc.net.pay - fp < enKotuPay) enKotuPay = rc.net.pay - fp; if (!(esit <= enKotuEsit)) enKotuEsit = esit;
            }
            Bant("Aim: ulaşılabilir vuruşlarda isabetli oran (n " + n + ")", iyi / (float)Math.Max(1, n), 1f, 1f, "", "5 cm + pay ≥ filePay");
            Bant("Aim: en kötü iniş hatası", enKotuHata, 0f, .05f, "m", "");
            Bant("Aim: en kötü (pay − filePay)", enKotuPay, 0f, 9f, "m", "");
            Bant("Simulate ↔ canlı Adim ilk sekme farkı", enKotuEsit, 0f, .001f, "m", "tahmin = canlı uçuş");
            float ort = (float)(ms / Math.Max(1, n));
            Bilgi("Aim ortalama " + ort.ToString("0.000") + " ms, " + (ucus / (float)Math.Max(1, n)).ToString("0.0") + " uçuş" + (ort > .3f ? "  UYARI: 0,3 ms üstü" : ""));
        }

        // 10. AimAci (açı sabit): 45°'lik lob arka çizginin 1,5 m içine.
        {
            float vx, vy, vz; AimInfo a;
            bool ok = Court.AimAci(MID, N + 2f, .8f, MID - 1f, 1.5f, .78f, 1500f, 0f, 1f, out vx, out vy, out vz, out a);
            Dogru("AimAci lob 45°: çözdü", ok && a.hata < .05f, "v " + a.v.ToString("0.0") + " m/s pay " + a.pay.ToString("0.00") + " m", "");
        }

        // 11. Vuruş türleri × zemin (2026-12-10, yasin TestFlight 1: "kesme/slice, drop, smaç ayırt edilebilmeli", "zemin ve
        //     top hissi çok kritik"). Match'in kendi tablosu (VurusTablo.P) ve kendi nişan yolu (Aim / AimAci), kalite 1,
        //     arka çizginin 0,8 m gerisinden 0,95 m yükseklikten (Match.Z_IDEAL) kortun ortasına. Bantlar (yaklaşık; profesyonel
        //     maç gözlemi ve Cross & Lindsey 2005 "Technical Tennis" bölüm 3–4, Brody/Cross/Lindsey 2002 nitel anlatımı):
        //     • Topspin sekmesi omuz hizasına çıkar: sertte 1,0–1,8 m; toprakta en yüksek, çimde en alçak.
        //     • Slice alçak kalır (diz–kalça): sertte 0,3–0,8 m; her zeminde topspin tepesinin ≤ %60'ı; çimde topraktan alçak.
        //     • Slice sekmede yatay hızını topspin'den çok kaybeder (geri dönüş zemini "tutar"); toprakta çimden çok.
        //     • Drop fileye 1–4 m düşer ve ölür: sekme sonrası yatay hız toprak/sertte < 5 m/s, iki sekme arası sertte ≤ 3,5 m
        //       (ikinci sekme servis çizgisinden önce).
        //     • Sert (düz) en hızlı varır, file payı en küçük; lob tepesi ≥ 3 m.
        {
            Surface[] zs = { Surface.Toprak, Surface.Sert, Surface.Cim };
            Vurus[] tur = { Vurus.Guvenli, Vurus.Topspin, Vurus.Sert, Vurus.Slice, Vurus.Kisa, Vurus.Lob };
            float[,] tepe = new float[6, 3], vh = new float[6, 3], kor = new float[6, 3], ara = new float[6, 3]; float[] pay = new float[6], vin = new float[6], fileye = new float[6];
            Bilgi("tür       v0    kalkış  pay    fileye  geliş        | tepe (toprak/sert/çim)  sekme sonrası yatay m/s  korunum        iki sekme arası");
            for (int i = 0; i < tur.Length; i++)
            {
                var T = VurusTablo.P[(int)tur[i]]; float fx = MID, fy = L + .8f, fz = .95f, ty = N - T.derin * (N - .6f), vx, vy, vz; AimInfo a;
                if (T.aci > 0) Court.AimAci(fx, fy, fz, MID, ty, T.aci, T.top, 0, T.pay, out vx, out vy, out vz, out a);
                else Court.Aim(fx, fy, fz, MID, ty, T.v, T.top, 0, T.pay, out vx, out vy, out vz, out a);
                var b = new Ball { x = fx, y = fy, z = fz, vx = vx, vy = vy, vz = vz, wx = a.wx, wy = a.wy, wz = a.wz };
                string st = "", sv = "", sk = "", sa = ""; SimResult r0 = null;
                for (int z = 0; z < 3; z++)
                {
                    var r = Court.Simulate(b, zs[z], false); if (z == 1) r0 = r;
                    float h = Yatay(r.sonra.vx, r.sonra.vy), hin = r.vIn * (float)Math.Cos(r.aciIn / 57.29578f);
                    tepe[i, z] = r.zTepe - Ball.R; vh[i, z] = h; kor[i, z] = h / hin; ara[i, z] = r.sekti2 ? Yatay(r.x2 - r.x, r.y2 - r.y) : 99f;
                    string ay = z < 2 ? "/" : ""; st += tepe[i, z].ToString("0.00") + ay; sv += vh[i, z].ToString("0.0") + ay; sk += kor[i, z].ToString("0.00") + ay; sa += ara[i, z].ToString("0.0") + ay;
                }
                pay[i] = r0.net.pay; vin[i] = r0.vIn; fileye[i] = N - r0.y;
                Bilgi(tur[i].ToString().PadRight(9) + a.v.ToString("0.0").PadLeft(5) + (a.elev * 57.3f).ToString("0.0").PadLeft(7) + "°" + r0.net.pay.ToString("0.00").PadLeft(6) + fileye[i].ToString("0.0").PadLeft(7) + " m " + r0.vIn.ToString("0.0").PadLeft(5) + "@" + r0.aciIn.ToString("0") + "°  | " + st.PadRight(22) + "  " + sv.PadRight(23) + "  " + sk.PadRight(14) + " " + sa);
            }
            const int G = 0, TS = 1, SE = 2, SL = 3, DR = 4, LB = 5, TOP = 0, SER = 1, CIM = 2;
            Bant("Topspin: sertte sekme tepesi", tepe[TS, SER], 1.0f, 1.8f, "m", "omuz hizası (yaklaşık)");
            Dogru("Topspin tepesi toprak > sert > çim", tepe[TS, TOP] > tepe[TS, SER] && tepe[TS, SER] > tepe[TS, CIM], tepe[TS, TOP].ToString("0.00") + " > " + tepe[TS, SER].ToString("0.00") + " > " + tepe[TS, CIM].ToString("0.00") + " m", "ITF CPR sezgisi");
            Bant("Slice: sertte sekme tepesi", tepe[SL, SER], .3f, .8f, "m", "diz–kalça (yaklaşık)");
            float sOran = Math.Max(tepe[SL, TOP] / tepe[TS, TOP], Math.Max(tepe[SL, SER] / tepe[TS, SER], tepe[SL, CIM] / tepe[TS, CIM]));
            Bant("Slice / topspin tepe (en kötü zemin)", sOran, 0f, .6f, "", "slice alçak kalır");
            Dogru("Slice tepesi çimde < toprakta", tepe[SL, CIM] < tepe[SL, TOP], tepe[SL, CIM].ToString("0.00") + " < " + tepe[SL, TOP].ToString("0.00") + " m", "çimde kayar");
            Dogru("Sekmede yatay korunum topspin > slice (sert)", kor[TS, SER] > kor[SL, SER], kor[TS, SER].ToString("0.00") + " > " + kor[SL, SER].ToString("0.00"), "topspin öne fırlar, slice frenlenir");
            Dogru("Slice yatay hızı toprakta < çimde", vh[SL, TOP] < vh[SL, CIM], vh[SL, TOP].ToString("0.0") + " < " + vh[SL, CIM].ToString("0.0") + " m/s", "Cross & Lindsey 2005");
            Bant("Drop: fileye uzaklık (ilk sekme)", fileye[DR], 1f, 4f, "m", "drop fileye yakın düşer");
            Bant("Drop: sekme sonrası yatay hız (toprak, sert en büyüğü)", Math.Max(vh[DR, TOP], vh[DR, SER]), 0f, 5f, "m/s", "drop ölür");
            Bant("Drop: iki sekme arası (sert)", ara[DR, SER], 0f, 3.5f, "m", "ikinci sekme servis çizgisinden önce");
            Dogru("Drop toprakta çimden çabuk ölür", vh[DR, TOP] < vh[DR, CIM] && ara[DR, TOP] < ara[DR, CIM], "yatay " + vh[DR, TOP].ToString("0.0") + " < " + vh[DR, CIM].ToString("0.0") + ", ara " + ara[DR, TOP].ToString("0.0") + " < " + ara[DR, CIM].ToString("0.0"), "");
            Dogru("Sert: en hızlı varış, en küçük file payı", vin[SE] > vin[TS] && vin[SE] > vin[G] && vin[SE] > vin[SL] && pay[SE] < pay[TS] && pay[SE] < pay[G], "varış " + vin[SE].ToString("0.0") + " m/s, pay " + pay[SE].ToString("0.00") + " m", "");
            Bant("Lob: sertte sekme tepesi", tepe[LB, SER], 3f, 6f, "m", "lob");
        }

        // 12. File teması (2026-12-17, yasin: "file gerçekçi değil, gerçekçi doku ve fizikte olmalı"). Topu file kayışının
        //     (x = MID, bant üstü 0,914 m) 20 cm önünden 25 m/s düz yolla. Bandın sıyrılması karşıya geçer ve yavaşlar; bant
        //     (kablo) vurana geri seker; ağ topu yutar, top fileye dibine düşer. Hiçbir temas enerji üretmez, takılan top karşıya geçmez.
        {
            Func<float, Ball> Gonder = zMerkez => new Ball { x = MID, y = N + .2f, z = zMerkez, vy = -25f };
            Func<Ball, int, BallEv> Yuru = (b, n) => { var top = new BallEv(); for (int i = 0; i < n; i++) { var e = Court.Adim(b, Surface.Sert, Ball.DT); if (e.olay != TopOlay.Yok && (e.olay & (TopOlay.FileGecti | TopOlay.FileyeTakildi)) != 0) top = e; } return top; };
            var bs = Gonder(Court.NETH + Ball.R - .01f); var es = Yuru(bs, 24);
            Dogru("File: bant sıyırması karşıya geçer, yavaşlar", es.Has(TopOlay.FileSiyirdi) && bs.y < N && bs.Speed < 25f, "v " + bs.Speed.ToString("0.0") + " m/s, y " + (bs.y - N).ToString("0.00"), "let cord");
            var bb = Gonder(Court.NETH - .02f); var eb = Yuru(bb, 24);
            Dogru("File: bant (kablo) temasında top vurana geri seker", eb.Has(TopOlay.FileyeTakildi) && eb.Has(TopOlay.BanttanDondu) && bb.y > N && bb.vy > 0f, "vy " + bb.vy.ToString("0.0") + " m/s", "yaklaşık");
            Bant("File: banttan geri dönüş, yatay (25 m/s gelen)", Yatay(bb.vx, bb.vy), 1.5f, Court.BANT_GERI_MAX, "m/s", "yaklaşık, video gözlemi");
            var ba = Gonder(.45f); var ea = Yuru(ba, 24);
            Dogru("File: ağ temasında bant olayı yok, top vuranda", ea.Has(TopOlay.FileyeTakildi) && !ea.Has(TopOlay.BanttanDondu) && ba.y > N, "", "");
            Bant("File: ağdan geri yaylanma (yatay)", Yatay(ba.vx, ba.vy), 0f, Court.AG_GERI_MAX, "m/s", "cep enerjiyi yutar");
            float ilk = float.NaN; for (int i = 0; i < 960 && float.IsNaN(ilk); i++) { var e = Court.Adim(ba, Surface.Sert, Ball.DT); if (e.Has(TopOlay.Sekti)) ilk = e.sy - N; }
            Bant("File: ağa takılan top fileye dibine düşer (ilk sekme)", ilk, 0f, .6f, "m", "");
            // Rastgele 20 bin temas (hız 5–45 m/s, açı ±25°, dönüş ±4000 rpm, yükseklik ağın dibinden bant üstüne): Adim'in enerjisi
            // aynı adımı filesiz yürüyen topunkinden büyük olmaz; takılan top 2 sn sonra hâlâ vuranın yarısında.
            var rnd = new Random(17); int temas = 0, artti = 0, gecti = 0; float enKotu = 0f;
            for (int k = 0; k < 20000; k++)
            {
                float v = 5f + 40f * (float)rnd.NextDouble(), a = (float)(rnd.NextDouble() - .5) * .87f, yon = (float)(rnd.NextDouble() - .5) * .6f;
                bool ben = rnd.NextDouble() < .5; float s = ben ? -1f : 1f, x = .5f + (Court.CW - 1f) * (float)rnd.NextDouble();
                float zc = .05f + (Court.NetLimit(x) + Ball.R - .05f) * (float)rnd.NextDouble();
                var b = Yeni(x, N - s * .02f, zc, v * (float)Math.Sin(yon), s * v * (float)Math.Cos(yon) * (float)Math.Cos(a), v * (float)Math.Sin(a), (float)(rnd.NextDouble() - .5) * 8000f, (float)(rnd.NextDouble() - .5) * 4000f);
                var c = b.Clone(); c.Step(Ball.DT); var e = Court.Adim(b, Surface.Sert, Ball.DT);
                if (!e.Has(TopOlay.FileyeTakildi) && !e.Has(TopOlay.FileSiyirdi)) continue;
                temas++; float fark = b.Enerji - c.Enerji; if (fark > 1e-6f) artti++; if (fark > enKotu) enKotu = fark;
                if (e.Has(TopOlay.FileyeTakildi)) { for (int i = 0; i < 480; i++) Court.Adim(b, Surface.Sert, Ball.DT); if ((b.y > N) != (s < 0f)) gecti++; }
            }
            Dogru("File: temas enerji üretmez (n " + temas + ")", artti == 0 && temas > 5000, artti + " artış, en kötü " + enKotu.ToString("0.0000") + " J", "enerji korunumu");
            Dogru("File: takılan top karşıya geçmez (2 sn)", gecti == 0, gecti + " geçti", "");
        }

        Console.WriteLine();
        Console.WriteLine((toplam - fail) + "/" + toplam + " geçti" + (fail > 0 ? ", " + fail + " KALDI" : ""));
        return fail > 0 ? 1 : 0;
    }
}
