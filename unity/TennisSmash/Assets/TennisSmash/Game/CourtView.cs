// Tenis kortu görünümü (graybox): zemin, çizgiler, file. Mesh'ler kurulumda bir kez üretilir; karede iş yok.
// Ölçüler Court.cs'ten (ITF Kural 1). Çizgi yerleşimi Court.Out ile aynı kabul (2026-12-08): ölçü çizginin DIŞ kenarına,
// çizgi kortun içinde kalır (yan çizgi x ∈ [0, 0,05], arka çizgi y ∈ [0, 0,10]); orta servis çizgisi MID'in iki yanına
// 2,5 cm. Böylece ekranda çizgiye değen top Core'da da içeridir.
// Çevre (2026-12-08): arka çizgilerin 6,5 m, yanların 4 m gerisine kadar zemin (ITF önerisi 6,40 / 3,66 m); kamera arka
// çizginin gerisinde olduğu için yakın oyuncu ve gölgesi zeminde kalır.
// Sekme izi ve toz (2026-12-10, yasin TestFlight 1: "zemin ve top hissi çok kritik"): zemin türü sekmede görünür olsun.
//  • Toprak: topun kaydığı oval iz (gerçek toprakta hakem izi okur), sayı bitene kadar kalır, sayı bitince IZ_SOL sn'de
//    solar; uzunluğu sekme sonrası yatay hızdan (kayan top uzun iz). Küçük toz bulutu (TOZ_SURE sn: büyür, yükselir, solar).
//  • Sert: hafif açık leke, IZ_SERT sn. Çim: hafif koyu leke (ezilmiş çim), IZ_CIM sn, toz yerine çok soluk tutam.
//  • Havuz: IZ_N iz + TOZ_N toz, kurulumda bir kez; en eskinin yerine yazılır (üst sınır), karede ayırma yok.
//  • Görsel büyütme: top ×3 çizildiği için (BallView.GORSEL_K) iz de gerçek boyunun (~5 × 10–20 cm) ~2 katı; yoksa seçilmez.
using System.Collections.Generic;
using TennisSmash.Core;
using UnityEngine;

namespace TennisSmash.Game
{
    public class CourtView : MonoBehaviour
    {
        public const float ARKA = 6.5f, YAN = 4f, CIZGI = .05f, ARKA_CIZGI = .10f;
        Transform file; float salla;   // file sallanması (His: File olayı görsel kanalı)
        public const int IZ_N = 14, TOZ_N = 8;
        public const float IZ_TOPRAK_MAX = 20f, IZ_SOL = .8f, IZ_SERT = 1.0f, IZ_CIM = 1.6f, TOZ_SURE = .55f;
        string zeminId = "hard";
        Transform[] iz, toz; Material[] izM, tozM; float[] izT, izOmur, izA, tozT, tozBoy; Color izRenk, tozRenk; int izSira, tozSira;

        // Zemin rengi Surface.id'den (2026-12-08): sert = ABD açığı gibi iç mavi, dış yeşil; toprak tek ton; çim iki ton yeşil.
        static void Renk(string id, out Color ic, out Color dis, out Color arka)
        {
            switch (id)
            {
                case "clay": ic = Kit.Hex("#b4502a"); dis = Kit.Hex("#9a4224"); arka = Kit.Hex("#14213D"); break;   // 2026-12-08: açılış görselinin koyu turuncusu; ilk tur (r3) soluk pembeydi
                case "grass": ic = Kit.Hex("#4f8a3c"); dis = Kit.Hex("#457c35"); arka = Kit.Hex("#16241a"); break;
                default: ic = Kit.Hex("#33669e"); dis = Kit.Hex("#3c7a5c"); arka = Kit.Hex("#141c24"); break;
            }
        }

