// GEÇİCİ deneme turu (birleştirilmez): ipucu kutusu için yer seçenekleri. -tsipucu <klasör>
// 1) her boy ve kamerada maç oynanır, her karede oyuncunun, rakibin ve topun ekrandaki yeri yazılır (yer.csv);
// 2) her seçenek, metin ve dil için kutunun yeri okunur (kutu.csv); 3) maç dondurulup aynı an her seçenekle çekilir.
using System.Collections;
using System.Globalization;
using System.IO;
using System.Text;
using TennisSmash.Core;
using UnityEngine;

namespace TennisSmash.Game
{
    public class IpucuTuru : MonoBehaviour
    {
        string dir; GameRoot root; readonly System.Random rng = new System.Random(5); bool tut;
        readonly StringBuilder yer = new StringBuilder("ekran,kamera,kare,faz,servisci,ben_x,ben_y,ben_w,ben_h,rakip_x,rakip_y,rakip_w,rakip_h,top_x,top_y,etiket_y0,etiket_y1,guc_x,guc_y,guc_w,guc_h,bant_y0,bant_y1\n"), kutu = new StringBuilder("ekran,kamera,dil,metin,secenek,x,y,w,h\n"), rap = new StringBuilder();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            var a = System.Environment.GetCommandLineArgs(); string d = null; for (int i = 0; i < a.Length - 1; i++) if (a[i] == "-tsipucu") d = a[i + 1];
            if (d == null) return; var g = new GameObject("ipucu_turu"); g.AddComponent<IpucuTuru>().dir = d; DontDestroyOnLoad(g);
        }
        void Awake() { QualitySettings.vSyncCount = 0; Application.targetFrameRate = -1; Time.captureFramerate = 30; Saat.Sabit = true; }
        void Bot(Match M)
        {
            if (!tut && M.faz == Faz.Servis && M.Servisci == 0 && M.ServisHazir) M.SwipeServe(new SwipeInput { dx = (float)(rng.NextDouble() * 120 - 60), dy = -160, speed = 1.7f, dist = 186, ms = 120 });
            if (M.faz == Faz.Ralli && M.sonVuran == 1 && M.HitWindow() && (float.IsNaN(M.BenKalan) || M.BenKalan <= .02f)) M.SwipeShot(new SwipeInput { dx = (float)(rng.NextDouble() * 180 - 90), dy = -146, speed = 1.33f, dist = 200, ms = 150 });
        }
        static string F(float v) { return v.ToString("0", CultureInfo.InvariantCulture); }
        static string Son(string s) { int i = s.IndexOf(". "); return i > 0 && i + 2 < s.Length ? s.Substring(i + 2) : s; }
        Rect Govde(float x, float y) { var a = root.Cam.WorldToScreenPoint(Kit.W(x, y, 0f)); var b = root.Cam.WorldToScreenPoint(Kit.W(x, y, 1.9f)); float w = (b.y - a.y) * .45f; return new Rect(a.x - w * .5f, Screen.height - b.y, w, b.y - a.y); }
        float EtiketY(bool ust) { var k = root.HisG == null ? default(Rect) : root.HisG.EtiketAlan; return ust ? k.yMin : k.yMax; }
        float OrtaY() { return Screen.height - root.Cam.WorldToScreenPoint(Kit.W(Court.MID, Court.NET + Court.SERVIS * .5f, 0f)).y; }

