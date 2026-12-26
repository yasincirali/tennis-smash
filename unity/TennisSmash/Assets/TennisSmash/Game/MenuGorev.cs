// Görev defteri ekranı ve ana ekran / maç sonu bağlantıları (2026-12-19, yasin: yol haritası 1. madde "Görev defteri ve Game
// Center: süresi dolmayan hedefler ve sıralama"). Menu.cs'in parçası (partial): aynı yapı taşları ve renkler, ayrı dosya ki
// aynı anda Menu.cs'e dokunan işlerle çakışma küçük kalsın.
// Yerleşim (Gelişim yolu ve Dünya turu ekranlarının dili): alt panel, başlık + Kapat, tek satır kural notu ("süresi dolmaz"),
// kayan liste. Her görev zinciri bir kart: solda simge dairesi, ortada hedef cümlesi, kademe ve ilerleme çubuğu, sağda ödül.
// Hedefe ulaşılmışsa kart altın çerçeveli, altta "Topla" düğmesi (ödül + tutar yazılı); tamamlanmış zincir onaylı ve
// listenin sonunda. Listenin altında Game Center kartı: giriş varsa Sıralama ve Başarımlar düğmeleri, yoksa nedeni yazıyla.
// Bilerek yok: süre, geri sayım, "bugün", kırmızı uyarı. Ödül toplanınca liste aynı kaydırma yerinde yeniden kurulur.
using TennisSmash.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace TennisSmash.Game
{
    public partial class Menu
    {
        public int gorevYeni;          // GameRoot yazar: bu maçla hazır olan görev sayısı (maç sonu paneli satırı)
        static float gorevKaydir = -1f; // Topla'dan sonra liste aynı yerde kalsın
        ScrollView gorevSv;

        // Toplanmayı bekleyen görev ödülü sayısı; üst bardaki Görevler hapında rozet (2026-12-20: ilk adımın ödülü de sayılır).
        // 2026-12-26: "Antrenman, Arkadaş, Görevler" satırı kalktı (Menu.cs OynaAltKur). Rozet altın: altın yalnız ödülde kullanılır.
        static int GorevHazirAdet { get { return Kayit.G.HazirAdet + Kayit.A.HazirAdet; } }
        static void GorevRozeti(VisualElement e, bool kosede = false)
        {
            float bk = Mathf.Min(yaziK, 1.2f);   // üst bar gibi en çok %20 büyür
            int hazir = GorevHazirAdet; if (hazir <= 0) return;
            var rz = Kutu(); rz.style.minWidth = rz.style.height = Pt(22 * bk); Kose(rz, 12 * bk); rz.style.backgroundColor = ALTIN_P; rz.style.marginLeft = Pt(kosede ? 0 : 8);
            rz.style.alignItems = Align.Center; rz.style.justifyContent = Justify.Center; rz.style.flexShrink = 0; Dolgu(rz, 0, 4);
            if (kosede) { rz.style.position = Position.Absolute; rz.style.left = Pt(16); rz.style.top = Pt(-8); }
            var rs = Yazi(hazir.ToString(), Y_DIP, ORMAN, true); rs.style.fontSize = Pt(Y_DIP * bk); rs.style.unityTextAlign = TextAnchor.MiddleCenter; rs.style.whiteSpace = WhiteSpace.NoWrap; rz.Add(rs); e.Add(rz); Erisim.Isle(rz, ErisimRol.Metin).ad = Dil.F("{0} ödül hazır", hazir);
        }

        void GorevKur()
        {
            var G = Kayit.G;
            var bos = Kutu(); bos.style.flexGrow = 1; bos.style.minHeight = Pt(40); kok.Add(bos);
            var gv = Panel(76f);
            gv.Add(EkranBasi("simge_onay", "Görev defteri"));
            var not = Kutu(true); not.style.marginTop = Pt(8); not.style.marginBottom = Pt(8);
            var bs = Simge("simge_bilgi", 16, ALTIN_P); bs.style.marginRight = Pt(8); not.Add(bs);
            var nl = Yazi("Görevlerin süresi dolmaz. Ödülün sen alana kadar bekler.", Y_DIP, SOLUK); nl.style.flexShrink = 1; not.Add(nl); gv.Add(not); HepsiniToplaDugmesi(gv);
            var sv = new ScrollView(ScrollViewMode.Vertical); sv.style.flexGrow = 1; sv.horizontalScrollerVisibility = ScrollerVisibility.Hidden; sv.verticalScrollerVisibility = ScrollerVisibility.Hidden;
            gorevSv = sv;
            // 2026-12-20 (Core/IlkAdim.cs): yol bitene kadar listenin başında İlk adımlar kartı; son ödül alınınca bir kez "tamam" kartı.
            if (!Kayit.A.Bitti) sv.Add(IlkKart()); else if (ilkBittiGoster) { ilkBittiGoster = false; sv.Add(IlkBittiKart()); }
            // Sıra: kayıt sırası, tamamlanan zincirler sona (açık hedefler üstte kalsın; sıra oyuncu toplayınca zıplamaz, yalnız
            // üçüncü kademe alınınca o kart sona iner).
            for (int tur = 0; tur < 2; tur++)
                for (int i = 0; i < Gorev.N; i++) if (G.Tamam(i) == (tur == 1)) sv.Add(GorevKart(i));
            sv.Add(OyunMerkeziKart());
            if (gorevKaydir > 0f) { float y = gorevKaydir; gorevKaydir = -1f; EventCallback<GeometryChangedEvent> f = null; f = e => { sv.UnregisterCallback(f); sv.scrollOffset = new Vector2(0f, y); }; sv.RegisterCallback(f); }
            gv.Add(sv); kok.Add(gv);
        }

        // Hepsini topla (2026-12-26, tasarım bulguları 7. madde: üç ödül hazırken üç eşit limon düğme vardı). İki ve daha çok hazır ödülde
        // listenin üstünde tek ana düğme; satırlardaki Topla krem kalır, isteyen tek tek toplar. Bir geçişte her hazır ödül bir kez alınır:
        // bir görevin yeni kademesi de hazırsa düğme yeni toplamla durur.
        void HepsiniToplaDugmesi(VisualElement gv)
        {
            if (GorevHazirAdet < 2) return; int t = Kayit.A.Hazir ? IlkAdim.T[Kayit.A.Sira].odul : 0;
            for (int i = 0; i < Gorev.N; i++) if (Kayit.G.Hazir(i)) t += Kayit.G.Odul(i);
            var d = Birincil(Dil.F("Hepsini topla: {0} top", Bin(t)), D_ORTA, "top", HepsiniTopla, Y_GOVDE); d.style.marginBottom = Pt(12); gv.Add(d);
        }
        public void HepsiniTopla()
        {
            bool aldi = false; if (Kayit.A.Hazir && Kayit.IlkAl() > 0) { aldi = true; if (Kayit.A.Bitti) ilkBittiGoster = true; }
            for (int i = 0; i < Gorev.N; i++) if (Kayit.G.Hazir(i) && Kayit.GorevAl(i) > 0) aldi = true;
            if (!aldi) return; root.His_Satin(); OyunMerkezi.Gonder(); if (gorevSv != null) gorevKaydir = gorevSv.scrollOffset.y; Kur();
        }
        // Satırdaki Topla: tek hazır ödülde ekranın ana düğmesi (limon), birden çoksa krem.
        static VisualElement ToplaDugmesi(int top, System.Action tik)
        { string s = Dil.F("Topla: {0} top", top); var d = GorevHazirAdet > 1 ? Ikincil(s, D_KUCUK, "top", tik, Y_YARDIM) : Birincil(s, D_KUCUK, "top", tik, Y_YARDIM); d.style.marginTop = Pt(8); return d; }

        VisualElement GorevKart(int i)
        {
            var G = Kayit.G; var t = Gorev.T[i]; bool hazir = G.Hazir(i), tamam = G.Tamam(i);
            var k = Kutu(); k.style.backgroundColor = hazir ? KART_SEC : KART; Kose(k, 16); Dolgu(k, 12, 12); k.style.marginBottom = Pt(8);
            Cerceve(k, hazir ? 2.5f : 1.5f, hazir ? ALTIN_P : CERCEVE);
            var ust = Kutu(true); ust.style.alignItems = Align.Center;
            var sd = Kutu(); sd.style.width = sd.style.height = Pt(42); Kose(sd, 21); sd.style.backgroundColor = tamam ? LIMON : KOYU; sd.style.alignItems = Align.Center; sd.style.justifyContent = Justify.Center; sd.style.flexShrink = 0; sd.style.marginRight = Pt(12);
            Cerceve(sd, 1.5f, tamam ? LIMON : hazir ? ALTIN_P : CERCEVE); sd.Add(Simge(tamam ? "simge_onay" : t.simge, 24, tamam ? LIMON_YAZI : hazir ? ALTIN_P : KREM)); ust.Add(sd);
            var orta = Kutu(); orta.style.flexGrow = 1; orta.style.flexShrink = 1; orta.style.flexBasis = 0;
            // Tamamlanan zincir son kademenin cümlesini gösterir ("100 ace at"), soluk değil: kazanılmış bir şey.
            orta.Add(Yazi(Dil.F(t.kalip, G.Hedef(i)), Y_GOVDE, KREM, true));
            int kademe = Mathf.Min(G.alinan[i] + 1, Gorev.KADEME);
            var bl = Kutu(true); bl.style.justifyContent = Justify.SpaceBetween; bl.style.marginTop = Pt(4); if (buyuk) bl.style.flexWrap = Wrap.Wrap;
            bl.Add(Yazi(tamam ? "Tamamlandı" : Dil.F("Kademe {0} / {1}", kademe, Gorev.KADEME), Y_DIP, tamam ? LIMON : SOLUK, tamam));
            if (!tamam) { var sy = Yazi(Bin(Mathf.Min(G.sayac[i], G.Hedef(i))) + " / " + Bin(G.Hedef(i)), Y_DIP, hazir ? ALTIN_P : SOLUK, true); sy.style.whiteSpace = WhiteSpace.NoWrap; sy.style.marginLeft = Pt(8); bl.Add(sy); }
            orta.Add(bl);
            if (!tamam) { var c = Cubuk(G.Oran(i), 7, hazir ? ALTIN_P : LIMON); c.style.marginTop = Pt(4); orta.Add(c); }
            ust.Add(orta);
            if (!tamam)
            {   // ödül tutarı sağda, her kartta aynı yerde (Gelişim yolu satırı gibi)
                var od = Kutu(true); od.style.flexShrink = 0; od.style.marginLeft = Pt(12); od.Add(TopSimge(14)); od.Add(Yazi("+" + G.Odul(i), Y_YARDIM, hazir ? ALTIN_P : KREM, true)); Yanina(ust, orta, od);
            }
            k.Add(ust);
            // Hedefe ulaşıldı: kartın altında tam genişlik düğme (dar ekranda hedef cümlesine yer kalsın diye yanda değil).
            if (hazir)
            {
                int ii = i;
                k.Add(ToplaDugmesi(G.Odul(i), () => GorevTopla(ii)));
            }
            return k;
        }
        void GorevTopla(int i)
        {
            if (Kayit.GorevAl(i) <= 0) return;
            root.His_Satin(); OyunMerkezi.Gonder();
            if (gorevSv != null) gorevKaydir = gorevSv.scrollOffset.y;
            Kur();
        }

        VisualElement OyunMerkeziKart()
        {
            var k = KartKutu(16); Dolgu(k, 12, 12); k.style.marginTop = Pt(4); k.style.marginBottom = Pt(12);
            var bas = Kutu(true); var sm = Simge("simge_kupa", 20, ALTIN_P); sm.style.marginRight = Pt(8); bas.Add(sm);
            bas.Add(Baslik("Game Center", Y_BASLIK3, KREM)); k.Add(bas);
            string ac = OyunMerkezi.Gorunur ? "Toplam galibiyetin ve en uzun rallin Game Center sıralamasına gider."
                : OyunMerkezi.Destekli ? "Game Center'a giriş yapılmadı. iPhone Ayarlar'ından Game Center'a girebilirsin."
                : "Game Center yalnız iPhone ve iPad'de açılır.";
            var al = Yazi(ac, Y_YARDIM, SOLUK); al.style.marginTop = Pt(4); k.Add(al);
            var rk = Yazi(Dil.F("En uzun rallin: {0} vuruş", Kayit.G.enUzunRalli), Y_YARDIM, KREM, true); rk.style.marginTop = Pt(8); k.Add(rk);
            if (OyunMerkezi.Gorunur)
            {
                var sat = Kutu(true); sat.style.marginTop = Pt(12); if (buyuk) { sat.style.flexDirection = FlexDirection.Column; sat.style.alignItems = Align.Stretch; }
                var s1 = Ikincil("Sıralama", D_KUCUK, "simge_istatistik", OyunMerkezi.SiralamaGoster, Y_YARDIM); s1.style.flexGrow = 1; if (buyuk) s1.style.marginBottom = Pt(8); else { s1.style.flexBasis = 0; s1.style.flexShrink = 1; s1.style.marginRight = Pt(8); } sat.Add(s1);
                var s2 = Ikincil("Başarımlar", D_KUCUK, "simge_yildiz", OyunMerkezi.BasarimGoster, Y_YARDIM); s2.style.flexGrow = 1; if (!buyuk) { s2.style.flexBasis = 0; s2.style.flexShrink = 1; } sat.Add(s2);
                k.Add(sat);
            }
            return k;
        }

        // ---------- İlk adımlar (2026-12-20, yol haritası madde 4, Core/IlkAdim.cs) ----------
        // Kart: başlık + "3 / 8", sekiz bölmeli şerit (alınan limon, sıradaki altın, sonrakiler koyu; anlam ayrıca sayıda), sıradaki
        // adımın simgesi, cümlesi ve tek satır nasıl yapılır, sağda ödül. Hazırsa altın çerçeve ve tam genişlik Topla düğmesi
        // (görev kartıyla aynı dil). En altta yolun sonundaki ödül yazıyla. Bilerek yok: süre, gün, "bugün", kilitli adım listesi.
        static bool ilkBittiGoster;
        VisualElement IlkKart()
        {
            var A = Kayit.A; int i = A.Sira; var t = IlkAdim.T[i]; bool hazir = A.Hazir;
            var k = Kutu(); k.style.backgroundColor = hazir ? KART_SEC : KART; Kose(k, 16); Dolgu(k, 12, 12); k.style.marginBottom = Pt(12);
            Cerceve(k, hazir ? 2.5f : 1.5f, hazir ? ALTIN_P : CERCEVE);
            var bas = Kutu(true); bas.style.alignItems = Align.Center; bas.style.justifyContent = Justify.SpaceBetween;
            var bs = Kutu(true); bs.style.alignItems = Align.Center; bs.style.flexShrink = 1;
            var sm = Simge("simge_yildiz", 20, ALTIN_P); sm.style.marginRight = Pt(8); bs.Add(sm);
            var bl = Baslik("İlk adımlar", Y_BASLIK3, KREM); bl.style.flexShrink = 1; bs.Add(bl); bas.Add(bs);
            var sy = Yazi(Dil.F("{0} / {1}", A.alinan, IlkAdim.N), Y_YARDIM, SOLUK, true); sy.style.whiteSpace = WhiteSpace.NoWrap; sy.style.marginLeft = Pt(8); bas.Add(sy);
            k.Add(bas);
            var ser = Kutu(true); ser.style.marginTop = Pt(8); ser.style.marginBottom = Pt(8);
            for (int j = 0; j < IlkAdim.N; j++)
            {
                var b = Kutu(); b.style.flexGrow = 1; b.style.flexBasis = 0; b.style.height = Pt(6); Kose(b, 3); if (j < IlkAdim.N - 1) b.style.marginRight = Pt(4);
                b.style.backgroundColor = j < A.alinan ? LIMON : j == A.alinan ? ALTIN_P : KOYU; ser.Add(b);
            }
            k.Add(ser);
            var ust = Kutu(true); ust.style.alignItems = Align.Center;
            var sd = Kutu(); sd.style.width = sd.style.height = Pt(42); Kose(sd, 21); sd.style.backgroundColor = KOYU; sd.style.alignItems = Align.Center; sd.style.justifyContent = Justify.Center; sd.style.flexShrink = 0; sd.style.marginRight = Pt(12);
            Cerceve(sd, 1.5f, hazir ? ALTIN_P : CERCEVE); sd.Add(Simge(hazir ? "simge_onay" : t.simge, 24, ALTIN_P)); ust.Add(sd);
            var orta = Kutu(); orta.style.flexGrow = 1; orta.style.flexShrink = 1; orta.style.flexBasis = 0;
            var cl = Yazi(t.cumle, Y_GOVDE, KREM, true); cl.style.whiteSpace = WhiteSpace.Normal; orta.Add(cl);
            var il = Yazi(hazir ? "Tamamlandı, ödülün seni bekliyor" : t.ipucu, Y_DIP, hazir ? ALTIN_P : SOLUK, hazir); il.style.whiteSpace = WhiteSpace.Normal; il.style.marginTop = Pt(4); orta.Add(il);
            ust.Add(orta);
            var od = Kutu(true); od.style.flexShrink = 0; od.style.marginLeft = Pt(12); od.Add(TopSimge(14)); od.Add(Yazi("+" + t.odul, Y_YARDIM, hazir ? ALTIN_P : KREM, true)); Yanina(ust, orta, od);
            k.Add(ust);
            if (hazir) k.Add(ToplaDugmesi(t.odul, IlkTopla));
            var son = Kutu(true); son.style.alignItems = Align.Center; son.style.marginTop = Pt(8);
            var rs = Simge("simge_raket", 14, ALTIN_P); rs.style.marginRight = Pt(4); son.Add(rs);
            var sl = Yazi("Yolun sonunda Altın raket senin", Y_DIP, SOLUK); sl.style.flexShrink = 1; sl.style.whiteSpace = WhiteSpace.Normal; son.Add(sl);
            k.Add(son);
            return k;
        }
        VisualElement IlkBittiKart()
        {
            var k = Kutu(true); k.style.backgroundColor = KART_SEC; Kose(k, 16); Dolgu(k, 12, 12); k.style.marginBottom = Pt(12); k.style.alignItems = Align.Center; Cerceve(k, 2.5f, ALTIN_P);
            var sd = Kutu(); sd.style.width = sd.style.height = Pt(42); Kose(sd, 21); sd.style.backgroundColor = LIMON; sd.style.alignItems = Align.Center; sd.style.justifyContent = Justify.Center; sd.style.flexShrink = 0; sd.style.marginRight = Pt(12);
            sd.Add(Simge("simge_onay", 24, LIMON_YAZI)); k.Add(sd);
            var orta = Kutu(); orta.style.flexGrow = 1; orta.style.flexShrink = 1; orta.style.flexBasis = 0;
            orta.Add(Yazi("İlk adımlar tamam", Y_GOVDE, KREM, true));
            var al = Yazi("Altın raket senin. Oyuncum'da giyebilirsin.", Y_DIP, ALTIN_P); al.style.whiteSpace = WhiteSpace.Normal; al.style.marginTop = Pt(4); orta.Add(al);
            k.Add(orta); return k;
        }
        void IlkTopla()
        {
            if (Kayit.IlkAl() <= 0) return;
            if (Kayit.A.Bitti) ilkBittiGoster = true;
            root.His_Satin();
            if (gorevSv != null) gorevKaydir = gorevSv.scrollOffset.y;
            Kur();
        }

        // Maç sonu: bu maçla hedefine ulaşan görev varsa ödül tablosunun altında tek satır; dokununca Görev defteri açılır
        // (Ana menü düğmesiyle aynı yol, sonra deftere geçer). Ödül burada verilmez: defterde bekler, kaybolmaz.
        void OdulGorevSatiri(VisualElement kt)
        {
            // 2026-12-20 (ilk adımlar): ilk adımın ödülü hazırsa görev satırına sayılır; değilse yol bitmediyse altında sıradaki
            // adım tek satır (oyuncu "bir maç daha" kararını verirken bir sonraki küçük hedefi görsün). En çok iki satır.
            bool ilkHazir = Kayit.A.Hazir; int n = gorevYeni + (ilkHazir ? 1 : 0);
            if (n > 0) GorevSatir(kt, Dil.F("{0} görev tamam · ödülü Görev defterinde topla", n), "simge_onay", true);
            if (!Kayit.A.Bitti && !ilkHazir) GorevSatir(kt, Dil.F("Sıradaki adım: {0}", Dil.T(IlkAdim.T[Kayit.A.Sira].cumle)), "simge_yildiz", false);
            // 2026-12-22 (tur yolu): toplanacak ödül varsa, yalnız yukarıda satır yoksa (panelde en çok iki satır kalsın; hapta nokta hep var).
            else if (n == 0 && Kayit.YolHazir > 0) { int yt, yp; Kayit.Y.HazirToplam(Kayit.I.xp, out yt, out yp); GorevSatir(kt, Dil.F("Tur yolunda {0} top seni bekliyor", Bin(yt)), "simge_hediye", true, Ekran.Yol); }
        }
        // vurgu: hazır ödül (altın çerçeve, açık kart); değilse bilgi satırı (soluk çerçeve). İkisi de dokununca Görev defteri.
        void GorevSatir(VisualElement kt, string metin, string simge, bool vurgu, Ekran hedef = Ekran.Gorev)
        {
            var s = Kutu(true); s.style.marginTop = Pt(12); s.style.backgroundColor = vurgu ? KART_SEC : KART; Kose(s, 12); Dolgu(s, 8, 12); Cerceve(s, 1.5f, vurgu ? ALTIN_P : CERCEVE);
            var sm = Simge(simge, 18, ALTIN_P); sm.style.marginRight = Pt(8); s.Add(sm);
            var l = Yazi(metin, Y_YARDIM, KREM, true); l.style.flexShrink = 1; l.style.flexGrow = 1; l.style.flexBasis = 0; s.Add(l);
            var ok = Simge("simge_ileri", 14, ALTIN_P); ok.style.marginLeft = Pt(8); s.Add(ok);
            Dokunur(s, () => { gorevYeni = 0; if (DevamIstendi != null) DevamIstendi(); Ac(hedef); });
            kt.Add(s);
        }

        // Ekran turu: ilk adımın ödülünü Topla düğmesinin yolundan al (son adımda "tamam" kartı görünsün).
        public void TurIlkTopla() { IlkTopla(); }
        // Ekran turu: listeyi en alta kaydır (Game Center kartı görünsün).
        public void TurGorevAlt() { if (gorevSv != null) gorevSv.scrollOffset = new Vector2(0f, Mathf.Max(0f, gorevSv.contentContainer.layout.height - gorevSv.contentViewport.layout.height)); }

        // Ekran turu ölçümü (2026-12-19, yasin kuralı: "ekranda üst üste binen göstergeler olmasın"): açık ekranın gövdesinde
        // (a) aynı satırdaki kardeş öğeler kesişiyor mu, (b) bir yazı üst öğesinin yatay sınırından taşıyor mu. ScrollView'un
        // kaydırma içeriği dikeyde taşabilir (kayar), yatayda taşamaz. Dönen: "taşma yok" ya da ilk birkaç bulgu.
        public string TurCakisma()
        {
            var r = doc != null ? doc.rootVisualElement : null; if (r == null) return "kök yok";
            int n = 0; var sb = new System.Text.StringBuilder();
            Tara(r, sb, ref n);
            return n == 0 ? "taşma yok" : n + " bulgu: " + sb;
        }
        static void Tara(VisualElement e, System.Text.StringBuilder sb, ref int n)
        {
            if (e.resolvedStyle.display == DisplayStyle.None) return;
            var p = e.worldBound; int c = e.childCount;
            for (int i = 0; i < c; i++)
            {
                var a = e[i]; if (a.resolvedStyle.display == DisplayStyle.None || a.resolvedStyle.position == Position.Absolute) continue;
                var ab = a.worldBound; if (ab.width <= 0f || ab.height <= 0f) continue;
                if (a is Label && (ab.xMin < p.xMin - 1f || ab.xMax > p.xMax + 1f) && !(e is ScrollView)) { n++; if (n <= 4) sb.Append("taşan yazı '" + ((Label)a).text + "'; "); }
                for (int j = i + 1; j < c; j++)
                {
                    var b = e[j]; if (b.resolvedStyle.display == DisplayStyle.None || b.resolvedStyle.position == Position.Absolute) continue;
                    var bb = b.worldBound; if (bb.width <= 0f || bb.height <= 0f) continue;
                    var k = Rect.MinMaxRect(Mathf.Max(ab.xMin, bb.xMin), Mathf.Max(ab.yMin, bb.yMin), Mathf.Min(ab.xMax, bb.xMax), Mathf.Min(ab.yMax, bb.yMax));
                    if (k.width > 1f && k.height > 1f) { n++; if (n <= 4) sb.Append("kesişen kardeşler (" + Ad(a) + " / " + Ad(b) + "); "); }
                }
                Tara(a, sb, ref n);
            }
        }
        static string Ad(VisualElement e) { var l = e as Label; if (l != null) return l.text; var q = e.Q<Label>(); return q != null ? q.text : e.GetType().Name; }
    }
}