        public static CourtView Build(Transform parent, Surface zemin, out Color arkaplan)
        {
            var g = new GameObject("kort"); g.transform.SetParent(parent, false); var cv = g.AddComponent<CourtView>();
            Color ic, dis; Renk(zemin != null ? zemin.id : "hard", out ic, out dis, out arkaplan);
            var v = new List<Vector3>(); var ix = new List<int>();
            // Görünen zemin oyun alanından (ARKA/YAN) geniş çizilir (2026-12-08, ekran turu r2): kamera uzak tarafın ötesini de
            // görüyor, zemin 6,5 m'de bitince üstte koyu bant ve köşe üçgenleri çıkıyordu. Tribün/arka plan gelene kadar düz zemin.
            Kit.Rect(v, ix, -30f, Court.CW + 30f, -60f, Court.L + 12f, 0f);
            Kit.MeshObj("cevre", g.transform, Kit.FromLists("cevre", v, ix), Kit.Lit(dis, .1f), true).GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            v.Clear(); ix.Clear();
            Kit.Rect(v, ix, 0, Court.CW, 0, Court.L, .002f);
            Kit.MeshObj("kort_ic", g.transform, Kit.FromLists("kort_ic", v, ix), Kit.Lit(ic, .15f), true).GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            // Çizgiler tek mesh (tek çizim çağrısı).
            v.Clear(); ix.Clear(); const float h = .004f; float s1 = Court.NET - Court.SERVIS, s2 = Court.NET + Court.SERVIS, m = Court.MID;
            Kit.Rect(v, ix, 0, Court.CW, 0, ARKA_CIZGI, h); Kit.Rect(v, ix, 0, Court.CW, Court.L - ARKA_CIZGI, Court.L, h);
            Kit.Rect(v, ix, 0, CIZGI, 0, Court.L, h); Kit.Rect(v, ix, Court.CW - CIZGI, Court.CW, 0, Court.L, h);
            Kit.Rect(v, ix, 0, Court.CW, s1, s1 + CIZGI, h); Kit.Rect(v, ix, 0, Court.CW, s2 - CIZGI, s2, h);
            Kit.Rect(v, ix, m - CIZGI * .5f, m + CIZGI * .5f, s1, s2, h);
            Kit.Rect(v, ix, m - CIZGI * .5f, m + CIZGI * .5f, ARKA_CIZGI, ARKA_CIZGI + .10f, h);                  // orta işaret (10 cm)
            Kit.Rect(v, ix, m - CIZGI * .5f, m + CIZGI * .5f, Court.L - ARKA_CIZGI - .10f, Court.L - ARKA_CIZGI, h);
            Kit.MeshObj("cizgiler", g.transform, Kit.FromLists("cizgiler", v, ix), Kit.Unlit(new Color(.95f, .96f, .97f)));

            cv.file = FileKur(g.transform);
            cv.zeminId = zemin != null ? zemin.id : "hard"; cv.IzKur(g.transform, ic);
            Cevre.Kur(g.transform);   // oyun alanı dışı süs (çit, tribün, hakem kulesi); Core bilmez
            return cv;
        }

        // File: direkten direğe şerit, üst kenarı Court.NetLimit(x) (kayışta 0,914, tekler çubuğunda ve dışında 1,07).
        // NetLimit parça parça doğrusal; kırık noktaları (direk, çubuk, orta) köşe olarak yeter.
        static Transform FileKur(Transform parent)
        {
            var root = new GameObject("file").transform; root.SetParent(parent, false);
            float m = Court.MID;   // kök dünya orijininde = file hattının ortası, zeminde: sallanma buradan döner
            float[] xs = { -Court.DIREK, -Court.CUBUK, m, Court.CW + Court.CUBUK, Court.CW + Court.DIREK };
            var v = new List<Vector3>(); var ix = new List<int>(); var uv = new List<Vector2>();
            for (int i = 0; i < xs.Length; i++)
            {
                float lim = Court.NetLimit(xs[i]); if (lim <= 0) lim = Court.NETP;   // direğin tam üstü: NetLimit sınırda 0 dönebilir
                v.Add(Kit.W(xs[i], Court.NET, 0)); v.Add(Kit.W(xs[i], Court.NET, lim));
                uv.Add(new Vector2(xs[i] / .045f, 0)); uv.Add(new Vector2(xs[i] / .045f, lim / .045f));   // 4,5 cm göz
            }
            for (int i = 0; i < xs.Length - 1; i++) { int k = i * 2; ix.Add(k); ix.Add(k + 1); ix.Add(k + 2); ix.Add(k + 1); ix.Add(k + 3); ix.Add(k + 2); }
            Kit.MeshObj("ag", root, Kit.FromLists("ag", v, ix, uv), Kit.Clear(new Color(.08f, .08f, .1f, .8f), Kit.NetTex()));
            // Bant (5 cm beyaz) ve orta kayış: iki yüzlü üçgenler (Unlit/Color arka yüzü çizmez).
            v.Clear(); ix.Clear();
            for (int i = 0; i < xs.Length; i++) { float lim = Court.NetLimit(xs[i]); if (lim <= 0) lim = Court.NETP; v.Add(Kit.W(xs[i], Court.NET, lim - .05f)); v.Add(Kit.W(xs[i], Court.NET, lim + .005f)); }
            for (int i = 0; i < xs.Length - 1; i++) IkiYuz(ix, i * 2, i * 2 + 1, i * 2 + 2, i * 2 + 3);
            int c = v.Count; v.Add(Kit.W(m - .025f, Court.NET, 0)); v.Add(Kit.W(m - .025f, Court.NET, Court.NETH)); v.Add(Kit.W(m + .025f, Court.NET, 0)); v.Add(Kit.W(m + .025f, Court.NET, Court.NETH));
            IkiYuz(ix, c, c + 1, c + 2, c + 3);
            var beyaz = Kit.Unlit(new Color(.96f, .96f, .96f));
            Kit.MeshObj("bant", root, Kit.FromLists("bant", v, ix), beyaz);
            // Direkler (çiftler direği, 1,07 m) ve tekler çubukları.
            var cyl = Kit.Cylinder(10); var koyu = Kit.Lit(Kit.Hex("#2b3138"), .4f);
            Direk(root, cyl, koyu, -Court.DIREK, .04f); Direk(root, cyl, koyu, Court.CW + Court.DIREK, .04f);
            Direk(root, cyl, beyaz, -Court.CUBUK, .012f); Direk(root, cyl, beyaz, Court.CW + Court.CUBUK, .012f);
            return root;
        }
        static void IkiYuz(List<int> ix, int a, int b, int c, int d) { ix.Add(a); ix.Add(b); ix.Add(c); ix.Add(b); ix.Add(d); ix.Add(c); ix.Add(a); ix.Add(c); ix.Add(b); ix.Add(b); ix.Add(c); ix.Add(d); }
        static void Direk(Transform p, Mesh cyl, Material mt, float x, float r)
        {
            var g = Kit.MeshObj("direk", p, cyl, mt, true); g.transform.localPosition = Kit.W(x, Court.NET, 0); g.transform.localScale = new Vector3(r, Court.NETP, r);
        }

