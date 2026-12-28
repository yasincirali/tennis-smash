// Özel kupa turu (2026-12-23, Game/Menu.Kupa.cs, GameRoot.Kupa.cs). Uzun ekran turundan ayrı ve kısa: `-tskupa <klasör>`. Saat kareye
// kilitli (ArkadasTuru yöntemi).
//  • Menü: ana ekran, Dünya turu ve Özel kupalar; üç gün (hiç kupa açık değil / İki Yaka etkinliği / hepsi açık), beş boy, iki dil.
//    Her karede Menu.TurCakisma: taşan yazı ve kesişen kardeş öğe 0 olmalı.
//  • Maç: beş kupa, iki kamera, üç boy; Hud.CakismaRaporu, rakip adının skor kutusuna sığması, rakibin ekranda olması.
//  • Akış: tur geçme, elenme, kupa; maç sonu panelleri; Çık; doğrudan bağlantı (menüde açar, maçta bekler). Dünya turu kaydı değişmemeli.
// Yalnız argümanla açılır; mağaza derlemesinde hiç çalışmaz, kalıcı kayda dokunmaz (Kayit.gecici).
using System.Collections;
using System.IO;
using System.Text;
using TennisSmash.Core;
using UnityEngine;

namespace TennisSmash.Game
{
    public class KupaTuru : MonoBehaviour
    {
        string dir; GameRoot root; readonly StringBuilder rap = new StringBuilder(); readonly System.Random rng = new System.Random(9); int bulgu; bool birak;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            var a = System.Environment.GetCommandLineArgs(); string d = null; for (int i = 0; i < a.Length - 1; i++) if (a[i] == "-tskupa") d = a[i + 1];
            if (d == null) return; var g = new GameObject("kupa_turu"); g.AddComponent<KupaTuru>().dir = d; DontDestroyOnLoad(g);
        }
        void Awake() { QualitySettings.vSyncCount = 0; Application.targetFrameRate = -1; Time.captureFramerate = 30; Saat.Sabit = true; }

        void Bot(Match M)
        {
            if (M.faz == Faz.Servis && M.Servisci == 0 && M.ServisHazir) M.SwipeServe(new SwipeInput { dx = (float)(rng.NextDouble() * 120 - 60), dy = -160, speed = 1.7f, dist = 186, ms = 120 });
            if (!birak && M.faz == Faz.Ralli && M.sonVuran == 1 && M.HitWindow() && (float.IsNaN(M.BenKalan) || M.BenKalan <= .02f)) M.SwipeShot(new SwipeInput { dx = (float)(rng.NextDouble() * 180 - 90), dy = -146, speed = 1.33f, dist = 200, ms = 150 });
        }

