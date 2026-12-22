// Dükkan'da takımlar ve parça kartı süsleri (2026-12-22, yasin: "marketi, level dizaynı ve top kazanma mekanizmasını inşa
// edelim. Marketi de dolduralım kaliteli skinlerle"; katalog Core/Katalog.cs).
// Takımlar bölümü: her takım bir satır (forma resmi, ad, sınıf, kaç parçası sende, takım ödülü). Satıra dokununca takım açılır:
// oyuncu beş parçayı birden giyer (önizleme, kayda yazılmaz) ve altında beş parça kartı çıkar; parçaya dokununca o parça seçilir
// ve alttaki çubuktan alınır (Günün vitrini ile aynı yol, ayrı fiyat yolu yok). Takım ödülü beş parça da sende olunca "Al"
// düğmesiyle bir kez alınır; süresi yok, düğme kaybolmaz (Kayit.TakimAl). Satılmayan iki takım seviye yolunda açılır.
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
            var e = Kutu(); e.style.position = Position.Absolute; e.style.left = Pt(4); e.style.top = Pt(4); Kose(e, 6); e.style.paddingLeft = e.style.paddingRight = Pt(5);
            e.style.backgroundColor = SinifRenk(s); var l = Yazi(Katalog.SINIF_AD[s], Y_DIP, ORMAN, true); l.style.whiteSpace = WhiteSpace.NoWrap; e.Add(l); or.Add(e);
        }

        void TakimlarKur(ScrollView sv)
        {
            var bb = BolumBaslik("simge_oyuncum", "Takımlar", Y_BASLIK3); bb.style.marginTop = Pt(16); sv.Add(bb);
            var ba = Yazi("Beş parçayı tamamla, takım ödülünü bir kez al. Süresi yok.", Y_DIP, SOLUK); ba.style.marginTop = Pt(2); ba.style.whiteSpace = WhiteSpace.Normal; sv.Add(ba);
            VisualElement acikEl = null;
            for (int t = 0; t < Katalog.T.Length; t++)
            {
                var el = TakimSatir(t); sv.Add(el);
                if (t == takimAcik)
                {
                    acikEl = el; int n = Katalog.TakimParca(t, takimTmp);
                    // Üçlü satırlar (sarmal satır kaydırmada boyunu yanlış bildiriyordu, Oyuncum notu r181).
                    for (int j = 0; j < n; j += 3)
                    {
                        var iz = Kutu(true); iz.style.marginTop = Pt(j == 0 ? 6 : 8); iz.style.marginLeft = iz.style.marginRight = Pt(-4); iz.style.alignItems = Align.FlexStart; iz.style.flexShrink = 0;
                        for (int m = j; m < j + 3 && m < n; m++) iz.Add(VitrinKart(takimTmp[m]));
                        sv.Add(iz);
                    }
                }
            }
            // Açık takıma kaydır: yerleşim (resimler, vitrin) oturduktan sonra (r181: ilk geometri olayında kaydırınca satır yukarıda kalıyordu).
            if (acikEl != null) { var hedef = acikEl; sv.schedule.Execute(() => { if (hedef.panel != null) sv.ScrollTo(hedef); }).ExecuteLater(120); }
        }

        // Ekran turu (EkranTuru, -tsekran): Dükkan'da t takımını açık çek (dokunuşla aynı yol).
        public void TurTakim(int t)
        {
            Ac(Ekran.Dukkan); takimAcik = t; secili = -1; OnizleSifirla();
            if (t >= 0) { int m = Katalog.TakimParca(t, takimTmp); for (int j = 0; j < m; j++) onizle[(int)Kayit.P[takimTmp[j]].kat] = takimTmp[j]; }
            Kur(); root.Giydir(onizle);
        }

        VisualElement TakimSatir(int t)
        {
            var T = Katalog.T[t]; int n = Katalog.TakimParca(t, takimTmp), sahip = Katalog.TakimSahip(t, Kayit.Acik); bool acik = t == takimAcik;
            // Kart: üstte satır (resim, bilgi, ok), ödül hazırsa altında tam genişlik Al düğmesi (r197: düğme satırın sağındayken 320 pt ve
            // İngilizcede takım adı sözcük ortasından bölünüyordu).
            var kart = new VisualElement(); kart.pickingMode = PickingMode.Position; kart.style.marginTop = Pt(8);
            kart.style.backgroundColor = acik ? KART_SEC : KART; Kose(kart, 14); Dolgu(kart, 6, 8); Cerceve(kart, acik ? 2.5f : 1.5f, acik ? KREM : SinifRenk(T.sinif));
            var k = Kutu(true); k.style.alignItems = Align.Center; kart.Add(k);
            // Resim: takımın forması (ilk parça); resim de desen de yoksa forma rengi.
            var or = Kutu(); or.style.width = Pt(64); or.style.height = Pt(56); or.style.flexShrink = 0; Kose(or, 10); or.style.overflow = Overflow.Hidden; or.style.marginRight = Pt(10);
            var gr = n > 0 ? Resim(takimTmp[0]) : null;
            if (gr != null) { or.style.backgroundImage = new StyleBackground(gr); or.style.unityBackgroundScaleMode = ScaleMode.ScaleAndCrop; } else if (n > 0) or.style.backgroundColor = Kit.Hex(Kayit.P[takimTmp[0]].renk);
            k.Add(or);
            var orta = Kutu(); orta.style.flexGrow = 1; orta.style.flexShrink = 1; orta.style.flexBasis = 0; orta.style.marginRight = Pt(8);
            orta.Add(Yazi(T.ad, Y_GOVDE, KREM, true));
            var sat = Kutu(true); sat.style.flexWrap = Wrap.Wrap; sat.style.marginTop = Pt(2);
            var sn = Yazi(Katalog.SINIF_AD[T.sinif], Y_DIP, T.sinif > 0 ? SinifRenk(T.sinif) : SOLUK, true); sn.style.marginRight = Pt(8); sat.Add(sn);
            sat.Add(Yazi(Dil.F("{0}/{1} parça sende", sahip, n), Y_DIP, SOLUK)); orta.Add(sat);
            var od = Kutu(true); od.style.marginTop = Pt(2);
            if (!T.satilir) od.Add(Yazi("Seviye yolunda açılır", Y_DIP, SOLUK));
            else { od.Add(Yazi(Dil.F("Takım ödülü +{0}", Bin(T.odul)), Y_DIP, SOLUK)); var ts = TopSimge(13); ts.style.marginLeft = Pt(3); od.Add(ts); }
            orta.Add(od); k.Add(orta);
            // Sağ: ödül hazırsa Al, alındıysa onay, değilse aç/kapa oku.
            if (Kayit.TakimHazir(t))
            {
                var al = Birincil(Dil.F("Al · +{0}", Bin(T.odul)), D_KUCUK, "top", () => { if (Kayit.TakimAl(t) > 0) { root.His_Satin(); Kur(); } }, Y_GOVDE);
                al.style.marginTop = Pt(8); kart.Add(al);
            }
            else if (Kayit.TakimAlindi(t)) { var ar = Kutu(true); ar.style.flexShrink = 0; ar.Add(Yazi("Alındı", Y_DIP, ALTIN_P, true)); k.Add(SagSimge(ar, "simge_onay", ALTIN_P, 16)); }
            else { var ok = Simge("simge_ileri", 18, ALTIN_P); if (acik) ok.style.rotate = new Rotate(new Angle(90f, AngleUnit.Degree)); k.Add(ok); }
            kart.RegisterCallback<ClickEvent>(e =>
            {
                e.StopPropagation(); if (TikSes != null) TikSes();
                takimAcik = acik ? -1 : t; secili = -1; OnizleSifirla();
                if (takimAcik >= 0) { int m = Katalog.TakimParca(takimAcik, takimTmp); for (int j = 0; j < m; j++) onizle[(int)Kayit.P[takimTmp[j]].kat] = takimTmp[j]; }
                Kur(); root.Giydir(onizle);
            });
            return kart;
        }
    }
}
