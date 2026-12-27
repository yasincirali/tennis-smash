// Dükkan'ın paket bölümü (2026-12-22, yol haritası madde 15; Core/Paket.cs, Game/Magaza.cs). Dükkan listesinin sonunda, takımlardan
// sonra: oyuncu önce kazanarak alabildiklerini görür. App Store ürünleri tanımlı değilse bölüm hiç çizilmez.
//  • Destekçi paketi (tek seferlik): üç parça oyuncunun üstünde denenir (kart dokunuşu), sağda App Store fiyatı. Alındıysa "Sende".
//  • Üç Top paketi: ad, miktar, fiyat. "En avantajlı", geri sayım, üstü çizili fiyat yok.
//  • Tek satır kural: paket topu yalnız görünümde geçer. Altında "Satın alımları geri yükle" (App Store şartı).
using TennisSmash.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace TennisSmash.Game
{
    public partial class Menu
    {
        VisualElement paketBas; ScrollView dukkanSv;

        void PaketlerKur(ScrollView sv)
        {
            dukkanSv = sv; paketBas = null; if (!Magaza.Acik) return;
            var bb = BolumBaslik("simge_yildiz", "Oyunu destekle", Y_BASLIK3); bb.style.marginTop = Pt(16); sv.Add(bb); paketBas = bb;
            var ba = Yazi("Paketlerdeki top yalnız görünüm parçalarında geçer. Yetenek satılmaz.", Y_DIP, SOLUK); ba.style.marginTop = Pt(4); ba.style.whiteSpace = WhiteSpace.Normal; sv.Add(ba);
            if (Magaza.Satilir(PaketDefter.DESTEK) || Kayit.D.destek) sv.Add(DestekKart());
            foreach (var p in PaketDefter.P) if (Magaza.Satilir(p.id)) sv.Add(PaketKart(p));
            if (Magaza.Bildirim.Length > 0) { var bl = Yazi(Magaza.Bildirim, Y_YARDIM, ALTIN_P, true); bl.style.whiteSpace = WhiteSpace.Normal; bl.style.unityTextAlign = TextAnchor.MiddleCenter; bl.style.marginTop = Pt(8); sv.Add(bl); }
            var gy = Magaza.Suruyor ? Pasif("Bekleniyor", D_KUCUK, null, Y_YARDIM) : SimgeDugme("Satın alımları geri yükle", D_KUCUK, null, KART, KREM, Magaza.GeriYukle, Y_YARDIM);
            gy.style.marginTop = Pt(8); sv.Add(gy);
        }
        VisualElement FiyatDugme(string id)
        {
            var d = Magaza.Suruyor ? Pasif(Magaza.Suren == id ? "Bekleniyor" : Magaza.Fiyat(id), D_KUCUK, null) : SimgeDugme(Magaza.Fiyat(id), D_KUCUK, null, KREM_D, ORMAN, () => Magaza.Al(id), Y_GOVDE);
            d.style.minWidth = Pt(96); d.style.flexShrink = 0; return d;
        }
        VisualElement PaketKart(TopPaket p)
        {
            var k = KartKutu(16); k.style.flexDirection = FlexDirection.Row; k.style.alignItems = Align.Center; Dolgu(k, 8, 12); k.style.marginTop = Pt(8);
            var ts = TopSimge(34); ts.style.marginRight = Pt(8); k.Add(ts);
            var o = Kutu(); o.style.flexGrow = 1; o.style.flexShrink = 1; o.style.flexBasis = 0; o.style.marginRight = Pt(8);
            o.Add(Yazi(p.ad, Y_GOVDE, KREM, true)); o.Add(Yazi(Dil.F("{0} top", Bin(p.top)), Y_YARDIM, ALTIN_P, true)); k.Add(o);
            Yanina(k, o, FiyatDugme(p.id)); return k;
        }
        VisualElement DestekKart()
        {
            var k = new VisualElement(); k.pickingMode = PickingMode.Position; k.style.backgroundColor = KART_SEC; Kose(k, 16); Dolgu(k, 12, 12); k.style.marginTop = Pt(8); Cerceve(k, 2f, ALTIN_P);
            var ust = Kutu(true); ust.style.alignItems = Align.Center;
            var o = Kutu(); o.style.flexGrow = 1; o.style.flexShrink = 1; o.style.flexBasis = 0; o.style.marginRight = Pt(8);
            o.Add(Yazi("Destekçi paketi", Y_GOVDE, KREM, true));
            var ac = Yazi(Dil.F("Bir kez alınır: forma, raket, bant ve {0} top", Bin(PaketDefter.DESTEK_TOP)), Y_DIP, SOLUK); ac.style.whiteSpace = WhiteSpace.Normal; ac.style.marginTop = Pt(4); o.Add(ac); ust.Add(o);
            if (Kayit.D.destek) ust.Add(SagSimge(Pasif("Sende", D_KUCUK, null), "simge_onay", PASIF_YAZI, 16)); else ust.Add(FiyatDugme(PaketDefter.DESTEK));
            k.Add(ust);
            var rs = Kutu(true); rs.style.marginTop = Pt(8);
            for (int j = 0; j < Katalog.DESTEK_N; j++)
            {
                int i = Katalog.DESTEK_ILK + j; var gr = Resim(i);
                var or = Kutu(); or.style.flexGrow = 1; or.style.flexBasis = 0; or.style.height = Pt(58); Kose(or, 8); or.style.overflow = Overflow.Hidden; if (j > 0) or.style.marginLeft = Pt(8);
                if (gr != null) { or.style.backgroundImage = new StyleBackground(gr); or.style.unityBackgroundScaleMode = ScaleMode.ScaleAndCrop; }
                else { or.style.backgroundColor = Kit.Hex(Kayit.P[i].renk); or.style.alignItems = Align.Center; or.style.justifyContent = Justify.Center; or.Add(Simge(KAT_SIMGE[(int)Kayit.P[i].kat], 26, KREM)); }
                rs.Add(or);
            }
            k.Add(rs);
            System.Action dene = () =>
            {   // dene: üç parça birden (önizleme, kayda yazılmaz)
                if (TikSes != null) TikSes(); OnizleSifirla();
                for (int j = 0; j < Katalog.DESTEK_N; j++) onizle[(int)Kayit.P[Katalog.DESTEK_ILK + j].kat] = Katalog.DESTEK_ILK + j;
                root.Giydir(onizle);
            };
            Erisim.Isle(k, ErisimRol.Dugme, dene); k.RegisterCallback<ClickEvent>(e => { e.StopPropagation(); dene(); });
            return k;
        }
        // Mağazadan haber geldi (GameRoot bağlar): Dükkan açıksa yerinde yenile, kaydırma yeri korunur.
        public void MagazaDegisti()
        {
            if (Durum != Ekran.Dukkan || !kuruldu) return;
            float y = dukkanSv != null ? dukkanSv.scrollOffset.y : 0f; Kur(); Kaydir(dukkanSv, y);
        }
        static void Kaydir(ScrollView sv, float y)
        {
            if (sv == null || y <= 0f) return;
            EventCallback<GeometryChangedEvent> f = null; f = e => { sv.UnregisterCallback(f); sv.scrollOffset = new Vector2(0f, y); }; sv.RegisterCallback(f);
        }
        // Ekran turu: Dükkan'da paket bölümüne kaydır.
        public void TurPaketler() { if (dukkanSv == null || paketBas == null) return; var sv = dukkanSv; var h = paketBas; sv.schedule.Execute(() => { sv.scrollOffset = new Vector2(0f, h.layout.y); }).ExecuteLater(50); }
    }
}