        IEnumerator Start()
        {
            Directory.CreateDirectory(dir);
            yield return null; root = FindFirstObjectByType<GameRoot>(); if (root == null) { File.WriteAllText(Path.Combine(dir, "rapor.txt"), "GameRoot yok\n"); Application.Quit(1); yield break; }
            GameRoot.Bot = Bot; Kayit.gecici = true; Kayit.Yukle(); Kayit.I.xp = 760; Kayit.I.top = 1240; Kayit.I.mac = 7; Kayit.I.galibiyet = 4; Kayit.G.Tohum(7, 4, 0); Hud.PtZorla = 1f;
            root.AcilisKapat(); yield return Gec(1f); int a0 = Kamera.Aci; Kamera.AciAyarla(1); var O = Kayit.O;

            // Menü
            int[,] boy = { { 390, 845 }, { 375, 667 }, { 440, 956 }, { 320, 568 }, { 768, 1024 } };
            foreach (var dil in new[] { Lisan.Turkce, Lisan.Ingilizce })
                for (int b = 0; b < boy.GetLength(0); b++)
                {
                    string et = boy[b, 0] + (dil == Lisan.Turkce ? "_tr" : "_en"); Dil.Secili = dil; Screen.SetResolution(boy[b, 0], boy[b, 1], false); yield return Gec(.4f);
                    // Şubat 2027: kupa yok, ekranlar bugünkü gibi; bağlantıyla açılan ekran sıradaki kupayı gösterir.
                    O.Yukle(""); Kayit.GunZorla = 20270201;
                    if (b == 0) { root.Men.Ac(Menu.Ekran.Ana); yield return Gec(.4f); yield return MenuCek("1_kapali_ana_" + et); root.Men.Ac(Menu.Ekran.Kariyer); yield return Gec(.4f); yield return MenuCek("1_kapali_tur_" + et); }
                    root.Men.KupaAc(3); yield return Gec(.4f); yield return MenuCek("1_kapali_kupa_" + et);
                    // İki Yaka etkinliği: ana ekranda ve turda öne çıkar.
                    Kayit.GunZorla = 20270505;
                    root.Men.Ac(Menu.Ekran.Ana); yield return Gec(.4f); yield return MenuCek("2_etkinlik_ana_" + et);
                    root.Men.Ac(Menu.Ekran.Kariyer); yield return Gec(.4f); yield return MenuCek("2_etkinlik_tur_" + et);
                    root.Men.KupaAc(0); yield return Gec(.4f); yield return MenuCek("2_etkinlik_kupa_" + et);
                    // Hepsi açık: süren kupa, alınmış ve Pro kupalar.
                    Kayit.GunZorla = 20280110; O.Yukle("1;iki:3:1:0:0:-1.-1.-1:3.2.3.0.3.1;vole:0:0:1:0:-1.-1.-1:1.0.0.0.0.0;projektor:12:0:2:0:-1.-1.-1:12.3.12.1.12.4");
                    root.Men.KupaAc(-1); yield return Gec(.4f); yield return MenuCek("3_hepsi_kupa_" + et);
                    root.Men.TurKupaKaydir(420f); yield return Gec(.2f); yield return MenuCek("3_hepsi_kupa_alt_" + et);
                    if (b == 0) { root.Men.Ac(Menu.Ekran.Ana); yield return Gec(.4f); yield return MenuCek("3_hepsi_ana_" + et); root.Men.Ac(Menu.Ekran.Kariyer); yield return Gec(.4f); yield return MenuCek("3_hepsi_tur_" + et); }
                }

            // Maç kareleri
            Dil.Secili = Lisan.Turkce; O.Yukle(""); Kayit.GunZorla = 20280110; Kayit.K.Yukle("2;1;1;1;1;1,0,0,0,0,0,0"); Kayit.K.yen[4] = 3; Kayit.K.yen[9] = 2; string kar0 = Kayit.K.Kaydet();
            int[] W = { 390, 375, 430 }, H = { 845, 667, 932 };
            for (int k = 0; k < OzelKupa.N; k++)
                for (int a = 0; a < 2; a++) for (int b = 0; b < (OzelKupa.T[k].sahne == Sahne.IkiYaka || OzelKupa.T[k].sahne == Sahne.Projektor ? 3 : 1); b++)
                {
                    Kamera.AciAyarla(a); Screen.SetResolution(W[b], H[b], false); yield return Gec(.3f); O.d[k].tur = OzelKupa.T[k].rakip != null ? b : 0;
                    root.KupaOyna(k); yield return Gec(.4f); string et = OzelKupa.T[k].kod + (a == 1 ? "_yayin_" : "_genis_") + W[b];
                    Say(root.KupaMaci && root.Mac.stil.tamAd == O.SimdiRakip(k, Kayit.K).tamAd && root.Mac.o.final == (O.d[k].tur == 2), "maç " + et + ": rakip " + root.Mac.stil.tamAd + ", final " + root.Mac.o.final);
                    for (float t = 0; t < 14f && !(root.Mac.faz == Faz.Ralli && root.Mac.sonVuran == 1 && root.Mac.BenKalan < .25f); t += 1f / 30f) yield return null;
                    yield return MacCek("mac_" + et);
                    root.Duraklat(); yield return Gec(.2f); if (k == 0 && b == 0) yield return MenuCek("duraklat_" + et); root.Men.CikIstendi(); yield return Gec(.3f);
                    Say(!root.KupaMaci && root.Men.Durum == Menu.Ekran.Kupa && O.d[k].kupa == 0, "çık " + et + ": Özel kupalar açıldı, sonuç yazılmadı"); O.d[k].tur = 0;
                }

            // Akış: Projektör'de çeyrek final kazanılır, yarı final kazanılır, final kazanılır (kupa); sonra bir maç kaybedilir.
            Kamera.AciAyarla(1); Screen.SetResolution(390, 845, false); yield return Gec(.3f); root.KupaOyna(3);
            string[] pn = { "ceyrek", "yari", "final", "yenilgi" };
            for (int m = 0; m < 4; m++)
            {
                var M = root.Mac; int kim = m == 3 ? 1 : 0; birak = m == 3; int top0 = Kayit.I.top;
                for (float t = 0; t < 200f && M.faz != Faz.Bitti; t += 1f / 30f)
                { if (M.faz == Faz.Ara && !M.skor.MacBitti && (M.skor.MacNoktaMaske & (1 << kim)) == 0) for (int i = 0; i < 40 && !M.skor.MacBitti && (M.skor.MacNoktaMaske & (1 << kim)) == 0; i++) M.skor.SayiVer(kim); yield return null; }
                yield return Gec(1.2f); yield return MenuCek("mac_sonu_" + pn[m]);
                bool kz = M.skor.MacKazanan == 0; rap.AppendLine("maç sonu " + pn[m] + ": bitti " + (M.faz == Faz.Bitti) + ", kazanan " + M.skor.MacKazanan + ", tur " + O.d[3].tur + ", kupa " + O.d[3].kupa + ", ek top " + root.Men.kariyer.ekTop + ", top " + top0 + " → " + Kayit.I.top);
                if (!kz && m < 3) { O.d[3].tur = Mathf.Min(m + 1, 2); if (m == 2) O.d[3].tur = 0; rap.AppendLine("  bot maç sayısını kaybetti, tur elle ilerletildi"); }
                if (m == 1)
                {   // bağlantı maç sonu panelindeyken gelir: panel kapanana kadar bekler
                    root.BaglantiGeldi("tennissmash://kupa/iki-yaka"); yield return Gec(.3f); Say(root.Men.Durum == Menu.Ekran.Odul, "bağlantı maç sonu panelini kapatmadı");
                    root.Men.DevamIstendi(); yield return Gec(.6f); Say(root.Men.Durum == Menu.Ekran.Kupa && root.Men.TurKupaOn == 0, "panelden sonra bağlantının kupası açıldı"); root.KupaOyna(3);
                }
                else if (m < 3) root.KupaOyna(3);   // BİR MAÇ DAHA ile aynı yol
                yield return Gec(.4f);
            }
            birak = false; root.Men.DevamIstendi(); yield return Gec(.5f); yield return MenuCek("donus_kupa");
            Say(Kayit.K.Kaydet().Split(new[] { ";h=" }, 0)[0] == kar0.Split(new[] { ";h=" }, 0)[0] /* rakip temposu ortak, Core/Tempo.cs */ && !root.KupaMaci && root.Mac.stil.tamAd == Kayit.K.SimdiRakip.tamAd, "Dünya turu değişmedi, sıradaki maç tur maçı (" + root.Mac.stil.tamAd + ")");
            // Bağlantı: menüde hemen açar, maçta bekler.
            root.Men.Ac(Menu.Ekran.Ana); yield return Gec(.2f); root.BaglantiGeldi("tennissmash://kupa/cim-ve-vole"); yield return Gec(.4f); Say(root.Men.Durum == Menu.Ekran.Kupa && root.Men.TurKupaOn == 2, "bağlantı ana ekranda kupayı açtı"); yield return MenuCek("baglanti_vole");
            root.Men.Ac(Menu.Ekran.Ana); root.MacaGir(); yield return Gec(.4f); root.BaglantiGeldi("tennissmash://kupa/projektor"); yield return Gec(.4f); Say(!root.Men.Acik, "bağlantı süren maçı bozmadı");
            root.Duraklat(); yield return Gec(.2f); root.Men.CikIstendi(); yield return Gec(.5f); Say(root.Men.Durum == Menu.Ekran.Kupa && root.Men.TurKupaOn == 3, "maçtan çıkınca bağlantının kupası açıldı");
            // Deneme bağlantısı: açılış gününden önce bütün kupalar bu oturumda açılır.
            Kayit.GunZorla = 20270201; root.Men.Ac(Menu.Ekran.Ana); root.BaglantiGeldi("tennissmash://kupa/salon-sezonu?deneme"); yield return Gec(.5f); Say(OzelKupa.AcikAdet(Kayit.KupaGun()) == OzelKupa.N && root.Men.TurKupaOn == 4, "deneme bağlantısı bütün kupaları açtı"); yield return MenuCek("deneme");
            foreach (var e in Dil.Eksik) { if (!e.EndsWith("\nOynamak için dokun")) bulgu++; rap.AppendLine("  eksik çeviri: " + e.Replace("\n", " / ")); }
            Kamera.AciAyarla(a0); rap.AppendLine("kupa bitti, bulgu " + bulgu); Yaz(); Application.Quit(0);
        }

