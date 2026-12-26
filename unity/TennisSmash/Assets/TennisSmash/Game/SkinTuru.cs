// Skin turu (2026-12-26, yasin: "skin kısmı daha göze hitap eder olmalı"): baskılı skinler ve yeni Dükkan sahnesinin kareleri ve ölçümü. Uzun
// ekran turundan ayrı ve kısa: `-tsskin <klasör>` (bölüm seçimi: -tsskinbolum dukkan,mac,olcum).
//  • Dükkan ve Oyuncum beş ekran boyunda: kapalı, takım açık, takım arkadan, parça odakları; kesişen öğe ölçümü (Menu.TurCakisma).
//  • Maç: dokuz takım, iki kamera; rakip aynı kod yolundan (GameRoot.Cozumle) başka bir takımla, iki gövde.
//  • Ölçüm: aynı tohumlu maç düz kıyafet, Lav ve Altın kuşak ile; topun çevresinden renk ve parlaklık farkı (top oyuncunun üstünden
//    geçerken ayrıca), kare çizim süresi, üçgen ve çizim sayısı, baskı dokularının belleği.
// Yalnız argümanla açılır; mağaza derlemesinde çalışmaz, kalıcı kayda dokunmaz (Kayit.gecici).
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using TennisSmash.Core;
using UnityEngine;

namespace TennisSmash.Game
{
    public class SkinTuru : MonoBehaviour
    {
        string dir; GameRoot root; readonly StringBuilder rap = new StringBuilder(); System.Random rng; Texture2D tex;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            var a = System.Environment.GetCommandLineArgs(); string d = null; for (int i = 0; i < a.Length - 1; i++) if (a[i] == "-tsskin") d = a[i + 1];
            if (d == null) return; var g = new GameObject("skin_turu"); g.AddComponent<SkinTuru>().dir = d; DontDestroyOnLoad(g);
        }
        static bool Bolum(string ad) { var a = System.Environment.GetCommandLineArgs(); for (int i = 0; i < a.Length - 1; i++) if (a[i] == "-tsskinbolum") return System.Array.IndexOf(a[i + 1].Split(','), ad) >= 0; return true; }
        void Awake() { QualitySettings.vSyncCount = 0; Application.targetFrameRate = -1; Time.captureFramerate = 30; Saat.Sabit = true; }
        IEnumerator Gec(float sn) { int n = Mathf.CeilToInt(sn * 30f); for (int i = 0; i < n; i++) yield return null; }
        void Kaydet() { File.WriteAllText(Path.Combine(dir, "rapor.txt"), rap.ToString()); }
        void Oku() { if (tex == null || tex.width != Screen.width || tex.height != Screen.height) { if (tex != null) Destroy(tex); tex = new Texture2D(Screen.width, Screen.height, TextureFormat.RGB24, false); } tex.ReadPixels(new Rect(0, 0, Screen.width, Screen.height), 0, 0); tex.Apply(); }
        IEnumerator Png(string ad) { yield return new WaitForEndOfFrame(); Oku(); File.WriteAllBytes(Path.Combine(dir, ad + ".png"), tex.EncodeToPNG()); }
        static int[] Takim(int t) { var g = (int[])Kayit.giyili.Clone(); if (t < 0) return g; var tmp = new int[8]; int n = Katalog.TakimParca(t, tmp); for (int j = 0; j < n; j++) g[(int)Kayit.P[tmp[j]].kat] = tmp[j]; return g; }

        bool tut;   // vuruş karelerinde maç beklesin
        void Bot(Match M)
        {
            if (tut) return;
            if (M.faz == Faz.Servis && M.Servisci == 0 && M.ServisHazir) M.SwipeServe(new SwipeInput { dx = (float)(rng.NextDouble() * 120 - 60), dy = -160, speed = 1.7f, dist = 186, ms = 120 });
            if (M.faz == Faz.Ralli && M.sonVuran == 1 && M.HitWindow() && (float.IsNaN(M.BenKalan) || M.BenKalan <= .02f)) M.SwipeShot(new SwipeInput { dx = (float)(rng.NextDouble() * 180 - 90), dy = -146, speed = 1.33f, dist = 200, ms = 150 });
        }

