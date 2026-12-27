// Maç sonu istatistiği (2026-12-20, yol haritası madde 14; veri Core/MacIstat.cs): ilk servis yüzdesi, vuruş dağılımı ve hata
// nedenleri. Yerleşim sade kalsın diye iki parça (yasin kuralı: ekranda üst üste binen gösterge yok; maç sonu paneli zaten ödül,
// görev satırı, seviye çubuğu, klip ve iki düğme taşıyor):
//  • Maç sonu panelinde ödül tablosunun altında tek satır (görev satırıyla aynı biçim, daha sakin renk): "Maç istatistiği" ve
//    altında kısa özet (ilk servis yüzdesi, hata sayısı). Dokununca ayrı panel açılır. Birincil "BİR MAÇ DAHA" tek ana eylem kalır.
//  • İstatistik paneli maçın üstünde açılır (Katman, kamera maçta kalır): Servis ve sayılar (SEN / RAKİP), Vuruşların (forehand,
//    backhand, vole, smaç; pay çubuğu, kazanan ve hata), Hataların (file, aut, çift hata; en sık üç neden). Altında "Maç sonuna
//    dön": maç sonu paneli geri gelir, seviye çubuğu yeniden dolmaz (OdulDon).
//  • Süreli bir şey, reklam ya da ödül yok; yalnız bilgi. Metinlerin hepsi Dil.cs'te İngilizceyle.
// Yeni yazı ve düğme Menu.cs'in ölçek adlarını kullanır (Y_*, D_*).
using TennisSmash.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace TennisSmash.Game
{
    public partial class Menu
    {
        public MacIstat istat;   // null: satır ve panel yok. GameRoot maç bitince yazar (MacIstat.Al), ekran turu örnek verir.

        static readonly string[] DARBE_SIMGE = { "simge_forehand", "simge_backhand", "simge_file", "simge_raket" };
        static string Yuz(int y) { return y < 0 ? "–" : Dil.En ? y + "%" : "%" + y; }

        // Maç sonu paneli satırı: dokununca istatistik paneli.
        void OdulIstatSatiri(VisualElement kt)
        {
            if (istat == null) return;
            var s = Kutu(true); s.name = "istat_satir"; s.style.marginTop = Pt(12); s.style.minHeight = Pt(44); s.style.backgroundColor = KART; Kose(s, 12); Dolgu(s, 8, 12); Cerceve(s, 1.5f, CERCEVE);
            var sm = Simge("simge_istatistik", 20, ALTIN_P); sm.style.marginRight = Pt(8); s.Add(sm);
            var sut = Kutu(); sut.style.flexGrow = 1; sut.style.flexShrink = 1; sut.style.flexBasis = 0;
            sut.Add(Yazi("Maç istatistiği", Y_YARDIM, KREM, true));
            var oz = Yazi(Dil.F("{0} {1} · {2}", Dil.T("İlk servis"), Yuz(istat.IlkYuzde(0)), Dil.F("{0} hata", istat.HataToplam)), Y_DIP, SOLUK); oz.style.marginTop = Pt(4); sut.Add(oz);
            s.Add(sut);
            var ok = Simge("simge_ileri", 14, ALTIN_P); ok.style.marginLeft = Pt(8); s.Add(ok);
            Dokunur(s, () => Ac(Ekran.Istatistik));
            kt.Add(s);
        }

        void IstatKur()
        {
            kok.style.backgroundColor = new Color(KOYU.r, KOYU.g, KOYU.b, .82f);
            var sv = OrtaKaydir(kok);
            var kt = Kutu(); kt.style.marginLeft = kt.style.marginRight = Pt(16); kt.style.paddingTop = kt.style.paddingBottom = Pt(12); govde = kt; sv.Add(kt);
            kt.Add(SayfaBasi("simge_istatistik", "Maç istatistiği", OdulDon));   // 2026-12-26: maç sonundan açılan sayfa, Geri sol üstte (alttaki "Maç sonuna dön" kalktı)
            if (odulSkor.Length > 0) { var sk = Yazi(odulSkor, Y_GOVDE, SOLUK, true); sk.style.unityTextAlign = TextAnchor.MiddleCenter; sk.style.marginTop = Pt(4); kt.Add(sk); }
            var m = istat ?? new MacIstat();

            // 1) Servis ve sayılar: iki sütun.
            var k1 = KartKutu(16); Dolgu(k1, 12, 12); k1.style.marginTop = Pt(12);
            k1.Add(Baslik("Servis ve sayılar", Y_BASLIK3, KREM));
            IstatSatir(k1, "", "Sen", "Rakip", true);
            IstatSatir(k1, "İlk servis", Yuz(m.IlkYuzde(0)), Yuz(m.IlkYuzde(1)));
            IstatSatir(k1, "Ace", m.ace[0].ToString(), m.ace[1].ToString());
            IstatSatir(k1, "Çift hata", m.ciftHata[0].ToString(), m.ciftHata[1].ToString());
            IstatSatir(k1, "Kazanan vuruş", m.kazanan[0].ToString(), m.kazanan[1].ToString());
            IstatSatir(k1, "Ralli hatası", m.hata[0].ToString(), m.hata[1].ToString());
            IstatSatir(k1, "Kazanılan sayı", m.sayi[0].ToString(), m.sayi[1].ToString());
            if (m.enUzunRalli > 0) { var r = Yazi(Dil.F("En uzun ralli: {0} vuruş", m.enUzunRalli), Y_DIP, SOLUK); r.style.marginTop = Pt(8); k1.Add(r); }
            kt.Add(k1);

            // 2) Vuruşların: tür başına pay çubuğu ve sayı; altında kazanan / hata.
            var k2 = KartKutu(16); Dolgu(k2, 12, 12); k2.style.marginTop = Pt(12);
            k2.Add(Baslik("Vuruşların", Y_BASLIK3, KREM));
            int top = m.VurusToplam;
            if (top == 0) { var y = Yazi("Bu maçta ralli vuruşun yok.", Y_YARDIM, SOLUK); y.style.marginTop = Pt(8); k2.Add(y); }
            else for (int d = 0; d < Match.DARBE_N; d++) DarbeSatir(k2, d, m.darbe[d], top, m.darbeKazanan[d], m.darbeHata[d]);
            kt.Add(k2);

            // 3) Hataların: tür kutuları ve en sık nedenler (maçta gördüğün etiketler).
            var k3 = KartKutu(16); Dolgu(k3, 12, 12); k3.style.marginTop = Pt(12);
            k3.Add(Baslik("Hataların", Y_BASLIK3, KREM));
            if (m.HataToplam == 0) { var y = Yazi("Hiç hata yapmadın.", Y_YARDIM, SOLUK); y.style.marginTop = Pt(8); k3.Add(y); }
            else
            {
                var tr = Kutu(true); tr.style.marginTop = Pt(8); tr.style.alignItems = Align.Stretch;
                HataKutu(tr, "File", m.hataFile, false); HataKutu(tr, "Aut", m.hataAut, false); HataKutu(tr, "Çift hata", m.ciftHata[0], true);
                k3.Add(tr);
                var en = m.EnSikNeden(3);
                if (en.Length == 0) { var y = Yazi("Hatalarında belirgin bir neden yok.", Y_YARDIM, SOLUK); y.style.marginTop = Pt(8); k3.Add(y); }
                else
                {
                    var nb = Yazi("Nedenleri", Y_DIP, SOLUK, true); nb.style.marginTop = Pt(12); k3.Add(nb);
                    var cr = Kutu(true); cr.style.flexWrap = Wrap.Wrap; cr.style.marginTop = Pt(4);
                    for (int i = 0; i < en.Length; i++) { var c = Cip(Dil.F("{0} × {1}", Dil.T(MacIstat.NEDEN_AD[en[i]]), m.neden[en[i]]), KOYU, KREM, null); c.style.marginRight = Pt(8); c.style.marginTop = Pt(4); cr.Add(c); }
                    k3.Add(cr);
                }
            }
            kt.Add(k3);

        }

        void IstatSatir(VisualElement k, string ad, string sen, string rakip, bool ust = false)
        {
            var s = Kutu(true); s.style.marginTop = Pt(ust ? 4 : 8);
            var l = Yazi(ad, Y_YARDIM, KREM); l.style.flexGrow = 1; l.style.flexShrink = 1; l.style.flexBasis = 0; s.Add(l);
            if (buyuk) { s.style.flexWrap = Wrap.Wrap; s.style.justifyContent = Justify.FlexEnd; l.style.flexBasis = StyleKeyword.Auto; l.style.width = Length.Percent(100); l.style.flexShrink = 0; if (ust) l.style.display = DisplayStyle.None; }   // büyük yazı: ad üstte, sayılar altında
            var a = ust ? Yazi(sen, Y_DIP, SOLUK, true) : Yazi(sen, Y_GOVDE, KREM, true);
            var b = ust ? Yazi(rakip, Y_DIP, SOLUK, true) : Yazi(rakip, Y_GOVDE, SOLUK);
            foreach (var e in new[] { a, b }) { e.style.width = Pt(64 * Mathf.Min(yaziK, 1.4f)); e.style.flexShrink = 0; e.style.unityTextAlign = TextAnchor.MiddleRight; e.style.whiteSpace = WhiteSpace.NoWrap; s.Add(e); }
            k.Add(s);
        }

        void DarbeSatir(VisualElement k, int d, int n, int top, int kaz, int hata)
        {
            var s = Kutu(true); s.style.marginTop = Pt(8);
            var sm = Simge(DARBE_SIMGE[d], 18, ALTIN_P); sm.style.marginRight = Pt(8); s.Add(sm);
            var l = Yazi(MacIstat.DARBE_AD[d], Y_YARDIM, KREM, true); l.style.width = Pt(84 * yaziK); l.style.flexShrink = 0; l.style.whiteSpace = WhiteSpace.NoWrap; s.Add(l);
            var c = Cubuk(top > 0 ? (float)n / top : 0f, 8, LIMON); c.style.flexGrow = 1; c.style.flexShrink = 1; c.style.marginLeft = c.style.marginRight = Pt(8); s.Add(c);
            var a = Yazi(n.ToString(), Y_GOVDE, KREM, true); a.style.width = Pt(36 * yaziK); a.style.flexShrink = 0; a.style.unityTextAlign = TextAnchor.MiddleRight; a.style.whiteSpace = WhiteSpace.NoWrap; s.Add(a);
            k.Add(s);
            if (kaz > 0 || hata > 0)
            {
                var alt = Yazi(Dil.F("{0} · {1}", Dil.F("{0} kazanan", kaz), Dil.F("{0} hata", hata)), Y_DIP, SOLUK); alt.style.marginLeft = Pt(24); alt.style.marginTop = Pt(4); k.Add(alt);
            }
        }

        static void HataKutu(VisualElement tr, string ad, int n, bool son)
        {
            var b = Kutu(); b.style.flexGrow = 1; b.style.flexBasis = 0; b.style.flexShrink = 1; b.style.alignItems = Align.Center; b.style.backgroundColor = KOYU; Kose(b, 8); Dolgu(b, 8, 4);
            if (!son) b.style.marginRight = Pt(8);
            b.Add(Baslik(n.ToString(), Y_BASLIK2, n > 0 ? KREM : SOLUK));
            var l = Yazi(ad, Y_DIP, SOLUK, true); l.style.unityTextAlign = TextAnchor.MiddleCenter; l.style.whiteSpace = WhiteSpace.Normal; b.Add(l);
            tr.Add(b);
        }

        // Ekran turu: istatistik panelini en alta kaydır (kısa ekranda alttaki kart ve düğme görünsün).
        public void TurKaydirAlt()
        {
            var r = doc != null ? doc.rootVisualElement : null; var sv = r != null ? r.Q<ScrollView>() : null; if (sv == null) return;
            sv.scrollOffset = new Vector2(0f, Mathf.Max(0f, sv.contentContainer.layout.height - sv.contentViewport.layout.height));
        }

        // Ekran turu ölçümü: maç sonu panelinde birincil düğme ve istatistik satırı ekranın görünen kısmında mı (kaydırmadan),
        // ikisi kesişiyor mu. Dönen tek satır rapor.txt'ye yazılır.
        public string TurOdulOlcum()
        {
            var r = doc != null ? doc.rootVisualElement : null; if (r == null) return "kök yok";
            var sv = r.Q<ScrollView>(); var st = r.Q("istat_satir"); if (sv == null) return "kaydırma yok";
            Rect g = sv.contentViewport.worldBound;
            System.Func<Rect, string> R = x => x.y.ToString("0") + "–" + x.yMax.ToString("0");
            string s = "görünen " + R(g);
            if (st != null) { var b = st.worldBound; s += " istat_satir " + R(b) + (b.yMax <= g.yMax + 1f ? " görünür" : " kaydırınca"); }
            else s += " istat_satir yok";
            return s;
        }
    }
}
