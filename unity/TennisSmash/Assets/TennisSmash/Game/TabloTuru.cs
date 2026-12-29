// GEÇİCİ deneme turu (birleştirilmez): skor tablosu ve MAÇ yazısı için seçenekler. -tstablo <klasör>
using System.Collections;
using System.Globalization;
using System.IO;
using System.Text;
using TennisSmash.Core;
using UnityEngine;

namespace TennisSmash.Game
{
    public class TabloTuru : MonoBehaviour
    {
        string dir; GameRoot root; readonly System.Random rng = new System.Random(5); bool tut;
        readonly StringBuilder rap = new StringBuilder();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            var a = System.Environment.GetCommandLineArgs(); string d = null; for (int i = 0; i < a.Length - 1; i++) if (a[i] == "-tstablo") d = a[i + 1];
            if (d == null) return; var g = new GameObject("tablo_turu"); g.AddComponent<TabloTuru>().dir = d; DontDestroyOnLoad(g);
        }
        void Awake() { QualitySettings.vSyncCount = 0; Application.targetFrameRate = -1; Time.captureFramerate = 30; Saat.Sabit = true; }
        void Bot(Match M)
        {
            if (!tut && M.faz == Faz.Servis && M.Servisci == 0 && M.ServisHazir) M.SwipeServe(new SwipeInput { dx = (float)(rng.NextDouble() * 120 - 60), dy = -160, speed = 1.7f, dist = 186, ms = 120 });
            if (M.faz == Faz.Ralli && M.sonVuran == 1 && M.HitWindow() && (float.IsNaN(M.BenKalan) || M.BenKalan <= .02f)) M.SwipeShot(new SwipeInput { dx = (float)(rng.NextDouble() * 180 - 90), dy = -146, speed = 1.33f, dist = 200, ms = 150 });
        }
        static string F(float v) { return v.ToString("0", CultureInfo.InvariantCulture); }
        static string F(Rect r) { return F(r.x) + "," + F(r.y) + "," + F(r.width) + "," + F(r.height); }
        Rect Rakip() { float x = root.Mac.op.gx, y = root.Mac.op.gy; var a = root.Cam.WorldToScreenPoint(Kit.W(x, y, 0f)); var b = root.Cam.WorldToScreenPoint(Kit.W(x, y, 1.9f)); float w = (b.y - a.y) * .45f; return new Rect(a.x - w * .5f, Screen.height - b.y, w, b.y - a.y); }
        static float Ort(Rect b, Rect o) { float w = Mathf.Min(b.xMax, o.xMax) - Mathf.Max(b.x, o.x), h = Mathf.Min(b.yMax, o.yMax) - Mathf.Max(b.y, o.y); return w > 0f && h > 0f ? w * h / (o.width * o.height) : 0f; }
        float OrtaY() { return Screen.height - root.Cam.WorldToScreenPoint(Kit.W(Court.MID, Court.NET + Court.SERVIS * .5f, 0f)).y; }
        readonly Lisan[] dil = { Lisan.Turkce, Lisan.Ingilizce }; readonly string[] dn = { "tr", "en" };