        // Kort her maçta yeniden kurulur (GameRoot.KortKur); GameObject silinince koddan üretilen Mesh/Material/Texture
        // bellekte kalıyordu (2026-12-12, performans taraması bulgu 1: her maç ~40 mesh + malzeme + doku birikiyordu).
        // Hepsi Kit'te maç başına yeni üretilir, önbellek yok; o yüzden kortun altındaki her şey burada silinir.
        // Yalnız kort değişirken (maç sonu perdesinin arkasında) çalışır, rallide iş yok.
        void OnDestroy()
        {
            var silinen = new HashSet<Object>();
            foreach (var mf in GetComponentsInChildren<MeshFilter>(true)) Sil(silinen, mf.sharedMesh);
            foreach (var r in GetComponentsInChildren<Renderer>(true))
                foreach (var m in r.sharedMaterials) { if (m == null) continue; Sil(silinen, m.mainTexture); Sil(silinen, m); }
        }
        static void Sil(HashSet<Object> s, Object o) { if (o != null && s.Add(o)) Destroy(o); }

        void IzKur(Transform parent, Color ic)
        {
            var duz = Kit.FlatQuad(); var radial = Kit.RadialTex();
            switch (zeminId)
            {
                case "clay": izRenk = new Color(ic.r * .62f, ic.g * .55f, ic.b * .5f, .6f); tozRenk = new Color(.86f, .55f, .38f, .55f); break;
                case "grass": izRenk = new Color(ic.r * .7f, ic.g * .75f, ic.b * .6f, .35f); tozRenk = new Color(.55f, .75f, .45f, .18f); break;
                default: izRenk = new Color(1f, 1f, 1f, .18f); tozRenk = new Color(1f, 1f, 1f, 0f); break;
            }
            iz = new Transform[IZ_N]; izM = new Material[IZ_N]; izT = new float[IZ_N]; izOmur = new float[IZ_N]; izA = new float[IZ_N];
            for (int i = 0; i < IZ_N; i++) { izM[i] = Kit.Clear(izRenk, radial); var o = Kit.MeshObj("top_izi", parent, duz, izM[i]); iz[i] = o.transform; o.SetActive(false); }
            toz = new Transform[TOZ_N]; tozM = new Material[TOZ_N]; tozT = new float[TOZ_N]; tozBoy = new float[TOZ_N];
            for (int i = 0; i < TOZ_N; i++) { tozM[i] = Kit.Clear(tozRenk, radial); var o = Kit.MeshObj("toz", parent, duz, tozM[i]); toz[i] = o.transform; o.SetActive(false); }
        }

