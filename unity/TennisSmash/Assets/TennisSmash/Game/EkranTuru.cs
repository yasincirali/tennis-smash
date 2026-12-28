// Ekran turu (2026-12-08, Birdie Game/EkranTuru.cs yöntemi): bulutta Unity Editor ve cihaz yok; CI aynı sahneyi Linux
// oyuncusu olarak derler, xvfb + yazılım GL altında `-tsekran <klasör>` ile koşar. Bu sınıf maçı bir bota oynatır, belirli
// anlarda kareyi PNG olarak yazar ve rapor.txt'ye ölçümleri (kare hızı, olay sayıları) döker.
// Yalnız `-tsekran` argümanıyla açılır; mağaza derlemesinde hiç çalışmaz (argüman verilmez).
// Kamera yönetmeni kareleri (2026-12-10, "Dinamik kamera açıları"): 01b servis kadrajı (bot servisi bekletir, kamera oturur),
// 04b vuruş darbesi (FOV tepesi ~60 ms), 06b sayı sonu itişi, 07b rallide yanal kayma, 07c sert vuruş/smaç darbesi, 09 hareketi
// azalt (taban poz). Her kamera karesi rapor.txt'ye durum + sapma + koruma ölçeği yazar (render olmadan da okunur).
using System.Collections;
using System.IO;
using System.Text;
using TennisSmash.Core;
using UnityEngine;

namespace TennisSmash.Game
{
    public partial class EkranTuru : MonoBehaviour   // 2026-12-22: tur yolu, video ve paket kareleri EkranTuru.Yol.cs'te
    {
        string dir; GameRoot root; readonly StringBuilder rap = new StringBuilder(); int kare, vurusBen, vurusRakip, sayi; System.Random rng = new System.Random(7);

        // 2026-12-10: tur botu artık her vuruş türünü dener (yasin: "kesme, drop, slice, smash ayırt edilebilmeli");
        // birimler pt ve pt/ms (VurusTablo). Oranlar karelerde çeşit görünsün diye, denge ölçümü BotMac'te.
        SwipeInput TurVurus(System.Random r)
        {
            float dx = (float)(r.NextDouble() * 266 - 133); double p = r.NextDouble();
            if (p < .15) return new SwipeInput { dx = dx, dy = -150, speed = 2.6f, dist = 200, ms = 80 };          // sert
            if (p < .30) return new SwipeInput { dx = dx * .4f, dy = 130, speed = 1.2f, dist = 140, ms = 120 };    // slice
            if (p < .38) return new SwipeInput { dx = dx * .2f, dy = -40, speed = .35f, dist = 45, ms = 130 };     // drop
            if (p < .45) return new SwipeInput { dx = dx * .3f, dy = -170, speed = .55f, dist = 175, ms = 320, bekle = 150 };   // lob (2026-12-15 standart: yukarı it, dur, bırak)
            return new SwipeInput { dx = dx, dy = -146, speed = 1.33f, dist = 200, ms = 150 };                     // topspin
        }
        bool benVurdu, servisBekle;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            var a = System.Environment.GetCommandLineArgs(); string d = null;
            for (int i = 0; i < a.Length - 1; i++) if (a[i] == "-tsekran") d = a[i + 1];
            if (d == null) return;
            var g = new GameObject("ekran_turu"); g.AddComponent<EkranTuru>().dir = d; DontDestroyOnLoad(g);
        }

        // Bot: BotMac'teki ile aynı fikir (Yardımlı kipte koşuyu yardım yapar, bot yalnız kaydırır).
        void Bot(Match M)
        {
            for (int i = 0; i < M.evN; i++) { var e = M.ev[i]; if (e.tip == Ev.Vurus) { if (e.taraf == 0) { vurusBen++; benVurdu = true; } else vurusRakip++; } if (e.tip == Ev.Sayi) sayi++; }
            if (M.faz == Faz.Servis && M.Servisci == 0 && M.ServisHazir && !servisBekle)
                M.SwipeServe(new SwipeInput { dx = (float)(rng.NextDouble() * 212 - 106), dy = -160, speed = 1.1f + 1.3f * (float)rng.NextDouble(), dist = 186, ms = 120 });
            if (M.faz == Faz.Ralli && M.sonVuran == 1 && M.HitWindow())
            {
                float k = M.BenKalan;
                if (float.IsNaN(k) || k <= .03f) M.SwipeShot(TurVurus(rng));
            }
        }

