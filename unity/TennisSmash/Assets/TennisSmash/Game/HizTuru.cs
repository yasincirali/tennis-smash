// Hız karşılaştırması (2026-12-26): ana sürüm ile dal aynı makinede, aynı sahnelerde. `-tshiz <dosya>`; iki ağaçta da aynı dosya derlenir.
using System.Collections; using System.IO; using System.Text; using TennisSmash.Core; using UnityEngine;
namespace TennisSmash.Game
{
    public class HizTuru : MonoBehaviour
    {
        string dos; GameRoot root; readonly StringBuilder rap = new StringBuilder(); System.Random rng = new System.Random(7);
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot() { var a = System.Environment.GetCommandLineArgs(); for (int i = 0; i < a.Length - 1; i++) if (a[i] == "-tshiz") { var g = new GameObject("hiz"); g.AddComponent<HizTuru>().dos = a[i + 1]; DontDestroyOnLoad(g); } }
        void Awake() { QualitySettings.vSyncCount = 0; Application.targetFrameRate = -1; Time.captureFramerate = 30; Saat.Sabit = true; }
        IEnumerator Gec(float sn) { int n = Mathf.CeilToInt(sn * 30f); for (int i = 0; i < n; i++) yield return null; }
        static int[] Takim(int t) { var g = (int[])Kayit.giyili.Clone(); var tmp = new int[8]; int n = Katalog.TakimParca(t, tmp); for (int j = 0; j < n; j++) g[(int)Kayit.P[tmp[j]].kat] = tmp[j]; return g; }
        void Bot(Match M)
        {
            if (M.faz == Faz.Servis && M.Servisci == 0 && M.ServisHazir) M.SwipeServe(new SwipeInput { dx = 20, dy = -160, speed = 1.7f, dist = 186, ms = 120 });
            if (M.faz == Faz.Ralli && M.sonVuran == 1 && M.HitWindow() && (float.IsNaN(M.BenKalan) || M.BenKalan <= .02f)) M.SwipeShot(new SwipeInput { dx = (float)(rng.NextDouble() * 180 - 90), dy = -146, speed = 1.33f, dist = 200, ms = 150 });
        }
        IEnumerator Start()
        {
            yield return null; root = FindFirstObjectByType<GameRoot>(); GameRoot.Bot = Bot; Kayit.gecici = true; Kayit.Yukle(); Kayit.I.xp = 760; Kayit.I.top = 9200; Hud.PtZorla = 1f; root.AcilisKapat(); yield return Gec(1f);
            root.Giydir(Takim(7)); root.Men.Ac(Menu.Ekran.Ana); yield return Gec(1.5f); Olc("ana menü");
            root.Men.Ac(Menu.Ekran.Dukkan); root.Giydir(Takim(7)); yield return Gec(1.5f); Olc("dükkan");
            foreach (int aci in new[] { 0, 1 })
            {
                Kamera.AciAyarla(aci); rng = new System.Random(7); var k = Kisi.Ilk; k.beden = 0; Kayit.kisi = k; root.ZeminSec(1); if (root.Men.Acik) root.MacaGir(); yield return null; root.Giydir(Takim(7)); k.beden = 1; root.Rakip.KisiKur(k); root.Rakip.Giy(GameRoot.Cozumle(Takim(5))); yield return Gec(3f); Olc(aci == 0 ? "maç geniş, Altın kuşak × Lav" : "maç yayın, Altın kuşak × Lav");
                if (aci == 1) { root.Ben.gameObject.SetActive(false); root.Rakip.gameObject.SetActive(false); Olc("maç yayın, oyuncusuz"); root.Ben.gameObject.SetActive(true); root.Rakip.gameObject.SetActive(true); }
            }
            Application.Quit(0);
        }
        float Ms(int w, int h, int n)
        {
            var cam = root.Cam; var rt = RenderTexture.GetTemporary(w, h, 24); var esk = cam.targetTexture; cam.targetTexture = rt; var p = new Texture2D(1, 1, TextureFormat.RGB24, false); for (int i = 0; i < 4; i++) cam.Render(); var l = new System.Collections.Generic.List<double>();
            for (int i = 0; i < n; i++) { var sw = System.Diagnostics.Stopwatch.StartNew(); cam.Render(); RenderTexture.active = rt; p.ReadPixels(new Rect(0, 0, 1, 1), 0, 0); l.Add(sw.Elapsed.TotalMilliseconds); }
            RenderTexture.active = null; cam.targetTexture = esk; RenderTexture.ReleaseTemporary(rt); Destroy(p); l.Sort(); return (float)l[n / 2];
        }
        void Olc(string ad)
        {
            int uc = 0, ko = 0, yuz = 0; foreach (var pv in new[] { root.Ben, root.Rakip }) foreach (var r in pv.GetComponentsInChildren<Renderer>(false)) { if (!r.enabled) continue; var sk = r as SkinnedMeshRenderer; var mf = r.GetComponent<MeshFilter>(); var m = sk != null ? sk.sharedMesh : mf != null ? mf.sharedMesh : null; if (m == null) continue; for (int i = 0; i < m.subMeshCount; i++) uc += (int)m.GetIndexCount(i) / 3; ko += m.vertexCount; yuz += r.sharedMaterials.Length; }
            rap.AppendLine(ad + " | tam " + Ms(1170, 2535, 30).ToString("0.0") + " ms | küçük " + Ms(118, 256, 60).ToString("0.00") + " ms | üçgen " + uc + " köşe " + ko + " yüzey " + yuz); File.WriteAllText(dos, rap.ToString());
        }
    }
}