        // Sekme: (x, y) Core noktası, (vx, vy) sekme sonrası yatay hız, hiz çarpma hızı (m/s). His çağırır (Sekme olayı).
        public void Sekme(float x, float y, float vx, float vy, float hiz)
        {
            float h = Mathf.Sqrt(vx * vx + vy * vy);
            int i = izSira; izSira = (izSira + 1) % IZ_N;
            bool toprak = zeminId == "clay";
            float boy = (toprak ? .22f : .16f) + Mathf.Clamp(h, 0f, 25f) * (toprak ? .012f : .004f), en = toprak ? .13f : .11f;
            iz[i].localPosition = Kit.W(x, y, .006f + i * .0002f);   // aynı yere düşen izler z-savaşı yapmasın
            iz[i].localRotation = h > .1f ? Quaternion.LookRotation(new Vector3(vx, 0f, -vy)) : Quaternion.identity;
            iz[i].localScale = new Vector3(en, 1f, boy);
            izOmur[i] = toprak ? IZ_TOPRAK_MAX : zeminId == "grass" ? IZ_CIM : IZ_SERT; izT[i] = izOmur[i]; izA[i] = izRenk.a * Mathf.Clamp01(.5f + hiz / 30f);
            izM[i].color = new Color(izRenk.r, izRenk.g, izRenk.b, izA[i]); iz[i].gameObject.SetActive(true);
            if (tozRenk.a <= 0f) return;
            int k = tozSira; tozSira = (tozSira + 1) % TOZ_N;
            tozBoy[k] = (toprak ? .5f : .25f) * Mathf.Clamp(.4f + hiz / 25f, .4f, 1.4f) * (His.hareketAzalt ? .6f : 1f); tozT[k] = TOZ_SURE;
            toz[k].localPosition = Kit.W(x, y, .05f); toz[k].localRotation = Quaternion.Euler(-75f, 0f, 0f);   // kameraya (−z, hafif yukarıdan) dönük dik dörtgen
            toz[k].gameObject.SetActive(true);
        }

        // Sayı bitti: toprak izleri IZ_SOL sn'de solar (yeni sayıya temiz kort).
        public void IzleriSoldur() { for (int i = 0; i < IZ_N; i++) if (izT[i] > IZ_SOL) izT[i] = IZ_SOL; }

        void LateUpdate()
        {
            float dt = Time.unscaledDeltaTime;
            for (int i = 0; i < IZ_N; i++)
            {
                if (izT[i] <= 0f) continue;
                izT[i] -= dt; if (izT[i] <= 0f) { iz[i].gameObject.SetActive(false); continue; }
                if (izT[i] < IZ_SOL || izOmur[i] < IZ_SOL * 2f) izM[i].color = new Color(izRenk.r, izRenk.g, izRenk.b, izA[i] * Mathf.Clamp01(izT[i] / Mathf.Min(IZ_SOL, izOmur[i])));
            }
            for (int k = 0; k < TOZ_N; k++)
            {
                if (tozT[k] <= 0f) continue;
                tozT[k] -= dt; if (tozT[k] <= 0f) { toz[k].gameObject.SetActive(false); continue; }
                float u = 1f - tozT[k] / TOZ_SURE, s = tozBoy[k] * (.35f + .65f * (1f - (1f - u) * (1f - u)));
                var p = toz[k].localPosition; p.y = .05f + .25f * u * tozBoy[k]; toz[k].localPosition = p;
                toz[k].localScale = new Vector3(s, 1f, s * .7f); tozM[k].color = new Color(tozRenk.r, tozRenk.g, tozRenk.b, tozRenk.a * (1f - u) * (1f - u));
            }
        }

        // File olayında kısa sönümlü sallanma (görsel kanal). hareketAzalt açıksa çağıran genliği küçültür.
        public void Salla(float guc) { salla = Mathf.Max(salla, Mathf.Clamp01(guc)); }
        void Update()
        {
            if (salla <= 0f) return;
            salla = Mathf.Max(0f, salla - Time.unscaledDeltaTime * 2.5f);
            file.localRotation = Quaternion.Euler(Mathf.Sin(Time.unscaledTime * 38f) * salla * 4f, 0, 0);
            if (salla <= 0f) file.localRotation = Quaternion.identity;
        }
    }
}
