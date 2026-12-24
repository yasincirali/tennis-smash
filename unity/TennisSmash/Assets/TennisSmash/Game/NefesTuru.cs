// Nefes turu (2026-12-24, Core/Nefes.cs, SporcuView.Nefes.cs, NefesGosterge.cs). Uzun ekran turundan ayrı ve kısa: `-tsnefes <klasör>`.
// Saat kareye kilitli (CimTuru yöntemi). yasin'in kuralı: görsel işi farklı kameralarda ekran ölçümüyle doğrula, göstergeler çakışmasın.
//  • Kareler: gerçek uzun ralli, iki kamera × üç telefon boyu; aynı anda bütün gösterge yerleri art arda üç karede.
//  • Ölçüm: HUD çakışması (Hud.CakismaRaporu), nefesin ralliyle azalması, soluma açık / kapalı içten geçme (IctenOlc), sayı arası dolum.
//  • Video: `-tsnefesvideo 1` ile bir uzun rallinin başından sonraki servise jpg dizisi (iş akışı MP4 yapar).
// Uzun ralli kolay gelsin diye rakibin hatası düşürülür (Style.hata); kurallar ve görünüm oyunun kendisidir. Yalnız argümanla açılır.
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using TennisSmash.Core;
using UnityEngine;

namespace TennisSmash.Game
{
    public class NefesTuru : MonoBehaviour
    {
        string dir; bool video; GameRoot root; readonly StringBuilder rap = new StringBuilder(); readonly System.Random rng = new System.Random(21); int bulgu, kare; Texture2D tex; bool yaz;
        static readonly int[] W = { 390, 375, 440 }, H = { 845, 667, 956 }; static readonly string[] ACI = { "genis", "yayin" };

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            var a = System.Environment.GetCommandLineArgs(); string d = null; bool v = false; for (int i = 0; i < a.Length - 1; i++) { if (a[i] == "-tsnefes") d = a[i + 1]; if (a[i] == "-tsnefesvideo") v = true; }
            if (d == null) return; var g = new GameObject("nefes_turu"); var n = g.AddComponent<NefesTuru>(); n.dir = d; n.video = v; DontDestroyOnLoad(g);
        }
        void Awake() { QualitySettings.vSyncCount = 0; Application.targetFrameRate = -1; Time.captureFramerate = 30; Saat.Sabit = true; }

        void Bot(Match M)
        {
            M.stil.hata = .18f; M.stil.hucum = .1f;
            if (M.faz == Faz.Servis && M.Servisci == 0 && M.ServisHazir) M.SwipeServe(new SwipeInput { dx = (float)(rng.NextDouble() * 80 - 40), dy = -160, speed = 1.2f, dist = 186, ms = 120 });
            if (M.faz == Faz.Ralli && M.sonVuran == 1 && M.HitWindow() && (float.IsNaN(M.BenKalan) || M.BenKalan <= .02f)) M.SwipeShot(new SwipeInput { dx = (float)(rng.NextDouble() * 200 - 100), dy = -146, speed = 1.33f, dist = 200, ms = 150 });
        }

        IEnumerator Start()
        {
            Directory.CreateDirectory(dir); yield return null; root = FindFirstObjectByType<GameRoot>(); if (root == null) { File.WriteAllText(Path.Combine(dir, "rapor.txt"), "GameRoot yok\n"); Application.Quit(1); yield break; }
            GameRoot.Bot = Bot; Kayit.gecici = true; Kayit.Yukle(); Kayit.I.xp = 760; Kayit.I.top = 1240; Kayit.I.mac = 7; Kayit.I.galibiyet = 4; Kayit.G.Tohum(7, 4, 0); Hud.PtZorla = 1f; NefesGosterge.Hemen = !video;
            root.AcilisKapat(); yield return Gec(1f); int a0 = Kamera.Aci; var yer0 = NefesGosterge.Yer;
            if (video) yield return Video();
            else
            {
                for (int a = 0; a < 2; a++) for (int b = 0; b < W.Length; b++) yield return Kareler(a, b);
                yield return Icten(false); yield return Icten(true); yield return Dolum(); yield return Yakin();
            }
            NefesGosterge.Yer = yer0; SporcuView.SolumaKapali = false; Kamera.AciAyarla(a0); rap.AppendLine("nefes bitti, bulgu " + bulgu); Yaz(); Application.Quit(0);
        }

