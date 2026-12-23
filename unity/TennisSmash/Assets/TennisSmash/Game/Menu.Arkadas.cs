// Arkadaş ekranı (2026-12-22, yol haritası madde 18). Menu'nün parçası: aynı yapı taşları, ayrı dosya (Menu.cs'e dokunan işlerle
// çakışma küçük kalsın). Yerleşim Antrenman ve Görev defteri ekranlarının dili: alt panel, başlık + Kapat, kayan liste.
//  1. Senin tarzın: adın, en sevdiğin vuruş ve yön, "Kodumu gönder" (iOS paylaşım sayfası) ve "Dene" (kendi tarzına karşı maç).
//  2. Kodu yapıştır: panodaki mesajın içinden kodu bulur; sonuç hemen altında yazıyla.
//  3. Kort seçimi ve arkadaş kartları: tarz özeti, aranızdaki skor, Oyna; Sil iki dokunuş ister.
// Bilerek yok: çevrimiçi göstergesi, davet, süre, sıralama: maç eşzamansız, arkadaşın o an oyunda olması gerekmez.
using TennisSmash.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace TennisSmash.Game
{
    public partial class Menu
    {
        public string odulArkadas = "";   // maç sonu kurdelesi (GameRoot.Arkadas.cs)
        static int arkadasKort = 1; int silinecek; string arkadasMesaj = ""; bool arkadasIyi; float arkadasKaydir = -1f; ScrollView arkadasSv; TouchScreenKeyboard adKlavye;

        // Ana ekran satırı: Antrenman, Arkadaş, Görevler eşit genişlikte (Game/MenuGorev.cs çağırır).
        VisualElement ArkadasDugmesi(float yb)
        {
            var a = Ikincil("Arkadaş", D_KUCUK, null, () => { arkadasMesaj = ""; silinecek = 0; Ac(Ekran.Arkadas); }, yb); return a;
        }

        public void ArkadasTemizle() { arkadasMesaj = ""; silinecek = 0; }   // maçtan dönüş: eski ileti kalmasın
        void ArkadasYenile() { if (arkadasSv != null) arkadasKaydir = arkadasSv.scrollOffset.y; Kur(); }

        // Update'ten: klavye kapanınca ad yazılır.
        void ArkadasKare()
        {
            CanliTus(); if (adKlavye == null) return;
            if (adKlavye.status == TouchScreenKeyboard.Status.Visible) return;
            if (adKlavye.status == TouchScreenKeyboard.Status.Done) { Kayit.AD.ad = ArkadasKod.Temizle(adKlavye.text); Kayit.Kaydet(); arkadasMesaj = ""; canliMesaj = ""; }
            adKlavye = null; if (Durum == Ekran.Arkadas) ArkadasYenile(); else CanliYenile();
        }
        void AdYaz() { if (TouchScreenKeyboard.isSupported) adKlavye = TouchScreenKeyboard.Open(Kayit.AD.ad, TouchScreenKeyboardType.Default, false, false, false, false, Dil.T("Adın"), ArkadasKod.AD_MAX); }

        static string TarzSatir(TarzOzet z)
        {
            Vurus v = z.EnSik; int y = Mathf.RoundToInt(100f * z.VurusPay(v));
            return Dil.F("En çok {0} (%{1})", Dil.Kucuk(Dil.T(VurusTablo.Ad(v))), y);
        }
        static string YonSatir(TarzOzet z) { return Dil.F("Forehand {0}, backhand {1}, servis {2}", Dil.T(Tarz.Yon(z, false)), Dil.T(Tarz.Yon(z, true)), Dil.T(Tarz.ServisYon(z))); }

        void ArkadasKur()
        {
            var D = Kayit.AD; var bos = Kutu(); bos.style.flexGrow = 1; bos.style.minHeight = Pt(40); kok.Add(bos);
            var gv = Panel(80f); var ebas = EkranBasi("simge_sohbet", "Arkadaş maçı"); ebas.style.marginBottom = Pt(8); gv.Add(ebas);
            var not = Kutu(true); not.style.marginTop = Pt(4); not.style.marginBottom = Pt(8);
            var bs = Simge("simge_bilgi", 16, ALTIN_P); bs.style.marginRight = Pt(6); not.Add(bs);
            var nl = Yazi("Arkadaşının kayıtlı oyun tarzına karşı oynarsın. Onun o an oyunda olması gerekmez.", Y_DIP, SOLUK); nl.style.flexShrink = 1; not.Add(nl);   // canlı maç kartının altında: cümle kayıtlı tarzı anlatır
            var sv = new ScrollView(ScrollViewMode.Vertical); sv.style.flexGrow = 1; sv.horizontalScrollerVisibility = ScrollerVisibility.Hidden; sv.verticalScrollerVisibility = ScrollerVisibility.Hidden; arkadasSv = sv;
            sv.Add(CanliGiris()); sv.Add(not); sv.Add(BenimTarzim());

            var yp = Birincil("Kodu yapıştır", D_ORTA, "simge_sohbet", KodYapistir); yp.style.marginTop = Pt(2); sv.Add(yp);
            var ym = Yazi(arkadasMesaj.Length > 0 ? arkadasMesaj : "Arkadaşının mesajını kopyala, sonra buraya dokun.", Y_YARDIM, arkadasMesaj.Length == 0 ? SOLUK : arkadasIyi ? LIMON : ALTIN_P, arkadasMesaj.Length > 0);
            ym.style.marginTop = Pt(6); ym.style.marginBottom = Pt(12); ym.style.unityTextAlign = TextAnchor.MiddleCenter; sv.Add(ym);

            var l = D.Gorunen();
            if (l.Count == 0)
            {
                var b = Yazi("Henüz arkadaşın yok. Kodunu gönder, onunkini iste.", Y_YARDIM, SOLUK); b.style.unityTextAlign = TextAnchor.MiddleCenter; b.style.marginBottom = Pt(10); sv.Add(b);
            }
            else
            {
                var kb = Kutu(true); kb.style.justifyContent = Justify.SpaceBetween; kb.style.marginBottom = Pt(6); kb.Add(Yazi("Arkadaşların", Y_GOVDE, KREM, true)); kb.Add(Yazi(Dil.F("{0} / {1}", l.Count, ArkadasDefter.MAX), Y_DIP, SOLUK)); sv.Add(kb);
                foreach (var a in l) sv.Add(ArkadasKart(a));
            }
            if (arkadasKaydir > 0f) { float y = arkadasKaydir; arkadasKaydir = -1f; EventCallback<GeometryChangedEvent> f = null; f = e => { sv.UnregisterCallback(f); sv.scrollOffset = new Vector2(0f, y); }; sv.RegisterCallback(f); }
            gv.Add(sv); kok.Add(gv);
        }

        VisualElement BenimTarzim()
        {
            var D = Kayit.AD; bool var_ = ArkadasKayit.TarzVar, adli = D.ad.Length > 0;
            var k = KartKutu(16); Dolgu(k, 10, 10); k.style.marginBottom = Pt(10); Cerceve(k, 2f, ALTIN_P);
            var ust = Kutu(true); ust.Add(Madalyon(adli ? Dil.Ust(Dil.Ad(D.ad.Substring(0, 1))) : "?", ORMAN, KREM, 42, true));
            var orta = Kutu(); orta.style.flexGrow = 1; orta.style.flexShrink = 1; orta.style.flexBasis = 0; orta.style.marginLeft = Pt(10);
            orta.Add(Yazi(adli ? Dil.Ad(D.ad) : "Senin tarzın", Y_GOVDE, KREM, true));
            var z = var_ ? D.tarz.Ozet() : null;
            orta.Add(Yazi(var_ ? TarzSatir(z) : "Tarzın ilk maçından sonra kaydedilir.", Y_DIP, SOLUK)); ust.Add(orta);
            var ab = Ikincil(adli ? "Adı değiştir" : "Adını yaz", D_KUCUK, null, AdYaz, Y_YARDIM); ab.style.marginLeft = Pt(6); Dolgu(ab, 0, 10); ust.Add(ab); k.Add(ust);
            if (!var_) return k;
            var ys = Yazi(YonSatir(z), Y_DIP, SOLUK); ys.style.marginTop = Pt(6); k.Add(ys);
            var kt = Yazi("Kort", Y_YARDIM, KREM, true); kt.style.marginTop = Pt(8); kt.style.marginBottom = Pt(4); k.Add(kt);
            k.Add(Secici(new[] { Dil.Zemin("Toprak"), Dil.Zemin("Sert"), Dil.Zemin("Çim") }, arkadasKort, i => { arkadasKort = i; ArkadasYenile(); }));
            var dg = Kutu(true); dg.style.marginTop = Pt(10);
            var gn = Ikincil("Kodumu gönder", D_KUCUK, null, () => { if (Kayit.AD.ad.Length == 0) { Mesaj("Önce adını yaz, arkadaşın seni tanısın.", false); return; } ArkadasKayit.Gonder(); }, Y_YARDIM);
            gn.style.flexGrow = 1; gn.style.flexBasis = 0; gn.style.flexShrink = 1; gn.style.marginRight = Pt(8); Dolgu(gn, 0, 6); dg.Add(gn);
            var dn = Ikincil("Tarzını dene", D_KUCUK, null, KendinleOyna, Y_YARDIM); dn.style.flexGrow = 1; dn.style.flexBasis = 0; dn.style.flexShrink = 1; Dolgu(dn, 0, 6); dg.Add(dn);
            k.Add(dg); return k;
        }
        void KendinleOyna() { var kd = ArkadasKayit.KendiKod(); if (kd.ad.Length == 0) kd.ad = Dil.T("Sen"); root.ArkadasOyna(new Arkadas { kod = kd }, arkadasKort, true); }

        VisualElement ArkadasKart(Arkadas a)
        {
            var z = a.kod.tarz; string ad = a.kod.ad.Length > 0 ? Dil.Ad(a.kod.ad) : Dil.T("Arkadaş");
            var k = KartKutu(16); Dolgu(k, 10, 10); k.style.marginBottom = Pt(8);
            var ust = Kutu(true); ust.Add(Madalyon(Dil.Ust(Dil.Ad(ad.Substring(0, 1))), RAKIP_RENK, KREM, 42, a.yen > a.gal));
            var orta = Kutu(); orta.style.flexGrow = 1; orta.style.flexShrink = 1; orta.style.flexBasis = 0; orta.style.marginLeft = Pt(10);
            orta.Add(Yazi(ad, Y_GOVDE, KREM, true)); orta.Add(Yazi(Dil.F("Seviye {0}", a.kod.seviye), Y_DIP, SOLUK)); ust.Add(orta);
            var sag = Kutu(); sag.style.alignItems = Align.FlexEnd; sag.style.flexShrink = 0; sag.style.marginLeft = Pt(6);
            sag.Add(Yazi(a.Oynanan > 0 ? Dil.F("Aranızda {0}–{1}", a.gal, a.yen) : "İlk karşılaşma", Y_YARDIM, a.Oynanan > 0 ? KREM : SOLUK, a.Oynanan > 0));
            if (a.sonBen >= 0) sag.Add(Yazi(Dil.F("Son maç {0}–{1}", a.sonBen, a.sonO), Y_DIP, SOLUK)); ust.Add(sag); k.Add(ust);
            var ts = Yazi(TarzSatir(z), Y_DIP, SOLUK); ts.style.marginTop = Pt(6); k.Add(ts); k.Add(Yazi(YonSatir(z), Y_DIP, SOLUK));
            var dg = Kutu(true); dg.style.marginTop = Pt(8); bool sor = silinecek == a.kod.kimlik && silinecek != 0;
            var oy = Birincil("Oyna", D_KUCUK, "simge_oyna", () => root.ArkadasOyna(a, arkadasKort, false), Y_GOVDE); oy.style.flexGrow = 1; oy.style.flexShrink = 1; oy.style.marginRight = Pt(8); dg.Add(oy);
            var sl = Ikincil(sor ? "Emin misin?" : "Sil", D_KUCUK, null, () => { if (!sor) silinecek = a.kod.kimlik; else { silinecek = 0; Kayit.AD.Sil(a); Kayit.Kaydet(); } ArkadasYenile(); }, Y_YARDIM); dg.Add(sl);
            k.Add(dg); return k;
        }

        void Mesaj(string s, bool iyi) { arkadasMesaj = s; arkadasIyi = iyi; ArkadasYenile(); }
        void KodYapistir() { Arkadas kim; EkleMesaj(ArkadasKayit.Yapistir(out kim), kim); }
        void EkleMesaj(ArkadasDefter.EkleSonuc s, Arkadas kim)
        {
            string ad = kim != null && kim.kod.ad.Length > 0 ? Dil.Ad(kim.kod.ad) : Dil.T("Arkadaş"); silinecek = 0;
            switch (s)
            {
                case ArkadasDefter.EkleSonuc.Eklendi: Mesaj(Dil.F("{0} eklendi. Hazır olunca Oyna'ya dokun.", ad), true); break;
                case ArkadasDefter.EkleSonuc.Yenilendi: Mesaj(Dil.F("{0} için yeni tarz kaydedildi.", ad), true); break;
                case ArkadasDefter.EkleSonuc.Ayni: Mesaj(Dil.F("{0} zaten listende.", ad), true); break;
                case ArkadasDefter.EkleSonuc.Eski: Mesaj(Dil.F("{0} için daha yeni bir kod kayıtlı.", ad), true); break;
                case ArkadasDefter.EkleSonuc.Kendin: Mesaj("Bu senin kodun. Arkadaşının gönderdiğini kopyala.", false); break;
                case ArkadasDefter.EkleSonuc.Bozuk: Mesaj("Kod eksik ya da değişmiş. Mesajın tamamını kopyala.", false); break;
                case ArkadasDefter.EkleSonuc.YeniSurum: Mesaj("Bu kod oyunun daha yeni sürümünden. Oyunu güncelle.", false); break;
                case ArkadasDefter.EkleSonuc.Dolu: Mesaj("Listen dolu. Yer açmak için bir arkadaşını sil.", false); break;
                default: Mesaj("Kopyaladığın metinde kod yok.", false); break;
            }
        }
        // Ekran turu: panoya dokunmadan kod ekler ve listeyi sona kaydırır.
        public void TurKodEkle(string metin) { Arkadas kim; EkleMesaj(ArkadasKayit.Ekle(metin, out kim), kim); }
        public void TurArkadasKaydir(float y) { if (arkadasSv != null) arkadasSv.scrollOffset = new Vector2(0f, Pt(y)); }
    }
}
