// Parça resimleri (2026-12-22, desenli skinler): Dükkan ve Oyuncum kartlarındaki esya_<kimlik>.png'ler. Eskiler Blender'da
// çizilmişti (tool/karakter/tenis.py BOYA_TAG); yeni parçaların deseni oyunun kendi dokusu (Game/DesenDoku) ve uv'si
// (Editor/KarakterImport) olduğundan resim de oyunun kendisinde çekilir: CI aynı Linux oyuncusunu `-tsesya <klasör>` ile
// açar (unity-ekran.yml), oyuncu Oyuncum ekranının vitrin duruşunda her parçayı tek tek giyer, ayrı bir kamera parçanın
// sınırlarına göre kadrajlar ve 384×272 PNG yazar (eskileriyle aynı boy ve lacivert zemin). PNG'ler ekran-sonuc dalına
// gider, buradan Resources/ui/ altına elle alınır. Yalnız bu argümanla açılır; mağaza derlemesinde çalışmaz.
// 2026-12-26 (yasin: "skin kısmı daha göze hitap eder olmalı"): resimler saydam zeminli ürün resmi oldu. Gövde çizilmez (görünmez manken): forma
// arkadan (maçta sırt görünür), yakası gövde ağının biye üçgenleriyle; içi koyu; ayakkabı çift, raket ve bant tek başına. Zemini kart
// koyar (sınıf rengi, Menu.Vitrin.cs). Sevinçler hareketin ortasından bütün oyuncu. Ayrıca takım resimleri: takim_<t>.png (512×376), erkek
// önden ve kadın arkadan, aynı takımla.
// Kadraj: oyuncu ayrı bir katmana (KATMAN) alınır, kamera yalnız onu görür (kort ve rakip girmez); yön menü kamerasından
// oyuncuya bakış, mesafe sınır küresini dolduracak kadar. Sevinç parçaları resim almaz (kartta yıldız simgesi).
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using TennisSmash.Core;
using UnityEngine;

namespace TennisSmash.Game
{
    public class EsyaFoto : MonoBehaviour
    {
        const int KATMAN = 30, EN = 384, BOY = 272, TEN = 512, TBOY = 376, KAT = 3;   // KAT: 3 kat büyük çizilip küçültülür (yumuşak ve doğru alfalı kenar)
        GameRoot root; string dir; readonly StringBuilder rap = new StringBuilder();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            var a = System.Environment.GetCommandLineArgs(); string d = null;
            for (int i = 0; i < a.Length - 1; i++) if (a[i] == "-tsesya") d = a[i + 1];
            if (d == null) return;
            var g = new GameObject("esya_foto"); g.AddComponent<EsyaFoto>().dir = d; DontDestroyOnLoad(g);
        }

        void Awake() { Time.captureFramerate = 30; Saat.Sabit = true; }
        IEnumerator Bekle(float sn) { int n = Mathf.CeilToInt(sn * 30f); for (int i = 0; i < n; i++) yield return null; }   // saat kareye kilitli (r278: gerçek saatle kamera geçişi bitmeden yön ölçülüyordu)

