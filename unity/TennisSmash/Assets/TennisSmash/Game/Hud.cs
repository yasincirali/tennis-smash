// Graybox skor HUD'u: UI Toolkit, tamamen koddan (UXML/USS yok). PanelSettings Birdie UiKok.Panel() yoluyla:
// Resources/ui/PanelSettings (Editor'de DemoKurulum üretir; UIE shader başvurusunu serileştirir) yoksa CreateInstance.
// Neden UI Toolkit (2026-12-08): kalıcı arayüz de UI Toolkit olacak (Birdie ile aynı); IMGUI geçici bile olsa sonra atılacak iş.
// Okunurluk (HIG): yazı ≥ 17 pt; pt iOS noktası = 1/163 inç (UIKit), piksel = pt · Screen.dpi / 163. dpi okunamazsa (masaüstü,
// bazı Android) ekran yüksekliği 852 pt sayılır (iPhone 15). Kontrast: beyaz yazı, %72 opak koyu zemin üstünde; en parlak
// kort pikselinin (beyaz) üstünde bile zemin ≈ #525458 → ~7,5:1 (≥ 4,5:1). Servis işareti şekil (top noktası) + yazı ("Servis: Sen"),
// renk tek başına anlam taşımaz. Her şey Screen.safeArea içinde.
// Ayırma: metinler yalnız skor/faz değişince yeniden kurulur; sayılar önceden üretilmiş tablodan.
using TennisSmash.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace TennisSmash.Game
{
    public class Hud : MonoBehaviour
    {
        static readonly string[] PUAN = { "0", "15", "30", "40", "Av" };
        static readonly string[] SAYI = new string[100];
        static Hud() { for (int i = 0; i < SAYI.Length; i++) SAYI[i] = i.ToString(); }
        public const int RALLI_ESIK = 4, RALLI_UZUN = 8; const float DUYURU_SURE = 3.5f;   // iki kısa cümle rahat okunur
        static readonly string[] RALLI_AD = RalliAdlar();
        static string[] RalliAdlar() { var a = new string[100]; for (int i = 0; i < 100; i++) a[i] = "Ralli " + i; return a; }
        static string S(int n) { return SAYI[n < 0 ? 0 : n > 99 ? 99 : n]; }

        UIDocument doc; VisualElement kok, tablo, bitis; bool kuruldu;
        readonly VisualElement[] nokta = new VisualElement[2]; readonly Label[] oyun = new Label[2], puan = new Label[2];
        Label servisYazi, neden, bitisBaslik, bitisSkor, bitisIpucu, ralliYazi; int cRalli = -1;
        Rect sonGuvenli; int sonW, sonH;
        // Değişim anahtarı (önbellek)
        int cG0 = -1, cG1 = -1, cP0 = -1, cP1 = -1, cSv = -1, cDurum = -1; string cNeden; float nedenT, vurguT;

        public static Hud Build(Transform parent)
        {
            var g = new GameObject("hud"); g.SetActive(false); g.transform.SetParent(parent, false);
            var h = g.AddComponent<Hud>(); h.doc = g.AddComponent<UIDocument>(); h.doc.panelSettings = Panel();
            g.SetActive(true); if (h.doc.rootVisualElement != null) h.Iskelet();   // kök henüz yoksa Update'te kurulur (Birdie UiKok)
            return h;
        }

        internal static PanelSettings Panel()
        {
            var p = Resources.Load<PanelSettings>("ui/PanelSettings"); if (p == null) { p = ScriptableObject.CreateInstance<PanelSettings>(); p.name = "hud_panel"; }
            p.scaleMode = PanelScaleMode.ConstantPixelSize; p.scale = 1f;   // ölçü pikselde; pt dönüşümü Pt() ile
            if (p.themeStyleSheet == null) { var tema = Resources.Load<ThemeStyleSheet>("ui/tema"); if (tema != null) p.themeStyleSheet = tema; else Debug.LogWarning("Tennis Smash: ui/tema.tss yok; yazılar çizilmeyebilir"); }
            return p;
        }

        internal static float Pt(float pt) { float d = Screen.dpi; return d > 1f ? pt * d / 163f : pt * Screen.height / 852f; }

        static Label Yazi(float pt, FontStyle fs = FontStyle.Normal)
        {
            var l = new Label(); l.pickingMode = PickingMode.Ignore; l.style.color = Color.white; l.style.fontSize = Pt(pt);
            l.style.unityFontStyleAndWeight = fs; l.style.marginLeft = l.style.marginRight = 0; l.style.paddingLeft = l.style.paddingRight = 0; return l;
        }
        static Color Zemin { get { return new Color(.06f, .08f, .11f, .72f); } }

        void Iskelet()
        {
            var r = doc.rootVisualElement; r.pickingMode = PickingMode.Ignore; r.Clear();
            r.style.position = Position.Absolute; r.style.left = 0f; r.style.top = 0f; r.style.right = 0f; r.style.bottom = 0f;
            kok = new VisualElement(); kok.pickingMode = PickingMode.Ignore; kok.style.position = Position.Absolute;
            kok.style.left = 0f; kok.style.top = 0f; kok.style.right = 0f; kok.style.bottom = 0f; r.Add(kok);

            tablo = new VisualElement(); tablo.pickingMode = PickingMode.Ignore; tablo.style.alignSelf = Align.FlexStart;
            tablo.style.backgroundColor = Zemin; tablo.style.marginLeft = tablo.style.marginTop = Pt(12);
            Kose(tablo, Pt(10)); Dolgu(tablo, Pt(8), Pt(12));
            for (int t = 0; t < 2; t++)
            {
                var sat = new VisualElement(); sat.pickingMode = PickingMode.Ignore; sat.style.flexDirection = FlexDirection.Row; sat.style.alignItems = Align.Center;
                var n = new VisualElement(); n.pickingMode = PickingMode.Ignore; float d = Pt(10); n.style.width = d; n.style.height = d; Kose(n, d * .5f);
                n.style.backgroundColor = Kit.Hex("#d9f03a"); n.style.marginRight = Pt(8); nokta[t] = n; sat.Add(n);
                var ad = Yazi(17); ad.text = t == 0 ? "Sen" : rakipAd; ad.style.width = Pt(64); sat.Add(ad); if (t == 1) rakipYazi = ad;
                oyun[t] = Yazi(22, FontStyle.Bold); oyun[t].style.width = Pt(30); oyun[t].style.unityTextAlign = TextAnchor.MiddleRight; sat.Add(oyun[t]);
                puan[t] = Yazi(22, FontStyle.Bold); puan[t].style.width = Pt(48); puan[t].style.unityTextAlign = TextAnchor.MiddleRight; sat.Add(puan[t]);
                tablo.Add(sat);
            }
            servisYazi = Yazi(17); servisYazi.style.marginTop = Pt(4); tablo.Add(servisYazi);
            kok.Add(tablo);

            neden = Yazi(22, FontStyle.Bold); neden.style.alignSelf = Align.Center; neden.style.marginTop = Pt(24);
            neden.style.backgroundColor = Zemin; Kose(neden, Pt(10)); Dolgu(neden, Pt(6), Pt(14)); neden.style.display = DisplayStyle.None; kok.Add(neden);
            // Duyuru iki cümle olabilir: dar telefonda taşmasın diye sarar (2026-12-10); kısa sayı nedenleri tek satır kalır.
            neden.style.whiteSpace = WhiteSpace.Normal; neden.style.maxWidth = Pt(330); neden.style.unityTextAlign = TextAnchor.MiddleCenter;

            // Ralli sayacı (2026-12-10, yasin: "arcade olabilmeli"): RALLI_ESIK vuruştan sonra sağ üstte görünür, seri uzadıkça
            // gerilim okunur; RALLI_UZUN'da top sarısına döner (renk tek işaret değil: sayı da büyür). Yalnız sayı değişince yazılır.
            ralliYazi = Yazi(17, FontStyle.Bold); ralliYazi.style.position = Position.Absolute; ralliYazi.style.right = Pt(12); ralliYazi.style.top = Pt(12);
            ralliYazi.style.backgroundColor = Zemin; Kose(ralliYazi, Pt(10)); Dolgu(ralliYazi, Pt(6), Pt(12)); ralliYazi.style.display = DisplayStyle.None; kok.Add(ralliYazi);

            bitis = new VisualElement(); bitis.pickingMode = PickingMode.Ignore; bitis.style.position = Position.Absolute;
            bitis.style.left = 0f; bitis.style.right = 0f; bitis.style.top = 0f; bitis.style.bottom = 0f; bitis.style.justifyContent = Justify.Center; bitis.style.alignItems = Align.Center;
            var kutu = new VisualElement(); kutu.pickingMode = PickingMode.Ignore; kutu.style.backgroundColor = new Color(.06f, .08f, .11f, .85f); kutu.style.alignItems = Align.Center;
            Kose(kutu, Pt(14)); Dolgu(kutu, Pt(18), Pt(24));
            bitisBaslik = Yazi(28, FontStyle.Bold); bitisSkor = Yazi(22); bitisIpucu = Yazi(17); bitisIpucu.text = ipucu; bitisIpucu.style.unityTextAlign = TextAnchor.MiddleCenter; bitisIpucu.style.marginTop = Pt(12);
            kutu.Add(bitisBaslik); kutu.Add(bitisSkor); kutu.Add(bitisIpucu); bitis.Add(kutu); bitis.style.display = DisplayStyle.None; kok.Add(bitis);
            kuruldu = true; cDurum = -1; sonW = 0;
        }
        static void Kose(VisualElement e, float r) { e.style.borderTopLeftRadius = e.style.borderTopRightRadius = e.style.borderBottomLeftRadius = e.style.borderBottomRightRadius = r; }
        static void Dolgu(VisualElement e, float v, float h) { e.style.paddingTop = e.style.paddingBottom = v; e.style.paddingLeft = e.style.paddingRight = h; }

        // Güvenli alan: panel pikselde (ConstantPixelSize, ölçek 1) ve y aşağı; safeArea ekran pikselinde, y yukarı.
        void GuvenliAlan()
        {
            var s = Screen.safeArea; if (s == sonGuvenli && Screen.width == sonW && Screen.height == sonH) return;
            sonGuvenli = s; sonW = Screen.width; sonH = Screen.height;
            kok.style.left = s.xMin; kok.style.right = Screen.width - s.xMax; kok.style.top = Screen.height - s.yMax; kok.style.bottom = s.yMin;
        }

        string ipucu = "Yeniden oynamak için dokun";
        public void Ipucu(string s) { ipucu = s; if (bitisIpucu != null) bitisIpucu.text = s; }
        // Rakip adı ve maç başı duyurusu (2026-12-10, kişilikli rakipler): dizgeler rakip değişince bir kez kurulur (karede ayırma yok).
        string rakipAd = "Rakip", servisRakip = "Servis: Rakip", servisRakip2 = "Servis: Rakip · 2. servis", duyuru; Label rakipYazi;
        public void Rakip(string ad)
        {
            rakipAd = ad; servisRakip = "Servis: " + ad; servisRakip2 = servisRakip + " · 2. servis"; cDurum = -1;
            if (rakipYazi != null) rakipYazi.text = ad;
        }
        public void Duyuru(string s) { duyuru = s; }
        // Menü açıkken HUD gizlenir (2026-12-10): belge kapatılmaz (kök yeniden kurulurdu), yalnız görünürlük.
        public void Goster(bool acik) { if (kok != null) kok.style.display = acik ? DisplayStyle.Flex : DisplayStyle.None; }
        public void Vurgu() { vurguT = .25f; }

        public void Sync(Match M)
        {
            if (!kuruldu) { if (doc != null && doc.rootVisualElement != null) Iskelet(); if (!kuruldu) return; }
            GuvenliAlan();
            var sk = M.skor; bool bitti = M.faz == Faz.Bitti, tb = sk.TieBreakMi;
            int son = sk.TamamlananSet - 1;
            int g0 = sk.MacBitti && son >= 0 ? sk.SetSkoru(0, son) : sk.SetOyunu(0), g1 = sk.MacBitti && son >= 0 ? sk.SetSkoru(1, son) : sk.SetOyunu(1);
            int p0 = tb ? 100 + sk.TieBreakPuan(0) : sk.EkranIndeksi(0), p1 = tb ? 100 + sk.TieBreakPuan(1) : sk.EkranIndeksi(1);
            int sv = M.Servisci, durum = (bitti ? 1 : 0) | (M.IkinciServis ? 2 : 0) | (sk.MacBitti ? 4 : 0);
            if (g0 != cG0 || g1 != cG1 || p0 != cP0 || p1 != cP1 || sv != cSv || durum != cDurum)
            {
                cG0 = g0; cG1 = g1; cP0 = p0; cP1 = p1; cSv = sv; cDurum = durum;
                oyun[0].text = S(g0); oyun[1].text = S(g1);
                puan[0].text = sk.MacBitti ? "" : tb ? S(p0 - 100) : PUAN[p0]; puan[1].text = sk.MacBitti ? "" : tb ? S(p1 - 100) : PUAN[p1];
                for (int t = 0; t < 2; t++) nokta[t].style.visibility = !sk.MacBitti && sv == t ? Visibility.Visible : Visibility.Hidden;
                servisYazi.text = sk.MacBitti ? "" : M.IkinciServis ? (sv == 0 ? "Servis: Sen · 2. servis" : servisRakip2) : (sv == 0 ? "Servis: Sen" : servisRakip);
                bitis.style.display = bitti ? DisplayStyle.Flex : DisplayStyle.None;
                if (bitti) { bool kazandim = sk.MacKazanan == 0; bitisBaslik.text = kazandim ? "Maçı kazandın" : "Maçı kaybettin"; bitisSkor.text = S(g0) + " – " + S(g1); }
            }
            int rl = (M.faz == Faz.Ralli || M.faz == Faz.Ara) && M.ralli >= RALLI_ESIK && !bitti ? M.ralli : 0;
            if (rl != cRalli)
            {
                cRalli = rl; ralliYazi.style.display = rl > 0 ? DisplayStyle.Flex : DisplayStyle.None;
                if (rl > 0) { ralliYazi.text = RALLI_AD[rl > 99 ? 99 : rl]; bool uzun = rl >= RALLI_UZUN; ralliYazi.style.color = uzun ? Kit.Hex("#d9f03a") : Color.white; ralliYazi.style.fontSize = Pt(uzun ? 22 : 17); }
            }
            // Sayı nedeni ~1,2 sn (Core sonNeden değişince; aynı neden art arda gelirse Vurgu tetikler).
            if (!ReferenceEquals(M.sonNeden, cNeden) || (vurguT > 0f && nedenT <= 0f && !string.IsNullOrEmpty(M.sonNeden) && M.faz == Faz.Ara))
            { cNeden = M.sonNeden; if (!string.IsNullOrEmpty(cNeden)) { neden.text = cNeden; nedenT = 1.2f; } }
            if (duyuru != null) { neden.text = duyuru; nedenT = DUYURU_SURE; duyuru = null; }
            float dt = Time.unscaledDeltaTime;
            if (nedenT > 0f) { nedenT -= dt; neden.style.display = nedenT > 0f && !bitti ? DisplayStyle.Flex : DisplayStyle.None; }
            if (vurguT > 0f)
            {   // HUD vurgusu: skor tablosu kısa süre büyür (hareketAzalt'ta yalnız zemin aydınlanır)
                vurguT = Mathf.Max(0f, vurguT - dt); float u = vurguT / .25f;
                if (!His.hareketAzalt) tablo.style.scale = new Scale(Vector3.one * (1f + .06f * u));
                tablo.style.backgroundColor = Color.Lerp(Zemin, new Color(.16f, .2f, .26f, .85f), u);
            }
        }
    }
}
