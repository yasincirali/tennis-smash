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
            if (yeniAd[K_SAC] == ad) return; yeniAd[K_SAC] = ad; Zincir(ka); Bagla(r, ka, ka.ag[beden]); DeriGizle();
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
