// Ekran turu (2026-12-08, Birdie Game/EkranTuru.cs yöntemi): bulutta Unity Editor ve cihaz yok; CI aynı sahneyi Linux
// oyuncusu olarak derler, xvfb + yazılım GL altında `-tsekran <klasör>` ile koşar. Bu sınıf maçı bir bota oynatır, belirli
// anlarda kareyi PNG olarak yazar ve rapor.txt'ye ölçümleri (kare hızı, olay sayıları) döker.
// Yalnız `-tsekran` argümanıyla açılır; mağaza derlemesinde hiç çalışmaz (argüman verilmez).
using System.Collections;
using System.IO;
using System.Text;
using TennisSmash.Core;
using UnityEngine;

namespace TennisSmash.Game
{
    public class EkranTuru : MonoBehaviour
    {
        string dir; GameRoot root; readonly StringBuilder rap = new StringBuilder(); int kare, vurusBen, vurusRakip, sayi; System.Random rng = new System.Random(7);
        bool benVurdu;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            var a = System.Environment.GetCommandLineArgs(); string d = null;
            for (int i = 0; i < a.Length - 1; i++) if (a[i] == "-tsekran") d = a[i + 1];
            if (d == null) return;
            var g = new GameObject("ekran_turu"); g.AddComponent<EkranTuru>().dir = d; DontDestroyOnLoad(g);
        }

        // Bot: BotMac'teki ile aynı fikir (Yardımlı kipte koşuyu yardım yapar, bot yalnız kaydırır).
        void Bot(Match M)
        {
            for (int i = 0; i < M.evN; i++) { var e = M.ev[i]; if (e.tip == Ev.Vurus) { if (e.taraf == 0) { vurusBen++; benVurdu = true; } else vurusRakip++; } if (e.tip == Ev.Sayi) sayi++; }
            if (M.faz == Faz.Servis && M.Servisci == 0 && M.ServisHazir)
                M.SwipeServe(new SwipeInput { dx = (float)(rng.NextDouble() * 160 - 80), dy = -120, speed = .8f + (float)rng.NextDouble(), dist = 140 });
            if (M.faz == Faz.Ralli && M.sonVuran == 1 && M.HitWindow())
            {
                float k = M.BenKalan;
                if (float.IsNaN(k) || k <= .03f) M.SwipeShot(new SwipeInput { dx = (float)(rng.NextDouble() * 200 - 100), dy = -110, speed = rng.NextDouble() < .25 ? 1.9f : 1f, dist = 150 });
            }
        }