        IEnumerator Start()
        {
            Directory.CreateDirectory(dir); yield return null; root = FindFirstObjectByType<GameRoot>(); if (root == null) { rap.AppendLine("GameRoot yok"); Kaydet(); Application.Quit(1); yield break; }
            GameRoot.Bot = Bot; rng = new System.Random(7); Kayit.gecici = true; Kayit.Yukle(); Kayit.I.xp = 760; Kayit.I.top = 9200; Hud.PtZorla = 1f; root.AcilisKapat(); yield return Gec(1f);
            if (Bolum("yakin")) { yield return Yakin(); Kaydet(); }
            if (Bolum("sac")) { yield return SacAksesuar(); Kaydet(); }
            if (Bolum("vurus")) { yield return Vuruslar(); Kaydet(); }
            if (Bolum("dukkan")) { yield return Dukkan(); Kaydet(); }
            int a0 = Kamera.Aci; if (Bolum("mac")) for (int aci = 0; aci < 2; aci++) for (int t = 0; t < Katalog.T.Length; t++) { yield return Mac(t, aci); Kaydet(); }
            if (Bolum("olcum")) { for (int aci = 0; aci < 2; aci++) foreach (int t in new[] { -1, 5, 7 }) { yield return Olcum(t, aci); Kaydet(); } Bellek(); }
            Kamera.AciAyarla(a0); rap.AppendLine("skin bitti"); Kaydet(); Application.Quit(0);
        }