        IEnumerator Start()
        {
            Directory.CreateDirectory(dir); QualitySettings.vSyncCount = 0;   // xvfb ekranı 0 Hz (Birdie notu)
            Debug.Log("EkranTuru başladı: " + dir);
            yield return null; root = FindFirstObjectByType<GameRoot>(); Debug.Log("EkranTuru GameRoot " + (root != null));
            if (root == null) { File.WriteAllText(Path.Combine(dir, "rapor.txt"), "GameRoot yok\n"); Application.Quit(1); yield break; }
            GameRoot.Bot = Bot; SporcuView.EkranOlcum = true;   // servis rutini içten geçme ölçümü (2026-12-19) bütün tur boyunca
            yield return Bekle(.6f); yield return Cek("00_acilis_perdesi");
            yield return Bekle(.5f); yield return Cek("00_acilis_perdesi_top_donmus");
            Screen.SetResolution(768, 1024, false); yield return Bekle(1f); yield return Cek("00_acilis_perdesi_ipad");
            Screen.SetResolution(390, 845, false); yield return Bekle(1f);
            // Menü (2026-12-10): tur kalıcı kaydı bozmasın diye geçici durumla koşar; önce ana ekran karesi, sonra maça girilir.
            Kayit.gecici = true; Kayit.Yukle(); Kayit.I.xp = 760; Kayit.I.top = 1240; Kayit.I.kademe[0] = 3; Kayit.I.kademe[1] = 2; Kayit.I.kademe[3] = 2; Kayit.sahip[2] = true;
            // 2026-12-19 Görev defteri: iki ödül hazır (ana ekranda Görevler rozeti "2"), biri tamamlanmış, diğerleri yolda.
            Kayit.G.Tohum(7, 4, 0); Kayit.G.sayac[2] = 3; Kayit.G.sayac[3] = 42; Kayit.G.alinan[3] = 1; Kayit.G.sayac[4] = 5; Kayit.G.alinan[4] = 1;
            Kayit.G.sayac[5] = 2; Kayit.G.sayac[6] = 61; Kayit.G.alinan[6] = 3; Kayit.G.sayac[7] = 1; Kayit.G.enUzunRalli = 17;
            servisBekle = true; root.AcilisKapat(); yield return Bekle(1.2f); yield return Cek("40_ana_ekran");
            // Geçici dal: yalnız tempo kareleri ve ilk maçın duyurusu.
            yield return TempoKareleri();
            foreach (var b in new[] { new Vector2Int(390, 845), new Vector2Int(320, 568) })
            {
                Screen.SetResolution(b.x, b.y, false); Hud.PtZorla = 1f; yield return Bekle(1f); root.Men.Ac(Menu.Ekran.Ana); Kayit.K.Yukle("1;0;0;0;0;0,0,0,0"); Kayit.K.tempo = -3; Kayit.I.mac = 0; Kayit.gecici = false; root.KariyerSec(0); root.Men.Ac(Menu.Ekran.Ana); root.MacaGir(); Kayit.gecici = true;
                yield return Bekle(1.2f); yield return Cek("58f_ilk_mac_duyuru_" + b.x);
            }
            rap.AppendLine("dil " + Dil.Secili + " eksik_ceviri " + Dil.Eksik.Count); foreach (var e in Dil.Eksik) rap.AppendLine("  eksik: " + e.Replace("\n", " / "));
            File.WriteAllText(Path.Combine(dir, "rapor.txt"), rap.ToString()); Application.Quit(0); yield break;
            // 2026-12-15: menü ölçüleri gerçek telefon nokta boylarında (1 pt = 1 piksel): küçük iPhone SE ve büyük Pro Max.
            Hud.PtZorla = 1f;
            Screen.SetResolution(375, 667, false); yield return Bekle(1f); root.Men.Ac(Menu.Ekran.Ana); yield return Bekle(.6f); yield return Cek("40b_ana_se");
            root.Men.Ac(Menu.Ekran.Dukkan); yield return Bekle(.5f); yield return Cek("47e_dukkan_se");
            root.Men.Ac(Menu.Ekran.Ayarlar); yield return Bekle(.5f); yield return Cek("45b_ayarlar_se");
            // 2026-12-15 akşam (menü büyüdü): SE'de Oyuncum, Yetenek ve Kariyer de çekilir; taşma en çok dar ekranda olur.
            rap.AppendLine("menu_olcek se " + Menu.Olcek.ToString("0.000"));
            root.Men.TurAc(false, 0, -1); yield return Bekle(.6f); yield return Cek("41b_oyuncum_se");
            root.Men.TurAc(true, 0, -1); yield return Bekle(.5f); yield return Cek("43c_yetenek_se");
            root.Men.Ac(Menu.Ekran.Kariyer); yield return Bekle(.5f); yield return Cek("49c_kariyer_se");
            Screen.SetResolution(440, 956, false); yield return Bekle(1f); root.Men.Ac(Menu.Ekran.Ana); yield return Bekle(.6f); yield return Cek("40c_ana_promax");
            rap.AppendLine("menu_olcek promax " + Menu.Olcek.ToString("0.000"));
            // 2026-12-17 (yasin: oyuncu "heybetli dursun"): bulut oyuncusunda çentik ve ev çubuğu payı yok, gerçek telefonda sahne
            // bandı daha kısa. Bu iki kare gerçek güvenli alanla çekilir: iPhone 16 (393×852, üst 59, alt 34) ve 16 Pro Max (440×956, üst 62, alt 34).
            Screen.SetResolution(393, 852, false); Hud.GuvenliZorla = new Rect(0f, 34f, 393f, 852f - 59f - 34f); yield return Bekle(1f);
            root.Men.Ac(Menu.Ekran.Ana); yield return Bekle(.6f); yield return Cek("40e_ana_iphone16");
            Screen.SetResolution(440, 956, false); Hud.GuvenliZorla = new Rect(0f, 34f, 440f, 956f - 62f - 34f); yield return Bekle(1f);
            root.Men.Ac(Menu.Ekran.Ana); yield return Bekle(.6f); yield return Cek("40f_ana_promax_cerceve");
            Hud.GuvenliZorla = default(Rect); yield return Bekle(.5f);
            root.Men.Ac(Menu.Ekran.Dukkan); yield return Bekle(.5f); yield return Cek("47f_dukkan_promax");
            Hud.PtZorla = 0f; Screen.SetResolution(390, 845, false); yield return Bekle(1f); root.Men.Ac(Menu.Ekran.Ana); yield return Bekle(.6f);
            root.Men.TurAc(false, 0, -1); yield return Bekle(1.0f); yield return Cek("41_oyuncum_gorunum");
            root.Men.TurAc(false, 0, 1); yield return Bekle(.5f); yield return Cek("42_oyuncum_onizleme");
            { float ms = root.Men.TurKartSec(2); rap.AppendLine("menu_kart_sec ms=" + ms.ToString("0.00")); yield return Bekle(.4f); yield return Cek("42a_kart_sec_hizli"); }
            root.Men.TurAc(false, 2, 12); yield return Bekle(.5f); yield return Cek("42b_oyuncum_raket");
            root.Men.TurAc(false, 4, 19); yield return Bekle(.5f); yield return Cek("42d_oyuncum_bant");
            root.Men.TurAc(true, 0, -1); yield return Bekle(.5f); yield return Cek("43_oyuncum_yetenek");
            Screen.SetResolution(320, 568, false); yield return Bekle(1f); root.Men.TurAc(true, 0, -1); yield return Bekle(.4f); yield return Cek("43b_yetenek_320");
            root.Men.TurAc(false, 0, 1); yield return Bekle(.4f); yield return Cek("42c_onizleme_320");
            Screen.SetResolution(390, 845, false); yield return Bekle(1f);
            Kayit.I.xp = 1500;   // 2026-12-12: ödül karesinde seviye atlansın (5 → 6), "Yeni açılanlar" görünsün
            { var od = Kayit.I.Hesapla(true, 34, 2, 11, 9, 20261210); Kayit.I.Uygula(ref od, 20261210); root.Men.OdulGoster(od, "6 – 4"); yield return Bekle(.5f); yield return Cek("44_mac_sonu_odul"); }
            // 2026-12-17 uzun ralli: maç sonu tablosunda ayrı satır (Top'u sayı anında yazıldı, toplama girer); 390 ve SE.
            { var od = Kayit.I.Hesapla(true, 31, 1, 8, 14, 20261217, 2); Kayit.I.Uygula(ref od, 20261217); root.Men.OdulGoster(od, "6 – 3"); yield return Bekle(.5f); yield return Cek("44c_mac_sonu_uzun_ralli"); }
            Screen.SetResolution(375, 667, false); yield return Bekle(1f);
            { var od = Kayit.I.Hesapla(true, 31, 1, 8, 14, 20261218, 2); Kayit.I.Uygula(ref od, 20261218); root.Men.OdulGoster(od, "6 – 3"); yield return Bekle(.5f); yield return Cek("44d_mac_sonu_uzun_ralli_se"); }
            Screen.SetResolution(390, 845, false); yield return Bekle(1f);
            root.Men.Ac(Menu.Ekran.Ayarlar); yield return Bekle(.6f); yield return Cek("45_ayarlar");
            // Dükkan ve Gelişim yolu (2026-12-12): hediye hazır, fırsat önizlemesi, hediye alındı, dar ekran, seviye yolu.
            root.Men.Ac(Menu.Ekran.Dukkan); yield return Bekle(.6f); yield return Cek("47_dukkan");
            { var fr = new int[Kayit.VITRIN_N]; if (Kayit.Vitrin(Kayit.Gun(), fr) > 0) { root.Men.TurDukkan(-1); yield return Bekle(.3f); float ms = root.Men.TurKartSec(fr[0]); rap.AppendLine("menu_kart_sec dukkan ms=" + ms.ToString("0.00")); yield return Bekle(.4f); yield return Cek("47b_dukkan_firsat"); } }
            Kayit.HediyeAl(); root.Men.Ac(Menu.Ekran.Dukkan); yield return Bekle(.5f); yield return Cek("47c_hediye_alindi");
            Screen.SetResolution(320, 568, false); yield return Bekle(1f); root.Men.Ac(Menu.Ekran.Dukkan); yield return Bekle(.4f); yield return Cek("47d_dukkan_320");
            // Zorluk (2026-12-19): en dar ekranda üç seçenek ve en uzun açıklama (Pro). Seçim sonra Yardımlı'ya döner (turun maçları değişmesin).
            Zorluk.Sec(2); root.Men.Ac(Menu.Ekran.Ayarlar); yield return Bekle(.4f); yield return Cek("45c_ayarlar_320"); Zorluk.Sec(0);
            Screen.SetResolution(390, 845, false); yield return Bekle(1f);
            root.Men.Ac(Menu.Ekran.Yol); yield return Bekle(.6f); yield return Cek("48_gelisim_yolu");
            // 2026-12-16 (GPT menü tasarımı): rehberin, ana ekranın 320 pt hâlinin ve kayıp maç sonunun (SE) karesi de çekilir.
            root.Men.RehberAc(Menu.Ekran.Ayarlar); yield return Bekle(.6f); yield return Cek("50_rehber");
            Screen.SetResolution(375, 667, false); yield return Bekle(1f);
            { var od = Kayit.I.Hesapla(false, 21, 0, 4, 5, 20261211); Kayit.I.Uygula(ref od, 20261211); root.Men.OdulGoster(od, "3 – 6"); yield return Bekle(.5f); yield return Cek("44b_mac_sonu_kayip_se"); }
            Screen.SetResolution(390, 845, false); yield return Bekle(1f);
            // 2026-12-19 (adlı rakip kadrosu): kariyer karesi karşılaşma geçmişiyle. Sıradaki rakip Şehir yarı finali (Sola) ve baş rakip
            // (0–2); Rakipler listesi kaydırılmış kare; ana ekranın rakip sütunu (ad + geçmiş satırı) 390, SE ve 320 pt'de.
            const string KADRO_TUR = "1;1;1;3;1;2,1,0,0;p=1,0,0,0;r=0;d=0,0,0,0;g=2:0:2:0,1:1:2:1,1:0:2:1,1:0:2:0,0:2:1:2,0:0:-1:-1,0:0:-1:-1,0:0:-1:-1,0:0:-1:-1,0:0:-1:-1,0:0:-1:-1,0:0:-1:-1";
            Kayit.K.Yukle(KADRO_TUR); root.Men.Ac(Menu.Ekran.Kariyer); yield return Bekle(.6f); yield return Cek("49_kariyer");
            root.Men.TurRakiplereKaydir(); yield return Bekle(.5f); yield return Cek("49d_rakipler");
            root.Men.TurRakiplereKaydir(3); yield return Bekle(.5f); yield return Cek("49h_bas_rakip_satir");
            root.KariyerSec(1); yield return Bekle(.8f); yield return Cek("40g_ana_bas_rakip");
            rap.AppendLine("kadro sıradaki " + Kayit.K.SimdiRakip.TamAd + " baş " + Kayit.K.BasRakip + " (4 olmalı: Sola)");
            Screen.SetResolution(320, 568, false); yield return Bekle(1f); root.Men.Ac(Menu.Ekran.Kariyer); yield return Bekle(.4f); yield return Cek("49b_kariyer_320");
            root.Men.TurRakiplereKaydir(); yield return Bekle(.5f); yield return Cek("49e_rakipler_320");
            root.Men.TurRakiplereKaydir(3); yield return Bekle(.5f); yield return Cek("49g_bas_rakip_satir_320");   // baş rakip (Sola) ve karşılaşılmamış rakipler
            root.Men.Ac(Menu.Ekran.Ana); yield return Bekle(.6f); yield return Cek("40d_ana_320");
            Hud.PtZorla = 1f; Screen.SetResolution(375, 667, false); yield return Bekle(1f); root.Men.Ac(Menu.Ekran.Ana); yield return Bekle(.6f); yield return Cek("40h_ana_se_bas_rakip");
            root.Men.Ac(Menu.Ekran.Kariyer); yield return Bekle(.4f); root.Men.TurRakiplereKaydir(); yield return Bekle(.5f); yield return Cek("49f_rakipler_se");
            Hud.PtZorla = 0f; Screen.SetResolution(390, 845, false); yield return Bekle(1f);
            // 2026-12-20 (yol haritası madde 6): yedi turnuvalı Dünya turu ve Sıralama. Kayıt sürüm 2: ilk dört turnuva kazanılmış (Çim Pro),
            // Gece kupası yarı finalde. Kupa rafı iki sıra; Sıralama bölümü kaydırılmış kare; 390, SE ve 320 pt. Maç sonu sıralama satırı
            // (Gece kupası şampiyonluğu, 10. sıradan 7.'ye) 390 ve SE'de. Her karede menü taşma/kesişme ölçümü rapora.
            {
                const string DERIN_TUR = "2;4;1;4;4;1,1,1,1,0,0,0;p=0,0,0,1,0,0,0;r=0;e=3,3,3,3,1,0,0";
                int[] dW = { 390, 375, 320 }, dH = { 845, 667, 568 }; string[] dAd = { "", "_se", "_320" };
                for (int b = 0; b < 3; b++)
                {
                    Kayit.K.Yukle(DERIN_TUR); Screen.SetResolution(dW[b], dH[b], false); yield return Bekle(1f);
                    root.Men.Ac(Menu.Ekran.Kariyer); yield return Bekle(.6f); yield return Cek("49i_kariyer_yedi" + dAd[b]); rap.AppendLine("menu_cakisma 49i_kariyer_yedi" + dAd[b] + " " + root.Men.TurCakisma());
                    root.Men.TurSiralamayaKaydir(); yield return Bekle(.5f); yield return Cek("49j_siralama" + dAd[b]); rap.AppendLine("menu_cakisma 49j_siralama" + dAd[b] + " " + root.Men.TurCakisma());
                    if (b < 2)
                    {
                        root.Men.odulTurnuva = "Gece kupası"; root.Men.odulTur = "Final";
                        root.Men.kariyer = new Kariyer.Sonuc { kupaAldi = true, sonrakiAcildi = true, ekTop = Kariyer.TurTop(4) + Kariyer.T[4].kupaTop, puanArti = 400, siraOnce = 10, siraSonra = 7 };
                        var od = Kayit.I.Hesapla(true, 28, 1, 9, 7, 20261220); Kayit.I.Uygula(ref od, 20261220); root.Men.OdulGoster(od, "2 – 1"); yield return Bekle(.5f);
                        yield return Cek("44e_mac_sonu_siralama" + dAd[b]); rap.AppendLine("menu_cakisma 44e_mac_sonu_siralama" + dAd[b] + " " + root.Men.TurCakisma());
                        root.Men.kariyer = new Kariyer.Sonuc(); root.Men.odulTurnuva = ""; root.Men.odulTur = "";
                    }
                }
                rap.AppendLine("siralama puan " + Kayit.K.Puan + " sira " + Kayit.K.SiraNo + "/" + Kariyer.SiraKisi + " (DERIN_TUR: 1000+100 → 10. olmalı)");
                Screen.SetResolution(390, 845, false); yield return Bekle(1f);
            }
            // Turun geri kalanı eskisi gibi kulüp turnuvasının ilk rakibiyle (Ilgaz, Duvar tipi) sürer. Pro kupası satırı (#54) 49_kariyer karesinde.
            Kayit.K.Yukle("1;0;0;0;0;0,0,0,0"); root.KariyerSec(0); yield return Bekle(.6f);
            Kayit.K.acik = 0; Kayit.K.kupa = 0; Kayit.K.turnuva = 0; Kayit.K.tur = 0;
            // 2026-12-17: antrenman ekranı (390 ve 320 pt) ve drill sahnesi (makine + hedef halkası).
            Screen.SetResolution(390, 845, false); yield return Bekle(1f); root.Men.Ac(Menu.Ekran.Antrenman); yield return Bekle(.5f); yield return Cek("52_antrenman");
            Screen.SetResolution(320, 568, false); yield return Bekle(1f); root.Men.Ac(Menu.Ekran.Antrenman); yield return Bekle(.4f); yield return Cek("52b_antrenman_320");
            Screen.SetResolution(390, 845, false); yield return Bekle(1f);
            // 2026-12-19 Görev defteri (yasin kuralı: üst üste binen gösterge yok; farklı ekran boylarında ölç): 390, SE, 320, Pro Max;
            // listenin üstü ve en altı (Game Center kartı, düğmeli hâl), ana ekranın Görevler rozeti ve maç sonu görev satırı.
            // Her karede gövdedeki kesişen kardeş ve taşan yazı sayısı rapor.txt'ye (Menu.TurCakisma). Dil turu (en/) aynısını çeker.
            OyunMerkezi.TurZorla = true;
            {
                int[] gw = { 390, 375, 320, 440 }, gh = { 845, 667, 568, 956 }; string[] gs = { "", "_se", "_320", "_promax" };
                Hud.PtZorla = 1f;
                for (int gi = 0; gi < gw.Length; gi++)
                {
                    Screen.SetResolution(gw[gi], gh[gi], false); yield return Bekle(1f);
                    root.Men.Ac(Menu.Ekran.Gorev); yield return Bekle(.6f); yield return Cek("54_gorev" + gs[gi]); rap.AppendLine("gorev_cakisma 54_gorev" + gs[gi] + " " + root.Men.TurCakisma());
                    root.Men.TurGorevAlt(); yield return Bekle(.4f); yield return Cek("54b_gorev_alt" + gs[gi]); rap.AppendLine("gorev_cakisma 54b_gorev_alt" + gs[gi] + " " + root.Men.TurCakisma());
                    root.Men.Ac(Menu.Ekran.Ana); yield return Bekle(.6f); yield return Cek("54c_ana_gorev" + gs[gi]); rap.AppendLine("gorev_cakisma 54c_ana_gorev" + gs[gi] + " " + root.Men.TurCakisma());
                    root.Men.gorevYeni = 2; { var od = Kayit.I.Hesapla(true, 30, 2, 9, 12, 20261219); Kayit.I.Uygula(ref od, 20261219); root.Men.OdulGoster(od, "2 – 1"); }
                    yield return Bekle(.5f); yield return Cek("54d_mac_sonu_gorev" + gs[gi]); rap.AppendLine("gorev_cakisma 54d_mac_sonu_gorev" + gs[gi] + " " + root.Men.TurCakisma());
                }
                Hud.PtZorla = 0f; root.Men.gorevYeni = 0;
            }
            // 2026-12-20 İlk adımlar (Core/IlkAdim.cs; yasin kuralı: üst üste binen gösterge yok, farklı ekran boylarında ölç): Görev
            // defterinin başındaki kart iki hâlde (ödül hazır: Topla düğmeli; hazır değil: ipucu satırlı), maç sonunda iki satır
            // (görev tamam + sıradaki adım), yol bitince bir kez görünen kart ve Oyuncum'da kilitli Altın raket. 390, SE, 320, Pro Max.
            {
                int[] gw = { 390, 375, 320, 440 }, gh = { 845, 667, 568, 956 }; string[] gs = { "", "_se", "_320", "_promax" };
                int aAl = Kayit.A.alinan, aGor = Kayit.A.gordu;
                Hud.PtZorla = 1f;
                for (int gi = 0; gi < gw.Length; gi++)
                {
                    Screen.SetResolution(gw[gi], gh[gi], false); yield return Bekle(1f);
                    Kayit.A.alinan = 2; Kayit.A.gordu = 7;   // üçüncü adım (yetenek) hazır
                    root.Men.Ac(Menu.Ekran.Gorev); yield return Bekle(.6f); yield return Cek("55_ilk_adim_hazir" + gs[gi]); rap.AppendLine("ilk_cakisma 55_ilk_adim_hazir" + gs[gi] + " " + root.Men.TurCakisma());
                    Kayit.A.alinan = 6; Kayit.A.gordu = 63;   // yedinci adım (Kulüp kupası) sırada, hazır değil (tur durumunda kupa yok)
                    root.Men.Ac(Menu.Ekran.Gorev); yield return Bekle(.6f); yield return Cek("55b_ilk_adim_sirada" + gs[gi]); rap.AppendLine("ilk_cakisma 55b_ilk_adim_sirada" + gs[gi] + " " + root.Men.TurCakisma() + " hazir=" + Kayit.A.Hazir);
                    root.Men.gorevYeni = 1; { var od = Kayit.I.Hesapla(false, 18, 1, 6, 9, 20261220); Kayit.I.Uygula(ref od, 20261220); root.Men.OdulGoster(od, "1 – 2"); }
                    yield return Bekle(.5f); yield return Cek("55c_mac_sonu_ilk_adim" + gs[gi]); rap.AppendLine("ilk_cakisma 55c_mac_sonu_ilk_adim" + gs[gi] + " " + root.Men.TurCakisma());
                    root.Men.gorevYeni = 0;
                    if (gi == 0 || gi == 2)
                    {
                        Kayit.A.alinan = 7; Kayit.A.gordu = 255; root.Men.Ac(Menu.Ekran.Gorev); yield return Bekle(.4f); root.Men.TurIlkTopla(); yield return Bekle(.6f);
                        yield return Cek("55d_ilk_adim_bitti" + gs[gi]); rap.AppendLine("ilk_cakisma 55d_ilk_adim_bitti" + gs[gi] + " " + root.Men.TurCakisma() + " altin_raket=" + Kayit.sahip[Kayit.ALTIN_RAKET]);
                        Kayit.sahip[Kayit.ALTIN_RAKET] = false; Kayit.A.alinan = 0; Kayit.A.gordu = 0;
                        root.Men.TurAc(false, 2, Kayit.ALTIN_RAKET); yield return Bekle(.6f); yield return Cek("55e_altin_raket_kilitli" + gs[gi]); rap.AppendLine("ilk_cakisma 55e_altin_raket_kilitli" + gs[gi] + " " + root.Men.TurCakisma());
                    }
                }
                Hud.PtZorla = 0f; Kayit.A.alinan = aAl; Kayit.A.gordu = aGor; Kayit.sahip[Kayit.ALTIN_RAKET] = false;
            }
            OyunMerkezi.TurZorla = false;
            yield return YolKareleri();   // 2026-12-22: tur yolu, ödüllü video, paketler (EkranTuru.Yol.cs)
            yield return TempoKareleri();   // 2026-12-28: rakip temposu satırları (EkranTuru.Tempo.cs)
            yield return TakimKareleri();   // 2026-12-22: Dükkan takımları, desenli skinler; maç Boğaz takımıyla oynanır (desen_olcum)
            Screen.SetResolution(390, 845, false); yield return Bekle(1f);
            root.AntrenmanBasla(new AntAyar { kip = AntKip.Drill, karisik = false, tip = Vurus.Topspin }); yield return Bekle(2.5f); yield return Cek("53_drill");
            rap.AppendLine("antrenman 53_drill: makine " + (root.AntV != null && root.AntV.MakineAcik) + " halka " + (root.AntV != null && root.AntV.HalkaAcik));   // 2026-12-23: #58 ikisini de kapatmıştı (GameRoot)
            root.Men.Ac(Menu.Ekran.Ana); yield return Bekle(.3f);
            root.MacaGir(); yield return Bekle(.8f);
            rap.AppendLine("menu_kalinti_mac " + root.Men.KapaliKalinti + " (0 olmalı: menüden maça geçince panelde fon / gölge kalmaz, 2026-12-15)");
            yield return Cek("01_acilis");
            root.Duraklat(); yield return Bekle(.5f); yield return Cek("46_duraklat");
            root.Men.SurdurIstendi(); yield return Bekle(.2f);
            yield return Kadar(() => root.Mac.faz == Faz.Servis && root.Mac.Servisci == 0 && root.Mac.ServisHazir, 10);
            root.Mac.OnTouchDown(); yield return Kadar(() => root.Mac.AtisKalan < .12f, 3); yield return Cek("02a_servis_atisi");
            yield return Kadar(() => root.Mac.atisT < 0f, 3);
            yield return Kadar(() => root.Mac.faz == Faz.Servis && root.Mac.Servisci == 0 && root.Mac.ServisHazir, 10); yield return Bekle(1.6f);
            yield return KamCek("01b_kamera_servis"); servisBekle = false;
            yield return Kadar(() => root.Mac.faz == Faz.Ralli && root.Mac.sonVurus == Vurus.Servis, 20); yield return Cek("02_servis");
            yield return Kadar(() => root.Mac.zamanK < Match.PENCERE_TABAN[0] + .03f, 40); yield return Cek("03_agir_cekim_pencere");   // taban artık .68 (2026-12-10); sabit .6 beklemek r14'te zaman aşımına düştü
            benVurdu = false; yield return Kadar(() => benVurdu, 40); yield return null; yield return null; yield return Cek("04_vurusum");
            yield return null; yield return KamCek("04b_kamera_darbe");
            yield return Kadar(() => root.Mac.faz == Faz.Ralli && root.Mac.sonVuran == 0 && root.Mac.b.y < Court.NET - 2f, 40); yield return Cek("05_top_karsida");
            yield return Kadar(() => root.Mac.faz == Faz.Ara, 60); yield return Bekle(.25f); yield return Cek("06_sayi_sonu");
            yield return Bekle(.5f); yield return KamCek("06b_kamera_sayi_sonu");
            yield return Kadar(() => root.Mac.faz == Faz.Ralli && root.Mac.ralli >= 3 && root.Mac.sonVuran == 1, 90); yield return Cek("07_ralli");
            // Zamanlama halkası (2026-12-10): oyun kamerasından kapanırken ve Mükemmel penceresinde.
            yield return Kadar(() => root.Mac.faz == Faz.Ralli && root.Mac.sonVuran == 1 && root.Mac.BenKalan < .3f, 60); yield return Cek("07a_zaman_halkasi");
            yield return Kadar(() => root.Mac.faz == Faz.Ralli && root.Mac.sonVuran == 1 && root.Mac.BenKalan < .04f, 60); yield return Cek("07a2_zaman_tam");
            // Birebir savurma (2026-12-11): top erişimde değilken kaydırınca oyuncu o an savurur (boş savurma karesi, yakın kamera).
            yield return Kadar(() => root.Mac.faz == Faz.Ralli && root.Mac.sonVuran == 1 && !root.Mac.HitWindow() && root.Mac.BenKalan < .5f && root.Mac.BenKalan > .34f, 90);
            root.Mac.SwipeShot(new SwipeInput { dx = 20, dy = -146, speed = 1.4f, dist = 200, ms = 160 }); yakin = 0; yield return null; yield return null; yield return null; yield return null;
            rap.AppendLine("bos_savurma savur=" + root.Mac.me.savur + " klip=" + root.Mac.me.klip + " klipT=" + root.Mac.me.klipT.ToString("0.000"));
            yield return Cek("07d_bos_savurma"); yakin = -1;
            yield return Kadar(() => root.Mac.faz == Faz.Ralli && (root.Kam.Olcek <= 0f || Mathf.Abs(root.Kam.Yan) > Kamera.KUTU_YAN * root.Kam.Olcek * .6f), 60); yield return KamCek("07b_kamera_ralli_yanal");   // sabit kamerada yanal sapma yok: ralli ortası
            // Sert vuruş ya da smaç: bot %25 hızlı kaydırır (Sert); smaç bot için nadir. Darbe tepesi ~3–4 kare sonra.
            float d0 = root.Kam.SonDarbeT;
            yield return Kadar(() => root.Kam.SonDarbeT > d0 && root.Kam.SonDarbeTaraf == 0 && (root.Kam.SonDarbeTur == Vurus.Sert || root.Kam.SonDarbeTur == Vurus.Smac), 90);
            yield return Bekle(.05f); yield return KamCek("07c_kamera_sert_darbe");
            // Skor bandı (2026-12-17, seyirci ve skor bandı): sayıdan hemen sonra üst ortada büyük skor, sonra tabloya kayışı.
            var hd = FindFirstObjectByType<Hud>();
            if (hd != null)
            {
                yield return Kadar(() => hd.BantT > .25f && hd.BantT < .7f, 60); rap.AppendLine("skor_bandi t=" + hd.BantT.ToString("0.00") + " faz=" + root.Mac.faz + " " + hd.Cakisma()); yield return Cek("08a_skor_bandi");
                // Çizgi kararı yazısı bantla aynı anda (2026-12-18, yasin: "Yazıyı bandın altına indir"): bant ortadayken Aut etiketi.
                var hs = FindFirstObjectByType<His>();
                if (hs != null && hd.BantT >= 0f && hd.BantT < Hud.BANT_KAL - .25f) { hs.CizgiEtiketDene(23); yield return Bekle(.15f); rap.AppendLine("skor_bandi_etiket t=" + hd.BantT.ToString("0.00") + " " + hd.Cakisma()); yield return Cek("08c_skor_bandi_etiket"); }
                else rap.AppendLine("skor_bandi_etiket atlandı bant_t " + hd.BantT.ToString("0.00"));
                yield return Kadar(() => hd.BantT >= .9f || hd.BantT < 0f, 10); yield return Cek("08b_skor_bandi_kayis");
            }
            yield return Kadar(() => root.Mac.faz == Faz.Servis && root.Mac.Servisci == 1, 240); yield return Bekle(.5f); yield return Cek("08_rakip_servis");
            // Yakın plan (2026-12-08, rig'li sporcu): oyun kamerası 30 m uzakta, model ayrıntısı okunmuyor. Tur kamerayı iki kare için
            // sporcunun önüne alır (LateUpdate GameRoot'tan sonra yazar); oyun kadrajına dokunmaz.
            yakin = 0; yield return Bekle(.4f); yield return Cek("12_sporcu_yakin");
            yield return Kadar(() => root.Mac.faz == Faz.Ralli && root.Mac.sonVuran == 1 && root.Mac.BenKalan < .12f, 60); yield return Cek("13_sporcu_vurus_yakin");
            yakin = 1; yield return Bekle(.4f); yield return Cek("14_rakip_yakin"); yakin = -1;
            if (kam != null) { kam.transform.localRotation = rot0; kam.fieldOfView = fov0; } yield return null;
            yield return RutinTur();
            // Hareketi azalt: kamera taban pozda (ek pay da düşer, kort büyür). Rallide çekilir ki takip olsaydı görünecek an olsun.
            Kamera.HareketAzaltAyarla(true);
            yield return Kadar(() => root.Mac.faz == Faz.Ralli && root.Mac.sonVuran == 0, 60); yield return Bekle(.3f); yield return KamCek("09_hareket_azalt");
            Kamera.HareketAzaltAyarla(false); yield return null;
            // File yakın planı (2026-12-17, yasin: "file gerçekçi değil"): kamera filenin önüne, kayışın soluna alınır; duruş,
            // ağa gömülen sert topun cebi (en derin anı) ve banda çarpan topun kablo titreşimi. Darbe doğrudan verilir (maç beklenmez).
            var kv = FindFirstObjectByType<CourtView>();
            if (kv != null)
            {
                yakin = 2; yield return Bekle(.4f); yield return Cek("16_file_yakin");
                kv.Darbele(Court.MID - 1.2f, .45f, 30f, -30f, false, 1f); yield return Bekle(.05f); yield return Cek("16b_file_cep");
                yield return Bekle(1.6f); kv.Darbele(Court.MID - 2.2f, Court.NetLimit(Court.MID - 2.2f) - .02f, 26f, -26f, true, 1f); yield return Bekle(.03f); yield return Cek("16c_file_bant");
                yakin = -1; if (kam != null) { kam.transform.localRotation = rot0; kam.fieldOfView = fov0; } yield return Bekle(1.5f);
            }
            // Kare hızı: 5 sn (yazılım GL; cihaz hızı değildir, yalnız kaba sağlık ve takılma göstergesi)
            int k0 = Time.frameCount; float t0 = Time.realtimeSinceStartup, enUzun = 0;
            while (Time.realtimeSinceStartup - t0 < 5f) { enUzun = Mathf.Max(enUzun, Time.unscaledDeltaTime); yield return null; }
            rap.AppendLine("kare_hizi " + ((Time.frameCount - k0) / 5f).ToString("0.0") + " fps, en uzun kare " + (enUzun * 1000f).ToString("0") + " ms (yazılım GL)");
            // Başka ekran oranları: iPad 3:4 ve 9:16
            Screen.SetResolution(768, 1024, false); yield return Bekle(1.2f); yield return KamCek("10_ipad_3x4");
            Screen.SetResolution(450, 800, false); yield return Bekle(1.2f); yield return KamCek("11_telefon_9x16");
            Screen.SetResolution(390, 845, false); yield return Bekle(.6f);
            // Üç zemin ve üç kamera eğimi (2026-12-10, yasin: tüm kortlar; açı vuruşları göstersin, oynamayı zorlaştırmasın).
            // Her zeminde ralli ortası bir kare; eğim adayları sert kortta aynı anda art arda çekilir (karşılaştırma için).
            string[] zAd = { "toprak", "sert", "cim" };
            for (int z = 1; z <= 3; z++)
            {
                root.ZeminSec(z % 3); yield return Bekle(.5f);
                yield return Kadar(() => root.Mac.faz == Faz.Ralli && root.Mac.ralli >= 2 && root.Mac.sonVuran == 1 && root.Mac.BenKalan < .25f, 60);
                yield return KamCek("14_kort_" + zAd[z % 3]);
                if (z % 3 == 1)
                {
                    // Kamera açıları (2026-12-17, yasin: "Çeşitli kamera açılarını da bulundur"): her açı 390x845'te ralli ortası
                    // (rakip vurdu, top bana geliyor), servis anı, SE ve Pro Max'te ralli. Eski 15_egim_40 / 27 adayları bunun yerine.
                    int a0 = Kamera.Aci; string[] ek = { "genis", "yayin" };
                    for (int i = 0; i < Kadraj.ACILAR.Length; i++)
                    {
                        string ad = i < ek.Length ? ek[i] : i.ToString(); int r0 = ralliKare, dk0 = disKare, kt0 = disTop, kb0 = disBen, kr0 = disRak;
                        Kamera.AciAyarla(i); yield return Bekle(1.2f);
                        yield return Kadar(() => root.Mac.faz == Faz.Ralli && root.Mac.sonVuran == 1 && root.Mac.BenKalan < .25f, 60);
                        yield return KamCek("15_kamera_" + ad);
                        yield return Kadar(() => root.Mac.faz == Faz.Servis, 60); yield return Bekle(.4f);
                        yield return KamCek("15_kamera_" + ad + "_servis");
                        Screen.SetResolution(375, 667, false); yield return Bekle(1.2f);
                        yield return Kadar(() => root.Mac.faz == Faz.Ralli && root.Mac.sonVuran == 1 && root.Mac.BenKalan < .25f, 60);
                        yield return KamCek("15_kamera_" + ad + "_se");
                        Screen.SetResolution(430, 932, false); yield return Bekle(1.2f);
                        yield return Kadar(() => root.Mac.faz == Faz.Ralli && root.Mac.sonVuran == 1 && root.Mac.BenKalan < .25f, 60);
                        yield return KamCek("15_kamera_" + ad + "_promax");
                        Screen.SetResolution(390, 845, false); yield return Bekle(.6f);
                        rap.AppendLine("kamera_aci " + ad + " ralli_kare " + (ralliKare - r0) + " disarida " + (disKare - dk0) + " (top " + (disTop - kt0) + ", ben " + (disBen - kb0) + ", rakip " + (disRak - kr0) + ")");
                    }
                    // Uzun ralli (2026-12-17, yasin: "10 vuruşu geçen rallilerde kamera yakınlaşsın"; kural: iki kamerada ekran ölçümüyle
                    // doğrula). Bot 11 karşılığa nadiren gider: tur rallinin başında sayaç Match.UZUN_RALLI'ye çekilir (yalnız turda; oyun
                    // kuralı değişmez). Her açıda önce aynı rallide yakınlaşmasız kare (_once), sonra yakınlaşma oturunca kare; SE ve Pro Max.
                    for (int i = 0; i < Kadraj.ACILAR.Length; i++)
                    {
                        string ad = i < ek.Length ? ek[i] : i.ToString();
                        Kamera.AciAyarla(i); yield return Bekle(1.2f);
                        int[] W = { 390, 375, 430 }, H = { 845, 667, 932 }; string[] ek2 = { "", "_se", "_promax" };
                        for (int e = 0; e < 3; e++)
                        {
                            Screen.SetResolution(W[e], H[e], false); yield return Bekle(1.2f);
                            yield return UzunRalliCek("16_uzun_" + ad + ek2[e], e == 0);
                        }
                        Screen.SetResolution(390, 845, false); yield return Bekle(.6f);
                    }
                    rap.AppendLine("uzun_ralli zoom_kare " + zKare + " disarida " + zDis + " (top " + zDisTop + ", ben " + zDisBen + ", rakip " + zDisRak + ") net_daralma_ort " + (zKare > 0 ? zNet / zKare : 0f).ToString("0.00") + " deg");
                    // Ödül satırı: benim kazandığım uzun rallide skor bandı (ralli sayacı ve duraklat ile kesişme ölçülür).
                    Kamera.AciAyarla(1); yield return Bekle(.6f);
                    yield return UzunBantCek("16_uzun_bant_odul");
                    // Küçük ekran (iPhone SE): bant aşağı indiği için çizgi etiketiyle ("Aut", ekranın %34'ü) mesafesi ölçülür.
                    Screen.SetResolution(375, 667, false); yield return Bekle(1.2f);
                    yield return UzunBantCek("16_uzun_bant_odul_se");
                    Screen.SetResolution(390, 845, false); yield return Bekle(1.2f);
                    Kamera.AciAyarla(a0); yield return Bekle(.6f);
                }
            }
            // Yeni turnuva kortları (2026-12-20, yol haritası madde 17 "Yeni kort görselleri ve gece ışığı"; kural: görseli iki kamerada,
            // farklı ekran boylarında ölç). İstanbul, Gece ve Salon: Geniş ve Yayın × 390x845, SE 375x667, Pro Max 430x932, ralli ortası
            // (rakip vurdu, top bana geliyor). Her karede top/oyuncu ekran dışı kare sayısı ve HUD çakışması rapora. Maç biterse aynı
            // turnuvada yeni maç. Sonra eski akışa dönmek için toprak kortta yeni maç (aşağıdaki taraf değişimi bölümü öyle başlıyordu).
            {
                int a0t = Kamera.Aci; string[] ek = { "genis", "yayin" }; int[] W = { 390, 375, 430 }, H = { 845, 667, 932 }; string[] bAd = { "", "_se", "_promax" };
                var hudT = FindFirstObjectByType<Hud>();
                for (int t = 0; t < Kariyer.T.Length; t++)
                {
                    if (Kariyer.T[t].sahne == Sahne.Zemin || Kariyer.T[t].sahne == Sahne.Cim) continue;   // Çim kendi turunda (Game/CimTuru.cs)
                    string tAd = Kariyer.T[t].sahne.ToString().ToLowerInvariant(); int tt = t;
                    root.TurnuvaSahne(t); yield return Bekle(.6f);
                    for (int i = 0; i < Kadraj.ACILAR.Length && i < ek.Length; i++)
                        for (int b = 0; b < 3; b++)
                        {
                            Kamera.AciAyarla(i); Screen.SetResolution(W[b], H[b], false); yield return Bekle(1.2f);
                            if (root.Mac.faz == Faz.Bitti) { root.TurnuvaSahne(tt); yield return Bekle(.6f); }
                            int r0 = ralliKare, dk0 = disKare;
                            yield return Kadar(() => root.Mac.faz == Faz.Ralli && root.Mac.sonVuran == 1 && root.Mac.BenKalan < .25f, 60);
                            string ad = "18_turnuva_" + tAd + "_" + ek[i] + bAd[b];
                            yield return KamCek(ad);
                            rap.AppendLine("turnuva_kare " + ad + " ralli_kare " + (ralliKare - r0) + " disarida " + (disKare - dk0) + (hudT != null ? " hud " + hudT.CakismaRaporu() : ""));
                        }
                }
                Screen.SetResolution(390, 845, false); Kamera.AciAyarla(a0t); root.ZeminSec(0); yield return Bekle(.8f);
            }
            // Taraf değişimi kartı (2026-12-17, yasin: "tek oyunlardan sonra taraf değiştirmede kısa bir ara: skor özeti ve koç
            // ipucu"; "farklı kameralarda ekran ölçümüyle doğrula"): her kamera açısında (Geniş, Yayın) maç sürerken sıradaki değişim
            // beklenir; önce sevinç anı (kart yok, eski akışla aynı an), sonra kart 390x845, SE ve Pro Max'te. Ekran değişirken
            // kart açık kalsın diye tur Match.araT'yi tutar (yalnız tur; oyunda dokunulmaz). Her karede HUD çakışma ölçümü rapora.
            {
                // Kariyer mini setinde (2 oyunu ilk alan, Kariyer.Bicim) maç başına tek değişim var (ilk oyundan sonra), bu yüzden
                // iki açı aynı değişimde çekilir: sevinç anı Geniş'te, kart tutulurken önce Geniş, sonra Yayın'a geçilip üç ekran.
                var hud = FindFirstObjectByType<Hud>(); int a1 = Kamera.Aci; string[] ek = { "genis", "yayin" };
                // İlk oyun geçtiyse bu maçta değişim kalmadı: aynı kortta (üç zemin döngüsünün son kortu, toprak) yeni maç.
                if (root.Mac.faz == Faz.Bitti || root.Mac.skor.SetOyunu(0) + root.Mac.skor.SetOyunu(1) >= 1 || root.Mac.DegisimSayisi > 0) { root.ZeminSec(0); yield return Bekle(.5f); }
                Kamera.AciAyarla(0); yield return Bekle(.6f);
                yield return Kadar(() => root.Mac.Degisim && root.Mac.faz == Faz.Ara && !root.Mac.DegisimGoster, 200);
                yield return Bekle(.3f); DegisimRapor(hud, "17_degisim_genis_once"); yield return KamCek("17_degisim_genis_once");
                yield return Kadar(() => root.Mac.DegisimGoster, 5); degTut = true;
                for (int i = 0; i < Kadraj.ACILAR.Length && i < ek.Length; i++)
                {
                    Kamera.AciAyarla(i); yield return Bekle(1.2f);
                    DegisimRapor(hud, "17_degisim_" + ek[i]); yield return KamCek("17_degisim_" + ek[i]);
                    Screen.SetResolution(375, 667, false); yield return Bekle(1.2f); DegisimRapor(hud, "17_degisim_" + ek[i] + "_se"); yield return KamCek("17_degisim_" + ek[i] + "_se");
                    Screen.SetResolution(430, 932, false); yield return Bekle(1.2f); DegisimRapor(hud, "17_degisim_" + ek[i] + "_promax"); yield return KamCek("17_degisim_" + ek[i] + "_promax");
                    Screen.SetResolution(390, 845, false); yield return Bekle(.6f);
                }
                degTut = false; yield return Kadar(() => root.Mac.faz != Faz.Ara, 10);
                Kamera.AciAyarla(a1); yield return Bekle(.4f);
            }
            // Önemli sayı (2026-12-17, yasin: "Break, set ve maç sayısında kısa ağır çekim ve yazı"): iki kamera açısı × üç ekran
            // (390x845, SE 375x667, Pro Max 430x932). Servis hazırken skor karşılayanın break puanına getirilir (Skor.SayiVer; oyun
            // bitmez), sayı bot ve rakiple oynanır; break alınınca ağır çekim + bant başlığı karesi çekilir ve HUD çakışması ölçülür.
            // Kurtarılırsa (15-40, 30-40) yeniden denenir. Bir oyun bitince yeni maç (kariyer mini seti 2 oyunda biter): break set ya da maç puanına dönüşmesin.
            if (hd != null)
            {
                int a0k = Kamera.Aci; string[] aAd = { "genis", "yayin" }; int[] gen = { 390, 375, 430 }, boy = { 845, 667, 932 }; string[] bAd = { "", "_se", "_promax" };
                root.ZeminSec(1); yield return Bekle(.8f);
                for (int i = 0; i < Kadraj.ACILAR.Length && i < aAd.Length; i++)
                    for (int b = 0; b < 3; b++)
                    {
                        Kamera.AciAyarla(i); Screen.SetResolution(gen[b], boy[b], false); yield return Bekle(1f);
                        string ad = "17_kritik_" + aAd[i] + bAd[b]; bool oldu = false, onceCekildi = false;
                        for (int deneme = 0; deneme < 6 && !oldu; deneme++)
                        {
                            yield return Kadar(() => root.Mac.faz == Faz.Servis && root.Mac.ServisHazir, 40);
                            var sk = root.Mac.skor;
                            if (sk.MacBitti || sk.SetOyunu(0) + sk.SetOyunu(1) >= 1) { root.ZeminSec(1); yield return Bekle(.8f); yield return Kadar(() => root.Mac.faz == Faz.Servis && root.Mac.ServisHazir, 40); sk = root.Mac.skor; }
                            int rc = 1 - sk.ServisciTaraf;
                            for (int k = 0; k < 3 && !sk.TieBreakMi && (sk.OyunNoktaMaske & (1 << rc)) == 0; k++) sk.SayiVer(rc);
                            if (!onceCekildi) { onceCekildi = true; yield return Bekle(.4f); rap.AppendLine("kritik_once " + ad + ": " + hd.Cakisma()); yield return KamCek(ad + "_once"); }
                            int sayi0 = sayi;
                            yield return Kadar(() => sayi > sayi0, 90);
                            if (!root.Mac.SonKritikAlindi) { rap.AppendLine("kritik " + ad + " deneme " + deneme + ": kurtarıldı (" + root.Mac.SonKritik + ")"); continue; }
                            yield return Kadar(() => root.Mac.zamanK <= Match.AGIR_TABAN + .05f || root.Mac.AgirKalan <= 0f, 3);
                            oldu = true;
                            rap.AppendLine("kritik " + ad + ": " + root.Mac.SonKritik + " zamanK " + root.Mac.zamanK.ToString("0.00") + " bant_t " + hd.BantT.ToString("0.00") + " baslik " + hd.BantKritik + " " + hd.Cakisma());
                            yield return KamCek(ad);
                            var hs2 = FindFirstObjectByType<His>();   // çizgi yazısı bantla aynı anda (2026-12-18): bandın altında olmalı
                            if (hs2 != null && hd.BantT >= 0f && hd.BantT < Hud.BANT_KAL) { hs2.CizgiEtiketDene(23); yield return Bekle(.15f); rap.AppendLine("kritik_etiket " + ad + ": bant_t " + hd.BantT.ToString("0.00") + " " + hd.Cakisma()); yield return KamCek(ad + "_etiket"); }
                            else rap.AppendLine("kritik_etiket " + ad + ": atlandı bant_t " + hd.BantT.ToString("0.00"));
                            yield return Kadar(() => hd.BantT > Hud.BANT_KAL + .2f || hd.BantT < 0f, 3); rap.AppendLine("kritik_sonra " + ad + ": bant_t " + hd.BantT.ToString("0.00") + " zamanK " + root.Mac.zamanK.ToString("0.00") + " " + hd.Cakisma());
                            if (b == 0) yield return KamCek(ad + "_sonra");
                        }
                        if (!oldu) rap.AppendLine("kritik " + ad + ": alınmadı (6 deneme)");
                        File.WriteAllText(Path.Combine(dir, "rapor.txt"), rap.ToString());   // ara kayıt: tur süre sınırına takılsa da ölçüm kalır
                    }
                Kamera.AciAyarla(a0k); Screen.SetResolution(390, 845, false); yield return Bekle(.6f);
            }
            root.ZeminSec(1); yield return Bekle(.8f); yield return YolMacKareleri();   // 2026-12-22: Tur şampiyonu takımı maçta, iki kamera
            yield return KlipTur();
            yield return IstatTur();   // 2026-12-20 maç sonu istatistiği
            var M = root.Mac;
            rap.AppendLine("vurus ben " + vurusBen + " rakip " + vurusRakip + " sayi " + sayi + " oyun " + M.skor.SetOyunu(0) + "-" + M.skor.SetOyunu(1) + " mac_saati " + M.t.ToString("0.0"));
            rap.AppendLine("ekranda_tutma ralli_kare " + ralliKare + " disarida " + disKare + " (top " + disTop + ", ben " + disBen + ", rakip " + disRak + ") takip_yan_max " + takipYanMax.ToString("0.00") + " takip_fov_max " + takipFovMax.ToString("0.0"));
            float sure = Mathf.Max(.01f, hSure);
            rap.AppendLine("kamera_hareket ralli_sn " + sure.ToString("0.0") + " fov_hiz_ort " + (hFovTop / sure).ToString("0.00") + " deg/sn konum_hiz_ort " + (hKonTop / sure).ToString("0.000")
                + " m/sn yan_yon_degisimi " + (hYon / sure).ToString("0.00") + " /sn fov_aralik " + (hFovMax - hFovMin).ToString("0.0"));
            rap.AppendLine("ekran " + Screen.width + "x" + Screen.height + " dpi " + Screen.dpi + " guvenli " + Screen.safeArea);
            // Dil (2026-12-18): -tsdil en ile koşulan turda İngilizce karşılığı bulunmayan, ekrana gelmiş Türkçe metinler (0 olmalı).
            rap.AppendLine("dil " + Dil.Secili + " eksik_ceviri " + Dil.Eksik.Count); foreach (var e in Dil.Eksik) rap.AppendLine("  eksik: " + e.Replace("\n", " / "));
            File.WriteAllText(Path.Combine(dir, "rapor.txt"), rap.ToString());
            Debug.Log("EkranTuru bitti: " + kare + " kare");
            Application.Quit(0);
        }

