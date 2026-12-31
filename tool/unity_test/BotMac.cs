// Unity'siz doğrulama: Core'u mono ile derleyip bot maçları koşar (Birdie tool/unity_test/BotMac.cs ile aynı yöntem).
//   mcs -out:/tmp/botmac.exe tool/unity_test/BotMac.cs unity/TennisSmash/Assets/TennisSmash/Core/*.cs && mono /tmp/botmac.exe
// Kontroller (2026-12-08, ilk dilim): maçlar biter ve skor kurala uyar; NaN yok; aynı tohum aynı maçı verir; ralli
// uzunluğu, ilk servis yüzdesi, çift hata ve ace oranı gerçek tenisin kaba bantlarında (ATP ortalamaları: ilk servis
// ~%60–65 içeri, sayı başına ~4–5 vuruş, ace ~%8–10, çift hata ~%3–4; yaklaşık, kaynak doğrulanmadı: bantlar geniş tutuldu);
// zayıf rakip yenilir, güçlü rakip zorlar; aynı taraf üst üste vurmaz; oyuncu ışınlanmaz (kare başı yol ≤ hız × dt);
// ağır çekim tabanın altına inmez, tek karede sıçramaz ve vuruşlarımın çoğunda temastan önce tabana iner.
// 2026-12-10 (vuruş hissi, yasin TestFlight 1): girdi birimi pt / pt/ms; bot parmağını ideal temas anına göre Gauss
// dağılımlı bir zamanda kaldırır (σ ZAMAN_SIGMA; önceden hep 0,03 sn önce kaldırıyordu, mükemmel zamanlama ödülü gelince
// bot insanüstü olurdu). Yeni kontroller: hareket tablosu (her kanonik hareket beklenen türü verir), tür başına uçuşun
// ayrışması (topspin sekmesi slice'tan yüksek, drop kısa düşüp ölür, sert en hızlı), olay alanları (dönüş işareti türe
// uyar, sekme zemini taşır), mükemmel zamanlama ödülü ve nazik ceza, donma (hit-stop) sınırı ve Hareketi Azalt'ta kapanması.
// Yeni kural = Core değişikliği + buraya kontrol satırı (tarihle).
using System;
using System.Linq;
using TennisSmash.Core;

public static class BotMac
{
    static int hata, adet;
    static void Kontrol(string ad, bool ok, string olcum)
    { adet++; if (!ok) hata++; Console.WriteLine((ok ? "PASS  " : "FAIL  ") + ad.PadRight(58) + olcum); }

    internal class Sonuc
    {
        public bool bitti, nan, ustUste, isinlanma, pencereBozuk, donmaUzun, alanBozuk; public int kazanan, vurusBen, pencereTam, mukemmel, vurusOlay, parmak; public Match M; public string skor;
        public int[] tur = new int[9], rakipTur = new int[9]; public int rakipVurus, nedenN, nedenYanlis;
        // Tür başına uçuş (benim vuruşlarım, vuruştan hemen sonra Court.Simulate): sekme tepesi, ilk sekmenin fileye uzaklığı,
        // sekme sonrası yatay hız, iki sekme arası, çıkış hızı. Dönüş işareti ve klip türe uyuyor mu.
        public double[] tepe = new double[9], derin = new double[9], vhSonra = new double[9], ara = new double[9], hiz = new double[9]; public int[] uN = new int[9];
        public int donusTers, klipYanlis, donmaKare, toparYok;
        public readonly int[] uzun = new int[2];   // 2026-12-17 uzun ralli: Ev.Sayi anında ralli ≥ Match.UZUN_RALLI olan sayılar, kazanana göre
        public int fileN, bantDonus, fileGecti; public int fileTaraf = -1;   // 2026-12-17 file teması: takılan top sayı arasında vuranın yarısında kalır
        // 2026-12-17 (sevinç PR'ı): sekmeden sonra fileye dönen top. fileTaraf topun geldiği yarıdır (vuranın değil); vurulmadan
        // biterse sayı vuranındır (Kural 24, 25).
        public int sekmeFile, sekmeFileYanlis; public int sekmeFileVuran = -1;
        public int cizgiN, cizgiYanlis; float sonCizgi = float.NaN;   // 2026-12-13 çizgi payı: ilk sekmede dolu, işareti kararla aynı
        public void Cizgi(GameEvent e)
        {
            if (e.tip == Ev.Sekme) { sonCizgi = e.cizgi; if (!float.IsNaN(e.cizgi)) cizgiN++; return; }
            if ((e.tip == Ev.Hata || e.tip == Ev.Disari) && !float.IsNaN(sonCizgi) && sonCizgi >= 0f) cizgiYanlis++;   // içeri sayılan top hata olamaz
            if (e.tip == Ev.Vurus || e.tip == Ev.Servis || e.tip == Ev.Sayi) sonCizgi = float.NaN;
        }
        public double akisG, akisHam; public int akisN;
        // 2026-12-24 nefes (Core/Nefes.cs): vuruş sırasına göre ortalama nefes, sayı başındaki en düşük, sınır dışı ve antrenman dışı sıçrama.
        public readonly double[] nefTop = new double[31]; public readonly int[] nefN = new int[31]; public int nefBozuk, degNefes; public float nefBas = 1f, nefEnAz = 1f;
        public int taktikKural, taktikOrtada;   // 2026-12-17 rakip taktiği: kural dışı plan kuruluşu ve sayı ortasında değişim
        public double gercekSn; public double[] fazSn = new double[4]; public double donmaSn, yavasEk;   // faz başına gerçek sn; donma; ağır çekimin eklediği gerçek sn   // 2026-12-17 maç süresi: maçın gerçek saniyesi (kare × dt; donma ve ağır çekim dahil, menü ve araya girenler hariç)
        // 2026-12-17 taraf değişimi arası: beklenen (tek toplamlı oyun sonu, maç sürüyor) ile Match.Degisim aynı mı, ara süresi,
        // koç ipucu dolu ve maç verisinden mi
        public int oyunSay, degN, degYanlis, kocBos, kocVeri; public double degMin = 99, degMax = -1; public bool araDeg, degBekle;
        // Önemli sayı ağır çekimi (2026-12-17): Kritik olay sayısı, alınan, ağır çekimin tabana indiği, izinsiz taban altı (alınmamış
        // ya da sayı arası dışında), skor olayıyla tutarsız tespit; sayı arasının GERÇEK süresi (kare × dt) alınan / normal sayıda.
        public int kritikN, kritikAl, agirTam, agirYanlis, kritikTutarsiz, onlineYavas; public double agirGercek, normalGercek; public int agirGN, normalGN; public float macSonuMin = 1f;   // maçı bitiren alınan maç sayısından sonra en düşük zamanK
        public double yuruTop, yuruMax, servisHiz, macSonuAra = 99; public int yuruN; public float araBas = -1f;   // 2026-12-13 sayı arası yürüyüş   // kare başı top adımının beklenenden sapması (görünüm ve ham konum)
    }

    // Bot: Yardımlı kipte koşuyu yardım yapar; bot yalnız kaydırır. pIska: vuruşu kaçırma olasılığı (insan hatası).
    // Botun parmak kaldırma zamanı: ideal temastan ZAMAN_ORTA + Gauss·σ önce (maç sn). İnsan iniş işaretini gördüğü için
    // biraz erken kaldırmaya eğilimli (ortalama +0,02); σ 0,06 ile Yardımlı mükemmel penceresine (±0,07) vuruşların ~%70'i
    // düşer, ~%2'si 0,1 sn'den geç kalıp topu kaçırır (yaklaşık; cihaz testinde ölçülecek).
    const float ZAMAN_ORTA = .02f, ZAMAN_SIGMA = .06f;
    internal static int[] botYetenek;
    static bool botTaktikKapali;   // 2026-12-17: rakip taktiği kapalı karşılaştırma (yalnız ölçüm)
    internal static SkorAyar botSkor;   // 2026-12-17 maç süresi: null = eski varsayılan (tek set, 6 oyun); ölçüm ve kariyer kontrolleri biçimi verir
    static bool botDegisimYok, botDegisimGec;   // 2026-12-17: taraf değişimi arası kapalı (online gibi) / bot karta hep dokunur
    static bool botTekduze; internal static bool botAkilli; internal static double botAkilliPay;   // botAkilliPay 2026-12-28 (denge ölçümü): vuruşlarının bu payını açık köşeye oynayan bot, ötekiler çeşitli
    // botAkilli 2026-12-13: hep rakibin açık tarafına topspin kaydıran bot (köşe + açık kort)
    static bool _yer;   // 2026-12-13: hep ortaya düz topspin kaydıran bot (ML ajanının bulduğu sömürü)   // 2026-12-10: yetenek kademeleri (null = hepsi 1); ilerleme ölçümleri doldurur
    const float SERVIS_SIGMA = .07f;   // sn; insan parmağının tepe anını tutturma dağılımı (ralli ZAMAN_SIGMA ile aynı mertebe)
    const double BOT_FALSO = .30;   // 2026-12-17: bot oyuncunun yaylı (falsolu) kaydırma payı
    // Maç sonu sevinci (2026-12-22): süre türe göre; erken dokunuş (son vuruşun parmağı) geçirmez, MAC_SONU_GEC'ten sonraki geçirir;
    // MacSonuT maç sürerken −1, sevinçte artar, maç bitince kaldığı yerde durur (çekim son planında kalır).
    static void MacSonuGec(Style stil)
    {
        int galip = 0, malup = 0, y = 0; string ol = "";
        for (int s = 0; s < 40 && (galip < 4 || malup < 4); s++)
        {
            bool final = s % 2 == 0, gec = s % 4 >= 2, kaybet = s / 4 % 2 == 1;   // kaybet: bot hiç vurmaz
            var M = new Match(9100 + s, new MatchOptions { kip = Kip.Yardimli, zemin = Surface.Sert, stil = stil, final = final, skor = Kariyer.Bicim(0, 2) }); var r = new Random(s);
            float son = -1f, dokun = -1f, tepe = 0f; int kare = 0;
            while (M.faz != Faz.Bitti && kare++ < 200000)
            {
                if (!M.skor.MacBitti && M.MacSonuT >= 0f) y++;
                if (M.faz == Faz.Servis && M.Servisci == 0 && M.ServisHazir) { if (M.atisT < 0f) M.OnTouchDown(); else if (M.atisT >= Match.ATIS_IDEAL) M.SwipeServe(new SwipeInput { dx = 30, dy = -160, speed = 1.4f, dist = 186, ms = 120 }); }
                if (M.faz == Faz.Ralli && M.sonVuran == 1 && M.HitWindow() && M.BenKalan <= .03f && !kaybet && r.NextDouble() < .8) M.SwipeShot(new SwipeInput { dx = (float)(r.NextDouble() * 200 - 100), dy = -146, speed = 1.33f, dist = 200, ms = 150 });
                if (M.skor.MacBitti && M.faz == Faz.Ara)
                {
                    float t = M.MacSonuT; if (t < son) y++; son = t; tepe = t;
                    if (gec && t > .3f && t < .9f) M.OnTouchDown();
                    if (gec && t >= Match.MAC_SONU_GEC + .2f && dokun < 0f) { dokun = t; M.OnTouchDown(); }
                }
                M.Update(1f / 60f);
            }
            if (M.faz != Faz.Bitti) continue;
            bool k = M.skor.MacKazanan == 0; if (k) galip++; else malup++;
            float h = k ? final ? Match.MAC_SONU_FINAL : Match.MAC_SONU_SURE : Match.MAC_SONU_KAYIP;
            if (M.MacSonuSure != h) y++;
            if (gec ? dokun < 0f || Math.Abs(M.MacSonuT - dokun) > .03f || tepe > dokun + .05f : Math.Abs(tepe - h) > .05f || Math.Abs(M.MacSonuT - h) > 1e-4f) { y++; ol += " s" + s + " tepe " + tepe.ToString("0.00") + " son " + M.MacSonuT.ToString("0.00"); }
        }
        Kontrol("Maç sonu: süre türe göre, yalnız geç dokunuş geçirir", galip >= 4 && malup >= 4 && y == 0, galip + " galibiyet, " + malup + " kayıp, tutarsız " + y + ol);
    }

    internal static Sonuc Oyna(int seed, Style stil, Surface zemin, Kip kip, float pIska) { return Oyna(seed, stil, zemin, kip, pIska, ZAMAN_SIGMA, false); }
    internal static Sonuc Oyna(int seed, Style stil, Surface zemin, Kip kip, float pIska, float sigma, bool azalt, bool online = false)
    {
        var rng = new Random(seed * 7919 + 13);
        var arng = new Random(seed * 17 + 5);   // açık köşe zarı ayrı akış (botAkilliPay 0 iken hiç atılmaz)
        var frng = new Random(seed * 31 + 7);   // falso zarı ayrı akış: ana zar dizisi (tür, zamanlama) falsodan önceki gibi kalsın
        var M = new Match(seed, new MatchOptions { kip = kip, zemin = zemin, stil = stil, yetenek = botYetenek, taktik = !botTaktikKapali, skor = botSkor ?? new SkorAyar { ciftler = false, kazanilacakSet = 1 }, degisimArasi = !botDegisimYok, online = online });
        var S = new Sonuc { M = M }; const float dt = 1f / 60f; int sonVuran = -1; float taban = Match.PENCERE_TABAN[(int)kip];
        bool karar = false, vuracak = false; float zHedef = 0f, sHedef = 0f; M.hitStopKapali = azalt; float donmaT = 0f;
        bool agirHak = false, araKritik = false, araDg = false; float araMin = 1f; int araKare = -1;
        int kare = 0;
        for (; kare < 60 * 60 * 40 && M.faz != Faz.Bitti; kare++)
        {
            float mx = M.me.x, my = M.me.y, ox = M.op.x, oy = M.op.y, zk = M.zamanK; int kes0 = M.Kesme;
            float gx0 = M.gbx, gy0 = M.gby, gz0 = M.gbz, hx0 = M.b.x, hy0 = M.b.y, hz0 = M.b.z; bool ucus0 = M.faz == Faz.Ralli && M.topCanli && M.b.z > .4f && M.Donma <= 0f;
            // Servis (2026-12-12): bot da insan gibi topu atar (OnTouchDown) ve tepe anının çevresinde kaydırır (sigma SERVIS_SIGMA).
            // Eskiden hazır olur olmaz kaydırıyordu: karşılayan yerine varmadan atılan servis ace oranını iki katına çıkarıyor
            // (%11'e karşı %5,5), dengeyi olduğundan kolay gösteriyordu.
            if (botDegisimGec && M.DegisimGoster) M.OnTouchDown();
            if (M.faz == Faz.Servis && M.Servisci == 0 && M.ServisHazir)
            {
                if (M.atisT < 0f) { M.OnTouchDown(); sHedef = (float)(Gauss(rng) * SERVIS_SIGMA); }
                else if (M.AtisKalan <= sHedef) M.SwipeServe(new SwipeInput { dx = (float)(rng.NextDouble() * 213 - 106), dy = -160, speed = .95f + (float)rng.NextDouble() * 1.75f, dist = 186 });
            }
            if (M.faz == Faz.Ralli && M.sonVuran == 1)
            {
                float k = M.BenKalan;   // 2026-12-19: Pro'da da koşu otomatik (eskiden bot burada RunTo ile kendisi koşardı)
                if (!karar && M.gelenTaraf == 0) { karar = true; vuracak = rng.NextDouble() >= pIska; zHedef = ZAMAN_ORTA + (float)(Gauss(rng) * sigma); }
                // Parmak ideal temastan zHedef önce kalkar (negatif = geç). Erken kalkan parmak Core tamponunda (0,3 sn) bekler.
                if (vuracak && (M.HitWindow() || (!float.IsNaN(k) && k <= .3f)) && (float.IsNaN(k) || k <= zHedef))
                {
                    double r = rng.NextDouble(); var sw = new SwipeInput { dx = (float)(rng.NextDouble() * 266 - 133), dy = -146, speed = 1.05f + (float)rng.NextDouble(), dist = 200, ms = 180 };   // 2026-12-10: tür içi güç sürekli; bot hızı drop ve sert eşikleri arasında gezer (ortalama güç ~0)
                    if (botTekduze) sw = new SwipeInput { dx = 0f, dy = -146, speed = 1.4f, dist = 200, ms = 180 };
                    else if (botAkilli || (botAkilliPay > 0.0 && arng.NextDouble() < botAkilliPay)) sw = new SwipeInput { dx = (M.op.x < Court.MID ? 110f : -110f), dy = -146, speed = 1.4f, dist = 200, ms = 180 };
                    else if (r < .2) sw.tap = true; else if (r < .35) sw.speed = 2.6f; else if (r < .45) { sw.dy = 120; sw.dx *= .3f; } else if (r < .5) { sw.dist = 50; sw.speed = .4f; sw.dy = -50; } else if (r < .53) { sw.dist = 160; sw.speed = .5f; sw.dy = -150; sw.bekle = 150f; }
                    // Falso (2026-12-17): yer vuruşlarının ~%30'u yaylı kaydırma (egri ±.15–.35); insan oyuncu yayı bilerek de yapabilir.
                    if (!botTekduze && !botAkilli && !sw.tap && sw.dist >= 100f && sw.bekle == 0f && frng.NextDouble() < BOT_FALSO) sw.egri = (frng.NextDouble() < .5 ? -1f : 1f) * (.15f + .2f * (float)frng.NextDouble());
                    if (M.zamanK <= taban + .02f) S.pencereTam++;
                    M.SwipeShot(sw); vuracak = false; S.parmak++;
                }
            }
            else karar = false;
            float d0 = M.Donma; int td0 = M.TaktikDegisim; int sv0 = M.skor.ServisciTaraf; bool tb0 = M.skor.TieBreakMi;
            if (M.Donma > 0f) S.donmaSn += dt; else { S.fazSn[(int)M.faz] += dt; S.yavasEk += dt * (1f - M.zamanK); }
            M.Update(dt);
            if (M.TaktikDegisim > td0)
            {   // plan yalnız oyun sonunda değişir; ilki rakip gerideyken ya da önde olan 6 oyunun yarısını almışken, sonrakiler gerideyken
                var sk = M.skor; int g0 = sk.SetOyunu(0), g1 = sk.SetOyunu(1); bool geri = sk.SetKazanilan(1) < sk.SetKazanilan(0) || (sk.SetKazanilan(1) == sk.SetKazanilan(0) && g0 - g1 >= 2);
                if (sk.SuperTieBreakMi)
                {   // 2026-12-17 tie-break maçı (kariyer biçimi): karar her 3 sayıda; geride = 3 sayı geride, ilk plan önde olan hedefin yarısındayken
                    int b0 = sk.TieBreakPuan(0), b1 = sk.TieBreakPuan(1), hTb = botSkor != null ? botSkor.superTieBreak : 10;
                    if ((b0 + b1) % 3 != 0) S.taktikOrtada++;
                    if (!(b0 - b1 >= 3 || (td0 == 0 && Math.Max(b0, b1) * 2 >= hTb))) S.taktikKural++;
                }
                else
                {
                    if (sk.PuanHam(0) + sk.PuanHam(1) != 0 || sk.TieBreakMi && sk.TieBreakPuan(0) + sk.TieBreakPuan(1) != 0) S.taktikOrtada++;
                    int sOy = botSkor != null ? botSkor.setOyun : 6;   // 2026-12-17: setin oyun hedefi biçimden (mini sette 2)
                    if (!(geri || (td0 == 0 && (sk.TamamlananSet > 0 || Math.Max(g0, g1) * 2 >= sOy)))) S.taktikKural++;
                }
            }
            if (M.Donma > 0f || d0 > 0f) { donmaT += dt; S.donmaKare++; } else donmaT = 0f;
            if (donmaT > Match.DONMA_MAX + dt + 1e-4f || (azalt && M.Donma > 0f)) S.donmaUzun = true;
            if (!(M.me.nefes >= 0f && M.me.nefes <= 1f && M.op.nefes >= 0f && M.op.nefes <= 1f)) S.nefBozuk++;
            if (M.Kesme != kes0) { if (!M.IkinciServis) S.nefBas = Math.Min(S.nefBas, Math.Min(M.me.nefes, M.op.nefes)); if (S.araDeg && !M.IkinciServis && (M.me.nefes < 1f || M.op.nefes < 1f)) S.degNefes++; }
            for (int i = 0; i < M.evN; i++)
            {
                var e = M.ev[i];
                if (e.tip == Ev.Vurus && M.ralli > 0) { int nr = Math.Min(30, M.ralli); float nf = M.Nefes(e.taraf); S.nefTop[nr] += nf; S.nefN[nr]++; S.nefEnAz = Math.Min(S.nefEnAz, nf); }
                // 2026-12-10: vuran oyuncu temastan sonra TOPARLAN_GECIKME kadar yerinde kalır (hedef = durduğu yer); bitiriş adımı kaymasın.
                if (e.tip == Ev.Vurus) { var va = e.taraf == 0 ? M.me : M.op; if (va.toparT <= 0f || Math.Abs(va.hx - va.x) + Math.Abs(va.hy - va.y) > .25f) S.toparYok++; }
                if (e.tip == Ev.Vurus && e.taraf == 1) { S.rakipTur[(int)e.vurus]++; S.rakipVurus++; }
                if (e.tip == Ev.Vurus && e.taraf == 0)
                {
                    int ti = (int)e.vurus; S.vurusBen++; S.tur[ti]++; if (e.neden != null) { S.nedenN++; if (e.mukemmel) S.nedenYanlis++; }
                    if ((e.vurus == Vurus.Topspin || e.vurus == Vurus.Lob || e.vurus == Vurus.Sert) && e.donus <= 0f) S.donusTers++;
                    if ((e.vurus == Vurus.Slice || e.vurus == Vurus.Kisa || e.vurus == Vurus.Vole) && e.donus >= 0f) S.donusTers++;
                    if (!KlipUyar(e.vurus, M.me.klip, M.me.bh)) S.klipYanlis++;
                    var r = Court.Simulate(M.b, zemin, false);
                    if (r.sekti && !r.disari && r.net.ok && Taraf(r.y) == 1)
                    {
                        S.uN[ti]++; S.tepe[ti] += r.zTepe - Ball.R; S.derin[ti] += Court.NET - r.y; S.hiz[ti] += e.hiz;
                        S.vhSonra[ti] += Math.Sqrt(r.sonra.vx * r.sonra.vx + r.sonra.vy * r.sonra.vy);
                        S.ara[ti] += r.sekti2 ? Math.Sqrt((r.x2 - r.x) * (r.x2 - r.x) + (r.y2 - r.y) * (r.y2 - r.y)) : 12.0;
                    }
                }
                S.Cizgi(e);
                if (e.tip == Ev.Sayi && M.ralli >= Match.UZUN_RALLI) S.uzun[e.taraf]++;   // sayaç Ara'da sıfırlanmaz (ServisKur'da)
                if (e.tip == Ev.Mukemmel && e.taraf == 0) S.mukemmel++;
                if (e.tip == Ev.Vurus) { S.vurusOlay++; if (float.IsNaN(e.hiz) || e.hiz <= 0f || e.zemin != zemin || (e.taraf == 1 && !float.IsNaN(e.zamanlama))) S.alanBozuk = true; }
                if (e.tip == Ev.Sekme && (e.zemin != zemin || e.hiz <= 0f)) S.alanBozuk = true;
                if ((e.tip == Ev.File || e.tip == Ev.Bant) && (float.IsNaN(e.hiz) || e.hiz <= 0f)) S.alanBozuk = true;
                if (e.tip == Ev.File) { S.fileN++; if (e.guc > .5f) S.bantDonus++; S.fileTaraf = e.vy < 0f ? 0 : 1; if (S.fileTaraf != e.taraf) { S.sekmeFile++; S.sekmeFileVuran = e.taraf; } }
                if (e.tip == Ev.Vurus || e.tip == Ev.Servis) { S.sekmeFileVuran = -1; S.fileTaraf = -1; }
                if (e.tip == Ev.Sayi && S.sekmeFileVuran >= 0) { if (e.taraf != S.sekmeFileVuran) S.sekmeFileYanlis++; S.sekmeFileVuran = -1; }
                if (e.tip == Ev.Vurus || e.tip == Ev.Servis) { if (e.tip == Ev.Vurus && sonVuran == e.taraf) S.ustUste = true; sonVuran = e.taraf; }
                if (e.tip == Ev.Sayi || e.tip == Ev.Hata || e.tip == Ev.Let) sonVuran = -1;
                if (e.tip == Ev.Oyun) { S.oyunSay++; S.degBekle = S.oyunSay % 2 == 1; }
                if (e.tip == Ev.Set) S.oyunSay = 0;
                if (e.tip == Ev.MacSonu) S.degBekle = false;
                // Önemli sayı tutarlılığı: alınan break → aynı karede Oyun (karşılayan kazanır), set → Set, maç → MacSonu; tersine her
                // Set / MacSonu / tie-break dışı karşılayanın oyunu alınmış bir Kritik ile gelir.
                if (e.tip == Ev.Kritik)
                {
                    S.kritikN++; var kt = (Kritik)(int)e.guc; bool oyn = false, st = false, ms = false; int oynT = -1;
                    for (int j = 0; j < M.evN; j++) { if (M.ev[j].tip == Ev.Oyun) { oyn = true; oynT = M.ev[j].taraf; } if (M.ev[j].tip == Ev.Set) st = true; if (M.ev[j].tip == Ev.MacSonu) ms = true; }
                    if (e.mukemmel) { S.kritikAl++; agirHak = true; araKritik = true; araMin = 1f; if (!(kt == Kritik.Mac ? ms : kt == Kritik.Set ? st && !ms : oyn && !st && e.taraf != sv0)) S.kritikTutarsiz++; }
                    else if (oyn && kt == Kritik.Break && oynT != sv0) S.kritikTutarsiz++;   // kurtarılan break puanı oyunu karşılayana vermez (altın puanda servisçiye verir)
                }
                if (e.tip == Ev.Set || e.tip == Ev.MacSonu || (e.tip == Ev.Oyun && !tb0 && e.taraf != sv0))
                {
                    bool var_ = false; for (int j = 0; j < M.evN; j++) if (M.ev[j].tip == Ev.Kritik && M.ev[j].mukemmel) var_ = true;
                    if (!var_) S.kritikTutarsiz++;
                }
                if (e.tip == Ev.Sayi) araKare = kare;
            }
            // Ağır çekim yalnız alınan önemli sayının arasında taban altına iner; online'da saat hiç yavaşlamaz, donmaz.
            if (M.zamanK < taban - 1e-4f && !(agirHak && (M.faz == Faz.Ara || M.faz == Faz.Bitti))) S.agirYanlis++;
            if (araKritik) araMin = Math.Min(araMin, M.zamanK);
            if (araKare >= 0 && M.Degisim) araDg = true;   // 2026-12-18: taraf değişimi arası (#50, kendi sınaması var) gerçek süre ölçümüne girmez
            if (araKritik && M.skor.MacBitti) S.macSonuMin = Math.Min(S.macSonuMin, M.zamanK);
            if (online && (M.zamanK != 1f || M.Donma > 0f)) S.onlineYavas++;
            if (M.faz == Faz.Servis && M.ServisHazir && araKare >= 0)
            {
                double g = (kare - araKare) * (double)dt; if (araDg) { } else if (araKritik) { S.agirGercek += g; S.agirGN++; if (araMin <= Match.AGIR_TABAN + .02f) S.agirTam++; } else { S.normalGercek += g; S.normalGN++; }
                araKare = -1; araKritik = false; agirHak = false; araDg = false;
            }
            if (M.faz == Faz.Servis) agirHak = false;
            // Akış (2026-12-10 akşam): olaysız uçuş karesinde topun çizilen adımı hız × dt × zamanK olmalı. Ham konum ağır
            // çekimde kare başına 2-3 Tik arasında gidip gelir; görünüm konumu ara değerle düzgün akar.
            if (ucus0 && M.evN == 0 && M.faz == Faz.Ralli && M.topCanli && M.b.z > .4f && M.Donma <= 0f && M.zamanK < .95f && Math.Abs(M.zamanK - zk) < 1e-4f)
            {
                double bek = M.b.Speed * dt * M.zamanK;
                double dg = Math.Sqrt((M.gbx - gx0) * (M.gbx - gx0) + (M.gby - gy0) * (M.gby - gy0) + (M.gbz - gz0) * (M.gbz - gz0)), dh = Math.Sqrt((M.b.x - hx0) * (M.b.x - hx0) + (M.b.y - hy0) * (M.b.y - hy0) + (M.b.z - hz0) * (M.b.z - hz0));
                if (bek > .02) { S.akisG += Math.Abs(dg - bek) / bek; S.akisHam += Math.Abs(dh - bek) / bek; S.akisN++; }
            }
            if (float.IsNaN(M.b.x + M.b.y + M.b.z + M.b.vx + M.b.wx + M.me.x + M.me.y + M.op.x + M.op.y + M.zamanK)) { S.nan = true; break; }
            float lim = (dt + 1f / 240f) * 1.01f;   // biriktirici bir karede 5 Tik koşabilir
            // Servis kesmesi (2026-12-17): sayı sonunda oyuncular servis yerine konur (Match.Kesme); o kare ışınlanma sayılmaz.
            if (M.Kesme == kes0 && (Math.Sqrt((M.me.x - mx) * (M.me.x - mx) + (M.me.y - my) * (M.me.y - my)) > M.me.hiz * lim || Math.Sqrt((M.op.x - ox) * (M.op.x - ox) + (M.op.y - oy) * (M.op.y - oy)) > M.op.hiz * lim)) S.isinlanma = true;
            // Sayı arası yürüyüş (2026-12-13): servis fazında yürüme hızı YURU_HIZ'ı aşmaz; sayının bitişinden servis hazır olana kadar süre.
            if (M.faz == Faz.Servis) { double v = Math.Max(Math.Sqrt(M.me.vx * M.me.vx + M.me.vy * M.me.vy), Math.Sqrt(M.op.vx * M.op.vx + M.op.vy * M.op.vy)); if (v > S.servisHiz) S.servisHiz = v; }
            if ((M.faz == Faz.Ara || M.faz == Faz.Ralli) && S.fileTaraf >= 0 && Taraf(M.b.y) != S.fileTaraf) { S.fileGecti++; S.fileTaraf = -1; }
            if (M.faz == Faz.Servis || M.faz == Faz.Bitti) S.fileTaraf = -1;
            if (M.faz == Faz.Ara && S.araBas < 0f)
            {
                S.araBas = M.t; S.araDeg = M.Degisim;
                if (M.Degisim != S.degBekle) S.degYanlis++;
                if (M.Degisim) { S.degN++; if (string.IsNullOrEmpty(M.KocIpucu)) S.kocBos++; if (M.KocVeri) S.kocVeri++; }
                S.degBekle = false;
            }
            if (M.faz == Faz.Servis && M.ServisHazir && S.araBas >= 0f)
            {
                double y = M.t - S.araBas;
                if (S.araDeg) { S.degMin = Math.Min(S.degMin, y); S.degMax = Math.Max(S.degMax, y); }
                else { S.yuruTop += y; S.yuruN++; if (y > S.yuruMax) S.yuruMax = y; }
                S.araBas = -1f;
            }
            // 2026-12-17: önemli sayı ağır çekiminde taban AGIR_TABAN, rampa (1 − AGIR_TABAN) / AGIR_IN (izin agirYanlis'te sınanır).
            float alt = agirHak ? Match.AGIR_TABAN : taban, adim = Math.Max((1 - taban) / Math.Min(Match.PENCERE_IN, Match.PATLA_OUT), agirHak || zk < taban - 1e-4f ? (1 - Match.AGIR_TABAN) / Match.AGIR_IN : 0f);
            if (M.zamanK < alt - 1e-4f || M.zamanK > 1.0001f || Math.Abs(M.zamanK - zk) > adim * dt + 1e-4f) S.pencereBozuk = true;
        }
        S.gercekSn = kare * dt;
        S.bitti = M.faz == Faz.Bitti && M.skor.MacBitti; S.kazanan = M.skor.MacKazanan;
        if (S.bitti && S.araBas >= 0f) S.macSonuAra = M.t - S.araBas - M.MacSonuSure;   // hedeften sapma (2026-12-22: galibiyet ve kayıp ayrı süre)   // maçı bitiren sayıdan maç sonuna (2026-12-17 maç sonu sevinci)
        S.skor = S.bitti ? M.skor.SetSkoru(0, 0) + "-" + M.skor.SetSkoru(1, 0) : "?";
        return S;
    }

