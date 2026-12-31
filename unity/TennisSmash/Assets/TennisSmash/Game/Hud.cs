// Graybox skor HUD'u: UI Toolkit, tamamen koddan (UXML/USS yok). PanelSettings Birdie UiKok.Panel() yoluyla:
// Resources/ui/PanelSettings (Editor'de DemoKurulum üretir; UIE shader başvurusunu serileştirir) yoksa CreateInstance.
// Neden UI Toolkit (2026-12-08): kalıcı arayüz de UI Toolkit olacak (Birdie ile aynı); IMGUI geçici bile olsa sonra atılacak iş.
// Okunurluk (HIG): yazı ≥ 17 pt; pt iOS noktası (UIKit); iOS'ta piksel/pt UIKit'ten (CihazPt, 2026-12-17), başka yerde pt · Screen.dpi / 163. dpi okunamazsa (masaüstü,
// bazı Android) ekran yüksekliği 852 pt sayılır (iPhone 15). Kontrast: beyaz yazı, %72 opak koyu zemin üstünde; en parlak
// kort pikselinin (beyaz) üstünde bile zemin ≈ #525458 → ~7,5:1 (≥ 4,5:1). Servis işareti şekil (top noktası; 2026-12-13'ten beri "Servis: Sen"
// satırı yok, ikinci serviste "2. servis" hapı), renk tek başına anlam taşımaz. Her şey Screen.safeArea içinde.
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
        public const int RALLI_ESIK = 4, RALLI_UZUN = 8;
        // Kadraj bantları (2026-12-13, kamera düzeltmesi; GameRoot.Kadrajla okur). Üst: skor tablosu + pay. Alt: Güç çubuğu (20 + ~46 pt)
        // + pay. 2026-12-29: tablo tek satıra indi (12 + 44 pt) ama kadraj aynı kaldı; açılan boşluk uzaktaki rakibin payıdır.
        public const float UST_PT = 88f, ALT_PT = 76f;
        // Dil (2026-12-18): önbellekli dizgeler (ralli adları, baskı rozetleri, sabit etiketler) dil değişince DilUygula ile bir kez
        // yeniden kurulur (Dil.Surum); karede ayırma yok. "Av" İngilizcede "Ad" (advantage).
        static string[] RALLI_AD = RalliAdlar(); static int ralliSurum;
        static string[] RalliAdlar() { var a = new string[100]; for (int i = 0; i < 100; i++) a[i] = Dil.F("Ralli {0}", i); ralliSurum = Dil.Surum; return a; }
        static string Puan(int i) { return Dil.T(PUAN[i]); }
        internal static string PuanAd(int i) { return Puan(i); }   // ekran okuyucu (GameRoot.SkorOku)
        static string S(int n) { return SAYI[n < 0 ? 0 : n > 99 ? 99 : n]; }

        UIDocument doc; VisualElement kok, tablo, bitis; bool kuruldu;
        readonly VisualElement[] nokta = new VisualElement[2]; readonly Label[] oyun = new Label[2], puan = new Label[2];
        VisualElement dur, gucKutu, gucDolu; Label gucYazi; int cGuc = -1; static bool servisIpucu, ralliIpucu;
        // Duraklat düğmesinin dokunma alanı (ekran pikseli, y yukarı): düğme + 6 pt pay. GameRoot basışı bununla sınar.
        public bool DuraklatIcinde(Vector2 ekran)
        {
            if (!kuruldu || kok == null || kok.style.display == DisplayStyle.None || yalin > .5f) return false;
            var s = Screen.safeArea; float k = Pt(44), pay = Pt(6), sag = s.xMax - Pt(12), ust = s.yMax - Pt(12);
            return ekran.x >= sag - k - pay && ekran.x <= sag + pay && ekran.y >= ust - k - pay && ekran.y <= ust + pay;
        }
        Label baskiYazi; int cBaski = -1;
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

        // PtZorla (2026-12-15): yalnız ekran turu kullanır. Bulut oyuncusunda dpi yok, Pt ekran yüksekliğinden ölçeklenir; küçük
        // pencerede her şey küçülür ve gerçek telefona benzemez. Tur 1 verince 1 pt = 1 piksel olur, pencere boyu da telefonun
        // nokta boyu (iPhone SE 375x667, Pro Max 440x956) seçilir. Oyunda hep 0.
        internal static float PtZorla;
        // GuvenliZorla (2026-12-17): yalnız ekran turu kullanır. Bulut oyuncusunda çentik ve ev çubuğu payı yok; tur gerçek iPhone
        // güvenli alanını (ör. 393×852, üst 59, alt 34) bununla taklit eder. Genişliği 0 ise gerçek Screen.safeArea.
        internal static Rect GuvenliZorla;
        internal static Rect Guvenli { get { return GuvenliZorla.width > 0f ? GuvenliZorla : Screen.safeArea; } }
        internal static float Pt(float pt) { if (PtZorla > 0f) return pt * PtZorla; return pt * CihazPt(); }
        // Bir pt kaç piksel (2026-12-17): iOS'ta UIKit'in nokta boyundan (Yerel.PikselPt; Screen.dpi yeni iPhone'larda 326 dönüp
        // arayüzü üçte bir küçültüyordu, TenisYerel.mm notu). Başka yerde dpi; dpi yoksa ekran yüksekliği 852 pt sayılır.
        // Girdi ve kadraj da bunu kullanır: dokunma ve çizim aynı pt'de kalsın.
        internal static float CihazPt()
        {
            float k = Yerel.PikselPt(); if (k > 0f) return k;
            float d = Screen.dpi; return d > 1f ? d / 163f : Screen.height / 852f;
        }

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

            // Tek satır (2026-12-29, yasin: "Tek satır"): iki satırlık tablo yayın kamerasında rakibi karelerin %30–81'inde örtüyordu (ekran
            // turu r376). Yükseklik duraklat düğmesiyle aynı; servis noktası yer tutar, servis değişince yazılar kaymaz.
            tablo = new VisualElement(); tablo.pickingMode = PickingMode.Ignore; tablo.style.alignSelf = Align.FlexStart; tablo.style.flexDirection = FlexDirection.Row; tablo.style.alignItems = Align.Center;
            tablo.style.backgroundColor = Zemin; tablo.style.marginLeft = tablo.style.marginTop = Pt(12); tablo.style.height = Pt(TABLO_BOY);
            Kose(tablo, Pt(10)); Dolgu(tablo, 0f, Pt(TABLO_PAY));
            for (int t = 0; t < 2; t++)
            {
                var sat = new VisualElement(); sat.pickingMode = PickingMode.Ignore; sat.style.flexDirection = FlexDirection.Row; sat.style.alignItems = Align.Center; if (t == 1) sat.style.marginLeft = Pt(TABLO_ARA);
                var n = new VisualElement(); n.pickingMode = PickingMode.Ignore; float d = Pt(10); n.style.width = d; n.style.height = d; n.style.flexShrink = 0f; Kose(n, d * .5f);
                n.style.backgroundColor = Kit.Hex("#d9f03a"); n.style.marginRight = Pt(5); nokta[t] = n; sat.Add(n);
                var ad = Yazi(17); ad.text = t == 0 ? Dil.T("Sen") : rakipAd; sat.Add(ad); if (t == 1) rakipYazi = ad; else senYazi = ad;
                oyun[t] = Yazi(22, FontStyle.Bold); oyun[t].style.width = Pt(TABLO_OYUN); oyun[t].style.unityTextAlign = TextAnchor.MiddleRight; sat.Add(oyun[t]);
                puan[t] = Yazi(22, FontStyle.Bold); puan[t].style.width = Pt(TABLO_PUAN); puan[t].style.unityTextAlign = TextAnchor.MiddleRight; sat.Add(puan[t]);
                tablo.Add(sat);
            }
            kok.Add(tablo);
            // Antrenman kutusu (2026-12-17): antrenmanda skor yok; tablonun yerinde kip adı ve sayaçlar (iki satır, 17 pt).
            antKutu = new VisualElement(); antKutu.pickingMode = PickingMode.Ignore; antKutu.style.alignSelf = Align.FlexStart; antKutu.style.position = Position.Absolute;
            antKutu.style.left = antKutu.style.top = Pt(12); antKutu.style.backgroundColor = Zemin; Kose(antKutu, Pt(10)); Dolgu(antKutu, Pt(8), Pt(12)); antKutu.style.maxWidth = Pt(250);
            antBaslik = Yazi(17, FontStyle.Bold); antBaslik.style.color = Kit.Hex("#d9f03a"); antKutu.Add(antBaslik);
            antSatir = Yazi(17); antSatir.style.whiteSpace = WhiteSpace.Normal; antKutu.Add(antSatir);
            antKutu.style.display = DisplayStyle.None; kok.Add(antKutu);
            // Sağ sütun (2026-12-13, kamera düzeltmesi): tablonun altındaki "Servis: Sen" satırı ve baskı rozeti uzak arka çizginin
            // üstüne iniyordu (ekran turu r42). Tablo iki satıra indi: servisçiyi adın önündeki top noktası (şekil) söyler; ikinci
            // servis ve baskı rozeti duraklat düğmesinin altında, sağda haptır. Uzak oyuncu ekranın ortasında, haplar yanda kalır.
            var sagSut = new VisualElement(); sagSut.pickingMode = PickingMode.Ignore; sagSut.style.position = Position.Absolute; sagSut.style.right = Pt(12); sagSut.style.top = Pt(64); sagSut.style.alignItems = Align.FlexEnd;
            servisYazi = Yazi(17, FontStyle.Bold); Hap(servisYazi); sagSut.Add(servisYazi);
            baskiYazi = Yazi(17, FontStyle.Bold); Hap(baskiYazi); baskiYazi.style.display = DisplayStyle.None; sagSut.Add(baskiYazi);
            kok.Add(sagSut); sagSutK = sagSut;

            // Sayı nedeni ve duyurular (2026-12-13): eskiden tablonun hemen altında, uzak oyuncunun üstündeydi ("Aut" onu örtüyordu).
            // Şimdi Güç çubuğunun üstünde alt yazı gibi: vuruş etiketi (His, üst üçte bir) ile çakışmaz, rakibi örtmez.
            var nedenSar = new VisualElement(); nedenSar.pickingMode = PickingMode.Ignore; nedenSar.style.position = Position.Absolute; nedenSar.style.left = 0f; nedenSar.style.right = 0f; nedenSar.style.bottom = nedenAlt = Pt(ALT_PT + 4f); nedenOrta = false; nedenSar.style.alignItems = Align.Center;
            neden = Yazi(22, FontStyle.Bold);
            neden.style.backgroundColor = Zemin; Kose(neden, Pt(10)); Dolgu(neden, Pt(6), Pt(14)); neden.style.display = DisplayStyle.None; nedenSar.Add(neden); kok.Add(nedenSar);
            // Duyuru iki cümle olabilir: dar telefonda taşmasın diye sarar (2026-12-10); kısa sayı nedenleri tek satır kalır.
            neden.style.whiteSpace = WhiteSpace.Normal; neden.style.maxWidth = Pt(330); neden.style.unityTextAlign = TextAnchor.MiddleCenter;

            // Ralli sayacı (2026-12-10, yasin: "arcade olabilmeli"): RALLI_ESIK vuruştan sonra sağ üstte görünür, seri uzadıkça
            // gerilim okunur; RALLI_UZUN'da top sarısına döner (renk tek işaret değil: sayı da büyür). Yalnız sayı değişince yazılır.
            // Duraklat düğmesi (2026-12-12, yasin: "durdurma ekranı yok, maçtan çıkamıyoruz"): sağ üst, 44×44 pt (HIG). Dokunuşu
            // GameRoot ham girdiden okur (DuraklatIcinde): düğmeye basış maça vuruş ya da servis olarak gitmez. İki çubuk şekli
            // evrensel duraklat işaretidir; ekran okuyucuya adı Game/Erisim.cs verir (ErisimKopru.Mac).
            dur = new VisualElement(); dur.pickingMode = PickingMode.Ignore; dur.style.position = Position.Absolute; dur.style.right = Pt(12); dur.style.top = Pt(12);
            dur.style.width = dur.style.height = Pt(44); dur.style.backgroundColor = Zemin; Kose(dur, Pt(12)); dur.style.flexDirection = FlexDirection.Row; dur.style.justifyContent = Justify.Center; dur.style.alignItems = Align.Center;
            for (int i = 0; i < 2; i++) { var c = new VisualElement(); c.pickingMode = PickingMode.Ignore; c.style.width = Pt(5); c.style.height = Pt(18); c.style.backgroundColor = Color.white; Kose(c, Pt(1.5f)); c.style.marginLeft = c.style.marginRight = Pt(3); dur.Add(c); }
            kok.Add(dur);
            // Güç çubuğu (2026-12-12, süper vuruş): ekranın altında ortada (kadrajın boş alt bandı; üstte uzak oyuncuyu örtmesin). Dolunca yazı "Süper hazır: sert vur" olur ve çubuk
            // turuncuya döner (renk tek işaret değil: yazı da değişir). Genişlik yalnız değer %2 değişince yazılır.
            gucKutu = new VisualElement(); gucKutu.pickingMode = PickingMode.Ignore; 
            gucKutu.style.backgroundColor = Zemin; Kose(gucKutu, Pt(10)); Dolgu(gucKutu, Pt(6), Pt(8)); gucKutu.style.width = Pt(GUC_EN);
            gucYazi = Yazi(13, FontStyle.Bold); gucYazi.text = Dil.T("Güç"); gucYazi.style.unityTextAlign = TextAnchor.MiddleCenter; gucKutu.Add(gucYazi);
            var giz = new VisualElement(); giz.pickingMode = PickingMode.Ignore; giz.style.height = Pt(6); giz.style.marginTop = Pt(4); giz.style.backgroundColor = new Color(1, 1, 1, .18f); Kose(giz, Pt(3)); giz.style.overflow = Overflow.Hidden;
            gucDolu = new VisualElement(); gucDolu.pickingMode = PickingMode.Ignore; gucDolu.style.height = Pt(6); gucDolu.style.width = Length.Percent(0); gucDolu.style.backgroundColor = Kit.Hex("#d9f03a"); Kose(gucDolu, Pt(3)); giz.Add(gucDolu);
            gucKutu.Add(giz);
            var altSar = new VisualElement(); altSar.pickingMode = PickingMode.Ignore; altSar.style.position = Position.Absolute; altSar.style.left = 0f; altSar.style.right = 0f; altSar.style.bottom = Pt(20); altSar.style.alignItems = Align.Center;
            gucYer = gucHedef = 0; gucA = 1f; altSar.Add(gucKutu); kok.Add(altSar); altSarK = altSar; nedenSarK = nedenSar;
            ralliYazi = Yazi(17, FontStyle.Bold); Hap(ralliYazi); ralliYazi.style.display = DisplayStyle.None; sagSut.Add(ralliYazi);

            bitis = new VisualElement(); bitis.pickingMode = PickingMode.Ignore; bitis.style.position = Position.Absolute;
            bitis.style.left = 0f; bitis.style.right = 0f; bitis.style.top = 0f; bitis.style.bottom = 0f; bitis.style.justifyContent = Justify.Center; bitis.style.alignItems = Align.Center;
            var kutu = new VisualElement(); kutu.pickingMode = PickingMode.Ignore; kutu.style.backgroundColor = new Color(.06f, .08f, .11f, .85f); kutu.style.alignItems = Align.Center;
            Kose(kutu, Pt(14)); Dolgu(kutu, Pt(18), Pt(24));
            bitisBaslik = Yazi(28, FontStyle.Bold); bitisSkor = Yazi(22); bitisIpucu = Yazi(17); bitisIpucu.text = Dil.T(ipucu); bitisIpucu.style.unityTextAlign = TextAnchor.MiddleCenter; bitisIpucu.style.marginTop = Pt(12);
            kutu.Add(bitisBaslik); kutu.Add(bitisSkor); kutu.Add(bitisIpucu); bitis.Add(kutu); bitis.style.display = DisplayStyle.None; kok.Add(bitis);
            // Skor bandı (yukarıdaki SkorBandi notu): üst ortada, kadraj üst bandının hemen altında; dokunma almaz.
            bantSar = new VisualElement(); bantSar.pickingMode = PickingMode.Ignore; bantSar.style.position = Position.Absolute; bantSar.style.left = 0f; bantSar.style.right = 0f; bantSar.style.top = Pt(UST_PT + 8f); bantSar.style.alignItems = Align.Center;
            bant = new VisualElement(); bant.pickingMode = PickingMode.Ignore; bant.style.alignItems = Align.Center; bant.style.backgroundColor = new Color(.06f, .08f, .11f, .82f);
            Kose(bant, Pt(14)); Dolgu(bant, Pt(8), Pt(22)); bant.style.borderBottomWidth = Pt(3); bant.style.borderBottomColor = Kit.Hex("#d9f03a");
            bantBaslik = Yazi(26, FontStyle.Bold); bantBaslik.style.color = Kit.Hex("#d9f03a"); bantBaslik.style.unityTextAlign = TextAnchor.MiddleCenter; bantBaslik.style.letterSpacing = Pt(3); bantBaslik.style.display = DisplayStyle.None; bant.Add(bantBaslik);
            bantSkor = Yazi(40, FontStyle.Bold); bantSkor.enableRichText = true; bantSkor.style.unityTextAlign = TextAnchor.MiddleCenter; bant.Add(bantSkor);
            bantYazi = Yazi(17, FontStyle.Bold); bantYazi.style.unityTextAlign = TextAnchor.MiddleCenter; bantYazi.style.marginTop = Pt(2); bant.Add(bantYazi);
            // Uzun ralli ödül satırı (2026-12-17, aşağıdaki UZUN_ODUL notu): bandın içinde üçüncü satır; yeni gösterge yok, yalnız o sayıda.
            bantOdul = Yazi(15, FontStyle.Bold); bantOdul.style.unityTextAlign = TextAnchor.MiddleCenter; bantOdul.style.marginTop = Pt(3); bantOdul.style.color = Kit.Hex("#D8B75E");
            bantOdul.text = UZUN_ODUL; bantOdul.style.display = DisplayStyle.None; bant.Add(bantOdul);
            bant.style.display = DisplayStyle.None; bantSar.Add(bant); kok.Add(bantSar); bantT = -1f;
            DegisimKur();
            kuruldu = true; yalin = 0f; cDurum = -1; sonW = 0; dilSurum = Dil.Surum;
        }
        // Dil değişti (Ayarlar): kurulumda bir kez yazılan etiketler ve önbellekler yeni dilde yeniden kurulur.
        int dilSurum; Label senYazi;
        void DilUygula()
        {
            dilSurum = Dil.Surum; rakipAd = Dil.T(rakipHam); adBak = true; if (rakipYazi != null) rakipYazi.text = rakipAd; if (senYazi != null) senYazi.text = Dil.T("Sen");
            if (ralliSurum != Dil.Surum) RALLI_AD = RalliAdlar();
            BaskiDizgeleri(); cBaski = -1; cDurum = -1; cGuc = -1; cRalli = -1; cAnt = -1; degNo = -1; degMac = null;
            bitisIpucu.text = Dil.T(ipucu); antBaslik.text = Dil.T(antAd); degBaslik.text = Dil.T("Taraf değişimi"); degGec.text = Dil.T("Devam için dokun");
        }
        static void Hap(Label l) { l.style.backgroundColor = Zemin; Kose(l, Pt(10)); Dolgu(l, Pt(5), Pt(10)); l.style.marginBottom = Pt(6); }
        static void Kose(VisualElement e, float r) { e.style.borderTopLeftRadius = e.style.borderTopRightRadius = e.style.borderBottomLeftRadius = e.style.borderBottomRightRadius = r; }
        static void Dolgu(VisualElement e, float v, float h) { e.style.paddingTop = e.style.paddingBottom = v; e.style.paddingLeft = e.style.paddingRight = h; }

        // Güvenli alan: panel pikselde (ConstantPixelSize, ölçek 1) ve y aşağı; safeArea ekran pikselinde, y yukarı.
        void GuvenliAlan()
        {
            var s = Guvenli; if (s == sonGuvenli && Screen.width == sonW && Screen.height == sonH) return;
            sonGuvenli = s; sonW = Screen.width; sonH = Screen.height;
            if (rakipYazi != null) { rakipAd = Dil.T(rakipHam); rakipYazi.text = rakipAd; adBak = true; BaskiDizgeleri(); cBaski = -1; cDurum = -1; }   // yeni ende ad yeniden sığdırılır
            kok.style.left = s.xMin; kok.style.right = Screen.width - s.xMax; kok.style.top = Screen.height - s.yMax; kok.style.bottom = s.yMin;
        }

        string ipucu = "Yeniden oynamak için dokun";
        public void Ipucu(string s) { ipucu = s; if (bitisIpucu != null) bitisIpucu.text = Dil.T(s); }
        // Rakip adı ve maç başı duyurusu (2026-12-10, kişilikli rakipler): dizgeler rakip değişince bir kez kurulur (karede ayırma yok).
        string rakipHam = "Rakip", rakipAd = Dil.T("Rakip"); Label rakipYazi;
        public void Rakip(string ad)
        {
            rakipHam = ad; rakipAd = Dil.T(ad); adBak = true; cDurum = -1; BaskiDizgeleri(); cBaski = -1;
            if (rakipYazi != null) rakipYazi.text = rakipAd;
        }
        // Arkadaşın adı serbest (2026-12-22, ekran ölçümü: "Muhamme" 84 pt, kutu 64): sığmayan ad ölçülerek noktayla kısalır. Ad
        // değişince bir kez çalışır; etiket panele girmeden ölçü 0 döner, o karede beklenir.
        const float AD_EN = 64f; bool adBak = true;
        const float TABLO_BOY = 44f, TABLO_PAY = 8f, TABLO_ARA = 8f, TABLO_OYUN = 24f, TABLO_PUAN = 36f;   // tek satır tablo (pt); "40" ~27, "6" ~14 pt
        // Rakip adına kalan en: tablo duraklat düğmesine 8 pt'den fazla yaklaşmaz (320'de ~40 pt, 375 ve üstünde AD_EN).
        float AdEn() { float dolu = 12f + 2f * TABLO_PAY + TABLO_ARA + 2f * (15f + TABLO_OYUN + TABLO_PUAN) + 8f + 44f + 12f; return Mathf.Min(Pt(AD_EN), Guvenli.width - Pt(dolu) - senYazi.MeasureTextSize(senYazi.text, 0f, VisualElement.MeasureMode.Undefined, 0f, VisualElement.MeasureMode.Undefined).x); }
        float AdOlc(string s) { return rakipYazi.MeasureTextSize(s, 0f, VisualElement.MeasureMode.Undefined, 0f, VisualElement.MeasureMode.Undefined).x; }
        void AdSigdir()
        {
            if (!adBak || rakipYazi == null || rakipYazi.panel == null) return; float w = AdOlc(rakipAd), en = AdEn() - 1f; if (!(w > 0f)) return;
            adBak = false; if (w <= en) return; string s = rakipAd;
            for (int n = rakipAd.Length - 1; n > 0; n--) { s = rakipAd.Substring(0, n) + "."; if (AdOlc(s) <= en) break; }
            rakipAd = s; rakipYazi.text = s; BaskiDizgeleri(); cBaski = -1; cDurum = -1;
        }
        // Uzun ipuçları (2026-12-29, yasin: "Kort ortasında"): sıra Core/IpucuSira.cs'de. Kutu servis beklenirken filenin bu yanında durur, top
        // oyuna girince kapanır. Oyuncu ve rakip arka çizgilerde olduğundan kutu ikisine de değmez. Antrenmanda servis yok: eski yer ve süre.
        readonly IpucuSira ipuclari = new IpucuSira();
        internal IpucuSira Ipuclari { get { return ipuclari; } }   // ekran turu
        internal Rect IpucuYer { get { return ipuclari.Acik != null && GorunurOlc(neden) ? neden.worldBound : Rect.zero; } }   // ekran turu: açık ipucunun kutusu (yoksa sıfır)
        internal void IpucuDene(string s) { IpucuSil(); servisIpucu = ralliIpucu = true; ipuclari.Ekle(s); }   // ekran turu: yalnız bu ipucu
        internal Rect sonOyuncu;   // oyuncunun ekrandaki yeri (GucKac): skor bandı ona binmez; ekran turu da okur
        internal static float KortOrtaY = -1f;   // kendi servis karemin ortası, panel pikseli (y aşağı); GameRoot.Kadrajla yazar
        internal const string SERVIS_IPUCU = "Parmağını bas: top havalanır. Top tepedeyken kaydır.", RALLI_IPUCU = "Yukarı kaydır: topspin, hızlı: sert, aşağı: slice, kısa: drop. Yukarı itip durursan lob.";
        public void Duyuru(string s) { ipuclari.Ekle(s); }
        // Yeni maç: önceki maçtan bekleyen ipucu kalmaz; gösterilememiş servis ve vuruş anlatımı yeniden sıraya girebilir.
        public void IpucuSil()
        {
            if (ipuclari.Var(SERVIS_IPUCU)) servisIpucu = false; if (ipuclari.Var(RALLI_IPUCU)) ralliIpucu = false;
            bool acikti = ipuclari.Acik != null; ipuclari.Sil(); for (int i = 0; i < kocBekleyen.Length; i++) kocBekleyen[i] = null; if (acikti) neden.style.display = DisplayStyle.None;
        }
        bool nedenOrta; float nedenAlt;   // alttaki yeri kuruluşta ölçülür: Güç çubuğuyla aynı ölçekte kalır
        void NedenYer(bool orta)
        {
            orta &= KortOrtaY >= 0f; if (orta == nedenOrta && !orta) return; nedenOrta = orta;
            if (orta) { nedenSarK.style.bottom = StyleKeyword.Auto; nedenSarK.style.top = KortOrtaY - (Screen.height - Guvenli.yMax); neden.style.translate = new Translate(0f, Length.Percent(-50f)); }
            else { nedenSarK.style.top = StyleKeyword.Auto; nedenSarK.style.bottom = nedenAlt; neden.style.translate = new Translate(0f, 0f); }
        }
        void KocGoruldu(string s) { for (int i = 0; i < kocBekleyen.Length; i++) if (kocBekleyen[i] == s) { kocBekleyen[i] = null; kocBayrak |= 1 << i; PlayerPrefs.SetInt(K_KOC, kocBayrak); PlayerPrefs.Save(); } }
        void IpucuIlerle(Match M, float dt, bool bitti)
        {
            if (M.Antrenman) { if (ipuclari.Sayi > 0) { NedenBoy(true); NedenYer(false); string a = ipuclari.Al(); KocGoruldu(a); neden.text = Dil.T(a); nedenT = IpucuSira.SURE; } return; }
            bool hazir = M.faz == Faz.Servis && M.ServisHazir && !bitti; int sv = M.Servisci;
            // Oturumda bir kez: kendi servisimde önce atış, rakibin servisinde önce vuruş anlatılır; ikisi de rakibin tarzından önce gelir.
            if (hazir && !servisIpucu && sv == 0) { servisIpucu = true; ipuclari.Ekle(SERVIS_IPUCU, 0); }
            if (hazir && !ralliIpucu) { ralliIpucu = true; ipuclari.Ekle(RALLI_IPUCU, ipuclari.Var(SERVIS_IPUCU) && sv == 0 ? 1 : 0); }
            // Kutuda başka yazı (sayı nedeni, canlı maç satırı), vuruş ya da çizgi etiketi veya skor bandı varken bekler: üst üste binmez.
            bool uygun = (hazir || ipuclari.Acik != null && M.faz == Faz.Servis && !bitti) && nedenT <= 0f && cCanli == null && canliYazi == null && bantT < 0f && !degAcik && !(cizgiEtiket != null && GorunurOlc(cizgiEtiket));
            bool durdu = dur.style.visibility == Visibility.Hidden;   // duraklat paneli açık: süre akmaz
            if (!ipuclari.Adim(durdu ? 0f : dt, uygun)) return;
            string s = ipuclari.Acik;
            if (s == null) { if (nedenT <= 0f && cCanli == null) neden.style.display = DisplayStyle.None; return; }
            KocGoruldu(s);
            NedenBoy(true); NedenYer(true); neden.text = Dil.T(s); neden.style.display = DisplayStyle.Flex;
        }
        // Canlı maç satırı (2026-12-23, GameRoot.Canli.cs): bağlantı zayıf, arkadaş bekleniyor, servis saati. Ayrı gösterge değil: sayı nedeni ve
        // duyuruyla aynı kutuda durur ve sürdükçe onların yerine geçer, bu yüzden hiçbir şeyle üst üste binemez.
        // Küçük yazı, tek satır: sürdüğü sırada top bana gelebilir, dar telefonda oyuncumu örtmesin.
        public string canliYazi; string cCanli;
        // Ekran turu (2026-12-22, arkadaş adları serbest): rakip adının yazı genişliği ve kutusu, panel pikseli.
        public Vector2 RakipAdOlcu() { return rakipYazi == null ? Vector2.zero : new Vector2(rakipYazi.MeasureTextSize(rakipYazi.text, 0f, VisualElement.MeasureMode.Undefined, 0f, VisualElement.MeasureMode.Undefined).x, rakipYazi.resolvedStyle.width); }
        // Antrenman: başlık (kip ve vuruş) ve drill rekoru GameRoot'tan; sayaç satırı yalnız sayılar değişince yazılır.
        VisualElement antKutu; Label antBaslik, antSatir; string antAd = ""; int cAnt = -1, cAntSonuc = -1; bool cAntAcik;
        public int antRekor = -1;
        public void Antrenman(string ad) { antAd = ad; cAnt = -1; if (antBaslik != null) antBaslik.text = Dil.T(ad); }
        // Alt yazı boyu (2026-12-14, ekran turu r46): koç ipucu gibi uzun duyurular 22 pt kalın ve 330 pt genişlikte altı satıra
        // çıkıp yakın kortu ve oyuncumu örtüyordu. Duyuru 17 pt (HIG alt sınırı), normal kalınlık, 360 pt genişlik: ~3-4 satır.
        // Kısa sayı nedeni (Aut, Çizgide, Ace) 22 pt kalın kalır. Yalnız yazı değişince çağrılır (karede değil).
        bool nedenUzun;
        void NedenBoy(bool uzun)
        {
            if (uzun == nedenUzun) return; nedenUzun = uzun;
            neden.style.fontSize = Pt(uzun ? 17f : 22f); neden.style.unityFontStyleAndWeight = uzun ? FontStyle.Normal : FontStyle.Bold; neden.style.maxWidth = Pt(uzun ? 360f : 330f);
        }

        // Baskı rozeti (2026-12-13): skor tablosunun altında o puanın anlamı: Break / Set / Maç puanı (kimin), Altın puan,
        // Beraberlik, Tie-break. Oyuncu kritik puanı skoru çözmeden görür. Bayraklar Skor.*NoktaMaske'den (Core), Hud hesaplamaz;
        // dizgeler rakip değişince bir kez kurulur.
        // Hapta ad yok (2026-12-18, yasin: "Önerimle gönder" — öneri: rakibin adını kaldır): ekran turu r128'de "Break puanı · Topçu"
        // sağ sütunda tablonun puan rakamlarına biniyordu (TR 390'da 17, SE'de 32 px; EN 26/41 px). Hap yalnız puanın türünü yazar,
        // kimin puanı olduğunu renk söyler (sarı sen, kırmızı rakip); adlı biçim (baskiAd) yalnız ortadaki skor bandında kalır.
        static readonly string[] BASKI_TUR = { "", "Beraberlik", "Tie-break", "Altın puan", "Break puanı", "Set puanı", "Maç puanı" };
        string[] baskiAd;
        void BaskiDizgeleri()
        {
            baskiAd = new string[BASKI_TUR.Length * 3];
            for (int k = 0; k < BASKI_TUR.Length; k++) { string t = Dil.T(BASKI_TUR[k]); baskiAd[k * 3] = t; baskiAd[k * 3 + 1] = Dil.F("{0} · Sen", t); baskiAd[k * 3 + 2] = Dil.F("{0} · {1}", t, rakipAd); }
        }
        // kod = tür·3 + (0 ortak, 1 ben, 2 rakip); 0 = rozet yok.
        static int BaskiKod(Skor sk, int sv)
        {
            if (sk.MacBitti) return 0;
            int m = sk.MacNoktaMaske, se = sk.SetNoktaMaske, o = sk.OyunNoktaMaske, r = 1 - sv;
            if (m != 0) return 6 * 3 + Kim(m);
            if (se != 0) return 5 * 3 + Kim(se);
            if (!sk.TieBreakMi && (o & (1 << r)) != 0 && (o & (1 << sv)) == 0) return 4 * 3 + 1 + r;
            if (!sk.TieBreakMi && o == 3) return 3 * 3;   // 40-40 altın puan: oyunu ikisi de bu puanla alır
            if (sk.TieBreakMi) return 2 * 3;
            if (sk.PuanHam(0) >= 3 && sk.PuanHam(0) == sk.PuanHam(1)) return 1 * 3;
            return 0;
        }
        static int Kim(int maske) { return maske == 1 ? 1 : maske == 2 ? 2 : 0; }

        // Koç ipuçları (2026-12-13, yasin: "muhteşem vuruşu nasıl yapacağını bilebilmeli oyuncu"): her ipucu oyunda yeri gelince
        // (His tetikler: ilk Erken/Geç, rakibin ilk lobu, fileye çıkışı ...) yalnız bir kez, kalıcı bayrakla (PlayerPrefs ts_koc).
        // 2026-12-29: sonraki serviste görünür, bayrak görününce yazılır. Sırada iki ipucu varken false döner: koşul tekrar oluşunca
        // yeniden denenir. Dizgeler çağıranın sabitleri.
        const string K_KOC = "ts_koc"; static int kocBayrak = -1; readonly string[] kocBekleyen = new string[32];
        public bool Koc(int bit, string yazi)
        {
            if (kocBayrak < 0) kocBayrak = PlayerPrefs.GetInt(K_KOC, 0);
            if ((kocBayrak & (1 << bit)) != 0) return true;
            if (kocBekleyen[bit] != null) return true; if (!kuruldu || ipuclari.Sayi > 1 || !ipuclari.Ekle(yazi)) return false;
            kocBekleyen[bit] = yazi; return true;
        }
        public static void KocSifirla() { kocBayrak = 0; PlayerPrefs.SetInt(K_KOC, 0); PlayerPrefs.Save(); }
        const int OKUMA_UYAR = 3; const string OKUMA_YAZI = "Rakip oyununu okudu. Yönü ya da vuruşu değiştir."; int sonOkuma;
        // Menü açıkken HUD gizlenir (2026-12-10): belge kapatılmaz (kök yeniden kurulurdu), yalnız görünürlük.
        internal VisualElement Kok { get { return kuruldu ? kok : null; } }   // NefesGosterge.cs: oyuncunun yanındaki çubuk, öteki göstergelerin altında
        public void Goster(bool acik) { if (kok != null) kok.style.display = acik ? DisplayStyle.Flex : DisplayStyle.None; if (acik) DurGoster(true); }
        public void DurGoster(bool acik) { if (dur != null) dur.style.visibility = acik ? Visibility.Visible : Visibility.Hidden; }   // duraklat paneli açıkken düğme görünmez
        public void Vurgu() { vurguT = .25f; }

        // Maç sonu çekimi (2026-12-22, Game/SonCekim.cs): yayında kahraman planında ekran temizlenir. İlk kesmeyle birlikte skor
        // tablosu, duraklat, sağ haplar, alt yazı ve Güç YALIN_SURE'de söner; ortadaki "MAÇ" bandı süresini doldurup yerinde söner
        // (kayacağı tablo artık yok). Maç sonu paneli skoru yeniden gösterir. Sönükken duraklat düğmesi dokunuş almaz.
        public const float YALIN_SURE = .15f; float yalin; VisualElement sagSutK, altSarK, nedenSarK;
        public float Yalin { get { return yalin; } }
        void YalinIlerle(bool acik, float dt)
        {
            float y = acik ? Mathf.Min(1f, yalin + dt / YALIN_SURE) : 0f; if (y == yalin) return; yalin = y;
            tablo.style.opacity = dur.style.opacity = sagSutK.style.opacity = altSarK.style.opacity = nedenSarK.style.opacity = 1f - y;
        }

        // Skor bandı (2026-12-17, yasin: "sayı sonrası servise sahne geçişi ... çok sessiz oluyor sıkıcı olabilir"; seçim: "Seyirci ve skor bandı").
        // Yayındaki gibi: sayı biter bitmez yeni skor ekranın üst ortasında büyük çıkar (.12 sn), ~.8 sn kalır, sonra küçülerek sol üstteki
        // tabloya kayıp söner; varışta tablo bir kez parlar. BANT_SURE (1,1 sn) Match.SEVINC_SURE'den (1,2 sn) kısa: servis başlamadan biter,
        // Core zamanlamasına dokunmaz. Kimin sayısı yazıyla da söylenir (renk tek işaret değil). Dizgeler sayıda bir kez kurulur (karede değil).
        // tur: 0 sayı, 1 oyun, 2 set; aynı karede gelen büyük tür küçüğün yerine geçer. Maç sonu ve antrenmanda bant yok.
        public const float BANT_SURE = 1.1f, BANT_GIRIS = .12f, BANT_KAL = .8f, BANT_KUCUK = .32f;
        // Uzun ralli (2026-12-17, yasin: "10 vuruşu geçen rallilerde ... sayıyı alana ekstra ödül"; "ekranda üst üste binen göstergeler
        // olmasın"): ödül ayrı bir hap ya da açılır pencere değil, aynı skor bandının altına altın renkli tek satır. Yalnız benim
        // kazandığım uzun rallide görünür; Top o anda bakiyeye yazılır (Ilerleme.UzunRalliOdul), satır yalnız haber verir. Rakip kazanırsa yok.
        public static string UZUN_ODUL { get { return Dil.F("Uzun ralli · +{0} top", Ilerleme.TOP_UZUN_RALLI); } }
        Label bantOdul; public bool BantOdulAcik { get { return bantOdul != null && bantOdul.style.display == DisplayStyle.Flex && bantT >= 0f; } }
        // Önemli sayı (2026-12-17, yasin: "Break, set ve maç sayısında kısa ağır çekim ve yazı"): sahibi alınca (Match.SonKritikAlindi)
        // aynı bandın üstüne büyük bir başlık gelir (BREAK / SET / MAÇ) ve bant ağır çekim boyunca BANT_KRITIK_EK sn daha kalır
        // (gerçek süre 1,6 sn; sayı arası ~1,8 sn, servis başlamadan biter). Ayrı bir öğe değil, bandın içinde: üst üste binme yok.
        // Maçı bitiren maç sayısında da bant çıkar (eskiden maç sonunda bant yoktu). Kurtarılan önemli sayıda bant yazısı
        // "… puanı kurtarıldı" (sıradaki puan yine önemliyse onu söyler). Desteklenen dil yalnız Türkçe (oyunda çeviri yok).
        public const float BANT_KRITIK_EK = .5f;
        static readonly string[] KRITIK_AD = { "", "BREAK", "SET", "MAÇ" }, KURTAR_AD = { "", "Break puanı kurtarıldı", "Set puanı kurtarıldı", "Maç puanı kurtarıldı" };
        Label bantBaslik; float bantKal = BANT_KAL, bantSure = BANT_SURE;
        public bool BantKritik => bantT >= 0f && bantBaslik != null && bantBaslik.style.display == DisplayStyle.Flex;   // ekran turu için
        // Bant konumu (2026-12-17, yasin: "Evet, alta indir"; kural: "Ekranda üst üste binen göstergeler olmasın"): bant eskiden
        // UST_PT + 8 pt'den başlıyor, skor tablosunun altına ~16 pt, Ralli hapına birkaç pt biniyordu (ekran turu r107 ölçümü).
        // Artık bant gösterilirken üstü, skor tablosunun ve bandın genişliğinde kalan sağ sütun haplarının (servis, baskı, ralli)
        // altına BANT_ARALIK pt boşlukla iner. Bir gösterim içinde yalnız aşağı iner (hap kaybolunca yukarı zıplamaz);
        // köşeye kayış hedefi kayış başında ölçüldüğü için tabloya kayış aynı kalır.
        // 2026-12-29 (yasin: "Tek satır" seçeneği): bant geniş çekimde rakibi örtüyordu; artık filenin bu yanında, kendi servis karemin ortasında
        // durur. Oyuncum oradaysa onun en yakın boş yanına geçer. Maç sonunda yakın çekime kesilince eski
        // yerine çıkar (BANT_UST_PT: iki satırlık tablonun alt kenarı), yüz bandın altında kalır (SonCekim.Kafa).
        public const float BANT_ARALIK = 8f, BANT_UST_PT = 110f;
        VisualElement bantSar; float bantUst = -1f; bool bantOrta;
        internal Rect NedenAlan { get { return neden != null && GorunurOlc(neden) ? neden.worldBound : Rect.zero; } }   // ekran turu
        internal Rect TabloAlan { get { return tablo != null ? tablo.worldBound : Rect.zero; } }
        internal int BantNo { get; private set; }   // her bant açılışında artar
        public bool BantOrtada { get { return bantOrta; } }
        public float BantUstY => bantT >= 0f && bantSar != null && kok != null && bantUst >= 0f ? kok.worldBound.yMin + bantUst : -1f;
        void BantYerlestir()
        {
            if (bantSar == null || kok == null) return;
            bool orta = yalin <= 0f && KortOrtaY >= 0f; if (orta != bantOrta) { bantOrta = orta; bantUst = -1f; }
            float k0 = kok.worldBound.yMin, ust = orta ? tablo.worldBound.yMax : Mathf.Max(tablo.worldBound.yMax, k0 + Pt(BANT_UST_PT)), w = bant.layout.width, h = bant.layout.height, cx = kok.worldBound.center.x;
            if (w > 1f)
            {
                float x0 = cx - w * .5f, x1 = cx + w * .5f;
                VisualElement[] sag = { servisYazi, baskiYazi, ralliYazi };
                foreach (var e in sag)
                {
                    if (!GorunurOlc(e)) continue; var r = e.worldBound;
                    if (r.xMax > x0 && r.xMin < x1) ust = Mathf.Max(ust, r.yMax);
                }
            }
            float ara = Pt(BANT_ARALIK), y = ust + ara;
            if (orta)
            {
                if (bantUst >= 0f && bantBoy == h) { BantKac(k0 + bantUst, w, h, cx, y, k0); return; }   // yeri belli
                if (!(h > 1f)) { bantSar.style.top = KortOrtaY - k0; bantUst = -1f; return; }   // ilk kare: boyu daha ölçülmedi (bant bu karede saydam)
                // Aday yerler: ortası, oyuncunun üstü ve altı, rakibin hemen altı. İki oyuncuyu en az örten, eşitse ortaya en yakın olan seçilir.
                float alt = Mathf.Max(y, kok.worldBound.yMax - Pt(ALT_PT + 50f) - h), m = KortOrtaY - h * .5f, x = cx - w * .5f, pay = Pt(BANT_KACIS), en = float.MaxValue, sec = m; var yol = OyuncuYolu();
                for (int i = 0; i < 4; i++)
                {
                    float d = Mathf.Clamp(i == 0 ? m : i == 1 ? yol.yMin - pay - h : i == 2 ? yol.yMax + pay : sonRakip.yMax + ara, y, alt); if (i > 0 && (i < 3 ? yol : sonRakip).width <= 0f) continue;
                    var b = new Rect(x, d - pay, w, h + 2f * pay); float bedel = (KisiOrt(b, sonOyuncu) + KisiOrt(b, yol) + KisiOrt(b, sonRakip)) * 4f + Mathf.Abs(d - m) / Mathf.Max(1f, kok.layout.height); if (bedel < en - 1e-4f) { en = bedel; sec = d; }
                }
                m = sec;
                y = Mathf.Max(y, m); bantBoy = h; bantUst = y - k0; bantSar.style.top = bantUst; return;
            }
            y -= k0; if (y > bantUst + .5f) { bantUst = y; bantSar.style.top = y; }
        }
        // Yer seçildikten sonra oyuncu banda doğru koşarsa bant onun önünden yumuşakça çekilir (rakibe ve üstteki göstergelere kadar).
        // Oyuncu bir önceki yer seçiminden beri bandın altındaysa bant yukarı, üstündeyse aşağı gider; yön gösterim içinde değişmez.
        void BantKac(float ust, float w, float h, float cx, float enUst, float k0)
        {
            var o = sonOyuncu; float ara = Pt(BANT_ARALIK + 4f), x0 = cx - w * .5f, x1 = cx + w * .5f; if (o.width <= 0f || o.xMax < x0 || o.xMin > x1) return;
            float hedef = ust, once = oyHiz.y * .12f;   // koşunun birkaç kare sonrası: çekilme geride kalmaz
            if (bantYon == 0) bantYon = o.center.y > ust + h * .5f ? 1 : -1;
            if (bantYon > 0)
            {
                hedef = Mathf.Min(ust, o.yMin + Mathf.Min(0f, once) - ara - h); if (sonRakip.width > 0f && sonRakip.xMax > x0 && sonRakip.xMin < x1 && sonRakip.yMax < ust + h * .5f) enUst = Mathf.Max(enUst, sonRakip.yMax + ara);
                hedef = Mathf.Max(hedef, Mathf.Min(enUst, ust));
            }
            else hedef = Mathf.Min(Mathf.Max(ust, o.yMax + Mathf.Max(0f, once) + ara), Mathf.Max(ust, kok.worldBound.yMax - Pt(ALT_PT + 50f) - h));
            if (Mathf.Abs(hedef - ust) < .5f) return;
            bantUst = Mathf.Lerp(ust, hedef, bantT < BANT_GIRIS + .1f ? 1f : 1f - Mathf.Exp(-30f * Saat.Dt)) - k0;   // belirirken beklemeden, sonra yumuşak
            bantSar.style.top = bantUst;
        }
        int bantYon; float bantBoy; const float BANT_KACIS = 14f;   // oyuncu sayıdan sonra birkaç adım daha atar
        // Koşan oyuncu sayıdan sonra bir süre daha gider: şimdiki yeri ile KACIS_SURE sonraki yerini birlikte kaplayan kutu.
        Vector2 oyHiz; const float KACIS_SURE = .4f;
        Rect OyuncuYolu() { var o = sonOyuncu; if (o.width <= 0f) return o; var d = oyHiz * KACIS_SURE; return Rect.MinMaxRect(Mathf.Min(o.xMin, o.xMin + d.x), Mathf.Min(o.yMin, o.yMin + d.y), Mathf.Max(o.xMax, o.xMax + d.x), Mathf.Max(o.yMax, o.yMax + d.y)); }
        internal Rect sonRakip;   // rakibin ekrandaki yeri (NefesGosterge)
        // Dikdörtgen iki oyuncunun ne kadarını örtüyor (0 hiç, 1 birinin tamamı).
        internal float KisiOrtu(Rect r) { return KisiOrt(r, sonOyuncu) + KisiOrt(r, sonRakip); }
        static float KisiOrt(Rect b, Rect o) { if (o.width <= 0f || o.height <= 0f) return 0f; float w = Mathf.Min(b.xMax, o.xMax) - Mathf.Max(b.x, o.x), h = Mathf.Min(b.yMax, o.yMax) - Mathf.Max(b.y, o.y); return w > 0f && h > 0f ? w * h / (o.width * o.height) : 0f; }
        // Çizgi yazısı bandın altında (2026-12-18, yasin: "Yazıyı bandın altına indir"; ekran turu r116: tabloya inen bant His'in
        // ayrı belgedeki tür / çizgi etiketine 390x845'te 13, SE'de 65 px biniyordu). Bant açıkken bandın DURDUĞU yerin alt kenarı
        // (panel pikseli; giriş ölçeği ve köşeye kayış hesaba katılmaz, böylece etiket kayışta yukarı zıplamaz); kapalıyken −1.
        // His.EtiketYerlestir okur. cizgiEtiket: His kurunca verir, Cakisma ölçsün diye.
        public float BantAltY => bantT >= 0f && bantSar != null && kok != null && bantUst >= 0f ? kok.worldBound.yMin + bantUst + bant.layout.height : -1f;
        public VisualElement cizgiEtiket;
        VisualElement bant; Label bantSkor, bantYazi; float bantT = -1f; int bantTur = -1, bantKare = -1; bool bantVardi, bantDHazir; Vector2 bantD;
        public float BantT => bantT;   // ekran turu ve sınama için: < 0 kapalı
        // Üst üste binme ölçümü (2026-12-17, ekran turu; yasin kuralı: "Ekranda üst üste binen göstergeler olmasın"): görünen HUD
        // öğelerinin panel dikdörtgenleri ikişer karşılaştırılır; 1 pikselden büyük kesişim yazılır. Bant tabloya kayarken (bilerek
        // üstünden geçer) değil, ortada dururken ölçülmeli.
        public string Cakisma()
        {
            if (!kuruldu) return "kurulmadı";
            VisualElement[] e = { tablo, dur, servisYazi, baskiYazi, ralliYazi, neden, gucKutu, bant, degKart, cizgiEtiket };
            string[] ad = { "tablo", "duraklat", "servis", "baski", "ralli", "neden", "guc", "bant", "degisim", "etiket" };
            var sb = new System.Text.StringBuilder(); int n = 0;
            for (int i = 0; i < e.Length; i++)
                for (int j = i + 1; j < e.Length; j++)
                {
                    if (!GorunurOlc(e[i]) || !GorunurOlc(e[j])) continue;
                    Rect a = e[i].worldBound, b = e[j].worldBound;
                    float w = Mathf.Min(a.xMax, b.xMax) - Mathf.Max(a.xMin, b.xMin), h = Mathf.Min(a.yMax, b.yMax) - Mathf.Max(a.yMin, b.yMin);
                    if (w > 1f && h > 1f) { sb.Append(ad[i] + "×" + ad[j] + " " + w.ToString("0") + "x" + h.ToString("0") + " "); n++; }
                }
            var bb = bant.worldBound; string bo = GorunurOlc(bant) ? " bant " + bb.xMin.ToString("0") + "," + bb.yMin.ToString("0") + " " + bb.width.ToString("0") + "x" + bb.height.ToString("0") : " bant yok";
            if (GorunurOlc(cizgiEtiket)) { var eb = cizgiEtiket.worldBound; bo += " etiket " + eb.xMin.ToString("0") + "," + eb.yMin.ToString("0") + " " + eb.width.ToString("0") + "x" + eb.height.ToString("0"); }
            return (n == 0 ? "çakışma yok" : "ÇAKIŞMA " + sb) + bo;
        }
        static bool GorunurOlc(VisualElement e)
        {
            if (e == null || e.worldBound.width < 1f || e.worldBound.height < 1f) return false;
            for (var p = e; p != null; p = p.parent) if (p.resolvedStyle.display == DisplayStyle.None || p.resolvedStyle.opacity < .05f || p.resolvedStyle.visibility == Visibility.Hidden) return false;
            return true;
        }
        // Oyuncunun yanındaki nefes çubuğu (NefesGosterge.cs) için yer. UsttenIt: çubuk skor tablosuna ya da sağdaki haplara gelirse kaç piksel
        // aşağı inmeli. Orter: çizili bir göstergeyle buluşuyor mu.
        const float NEFES_ARA = 4f;
        internal float UsttenIt(Rect r)
        {
            float y = r.y, p = Pt(NEFES_ARA); if (!kuruldu) return 0f;
            for (int k = 0; k < 2; k++) { y = Altina(tablo, r, y, p); y = Altina(servisYazi, r, y, p); y = Altina(baskiYazi, r, y, p); y = Altina(ralliYazi, r, y, p); }
            return y - r.y;
        }
        static bool Bulusur(VisualElement e, Rect r, float p) { if (e == null || !GorunurOlc(e)) return false; var b = e.worldBound; return r.x < b.xMax + p && r.xMax > b.x - p && r.y < b.yMax + p && r.yMax > b.y - p; }
        static float Altina(VisualElement e, Rect r, float y, float p) { return Bulusur(e, new Rect(r.x, y, r.width, r.height), p - .5f) ? e.worldBound.yMax + p : y; }
        internal bool Orter(Rect r)
        { return kuruldu && (Bulusur(tablo, r, 0f) || Bulusur(dur, r, 0f) || Bulusur(servisYazi, r, 0f) || Bulusur(baskiYazi, r, 0f) || Bulusur(ralliYazi, r, 0f) || Bulusur(neden, r, 0f) || Bulusur(gucKutu, r, 0f) || Bulusur(bant, r, 0f) || Bulusur(degKart, r, 0f)); }
        // Alt kutu (Güç) oyuncumu örtmez (2026-12-24, ekran turu r269: 375 noktalık telefonda Yayın kamerasında uzun ralli anlarının %70'inde
        // oyuncunun önündeydi). Ortada durur; oyuncu altına gelince karşı köşede belirir, oyuncu çekilince ortaya döner. Kayarak değil sönüp
        // belirerek geçer: göz topta kalır. En 200 → 160 pt: iki köşeden biri her zaman boş kalsın (ölçümde %15 → %1).
        const float GUC_EN = 160f, GUC_KENAR = 12f, GUC_PAY = 6f, GUC_DONUS = 22f, GUC_GEC = .1f, GUC_BEKLE = .5f; int gucYer, gucHedef; float gucA = 1f, gucT;
        static bool Ortusur(Rect o, float x, Rect b, float p) { return o.x < x + b.width + p && o.xMax > x - p && o.yMax > b.y - p && o.y < b.yMax + p; }
        internal void GucKac(Rect oyuncu, bool acik, float dt)
        {
            if (!acik || sonOyuncu.width <= 0f || dt <= 0f || dt > .2f) oyHiz = Vector2.zero;
            else { float e = Pt(500f); var v = (oyuncu.center - sonOyuncu.center) / dt; oyHiz += (new Vector2(Mathf.Clamp(v.x, -e, e), Mathf.Clamp(v.y, -e, e)) - oyHiz) * .35f; }
            sonOyuncu = acik ? oyuncu : Rect.zero;
            if (!kuruldu || gucKutu == null) return; if (!acik) oyuncu = new Rect(-9999f, -9999f, 1f, 1f); var b = gucKutu.worldBound; if (b.height < 1f) return; float kw = kok.worldBound.width, yan = kw * .5f - Pt(GUC_EN * .5f + GUC_KENAR), ox = kok.worldBound.center.x, x0 = ox - b.width * .5f; gucT += dt;
            if (gucHedef == 0) { if (Ortusur(oyuncu, x0, b, Pt(GUC_PAY))) { gucHedef = oyuncu.center.x < ox ? 1 : -1; gucT = 0f; } }
            else if (Ortusur(oyuncu, x0 + gucHedef * yan, b, Pt(GUC_PAY)) && !Ortusur(oyuncu, x0 - gucHedef * yan, b, Pt(GUC_PAY))) { gucHedef = -gucHedef; gucT = 0f; }
            else if (gucT > GUC_BEKLE && !Ortusur(oyuncu, x0, b, Pt(GUC_DONUS))) { gucHedef = 0; gucT = 0f; }
            if (gucYer != gucHedef) { gucA = Mathf.MoveTowards(gucA, 0f, dt / GUC_GEC); if (gucA <= 0f) { gucYer = gucHedef; gucKutu.style.translate = new Translate(gucYer * yan, 0f); } gucKutu.style.opacity = gucA; }
            else if (gucA < 1f) { gucA = Mathf.MoveTowards(gucA, 1f, dt / GUC_GEC); gucKutu.style.opacity = gucA; }
        }
        // Ekran turu: Güç kutusundaki en uzun yazının eni ve kutunun iç eni (pt).
        public Vector2 GucYaziOlcu() { float p = Pt(1f); return new Vector2(gucYazi.MeasureTextSize(Dil.T("Süper hazır: sert vur"), 0f, VisualElement.MeasureMode.Undefined, 0f, VisualElement.MeasureMode.Undefined).x / p, gucYazi.resolvedStyle.width / p); }
        // Ekran turu (NefesTuru): çizili göstergelerin yeri, "ad:x,y,en,boy;" (panel pikseli).
        public string Yerler()
        {
            string s = ""; VisualElement[] el = { tablo, dur, servisYazi, baskiYazi, ralliYazi, neden, gucKutu, bant, degKart }; string[] ad = { "tablo", "dur", "servis", "baski", "ralli", "neden", "guc", "bant", "degisim" };
            for (int i = 0; i < el.Length; i++) if (GorunurOlc(el[i])) { var r = el[i].worldBound; s += ad[i] + ":" + (int)r.x + "," + (int)r.y + "," + (int)r.width + "," + (int)r.height + ";"; }
            return s;
        }
        public Rect BantAlan { get { return bant != null ? bant.worldBound : Rect.zero; } }   // ekran turu ölçer
        // Ekran turu (2026-12-17, "üst üste binen gösterge olmasın"): açık bant çizili göstergelerden hangisiyle kesişiyor (boş = yok).
        public string BantCakisma()
        {
            if (bant == null || bant.resolvedStyle.display == DisplayStyle.None) return "bant kapalı";
            return Kesisenler(bant.worldBound);
        }
        // Verilen ekran dikdörtgeniyle kesişen çizili göstergeler (boş = "yok"); başka belgedeki etiketler için de (aynı PanelSettings).
        public string Kesisenler(Rect b)
        {
            string s = "";
            VisualElement[] el = { tablo, dur, servisYazi, baskiYazi, ralliYazi, gucKutu }; string[] ad = { "tablo", "duraklat", "servis", "baskı", "ralli", "güç" };
            for (int i = 0; i < el.Length; i++)
            {
                var e = el[i]; if (e == null || e.resolvedStyle.display == DisplayStyle.None || e.resolvedStyle.opacity < .05f) continue;
                bool gizli = false; for (var p = e.parent; p != null; p = p.parent) if (p.resolvedStyle.display == DisplayStyle.None) { gizli = true; break; }
                if (!gizli && e.worldBound.Overlaps(b)) s += (s.Length > 0 ? ", " : "") + ad[i];
            }
            return s.Length > 0 ? s : "yok";
        }
        public void SkorBandi(Match M, int kazanan, int tur)
        {
            bool kr = M.SonKritikAlindi && M.SonKritik != Kritik.Yok && tur >= 1;   // alınan break oyun, set ve maç olayıyla gelir
            if (!kuruldu || M.Antrenman || (M.skor.MacBitti && !(kr && M.SonKritik == Kritik.Mac))) return;
            if (Time.frameCount == bantKare && tur <= bantTur) return; BantNo++;
            bantKare = Time.frameCount; bantTur = tur;
            var sk = M.skor; string kim = kazanan == 0 ? Dil.T("Sen") : rakipAd, a, b, yazi;
            if (tur == 2) { int son = sk.TamamlananSet - 1; a = S(son >= 0 ? sk.SetSkoru(0, son) : 0); b = S(son >= 0 ? sk.SetSkoru(1, son) : 0); yazi = Dil.F("Set · {0}", kim); }
            else if (tur == 1) { a = S(sk.SetOyunu(0)); b = S(sk.SetOyunu(1)); yazi = Dil.F("Oyun · {0}", kim); }
            else
            {
                if (sk.TieBreakMi) { a = S(sk.TieBreakPuan(0)); b = S(sk.TieBreakPuan(1)); } else { a = Puan(sk.EkranIndeksi(0)); b = Puan(sk.EkranIndeksi(1)); }
                int bk = BaskiKod(sk, M.Servisci); if (baskiAd == null) BaskiDizgeleri();
                yazi = bk > 0 && bk / 3 >= 4 ? baskiAd[bk] : Dil.F("Sayı · {0}", kim);   // sıradaki puan kritikse (break/set/maç) onu söyler
                if (!(bk > 0 && bk / 3 >= 4) && M.SonKritik != Kritik.Yok && !M.SonKritikAlindi) yazi = Dil.T(KURTAR_AD[(int)M.SonKritik]);
            }
            if (kr && M.SonKritik == Kritik.Mac) yazi = Dil.F("Maç · {0}", kim);
            bantBaslik.text = kr ? Dil.T(KRITIK_AD[(int)M.SonKritik]) : ""; bantBaslik.style.display = kr ? DisplayStyle.Flex : DisplayStyle.None;
            bantKal = kr ? BANT_KAL + BANT_KRITIK_EK : BANT_KAL; bantSure = kr ? BANT_SURE + BANT_KRITIK_EK : BANT_SURE;
            // Kazananın sayısı top sarısı; kaybedeninki beyaz.
            bantSkor.text = (kazanan == 0 ? "<color=#d9f03a>" + a + "</color>" : a) + "  –  " + (kazanan == 1 ? "<color=#d9f03a>" + b + "</color>" : b);
            bantYazi.text = yazi; bantT = 0f; bantVardi = bantDHazir = false;
            bantOdul.text = UZUN_ODUL;   // dil maç ortasında değişmez ama bant her açılışta güncel dili yazar
            bantOdul.style.display = kazanan == 0 && M.UzunRalli && M.uzunRalliKazanilan[0] <= Ilerleme.UZUN_RALLI_ODUL_MAX ? DisplayStyle.Flex : DisplayStyle.None;   // sayı Ara'da, ralli sayacı henüz sıfırlanmadı; tavanı aşan sayıda satır yok
            bantUst = -1f; bantBoy = -1f; bantYon = 0; BantYerlestir();
            bant.style.display = DisplayStyle.Flex; bant.style.opacity = 0f; bant.style.translate = new Translate(0f, 0f); bant.style.scale = new Scale(Vector3.one * (His.hareketAzalt ? 1f : .7f));
        }
        // Yeni maç kurulunca (2026-12-28, ekran turu r360: iPad'de önceki maçın bandı yeni maçın skor tablosuna biniyordu) band beklemeden kapanır.
        public void BantKapat() { bantT = -1f; if (bant != null) bant.style.display = DisplayStyle.None; }
        void BantIlerle(float dt, bool bitti)
        {
            if (bantT < 0f) return;
            bantT += dt;
            if (bitti || bantT >= bantSure) { bantT = -1f; bant.style.display = DisplayStyle.None; return; }
            bool az = His.hareketAzalt; float u = bantT;
            if (u < bantKal) BantYerlestir();   // ortada dururken: tablo ve sağ haplar altında (kayışta sabit)
            if (u < BANT_GIRIS) { float k = u / BANT_GIRIS; bant.style.opacity = k; if (!az) bant.style.scale = new Scale(Vector3.one * (.7f + .3f * (1f - (1f - k) * (1f - k)) + .06f * Mathf.Sin(k * Mathf.PI))); return; }
            if (u < bantKal) { bant.style.opacity = 1f; if (!az) bant.style.scale = new Scale(Vector3.one); return; }
            // Köşeye kayış: bandın merkezinden tablonun merkezine (ikisi de çizilmiş; worldBound panel pikseli).
            float q = Mathf.Clamp01((u - bantKal) / (bantSure - bantKal)), e = q * q * (3f - 2f * q);
            bant.style.opacity = 1f - e * e;
            if (!az && yalin <= 0f)
            {
                // Hedef kayışın ilk karesinde bir kez ölçülür: o an bant dönüşümsüz (öteleme 0, ölçek 1); worldBound dönüşümü içerir.
                if (!bantDHazir) { bantDHazir = true; bantD = tablo.worldBound.center - bant.worldBound.center; }
                bant.style.translate = new Translate(bantD.x * e, bantD.y * e);
                bant.style.scale = new Scale(Vector3.one * Mathf.Lerp(1f, BANT_KUCUK, e));
            }
            if (!bantVardi && e > .85f) { bantVardi = true; vurguT = .25f; }   // tabloya vardı: tablo bir kez parlar
        }

        // Taraf değişimi kartı (2026-12-17, yasin: "gerçek tenisteki gibi tek oyunlardan sonra taraf değiştirmede kısa bir ara:
        // skor özeti ve rakibin zaafına dair tek satırlık koç ipucu"). Match.DegisimGoster süresince (sevinç ve skor bandı bittikten
        // sonra, DEGISIM_SURE) ekranın ortasında, üst kadraj bandı (UST_PT) ile alt bant (ALT_PT) arasında tek kart: başlık, oyun
        // skoru, set skoru (bitmiş set varsa), maçta kazanılan sayılar, "Koç:" satırı (Match.KocIpucu: maçın verisinden rakibin
        // zaafı; veri azsa rakibin tarzı). Kart açıkken alt yazı (sayı nedeni, duyurular, Koc ipuçları) gösterilmez: aynı anda
        // iki metin kutusu olmasın. Tablo, duraklat, sağ haplar ve Güç yerinde kalır; kart onlarla çakışmaz (ekran turu ölçer:
        // CakismaRaporu). Karta dokunmak arayı geçer (GameRoot → Match.OnTouchDown). Dizgeler arada bir kez kurulur.
        VisualElement degKart; Label degBaslik, degSkor, degSet, degSayi, degKoc, degGec; bool degAcik; float degT; int degNo = -1; Match degMac;
        public bool DegisimAcik => degAcik;
        void DegisimKur()
        {
            var sar = new VisualElement(); sar.pickingMode = PickingMode.Ignore; sar.style.position = Position.Absolute; sar.style.left = 0f; sar.style.right = 0f;
            sar.style.top = Pt(UST_PT); sar.style.bottom = Pt(ALT_PT); sar.style.justifyContent = Justify.Center; sar.style.alignItems = Align.Center;
            degKart = new VisualElement(); degKart.pickingMode = PickingMode.Ignore; degKart.style.alignItems = Align.Center; degKart.style.backgroundColor = new Color(.06f, .08f, .11f, .85f);
            Kose(degKart, Pt(14)); Dolgu(degKart, Pt(14), Pt(20)); degKart.style.maxWidth = Pt(320); degKart.style.marginLeft = degKart.style.marginRight = Pt(16);
            degKart.style.borderTopWidth = Pt(3); degKart.style.borderTopColor = Kit.Hex("#d9f03a");
            degBaslik = Yazi(17, FontStyle.Bold); degBaslik.style.color = Kit.Hex("#d9f03a"); degBaslik.text = Dil.T("Taraf değişimi"); degKart.Add(degBaslik);
            degSkor = Yazi(28, FontStyle.Bold); degSkor.style.unityTextAlign = TextAnchor.MiddleCenter; degSkor.style.marginTop = Pt(4); degKart.Add(degSkor);
            degSet = Yazi(17); degSet.style.unityTextAlign = TextAnchor.MiddleCenter; degKart.Add(degSet);
            degSayi = Yazi(17); degSayi.style.unityTextAlign = TextAnchor.MiddleCenter; degSayi.style.color = new Color(1f, 1f, 1f, .8f); degKart.Add(degSayi);
            degKoc = Yazi(17); degKoc.enableRichText = true; degKoc.style.whiteSpace = WhiteSpace.Normal; degKoc.style.unityTextAlign = TextAnchor.MiddleCenter; degKoc.style.marginTop = Pt(10); degKart.Add(degKoc);
            degGec = Yazi(17); degGec.text = Dil.T("Devam için dokun"); degGec.style.color = new Color(1f, 1f, 1f, .6f); degGec.style.marginTop = Pt(10); degKart.Add(degGec);
            degKart.style.display = DisplayStyle.None; sar.Add(degKart); kok.Add(sar);
        }
        void DegisimIlerle(Match M, float dt)
        {
            bool ac = M.DegisimGoster && M.faz != Faz.Bitti;
            if (ac && !degAcik)
            {
                degAcik = true; degT = 0f;
                if (M.DegisimSayisi != degNo || !ReferenceEquals(M, degMac))
                {   // dizgeler değişim başına bir kez (yeni maçta sayaç yine 1'den başlar: maç da anahtarda; ekran turu r105)
                    degNo = M.DegisimSayisi; degMac = M; var sk = M.skor;
                    degSkor.text = Dil.F("Sen {0}  –  {1} {2}", sk.SetOyunu(0), sk.SetOyunu(1), rakipAd);
                    int n = sk.TamamlananSet, a = 0, b = 0; for (int i = 0; i < n; i++) { if (sk.SetSkoru(0, i) > sk.SetSkoru(1, i)) a++; else b++; }
                    degSet.text = n > 0 ? Dil.F("Setler {0} – {1}", a, b) : ""; degSet.style.display = n > 0 ? DisplayStyle.Flex : DisplayStyle.None;
                    degSayi.text = Dil.F("Kazanılan sayı {0} – {1}", M.kazanan[0], M.kazanan[1]);
                    degKoc.text = "<b><color=#d9f03a>" + Dil.T("Koç:") + "</color></b> " + Dil.T(M.KocIpucu);
                }
                degKart.style.display = DisplayStyle.Flex; degKart.style.opacity = 0f; degGec.style.visibility = Visibility.Hidden;
                if (bantT >= 0f) { bantT = -1f; bant.style.display = DisplayStyle.None; }   // bant zaten bitmiş olmalı (BANT_SURE < SEVINC_SURE); yine de üst üste binmesin
            }
            else if (!ac && degAcik) { degAcik = false; degKart.style.display = DisplayStyle.None; }
            if (!degAcik) return;
            degT += dt; degKart.style.opacity = Mathf.Clamp01(degT / .2f);
            if (degT >= Match.DEGISIM_GEC_MIN) degGec.style.visibility = Visibility.Visible;
        }

        // Çakışma ölçümü (2026-12-17, yasin: "ekranda üst üste binen göstergeler olmasın"): görünen HUD öğelerinin ekran
        // dikdörtgenleri çift çift kesişiyor mu. Ekran turu her karede rapor.txt'ye yazar. Dönüş "yok" ya da çakışan çiftler.
        public string CakismaRaporu()
        {
            if (!kuruldu) return "kurulmadı";
            var adlar = new[] { "tablo", "duraklat", "2. servis", "baskı", "ralli", "alt yazı", "güç", "skor bandı", "değişim kartı" };
            var el = new VisualElement[] { tablo, dur, servisYazi, baskiYazi, ralliYazi, neden, gucKutu, bant, degKart };
            var sb = new System.Text.StringBuilder(); int n = 0;
            for (int i = 0; i < el.Length; i++)
            {
                if (!Gorunur(el[i])) continue; Rect a = el[i].worldBound;
                for (int j = i + 1; j < el.Length; j++)
                {
                    if (!Gorunur(el[j])) continue; Rect b = el[j].worldBound;
                    if (a.Overlaps(b)) { if (n++ > 0) sb.Append(", "); sb.Append(adlar[i]).Append(" × ").Append(adlar[j]); }
                }
            }
            var g = new System.Text.StringBuilder();
            for (int i = 0; i < el.Length; i++) if (Gorunur(el[i])) { var r = el[i].worldBound; g.Append(g.Length > 0 ? "; " : "").Append(adlar[i]).Append(' ').Append(Mathf.RoundToInt(r.xMin)).Append(',').Append(Mathf.RoundToInt(r.yMin)).Append(' ').Append(Mathf.RoundToInt(r.width)).Append('x').Append(Mathf.RoundToInt(r.height)); }
            return (n == 0 ? "çakışma yok" : "ÇAKIŞMA: " + sb) + " | " + g;
        }
        static bool Gorunur(VisualElement e)
        {
            for (var p = e; p != null; p = p.parent) if (p.resolvedStyle.display == DisplayStyle.None || p.resolvedStyle.visibility == Visibility.Hidden) return false;
            return e.resolvedStyle.opacity > .01f && e.worldBound.width > 0f && e.worldBound.height > 0f;
        }

        public void Sync(Match M)
        {
            if (!kuruldu) { if (doc != null && doc.rootVisualElement != null) Iskelet(); if (!kuruldu) return; }
            GuvenliAlan(); if (dilSurum != Dil.Surum) DilUygula(); AdSigdir();
            var sk = M.skor; bool bitti = M.faz == Faz.Bitti, tb = sk.TieBreakMi;
            int son = sk.TamamlananSet - 1;
            int g0 = sk.MacBitti && son >= 0 ? sk.SetSkoru(0, son) : sk.SetOyunu(0), g1 = sk.MacBitti && son >= 0 ? sk.SetSkoru(1, son) : sk.SetOyunu(1);
            int p0 = tb ? 100 + sk.TieBreakPuan(0) : sk.EkranIndeksi(0), p1 = tb ? 100 + sk.TieBreakPuan(1) : sk.EkranIndeksi(1);
            int sv = M.Servisci, durum = (bitti ? 1 : 0) | (M.IkinciServis ? 2 : 0) | (sk.MacBitti ? 4 : 0);
            if (g0 != cG0 || g1 != cG1 || p0 != cP0 || p1 != cP1 || sv != cSv || durum != cDurum)
            {
                cG0 = g0; cG1 = g1; cP0 = p0; cP1 = p1; cSv = sv; cDurum = durum;
                oyun[0].text = S(g0); oyun[1].text = S(g1);
                puan[0].text = sk.MacBitti ? "" : tb ? S(p0 - 100) : Puan(p0); puan[1].text = sk.MacBitti ? "" : tb ? S(p1 - 100) : Puan(p1);
                for (int t = 0; t < 2; t++) nokta[t].style.visibility = !sk.MacBitti && sv == t ? Visibility.Visible : Visibility.Hidden;
                // Yalnız ikinci serviste görünür (ilk servis normal durum; servisçiyi top noktası söyler).
                servisYazi.text = sk.MacBitti || !M.IkinciServis ? "" : Dil.T("2. servis");
                servisYazi.style.display = sk.MacBitti || !M.IkinciServis ? DisplayStyle.None : DisplayStyle.Flex;
                bitis.style.display = bitti ? DisplayStyle.Flex : DisplayStyle.None;
                if (bitti) { bool kazandim = sk.MacKazanan == 0; bitisBaslik.text = Dil.T(kazandim ? "Maçı kazandın" : "Maçı kaybettin"); bitisSkor.text = S(g0) + " – " + S(g1); }
            }
            int bk = bitti ? 0 : BaskiKod(sk, sv);
            if (bk != cBaski)
            {
                cBaski = bk; if (baskiAd == null) BaskiDizgeleri();
                baskiYazi.style.display = bk > 0 ? DisplayStyle.Flex : DisplayStyle.None;
                if (bk > 0) { baskiYazi.text = Dil.T(BASKI_TUR[bk / 3]); int kim = bk % 3; baskiYazi.style.color = kim == 1 ? Kit.Hex("#d9f03a") : kim == 2 ? Kit.Hex("#ff9a8a") : Color.white; }
            }
            int gc = M.GucHazir ? 100 : (int)(M.guc01 * 50f);
            if (gc != cGuc)
            {
                cGuc = gc; bool hazir = gc == 100; gucDolu.style.width = Length.Percent(hazir ? 100f : gc * 2f);
                gucDolu.style.backgroundColor = hazir ? Kit.Hex("#E2703A") : Kit.Hex("#d9f03a"); gucYazi.text = Dil.T(hazir ? "Süper hazır: sert vur" : "Güç");
            }
            int rl = (M.faz == Faz.Ralli || M.faz == Faz.Ara) && M.ralli >= RALLI_ESIK && !bitti && !M.Makineli ? M.ralli : 0;   // makinede ralli yok (her top ayrı)
            if (rl != cRalli)
            {
                cRalli = rl; ralliYazi.style.display = rl > 0 ? DisplayStyle.Flex : DisplayStyle.None;
                if (rl > 0) { ralliYazi.text = RALLI_AD[rl > 99 ? 99 : rl]; bool uzun = rl >= RALLI_UZUN; ralliYazi.style.color = uzun ? Kit.Hex("#d9f03a") : Color.white; ralliYazi.style.fontSize = Pt(uzun ? 22 : 17); }
            }
            bool antAcik = M.Antrenman;
            if (antAcik != cAntAcik)
            {
                cAntAcik = antAcik; tablo.style.display = antAcik ? DisplayStyle.None : DisplayStyle.Flex; antKutu.style.display = antAcik ? DisplayStyle.Flex : DisplayStyle.None;
                antBaslik.text = Dil.T(antAd); cAnt = -1;
            }
            if (antAcik)
            {
                var a = M.ant; int imza = a.top * 7919 + a.iceri * 131 + a.dogru * 17 + a.puan * 3 + a.setNo * 104729 + a.setTop * 1009 + a.ralli * 37 + a.enUzun * 7 + antRekor * 13;
                if (imza != cAnt)
                {
                    cAnt = imza;
                    if (M.AntMod == AntKip.Drill) antSatir.text = Dil.F("Set {0} · Top {1}/{2} · Puan {3}", a.setNo + 1, a.setTop, Match.DRILL_TOP, a.setPuan) + (antRekor >= 0 ? "\n" + Dil.F("Rekor {0}", antRekor) : "");
                    else if (M.AntMod == AntKip.Serbest) antSatir.text = Dil.F("Ralli {0} · En uzun {1}", a.ralli, a.enUzun);
                    else antSatir.text = Dil.F("İçeride {0} / {1}", a.iceri, a.top) + (M.Karisik ? "" : "\n" + Dil.F("Doğru vuruş {0}", a.dogru));
                }
                // Aynı sonuç yazısı art arda gelebilir ("İçeride"): sonuç sayacı değişince de gösterilir.
                if (a.sonucNo != cAntSonuc) { cAntSonuc = a.sonucNo; if (!string.IsNullOrEmpty(M.sonNeden)) { cNeden = M.sonNeden; NedenBoy(false); NedenYer(false); neden.text = Dil.T(cNeden); nedenT = 1.2f; } }
            }
            // Sayı nedeni ~1,2 sn (Core sonNeden değişince; aynı neden art arda gelirse Vurgu tetikler).
            if (!ReferenceEquals(M.sonNeden, cNeden) || (vurguT > 0f && nedenT <= 0f && !string.IsNullOrEmpty(M.sonNeden) && M.faz == Faz.Ara))
            { cNeden = M.sonNeden; if (!string.IsNullOrEmpty(cNeden)) { NedenBoy(false); NedenYer(M.faz == Faz.Servis); neden.text = Dil.T(cNeden); nedenT = 1.2f; } }   // servis beklenirken ("Top tepedeyken kaydır") ipucunun yerinde
            // Okuma uyarısı (2026-12-13, Match okuma): rakip aynı vuruşu aynı yere üçüncü kez okuyunca oyuncu nedenini görsün;
            // yoksa rakip "birden hatasız" olur ve kural gizli kalır. Sabit dizge, eşik geçişinde bir kez.
            int ok = M.Okuma; if (ok == OKUMA_UYAR && sonOkuma < OKUMA_UYAR) ipuclari.Ekle(OKUMA_YAZI); sonOkuma = ok;
            float dt = Saat.Dt;
            YalinIlerle(SonCekim.Plan(M) != SonPlan.Genel, dt);
            BantIlerle(dt, bitti || M.Antrenman);
            DegisimIlerle(M, dt);
            if (canliYazi != null || cCanli != null)
            {
                if (canliYazi != cCanli) { cCanli = canliYazi; if (cCanli != null) { NedenBoy(true); NedenYer(false); neden.text = Dil.T(cCanli); nedenT = 0f; neden.style.display = bitti ? DisplayStyle.None : DisplayStyle.Flex; } else if (nedenT <= 0f) neden.style.display = DisplayStyle.None; }
                else if (nedenT > 0f) { nedenT = 0f; NedenBoy(true); NedenYer(false); neden.text = Dil.T(cCanli); }   // bu arada yazılan sayı nedeni satırı geri alır
            }
            if (nedenOrta && nedenT > 0f && M.faz == Faz.Ralli) nedenT = dt * .5f;   // kısa yazı da top oyuna girince ortada kalmaz
            if (nedenT > 0f) { nedenT -= dt; neden.style.display = nedenT > 0f && !bitti && !degAcik ? DisplayStyle.Flex : DisplayStyle.None; }
            IpucuIlerle(M, dt, bitti);
            if (vurguT > 0f)
            {   // HUD vurgusu: skor tablosu kısa süre büyür (hareketAzalt'ta yalnız zemin aydınlanır)
                vurguT = Mathf.Max(0f, vurguT - dt); float u = vurguT / .25f;
                if (!His.hareketAzalt) tablo.style.scale = new Scale(Vector3.one * (1f + .06f * u));
                tablo.style.backgroundColor = Color.Lerp(Zemin, new Color(.16f, .2f, .26f, .85f), u);
            }
        }
    }
}