        // Uzun ralli ölçümü (2026-12-17): yakınlaşma açıkken (RalliZoom > .05) ralli kareleri, ekran dışı kalanlar ve net FOV daralması
        // (yakınlaşma eksi taşma korumasının geri açtığı; korumanın yakınlaşmayı ne kadar yediğini gösterir).
        int zKare, zDis, zDisTop, zDisBen, zDisRak; float zNet;
        // Kariyer maçları tie-break oldu (#46): kısayolla uzatılan rallilerle 7 sayılık maç tur bitmeden biter ve bekleyişler zaman
        // aşımına düşer (r113: tur 900 sn sınırında kesildi). Maç bitmişse aynı kortta yeni maç (yalnız tur).
        IEnumerator MacCanli()
        {
            if (root.Mac.faz != Faz.Bitti) yield break;
            root.MacaGir(); if (root.Mac.faz == Faz.Bitti) root.ZeminSec(1);
            yield return Bekle(1.2f);
            rap.AppendLine("tur: maç bitti, yeni maç kuruldu (uzun ralli kareleri)");
        }

        IEnumerator UzunRalliCek(string ad, bool once)
        {
            for (int d = 0; d < 6; d++)
            {
                yield return MacCanli();
                yield return Kadar(() => root.Mac.faz == Faz.Ralli && root.Mac.ralli >= 1 && root.Mac.ralli < 4, 40);
                if (root.Mac.faz != Faz.Ralli) continue;
                if (once) { yield return Kadar(() => root.Mac.faz != Faz.Ralli || (root.Mac.sonVuran == 1 && root.Mac.BenKalan < .25f), 10); if (root.Mac.faz != Faz.Ralli) continue; yield return KamCek(ad + "_once"); once = false; }
                if (root.Mac.faz != Faz.Ralli) continue;
                if (root.Mac.ralli < Match.UZUN_RALLI) root.Mac.ralli = Match.UZUN_RALLI;   // yalnız tur kısayolu
                yield return Kadar(() => root.Mac.faz != Faz.Ralli || (root.Kam.RalliZoom > .85f && root.Mac.sonVuran == 1 && root.Mac.BenKalan < .25f), 20);
                if (root.Mac.faz != Faz.Ralli) continue;
                rap.AppendLine("uzun " + ad + ": ralli " + root.Mac.ralli + " zoom " + root.Kam.RalliZoom.ToString("0.00") + " zoom_fov " + root.Kam.RalliZoomFov.ToString("0.0") + " takip_fov " + root.Kam.TakipFov.ToString("0.0")
                    + " kamera_fov " + root.Cam.fieldOfView.ToString("0.0") + " ugultu " + root.HisG.Ugultu.ToString("0.00"));
                yield return KamCek(ad);
                yield break;
            }
            rap.AppendLine("uzun " + ad + ": kare çekilemedi (6 deneme)");
        }
        IEnumerator UzunBantCek(string kare)
        {
            for (int d = 0; d < 12; d++)
            {
                yield return MacCanli();
                yield return Kadar(() => root.Mac.faz == Faz.Ralli && root.Mac.ralli >= 1, 40);
                if (root.Mac.faz != Faz.Ralli) continue;
                if (root.Mac.ralli < Match.UZUN_RALLI) root.Mac.ralli = Match.UZUN_RALLI;
                // Tur kısayolu: açı karelerinde kazanılan uzun ralliler tavanı (UZUN_RALLI_ODUL_MAX) doldurmuş olabilir; ödül satırı
                // görünsün diye sayaç sıfırlanır (GameRoot tavana ulaştığı için bu maçta yeniden Top yazmaz).
                if (root.Mac.uzunRalliKazanilan[0] >= Ilerleme.UZUN_RALLI_ODUL_MAX) root.Mac.uzunRalliKazanilan[0] = 0;
                int k0 = root.Mac.uzunRalliKazanilan[0];
                yield return Kadar(() => root.Mac.faz != Faz.Ralli, 40);
                if (root.Mac.uzunRalliKazanilan[0] == k0) continue;   // rakip kazandı: bir sonraki ralli
                // Çizgi kararı yazısı (2026-12-18, "Yazıyı bandın altına indir"): yakın aut sayısında bantla aynı anda açılır; tur gerçek
                // yazıyı bant girerken gösterir ve bandın tam açık karesinde etiket kutusunu banda ve göstergelere karşı ölçer.
                yield return Kadar(() => root.HudG.BantT >= .05f, 3);
                if (root.HudG.BantT < 0f) { rap.AppendLine("uzun_bant " + kare + ": bant açılmadı (maç sayısıydı), sonraki ralli"); continue; }   // r121: 390'da sayı maçı bitirdi, bant yok
                root.HisG.CizgiEtiketDene(23);
                yield return Kadar(() => root.HudG.BantT >= .45f || root.HudG.BantT < 0f, 3);
                var eA = root.HisG.EtiketAlan; float bAlt = root.HudG.BantAlan.yMax, eUst = eA.height > 0f ? eA.yMin : float.NaN;
                string eK = eA.height <= 0f ? "etiket kapalı" : (eA.Overlaps(root.HudG.BantAlan) ? "bant" : "") + (root.HudG.Kesisenler(eA) == "yok" ? "" : " " + root.HudG.Kesisenler(eA));
                rap.AppendLine("uzun_bant " + kare + ": odul_satiri " + root.HudG.BantOdulAcik + " uzun_kazanilan " + root.Mac.uzunRalliKazanilan[0] + " kesisme " + root.HudG.BantCakisma()
                    + " bant_alt " + bAlt.ToString("0") + " cizgi_etiket_ust " + eUst.ToString("0") + " aralik " + (eUst - bAlt).ToString("0")
                    + " etiket_kesisme " + (eK.Trim().Length > 0 ? eK.Trim() : "yok") + " ugultu " + root.HisG.Ugultu.ToString("0.00") + " top_bakiye " + Kayit.I.top);
                yield return Cek(kare);
                yield break;
            }
            rap.AppendLine("uzun_bant " + kare + ": kare çekilemedi (12 deneme)");
        }

