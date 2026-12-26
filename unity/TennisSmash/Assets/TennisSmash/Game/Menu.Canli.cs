// Canlı maç ekranı (2026-12-23, yol haritası madde 18; akış GameRoot.Canli.cs). Arkadaş ekranındaki "Canlı maç" kartından açılır.
//  • Boşta: kort, "Arkadaşını davet et" (Game Center daveti), "Oda kur" ve "Odaya katıl" (beş haneli kod, mesajla gönderilir).
//  • Beklerken: tek kart: ne beklendiği, oda kodu, kodu gönder, Vazgeç. Ekrandan çıkmak da vazgeçmektir (yazıyla söylenir).
//  • Maç içinde açılan panel (duraklat düğmesi) canlı maçta oyunu durdurmaz ve bunu yazar; maç sonunda rövanş düğmesi iki
//    tarafın durumunu yazıyla gösterir (bekleniyor, istiyor, ayrıldı).
// Bilerek yok: çevrimiçi arkadaş listesi, yabancıyla eşleşme, sıralama, süreli davet.
using TennisSmash.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace TennisSmash.Game
{
    public partial class Menu
    {
        public string canliMesaj = "";        // son denemenin sonucu (GameRoot.Canli.cs yazar)
        public bool duraklatCanli;            // duraklat paneli canlı maçın üstünde
        public int CanliKort { get { return arkadasKort; } }
        TouchScreenKeyboard kodKlavye; VisualElement canliRovKutu; Label canliNokta; float canliNoktaT;

        VisualElement CanliGiris()
        {
            var k = KartKutu(16); k.style.flexDirection = FlexDirection.Row; k.style.alignItems = Align.Center; Dolgu(k, 12, 12); k.style.marginBottom = Pt(16);
            var sm = Simge("simge_kure", 30, ALTIN_P); sm.style.marginRight = Pt(8); k.Add(sm);
            var orta = Kutu(); orta.style.flexGrow = 1; orta.style.flexShrink = 1; orta.style.flexBasis = 0;
            orta.Add(Yazi("Canlı maç", Y_GOVDE, KREM, true)); orta.Add(Yazi("Arkadaşınla aynı anda oyna", Y_DIP, SOLUK)); k.Add(orta);
            var ac = Birincil("Aç", D_KUCUK, null, () => { canliMesaj = ""; Ac(Ekran.Canli); }, Y_YARDIM); ac.style.marginLeft = Pt(8); ac.style.minWidth = Pt(76); Yanina(k, orta, ac); return k;
        }

        void CanliKur()
        {
            var bos = Kutu(); bos.style.flexGrow = 1; bos.style.minHeight = Pt(40); kok.Add(bos);
            var gv = Panel(72f); gv.Add(EkranBasi("simge_kure", "Canlı maç"));
            var sv = new ScrollView(ScrollViewMode.Vertical); sv.style.flexGrow = 1; sv.style.marginTop = Pt(8); sv.horizontalScrollerVisibility = ScrollerVisibility.Hidden; sv.verticalScrollerVisibility = ScrollerVisibility.Hidden;
            canliNokta = null; if (root.CanliFaz == GameRoot.CanliAsama.Yok) CanliBosta(sv); else CanliBekle(sv);
            gv.Add(sv); kok.Add(gv);
        }
        static Label Aciklama(string s, float ust, float alt, bool orta = false)
        { var l = Yazi(s, Y_DIP, SOLUK); l.style.marginTop = Pt(ust); l.style.marginBottom = Pt(alt); if (orta) l.style.unityTextAlign = TextAnchor.MiddleCenter; return l; }

        void CanliBosta(VisualElement sv)
        {
            sv.Add(Aciklama("Arkadaşınla aynı anda, aynı kortta oynarsın. Güçleriniz eşitlenir.", 0, 12));
            if (canliMesaj.Length > 0)
            {
                var u = Kutu(true); u.style.backgroundColor = KOYU; Kose(u, 16); Cerceve(u, 1.5f, CERCEVE); Dolgu(u, 12, 12); u.style.marginBottom = Pt(12);
                var us = Simge("simge_uyari", 22, ALTIN_P); us.style.marginRight = Pt(8); u.Add(us); var ul = Yazi(canliMesaj, Y_YARDIM, KREM); ul.style.flexShrink = 1; u.Add(ul); sv.Add(u);
            }
            var kt = Yazi("Kort", Y_YARDIM, KREM, true); kt.style.marginBottom = Pt(4); sv.Add(kt);
            sv.Add(Secici(new[] { Dil.Zemin("Toprak"), Dil.Zemin("Sert"), Dil.Zemin("Çim") }, arkadasKort, i => { arkadasKort = i; Kur(); }));
            sv.Add(Aciklama("Kortu daveti gönderen ya da odayı kuran seçer.", 4, 12));
            sv.Add(Birincil("Arkadaşını davet et", D_BUYUK, "simge_sohbet", () => { if (CanliAdli()) root.CanliDavet(); }, Y_BASLIK3));
            sv.Add(Aciklama("Davet Game Center'dan gider.", 4, 12, true));
            var dg = Kutu(true); if (buyuk) { dg.style.flexDirection = FlexDirection.Column; dg.style.alignItems = Align.Stretch; }
            var ku = Ikincil("Oda kur", D_ORTA, null, () => { if (CanliAdli()) root.CanliOdaKur(); }); ku.style.flexGrow = 1; if (buyuk) ku.style.marginBottom = Pt(8); else { ku.style.flexBasis = 0; ku.style.flexShrink = 1; ku.style.marginRight = Pt(8); } Dolgu(ku, 0, 8); dg.Add(ku);
            var ka = Ikincil("Odaya katıl", D_ORTA, null, () => { if (CanliAdli()) KodYaz(); }); ka.style.flexGrow = 1; if (!buyuk) { ka.style.flexBasis = 0; ka.style.flexShrink = 1; } Dolgu(ka, 0, 8); dg.Add(ka); sv.Add(dg);
            sv.Add(Aciklama("Oda kurunca bir kod çıkar. Kodu mesajla gönder, arkadaşın yazınca maç başlar.", 4, 8, true));
        }
        bool CanliAdli() { if (Kayit.AD.ad.Length > 0) return true; canliMesaj = "Önce adını yaz, arkadaşın seni tanısın."; Kur(); AdYaz(); return false; }

        void CanliBekle(VisualElement sv)
        {
            var f = root.CanliFaz; var k = KartKutu(16); Dolgu(k, 16, 16); k.style.alignItems = Align.Center; k.style.marginTop = Pt(4);
            bool oda = f == GameRoot.CanliAsama.OdaKur;
            string b = oda ? "Oda kodu" : f == GameRoot.CanliAsama.Giris ? "Game Center'a bağlanılıyor" : f == GameRoot.CanliAsama.OdaAra ? Dil.F("{0} numaralı oda aranıyor", root.CanliKod)
                : f == GameRoot.CanliAsama.Baglaniyor ? "Davet kabul edildi, bağlanılıyor" : f == GameRoot.CanliAsama.Tanisma ? "Arkadaşın bulundu, maç kuruluyor" : "Arkadaşın bekleniyor";
            var bl = Yazi(b, Y_GOVDE, oda ? SOLUK : KREM, true); bl.style.unityTextAlign = TextAnchor.MiddleCenter; k.Add(bl);
            if (oda)
            {
                var kd = Parlak(root.CanliKod.ToString(), 52, KREM, 2f); kd.style.letterSpacing = Pt(8); k.Add(kd);
                var an = Aciklama("Arkadaşın Canlı maç ekranında Odaya katıl'a dokunup bu kodu yazsın.", 4, 0, true); k.Add(an);
            }
            canliNokta = Yazi("Bekleniyor", Y_YARDIM, LIMON, true); canliNokta.style.marginTop = Pt(12); k.Add(canliNokta); canliNoktaT = 0f; sv.Add(k);
            if (oda) { var gn = Birincil("Kodu gönder", D_BUYUK, "simge_sohbet", () => ArkadasKayit.OdaGonder(root.CanliKod), Y_BASLIK3); gn.style.marginTop = Pt(12); sv.Add(gn); }
            var vz = Ikincil("Vazgeç", D_ORTA, null, () => root.CanliIptal()); vz.style.marginTop = Pt(12); sv.Add(vz);
            sv.Add(Aciklama("Bu ekrandan çıkarsan bekleme biter.", 8, 8, true));
        }
        public void CanliYenile() { if (Durum == Ekran.Canli) Kur(); }

        void KodYaz() { if (TouchScreenKeyboard.isSupported) kodKlavye = TouchScreenKeyboard.Open("", TouchScreenKeyboardType.NumberPad, false, false, false, false, Dil.T("Oda kodu"), 5); }
        public void KodYazildi(string s)
        { int kod = Canli.OdaOku(s); if (kod < 0) { canliMesaj = "Oda kodu beş rakamdır. Arkadaşının gönderdiği kodu yaz."; CanliYenile(); return; } root.CanliOdaKatil(kod); }

        // Update'ten (ArkadasKare): klavye ve bekleme noktaları.
        void CanliTus()
        {
            if (kodKlavye != null && kodKlavye.status != TouchScreenKeyboard.Status.Visible)
            { bool tamam = kodKlavye.status == TouchScreenKeyboard.Status.Done; string s = kodKlavye.text; kodKlavye = null; if (tamam && Durum == Ekran.Canli) KodYazildi(s); }
            if (canliNokta == null || Durum != Ekran.Canli || Kamera.HareketAzalt) return;
            int o = (int)(canliNoktaT / .5f) % 4; canliNoktaT += Saat.Dt; int n = (int)(canliNoktaT / .5f) % 4; if (n != o) canliNokta.text = Dil.T("Bekleniyor") + NOKTA[n];
        }
        static readonly string[] NOKTA = { "", ".", "..", "..." };

        // Maç sonu paneli: RÖVANŞ düğmesinin yeri. Durum değişince yalnız bu kutu yenilenir (ödül çubuğu yeniden dolmasın).
        VisualElement CanliRovansKutu() { canliRovKutu = Kutu(); canliRovKutu.style.marginTop = Pt(12); CanliRovansDoldur(); return canliRovKutu; }
        public void CanliRovansYenile() { if (canliRovKutu != null && Durum == Ekran.Odul) CanliRovansDoldur(); }
        void CanliRovansDoldur()
        {
            canliRovKutu.Clear(); int d = root.CanliRovansDurum;
            if (d == 2) { var l = Yazi(Dil.F("{0} rövanş istiyor", rakip), Y_GOVDE, LIMON, true); l.style.unityTextAlign = TextAnchor.MiddleCenter; l.style.marginBottom = Pt(8); canliRovKutu.Add(l); }
            if (d == 1) canliRovKutu.Add(Pasif("Arkadaşın bekleniyor", D_ANA, null, Y_BASLIK3));
            else if (d == 3) canliRovKutu.Add(Pasif("Arkadaşın ayrıldı", D_ANA, null, Y_BASLIK3));
            else canliRovKutu.Add(Birincil("RÖVANŞ", D_ANA, "simge_oyna", () => { if (YenidenIstendi != null) YenidenIstendi(); }, Y_BASLIK2));
        }

        // Canlı maçta duraklat düğmesinin paneli: maç arkada sürer, bunu başlık söyler.
        void CanliPanelKur(VisualElement kt)
        {
            var sm = Simge("simge_kure", 40, KREM); sm.style.alignSelf = Align.Center; kt.Add(sm);
            var b = Parlak("Maç sürüyor", kisa ? 32 : 38, KREM, 2f); b.style.alignSelf = Align.Center; kt.Add(b);
            var sk = Yazi("Canlı maçta oyun durmaz.", Y_GOVDE, KREM); sk.style.unityTextAlign = TextAnchor.MiddleCenter; sk.style.marginTop = Pt(4); sk.style.marginBottom = Pt(16); kt.Add(sk);
            kt.Add(Birincil("Maça dön", D_BUYUK, "simge_oyna", () => { if (SurdurIstendi != null) SurdurIstendi(); }, Y_BASLIK3));
            var ck = Ikincil("Maçtan çık", D_ORTA, "simge_cikis", () => { if (CikIstendi != null) CikIstendi(); }); ck.style.marginTop = Pt(12); kt.Add(ck);
            var uy = Kutu(true); uy.style.marginTop = Pt(16); uy.style.backgroundColor = KOYU; Kose(uy, 16); Cerceve(uy, 1.5f, CERCEVE); Dolgu(uy, 12, 12);
            var us = Simge("simge_uyari", 26, ALTIN_P); us.style.marginRight = Pt(8); uy.Add(us);
            var not = Yazi("Çıkarsan maç yarım kalır. Kimseye galibiyet ya da yenilgi yazılmaz.", Y_YARDIM, KREM); not.style.flexShrink = 1; uy.Add(not); kt.Add(uy);
        }
    }
}
