// Çim turnuva kortu turu (2026-12-23, Game/CimKort.cs). Uzun ekran turundan ayrı ve kısa: `-tscim <klasör>`. Saat kareye kilitli
// (ArkadasTuru yöntemi). yasin'in kuralı: görsel işi farklı kameralarda ekran ölçümüyle doğrula; top, iz ve çizgiler şeritlerin üstünde
// rahat seçilsin. Çim (önce: düz yeşil, sonra: Sahne.Cim) yanında toprak ve sert de ölçülür: ölçüt, oyunda zaten okunan kortlar.
//  • Kareler: önce / sonra, iki kamera, telefon boyları ve iPad; menü (çim turnuvası sıradayken de kulüp kortu görünmeli).
//  • Okunurluk: sahne telefon çözünürlüğünde (×3) ayrı dokuya çizilir, HUD karışmaz. Top: zeminin her yerine (şerit, aşınma) CIE Lab
//    uzaklığının en küçüğü. İz: aynı yerin izsiz haline uzaklık.
//    Çizgi: yanındaki zemine parlaklık oranı (WCAG formülü).
//  • Maliyet: kort altındaki çizici ve üçgen sayısı, kort kurma süresi, kare çizim süresi (yazılım GL; cihaz süresi değildir, yalnız oran).
// Yalnız argümanla açılır; mağaza derlemesinde hiç çalışmaz, kalıcı kayda dokunmaz (Kayit.gecici).
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using TennisSmash.Core;
using UnityEngine;

namespace TennisSmash.Game
{
    public class CimTuru : MonoBehaviour
    {
        // İzin saydamlığı vuruşun gücünden ve sekmeden gelir (BallView.SINIF_IZ_ALFA, sekince ×.55): zayıf vuruşun soluk izi hangi kortta çok
        // çıkarsa %10'u o düşürüyordu (r372, r374). Kortlar aynı güçteki izle karşılaştırılır; soluk iz raporda ayrı yazar.
        const float IZ_TAM = .39f;
        const int KARE_N = 14, KARE_GENIS = 30;   // geniş kamerada top en küçük: en kötü kare şansa kalmasın diye daha çok kare
        string dir; GameRoot root; readonly StringBuilder rap = new StringBuilder(); readonly System.Random rng = new System.Random(9); int bulgu;
        readonly Vector3[] gecmis = new Vector3[16]; int gn; Transform kureT;   // topun son kareleri (iz ölçümü)

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            var a = System.Environment.GetCommandLineArgs(); string d = null; for (int i = 0; i < a.Length - 1; i++) if (a[i] == "-tscim") d = a[i + 1];
            if (d == null) return; var g = new GameObject("cim_turu"); g.AddComponent<CimTuru>().dir = d; DontDestroyOnLoad(g);
        }
        void Awake() { QualitySettings.vSyncCount = 0; Application.targetFrameRate = -1; Time.captureFramerate = 30; Saat.Sabit = true; }

        void Bot(Match M)
        {
            if (M.faz == Faz.Servis && M.Servisci == 0 && M.ServisHazir) M.SwipeServe(new SwipeInput { dx = (float)(rng.NextDouble() * 120 - 60), dy = -160, speed = 1.7f, dist = 186, ms = 120 });
            if (M.faz == Faz.Ralli && M.sonVuran == 1 && M.HitWindow() && (float.IsNaN(M.BenKalan) || M.BenKalan <= .02f)) M.SwipeShot(new SwipeInput { dx = (float)(rng.NextDouble() * 180 - 90), dy = -146, speed = 1.33f, dist = 200, ms = 150 });
        }

        sealed class Olcum { public readonly List<float> top = new List<float>(), kort = new List<float>(), iz = new List<float>(), izZayif = new List<float>(), cizgi = new List<float>(), aci = new List<float>(); public int kayip; public float enAz = float.MaxValue; public byte[] kare; }
        struct Kort { public string ad; public int zemin; public bool duz; public Kort(string a, int z, bool d) { ad = a; zemin = z; duz = d; } }
        static readonly Kort[] K = { new Kort("cim_once", 2, true), new Kort("cim_sonra", 2, false), new Kort("toprak", 0, false), new Kort("sert", 1, false) };