        IEnumerator Basla(int a, int w, int h, int zemin) { Kamera.AciAyarla(a); Screen.SetResolution(w, h, false); yield return Gec(.3f); root.ZeminSec(zemin); if (root.Men.Acik) root.MacaGir(); yield return Gec(.4f); }
        // hedef vuruşa varan bir ralli bulunana kadar oyna; olmazsa son rallide kalır.
        IEnumerator RalliBul(int hedef)
        { for (float t = 0; t < 420f; t += 1f / 30f) { var M = root.Mac; if (M.faz == Faz.Bitti) { root.ZeminSec(1); if (root.Men.Acik) root.MacaGir(); } if (M.faz == Faz.Ralli && M.ralli >= hedef && !M.servis) yield break; yield return null; } }
        static string N(float v) { return v.ToString("0.00"); }

        IEnumerator Kareler(int a, int b)
        {
            yield return Basla(a, W[b], H[b], b); string et = ACI[a] + "_" + W[b]; int once = 0; bool az = true; float son = 1f;
            foreach (int hedef in new[] { 4, 12, 20 })
            {
                yield return RalliBul(hedef); var M = root.Mac;
                for (int f = 0; f < 60 && !(M.faz == Faz.Ralli && M.sonVuran == 0 && M.me.klipT > .5f && M.me.Surat < 1.5f); f++) yield return null;   // gövde vuruştan çıksın: soluma görünsün
                if (M.ralli < once || M.Nefes(0) > son + .05f) az = false; once = M.ralli; son = M.Nefes(0);
                rap.AppendLine(et + " ralli " + M.ralli + ": nefes ben " + N(M.Nefes(0)) + " rakip " + N(M.Nefes(1)) + ", yorgun " + N(M.Yorgun(0)) + " / " + N(M.Yorgun(1)));
                for (int y = 0; y < 4; y++)
                {
                    if (hedef == 4 && y == 0) continue; NefesGosterge.Yer = (NefesYer)y; yield return null; yield return null; yield return Cek(et + "_r" + hedef + "_" + (NefesYer)y);
                    string c = root.HudG.CakismaRaporu(); if (y > 0) Say(c.StartsWith("çakışma yok"), et + " r" + hedef + " " + (NefesYer)y + ": " + c);
                }
            }
            Say(az, et + ": nefes ralli uzadıkça azaldı");
        }

        // Aynı ölçü iki kez: soluma kapalı (bugünkü oyun) ve açık. Yalnız vuruş dışı kareler; yorgun ralli (≥ 12 vuruş).
        IEnumerator Icten(bool acik)
        {
            NefesGosterge.Yer = NefesYer.Zemin; SporcuView.SolumaKapali = !acik; yield return Basla(1, 390, 845, 1); int n = 0, ic = 0, enCok = 0, el = 0; string en = ""; float egil = 0f; var sb = new StringBuilder();
            for (int f = 0; f < 30 * 260 && n < 500; f++)
            {
                yield return new WaitForEndOfFrame(); var M = root.Mac; if (M.faz == Faz.Bitti) { root.ZeminSec(1); if (root.Men.Acik) root.MacaGir(); yield return null; continue; }
                if (M.faz == Faz.Ralli && M.ralli >= 12 && f % 2 == 0) for (int t = 0; t < 2; t++)
                {
                    var a = t == 0 ? M.me : M.op; if (a.klipT < .6f) continue; var sv = (t == 0 ? root.Ben : root.Rakip).Sporcu; Rect g, r; sb.Length = 0;
                    int k = IctenOlc.Olc(sv, root.Cam, sb, out g, out r); n++; el += IctenOlc.El > 0 ? 1 : 0; if (k > 0) { ic++; if (k > enCok) { enCok = k; en = (t == 0 ? "ben " : "rakip ") + sb; } } egil = Mathf.Max(egil, sv.SolukGuc);
                }
                yield return null;
            }
            if (acik) Say(n > 100 && ic <= icKapali * n / Mathf.Max(1, nKapali) + n / 100, "içten geçme soluma açık: " + ic + "/" + n + " kare, en çok " + enCok + " (" + en.Trim() + "), el " + el + ", soluma gücü en çok " + N(egil));
            else { icKapali = ic; nKapali = n; rap.AppendLine("içten geçme soluma kapalı: " + ic + "/" + n + " kare, en çok " + enCok + " (" + en.Trim() + ")"); }
        }
        int icKapali, nKapali;

