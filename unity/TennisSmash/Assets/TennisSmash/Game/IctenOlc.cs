// İçten geçme ölçümü (2026-12-22; yasin kuralı: "Sevinç ve kutlama hareketleri vücudun içinden geçmesin; yeni hareket eklerken içten
// geçme kontrolünü çalıştır"). tool/karakter/tenis.py ICTEN=1 yalnız klip pozlarını (Blender) ölçer; sevinçler oyunda, klibin üstüne
// kemik dönüşüyle kurulduğu için orada görünmez. Bu sınıf o karede ekrana çizilen gövdeyi (SkinnedMeshRenderer.BakeMesh) alır ve
// raketin iskelet çizgilerini (boğaz, çerçeve, teller) ve iki ön kolu gövdenin üçgenlerine karşı sınar. Yalnız ekran turu çağırır.
//  • Raket: sapın elde kalan kısmı (ilk 20 cm) hariç; hedef bütün parçalar (gövde ağı, forma, şort, saç, bant, ayakkabı).
//  • Ön kol: dirsekten bileğe orta çizgi + çevresinde 3 cm'lik dört çizgi; hedef forma ve şort (kolun kendi derisi gövde ağındadır)
//    ve gövde ağı yalnız orta çizgiyle (kemik kendi derisini kesmez; başı, boynu ya da öteki kolu keserse sayılır).
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace TennisSmash.Game
{
    public static class IctenOlc
    {
        struct Cizgi { public Vector3 a, b; public string ad; public bool kol, orta; }
        static readonly List<Cizgi> cz = new List<Cizgi>(); static readonly List<Vector3> vs = new List<Vector3>(); static readonly List<int> ix = new List<int>(); static Mesh pis;

        static Transform Bul(Transform m, string ad) { foreach (var t in m.GetComponentsInChildren<Transform>(true)) if (t.name == ad) return t; return null; }

        // Kesişen üçgene en yakın kemik: iki elle tutulan raketin sol eli (bilerek değen yer) gerçek içten geçmeden ayrılsın.
        static string Yakin(Transform model, Vector3 p, string haric = null)
        {
            string en = "?"; float d = 9f; foreach (var t in model.GetComponentsInChildren<Transform>(true)) { if (t.name.StartsWith("raket", System.StringComparison.Ordinal) || t.GetComponent<Renderer>() != null || t.IsChildOf(Bul(model, "raket_pivot")) || haric != null && t.name.EndsWith(haric, System.StringComparison.Ordinal)) continue; float m = (t.position - p).magnitude; if (m < d) { d = m; en = t.name; } }
            return en + " " + (d * 100f).ToString("0") + " cm";
        }

        static void Raket(Transform model)
        {
            var k = Bul(model, "tenis_raketi"); if (k == null) return;
            System.Action<Vector3, Vector3, string> E = (a, b, ad) => cz.Add(new Cizgi { a = k.TransformPoint(a), b = k.TransformPoint(b), ad = ad });
            E(new Vector3(0, 0, .20f), new Vector3(0, 0, .26f), "boğaz"); E(new Vector3(0, 0, .26f), new Vector3(.075f, 0, .375f), "boğaz"); E(new Vector3(0, 0, .26f), new Vector3(-.075f, 0, .375f), "boğaz");
            const int N = 20; for (int i = 0; i < N; i++) { float t = i * Mathf.PI * 2f / N, u = (i + 1) * Mathf.PI * 2f / N; E(new Vector3(Mathf.Cos(t) * .13f, 0, .52f + Mathf.Sin(t) * .165f), new Vector3(Mathf.Cos(u) * .13f, 0, .52f + Mathf.Sin(u) * .165f), "çerçeve"); }
            for (int i = -2; i <= 2; i++) { float z = i * .06f, x = .13f * Mathf.Sqrt(Mathf.Max(0f, 1f - z * z / (.165f * .165f))); E(new Vector3(-x, 0, .52f + z), new Vector3(x, 0, .52f + z), "tel"); }
            for (int i = -1; i <= 1; i++) { float x = i * .06f, z = .165f * Mathf.Sqrt(1f - x * x / (.13f * .13f)); E(new Vector3(x, 0, .52f - z), new Vector3(x, 0, .52f + z), "tel"); }
        }
        static void Kol(Transform model, string y)
        {
            Transform d = Bul(model, "lowerarm_" + y), e = Bul(model, "hand_" + y); if (d == null || e == null) return;
            Vector3 a = d.position, b = e.position, f = (b - a).normalized, s = Vector3.Cross(f, Mathf.Abs(f.y) < .9f ? Vector3.up : Vector3.right).normalized, u = Vector3.Cross(f, s); a = Vector3.Lerp(a, b, .3f);
            string ad = y == "l" ? "sol kol" : "sağ kol"; cz.Add(new Cizgi { a = a, b = b, ad = ad, kol = true, orta = true });
            foreach (var o in new[] { s, -s, u, -u }) cz.Add(new Cizgi { a = a + o * .03f, b = b + o * .03f, ad = ad, kol = true });
        }

        // Çizgi–üçgen kesişimi (Möller–Trumbore, iki yüz).
        static bool Keser(Vector3 p, Vector3 q, Vector3 a, Vector3 b, Vector3 c)
        {
            Vector3 d = q - p, e1 = b - a, e2 = c - a, h = Vector3.Cross(d, e2); float det = Vector3.Dot(e1, h); if (det > -1e-12f && det < 1e-12f) return false;
            float inv = 1f / det; Vector3 s = p - a; float u = inv * Vector3.Dot(s, h); if (u < 0f || u > 1f) return false;
            Vector3 w = Vector3.Cross(s, e1); float v = inv * Vector3.Dot(d, w); if (v < 0f || u + v > 1f) return false;
            float t = inv * Vector3.Dot(e2, w); return t >= 0f && t <= 1f;
        }

        // Saçın sarkan ucu formaya giriyor mu (2026-12-22, at kuyruğu ve örgü; Core/Kisi.cs): açık saç ağının, formanın sınır kutusuna
        // düşen kenarları formanın üçgenleriyle kesişir mi. Dönen: kesişen kenar sayısı. Kısa saçta kutuya düşen kenar yoktur, ucuzdur.
        static readonly List<Vector3> sv_ = new List<Vector3>(), fv_ = new List<Vector3>(); static readonly List<int> si_ = new List<int>(), fi_ = new List<int>(); static readonly List<int> kn_ = new List<int>();
        public static int SacForma(SporcuView sv)
        {
            SkinnedMeshRenderer sac = null, forma = null;
            foreach (var r in sv.Model.GetComponentsInChildren<SkinnedMeshRenderer>()) { if (!r.enabled) continue; if (r.name.EndsWith("__sac", System.StringComparison.Ordinal)) sac = r; else if (r.name.EndsWith("__forma", System.StringComparison.Ordinal)) forma = r; }
            if (sac == null || forma == null) return 0; if (pis == null) pis = new Mesh();
            Ag(forma, fv_, fi_); var kutu = new Bounds(fv_[0], Vector3.zero); foreach (var v in fv_) kutu.Encapsulate(v);
            Ag(sac, sv_, si_); kn_.Clear();
            for (int i = 0; i + 2 < si_.Count; i += 3) for (int k = 0; k < 3; k++) { int a = si_[i + k], b = si_[i + (k + 1) % 3]; if (a < b && (kutu.Contains(sv_[a]) || kutu.Contains(sv_[b]))) { kn_.Add(a); kn_.Add(b); } }
            int n = 0;
            for (int j = 0; j < kn_.Count; j += 2)
            {
                Vector3 p = sv_[kn_[j]], q = sv_[kn_[j + 1]], lo = Vector3.Min(p, q), hi = Vector3.Max(p, q);
                for (int i = 0; i + 2 < fi_.Count; i += 3)
                {
                    Vector3 a = fv_[fi_[i]], b = fv_[fi_[i + 1]], c = fv_[fi_[i + 2]];
                    if (Mathf.Max(a.y, Mathf.Max(b.y, c.y)) < lo.y || Mathf.Min(a.y, Mathf.Min(b.y, c.y)) > hi.y || Mathf.Max(a.x, Mathf.Max(b.x, c.x)) < lo.x || Mathf.Min(a.x, Mathf.Min(b.x, c.x)) > hi.x || Mathf.Max(a.z, Mathf.Max(b.z, c.z)) < lo.z || Mathf.Min(a.z, Mathf.Min(b.z, c.z)) > hi.z) continue;
                    if (Keser(p, q, a, b, c)) { n++; break; }
                }
            }
            return n;
        }
        static void Ag(SkinnedMeshRenderer r, List<Vector3> v, List<int> t)
        { r.BakeMesh(pis, true); pis.GetVertices(v); var m = r.transform.localToWorldMatrix; for (int i = 0; i < v.Count; i++) v[i] = m.MultiplyPoint3x4(v[i]); pis.GetTriangles(t, 0); }

        // İki elli tutuşta (eller sapta yan yana, 22 cm'den yakın) öbür elin parmağının bileğe değmesi tutuşun kendisidir: içten geçme
        // sayılmaz, burada ayrı sayılır (2026-12-23; fbx_icten.py ile aynı kural). Kolun kendi eli aramaya girmez: r230'da bh2_drive'da sağ elin
        // parmağı sol bileğin kendi kemiğine de yakındı ve tutuş içten geçme görünüyordu (FBX'te üçgenin kemiği hand_r).
        public static int El;
        static bool ElMi(string y) { foreach (var e in new[] { "hand", "thumb", "index", "middle", "ring", "pinky" }) if (y.StartsWith(e, System.StringComparison.Ordinal)) return true; return false; }

        // Kesişen üçgen sayısı ve nerede olduğu ("çerçeve×sac 3 ..."); ekran: gövdenin ve raketin görünüm dikdörtgenleri (0..1).
        public static int Olc(SporcuView sv, Camera cam, StringBuilder nerede, out Rect govde, out Rect raket)
        {
            var model = sv.Model; cz.Clear(); Raket(model); Kol(model, "l"); Kol(model, "r"); El = 0;
            Transform hl = Bul(model, "hand_l"), hr = Bul(model, "hand_r"); bool ikiEl = hl != null && hr != null && Vector3.Distance(hl.position, hr.position) < .22f;
            var kutu = new Bounds(cz[0].a, Vector3.zero); foreach (var c in cz) { kutu.Encapsulate(c.a); kutu.Encapsulate(c.b); }
            Vector3 g0 = new Vector3(9, 9, 0), g1 = new Vector3(-9, -9, 0), r0 = g0, r1 = g1; int top = 0; if (pis == null) pis = new Mesh();
            foreach (var c in cz) if (!c.kol) { var v = cam.WorldToViewportPoint(c.a); r0 = Vector3.Min(r0, v); r1 = Vector3.Max(r1, v); }
            foreach (var r in model.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                if (!r.enabled) continue; string ad = r.name; if (ad.StartsWith("raket_", System.StringComparison.Ordinal)) continue;
                r.BakeMesh(pis, true); pis.GetVertices(vs); var m = r.transform.localToWorldMatrix;
                for (int i = 0; i < vs.Count; i++) { vs[i] = m.MultiplyPoint3x4(vs[i]); var v = cam.WorldToViewportPoint(vs[i]); g0 = Vector3.Min(g0, v); g1 = Vector3.Max(g1, v); }
                bool giysi = ad.EndsWith("__forma", System.StringComparison.Ordinal) || ad.EndsWith("__sort", System.StringComparison.Ordinal), bilek = ad.EndsWith("__bilek", System.StringComparison.Ordinal);
                int n = 0; string kim = null; Vector3 yer = Vector3.zero;
                for (int s = 0; s < pis.subMeshCount; s++)
                {
                    pis.GetTriangles(ix, s);
                    for (int i = 0; i + 2 < ix.Count; i += 3)
                    {
                        Vector3 a = vs[ix[i]], b = vs[ix[i + 1]], c = vs[ix[i + 2]];
                        Vector3 lo = Vector3.Min(a, Vector3.Min(b, c)), hi = Vector3.Max(a, Vector3.Max(b, c));
                        if (lo.x > kutu.max.x || lo.y > kutu.max.y || lo.z > kutu.max.z || hi.x < kutu.min.x || hi.y < kutu.min.y || hi.z < kutu.min.z) continue;
                        foreach (var z in cz)
                        {
                            if (z.kol && (bilek || !giysi && !z.orta)) continue;
                            if (Mathf.Max(z.a.x, z.b.x) < lo.x || Mathf.Min(z.a.x, z.b.x) > hi.x || Mathf.Max(z.a.y, z.b.y) < lo.y || Mathf.Min(z.a.y, z.b.y) > hi.y || Mathf.Max(z.a.z, z.b.z) < lo.z || Mathf.Min(z.a.z, z.b.z) > hi.z) continue;
                            if (!Keser(z.a, z.b, a, b, c)) continue;
                            if (z.kol && !giysi)
                            {   // bükük bilekte çizginin ucu elin kendi derisinden çıkar (r229: fh_topspin sonu): gövde ağının göğüs ve kalça bölgesi giysinin altındadır, giysi beş çizgiyle ayrı sınanır
                                string y = Yakin(model, (a + b + c) / 3f, z.ad == "sol kol" ? "_l" : "_r");
                                if (y.StartsWith("spine", System.StringComparison.Ordinal) || y.StartsWith("pelvis", System.StringComparison.Ordinal)) continue;
                                if (ikiEl && y.IndexOf(z.ad == "sol kol" ? "_r " : "_l ", System.StringComparison.Ordinal) > 0 && ElMi(y)) { El++; continue; }
                            }
                            if (z.ad == "boğaz" && !giysi) { string y = Yakin(model, (a + b + c) / 3f); if (ElMi(y) && y.IndexOf("_l ", System.StringComparison.Ordinal) > 0) { El++; continue; } }   // hazır duruşta boş el raketi boğazından tutar (r228): tutuş, ayrı sayılır
                            n++; kim = z.ad; yer = (a + b + c) / 3f;
                        }
                    }
                }
                if (n > 0) { top += n; nerede.Append(kim).Append('×').Append(ad).Append(' ').Append(n).Append(" [").Append(Yakin(model, yer)).Append("] "); }
            }
            govde = Rect.MinMaxRect(g0.x, g0.y, g1.x, g1.y); raket = Rect.MinMaxRect(r0.x, r0.y, r1.x, r1.y);
            return top;
        }
    }
}