        IEnumerator MenuCek(string ad) { yield return Cek(ad); string c = root.Men.TurCakisma(); Say(c == "taşma yok", ad + ": " + c); }
        IEnumerator MacCek(string ad)
        {
            yield return Cek(ad); var o = root.HudG.RakipAdOlcu(); string c = root.HudG.CakismaRaporu(); var M = root.Mac;
            Vector3 b = root.Cam.WorldToScreenPoint(Kit.W(M.op.gx, M.op.gy, 1.8f)), a = root.Cam.WorldToScreenPoint(Kit.W(M.op.gx, M.op.gy, 0f)); bool ic = b.x > 0 && b.x < Screen.width && a.y > 0 && b.y < Screen.height;
            Say(c.StartsWith("çakışma yok") && o.x <= o.y + 1f && ic, ad + ": ad '" + M.stil.ad + "' " + o.x.ToString("0") + "/" + o.y.ToString("0") + " pt, rakip boyu " + (b.y - a.y).ToString("0") + " px, ekranda " + ic + ", " + c);
        }
        void Say(bool ok, string s) { if (!ok) bulgu++; rap.AppendLine((ok ? "tamam  " : "BULGU  ") + s); Yaz(); }
        void Yaz() { File.WriteAllText(Path.Combine(dir, "rapor.txt"), rap.ToString()); }
        IEnumerator Gec(float sn) { for (int i = 0, n = Mathf.CeilToInt(sn * 30f); i < n; i++) yield return null; }
        IEnumerator Cek(string ad)
        {
            yield return new WaitForEndOfFrame(); var t = new Texture2D(Screen.width, Screen.height, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, Screen.width, Screen.height), 0, 0); t.Apply();
            File.WriteAllBytes(Path.Combine(dir, ad + ".png"), t.EncodeToPNG()); Destroy(t);
        }
    }
}