        IEnumerator Start()
        {
            Directory.CreateDirectory(dir);
            yield return null; root = FindFirstObjectByType<GameRoot>(); if (root == null) { File.WriteAllText(Path.Combine(dir, "rapor.txt"), "GameRoot yok\n"); Application.Quit(1); yield break; }
            GameRoot.Bot = Bot; Kayit.gecici = true; Kayit.Yukle(); Kayit.I.xp = 760; Kayit.I.top = 1240; Kayit.I.mac = 7; Kayit.I.galibiyet = 4; Kayit.G.Tohum(7, 4, 0); Hud.PtZorla = 1f;
            Kayit.K.Yukle("2;3;0;3;3;1,1,1,0,0,0,0"); root.AcilisKapat(); yield return Gec(1f); int a0 = Kamera.Aci;
            Say(Kayit.K.Simdi.sahne == Sahne.Cim, "sıradaki turnuva: " + Kayit.K.Simdi.ad + ", sahne " + Kayit.K.Simdi.sahne);
            yield return Cek("menu_cim_sirada"); root.KariyerSec(0); yield return Gec(.6f); yield return Cek("menu_toprak_sirada"); root.KariyerSec(3); yield return Gec(.6f);
            root.MacaGir(); yield return Gec(.5f); yield return Cek("mac_cim_kupasi"); Say(GameObject.Find("cim_zemin") != null, "Çim kupası maçı çim turnuva kortunda");

            int[] W = { 390, 375, 430, 768 }, H = { 845, 667, 932, 1024 }; string[] aci = { "genis", "yayin" };
            float sinir = 0f; var hepsi = new Olcum[K.Length, 2]; var sure = new float[K.Length, 2]; var kur = new float[K.Length];
            for (int k = 0; k < K.Length; k++)
                for (int a = 0; a < 2; a++)
                {
                    var o = hepsi[k, a] = new Olcum();
                    for (int b = 0; b < (k < 2 ? 4 : 1); b++)
                    {
                        Kamera.AciAyarla(a); Screen.SetResolution(W[b], H[b], false); yield return Gec(.3f);
                        var sw = System.Diagnostics.Stopwatch.StartNew(); root.ZeminSec(K[k].zemin, K[k].duz); sw.Stop(); kur[k] = Mathf.Max(kur[k], (float)sw.Elapsed.TotalMilliseconds);
                        yield return Gec(.4f); string et = K[k].ad + "_" + aci[a] + "_" + W[b];
                        yield return Ralli(14f); yield return Cek(et);
                        if (k == 1) { string c = root.HudG.CakismaRaporu(); Say(c.StartsWith("çakışma yok"), et + ": " + c); }
                        if (b < 3) yield return Olc(o, W[b], H[b], a == 0 ? KARE_GENIS : KARE_N);
                        if (b == 0) { yield return Ralli(8f); sure[k, a] = Sure(W[b], H[b]); }
                    }
                }
            // Büyük kare: telefonun gerçek çözünürlüğünde sahne (HUD'suz).
            Kamera.AciAyarla(1); Screen.SetResolution(390, 845, false); yield return Gec(.3f); root.ZeminSec(2); yield return Gec(.4f);
            for (int a = 0; a < 2; a++) { Kamera.AciAyarla(a); yield return Gec(.4f); yield return Ralli(14f); var t = Ciz(1170, 2535); File.WriteAllBytes(Path.Combine(dir, "buyuk_" + aci[a] + ".png"), t.EncodeToPNG()); Destroy(t); if (a == 1) Ayak(); }
            yield return MacSonu();

            for (int k = 0; k < K.Length; k++)
            {
                root.ZeminSec(K[k].zemin, K[k].duz); yield return Gec(.2f); int uc = 0, ciz = 0;
                foreach (var kv in FindObjectsByType<CourtView>(FindObjectsSortMode.None)) foreach (var mf in kv.GetComponentsInChildren<MeshFilter>()) { if (!mf.GetComponent<Renderer>().enabled) continue; ciz++; uc += (int)(mf.sharedMesh.GetIndexCount(0) / 3); }
                rap.AppendLine("maliyet " + K[k].ad + ": çizici " + ciz + ", üçgen " + uc + ", kort kurma en çok " + kur[k].ToString("0") + " ms, kare çizimi geniş " + sure[k, 0].ToString("0.0") + " / yayın " + sure[k, 1].ToString("0.0") + " ms (yazılım GL)");
                for (int a = 0; a < 2; a++)
                {
                    var o = hepsi[k, a];
                    rap.AppendLine("okunurluk " + K[k].ad + " " + aci[a] + ": top ΔE en az " + Yuzde(o.top, 0f) + " (ortanca " + Yuzde(o.top, .5f) + ", " + o.top.Count + " kare, oyuncu ya da efekt örttü " + o.kayip + "; kortun en yakın rengine en az " + Yuzde(o.kort, 0f) + "); iz ΔE %10 " + Yuzde(o.iz, .1f) + " (ortanca " + Yuzde(o.iz, .5f) + ", " + o.iz.Count + "; soluk iz " + Yuzde(o.izZayif, .1f) + ", " + o.izZayif.Count
                        + "); çizgi oranı %5 " + Yuzde(o.cizgi, .05f) + " (ortanca " + Yuzde(o.cizgi, .5f) + "); zemin parlaklık aralığı " + Yuzde(o.aci, .05f) + "–" + Yuzde(o.aci, .95f));
                    if (o.kare != null) File.WriteAllBytes(Path.Combine(dir, "en_zor_" + K[k].ad + "_" + aci[a] + ".png"), o.kare);   // en kötü kare görülsün
                }
            }
            // Ölçüt: yeni çim, oyunda okunan kortların (düz çim, toprak, sert) en zayıfından kötü olmasın (%10 ölçüm payı).
            for (int a = 0; a < 2; a++)
            {
                var y = hepsi[1, a]; float t = float.MaxValue, i = float.MaxValue, c = float.MaxValue;
                for (int k = 0; k < K.Length; k++) if (k != 1) { t = Mathf.Min(t, Q(hepsi[k, a].top, 0f)); i = Mathf.Min(i, Q(hepsi[k, a].iz, .1f)); c = Mathf.Min(c, Q(hepsi[k, a].cizgi, .05f)); }
                Say(Q(y.top, 0f) >= .9f * t && Q(y.iz, .1f) >= .9f * i && Q(y.cizgi, .05f) >= .9f * c, "okunurluk ölçütü " + aci[a] + ": öteki kortların en zayıfı top " + t.ToString("0.0") + ", iz " + i.ToString("0.0") + ", çizgi " + c.ToString("0.00"));
                if (a == 0) sinir = .9f * t;
            }
            // Ölçünün sınaması: top çim rengine boyanınca aynı ölçüt düşmeli; düşmüyorsa ölçü zor topu da göremiyor demektir.
            {
                Kamera.AciAyarla(0); Screen.SetResolution(390, 845, false); root.ZeminSec(2); yield return Gec(.7f); yield return Ralli(14f);
                var m = FindFirstObjectByType<BallView>().transform.Find("kure").GetComponent<Renderer>().material; var eski = m.color; m.color = Kit.Hex("#5f8f3a"); var o = new Olcum();
                yield return Olc(o, 390, 845, KARE_N); m.color = eski; if (o.kare != null) File.WriteAllBytes(Path.Combine(dir, "sinama_cim_rengi_top.png"), o.kare);
                Say(Q(o.top, 0f) < sinir, "ölçünün sınaması: çim rengi topta en az " + Yuzde(o.top, 0f) + ", sınır " + sinir.ToString("0.0") + " (altında kalmalı)");
            }
            Kamera.AciAyarla(a0); rap.AppendLine("cim bitti, bulgu " + bulgu); Yaz(); Application.Quit(0);
        }

