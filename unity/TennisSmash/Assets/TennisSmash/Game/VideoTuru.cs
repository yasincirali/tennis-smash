// Tanıtım videosu çekimi (2026-12-18, yasin: "videoları çekmek istiyorum ama benim kendi zamanım yok ... kendi videoyu
// kendisinin almasını sağlayabilir miyiz?"). EkranTuru'nun yöntemi: CI sahneyi Linux oyuncusu olarak derler, xvfb + yazılım GL
// altında `-tsvideo <klasör>` ile koşar. Bu sınıf maçı ve antrenmanı bir bota oynatır, çekim listesindeki (video/kayit-listesi.md,
// K01–K14) anları sahne sahne kaydeder: her sahne <klasör>/<sahne>/00001.jpg… (30 kare/sn, Time.captureFramerate ile oyun saati
// kareye kilitli; yazılım GL ne kadar yavaş olursa olsun video gerçek hızda akar). Oyun sesi: His.Cal her çalınan klibi bildirir,
// klip bir kez WAV olarak yazılır, ses.csv'ye (sahne, kare, klip, ses, perde) satır düşer; ses kurguda ffmpeg/numpy ile karılır.
// Olaylar (vuruş türü, mükemmel, süper, sayı …) her sahnenin olay.csv'sine kare numarasıyla yazılır: kurgu doğru anı buradan keser.
// Yalnız `-tsvideo` argümanıyla açılır; mağaza derlemesinde hiç çalışmaz. Kalıcı kayda dokunmaz (Kayit.gecici).
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using TennisSmash.Core;
using UnityEngine;

namespace TennisSmash.Game
{
    [DefaultExecutionOrder(1000)]
    public class VideoTuru : MonoBehaviour
    {
        public static int FPS = 30;
        // -tsboyut 1080x1920 (9:16, sosyal ve fragman) ya da 886x1920 (App Store önizleme boyutu). Bulut render'ı iPhone kaydı değildir.
        static int W = 1080, H = 1920;
        // -tspt <genişlik pt> (2026-12-19, mağaza görselleri): arayüz ölçeği gerçek cihazın nokta genişliğine göre. 1320x2868 için 440
        // (iPhone 16 Pro Max, 3x), 2064x2752 için 1032 (iPad Pro 13", 2x). Verilmezse eski kural (393 ya da 375 pt).
        static float PT;
        static int KUCUK_W => W / 2; static int KUCUK_H => H / 2;          // kayıt dışı bekleme (maç sonunu beklerken): yazılım GL yükünü azaltır
        // -tssahne ses (2026-12-26, ses işi): kısa liste, sabit tohum; eski ve yeni sesle aynı sayılar çekilir. Oyunun gerçek karışımı
        // (AudioRenderer: kaynaklar, yön, döngüler, düzey) her sahnenin karisim.wav'ına yazılır; dengeyi ve kırpılmayı buradan ölçeriz.
        // -tssahne temas (2026-12-28, vuruş hissi): top makinesiyle her vuruş türü üç temas sınıfında (mükemmel, temiz, zayıf; forehand ve backhand),
        // 60 kare/sn, iki kamera. Kare başına ölçüm olcu.csv'de: topun ve raket kafasının yeri, donma, saat hızı. Eski ve yeni derleme aynı topları çeker.
        static bool TEMAS_TURU; static readonly float[] TEMAS_ERKEN = { .01f, .01f, .10f, .10f, .17f, .17f }; int temasN; bool topAtildi; Vurus temasTur; StreamWriter olcu; Transform kure;
        static bool SES_TURU; readonly List<float> karisim = new List<float>(1 << 20); bool karVar; int karKanal = 2;
        // -tssahne hareket (2026-12-28, hareket işi): aynı bot aynı tohumla oynar; oyun kamerası, arkadan ve yandan yakın takip. Önce/sonra videosu için iki dalda koşar.
        static bool HAREKET; int yakin;   // yakin: 0 oyun kamerası, 1 arkadan, 2 yandan
        string dir, sahne; bool yaz; int sahneKare; StreamWriter olay, ses; Texture2D tex;
        readonly HashSet<string> wavYazildi = new HashSet<string>(); readonly StringBuilder rap = new StringBuilder();
        GameRoot root; System.Random rng = new System.Random(11);
        bool servisBekle, uzunMod; int sira, sonVurusKare = -99;
        // Sahne başına bot vuruş planı: kurgu K03'te topspin, slice, drop'u art arda ister; sert ve lob arada çeşit verir.
        static readonly Vurus[] DIZI = { Vurus.Topspin, Vurus.Sert, Vurus.Slice, Vurus.Topspin, Vurus.Kisa, Vurus.Topspin, Vurus.Sert, Vurus.Lob, Vurus.Slice, Vurus.Topspin };
        Vurus[] dizi = DIZI;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            var a = System.Environment.GetCommandLineArgs(); string d = null;
            for (int i = 0; i < a.Length - 1; i++)
            {
                if (a[i] == "-tsvideo") d = a[i + 1];
                if (a[i] == "-tssahne") { SES_TURU = a[i + 1] == "ses"; TEMAS_TURU = a[i + 1] == "temas"; HAREKET = a[i + 1] == "hareket"; if (TEMAS_TURU || HAREKET) FPS = 60; }
                if (a[i] == "-tspt") { float pt; if (float.TryParse(a[i + 1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out pt) && pt > 100f) PT = pt; }
                if (a[i] == "-tsboyut") { var p = a[i + 1].Split('x'); int w, h; if (p.Length == 2 && int.TryParse(p[0], out w) && int.TryParse(p[1], out h)) { W = w; H = h; } }
            }
            if (d == null) return;
            var g = new GameObject("video_turu"); g.AddComponent<VideoTuru>().dir = d; DontDestroyOnLoad(g);
        }

