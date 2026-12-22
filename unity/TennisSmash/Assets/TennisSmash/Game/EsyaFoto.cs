// Parça resimleri (2026-12-22, desenli skinler): Dükkan ve Oyuncum kartlarındaki esya_<kimlik>.png'ler. Eskiler Blender'da
// çizilmişti (tool/karakter/tenis.py BOYA_TAG); yeni parçaların deseni oyunun kendi dokusu (Game/DesenDoku) ve uv'si
// (Editor/KarakterImport) olduğundan resim de oyunun kendisinde çekilir: CI aynı Linux oyuncusunu `-tsesya <klasör>` ile
// açar (unity-ekran.yml), oyuncu Oyuncum ekranının vitrin duruşunda her parçayı tek tek giyer, ayrı bir kamera parçanın
// sınırlarına göre kadrajlar ve 384×272 PNG yazar (eskileriyle aynı boy ve lacivert zemin). PNG'ler ekran-sonuc dalına
// gider, buradan Resources/ui/ altına elle alınır. Yalnız bu argümanla açılır; mağaza derlemesinde çalışmaz.
// Kadraj: oyuncu ayrı bir katmana (KATMAN) alınır, kamera yalnız onu görür (kort ve rakip girmez); yön menü kamerasından
// oyuncuya bakış, mesafe sınır küresini dolduracak kadar. Sevinç parçaları resim almaz (kartta yıldız simgesi).
using System.Collections;
using System.IO;
using System.Text;
using TennisSmash.Core;
using UnityEngine;

namespace TennisSmash.Game
{
    public class EsyaFoto : MonoBehaviour
    {
        const int KATMAN = 30, EN = 384, BOY = 272;
        string dir; readonly StringBuilder rap = new StringBuilder();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            var a = System.Environment.GetCommandLineArgs(); string d = null;
            for (int i = 0; i < a.Length - 1; i++) if (a[i] == "-tsesya") d = a[i + 1];
            if (d == null) return;
            var g = new GameObject("esya_foto"); g.AddComponent<EsyaFoto>().dir = d; DontDestroyOnLoad(g);
        }

        IEnumerator Bekle(float sn) { float t = Time.realtimeSinceStartup; while (Time.realtimeSinceStartup - t < sn) yield return null; }

        IEnumerator Start()
        {
            Directory.CreateDirectory(dir); QualitySettings.vSyncCount = 0;
            yield return null; var root = FindFirstObjectByType<GameRoot>();
            if (root == null) { File.WriteAllText(Path.Combine(dir, "esya_rapor.txt"), "GameRoot yok\n"); Application.Quit(1); yield break; }
            Kayit.gecici = true; Kayit.Yukle(); root.AcilisKapat(); yield return Bekle(1f);
            root.Men.TurAc(false, 0, -1); yield return Bekle(1.2f);
            var ben = root.Ben; var cam0 = root.Cam;
            foreach (var t in ben.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = KATMAN;
            var go = new GameObject("esya_kamera"); var kam = go.AddComponent<Camera>(); kam.enabled = false;
            kam.clearFlags = CameraClearFlags.SolidColor; kam.backgroundColor = Kit.Hex("#1E2D57"); kam.cullingMask = 1 << KATMAN;
            kam.fieldOfView = 22f; kam.nearClipPlane = .03f; kam.farClipPlane = 50f;
            var rt = new RenderTexture(EN, BOY, 24) { antiAliasing = 4 }; kam.targetTexture = rt;
            var tex = new Texture2D(EN, BOY, TextureFormat.RGB24, false);
            var giy = (int[])Kayit.giyili.Clone(); int n = 0;
            for (int i = 0; i < Kayit.P.Length; i++)
            {
                var p = Kayit.P[i]; if (p.kat == Kategori.Sevinc) continue;
                var on = (int[])giy.Clone(); on[(int)p.kat] = i; root.Giydir(on); yield return null; yield return null;
                Bounds b; if (!Sinir(ben, p.kat, out b)) { rap.AppendLine(i + " " + p.ad + ": sınır yok"); continue; }
                Kadrajla(kam, cam0, b, p.kat); kam.Render();
                var once = RenderTexture.active; RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, EN, BOY), 0, 0); tex.Apply(); RenderTexture.active = once;
                File.WriteAllBytes(Path.Combine(dir, "esya_" + i + ".png"), tex.EncodeToPNG()); n++;
                rap.AppendLine(i + " " + p.kat + " " + p.ad + " merkez " + b.center.ToString("0.00") + " boy " + b.size.ToString("0.00"));
            }
            rap.AppendLine("resim " + n);
            File.WriteAllText(Path.Combine(dir, "esya_rapor.txt"), rap.ToString());
            Application.Quit(0);
        }

        // Kategorinin dünya sınırı: forma ve şort kendi ağı, ayakkabı iki ayakkabı, bant başı da içine alır, raket çerçeve + kordaj.
        static bool Sinir(PlayerView ben, Kategori k, out Bounds b)
        {
            b = default(Bounds); bool var_ = false;
            foreach (var r in ben.GetComponentsInChildren<Renderer>(true))
            {
                if (!r.enabled) continue; string ad = r.name; int i = ad.LastIndexOf("__", System.StringComparison.Ordinal); string et = i >= 0 ? ad.Substring(i + 2) : "";
                bool al = k == Kategori.Forma ? et == "forma" : k == Kategori.Sort ? et == "sort" : k == Kategori.Ayakkabi ? et == "ayakkabi" : k == Kategori.Bant ? et == "bant" || et == "sac" : k == Kategori.Raket && (ad == "cerceve" || ad == "kordaj");
                if (!al) continue; if (!var_) { b = r.bounds; var_ = true; } else b.Encapsulate(r.bounds);
            }
            return var_;
        }

        static void Kadrajla(Camera kam, Camera cam0, Bounds b, Kategori k)
        {
            Vector3 c = b.center, d = cam0 != null ? cam0.transform.position - c : Vector3.back; d.y = 0f; if (d.sqrMagnitude < 1e-6f) d = Vector3.back; d.Normalize();
            float doldur = k == Kategori.Forma ? .95f : k == Kategori.Sort ? 1.05f : k == Kategori.Raket ? .9f : k == Kategori.Ayakkabi ? 1.15f : 1.6f;
            float yaricap = Mathf.Max(.08f, b.extents.magnitude) * doldur, mesafe = yaricap / Mathf.Sin(kam.fieldOfView * .5f * Mathf.Deg2Rad);
            float ust = k == Kategori.Ayakkabi ? .45f : .12f;   // ayakkabı biraz yukarıdan (saya görünsün)
            kam.transform.position = c + d * mesafe + Vector3.up * mesafe * ust; kam.transform.LookAt(c);
        }
    }
}