        // Sayı klibi (2026-12-19, Core/SayiKlibi.cs): kısayolsuz yeni bir maçta (kaydı kareyle aynı tekrar oynasın diye maç alanına
        // dokunulmaz) iki sayı oynanır, en iyisi tekrar edilir. Yayın açısında 390 pt'de tekrar sonuna kadar oynar: video kareleri
        // 54_klip_video_00/15/45 (videoya giren görüntü: yön, katman, kadraj) ve rapor satırı (kare sayısı, boyut, süre). Sonra Geniş
        // ve Yayın, SE ve Pro Max'te tekrar ortası kareleri ve katman ölçümü. Son olarak düğmeli maç sonu paneli (390 ve SE).
        IEnumerator KlipTur()
        {
            int a0 = Kamera.Aci; degTut = false;
            Screen.SetResolution(390, 845, false); root.ZeminSec(0); yield return Bekle(1f);
            yield return Kadar(() => root.Mac.Kaydi != null && root.Mac.Kaydi.sayilar.Count >= 2, 120);
            var K = root.Mac.Kaydi; if (K == null || K.sayilar.Count == 0) { rap.AppendLine("klip: sayı yok"); yield break; }
            int en = K.EnIyi(); var sb = K.sayilar[en];
            rap.AppendLine("klip: " + K.sayilar.Count + " sayı, en iyi #" + en + " " + sb.neden + " \"" + Menu.KlipAd(sb) + "\" ralli " + sb.ralli + " süre " + sb.Sure.ToString("0.0") + " sn, kayıt " + K.KareSayisi + " kare");
            string[] aAd = { "genis", "yayin" }; int[] gen = { 390, 375, 430 }, boy = { 845, 667, 932 }; string[] bAd = { "", "_se", "_promax" };
            Kamera.AciAyarla(1); yield return Bekle(.6f);
            KlipKayit.PngKlasor = dir; root.KlipBasla(en); float t0 = Time.realtimeSinceStartup;
            yield return Bekle(1.2f); rap.AppendLine("klip_katman yayin: " + KlipRapor()); yield return KamCek("54_klip_yayin");
            yield return Kadar(() => !root.KlipAcik, sb.Sure * 3f + 20f); KlipKayit.PngKlasor = null;
            var kk = root.Klip;
            rap.AppendLine("klip_video: " + kk.W + "x" + kk.H + " alinan_kare " + kk.Alinan + " beklenen ~" + Mathf.RoundToInt(sb.Sure * KlipKayit.FPS) + " cevir " + kk.Cevir + " async " + SystemInfo.supportsAsyncGPUReadback
                + " oynatma " + (Time.realtimeSinceStartup - t0).ToString("0.0") + " sn (klip " + sb.Sure.ToString("0.0") + " sn) acik " + root.KlipAcik);
            for (int i = 0; i < aAd.Length; i++)
                for (int b = 0; b < 3; b++)
                {
                    if (i == 1 && b == 0) continue;   // yukarıda çekildi
                    Kamera.AciAyarla(i); Screen.SetResolution(gen[b], boy[b], false); yield return Bekle(1f);
                    root.KlipBasla(en); yield return Bekle(1.2f);
                    string ad = "54_klip_" + aAd[i] + bAd[b]; rap.AppendLine("klip_katman " + aAd[i] + bAd[b] + ": " + KlipRapor()); yield return KamCek(ad);
                    root.KlipIptalTur(); yield return null;
                }
            Kamera.AciAyarla(a0);
            root.KlipSecTur();
            for (int b = 0; b < 2; b++)
            {
                Screen.SetResolution(gen[b], boy[b], false); yield return Bekle(1f);
                var od = Kayit.I.Hesapla(true, 24, 1, 6, 9, 20261219); root.HudG.Goster(false); root.Men.OdulGoster(od, "2 – 1"); yield return Bekle(.6f);   // gerçek akıştaki gibi HUD gizli
                yield return Cek("44e_mac_sonu_klip" + bAd[b]); root.Men.Kapat(); root.HudG.Goster(true);
            }
            Screen.SetResolution(390, 845, false); yield return Bekle(.6f);
        }