        SwipeInput Kaydir(Vurus v)
        {
            float dx = (float)(90 + rng.NextDouble() * 110) * (sira % 2 == 0 ? 1f : -1f);
            switch (v)
            {
                case Vurus.Sert: return new SwipeInput { dx = dx, dy = -150, speed = 2.7f, dist = 210, ms = 78 };
                case Vurus.Slice: return new SwipeInput { dx = dx * .8f, dy = 130, speed = 1.2f, dist = 140, ms = 120 };
                case Vurus.Kisa: return new SwipeInput { dx = dx * .35f, dy = -40, speed = .5f, dist = 45, ms = 90 };
                case Vurus.Lob: return new SwipeInput { dx = dx * .3f, dy = -170, speed = .55f, dist = 175, ms = 320, bekle = 150 };
                default: return new SwipeInput { dx = dx, dy = -146, speed = 1.33f, dist = 200, ms = 150 };
            }
        }

        // Bot: EkranTuru ile aynı fikir; vuruş en iyi ana (Mükemmel penceresi) denk gelir, güç çubuğu dolunca sert vurur (süper).
        void Bot(Match M)
        {
            for (int i = 0; i < M.evN; i++)
            {
                var e = M.ev[i];
                if (olay != null && yaz) olay.WriteLine(sahneKare + "," + e.tip + "," + e.taraf + "," + e.vurus + "," + e.guc.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture));
            }
            if (TEMAS_TURU) { BotTemas(M); return; }
            if (HAREKET && M.faz == Faz.Servis && M.Servisci == 0 && M.ServisHazir && !servisBekle)
            {   // parmağın yaptığı gibi: dokun (atış), tepede kaydır
                if (M.atisT < 0f) M.OnTouchDown(); else if (M.atisT >= gecT[gecI % 3] - .008f && ++gecI > 0) M.SwipeShot(new SwipeInput { dx = (float)(rng.NextDouble() * 160 - 80), dy = -160, speed = 1.9f, dist = 186, ms = 120 });
            }
            else if (M.faz == Faz.Servis && M.Servisci == 0 && M.ServisHazir && !servisBekle)
                M.SwipeServe(new SwipeInput { dx = (float)(rng.NextDouble() * 160 - 80), dy = -160, speed = 1.6f + 1.0f * (float)rng.NextDouble(), dist = 186, ms = 120 });
            if (M.faz == Faz.Ralli && M.sonVuran != 0 && M.HitWindow() && Time.frameCount - sonVurusKare > 9)
            {
                float k = M.BenKalan;
                if (float.IsNaN(k) || k <= .02f)
                {
                    Vurus v = M.GucHazir && !uzunMod ? Vurus.Sert : dizi[sira++ % dizi.Length];   // uzun rallide güvenli topspin, sayı erken bitmesin
                    M.SwipeShot(Kaydir(v)); sonVurusKare = Time.frameCount;
                }
            }
        }