        // Ayak hizası (2026-12-24): oyun anı donmuşken kamera oyuncunun ayağına iner; tel açık ve kapalı iki kare, çizim süresi farkı.
        void Ayak()
        {
            var cam = root.Cam; var kv = FindFirstObjectByType<CourtView>(); var p0 = cam.transform.position; var r0 = cam.transform.rotation; float f0 = cam.fieldOfView; var m = Kit.W(root.Mac.me.gx, root.Mac.me.gy, 0f);
            cam.transform.position = m + new Vector3(.9f, .75f, -4.6f); cam.transform.rotation = Quaternion.LookRotation(m + new Vector3(0f, .55f, 0f) - cam.transform.position); cam.fieldOfView = 24f;
            for (int i = 0; i < 2; i++)
            { kv.Yakin(i == 1, m); var t = Ciz(1170, 2535); File.WriteAllBytes(Path.Combine(dir, i == 1 ? "yakin_ayak.png" : "yakin_ayak_telsiz.png"), t.EncodeToPNG()); Destroy(t); rap.AppendLine("yakın plan " + (i == 1 ? "telli" : "telsiz") + ": kare çizimi " + Sure(1170, 2535).ToString("0.0") + " ms (yazılım GL, 1170×2535)"); }
            kv.Yakin(false, m); cam.transform.position = p0; cam.transform.rotation = r0; cam.fieldOfView = f0;
        }
        // Maç sonu çekimi çim kortta: oyuncunun gerçekten yaklaşılan planları, telefon çözünürlüğünde (Game/MacSonuTuru.cs yöntemi).
        IEnumerator MacSonu()
        {
            root.ZeminSec(2); if (root.Men.Acik) root.MacaGir(); yield return null; var M = root.Mac; M.TurMacSayisi(0); yield return Gec(.5f);
            for (float t = 0; t < 40f && !M.skor.MacBitti; t += 1f / 30f)
            {
                if (M.faz == Faz.Ralli && M.ralli >= 3 && M.sonVuran == 0 && M.b.y < 1.5f) M.TurSayi(0); if (M.skor.MacBitti) break;
                if (M.faz == Faz.Servis && (M.skor.MacNoktaMaske & 1) == 0) M.TurMacSayisi(0); yield return null;
            }
            int n = 0; float[] an = { .7f, 1.9f }; for (int f = 0; f < 240 && n < an.Length && M.skor.MacBitti; f++)
            { yield return new WaitForEndOfFrame(); if (M.MacSonuT < an[n]) { yield return null; continue; } var t = Ciz(1170, 2535); File.WriteAllBytes(Path.Combine(dir, "mac_sonu_" + n + ".png"), t.EncodeToPNG()); Destroy(t); n++; }
            Say(n == an.Length, "maç sonu çekimi çimde: " + n + " kare"); yield return Gec(1f);
        }

