// Parmak izi (2026-12-13, yasin: "tek elle oynanabilirlik, tüm vuruş tiplerini bir şekilde yapabilmek ve bunu tutarlı şekilde
// yapmak"): kaydırırken başparmağın yolu ekranda noktalarla görünür; oyun hareketi tanıdığı an iz o vuruşun rengine döner
// (Topspin turuncu, Sert kırmızı, Slice camgöbeği, Drop lila, Lob sarı, dokunma beyaz) ve IZ_SOLMA sn'de solar. Oyuncu hangi
// hareketin hangi vuruşu verdiğini, ıska olsa bile, parmağının altında görür ve aynı jesti tekrar edebilir.
//  • Tür VurusTablo.Hareket'ten (Core'un kendi kuralı; Match bağlamla vole/smaça çevirebilir, iz yalnız hareketi söyler).
//    Servis sırasında: yana baskın ilk servis kaydırması slice servis rengi (Match.SLICE_SERVIS_*), öteki servis beyaz.
//  • Renk tek işaret değil: vuruşun adı aynı anda His etiketinde yazılır. İz dokunma almaz (pickingMode Ignore).
//  • Karede ayırma yok: IZ_N nokta kurulumda havuzlanır, her kare yalnız konum/opaklık yazılır. Hareketi Azalt'ta da çizilir
//    (hareket değil, bilgi).
using TennisSmash.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace TennisSmash.Game
{
    public class IzView : MonoBehaviour
    {
        public const int IZ_N = 16; public const float IZ_SOLMA = .4f, IZ_BOY = 9f, IZ_UC = 16f;
        // Vurus sırası: Guvenli, Topspin, Sert, Slice, Kisa, Lob, Vole, Smac, Servis
        static readonly Color[] RENK = { new Color(.96f, .95f, .91f), Kit.Hex("#ffb347"), Kit.Hex("#ff5a3c"), Kit.Hex("#7fe6ff"), Kit.Hex("#c7b2ff"), Kit.Hex("#ffe066"), Kit.Hex("#e8ffd0"), Kit.Hex("#ffd84a"), new Color(.96f, .95f, .91f) };
        static readonly Color BEYAZ = new Color(1f, 1f, 1f, .85f);
        UIDocument doc; VisualElement kap; readonly VisualElement[] n = new VisualElement[IZ_N]; bool kuruldu, ciziyor; float solT; Color renk = BEYAZ; int gorunen;

        public static IzView Build(Transform parent)
        {
            var g = new GameObject("parmak_izi"); g.SetActive(false); g.transform.SetParent(parent, false);
            var v = g.AddComponent<IzView>(); v.doc = g.AddComponent<UIDocument>(); v.doc.panelSettings = Hud.Panel(); v.doc.sortingOrder = 2;
            g.SetActive(true); return v;
        }

        void Kur()
        {
            if (doc == null || doc.rootVisualElement == null) return;
            var r = doc.rootVisualElement; r.pickingMode = PickingMode.Ignore;
            r.style.position = Position.Absolute; r.style.left = 0f; r.style.right = 0f; r.style.top = 0f; r.style.bottom = 0f;
            kap = new VisualElement(); kap.pickingMode = PickingMode.Ignore; kap.style.position = Position.Absolute;
            kap.style.left = 0f; kap.style.right = 0f; kap.style.top = 0f; kap.style.bottom = 0f; r.Add(kap);
            for (int i = 0; i < IZ_N; i++)
            {
                var e = new VisualElement(); e.pickingMode = PickingMode.Ignore; e.style.position = Position.Absolute; e.style.display = DisplayStyle.None;
                float b = Hud.Pt(Mathf.Lerp(IZ_BOY * .55f, IZ_UC, i / (float)(IZ_N - 1))); e.style.width = e.style.height = b;
                e.style.borderTopLeftRadius = e.style.borderTopRightRadius = e.style.borderBottomLeftRadius = e.style.borderBottomRightRadius = b * .5f;
                n[i] = e; kap.Add(e);
            }
            kuruldu = true;
        }

        // acik: maç oynanıyor (menü, perde ve duraklat düğmesi basışı dışında).
        public void Sync(Girdi g, Match M, bool acik)
        {
            if (!kuruldu) { Kur(); if (!kuruldu) return; }
            if (!acik) { if (gorunen > 0 || ciziyor) Gizle(); ciziyor = false; solT = 0f; return; }
            if (g.Basti) { ciziyor = true; solT = 0f; renk = BEYAZ; }
            if (ciziyor) Ciz(g, 1f);
            if (ciziyor && g.Birakti)
            {
                ciziyor = false; solT = IZ_SOLMA; renk = Tur(g.Son, M); Ciz(g, 1f);
            }
            else if (!ciziyor && solT > 0f)
            {
                solT = Mathf.Max(0f, solT - Time.unscaledDeltaTime); float a = solT / IZ_SOLMA;
                if (solT <= 0f) Gizle(); else for (int i = 0; i < gorunen; i++) n[i].style.opacity = a * Alfa(i);
            }
        }

        static Color Tur(SwipeInput s, Match M)
        {
            if (M.faz == Faz.Servis)
            {
                bool slice = !s.tap && !M.IkinciServis && Mathf.Abs(s.dx) >= Match.SLICE_SERVIS_YAN * Mathf.Max(1f, Mathf.Abs(s.dy)) && Mathf.Abs(s.dx) >= Match.SLICE_SERVIS_MIN;
                return slice ? RENK[(int)Vurus.Slice] : RENK[(int)Vurus.Servis];
            }
            int t = (int)VurusTablo.Hareket(s, M.o.kip); return RENK[t < 0 || t >= RENK.Length ? 0 : t];
        }
        static float Alfa(int i) { return .35f + .65f * i / (float)(IZ_N - 1); }

        // Basıştan bu yana yolu IZ_N noktaya eşit aralıkla böler (en yeni nokta en büyük: uç).
        void Ciz(Girdi g, float a)
        {
            int say = g.IzSayisi; if (say <= 0) return;
            int adet = Mathf.Min(IZ_N, say);
            for (int i = 0; i < IZ_N; i++)
            {
                var e = n[i]; int j = i - (IZ_N - adet);
                if (j < 0) { e.style.display = DisplayStyle.None; continue; }
                int k = adet <= 1 ? say - 1 : Mathf.RoundToInt(j * (say - 1) / (float)(adet - 1));
                var p = g.IzNokta(k); float b = e.resolvedStyle.width; if (float.IsNaN(b) || b <= 0f) b = Hud.Pt(IZ_UC);
                e.style.left = Hud.Pt(p.x) - b * .5f; e.style.top = Hud.Pt(p.y) - b * .5f;
                e.style.backgroundColor = renk; e.style.opacity = a * Alfa(i); e.style.display = DisplayStyle.Flex;
            }
            gorunen = IZ_N;
        }
        void Gizle() { for (int i = 0; i < IZ_N; i++) n[i].style.display = DisplayStyle.None; gorunen = 0; }
    }
}
