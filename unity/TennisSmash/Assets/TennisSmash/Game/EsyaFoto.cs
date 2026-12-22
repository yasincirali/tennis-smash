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

        // Kadraj merkezi ve yarıçapı kemiklerden (2026-12-22, r181): derili ağın sınırı (SkinnedMeshRenderer.bounds) bütün figürü
        // kapsıyordu (ayakkabı 2,5 m çıktı), resimde oyuncu küçük ve kenarda kalıyordu. Forma göğüs (spine_03 ile boyun arası),
        // şort leğen, ayakkabı iki ayak, bant baş; raket çerçevenin kendi sınırı (düz ağ, doğru).
        static Transform Kemik(PlayerView ben, string ad)
        {
            foreach (var t in ben.GetComponentsInChildren<Transform>(true)) if (t.name == ad) return t;
            foreach (var t in ben.GetComponentsInChildren<Transform>(true)) if (t.name.EndsWith(ad, System.StringComparison.OrdinalIgnoreCase)) return t;
            return null;
        }
        static bool Sinir(PlayerView ben, Kategori k, out Bounds b)
        {
            b = default(Bounds);
            if (k == Kategori.Raket)
            {
                bool v = false;
                foreach (var r in ben.GetComponentsInChildren<Renderer>(true)) if (r.enabled && (r.name == "cerceve" || r.name == "kordaj")) { if (!v) { b = r.bounds; v = true; } else b.Encapsulate(r.bounds); }
                return v;
            }
            Transform a, c; float r_;
            if (k == Kategori.Forma) { a = Kemik(ben, "spine_02"); c = Kemik(ben, "neck_01"); r_ = .36f; }
            else if (k == Kategori.Sort) { a = Kemik(ben, "pelvis"); c = Kemik(ben, "thigh_l"); r_ = .32f; }
            else if (k == Kategori.Ayakkabi) { a = Kemik(ben, "foot_l"); c = Kemik(ben, "foot_r"); r_ = .28f; }
            else { a = Kemik(ben, "head"); c = a; r_ = .17f; }
            if (a == null || c == null) return false;
            Vector3 m = (a.position + c.position) * .5f; if (k == Kategori.Bant) m += Vector3.up * .08f;
            if (k == Kategori.Sort) m = a.position + Vector3.down * .12f;
            b = new Bounds(m, Vector3.one * r_ * 2f / 1.732f); return true;
        }

        static void Kadrajla(Camera kam, Camera cam0, Bounds b, Kategori k)
        {
            Vector3 c = b.center, d = cam0 != null ? cam0.transform.position - c : Vector3.back; d.y = 0f; if (d.sqrMagnitude < 1e-6f) d = Vector3.back; d.Normalize();
            float yaricap = Mathf.Max(.08f, b.extents.magnitude) * (k == Kategori.Raket ? .75f : 1f);
            float mesafe = yaricap / Mathf.Tan(kam.fieldOfView * .5f * Mathf.Deg2Rad);
            float ust = k == Kategori.Ayakkabi ? .45f : .1f;   // ayakkabı biraz yukarıdan (saya görünsün)
            kam.transform.position = c + d * mesafe + Vector3.up * mesafe * ust; kam.transform.LookAt(c);
        }
    }
}