        // Maç sonu istatistiği (2026-12-20, Game/Menu.Istatistik.cs; yasin kuralı: görseli Geniş ve Yayın kamerasında ve farklı ekran
        // boylarında ölç). Önce az önce oynanan maçın gerçek sayıları (390, Yayın), sonra dolu bir maç örneği: iki açı × 390, SE, 320,
        // Pro Max; her boyda maç sonu paneli (istatistik satırı), istatistik paneli ve panelin en altı. Her karede kesişen kardeş ve
        // taşan yazı sayısı (TurCakisma) ve satırın kaydırmadan görünüp görünmediği (TurOdulOlcum) rapor.txt'ye.
        IEnumerator IstatTur()
        {
            int a0 = Kamera.Aci; var od = Kayit.I.Hesapla(true, 24, 1, 6, 9, 20261220);
            Screen.SetResolution(390, 845, false); Kamera.AciAyarla(1); yield return Bekle(1f);
            root.HudG.Goster(false); root.Men.istat = MacIstat.Al(root.Mac); root.Men.OdulGoster(od, "2 – 1"); yield return Bekle(.5f);
            root.Men.Ac(Menu.Ekran.Istatistik); yield return Bekle(.5f); yield return KamCek("56_istat_gercek_yayin");
            rap.AppendLine("istat_gercek ilk servis %" + root.Men.istat.IlkYuzde(0) + " vuruş " + root.Men.istat.VurusToplam + " hata " + root.Men.istat.HataToplam + " cakisma " + root.Men.TurCakisma());
            var o = new MacIstat();
            o.ilkAtilan[0] = 21; o.ilkIceri[0] = 14; o.ilkAtilan[1] = 19; o.ilkIceri[1] = 11; o.ace[0] = 2; o.ace[1] = 1; o.ciftHata[0] = 1; o.ciftHata[1] = 2;
            o.kazanan[0] = 6; o.kazanan[1] = 4; o.hata[0] = 7; o.hata[1] = 9; o.sayi[0] = 20; o.sayi[1] = 16; o.enUzunRalli = 17;
            int[] dv = { 38, 29, 5, 2 }, dk = { 3, 1, 1, 1 }, dh = { 4, 3, 0, 0 }; for (int d = 0; d < Match.DARBE_N; d++) { o.darbe[d] = dv[d]; o.darbeKazanan[d] = dk[d]; o.darbeHata[d] = dh[d]; }
            o.hataFile = 3; o.hataAut = 4; o.neden[1] = 2; o.neden[2] = 2; o.neden[6] = 3;   // Geç, Uzandın, Zorlandın
            root.Men.istat = o;
            int[] gw = { 390, 375, 320, 440 }, gh = { 845, 667, 568, 956 }; string[] gs = { "", "_se", "_320", "_promax" }, aAd = { "genis", "yayin" };
            Hud.PtZorla = 1f;
            for (int i = 0; i < aAd.Length; i++)
                for (int b = 0; b < gw.Length; b++)
                {
                    Kamera.AciAyarla(i); Screen.SetResolution(gw[b], gh[b], false); yield return Bekle(1f);
                    string ek = "_" + aAd[i] + gs[b];
                    root.Men.OdulGoster(od, "2 – 1"); yield return Bekle(.5f); yield return KamCek("56a_mac_sonu_istat" + ek);
                    rap.AppendLine("istat_satir 56a" + ek + ": " + root.Men.TurOdulOlcum() + " cakisma " + root.Men.TurCakisma());
                    root.Men.Ac(Menu.Ekran.Istatistik); yield return Bekle(.5f); yield return Cek("56b_istat" + ek); rap.AppendLine("istat_cakisma 56b" + ek + " " + root.Men.TurCakisma());
                    root.Men.TurKaydirAlt(); yield return Bekle(.4f); yield return Cek("56c_istat_alt" + ek); rap.AppendLine("istat_cakisma 56c" + ek + " " + root.Men.TurCakisma());
                }
            // Boş maç: hiç hata yok, nedensiz hata (yazılar ve tire).
            var bos = new MacIstat(); bos.darbe[0] = 3; bos.sayi[0] = 4; root.Men.istat = bos; Screen.SetResolution(375, 667, false); yield return Bekle(1f);
            root.Men.OdulGoster(od, "1 – 0"); yield return Bekle(.3f); root.Men.Ac(Menu.Ekran.Istatistik); yield return Bekle(.5f); yield return Cek("56d_istat_bos_se"); rap.AppendLine("istat_cakisma 56d_bos " + root.Men.TurCakisma());
            bos.hataAut = 2; root.Men.Ac(Menu.Ekran.Istatistik); yield return Bekle(.5f); yield return Cek("56e_istat_nedensiz_se"); rap.AppendLine("istat_cakisma 56e_nedensiz " + root.Men.TurCakisma());
            Hud.PtZorla = 0f; root.Men.Kapat(); root.Men.istat = null; root.HudG.Goster(true); Kamera.AciAyarla(a0);
            Screen.SetResolution(390, 845, false); yield return Bekle(.6f);
        }