        void BotTemas(Match M)
        {
            float er = TEMAS_ERKEN[temasN % TEMAS_ERKEN.Length];
            if (M.AntServis)
            {   // atış, sonra tepeye göre: tam zamanında, biraz ve çok erken / geç
                if (M.faz != Faz.Servis || !M.ServisHazir) return; float sk = er < .05f ? 0f : er < .15f ? -.14f : -.27f;
                if (M.atisT < 0f) M.OnTouchDown(); else if (M.AtisKalan <= sk) { M.SwipeServe(new SwipeInput { dx = 20, dy = -160, speed = 2.2f, dist = 186, ms = 90 }); temasN++; }
                return;
            }
            if (M.sonVuran == 0 || M.faz != Faz.Ralli) { topAtildi = false; return; }
            float k = M.BenKalan; if (topAtildi || float.IsNaN(k) || k > er) return;
            topAtildi = true; temasN++; M.SwipeShot(Kaydir(temasTur));
        }
        IEnumerator TemasSahneleri()
        {
            PlayerPrefs.SetInt("ts_koc", int.MaxValue); kure = root.GetComponentInChildren<BallView>(true).transform.Find("kure"); root.ZeminSec(1); yield return Gec(.3f);
            for (int kam = 0; kam < 2; kam++)
            {
                Kamera.AciAyarla(kam == 0 ? Kadraj.VARSAYILAN_ACI : (Kadraj.VARSAYILAN_ACI + 1) % Kadraj.ACILAR.Length); root.KadrajYenile(); yield return null;
                Vurus[] tur = kam == 0 ? new[] { Vurus.Topspin, Vurus.Sert, Vurus.Slice, Vurus.Kisa, Vurus.Lob, Vurus.Vole, Vurus.Smac, Vurus.Servis } : new[] { Vurus.Topspin, Vurus.Sert };
                foreach (var v in tur)
                {
                    temasTur = v == Vurus.Vole ? Vurus.Topspin : v == Vurus.Smac ? Vurus.Sert : v; temasN = 0; topAtildi = false; rng = new System.Random(7);
                    root.AntrenmanBasla(new AntAyar { kip = AntKip.Makine, karisik = false, tip = v }); yield return null;
                    Basla("t" + kam + "_" + v.ToString().ToLowerInvariant()); olcu = new StreamWriter(Path.Combine(dir, sahne, "olcu.csv")); olcu.WriteLine("kare,topx,topy,topz,rakx,raky,rakz,ekranx,ekrany,donma,saat,vuran");
                    float sinir = Time.time + 26f; while (temasN < TEMAS_ERKEN.Length && Time.time < sinir) yield return null;
                    yield return Gec(1.2f); olcu.Close(); olcu = null; Bitir();
                }
            }
            rap.AppendLine("bitti temas"); ses.Close(); File.WriteAllText(Path.Combine(dir, "rapor.txt"), rap.ToString()); Application.Quit(0);
        }
        void OlcuYaz()
        {
            if (olcu == null || kure == null || root.Mac == null) return; var c = System.Globalization.CultureInfo.InvariantCulture; Vector3 t = kure.position, k = root.Ben.Sporcu != null ? root.Ben.Sporcu.RaketKafa : Vector3.zero, e = root.Cam.WorldToScreenPoint(t);
            olcu.WriteLine(string.Format(c, "{0},{1:0.000},{2:0.000},{3:0.000},{4:0.000},{5:0.000},{6:0.000},{7:0.0},{8:0.0},{9:0.000},{10:0.000},{11}", sahneKare + 1, t.x, t.y, t.z, k.x, k.y, k.z, e.x, e.y, root.Mac.Donma, root.Mac.zamanK, root.Mac.sonVuran));
        }

