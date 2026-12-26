// Oyuncum › Karakter: gövde (erkek / kadın), ten, saç biçimi, saç rengi (2026-12-22, yol haritası 13; Core/Kisi.cs).
// Neden ayrı sekme: Görünüm'deki beş çip 320 pt'de satırı zaten dolduruyor ve oradaki her parça alınır / giyilir; kişi seçimi
// bedelsizdir, dokununca hemen uygulanır ve kaydolur, "Giy" ya da "Satın al" çubuğu yoktur. Üstteki 3B oyuncu canlı önizlemedir.
// Seçim yalnız renkle anlatılmaz: seçili örnekte onay simgesi ve kalın çerçeve, başlıkta seçimin adı yazar.
// Seçimde yalnız panelin içi yeniden kurulur (Kur değil): kaydırma yeri korunur.
using TennisSmash.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace TennisSmash.Game
{
    public partial class Menu
    {
        bool karakterSekme, sacOdak; SacFoto sacFoto;   // sacOdak: saç seçilince kamera başa yaklaşır (Menu.Vitrin.cs)

        void KarakterKur(VisualElement gv)
        {
            var sv = new ScrollView(ScrollViewMode.Vertical); sv.style.flexGrow = 1; sv.style.marginTop = Pt(12); sv.horizontalScrollerVisibility = ScrollerVisibility.Hidden; sv.verticalScrollerVisibility = ScrollerVisibility.Hidden;
            KarakterDoldur(sv); gv.Add(sv);
        }

        void KarakterDoldur(ScrollView sv)
        {
            sv.Clear(); var k = Kayit.kisi;
            System.Action<Kisi> sec = y => { if (!Kayit.KisiSec(y)) return; root.Giydir(onizle); KarakterDoldur(sv); if (sahneEl != null) OyuncumSahne(sahneEl); };

            sv.Add(Secici(new[] { Kisi.BEDEN_AD[0], Kisi.BEDEN_AD[1] }, k.beden, i => { sacOdak = false; var y = Kayit.kisi; y.beden = i; sec(y); }));

            sv.Add(KarBaslik("Ten", Dil.F("{0}. ton", k.ten + 1)));
            sv.Add(Ornekler(Kisi.TEN, null, k.ten, dar ? 3 : 6, i => { var y = Kayit.kisi; y.ten = i; sacOdak = true; sec(y); }));

            sv.Add(KarBaslik("Saç", Dil.T(Kisi.SAC_AD[k.Sac])));
            var iz = Kutu(true); iz.style.flexWrap = Wrap.Wrap; iz.style.marginLeft = iz.style.marginRight = Pt(-4);
            foreach (int s in Kisi.Saclar(k.beden))
            {
                int ss = s; bool secili_ = s == k.Sac;
                var dis = Kutu(); dis.style.width = Length.Percent(buyuk ? 50f : 33.333f); Dolgu(dis, 4, 4);
                var d = SecKutu(secili_, () => { sacOdak = true; sec(Kayit.kisi.SacSec(ss)); }); d.style.flexDirection = FlexDirection.Column; d.style.alignItems = Align.Stretch; Dolgu(d, 4, 4);
                // Resim kendi başında (SacFoto); kesim yoksa yalnız ad.
                if (root.Ben != null && root.Ben.Sporcu != null && root.Ben.Sporcu.Kesimli)
                {
                    if (sacFoto == null) sacFoto = SacFoto.Kur(transform); Rect uv; var t = sacFoto.Resim(k, s, out uv); var or = Kutu(); or.style.height = Pt(86); Kose(or, 8); or.style.overflow = Overflow.Hidden; or.style.alignItems = Align.Center; Zemin(or, SinifZemin(0), ScaleMode.StretchToFill);
                    var im = new Image { image = t, uv = uv, scaleMode = ScaleMode.ScaleToFit, pickingMode = PickingMode.Ignore }; im.style.width = Pt(86); im.style.height = Pt(86); or.Add(im); d.Add(or);
                }
                var ad = Kutu(true); ad.style.justifyContent = Justify.Center; ad.style.minHeight = Pt(24); if (secili_) { var on = Simge("simge_onay", 14, LIMON); on.style.marginRight = Pt(4); ad.Add(on); }
                var l = Yazi(Kisi.SAC_AD[s], Y_DIP, KREM, true); l.style.unityTextAlign = TextAnchor.MiddleCenter; l.style.flexShrink = 1; ad.Add(l); d.Add(ad);
                dis.Add(d); iz.Add(dis);
            }
            sv.Add(iz);

            sv.Add(KarBaslik("Saç rengi", Dil.T(Kisi.RENK_AD[k.renk])));
            var sr = Ornekler(Kisi.RENK, Kisi.RENK_AD, k.renk, 4, i => { var y = Kayit.kisi; y.renk = i; sacOdak = true; sec(y); }); sr.style.marginBottom = Pt(16); sv.Add(sr);
        }

        // Bölüm satırı: solda ad, sağda seçilenin adı.
        VisualElement KarBaslik(string ad, string secilen)
        {
            var b = Kutu(true); b.style.justifyContent = Justify.SpaceBetween; b.style.marginTop = Pt(16); b.style.marginBottom = Pt(4);
            b.Add(Yazi(ad, Y_GOVDE, KREM, true)); b.Add(Yazi(secilen, Y_YARDIM, SOLUK)); return b;
        }
        VisualElement SecKutu(bool secili_, System.Action tik)
        {
            var d = new VisualElement(); d.style.flexDirection = FlexDirection.Row; d.style.alignItems = Align.Center; d.style.justifyContent = Justify.Center; Kose(d, 12); Dolgu(d, 4, 8);
            d.style.backgroundColor = secili_ ? KART_SEC : KART; Cerceve(d, secili_ ? 2.5f : 1.5f, secili_ ? LIMON : CERCEVE);
            if (secili_) { d.pickingMode = PickingMode.Ignore; Erisim.Isle(d, ErisimRol.Dugme, null, true); return d; }
            Dokunur(d, tik); return d;
        }
        // Renk örnekleri: satırda sutun tane, eşit genişlik; dokunma alanı en az 44 pt. ad verilirse örneğin altında yazar.
        VisualElement Ornekler(string[] renk, string[] ad, int secim, int sutun, System.Action<int> sec)
        {
            var iz = Kutu(true); iz.style.flexWrap = Wrap.Wrap; iz.style.marginLeft = iz.style.marginRight = Pt(-4); iz.style.alignItems = Align.FlexStart;
            for (int i = 0; i < renk.Length; i++)
            {
                int ii = i; bool secili_ = i == secim; var c = Kit.Hex(renk[i]);
                var d0 = SecKutu(secili_, () => sec(ii)); var dis = Kutu(); dis.style.width = Length.Percent(100f / (buyuk && ad != null ? 2 : sutun)); Erisim.Ad(d0, ad != null ? Dil.T(ad[i]) : Dil.F("{0}. ton", i + 1)); Dolgu(dis, 4, 4);
                var d = d0; d.style.height = Pt(46); d.style.backgroundColor = c;
                // Onay işareti zeminle karşıt: açık renkte orman, koyuda krem.
                if (secili_) d.Add(Simge("simge_onay", 20, c.r * .3f + c.g * .59f + c.b * .11f > .5f ? ORMAN : KREM));
                dis.Add(d);
                if (ad != null) { var l = Yazi(ad[i], Y_DIP, secili_ ? KREM : SOLUK, secili_); l.style.unityTextAlign = TextAnchor.UpperCenter; l.style.marginTop = Pt(4); dis.Add(l); Erisim.Isle(l, ErisimRol.Gizli);   // adı düğmenin kendisi okur
                }
                iz.Add(dis);
            }
            return iz;
        }

        // Ekran turu (EkranTuru, -tsekran): Karakter sekmesini açık çek; kisi verilirse seçilmiş gibi uygulanır (Kayit.gecici'de yalnız bellek).
        public void TurKarakter(Kisi k, bool alta = false)
        {
            Kayit.KisiSec(k); yetenekSekme = sevincSekme = false; karakterSekme = true; sacOdak = !alta; Durum = Ekran.Oyuncum; secili = -1; OnizleSifirla(); Kur(); root.Giydir(onizle); root.MenuSahnesi(true);
            if (!alta) return; var sv = doc.rootVisualElement.Q<ScrollView>(); if (sv == null) return;
            EventCallback<GeometryChangedEvent> f = null; f = e => { sv.contentContainer.UnregisterCallback(f); sv.scrollOffset = new Vector2(0f, 9999f); }; sv.contentContainer.RegisterCallback(f);
        }
    }
}
