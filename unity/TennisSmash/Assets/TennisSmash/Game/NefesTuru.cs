// Nefes turu (2026-12-24, Core/Nefes.cs, NefesGosterge.cs). Uzun ekran turundan ayrı ve kısa: `-tsnefes <klasör>`.
// Saat kareye kilitli (CimTuru yöntemi). yasin'in kuralı: görsel işi farklı kameralarda ekran ölçümüyle doğrula, göstergeler çakışmasın.
//  • Kareler: gerçek uzun ralli, iki kamera × üç telefon boyu; aynı anda göstergenin iki yeri art arda karede.
//  • Ölçüm (olcum.csv): uzun rallide her 4 karede bir iki oyuncunun gövde, raket, ayak, top, kort çizgisi ve gösterge yerleri; hangi yerin
//    neyi ne sıklıkta örttüğünü betik sayar. Ayrıca sayı arası dolum ve yorgun / dinç koşuda basan ayağın yerde kayması.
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

        float zorla = -1f;   // Kayma: nefes sabit
        void Bot(Match M)
        {
            M.stil.hata = .18f; M.stil.hucum = .1f; if (zorla >= 0f) { M.me.nefes = M.op.nefes = M.me.nefesH = M.op.nefesH = zorla; }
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
                yield return Dolum(); yield return Kayma();
            }
            NefesGosterge.Yer = yer0; Kamera.AciAyarla(a0); rap.AppendLine("nefes bitti, bulgu " + bulgu); Yaz(); Application.Quit(0);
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
                for (int y = 0; y < 2; y++) { if (hedef == 4 && y == 1) continue; NefesGosterge.Yer = (NefesYer)y; yield return null; yield return Cek(et + "_r" + hedef + "_" + (NefesYer)y); }
            }
            Say(az, et + ": nefes ralli uzadıkça azaldı"); yield return Olcum(a, b, 110);
        }

        static string S(float v) { return Mathf.RoundToInt(v).ToString(); }
        static string R(Rect r) { return S(r.x) + " " + S(r.y) + " " + S(r.width) + " " + S(r.height); }
        string P(float x, float y, float z) { var p = root.Cam.WorldToScreenPoint(Kit.W(x, y, z)); return S(p.x) + " " + S(Screen.height - p.y); }
        StreamWriter olc; int kesit;
        IEnumerator Olcum(int a, int b, int adet)
        {
            if (olc == null) { olc = new StreamWriter(Path.Combine(dir, "olcum.csv")); olc.WriteLine("kam,w,h,taraf,ralli,nefes,acik,klip,klipT,surat,kok,govde,raket,top,ayakAlti,basUstu,hud,kort"); }
            var i = System.Globalization.CultureInfo.InvariantCulture; int n = 0, no = 0; bool cekildi = false; var sb = new StringBuilder(); float w = Screen.width, h = Screen.height; NefesGosterge.Yer = NefesYer.Ayak;
            for (int f = 0; f < 30 * 240 && n < adet; f++)
            {
                yield return new WaitForEndOfFrame(); var M = root.Mac; if (M.faz == Faz.Bitti) { root.ZeminSec(b); if (root.Men.Acik) root.MacaGir(); yield return null; continue; }
                if (M.faz == Faz.Ralli && M.ralli >= 9 && f % 4 == 0)
                {
                    n++; string hud = root.HudG.Yerler().Replace(',', ' ');
                    string kort = P(0, 0, 0) + " " + P(Court.CW, 0, 0) + " " + P(0, Court.L, 0) + " " + P(Court.CW, Court.L, 0) + " " + P(0, Court.NET - Court.SERVIS, 0) + " " + P(Court.CW, Court.NET - Court.SERVIS, 0) + " " + P(0, Court.NET + Court.SERVIS, 0) + " " + P(Court.CW, Court.NET + Court.SERVIS, 0) + " " + P(Court.MID, Court.NET - Court.SERVIS, 0) + " " + P(Court.MID, Court.NET + Court.SERVIS, 0);
                    for (int t = 0; t < 2; t++)
                    {
                        var s = t == 0 ? M.me : M.op; var sv = (t == 0 ? root.Ben : root.Rakip).Sporcu; Rect g, r; sb.Length = 0; IctenOlc.Olc(sv, root.Cam, sb, out g, out r); var k = sv.transform.position; k.y = 0f; var kp = root.Cam.WorldToScreenPoint(k);
                        olc.WriteLine(ACI[a] + "," + S(w) + "," + S(h) + "," + t + "," + M.ralli + "," + s.nefes.ToString("0.00", i) + "," + (root.NefesG.Acik(t) ? 1 : 0) + "," + s.klip + "," + s.klipT.ToString("0.00", i) + "," + s.Surat.ToString("0.0", i) + "," + S(kp.x) + " " + S(h - kp.y)
                            + "," + S(g.xMin * w) + " " + S((1f - g.yMax) * h) + " " + S(g.width * w) + " " + S(g.height * h) + "," + S(r.xMin * w) + " " + S((1f - r.yMax) * h) + " " + S(r.width * w) + " " + S(r.height * h) + "," + P(M.gbx, M.gby, M.gbz) + "," + R(root.NefesG.Alan(t, NefesYer.Ayak)) + "," + R(root.NefesG.Alan(t, NefesYer.Bas)) + "," + hud + "," + kort);
                    }
                    // dip çizginin en gerisindeki an: alt göstergeyle buluşma
                    if (!cekildi && M.me.gy < -1.6f && no++ > 1) { cekildi = true; for (int y = 0; y < 2; y++) { NefesGosterge.Yer = (NefesYer)y; yield return null; yield return Cek(ACI[a] + "_" + W[b] + "_derin_" + (NefesYer)y); } NefesGosterge.Yer = NefesYer.Ayak; }
                }
                yield return null;
            }
            olc.Flush(); rap.AppendLine(ACI[a] + "_" + W[b] + ": " + n + " anlık ölçüm"); Yaz();
        }

        // Yorgunluk koşuyu yavaşlatır; ayak işi gidilen yolla döner (SporcuView), bu yüzden basan ayak yine yerde durmalı. Aynı ölçü dinç ve bitik nefesle:
        // koşarken (≥ 1,5 m/s) iki ayaktan yavaşının yerdeki hızı, koşu hızına oranı.
        IEnumerator Kayma()
        {
            var ort = new float[2, 2];
            for (int d = 0; d < 2; d++)
            {
                zorla = d == 0 ? 1f : .02f; yield return Basla(0, 390, 845, 1); var o = new List<float>(); var hz = new List<float>(); var once = new Vector3[2, 2]; var kem = new Transform[2, 2]; var mod = new Transform[2]; bool son = false;
                for (int f = 0; f < 30 * 150 && o.Count < 700; f++)
                {
                    yield return new WaitForEndOfFrame(); var M = root.Mac; if (M.faz == Faz.Bitti) { son = false; root.ZeminSec(1); if (root.Men.Acik) root.MacaGir(); yield return null; continue; }
                    for (int t = 0; t < 2; t++)
                    {
                        var sv = (t == 0 ? root.Ben : root.Rakip).Sporcu; if (mod[t] != sv.Model) { mod[t] = sv.Model; son = false; foreach (var x in sv.Model.GetComponentsInChildren<Transform>()) { if (x.name == "ball_l") kem[t, 0] = x; else if (x.name == "ball_r") kem[t, 1] = x; } }
                        float en = 99f; for (int k = 0; k < 2; k++) { var p = kem[t, k].position; var v = (p - once[t, k]) * 30f; v.y = 0f; en = Mathf.Min(en, v.magnitude); once[t, k] = p; }
                        float su = (t == 0 ? M.me : M.op).Surat; if (son && M.faz == Faz.Ralli && su > 1.5f) { o.Add(en / su); hz.Add(su); }
                    }
                    son = M.faz == Faz.Ralli; yield return null;
                }
                o.Sort(); hz.Sort(); ort[d, 0] = o.Count > 0 ? o[o.Count / 2] : 9f; ort[d, 1] = o.Count > 0 ? o[o.Count * 9 / 10] : 9f;
                rap.AppendLine("ayak kayması " + (d == 0 ? "dinç" : "bitik") + ": koşu hızının ortanca " + N(ort[d, 0]) + ", %90 " + N(ort[d, 1]) + " katı; hız ortanca " + N(hz.Count > 0 ? hz[hz.Count / 2] : 0f) + " m/s, " + o.Count + " örnek"); Yaz();
            }
            zorla = -1f; Say(ort[1, 0] <= ort[0, 0] + .05f && ort[1, 1] <= ort[0, 1] + .08f, "yorgun koşuda ayak dinç koşudan fazla kaymıyor");
        }

        IEnumerator Dolum()
        {
            yield return Basla(1, 390, 845, 1); yield return RalliBul(14); var M = root.Mac; while (M.faz == Faz.Ralli) yield return null; float n0 = M.Nefes(0); bool deg = M.Degisim; int k = M.Kesme;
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