        void Awake()
        {
            QualitySettings.vSyncCount = 0; Application.targetFrameRate = -1;
            Time.captureFramerate = FPS;   // oyun saati kare başına 1/30 sn
            Saat.Sabit = true;             // görünüm ve maç saati de kareye kilitli (unscaledDeltaTime gerçek saatte kalıyor, r1)
        }

        IEnumerator Start()
        {
            Directory.CreateDirectory(dir); Directory.CreateDirectory(Path.Combine(dir, "ses"));
            ses = new StreamWriter(Path.Combine(dir, "ses.csv")); ses.WriteLine("sahne,kare,klip,ses,perde");
            His.SesKaydi = SesGeldi;
            Boyut(W, H); yield return null; yield return null;
            root = FindFirstObjectByType<GameRoot>();
            if (root == null) { File.WriteAllText(Path.Combine(dir, "rapor.txt"), "GameRoot yok\n"); Application.Quit(1); yield break; }
            GameRoot.Bot = Bot; StartCoroutine(Yakala());
            Kayit.gecici = true; Kayit.Yukle(); Kayit.I.xp = 9000; Kayit.I.top = 2400;
            for (int i = 0; i < Kayit.I.kademe.Length; i++) Kayit.I.kademe[i] = Ilerleme.KADEME_MAX;   // bot oyuncusu güçlü: maç sonunu kazanma şansı
            for (int i = 0; i < Kayit.P.Length; i++) if (Kayit.P[i].kat == Kategori.Forma) Kayit.sahip[i] = true;
            Kamera.AciAyarla(Kadraj.VARSAYILAN_ACI); Kamera.HareketAzaltAyarla(false);   // Yayın; kıvılcım açık
            Kayit.K.Yukle("1;0;0;0;0;0,0,0,0");
            karKanal = AudioSettings.speakerMode == AudioSpeakerMode.Mono ? 1 : 2; karVar = AudioRenderer.Start(); rap.AppendLine("karisim kaydi " + karVar + " kanal " + karKanal + " hz " + AudioSettings.outputSampleRate + " tampon " + AudioSettings.GetConfiguration().dspBufferSize);
            servisBekle = true; root.AcilisKapat(); yield return Gec(1.5f);
            if (SES_TURU) { yield return SesSahneleri(); yield break; }
            if (TEMAS_TURU) { yield return TemasSahneleri(); yield break; }
            if (HAREKET) { yield return HareketSahneleri(); yield break; }

            // K12 ana menü
            root.Men.Ac(Menu.Ekran.Ana); yield return Gec(.5f);
            yield return Cek("k12_menu", 4.5f);
            // K13 Oyuncum: forma değiştirme (her 1,1 sn başka forma)
            Basla("k13_oyuncum"); int f = 0;
            for (int i = 0; i < Kayit.P.Length && f < 6; i++) if (Kayit.P[i].kat == Kategori.Forma) { root.Men.TurAc(false, (int)Kategori.Forma, i); f++; yield return Gec(1.1f); }
            Bitir();
            // K10 Dünya turu, dört kupa kazanılmış raf (yalnız gösterim, gecici kayıt)
            Kayit.K.Yukle("1;3;0;4;3;1,1,1,1"); root.Men.Ac(Menu.Ekran.Kariyer); yield return Gec(.6f);
            yield return Cek("k10_dunya_turu", 5f);
            Kayit.K.Yukle("1;0;0;0;0;0,0,0,0"); root.KariyerSec(0); yield return Gec(.5f);

            // K14 Hedefli drill (top makinesi + altın hedef)
            dizi = new[] { Vurus.Topspin }; sira = 0;
            root.AntrenmanBasla(new AntAyar { kip = AntKip.Drill, karisik = false, tip = Vurus.Topspin }); yield return Gec(1.5f);
            yield return Cek("k14_drill", 12f);
            // K01 smaç (makine yüksek top atar, oyuncu filede)
            dizi = new[] { Vurus.Sert };
            root.AntrenmanBasla(new AntAyar { kip = AntKip.Makine, karisik = false, tip = Vurus.Smac }); yield return Gec(1.5f);
            yield return Cek("k01_smac", 16f);
            // K05 vole
            dizi = new[] { Vurus.Topspin, Vurus.Sert };
            root.AntrenmanBasla(new AntAyar { kip = AntKip.Makine, karisik = false, tip = Vurus.Vole }); yield return Gec(1.5f);
            yield return Cek("k05_vole", 10f);
            // K03/K04 serbest ralli: kesintisiz vuruş çeşidi, mükemmel serisi, güç çubuğu ve süper vuruş
            dizi = DIZI; sira = 0;
            root.AntrenmanBasla(new AntAyar { kip = AntKip.Serbest }); yield return Gec(1.5f);
            yield return Cek("k03_k04_serbest_ralli", 40f);

            // K07/K08/K09 üç kort, kariyer maçı (Yayın, gerçek skorlu); K02, K06 burada da çıkar
            root.Men.Ac(Menu.Ekran.Ana); yield return Gec(.3f);
            string[] zAd = { "k07_toprak", "k08_sert", "k09_cim" };
            for (int z = 0; z < 3; z++)
            {
                root.ZeminSec(z); yield return Gec(.3f);
                if (root.Men.Acik) root.MacaGir();
                servisBekle = false; yield return Gec(1f);
                yield return Cek(zAd[z] + "_mac", z == 0 ? 45f : 20f);
            }

            // Uzun ralli (#48): ralli 11 vuruşu geçince yakın kamera, tribün uğultusu ve +5 top. Kayıt ralli 6'da başlar, sayı bitince
            // 2,5 sn sürer; ralli 11'e varmadan biterse sahne silinip bir sonraki ralli beklenir.
            root.ZeminSec(0); yield return Gec(.3f); if (root.Men.Acik) root.MacaGir();
            yield return UzunRalli();

            // K11 maç sonu: toprakta yeni maç; benim maç sayım gelince kayıt başlar (maç sayısında ağır çekim #49 bu sahneye girer),
            // sayı kaybedilirse sahne silinip yeniden beklenir.
            root.ZeminSec(0); yield return Gec(.3f); if (root.Men.Acik) root.MacaGir();
            yield return MacSonu();

            rap.AppendLine("bitti: oyun_saati " + Time.time.ToString("0.0") + " kare " + Time.frameCount + " (oyun_saati/kare = " + (Time.time / Mathf.Max(1, Time.frameCount)).ToString("0.0000") + ", 0,0333 olmalı)");
            rap.AppendLine("saat_dt " + Saat.Dt.ToString("0.0000") + " (0,0333 olmalı: GameRoot maçı bununla yürütür), gerçek_dt " + Time.unscaledDeltaTime.ToString("0.0000"));
            ses.Close(); File.WriteAllText(Path.Combine(dir, "rapor.txt"), rap.ToString());
            Application.Quit(0);
        }