        string KlipRapor()
        {
            UnityEngine.UIElements.VisualElement k = root.KlipKok; if (k == null) return "katman yok";
            var u = UnityEngine.UIElements.UQueryExtensions.Q(k, "klip_ust"); var a = UnityEngine.UIElements.UQueryExtensions.Q(k, "klip_alt"); if (u == null || a == null) return "katman kapalı";
            Rect ru = u.worldBound, ra = a.worldBound, re = root.HisG.EtiketAlan;
            System.Func<Rect, string> R = r => r.x.ToString("0") + "," + r.y.ToString("0") + " " + r.width.ToString("0") + "x" + r.height.ToString("0");
            string kes = ru.Overlaps(ra) ? "ust-alt" : "";
            if (re.height > 0f && re.Overlaps(ru)) kes += " etiket-ust"; if (re.height > 0f && re.Overlaps(ra)) kes += " etiket-alt";
            return "ust " + R(ru) + " alt " + R(ra) + " etiket " + (re.height > 0f ? R(re) : "kapalı") + " panel " + R(k.worldBound) + " kesisme " + (kes.Length > 0 ? kes.Trim() : "yok");
        }
        bool degTut;
        void Update() { if (degTut && root != null && root.Mac != null && root.Mac.DegisimGoster && root.Mac.araT < 1.5f) root.Mac.araT = 1.5f; }
        void DegisimRapor(Hud h, string ad)
        {
            var M = root.Mac;
            rap.AppendLine("degisim " + ad + ": goster " + M.DegisimGoster + " no " + M.DegisimSayisi + " oyun " + M.skor.SetOyunu(0) + "-" + M.skor.SetOyunu(1) + " koc_veri " + M.KocVeri + " koc \"" + M.KocIpucu + "\" ekran " + Screen.width + "x" + Screen.height
                + " aci " + Kadraj.ACILAR[Kamera.Aci].ad + " hud " + (h != null ? h.CakismaRaporu() : "yok"));
        }
        int yakin = -1; Camera kam; Quaternion rot0; float fov0;
        // Ekranda tutma ölçümü (2026-12-13): ralli karelerinde top ya da bir oyuncu (ayak/baş) görüş alanı dışında mı.
        int ralliKare, disKare, disTop, disBen, disRak; float takipYanMax, takipFovMax;
        // Kamera hareketi ölçümü (2026-12-14, yasin: kameranın hareketlerini beğenmedi): ralli boyunca kameranın FOV ve konum
        // değişim hızı (gerçek saatle) ve yanal hareketin yön değiştirme sayısı (kıpırdama). Önceki / sonraki tur karşılaştırılır.
        float hSure, hFovTop, hKonTop, hYon, hFovMin = 999f, hFovMax = -999f, hSonFov, hSonX, hSonVx; Vector3 hSonP; bool hVar;
        bool Disari(Camera c, Vector3 p) { var v = c.WorldToViewportPoint(root.transform.TransformPoint(p)); return v.z > 0f && (v.x < 0f || v.x > 1f || v.y < 0f || v.y > 1f); }
        void LateUpdate()
        {
            if (root != null && yakin < 0 && root.Cam != null && root.Mac != null && root.Mac.faz == Faz.Ralli && root.Kam != null)
            {
                var M = root.Mac; var c = root.Cam; ralliKare++;
                bool dTop = Disari(c, Kit.W(M.gbx, M.gby, M.gbz)), dBen = Disari(c, Kit.W(M.me.gx, M.me.gy, 0f)) || Disari(c, Kit.W(M.me.gx, M.me.gy, 1.85f)), dRak = Disari(c, Kit.W(M.op.gx, M.op.gy, 0f)) || Disari(c, Kit.W(M.op.gx, M.op.gy, 1.85f));
                if (dTop || dBen || dRak) disKare++; if (dTop) disTop++; if (dBen) disBen++; if (dRak) disRak++;   // kim çıktı (2026-12-14)
                takipYanMax = Mathf.Max(takipYanMax, Mathf.Abs(root.Kam.TakipYan)); takipFovMax = Mathf.Max(takipFovMax, root.Kam.TakipFov);
                float dt = Time.unscaledDeltaTime; var cp = c.transform.localPosition; float f = c.fieldOfView;
                if (hVar && dt > 0f)
                {
                    hSure += dt; hFovTop += Mathf.Abs(f - hSonFov); hKonTop += (cp - hSonP).magnitude;
                    float vx = (cp.x - hSonX) / dt; if (Mathf.Abs(vx) > .05f) { if (hSonVx != 0f && Mathf.Sign(vx) != Mathf.Sign(hSonVx)) hYon++; hSonVx = vx; }
                }
                hFovMin = Mathf.Min(hFovMin, f); hFovMax = Mathf.Max(hFovMax, f); hSonFov = f; hSonP = cp; hSonX = cp.x; hVar = true;
                if (root.Kam.RalliZoom > .05f) { zKare++; if (dTop || dBen || dRak) zDis++; if (dTop) zDisTop++; if (dBen) zDisBen++; if (dRak) zDisRak++; zNet += Mathf.Max(0f, root.Kam.RalliZoomFov - root.Kam.TakipFov); }
            }
            else hVar = false;
            if (yakin < 0 || root == null) return;
            if (kam == null) { kam = FindFirstObjectByType<Camera>(); if (kam == null) return; rot0 = kam.transform.localRotation; fov0 = kam.fieldOfView; }
            if (yakin == 3) { var m3 = root.Mac.me; Vector3 p3 = Kit.W(m3.x, m3.y, 0f); kam.transform.position = p3 + new Vector3(-1.9f, 1.3f, 2.6f); kam.transform.LookAt(p3 + new Vector3(0f, .9f, 0f)); kam.fieldOfView = 40f; return; }   // servis rutini: sol önden (cep tarafı)
            if (yakin == 2) { kam.transform.position = Kit.W(Court.MID - 3.2f, Court.NET + 3.6f, 1.25f); kam.transform.LookAt(Kit.W(Court.MID - .6f, Court.NET, .55f)); kam.fieldOfView = 50f; return; }
            var a = yakin == 0 ? root.Mac.me : root.Mac.op; Vector3 p = Kit.W(a.x, a.y, 0f); float yon = yakin == 0 ? 1f : -1f;
            kam.transform.position = p + new Vector3(1.6f * yon, 1.5f, 3.4f * yon); kam.transform.LookAt(p + new Vector3(0f, 1f, 0f)); kam.fieldOfView = 40f;
        }