        IEnumerator Start()
        {
            Directory.CreateDirectory(dir); QualitySettings.vSyncCount = 0;   // xvfb ekranı 0 Hz (Birdie notu)
            Debug.Log("EkranTuru başladı: " + dir);
            yield return null; root = FindFirstObjectByType<GameRoot>(); Debug.Log("EkranTuru GameRoot " + (root != null));
            if (root == null) { File.WriteAllText(Path.Combine(dir, "rapor.txt"), "GameRoot yok\n"); Application.Quit(1); yield break; }
            GameRoot.Bot = Bot;
            yield return Bekle(.6f); yield return Cek("00_acilis_perdesi");
            yield return Bekle(.5f); yield return Cek("00_acilis_perdesi_top_donmus");
            Screen.SetResolution(768, 1024, false); yield return Bekle(1f); yield return Cek("00_acilis_perdesi_ipad");
            Screen.SetResolution(390, 845, false); yield return Bekle(1f);
            root.AcilisKapat(); yield return Bekle(.6f); yield return Cek("01_acilis");
            yield return Kadar(() => root.Mac.faz == Faz.Ralli && root.Mac.sonVurus == Vurus.Servis, 20); yield return Cek("02_servis");
            yield return Kadar(() => root.Mac.zamanK < .6f, 40); yield return Cek("03_agir_cekim_pencere");
            benVurdu = false; yield return Kadar(() => benVurdu, 40); yield return null; yield return null; yield return Cek("04_vurusum");
            yield return Kadar(() => root.Mac.faz == Faz.Ralli && root.Mac.sonVuran == 0 && root.Mac.b.y < Court.NET - 2f, 40); yield return Cek("05_top_karsida");
            yield return Kadar(() => root.Mac.faz == Faz.Ara, 60); yield return Bekle(.25f); yield return Cek("06_sayi_sonu");
            yield return Kadar(() => root.Mac.faz == Faz.Ralli && root.Mac.ralli >= 3 && root.Mac.sonVuran == 1, 90); yield return Cek("07_ralli");
            yield return Kadar(() => root.Mac.faz == Faz.Servis && root.Mac.Servisci == 1, 240); yield return Bekle(.5f); yield return Cek("08_rakip_servis");
            // Yakın plan (2026-12-08, rig'li sporcu): oyun kamerası 30 m uzakta, model ayrıntısı okunmuyor. Tur kamerayı iki kare için
            // sporcunun önüne alır (LateUpdate GameRoot'tan sonra yazar); oyun kadrajına dokunmaz.
            yakin = 0; yield return Bekle(.4f); yield return Cek("12_sporcu_yakin");
            yield return Kadar(() => root.Mac.faz == Faz.Ralli && root.Mac.sonVuran == 1 && root.Mac.BenKalan < .12f, 60); yield return Cek("13_sporcu_vurus_yakin");
            yakin = 1; yield return Bekle(.4f); yield return Cek("14_rakip_yakin"); yakin = -1;
            if (kam != null) { kam.transform.localRotation = rot0; kam.fieldOfView = fov0; } yield return null;
            // Kare hızı: 5 sn (yazılım GL; cihaz hızı değildir, yalnız kaba sağlık ve takılma göstergesi)
            int k0 = Time.frameCount; float t0 = Time.realtimeSinceStartup, enUzun = 0;
            while (Time.realtimeSinceStartup - t0 < 5f) { enUzun = Mathf.Max(enUzun, Time.unscaledDeltaTime); yield return null; }
            rap.AppendLine("kare_hizi " + ((Time.frameCount - k0) / 5f).ToString("0.0") + " fps, en uzun kare " + (enUzun * 1000f).ToString("0") + " ms (yazılım GL)");
            // Başka ekran oranları: iPad 3:4 ve 9:16
            Screen.SetResolution(768, 1024, false); yield return Bekle(1.2f); yield return Cek("10_ipad_3x4");
            Screen.SetResolution(450, 800, false); yield return Bekle(1.2f); yield return Cek("11_telefon_9x16");
            Screen.SetResolution(390, 845, false); yield return Bekle(.6f);
            var M = root.Mac;
            rap.AppendLine("vurus ben " + vurusBen + " rakip " + vurusRakip + " sayi " + sayi + " oyun " + M.skor.SetOyunu(0) + "-" + M.skor.SetOyunu(1) + " mac_saati " + M.t.ToString("0.0"));
            rap.AppendLine("ekran " + Screen.width + "x" + Screen.height + " dpi " + Screen.dpi + " guvenli " + Screen.safeArea);
            File.WriteAllText(Path.Combine(dir, "rapor.txt"), rap.ToString());
            Debug.Log("EkranTuru bitti: " + kare + " kare");
            Application.Quit(0);
        }

        int yakin = -1; Camera kam; Quaternion rot0; float fov0;
        void LateUpdate()
        {
            if (yakin < 0 || root == null) return;
            if (kam == null) { kam = FindFirstObjectByType<Camera>(); if (kam == null) return; rot0 = kam.transform.localRotation; fov0 = kam.fieldOfView; }
            var a = yakin == 0 ? root.Mac.me : root.Mac.op; Vector3 p = Kit.W(a.x, a.y, 0f); float yon = yakin == 0 ? 1f : -1f;
            kam.transform.position = p + new Vector3(1.6f * yon, 1.5f, 3.4f * yon); kam.transform.LookAt(p + new Vector3(0f, 1f, 0f)); kam.fieldOfView = 40f;
        }

        IEnumerator Bekle(float sn) { float t = Time.realtimeSinceStartup; while (Time.realtimeSinceStartup - t < sn) yield return null; }
        IEnumerator Kadar(System.Func<bool> kosul, float sinir)
        {
            float t = Time.realtimeSinceStartup;
            while (!kosul()) { if (Time.realtimeSinceStartup - t > sinir) { rap.AppendLine("zaman aşımı (" + sinir + " sn) kare " + (kare + 1) + " öncesi"); break; } yield return null; }
        }
        IEnumerator Cek(string ad)
        {
            yield return new WaitForEndOfFrame();
            var tex = new Texture2D(Screen.width, Screen.height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, Screen.width, Screen.height), 0, 0); tex.Apply();
            File.WriteAllBytes(Path.Combine(dir, ad + ".png"), tex.EncodeToPNG()); Destroy(tex); kare++;
            Debug.Log("EkranTuru kare " + ad);
        }
    }
}