        // Soluma yakından ve oyun kamerasında kaç nokta: yorgun rallide oyuncum dururken (≥ 1,1 sn) göğüs–leğen uzaklığının ekrandaki oynaması.
        IEnumerator Yakin()
        {
            NefesGosterge.Yer = NefesYer.Zemin; yield return Basla(1, 390, 845, 1); Directory.CreateDirectory(Path.Combine(dir, "yakin")); int no = 0; var cam = root.Cam; float enAz = 9999f, enCok = -9999f, enBuyuk = 0f; int dur = 0;
            for (int f = 0; f < 30 * 200 && no < 150; f++)
            {
                yield return new WaitForEndOfFrame(); var M = root.Mac; if (M.faz == Faz.Bitti) { root.ZeminSec(1); if (root.Men.Acik) root.MacaGir(); yield return null; continue; }
                if (M.faz != Faz.Ralli || M.ralli < 16) { dur = 0; yield return null; continue; }
                var sv = root.Ben.Sporcu; Transform g = null, p = null; foreach (var t in sv.Model.GetComponentsInChildren<Transform>()) { if (t.name == "neck_01") g = t; else if (t.name == "pelvis") p = t; }
                float fark = cam.WorldToScreenPoint(g.position).y - cam.WorldToScreenPoint(p.position).y; bool sakin = M.me.Surat < .3f && M.me.klipT > .6f && M.sonVuran == 0;
                if (!sakin) { dur = 0; enAz = 9999f; enCok = -9999f; } else if (++dur > 6) { enAz = Mathf.Min(enAz, fark); enCok = Mathf.Max(enCok, fark); enBuyuk = Mathf.Max(enBuyuk, enCok - enAz); }
                var p0 = cam.transform.position; var r0 = cam.transform.rotation; float f0 = cam.fieldOfView; var m = Kit.W(M.me.gx, M.me.gy, 0f) + new Vector3(0f, 1f, 0f);
                cam.transform.position = m + new Vector3(1.6f, .6f, 5.2f); cam.transform.rotation = Quaternion.LookRotation(m - cam.transform.position); cam.fieldOfView = 26f;
                var rt = RenderTexture.GetTemporary(420, 480, 24, RenderTextureFormat.ARGB32); cam.targetTexture = rt; cam.Render(); var ak = RenderTexture.active; RenderTexture.active = rt; var tx = new Texture2D(420, 480, TextureFormat.RGB24, false); tx.ReadPixels(new Rect(0, 0, 420, 480), 0, 0); tx.Apply(); RenderTexture.active = ak; cam.targetTexture = null; RenderTexture.ReleaseTemporary(rt);
                File.WriteAllBytes(Path.Combine(dir, "yakin", (++no).ToString("00000") + ".jpg"), tx.EncodeToJPG(90)); Destroy(tx); cam.transform.position = p0; cam.transform.rotation = r0; cam.fieldOfView = f0; yield return null;
            }
            rap.AppendLine("soluma oyun kamerasında: göğüs–leğen oynaması en çok " + enBuyuk.ToString("0.0") + " nokta (Yayın, 390 nokta genişlik), " + no + " yakın kare"); Yaz();
        }

