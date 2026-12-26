// Saç (2026-12-26, yasin: "Kaliteyi artıralım blender kullanmalısın", "Yine saç modelleri ve aksesuarlar falan da seçişebilmeli").
// Modeller tool/karakter/sac.py'den (Resources/kesim/sac_<kimlik>.bytes), shader kesim/Sac. Saç bir ağdır: iki gövdede aynı üçgen, yeri o
// gövdenin kafatasından. Kuyruk ve örgüler kendi eklemlerini taşır ('@' adlı): başa bağlı yay zinciri olarak burada salınır. Zincir vücuda
// dinlenme duruşundan daha çok yaklaşamaz (boyun ve sırt ekseni), böylece sırtın içine girmez. Oyuncu ve rakip aynı yoldan geçer.
using System.Collections.Generic;
using TennisSmash.Core;
using UnityEngine;

namespace TennisSmash.Game
{
    public partial class SporcuView
    {
        class Halkacik { public Transform t; public int ust; public Vector3 uc; public Vector3 yer, hiz; public float uzak; public Quaternion ilk; }
        readonly List<Halkacik> salinan = new List<Halkacik>(); Transform sirtA, sirtB; bool sacYeni;
        static readonly int S_TOKA = Shader.PropertyToID("_Toka"), S_RENK = Shader.PropertyToID("_Color");
        const float SAC_YAY = 95f, SAC_SONUM = 7.2f, SAC_CEKIM = 16f;   // ~1,5 Hz, çabuk söner

