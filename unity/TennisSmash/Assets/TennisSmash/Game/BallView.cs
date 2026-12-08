// Top görünümü: küre, zemin gölgesi, kısa iz, bana gelen topun iniş işareti. Konum her kare Core'dan (b.x, b.y, b.z).
// Karede ayırma yok: iz noktaları sabit dizide halka tampon, LineRenderer'a aynı dizi verilir.
using TennisSmash.Core;
using UnityEngine;

namespace TennisSmash.Game
{
    public class BallView : MonoBehaviour
    {
        // Görsel büyütme (2026-12-08): gerçek top (Ball.R = 3,35 cm) portre ekranda uzak yarıda 2–3 px kalıyor, okunmuyor.
        // ×1,8 yakın yarıda hâlâ top boyunda görünür, uzakta seçilir. Fizik (Core) gerçek yarıçapla kalır.
        public const float GORSEL_K = 3f;   // 1,8 ilk ekran turunda (r2) telefonda ~4 px kaldı, top seçilmiyordu
        const int IZ_N = 10;   // ~0,17 sn'lik iz (60 fps)

        Transform top, golge, isaret; LineRenderer iz; Renderer isaretR;
        readonly Vector3[] izNokta = new Vector3[IZ_N]; int izDolu; Vector3 sonPos; bool vardi;

        public static BallView Build(Transform parent)
        {
            var g = new GameObject("top"); g.transform.SetParent(parent, false); var bv = g.AddComponent<BallView>();
            float cap = Ball.R * 2f * GORSEL_K;
            bv.top = Kit.MeshObj("kure", g.transform, Kit.Sphere(14, 10), Kit.Lit(Kit.Hex("#d9f03a"), .35f), true).transform;
            bv.top.localScale = Vector3.one * cap;
            var duz = Kit.FlatQuad();
            bv.golge = Kit.MeshObj("golge", g.transform, duz, Kit.Clear(new Color(0, 0, 0, .45f), Kit.RadialTex())).transform;
            bv.golge.localScale = Vector3.one * cap * 1.6f;
            var isaretGo = Kit.MeshObj("inis", g.transform, duz, Kit.Clear(new Color(1f, .95f, .55f, .85f), Kit.RingTex(64, .14f)));
            bv.isaret = isaretGo.transform; bv.isaret.localScale = Vector3.one * .55f; bv.isaretR = isaretGo.GetComponent<Renderer>(); bv.isaretR.enabled = false;
            var ig = new GameObject("iz"); ig.transform.SetParent(g.transform, false); bv.iz = ig.AddComponent<LineRenderer>();
            bv.iz.useWorldSpace = true; bv.iz.positionCount = 0; bv.iz.widthMultiplier = cap * .8f;
            bv.iz.widthCurve = new AnimationCurve(new Keyframe(0, 1), new Keyframe(1, 0));   // dizi yeni→eski: baş kalın, kuyruk sivri
            bv.iz.sharedMaterial = Kit.Additive(new Color(.85f, 1f, .4f, .35f));
            bv.iz.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; bv.iz.receiveShadows = false;
            return bv;
        }

        public void Sync(Match M, float dt)
        {
            var b = M.b; var p = Kit.W(b.x, b.y, b.z);
            top.localPosition = p;
            // Gölge: top yükseldikçe büyür ve solar (yükseklik okuması; graybox'ta tek ışık gölgesi de var).
            float yuks = Mathf.Max(0f, b.z), k = 1f + yuks * .25f;
            golge.localPosition = Kit.W(b.x, b.y, .006f); golge.localScale = new Vector3(k, 1, k) * Ball.R * 2f * GORSEL_K * 1.6f;

            // İz yalnız top uçarken; servis bekleyişinde ve sayı arasında toplanır.
            bool ucuyor = M.topCanli && M.faz == Faz.Ralli;
            if (!ucuyor || !vardi || (p - sonPos).sqrMagnitude > 4f) izDolu = 0;
            if (ucuyor)
            {
                if (izDolu < IZ_N) izDolu++;
                for (int i = izDolu - 1; i > 0; i--) izNokta[i] = izNokta[i - 1];
                izNokta[0] = p;
                iz.positionCount = izDolu; iz.SetPositions(izNokta);
            }
            else iz.positionCount = 0;
            vardi = ucuyor; sonPos = p;

            // İniş işareti: top bana geliyor ve tahmin geçerli (Core gelen.ix, iy = ilk sekme).
            bool goster = M.faz == Faz.Ralli && M.gelenTaraf == 0 && M.gelen.gecerli;
            isaretR.enabled = goster;
            if (goster) { isaret.localPosition = Kit.W(M.gelen.ix, M.gelen.iy, .008f); float n = 1f + .08f * Mathf.Sin(Time.unscaledTime * 9f); isaret.localScale = new Vector3(.55f * n, 1, .55f * n); }
        }
    }
}