        IEnumerator Start()
        {
            Directory.CreateDirectory(dir); yield return null; root = FindFirstObjectByType<GameRoot>();
            GameRoot.Bot = Bot; Kayit.gecici = true; Kayit.Yukle(); Kayit.I.xp = 760; Kayit.I.mac = 7; Kayit.G.Tohum(7, 4, 0); Hud.PtZorla = 1f; root.AcilisKapat(); yield return Gec(1f); int a0 = Kamera.Aci;
            int[,] B = { { 320, 568, 0, 0 }, { 390, 844, 47, 34 }, { 440, 956, 62, 34 }, { 375, 667, 0, 0 }, { 768, 1024, 24, 20 } };
            for (int b = 0; b < B.GetLength(0); b++)
            {
                int w = B[b, 0], h = B[b, 1]; Hud.GuvenliZorla = new Rect(0f, B[b, 3], w, h - B[b, 2] - B[b, 3]); Kamera.AciAyarla(1); Screen.SetResolution(w, h, false); yield return Gec(.3f); string ad = w + "";
                root.MacaGir(); yield return Gec(.3f); bool sv = false, rl = false; Match M; int n = 0; int[] ortu = new int[2];
                Rect[] tb = new Rect[2]; for (int s = 0; s < 2; s++) { root.HudG.DeneTablo(s, 0, 0f); yield return null; yield return null; tb[s] = root.HudG.TabloYer; } root.HudG.DeneTablo(0, 0, 0f);
                for (int f = 0; f < 6000 && !(sv && rl && n >= 900); f++)
                {
                    yield return null; M = root.Mac; if (M.faz == Faz.Bitti || M.skor.MacBitti) { yield return Gec(5f); root.MacaGir(); yield return Gec(.3f); continue; }
                    if (M.faz != Faz.Servis && M.faz != Faz.Ralli) continue; var r = Rakip(); n++; for (int s = 0; s < 2; s++) if (Ort(tb[s], r) > .1f) ortu[s]++;
                    bool s1 = !sv && M.faz == Faz.Servis && M.Servisci == 0 && M.ServisHazir, r1 = !rl && M.faz == Faz.Ralli && M.ralli >= 2 && (Ort(tb[0], r) > .85f || n > 700 && Ort(tb[0], r) > .3f || n > 1500); if (!s1 && !r1) continue; if (s1) sv = true; else rl = true;
                    yield return Seri(ad + (s1 ? "_servis" : "_ralli"), false);
                }
                rap.AppendLine(ad + ": kare " + n + ", rakibi örten bugün " + ortu[0] + ", tek satır " + ortu[1] + " | tablo bugün " + F(tb[0]) + ", tek satır " + F(tb[1]) + " | servis " + sv + " ralli " + rl); Yaz();
                // Maç kaybı: MacSonuTuru yöntemi.
                for (int d = 0; d < 8; d++)
                {
                    if (root.Men.Acik) root.MacaGir(); yield return null; M = root.Mac; if (M.faz == Faz.Bitti) { yield return Gec(1f); continue; } M.TurMacSayisi(1); yield return Gec(.5f);
                    for (float t = 0; t < 40f && !M.skor.MacBitti; t += 1f / 30f)
                    {
                        if (M.faz == Faz.Ralli && M.ralli >= 3 && M.sonVuran == 1 && M.b.y > Court.L - 1.5f) M.TurSayi(1); if (M.skor.MacBitti) break;
                        if (M.faz == Faz.Servis && (M.skor.MacNoktaMaske & 2) == 0) M.TurMacSayisi(1); yield return null;
                    }
                    if (M.skor.MacBitti && M.skor.MacKazanan == 1) break; yield return Gec(6f);
                }
                M = root.Mac; if (!M.skor.MacBitti || M.skor.MacKazanan != 1) { rap.AppendLine(ad + ": maç kaybı yakalanamadı"); Yaz(); continue; }
                int g = 0; for (; g < 60 && M.MacSonuT < .13f; g++) yield return null;
                rap.AppendLine(ad + " maç kaybı t " + M.MacSonuT.ToString("0.00") + " plan " + SonCekim.Plan(M) + " bant " + F(root.HudG.BantAlan) + " rakip " + F(Rakip()) + " örtü " + Ort(root.HudG.BantAlan, Rakip()).ToString("0.00"));
                yield return Seri(ad + "_mac", true); int k = 0; for (; k < 90 && (SonCekim.Plan(M) == SonPlan.Genel || M.MacSonuT < .32f); k++) yield return null;
                yield return Seri(ad + "_yakin", true); rap.AppendLine(ad + " genel plan kare " + (g + k)); Yaz(); yield return Gec(9f);
            }
            Kamera.AciAyarla(a0); rap.AppendLine("tablo bitti"); Yaz(); Application.Quit(0);
        }
        // Aynı an, seçenekler: 0 bugün, 1 tek satır tablo + bant ortada, 2 saydam tablo + bant gizli, 3 tek satır tablo + bant bugünkü yerinde.
        IEnumerator Seri(string ad, bool mac)
        {
            root.enabled = false; string rk = root.Mac.stil.ad;
            for (int d = 0; d < 2; d++)
            {
                Dil.Secili = dil[d];
                for (int s = 0; s < 4; s++) { root.HudG.DeneTablo(s == 3 ? 1 : s, s == 3 ? 0 : s, OrtaY()); if (mac) root.HudG.DeneBantYazi(Dil.T("MAÇ"), Dil.F("Maç · {0}", rk)); yield return null; root.HudG.DeneTablo(s == 3 ? 1 : s, s == 3 ? 0 : s, OrtaY()); yield return null; yield return Cek(ad + "_" + dn[d] + "_" + s); }
            }
            Dil.Secili = Lisan.Turkce; root.HudG.DeneTablo(0, 0, 0f); root.enabled = true;
        }
        void Yaz() { File.WriteAllText(Path.Combine(dir, "rapor.txt"), rap.ToString()); }
        IEnumerator Gec(float sn) { for (int i = 0, n = Mathf.CeilToInt(sn * 30f); i < n; i++) yield return null; }
        IEnumerator Cek(string ad)
        {
            yield return new WaitForEndOfFrame(); var t = new Texture2D(Screen.width, Screen.height, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, Screen.width, Screen.height), 0, 0); t.Apply();
            File.WriteAllBytes(Path.Combine(dir, ad + ".png"), t.EncodeToPNG()); Destroy(t);
        }
    }
}
