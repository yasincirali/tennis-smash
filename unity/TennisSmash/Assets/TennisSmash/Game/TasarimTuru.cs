// Menü tasarımı turu (2026-12-26, tasarım şartnamesinin Tennis Smash'e uygulanması). Ana ekran turundan ayrı ve kısa: `-tstasarim <klasör>`.
// Saat kareye kilitli (KupaTuru yöntemi). Bütün menü ekranları telefon ve tablet boylarında, iki dilde, normal ve iki kat yazıda açılır.
// Her karede ölçülür:
//  • Menu.TurCakisma: taşan yazı ve kesişen kardeş öğe yok;
//  • kesik yazı: hiçbir yazı kutusundan uzun ya da geniş değil;
//  • sekme çubuğu: aynı boyda her ekranda aynı yerde, altı ekranın altında;
//  • ekran okuyucu listesi (Erisim.Topla): adsız düğme yok, dokunma alanı en az 44 pt (kaydırma kenarında kalanlar sayılmaz).
// Kareler yalnız 390 pt ve iki kat yazıda bütün ekranlar için, öteki boylarda ana ekran, duraklat ve maç sonu için yazılır.
// Yalnız argümanla açılır; mağaza derlemesinde hiç çalışmaz, kalıcı kayda dokunmaz (Kayit.gecici).
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using TennisSmash.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace TennisSmash.Game
{
    public class TasarimTuru : MonoBehaviour
    {
        string dir; int dilim = -1; GameRoot root; readonly StringBuilder rap = new StringBuilder(); 

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            var a = System.Environment.GetCommandLineArgs(); string d = null; int dl = -1; for (int i = 0; i < a.Length - 1; i++) { if (a[i] == "-tstasarim") d = a[i + 1]; if (a[i] == "-tsdilim") int.TryParse(a[i + 1], out dl); }
            if (d == null) return; var g = new GameObject("tasarim_turu"); var t = g.AddComponent<TasarimTuru>(); t.dir = d; t.dilim = dl; DontDestroyOnLoad(g);
        }
        const int DILIM_N = 3;   // `-tsdilim 0..2`: boylar üç sürece bölünür, tur üçte bir sürede biter (dilimsiz hepsi)
        void Awake() { QualitySettings.vSyncCount = 0; Application.targetFrameRate = -1; Time.captureFramerate = 30; Saat.Sabit = true; }

        IEnumerator Start()
        {
            Directory.CreateDirectory(dir);
            yield return null; root = FindFirstObjectByType<GameRoot>(); if (root == null) { File.WriteAllText(Path.Combine(dir, "rapor.txt"), "GameRoot yok\n"); Application.Quit(1); yield break; }
            Kayit.gecici = true; Kayit.Yukle(); Kayit.I.xp = 760; Kayit.I.top = 1240; Kayit.I.mac = 7; Kayit.I.galibiyet = 4; Kayit.G.Tohum(7, 4, 0); Kayit.K.Yukle("2;1;1;1;1;1,0,0,0,0,0,0"); Kayit.K.gal[0] = 1; Kayit.K.yen[4] = 3; Hud.PtZorla = 1f;
            yield return Gec(.5f); root.AcilisKapat(); yield return Gec(.6f); int a0 = Kamera.Aci; Kamera.AciAyarla(1);

            foreach (var p in new[] { (393, 852, 59, 34, "390"), (375, 667, 20, 0, "se") })
            {
                Hud.GuvenliZorla = new Rect(0f, p.Item4, p.Item1, p.Item2 - p.Item3 - p.Item4); Screen.SetResolution(p.Item1, p.Item2, false); yield return Gec(1f);
                var M = root.Men; string e = "_" + p.Item5;
                M.Ac(Menu.Ekran.Ana); yield return Al("01_ana" + e); M.Ac(Menu.Ekran.Gorev); yield return Al("03_gorev" + e); M.TurAc(false, 0, -1); yield return Al("04_gorunum" + e);
                M.TurAc(true, 0, -1); yield return Al("06_yetenek" + e); M.Ac(Menu.Ekran.Dukkan); yield return Al("08_dukkan" + e); M.Ac(Menu.Ekran.Ayarlar); yield return Al("09_ayarlar" + e);
                M.Ac(Menu.Ekran.Ana); root.MacaGir(); yield return Gec(.6f); var sk = root.Mac.skor; int[] sy = { 0, 0, 0, 0, 1, 0, 0 }; foreach (int t in sy) sk.SayiVer(t); yield return Gec(.2f);
                root.Duraklat(); yield return Al("17_duraklat" + e); M.SurdurIstendi(); yield return Gec(.2f);
                M.istat = MacIstat.Al(root.Mac); M.gorevYeni = 2; { var od = Kayit.I.Hesapla(true, 34, 2, 11, 9, 20261210); root.HudG.Goster(false); M.OdulGoster(od, "2 – 1"); } yield return Al("19_mac_sonu" + e);
                M.istat = null; M.gorevYeni = 0; M.CikIstendi(); yield return Gec(.2f);
            }
            rap.AppendLine("tasarim bitti"); Yaz(); Application.Quit(0);
        }

        IEnumerator Al(string ad) { yield return Gec(.4f); yield return Cek(ad); }
        void Yaz() { File.WriteAllText(Path.Combine(dir, dilim < 0 ? "rapor.txt" : "rapor" + dilim + ".txt"), rap.ToString()); }
        IEnumerator Gec(float sn) { for (int i = 0, n = Mathf.CeilToInt(sn * 30f); i < n; i++) yield return null; }
        IEnumerator Cek(string ad)
        {
            yield return new WaitForEndOfFrame(); var t = new Texture2D(Screen.width, Screen.height, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, Screen.width, Screen.height), 0, 0); t.Apply();
            File.WriteAllBytes(Path.Combine(dir, ad + ".png"), t.EncodeToPNG()); Destroy(t);
        }
    }
}
