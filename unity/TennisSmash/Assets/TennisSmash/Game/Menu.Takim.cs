// Dükkan'da takımlar ve parça kartı süsleri (2026-12-22, yasin: "marketi, level dizaynı ve top kazanma mekanizmasını inşa
// edelim. Marketi de dolduralım kaliteli skinlerle"; katalog Core/Katalog.cs).
// Takımlar bölümü: her takım bir satır (forma resmi, ad, sınıf, kaç parçası sende, takım ödülü). Satıra dokununca takım açılır:
// oyuncu beş parçayı birden giyer (önizleme, kayda yazılmaz) ve altında beş parça kartı çıkar; parçaya dokununca o parça seçilir
// ve alttaki çubuktan alınır (Günün vitrini ile aynı yol, ayrı fiyat yolu yok). Takım ödülü beş parça da sende olunca "Al"
// düğmesiyle bir kez alınır; süresi yok, düğme kaybolmaz (Kayit.TakimAl). Satılmayan takımlar tur yolunda açılır.
// Sınıf etiketi: Nadir ve Efsane parçanın resminin sol üstünde yazıyla (yalnız renkle anlam yok), kart çerçevesi sınıf renginde.
using TennisSmash.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace TennisSmash.Game
{
    public partial class Menu
    {
        static readonly Color NADIR_C = Kit.Hex("#8CCBE8");   // Nadir: buz mavisi (ORMAN yazı 8,9:1)
        static int takimAcik = -1;
        readonly int[] takimTmp = new int[8];

        static Color SinifRenk(int sinif) { return sinif >= Katalog.EFSANE ? ALTIN_P : sinif == Katalog.NADIR ? NADIR_C : CERCEVE; }
        // Parça resmi: esya_<kimlik>.png (Game/EsyaFoto ile çekilir); yoksa desenli parçada desen kartı, değilse null (renk kutusu).
        static Texture2D Resim(int i) { var t = Doku("esya_" + i); return t != null ? t : DesenDoku.Kart(Kayit.P[i]); }
        // Resmin sol üstünde sınıf etiketi (Klasik'te yok).
        static void SinifEtiket(VisualElement or, int i)
        {
            int s = Kayit.P[i].sinif; if (s <= Katalog.KLASIK) return;
            var e = Kutu(); e.style.position = Position.Absolute; e.style.left = Pt(4); e.style.top = Pt(4); Kose(e, 8); e.style.paddingLeft = e.style.paddingRight = Pt(4);
            e.style.backgroundColor = SinifRenk(s); var l = Yazi(Katalog.SINIF_AD[s], Y_DIP, ORMAN, true); l.style.fontSize = Pt(Y_DIP * Mathf.Min(yaziK, 1.4f)); l.style.whiteSpace = WhiteSpace.NoWrap; e.Add(l); or.Add(e);
        }

        void TakimlarKur(ScrollView sv)
        {
            var bb = BolumBaslik("simge_oyuncum", "Takımlar", Y_BASLIK3); bb.style.marginTop = Pt(16); sv.Add(bb);
            var ba = Yazi("Beş parçayı tamamla, takım ödülünü bir kez al. Süresi yok.", Y_DIP, SOLUK); ba.style.marginTop = Pt(4); ba.style.whiteSpace = WhiteSpace.Normal; sv.Add(ba);
            VisualElement acikEl = null;
            for (int t = 0; t < Katalog.T.Length; t++)
            {
                var el = TakimSatir(t); sv.Add(el);
                if (t == takimAcik)
                {
                    acikEl = el; int n = Katalog.TakimParca(t, takimTmp);
                    // Üçlü satırlar (sarmal satır kaydırmada boyunu yanlış bildiriyordu, Oyuncum notu r181).
                    for (int j = 0; j < n; j += buyuk ? 2 : 3)
                    {
                        var iz = Kutu(true); iz.style.marginTop = Pt(8); iz.style.marginLeft = iz.style.marginRight = Pt(-4); iz.style.alignItems = Align.FlexStart; iz.style.flexShrink = 0;
                        for (int m = j; m < j + (buyuk ? 2 : 3) && m < n; m++) iz.Add(VitrinKart(takimTmp[m]));
                        sv.Add(iz);
                    }
                }
            }
            // Açık takıma kaydır: yerleşim (resimler, vitrin) oturduktan sonra (r181: ilk geometri olayında kaydırınca satır yukarıda kalıyordu).
            if (acikEl != null) { var hedef = acikEl; sv.schedule.Execute(() => { if (hedef.panel != null) sv.scrollOffset = new Vector2(0f, Mathf.Max(0f, hedef.layout.y - Pt(4))); }).ExecuteLater(120); }   // açık takım en üstte, parçaları altında
        }

        // Ekran turu (EkranTuru, -tsekran): Dükkan'da t takımını açık çek (dokunuşla aynı yol).
        public void TurTakim(int t)
        {
            Ac(Ekran.Dukkan); takimAcik = t; secili = -1; OnizleSifirla();
            if (t >= 0) { int m = Katalog.TakimParca(t, takimTmp); for (int j = 0; j < m; j++) onizle[(int)Kayit.P[takimTmp[j]].kat] = takimTmp[j]; }
            Kur(); root.Giydir(onizle);
        }

        // Takım kartı (2026-12-26): iki oyuncu önden ve arkadan takımın içinde (takim_<t>.png, Game/EsyaFoto), zemin takımın renginde. Solda ad,
        // sınıf, kaç parçası sende ve eksiklerin toplamı; dokununca oyuncun beş parçayı giyer, alttaki çubuk takımı bütün alır.
        const float TAKIM_BOY = 124f;
        VisualElement TakimSatir(int t)
        {
            var T = Katalog.T[t]; int n = Katalog.TakimParca(t, takimTmp), sahip = Katalog.TakimSahip(t, Kayit.Acik); bool acik = t == takimAcik; int ilk = n > 0 ? takimTmp[0] : -1; int adet; bool kapali; int tutar = TakimEksik(t, out adet, out kapali);
            var kart = new VisualElement(); kart.pickingMode = PickingMode.Position; kart.style.marginTop = Pt(8); kart.style.flexShrink = 0; kart.style.overflow = Overflow.Hidden;
            Kose(kart, 16); Zemin(kart, TakimZemin(t), ScaleMode.StretchToFill); Cerceve(kart, acik ? 2.5f : 1.5f, acik ? KREM : SinifRenk(T.sinif));
            var k = Kutu(true); k.style.alignItems = Align.Center; if (buyuk) k.style.minHeight = Pt(TAKIM_BOY); else k.style.height = Pt(TAKIM_BOY); kart.Add(k);
            var gr = Doku("takim_" + t); var or = Kutu(); or.style.position = Position.Absolute; or.style.right = 0f; or.style.top = 0f; or.style.bottom = 0f; or.style.width = Length.Percent(56f);
            if (gr != null) Zemin(or, gr, ScaleMode.ScaleToFit); else if (ilk >= 0 && Resim(ilk) != null) Zemin(or, Resim(ilk), ScaleMode.ScaleToFit); k.Add(or);
            var orta = Kutu(); orta.style.width = Length.Percent(50f); orta.style.paddingLeft = Pt(12); orta.style.justifyContent = Justify.Center;
            if (T.sinif > Katalog.KLASIK) { var e = Kutu(); e.style.alignSelf = Align.FlexStart; Kose(e, 8); e.style.paddingLeft = e.style.paddingRight = Pt(8); e.style.backgroundColor = SinifRenk(T.sinif); var l = Yazi(Katalog.SINIF_AD[T.sinif], Y_DIP, ORMAN, true); l.style.fontSize = Pt(Y_DIP * Mathf.Min(yaziK, 1.4f)); l.style.whiteSpace = WhiteSpace.NoWrap; e.Add(l); e.style.marginBottom = Pt(4); orta.Add(e); }
            orta.Add(Baslik(T.ad, Y_GOVDE + 2, KREM));
            var sy = Yazi(Dil.F("{0}/{1} parça sende", sahip, n), Y_DIP, KREM); sy.style.marginTop = Pt(4); orta.Add(sy);
            var cz = Kutu(true); cz.style.marginTop = Pt(4); for (int j = 0; j < n; j++) { var c = Kutu(); c.style.width = Pt(16); c.style.height = Pt(4); Kose(c, 2); c.style.marginRight = Pt(4); c.style.backgroundColor = Kayit.Acik(takimTmp[j]) ? LIMON : new Color(1f, 1f, 1f, .22f); cz.Add(c); } orta.Add(cz);
            var od = Kutu(true); od.style.marginTop = Pt(4);
            if (Kayit.TakimAlindi(t)) { od.Add(Yazi("Alındı", Y_DIP, LIMON, true)); SagSimge(od, "simge_onay", LIMON, 16); }
            else if (adet > 0) { od.Add(TopSimge(15)); od.Add(Yazi(Bin(tutar), Y_YARDIM, KREM, true)); }
            else if (!T.satilir) od.Add(Yazi("Tur yolunda açılır", Y_DIP, KREM));
            orta.Add(od);
            if (T.satilir && !Kayit.TakimAlindi(t) && !Kayit.TakimHazir(t)) { var ob = Kutu(true); ob.style.marginTop = Pt(4); ob.Add(Yazi(Dil.F("Takım ödülü +{0}", Bin(T.odul)), Y_DIP, SOLUK)); orta.Add(ob); }
            k.Add(orta);
            // Ödül hazırsa altta tam genişlik Al düğmesi (r197).
            if (Kayit.TakimHazir(t))
            {
                var al = Birincil(Dil.F("Al · +{0}", Bin(T.odul)), D_KUCUK, "top", () => { if (Kayit.TakimAl(t) > 0) { root.His_Satin(); Kur(); } }, Y_GOVDE);
                al.style.marginLeft = al.style.marginRight = al.style.marginBottom = Pt(8); kart.Add(al);
            }
            System.Action sec = () =>
            {
                if (TikSes != null) TikSes();
                takimAcik = acik ? -1 : t; secili = -1; takimOnay = -1; OnizleSifirla();
                if (takimAcik >= 0) { int m = Katalog.TakimParca(takimAcik, takimTmp); for (int j = 0; j < m; j++) onizle[(int)Kayit.P[takimTmp[j]].kat] = takimTmp[j]; }
                Kur(); root.Giydir(onizle); if (takimAcik >= 0) DonBaslat(Kategori.Forma);
            };
            Erisim.Isle(kart, ErisimRol.Dugme, sec, acik); kart.RegisterCallback<ClickEvent>(e => { e.StopPropagation(); sec(); });
            return kart;
        }
    }
}