        IEnumerator Dolum()
        {
            SporcuView.SolumaKapali = false; yield return Basla(1, 390, 845, 1); yield return RalliBul(14); var M = root.Mac; while (M.faz == Faz.Ralli) yield return null; float n0 = M.Nefes(0); bool deg = M.Degisim; int k = M.Kesme;
            for (int f = 0; f < 400 && M.Kesme == k && M.faz != Faz.Bitti; f++) yield return null; float bek = M.faz == Faz.Bitti ? n0 : deg ? 1f : 1f - (1f - n0) * Match.NEFES_KALAN;
            Say(M.faz == Faz.Bitti || Mathf.Abs(M.Nefes(0) - bek) < .08f, "sayı arası dolum: " + N(n0) + " → " + N(M.Nefes(0)) + " (beklenen " + N(bek) + ", taraf değişimi " + deg + ")");
        }

        IEnumerator Video()
        {
            yield return Basla(1, 390, 845, 1); Screen.SetResolution(624, 1352, false); Hud.PtZorla = 1.6f; yield return Gec(.6f); tex = new Texture2D(624, 1352, TextureFormat.RGB24, false); Directory.CreateDirectory(Path.Combine(dir, "video"));
            StartCoroutine(Yakala()); His.SesKaydi = SesGeldi; ses = new StreamWriter(Path.Combine(dir, "ses.csv")); ses.WriteLine("kare,klip,ses,perde");
            for (int d = 0; d < 14; d++)
            {   // sayı başında kayda gir; ralli 22'yi görmezse kareleri sil, sonraki sayı
                var M = root.Mac; for (int f = 0; f < 2000 && !(M.faz == Faz.Servis && M.ServisHazir); f++) { yield return null; M = root.Mac; if (M.faz == Faz.Bitti) { root.ZeminSec(1); if (root.Men.Acik) root.MacaGir(); } }
                kare = 0; olay.Clear(); yaz = true; int en = 0; while (M.faz == Faz.Servis) yield return null; while (M.faz == Faz.Ralli) { en = Mathf.Max(en, M.ralli); yield return null; }
                yield return Gec(2.4f); yaz = false; yield return null; if (en >= 22) { foreach (var o in olay) ses.WriteLine(o); rap.AppendLine("video: " + en + " vuruşluk ralli, " + kare + " kare"); break; }
                foreach (var f in Directory.GetFiles(Path.Combine(dir, "video"))) File.Delete(f);
            }
            ses.Close();
        }
        StreamWriter ses; readonly List<string> olay = new List<string>(); readonly HashSet<string> wav = new HashSet<string>();
        void SesGeldi(AudioClip c, float v, float p) { if (c == null || !yaz) return; if (wav.Add(c.name)) VideoTuru.WavYaz(c, Path.Combine(dir, "ses_" + c.name + ".wav")); var i = System.Globalization.CultureInfo.InvariantCulture; olay.Add(kare + "," + c.name + "," + v.ToString("0.000", i) + "," + p.ToString("0.000", i)); }
        IEnumerator Yakala() { while (true) { yield return new WaitForEndOfFrame(); if (!yaz) continue; tex.ReadPixels(new Rect(0, 0, tex.width, tex.height), 0, 0); kare++; File.WriteAllBytes(Path.Combine(dir, "video", kare.ToString("00000") + ".jpg"), tex.EncodeToJPG(92)); } }

        void Say(bool ok, string s) { if (!ok) bulgu++; rap.AppendLine((ok ? "tamam  " : "BULGU  ") + s); Yaz(); }
        void Yaz() { File.WriteAllText(Path.Combine(dir, "rapor.txt"), rap.ToString()); }
        IEnumerator Gec(float sn) { for (int i = 0, n = Mathf.CeilToInt(sn * 30f); i < n; i++) yield return null; }
        IEnumerator Cek(string ad)
        { yield return new WaitForEndOfFrame(); var t = new Texture2D(Screen.width, Screen.height, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, Screen.width, Screen.height), 0, 0); t.Apply(); File.WriteAllBytes(Path.Combine(dir, ad + ".png"), t.EncodeToPNG()); Destroy(t); }
    }
}
