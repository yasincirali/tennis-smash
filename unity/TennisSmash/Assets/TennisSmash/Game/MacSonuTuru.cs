// Maç sonu çekimi turu (2026-12-22, Game/SonCekim.cs). Uzun ekran turundan (EkranTuru) ayrı ve kısa: `-tsmacsonu <klasör>` ile koşar,
// maçı sırayla maç sayısına getirir, sayıyı istenen tarafa yazdırır ve sevinci çeker. Saat kareye kilitli (VideoTuru yöntemi: 30
// kare/sn), yazılım GL yavaş olsa da ölçüm ve video oyun hızındadır.
//  • Kareler: her planın başı, ortası, sonu ve maç sonu ekranı (PNG). İki sahne "önce" (çekim kapalı) de çekilir.
//  • Ölçüm (rapor.txt), sevincin HER karesinde: gövde ve raketin ekrandaki yeri, içten geçme (IctenOlc), "MAÇ" bandı ile yüzün
//    kesişmesi, HUD'un sönüklüğü. Altı sevinç, iki kamera açısı, dört ekran boyu, bütün kort görünümleri sahnelere dağıtılmıştır.
//  • Video: "video" işaretli sahneler jpg dizisi olarak; iş akışı MP4 yapar. Ses: His.SesKaydi listesi (ses.csv).
// Yalnız argümanla açılır; mağaza derlemesinde hiç çalışmaz, kalıcı kayda dokunmaz (Kayit.gecici).
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using TennisSmash.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace TennisSmash.Game
{
    public class MacSonuTuru : MonoBehaviour
    {
        struct Sahnem { public string ad; public int zemin, turnuva, tur, w, h, aci; public bool kazan, final, video, once, azalt; public int takim; }
        // takim > 0: Dükkan takımı (Core/Katalog.cs T sırası) giyilir; desenli kumaş yakın çekimde de doğru dursun.
        // turnuva ≥ 0: o turnuvanın kortu (4 İstanbul/Gece/Salon sırası Kariyer.T'den); yoksa zemin (0 toprak, 1 sert, 2 çim).
        static readonly Sahnem[] S =
        {
            new Sahnem { ad = "a_galibiyet", zemin = 0, turnuva = -1, tur = 0, w = 390, h = 845, aci = 1, kazan = true, video = true },
            new Sahnem { ad = "a_galibiyet_once", zemin = 0, turnuva = -1, tur = 0, w = 390, h = 845, aci = 1, kazan = true, once = true, video = true },
            new Sahnem { ad = "b_final", zemin = 0, turnuva = -2, tur = 3, w = 390, h = 845, aci = 1, kazan = true, final = true, video = true },
            new Sahnem { ad = "c_kayip", zemin = 1, turnuva = -1, tur = 0, w = 390, h = 845, aci = 1, kazan = false, video = true },
            new Sahnem { ad = "c_kayip_once", zemin = 1, turnuva = -1, tur = 0, w = 390, h = 845, aci = 1, kazan = false, once = true },
            new Sahnem { ad = "d_se_galibiyet", zemin = 2, turnuva = -1, tur = 5, w = 375, h = 667, aci = 0, kazan = true },
            new Sahnem { ad = "e_se_kayip", zemin = 2, turnuva = -1, tur = 0, w = 375, h = 667, aci = 1, kazan = false, takim = 3 },
            new Sahnem { ad = "f_promax_final", zemin = 0, turnuva = -3, tur = 2, w = 440, h = 956, aci = 0, kazan = true, final = true, takim = 5 },
            new Sahnem { ad = "g_ipad_final", zemin = 0, turnuva = -4, tur = 1, w = 768, h = 1024, aci = 1, kazan = true, final = true },
            new Sahnem { ad = "h_raket_cevirme", zemin = 1, turnuva = -1, tur = 4, w = 390, h = 845, aci = 0, kazan = true, takim = 3 },
            new Sahnem { ad = "i_promax_kayip", zemin = 0, turnuva = -1, tur = 0, w = 440, h = 956, aci = 0, kazan = false },
            new Sahnem { ad = "j_hareket_azalt", zemin = 0, turnuva = -1, tur = 0, w = 390, h = 845, aci = 1, kazan = true, azalt = true },
            // En dar ve en geniş ekranda kayıp: "MAÇ" bandı, tek satır skor tablosu ve kayıp kartı arka arkaya gelir (2026-12-31).
            new Sahnem { ad = "k_320_kayip", zemin = 0, turnuva = -1, tur = 0, w = 320, h = 568, aci = 1, kazan = false },
            new Sahnem { ad = "l_ipad_kayip", zemin = 1, turnuva = -1, tur = 0, w = 768, h = 1024, aci = 0, kazan = false },
        };
        static readonly float[] ANLAR = { .08f, .27f, .6f, 1.02f, 1.32f, 1.85f, 2.05f, 2.45f, 2.75f, 3.4f, 4.4f };

        string dir, sahne; GameRoot root; readonly StringBuilder rap = new StringBuilder(); System.Random rng; int[] ilkGiyim; bool yaz; int kare, no; StreamWriter ses; Texture2D tex;
        readonly HashSet<string> wav = new HashSet<string>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            var a = System.Environment.GetCommandLineArgs(); string d = null; for (int i = 0; i < a.Length - 1; i++) if (a[i] == "-tsmacsonu") d = a[i + 1];
            if (d == null) return; var g = new GameObject("mac_sonu_turu"); g.AddComponent<MacSonuTuru>().dir = d; DontDestroyOnLoad(g);
        }
        void Awake() { QualitySettings.vSyncCount = 0; Application.targetFrameRate = -1; Time.captureFramerate = 30; Saat.Sabit = true; SporcuView.HepTam = true; }   // içten geçme tam ağda ölçülür

        void Bot(Match M)
        {
            if (M.faz == Faz.Servis && M.Servisci == 0 && M.ServisHazir) M.SwipeServe(new SwipeInput { dx = (float)(rng.NextDouble() * 120 - 60), dy = -160, speed = 1.7f, dist = 186, ms = 120 });
            if (M.faz == Faz.Ralli && M.sonVuran == 1 && M.HitWindow() && (float.IsNaN(M.BenKalan) || M.BenKalan <= .02f)) M.SwipeShot(new SwipeInput { dx = (float)(rng.NextDouble() * 180 - 90), dy = -146, speed = 1.33f, dist = 200, ms = 150 });
        }

        static int Turnuva(int k)
        { var hedef = k == -2 ? Sahne.Gece : k == -3 ? Sahne.Salon : Sahne.Istanbul; for (int i = 0; i < Kariyer.T.Length; i++) if (Kariyer.T[i].sahne == hedef) return i; return 0; }

        IEnumerator Start()
        {
            Directory.CreateDirectory(dir); ses = new StreamWriter(Path.Combine(dir, "ses.csv")); ses.WriteLine("sahne,kare,klip,ses,perde"); His.SesKaydi = SesGeldi;
            yield return null; root = FindFirstObjectByType<GameRoot>(); if (root == null) { File.WriteAllText(Path.Combine(dir, "rapor.txt"), "GameRoot yok\n"); Application.Quit(1); yield break; }
            GameRoot.Bot = Bot; rng = new System.Random(5); StartCoroutine(Yakala());
            Kayit.gecici = true; Kayit.Yukle(); Kayit.I.xp = 760; Kayit.I.top = 1240; Kayit.K.Yukle("1;0;0;0;0;0,0,0,0"); Hud.PtZorla = 1f;
            root.AcilisKapat(); yield return Gec(1f);
            int a0 = Kamera.Aci;
            foreach (var s in S) { yield return Oyna(s); File.WriteAllText(Path.Combine(dir, "rapor.txt"), rap.ToString()); }
            Kamera.AciAyarla(a0); ses.Close(); rap.AppendLine("macsonu bitti"); File.WriteAllText(Path.Combine(dir, "rapor.txt"), rap.ToString()); Application.Quit(0);
        }

        IEnumerator Oyna(Sahnem s)
        {
            sahne = s.ad; kare = no = 0; SonCekim.Kapali = s.once; Kamera.AciAyarla(s.aci); Kamera.HareketAzaltAyarla(s.azalt); Screen.SetResolution(s.w, s.h, false); yield return Gec(.3f);
            int n = 0; for (int i = 0; i < Kayit.P.Length; i++) if (Kayit.P[i].kat == Kategori.Sevinc && n++ == s.tur) Kayit.giyili[(int)Kategori.Sevinc] = i;
            if (ilkGiyim == null) ilkGiyim = (int[])Kayit.giyili.Clone(); for (int k = 0; k < (int)Kategori.Sevinc; k++) Kayit.giyili[k] = ilkGiyim[k];
            if (s.takim > 0) for (int i = 0; i < Kayit.P.Length; i++) if (Kayit.P[i].takim == s.takim) Kayit.giyili[(int)Kayit.P[i].kat] = i;
            root.Giydir(Kayit.giyili); int kim = s.kazan ? 0 : 1; Match M = null;
            for (int d = 0; d < 8; d++)
            {
                if (s.turnuva < -1) root.TurnuvaSahne(Turnuva(s.turnuva)); else root.ZeminSec(s.zemin);
                if (root.Men.Acik) root.MacaGir(); yield return null; M = root.Mac; M.o.final = s.final; M.TurMacSayisi(kim); yield return Gec(.5f);
                for (float t = 0; t < 40f && !M.skor.MacBitti; t += 1f / 30f)
                {
                    if (s.video && !yaz && M.faz == Faz.Ralli && M.ralli >= 1) { Directory.CreateDirectory(Path.Combine(dir, "video_" + s.ad)); kare = 0; yaz = true; }
                    // Sayı kazananın vuruşu karşı yarıda sekip geçince biter: gerçek bir "yetişemedi" sayısı gibi görünür.
                    if (M.faz == Faz.Ralli && M.ralli >= 3 && M.sonVuran == kim && (kim == 0 ? M.b.y < 1.5f : M.b.y > Court.L - 1.5f)) M.TurSayi(kim);
                    if (M.skor.MacBitti) break;
                    if (M.faz == Faz.Servis && (M.skor.MacNoktaMaske & (1 << kim)) == 0) M.TurMacSayisi(kim);
                    yield return null;
                }
                if (M.skor.MacBitti && M.skor.MacKazanan == kim) break; yaz = false;
            }
            if (M == null || !M.skor.MacBitti || M.skor.MacKazanan != kim) { rap.AppendLine("SAHNE " + s.ad + ": maç sonu yakalanamadı"); yaz = false; yield break; }
            rap.AppendLine("SAHNE " + s.ad + " " + s.w + "x" + s.h + " aci " + Kadraj.ACILAR[s.aci].ad + " kort " + M.zemin.ad + " sevinc " + s.tur + " kazan " + s.kazan + " final " + s.final + " sure " + M.MacSonuSure.ToString("0.0"));
            SporcuView ben = null, rakip = null; foreach (var v in root.GetComponentsInChildren<SporcuView>(true)) if (v.gameObject.name == "ben") ben = v; else rakip = v;
            var son = new WaitForEndOfFrame(); int an = 0; float gercek = 0f, bitti = 0f, oncekiT = -1f; SonPlan plan = SonPlan.Genel; Olcum o = new Olcum(); int cakN = 0, cakKare = 0, panelKare = 0, panelHud = 0, panelEtiket = 0; string cak = "";
            while (bitti < 1.3f)
            {
                yield return son;
                gercek += 1f / 30f; float t = M.MacSonuT; bool panel = M.faz == Faz.Bitti; if (panel) { if (bitti == 0f) rap.AppendLine("  maç sonu ekranı: sayıdan " + gercek.ToString("0.00") + " gerçek sn sonra"); bitti += 1f / 30f; }
                var p = SonCekim.Plan(M); if (p != plan) { Yaz(plan, o, s); o = new Olcum(); plan = p; rap.AppendLine("  kesme " + p + " t " + t.ToString("0.00") + " gerçek " + gercek.ToString("0.00") + " zamanK " + M.zamanK.ToString("0.00")); }
                var sv = plan == SonPlan.RakipYakin || plan == SonPlan.Genel && kim == 1 ? rakip : ben; var nrd = new StringBuilder(); Rect g, r;
                int ic = IctenOlc.Olc(sv, root.Cam, nrd, out g, out r);
                o.n++; o.ust = Mathf.Max(o.ust, g.yMax); o.alt = Mathf.Min(o.alt, g.yMin); o.sol = Mathf.Min(o.sol, g.xMin); o.sag = Mathf.Max(o.sag, g.xMax); o.boy = Mathf.Max(o.boy, g.height); o.boyAz = Mathf.Min(o.boyAz, g.height);
                o.rust = Mathf.Max(o.rust, r.yMax); o.rsol = Mathf.Min(o.rsol, r.xMin); o.rsag = Mathf.Max(o.rsag, r.xMax);
                if (ic > 0) { o.icKare++; if (ic > o.ic) { o.ic = ic; o.icNerede = "t " + t.ToString("0.00") + " " + nrd; } }
                var hud = root.HudG; var b = hud.BantAlan;
                if (hud.BantT >= 0f && b.height > 1f) { var bas = Bas(sv, s.w, s.h); if (bas.Overlaps(b)) o.bant++; o.bantAlt = Mathf.Max(o.bantAlt, b.yMax); o.basUst = Mathf.Min(o.basUst, bas.yMin); }
                if (plan != SonPlan.Genel) o.hud = Mathf.Min(o.hud, hud.Yalin);
                // Maç bitince göstergeler: panel açılana kadar bant, tablo ve çizgi yazısı birbirine değmez; panel açıkken hiçbiri çizilmez.
                var et = root.HisG.EtiketAlan; bool hudAcik = hud.Kok.resolvedStyle.display != DisplayStyle.None;
                if (panel) { if (root.Men.Acik) { panelKare++; if (hudAcik) panelHud++; if (et.height > 0f) panelEtiket++; } }
                else { cakKare++; string c = hud.CakismaRaporu(); if (!c.StartsWith("çakışma yok") || et.height > 0f && hud.BantT >= 0f && et.Overlaps(b)) { cakN++; if (cak == "") cak = " (t " + t.ToString("0.00") + " " + c + ", yazı " + et + ")"; } }
                if (an < ANLAR.Length && t >= ANLAR[an] && !panel) { while (an < ANLAR.Length && t >= ANLAR[an]) an++; float isik = Yuz(sv, s.w, s.h); if (plan != SonPlan.Genel && isik >= 0f) o.isik = Mathf.Min(o.isik, isik); Png(s.ad + "_" + (no++).ToString("00") + "_" + plan + "_" + (t * 100f).ToString("000")); }
                if (bitti >= 1.2f) { Png(s.ad + "_" + (no++).ToString("00") + "_panel"); break; }
                oncekiT = t; yield return null;
            }
            string mc = root.Men.TurCakisma(); bool iyi = cakN == 0 && panelKare > 0 && panelHud <= 1 && panelEtiket == 0 && mc == "taşma yok";   // panelin açıldığı ilk karede yerleşim henüz eski
            rap.AppendLine((iyi ? "  tamam" : s.once ? "  önce (çekim kapalı, oyunda yok)" : "  BULGU") + " gösterge: " + cakKare + " karede çakışan " + cakN + cak + " | panel " + panelKare + " kare, gösterge açık " + panelHud + ", vuruş yazısı açık " + panelEtiket + ", panel " + mc);
            Yaz(plan, o, s); yaz = false; Kamera.HareketAzaltAyarla(false); SonCekim.Kapali = false; yield return Gec(.2f);
        }

        class Olcum { public int n, icKare, ic, bant; public float ust = -9, alt = 9, sol = 9, sag = -9, boy, boyAz = 9, rust = -9, rsol = 9, rsag = -9, hud = 1, bantAlt, basUst = 9999, isik = 9999; public string icNerede = ""; }
        void Yaz(SonPlan p, Olcum o, Sahnem s)
        {
            if (o.n == 0) return;
            rap.AppendLine("  plan " + p + " kare " + o.n + " gövde boyu %" + (o.boyAz * 100).ToString("0") + "–" + (o.boy * 100).ToString("0") + " üst " + o.ust.ToString("0.00") + " alt " + o.alt.ToString("0.00") + " yan " + o.sol.ToString("0.00") + ".." + o.sag.ToString("0.00")
                + " raket üst " + o.rust.ToString("0.00") + " yan " + o.rsol.ToString("0.00") + ".." + o.rsag.ToString("0.00") + " | içten " + (o.icKare == 0 ? "yok" : o.icKare + " kare, en çok " + o.ic + " (" + o.icNerede.Trim() + ")")
                + " | bant×yüz " + (o.bantAlt <= 0 ? "bant yok" : (o.bant == 0 ? "yok" : o.bant + " KARE") + " (bant altı " + o.bantAlt.ToString("0") + ", baş üstü " + o.basUst.ToString("0") + ")") + (p != SonPlan.Genel ? " hud sönük ≥" + o.hud.ToString("0.0") : "") + (o.isik < 999f ? " | yüz ışığı ≥" + o.isik.ToString("0") + "/255" : ""));
        }
        // Yüz kutusu (panel pikseli, y aşağı): baş kemiğinin çevresi, saç dahil.
        Rect Bas(SporcuView sv, int w, int h)
        {
            Transform b = null; foreach (var t in sv.Model.GetComponentsInChildren<Transform>(true)) if (t.name == "head") { b = t; break; }
            if (b == null) return Rect.zero; var c = root.Cam; Vector3 m = b.position, r = c.transform.right * .13f; Vector3 u = c.WorldToScreenPoint(m + Vector3.up * .24f), a = c.WorldToScreenPoint(m - Vector3.up * .06f), l = c.WorldToScreenPoint(m - r), g = c.WorldToScreenPoint(m + r);
            return Rect.MinMaxRect(l.x, h - u.y, g.x, h - a.y);
        }

        // Yüzün parlaklığı: yüz kutusunun alt-orta bölümündeki (saç ve bant dışarıda) piksellerin ortancası, 0–255. Oyuncu kameraya sırtını
        // dönükse −1. Yalnız kare çekilirken okunur; değer plan başına en karanlık karedir.
        float Yuz(SporcuView sv, int w, int h)
        {
            if (Vector3.Dot(sv.transform.forward, root.Cam.transform.position - sv.Model.position) <= 0f) return -1f;
            var b = Bas(sv, w, h); Oku(); int x0 = Mathf.RoundToInt(b.x + b.width * .3f), x1 = Mathf.RoundToInt(b.xMax - b.width * .3f), y0 = Mathf.RoundToInt(b.y + b.height * .55f), y1 = Mathf.RoundToInt(b.y + b.height * .85f);
            var l = new List<float>(); for (int y = Mathf.Max(0, y0); y < Mathf.Min(h, y1); y++) for (int x = Mathf.Max(0, x0); x < Mathf.Min(w, x1); x++) l.Add(tex.GetPixel(x, h - 1 - y).grayscale * 255f);
            if (l.Count == 0) return -1f; l.Sort(); return l[l.Count / 2];
        }

        void Oku() { if (tex == null || tex.width != Screen.width || tex.height != Screen.height) { if (tex != null) Destroy(tex); tex = new Texture2D(Screen.width, Screen.height, TextureFormat.RGB24, false); } tex.ReadPixels(new Rect(0, 0, Screen.width, Screen.height), 0, 0); tex.Apply(); }
        void Png(string ad) { Oku(); File.WriteAllBytes(Path.Combine(dir, ad + ".png"), tex.EncodeToPNG()); }
        IEnumerator Yakala()
        {
            var son = new WaitForEndOfFrame();
            while (true) { yield return son; if (!yaz) continue; Oku(); kare++; File.WriteAllBytes(Path.Combine(dir, "video_" + sahne, kare.ToString("00000") + ".jpg"), tex.EncodeToJPG(93)); }
        }
        IEnumerator Gec(float sn) { int n = Mathf.CeilToInt(sn * 30f); for (int i = 0; i < n; i++) yield return null; }
        void SesGeldi(AudioClip c, float vol, float pitch)
        {
            if (c == null || !yaz) return; string ad = c.name; if (wav.Add(ad)) VideoTuru.WavYaz(c, Path.Combine(dir, "ses_" + ad + ".wav"));
            ses.WriteLine(sahne + "," + kare + "," + ad + "," + vol.ToString("0.000", CultureInfo.InvariantCulture) + "," + pitch.ToString("0.000", CultureInfo.InvariantCulture));
        }
    }
}