        IEnumerator Start()
        {
            Directory.CreateDirectory(dir); QualitySettings.vSyncCount = 0;
            yield return null; root = FindFirstObjectByType<GameRoot>();
            if (root == null) { File.WriteAllText(Path.Combine(dir, "esya_rapor.txt"), "GameRoot yok\n"); Application.Quit(1); yield break; }
            Kayit.gecici = true; Kayit.Yukle(); root.AcilisKapat(); yield return Bekle(1f);
            root.Men.TurAc(false, 0, -1); yield return Bekle(1.2f);
            var go = new GameObject("esya_kamera"); kam = go.AddComponent<Camera>(); kam.enabled = false; kam.clearFlags = CameraClearFlags.SolidColor; kam.backgroundColor = new Color(0, 0, 0, 0);
            kam.cullingMask = 1 << KATMAN; kam.fieldOfView = 20f; kam.nearClipPlane = .004f; kam.farClipPlane = 60f; kam.allowMSAA = false;
            // Stüdyo ışığı: kameranın sol üstünden ana ışık, sağdan soğuk kenar; sahnenin kendi ışıkları kapalı. Her parçada aynı.
            foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None)) l.enabled = false;
            Isik(go.transform, 1.05f, new Color(1f, .97f, .93f), new Vector3(.45f, -.55f, .70f), LightShadows.Soft); Isik(go.transform, .55f, new Color(.80f, .90f, 1f), new Vector3(-.85f, -.15f, .15f), LightShadows.None); RenderSettings.ambientLight = new Color(.46f, .47f, .50f);
            var ic = Shader.Find("Hidden/Internal-Colored"); if (ic != null) { icM = new Material(ic); icM.SetInt("_SrcBlend", 1); icM.SetInt("_DstBlend", 0); icM.SetInt("_Cull", 1); icM.SetInt("_ZWrite", 1); icM.SetInt("_ZTest", 4); } else rap.AppendLine("ic malzemesi yok");
            Vector3 on = root.Cam.transform.position - root.Ben.transform.position; on.y = 0f; on.Normalize(); int n = 0; var giy = (int[])Kayit.giyili.Clone();
            for (int i = 0; i < Kayit.P.Length; i++)
            {
                var p = Kayit.P[i]; if (p.kat == Kategori.Sevinc || p.kat >= Kategori.Bas && p.model == null) continue; var g = (int[])giy.Clone(); g[(int)p.kat] = i; root.Giydir(g); yield return null; yield return null;
                Topla(p.kat); if (nokta.Count == 0) { rap.AppendLine(i + " " + p.ad + ": ağ yok"); Temizle(); continue; }
                Vector3 yon, ust = Vector3.up;
                if (p.kat == Kategori.Raket && kordajT != null) { yon = kordajT.up; if (Vector3.Dot(yon, on) < 0f) yon = -yon; ust = Quaternion.AngleAxis(-52f, yon) * kordajT.forward; yon = Quaternion.AngleAxis(14f, ust) * yon; }
                else { float y = p.kat == Kategori.Forma ? 196f : p.kat == Kategori.Sort ? 20f : p.kat == Kategori.Ayakkabi ? 58f : p.kat == Kategori.Kulak ? 70f : p.model == "sapka_ters" ? 150f : 26f, e = p.kat == Kategori.Ayakkabi ? 24f : p.kat == Kategori.Bant ? 34f : p.kat == Kategori.Bilek ? 28f : p.model == "bant" ? 24f : 6f; yon = Quaternion.Euler(0f, y, 0f) * on; yon = Quaternion.AngleAxis(-e, Vector3.Cross(Vector3.up, yon)) * yon; }
                var px = Cek(yon, ust, EN, BOY, 1.07f, .5f, Color.Lerp(Kit.Hex(p.renk), Color.black, .62f)); Yaz(px, EN, BOY, "esya_" + i); n++; rap.AppendLine(i + " " + p.kat + " " + p.ad + " nokta " + nokta.Count + " baskı " + SporcuView.SkinSay + " dolu %" + Doluluk(px)); Temizle();
            }
            // Sevinçler: hareketin ortası, bütün oyuncu, varsayılan kıyafetle.
            for (int i = 0; i < Kayit.P.Length; i++)
            {
                // En açık an: iki elin hazır duruştan uzaklığının en büyük olduğu kare (saat kareye kilitli).
                if (Kayit.P[i].kat != Kategori.Sevinc) continue; root.Men.TurAc(false, (int)Kategori.Sevinc, i); yield return null; yield return null; Color[] px = null; float en = -1f; Vector3 e0 = Vector3.zero, f0 = Vector3.zero;
                for (int f = 0; f < 48; f++)
                {
                    yield return new WaitForEndOfFrame(); Transform er = Kemik(root.Ben, "hand_r"), el = Kemik(root.Ben, "hand_l"); if (er == null || el == null) break; if (f == 0) { e0 = er.position; f0 = el.position; }
                    float u = (er.position - e0).magnitude + (el.position - f0).magnitude + .6f * Mathf.Max(0f, Mathf.Max(er.position.y - e0.y, el.position.y - f0.y)); if (u < en * 1.06f + .02f) { yield return null; continue; } en = u;
                    Topla(Kategori.Sevinc); px = Cek(Quaternion.Euler(0f, -14f, 0f) * on, Vector3.up, EN, BOY, 1.06f, .5f, Color.black); Temizle(); yield return null;
                }
                if (px == null) continue; Yaz(px, EN, BOY, "esya_" + i); n++; rap.AppendLine(i + " sevinç " + Kayit.P[i].ad + " en " + en.ToString("0.00") + " dolu %" + Doluluk(px));
            }
            // Takımlar: arkada kadın sırttan, önde erkek önden (aynı takım, aynı duruş).
            root.Men.TurAc(false, 0, -1); yield return Bekle(.4f); var tmp = new int[8]; var arka = new Color[Katalog.T.Length][];
            for (int b = 1; b >= 0; b--)
            {
                var k = Kisi.Ilk; k.beden = b; if (b == 1) { k.renk = 1; } Kayit.kisi = k;
                for (int t = 0; t < Katalog.T.Length; t++)
                {
                    var g = (int[])giy.Clone(); int m = Katalog.TakimParca(t, tmp); for (int j = 0; j < m; j++) g[(int)Kayit.P[tmp[j]].kat] = tmp[j]; root.Giydir(g); yield return null; yield return null; Topla(Kategori.Sevinc);
                    var px = Cek(Quaternion.Euler(0f, b == 1 ? 196f : 12f, 0f) * on, Vector3.up, TEN, TBOY, b == 1 ? .80f : .74f, b == 1 ? .33f : .68f, Color.black, b == 1 ? .10f : .135f); Temizle();
                    if (b == 1) arka[t] = px; else { var a = arka[t]; for (int j = 0; j < px.Length; j++) { float s = 1f - px[j].a; px[j] = new Color(px[j].r + a[j].r * s, px[j].g + a[j].g * s, px[j].b + a[j].b * s, px[j].a + a[j].a * s); } Yaz(px, TEN, TBOY, "takim_" + t); n++; }
                }
            }
            rap.AppendLine("resim " + n); File.WriteAllText(Path.Combine(dir, "esya_rapor.txt"), rap.ToString()); Application.Quit(0);
        }

        GameObject Isik(Transform ust, float s, Color c, Vector3 yon, LightShadows g) { var o = new GameObject("foto_isik"); o.transform.SetParent(ust, false); var l = o.AddComponent<Light>(); l.type = LightType.Directional; l.intensity = s; l.color = c; l.shadows = g; l.shadowStrength = .45f; l.renderMode = LightRenderMode.ForcePixel; o.transform.localRotation = Quaternion.LookRotation(yon); return o; }

        // ---------- görünmez manken ----------
        Camera kam; Material icM; readonly List<Vector3> nokta = new List<Vector3>(); readonly List<GameObject> gecici = new List<GameObject>(); readonly List<Renderer> cizilen = new List<Renderer>(); Transform kordajT;
        // O anki pozdaki ağları (yalnız istenen parça; Sevinç = bütün oyuncu) durağan kopyaya alır, noktalarını toplar; asıllar çizilmez.
        void Topla(Kategori k)
        {
            nokta.Clear(); kordajT = null; var pel = Kemik(root.Ben, "pelvis"); float belY = pel != null ? pel.position.y + .12f : -9f;   // biye: şort şeridi değil, yaka ve kol ağzı
            string et = k == Kategori.Forma ? "forma" : k == Kategori.Sort ? "sort" : k == Kategori.Ayakkabi ? "ayakkabi" : k == Kategori.Bant || k == Kategori.Bas ? "bas" : k == Kategori.Goz ? "goz" : k == Kategori.Bilek ? "bilek" : k == Kategori.Kulak ? "kulak" : null; bool hep = k == Kategori.Sevinc;
            foreach (var r in root.Ben.GetComponentsInChildren<Renderer>(false))
            {
                if (!r.enabled) continue; string ad = r.name; int c = ad.LastIndexOf("__", System.StringComparison.Ordinal); string e = c >= 0 ? ad.Substring(c + 2) : ""; if (ad == "kordaj") kordajT = r.transform; bool raket = ad == "tutus" || ad == "bogaz" || ad == "cerceve" || ad == "kordaj", biye = false;
                var sk = r as SkinnedMeshRenderer; bool al = hep ? sk != null || raket : k == Kategori.Raket ? raket : e == et; if (!al && k == Kategori.Forma && sk != null && Govde(sk)) al = biye = true;
                if (!al) continue; Mesh m;
                if (sk != null) { m = new Mesh(); sk.BakeMesh(m, true); } else { var f = r.GetComponent<MeshFilter>(); if (f == null || f.sharedMesh == null) continue; m = f.sharedMesh; }
                if (biye) { m = Biye(m, r.transform.localToWorldMatrix, belY); if (m == null) continue; } if (k == Kategori.Ayakkabi) Yanastir(m, r.transform); if (k == Kategori.Bilek || k == Kategori.Kulak) Tek(m, r.transform);
                var o = new GameObject("foto_" + ad); o.layer = KATMAN; o.transform.SetPositionAndRotation(r.transform.position, r.transform.rotation); o.transform.localScale = r.transform.lossyScale; o.AddComponent<MeshFilter>().sharedMesh = m; var y = o.AddComponent<MeshRenderer>(); y.sharedMaterials = r.sharedMaterials; gecici.Add(o); cizilen.Add(y);
                var l2w = o.transform.localToWorldMatrix; var v = m.vertices; if (biye) continue; for (int i = 0; i < v.Length; i += hep ? 3 : 1) nokta.Add(l2w.MultiplyPoint3x4(v[i]));
            }
        }
        void Temizle() { foreach (var g in gecici) Destroy(g); gecici.Clear(); cizilen.Clear(); }
        static bool Govde(SkinnedMeshRenderer s) { var m = s.sharedMaterial; return m != null && m.name.StartsWith("atlet_govde", System.StringComparison.Ordinal) && !s.name.Contains("sac") && !s.name.EndsWith("__ayakkabi"); }
        // Gövde ağından yalnız yaka ve kol ağzı biyesi (atlas hücresi #F7F7F6).
        static Mesh Biye(Mesh m, Matrix4x4 w, float belY)
        {
            var at = Resources.Load<Texture2D>("karakter/atlet_govde"); var uv = m.uv; if (at == null || uv.Length != m.vertexCount) return null; var ix = m.triangles; var v = m.vertices; var al = new List<int>(); Color b = Kit.Hex("#F7F7F6");
            for (int i = 0; i < ix.Length; i += 3) { if (w.MultiplyPoint3x4(v[ix[i]]).y < belY) continue; var u = (uv[ix[i]] + uv[ix[i + 1]] + uv[ix[i + 2]]) / 3f; var c = at.GetPixel((int)(u.x * at.width), (int)(u.y * at.height)); if (Mathf.Abs(c.r - b.r) < .0045f && Mathf.Abs(c.g - b.g) < .0045f && Mathf.Abs(c.b - b.b) < .0045f) { al.Add(ix[i]); al.Add(ix[i + 1]); al.Add(ix[i + 2]); } }
            if (al.Count == 0) return null; m.subMeshCount = 1; m.SetTriangles(al, 0); return m;
        }
        // Bileklik ve küpe: çiftin teki (saat zaten tek; iki bilek duruşta uzak, resimde ikisi de küçük kalırdı).
        static void Tek(Mesh m, Transform t)
        {
            var v = m.vertices; float x0 = 1e9f, x1 = -1e9f; var x = new float[v.Length]; for (int i = 0; i < v.Length; i++) { x[i] = t.localToWorldMatrix.MultiplyPoint3x4(v[i]).x; x0 = Mathf.Min(x0, x[i]); x1 = Mathf.Max(x1, x[i]); } if (x1 - x0 < .13f) return;
            float o = (x0 + x1) * .5f; var ix = m.triangles; var al = new List<int>(); for (int i = 0; i < ix.Length; i += 3) if (x[ix[i]] < o) { al.Add(ix[i]); al.Add(ix[i + 1]); al.Add(ix[i + 2]); } int b = al.Count > 0 ? al[0] : 0; for (int i = 0; i < v.Length; i++) if (x[i] >= o) v[i] = v[b]; m.vertices = v; m.SetTriangles(al, 0); m.RecalculateBounds();
        }
        // Ayakkabı çifti: duruşta ayaklar açık; sol tek sağa yanaştırılır ki resimde ikisi de büyük dursun.
        static void Yanastir(Mesh m, Transform t)
        {
            var v = m.vertices; var w = new Vector3[v.Length]; for (int i = 0; i < v.Length; i++) w[i] = t.localToWorldMatrix.MultiplyPoint3x4(v[i]); float x0 = 1e9f, x1 = -1e9f; foreach (var p in w) { x0 = Mathf.Min(x0, p.x); x1 = Mathf.Max(x1, p.x); }
            float o = (x0 + x1) * .5f; Vector3 a = Vector3.zero, b = Vector3.zero; int na = 0, nb = 0; foreach (var p in w) if (p.x < o) { a += p; na++; } else { b += p; nb++; } if (na == 0 || nb == 0) return; a /= na; b /= nb;
            var kay = a + new Vector3(.155f, 0f, .05f) - b; kay.y = 0f; var ters = t.worldToLocalMatrix; for (int i = 0; i < v.Length; i++) if (w[i].x >= o) v[i] = ters.MultiplyPoint3x4(w[i] + kay); m.vertices = v; m.RecalculateBounds();
        }
        // yon: nesneden kameraya. Kadraj noktalara göre: doldurma payı, orta x (0–1; takım resminde iki oyuncu yan yana). Dönüş: ön çarpımlı alfa.
        Color[] Cek(Vector3 yon, Vector3 ust, int w, int h, float pay, float ortaX, Color icRenk, float asagi = 0f)
        {
            var q = Quaternion.LookRotation(-yon.normalized, ust); Vector3 sag = q * Vector3.right, yuk = q * Vector3.up; float a0 = 1e9f, a1 = -1e9f, b0 = 1e9f, b1 = -1e9f, d0 = 1e9f, d1 = -1e9f; Vector3 ileri = q * Vector3.forward;
            foreach (var p in nokta) { float a = Vector3.Dot(p, sag), b = Vector3.Dot(p, yuk), d = Vector3.Dot(p, ileri); a0 = Mathf.Min(a0, a); a1 = Mathf.Max(a1, a); b0 = Mathf.Min(b0, b); b1 = Mathf.Max(b1, b); d0 = Mathf.Min(d0, d); d1 = Mathf.Max(d1, d); }
            float tan = Mathf.Tan(kam.fieldOfView * .5f * Mathf.Deg2Rad), en = ortaX == .5f ? 1f : 9f, uz = Mathf.Max((b1 - b0) * .5f / tan, (a1 - a0) * .5f / (tan * en * w / h)) * pay; Vector3 m = sag * (a0 + a1) * .5f + yuk * (b0 + b1) * .5f + ileri * (d0 + d1) * .5f;
            uz += (d1 - d0) * .5f; kam.aspect = (float)w / h; kam.transform.SetPositionAndRotation(m - ileri * uz - yuk * ((b1 - b0) * asagi * -1f) - sag * ((ortaX - .5f) * 2f * tan * uz * w / h), q);
            int W = w * KAT, H = h * KAT; var rt = RenderTexture.GetTemporary(W, H, 24, RenderTextureFormat.ARGB32); kam.targetTexture = rt; kam.aspect = (float)w / h; kam.clearFlags = CameraClearFlags.SolidColor;
            if (icM != null)
            {   // önce iç yüzler koyu (boş yaka ve kol içi), sonra dış yüzler üstüne
                icM.SetColor("_Color", new Color(icRenk.r, icRenk.g, icRenk.b, 1f)); var eski = new List<Material[]>(); foreach (var r in cizilen) { eski.Add(r.sharedMaterials); var y = new Material[r.sharedMaterials.Length]; for (int i = 0; i < y.Length; i++) y[i] = icM; if (r.name != "foto_kordaj") r.sharedMaterials = y; else r.enabled = false; }
                kam.Render(); for (int i = 0; i < cizilen.Count; i++) { cizilen[i].sharedMaterials = eski[i]; cizilen[i].enabled = true; } kam.clearFlags = CameraClearFlags.Depth;
            }
            kam.Render(); var once = RenderTexture.active; RenderTexture.active = rt; var tx = new Texture2D(W, H, TextureFormat.RGBA32, false); tx.ReadPixels(new Rect(0, 0, W, H), 0, 0); tx.Apply(); RenderTexture.active = once; kam.targetTexture = null; RenderTexture.ReleaseTemporary(rt);
            var s = tx.GetPixels32(); Destroy(tx); var o = new Color[w * h]; float bol = 1f / (KAT * KAT * 255f);
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) { float r = 0, g = 0, b = 0, a = 0; for (int j = 0; j < KAT; j++) for (int i = 0; i < KAT; i++) { var c = s[(y * KAT + j) * W + x * KAT + i]; r += c.r; g += c.g; b += c.b; a += c.a; } o[y * w + x] = new Color(r * bol, g * bol, b * bol, a * bol); }
            return o;
        }
        static Transform Kemik(PlayerView ben, string ad) { foreach (var t in ben.GetComponentsInChildren<Transform>(true)) if (t.name == ad) return t; return null; }
        static int Doluluk(Color[] p) { int n = 0; foreach (var c in p) if (c.a > .5f) n++; return 100 * n / p.Length; }
        void Yaz(Color[] p, int w, int h, string ad)
        {
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false); var o = new Color[p.Length]; for (int i = 0; i < p.Length; i++) { float a = p[i].a; o[i] = a > .004f ? new Color(Mathf.Clamp01(p[i].r / a), Mathf.Clamp01(p[i].g / a), Mathf.Clamp01(p[i].b / a), Mathf.Clamp01(a)) : new Color(0, 0, 0, 0); }
            t.SetPixels(o); t.Apply(); File.WriteAllBytes(Path.Combine(dir, ad + ".png"), t.EncodeToPNG()); Destroy(t);
        }
    }
}