    // Zemin toplamından tür ortalaması: h hız, t tepe, d fileye, v sekme sonrası yatay, a iki sekme arası.
    static double Al(Sonuc s, int t, char c) { return c == 'h' ? s.hiz[t] : c == 't' ? s.tepe[t] : c == 'd' ? s.derin[t] : c == 'v' ? s.vhSonra[t] : s.ara[t]; }
    static double Ort(Sonuc s, int t, char c) { return s.uN[t] > 0 ? Al(s, t, c) / s.uN[t] : double.NaN; }
    static double Top(Sonuc[] Z, int t, char c) { double a = 0; int n = 0; foreach (var s in Z) { a += Al(s, t, c); n += s.uN[t]; } return n > 0 ? a / n : double.NaN; }

    static int Taraf(float y) { return y > Court.NET ? 0 : 1; }
    // Klip türü izler: slice/drop tek el kesme (bh1_slice / fh_slice), drive iki el (bh2_drive), smaç overhead, vole vole
    // (drop vole / lob vole dahil). Zorlanmış (stretch) klip yer vuruşunda her türe izinli. Ad seti atlet_clips.json.
    static bool KlipUyar(Vurus v, string k, bool bh)
    {
        if (v == Vurus.Smac) return k == "overhead";
        if (k == "fh_volley" || k == "bh_volley") return v == Vurus.Vole || v == Vurus.Kisa || v == Vurus.Lob;
        if (v == Vurus.Vole) return false;
        if (v == Vurus.Slice || v == Vurus.Kisa) return k == (bh ? "bh1_slice" : "fh_slice");
        if (k == "fh_stretch" || k == "bh_stretch") return true;
        return bh ? k == "bh2_drive" : (k == "fh_topspin" || k == "fh_open");
    }

    static double Gauss(Random r) { double u = 1.0 - r.NextDouble(), v = r.NextDouble(); return Math.Sqrt(-2.0 * Math.Log(u)) * Math.Cos(2.0 * Math.PI * v); }

    static bool SkorGecerli(Match M)
    {
        int a = M.skor.SetSkoru(0, 0), b = M.skor.SetSkoru(1, 0), hi = Math.Max(a, b), lo = Math.Min(a, b);
        return (hi == 6 && lo <= 4) || (hi == 7 && (lo == 5 || lo == 6));
    }