        // Servis rutini (2026-12-19, yasin "Önerilen paket", SporcuView.Rutin): benim sektirmem (elde, itiş, top yerde) Geniş ve
        // Yayın'da, yerde karesi SE ve Pro Max'te de; yakın planda itiş ve atış; rakibin sektirmesi oyun kamerasında ve yakında;
        // cepten ikinci top (ilk servis hatası arası) yakında ve oyun kamerasında. Sonunda içten geçme ölçümü rapor.txt'ye.
        SporcuView BenimSporcu(int t) { foreach (var s in FindObjectsByType<SporcuView>(FindObjectsSortMode.None)) if (s.Taraf == t) return s; return null; }
        IEnumerator RutinTur()
        {
            // 2026-12-19 r155: maç turun ortasında bitince bekleyişler zaman aşımına düştü ve tur 1500 sn'yi aştı. Şimdi yeni maçla
            // başlar (ilk servis benim), dar evre pencereleri genişledi (xvfb'de kare ~0,1 sn), hata zorlanır (geç ve sert servis),
            // her bekleyiş ≤ 60 sn. İngilizce turda atlanır (yazısız kareler, aynı görüntü).
            // 2026-12-23 (yasin: "top sektirirken elinde top kalıyor gibi görünüyor"): tek kareler yerine art arda kare dizileri
            // (Dizi: 30 kare/sn, oyun saati kareye kilitli, her karede topun ekrandaki yeri, avuca uzaklığı, görünür payı). Benim
            // sektirmem Yayın ve Geniş'te telefon boyunda (390x845) ve yakında; rakibin rutini yakında ve Yayın'da. Diziler
            // seq_<ad>/00001.jpg… ve olcum.csv; rapor.txt'de dizi başına özet satırı. Video yerelde ffmpeg ile birleşir.
            if (Dil.Secili == Lisan.Ingilizce) { rap.AppendLine("servis_rutini: İngilizce turda atlandı"); yield break; }
            root.ZeminSec(1); yield return Bekle(.8f);
            var ben = BenimSporcu(0); var rak = BenimSporcu(1);
            rap.AppendLine("servis_rutini sporcu ben " + (ben != null) + " rakip " + (rak != null) + " online " + root.Mac.o.online + " rakip " + root.Mac.stil.TamAd
                + " rutin " + RutinYaz(root.Mac.RakipRutin) + " ben_sektir " + root.Mac.BenSektir);
            if (ben == null || rak == null) yield break;
            int a0 = Kamera.Aci;
            servisBekle = true;
            yield return Kadar(() => root.Mac.faz == Faz.Servis && root.Mac.Servisci == 0 && root.Mac.ServisHazir && root.Mac.atisT < 0f, 60);
            // 1) Yayın (varsayılan) ve 2) Geniş: parmak beklenirken rutin biter, BEN_YENIDEN sn sonra iki kez yeniden sektirir; dizi
            // o iki sektirmenin başından (ilk rutinin sayısı sayıya göre 0–3, video için sabit iki sektirme).
            Kamera.AciAyarla(1); yield return Kadar(() => ben.SektirEvre == "tut", 8); yield return Kadar(() => ben.SektirK == 0 && ben.SektirEvre == "itis", 15); yield return Dizi("ben_yayin", ben, 60);
            Kamera.AciAyarla(0); yield return Kadar(() => ben.SektirEvre == "tut", 8); yield return Kadar(() => ben.SektirK == 0 && ben.SektirEvre == "itis", 15); yield return Dizi("ben_genis", ben, 60);
            // 3) Tek kareler: yerde anı Yayın'da, SE ve Pro Max'te
            Kamera.AciAyarla(1);
            string[] boy = { "", "_se", "_promax" }; int[,] wh = { { 390, 845 }, { 375, 667 }, { 430, 932 } };
            for (int i = 0; i < 3; i++)
            {
                Screen.SetResolution(wh[i, 0], wh[i, 1], false); yield return Bekle(.8f);
                yield return Kadar(() => ben.SektirEvre == "inis" && ben.SerbestU > .2f, 12); yield return KamCek("18b_rutin_yayin_inis" + boy[i]);
                yield return Kadar(() => ben.SektirEvre == "cikis" && ben.SerbestU < .6f, 3); yield return KamCek("18c_rutin_yayin_yerde" + boy[i]);
            }
            Screen.SetResolution(390, 845, false); yield return Bekle(.8f);
            // 4) yakın plan dizisi
            yakin = 3; yield return Bekle(.3f);   // r220: sağ önden (yakin 0) sektirme sütunu kadrajın sağ kenarında kalıyordu; sol önden
            yield return Kadar(() => ben.SektirEvre == "tut", 8); yield return Kadar(() => ben.SektirK == 0 && ben.SektirEvre == "itis", 15); yield return Dizi("ben_yakin", ben, 60);
            yakin = 0; yield return Bekle(.3f);
            yield return Kadar(() => ben.SektirEvre == "tut" && ben.SektirK < 0, 6);
            root.Mac.OnTouchDown(); yield return Kadar(() => root.Mac.atisT >= .08f, 2); yield return Cek("18f_rutin_yakin_atis_erken");
            yield return Kadar(() => root.Mac.atisT >= .4f, 2); yield return Cek("18g_rutin_yakin_atis_kupa");
            // cepten ikinci top: geç ve sert, geniş nişanlı servis (hata olasılığı yüksek); hata olana kadar en çok 6 deneme
            bool cepOldu = false;
            for (int d = 0; d < 6 && !cepOldu; d++)
            {
                yield return Kadar(() => root.Mac.faz == Faz.Servis && root.Mac.Servisci == 0 && root.Mac.ServisHazir, 30);
                if (root.Mac.faz != Faz.Servis || root.Mac.Servisci != 0) break;
                if (root.Mac.atisT < 0f) root.Mac.OnTouchDown();
                yield return Kadar(() => root.Mac.atisT >= .95f || root.Mac.atisT < 0f, 3);
                root.Mac.SwipeServe(new SwipeInput { dx = 150f, dy = -160, speed = 3f, dist = 220, ms = 60 });
                yield return Kadar(() => !float.IsNaN(root.Mac.CepT) || root.Mac.faz == Faz.Ara && float.IsNaN(root.Mac.CepT) && root.Mac.servisHata == 0, 8);
                if (float.IsNaN(root.Mac.CepT)) { yield return Kadar(() => root.Mac.faz == Faz.Servis, 30); continue; }
                cepOldu = true;
                yakin = 3;   // cep sol yanda: sol önden yakın plan (r183: sağ önden el gövdenin arkasında kalıyordu)
                yield return Kadar(() => root.Mac.CepT >= .22f, 2); rap.AppendLine("servis_rutini cep yolda CepT " + root.Mac.CepT.ToString("0.00") + " " + ben.CepIz); yield return Cek("18j0_rutin_cep_sol_yolda");
                yield return Kadar(() => root.Mac.CepT >= .40f, 2); rap.AppendLine("servis_rutini cep cepte CepT " + root.Mac.CepT.ToString("0.00") + " " + ben.CepIz); yield return Cek("18j_rutin_cep_sol_cepte");
                yield return Kadar(() => root.Mac.CepT >= .66f, 2); rap.AppendLine("servis_rutini cep onde CepT " + root.Mac.CepT.ToString("0.00") + " " + ben.CepIz); yield return Cek("18k_rutin_cep_sol_onde");
                yakin = 0;
                // ikinci servisin rutini (BenSektir 1) yakında
                yield return Kadar(() => root.Mac.faz == Faz.Servis && root.Mac.ServisHazir, 10);
                rap.AppendLine("servis_rutini ikinci servis ben_sektir " + root.Mac.BenSektir);
            }
            if (!cepOldu) rap.AppendLine("servis_rutini: 6 denemede servis hatası olmadı, cep karesi yok");
            yakin = -1; if (kam != null) { kam.transform.localRotation = rot0; kam.fieldOfView = fov0; } yield return null;
            servisBekle = false; Kamera.AciAyarla(1); yield return Bekle(.3f);
            // rakibin rutini: önce yakın, sonraki serviste oyun kamerası (Yayın); maç biterse yeni maç. Rutinin başını yakalamak için
            // rakip servis kesmesini bekler (RakipRutinT küçükken), dizi rutin süresi + 0,4 sn.
            for (int k = 0; k < 2; k++)
            {
                if (root.Mac.skor.MacBitti || root.Mac.faz == Faz.Bitti) { root.ZeminSec(1); yield return Bekle(.8f); }
                if (k == 0) yakin = 1;
                // r207, r216: benim servis oyunum yazılım GL'de 150 sn'ye sığmadı; sayıları bana verip rakibin servisine geç (TurSayi)
                for (int g = 0; g < 8 && root.Mac.Servisci == 0 && root.Mac.faz != Faz.Bitti; g++)
                {
                    yield return Kadar(() => root.Mac.faz == Faz.Servis && root.Mac.ServisHazir, 20);
                    if (root.Mac.Servisci != 0) break;
                    int kes0 = root.Mac.Kesme; root.Mac.TurSayi(0); yield return Kadar(() => root.Mac.Kesme != kes0 || root.Mac.faz == Faz.Bitti, 20);
                }
                if (root.Mac.skor.MacBitti || root.Mac.faz == Faz.Bitti) { rap.AppendLine("servis_rutini: maç bitti, rakip servisi yok"); break; }
                yield return Kadar(() => !float.IsNaN(root.Mac.RakipRutinT) && root.Mac.RakipRutinT < .25f && root.Mac.RutinSayi(1) > 0, 90);
                if (!float.IsNaN(root.Mac.RakipRutinT))
                {
                    int nk = Mathf.CeilToInt((root.Mac.RakipRutinSure - root.Mac.RakipRutinT + .4f) * Dizi_FPS);
                    rap.AppendLine("servis_rutini rakip " + root.Mac.stil.TamAd + " ikinci " + root.Mac.IkinciServis + " sektirme " + root.Mac.RutinSayi(1) + " süre " + root.Mac.RakipRutinSure.ToString("0.00"));
                    yield return Dizi(k == 0 ? "rakip_yakin" : "rakip_yayin", rak, nk);
                }
                else rap.AppendLine("servis_rutini: rakip sektirmesi görülmedi (" + k + ")");
                yakin = -1; if (kam != null) { kam.transform.localRotation = rot0; kam.fieldOfView = fov0; } yield return null;
                yield return Kadar(() => root.Mac.faz != Faz.Servis, 5);
            }
            // Kadın oyuncu (2026-12-23, #68 ile; Core/Kisi.cs): aynı kemikler, daha kısa boy. Yayın ve sol önden yakın dizi, içten geçme
            // ölçümü aynı birikime girer. Sonra kişi geri alınır.
            var kisi0 = Kayit.kisi; var kk = Kisi.Ilk; kk.beden = Kisi.KADIN; kk.secildi = true; Kayit.kisi = kk; root.Giydir(Kayit.giyili);
            root.ZeminSec(1); yield return Bekle(.8f); servisBekle = true;
            var kadin = BenimSporcu(0);
            yield return Kadar(() => root.Mac.faz == Faz.Servis && root.Mac.Servisci == 0 && root.Mac.ServisHazir && root.Mac.atisT < 0f, 60);
            if (kadin != null)
            {
                Kamera.AciAyarla(1); yield return Kadar(() => kadin.SektirEvre == "tut", 8); yield return Kadar(() => kadin.SektirK == 0 && kadin.SektirEvre == "itis", 15); yield return Dizi("kadin_yayin", kadin, 60);
                yakin = 3; yield return Bekle(.3f); yield return Kadar(() => kadin.SektirEvre == "tut", 8); yield return Kadar(() => kadin.SektirK == 0 && kadin.SektirEvre == "itis", 15); yield return Dizi("kadin_yakin", kadin, 60);
                yakin = -1; if (kam != null) { kam.transform.localRotation = rot0; kam.fieldOfView = fov0; } yield return null;
            }
            else rap.AppendLine("servis_rutini: kadın oyuncu kurulamadı");
            servisBekle = false; Kayit.kisi = kisi0; root.Giydir(Kayit.giyili); yield return Bekle(.3f);
            Kamera.AciAyarla(a0); yield return Bekle(.3f);
            RutinRapor();
        }
        static string RutinYaz(Rutin r) { return "(" + r.sayi + "/" + r.sayi2 + " bel " + r.bel.ToString("0.00") + " bekle " + r.bekle.ToString("0.00") + " egil " + r.egil.ToString("0") + ")"; }