        IEnumerator HareketSahneleri()
        {
            dizi = new[] { Vurus.Topspin, Vurus.Slice, Vurus.Kisa, Vurus.Topspin, Vurus.Slice }; string[] ad = { "h1_yan", "h2_arka", "h3_yan" }; float[] sn = { 80f, 80f, 80f };
            for (int i = 0; i < 3; i++)
            {
                GameRoot.Tohum = i == 0 ? 3301 : 3307; rng = new System.Random(i == 0 ? 5 : 9); sira = 0; root.ZeminSec(1); yield return Gec(.3f); if (root.Men.Acik) root.MacaGir();
                servisBekle = false; yield return Gec(.5f); yakin = i == 0 ? 3 : i; gecI = 0; Yazilar(false); yield return Cek(ad[i], sn[i]); yakin = 0; Yazilar(true);
            }
            rap.AppendLine("bitti hareket"); ses.Close(); File.WriteAllText(Path.Combine(dir, "rapor.txt"), rap.ToString()); AudioRenderer.Stop(); Application.Quit(0);
        }
        static readonly float[] gecT = { .78f, .78f, .78f }; int gecI;   // geç servis çekimi
        void Yazilar(bool ac)
        {
            His.hareketAzalt = !ac;
            foreach (var d in FindObjectsByType<UnityEngine.UIElements.UIDocument>(FindObjectsSortMode.None)) if (d.rootVisualElement != null) d.rootVisualElement.style.opacity = ac ? 1f : 0f;
        }
        StreamWriter rak; Vector3 yakinYer; Camera yakinKam;
        void LateUpdate()
        {   // oyuncuyu yakından izler (oyun kamerasından sonra yazar); gövdenin sıçramasını kamera saklamasın diye yatayda yumuşak
            if (yakin == 0 || root == null || root.Mac == null) { yakinYer = Vector3.zero; if (rak != null) { rak.Close(); rak = null; } return; }
            if (yakinKam == null) yakinKam = root.Cam; if (yakinKam == null) return;
            if (rak == null) rak = new StreamWriter(Path.Combine(dir, "h" + (yakin == 3 ? 1 : yakin + 1) + "_rakip.csv")); if (kure == null) kure = root.GetComponentInChildren<BallView>(true).transform.Find("kure"); var rsv = root.Rakip != null ? root.Rakip.Sporcu : null; if (rsv != null && kure != null && root.Mac.op != null) rak.WriteLine(string.Format(System.Globalization.CultureInfo.InvariantCulture, "{0},{1},{2},{3},{4:0.000},{5:0.000}", sahneKare + 1, rsv.KaynakIz.Split('@')[0] + "/" + root.Mac.op.klip, root.Mac.sonVuran, rsv.TemasSay, rsv.TemasUzak, (rsv.RaketKafa - kure.position).magnitude)); rak.Flush();
            var a = root.Mac.op; Vector3 p = Kit.W(a.gx, a.gy, 0f); yakinYer = yakinYer == Vector3.zero || (yakinYer - p).magnitude > 4f ? p : Vector3.Lerp(yakinYer, p, 1f - Mathf.Exp(-Time.deltaTime / .15f));
            yakinKam.fieldOfView = 50f; yakinKam.transform.position = yakinYer + (yakin == 1 ? new Vector3(-1.1f, 2.0f, 4.8f) : new Vector3(-5.2f, 1.5f, .3f)); yakinKam.transform.LookAt(yakinYer + Vector3.up * 1.05f);
        }

