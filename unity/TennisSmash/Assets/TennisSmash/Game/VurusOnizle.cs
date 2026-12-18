// Vuruş önizlemesi (2026-12-15, vuruş standardı; yasin: "vuruşlarda yönlendirme ve vuruş tipini ayırt etme çok zor",
// seçim "1, net şekiller"): eskiden hangi vuruşun çıkacağı ancak vuruştan sonra (His etiketi) görünüyordu. Parmak ekrandayken
// üç şey söylenir, hepsi Core'un vuruşta kullanacağı aynı hesaptan (Girdi.Canli → Match.Onizle → VurusTablo.Sec / Serit):
//  • Parmak izi: son İZ_N noktası küçük yuvarlaklar; renk vuruş türünden (RENK; #26 izinin tablosu), boy türün
//    sınıfından: sert/smaç iri, slice/drop/lob ince (renk tek başına anlam taşımaz: Birdie arayüz kuralı; ad da yazılır).
//  • Tür adı: parmağın 64 pt üstünde ("Topspin", "Sert", "Slice", "Drop", "Lob", "Vole", "Smaç"; dokunmada yazı yok),
//    koyu zemin üstünde beyaz, ≥ 17 pt (Hud ile aynı kontrast). Başparmak altında kalmasın diye yukarıda.
//  • Kortta hedef: rakip yarısında şeridin ve türün derinliğindeki halka (Match.SeritX / HedefY; sapma öncesi nişan). Vuruştan
//    sonra son nişanda HEDEF_KALIS sn kalıp söner (top ona yakın düşer; uzaksa sapmanın nedeni His etiketinde).
// Top bana gelmiyorken (rakip vuruyor, servis) yalnız iz beyaz çizilir. Kalkıştan sonra iz IZ_SON sn'de söner.
// Kendi UIDocument'i (Hud.Panel), dokunma almaz. Karede ayırma yok: noktalar, yazı ve halka kurulumda.
using TennisSmash.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace TennisSmash.Game
{
    public class VurusOnizle : MonoBehaviour
    {
        // İz renkleri (2026-12-15, #26 parmak izinden): her tür ayrı renk. 2026-12-17'den beri tek tablo His.TUR_RENK
        // (darbe halkası ve top izi de aynısını okur; yasin seçimi "Sadeleştir ve güçlü darbe").
        static Color[] RENK { get { return His.TUR_RENK; } }
        const int IZ_N = 18; const float IZ_ARA = 7f, IZ_SON = .3f, HEDEF_KALIS = .7f, HEDEF_BOY = 1.1f, YAZI_UST = 64f;
        UIDocument doc; VisualElement kok; readonly VisualElement[] nokta = new VisualElement[IZ_N]; Label ad; bool kuruldu;
        Transform halka; Material halkaM;
        readonly Vector2[] yol = new Vector2[IZ_N]; int yolN;
        float sonT = -9f, hedefT = -9f; Color sonRenk = Color.white; int sinif; int sonHedefNo = -1; Vurus cTur = (Vurus)(-1);
        // Vuruş adı bir kez (2026-12-17, yasin seçimi "Sadeleştir ve güçlü darbe"): ad parmağın üstünde göründüyse His aynı
        // vuruşta ekranın üstündeki tür etiketini yazmaz (yalnız Erken / Geç, neden, Mükemmel gibi notlu etiket kalır).
        // Dokunma vuruşunda ad hiç görünmez, o zaman üst etiket yazılır.
        float adSonT = -9f; Vurus adTur = (Vurus)(-1); public const float AD_PENCERE = .6f;
        public bool AdGosterdi(Vurus v) { return adTur == v && Time.unscaledTime - adSonT < AD_PENCERE; }

        public static VurusOnizle Build(Transform parent)
        {
            var g = new GameObject("vurus_onizle"); g.SetActive(false); g.transform.SetParent(parent, false);
            var o = g.AddComponent<VurusOnizle>(); o.doc = g.AddComponent<UIDocument>(); o.doc.panelSettings = Hud.Panel(); o.doc.sortingOrder = 2;
            o.halkaM = Kit.Clear(Color.white, Kit.RingTex(64, .13f));
            var h = Kit.MeshObj("hedef_halkasi", g.transform, Kit.FlatQuad(), o.halkaM); o.halka = h.transform; h.SetActive(false);
            g.SetActive(true); return o;
        }

        void Kur()
        {
            if (doc == null || doc.rootVisualElement == null) return;
            var r = doc.rootVisualElement; r.pickingMode = PickingMode.Ignore; r.Clear();
            r.style.position = Position.Absolute; r.style.left = 0f; r.style.top = 0f; r.style.right = 0f; r.style.bottom = 0f;
            kok = new VisualElement(); kok.pickingMode = PickingMode.Ignore; kok.style.position = Position.Absolute;
            kok.style.left = 0f; kok.style.top = 0f; kok.style.right = 0f; kok.style.bottom = 0f; r.Add(kok);
            for (int i = 0; i < IZ_N; i++)
            {
                var n = new VisualElement(); n.pickingMode = PickingMode.Ignore; n.style.position = Position.Absolute; n.style.display = DisplayStyle.None;
                kok.Add(n); nokta[i] = n;
            }
            ad = new Label(); ad.pickingMode = PickingMode.Ignore; ad.style.position = Position.Absolute; ad.style.color = Color.white;
            ad.style.fontSize = Hud.Pt(19); ad.style.unityFontStyleAndWeight = FontStyle.Bold; ad.style.unityTextAlign = TextAnchor.MiddleCenter;
            ad.style.backgroundColor = new Color(.06f, .08f, .11f, .78f); float k = Hud.Pt(10);
            ad.style.borderTopLeftRadius = ad.style.borderTopRightRadius = ad.style.borderBottomLeftRadius = ad.style.borderBottomRightRadius = k;
            ad.style.paddingTop = ad.style.paddingBottom = Hud.Pt(4); ad.style.paddingLeft = ad.style.paddingRight = Hud.Pt(12);
            ad.style.borderBottomWidth = Hud.Pt(3); ad.style.display = DisplayStyle.None; kok.Add(ad);
            kuruldu = true;
        }

        // Tür sınıfı: −1 yumuşak (slice, drop, lob: ince iz), 0 orta, +1 sert (sert, smaç: iri iz).
        static int Sinif(Vurus v) { return v == Vurus.Slice || v == Vurus.Kisa || v == Vurus.Lob ? -1 : v == Vurus.Sert || v == Vurus.Smac ? 1 : 0; }

        // Girdiden hemen sonra, vuruş işlenmeden ÖNCE (GameRoot): Match.Onizle topun planlı temasını ancak vuruştan önce bilir.
        // Kalkışta (Birakti) tür ve renk kilitlenir; bir sonraki basışa kadar değişmez (erken tanınan vuruştan sonra parmak hâlâ
        // ekranda olabilir: iz büyümeye devam eder ama rengi vuruşun rengidir).
        bool aktif, kilit, turVar, canliHedef; Vurus tur; float hx, hy, kav, fal; int cKav = 9, cFal = 9;   // kav: hız kavisi g (ağır topspin .. drive), ad sınıfı önbelleği
        public void Oku(Match M, Girdi g, bool aktifMi)
        {
            aktif = aktifMi; if (!aktif) { canliHedef = false; return; }
            if (g.Basti) { kilit = false; turVar = false; }
            if (g.Basili || g.Birakti) IzTopla(g);
            if (kilit) { canliHedef = false; return; }
            float x = 0f, y = 0f; Vurus v = Vurus.Guvenli;   // kısa devre (&&) out atamasını atlayabilir
            if (g.Birakti)
            {
                kilit = true; sonT = Time.unscaledTime; canliHedef = false;
                float k = 0f; turVar = !g.Son.tap && M.Onizle(g.Son, out v, out x, out y, out k); if (turVar) { tur = v; kav = k; fal = FalsoOf(v, g.Son); }
            }
            else if (g.CanliVar)
            {
                float k = 0f; turVar = !g.Canli.tap && M.Onizle(g.Canli, out v, out x, out y, out k);
                if (turVar) { tur = v; hx = x; hy = y; kav = k; fal = FalsoOf(v, g.Canli); } canliHedef = turVar;
            }
            sonRenk = turVar ? RENK[(int)tur] : Color.white; sinif = turVar ? Sinif(tur) : 0;
        }

        static float FalsoOf(Vurus v, SwipeInput sw) { return VurusTablo.Falsolu(v) && !sw.tap ? VurusTablo.Falso(sw.egri) : 0f; }   // Match.BenVur ile aynı

        // Maç güncellendikten sonra çizim.
        public void Ciz(Match M, Girdi g)
        {
            if (!kuruldu) { Kur(); if (!kuruldu) return; }
            float now = Time.unscaledTime;
            // İz: kilitlenene kadar tam; kilitten (vuruş) sonra IZ_SON'da söner.
            float a = !aktif ? 0f : !kilit ? (g.Basili ? 1f : 0f) : Mathf.Clamp01(1f - (now - sonT) / IZ_SON);
            float boy = Hud.Pt(sinif > 0 ? 11f : sinif < 0 ? 6f : 8f);
            for (int i = 0; i < IZ_N; i++)
            {
                var n = nokta[i];
                if (a <= 0f || i >= yolN) { if (n.style.display != DisplayStyle.None) n.style.display = DisplayStyle.None; continue; }
                float u = (i + 1f) / yolN, b = boy * (.55f + .45f * u); var p = yol[i];
                n.style.display = DisplayStyle.Flex; n.style.left = Hud.Pt(p.x) - b * .5f; n.style.top = Hud.Pt(p.y) - b * .5f; n.style.width = b; n.style.height = b;
                n.style.borderTopLeftRadius = n.style.borderTopRightRadius = n.style.borderBottomLeftRadius = n.style.borderBottomRightRadius = b * .5f;
                var c = sonRenk; c.a = a * (.25f + .7f * u); n.style.backgroundColor = c;
            }

            // Tür adı: parmağın üstünde, izle birlikte söner.
            int ks = turVar ? VurusTablo.KavisSinif(tur, kav) : 0;   // 2026-12-17 hız kavisi: "Ağır topspin" / "Drive" parmak hızıyla canlı değişir
            int fs = fal > 0f ? 1 : fal < 0f ? -1 : 0;   // falso (2026-12-17): yaylı kaydırmada ad "Falsolu ..." olur
            if (turVar && (tur != cTur || ks != cKav || fs != cFal)) { cTur = tur; cKav = ks; cFal = fs; ad.text = Dil.T(VurusTablo.Ad(tur, kav, fal)); ad.style.borderBottomColor = RENK[(int)tur]; }
            if (a > 0f && turVar && yolN > 0)
            {
                var uc = yol[yolN - 1]; ad.style.display = DisplayStyle.Flex; ad.style.opacity = a; adSonT = now; adTur = tur;
                float w = ad.resolvedStyle.width; if (float.IsNaN(w) || w < 1f) w = Hud.Pt(90);
                ad.style.left = Mathf.Clamp(Hud.Pt(uc.x) - w * .5f, Hud.Pt(8), Mathf.Max(Hud.Pt(8), Screen.width - w - Hud.Pt(8)));
                ad.style.top = Mathf.Max(Hud.Pt(8), Hud.Pt(uc.y - YAZI_UST));
            }
            else if (ad.style.display != DisplayStyle.None) ad.style.display = DisplayStyle.None;

            // Kortta hedef: önizlemede canlı; vuruştan sonra son nişanda HEDEF_KALIS sn.
            if (M.benHedefNo != sonHedefNo) { if (sonHedefNo >= 0) hedefT = now; sonHedefNo = M.benHedefNo; }
            float ha = 0f, tx = hx, ty = hy;
            if (aktif && canliHedef && g.Basili) ha = .8f;
            else if (aktif && now - hedefT < HEDEF_KALIS) { ha = .8f * (1f - (now - hedefT) / HEDEF_KALIS); tx = M.benHedefX; ty = M.benHedefY; }
            bool goster = ha > .01f;
            if (halka.gameObject.activeSelf != goster) halka.gameObject.SetActive(goster);
            if (goster) { halka.position = Kit.W(tx, ty, .025f); halka.localScale = Vector3.one * HEDEF_BOY; var c = sonRenk; c.a = ha; halkaM.color = c; }
        }

        // Girdi izinden en yeni IZ_N noktayı, aralarında en az IZ_ARA pt olacak biçimde (eskiden yeniye) toplar.
        void IzTopla(Girdi g)
        {
            int n = g.IzSay; yolN = 0; if (n == 0) return;
            Vector2 son = g.IzNokta(n - 1); var tmp = yol; int k = 0; tmp[k++] = son;
            for (int i = n - 2; i >= 0 && k < IZ_N; i--) { var p = g.IzNokta(i); if ((p - tmp[k - 1]).sqrMagnitude >= IZ_ARA * IZ_ARA) tmp[k++] = p; }
            for (int i = 0; i < k / 2; i++) { var t = tmp[i]; tmp[i] = tmp[k - 1 - i]; tmp[k - 1 - i] = t; }
            yolN = k;
        }
    }
}
