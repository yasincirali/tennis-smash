// Kayıp kartı (2026-12-31, Core/KayipSoz.cs): maç sonu panelinde MAĞLUBİYET ve elenme yazısının altında, ödül tablosunun üstünde en çok
// üç kısa satır: neden kaybettin, tek çare, en yakın gerçek hedef. Kazanınca hiç çizilmez. Dokunulmaz, düğme yok: ana eylem "BİR MAÇ
// DAHA" altta sabit kalır; ayrıntı isteyen istatistik satırına dokunur.
// Çok kısa ekranda (iPhone SE, 320×568) hedef satırı ödül tablosunun altına iner: Toplam satırı kaydırmadan görünsün (ekran turu r400).
using TennisSmash.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace TennisSmash.Game
{
    public partial class Menu
    {
        void KayipKarti(VisualElement kt)
        {
            int n, i = KayipSoz.Sec(istat, out n);
            string ipucu = root.Mac != null && root.Mac.stil != null ? root.Mac.stil.ipucu : "";
            string neden = i >= 0 ? Dil.F(KayipSoz.NEDEN[i], n) : "", care = i >= 0 ? Dil.T(KayipSoz.CARE[i]) : string.IsNullOrEmpty(ipucu) ? "" : Dil.T(ipucu);
            string hedef = cokKisa ? "" : KayipHedef();
            if (neden.Length == 0 && care.Length == 0 && hedef.Length == 0) return;
            var k = KartKutu(16); k.name = "kayip_kart"; Dolgu(k, 12, 16); k.style.marginTop = Pt(12); bool ilk = true;
            if (neden.Length > 0) { KayipSatir(k, "simge_istatistik", neden, Y_GOVDE, KREM, true, ilk); ilk = false; }
            if (care.Length > 0) { KayipSatir(k, "simge_raket", care, Y_GOVDE, KREM, false, ilk); ilk = false; }
            if (hedef.Length > 0) KayipSatir(k, "simge_yildiz", hedef, Y_YARDIM, ALTIN_P, true, ilk);
            kt.Add(k);
        }
        string KayipHedef()
        {
            // İlk adımlar sürerken sıradaki adım zaten kendi satırında (MenuGorev.OdulGorevSatiri): ikinci hedef yazılmaz.
            string hedef = ""; var h = Kayit.A.Bitti ? KayipSoz.Hedef(Kayit.G, Kayit.I) : new KayipSoz.Yakin();
            if (h.tur == KayipSoz.HedefTur.Gorev) hedef = Dil.F("Hedefe yakınsın: {0} · {1}/{2}", Dil.F(Gorev.T[h.sira].kalip, h.hedef), Bin(h.var_), Bin(h.hedef));
            else if (h.tur == KayipSoz.HedefTur.Yetenek) hedef = Dil.F("Hedefe yakınsın: {0} {1}. kademeye {2} top kaldı", Dil.T(YET_AD[h.sira]), Kayit.I.kademe[h.sira] + 1, Bin(h.Kalan));
            return hedef;
        }
        void KayipHedefKarti(VisualElement kt)
        {
            string hedef = cokKisa ? KayipHedef() : ""; if (hedef.Length == 0) return;
            var k = KartKutu(16); k.name = "kayip_hedef"; Dolgu(k, 12, 16); k.style.marginTop = Pt(12); KayipSatir(k, "simge_yildiz", hedef, Y_YARDIM, ALTIN_P, true, true); kt.Add(k);
        }
        static void KayipSatir(VisualElement k, string simge, string metin, float pt, Color renk, bool kalin, bool ilk)
        {
            var s = Kutu(true); s.style.alignItems = Align.FlexStart; if (!ilk) s.style.marginTop = Pt(8);
            var sm = Simge(simge, 18, ALTIN_P); sm.style.marginRight = Pt(8); sm.style.flexShrink = 0; s.Add(sm);
            var l = Yazi(metin, pt, renk, kalin); l.style.whiteSpace = WhiteSpace.Normal; l.style.flexGrow = 1; l.style.flexShrink = 1; l.style.flexBasis = 0; s.Add(l); k.Add(s);
        }
    }
}