        IEnumerator Start()
        {
            Directory.CreateDirectory(dir); yield return null; root = FindFirstObjectByType<GameRoot>();
            GameRoot.Bot = Bot; Kayit.gecici = true; Kayit.Yukle(); Kayit.I.xp = 760; Kayit.I.mac = 7; Kayit.G.Tohum(7, 4, 0); Hud.PtZorla = 1f; root.AcilisKapat(); yield return Gec(1f); int a0 = Kamera.Aci;
            const string TARZ = "Sert vuruyor. Derin oyna, hata yapmasını bekle.", SERVIS = "Parmağını bas: top havalanır. Top tepedeyken kaydır.", RALLI = "Yukarı kaydır: topspin, hızlı: sert, aşağı: slice, kısa: drop. Yukarı itip durursan lob.", RALLI_K = "Yukarı kaydır: topspin.";
            int[,] B = { { 320, 568, 0, 0 }, { 375, 667, 0, 0 }, { 390, 844, 47, 34 }, { 440, 956, 62, 34 }, { 768, 1024, 24, 20 } }; var dil = new[] { Lisan.Turkce, Lisan.Ingilizce }; string[] dn = { "tr", "en" };
            for (int b = 0; b < B.GetLength(0); b++)
                for (int aci = 0; aci < 2; aci++)
                {
                    int w = B[b, 0], h = B[b, 1]; Hud.GuvenliZorla = new Rect(0f, B[b, 3], w, h - B[b, 2] - B[b, 3]); Kamera.AciAyarla(aci); Screen.SetResolution(w, h, false); yield return Gec(.3f);
                    tut = true; root.MacaGir(); yield return Gec(.3f); root.HudG.DeneKapat(); string et = w + "," + (aci == 1 ? "yayin" : "genis"), ad = w + (aci == 1 ? "_yayin" : "_genis");
                    // Kutunun yeri: duran karede.
                    for (int d = 0; d < 2; d++)
                    {
                        Dil.Secili = dil[d]; yield return null; yield return null; string[] mt = { TARZ, SERVIS, RALLI }, mn = { "tarz", "servis", "ralli" };
                        for (int m = 0; m < 3; m++) for (int s = 0; s < 4; s++)
                        {
                            string y = s < 3 ? Dil.T(mt[m]) : m == 2 ? Dil.T(RALLI_K) : Son(Dil.T(mt[m])); root.HudG.DeneIpucu(y, s, OrtaY()); yield return null; yield return null; var r = root.HudG.IpucuYer;
                            kutu.AppendLine(et + "," + dn[d] + "," + mn[m] + "," + s + "," + F(r.x) + "," + F(r.y) + "," + F(r.width) + "," + F(r.height));
                        }
                        root.HudG.DeneKapat();
                    }
                    // Aynı an, dört seçenek: servis (atış havadayken) ve ilk ralli topu bana gelirken.
                    Dil.Secili = Lisan.Turkce; tut = false; var M = root.Mac; bool sv = false, rl = false; int kare = 0;
                    for (int f = 0; f < 5000 && (kare < 900 || !sv || !rl); f++)
                    {
                        yield return null; M = root.Mac; if (M.faz == Faz.Bitti) break; root.HudG.DeneKapat();
                        bool servisAn = M.faz == Faz.Servis || M.faz == Faz.Ralli || M.faz == Faz.Ara; if (!servisAn) continue; kare++;
                        var me = root.HudG.sonOyuncu; var op = Govde(M.op.gx, M.op.gy); var t = root.Cam.WorldToScreenPoint(Kit.W(M.gbx, M.gby, M.gbz));
                        yer.AppendLine(et + "," + f + "," + M.faz + "," + M.Servisci + "," + F(me.x) + "," + F(me.y) + "," + F(me.width) + "," + F(me.height) + "," + F(op.x) + "," + F(op.y) + "," + F(op.width) + "," + F(op.height) + "," + F(t.x) + "," +  F(Screen.height - t.y) + "," + F(EtiketY(true)) + "," + F(EtiketY(false)) + "," + F(root.HudG.GucAlan.x) + "," + F(root.HudG.GucAlan.y) + "," + F(root.HudG.GucAlan.width) + "," + F(root.HudG.GucAlan.height) + "," + (root.HudG.BantCakisma() == "bant kapalı" ? "0,0" : F(root.HudG.BantAlan.yMin) + "," + F(root.HudG.BantAlan.yMax)));
                        bool s1 = !sv && M.faz == Faz.Servis && M.Servisci == 0 && M.ServisHazir, r1 = !rl && M.faz == Faz.Ralli && M.sonVuran == 1 && M.BenKalan < .45f && M.BenKalan > .2f && me.yMax > h * .8f;
                        if (!s1 && !r1) continue; if (s1) sv = true; else rl = true;
                        root.enabled = false;   // maç donar, görünüm aynı karede kalır
                        for (int d = 0; d < 2; d++)
                        {
                            Dil.Secili = dil[d]; 
                            for (int s = 0; s < 5; s++) { if (s == 4) { root.HudG.DeneKapat(); yield return null; yield return null; yield return Cek(ad + (s1 ? "_servis_" : "_ralli_") + dn[d] + "_4"); break; } string y = s1 ? (s < 3 ? Dil.T(TARZ) : Son(Dil.T(TARZ))) : Dil.T(s < 3 ? RALLI : RALLI_K); root.HudG.DeneIpucu(y, s, OrtaY()); yield return null; yield return null; yield return Cek(ad + (s1 ? "_servis_" : "_ralli_") + dn[d] + "_" + s); }
                        }
                        Dil.Secili = Lisan.Turkce; root.HudG.DeneKapat(); root.enabled = true;
                    }
                    rap.AppendLine(ad + ": kare " + kare + ", servis karesi " + sv + ", ralli karesi " + rl); Yaz();
                }
            Kamera.AciAyarla(a0); rap.AppendLine("ipucu bitti"); Yaz(); Application.Quit(0);
        }
        void Yaz() { File.WriteAllText(Path.Combine(dir, "yer.csv"), yer.ToString()); File.WriteAllText(Path.Combine(dir, "kutu.csv"), kutu.ToString()); File.WriteAllText(Path.Combine(dir, "rapor.txt"), rap.ToString()); }
        IEnumerator Gec(float sn) { for (int i = 0, n = Mathf.CeilToInt(sn * 30f); i < n; i++) yield return null; }
        IEnumerator Cek(string ad)
        {
            yield return new WaitForEndOfFrame(); var t = new Texture2D(Screen.width, Screen.height, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, Screen.width, Screen.height), 0, 0); t.Apply();
            File.WriteAllBytes(Path.Combine(dir, ad + ".png"), t.EncodeToPNG()); Destroy(t);
        }
    }
}
