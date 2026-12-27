// Özel kupalar ekranı (2026-12-23, Core/OzelKupa.cs). Menu'nün parçası, ayrı dosya: aynı yapı taşları (Panel, EkranBasi, KartKutu, Cip).
//  • Giriş: Dünya turu listesinin başında tek satır (KupaSatiri) ve App Store etkinlik bağlantısı (KupaAc). İlk kupa açılana kadar satır
//    yoktur, ana ekran da değişmez.
//  • Etkinlik sürerken ana ekrandaki Turnuvalar düğmesinin içinde ikinci satır "Yeni kupa" yazar (ayrı rozet yok: üst üste binecek bir
//    şey eklenmez); kupa kazanılınca ya da etkinlik bitince kalkar, kupa listede durur.
//  • Liste: açık kupalar (yeni olan üstte), altında sıradaki kupanın açılış günü. Geri sayım, bitiş günü, "son şans" yoktur.
using TennisSmash.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace TennisSmash.Game
{
    public partial class Menu
    {
        int kupaOn = -1; ScrollView kupaSv; VisualElement kupaOnEl;   // kupaOn: bağlantıdan ya da maçtan gelen kupa; açılınca ona kaydırılır
        static readonly Color[] KUPA_RENK = { Kit.Hex("#F0A05D"), Kit.Hex("#D98A5B"), Kit.Hex("#A9D67A"), Kit.Hex("#8FB4FF"), Kit.Hex("#C9CED3") };

        public void KupaAc(int k) { kupaOn = k >= 0 && k < OzelKupa.N ? k : -1; Ac(Ekran.Kupa); }

        // Ana ekran: Turnuvalar düğmesi. Yeni kupa varken aynı düğmenin içinde ikinci satır.
        VisualElement TurnuvalarDugmesi(float boy)
        {
            if (Kayit.O.YeniKupa(Kayit.KupaGun()) < 0) return Ikincil("Turnuvalar", boy, "simge_kupa", () => Ac(Ekran.Kariyer), dar ? Y_YARDIM : Y_GOVDE);
            var d = Ikincil("", boy, "simge_kupa", () => Ac(Ekran.Kariyer), Y_GOVDE);
            var st = Kutu(); st.style.marginLeft = Pt(8); st.style.flexShrink = 1;
            var a = Baslik("Turnuvalar", dar ? Y_YARDIM : Y_GOVDE, ORMAN); a.style.whiteSpace = TekSatir; st.Add(a);
            var b = Yazi("Yeni kupa", Y_DIP, MOR, true); b.style.whiteSpace = TekSatir; st.Add(b);
            d.Add(st); return d;
        }

        // Dünya turu listesinin başındaki giriş satırı.
        void KupaSatiri(ScrollView sv)
        {
            int gun = Kayit.KupaGun(), acik = OzelKupa.AcikAdet(gun); if (acik == 0) return; int yeni = Kayit.O.YeniKupa(gun);
            var k = new VisualElement(); k.pickingMode = PickingMode.Position; k.style.flexDirection = FlexDirection.Row; k.style.alignItems = Align.Center;
            k.style.backgroundColor = yeni >= 0 ? KART_SEC : KART; Kose(k, 16); Dolgu(k, 12, 12); k.style.marginBottom = Pt(8); k.style.minHeight = Pt(64); Cerceve(k, yeni >= 0 ? 2.5f : 1.5f, yeni >= 0 ? KREM : CERCEVE);
            k.Add(KupaDaire(yeni >= 0 ? KUPA_RENK[yeni] : ALTIN_P));
            var o = Kutu(); o.style.flexGrow = 1; o.style.flexShrink = 1; o.style.flexBasis = 0;
            o.Add(Yazi("Özel kupalar", Y_GOVDE, KREM, true));
            var al = Yazi(yeni >= 0 ? Dil.F("Yeni: {0}", Dil.T(OzelKupa.T[yeni].ad)) : Dil.F("{0} kupa açık", acik), Y_YARDIM, yeni >= 0 ? KREM : SOLUK, yeni >= 0); al.style.marginTop = Pt(4); o.Add(al);
            k.Add(o); SagSimge(k, "simge_ileri", KREM, 16);
            Dokunur(k, () => KupaAc(yeni)); k.style.minHeight = Pt(64);
            sv.Add(k);
        }
        VisualElement KupaDaire(Color c)
        {
            var sd = Kutu(); sd.style.width = sd.style.height = Pt(46); Kose(sd, 23); sd.style.backgroundColor = KOYU; sd.style.alignItems = Align.Center; sd.style.justifyContent = Justify.Center; sd.style.flexShrink = 0; sd.style.marginRight = Pt(12);
            Cerceve(sd, 1.5f, c); sd.Add(Simge("simge_kupa", 26, c)); return sd;
        }

        static string KupaKort(KupaTanim t)
        {
            string z = Dil.Zemin(t.zemin == 0 ? "Toprak" : t.zemin == 1 ? "Sert" : "Çim");
            switch (t.sahne)
            {
                case Sahne.IkiYaka: return Dil.F("{0} kort · gün batımı", z);
                case Sahne.Projektor: return Dil.F("{0} kort · ışıklar altında", z);
                case Sahne.Salon: return Dil.F("{0} kort · kapalı salon", z);
                default: return Dil.F("{0} kort", z);
            }
        }

        void KupaKur()
        {
            int gun = Kayit.KupaGun(); var bos = Kutu(); bos.style.flexGrow = 1; bos.style.minHeight = Pt(40); kok.Add(bos);
            var gv = Panel(80f); gv.Add(EkranBasi("simge_kupa", "Özel kupalar"));
            var not = Yazi("Açılan kupa hep burada kalır. Gücü ve ödülü, turda açtığın en ileri turnuvayla aynıdır.", Y_DIP, SOLUK); not.style.marginTop = Pt(4); not.style.marginBottom = Pt(12); gv.Add(not);
            var sv = new ScrollView(ScrollViewMode.Vertical); sv.style.flexGrow = 1; sv.horizontalScrollerVisibility = ScrollerVisibility.Hidden; sv.verticalScrollerVisibility = ScrollerVisibility.Hidden; kupaSv = sv; kupaOnEl = null;
            foreach (int k in Kayit.O.Sira(gun)) { var e = KupaKart(k, gun); if (k == kupaOn) kupaOnEl = e; sv.Add(e); }
            int s = OzelKupa.Siradaki(gun);
            if (s >= 0) sv.Add(KupaKapali(s));
            if (kupaOn >= 0 && kupaOn != s && !OzelKupa.Acik(kupaOn, gun)) { var e = KupaKapali(kupaOn); kupaOnEl = e; sv.Add(e); }   // bağlantısı açılıştan önce dokunulan kupa
            if (kupaOnEl != null) { var hedef = kupaOnEl; EventCallback<GeometryChangedEvent> f = null; f = e => { hedef.UnregisterCallback(f); sv.scrollOffset = new Vector2(0f, hedef.layout.y); }; hedef.RegisterCallback(f); }
            gv.Add(sv); kok.Add(gv);
        }

        VisualElement KupaUst(int k, bool acik, VisualElement cip)
        {
            var t = OzelKupa.T[k]; var ust = Kutu(true); ust.Add(KupaDaire(acik ? KUPA_RENK[k] : SOLUK));
            var o = Kutu(); o.style.flexGrow = 1; o.style.flexShrink = 1; o.style.flexBasis = 0;
            o.Add(Yazi(t.ad, Y_GOVDE, acik ? KREM : SOLUK, true)); var ko = Yazi(KupaKort(t), Y_DIP, SOLUK); ko.style.marginTop = Pt(4); o.Add(ko); ust.Add(o);
            if (cip != null) { cip.style.marginLeft = Pt(8); Yanina(ust, o, cip); }
            return ust;
        }

        VisualElement KupaKart(int k, int gun)
        {
            var t = OzelKupa.T[k]; var q = Kayit.O.d[k]; bool yeni = Kayit.O.Yeni(k, gun), suren = q.tur > 0; int kk = k;
            var kt = KartKutu(16); Dolgu(kt, 12, 12); kt.style.marginBottom = Pt(8); kt.style.flexShrink = 0; if (yeni || suren) { kt.style.backgroundColor = KART_SEC; Cerceve(kt, 2.5f, suren ? LIMON : KREM); }
            kt.Add(KupaUst(k, true, yeni ? Cip("kupa|Yeni", KREM_D, ORMAN, null) : suren ? Cip("Devam ediyor", LIMON, LIMON_YAZI, "simge_onay") : null));
            var ta = Yazi(t.tanitim, Y_DIP, SOLUK); ta.style.marginTop = Pt(8); kt.Add(ta);
            var rk = Kayit.O.HamRakip(k, q.tur, Kayit.K);
            var si = Yazi(Dil.F("{0}: {1}", Dil.T(Kariyer.TUR_AD[q.tur]), Dil.Ad(rk.TamAd)), Y_YARDIM, suren ? LIMON : KREM, true); si.style.marginTop = Pt(8); kt.Add(si);
            // Kupa sayısı ve ödül: tek satır. Pro kupası yalnız varsa yazar (Dünya turu rafıyla aynı kural).
            var al = Kutu(true); al.style.marginTop = Pt(8);
            var sol = Kutu(); sol.style.flexGrow = 1; sol.style.flexShrink = 1; sol.style.flexBasis = 0;
            sol.Add(Yazi(q.kupa == 0 ? "Kupan henüz yok" : q.proKupa > 0 ? Dil.F("Kupan ×{0} · Pro ×{1}", q.kupa, q.proKupa) : Dil.F("Kupan ×{0}", q.kupa), Y_DIP, q.kupa > 0 ? ALTIN_P : SOLUK, q.kupa > 0));
            var od = Kutu(true); od.style.marginTop = Pt(4); od.Add(TopSimge(14)); od.Add(Yazi(Dil.F("+{0} kupa ödülü", OzelKupa.KupaTop(Kayit.K)), Y_DIP, KREM)); sol.Add(od); al.Add(sol);
            var oy = Birincil(suren ? "Devam et" : "Oyna", D_KUCUK, "simge_oyna", () => root.KupaOyna(kk), Y_GOVDE); Erisim.Ad(oy, null, Dil.T(t.ad)); oy.style.marginLeft = Pt(8); Yanina(al, sol, oy);
            kt.Add(al); return kt;
        }

        VisualElement KupaKapali(int k)
        {
            var kt = KartKutu(16); Dolgu(kt, 12, 12); kt.style.marginBottom = Pt(8); kt.style.flexShrink = 0;
            kt.Add(KupaUst(k, false, Cip("Yakında", PASIF, PASIF_YAZI, null)));
            var al = Yazi(Dil.F("Açılış: {0}. Açıldıktan sonra hep burada kalır.", Dil.T(OzelKupa.T[k].acilisAd)), Y_YARDIM, SOLUK); al.style.marginTop = Pt(8); kt.Add(al); return kt;
        }
        // Ekran turu
        public void TurKupaKaydir(float y) { if (kupaSv != null) kupaSv.scrollOffset = new Vector2(0f, Pt(y)); }
        public int TurKupaOn { get { return kupaOn; } }
    }
}