        IEnumerator SesSahneleri()
        {
            dizi = DIZI; string[] ad = { "s1_sert", "s2_toprak", "s3_cim" }; int[] z = { 1, 0, 2 }; float[] sn = { 40f, 30f, 20f };
            for (int i = 0; i < 3; i++)
            {
                GameRoot.Tohum = 2026 + i; rng = new System.Random(11 + i); sira = 0; root.ZeminSec(z[i]); yield return Gec(.3f); if (root.Men.Acik) root.MacaGir();
                servisBekle = false; yield return Gec(.5f); yield return Cek(ad[i], sn[i]);
            }
            for (int t = 0; t < Kariyer.T.Length; t++)
            {
                if (Kariyer.T[t].sahne != Sahne.Salon && Kariyer.T[t].sahne != Sahne.Gece) continue;
                GameRoot.Tohum = 2040 + t; rng = new System.Random(20 + t); sira = 0; root.TurnuvaSahne(t); yield return Gec(.3f); if (root.Men.Acik) root.MacaGir(); yield return Gec(.5f);
                yield return Cek("s4_" + (Kariyer.T[t].sahne == Sahne.Salon ? "salon" : "gece"), 18f);
            }
            GameRoot.Tohum = 2050; rng = new System.Random(30); root.ZeminSec(0); yield return Gec(.3f); if (root.Men.Acik) root.MacaGir(); yield return UzunRalli();
            GameRoot.Tohum = 2060; rng = new System.Random(31); root.ZeminSec(1); yield return Gec(.3f); if (root.Men.Acik) root.MacaGir(); yield return MacSonu();
            rap.AppendLine("bitti ses"); ses.Close(); File.WriteAllText(Path.Combine(dir, "rapor.txt"), rap.ToString()); AudioRenderer.Stop(); Application.Quit(0);
        }