        // Art arda kare dizisi: Time.captureFramerate ile oyun saati kareye kilitli (yazılım GL yavaş da olsa video gerçek hızda).
        // Her kare JPG; olcum.csv: kare, evre, serbest evresi, topun ve avucun ekran yeri (px), aralarındaki uzaklık, topun ekrandaki
        // yarıçapı, top merkezinin çevresinde top renginde piksel payı (görünür mü, gövde ya da raket saklıyor mu; tahmini ölçü).
        const int Dizi_FPS = 30;
        IEnumerator Dizi(string ad, SporcuView sv, int n)
        {
            string d = Path.Combine(dir, "seq_" + ad); Directory.CreateDirectory(d);
            var csv = new StringBuilder("kare,evre,k,serbest_u,top_x,top_y,avuc_x,avuc_y,uzaklik_px,yaricap_px,gorunur\n");
            int serbestN = 0, gorN = 0, ayriN = 0; float uzMax = 0f, rMin = 999f;
            int fr0 = Time.captureFramerate; Time.captureFramerate = Dizi_FPS; bool sabit0 = Saat.Sabit; Saat.Sabit = true;   // görünüm saati de kareye kilitli (r216: unscaled dt ~0,05–0,16 sn)
            var cam = root.Cam != null ? root.Cam : FindFirstObjectByType<Camera>();
            for (int i = 0; i < n; i++)
            {
                yield return new WaitForEndOfFrame();
                var tex = new Texture2D(Screen.width, Screen.height, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, Screen.width, Screen.height), 0, 0); tex.Apply();
                File.WriteAllBytes(Path.Combine(d, (i + 1).ToString("00000") + ".jpg"), tex.EncodeToJPG(88));
                if (cam != null && sv.TopMod == 1)
                {
                    Vector3 tp = cam.WorldToScreenPoint(sv.TopPos), ap = cam.WorldToScreenPoint(sv.AvucPos);
                    float yr = (cam.WorldToScreenPoint(sv.TopPos + cam.transform.right * Ball.R * BallView.GORSEL_K * SporcuView.EL_OLCEK) - tp).magnitude;
                    float uz = new Vector2(tp.x - ap.x, tp.y - ap.y).magnitude, gor = TopGorunur(tex, tp, yr);
                    bool serbest = !float.IsNaN(sv.SerbestU);
                    if (serbest) { serbestN++; if (gor >= .3f) gorN++; if (uz > yr * 2f) ayriN++; uzMax = Mathf.Max(uzMax, uz); }
                    rMin = Mathf.Min(rMin, yr);
                    csv.Append(i + 1).Append(',').Append(sv.SektirEvre).Append(',').Append(sv.SektirK).Append(',').Append(float.IsNaN(sv.SerbestU) ? "" : sv.SerbestU.ToString("0.00")).Append(',')
                       .Append(tp.x.ToString("0")).Append(',').Append(tp.y.ToString("0")).Append(',').Append(ap.x.ToString("0")).Append(',').Append(ap.y.ToString("0")).Append(',')
                       .Append(uz.ToString("0.0")).Append(',').Append(yr.ToString("0.0")).Append(',').Append(gor.ToString("0.00")).Append('\n');
                }
                else csv.Append(i + 1).Append(",yok,,,,,,,,,\n");
                Destroy(tex);
            }
            Time.captureFramerate = fr0; Saat.Sabit = sabit0;
            File.WriteAllText(Path.Combine(d, "olcum.csv"), csv.ToString());
            rap.AppendLine("servis_rutini dizi " + ad + ": kare " + n + " ekran " + Screen.width + "x" + Screen.height + " aci " + Kadraj.ACILAR[Kamera.Aci].ad + ", serbest kare " + serbestN
                + " (" + (serbestN / (float)Dizi_FPS).ToString("0.00") + " sn), görünür " + gorN + ", elden ayrı (> 2 yarıçap) " + ayriN + ", en uzak " + uzMax.ToString("0") + " px, top yarıçapı ≥ " + (rMin < 999f ? rMin.ToString("0.0") : "-") + " px");
            kare++;
        }
        // Top merkezinin çevresinde (yarıçapın yarısı) top rengine (#d9f03a, ışıkla koyulaşır) yakın piksel payı.
        static float TopGorunur(Texture2D tex, Vector3 sp, float yr)
        {
            if (sp.z <= 0f) return 0f; int r = Mathf.Max(1, Mathf.RoundToInt(yr * .5f)), n = 0, m = 0;
            for (int dy = -r; dy <= r; dy++) for (int dx = -r; dx <= r; dx++)
            {
                int x = Mathf.RoundToInt(sp.x) + dx, y = Mathf.RoundToInt(sp.y) + dy; if (x < 0 || y < 0 || x >= tex.width || y >= tex.height) continue;
                var c = tex.GetPixel(x, y); n++;
                // r216: gölgedeki top koyu zeytin (g ~0,3) ve eşik kaçırıyordu; ton (sarı-yeşil) ve doygunlukla bakılır
                if (c.g > .18f && c.r >= .5f * c.g && c.r <= 1.2f * c.g && c.b < .55f * c.g) m++;
            }
            return n > 0 ? m / (float)n : 0f;
        }
        void RutinRapor()
        {
            rap.AppendLine("servis_rutini icten (cm, negatif = gövde kapsülünün içinde): sektirme el " + (SporcuView.SkEl * 100f).ToString("0.0") + " kol " + (SporcuView.SkKol * 100f).ToString("0.0") + " top " + (SporcuView.SkTop * 100f).ToString("0.0") + " (" + SporcuView.SkEn + ")"
                + "; cep el " + (SporcuView.CpEl * 100f).ToString("0.0") + " kol " + (SporcuView.CpKol * 100f).ToString("0.0") + " (" + SporcuView.CpEn + ")");
        }

        // Dükkan takımları ve desenli skinler (2026-12-22, Core/Katalog.cs, Game/Menu.Takim.cs). Kulüp takımının dördü, Boğaz takımının
        // beşi sende (ödül hazır), Boğaz açık; dört ekran boyunda çakışma raporu. Sonra Oyuncum'da desenli forma, şort ve raket.
        // Maç Boğaz takımıyla (lacivert-kırmızı çizgili forma) oynanır: her karede forma alanında kırmızı ve lacivert payı ölçülür.
        IEnumerator TakimKareleri()
        {
            Kayit.I.top = 5200; int[] kulup = { 31, 32, 33, 34 }, bogaz = { 46, 47, 48, 49, 50 };
            foreach (int i in kulup) Kayit.sahip[i] = true; foreach (int i in bogaz) Kayit.sahip[i] = true;
            rap.AppendLine("takim bogaz_hazir=" + Kayit.TakimHazir(3) + " kulup_hazir=" + Kayit.TakimHazir(0) + " katalog=" + Kayit.P.Length);
            Screen.SetResolution(390, 845, false); yield return Bekle(1f);
            root.Men.TurTakim(3); yield return Bekle(.8f); yield return Cek("47g_dukkan_takim"); rap.AppendLine("takim_cakisma 47g " + root.Men.TurCakisma());
            root.Men.TurTakim(5); yield return Bekle(.8f); yield return Cek("47k_dukkan_takim_lav"); rap.AppendLine("takim_cakisma 47k " + root.Men.TurCakisma());
            Hud.PtZorla = 1f;
            Screen.SetResolution(375, 667, false); yield return Bekle(1f); root.Men.TurTakim(3); yield return Bekle(.8f); yield return Cek("47h_dukkan_takim_se"); rap.AppendLine("takim_cakisma 47h " + root.Men.TurCakisma());
            Screen.SetResolution(320, 568, false); yield return Bekle(1f); root.Men.TurTakim(3); yield return Bekle(.8f); yield return Cek("47i_dukkan_takim_320"); rap.AppendLine("takim_cakisma 47i " + root.Men.TurCakisma());
            Screen.SetResolution(440, 956, false); yield return Bekle(1f); root.Men.TurTakim(0); yield return Bekle(.8f); yield return Cek("47j_dukkan_takim_promax"); rap.AppendLine("takim_cakisma 47j " + root.Men.TurCakisma());
            Hud.PtZorla = 0f; Screen.SetResolution(390, 845, false); yield return Bekle(1f);
            root.Men.TurAc(false, 0, 46); yield return Bekle(.6f); yield return Cek("41c_oyuncum_desen");
            root.Men.TurAc(false, 0, 56); yield return Bekle(.5f); yield return Cek("41d_oyuncum_lav");
            root.Men.TurAc(false, 1, 52); yield return Bekle(.5f); yield return Cek("42f_oyuncum_sort_retro");
            root.Men.TurAc(false, 2, 58); yield return Bekle(.5f); yield return Cek("42e_oyuncum_raket_lav");
            Kayit.giyili[(int)Kategori.Forma] = 46; Kayit.giyili[(int)Kategori.Sort] = 47; Kayit.giyili[(int)Kategori.Raket] = 48; Kayit.giyili[(int)Kategori.Ayakkabi] = 49; Kayit.giyili[(int)Kategori.Bant] = 50;
            root.Men.Ac(Menu.Ekran.Ana); root.Giydir(Kayit.giyili); yield return Bekle(.6f); desenOlc = true; yield return Cek("40h_ana_bogaz");
            foreach (var r in root.Ben.GetComponentsInChildren<Renderer>(true)) if (r.name.EndsWith("__forma") || r.name.EndsWith("__sort"))
                rap.AppendLine("desen_ag " + r.name + " malzeme " + r.sharedMaterials.Length + " doku " + (r.sharedMaterial != null && r.sharedMaterial.mainTexture != null ? r.sharedMaterial.mainTexture.name : "yok") + " · baskılı yüzey " + SporcuView.SkinSay);   // 2026-12-26: Boğaz artık baskılı (bogaz_forma)
        }

        // Desen ölçümü (2026-12-22): formanın ekran dikdörtgeninde Boğaz kırmızısı (#B3262E) ve lacivertine (#14213D) yakın piksel payı.
        // Desen görünüyorsa iki pay da belirgin (kırmızı ≥ %8); desen yoksa ya da uv bozuksa kırmızı ~0. Alan küçükse (uzak kamera) yazar.
        // 2026-12-26: baskıyla (Core/Skin.cs) Boğaz forması lacivert zeminde gün batımı ve köprü; kırmızı payı turuncu-pembe göğü, lacivert payı zemini ölçer.
        bool desenOlc;
        void DesenOlc(string ad, Texture2D tex)
        {
            var cam = root.Cam; if (cam == null || root.Ben == null) return; Renderer f = null;
            foreach (var r in root.Ben.GetComponentsInChildren<Renderer>(true)) if (r.name.EndsWith("__forma")) { f = r; break; }
            if (f == null) { rap.AppendLine("desen_olcum " + ad + ": forma yok"); return; }
            var b = f.bounds; float x0 = 1e9f, y0 = 1e9f, x1 = -1e9f, y1 = -1e9f; bool on = false;
            for (int k = 0; k < 8; k++)
            {
                var c = b.center + Vector3.Scale(b.extents, new Vector3((k & 1) == 0 ? -1 : 1, (k & 2) == 0 ? -1 : 1, (k & 4) == 0 ? -1 : 1));
                var sp = cam.WorldToScreenPoint(c); if (sp.z <= 0f) continue; on = true;
                x0 = Mathf.Min(x0, sp.x); x1 = Mathf.Max(x1, sp.x); y0 = Mathf.Min(y0, sp.y); y1 = Mathf.Max(y1, sp.y);
            }
            int ax = Mathf.Clamp((int)x0, 0, tex.width - 1), bx = Mathf.Clamp((int)x1, 0, tex.width - 1), ay = Mathf.Clamp((int)y0, 0, tex.height - 1), by = Mathf.Clamp((int)y1, 0, tex.height - 1);
            if (!on || bx <= ax || by <= ay) { rap.AppendLine("desen_olcum " + ad + ": ekranda değil"); return; }
            Color kr = Kit.Hex("#B3262E"), la = Kit.Hex("#14213D"); int n = 0, nk = 0, nl = 0;
            for (int y = ay; y <= by; y++) for (int x = ax; x <= bx; x++)
            {
                var p = tex.GetPixel(x, y); n++;
                // Işık tonu değiştirir: renk yönüne bakılır (kırmızı baskın, lacivert koyu ve mavi baskın).
                if (p.r > .18f && p.r > p.g * 1.6f && p.r > p.b * 1.3f) nk++;   // r181: uzakta kırmızı koyulaşıyor (~#7A2030), eşik gevşedi
                else if (p.b > p.r * 1.2f && p.b > p.g * 1.05f && p.r + p.g + p.b < 1.1f) nl++;
            }
            // Toprak kortta zemin de kırmızı: o karelerde kırmızı payı desen ölçmez (satırda "toprak" yazar).
            rap.AppendLine("desen_olcum " + ad + (root.Mac != null && root.Mac.zemin == Surface.Toprak ? " (toprak)" : "") + ": forma alanı " + (bx - ax + 1) + "x" + (by - ay + 1) + " px, kırmızı %" + (100f * nk / n).ToString("0.0") + ", lacivert %" + (100f * nl / n).ToString("0.0")
                + " (ekran " + Screen.width + "x" + Screen.height + ", açı " + Kadraj.ACILAR[Kamera.Aci].ad + ")");
        }

        // Kamera karesi: önce durum satırı (kare çekilmeden önceki değer), sonra PNG.
        IEnumerator KamCek(string ad)
        {
            var k = root.Kam;
            rap.AppendLine("kamera " + ad + ": durum " + k.Durum + " yan " + k.Yan.ToString("0.000") + " ileri " + k.Ileri.ToString("0.000")
                + " fov_darbe " + k.FovDarbe.ToString("0.00") + " olcek " + k.Olcek.ToString("0.000") + " azalt " + Kamera.HareketAzalt + " sabit " + Kamera.Sabit + " takip_fov " + k.TakipFov.ToString("0.0") + " ekran " + Screen.width + "x" + Screen.height
                + " aci " + Kadraj.ACILAR[Kamera.Aci].ad + " egim " + Kadraj.Egim.ToString("0") + " taban_fov " + Kadraj.Fov.ToString("0"));
            yield return Cek(ad);
        }

        IEnumerator Bekle(float sn) { float t = Time.realtimeSinceStartup; while (Time.realtimeSinceStartup - t < sn) yield return null; }
        IEnumerator Kadar(System.Func<bool> kosul, float sinir)
        {
            float t = Time.realtimeSinceStartup;
            while (!kosul()) { if (Time.realtimeSinceStartup - t > sinir) { rap.AppendLine("zaman aşımı (" + sinir + " sn) kare " + (kare + 1) + " öncesi"); break; } yield return null; }
        }
        IEnumerator Cek(string ad)
        {
            yield return new WaitForEndOfFrame();
            var tex = new Texture2D(Screen.width, Screen.height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, Screen.width, Screen.height), 0, 0); tex.Apply();
            File.WriteAllBytes(Path.Combine(dir, ad + ".png"), tex.EncodeToPNG()); if (desenOlc) DesenOlc(ad, tex); Destroy(tex); kare++;
            Debug.Log("EkranTuru kare " + ad);
        }
    }
}
