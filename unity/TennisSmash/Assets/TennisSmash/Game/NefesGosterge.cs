// Nefes göstergesi (2026-12-24, yasin: "ralli uzadıkça nefes azalmalı"; kuralı "Ekranda üst üste binen göstergeler olmasın ... önce
// seçenekleri göster"). Beden ve ses her seçenekte vardır (SporcuView.Nefes.cs, His.Soluk); bu dosya ekrandaki yerin adaylarını taşır:
//  Yok: yeni gösterge yok. Zemin: iki oyuncunun ayağının çevresinde korta çizili yay; nefes azaldıkça uçlarından kısalır, kameraya
//  bakan yakın kenarda biter. Tablo: skor tablosunda adın altında ince çizgi (Hud). Guc: alt kutuda Güç'ün yanında ikinci çubuk (Hud; yalnız ben).
using TennisSmash.Core;
using UnityEngine;

namespace TennisSmash.Game
{
    public enum NefesYer { Yok, Zemin, Tablo, Guc }

    public class NefesGosterge : MonoBehaviour
    {
        public static NefesYer Yer = NefesYer.Zemin; public static bool Hemen;   // Hemen: yalnız ekran turu (belirme süresi yok)
        public const float YARICAP = .72f, EN = .12f, GORUN = .97f, YUKSEK = .025f; const int N = 48;
        // Renk tek işaret değil: uzunluk da değişir. Eşiğin (Match.NEFES_ESIK) altında turuncu.
        public static Color Renk(float n) { return n >= Match.NEFES_ESIK ? Color.Lerp(ORTA, DINC, (n - Match.NEFES_ESIK) / (1f - Match.NEFES_ESIK)) : Color.Lerp(BITIK, ORTA, n / Match.NEFES_ESIK); }
        static readonly Color DINC = Kit.Hex("#D9F03A"), ORTA = Kit.Hex("#FFD84A"), BITIK = Kit.Hex("#FF5A3C"), YERDE = Kit.Hex("#FFB92E");
        // Yerde kırmızıya dönmez: turuncu-kırmızı, toprak kortta seçilmiyordu (ekran turu r263). Bitkinliği yayın kısalığı söyler.
        static Color YerRenk(float n) { return n >= Match.NEFES_ESIK ? Renk(n) : Color.Lerp(YERDE, ORTA, n / Match.NEFES_ESIK); }

        readonly LineRenderer[] iz = new LineRenderer[2], dolu = new LineRenderer[2]; readonly float[] a = new float[2]; readonly Vector3[] nokta = new Vector3[N + 1];

        public static NefesGosterge Build(Transform parent)
        {
            var g = new GameObject("nefes_gosterge"); g.transform.SetParent(parent, false); var n = g.AddComponent<NefesGosterge>();
            for (int i = 0; i < 2; i++) { n.iz[i] = Cizgi(g.transform, "nefes_iz", EN * 1.5f, 2); n.dolu[i] = Cizgi(g.transform, "nefes_dolu", EN, 3); }
            return n;
        }
        static LineRenderer Cizgi(Transform p, string ad, float en, int sira)
        {
            var g = new GameObject(ad); g.transform.SetParent(p, false); g.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            var l = g.AddComponent<LineRenderer>(); l.useWorldSpace = true; l.alignment = LineAlignment.TransformZ; l.widthMultiplier = en; l.sharedMaterial = Kit.Clear(Color.white); l.sortingOrder = sira;
            l.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; l.receiveShadows = false; l.numCapVertices = 3; l.enabled = false; return l;
        }

        public void Sync(Match M, bool gizle, float dt)
        {
            for (int t = 0; t < 2; t++)
            {
                float n = M.Nefes(t); bool var = Yer == NefesYer.Zemin && !gizle && !M.Antrenman && (M.faz == Faz.Ralli || M.faz == Faz.Ara && !M.skor.MacBitti) && n < GORUN;
                a[t] = Mathf.MoveTowards(a[t], var ? 1f : 0f, Hemen ? 1f : dt / .25f); if (gizle) a[t] = 0f;
                bool ac = a[t] > .01f; iz[t].enabled = dolu[t].enabled = ac; if (!ac) continue;
                var s = t == 0 ? M.me : M.op; var c = Kit.W(s.gx, s.gy, 0f); c.y = YUKSEK;
                Yay(iz[t], c, 1f, new Color(.05f, .07f, .1f, .6f * a[t])); var r = YerRenk(n); r.a = .95f * a[t]; Yay(dolu[t], c, n, r);
            }
        }
        void Yay(LineRenderer l, Vector3 c, float oran, Color r)
        {
            int k = Mathf.Max(2, Mathf.CeilToInt(N * oran)); float yari = Mathf.PI * Mathf.Max(.02f, oran);
            for (int i = 0; i <= k; i++) { float u = -yari + 2f * yari * i / k; nokta[i] = c + new Vector3(Mathf.Sin(u), 0f, -Mathf.Cos(u)) * YARICAP; }
            l.positionCount = k + 1; l.SetPositions(nokta); l.startColor = l.endColor = r;
        }
    }
}