        // Karışım: her karede tam o karenin örnekleri (captureFramerate). Sahne dışındaki kareler de çekilir ki döngüler akmayı sürdürsün.
        void KarisimAl()
        {
            if (!karVar) return; int n = AudioRenderer.GetSampleCountForCaptureFrame() * karKanal; if (n <= 0) return;
            var b = new Unity.Collections.NativeArray<float>(n, Unity.Collections.Allocator.Temp); if (AudioRenderer.Render(b) && yaz) for (int i = 0; i < n; i++) karisim.Add(b[i]); b.Dispose();
        }
        void KarisimYaz()
        {
            if (karisim.Count == 0) return; int n = karisim.Count, sr = AudioSettings.outputSampleRate;
            using (var w = new BinaryWriter(File.Create(Path.Combine(dir, sahne, "karisim.wav"))))
            {   // 32 bit kayan nokta: 0 dBFS üstü de görünsün
                w.Write(Encoding.ASCII.GetBytes("RIFF")); w.Write(36 + n * 4); w.Write(Encoding.ASCII.GetBytes("WAVEfmt ")); w.Write(16); w.Write((short)3); w.Write((short)karKanal);
                w.Write(sr); w.Write(sr * karKanal * 4); w.Write((short)(karKanal * 4)); w.Write((short)32); w.Write(Encoding.ASCII.GetBytes("data")); w.Write(n * 4); for (int i = 0; i < n; i++) w.Write(karisim[i]);
            }
            karisim.Clear();
        }

        IEnumerator UzunRalli()
        {
            uzunMod = true; dizi = new[] { Vurus.Topspin }; sira = 0;
            float sinir = Time.time + 420f; int deneme = 0; bool tamam = false;
            Boyut(KUCUK_W, KUCUK_H);
            while (Time.time < sinir && !tamam)
            {
                var M = root.Mac; if (M == null) { yield return null; continue; }
                if (M.faz == Faz.Bitti) { root.ZeminSec(0); yield return Gec(.3f); if (root.Men.Acik) root.MacaGir(); continue; }
                if (!yaz && M.faz == Faz.Ralli && M.ralli >= 6) { deneme++; Boyut(W, H); yield return null; Basla("k_uzun_ralli"); }
                if (yaz && M.faz != Faz.Ralli)
                {
                    bool uzun = M.ralli >= Match.UZUN_RALLI; yield return Gec(2.5f);
                    if (uzun) { Bitir(); tamam = true; } else { Durdur(true); Boyut(KUCUK_W, KUCUK_H); }
                    continue;
                }
                yield return null;
            }
            if (yaz) Bitir();
            rap.AppendLine("uzun_ralli: deneme " + deneme + (tamam ? " tamam" : " bulunamadı"));
            uzunMod = false; dizi = DIZI; sira = 0; Boyut(W, H);
        }

        IEnumerator MacSonu()
        {
            float sinir = Time.time + 600f; int deneme = 0;
            while (Time.time < sinir)
            {
                var M = root.Mac; if (M == null) { yield return null; continue; }
                if (M.faz == Faz.Bitti)
                {
                    if (M.skor.MacKazanan == 0) break;
                    rap.AppendLine("mac_sonu: kaybedildi, yeni maç"); Durdur(true);
                    root.ZeminSec(0); yield return Gec(.3f); if (root.Men.Acik) root.MacaGir(); continue;
                }
                bool macSayim = (M.skor.MacNoktaMaske & 1) != 0 && M.faz == Faz.Servis;
                if (macSayim && !yaz) { deneme++; Boyut(W, H); yield return null; Basla("k11_mac_sonu"); }
                if (yaz && (M.skor.MacNoktaMaske & 1) == 0 && M.faz == Faz.Servis && !M.skor.MacBitti) { Durdur(true); Boyut(KUCUK_W, KUCUK_H); }
                if (!yaz && !macSayim && Screen.width != KUCUK_W) Boyut(KUCUK_W, KUCUK_H);
                yield return null;
            }
            if (yaz) { yield return Gec(5f); Bitir(); }
            rap.AppendLine("mac_sonu: deneme " + deneme + " kazanan " + (root.Mac != null ? root.Mac.skor.MacKazanan : -9));
            Boyut(W, H);
        }