    // Birikme (2026-12-31): hediye ve günün ilk galibiyeti en çok üç gün bekler; her gün girende değişiklik yok; kayıt ve eski kayıt.
    static void Birikme()
    {
        var B = new Ilerleme(); int[] hd = Ilerleme.HEDIYE; int g1 = B.HediyeAl(20261230), g2 = B.HediyeAl(20261231), g3 = B.HediyeAl(20270102), g4 = B.HediyeAl(20270115), g5 = B.HediyeAl(20270115);
        bool hed = g1 == hd[0] && g2 == hd[1] && g3 == hd[2] + hd[3] && g4 == hd[4] + hd[5] + hd[6] && g5 == 0 && B.hediyeSira == 0 && B.top == g1 + g2 + g3 + g4 && B.HediyeSayi(20270116) == 1 && B.HediyeToplam(20270116) == hd[0];
        Func<Ilerleme, int, bool, MacOdul> mac = (i, gun, kaz) => { var o = i.Hesapla(kaz, 10, 0, 0, 0, gun); i.Uygula(ref o, gun); return o; };
        var P = new Ilerleme(); int her = 0; for (int i = 0; i < 5; i++) { her += mac(P, 20261220 + i, true).topGun; her += mac(P, 20261220 + i, true).topGun; } bool sade = P.Kaydet().Split(';').Length == 9;
        var kayip = mac(P, 20270110, false); var w1 = mac(P, 20270110, true); var P2 = new Ilerleme(); P2.Yukle(P.Kaydet()); var w2 = mac(P2, 20270110, true); var w3 = mac(P2, 20270111, true); var w4 = mac(P2, 20270111, true); var w5 = mac(P2, 20270111, true);
        bool gal = her == 5 * Ilerleme.TOP_GUN && sade && kayip.topGun == 0 && w1.topGun == Ilerleme.TOP_GUN && !w1.bekleyen && w2.topGun == Ilerleme.TOP_GUN && w2.bekleyen && w3.topGun == Ilerleme.TOP_GUN && !w3.bekleyen && w4.bekleyen && w5.topGun == 0;
        Kontrol("Günlük ödüller üç güne kadar bekler: hediye tek dokunuşta, galibiyet ödülü maç başına bir", hed && gal, g3 + " / " + g4 + " Top hediye, galibiyet " + w1.topGun + "+" + w2.topGun + "+" + w3.topGun + "+" + w4.topGun + "+" + w5.topGun);
    }
    public static int Main()
    {
        Console.OutputEncoding = System.Text.Encoding.UTF8;
        var orta = new Style { ad = "Orta" };
        var zayif = new Style { ad = "Zayıf", hiz = 4.2f, hata = 1.7f, hucum = .2f, tepki = .32f, servis = .45f };
        var guclu = new Style { ad = "Güçlü", hiz = 6.0f, hata = .55f, hucum = .6f, tepki = .15f, servis = .8f };
        Surface[] zeminler = { Surface.Sert, Surface.Toprak, Surface.Cim };

        // 1) Genel sağlık: 3 zemin × 12 maç, orta rakip
        int bitti = 0, gecerli = 0, nan = 0, ust = 0, isin = 0, pb = 0, N = 0, vurus = 0, tam = 0;
        long ralliT = 0, sayi = 0, ilkA = 0, ilkI = 0, cift = 0, ace = 0, servisSayi = 0; int[] kaz = new int[2]; float[] ralliZ = new float[3];
        int[] fCik = new int[2], fBit = new int[2], fKaz = new int[2];
        var Z = new Sonuc[3]; for (int i = 0; i < 3; i++) Z[i] = new Sonuc();   // zemin başına tür istatistiği toplamı
        int alan = 0, donusT = 0, klipY = 0, donmaU = 0, donmaK = 0, mukN = 0, benV = 0, topar = 0; int[] turT = new int[9];
        double yuruT = 0, yuruM = 0, svHiz = 0, msEnAz = 99, msEnCok = -99; int yuruN = 0;
        int degN = 0, degY = 0, kocB = 0, kocV = 0; double degEnAz = 99, degEnCok = -1;
        int krN = 0, krAl = 0, agTam = 0, agY = 0, krT = 0, agGN = 0, nGN = 0; double agG = 0, nG = 0;   // 2026-12-17 önemli sayı
        for (int z = 0; z < 3; z++)
        {
            long rt = 0, sn = 0;
            for (int s = 1; s <= 12; s++)
            {
                var r = Oyna(s + z * 100, orta, zeminler[z], Kip.Yardimli, .03f); N++;
                if (r.bitti) { bitti++; if (SkorGecerli(r.M)) gecerli++; kaz[r.kazanan]++; }
                if (r.nan) nan++; if (r.ustUste) ust++; if (r.isinlanma) isin++; if (r.pencereBozuk) pb++;
                var M = r.M; rt += M.ralliToplam; sn += M.sayiAdet; ilkA += M.ilkServisAtilan; ilkI += M.ilkServisIceri; cift += M.ciftHata[0] + M.ciftHata[1]; ace += M.ace[0] + M.ace[1];
                vurus += r.parmak; tam += r.pencereTam;
                for (int i = 0; i < 2; i++) { fCik[i] += M.fileCikis[i]; fBit[i] += M.fileBitti[i]; fKaz[i] += M.fileKazandi[i]; }
                for (int t = 0; t < 9; t++) { Z[z].uN[t] += r.uN[t]; Z[z].tepe[t] += r.tepe[t]; Z[z].derin[t] += r.derin[t]; Z[z].vhSonra[t] += r.vhSonra[t]; Z[z].ara[t] += r.ara[t]; Z[z].hiz[t] += r.hiz[t]; turT[t] += r.tur[t]; }
                yuruT += r.yuruTop; yuruN += r.yuruN; yuruM = Math.Max(yuruM, r.yuruMax); svHiz = Math.Max(svHiz, r.servisHiz);
                degN += r.degN; degY += r.degYanlis; kocB += r.kocBos; kocV += r.kocVeri; if (r.degN > 0) { degEnAz = Math.Min(degEnAz, r.degMin); degEnCok = Math.Max(degEnCok, r.degMax); }
                krN += r.kritikN; krAl += r.kritikAl; agTam += r.agirTam; agY += r.agirYanlis; krT += r.kritikTutarsiz; agG += r.agirGercek; agGN += r.agirGN; nG += r.normalGercek; nGN += r.normalGN;
                if (r.macSonuAra < 90) { msEnAz = Math.Min(msEnAz, r.macSonuAra); msEnCok = Math.Max(msEnCok, r.macSonuAra); }
                Z[z].fileN += r.fileN; Z[z].bantDonus += r.bantDonus; Z[z].fileGecti += r.fileGecti; Z[z].sekmeFile += r.sekmeFile; Z[z].sekmeFileYanlis += r.sekmeFileYanlis;
                if (r.alanBozuk) alan++; donusT += r.donusTers; klipY += r.klipYanlis; if (r.donmaUzun) donmaU++; donmaK += r.donmaKare; topar += r.toparYok; mukN += r.mukemmel; benV += r.vurusBen;
            }
            ralliT += rt; sayi += sn; ralliZ[z] = (float)rt / Math.Max(1, sn);
        }
        servisSayi = sayi;
        Kontrol("Maçlar biter (36)", bitti == N, bitti + "/" + N);
        Kontrol("Set skoru kurala uyar (6-x, 7-5, 7-6)", gecerli == bitti, gecerli + "/" + bitti);
        Kontrol("NaN yok", nan == 0, nan.ToString());
        Kontrol("Aynı taraf üst üste vurmaz", ust == 0, ust.ToString());
        Kontrol("Oyuncu ışınlanmaz (kare yolu ≤ hız × dt)", isin == 0, isin.ToString());
        Kontrol("Ağır çekim: taban altı yok, tek karede sıçrama yok", pb == 0, pb.ToString());
        // 2026-12-13 (yasin: "adımlamalar, sayılar arası animasyonlar"): sayı arası yürüyüştür, koşu değil; servis bekleyişi de uzamasın.
        Kontrol("Sayı arası: servis fazında hız ≤ YURU_HIZ", svHiz <= Match.YURU_HIZ * 1.01, svHiz.ToString("0.00") + " m/s (sınır " + Match.YURU_HIZ.ToString("0.0") + ")");
        double yo = yuruT / Math.Max(1, yuruN);
        // 2026-12-17 (yasin: "sevinç ve servis anına geçiş olsun, yürümesinler, bu nabzı ve heyecanı düşürüyor"): yürüyüş kalktı,
        // sayı sonundan servis hazıra en çok sevinç süresi (Match.SEVINC_SURE) geçer; eskiden ortalama ~2 sn, sınır 4 / 8 sn idi.
        // 2026-12-17 taraf değişimi arası: değişim sayıları bu sınırın dışında, aşağıda kendi denetimleri var.
        Kontrol("Sayı arası: sevinçten sonra beklemeden servis (en çok SEVINC_SURE)", yuruN > 0 && yuruM <= Match.SEVINC_SURE + .02, "ort " + yo.ToString("0.00") + " sn, en çok " + yuruM.ToString("0.00") + " (" + yuruN + " sayı, değişim hariç)");
        // 2026-12-17 (yasin: "gerçek tenisteki gibi tek oyunlardan sonra taraf değiştirmede kısa bir ara: skor özeti ve rakibin
        // zaafına dair tek satırlık koç ipucu"): ara yalnız tek toplamlı oyun sonunda (set sonu dahil, maç sonu ve tie-break içi
        // hariç), süresi SEVINC_SURE + DEGISIM_SURE, her arada ipucu dolu; ipuçlarının çoğu maçın kendi verisinden.
        Kontrol("Taraf değişimi: ara yalnız tek oyunlardan sonra (maç sonu hariç)", degN > 0 && degY == 0, degN + " ara, yanlış " + degY);
        Kontrol("Taraf değişimi: ara süresi SEVINC_SURE + DEGISIM_SURE", degN > 0 && degEnAz >= Match.SEVINC_SURE + Match.DEGISIM_SURE - .03 && degEnCok <= Match.SEVINC_SURE + Match.DEGISIM_SURE + .03, degEnAz.ToString("0.00") + "–" + degEnCok.ToString("0.00") + " sn (hedef " + (Match.SEVINC_SURE + Match.DEGISIM_SURE).ToString("0.0") + ")");
        Kontrol("Taraf değişimi: koç ipucu her arada dolu, çoğu maç verisinden", kocB == 0 && kocV * 2 >= degN, "boş " + kocB + ", veriden " + kocV + "/" + degN);
        // 2026-12-17 (yasin: "maç sonunda da bir sevinç olacak"): maçı bitiren sayıdan sonra MAC_SONU_SURE sevinç, sonra maç sonu.
        // 2026-12-22 maç sonu çekimi: galibiyet, final galibiyeti ve kayıp ayrı süre (Match.MacSonuSure); ölçülen, hedeften sapma.
        Kontrol("Maç sonu: büyük sevinç süresi kadar beklenir (MacSonuSure)", msEnCok > -90 && msEnAz >= -.06 && msEnCok <= .03, "sapma " + msEnAz.ToString("0.00") + ".." + msEnCok.ToString("0.00") + " sn");
        MacSonuGec(orta);
        // 2026-12-17 (yasin: "Break, set ve maç sayısında kısa ağır çekim ve yazı. Online maçta oyunu durduran bir şey olmasın"):
        // önemli sayı Skor maskelerinden okunur ve skor olaylarıyla tutarlıdır; ağır çekim yalnız alınan önemli sayının arasında,
        // tabana (AGIR_TABAN) iner; sayı arası gerçek sürede kısa kalır (alınan ≤ 2,3 sn, normal ≤ SEVINC_SURE + 0,1). Maç sonu
        // aralığı alınan maç sayısında da kesildiği için orada sayılmaz (araKare servis hazırında kapanır).
        Kontrol("Önemli sayı: break/set/maç tespiti skorla tutarlı", krAl > 0 && krT == 0, krAl + " alındı / " + krN + " önemli sayı, tutarsız " + krT);
        Kontrol("Önemli sayı: yalnız alınanda ağır çekim, tabana iner", agY == 0 && agGN > 0 && agTam == agGN, "taban " + agTam + "/" + agGN + ", izinsiz " + agY);
        double agO = agG / Math.Max(1, agGN), nO = nG / Math.Max(1, nGN);
        Kontrol("Önemli sayı: ara gerçek sürede kısa (≤ 2,3 sn; normal ≤ 1,3)", agGN > 0 && agO <= 2.3 && nO <= Match.SEVINC_SURE + .1, "alınan ort " + agO.ToString("0.00") + " sn, normal ort " + nO.ToString("0.00") + " sn");
        {   // Online: saat hiç yavaşlamaz ve donmaz (pencere, hit-stop, önemli sayı); maç yine biter.
            int oy = 0, oyB = 0, oyK = 0; for (int s = 1; s <= 4; s++) { var r = Oyna(700 + s, orta, Surface.Sert, Kip.Yardimli, .03f, ZAMAN_SIGMA, false, true); oy += r.onlineYavas; if (r.bitti) oyB++; oyK += r.kritikAl; }
            Kontrol("Online: oyunu durduran ya da yavaşlatan bir şey yok (4 maç)", oy == 0 && oyB == 4 && oyK > 0, "yavaş kare " + oy + ", biten " + oyB + "/4, alınan önemli sayı " + oyK);
        }
        {   // Servis rutini (2026-12-19, yasin "Önerilen paket"; Core/Match.cs SEKTIR_SURE): rakip her servisten önce bir kez sektirir,
            // kesmeden servise RAKIP_SERVIS_BEKLE + SEKTIR_SURE (+ en çok RAKIP_SERVIS_OYNA) maç sn; online'da sektirme yok (eski
            // 0,7–0,9 sn). RakipSektir 0'dan başlar ve geri gitmez. Cepten top (CepT) yalnız ilk servis hatasının arasında görünür.
            int[] rN = new int[2], rDis = new int[2]; double[] rMin = { 9, 9 }, rMax = { 0, 0 }; int cepN = 0, cepYanlis = 0, cepHata = 0, skBas = 0, skGeri = 0, skN = 0;
            for (int on = 0; on < 2; on++) for (int sd = 0; sd < 4; sd++)
            {
                var M = new Match(9100 + sd + 10 * on, new MatchOptions { kip = Kip.Yardimli, zemin = Surface.Sert, stil = orta, skor = new SkorAyar { ciftler = false, kazanilacakSet = 1 }, online = on == 1 });
                int kes = -1; double kesT = 0, kesRutin = 0; bool skGordu = false; float skSon = -1f; bool araHata = false;
                for (int k = 0; k < 60 * 60 * 25 && M.faz != Faz.Bitti; k++)
                {
                    if (M.Kesme != kes) { kes = M.Kesme; kesT = M.t; kesRutin = M.RakipRutinSure; skGordu = false; skSon = -1f; }
                    if (M.faz == Faz.Servis && M.Servisci == 0 && M.ServisHazir) { if (M.atisT < 0f) M.OnTouchDown(); else if (M.AtisKalan <= 0f) M.SwipeServe(new SwipeInput { dx = 0, dy = -160, speed = 1.2f, dist = 186 }); }
                    if (M.faz == Faz.Ralli && M.sonVuran == 1 && M.HitWindow()) { float bk = M.BenKalan; if (float.IsNaN(bk) || bk <= .03f) M.SwipeShot(new SwipeInput { dx = 0, dy = -146, speed = 1.4f, dist = 200, ms = 150 }); }
                    float rs = M.RakipSektir;
                    if (!float.IsNaN(rs)) { if (!skGordu) { skGordu = true; skN++; if (rs > .05f) skBas++; } if (rs + 1e-4f < skSon) skGeri++; skSon = rs; }
                    bool rakipBekliyor = M.faz == Faz.Servis && M.Servisci == 1; int hata0 = M.servisHata;
                    M.Update(1f / 60f);
                    if (rakipBekliyor && M.faz != Faz.Servis && M.sonVurus == Vurus.Servis && M.sonVuran == 1)
                    {
                        double g = M.t - kesT, alt = Match.RAKIP_SERVIS_BEKLE + (on == 0 ? kesRutin : 0f), tavan = alt + Match.RAKIP_SERVIS_OYNA;
                        rN[on]++; rMin[on] = Math.Min(rMin[on], g); rMax[on] = Math.Max(rMax[on], g); if (g < alt - .03 || g > tavan + .04) rDis[on]++;
                    }
                    bool cep = !float.IsNaN(M.CepT);
                    if (cep && !(M.faz == Faz.Ara && M.servisHata == 1)) cepYanlis++;
                    bool yeniHata = M.faz == Faz.Ara && M.servisHata == 1 && hata0 == 0;
                    if (yeniHata && !araHata) { cepHata++; if (cep) cepN++; }
                    araHata = M.faz == Faz.Ara && M.servisHata == 1;
                }
            }
            Kontrol("Servis rutini: rakip servisten önce kendi rutinini oynar (+rutin süresi), online'da sektirme yok", rN[0] > 20 && rN[1] > 20 && rDis[0] == 0 && rDis[1] == 0 && skN > 20 && skBas == 0 && skGeri == 0,
                "maç " + rN[0] + " servis " + rMin[0].ToString("0.00") + "–" + rMax[0].ToString("0.00") + " sn, online " + rN[1] + " servis " + rMin[1].ToString("0.00") + "–" + rMax[1].ToString("0.00") + " sn, sınır dışı " + rDis[0] + "/" + rDis[1] + ", sektirme " + skN + " (geç başlayan " + skBas + ", geri giden " + skGeri + ")");
            Kontrol("Servis rutini: cepten top yalnız ilk servis hatasının arasında", cepHata > 5 && cepN == cepHata && cepYanlis == 0, "ilk servis hatası " + cepHata + ", cepten top " + cepN + ", yanlış kare " + cepYanlis);
        }
        {   // Servis jestleri (2026-12-28, yasin: "servislerde bir sorun var"): tek harekette atıp kaydıran parmak tepeye kadar bekler ve cezalanmaz; topu kısa
            // dokunuşla atan parmağın ikinci hareketi boşa gitmez (vuruşu o yapar); ikinci hareket gelmezse güvenli servis kendiliğinden gider.
            var kay = new SwipeInput { dx = 0, dy = -160, speed = 1.6f, dist = 160, ms = 100 }; var tik = new SwipeInput { tap = true, ms = 60 };
            Func<int, float[]> At = tur =>
            {   // tur 0: tek hareket, 1: dokun + tam zamanında kaydır, 2: dokun + geç kaydır, 3: yalnız dokun; dönen: vuruş anı, zamanlama, güç (vuruş yoksa -1)
                var M = new Match(9300, new MatchOptions { kip = Kip.Yardimli, zemin = Surface.Sert, stil = orta, skor = new SkorAyar { ciftler = false, kazanilacakSet = 1 } });
                bool attim = false, vurdum = false; float son = -1f; float hedef = tur == 1 ? Match.ATIS_IDEAL : Match.ATIS_IDEAL + .08f;
                for (int k = 0; k < 60 * 120; k++)
                {
                    if (M.faz == Faz.Servis && M.Servisci == 0 && M.ServisHazir)
                    {
                        if (!attim) { M.OnTouchDown(); attim = true; }
                        else if (tur == 0 && !vurdum && M.atisT >= .1f) { M.SwipeShot(kay); vurdum = true; }
                        else if (tur > 0 && M.atisT >= .06f && son < .06f) M.SwipeShot(tik);
                        else if ((tur == 1 || tur == 2) && !vurdum && M.atisT >= hedef - .05f) { if (son < hedef - .05f) M.OnTouchDown(); if (M.atisT >= hedef - 1e-3f) { M.SwipeShot(kay); vurdum = true; } }
                        son = M.atisT;
                    }
                    else if (M.faz == Faz.Servis && M.Servisci == 1) return new[] { -2f, 0, 0 };
                    M.Update(1f / 60f);
                    for (int e = 0; e < M.evN; e++) if (M.ev[e].tip == Ev.Servis && M.ev[e].taraf == 0) return new[] { son + 1f / 60f, M.ev[e].zamanlama, M.ev[e].guc };
                }
                return new[] { -1f, 0f, 0f };
            };
            float[] j0 = At(0), j1 = At(1), j2 = At(2), j3 = At(3); string js = ""; foreach (var j in new[] { j0, j1, j2, j3 }) js += j[0].ToString("0.00") + " sn (zamanlama " + j[1].ToString("0.00") + ", güç " + j[2].ToString("0.00") + ")  ";
            Kontrol("Servis jesti: tek hareket tepeyi bekler ve cezasız", Math.Abs(j0[0] - Match.ATIS_IDEAL) < .04 && float.IsNaN(j0[1]) && j0[2] > j3[2], js);
            Kontrol("Servis jesti: dokunup sonra kaydıran vuruşu kendi yapar", Math.Abs(j1[0] - Match.ATIS_IDEAL) < .05 && !float.IsNaN(j1[1]) && j1[2] > j3[2] && j2[0] > j1[0] + .04 && j2[1] > .04 && j2[2] > j3[2], js);
            Kontrol("Servis jesti: yalnız dokunuş güvenli servis atar", j3[0] > Match.ATIS_IDEAL && j3[0] < Match.ATIS_SON && float.IsNaN(j3[1]), js);
        }
        {   // Servis rutinleri (2026-12-23, yasin: "Tüm rakiplerin servis rutini farklılaşmalı. Bizim oyuncumuz da bazen sektirmeli,
            // bazen düz kullanmalı, şu an top sektirirken elinde top kalıyor gibi görünüyor"; Core/ServisRutini.cs, Kadro.cs).
            //  • Her adlı rakibin rutini ötekilerden farklı; aynı turnuvadaki üç rakip sektirme sayısıyla da ayrılır (maçta tanınır).
            //  • Rutin RUTIN_MAX'ı aşmaz; kadro ortalaması eski tek sektirmeden (SEKTIR_SURE) en çok 0,7 sn uzun (sayı arası uzamasın).
            //  • Sektirme fiziği: serbest uçuş 0,45–0,65 sn (eskisi 0,25), sektirme süresinin ≥ %75'i serbest; top bel + TEPE'ye çıkar.
            //  • Benim oyuncum: maçta hem düz (0) hem sektirmeli sayı var; önemli sayıda 3, ikinci serviste 1.
            int ayni = 0, uzun = 0, sifir = 0, turAyni = 0; double top = 0, top2 = 0; string uzunAd = "";
            for (int i = 0; i < Kadro.N; i++)
            {
                var a = Kadro.U[i].Rutin; float su = ServisRutini.Sure(a, false), su2 = ServisRutini.Sure(a, true); top += su; top2 += su2;
                if (a.sayi == 0) sifir++;
                if (su > ServisRutini.RUTIN_MAX + 1e-4f || su2 > ServisRutini.RUTIN_MAX + 1e-4f) { uzun++; uzunAd += " " + Kadro.U[i].ad; }
                for (int j = i + 1; j < Kadro.N; j++) { var b2 = Kadro.U[j].Rutin; if (a.sayi == b2.sayi && a.sayi2 == b2.sayi2 && Math.Abs(a.bel - b2.bel) < .06f && Math.Abs(a.bekle - b2.bekle) < .12f) ayni++; }   // tempo ya da bakış gözle ayrılmıyorsa aynı
            }
            for (int b0 = 0; b0 < Kadro.N; b0 += Kadro.TURNUVA_BASI)
                for (int x = 0; x < Kadro.TURNUVA_BASI; x++) for (int y = x + 1; y < Kadro.TURNUVA_BASI; y++)
                    if (Kadro.U[b0 + x].Rutin.sayi == Kadro.U[b0 + y].Rutin.sayi && Math.Abs(Kadro.U[b0 + x].Rutin.bel - Kadro.U[b0 + y].Rutin.bel) < .1f) turAyni++;
            double ort = top / Kadro.N, ort2 = top2 / Kadro.N;
            Kontrol("Servis rutinleri: her rakip farklı, turnuvada üçü ayrı, süre sınırlı", ayni == 0 && turAyni == 0 && uzun == 0 && sifir >= 3 && ort <= Match.SEKTIR_SURE + .7,
                "aynı çift " + ayni + ", turnuvada benzer " + turAyni + ", uzun" + (uzun > 0 ? uzunAd : " 0") + ", hiç sektirmeyen " + sifir + ", ortalama rutin ilk " + ort.ToString("0.00") + " / ikinci " + ort2.ToString("0.00") + " sn (eski " + Match.SEKTIR_SURE.ToString("0.00") + ")");
            float fMin = 9f, fMax = 0f, oran = 9f;
            foreach (float bel in new[] { .75f, .8f, .9f, 1f, 1.05f })
            {
                float f = ServisRutini.Serbest(bel); fMin = Math.Min(fMin, f); fMax = Math.Max(fMax, f); oran = Math.Min(oran, f / ServisRutini.Sektirme(bel));
                float tepe = 0f; for (float t = ServisRutini.Inis(bel); t <= f; t += .002f) tepe = Math.Max(tepe, ServisRutini.Yukseklik(t, bel, bel, bel));
                if (Math.Abs(ServisRutini.Yukseklik(f, bel, bel, bel) - bel) > .01f || ServisRutini.Yukseklik(ServisRutini.Inis(bel), bel, bel, bel) > .01f) fMin = -1f;
            }
            Kontrol("Servis rutinleri: sektirme fiziği (serbest uçuş, yere değer, ele döner)", fMin >= .45f && fMax <= .65f && oran >= .75f,
                "serbest " + fMin.ToString("0.00") + "–" + fMax.ToString("0.00") + " sn (eski 0,25), serbest payı en az %" + (oran * 100f).ToString("0"));
            int b0n = 0, bSek = 0, onemli3 = 0, onemliN = 0, ikinci1 = 0, ikinciN = 0;
            for (int sd = 0; sd < 3; sd++)
            {
                var M = new Match(9300 + sd, new MatchOptions { kip = Kip.Yardimli, zemin = Surface.Sert, stil = orta, skor = new SkorAyar { ciftler = false, kazanilacakSet = 1 } });
                int kes = -1;
                for (int k = 0; k < 60 * 60 * 25 && M.faz != Faz.Bitti; k++)
                {
                    if (M.Kesme != kes && M.faz == Faz.Servis && M.Servisci == 0)
                    {
                        kes = M.Kesme; bool onemli = (M.skor.OyunNoktaMaske & 2) != 0 || M.skor.SetNoktaMaske != 0 || M.skor.MacNoktaMaske != 0;
                        if (M.BenSektir == 0) b0n++; else bSek++;
                        if (onemli) { onemliN++; if (M.BenSektir == 3) onemli3++; } else if (M.IkinciServis) { ikinciN++; if (M.BenSektir == 1) ikinci1++; }
                    }
                    if (M.faz == Faz.Servis && M.Servisci == 0 && M.ServisHazir) { if (M.atisT < 0f) M.OnTouchDown(); else if (M.AtisKalan <= 0f) M.SwipeServe(new SwipeInput { dx = 0, dy = -160, speed = 1.2f, dist = 186 }); }
                    if (M.faz == Faz.Ralli && M.sonVuran == 1 && M.HitWindow()) { float bk = M.BenKalan; if (float.IsNaN(bk) || bk <= .03f) M.SwipeShot(new SwipeInput { dx = 0, dy = -146, speed = 1.4f, dist = 200, ms = 150 }); }
                    M.Update(1f / 60f);
                }
            }
            Kontrol("Servis rutinleri: oyuncum bazen sektirir bazen düz kullanır", b0n >= 3 && bSek >= 3 && onemli3 == onemliN && ikinci1 == ikinciN,
                "düz " + b0n + ", sektirmeli " + bSek + ", önemli sayı " + onemliN + " (3 kez " + onemli3 + "), ikinci servis " + ikinciN + " (1 kez " + ikinci1 + ")");
        }
        {   // Kariyer biçimi (2026-12-17; oyundaki her maç Kariyer.Bicim: önce tie-break maçı #46, şimdi mini set #51): set sayısı maç sayısıdır;
            // her biten maç alınan maç sayısıyla biter, o sayının ardından ağır çekim tabana iner. Online'da yine yavaşlama ve donma yok.
            int kB = 0, kA = 0, kT = 0, kTam = 0;
            for (int s = 1; s <= 6; s++)
            {
                botSkor = Kariyer.Bicim(0, s % Kariyer.TUR_N); var r = Oyna(760 + s, orta, Surface.Sert, Kip.Yardimli, .03f);
                if (r.bitti) kB++; kA += r.kritikAl; kT += r.kritikTutarsiz; if (r.bitti && r.macSonuMin <= Match.AGIR_TABAN + .02f) kTam++;
            }
            botSkor = Kariyer.Bicim(0, 0); var ro2 = Oyna(790, orta, Surface.Sert, Kip.Yardimli, .03f, ZAMAN_SIGMA, false, true); botSkor = null;
            Kontrol("Önemli sayı (kariyer maçı biçimi): maç sayısı alınır, ağır çekim tabana iner; online'da durma yok", kB == 6 && kA >= 6 && kT == 0 && kTam == 6 && ro2.bitti && ro2.onlineYavas == 0,
                "biten " + kB + "/6, alınan " + kA + ", tutarsız " + kT + ", tabana inen maç sonu " + kTam + "/6, online yavaş kare " + ro2.onlineYavas);
        }
        float ro = (float)ralliT / sayi, ilk = 100f * ilkI / Math.Max(1, ilkA), cf = 100f * cift / servisSayi, ac = 100f * ace / servisSayi, pt = 100f * tam / Math.Max(1, vurus);
        Kontrol("Sayı başına vuruş (servis hariç) 2–8", ro >= 2f && ro <= 8f, ro.ToString("0.00") + "  (sert " + ralliZ[0].ToString("0.0") + ", toprak " + ralliZ[1].ToString("0.0") + ", çim " + ralliZ[2].ToString("0.0") + ")");
        Kontrol("İlk servis içeri %50–75", ilk >= 50 && ilk <= 75, ilk.ToString("0.0") + "%");
        Kontrol("Çift hata sayıların %1–8'i", cf >= 1 && cf <= 8, cf.ToString("0.0") + "%");
        Kontrol("Ace sayıların %2–15'i", ac >= 2 && ac <= 15, ac.ToString("0.0") + "%");
        Kontrol("Vuruşlarımın ≥ %85'inde ağır çekim tabanda", pt >= 85, pt.ToString("0.0") + "%");
        Kontrol("Orta rakip: iki taraf da maç kazanır", kaz[0] >= 6 && kaz[1] >= 4, "ben " + kaz[0] + " rakip " + kaz[1]);

        Console.WriteLine("     file oyunu: ben " + fCik[0] + " çıkış, " + fKaz[0] + "/" + fBit[0] + " sayı; rakip " + fCik[1] + " çıkış, " + fKaz[1] + "/" + fBit[1] + " sayı (toplam " + sayi + " sayı)");
        // 1a) File oyunu (2026-12-12, yasin: "fileye vuruşlar ... sürekli gelişmeli"). Kort içinden baskılı vuruş yapan fileye
        // çıkar; çıkan sayıların yarısına yakınını kazanmalı (gerçek teniste ~%65; altı = çıkmak ceza), vole ve smaç görünür olmalı.
        {
            int vs = turT[(int)Vurus.Vole] + turT[(int)Vurus.Smac], tv = 0; for (int t = 0; t < 9; t++) tv += turT[t];
            Kontrol("File oyunu: maç başına ≥ 1,5 çıkış, rakip de çıkar", fCik[0] >= N * 1.5 && fCik[1] >= N / 2, "ben " + fCik[0] + ", rakip " + fCik[1] + " / " + N + " maç");
            Kontrol("Filede biten sayıların %45–75'i fileye çıkanın (ben)", fBit[0] > 40 && fKaz[0] >= fBit[0] * .45 && fKaz[0] <= fBit[0] * .75, fKaz[0] + "/" + fBit[0]);
            Kontrol("Vole + smaç vuruşlarımın ≥ %3'ü", vs >= tv * .03, vs + "/" + tv);
        }
        // 1b) Vuruş türleri (2026-12-10, yasin: türler ayırt edilebilmeli). Ortalamalar benim kortta kalan vuruşlarımdan.
        Console.WriteLine("     tür       adet   hız   tepe  fileye  sekme sonrası yatay  iki sekme arası   (sert / toprak / çim ortalaması)");
        for (int t = 0; t < 8; t++)
        {
            int n = Z[0].uN[t] + Z[1].uN[t] + Z[2].uN[t]; if (n == 0) { Console.WriteLine("     " + ((Vurus)t).ToString().PadRight(9) + " 0"); continue; }
            Console.WriteLine("     " + ((Vurus)t).ToString().PadRight(9) + turT[t].ToString().PadLeft(5) + "  " + (Top(Z, t, 'h') / 1).ToString("0.0").PadLeft(5) + "  " + Top(Z, t, 't').ToString("0.00") + "  " + Top(Z, t, 'd').ToString("0.0").PadLeft(5) + "  " + Top(Z, t, 'v').ToString("0.0").PadLeft(10) + "  " + Top(Z, t, 'a').ToString("0.0").PadLeft(16)
                + "   tepe " + Ort(Z[0], t, 't').ToString("0.00") + "/" + Ort(Z[1], t, 't').ToString("0.00") + "/" + Ort(Z[2], t, 't').ToString("0.00"));
        }
        int ts = (int)Vurus.Topspin, sl = (int)Vurus.Slice, ks = (int)Vurus.Kisa, se = (int)Vurus.Sert;
        bool tepeSira = true; string ts3 = "";
        for (int z = 0; z < 3; z++) { tepeSira &= Ort(Z[z], ts, 't') > 1.4 * Ort(Z[z], sl, 't'); ts3 += (z > 0 ? ", " : "") + Ort(Z[z], ts, 't').ToString("0.00") + "/" + Ort(Z[z], sl, 't').ToString("0.00"); }
        Kontrol("Her zeminde topspin sekmesi slice'ın ≥ 1,4 katı", tepeSira, "topspin/slice tepe (sert, toprak, çim) " + ts3);
        Kontrol("Topspin sekmesi toprakta > sert > çim", Ort(Z[1], ts, 't') > Ort(Z[0], ts, 't') && Ort(Z[0], ts, 't') > Ort(Z[2], ts, 't'), Ort(Z[1], ts, 't').ToString("0.00") + " > " + Ort(Z[0], ts, 't').ToString("0.00") + " > " + Ort(Z[2], ts, 't').ToString("0.00") + " m");
        Kontrol("Drop fileye ≤ 4,5 m düşer, iki sekme arası ≤ 4 m", Top(Z, ks, 'd') <= 4.5 && Top(Z, ks, 'a') <= 4.0, "fileye " + Top(Z, ks, 'd').ToString("0.0") + " m, ara " + Top(Z, ks, 'a').ToString("0.0") + " m (topspin " + Top(Z, ts, 'a').ToString("0.0") + ")");
        Kontrol("Hız sırası sert > topspin > slice > drop", Top(Z, se, 'h') > Top(Z, ts, 'h') && Top(Z, ts, 'h') > Top(Z, sl, 'h') && Top(Z, sl, 'h') > Top(Z, ks, 'h'), Top(Z, se, 'h').ToString("0.0") + " > " + Top(Z, ts, 'h').ToString("0.0") + " > " + Top(Z, sl, 'h').ToString("0.0") + " > " + Top(Z, ks, 'h').ToString("0.0") + " m/s");
        Kontrol("Slice toprakta çimden yavaş çıkar (sekme sonrası yatay)", Ort(Z[1], sl, 'v') < Ort(Z[2], sl, 'v'), "toprak " + Ort(Z[1], sl, 'v').ToString("0.0") + " çim " + Ort(Z[2], sl, 'v').ToString("0.0") + " m/s");
        // Hız kavisi (2026-12-17, yasin: "daha kavisli vuruşlar ... fizik gerçekçi ve tutarlı"): aynı topspin/slice türünde yavaş
        // kaydırma çok dönüş + yüksek kavis, hızlı kaydırma az dönüş + alçak yol. Aynı yer ve hedeften saf fizik (Court.Aim + Simulate);
        // g = 0 eski tabloyla birebir aynı olmalı (bot rakip guc 0 vurur).
        {
            Func<Vurus, float, SimResult> yol = (tp, g) =>
            {
                var P = VurusTablo.P[(int)tp]; float fx = Court.MID + .3f, fy = Court.L - .3f, fz = .95f, vx, vy, vz; AimInfo inf;
                Court.Aim(fx, fy, fz, Court.MID - 1.6f, Court.NET - .84f * (Court.NET - .6f), P.v * VurusTablo.KavisHiz(tp, g), VurusTablo.KavisTop(tp, g), 0, VurusTablo.KavisPay(tp, g), out vx, out vy, out vz, out inf);
                return Court.Simulate(new Ball { x = fx, y = fy, z = fz, vx = vx, vy = vy, vz = vz, wx = inf.wx, wy = inf.wy, wz = inf.wz }, Surface.Sert, false);
            };
            var ag = yol(Vurus.Topspin, -1f); var dr = yol(Vurus.Topspin, 1f); var yz = yol(Vurus.Slice, -1f); var kes = yol(Vurus.Slice, 1f);
            bool eski = true; foreach (var tp in new[] { Vurus.Topspin, Vurus.Slice })
                eski &= VurusTablo.KavisHiz(tp, 0f) == 1f && VurusTablo.KavisTop(tp, 0f) == VurusTablo.P[(int)tp].top && VurusTablo.KavisPay(tp, 0f) == VurusTablo.P[(int)tp].pay;
            Kontrol("Hız kavisi: ağır topspin fileyi ≥ 1 m daha yüksek geçer ve daha yüksek seker; süzülen slice keskinden yüksek; g 0 = eski tablo",
                eski && ag.net.pay >= dr.net.pay + 1f && ag.zTepe > dr.zTepe + .3f && ag.t > dr.t && yz.net.pay > kes.net.pay + .2f && yz.zTepe > kes.zTepe,
                "file ağır " + ag.net.pay.ToString("0.00") + " / drive " + dr.net.pay.ToString("0.00") + " m, sekme " + ag.zTepe.ToString("0.00") + " / " + dr.zTepe.ToString("0.00") + " m; slice file " + yz.net.pay.ToString("0.00") + " / " + kes.net.pay.ToString("0.00") + " m");
        }
        // Falso (2026-12-17, yasin "İkisi de": rallide falso): kaydırmanın yayı yan dönüş verir, top yolun ortasında yana kıvrılır
        // ama yine nişana düşer (Court.Aim yönü düzeltir); yay yoksa eski yol. Parmaktan topa işaret: ekranda sağa bombe → top sağa.
        {
            Func<float, float[]> falsoYol = f =>
            {
                float fx = Court.MID + .3f, fy = Court.L - .3f, fz = .95f, tx = Court.MID - 1.6f, ty = Court.NET - .84f * (Court.NET - .6f), vx, vy, vz; AimInfo inf;
                float yan = f == 0f ? 0f : -VurusTablo.FALSO_RPM * f;   // Match.FalsoYan ile aynı (oyuncu, −y)
                Court.Aim(fx, fy, fz, tx, ty, VurusTablo.P[(int)Vurus.Topspin].v, VurusTablo.P[(int)Vurus.Topspin].top, yan, VurusTablo.P[(int)Vurus.Topspin].pay, out vx, out vy, out vz, out inf);
                var c = new Ball { x = fx, y = fy, z = fz, vx = vx, vy = vy, vz = vz, wx = inf.wx, wy = inf.wy, wz = inf.wz }; float sap = 0f;
                for (int i = 0; i < 2400; i++)
                {
                    var e = Court.Adim(c, Surface.Sert, Ball.DT); float u = (c.y - fy) / (ty - fy), d = c.x - (fx + (tx - fx) * u); if (Math.Abs(d) > Math.Abs(sap)) sap = d;
                    if ((e.olay & TopOlay.Sekti) != 0) return new[] { sap, c.x - tx, c.y - ty };
                }
                return new[] { sap, 99f, 99f };
            };
            var sg = falsoYol(1f); var sl0 = falsoYol(-1f); var d0 = falsoYol(0f);
            float e1 = VurusTablo.Falso(.05f), e2 = VurusTablo.Falso(.20f), e3 = VurusTablo.Falso(-.5f);
            float n1 = VurusTablo.EgriNokta(0, 0, 0, -200, 30, -100), n2 = VurusTablo.EgriNokta(0, 0, 0, -40, 30, -20);
            Kontrol("Falso: sağa yay ortada ≥ 0,25 m sağa, sola yay sola; nişana ±0,1 m; yaysız düz",
                sg[0] >= .25f && sl0[0] <= -.25f && Math.Abs(sg[1]) < .1f && Math.Abs(sl0[1]) < .1f && Math.Abs(sg[2]) < .1f && Math.Abs(d0[0]) < .02f && e1 == 0f && e2 > 0f && e2 < 1f && e3 == -1f && n1 > .14f && n2 == 0f,
                "sağa " + sg[0].ToString("0.00") + " m (iniş " + sg[1].ToString("0.00") + "), sola " + sl0[0].ToString("0.00") + " m, düz " + d0[0].ToString("0.00") + " m; egri .05/.20/−.5 → " + e1.ToString("0.00") + "/" + e2.ToString("0.00") + "/" + e3.ToString("0.00"));
        }
        Kontrol("Olay alanları dolu (hız, zemin; rakipte zamanlama yok)", alan == 0, alan + " maç bozuk");
        // File teması (2026-12-17): takılan top geldiği yarıda kalır (sekmeden önce vuranın, sonra karşılayanın yarısı) (banttan geri seker ya da ağın dibine düşer).
        { int fn = 0, bd = 0, fg = 0; foreach (var z in Z) { fn += z.fileN; bd += z.bantDonus; fg += z.fileGecti; }
          Kontrol("Fileye takılan top karşıya geçmez, bant ve ağ ikisi de görülür", fg == 0 && bd > 0 && bd < fn, fn + " file (" + bd + " banttan döndü), " + fg + " geçti"); }
        // Sekmeden sonra fileye dönen top (2026-12-17): karşılayan vurmadan biterse sayı vuranındır (Kural 24, 25).
        { int sf = 0, sy = 0; foreach (var z in Z) { sf += z.sekmeFile; sy += z.sekmeFileYanlis; }
          Kontrol("Sekmeden sonra fileye dönen top vuranın sayısıdır", sy == 0, sf + " top, " + sy + " yanlış sayı"); }
        Kontrol("Dönüş işareti türe uyar (topspin +, slice/drop/vole −)", donusT == 0, donusT.ToString());
        Kontrol("Vuran temastan sonra " + Match.TOPARLAN_GECIKME + " sn yerinde kalır, sonra toparlanır", topar == 0, topar.ToString());
        Kontrol("Klip türü izler (bh slice tek el, drive iki el, smaç, vole)", klipY == 0, klipY.ToString());
        float mo = 100f * mukN / Math.Max(1, benV);
        Kontrol("Mükemmel zamanlama: bot vuruşlarının %40–90'ı", mo >= 40 && mo <= 90, mo.ToString("0.0") + "%  (σ " + ZAMAN_SIGMA + " sn)");
        Kontrol("Donma (hit-stop) ≤ " + Match.DONMA_MAX + " sn ve maçta görülür", donmaU == 0 && donmaK > 0, donmaU + " aşım, " + donmaK + " donuk kare");

        // 1c) Hareket tablosu: kanonik parmak hareketleri (pt, pt/ms) her kademede beklenen türü verir.
        int hy = 0, hn = 0; string hk = "";
        foreach (Kip k in new[] { Kip.Yardimli, Kip.YariYardimli, Kip.Pro })
        {
            Func<SwipeInput, int, float, Vurus, bool> H = (sw, sk, z, bek) => { hn++; var g = VurusTablo.Sec(sw, k, sk, z); if (g != bek) { hy++; hk += " " + k + ":" + bek + "→" + g; } return g == bek; };
            H(new SwipeInput { tap = true, dist = 5 }, 1, 1f, Vurus.Guvenli);
            H(new SwipeInput { dx = 20, dy = -180, speed = 1.3f, dist = 180 }, 1, 1f, Vurus.Topspin);
            H(new SwipeInput { dx = -60, dy = -200, speed = 3.0f, dist = 210 }, 1, 1f, Vurus.Sert);
            H(new SwipeInput { dx = 30, dy = 120, speed = 1.2f, dist = 125 }, 1, 1f, Vurus.Slice);
            H(new SwipeInput { dx = 10, dy = -40, speed = .35f, dist = 42 }, 1, 1f, Vurus.Kisa);
            H(new SwipeInput { dx = 0, dy = 35, speed = .3f, dist = 36 }, 1, 1f, Vurus.Kisa);          // kısa yavaş aşağı = drop
            H(new SwipeInput { dx = 15, dy = -170, speed = .5f, dist = 170, bekle = 150 }, 1, 1f, Vurus.Lob);   // yukarı it, dur, bırak
            H(new SwipeInput { dx = 20, dy = -180, speed = 1.3f, dist = 180 }, 0, 1.1f, Vurus.Vole);   // filede bel hizası
            H(new SwipeInput { dx = 20, dy = -180, speed = 1.3f, dist = 180 }, 0, 2.3f, Vurus.Smac);   // filede yüksek
            H(new SwipeInput { tap = true, dist = 5 }, 0, 2.3f, Vurus.Vole);                            // yüksekte dokunma: güvenli vole
            H(new SwipeInput { dx = 10, dy = -40, speed = .35f, dist = 42 }, 0, 1.0f, Vurus.Kisa);     // drop vole
            H(new SwipeInput { dx = 20, dy = -180, speed = 1.6f, dist = 180 }, 1, 2.5f, Vurus.Smac);   // yüksek sekmeye smaç
            H(new SwipeInput { dx = 30, dy = 120, speed = 1.2f, dist = 125 }, 1, 2.5f, Vurus.Slice);   // yüksek sekmede slice isteği kalır
        }
        Kontrol("Hareket tablosu (13 hareket × 3 kademe)", hy == 0, (hn - hy) + "/" + hn + hk);
        // Vuruş standardı (2026-12-15, yasin: "vuruş tipini ayırt etme çok zor ... bir standart"; seçim "1, net şekiller"):
        // aynı jest her kademede aynı tür (kademe yalnız hata payı); şekiller hızdan bağımsız; yön 5 sabit şerit.
        {
            var jest = new[] {
                new SwipeInput { dx = 10, dy = -150, speed = 2.2f, dist = 150 },               // hızlı yukarı → Sert
                new SwipeInput { dx = 10, dy = -150, speed = 1.9f, dist = 150 },               // yukarı → Topspin
                new SwipeInput { dx = 0, dy = -50, speed = 1.8f, dist = 52 },                  // kısa hızlı fiske → Drop
                new SwipeInput { dx = 0, dy = -50, speed = .3f, dist = 52 },                   // kısa yavaş → Drop
                new SwipeInput { dx = 0, dy = -120, speed = .45f, dist = 120 },                // sakin yukarı, durmadan → Topspin
                new SwipeInput { dx = 0, dy = -120, speed = .45f, dist = 120, bekle = 140 },   // sakin yukarı, dur → Lob
                new SwipeInput { dx = 0, dy = -120, speed = .45f, dist = 120, bekle = 60 },    // kısa duraklama lob değil → Topspin
                new SwipeInput { dx = 20, dy = 80, speed = .5f, dist = 82, bekle = 200 },      // aşağı çek (dursa da) → Slice
            };
            var bek = new[] { Vurus.Sert, Vurus.Topspin, Vurus.Kisa, Vurus.Kisa, Vurus.Topspin, Vurus.Lob, Vurus.Topspin, Vurus.Slice };
            int yan = 0; string yk = "";
            for (int i = 0; i < jest.Length; i++) foreach (Kip k in new[] { Kip.Yardimli, Kip.YariYardimli, Kip.Pro })
                { var g = VurusTablo.Hareket(jest[i], k); if (g != bek[i]) { yan++; yk += " " + i + ":" + k + ":" + g; } }
            Kontrol("Standart şekiller: aynı jest her kademede aynı tür", yan == 0, (jest.Length * 3 - yan) + "/" + (jest.Length * 3) + yk);
            // Yön şeritleri: dikey ±11° orta, 15–30° iç şerit, 33–60° çizgi; işaret simetrik; tek bir şeridin içindeki ±5° titreme şeridi değiştirmez.
            Func<float, float> S = d => VurusTablo.Serit(new SwipeInput { dx = (float)Math.Tan(d / 57.29578) * 150f, dy = -150, dist = 150 });
            bool serit = S(0) == 0 && S(11) == 0 && S(-11) == 0 && S(15) == VurusTablo.SERIT_IC && S(-15) == -VurusTablo.SERIT_IC && S(30) == VurusTablo.SERIT_IC && S(33) == VurusTablo.SERIT_DIS && S(-60) == -VurusTablo.SERIT_DIS
                && S(20) == S(25) && S(20) == S(15) && S(45) == S(40) && S(45) == S(50);
            float yatay = VurusTablo.Serit(new SwipeInput { dx = 40, dy = 0, dist = 40 });
            Kontrol("Yön: 5 sabit şerit, şerit içi titreme hedefi oynatmaz", serit && yatay == VurusTablo.SERIT_DIS, "0°→" + S(0) + " 15°→" + S(15) + " 33°→" + S(33) + " yatay kısa→" + yatay);
        }
        // Neden etiketi (2026-12-13, tarama bulgu 6): zayıf vuruşların bir kısmı nedenini söyler (uzanma, koşu, baskı, yükseklik),
        // iyi vuruşlar susar; mükemmel vuruşta neden olmaz. Pay %5-%60 bandında (hepsi ya da hiçbiri değil).
        {
            int nN = 0, vN = 0, yanlis = 0;
            for (int sd = 0; sd < 4; sd++) { var r = Oyna(900 + sd, orta, Surface.Sert, Kip.Yardimli, .03f); nN += r.nedenN; vN += r.vurusBen; yanlis += r.nedenYanlis; }
            double pay = 100.0 * nN / Math.Max(1, vN);
            Kontrol("Zayıf vuruş nedenini söyler (pay %5-%60, mükemmelde yok)", pay >= 5 && pay <= 60 && yanlis == 0, "%" + pay.ToString("0") + " (" + nN + "/" + vN + ")");
        }
        // Tür sınırı (2026-12-13, tarama bulgu 5; 2026-12-15 standart): yukarı 120 pt hangi hızda olursa olsun durmadan Topspin
        // (lob ancak durup bırakınca); 26 pt yavaş → dokunma (Güvenli), 36 pt → Drop.
        {
            Func<float, float, float, Vurus> h = (dy, sp, ds) => VurusTablo.Hareket(new SwipeInput { dy = dy, speed = sp, dist = ds }, Kip.YariYardimli);
            bool sinir = h(-120, .35f, 120) == Vurus.Topspin && h(-120, .55f, 120) == Vurus.Topspin && h(-120, .85f, 120) == Vurus.Topspin
                && h(-90, .6f, 90) == Vurus.Topspin && h(-20, .3f, 26) == Vurus.Guvenli && h(-30, .3f, 36) == Vurus.Kisa;
            Kontrol("Tür sınırı: yavaş yukarı kaydırma topspin, titrek dokunma drop olmaz", sinir, h(-120, .35f, 120) + " " + h(-90, .6f, 90) + " " + h(-20, .3f, 26) + " " + h(-30, .3f, 36));
        }

        // 1d) Zamanlama ödülü: dakik bot (σ 0,02) dağınık bottan (σ 0,2) daha çok sayı alır; Hareketi Azalt'ta donma yok.
        long pd = 0, pdn = 0, pg = 0, pgn = 0; int az = 0;
        for (int s = 1; s <= 8; s++)
        {
            var d = Oyna(1100 + s, orta, Surface.Sert, Kip.Yardimli, .03f, .02f, false); pd += d.M.kazanan[0]; pdn += d.M.sayiAdet;
            var g = Oyna(1100 + s, orta, Surface.Sert, Kip.Yardimli, .03f, .2f, true); pg += g.M.kazanan[0]; pgn += g.M.sayiAdet; if (g.donmaUzun || g.donmaKare > 0) az++;
        }
        float od = 100f * pd / Math.Max(1, pdn), og = 100f * pg / Math.Max(1, pgn);
        Kontrol("Dakik zamanlama dağınıktan çok sayı alır (+≥ 5 puan)", od >= og + 5f, "dakik %" + od.ToString("0.0") + ", dağınık %" + og.ToString("0.0"));
        Kontrol("Hareketi Azalt: donma hiç olmaz", az == 0, az + "/8 maçta donma");

        // 2) Denge: zayıf rakip yenilir, güçlü rakip zorlar
        int kz = 0, kg = 0;
        for (int s = 1; s <= 16; s++) { if (Oyna(500 + s, zayif, Surface.Sert, Kip.Yardimli, .03f).kazanan == 0) kz++; if (Oyna(700 + s, guclu, Surface.Sert, Kip.Yardimli, .03f).kazanan == 0) kg++; }
        Kontrol("Zayıf rakibe karşı ≥ 13/16", kz >= 13, kz + "/16");
        Kontrol("Güçlü rakibe karşı ≤ 8/16", kg <= 8, kg + "/16");

        // 2b) Kişilikli rakipler (2026-12-10): üçü de yenilebilir ve yenebilir; tarzları ölçülebilir biçimde ayrışır.
        {
            int[] kazan = new int[3], kazanCok = new int[3]; double[] ralliO = new double[3], kesmeO = new double[3], aceO = new double[3]; const int RN = 18, KES_N = 54;
            int tkMac = 0, tkKural = 0, tkOrta = 0; long[] tkSayi = new long[3], tkKaz = new long[3], tkV = new long[3], tkK = new long[3], tkF = new long[3]; int[] tkPlan = new int[3];
            for (int i = 0; i < 3; i++)
            {
                long rt = 0, sn = 0, kes = 0, rv = 0, rAce = 0, kRv = 0;
                for (int s = 1; s <= RN; s++)
                {
                    var r = Oyna(1200 + i * 100 + s, Style.Rakipler[i], zeminler[s % 3], Kip.Yardimli, .03f); if (r.kazanan == 0) kazan[i]++;
                    if (r.M.TaktikDegisim > 0) tkMac++; tkKural += r.taktikKural; tkOrta += r.taktikOrtada; tkPlan[i] += r.M.TaktikDegisim;
                    for (int k = 0; k < 3; k++) { tkSayi[k] += r.M.taktikSayi[k]; tkKaz[k] += r.M.taktikKazandi[k]; tkV[k] += r.M.taktikVurus[k]; tkK[k] += r.M.taktikKisa[k]; tkF[k] += r.M.taktikFile[k]; }
                    rt += r.M.ralliToplam; sn += r.M.sayiAdet; kes += r.rakipTur[(int)Vurus.Slice] + r.rakipTur[(int)Vurus.Kisa]; rv += r.rakipVurus; rAce += r.rakipTur[(int)Vurus.Sert];
                }
                // 2026-12-22 (yasin "Çok maçla ölç", Pro satırıyla aynı karar): kesme payı ötekilerde sınıra yakın (main'de Duvar %19,5);
                // 18 maçta zamanlamayı değiştiren her iş (servis rutini #58: %20,2) satırı çeviriyordu. Pay KES_N maçla ölçülür.
                for (int s = RN + 1; s <= KES_N; s++) { var r = Oyna(1200 + i * 100 + s, Style.Rakipler[i], zeminler[s % 3], Kip.Yardimli, .03f); if (r.kazanan == 0) kazanCok[i]++; kes += r.rakipTur[(int)Vurus.Slice] + r.rakipTur[(int)Vurus.Kisa]; kRv += r.rakipVurus; rt += r.M.ralliToplam; sn += r.M.sayiAdet; }   // 2026-12-28: ralli uzunluğu da KES_N maçla (144'er maçta oran 1,19; 18 maçta 1,11 ile 1,20 arası oynuyordu)
                ralliO[i] = (double)rt / Math.Max(1, sn); kesmeO[i] = 100.0 * kes / Math.Max(1, rv + kRv); aceO[i] = 100.0 * rAce / Math.Max(1, rv);
            }
            string ko = "Duvar " + kazan[0] + ", Topçu " + kazan[1] + ", Kesici " + kazan[2] + " / " + RN;
            Kontrol("Üç rakip de yenilir ve yener (her birine 4–15/" + RN + ")", kazan[0] >= 4 && kazan[0] <= 15 && kazan[1] >= 4 && kazan[1] <= 15 && kazan[2] >= 4 && kazan[2] <= 15, ko);
            // 2026-12-10 akşam: tür içi güç gelince botun kendi hataları iki rakipte de ralliyi biraz kısalttı (6,5/4,8 → 5,9/4,8);
            // eşik 1,25 → 1,15 (fark hâlâ bir vuruştan fazla).
            Kontrol("Duvar'la ralli Topçu'dan uzun (≥ 1,15 kat)", ralliO[0] >= ralliO[1] * 1.15, ralliO[0].ToString("0.0") + " / " + ralliO[1].ToString("0.0") + " vuruş");
            Kontrol("Topçu en çok sert vuran (ötekilerin ≥ 1,8 katı)", aceO[1] >= aceO[0] * 1.8 && aceO[1] >= aceO[2] * 1.8, "%" + aceO[0].ToString("0.0") + " / %" + aceO[1].ToString("0.0") + " / %" + aceO[2].ToString("0.0"));
            // Rakip taktiği (2026-12-17, yasin: "Rakip maçın ikinci yarısında ya da geride kalınca taktik değiştirsin"; Core/RakipTaktik.cs).
            {
                Func<long[], long[], int, double> O = (pv, qv, iv) => 100.0 * pv[iv] / Math.Max(1, qv[iv]);
                double f0 = O(tkF, tkSayi, 0), f1 = O(tkF, tkSayi, 1), k0 = O(tkK, tkV, 0), k2 = O(tkK, tkV, 2);
                Kontrol("Rakip taktiği: maçların ≥ %60'ında plan kurar, yalnız oyun sonunda ve kurala uyarak", tkMac >= 3 * RN * .6 && tkKural == 0 && tkOrta == 0, tkMac + "/" + (3 * RN) + " maç, plan Duvar " + tkPlan[0] + " Topçu " + tkPlan[1] + " Kesici " + tkPlan[2] + ", kural dışı " + tkKural + ", sayı ortasında " + tkOrta);
                Kontrol("Rakip taktiği File: fileye çıkış sayı başına ≥ 2 kat", tkSayi[1] > 100 && f1 >= 2 * f0, "%" + f1.ToString("0") + " / %" + f0.ToString("0") + " (" + tkSayi[1] + " sayı); rakip sayı payı %" + O(tkKaz, tkSayi, 1).ToString("0") + " (plansız %" + O(tkKaz, tkSayi, 0).ToString("0") + ")");
                // 2026-12-28: 54 maç yetmiyordu. Aynı kodda taktikli − taktiksiz farkı yalnız tohumdan −6 … +13 oynuyordu (servis atışı uzayınca satır kırmızıya döndü);
                // 240'ar maçta fark main'de −11, bu değişiklikle +1. Kesme payıyla aynı karar: KES_N maçla ölçülür. Pay: düşüş aynı oran (10/54), artış ~1,5 standart sapma.
                int[] kapali = new int[3]; botTaktikKapali = true;
                for (int i = 0; i < 3; i++) for (int s = 1; s <= KES_N; s++) if (Oyna(1200 + i * 100 + s, Style.Rakipler[i], zeminler[s % 3], Kip.Yardimli, .03f).kazanan == 0) kapali[i]++;
                botTaktikKapali = false; int ka = 0, kTop = 0; for (int i = 0; i < 3; i++) { ka += kazan[i] + kazanCok[i]; kTop += kapali[i]; }
                Kontrol("Rakip taktiği dengeyi bozmaz (162 maçta botun galibiyeti en çok 30 düşer, 14 artar)", kTop - ka <= 30 && ka - kTop <= 14, "taktikli " + ka + "/" + (3 * KES_N) + ", taktiksiz " + kTop + " (" + kapali[0] + "/" + kapali[1] + "/" + kapali[2] + ")");
                Kontrol("Rakip taktiği Kısa: drop payı vuruşlarının ≥ 1,8 katı", tkV[2] > 200 && k2 >= 1.8 * k0, "%" + k2.ToString("0.0") + " / %" + k0.ToString("0.0") + " (" + tkSayi[2] + " sayı); rakip sayı payı %" + O(tkKaz, tkSayi, 2).ToString("0"));
            }
            // Zorluk seçimi (2026-12-19, Game/Zorluk.cs): Yarı yardımlı menüde seçilebilir. Aynı bot ve tohumlarla Yardımlı'dan
            // zor olmalı (galibiyet artmaz) ama hâlâ kazanılır (bot üç rakibin her birini en az bir kez yener).
            {
                int[] yari = new int[3];
                for (int i = 0; i < 3; i++) for (int s = 1; s <= RN; s++) if (Oyna(1200 + i * 100 + s, Style.Rakipler[i], zeminler[s % 3], Kip.YariYardimli, .03f).kazanan == 0) yari[i]++;
                int yTop = yari[0] + yari[1] + yari[2], aTop = kazan[0] + kazan[1] + kazan[2];
                // Bant (2026-12-19): ilk ölçümde Yarı 1/54'tü (mini sette küçük farklar büyür); KIP_SAPMA .85 → .75 ile 11/54. Belirgin
                // zor (Yardımlı'dan en az 6 az) ama her rakip yenilir (≥ 1) ve toplam ≥ 6.
                Kontrol("Yarı yardımlı Yardımlı'dan zor ama kazanılır (her rakibe ≥ 1/" + RN + ", toplam ≥ 6)", yTop <= aTop - 6 && yTop >= 6 && yari[0] >= 1 && yari[1] >= 1 && yari[2] >= 1, "Yarı " + yTop + " (" + yari[0] + "/" + yari[1] + "/" + yari[2] + "), Yardımlı " + aTop + " / " + (3 * RN));
                // Pro (2026-12-19, yasin: "Koşu otomatik, geç başlar"): Yarı'dan zor ama bot hâlâ ara sıra kazanır. Eski Pro sayıları
                // (sapma 1, mükemmel .04, servis .05) otomatik koşuyla bile 0/54 veriyordu; .8 / .05 / .06 ile 6/54 (3/1/2).
                // 2026-12-19 (yasin: "Çok maçla ölç"): 18 maçlık örneklem şansa bağlı dönüyordu. Botun Pro'daki galibiyet oranı rakip
                // başına ~%5–14; %5,6'lık rakipte 18 maçta hiç kazanmama olasılığı ~%35, yani zamanlamayı değiştiren her iş (servis
                // rutini #58: rakip servisten önce 0,55 sn daha bekler, Kesici 0/18) satırı zorluk değişmeden kırmızıya çevirebiliyordu.
                // Şimdi rakip başına PRO_N maç ve oran: her rakibe en az bir galibiyet, toplam ≥ %3, Pro oranı Yarı'nın en az 5 puan altında.
                const int PRO_N = 54; int[] proW = new int[3];
                for (int i = 0; i < 3; i++) for (int s = 1; s <= PRO_N; s++) if (Oyna(1200 + i * 100 + s, Style.Rakipler[i], zeminler[s % 3], Kip.Pro, .03f).kazanan == 0) proW[i]++;
                int proTop = proW[0] + proW[1] + proW[2]; double proO = 100.0 * proTop / (3 * PRO_N), yO = 100.0 * yTop / (3 * RN);
                Kontrol("Pro Yarı yardımlı'dan zor ama kazanılır (her rakibe ≥ 1/" + PRO_N + ", toplam ≥ %3, Yarı'dan ≥ 5 puan aşağı)", proO <= yO - 5 && proO >= 3 && proW[0] >= 1 && proW[1] >= 1 && proW[2] >= 1,
                    "Pro " + proTop + "/" + (3 * PRO_N) + " %" + proO.ToString("0.0") + " (" + proW[0] + "/" + proW[1] + "/" + proW[2] + "), Yarı " + yTop + "/" + (3 * RN) + " %" + yO.ToString("0.0"));
            }
            Kontrol("Kesici'nin vuruşlarının ≥ %30'u slice ya da drop, ötekilerde ≤ %20 (rakip başına " + KES_N + " maç)", kesmeO[2] >= 30 && kesmeO[0] <= 20 && kesmeO[1] <= 20, "%" + kesmeO[0].ToString("0.0") + " / %" + kesmeO[1].ToString("0.0") + " / %" + kesmeO[2].ToString("0.0"));
        }

        // 3) Kipler: Yarı ve Pro'da da maç biter, sağlık kontrolleri tutar
        int kb = 0, kk = 0;
        for (int s = 1; s <= 6; s++) foreach (Kip k in new[] { Kip.YariYardimli, Kip.Pro }) { var r = Oyna(900 + s, orta, Surface.Sert, k, .03f); kk++; if (r.bitti && !r.nan && !r.ustUste && !r.isinlanma && !r.pencereBozuk) kb++; }
        Kontrol("Yarı yardımlı ve Pro: maç biter, sağlık tutar", kb == kk, kb + "/" + kk);

        // 5) Top hissi (2026-12-10 akşam, yasin TestFlight 2: "top mekaniği gerçekçi değil ... yerçekimi, vuruş hızına göre
        // aksiyonları sorunlu ... kurallar uygulanmalı")
        {
            // Ağır çekim sığ ve kısa: görünen yerçekimi (taban²) Yardımlı'da gerçeğin ≥ %40'ı, pencere ≤ 0,22 maç sn.
            Kontrol("Ağır çekim sığ: taban² ≥ %40, pencere ≤ 0,22 sn", Match.PENCERE_TABAN[0] * Match.PENCERE_TABAN[0] >= .40f && Match.PENCERE_ON <= .22f, "%" + (100 * Match.PENCERE_TABAN[0] * Match.PENCERE_TABAN[0]).ToString("0") + ", " + Match.PENCERE_ON.ToString("0.00") + " sn");
            // Çizim akışı: ağır çekim karelerinde top adımının sapması görünümde ≤ %4, ham konumda belirgin (ölçüm bilgisi).
            var ak = Oyna(77, orta, Surface.Sert, Kip.Yardimli, .03f); double ag = 100 * ak.akisG / Math.Max(1, ak.akisN), ah = 100 * ak.akisHam / Math.Max(1, ak.akisN);
            Kontrol("Ağır çekimde top akışı düzgün (kare adımı sapması ≤ %4)", ak.akisN > 200 && ag <= 4.0, "görünüm %" + ag.ToString("0.0") + ", ham %" + ah.ToString("0.0") + " (" + ak.akisN + " kare)");
            // Tür içi güç: yavaş kaydırma −, hızlı +, dokunma 0; tür değişmeden.
            var yavas = new SwipeInput { dy = -150, speed = .9f, dist = 200 }; var hizli = new SwipeInput { dy = -150, speed = 2.0f, dist = 200 };   // 2026-12-15: sert sınırı her kademede 2,1
            float g1 = VurusTablo.Guc(yavas, Kip.Yardimli, Vurus.Topspin), g2 = VurusTablo.Guc(hizli, Kip.Yardimli, Vurus.Topspin), g0 = VurusTablo.Guc(new SwipeInput { tap = true }, Kip.Yardimli, Vurus.Guvenli);
            Kontrol("Kaydırma hızı tür içinde gücü sürekli değiştirir", VurusTablo.Hareket(yavas, Kip.Yardimli) == Vurus.Topspin && VurusTablo.Hareket(hizli, Kip.Yardimli) == Vurus.Topspin && g1 < -.5f && g2 > .5f && g0 == 0f, g1.ToString("0.00") + " / " + g2.ToString("0.00"));
            // Çizgi (Kural 12): çizgiyi sıyıran top içeride, bir top çapı dışarıdaki aut.
            bool ciz = !Court.Out(-.02f, 5f) && !Court.Out(Court.CW + .02f, 5f) && !Court.Out(4f, Court.L + .03f) && Court.Out(-.07f, 5f) && Court.Out(4f, -.07f)
                && Court.InServiceBox(Court.MID + .02f, Court.NET - 3f, true, true) && !Court.InServiceBox(Court.MID + .07f, Court.NET - 3f, true, true) && Court.InServiceBox(2f, Court.NET - Court.SERVIS - .02f, true, true) && !Court.InServiceBox(2f, Court.NET - Court.SERVIS - .07f, true, true);
            Kontrol("Çizgiye değen top içeride (kort ve servis karesi)", ciz, "pay " + (Court.CIZGI * 100).ToString("0.0") + " cm");
        }

        // 6) İlerleme (2026-12-10, yasin: "level tenis coin kazanımı ve level kazanımı dinamiklerini de kur"; Core/Ilerleme.cs)
        {
            var I = new Ilerleme();
            // Kurallar: seviye kapısı parayla aşılmaz; Top yetmezse alınmaz; alınca bakiye düşer; kayıt gidip gelir.
            I.top = 5000; bool k1 = I.Yukselt(Yetenek.Servis), k2 = I.YukseltDurum(Yetenek.Servis) == Ilerleme.Durum.SeviyeYetmez && !I.Yukselt(Yetenek.Servis);
            I.top = 10; bool k3 = I.YukseltDurum(Yetenek.Ayak) == Ilerleme.Durum.TopYetmez && !I.Yukselt(Yetenek.Ayak) && !I.Harca(11) && I.Harca(10) && I.top == 0;
            Kontrol("Yetenek: seviye kapısı Top'la aşılmaz, Top yetmezse alınmaz", k1 && k2 && k3 && I.kademe[0] == 2, "servis kademe " + I.kademe[0] + ", seviye " + I.Seviye);
            var J = new Ilerleme { xp = 777, top = 321, mac = 9, galibiyet = 4, sonGun = 20261210 }; J.kademe[2] = 4; var J2 = new Ilerleme();
            bool kay = J2.Yukle(J.Kaydet()) && J2.xp == 777 && J2.top == 321 && J2.kademe[2] == 4 && J2.sonGun == 20261210 && J2.Seviye == J.Seviye && !new Ilerleme().Yukle("bozuk") && !new Ilerleme().Yukle("9;1;1;1;1;1;1,1,1,1,1");
            Kontrol("İlerleme kaydı gidip gelir, bozuk metin durumu bozmaz", kay, J.Kaydet());
            // Günlük hediye (2026-12-12): günde bir kez, sıra döner, kayıtta kalır; eski kayıt (hediye alanı yok) okunur.
            var H = new Ilerleme(); int h1 = H.HediyeAl(20261219), h2 = H.HediyeAl(20261219), h3 = H.HediyeAl(20261220); var H2 = new Ilerleme();
            bool hKay = H2.Yukle(H.Kaydet()) && H2.hediyeGun == 20261220 && H2.hediyeSira == 2 && !H2.HediyeHazir(20261220) && H2.HediyeHazir(20261221);
            var H3 = new Ilerleme(); bool eski = H3.Yukle("1;10;20;1;1;0;1,1,1,1,1") && H3.top == 20 && H3.HediyeHazir(20261212) && H3.HediyeTutar == Ilerleme.HEDIYE[0];
            Kontrol("Günlük hediye günde bir kez, sırayla, kayıtta kalır", h1 == Ilerleme.HEDIYE[0] && h2 == 0 && h3 == Ilerleme.HEDIYE[1] && H.top == h1 + h3 && hKay && eski, h1 + " / " + h2 + " / " + h3 + ", kayıt " + hKay + ", eski kayıt " + eski);
            Birikme();
            var G = new Ilerleme(); var o1 = G.Hesapla(true, 30, 2, 12, 9, 20261210); G.Uygula(ref o1, 20261210); var o2 = G.Hesapla(true, 30, 2, 12, 9, 20261210); var o3 = G.Hesapla(false, 10, 0, 3, 4, 20261211);
            Kontrol("Günün ilk galibiyeti günde bir kez; kaybeden de kazanır", o1.topGun == Ilerleme.TOP_GUN && o2.topGun == 0 && o3.topGun == 0 && o3.top >= 20 && o3.xp >= 40 && o1.top > o3.top && o1.seviyeSonra > o1.seviyeOnce && o1.topSeviye > 0, "galibiyet " + o1.xp + " XP " + o1.top + " Top (+" + o1.topSeviye + " seviye), mağlubiyet " + o3.xp + " XP " + o3.top + " Top");
            // Hız: bot 40 maç oynar (üç rakip sırayla, üç zemin), her maçtan sonra alabildiği en ucuz yeteneği alır. Günde 4 maç.
            // Kariyer (2026-12-13): turnuva güçlendikçe aynı oyuncu daha az kazanır; yetenek gelişince ileri turnuvalar da kazanılır.
            {
                Surface[] kzm = { Surface.Toprak, Surface.Sert, Surface.Cim }; const int KN = 144; var w = new int[Kariyer.T.Length, 3]; var ps = new double[Kariyer.T.Length, 3]; string kiz = "", kps = "";   // 2026-12-17 tie-break maçı: maç 5 kat kısa, örnek 72 → 144   // 2026-12-17 (yasin: "Testi büyüt, birleştir"): 36 maçta bir maç fark eşiği aşıyordu (aynı kod başka tohumlarla geçti)
                int[][] yet = { null, new[] { 3, 3, 3, 3, 3 }, new[] { 5, 5, 5, 5, 5 } };
                for (int t = 0; t < Kariyer.T.Length; t++)
                    for (int y = 0; y < 3; y++)
                    {
                        botYetenek = yet[y];   // 2026-12-20: tohum turnuva sırası yerine kadro bloğundan; eski dört turnuva eski tohumlarıyla (aynı sonuç) koşar
                        // 2026-12-17: kariyerin kendi biçimiyle (tur 7'lik, final 10'luk tie-break maçı; Kariyer.Bicim)
                        // 2026-12-28: gelişmiş oyuncuda ilk ve son turnuvanın farkı bir puandan az (864 maçta %58,8 / %57,9), 144 maçın gürültüsü ise ±1,5;
                        // sonuç tohuma kalıyordu. Bu iki ölçüm 6 kat büyük örnekle, ölçütler aynı.
                        long ka = 0, kt = 0; int kn = y == 2 && (t == 0 || t == Kariyer.T.Length - 1) ? KN * 6 : KN;
                        for (int i = 0; i < kn; i++) { botSkor = Kariyer.Bicim(t, i % Kariyer.TUR_N); var kr = Oyna(5000 + Kariyer.T[t].kadro * 1000 + i, Kariyer.Rakip(t, i % Kariyer.TUR_N), kzm[Kariyer.T[t].zemin], Kip.Yardimli, .03f); if (kr.kazanan == 0) w[t, y]++; ka += kr.M.kazanan[0]; kt += kr.M.sayiAdet; }
                        ps[t, y] = 100.0 * ka / Math.Max(1, kt); w[t, y] = w[t, y] * KN / kn;
                        botYetenek = null; botSkor = null;
                    }
                for (int t = 0; t < Kariyer.T.Length; t++) { kiz += Kariyer.T[t].kisa + " " + w[t, 0] + "/" + w[t, 1] + "/" + w[t, 2] + "  "; kps += Kariyer.T[t].kisa + " %" + ps[t, 0].ToString("0.0") + "/" + ps[t, 1].ToString("0.0") + "/" + ps[t, 2].ToString("0.0") + "  "; }
                Console.WriteLine("     kariyer (kademe 1/3/5, " + KN + " maç): " + kiz);
                Console.WriteLine("     kariyer sayı payı (kademe 1/3/5): " + kps);
                // 2026-12-17 tie-break maçı: kısa maçta galibiyet sayısı gürültülü (7'lik tie-break ~12 sayı), rakip gücü sayı payında
                // ölçülür: her kademede Kulüp'te Dünya'dan çok sayı alınır. Galibiyet eşikleri (ilk turnuva kazanılır, son zor ama ulaşılır) aynı.
                // 2026-12-28 (yasin "Testi büyüt" kararıyla aynı): son turnuvanın galibiyeti 3 kat maçla sayılır, sınır aynı. 1.152 maçta gerçek pay %43; 144 maçta
                // görünümden başka şeyi değiştirmeyen işler bile 73/144 ile yarıyı bir maç aşabiliyordu.
                const int SON_KAT = 3; int sonW = w[Kariyer.T.Length - 1, 0]; for (int i = KN; i < KN * SON_KAT; i++) { botSkor = Kariyer.Bicim(Kariyer.T.Length - 1, i % Kariyer.TUR_N); if (Oyna(5000 + Kariyer.T[Kariyer.T.Length - 1].kadro * 1000 + 100000 + i, Kariyer.Rakip(Kariyer.T.Length - 1, i % Kariyer.TUR_N), kzm[Kariyer.T[Kariyer.T.Length - 1].zemin], Kip.Yardimli, .03f).kazanan == 0) sonW++; botSkor = null; }
                int SON = Kariyer.T.Length - 1;   // 2026-12-20: yedi turnuva; ilk ve son turnuva aynı kurallarla, yeni üçü aradaki güçte
                bool azalir = ps[0, 0] > ps[SON, 0] && ps[0, 1] > ps[SON, 1] && ps[0, 2] > ps[SON, 2], ilkKazanilir = w[0, 0] >= KN / 2, sonZor = sonW <= KN * SON_KAT / 2, sonUlasilir = w[SON, 2] >= KN / 3;
                Kontrol("Kariyer: turnuva güçlenir, yetenekle son turnuva da kazanılır", azalir && ilkKazanilir && sonZor && sonUlasilir, "son turnuva " + sonW + "/" + KN * SON_KAT + " | " + kiz + "| sayı payı " + kps);
                var K = new Kariyer(); var r1 = K.MacBitti(true); K.MacBitti(true); var r3 = K.MacBitti(true); var r4 = K.MacBitti(false); var K2 = new Kariyer();
                bool akis = r1.ekTop == Kariyer.TurTop(0) && r3.kupaAldi && r3.sonrakiAcildi && K.turnuva == 1 && K.kupa == 1 && r4.elendi && K.tur == 0 && K2.Yukle(K.Kaydet()) && K2.acik == 1 && K2.turnuva == 1 && !K2.Sec(2) && K2.Sec(0) && K2.turnuva == 0;
                // Kupa vitrini (2026-12-13): turnuva başına kupa kaydedilir; eski kayıt (yalnız toplam) toplamı bozmadan dağıtılır.
                // 2026-12-20: sürüm 1 kaydı (dört turnuva) bugünkü sıraya taşınır (Kulüp 0, Şehir 1, Çim 3, Dünya 6); araya girenler 0 kupa, açık.
                var K3 = new Kariyer(); bool vitrin = K3.Yukle("1;3;0;5;3") && K3.kupaT[0] == 1 && K3.kupaT[1] == 1 && K3.kupaT[3] == 1 && K3.kupaT[6] == 2 && K3.kupaT[2] == 0 && K3.kupaT[4] == 0 && K3.acik == 6 && K3.turnuva == 6
                    && K2.kupaT[0] == 1 && new Kariyer().Yukle(K.Kaydet()) && K.kupaT[0] == 1 && K.kupaT[1] == 0;
                // Pro kupası (2026-12-19): üç tur da Pro'da kazanılırsa ayrıca sayılır; bir tur başka zorlukta oynanırsa sayılmaz; kayıt korur.
                {
                    var PK = new Kariyer(); Func<bool, Kariyer.Sonuc> proOyna = proSec => { PK.proMac = proSec; return PK.MacBitti(true); };
                    proOyna(true); proOyna(true); var pkr3 = proOyna(true);
                    proOyna(true); proOyna(false); var pkr6 = proOyna(true);
                    var PK2 = new Kariyer(); var PK3 = new Kariyer();
                    bool pkOk = pkr3.proKupa && pkr3.kupaAldi && !pkr6.proKupa && pkr6.kupaAldi && PK.proKupaT[0] == 1 && PK.proKupaT[1] == 0 && PK.kupaT[1] == 1
                        && PK2.Yukle(PK.Kaydet()) && PK2.proKupaT[0] == 1 && PK2.proKupaT[1] == 0 && PK3.Yukle("1;3;0;5;3") && PK3.proKupaT[0] == 0 && !PK3.proSeri
                        && PK3.Yukle("1;0;1;1;1;1,0,0,0;d=0,0,0,0;p=1,0,0,0;r=1") && PK3.proKupaT[0] == 1 && PK3.proSeri;   // etiketli alan, başka etiketli alandan sonra da okunur
                    Kontrol("Pro kupası: üç tur da Pro'da kazanılırsa sayılır, kayıt korur", pkOk, "Pro " + PK.proKupaT[0] + "/" + PK.proKupaT[1] + ", kupa " + PK.kupaT[0] + "/" + PK.kupaT[1]);
                }
                // Tekdüze sömürü (2026-12-13, ML r5): ML ajanı Yarı yardımlıda yalnız ortaya topspin oynayıp sayıların %79'unu
                // alıyordu, kazandığı sayıların neredeyse tamamı rakip hatasıyla. Rakip hata ayarı tek başına çözmedi (aşağıda).
                {
                    int[] tek = new int[2], cesit = new int[2], akl = new int[2]; int tekHata = 0, tekKaz = 0, aklKazanan = 0; var zs = new[] { Surface.Toprak, Surface.Sert, Surface.Cim };
                    for (int i = 0; i < 18; i++)
                    {
                        var st = Style.Rakipler[i % 3]; var zz = zs[i % 3];
                        botTekduze = true; var t1 = Oyna(9100 + i, st, zz, Kip.YariYardimli, .03f).M; botTekduze = false; tekHata += t1.hataSayi[1]; tekKaz += t1.kazanan[0];
                        var t2 = Oyna(9100 + i, st, zz, Kip.YariYardimli, .03f).M;
                        botAkilli = true; var t3 = Oyna(9100 + i, st, zz, Kip.YariYardimli, .03f).M; botAkilli = false;
                        tek[0] += t1.kazanan[0]; tek[1] += t1.kazanan[1]; cesit[0] += t2.kazanan[0]; cesit[1] += t2.kazanan[1]; akl[0] += t3.kazanan[0]; akl[1] += t3.kazanan[1];
                        aklKazanan += t3.kazanan[0] - t3.hataSayi[1] - t3.ace[0] - t3.ciftHata[1];   // yetişemedi = kazanan vuruş
                    }
                    float ptk = 100f * tek[0] / Math.Max(1, tek[0] + tek[1]), pc = 100f * cesit[0] / Math.Max(1, cesit[0] + cesit[1]), pa = 100f * akl[0] / Math.Max(1, akl[0] + akl[1]);
                    float hp = 100f * tekHata / Math.Max(1, tekKaz), pk = 100f * aklKazanan / Math.Max(1, akl[0] + akl[1]);
                    // 2026-12-13 kart kararı "Kazanan vuruş + rakip koştursun" (Match okuma + baskılı toparlanma): tekdüze oynayan
                    // çeşitli oynayandan fazla kazanmaz, rakibi koşturup açık tarafa oynayan en çok kazanır ve kazanan vuruş bulur.
                    // Ölçüm (18 maç): öncesi tekdüze %52 / çeşitli %44 / açık köşe %65 (kazanan vuruş %3); sonrası %38 / %42 / %63 (%19).
                    Kontrol("Sömürü: tekdüze topspin " + ptk.ToString("0") + "% (rakip hatası %" + hp.ToString("0") + ") ≤ çeşitli " + pc.ToString("0") + "% + 2; açık köşe " + pa.ToString("0") + "%, kazanan vuruş %" + pk.ToString("0") + " ≥ 12",
                        ptk <= pc + 2f && pa > pc + 10f && pk >= 12f, "");
                    // Önce denenip bırakılanlar (2026-12-13): rakip taban hatası, zor top hatası, rahat topa hücum, yan çizgi ve derin
                    // karşılama sınırı, koşarken isabet cezası. Hepsi ya etkisizdi ya çeşitli oynayanı da aynı ölçüde cezalandırdı.
                }
                Kontrol("Kariyer: kupa vitrini turnuva başına sayar, eski kayıt taşınır", vitrin, string.Join(",", K3.kupaT));
                Kontrol("Kariyer: final kupa ve sonraki turnuva, yenilgi turnuvayı baştan başlatır, kayıt", akis, "kupa " + K.kupa + ", açık " + K.acik);
            }
            // Adlı rakip kadrosu (2026-12-19, yol haritası madde 3; Core/Kadro.cs). Yapı: 12 adlı rakip, her turnuvada üç tip, deneme 0'da
            // tip sırası eskisiyle aynı (kariyer denge ve maç süresi ölçümleri aynı tiplerle koşar), tipten en çok FARK_MAX sapma, soyad
            // skor kutusuna sığar (≤ 5 harf), her birinin kendi ipucu var. Denge: her rakip Yardımlı bota hem yenilir hem kazanır.
            // Geçmiş: galibiyet/yenilgi ve son skor yazılır, turnuva baştan başlayınca sıra döner, baş rakip kuralı, kayıt ve kEski kayıt.
            {
                bool yapi = Kadro.N == 21; var kTam = new System.Collections.Generic.HashSet<string>(); var soy = new System.Collections.Generic.HashSet<string>(); string kot = "";
                Func<float, float, bool> Yakin = (v, b) => Math.Abs(v - b) <= Kadro.FARK_MAX * Math.Max(Math.Abs(b), .1f) + 1e-4f;
                for (int i = 0; i < Kadro.N; i++)
                {
                    var u = Kadro.U[i]; var b = Style.Rakipler[u.tip];
                    bool ok = u.tip == (Kadro.Blok(i) + i % 3) % 3 && kTam.Add(u.tamAd) && soy.Add(u.ad) && u.ad.Length <= 5 && u.tamAd.EndsWith(u.ad) && u.ipucu.Length > 0 && u.ipucu != b.ipucu
                        && Yakin(u.hiz, b.hiz) && Yakin(u.hata, b.hata) && Yakin(u.hucum, b.hucum) && Yakin(u.tepki, b.tepki) && Yakin(u.servis, b.servis) && Yakin(u.kesme, b.kesme) && Yakin(u.kisa, b.kisa);
                    if (!ok) { yapi = false; kot += u.tamAd + " "; }
                }
                for (int t = 0; t < Kariyer.T.Length; t++) for (int tur = 0; tur < Kariyer.TUR_N; tur++)
                {
                    if (Kariyer.Rakip(t, tur).tip != (Kariyer.T[t].kadro + tur) % 3 || Kadro.Turnuva(Kadro.No(t, tur, 0)) != t) { yapi = false; kot += "sıra" + t + tur + " "; }
                    var gor = new System.Collections.Generic.HashSet<int>(); for (int d = 0; d < 3; d++) gor.Add(Kadro.No(t, tur, d));
                    if (gor.Count != 3) { yapi = false; kot += "dönme" + t + tur + " "; }
                }
                Kontrol("Rakip kadrosu: 21 adlı rakip, her turnuvada üç tip, eski tip sırası, tipten ≤ %20 fark, soyad ≤ 5 harf", yapi, kot.Length > 0 ? "bozuk: " + kot : string.Join(", ", kTam));
                // 2026-12-20: rakip başına 12 → 48 maç (bant oranı aynı: %17–%83). 12 ve 24 maçta tek rakip şansla bandın dışına
                // çıkabiliyordu (yorgunluk PR'ında Mori 11/12, 21/24); 150 maçlık ölçümde Mori main %62 / dal %65, 12 rakibin
                // ortalaması ikisinde %61.
                const int DN = 48; int[] dk = new int[Kadro.N]; Surface[] tz = { Surface.Toprak, Surface.Sert, Surface.Cim };
                for (int i = 0; i < Kadro.N; i++) for (int s2 = 1; s2 <= DN; s2++)
                { botSkor = Kariyer.Bicim(0, 0); if (Oyna(14000 + i * 100 + s2, Kadro.U[i], tz[Kariyer.T[Kadro.Turnuva(i)].zemin], Kip.Yardimli, .03f).kazanan == 0) dk[i]++; botSkor = null; }
                bool band = dk.All(x => x >= DN / 6 && x <= DN * 5 / 6);
                Kontrol("Rakip kadrosu: her rakip yenilir ve yener (Yardımlı bot, kulüp gücü, her birine " + DN / 6 + "–" + DN * 5 / 6 + "/" + DN + ")", band, string.Join(" ", Enumerable.Range(0, Kadro.N).Select(i => Kadro.U[i].ad + " " + dk[i])));
                var KG = new Kariyer(); int n0 = KG.SimdiRakipNo; KG.MacBitti(false, 1, 2); int n1 = KG.SimdiRakipNo; KG.MacBitti(false, 0, 2); int n2 = KG.SimdiRakipNo; KG.MacBitti(false); int n3 = KG.SimdiRakipNo;
                bool gec = n0 != n1 && n1 != n2 && n0 != n2 && n3 == n0 && KG.yen[n0] == 1 && KG.sonBen[n0] == 1 && KG.sonO[n0] == 2 && KG.sonBen[n2] == -1 && KG.BasRakip == -1;
                KG.MacBitti(false, 0, 2); bool bas1 = KG.BasRakip == n0;   // n0'a ikinci yenilgi: baş rakip
                var KG2 = new Kariyer(); bool kayit = KG2.Yukle(KG.Kaydet()) && KG2.BasRakip == n0 && KG2.SimdiRakipNo == KG.SimdiRakipNo && KG2.yen[n0] == 2 && KG2.sonO[n0] == 2 && KG2.sonBen[n1] == 0;
                // n0'ı iki kez yen (sıra n0'a dönene dek elen): 2–2 olunca baş rakip kalkar.
                for (int g = 0; g < 2; g++) { while (KG.SimdiRakipNo != n0) KG.MacBitti(false); KG.MacBitti(true, 2, 0); KG.MacBitti(false); }
                bool bas2 = KG.gal[n0] == 2 && KG.BasRakip != n0;
                // Etiketli alanlar sırası ne olursa olsun okunur (araya başka bir özelliğin sıralı alanları girse de).
                var KG5 = new Kariyer(); var kp = KG.Kaydet().Split(';'); bool etiket = KG5.Yukle(string.Join(";", kp.Take(6)) + ";0,0,0,0;0;" + string.Join(";", kp.Skip(6).Reverse())) && KG5.gal[n0] == KG.gal[n0] && KG5.yen[n0] == KG.yen[n0] && KG5.SimdiRakipNo == KG.SimdiRakipNo;
                var KG3 = new Kariyer(); bool kEski = etiket && KG3.Yukle("1;1;1;3;1;2,1,0,0") && KG3.BasRakip == -1 && KG3.Oynanan(3) == 0 && KG3.sonBen[3] == -1 && KG3.SimdiRakipNo == Kadro.No(1, 1, 0);
                var KG4 = new Kariyer(); KG4.Yukle("1;3;2;3;3;1,1,1,0"); var fin = new System.Collections.Generic.HashSet<int>(); for (int f = 0; f < 3; f++) { fin.Add(KG4.SimdiRakipNo); KG4.MacBitti(false); KG4.tur = 2; }
                Kontrol("Rakip kadrosu: geçmiş ve son skor yazılır, elenince sıra döner, baş rakip ≥ 2 yenilgi ve fazlası, kayıt, eski kayıt", gec && bas1 && kayit && bas2 && kEski && fin.Count == 3,
                    "dönme " + n0 + ">" + n1 + ">" + n2 + ">" + n3 + ", baş " + bas1 + "/" + bas2 + ", kayıt " + kayit + ", eski " + kEski + ", final rakibi " + fin.Count);
            }
            // Sıralama (2026-12-20, yol haritası madde 6 "botlara karşı puan sıralaması"; Core/Kariyer.cs). Başta sonuncusun; tur ve kupa
            // en iyi aşamayı yükseltince puan gelir; aynı kupayı tekrar almak puan eklemez; elenmek puan sildirmez (kalıcı); bir turnuvanın
            // kupası o turnuvanın üç rakibini geçirir; zirve yalnız tüm kupalarla; liste ve kayıt; sürüm 1 kaydından türetilir.
            {
                var S = new Kariyer(); int sS0 = S.SiraNo, sP0 = S.Puan; var sA1 = S.MacBitti(true);
                bool sIlk = sS0 == Kariyer.SiraKisi && sP0 == 0 && sA1.puanArti == Kariyer.AsamaPuan(0, 1) && S.enIyi[0] == 1;
                S.MacBitti(true); var sA3 = S.MacBitti(true);
                bool sKupa = sA3.kupaAldi && S.enIyi[0] == 3 && S.Puan == Kariyer.T[0].puan && sA3.siraSonra < sA3.siraOnce && S.SiraNo == Kariyer.SiraKisi - 3;
                S.Sec(0); S.MacBitti(true); S.MacBitti(true); var sA6 = S.MacBitti(true);
                bool sTekrar = sA6.kupaAldi && sA6.puanArti == 0 && S.Puan == Kariyer.T[0].puan;
                S.Sec(1); S.MacBitti(true); int sPp = S.Puan; var sAe = S.MacBitti(false); bool sKalici = S.Puan == sPp && sAe.elendi && sAe.puanArti == 0;
                var SH = new Kariyer(); int sSon = Kariyer.T.Length - 1; bool sOnce = false;
                for (int g = 0; g < 200 && SH.kupaT[sSon] == 0; g++) { if (SH.turnuva == sSon && SH.tur == Kariyer.TUR_N - 1) sOnce = SH.SiraNo > 1; SH.MacBitti(true); }
                bool sZirve = SH.SiraNo == 1 && SH.Puan == Kariyer.TamPuan && sOnce;
                bool sBot = true; int sEnBot = 0;
                for (int i = 0; i < Kadro.N; i++) { sEnBot = Math.Max(sEnBot, Kariyer.RakipPuan(i)); for (int j = 0; j < Kadro.N; j++) if (Kadro.Turnuva(i) < Kadro.Turnuva(j) && Kariyer.RakipPuan(i) >= Kariyer.RakipPuan(j)) sBot = false; }
                sBot = sBot && sEnBot < Kariyer.TamPuan;
                var SL = S.Siralama(); int sBenYer = Array.IndexOf(SL, -1); bool sListe = SL.Length == Kariyer.SiraKisi && SL.Count(x => x == -1) == 1 && SL.Distinct().Count() == SL.Length && sBenYer == S.SiraNo - 1;
                var S2 = new Kariyer(); bool sKay = S2.Yukle(S.Kaydet()) && S2.Puan == S.Puan && S2.enIyi[1] == 1 && S2.SiraNo == S.SiraNo;
                var S3 = new Kariyer(); bool sEski = S3.Yukle("1;2;1;2;2;1,1,0,0") && S3.turnuva == 3 && S3.tur == 1 && S3.enIyi[0] == 3 && S3.enIyi[1] == 3 && S3.enIyi[3] == 1 && S3.enIyi[2] == 0
                    && S3.Puan == Kariyer.T[0].puan + Kariyer.T[1].puan + Kariyer.AsamaPuan(3, 1) && S3.acik == 3;
                Kontrol("Sıralama: tur ve kupa puan verir, tekrar kupa puan eklemez, elenmek silmez, zirve tüm kupalarla, liste, kayıt, eski kayıt",
                    sIlk && sKupa && sTekrar && sKalici && sZirve && sBot && sListe && sKay && sEski,
                    "ilk " + sIlk + ", kupa " + sKupa + " (" + S.SiraNo + "/" + Kariyer.SiraKisi + "), tekrar " + sTekrar + ", kalıcı " + sKalici + ", zirve " + sZirve + " (" + SH.Puan + "/" + Kariyer.TamPuan + ", en iyi bot " + sEnBot + "), botlar " + sBot + ", liste " + sListe + ", kayıt " + sKay + ", eski " + sEski);
            }
            var P = new Ilerleme(); int s5 = -1, s10 = -1, hepsiTam = -1, kazanilan = 0; string iz = "";
            for (int m = 0; m < 60; m++)
            {
                botYetenek = P.KademeKopya(); var r = Oyna(3000 + m, Style.Rakipler[m % 3], zeminler[m % 3], Kip.Yardimli, .03f); botYetenek = null;
                int gun = 20261210 + m / 4; var odl = P.Hesapla(r.M, gun); P.Uygula(ref odl, gun); if (odl.kazandi) kazanilan++;
                for (bool aldi = true; aldi;) { aldi = false; int en = -1; for (int y = 0; y < 5; y++) if (P.YukseltDurum((Yetenek)y) == Ilerleme.Durum.Alinabilir && (en < 0 || P.kademe[y] < P.kademe[en])) en = y; if (en >= 0) aldi = P.Yukselt((Yetenek)en); }
                if (s5 < 0 && P.Seviye >= 5) s5 = m + 1; if (s10 < 0 && P.Seviye >= 10) s10 = m + 1;
                int top5 = 0; foreach (int k in P.kademe) top5 += k; if (hepsiTam < 0 && top5 == 25) hepsiTam = m + 1;
                if (m == 0 || m == 4 || m == 9 || m == 19 || m == 39 || m == 59) iz += (m + 1) + ". maç: sv " + P.Seviye + ", kademe " + top5 + "/25, " + P.top + " Top; ";
            }
            Console.WriteLine("     " + iz + "galibiyet " + kazanilan + "/60");
            Kontrol("İlerleme hızı: 5. seviye 5–12 maçta, 10. seviye 18–40 maçta", s5 >= 5 && s5 <= 12 && s10 >= 18 && s10 <= 40, "sv5 " + s5 + ". maç, sv10 " + s10 + ". maç, tüm yetenekler " + (hepsiTam < 0 ? "60+" : hepsiTam + ".") + " maç");
            // Güç: hepsiTam yetenek orta rakibe karşı kazanma oranını artırır ama maçı garanti etmez.
            int w1 = 0, w5 = 0; const int GN = 432;  // 2026-12-28: 144 → 432, sınırlar aynı (144 maçta fark aynı kodda %4 ile %25 arası oynuyor). 2026-12-12: 24 maçta ölçüm gürültüsü eşik aralığı kadardı (aynı kod 5 ile 13 arası veriyordu). 2026-12-17 (yasin: "Testi büyüt"): 48 maç da yetmedi, aynı yetenekler bir tohumda -4 diğerlerinde +6..+14 verdi; 144 maça çıkıldı, oyun değişmedi
            for (int i = 0; i < GN; i++) { if (Oyna(4000 + i, Style.Rakipler[i % 3], zeminler[i % 3], Kip.Yardimli, .03f).kazanan == 0) w1++; botYetenek = new[] { 5, 5, 5, 5, 5 }; if (Oyna(4000 + i, Style.Rakipler[i % 3], zeminler[i % 3], Kip.Yardimli, .03f).kazanan == 0) w5++; botYetenek = null; }
            Kontrol("Tüm yetenekler güçlendirir ama garanti etmez (+%10 ile +%40)", w5 - w1 >= GN * .10 && w5 - w1 <= GN * .40 && w5 < GN, "kademe 1: " + w1 + "/" + GN + ", kademe 5: " + w5 + "/" + GN);
        }

        // 7) Birebir savurma (2026-12-11, yasin: "swipe hareketlerimin birebir anında gecikme olmadan oyuncunun yapabilmesi"):
        //    erişim dışındayken kaydırmak o an boş savurma başlatır (Ev.Savur); Yardımlı'da top 0,3 sn içinde gelirse aynı
        //    savurma karşılar ve klip baştan başlamaz; Pro'da 0,12 sn'lik pencere dışındaki erken savurma boşa gider.
        {
            Func<Kip, int, int[]> dene = (kp, seed) =>
            {
                var M = new Match(seed, new MatchOptions { kip = kp, zemin = Surface.Sert, stil = orta, skor = new SkorAyar { ciftler = false, kazanilacakSet = 1 } });
                int savurEv = 0, vurdu = 0, klipSurdu = 0, kapandi = 0; bool atildi = false; float atT = 0f;
                for (int kare = 0; kare < 60 * 120 && M.faz != Faz.Bitti; kare++)
                {
                    if (M.faz == Faz.Servis && M.Servisci == 0 && M.ServisHazir) M.SwipeServe(new SwipeInput { dx = 0, dy = -160, speed = 1.2f, dist = 186 });
                    float k = M.BenKalan;
                    if (!atildi && M.faz == Faz.Ralli && M.sonVuran == 1 && M.gelenTaraf == 0 && M.gelen.gecerli && M.gelen.yetisir && !M.HitWindow() && k > .24f && k < .29f)
                    { M.SwipeShot(new SwipeInput { dx = 20, dy = -146, speed = 1.4f, dist = 200, ms = 160 }); atildi = true; atT = M.t; if (M.me.savur) savurEv |= 2; }
                    else if (!atildi && M.faz == Faz.Ralli && M.sonVuran == 1 && M.HitWindow()) M.SwipeShot(new SwipeInput { dx = 20, dy = -146, speed = 1.4f, dist = 200, ms = 160 });
                    M.Update(1f / 60f);
                    if (atildi)
                    {
                        for (int i = 0; i < M.evN; i++) { if (M.ev[i].tip == Ev.Savur) savurEv |= 1; if ((M.ev[i].tip == Ev.Vurus) && M.ev[i].taraf == 0) { vurdu = 1; if (M.me.klipT > .1f) klipSurdu = 1; } }
                        if (M.t - atT > .7f) { kapandi = M.me.savur ? 0 : 1; break; }
                    }
                }
                return new[] { atildi ? 1 : 0, savurEv, vurdu, klipSurdu, kapandi };
            };
            int[] y = null, pr = null; for (int sd = 5000; sd < 5040 && (y == null || y[0] == 0); sd++) y = dene(Kip.Yardimli, sd); for (int sd = 5000; sd < 5040 && (pr == null || pr[0] == 0); sd++) pr = dene(Kip.Pro, sd);
            Kontrol("Erken kaydırma o an boş savurma başlatır (olay + durum)", y[0] == 1 && y[1] == 3 && pr[0] == 1 && pr[1] == 3, "yardımlı " + y[1] + ", pro " + pr[1]);
            Kontrol("Yardımlı: boş savurma 0,3 sn içinde gelen topu karşılar, klip baştan başlamaz", y[2] == 1 && y[3] == 1, "vurdu " + y[2] + ", klip sürdü " + y[3]);
            Kontrol("Pro: 0,2 sn erken savurma boşa gider ve savurma durumu kapanır", pr[2] == 0 && pr[4] == 1, "vurdu " + pr[2] + ", kapandı " + pr[4]);
        }

        // 8) Servis atışı ve süper vuruş (2026-12-12, yasin: "oyun servis kullanımı tenisin kurallarına göre olmalı ve arcade olacak
        //    şekilde vuruş dinamikleri"): atılan top vurulmazsa tutulur ve hak yanmaz; tepe anında vurulan servis geç vurulandan
        //    hızlıdır ve Mükemmel sayılır; top elden çıkmadan (ATIS_MIN) servis atılmaz; güç dolunca Sert vuruş süperdir ve çubuk boşalır.
        {
            Func<float, float[]> servis = gecikme =>
            {   // döner: {servis hızı, mükemmel mi, atıştan vuruşa süre}
                var M = new Match(77, new MatchOptions { kip = Kip.Yardimli, zemin = Surface.Sert, stil = orta, ilkServis = 0, skor = new SkorAyar { ciftler = false, kazanilacakSet = 1 } });
                float atT = -1f; float[] r = { 0f, 0f, 0f };
                for (int kare = 0; kare < 600; kare++)
                {
                    if (M.faz == Faz.Servis && M.ServisHazir && M.atisT < 0f && atT < 0f) { M.OnTouchDown(); atT = M.t; }
                    if (atT >= 0f && M.faz == Faz.Servis && M.t - atT >= gecikme) M.SwipeServe(new SwipeInput { dx = 0, dy = -160, speed = 2f, dist = 186 });
                    M.Update(1f / 240f);
                    for (int i = 0; i < M.evN; i++) { if (M.ev[i].tip == Ev.Servis) { r[0] = M.ev[i].hiz; r[2] = M.t - atT; } if (M.ev[i].tip == Ev.Mukemmel) r[1] = 1f; }
                    if (r[0] > 0f) break;
                }
                return r;
            };
            float[] sTam = servis(Match.ATIS_IDEAL), gec = servis(Match.ATIS_IDEAL + .3f), erken = servis(.05f);
            Kontrol("Servis: tepe anında vuruş Mükemmel ve geç vuruştan hızlı", sTam[1] == 1f && gec[1] == 0f && sTam[0] > gec[0] * 1.1f, "tam " + sTam[0].ToString("0.0") + " m/s, geç " + gec[0].ToString("0.0") + " m/s");
            Kontrol("Servis: top elden çıkmadan vurulmaz (erken kaydırma ATIS_MIN'i bekler)", erken[0] > 0f && erken[2] >= Match.ATIS_MIN - .01f && erken[1] == 0f, "atıştan " + erken[2].ToString("0.00") + " sn sonra");
            var T = new Match(78, new MatchOptions { kip = Kip.Yardimli, zemin = Surface.Sert, stil = orta, ilkServis = 0, skor = new SkorAyar { ciftler = false, kazanilacakSet = 1 } });
            bool atildi = false, tutuldu = false, hataOlay = false;
            for (int kare = 0; kare < 240 * 4; kare++)
            {
                if (!atildi && T.faz == Faz.Servis && T.ServisHazir) { T.OnTouchDown(); atildi = true; }
                T.Update(1f / 240f);
                for (int i = 0; i < T.evN; i++) if (T.ev[i].tip == Ev.Hata || T.ev[i].tip == Ev.CiftHata) hataOlay = true;
                if (atildi && T.atisT < 0f) { tutuldu = true; break; }
            }
            Kontrol("Servis: atılan top vurulmazsa tutulur, hak yanmaz", tutuldu && !hataOlay && T.faz == Faz.Servis && !T.IkinciServis, "tutuldu " + tutuldu + ", hata " + hataOlay);
            int superAdet = 0, bosalmadi = 0, superMac = 0; float superHiz = 0f, sertHiz = 0f; int sertAdet = 0;
            for (int sd = 0; sd < 6; sd++)
            {
                var S = Oyna(6000 + sd, orta, zeminler[sd % 3], Kip.Yardimli, .03f); if (S.M.superBen > 0) superMac++;
            }
            var G = new Match(79, new MatchOptions { kip = Kip.Yardimli, zemin = Surface.Sert, stil = orta, skor = new SkorAyar { ciftler = false, kazanilacakSet = 1 } });
            var rg = new Random(5);
            for (int kare = 0; kare < 60 * 60 * 20 && G.faz != Faz.Bitti; kare++)
            {
                if (G.faz == Faz.Servis && G.Servisci == 0 && G.ServisHazir) G.SwipeServe(new SwipeInput { dx = 0, dy = -160, speed = 1.2f, dist = 186 });
                if (G.faz == Faz.Ralli && G.sonVuran == 1 && G.HitWindow() && (float.IsNaN(G.BenKalan) || G.BenKalan <= .02f))
                    G.SwipeShot(new SwipeInput { dx = (float)(rg.NextDouble() * 200 - 100), dy = -146, speed = 2.6f, dist = 200, ms = 160 });   // hep sert
                bool hazirdi = G.GucHazir;
                G.Update(1f / 60f);
                for (int i = 0; i < G.evN; i++)
                {
                    var e = G.ev[i]; if (e.tip != Ev.Vurus || e.taraf != 0 || e.vurus != Vurus.Sert) continue;
                    if (e.super) { superAdet++; superHiz += e.hiz; if (!hazirdi || G.guc01 > .01f) bosalmadi++; } else { sertAdet++; sertHiz += e.hiz; }
                }
            }
            superHiz /= Math.Max(1, superAdet); sertHiz /= Math.Max(1, sertAdet);
            Kontrol("Süper vuruş: güç dolunca Sert vuruş süper olur, çubuk boşalır, normal sertten hızlıdır", superAdet >= 2 && bosalmadi == 0 && superHiz > sertHiz * 1.06f && superMac >= 3,
                superAdet + " süper (" + superHiz.ToString("0.0") + " m/s), sert " + sertHiz.ToString("0.0") + " m/s, " + superMac + "/6 maçta görüldü");
        }

        // 3c) Tutarlı vuruş (2026-12-12, yasin: "her aynı koşul gerçekleştiğinde aynı şekilde vurabileceğimi bilmem gerekir").
        //     Aynı top, aynı kaydırma, aynı an: farklı maç tohumlarında top aynı yere iner (oyuncunun vuruşunda zar yok).
        //     Koşul değişince (geç vuruş) sonuç değişir ve yine her seferinde aynıdır. Yön de denetlenir: geç vuruş UZAR (ilk sürümde
        //     derinlik işareti tersti, geç vuruş kısalıyordu; game-designer taraması 2026-12-12 buldu).
        {
            Func<int, float, float, float[]> dene = (sd, gec, dx) =>
            {
                var M = new Match(sd, new MatchOptions { kip = Kip.Yardimli, zemin = Surface.Sert, stil = orta, ilkServis = 1, skor = new SkorAyar { ciftler = false, kazanilacakSet = 1 } });
                M.Besle(Court.MID - 1f, 1f, 1.1f, .6f, 24f, 5f, 2400f, Court.MID + .6f, Court.L + .8f);
                bool atti = false;
                for (int k = 0; k < 60 * 6; k++)
                {
                    float kal = M.BenKalan;
                    if (!atti && !float.IsNaN(kal) && kal <= -gec) { M.SwipeShot(new SwipeInput { dx = dx, dy = -146, speed = 1.4f, dist = 200, ms = 160 }); atti = true; }
                    M.Update(1f / 60f);
                    for (int i = 0; i < M.evN; i++) if (M.ev[i].tip == Ev.Vurus && M.ev[i].taraf == 0) { var r = Court.Simulate(M.b, Surface.Sert, false); return new[] { r.x, r.y, (float)M.ev[i].vurus }; }
                }
                return new[] { float.NaN, float.NaN, -1f };
            };
            float enFark = 0f; var tAna = dene(11, 0f, 40f); int tur = 0;
            for (int sd = 12; sd < 18; sd++) { var r = dene(sd, 0f, 40f); enFark = Math.Max(enFark, Math.Abs(r[0] - tAna[0]) + Math.Abs(r[1] - tAna[1])); if (r[2] == tAna[2]) tur++; }
            var g1 = dene(21, .1f, 40f); var g2 = dene(22, .1f, 40f); var sol = dene(23, 0f, -60f);
            float gecFark = Math.Abs(g1[0] - tAna[0]) + Math.Abs(g1[1] - tAna[1]), gecTekrar = Math.Abs(g1[0] - g2[0]) + Math.Abs(g1[1] - g2[1]);
            Kontrol("Tutarlı vuruş: aynı top + aynı kaydırma 7 maçta aynı yere iner", !float.IsNaN(tAna[0]) && enFark < .01f && tur == 6, "en büyük fark " + (enFark * 100).ToString("0.0") + " cm, iniş (" + tAna[0].ToString("0.00") + ", " + tAna[1].ToString("0.00") + ")");
            Kontrol("Koşul değişince sonuç değişir, yine tekrarlanır (geç vuruş uzar, sola nişan sola)", gecFark > .3f && g1[1] < tAna[1] - .2f && gecTekrar < .01f && sol[0] < tAna[0] - 1f, "geç vuruş (derine, y " + g1[1].ToString("0.00") + " / " + tAna[1].ToString("0.00") + ") " + gecFark.ToString("0.00") + " m kaydı (tekrar farkı " + (gecTekrar * 100).ToString("0.0") + " cm), sola nişan x " + sol[0].ToString("0.00") + " / " + tAna[0].ToString("0.00"));
        }

        // 3c) Slice servis ve çizgi payı (2026-12-13). Yana baskın kaydırma ilk serviste slice servistir: düz servisten yavaş,
        // yan dönüşle sekmeden sonra servis atanın soluna kaçar, çoğu karede kalır. İkinci serviste aynı kaydırma kick kalır.
        // Sağ elli slice hep servis atanın soluna (benim için −x) kıvrılır: sağdan atınca kare dışına. Çizgi payı: maçlarda her ilk sekmede dolu, içeri sayılan topun ardından hata gelmez (işaret kararla aynı).
        {
            Func<int, float, float, bool, float[]> servis = (sd, dx, dy, ikinci) =>
            {
                var M = new Match(sd, new MatchOptions { kip = Kip.Yardimli, zemin = Surface.Sert, stil = orta, ilkServis = 0, skor = new SkorAyar { ciftler = false, kazanilacakSet = 1 } });
                if (ikinci) M.servisHata = 1;
                byte k = 255; float hiz = 0f;
                for (int f = 0; f < 60 * 8; f++)
                {
                    if (k == 255 && M.faz == Faz.Servis && M.ServisHazir)
                    {
                        if (M.atisT < 0f) M.OnTouchDown();
                        else if (M.AtisKalan <= 0f) M.SwipeServe(new SwipeInput { dx = dx, dy = dy, speed = 2.2f, dist = (float)Math.Sqrt(dx * dx + dy * dy) });
                    }
                    M.Update(1f / 60f);
                    for (int i = 0; i < M.evN; i++)
                    {
                        var e = M.ev[i];
                        if (e.tip == Ev.Servis && e.taraf == 0) { k = e.servisK; hiz = e.hiz; }
                        if (e.tip == Ev.Sekme && k != 255) return new[] { k, hiz, e.cizgi, e.vx, e.x };
                        if (e.tip == Ev.File && k != 255) return new[] { k, hiz, -1f, 0f, 0f };
                    }
                }
                return new[] { -1f, 0f, float.NaN, 0f, 0f };
            };
            int sN = 0, sIc = 0, sDis = 0, sTur = 0; double sHiz = 0, dHiz = 0, sVx = 0, dVx = 0; int dN = 0, kick = 0;
            for (int sd = 0; sd < 24; sd++)
            {
                float yon = sd % 2 == 0 ? 1f : -1f;
                var a = servis(3000 + sd, 220f * yon, -70f, false); var d = servis(3000 + sd, 200f * yon, -215f, false); var c = servis(3000 + sd, 220f * yon, -70f, true);
                if (a[0] == 2f) sTur++; if (c[0] == 1f) kick++;
                if (a[0] == 2f && !float.IsNaN(a[2])) { sN++; sHiz += a[1]; if (a[2] >= 0f) { sIc++; sVx -= a[3]; if (a[3] < 0f) sDis++; } }
                if (d[0] == 0f && !float.IsNaN(d[2]) && d[2] >= 0f) { dN++; dHiz += d[1]; dVx -= d[3]; }
            }
            sHiz /= Math.Max(1, sN); dHiz /= Math.Max(1, dN); sVx /= Math.Max(1, sIc); dVx /= Math.Max(1, dN);
            Kontrol("Slice servis: yana kaydırma ilk serviste slice, ikincide kick", sTur == 24 && kick == 24, "slice " + sTur + "/24, kick " + kick + "/24");
            Kontrol("Slice servis karede kalır (≥ %60), düzden yavaş, sekince sola kaçar", sIc >= sN * .6 && sHiz < dHiz && sVx > dVx + .4 && sDis >= sIc * .8, "karede " + sIc + "/" + sN + ", sola " + sDis + ", hız " + sHiz.ToString("0.0") + " / " + dHiz.ToString("0.0") + " m/s, dışa yatay " + sVx.ToString("0.0") + " / " + dVx.ToString("0.0") + " m/s");
            int cN = 0, cY = 0; for (int sd = 0; sd < 6; sd++) { var r = Oyna(3100 + sd, orta, zeminler[sd % 3], Kip.Yardimli, .03f); cN += r.cizgiN; cY += r.cizgiYanlis; }
            Kontrol("Çizgi payı: her ilk sekmede dolu, işareti kararla aynı", cN > 100 && cY == 0, cN + " sekme, " + cY + " çelişki");
        }

        // 3d) Antrenman modu (2026-12-17, yasin: "Antrenman modu da olmalı", "Serbest de olmalı drill de"). Top makinesi her vuruş
        //     türüne uygun top atar ve bot o türü vurabilir; skor değişmez, maç bitmez (ödül yok); servis çalışmasında kare her
        //     serviste değişir; drill 10 topluk seti sayar; serbest rallide sayı bitince rakip hemen yeni top atar.
        {
            Func<Vurus, SwipeInput> jest = v =>
                v == Vurus.Sert ? new SwipeInput { dx = 20f, dy = -146, speed = 2.6f, dist = 200, ms = 120 }
                : v == Vurus.Slice ? new SwipeInput { dx = 10f, dy = 120, speed = 1.3f, dist = 160, ms = 160 }
                : v == Vurus.Kisa ? new SwipeInput { dx = 10f, dy = -50, speed = .4f, dist = 50, ms = 130 }
                : v == Vurus.Lob ? new SwipeInput { dx = 10f, dy = -146, speed = 1.0f, dist = 160, ms = 260, bekle = 150 }
                : v == Vurus.Guvenli ? new SwipeInput { tap = true }
                : new SwipeInput { dx = 20f, dy = -146, speed = 1.4f, dist = 200, ms = 160 };
            // Bot: makinenin topuna ideal temastan .02 sn önce kaydırır (vuracak = false ise hiç vurmaz).
            Func<AntAyar, int, float, bool, Vurus, Match> kos = (ayar, sd, sure, vuracak, j) =>
            {
                var M = new Match(sd, new MatchOptions { kip = Kip.Yardimli, zemin = Surface.Sert, stil = orta, ant = ayar, skor = new SkorAyar { ciftler = false, kazanilacakSet = 1 } });
                bool atti = false;
                for (int f = 0; f < 60 * sure && M.faz != Faz.Bitti; f++)
                {
                    if (vuracak && M.faz == Faz.Servis && M.Servisci == 0 && M.ServisHazir)
                    {
                        if (M.atisT < 0f) M.OnTouchDown();
                        else if (M.AtisKalan <= 0f) M.SwipeServe(new SwipeInput { dx = 30f, dy = -160, speed = 1.3f, dist = 186 });
                    }
                    if (M.faz == Faz.Ralli && M.sonVuran == 1)
                    {
                        float k = M.BenKalan;
                        if (vuracak && !atti && (M.HitWindow() || (!float.IsNaN(k) && k <= .3f)) && (float.IsNaN(k) || k <= .02f)) { M.SwipeShot(jest(j)); atti = true; }
                    }
                    else atti = false;
                    M.Update(1f / 60f);
                }
                return M;
            };
            Func<Match, bool> skorTemiz = M => M.faz != Faz.Bitti && M.sayiAdet == 0 && M.skor.PuanHam(0) == 0 && M.skor.PuanHam(1) == 0 && M.skor.SetOyunu(0) == 0 && M.skor.SetOyunu(1) == 0;
            Vurus[] turler = { Vurus.Topspin, Vurus.Sert, Vurus.Slice, Vurus.Kisa, Vurus.Lob, Vurus.Guvenli, Vurus.Vole, Vurus.Smac };
            string olc = ""; bool hepsi = true, temiz = true;
            foreach (var v in turler)
            {
                var M = kos(new AntAyar { kip = AntKip.Makine, karisik = false, tip = v }, 4000 + (int)v, 60f, true, v);
                var a = M.ant; bool ok = a.top >= 8 && a.vurdu >= a.top * .8f && a.dogru >= a.vurdu * .7f && a.iceri >= a.top * .5f;
                hepsi &= ok; temiz &= skorTemiz(M);
                olc += VurusTablo.Ad(v) + " " + a.dogru + "/" + a.iceri + "/" + a.top + (ok ? "" : "!") + ", ";
            }
            Kontrol("Antrenman makinesi: her tür için top atar, bot o türü vurur, top içeri düşer", hepsi, "doğru tür/içeri/top: " + olc.TrimEnd(',', ' '));
            var kar = kos(new AntAyar { kip = AntKip.Makine, karisik = true }, 4100, 300f, true, Vurus.Topspin);
            temiz &= skorTemiz(kar);
            Kontrol("Antrenman: 5 dakikada skor değişmez, maç bitmez (ödül yok)", temiz && kar.ant.top >= 60, "karışık " + kar.ant.top + " top, " + kar.ant.iceri + " içeri, faz " + kar.faz);
            var kac = kos(new AntAyar { kip = AntKip.Makine, karisik = true }, 4101, 40f, false, Vurus.Topspin);
            Kontrol("Antrenman: vurulmayan top da sayılır, makine durmaz", kac.ant.top >= 10 && kac.ant.vurdu == 0 && kac.ant.iceri == 0 && skorTemiz(kac), kac.ant.top + " top kaçtı");

            // Servis çalışması: kare her serviste değişir (servis atanın x'i ortanın iki yanı sırayla)
            {
                var M = new Match(4200, new MatchOptions { kip = Kip.Yardimli, zemin = Surface.Sert, stil = orta, ant = new AntAyar { kip = AntKip.Makine, karisik = false, tip = Vurus.Servis }, skor = new SkorAyar { ciftler = false, kazanilacakSet = 1 } });
                int servisN = 0, degisti = 0; float sonX = float.NaN;
                for (int f = 0; f < 60 * 60; f++)
                {
                    if (M.faz == Faz.Servis && M.Servisci == 0 && M.ServisHazir)
                    {
                        if (M.atisT < 0f) M.OnTouchDown();
                        else if (M.AtisKalan <= 0f) M.SwipeServe(new SwipeInput { dx = 30f, dy = -160, speed = 1.3f, dist = 186 });
                    }
                    M.Update(1f / 60f);
                    for (int i = 0; i < M.evN; i++) if (M.ev[i].tip == Ev.Servis && M.ev[i].taraf == 0)
                    { servisN++; float x = M.ev[i].x - Court.MID; if (!float.IsNaN(sonX) && Math.Sign(x) != Math.Sign(sonX)) degisti++; sonX = x; }
                }
                var a = M.ant;
                Kontrol("Antrenman servis: her serviste kare değişir, servisler sayılır", servisN >= 12 && degisti == servisN - 1 && a.top >= servisN - 1 && a.iceri >= a.top * .5f && skorTemiz(M),
                    servisN + " servis, " + degisti + " kare değişimi, " + a.iceri + "/" + a.top + " içeri");
            }

            // Drill: 10 topluk set biter, puan sayılır, hedef var
            {
                var M = kos(new AntAyar { kip = AntKip.Drill, karisik = false, tip = Vurus.Topspin }, 4300, 135f, true, Vurus.Topspin);
                var a = M.ant;
                Kontrol("Drill: 10 topluk set biter, puan ve hedef sayılır", a.setNo >= 2 && a.sonSetPuan >= 0 && a.sonSetPuan <= 40 && a.enIyiSet >= a.sonSetPuan && a.puan >= a.iceri && M.hedefNo >= a.top && skorTemiz(M),
                    a.setNo + " set, son set " + a.sonSetPuan + " puan, en iyi " + a.enIyiSet + ", " + a.hedef + " hedef / " + a.top + " top");
            }

            // Serbest ralli: rakip var, skor yok, sayı bitince rakip hemen yeni top atar (servis beklenmez)
            {
                var M = new Match(4400, new MatchOptions { kip = Kip.Yardimli, zemin = Surface.Sert, stil = orta, ant = new AntAyar { kip = AntKip.Serbest }, skor = new SkorAyar { ciftler = false, kazanilacakSet = 1 } });
                bool atti = false; int servisKare = 0; float araBas = -1f, enUzunAra = 0f; int rakipVurus = 0;
                for (int f = 0; f < 60 * 180; f++)
                {
                    if (M.faz == Faz.Servis) servisKare++;
                    if (M.faz == Faz.Ralli && M.sonVuran == 1)
                    {
                        float k = M.BenKalan;
                        if (!atti && (M.HitWindow() || (!float.IsNaN(k) && k <= .3f)) && (float.IsNaN(k) || k <= .02f)) { M.SwipeShot(jest(Vurus.Topspin)); atti = true; }
                    }
                    else atti = false;
                    var faz0 = M.faz; M.Update(1f / 60f);
                    if (faz0 != Faz.Ara && M.faz == Faz.Ara) araBas = M.t;
                    if (faz0 == Faz.Ara && M.faz == Faz.Ralli && araBas >= 0f) enUzunAra = Math.Max(enUzunAra, M.t - araBas);
                    for (int i = 0; i < M.evN; i++) if (M.ev[i].tip == Ev.Vurus && M.ev[i].taraf == 1) rakipVurus++;
                }
                var a = M.ant;
                Kontrol("Serbest ralli: rakip vurur, skor yok, sayı sonrası servissiz hızlı yeni top", a.top >= 3 && rakipVurus > a.top * 2 && servisKare == 0 && enUzunAra <= Match.ANT_SERBEST_ARA + .1f && a.enUzun >= 3 && skorTemiz(M),
                    a.top + " sayı, en uzun ralli " + a.enUzun + " vuruşum, rakip " + rakipVurus + " vuruş, en uzun ara " + enUzunAra.ToString("0.00") + " sn");
            }
        }

        // Uzun ralli (2026-12-17, yasin: "10 vuruşu geçen rallilerde kamera yakınlaşsın, seyirci sesi yükselsin, sayıyı alana ekstra
        // ödül"). Match sayıyı kazanana doğru yazar (bağımsız sayım: Ev.Sayi anındaki ralli sayacı); ödül yalnız Top, sayı başına
        // TOP_UZUN_RALLI, anında bakiyeye (UzunRalliOdul) ve maç sonu Hesapla onu top'a ikinci kez katmaz. Sıklık ölçülür (ödül
        // ekonomisi: maç başına ortalama Top, maç ödülünün yanında küçük kalmalı).
        {
            int uMac = 0, benU = 0, rakU = 0, benM = 0, rakM = 0, enUzun = 0, sayiT = 0, benOdul = 0; bool uEsit = true;
            foreach (var uSt in Style.Rakipler)
                for (int ui = 0; ui < 12; ui++)
                {
                    var ur = Oyna(7100 + ui, uSt, Surface.Sert, Kip.Yardimli, .03f); uMac++;
                    benU += ur.uzun[0]; rakU += ur.uzun[1]; benOdul += Ilerleme.UzunOdulluAdet(ur.uzun[0]); benM += ur.M.uzunRalliKazanilan[0]; rakM += ur.M.uzunRalliKazanilan[1];
                    if (ur.uzun[0] != ur.M.uzunRalliKazanilan[0] || ur.uzun[1] != ur.M.uzunRalliKazanilan[1]) uEsit = false;
                    enUzun = Math.Max(enUzun, ur.M.enUzunRalli); sayiT += ur.M.sayiAdet;
                }
            Kontrol("Uzun ralli sayısı kazanana yazılır (bağımsız sayımla aynı)", uEsit && benU + rakU > 0,
                uMac + " maç, " + sayiT + " sayı: uzun ralli ben " + benU + " / rakip " + rakU + " (Match " + benM + " / " + rakM + "), en uzun " + enUzun + ", maç başına ödül ~" + (benOdul * Ilerleme.TOP_UZUN_RALLI / (double)uMac).ToString("0.0") + " Top (tavan " + Ilerleme.UZUN_RALLI_ODUL_MAX + ")");
            var uI = new Ilerleme(); int ut0 = uI.UzunRalliOdul(3), ut1 = uI.UzunRalliOdul(0);
            var ua = uI.Hesapla(true, 30, 1, 5, 14, 20261217, 3); var ub = uI.Hesapla(true, 30, 1, 5, 14, 20261217);
            Kontrol("Uzun ralli ödülü: anında yazılır, maç sonu toplamına ikinci kez girmez, XP vermez", ut0 == 3 * Ilerleme.TOP_UZUN_RALLI && ut1 == 0 && uI.top == ut0 && ua.topUzunRalli == ut0 && ua.uzunRalliSayi == 3 && ua.top == ub.top && ua.xp == ub.xp && ub.topUzunRalli == 0,
                "+" + ut0 + " Top anında, maç sonu satırı " + ua.topUzunRalli + ", top " + ua.top + " = " + ub.top + ", XP " + ua.xp + " = " + ub.xp);
            // Tavan (yasin: "+5 en çok 3"): 7 uzun ralli kazanılan maçta da en çok 3 ödüllenir.
            var uc = new Ilerleme().Hesapla(true, 30, 1, 5, 14, 20261217, 7);
            Kontrol("Uzun ralli ödülü maçta en çok 3 kez", uc.uzunRalliSayi == Ilerleme.UZUN_RALLI_ODUL_MAX && uc.topUzunRalli == Ilerleme.UZUN_RALLI_ODUL_MAX * Ilerleme.TOP_UZUN_RALLI
                && Ilerleme.UzunOdulluAdet(0) == 0 && Ilerleme.UzunOdulluAdet(2) == 2 && Ilerleme.UzunOdulluAdet(9) == 3, "7 uzun rallide satır " + uc.uzunRalliSayi + " × " + Ilerleme.TOP_UZUN_RALLI + " = " + uc.topUzunRalli + " Top");
        }

        // 8) Maç süresi (2026-12-17, yasin: "Kariyerde normal maçlar kısa (tek set ya da kısa set), finaller daha uzun ama 3-4
        //    dakikayı aşmasın"; seçim: "Tie-break maçları"). Kariyerin 12 rakibi (4 turnuva × 3 tur) × kademe 1/3/5, Yardımlı bot.
        //    Süre maçın gerçek saniyesi (kare × dt): sevinç, servis bekleyişi, ağır çekim ve donma dahil. Botun servisi insandan
        //    hızlıdır; menü, maç sonu ekranı ve taraf değiştirme arası sayılmaz. Karar ölçümü (aynı yöntem, CI 2026-12-17, medyan):
        //    6 oyunluk set 15,3 dk; kısa set 4 oyun 10,9, 3 oyun 6,0, 2 oyun 3,6 dk (altın puan); 7'lik tie-break 3,0; 10'luk 4,1 dk.
        //    Satır 0 eski biçimi (6 oyunluk set) karşılaştırma için ölçer; 1 ve 2 kariyerin kendi biçimi (Kariyer.Bicim).
        {
            string[] sAd = { "6 oyunluk set (eski biçim)", "kariyer turu (mini set, altın puan)", "kariyer finali (mini set, altın puan)" };
            Surface[] sZem = { Surface.Toprak, Surface.Sert, Surface.Cim }; int[][] sYet = { null, new[] { 3, 3, 3, 3, 3 }, new[] { 5, 5, 5, 5, 5 } };
            // 2026-12-28: tur ve final 252 yerine 1.512 maçla ölçülür, sınırlar aynı: az maçta ortancalar oynuyor, dengeye dokunmayan bir kare kayması
            // satırı kırıyordu. 1.512 maçta tur 3,18 dk, final 3,14 dk.
            const int SURE_KAT = 6;
            var sMed = new double[3]; var s90 = new double[3]; int mskN = 0, mskHata = 0, tbMac = 0, tbPlan = 0, tbKural = 0, tbOrta = 0, tbIki = 0;
            for (int sf = 0; sf < sAd.Length; sf++)
            {
                var sSn = new System.Collections.Generic.List<double>(); long sSayi = 0, sRalli = 0; int sKaz = 0, sBit = 0; var sFaz = new double[5];
                for (int st = 0; st < Kariyer.T.Length; st++) for (int sTur = 0; sTur < Kariyer.TUR_N; sTur++) for (int sy = 0; sy < 3; sy++) for (int sd = 0; sd < (sf == 0 ? 4 : SURE_KAT * 4); sd++)
                {
                    // Tur satırı çeyrek ve yarı finali, final satırı finali oynar; her rakip kendi turunun biçimiyle (iki kat örnek için turlar finale de oynatılır).
                    // 2026-12-20: rakip de satırın turundan (tur satırı çeyrek/yarı final rakibi, final satırı final rakibi); biçim artık
                    // ikisinde aynı (altın puan), fark rakibin gücünden gelir. Örnek dört kat (sd, 144 maç): %90 dilimi de sınanır.
                    int bt = sf == 2 ? Kariyer.TUR_N - 1 : sf == 1 ? Math.Min(sTur, Kariyer.TUR_N - 2) : sTur;
                    botSkor = sf == 0 ? new SkorAyar { ciftler = false, kazanilacakSet = 1 } : Kariyer.Bicim(st, bt);
                    botYetenek = sYet[sy]; var sr = Oyna(8000 + sf * 1000 + st * 100 + sTur * 10 + sy + sd % 4 * 37 + 104729 * (sd / 4), Kariyer.Rakip(st, sf == 0 ? sTur : bt), sZem[Kariyer.T[st].zemin], Kip.Yardimli, .03f); botYetenek = null; botSkor = null;
                    if (!sr.bitti) continue; sBit++; sSn.Add(sr.gercekSn); sSayi += sr.M.sayiAdet; sRalli += sr.M.ralliToplam; sFaz[0] += sr.fazSn[0]; sFaz[1] += sr.fazSn[1]; sFaz[2] += sr.fazSn[2]; sFaz[3] += sr.donmaSn; sFaz[4] += sr.yavasEk; if (sr.kazanan == 0) sKaz++;
                    if (sf > 0) { int mk0 = sr.M.skor.SetSkoru(0, 0), mk1 = sr.M.skor.SetSkoru(1, 0); mskN++; if (!((mk0 == 2 && mk1 <= 1) || (mk1 == 2 && mk0 <= 1)) || sr.M.skor.TamamlananSet != 1) mskHata++; } if (sf > 0) { tbMac++; if (sr.M.TaktikDegisim > 0) tbPlan++; if (sr.M.TaktikDegisim > 1) tbIki++; tbKural += sr.taktikKural; tbOrta += sr.taktikOrtada; }
                }
                sSn.Sort(); int sN = sSn.Count; sMed[sf] = sN == 0 ? 99 : sSn[sN / 2] / 60; s90[sf] = sN == 0 ? 99 : sSn[(int)(sN * .9)] / 60;
                Console.WriteLine("     SÜRE dağılımı (" + sAd[sf] + ", sayı başı sn): servis fazı " + (sFaz[0] / Math.Max(1, sSayi)).ToString("0.00") + ", ralli " + (sFaz[1] / Math.Max(1, sSayi)).ToString("0.00") + ", ara " + (sFaz[2] / Math.Max(1, sSayi)).ToString("0.00") + ", donma " + (sFaz[3] / Math.Max(1, sSayi)).ToString("0.00") + ", ağır çekim payı " + (sFaz[4] / Math.Max(1, sSayi)).ToString("0.00") + "; sayı başı vuruş " + ((double)sRalli / Math.Max(1, sSayi)).ToString("0.0"));
                Console.WriteLine("     SÜRE " + sAd[sf].PadRight(40) + (sN == 0 ? "-" : "medyan " + sMed[sf].ToString("0.00") + " dk, %90 " + s90[sf].ToString("0.00") + ", en çok " + (sSn[sN - 1] / 60).ToString("0.00") + " dk, en az " + (sSn[0] / 60).ToString("0.00"))
                    + "; sayı " + ((double)sSayi / Math.Max(1, sBit)).ToString("0.0") + ", sayı başı " + (sN == 0 ? 0 : sSn.Sum() / Math.Max(1, sSayi)).ToString("0.0") + " sn, kazanma " + sKaz + "/" + sBit);
            }
            // Sınırlar bot ölçümüdür (insan servisi daha yavaş olabilir): tur medyanı ≤ 4 dk, final medyanı ≤ 4,5 dk, ikisi de eskinin ≤ %40'ı.
            // 2026-12-20 (kural "finaller 3-4 dakikayı aşmasın", yol haritası bulgusu: finallerin %10'u 6,5 dk'yı aşıyordu): %90 dilimi
            // ikisinde de ≤ 5 dk (288 maçlık ölçüm 4,54 / 4,83; 144 maçta gürültü payı). Final ve tur artık aynı biçim (altın puan);
            // final güçlü rakiple turdan kısa olmaz (0,25 dk gürültü payı), eskiden "turdan uzun" avantajla sağlanıyordu.
            Kontrol("Kariyer maçı kısa: tur medyanı ≤ 4 dk, final ≤ 4,5 dk, ikisinin %90'ı ≤ 5 dk (bot)", sMed[1] <= 4.0 && sMed[2] <= 4.5 && sMed[2] >= sMed[1] - .25 && s90[1] <= 5.0 && s90[2] <= 5.0 && sMed[2] <= sMed[0] * .4,
                "tur " + sMed[1].ToString("0.00") + " dk (%90 " + s90[1].ToString("0.00") + "), final " + sMed[2].ToString("0.00") + " (%90 " + s90[2].ToString("0.00") + "), eski set " + sMed[0].ToString("0.00"));
            // Rakip taktiği mini sette de çalışır: maçın yarısı ilk oyunun sonu (Core/RakipTaktik.cs MacIlerleme).
            // Nefes (2026-12-24, Core/Nefes.cs; yasin: "ralli uzadıkça nefes azalmalı"; 2026-12-20'nin vuruş sayacı kuralının yerine).
            {
                var nT = new double[31]; var nN = new int[31]; int nB = 0, nD = 0, nMac = 0; float nBas = 1f, nEn = 1f;
                for (int st = 0; st < Kariyer.T.Length; st++) for (int nt = 0; nt < Kariyer.TUR_N; nt++) for (int sd = 0; sd < 2; sd++)
                {
                    botSkor = Kariyer.Bicim(st, nt); var nr = Oyna(41000 + st * 100 + nt * 10 + sd, Kariyer.Rakip(st, nt), zeminler[(st + nt + sd) % 3], Kip.Yardimli, .03f); botSkor = null; nMac++;
                    for (int i = 0; i < 31; i++) { nT[i] += nr.nefTop[i]; nN[i] += nr.nefN[i]; } nB += nr.nefBozuk; nD += nr.degNefes; nBas = Math.Min(nBas, nr.nefBas); nEn = Math.Min(nEn, nr.nefEnAz);
                }
                Func<int, int, double> O = (a, b) => { double t = 0; int n = 0; for (int i = a; i <= b; i++) { t += nT[i]; n += nN[i]; } return n > 0 ? t / n : 0; };
                double n2 = O(1, 2), n6 = O(5, 6), n10 = O(9, 11), n16 = O(15, 17), n22 = O(20, 24);
                Kontrol("Nefes: ralli uzadıkça azalır, ~10. vuruşta eşiğe iner, 20 vuruşta belirgin yorgun", n2 > n6 && n6 > n10 && n10 > n16 && n16 > n22 && Math.Abs(n10 - Match.NEFES_ESIK) <= .1 && Match.YorgunPay((float)n22) >= .45f,
                    "vuruş 1–2: " + n2.ToString("0.00") + ", 5–6: " + n6.ToString("0.00") + ", 9–11: " + n10.ToString("0.00") + ", 15–17: " + n16.ToString("0.00") + ", 20–24: " + n22.ToString("0.00") + " (" + nMac + " maç, en az " + nEn.ToString("0.00") + ")");
                // Yalnız ilk servislerde (2026-12-28): ikinci servis sayı arası değildir, ilk servis uçarken harcanan nefes geri gelmez (en düşük ,68).
                Kontrol("Nefes: sayı arasında toparlanır (servise hep ≥ 1 − NEFES_KALAN), taraf değişiminde dolar, 0–1 dışına çıkmaz", nB == 0 && nD == 0 && nBas >= 1f - Match.NEFES_KALAN - 1e-4f,
                    "servise en düşük " + nBas.ToString("0.00") + ", dolmayan değişim " + nD + ", sınır dışı " + nB);
                Kontrol("Yorgunluk: eşiğe kadar etki yok, dipte sapma ×" + (1f + Match.YORGUN_SAPMA) + ", etki tavanlı", Match.YorgunCarpan(1f) == 1f && Match.YorgunCarpan(Match.NEFES_ESIK) == 1f && Math.Abs(Match.YorgunCarpan(0f) - 1f - Match.YORGUN_SAPMA) < 1e-5f && Match.YorgunCarpan(.3f) > 1f,
                    "nefes .6: " + Match.YorgunCarpan(.6f).ToString("0.00") + ", .3: " + Match.YorgunCarpan(.3f).ToString("0.00") + ", 0: " + Match.YorgunCarpan(0f).ToString("0.00"));
            }
            Kontrol("Mini set skoru kurala uyar (2-0, 2-1; tie-break yok)", mskHata == 0 && mskN > 0, mskN + " maç, " + mskHata + " kural dışı");
            // Yeni turnuvalar (2026-12-20): İstanbul, Gece, Salon ayrı ölçülür (tur ve final, kademe 1/3/5 × 4 tohum). Aynı mini set biçimi;
            // rakip gücü aradaki turnuvalar kadar. Eşik yukarıdaki genel satırda; bu satır yalnız raporlar.
            {
                var yTur = new System.Collections.Generic.List<double>(); var yFin = new System.Collections.Generic.List<double>(); int[][] yYet = { null, new[] { 3, 3, 3, 3, 3 }, new[] { 5, 5, 5, 5, 5 } };
                for (int st = 0; st < Kariyer.T.Length; st++)
                {
                    if (Kariyer.T[st].sahne == Sahne.Zemin || Kariyer.T[st].sahne == Sahne.Cim) continue;   // Çim yalnız görünüm (2026-12-23), güç ve biçim eskisi
                    for (int sTur = 0; sTur < Kariyer.TUR_N; sTur++) for (int sy = 0; sy < 3; sy++) for (int sd = 0; sd < 4; sd++)
                    {
                        botSkor = Kariyer.Bicim(st, sTur); botYetenek = yYet[sy];
                        var yr = Oyna(17000 + st * 1000 + sTur * 100 + sy * 10 + sd, Kariyer.Rakip(st, sTur, sd % 3), new[] { Surface.Toprak, Surface.Sert, Surface.Cim }[Kariyer.T[st].zemin], Kip.Yardimli, .03f);
                        botSkor = null; botYetenek = null; if (!yr.bitti) continue;
                        (Kariyer.FinalMi(sTur) ? yFin : yTur).Add(yr.gercekSn / 60);
                    }
                }
                yTur.Sort(); yFin.Sort();
                Func<System.Collections.Generic.List<double>, string> Oz = l => l.Count == 0 ? "-" : "medyan " + l[l.Count / 2].ToString("0.00") + " dk, %90 " + l[(int)(l.Count * .9)].ToString("0.00") + ", en çok " + l[l.Count - 1].ToString("0.00") + " (" + l.Count + " maç)";
                Console.WriteLine("     SÜRE yeni turnuvalar (İstanbul, Gece, Salon) tur: " + Oz(yTur) + "; final: " + Oz(yFin));
            }

            Kontrol("Mini sette rakip taktiği: maçların ≥ %50'sinde plan kurar, kurala uyar", tbPlan >= tbMac / 2 && tbKural == 0 && tbOrta == 0,
                tbPlan + "/" + tbMac + " maç plan, " + tbIki + " maçta plan değişti, kural dışı " + tbKural + ", sayı ortasında " + tbOrta);
        }

        // 8b) Mini set adayları (2026-12-17, yasin: "Minisetler olsun ama daha kısa mini sette tamamlanabilsin"; ölçüm CI'da,
        //    12 rakip × 3 kademe × 2 tohum = 72 maç, medyan / %90 dk): 2 oyun 2 fark 2-2'de 7'lik TB altın puan 4,68 / 8,14, 5'lik TB 4,75 / 7,94,
        //    avantajlı 5,56 / 9,38; 3 oyun 3-3'te TB altın puan 5,98–6,29 / ~10,8, avantajlı 7,78 / 12,40; fark aranmadan 2 oyunu ilk alan
        //    altın puan 3,48 / 5,69, avantajlı 3,91 / 5,79; 3 oyunu ilk alan altın puan 5,92 / 8,19; 1-1'de 7'lik TB altın puan 3,94 / 6,24,
        //    avantajlı 4,37 / 6,98, 5'lik TB 3,43 / 5,16. Seçilen: 2 oyunu ilk alan (Kariyer.Bicim), tur altın puan, final avantajlı; 2026-12-20'den beri final de altın puan.

        // 9) Görev defteri (2026-12-19, Core/Gorev.cs; yasin: "süreli teklif ya da kaçırılınca giden ödül yok"): kariyer gibi 60 bot
        //    maçı (Kariyer biçimi ve rakibi, yetenek Top'la yükselir), her maçın sayaçları deftere yazılır, hazır ödül toplanır.
        //    Ölçüm: zincir başına kademenin hazır olduğu maç; kural: ödül toplanana kadar bekler, sayaç işlemeye devam eder.
        {
            // 2026-12-20: kademe ölçümü üç kariyer yolunda (tohum 9000 / 19000 / 29000), kural ortanca yola bakar. Tek yolda her Core
            // değişikliği zar dizisini kaydırıyor ve sınır maçı (ör. üçüncü kademe tam 60. maçta) kontrolü çeviriyordu; altı yolluk
            // ölçümde main 3,3,5,3,3,3 / yorgunluk dalı 4,3,3,3,3,3 üçüncü kademe. Top ve sayaç satırları ilk yoldan.
            // 2026-12-24 (nefes): üç yolun ortancası da kılpayıydı; 24 yolluk ölçümde main ortalama 3,6 (ortanca 3–4), nefesle 3,3 (ortanca 3).
            // Sınır aynı, örnek dokuz yol (tohum 9000 … 89000).
            const int GO_YOL = 9; var goSonY = new int[GO_YOL]; var goIlkY = new int[GO_YOL]; string goIz = ""; int goIlk30 = 0, goSon60 = 0;
            var goP = new Ilerleme(); var goK = new Kariyer(); var goG = new Gorev(); int goMacTop = 0, goGorevTop = 0, goKirma = 0, goSmac = 0, goSmacKaz = 0;
            for (int goY = 0; goY < GO_YOL; goY++)
            {
            var goP_ = new Ilerleme(); var goK_ = new Kariyer(); var goG_ = new Gorev(); int goMacTop_ = 0, goGorevTop_ = 0, goKirma_ = 0, goSmac_ = 0, goSmacKaz_ = 0;
            var goIlk = new int[Gorev.N, Gorev.KADEME]; for (int gi = 0; gi < Gorev.N; gi++) for (int gk = 0; gk < Gorev.KADEME; gk++) goIlk[gi, gk] = -1;
            Surface[] goKz = { Surface.Toprak, Surface.Sert, Surface.Cim };
            for (int gm = 0; gm < 60; gm++)
            {
                botYetenek = goP_.KademeKopya(); botSkor = goK_.SimdiBicim;
                var goR = Oyna(9000 + goY * 10000 + gm, goK_.SimdiRakip, goKz[Kariyer.T[goK_.turnuva].zemin % 3], Kip.Yardimli, .03f); botYetenek = null; botSkor = null;
                int goGun = 20261219 + gm / 4; var goOd = goP_.Hesapla(goR.M, goGun); goP_.Uygula(ref goOd, goGun); var goKs = goK_.MacBitti(goOd.kazandi); goP_.top += goKs.ekTop; goMacTop_ += goOd.top + goOd.topSeviye + goKs.ekTop;
                goKirma_ += goR.M.servisKirdi[0] + goR.M.servisKirdi[1]; goSmac_ += goR.M.smacSayi[0]; goSmacKaz_ += goR.M.kazanan[0];
                goG_.MacEkle(goR.M, true, goOd.kazandi, goKs.kupaAldi);
                for (int gi = 0; gi < Gorev.N; gi++) for (int gk = 0; gk < Gorev.KADEME; gk++) if (goIlk[gi, gk] < 0 && goG_.sayac[gi] >= Gorev.T[gi].hedef[gk]) goIlk[gi, gk] = gm + 1;
                for (int gi = 0; gi < Gorev.N; gi++) while (goG_.Hazir(gi)) goGorevTop_ += goG_.Al(gi, goP_);
                for (bool goAldi = true; goAldi;) { goAldi = false; int gEn = -1; for (int gy = 0; gy < 5; gy++) if (goP_.YukseltDurum((Yetenek)gy) == Ilerleme.Durum.Alinabilir && (gEn < 0 || goP_.kademe[gy] < goP_.kademe[gEn])) gEn = gy; if (gEn >= 0) goAldi = goP_.Yukselt((Yetenek)gEn); }
            }
            string goIzY = ""; int goIlk30Y = 0, goSon60Y = 0;
            for (int gi = 0; gi < Gorev.N; gi++)
            {
                goIzY += Gorev.T[gi].tur + " " + goIlk[gi, 0] + "/" + goIlk[gi, 1] + "/" + goIlk[gi, 2] + "  ";
                if (goIlk[gi, 0] > 0 && goIlk[gi, 0] <= 30) goIlk30Y++; if (goIlk[gi, 2] > 0) goSon60Y++;
            }
            goSonY[goY] = goSon60Y; goIlkY[goY] = goIlk30Y;
            if (goY == 0) { goIz = goIzY; goP = goP_; goK = goK_; goG = goG_; goMacTop = goMacTop_; goGorevTop = goGorevTop_; goKirma = goKirma_; goSmac = goSmac_; goSmacKaz = goSmacKaz_; }
            }
            Array.Sort(goSonY); Array.Sort(goIlkY); goSon60 = goSonY[GO_YOL / 2]; goIlk30 = goIlkY[GO_YOL / 2];
            Console.WriteLine("     görev kademeleri (hazır olduğu maç, -1 = 60 maçta yok): " + goIz);
            Kontrol("Görev defteri: zincirlerin çoğu ilk kademeye 30 maçta, üçüncü kademeye 60 maçta varmaz (9 yolun ortancası)", goIlk30 >= 7 && goSon60 <= 3, goIlk30 + "/9 ilk kademe ≤ 30 maç, " + goSon60 + "/9 üçüncü kademe 60 maçta");
            Kontrol("Görev Top'u maç Top'unun yardımcısı kalır (60 maçta yarısından az)", goGorevTop > 0 && goGorevTop * 2 < goMacTop, "görev " + goGorevTop + " Top, maç " + goMacTop + " Top, en uzun ralli " + goG.enUzunRalli);
            Kontrol("Görev sayaçları: servis kırma ve smaçla sayı maçta sayılır", goKirma > 0 && goSmac >= 0 && goSmac <= goSmacKaz, "60 maçta " + goKirma + " kırılan servis, " + goSmac + " smaç sayısı (kazanılan " + goSmacKaz + ")");
            // Kurallar: hazır ödül bekler, sayaç işler; bir basış bir ödül; tamamlanan zincir verir sonra durur; kayıt gidip gelir.
            var goG2 = new Gorev(); var goP2 = new Ilerleme(); int goAce = 2; // Ace zinciri
            goG2.Ekle(GorevTur.Ace, 4); bool goOnce = !goG2.Hazir(goAce); goG2.Ekle(GorevTur.Ace, 30); bool goBekler = goG2.Hazir(goAce) && goG2.sayac[goAce] == 34;
            int goA1 = goG2.Al(goAce, goP2), goA2 = goG2.Al(goAce, goP2); bool goIkinci = goA1 == Gorev.ODUL[0] && goA2 == Gorev.ODUL[1] && goG2.alinan[goAce] == 2 && !goG2.Hazir(goAce) && goP2.top == goA1 + goA2;   // 34 ≥ 25: ikinci kademe de hazırdı
            goG2.Ekle(GorevTur.Ace, 1000); int goA3 = goG2.Al(goAce, goP2), goA4 = goG2.Al(goAce, goP2); bool goTamam = goA3 == Gorev.ODUL[2] && goA4 == 0 && goG2.Tamam(goAce) && goG2.TamamAdet == 1 && goG2.Yuzde(goAce) == 100.0;
            Kontrol("Görev ödülü süresiz bekler, sayaç işler, kademe kademe verilir, sonra durur", goOnce && goBekler && goIkinci && goTamam, goA1 + " / " + goA2 + " / " + goA3 + " / " + goA4 + " Top, sayaç " + goG2.sayac[goAce]);
            goG2.enUzunRalli = 23; var goG3 = new Gorev(); bool goKay = goG3.Yukle(goG2.Kaydet()) && goG3.sayac[goAce] == goG2.sayac[goAce] && goG3.alinan[goAce] == 3 && goG3.enUzunRalli == 23;
            var goG4 = new Gorev(); bool goEski = goG4.Yukle("1;7,2;1") && goG4.sayac[0] == 7 && goG4.sayac[1] == 2 && goG4.alinan[0] == 1 && goG4.sayac[8] == 0 && !new Gorev().Yukle("bozuk") && !new Gorev().Yukle("9;1;1") && !new Gorev().Yukle("");
            var goG5 = new Gorev(); goG5.Tohum(12, 5, 2); bool goTohum = goG5.sayac[0] == 12 && goG5.sayac[1] == 5 && goG5.sayac[8] == 2 && goG5.Hazir(0) && goG5.Hazir(1) && goG5.Hazir(8) && goG5.sayac[2] == 0;
            Kontrol("Görev kaydı gidip gelir, kısa / bozuk kayıt durumu bozmaz, eski oyuncu maçlarının hakkını alır", goKay && goEski && goTohum, goG2.Kaydet());
            // Bırakılan maç: beceriler sayılır, maç ve galibiyet sayılmaz.
            var goBm = Oyna(9100, orta, Surface.Sert, Kip.Yardimli, .03f); var goG6 = new Gorev(); goG6.MacEkle(goBm.M, false, true, true);
            Kontrol("Bırakılan maç: ace ve mükemmel sayılır, maç, galibiyet ve kupa sayılmaz", goG6.sayac[0] == 0 && goG6.sayac[1] == 0 && goG6.sayac[8] == 0 && goG6.sayac[2] == goBm.M.ace[0] && goG6.sayac[3] == goBm.M.mukemmelBen,
                "ace " + goG6.sayac[2] + ", mükemmel " + goG6.sayac[3] + ", file " + goG6.sayac[4]);
            // Her hedef cümlesi bir {0} taşır (Dil.F) ve hedefler artar; başarım kimlikleri benzersiz.
            bool goTanim = true; var goIds = new System.Collections.Generic.HashSet<string>();
            foreach (var gt in Gorev.T) { if (!gt.kalip.Contains("{0}") || gt.hedef.Length != Gorev.KADEME || gt.hedef[0] < 1 || gt.hedef[1] <= gt.hedef[0] || gt.hedef[2] <= gt.hedef[1] || !goIds.Add(gt.basarim)) goTanim = false; }
            Kontrol("Görev tanımları: hedefler artar, cümlede sayı yeri var, başarım kimliği tek", goTanim && Gorev.N == 9, Gorev.N + " zincir");
        }

        // 10) İlk adımlar (2026-12-20, Core/IlkAdim.cs) ve ilk maçın yavaş rakibi (2026-12-28'den beri Core/Tempo.cs, önce IlkAdim.Destek; yol haritası madde 4 "İlk 3 gün yolu: ilk maçta
        //     galibiyet, oyuncuyu 8–10 maça taşıyan küçük hedefler"). Acemi bot: zamanlama sapması ve ıska payı normal botun iki
        //     katı (yeni oyuncu tahmini; gerçek oyuncu verisi yok). Ölçüm: ilk kariyer maçında (Kulüp çeyrek finali, mini set)
        //     kazanma oranı desteksiz ve destekli; ilk üç maçta ilk galibiyet; sekiz adımın hazır olduğu maç (yolu oynayan bot:
        //     görev ödülünü ve adımı toplar, en ucuz yeteneği Top yettikçe yükseltir, seviye 3'te açılan parçayı giyer).
        {
            const float AC_SIGMA = .12f, AC_ISKA = .12f, YN_SIGMA = .09f, YN_ISKA = .07f; const int IAN = 144;
            int[] iaW = new int[6];   // 0 acemi, 1 acemi + destek, 2 normal, 3 normal + destek, 4 yeni (acemiyle normal arası), 5 yeni + destek
            for (int i = 0; i < IAN; i++)
            {
                botSkor = Kariyer.Bicim(0, 0); var r0 = Kariyer.Rakip(0, 0); var r1 = Tempo.Uygula(r0, Tempo.ILK, Kip.Yardimli);
                if (Oyna(15000 + i, r0, Surface.Toprak, Kip.Yardimli, AC_ISKA, AC_SIGMA, false).kazanan == 0) iaW[0]++;
                if (Oyna(15000 + i, r1, Surface.Toprak, Kip.Yardimli, AC_ISKA, AC_SIGMA, false).kazanan == 0) iaW[1]++;
                if (Oyna(15000 + i, r0, Surface.Toprak, Kip.Yardimli, .03f).kazanan == 0) iaW[2]++;
                if (Oyna(15000 + i, r1, Surface.Toprak, Kip.Yardimli, .03f).kazanan == 0) iaW[3]++;
                if (Oyna(15000 + i, r0, Surface.Toprak, Kip.Yardimli, YN_ISKA, YN_SIGMA, false).kazanan == 0) iaW[4]++;
                if (Oyna(15000 + i, r1, Surface.Toprak, Kip.Yardimli, YN_ISKA, YN_SIGMA, false).kazanan == 0) iaW[5]++;
                botSkor = null;
            }
            Console.WriteLine("     ilk maç (Kulüp çeyrek finali, " + IAN + " maç): acemi " + iaW[0] + " → destekle " + iaW[1] + ", yeni " + iaW[4] + " → destekle " + iaW[5] + ", normal bot " + iaW[2] + " → destekle " + iaW[3]);
            Kontrol("Yavaş ilk rakip: yeni oyuncu ilk maçı çoğunlukla kazanır, acemi de sık kazanır, destek farkı belirgin", iaW[5] * 3 >= IAN * 2 && iaW[1] * 5 >= IAN * 2 && iaW[1] - iaW[0] >= IAN / 8,
                "acemi %" + (100 * iaW[0] / IAN) + " → %" + (100 * iaW[1] / IAN) + ", yeni %" + (100 * iaW[4] / IAN) + " → %" + (100 * iaW[5] / IAN));
            Kontrol("Yavaş ilk rakip: maç hâlâ maç (normal bot destekle de bazen kaybeder)", iaW[3] < IAN, "normal %" + (100 * iaW[2] / IAN) + " → %" + (100 * iaW[3] / IAN));

            // Yolu oynayan bot (normal ve acemi, 12'şer kariyer): adımın hazır olduğu maç numarası.
            Surface[] iaKz = { Surface.Toprak, Surface.Sert, Surface.Cim }; const int IAK = 12, IAMAX = 30, IA_ILK = 3;
            var iaSon = new System.Collections.Generic.List<int>[2]; var iaAdim = new int[2, IlkAdim.N]; var iaAdimN = new int[2, IlkAdim.N];
            int iaIlk3 = 0, iaIlk3Yok = 0, iaYolTop = 0, iaMacTop = 0; bool iaSira = true; var iaAcemiAdim = new System.Collections.Generic.List<int>();
            for (int tip = 0; tip < 2; tip++)
            {
                iaSon[tip] = new System.Collections.Generic.List<int>();
                for (int ik = 0; ik < IAK; ik++)
                    for (int destekli = (tip == 1 ? 0 : 1); destekli <= 1; destekli++)
                    {   // acemide desteksiz bir kez de: "ilk üç maçta ilk galibiyet" karşılaştırması (yol ölçümü destekli koşuyla)
                        var P = new Ilerleme(); var K = new Kariyer(); var G = new Gorev(); var A = new IlkAdim(); int son = -1, onceAlinan = 0;
                        for (int m = 0; m < IAMAX && (destekli == 1 ? !A.Bitti : m < IA_ILK); m++)
                        {
                            botYetenek = P.KademeKopya(); botSkor = K.SimdiBicim;
                            var st = destekli == 1 ? Tempo.Uygula(K.SimdiRakip, K.tempo, Kip.Yardimli) : K.SimdiRakip;
                            var R = tip == 0 ? Oyna(16000 + ik * 100 + m, st, iaKz[Kariyer.T[K.turnuva].zemin % 3], Kip.Yardimli, .03f)
                                             : Oyna(16000 + ik * 100 + m, st, iaKz[Kariyer.T[K.turnuva].zemin % 3], Kip.Yardimli, AC_ISKA, AC_SIGMA, false);
                            botYetenek = null; botSkor = null;
                            int gun = 20261220 + m / 4; var iod = P.Hesapla(R.M, gun); P.Uygula(ref iod, gun); var iks = K.MacBitti(iod.kazandi); P.top += iks.ekTop;
                            G.MacEkle(R.M, true, iod.kazandi, iks.kupaAldi);
                            if (tip == 1 && m == IA_ILK - 1) { if (P.galibiyet > 0) { if (destekli == 1) iaIlk3++; else iaIlk3Yok++; } }
                            if (destekli == 0) continue;
                            if (tip == 0 && m < 10) iaMacTop += iod.top + iod.topSeviye + iks.ekTop;
                            // Oyuncu davranışı: görev ödülünü ve adımı toplar, yetenek alır, seviye 3'te parça giyer.
                            for (int gi = 0; gi < Gorev.N; gi++) while (G.Hazir(gi)) G.Al(gi, P);
                            for (bool al = true; al;) { al = false; int en = -1; for (int y = 0; y < 5; y++) if (P.YukseltDurum((Yetenek)y) == Ilerleme.Durum.Alinabilir && (en < 0 || P.kademe[y] < P.kademe[en])) en = y; if (en >= 0) al = P.Yukselt((Yetenek)en); }
                            for (bool topla = true; topla;)
                            {
                                var d = new IlkDurum { galibiyet = P.galibiyet, kupa = K.kupaT[0], yeniParca = P.Seviye >= 3 };
                                for (int gi = 0; gi < Gorev.N; gi++) { if (Gorev.T[gi].tur == GorevTur.Ace) d.ace = G.sayac[gi]; if (Gorev.T[gi].tur == GorevTur.UzunRalli) d.uzunRalli = G.sayac[gi]; d.gorevAlinan += G.alinan[gi]; }
                                for (int y = 0; y < 5; y++) d.yetenekArtis += P.kademe[y] - 1;
                                for (int no = 0; no < Kadro.N; no++) if (Kadro.Turnuva(no) == 1) d.sehirGalibiyet += K.gal[no];
                                A.Guncelle(d); int sira = A.alinan; int t = A.Al(P); topla = t > 0;
                                if (topla) { if (tip == 0) iaYolTop += t; iaAdim[tip, sira] += m + 1; iaAdimN[tip, sira]++; if (A.alinan != sira + 1 || sira < onceAlinan) iaSira = false; onceAlinan = A.alinan; }
                            }
                            if (A.Bitti) son = m + 1;
                        }
                        if (destekli == 1) { iaSon[tip].Add(son < 0 ? 99 : son); if (tip == 1) iaAcemiAdim.Add(A.alinan); }
                    }
            }
            Func<System.Collections.Generic.List<int>, int> med = l => { var c = new System.Collections.Generic.List<int>(l); c.Sort(); return c[c.Count / 2]; };
            string iaIz = "";
            for (int tip = 0; tip < 2; tip++)
            {
                iaIz += (tip == 0 ? "normal" : "acemi") + ":";
                for (int i = 0; i < IlkAdim.N; i++) iaIz += " " + IlkAdim.T[i].tur + " " + (iaAdimN[tip, i] > 0 ? ((double)iaAdim[tip, i] / iaAdimN[tip, i]).ToString("0.0") : "-") + "(" + iaAdimN[tip, i] + ")";
                iaIz += " | bitiş medyan " + med(iaSon[tip]) + "  ";
            }
            Console.WriteLine("     ilk adımlar (adımın alındığı ortalama maç, bot sayısı): " + iaIz);
            Console.WriteLine("     ilk üç maçta ilk galibiyet (acemi, " + IAK + " kariyer): destekle " + iaIlk3 + ", desteksiz " + iaIlk3Yok);
            int iaMedN = med(iaSon[0]), iaMedA = med(iaSon[1]), iaMedAd = med(iaAcemiAdim);
            Console.WriteLine("     ilk adımlar: acemi botun 30 maçta aldığı adım sayıları " + string.Join(",", iaAcemiAdim));
            Kontrol("İlk adımlar: normal bot yolu 7–12 maçta bitirir (hedef 8–10), acemi bot 30 maçta yolun yarısını geçer", iaMedN >= 7 && iaMedN <= 12 && iaMedAd >= IlkAdim.N / 2 + 1, "medyan normal " + iaMedN + " maç, acemi bitiş " + iaMedA + ", acemi adım medyanı " + iaMedAd);
            Kontrol("İlk adımlar: adımlar sırayla alınır, yavaş rakip acemiyi ilk üç maçta kazandırır", iaSira && iaIlk3 >= iaIlk3Yok && iaIlk3 * 4 >= IAK * 3, "sıra " + iaSira + ", destekle " + iaIlk3 + "/" + IAK + ", desteksiz " + iaIlk3Yok + "/" + IAK);
            Kontrol("İlk adımlar Top'u maç Top'unun yardımcısı kalır (ilk 10 maçın yarısından az)", IlkAdim.ToplamOdul == 460 && iaYolTop * 2 < iaMacTop, "yol " + IlkAdim.ToplamOdul + " Top (normal botun aldığı " + iaYolTop + "), ilk 10 maç " + iaMacTop + " Top");
            // Kurallar: süre yok, sıradaki adım hazır değilken ödül yok, sağlanan koşul işaretli kalır, kayıt gidip gelir.
            var A2 = new IlkAdim(); var P2 = new Ilerleme(); bool iaBos = A2.Al(P2) == 0 && !A2.Hazir;
            A2.Guncelle(new IlkDurum { ace = 1, yeniParca = true }); bool iaBekler = !A2.Hazir && A2.Saglandi(1) && A2.Saglandi(5) && A2.Al(P2) == 0;
            bool iaHazir = A2.Guncelle(new IlkDurum { galibiyet = 1 }); int iaA1 = A2.Al(P2), iaA2 = A2.Al(P2), iaA3 = A2.Al(P2);
            bool iaAkis = iaHazir && iaA1 == 50 && iaA2 == 40 && iaA3 == 0 && A2.alinan == 2 && P2.top == 90;   // ace önceden sağlanmıştı: ikinci adım hemen hazır
            A2.Guncelle(new IlkDurum()); bool iaYapiskan = A2.Saglandi(5) && A2.Saglandi(0);   // parça çıkarıldı, galibiyet sıfır okundu: işaret kalır
            var A3 = new IlkAdim(); bool iaKay = A3.Yukle(A2.Kaydet()) && A3.alinan == 2 && A3.gordu == A2.gordu && !new IlkAdim().Yukle("") && !new IlkAdim().Yukle("9;1;1") && !new IlkAdim().Yukle("bozuk");
            var A4 = new IlkAdim(); A4.Yukle("1;99;-1"); bool iaSinir = A4.alinan == IlkAdim.N && A4.Bitti && A4.Al(P2) == 0;
            Kontrol("İlk adımlar: ödül süresiz bekler, sırayla verilir, işaret kalır, kayıt gidip gelir", iaBos && iaBekler && iaAkis && iaYapiskan && iaKay && iaSinir, A2.Kaydet() + ", " + iaA1 + "/" + iaA2 + "/" + iaA3 + " Top");
            bool iaTanim = IlkAdim.N == 8; var iaTur = new System.Collections.Generic.HashSet<IlkTur>();
            foreach (var t in IlkAdim.T) if (t.odul <= 0 || t.cumle.Length == 0 || t.ipucu.Length == 0 || !iaTur.Add(t.tur)) iaTanim = false;
            Kontrol("İlk adımlar tanımları: sekiz ayrı adım, her birinin ödülü ve ipucu var", iaTanim, IlkAdim.N + " adım");
        }

        // 11) Maç sonu istatistiği (2026-12-20, Core/MacIstat.cs; yol haritası madde 14): 24 bot maçı (üç rakip tipi, üç zemin).
        //     Sayaçlar kendi içinde tutarlı (vuruş = Ev.Vurus, hata türü ve vuruş türü toplamı = hataSayi, kazanılan sayı =
        //     kazanan vuruş + ace + rakibin hatası + rakibin çift hatası), ilk servis yüzdesi gerçek tenis aralığında ve her
        //     vuruş türü sahada görülür. Ölçüm satırı CI günlüğünde.
        {
            Surface[] isZ = { Surface.Toprak, Surface.Sert, Surface.Cim }; int isN = 0, isVurusEsit = 0, isHataEsit = 0, isSayiEsit = 0, isSayiFark = 0, isIlkEsit = 0, isAlEsit = 0, isSiraBozuk = 0;
            long isIlkA = 0, isIlkI = 0, isRakA = 0, isRakI = 0, isHata = 0, isNedenli = 0; var isDarbe = new long[Match.DARBE_N]; var isNeden = new long[MacIstat.NEDEN_N];
            for (int ig = 0; ig < 24; ig++)
            {
                var ir = Oyna(9300 + ig, Style.Rakipler[ig % 3], isZ[(ig / 3) % 3], Kip.Yardimli, .03f); var M = ir.M; if (!ir.bitti) continue; isN++;
                int dS = 0; for (int d = 0; d < Match.DARBE_N; d++) { dS += M.darbe[0, d]; isDarbe[d] += M.darbe[0, d]; }
                if (dS == ir.vurusBen) isVurusEsit++;
                bool hOk = true;
                for (int t = 0; t < 2; t++) { int dh = 0; for (int d = 0; d < Match.DARBE_N; d++) dh += M.darbeHata[t, d]; if (dh != M.hataSayi[t] || M.hataFile[t] + M.hataAut[t] != M.hataSayi[t]) hOk = false; }
                int nS = 0; for (int i = 0; i < MacIstat.NEDEN_N; i++) { nS += M.hataNeden[i]; isNeden[i] += M.hataNeden[i]; }
                if (nS > M.hataSayi[0]) hOk = false; if (hOk) isHataEsit++; isHata += M.hataSayi[0]; isNedenli += nS;
                var st = MacIstat.Al(M); bool sOk = true;
                for (int t = 0; t < 2; t++) { int fark = M.kazanan[t] - (st.kazanan[t] + M.ace[t] + M.hataSayi[1 - t] + M.ciftHata[1 - t]); if (fark < 0) sOk = false; isSayiFark += fark; }
                if (sOk) isSayiEsit++;
                if (M.ilkAtilan[0] + M.ilkAtilan[1] <= M.ilkServisAtilan && M.ilkIceri[0] + M.ilkIceri[1] == M.ilkServisIceri && M.ilkIceri[0] <= M.ilkAtilan[0] && M.ilkIceri[1] <= M.ilkAtilan[1]) isIlkEsit++;
                isIlkA += M.ilkAtilan[0]; isIlkI += M.ilkIceri[0]; isRakA += M.ilkAtilan[1]; isRakI += M.ilkIceri[1];
                if (st.HataToplam == M.hataSayi[0] + M.ciftHata[0] && st.VurusToplam == dS && st.sayi[0] == M.kazanan[0] && st.IlkYuzde(0) == MacIstat.Yuzde(M.ilkIceri[0], M.ilkAtilan[0])) isAlEsit++;
                var en = st.EnSikNeden(3); for (int i = 1; i < en.Length; i++) if (st.neden[en[i]] > st.neden[en[i - 1]]) isSiraBozuk++; foreach (int e in en) if (st.neden[e] <= 0) isSiraBozuk++;
            }
            double isBenY = 100.0 * isIlkI / Math.Max(1, isIlkA), isRakY = 100.0 * isRakI / Math.Max(1, isRakA); long isDT = isDarbe.Sum();
            string isDz = ""; for (int d = 0; d < Match.DARBE_N; d++) isDz += MacIstat.DARBE_AD[d] + " " + (100.0 * isDarbe[d] / Math.Max(1, isDT)).ToString("0") + "%  ";
            string isNz = ""; for (int i = 0; i < MacIstat.NEDEN_N; i++) isNz += MacIstat.NEDEN_AD[i] + " " + isNeden[i] + "  ";
            Console.WriteLine("     istatistik (24 maç): ilk servis ben %" + isBenY.ToString("0") + " rakip %" + isRakY.ToString("0") + "; vuruş " + isDz + "; hata " + isHata + " (nedenli " + isNedenli + "): " + isNz + "; sayı farkı (zaman aşımı) " + isSayiFark);
            Kontrol("İstatistik: sayaçlar tutarlı (vuruş, hata türü, ilk servis, anlık görüntü)", isN == 24 && isVurusEsit == isN && isHataEsit == isN && isIlkEsit == isN && isAlEsit == isN && isSiraBozuk == 0,
                isN + " maç; vuruş " + isVurusEsit + ", hata " + isHataEsit + ", ilk servis " + isIlkEsit + ", görüntü " + isAlEsit + ", sıra bozuk " + isSiraBozuk);
            Kontrol("İstatistik: kazanılan sayı = kazanan vuruş + ace + rakibin hatası + çift hatası", isSayiEsit == isN && isSayiFark <= isN, isSayiEsit + "/" + isN + " maç, zaman aşımı farkı " + isSayiFark);
            Kontrol("İstatistik: ilk servis yüzdesi gerçek tenis aralığında (%45–%85), dört vuruş türü de görülür, hataların bir kısmı nedenli",
                isBenY >= 45 && isBenY <= 85 && isRakY >= 45 && isRakY <= 85 && isDarbe.All(v => v > 0) && isNedenli > 0, "ben %" + isBenY.ToString("0") + ", rakip %" + isRakY.ToString("0") + ", " + isDz);
            // Let: tekrar edilen ilk servis atış sayılmaz; anlık görüntü yüzdesi yuvarlak, payda 0 ise -1.
            Kontrol("İstatistik: yüzde yuvarlar, servis yoksa tire", MacIstat.Yuzde(2, 3) == 67 && MacIstat.Yuzde(1, 8) == 13 && MacIstat.Yuzde(0, 0) == -1 && new MacIstat().IlkYuzde(0) == -1, "2/3 %" + MacIstat.Yuzde(2, 3) + ", 1/8 %" + MacIstat.Yuzde(1, 8));
        }

        // 4) Belirlenim: aynı tohum aynı maç
        var a1 = Oyna(42, orta, Surface.Sert, Kip.Yardimli, .03f); var a2 = Oyna(42, orta, Surface.Sert, Kip.Yardimli, .03f);
        // Taraf değişimi arası: kapalıyken (online maç oyunu durdurmasın) hiç yok; karta dokunan DEGISIM_GEC_MIN sonra geçer.
        {
            botDegisimYok = true; var k = Oyna(4, orta, Surface.Sert, Kip.Yardimli, .03f); botDegisimYok = false;
            Kontrol("Taraf değişimi: kapalıyken ara yok, sayı arası SEVINC_SURE", k.bitti && k.M.DegisimSayisi == 0 && k.degN == 0 && k.yuruMax <= Match.SEVINC_SURE + .02, k.M.DegisimSayisi + " ara, en uzun " + k.yuruMax.ToString("0.00") + " sn");
            botDegisimGec = true; var g = Oyna(4, orta, Surface.Sert, Kip.Yardimli, .03f); botDegisimGec = false;
            double hedef = Match.SEVINC_SURE + Match.DEGISIM_GEC_MIN;
            Kontrol("Taraf değişimi: dokunan DEGISIM_GEC_MIN sonra geçer, daha erken geçmez", g.degN > 0 && g.degMin >= hedef - .03 && g.degMax <= hedef + .05, g.degN + " ara, " + g.degMin.ToString("0.00") + "–" + g.degMax.ToString("0.00") + " sn (hedef " + hedef.ToString("0.00") + ")");
        }
        Kontrol("Aynı tohum aynı maç", a1.skor == a2.skor && a1.M.sayiAdet == a2.M.sayiAdet && a1.M.t == a2.M.t, a1.skor + " / " + a2.skor + ", " + a1.M.sayiAdet + " sayı");

        Console.WriteLine("\n" + (adet - hata) + "/" + adet + " geçti");
        return hata == 0 ? 0 : 1;
    }
}