        IEnumerator Ralli(float sn) { for (float t = 0; t < sn && !(root.Mac.faz == Faz.Ralli && root.Mac.sonVuran == 1 && root.Mac.BenKalan < .25f); t += 1f / 30f) yield return Kare(); }
        object Kare() { var M = root.Mac; if (kureT == null) { var bv = FindFirstObjectByType<BallView>(); if (bv != null) kureT = bv.transform.Find("kure"); } gecmis[gn++ % gecmis.Length] = kureT != null ? kureT.position : Kit.W(M.gbx, M.gby, M.gbz); return null; }

        // Zemin ve çizgi: oyuncular, top, efektler gizlenmiş temiz kareden (kort boyunca bir kez). Top ve iz: rallide en az KARE_N kare; topun pikselleri
        // temiz karede topun çevresinde ve arkasında duran renklerle, izin pikseli aynı yerin temiz haliyle karşılaştırılır. (İlk tur r231 zemini oyun karesinden
        // okuyordu: iniş işareti, halka ve iz zemin sayılıp topu "seçilmiyor" gösterdi; toprakta bile en az fark 0 çıkıyordu.)
        // 2026-12-29 (r370): ölçüt topu kortun en parlak çim parçasıyla karşılaştırıyordu, top çitin ya da koyu şeridin önündeyken bile; ayrıca
        // çekirdekteki yeri okuyordu, çizilen top bazı karelerde birkaç piksel ötede. Artık çizilen top, arkasındaki renkle. Eski sayı raporda durur.
        IEnumerator Olc(Olcum o, int w, int h, int KN)
        {
            w = w * 3; h = h * 3; int n = 0, son = -1, ayni = 0; yield return new WaitForEndOfFrame();
            var cam = root.Cam; var kure = FindFirstObjectByType<BallView>().transform.Find("kure"); var iz = kure.GetComponentInParent<BallView>().GetComponentInChildren<LineRenderer>(true); var kort = FindFirstObjectByType<CourtView>(); var gizli = new List<Renderer>();
            foreach (var r in FindObjectsByType<Renderer>(FindObjectsSortMode.None)) if (r.enabled && !r.transform.IsChildOf(kort.transform)) { r.enabled = false; gizli.Add(r); }
            var temiz = Ciz(w, h, () =>
            {
                zeminN.Clear(); cizgiN.Clear();
                for (float y = -4.5f; y < Court.L + 4.5f; y += .3f) for (float x = -2.5f; x < Court.CW + 2.5f; x += .25f)
                { if (CizgiYakin(x, y) || FileArkasi(y)) continue; var e = cam.WorldToScreenPoint(Kit.W(x, y, 0f)); if (Icinde(e, w, h)) zeminN.Add(e); }
                Cizgiler(cam, w, h);
            });
            foreach (var r in gizli) r.enabled = true;
            var zemin = new List<Vector3>(); foreach (var e in zeminN) { var c = Yama(temiz, e); zemin.Add(Lab(c)); o.aci.Add(Parlak(c)); }
            foreach (var u in cizgiN)
            {
                float c = 0f; for (int i = -1; i <= 1; i++) for (int j = -1; j <= 1; j++) c = Mathf.Max(c, Parlak(temiz.GetPixel((int)u[0].x + i, (int)u[0].y + j)));
                o.cizgi.Add((c + .05f) / (Mathf.Max(Parlak(Yama(temiz, u[1])), Parlak(Yama(temiz, u[2]))) + .05f));
            }
            for (int f = 0; f < 50 * KN && n < KN; f++)
            {
                yield return Kare(); var M = root.Mac; if (M.faz == Faz.Bitti) break;
                if (M.faz != Faz.Ralli || M.sonVuran != son) { son = M.faz == Faz.Ralli ? M.sonVuran : -1; ayni = 0; continue; }
                if (++ayni < 9 || f % 4 != 0) continue;
                yield return new WaitForEndOfFrame(); Vector3 topE = Vector3.zero, izE = Vector3.zero; float cap = 0f; var izW = gecmis[((gn - 4) % 16 + 16) % 16];   // 3 kare önceki yer: izin gövdesi
                var t = Ciz(w, h, () => { var p = kure.position; topE = cam.WorldToScreenPoint(p); izE = cam.WorldToScreenPoint(izW); cap = Mathf.Abs(cam.WorldToScreenPoint(p + cam.transform.right * Ball.R * BallView.GORSEL_K).x - topE.x); });
                if (Icinde(topE, w, h) && !Oyuncu(M, M.gbx, M.gby) && Mathf.Abs(M.gby - Court.NET) > 1.5f)
                {
                    // topun ortancası: yarıçapın yarısı içindeki pikseller (parlama ve kenar karışmasın)
                    var pl = new List<Vector3>(); int q = Mathf.Max(1, (int)(cap * .5f)); for (int i = -q; i <= q; i++) for (int j = -q; j <= q; j++) pl.Add(Lab(t.GetPixel((int)topE.x + i, (int)topE.y + j)));
                    pl.Sort((a, b) => a.x.CompareTo(b.x)); var L = pl[pl.Count / 2]; var L0 = Lab(temiz.GetPixel((int)topE.x, (int)topE.y));
                    if ((L - L0).magnitude > 8f) { float en = float.MaxValue; foreach (var z in zemin) en = Mathf.Min(en, (z - L).magnitude); o.kort.Add(en); n++;
                        en = (Lab(Yama(temiz, topE)) - L).magnitude; for (int i = 0; i < 12; i++) { float u = i * Mathf.PI / 6f; en = Mathf.Min(en, (Lab(Yama(temiz, topE + new Vector3(Mathf.Cos(u), Mathf.Sin(u)) * (cap * 1.6f + 4f))) - L).magnitude); }
                        o.top.Add(en); if (en < o.enAz) { o.enAz = en; o.kare = Kirp(t, topE); } } else o.kayip++;
                }
                if (Icinde(izE, w, h) && (izE - topE).sqrMagnitude > 40f * 40f && !Oyuncu(M, izW.x + Court.MID, Court.NET - izW.z) && Mathf.Abs(izW.z) > 1.5f)
                { float en = 0f; for (int i = -4; i <= 4; i++) for (int j = -4; j <= 4; j++) { int x = (int)izE.x + i, y = (int)izE.y + j; if (x < 0 || y < 0 || x >= w || y >= h) continue; en = Mathf.Max(en, (Lab(t.GetPixel(x, y)) - Lab(temiz.GetPixel(x, y))).magnitude); } if (iz.startColor.a >= IZ_TAM && en < 40f && izKareN < 40) { File.WriteAllBytes(Path.Combine(dir, "iz_" + (izKareN++).ToString("00") + "_" + en.ToString("0") + ".png"), Kirp(t, izE)); rap.AppendLine("iz düşük " + en.ToString("0.0") + " yer " + izE.x.ToString("0") + "," + izE.y.ToString("0") + " dünya " + izW + " alfa " + iz.startColor.a.ToString("0.00") + " renk " + iz.startColor + " top " + topE.x.ToString("0") + "," + topE.y.ToString("0")); } (iz.startColor.a >= IZ_TAM ? o.iz : o.izZayif).Add(en); }
                Destroy(t);
            }
            Destroy(temiz);
        }
        int izKareN; static byte[] Kirp(Texture2D t, Vector3 e)
        {
            const int B = 240; int x = Mathf.Clamp((int)e.x - B / 2, 0, t.width - B), y = Mathf.Clamp((int)e.y - B / 2, 0, t.height - B); var k = new Texture2D(B, B, TextureFormat.RGB24, false);
            k.SetPixels(t.GetPixels(x, y, B, B)); k.Apply(); var b = k.EncodeToPNG(); Destroy(k); return b;
        }
        // Zemin örneği topun boyunda bir yama (9×9 piksel, telefon çözünürlüğünde ~9 cm): göz topu tek çim teliyle değil çevresiyle ayırır.
        // Düz boyalı kortlarda sonuç değişmez; telli çimde tek piksel okumak tek bir parlak teli zemin sayıyordu (r250).
        static Color Yama(Texture2D t, Vector3 e)
        {
            float r = 0f, g = 0f, b = 0f; int n = 0;
            for (int i = -4; i <= 4; i++) for (int j = -4; j <= 4; j++) { int x = (int)e.x + i, y = (int)e.y + j; if (x < 0 || y < 0 || x >= t.width || y >= t.height) continue; var c = t.GetPixel(x, y); r += c.r; g += c.g; b += c.b; n++; }
            return new Color(r / n, g / n, b / n);
        }
        readonly List<Vector3> zeminN = new List<Vector3>(); readonly List<Vector3[]> cizgiN = new List<Vector3[]>();
        static bool FileArkasi(float y) { return y > Court.NET - 2.4f && y < Court.NET + .5f; }
        static bool Icinde(Vector3 e, int w, int h) { return e.x > 2 && e.y > 2 && e.x < w - 3 && e.y < h - 3; }
        // Ayakta duran oyuncu, arkasındaki ~3 m zemini örter (kamera kortun yakın ucundan bakar: y büyüklüğü yakın).
        static bool Oyuncu(Match M, float x, float y) { return Ort(M.me.gx, M.me.gy, x, y) || Ort(M.op.gx, M.op.gy, x, y); }
        static bool Ort(float ox, float oy, float x, float y) { return Mathf.Abs(x - ox) < 1.7f && y < oy + 1.2f && y > oy - 4.2f; }
        static bool CizgiYakin(float x, float y)
        {
            const float p = .3f; float s1 = Court.NET - Court.SERVIS, s2 = Court.NET + Court.SERVIS; bool boy = y > -p && y < Court.L + p, en = x > -p && x < Court.CW + p;
            return (boy && (Mathf.Abs(x) < p || Mathf.Abs(x - Court.CW) < p)) || (en && (Mathf.Abs(y) < p || Mathf.Abs(y - Court.L) < p || Mathf.Abs(y - s1) < p || Mathf.Abs(y - s2) < p)) || (Mathf.Abs(x - Court.MID) < p && y > s1 - p && y < s2 + p);
        }
        void Cizgiler(Camera cam, int w, int h)
        {
            float s1 = Court.NET - Court.SERVIS + .025f, s2 = Court.NET + Court.SERVIS - .025f;
            for (int i = 1; i < 40; i++)
            {
                float x = Court.CW * i / 40f, y = Court.L * i / 40f;
                Nokta(cam, w, h, x, .05f, 0f, .45f); Nokta(cam, w, h, x, Court.L - .05f, 0f, .45f); Nokta(cam, w, h, x, s1, 0f, .45f); Nokta(cam, w, h, x, s2, 0f, .45f);
                Nokta(cam, w, h, .025f, y, .3f, 0f); Nokta(cam, w, h, Court.CW - .025f, y, .3f, 0f); if (y > s1 + .5f && y < s2 - .5f) Nokta(cam, w, h, Court.MID, y, .3f, 0f);
            }
        }
        void Nokta(Camera cam, int w, int h, float x, float y, float dx, float dy)
        {
            if (FileArkasi(y) || (Mathf.Abs(x - Court.MID) < .5f && dy > 0f)) return;
            var e = cam.WorldToScreenPoint(Kit.W(x, y, .004f)); var a = cam.WorldToScreenPoint(Kit.W(x + dx, y + dy, 0f)); var b = cam.WorldToScreenPoint(Kit.W(x - dx, y - dy, 0f)); if (Icinde(e, w, h) && Icinde(a, w, h) && Icinde(b, w, h)) cizgiN.Add(new[] { e, a, b });
        }