        // pt ölçeği: 886×1920 → 393×852 pt (iPhone 16); 1080×1920 → 375×667 pt (16:9, iPhone SE/8 oranı).
        void Boyut(int w, int h) { Screen.SetResolution(w, h, false); Hud.PtZorla = PT > 0f ? w / PT : w / ((float)w / h > .5f ? 375f : 393f); }

        void Basla(string ad)
        {
            sahne = ad; sahneKare = 0; karisim.Clear(); Directory.CreateDirectory(Path.Combine(dir, ad));
            olay = new StreamWriter(Path.Combine(dir, ad, "olay.csv")); olay.WriteLine("kare,olay,taraf,vurus,guc"); yaz = true;
        }
        void Bitir() { yaz = false; KarisimYaz(); if (olay != null) { olay.Close(); olay = null; } rap.AppendLine("sahne " + sahne + " kare " + sahneKare); }
        void Durdur(bool sil)
        {
            string ad = sahne; Bitir();
            if (sil && ad != null && Directory.Exists(Path.Combine(dir, ad))) Directory.Delete(Path.Combine(dir, ad), true);
        }
        IEnumerator Cek(string ad, float sn) { Basla(ad); yield return Gec(sn); Bitir(); }
        IEnumerator Gec(float sn) { int n = Mathf.CeilToInt(sn * FPS); for (int i = 0; i < n; i++) yield return null; }   // oyun saati (kare sayısı)

        IEnumerator Yakala()
        {
            var son = new WaitForEndOfFrame();
            while (true)
            {
                yield return son; KarisimAl();
                if (!yaz || Screen.width != W || Screen.height != H) continue;
                OlcuYaz();
                if (tex == null) tex = new Texture2D(W, H, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, W, H), 0, 0); tex.Apply();
                sahneKare++; File.WriteAllBytes(Path.Combine(dir, sahne, sahneKare.ToString("00000") + ".jpg"), tex.EncodeToJPG(94));
            }
        }

        void SesGeldi(AudioClip c, float vol, float pitch)
        {
            if (c == null || ses == null) return;
            string ad = Temiz(c.name) + "_" + (c.GetInstanceID() & 0x7fffffff);   // aynı adlı farklı klipler karışmasın
            if (wavYazildi.Add(ad)) WavYaz(c, Path.Combine(dir, "ses", ad + ".wav"));
            if (yaz) ses.WriteLine(sahne + "," + sahneKare + "," + ad + "," + vol.ToString("0.000", System.Globalization.CultureInfo.InvariantCulture) + "," + pitch.ToString("0.000", System.Globalization.CultureInfo.InvariantCulture));
        }
        static string Temiz(string s) { var b = new StringBuilder(); foreach (char ch in s ?? "klip") b.Append(char.IsLetterOrDigit(ch) ? ch : '_'); return b.Length > 0 ? b.ToString() : "klip"; }
        internal static void WavYaz(AudioClip c, string yol)
        {
            if (c.loadType != AudioClipLoadType.DecompressOnLoad) return;   // sıkıştırılmış duran uzun ses okunamaz (karisim.wav'da var)
            int n = c.samples * c.channels; var d = new float[n]; if (!c.GetData(d, 0)) return;
            using (var w = new BinaryWriter(File.Create(yol)))
            {
                int sr = c.frequency, ch = c.channels;
                w.Write(Encoding.ASCII.GetBytes("RIFF")); w.Write(36 + n * 2); w.Write(Encoding.ASCII.GetBytes("WAVEfmt "));
                w.Write(16); w.Write((short)1); w.Write((short)ch); w.Write(sr); w.Write(sr * ch * 2); w.Write((short)(ch * 2)); w.Write((short)16);
                w.Write(Encoding.ASCII.GetBytes("data")); w.Write(n * 2);
                for (int i = 0; i < n; i++) w.Write((short)Mathf.Clamp(Mathf.RoundToInt(d[i] * 32767f), -32768, 32767));
            }
        }
    }
}