        void SacGiy(Kisi k)
        {
            var r = yeniR[K_SAC]; if (r == null) return; string ad = "sac_" + Kisi.SAC[k.Sac]; var ka = KesimOku(ad); if (ka == null || ka.ag[beden] == null) { ad = "sac_" + Kisi.SAC[0]; ka = KesimOku(ad); if (ka == null) return; }
            var m = r.sharedMaterial; if (m == null) { m = new Material(Resources.Load<Shader>("kesim/Sac")) { name = "sac" }; m.SetTexture(S_KN, Resources.Load<Texture2D>("kesim/sac_n")); r.sharedMaterial = m; }
            m.SetColor(S_RENK, Kit.Hex(Kisi.RENK[k.renk])); m.SetColor(S_TEN, Kit.Hex(Kisi.TEN[k.ten]));
            if (yeniAd[K_SAC] == ad) return; yeniAd[K_SAC] = ad; Zincir(ka); SacAgi(); DeriGizle();
        }
        // Baş parçasının altındaki saç (2026-12-26): parça, başın merkezinden her yönde saçın çıkabileceği en uzak yeri taşır (tool/karakter/aksesuar.py
        // sinir). Saç köşesi o sınırın hemen altına bastırılır; şapka, siperlik, bandana ve bant her saça böyle oturur. Kuyruk ve örgü ('@' eklemli) dışarıda kalır.
        static readonly Dictionary<string, Mesh> basikSac = new Dictionary<string, Mesh>();
        void SacAgi()
        {
            var r = yeniR[K_SAC]; if (r == null || yeniAd[K_SAC] == null) return; var ka = KesimOku(yeniAd[K_SAC]); var m = ka.Ag(beden, Uzak); var bp = yeniAd[K_BAS] != null ? KesimOku(yeniAd[K_BAS]) : null;
            if (bp != null && bp.sinir != null)
            {
                string an = yeniAd[K_SAC] + "|" + yeniAd[K_BAS] + "|" + beden + (Uzak ? "u" : ""); Mesh y;
                if (!basikSac.TryGetValue(an, out y) || y == null)
                {
                    y = Instantiate(m); y.name = an; var v = y.vertices; var w = y.boneWeights; Vector3 c = bp.merkez[beden]; var t = bp.sinir[beden]; const float K = .0035f; var kuy = new bool[ka.kemik.Length]; for (int i = 0; i < kuy.Length; i++) kuy[i] = ka.kemik[i][0] == '@';
                    for (int i = 0; i < v.Length; i++)
                    {
                        float ks = (kuy[w[i].boneIndex0] ? w[i].weight0 : 0f) + (kuy[w[i].boneIndex1] ? w[i].weight1 : 0f) + (kuy[w[i].boneIndex2] ? w[i].weight2 : 0f) + (kuy[w[i].boneIndex3] ? w[i].weight3 : 0f); if (ks > .5f) continue;
                        Vector3 d = v[i] - c; float u = d.magnitude; if (u < 1e-4f) continue; d /= u; float a = Mathf.Repeat(Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, 360f) / 5f, e = (Mathf.Asin(Mathf.Clamp(d.y, -1f, 1f)) * Mathf.Rad2Deg + 90f) / 5f; int ia = Mathf.Min((int)a, 71), ie = Mathf.Min((int)e, 35); a -= ia; e -= ie;
                        float L = Mathf.Lerp(Mathf.Lerp(t[ia * 37 + ie], t[(ia + 1) * 37 + ie], a), Mathf.Lerp(t[ia * 37 + ie + 1], t[(ia + 1) * 37 + ie + 1], a), e) * 1e-5f; if (u > L - K) v[i] = c + d * (L - K * Mathf.Exp(-(u - (L - K)) / K));
                    }
                    y.vertices = v; basikSac[an] = y;
                }
                m = y;
            }
            Bagla(r, ka, m);
        }
        void Zincir(KesimAg ka)
        {
            foreach (var h in salinan) if (h.t != null) { kemikler.Remove(h.t.name); if (h.ust < 0) Destroy(h.t.gameObject); } salinan.Clear(); if (ka.eklem == null || ka.eklem.Length == 0) return;
            Transform bas; Matrix4x4 B; if (!kemikler.TryGetValue("head", out bas) || !baglar[beden].TryGetValue("head", out B)) return; kemikler.TryGetValue("spine_02", out sirtA); kemikler.TryGetValue("neck_01", out sirtB); var p = ka.eklemYer[beden];
            for (int i = 0; i < p.Length; i++)
            {
                int u = ka.eklemUst[i]; var t = new GameObject(ka.eklem[i]).transform; var h = new Halkacik { t = t, ust = u };
                if (u < 0) { t.SetParent(bas, false); t.localPosition = B.MultiplyPoint3x4(p[i]); t.localRotation = Quaternion.LookRotation(B.GetColumn(2), B.GetColumn(1)); t.localScale = Vector3.one * ((Vector3)B.GetColumn(1)).magnitude; }
                else { t.SetParent(salinan[u].t, false); t.localPosition = p[i] - p[u]; }
                h.ilk = t.localRotation; bool son = i + 1 >= p.Length || ka.eklemUst[i + 1] != i; h.uc = son ? (u >= 0 ? p[i] - p[u] : new Vector3(0, -.06f, 0)) : p[i + 1] - p[i];
                kemikler[ka.eklem[i]] = t; baglar[beden][ka.eklem[i]] = Matrix4x4.Translate(-p[i]); salinan.Add(h);
            }
            sacYeni = true;
        }
        // Saç resmi (SacFoto): baş ve saç, dinlenme duruşunda durağan. Malzemeler paylaşılan iki kopya.
        static Material bustTen, bustSac; static readonly Dictionary<string, Mesh> bustBas = new Dictionary<string, Mesh>();
        public static bool Bust(Kisi k, int sac, MeshFilter bas, MeshFilter sc)
        {
            var t = KesimOku("deri"); var s = KesimOku("sac_" + Kisi.SAC[sac]); if (t == null || s == null || t.ag[k.beden] == null || s.ag[k.beden] == null) return false;
            if (bustTen == null) { bustTen = new Material(Resources.Load<Shader>("kesim/Deri")); bustSac = new Material(Resources.Load<Shader>("kesim/Sac")); bustSac.SetTexture(S_KN, Resources.Load<Texture2D>("kesim/sac_n")); bustSac.SetColor(S_TOKA, Kit.Hex("#F6F1E7")); }
            string d = k.beden == 0 ? "kesim/deri_e" : "kesim/deri_k"; bustTen.mainTexture = Resources.Load<Texture2D>(d); bustTen.SetTexture(S_KN, Resources.Load<Texture2D>(d + "_n")); bustTen.SetColor(S_TEN, Kit.Hex(Kisi.TEN[k.ten])); bustTen.SetColor(S_KAS, Kit.Hex(Kisi.RENK[k.renk]) * .62f);
            bustSac.SetColor(S_RENK, Kit.Hex(Kisi.RENK[k.renk])); bustSac.SetColor(S_TEN, Kit.Hex(Kisi.TEN[k.ten]));
            Mesh m; string an = "bust" + k.beden; if (!bustBas.TryGetValue(an, out m) || m == null)
            {   // yalnız baş, boyun ve omuz başı; saçın altındaki deri çizilmez (bütün saçlarda aynı üçgenler)
                m = Instantiate(t.ag[k.beden]); m.name = an; var v = m.vertices; var ix = m.triangles; var g = s.gizli[k.beden]; var al = new List<int>(); for (int i = 0; i < ix.Length; i += 3) { int q = i / 3; if (v[ix[i]].y < 1.40f || g != null && q >> 3 < g.Length && (g[q >> 3] >> (q & 7) & 1) != 0) continue; al.Add(ix[i]); al.Add(ix[i + 1]); al.Add(ix[i + 2]); }
                m.SetTriangles(al, 0); m.RecalculateBounds(); bustBas[an] = m;
            }
            bas.sharedMesh = m; bas.GetComponent<MeshRenderer>().sharedMaterial = bustTen; sc.sharedMesh = s.ag[k.beden]; sc.GetComponent<MeshRenderer>().sharedMaterial = bustSac; return true;
        }
        // Dünya uzayında yay zinciri: hedef, dinlenme yönü ile yerçekiminin arası; uzunluk sabit, sırta yaklaşma sınırı var.
        public void SacSalla(float dt)
        {
            if (salinan.Count == 0 || dt <= 0f && !sacYeni) return; dt = Mathf.Min(dt, .05f); int adim = dt > .02f ? 2 : 1; float s = dt / adim;
            for (int i = 0; i < salinan.Count; i++)
            {
                var h = salinan[i]; h.t.localRotation = h.ilk; Vector3 k = h.t.position, d = h.t.TransformVector(h.uc), hedef = k + d; float L = d.magnitude; if (sacYeni) { h.yer = hedef; h.hiz = Vector3.zero; h.uzak = Eksenden(hedef) * .97f; }
                if ((h.yer - hedef).sqrMagnitude > .25f) { h.yer = hedef; h.hiz = Vector3.zero; }   // ışınlanma (sayı başı, tur)
                for (int a = 0; a < adim; a++) { h.hiz += ((hedef - h.yer) * SAC_YAY + Vector3.down * SAC_CEKIM * L * (1f - Mathf.Clamp01(-d.y / L)) * 3f - h.hiz * SAC_SONUM) * s; h.yer += h.hiz * s; }
                Vector3 y = h.yer - k; if (y.sqrMagnitude < 1e-8f) y = d; float aci = Vector3.Angle(d, y); if (aci > 62f) y = Vector3.RotateTowards(d, y, 62f * Mathf.Deg2Rad, 0f); y = y.normalized * L; Vector3 yr = Ayir(k + y, h.uzak) - k; y = yr.normalized * L;
                Vector3 yeni = k + y; h.hiz = Vector3.ProjectOnPlane(h.hiz, y / L); h.yer = yeni; h.t.rotation = Quaternion.FromToRotation(d, y) * h.t.rotation;
            }
            sacYeni = false;
        }
        Vector3 EksenYeri(Vector3 p) { Vector3 a = sirtA.position, b = sirtB.position, ab = b - a; return a + ab * Mathf.Clamp(Vector3.Dot(p - a, ab) / Mathf.Max(1e-6f, ab.sqrMagnitude), 0f, 1.15f); }
        float Eksenden(Vector3 p) { return sirtA == null || sirtB == null ? 0f : (p - EksenYeri(p)).magnitude; }
        Vector3 Ayir(Vector3 p, float en) { if (sirtA == null || sirtB == null) return p; Vector3 e = EksenYeri(p), d = p - e; float u = d.magnitude; return u < en && u > 1e-5f ? e + d * (en / u) : p; }
    }
}