        // Kare çizim süresi: ekran dokusuna 25 çizim, her biri okunarak bitirilir (GPU kuyruğu beklenir); ortanca.
        float Sure(int w, int h)
        {
            var cam = root.Cam; var rt = RenderTexture.GetTemporary(w, h, 24, RenderTextureFormat.ARGB32); var eski = cam.targetTexture; cam.targetTexture = rt; var ak = RenderTexture.active; var t = new Texture2D(1, 1, TextureFormat.RGB24, false); var l = new List<float>();
            for (int i = 0; i < 25; i++) { var sw = System.Diagnostics.Stopwatch.StartNew(); cam.Render(); RenderTexture.active = rt; t.ReadPixels(new Rect(0, 0, 1, 1), 0, 0); RenderTexture.active = ak; sw.Stop(); l.Add((float)sw.Elapsed.TotalMilliseconds); }
            cam.targetTexture = eski; RenderTexture.ReleaseTemporary(rt); Destroy(t); return Q(l, .5f);
        }
        Texture2D Ciz(int w, int h, System.Action olc = null)   // olc: izdüşümler (kamera bu boydayken)
        {
            var cam = root.Cam; var rt = RenderTexture.GetTemporary(w, h, 24, RenderTextureFormat.ARGB32); var eski = cam.targetTexture; cam.targetTexture = rt; cam.Render(); if (olc != null) olc(); var ak = RenderTexture.active; RenderTexture.active = rt;
            var t = new Texture2D(w, h, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, w, h), 0, 0); t.Apply(false); RenderTexture.active = ak; cam.targetTexture = eski; RenderTexture.ReleaseTemporary(rt); return t;
        }

        static float Dogrusal(float c) { return c <= .04045f ? c / 12.92f : Mathf.Pow((c + .055f) / 1.055f, 2.4f); }
        static float Parlak(Color c) { return .2126f * Dogrusal(c.r) + .7152f * Dogrusal(c.g) + .0722f * Dogrusal(c.b); }
        static float LabF(float t) { return t > .008856f ? Mathf.Pow(t, 1f / 3f) : 7.787f * t + 16f / 116f; }
        static Vector3 Lab(Color c)
        {
            float r = Dogrusal(c.r), g = Dogrusal(c.g), b = Dogrusal(c.b);
            float x = LabF((.4124f * r + .3576f * g + .1805f * b) / .95047f), y = LabF(.2126f * r + .7152f * g + .0722f * b), z = LabF((.0193f * r + .1192f * g + .9505f * b) / 1.08883f);
            return new Vector3(116f * y - 16f, 500f * (x - y), 200f * (y - z));
        }
        static float Q(List<float> l, float q) { if (l.Count == 0) return 0f; var s = new List<float>(l); s.Sort(); return s[Mathf.Min(s.Count - 1, (int)(q * s.Count))]; }
        static string Yuzde(List<float> l, float q) { return Q(l, q).ToString("0.00", System.Globalization.CultureInfo.InvariantCulture); }
        void Say(bool ok, string s) { if (!ok) bulgu++; rap.AppendLine((ok ? "tamam  " : "BULGU  ") + s); Yaz(); }
        void Yaz() { File.WriteAllText(Path.Combine(dir, "rapor.txt"), rap.ToString()); }
        IEnumerator Gec(float sn) { for (int i = 0, n = Mathf.CeilToInt(sn * 30f); i < n; i++) yield return Kare(); }
        IEnumerator Cek(string ad)
        {
            yield return new WaitForEndOfFrame(); var t = new Texture2D(Screen.width, Screen.height, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, Screen.width, Screen.height), 0, 0); t.Apply();
            File.WriteAllBytes(Path.Combine(dir, ad + ".png"), t.EncodeToPNG()); Destroy(t);
        }
    }
}