        // Yakın plan (Blender kesimleri, yüz, el): Dükkan sahnesinde, iki gövde; baş, gövde önü ve arkası, sağ el, ayakkabı.
        IEnumerator Yakin()
        {
            Screen.SetResolution(600, 800, false); yield return Gec(.5f); root.Men.Ac(Menu.Ekran.Dukkan); yield return Gec(1f); var g = new GameObject("yakin_kamera"); var c = g.AddComponent<Camera>(); c.CopyFrom(root.Cam); c.fieldOfView = 26f; c.nearClipPlane = .05f; c.enabled = false;
            { var r = root.Rakip.transform; Kare(c, r.position + Vector3.up * .95f, r.forward + r.right * .3f, 4.6f, "rakip_ilk"); int ks = 0; foreach (var x in r.GetComponentsInChildren<SkinnedMeshRenderer>()) if (x.name.StartsWith("yeni__") && x.sharedMesh != null && x.enabled) ks++; rap.AppendLine("kariyer rakibi: giyili yüzey " + ks); }
            for (int b = 0; b < 2; b++)
            {
                var k = Kisi.Ilk; k.beden = b; Kayit.kisi = k; root.Giydir(Kayit.giyili); yield return Gec(.3f); rap.AppendLine("yakın " + SporcuView.KesimIz);
                foreach (int t in new[] { -1, 0, 5, 7, 6 })
                {
                    root.Giydir(Takim(t)); yield return Gec(.3f); var pv = root.Ben; string ad = "yakin_" + (b == 0 ? "e_" : "k_") + (t < 0 ? "duz" : t.ToString()) + "_"; Vector3 on = root.Cam.transform.position - pv.transform.position; on.y = 0f; on.Normalize(); Vector3 yan = Vector3.Cross(Vector3.up, on);
                    Transform bas = Kemik(pv, "head"), el = Kemik(pv, "hand_l"), ayak = Kemik(pv, "foot_r"), sirt = Kemik(pv, "spine_02"); if (bas == null) { rap.AppendLine("kemik yok"); yield break; }
                    if (t < 0 || t == 0) { Kare(c, bas.position + Vector3.up * .09f, on + yan * .25f, 1.0f, ad + "yuz"); Kare(c, el.position, on + yan * .3f, .8f, ad + "el"); }
                    Kare(c, sirt.position + Vector3.up * .05f, on + yan * .2f, 2.1f, ad + "on"); Kare(c, sirt.position + Vector3.up * .05f, -on + yan * .3f, 2.1f, ad + "arka"); Kare(c, ayak.position, on + Vector3.up * .5f - yan * .6f, 1.0f, ad + "ayak"); Kare(c, pv.transform.position + Vector3.up * .92f, on, 4.6f, ad + "tam");
                }
            }
            Destroy(g); Screen.SetResolution(390, 845, false); yield return Gec(.5f);
        }
        // Saç ve aksesuar: on altı saç iki gövdede yalın ve başlıkla; gözlük, bileklik, küpe; menüde aksesuar yuvaları ve resimli saç seçimi.
        IEnumerator SacAksesuar()
        {
            Screen.SetResolution(600, 800, false); yield return Gec(.5f); root.Men.Ac(Menu.Ekran.Dukkan); yield return Gec(1f); var g = new GameObject("yakin_kamera"); var c = g.AddComponent<Camera>(); c.CopyFrom(root.Cam); c.fieldOfView = 26f; c.nearClipPlane = .05f; c.enabled = false;
            var bas = new List<int>(); var bil = new List<int>(); var goz = new List<int>(); var kul = new List<int>(); for (int i = 0; i < Kayit.P.Length; i++) { var p = Kayit.P[i]; if (p.model == null) continue; if (p.kat == Kategori.Bas) bas.Add(i); if (p.kat == Kategori.Bilek) bil.Add(i); if (p.kat == Kategori.Goz) goz.Add(i); if (p.kat == Kategori.Kulak) kul.Add(i); }
            for (int b = 0; b < 2; b++) for (int s = 0; s < Kisi.SAC.Length; s++)
            {
                var k = Kisi.Ilk; k.beden = b; k.renk = (s * 3 + b) % Kisi.RENK.Length; k.ten = s % Kisi.TEN.Length; k = k.SacSec(s); Kayit.kisi = k; string ad = "sac_" + (b == 0 ? "e_" : "k_") + s.ToString("00") + "_";
                for (int h = 0; h < 2; h++)
                {
                    var gy = (int[])Kayit.giyili.Clone(); foreach (var p in new[] { Kategori.Bas, Kategori.Goz, Kategori.Bilek, Kategori.Kulak }) gy[(int)p] = Yok(p);
                    if (h == 1) { gy[(int)Kategori.Bas] = bas[(s + b * 5) % bas.Count]; gy[(int)Kategori.Goz] = goz[s % goz.Count]; gy[(int)Kategori.Bilek] = bil[s % bil.Count]; gy[(int)Kategori.Kulak] = kul[s % kul.Count]; }
                    root.Giydir(gy); yield return Gec(.25f); var pv = root.Ben; Vector3 on = root.Cam.transform.position - pv.transform.position; on.y = 0f; on.Normalize(); Vector3 yan = Vector3.Cross(Vector3.up, on); Transform kf = Kemik(pv, "head"), el = Kemik(pv, "hand_l"); if (kf == null) yield break;
                    Kare(c, kf.position + Vector3.up * .06f, on + yan * .45f, 1.15f, ad + (h == 0 ? "yalin" : "takili")); if (h == 0) Kare(c, kf.position, -on + yan * .5f + Vector3.up * .15f, 1.5f, ad + "arka"); if (h == 1 && s < 7) Kare(c, el.position, on + yan * .4f, .7f, ad + "bilek");
                }
            }
            Destroy(g); int[,] ek = { { 390, 845 }, { 320, 568 }, { 820, 1180 } }; var kis = Kisi.Ilk; kis.beden = 1; Kayit.kisi = kis;
            for (int e = 0; e < 3; e++)
            {
                Screen.SetResolution(ek[e, 0], ek[e, 1], false); yield return Gec(.6f); string x = "_" + ek[e, 0];
                for (int k = 6; k < 10; k++) { int sec = (k == 6 ? bas : k == 7 ? goz : k == 8 ? bil : kul)[1]; root.Men.TurAc(false, k, sec); yield return Gec(1.4f); yield return Png("aks" + x + "_" + k); rap.AppendLine("cakisma aks" + x + "_" + k + " " + root.Men.TurCakisma()); if (e == 0) { root.Men.TurKaydir(250f); yield return Gec(.2f); yield return Png("aks" + x + "_" + k + "_alt"); } }
                root.Men.TurKarakter(kis); yield return Gec(1.2f); yield return Png("sacsec" + x); rap.AppendLine("cakisma sacsec" + x + " " + root.Men.TurCakisma()); for (int a = 1; a < 4; a++) { root.Men.TurKaydir(a * 260f); yield return Gec(.2f); yield return Png("sacsec" + x + "_" + a); }
            }
            Screen.SetResolution(390, 845, false); yield return Gec(.5f);
        }
        // Vuruşta kıyafet, saç ve aksesuar: kol yukarıdayken omuz parçaları, kuşak ve saç; içten geçme (IctenOlc) her saçta ve efsane takımlarda.
        static readonly string[] VUR = { "serve_flat:20:13", "overhead:12:7", "fh_open:12:7", "bh2_drive:12:7" };
        IEnumerator Vuruslar()
        {
            tut = true; Kamera.AciAyarla(0); var g = new GameObject("vurus_kamera"); var c = g.AddComponent<Camera>(); c.CopyFrom(root.Cam); c.fieldOfView = 26f; c.nearClipPlane = .05f; c.enabled = false; Rect gv, rk;
            for (int b = 0; b < 2; b++)
            {
                var k = Kisi.Ilk; k.beden = b; Kayit.kisi = k; root.ZeminSec(1); if (root.Men.Acik) root.MacaGir(); yield return null; string e = b == 0 ? "e" : "k";
                foreach (int t in new[] { 5, 6, 7, 8 })
                {
                    if (b == 1) k = k.SacSec(6); Kayit.kisi = k; root.Giydir(Takim(t)); SporcuView.HepTam = true; SporcuView.KesimDuzeyi(0); yield return null; yield return null;
                    foreach (var v in VUR)
                    {
                        var p = v.Split(':'); int n = int.Parse(p[1]), hit = int.Parse(p[2]), ic = 0, en = 0, kr = 0; string ner = ""; SporcuView.TurKlip = p[0];
                        for (int i = 0; i <= (n - 1) * 3; i++)
                        {
                            SporcuView.TurT = i / 30f; yield return null; yield return new WaitForEndOfFrame(); var sv = root.Ben.GetComponentInChildren<SporcuView>(); var sb = new StringBuilder(); int x = IctenOlc.Olc(sv, root.Cam, sb, out gv, out rk); kr++; if (x > 0) { ic++; if (x > en) { en = x; ner = sb.ToString().Trim(); } }
                            int q = i / 3; if (i % 3 != 0 || q != hit - 3 && q != hit && !(q == n - 3 && p[0] != "overhead")) continue; Vector3 m = root.Ben.transform.position + Vector3.up * 1.25f, r = root.Ben.transform.right; Kare(c, m, new Vector3(-.35f, .12f, 1f), 3.6f, "vur_" + e + "_" + t + "_" + p[0] + "_" + q.ToString("00") + "_on"); if (p[0] != "bh2_drive") Kare(c, m, new Vector3(.5f, .15f, -1f), 3.6f, "vur_" + e + "_" + t + "_" + p[0] + "_" + q.ToString("00") + "_arka");
                        }
                        rap.AppendLine("ICTEN takım " + e + " " + t + " " + p[0] + " kare " + kr + " içten " + ic + (ic > 0 ? " en çok " + en + ": " + ner : ""));
                    }
                }
                // Bütün saçlar, yarısı başlıkla: servis ve iki elli backhand
                var bas = new List<int>(); for (int i = 0; i < Kayit.P.Length; i++) if (Kayit.P[i].kat == Kategori.Bas && Kayit.P[i].model != null) bas.Add(i);
                for (int s = 0; s < Kisi.SAC.Length; s++)
                {
                    k = k.SacSec(s); Kayit.kisi = k; var gy = (int[])Kayit.giyili.Clone(); gy[(int)Kategori.Bas] = s % 2 == 0 ? Yok(Kategori.Bas) : bas[(s / 2 + b) % bas.Count]; root.Giydir(gy); SporcuView.HepTam = true; SporcuView.KesimDuzeyi(0); yield return null; int ic = 0, en = 0, sf = 0, kr = 0; string ner = "";
                    foreach (var v in new[] { VUR[0], VUR[3] })
                    {
                        var p = v.Split(':'); int n = int.Parse(p[1]), hit = int.Parse(p[2]); SporcuView.TurKlip = p[0];
                        for (int i = 0; i <= (n - 1) * 3; i += 2)
                        {
                            SporcuView.TurT = i / 30f; yield return null; yield return new WaitForEndOfFrame(); var sv = root.Ben.GetComponentInChildren<SporcuView>(); var sb = new StringBuilder(); int x = IctenOlc.Olc(sv, root.Cam, sb, out gv, out rk); kr++; if (x > 0) { ic++; if (x > en) { en = x; ner = p[0] + " " + i + " " + sb.ToString().Trim(); } } sf = Mathf.Max(sf, IctenOlc.SacForma(sv));
                            if (p[0] == "serve_flat" && i / 2 == hit * 3 / 2) Kare(c, root.Ben.transform.position + Vector3.up * 1.45f, new Vector3(.6f, .1f, -1f), 2.4f, "vur_" + e + "_sac" + s.ToString("00"));
                        }
                    }
                    rap.AppendLine("ICTEN saç " + e + " " + Kisi.SAC[s] + (s % 2 == 0 ? "" : " + " + Kayit.P[gy[(int)Kategori.Bas]].ad) + " kare " + kr + " içten " + ic + (ic > 0 ? " en çok " + en + ": " + ner : "") + " saç×forma " + sf);
                }
                Kaydet();
            }
            SporcuView.TurKlip = null; tut = false; Destroy(g); root.Men.Ac(Menu.Ekran.Ana); yield return Gec(.5f);
        }
        static int Yok(Kategori k) { for (int i = 0; i < Kayit.P.Length; i++) if (Kayit.P[i].kat == k && Kayit.P[i].model == null) return i; return -1; }
        static Transform Kemik(PlayerView pv, string ad) { foreach (var t in pv.GetComponentsInChildren<Transform>(true)) if (t.name == ad) return t; return null; }
        void Kare(Camera c, Vector3 m, Vector3 yon, float uz, string ad)
        {
            c.transform.position = m + yon.normalized * uz; c.transform.LookAt(m); var rt = RenderTexture.GetTemporary(720, 960, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Default, 4); c.targetTexture = rt; c.Render(); RenderTexture.active = rt; var t = new Texture2D(720, 960, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, 720, 960), 0, 0); t.Apply(); File.WriteAllBytes(Path.Combine(dir, ad + ".png"), t.EncodeToPNG()); Destroy(t); RenderTexture.active = null; c.targetTexture = null; RenderTexture.ReleaseTemporary(rt);
        }

        IEnumerator Dukkan()
        {
            int[,] ek = { { 390, 845 }, { 375, 667 }, { 320, 568 }, { 440, 956 }, { 820, 1180 } };
            for (int e = 0; e < 5; e++)
            {
                Screen.SetResolution(ek[e, 0], ek[e, 1], false); yield return Gec(.6f); string b = "_" + ek[e, 0]; var kis = Kisi.Ilk; kis.beden = e & 1; Kayit.kisi = kis; root.Giydir(Kayit.giyili);
                root.Men.Ac(Menu.Ekran.Dukkan); yield return Gec(1.2f); yield return Png("dukkan" + b); rap.AppendLine("cakisma dukkan" + b + " " + root.Men.TurCakisma() + " | oyuncu üstü boşluk " + root.Men.TurUstBosluk().ToString("0") + " pt");
                Kayit.HediyeAl(); int[] ts = e == 0 ? new[] { 0, 1, 2, 3, 4, 5, 6, 7, 8 } : new[] { 5, 3 };
                foreach (int t in ts)
                {
                    root.Men.TurTakim(t); yield return Gec(1.2f); yield return Png("takim" + b + "_" + t + "_on"); rap.AppendLine("cakisma takim" + b + "_" + t + " " + root.Men.TurCakisma() + " baskı " + SporcuView.SkinSay + " | oyuncu üstü boşluk " + root.Men.TurUstBosluk().ToString("0") + " pt");
                    root.Men.TurDon(180f); yield return Gec(.2f); yield return Png("takim" + b + "_" + t + "_arka"); root.Men.TurDon(0f);
                }
                foreach (int i in e == 0 ? new[] { 46, 57, 58, 59, 60 } : new[] { 58, 59 }) { root.Men.TurDukkan(i); yield return Gec(1.4f); yield return Png("parca" + b + "_" + i); rap.AppendLine("cakisma parca" + b + "_" + i + " " + root.Men.TurCakisma()); }
                root.Men.TurAc(false, 0, 56); yield return Gec(1.2f); yield return Png("oyuncum" + b); rap.AppendLine("cakisma oyuncum" + b + " " + root.Men.TurCakisma());
                root.Men.TurAc(false, (int)Kategori.Ayakkabi, -1); yield return Gec(1f); yield return Png("oyuncum" + b + "_ayakkabi");
                if (e == 0) for (int k = 0; k < 6; k++) { root.Men.TurAc(false, k, -1); yield return Gec(.8f); for (int a = 0; a < (k == 0 ? 4 : 2); a++) { root.Men.TurKaydir(a * 250f); yield return Gec(.2f); yield return Png("liste_" + k + "_" + a); } }   // yeniden çizilmeyen parçalar yenilerin yanında
                if (e == 0) { root.Men.TurAc(false, (int)Kategori.Sevinc, 25); yield return Gec(1.1f); yield return Png("oyuncum" + b + "_sevinc"); root.Men.TurAc(true, 0, -1); yield return Gec(1f); yield return Png("oyuncum" + b + "_yetenek"); root.Men.TurKarakter(kis); yield return Gec(1f); yield return Png("oyuncum" + b + "_karakter"); }
            }
            Screen.SetResolution(390, 845, false); yield return Gec(.6f);
            // Seçince dönüş: aynı dokunuş yolu (KartSec), kare kare.
            root.Men.Ac(Menu.Ekran.Dukkan); root.Men.TurTakim(5); yield return Gec(1f); root.Men.TurKartSec(56); for (int i = 0; i < 8; i++) { yield return Png("donus_" + i); yield return Gec(.37f); }
            foreach (int en in new[] { 0, 1 }) { DilSecim.Sec(en == 1 ? Lisan.Ingilizce : Lisan.Turkce); foreach (var boy in new[] { new Vector2Int(390, 845), new Vector2Int(320, 568) }) { Screen.SetResolution(boy.x, boy.y, false); yield return Gec(.8f); root.Men.Ac(Menu.Ekran.Ayarlar); root.Men.TurSesKaynak(); yield return Gec(.6f); for (int a = 0; a < 7; a++) { root.Men.TurKaydir(a * 300f); yield return Gec(.3f); yield return Png("ayar_" + en + "_" + boy.x + "_" + a); } } }
            DilSecim.Sec(Lisan.Turkce); Screen.SetResolution(390, 845, false); yield return Gec(.8f);
            root.Men.Ac(Menu.Ekran.Ana); yield return Gec(1f); yield return Png("ana"); float kulup = KareMs(); root.Men.Ac(Menu.Ekran.Dukkan); root.Men.TurTakim(5); yield return Gec(1f); rap.AppendLine("maliyet menü: kulüp kortu (eski Dükkan sahnesi) " + kulup.ToString("0.0") + " ms, yeni Dükkan sahnesi " + KareMs().ToString("0.0") + " ms");
        }

        IEnumerator MacAc(int t, int rt, int aci)
        {
            Kamera.AciAyarla(aci); rng = new System.Random(7); var k = Kisi.Ilk; k.beden = t < 0 ? 0 : t & 1; Kayit.kisi = k; root.ZeminSec(1); if (root.Men.Acik) root.MacaGir(); yield return null; root.Giydir(Takim(t)); k.beden ^= 1; root.Rakip.KisiKur(k); root.Rakip.Giy(GameRoot.Cozumle(Takim(rt))); yield return null;
        }
        IEnumerator Mac(int t, int aci)
        {
            yield return MacAc(t, (t + 4) % Katalog.T.Length, aci); int png = 0; string ad = "mac_" + (aci == 0 ? "genis_" : "yayin_") + t;
            for (int f = 0; f < 420 && png < 3; f++) { var M = root.Mac; bool al = png == 0 ? f > 60 : M.faz == Faz.Ralli && M.ralli >= 1 + png && M.sonVuran == 1 && f % 9 == 0; if (al) { yield return Png(ad + "_" + png); Telefon(ad + "_tel_" + png++); } else yield return null; }
            rap.AppendLine(ad + " kare " + png + " baskı " + SporcuView.SkinSay);
        }

        // Telefondaki gerçek piksel (1170×2535): oyun kamerası, oyuncumun ve rakibin çevresi.
        void Telefon(string ad)
        {
            var cam = root.Cam; var rt = RenderTexture.GetTemporary(1170, 2535, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Default, 4); var esk = cam.targetTexture; cam.targetTexture = rt; cam.Render(); RenderTexture.active = rt; int k = 0;
            foreach (var pv in new[] { root.Ben, root.Rakip })
            {
                var s = cam.WorldToScreenPoint(pv.transform.position + Vector3.up * .95f); int w = k == 0 ? 330 : 220, h = k == 0 ? 440 : 294; var t = new Texture2D(w, h, TextureFormat.RGB24, false); t.ReadPixels(new Rect(Mathf.Clamp((int)s.x - w / 2, 0, 1170 - w), Mathf.Clamp((int)s.y - h / 2, 0, 2535 - h), w, h), 0, 0); t.Apply(); File.WriteAllBytes(Path.Combine(dir, ad + (k == 0 ? "" : "_rakip") + ".png"), t.EncodeToPNG()); Destroy(t); k++;
            }
            RenderTexture.active = null; cam.targetTexture = esk; RenderTexture.ReleaseTemporary(rt);
        }

        // Topun okunurluğu: ekrandaki top merkezinin rengi ile çevresindeki halkanın (2,2–3,2 yarıçap) farkı; aynı tohum, aynı vuruşlar.
        IEnumerator Olcum(int t, int aci)
        {
            yield return MacAc(t, t, aci); string ad = (t < 0 ? "düz" : Katalog.T[t].ad) + (aci == 0 ? " geniş" : " yayın"); var hep = new List<float>(); var ust = new List<float>(); int png = 0;
            for (int f = 0; f < 900; f++)
            {
                yield return new WaitForEndOfFrame(); var M = root.Mac; if (!M.topCanli) { yield return null; continue; } var w = Kit.W(M.gbx, M.gby, M.gbz); var s = root.Cam.WorldToScreenPoint(w); float yc = (root.Cam.WorldToScreenPoint(w + root.Cam.transform.up * .0335f * 1.8f) - s).magnitude;
                if (s.z <= 0f || s.x < 12 || s.y < 12 || s.x > Screen.width - 12 || s.y > Screen.height - 12) { yield return null; continue; }
                Oku(); Color ic = Color.clear; int n = 0; for (int y = -1; y <= 1; y++) for (int x = -1; x <= 1; x++) { ic += tex.GetPixel((int)s.x + x, (int)s.y + y); n++; } ic /= n; Color dis = Color.clear; const int H = 24; for (int i = 0; i < H; i++) { float a = i * Mathf.PI * 2f / H, r = Mathf.Max(3f, yc * (i % 2 == 0 ? 2.2f : 3.2f)); dis += tex.GetPixel((int)(s.x + Mathf.Cos(a) * r), (int)(s.y + Mathf.Sin(a) * r)); } dis /= H;
                float fark = 100f * Mathf.Sqrt(.3f * Kare(ic.r - dis.r) + .59f * Kare(ic.g - dis.g) + .11f * Kare(ic.b - dis.b)); hep.Add(fark); bool uz = Ustunde(root.Ben, s) || Ustunde(root.Rakip, s); if (uz) { ust.Add(fark); if (png < 4 && ust.Count % 10 == 3) File.WriteAllBytes(Path.Combine(dir, "top_" + (t < 0 ? "duz" : t.ToString()) + "_" + aci + "_" + png++ + ".png"), tex.EncodeToPNG()); } yield return null;
            }
            rap.AppendLine("top " + ad + ": bütün kareler " + Ozet(hep) + " | oyuncunun üstünde " + Ozet(ust));
            // Kare maliyeti: aynı an, oyun kamerası 1170×2535 hedefe, 40 çizim.
            float ms = KareMs();
            int uc = 0, yuz = 0; foreach (var pv in new[] { root.Ben, root.Rakip }) foreach (var r in pv.GetComponentsInChildren<Renderer>(false)) { if (!r.enabled) continue; var sk = r as SkinnedMeshRenderer; var m = sk != null ? sk.sharedMesh : r.GetComponent<MeshFilter>() != null ? r.GetComponent<MeshFilter>().sharedMesh : null; if (m == null) continue; for (int i = 0; i < m.subMeshCount; i++) uc += (int)m.GetIndexCount(i) / 3; yuz += r.sharedMaterials.Length; }
            rap.AppendLine("maliyet " + ad + ": kare " + ms.ToString("0.0") + " ms, iki oyuncu üçgen " + uc + ", yüzey " + yuz);
        }
        float KareMs()
        {
            var cam = root.Cam; var rt = RenderTexture.GetTemporary(1170, 2535, 24); var esk = cam.targetTexture; cam.targetTexture = rt; var p1 = new Texture2D(1, 1, TextureFormat.RGB24, false); for (int i = 0; i < 4; i++) cam.Render();
            var sw = System.Diagnostics.Stopwatch.StartNew(); for (int i = 0; i < 40; i++) { cam.Render(); RenderTexture.active = rt; p1.ReadPixels(new Rect(0, 0, 1, 1), 0, 0); } float ms = (float)sw.Elapsed.TotalMilliseconds / 40f; RenderTexture.active = null; cam.targetTexture = esk; RenderTexture.ReleaseTemporary(rt); Destroy(p1); return ms;
        }
        static float Kare(float a) { return a * a; }
        static string Ozet(List<float> l) { if (l.Count == 0) return "yok"; l.Sort(); float o = 0f; foreach (var f in l) o += f; return "n " + l.Count + " ort " + (o / l.Count).ToString("0.0") + " en düşük %10 " + l[l.Count / 10].ToString("0.0") + " en az " + l[0].ToString("0.0"); }
        bool Ustunde(PlayerView pv, Vector3 s)
        {
            Transform a = Kemik(pv, "neck_01"), e = Kemik(pv, "pelvis"); if (a == null || e == null) return false; Vector3 r = root.Cam.transform.right * .19f, c = root.Cam.WorldToScreenPoint((a.position + e.position) * .5f), u = root.Cam.WorldToScreenPoint(a.position), q = root.Cam.WorldToScreenPoint(e.position - Vector3.up * .22f), g = root.Cam.WorldToScreenPoint((a.position + e.position) * .5f + r);
            if (Mathf.Abs(s.x - c.x) < Mathf.Abs(g.x - c.x) && s.y < u.y && s.y > q.y) return true; return false;
        }
        // Bellek: iPhone biçimi (ASTC 8×8: 16 bayt / 64 piksel, mip'lerle 4/3; kordaj da aynı). Bir takım giyiliyken ve hepsi yüklüyken.
        void Bellek()
        {
            long hepsi = 0, enb = 0; int n = 0; for (int t = 0; t < Katalog.T.Length; t++) { long s = 0; var tmp = new int[8]; int m = Katalog.TakimParca(t, tmp); for (int j = 0; j < m; j++) { string d = Skin.Dosya(tmp[j]); if (d == null) continue; s += Bay(d, ref n) + Bay(d + "_m", ref n) + Bay(d + "_n", ref n); if (Kayit.P[tmp[j]].kat == Kategori.Raket) s += Bay(Skin.Anahtar(tmp[j]) + "_kordaj", ref n); } hepsi += s; if (s > enb) enb = s; }
            long kes = 0, kd = 0; foreach (var t in Resources.LoadAll<TextAsset>("kesim")) kes += t.bytes.Length; foreach (var t in Resources.LoadAll<Texture2D>("kesim")) kd += (long)Mathf.CeilToInt(t.width / 8f) * Mathf.CeilToInt(t.height / 8f) * 16 * 4 / 3; rap.AppendLine("kesim dosyaları " + (kes / 1024) + " KB ağ, " + (kd / 1024) + " KB doku (ASTC 8x8)");
            rap.AppendLine("bellek (iPhone ASTC 8x8): bir takım en çok " + (enb / 1024) + " KB, dokuz takım " + (hepsi / 1024) + " KB, doku " + n);
        }
        static long Bay(string ad, ref int n) { var t = Resources.Load<Texture2D>("skin/" + ad); if (t == null) return 0; n++; return (long)Mathf.CeilToInt(t.width / 8f) * Mathf.CeilToInt(t.height / 8f) * 16 * 4 / 3; }
    }
}
