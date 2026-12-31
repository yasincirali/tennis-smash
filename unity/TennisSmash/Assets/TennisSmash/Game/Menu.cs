// Menü: ana ekran ("Kort kapısı"), Oyuncum (Görünüm + Yetenek), Ayarlar ve maç sonu ödül paneli. UI Toolkit, koddan.
// Neden (2026-12-10, yasin seçimi "A B A" ve "tasarım olarak ilgi çekici, tatmin edici, göz alıcı ve fonksiyonları net anlaşılan
// customize ekranları olmalı, detayları da düzgün olmalı"): tasarım kaynağı /mnt/project-files/tennis-smash/menu-secenekleri/
// (Kort kapısı ana ekranı; tek ekranda Görünüm/Yetenek; beş yetenek çubuğu). Palet tenisin kendi dili: lacivert, toprak,
// top sarısı, kırık beyaz. Ölçüler Birdie arayüz standardından (docs/arayuz_tasarim_dili.md §6: birincil düğme 56 pt ve ekranda
// tek, ikincil ≥ 48, dokunma ≥ 44, boşluk ölçeği 4/6/8/12/16/24).
// Sahne: ayrı bir render yok. Menü açıkken oyun kamerası oyuncumun önüne geçer (arkada tribün ve gün batımı); oyuncu maçtaki
// aynı modeldir, önizlenen parça doğrudan onun üstünde görünür (ikinci model, RenderTexture ve ek bellek yok).
// Yapı: ekran durumu değişince içerik baştan kurulur (dokunuşta bir kez); Update'te yalnız kamera yumuşatması var, metin
// yazılmaz, ayırma yok. Durum hiçbir yerde yalnız renkle verilmez: her kartta yazı ("Giyili", "Sende var", fiyat, "Seviye 6").
// Bilerek eksik (2026-12-10): tasarımdaki beşgen yetenek haritası yok (Painter2D derleme kapısının başvuru DLL'lerinde yok);
// Hareketi azalt: kamera geçişi anında, düğme ölçeği ve ekran geçişi yok.
// 2026-12-11 (yasin: "menüler hiç profesyonel şekilde değil ... modern, profesyonel, ilgi çekici ... Birdie Smash'i örnek al"):
// kendi yazı tipi (Barlow; başlıklarda Barlow Semi Condensed, OFL, Resources/fonts), sekme ve durum simgeleri (Resources/ui,
// beyaz çizim, kodda renklenir), kartlarda parçanın oyuncu üstündeki gerçek görüntüsü (esya_<i>.png; renk örneği yalnız yedek),
// cam yüzey (yarı saydam koyu zemin + üst kenarda açık çizgi; Birdie --cam ölçüsü), ana ekranda maç kartı, ekran geçişinde
// kısa belirme (.16 sn) ve dokunuş sesi. Yazı hâlâ kodda, görsele gömülü metin yok. Simge her yerde yazıyla birlikte.
// 2026-12-16 (yasin: "menu tasarımları için sen gerekli bilgileri ve ben gpt ye tasarlatıcam senden de implementasyonisticem",
// ardından "3D oyuncu kalsın"): GPT'nin 11 ekranlık tasarımı (/mnt/project-files/tennis-smash/gpt-menu-tasarim.png; brif aynı
// klasörde menu-tasarim-brifi.md) uygulandı. Görsel dil: limon yeşili birincil düğme (koyu yazı, alt dudak), krem ikincil düğme,
// koyu yeşil panel ve alta yapışık tam genişlik sekme çubuğu, ince altın çerçeveli kartlar, her bölüm başlığında simge, oyun adı
// ve sonuç başlığı kalın dar yazı + kontur + gölge (görsel değil, yazı). Arkada 3B oyuncu ve kort kalır (çizim karakter yok).
// Değerler tasarımdaki örnek sayılar değil, Core'dan (ödül, fiyat, seviye kapısı, turnuva kilidi). Simgeler yeni, beyaz,
// kodda renklenir (Resources/ui/simge_*). Bilerek yok: çizim karakterler ve SEN/RAKİP portreleri (yerine baş harf madalyonu),
// hediye kutusu ve kupa illüstrasyonu (yerine simge), konfeti, italik ağır logo yazısı (yazı tipi indirilemedi; düz dar kalın +
// kontur), kart gölgesi ve renk geçişli dolgu (UI Toolkit'te yok). Hareketi azalt: OYNA nefesi, ekran belirmesi ve ödül çubuğu
// dolma animasyonu kapanır.
using System.Collections.Generic;
using TennisSmash.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace TennisSmash.Game
{
    public partial class Menu : MonoBehaviour   // 2026-12-19: Görev defteri ekranı Game/MenuGorev.cs'te
    {
        public enum Ekran { Kapali, Ana, Oyuncum, Ayarlar, Odul, Duraklat, Dukkan, Yol, Kariyer, Rehber, Antrenman, Gorev, Istatistik, Arkadas, Kupa, Canli, Modlar }
        public Ekran Durum { get; private set; }
        public bool Acik { get { return Durum != Ekran.Kapali; } }
        public VisualElement Kok { get { return kok; } }   // ekran okuyucu (Game/Erisim.cs)
        // Telefonun yazı boyu ya da Hareketi azalt ayarı değişti (GameRoot.AyarYenile): açık ekran yerinde yeniden kurulur.
        public void AyarDegisti() { if (Acik && kuruldu) { Kur(); if (Durum == Ekran.Odul) OdulCubukDolu(); } }
        public System.Action OynaIstendi, DevamIstendi, SurdurIstendi, YenidenIstendi, CikIstendi;
        public bool Katman { get { return Durum == Ekran.Odul || Durum == Ekran.Istatistik || Durum == Ekran.Duraklat || (Durum == Ekran.Rehber && rehberGeri == Ekran.Duraklat); } }   // maçın üstüne açılan panel: kamera maçta kalır, sekme yok
        public string duraklatSkor = "";
        public bool duraklatAnt;   // antrenman duraklatıldı: ödül uyarısı yok, düğmeler "antrenman" der
        public string siradaki = "";   // "Duvar · Toprak kort" (GameRoot yazar)

        // 2026-12-14 (yasin, beş tasarım dilinden "Kort Kulübü gibi olsun asil"): palet lacivert/toprak/top sarısından kulüp
        // diline geçti: koyu çim yeşili zemin, krem yüzey, altın ayrıntı, mor vurgu. Tüm menü ekranları aynı sabitleri kullanır,
        // bu yüzden Oyuncum, Dükkan, Ayarlar ve maç sonu da yeni renge geçer; onların yerleşimi değişmedi. Eski adlar: LAC→ORMAN,
        // TOPRAK ve SARI→ALTIN, BEJ→KREM. Karşıtlık (WCAG): SOLUK/KART 5,5:1, ALTIN/KOYU 7,8:1, ORMAN/ALTIN 6,4:1, ORMAN/KREM 10:1,
        // MOR/KREM 9:1, GRI_YESIL/KREM 5,9:1.
        static readonly Color ORMAN = Kit.Hex("#0F3B29"), KOYU = Kit.Hex("#0A2A1E"), KART = Kit.Hex("#164A34"), KART_SEC = Kit.Hex("#1E5A40"), ALTIN = Kit.Hex("#D8B75E"),
            KREM = Kit.Hex("#F4EEDF"), SOLUK = Kit.Hex("#B9C4BD"), CUBUK = Kit.Hex("#24573F"), SEKME = Kit.Hex("#0A2A1E"),
            MOR = Kit.Hex("#4F1C7E"), ALTIN_KOYU = Kit.Hex("#9A7A2E"), GRI_YESIL = Kit.Hex("#4D5E55");
        // 2026-12-16 (GPT tasarımı, renkler görselden örneklendi): limon birincil, krem ikincil, koyu panel, parlak altın seçim,
        // kurdele kırmızısı, pasif gri. Karşıtlık: LIMON_YAZI/LIMON 9:1, ORMAN/KREM_D 9,4:1, ORMAN/ALTIN_P
        // 7,5:1, PASIF_YAZI/PASIF 6,6:1, KREM/KIRMIZI 6,8:1, KREM/MOR 11:1.
        static readonly Color LIMON = Kit.Hex("#B8E62A"), LIMON_YAZI = Kit.Hex("#10331F"), KREM_D = Kit.Hex("#ECE6CF"), PANEL = Kit.Hex("#0B3523"),
            SEKME_ZEMIN = Kit.Hex("#08301F"), ALTIN_P = Kit.Hex("#EBCB5C"), KIRMIZI = Kit.Hex("#A3262A"),
            PASIF = Kit.Hex("#BFC6C1"), PASIF_YAZI = Kit.Hex("#34433A"), BRONZ = Kit.Hex("#C98A4B"), GUMUS = Kit.Hex("#C9CED3");
        static readonly Color CERCEVE = new Color(.92f, .80f, .36f, .42f);   // kart çerçevesi: soluk altın
        static readonly string[] YET_SIMGE = { "simge_servis", "simge_forehand", "simge_backhand", "simge_ayakkabi", "simge_file" };
        static readonly string[] KAT_SIMGE = { "simge_forma", "simge_sort", "simge_raket", "simge_ayakkabi", "simge_bant", "simge_yildiz", "simge_yildiz", "simge_yildiz", "simge_yildiz", "simge_yildiz" };
        static readonly string[] YET_AD = { "Servis", "Forehand", "Backhand", "Ayak hızı", "File oyunu" };

        public string rakip = "", zemin = "", ipucu = "";
        public int rakipNo = -1;   // adlı kadro sırası (Core/Kadro.cs), -1 = kariyer dışı maç (2026-12-19)
        public string turnuva = "", tur = "", odulTurnuva = "", odulTur = "", odulSonraki = "";   // kariyer (GameRoot yazar)
        public Kariyer.Sonuc kariyer;   // ana ekran maç kartı (GameRoot yazar)
        GameRoot root; UIDocument doc; VisualElement kok; bool kuruldu;
        // Sevinç sekmesi (2026-12-17, yasin: sevinç hareketi coinle alınsın): Oyuncum'da Görünüm ile Yetenek arasında; kategori
        // Kategori.Sevinc, çip yok, kartlar ve eylem çubuğu görünümdekiyle aynı (yazılar "Seç / Seçili"). Seçili ya da bakılan
        // hareket önizlemede döngüde oynar (SevincOnizle → GameRoot → SporcuView.sevincDongu).
        bool yetenekSekme, sevincSekme; int kategori, secili = -1; MacOdul odul; string odulSkor = "";
        Rect sonGuvenli; int sonW, sonH;
        readonly int[] onizle = new int[Kayit.KATEGORI_N];

        public static Menu Build(Transform parent, GameRoot root)
        {
            var g = new GameObject("menu"); g.SetActive(false); g.transform.SetParent(parent, false);
            var m = g.AddComponent<Menu>(); m.root = root; m.doc = g.AddComponent<UIDocument>(); m.doc.panelSettings = Hud.Panel(); m.doc.sortingOrder = 10;
            g.SetActive(true); return m;
        }

        // Menü ölçeği (2026-12-15 akşam, yasin telefonda PR #30'dan sonra: "menülerdeki tuşların, butonların, menülerin
        // büyüklüklerini değiştir. Oyun gibi değil. Çok küçük kalıyor ekranımda"). #30'un ölçeği uygulama (Apple metin ölçeği)
        // ölçüsüydü; mobil oyunlarda düğmeler ve yazılar belirgin biçimde iridir. Menüdeki her ölçü (yazı, düğme, dolgu, köşe,
        // simge) bu çarpanla büyür, yerleşimin oranı bozulmaz. Çarpan ekran genişliğinden: güvenli alan genişliği OLCEK_GEN pt'ye
        // göre, 1 ile OLCEK_MAX arası (390 pt: 1,12; iPhone SE 375: 1,08; Pro Max 440: 1,14; 320: 1). Dar ekranda taşma olmasın
        // diye tavan genişlikten gelir. Kur başında bir kez hesaplanır (Pt karede yeniden hesap yapmaz).
        const float OLCEK_GEN = 348f, OLCEK_MAX = 1.14f;
        static float olcek = 1f;
        static void OlcekHesapla()
        {
            float px = Hud.Pt(1f); float w = Hud.Guvenli.width / Mathf.Max(.01f, px);
            olcek = Mathf.Clamp(w / OLCEK_GEN, 1f, OLCEK_MAX);
            // 2026-12-16: kısa ekranda (SE, 320×568) oyun adı tek satır ve küçük, dar ekranda tur adları kısa ("Çeyrek").
            float h = Hud.Guvenli.height / Mathf.Max(.01f, px);
            kisa = h / olcek < 720f; cokKisa = h / olcek < 640f; dar = w < 360f; kenar = w >= 840f ? 32f : w >= 600f ? 24f : 16f;
            yaziK = Mathf.Clamp(Yerel.Yazi, 1f, YAZI_MAX); buyuk = yaziK >= 1.3f; if (buyuk) kisa = true;
        }
        static bool kisa, cokKisa, dar;   // cokKisa: iPhone SE ve 320×568 (güvenli yükseklik 640'tan az)
        // Telefonun yazı boyu (2026-12-26, tasarım şartnamesi: yazı en az iki katına büyür, kesilmez). Gövde yazısı ayarla aynı oranda,
        // başlıklar daha az büyür (Apple'ın büyük yazı tablosu da böyle; başlık zaten iri). 1,3'ten sonra "buyuk" yerleşim: yan yana
        // duranlar alt alta iner (Yanina), düğmeler yazıyla uzar, tek satıra kilitli yazı kalmaz. Küçültme yok: en küçük yazı Y_DIP.
        const float YAZI_MAX = 2f; static float yaziK = 1f, kenar = 16f; static bool buyuk;   // kenar: ekran kenarı payı (telefon 16, tablet 24 / 32)
        static float YaziPt(float pt) { float pay = pt < 20f ? 1f : pt < 24f ? .7f : pt < 30f ? .4f : .25f; return pt * (1f + (yaziK - 1f) * pay); }
        // Satırın sağındaki öğe (fiyat, düğme, çip): büyük yazıda metin sütununun altına iner, yoksa sağda kalır.
        static void Yanina(VisualElement satir, VisualElement sutun, VisualElement sag)
        { if (!buyuk) { satir.Add(sag); return; } sag.style.marginLeft = 0f; sag.style.marginTop = Pt(8); sag.style.alignSelf = Align.FlexStart; sag.style.maxWidth = Length.Percent(100); sag.style.flexShrink = 1; sutun.style.marginRight = 0f; sutun.Add(sag); }
        static WhiteSpace TekSatir { get { return buyuk ? WhiteSpace.Normal : WhiteSpace.NoWrap; } }
        public static float Olcek { get { return olcek; } }   // ekran turu raporu
        static float Pt(float v) { return Hud.Pt(v * olcek); }

        // Ölçüler (2026-12-15, yasin telefonda: "buton boyutları falan çok garip, yazı boyutu çok küçük", "optimal boyutlara
        // getir"). Önce her ekran kendi sayısını seçiyordu (11–16 pt arası yedi ayrı gövde boyu, 44/48/56/60 düğme). Şimdi tek ölçek,
        // Apple'ın metin ölçeğine (body 17, subheadline 15, caption 13) ve dokunma alanı önerisine (en az 44 pt; Android 48 dp)
        // göre. Yeni yazı ve düğme bu adlardan birini kullanır, ara sayı kullanmaz. Pt() iPhone noktasıdır (163 dpi = 1 pt).
        const float Y_DIP = 14f;      // en küçük: sekme adı, tur adı, küçük etiket. Bundan küçük yazı yok.
        const float Y_YARDIM = 16f;   // ikincil bilgi: seviye, açıklama, rozet, küçük düğme yazısı
        const float Y_GOVDE = 18f;    // gövde: ad, düğme yazısı, ipucu alıntısı (serif bu boydan küçük kullanılmaz, ince kalır)
        const float Y_BASLIK3 = 22f;  // kart ve bölüm başlığı
        const float Y_BASLIK2 = 26f;  // ekran başlığı, turnuva adı
        const float Y_BASLIK1 = 32f;  // oyun adı, vs, OYNA
        const float D_KUCUK = 50f;    // satır içi düğme (sekme seçici, kapat); 44 pt altına inmez
        const float D_ORTA = 54f;     // standart düğme (Giy, Satın al, Ayarlar)
        const float D_BUYUK = 60f;    // ekranın ana düğmesi (Devam et)
        const float D_ANA = 68f;      // ana ekran OYNA ve Turnuvalar, maç sonu Devam
        // 2026-12-15 akşam: ölçek bir basamak yukarı (yazı 13/15/17 → 14/16/18, başlık 20/24/28 → 22/26/32, düğme 48–64 → 50–68)
        // ve üstüne yukarıdaki menü çarpanı. 390 pt telefonda gövde yazısı ~20, OYNA yazısı ~36, OYNA düğmesi ~76 pt olur.

        // ---------- yapı taşları ----------
        // Yazı tipi: kalınlık ayrı dosyadan gelir (sahte kalın yok), bu yüzden stil hep Normal. Dosya yoksa sistem yazısına düşer.
        // 2026-12-14: Kort Kulübü başlıkları için tırnaklı (serif) yazı: DM Serif Display, düz ve italik (OFL, Resources/fonts,
        // lisans DMSerifDisplay-OFL.txt; Türkçe harflerin hepsi var). Gövde yazısı Barlow kalır. Dosya yoksa Barlow başlığa düşer.
        static Font fNormal, fKalin, fBaslik, fSerif, fSerifItalik; static bool fYuklendi;
        static void FontYukle()
        {
            if (fYuklendi) return; fYuklendi = true;
            fNormal = Resources.Load<Font>("fonts/Barlow-Medium"); fKalin = Resources.Load<Font>("fonts/Barlow-Bold"); fBaslik = Resources.Load<Font>("fonts/BarlowSemiCondensed-Bold");
            fSerif = Resources.Load<Font>("fonts/DMSerifDisplay-Regular"); fSerifItalik = Resources.Load<Font>("fonts/DMSerifDisplay-Italic");
            if (fNormal == null || fKalin == null || fBaslik == null) Debug.LogWarning("Tennis Smash: menü yazı tipi eksik, sistem yazısı kullanılıyor");
            if (fSerif == null || fSerifItalik == null) Debug.LogWarning("Tennis Smash: serif yazı tipi eksik, başlık yazısı kullanılıyor");
        }
        static Label Yazi(string s, float pt, Color c, bool kalin = false)
        {
            FontYukle();
            var l = new Label(Dil.T(s)); l.pickingMode = PickingMode.Ignore; l.style.color = c; l.style.fontSize = Pt(YaziPt(pt));
            var f = kalin ? fKalin : fNormal;
            if (f != null) { l.style.unityFontDefinition = FontDefinition.FromFont(f); l.style.unityFontStyleAndWeight = FontStyle.Normal; }
            else l.style.unityFontStyleAndWeight = kalin ? FontStyle.Bold : FontStyle.Normal;
            l.style.whiteSpace = WhiteSpace.Normal;
            l.style.marginLeft = l.style.marginRight = l.style.marginTop = l.style.marginBottom = 0; l.style.paddingLeft = l.style.paddingRight = l.style.paddingTop = l.style.paddingBottom = 0;
            return l;
        }
        // Başlık: dar kalın kesim (ekran adı, rakip adı, sonuç). Gövde yazısından en az 4 pt büyük kullanılır.
        static Label Baslik(string s, float pt, Color c)
        { var l = Yazi(s, pt, c, true); if (fBaslik != null) l.style.unityFontDefinition = FontDefinition.FromFont(fBaslik); return l; }
        // Kulüp başlığı (2026-12-14): serif, isteğe bağlı italik ve harf aralığı (pt). Ekran adları, turnuva, vs, OYNA, ipucu alıntısı.
        static Label Serif(string s, float pt, Color c, bool italik = false, float aralik = 0f)
        {
            var l = Baslik(s, pt, c); var f = italik ? fSerifItalik : fSerif;
            if (f != null) l.style.unityFontDefinition = FontDefinition.FromFont(f);
            if (aralik > 0f) l.style.letterSpacing = Pt(aralik);
            return l;
        }
        static readonly System.Collections.Generic.Dictionary<string, Texture2D> doku = new System.Collections.Generic.Dictionary<string, Texture2D>();
        static Texture2D Doku(string ad) { Texture2D t; if (!doku.TryGetValue(ad, out t)) { t = Resources.Load<Texture2D>("ui/" + ad); doku[ad] = t; } return t; }
        // Simge: beyaz çizim, renk kodda verilir. Dosya yoksa boş kutu döner (yerleşim bozulmaz; anlamı yanındaki yazı taşır).
        static VisualElement Simge(string ad, float boy, Color c)
        {
            var e = Kutu(); if (boy < 24f) boy *= 1f + (yaziK - 1f) * .6f; e.style.width = e.style.height = Pt(boy); e.style.flexShrink = 0; var t = Doku(ad);
            if (t != null) { e.style.backgroundImage = new StyleBackground(t); e.style.unityBackgroundImageTintColor = c; }
            return e;
        }
        // Cam yüzey: yarı saydam koyu zemin, üst kenarda ışık çizgisi, diğer kenarlarda çok ince açık çerçeve.
        // 2026-12-14: çizgiler krem tonlu (beyaz değil), kulüp dilinde sıcak kalsın.
        static void Cam(VisualElement e, float alfa)
        {
            e.style.backgroundColor = new Color(KOYU.r, KOYU.g, KOYU.b, alfa); Cerceve(e, 1, new Color(KREM.r, KREM.g, KREM.b, .14f)); e.style.borderTopColor = new Color(KREM.r, KREM.g, KREM.b, .34f);
        }
        static VisualElement Kutu(bool satir = false)
        { var e = new VisualElement(); e.pickingMode = PickingMode.Ignore; if (satir) { e.style.flexDirection = FlexDirection.Row; e.style.alignItems = Align.Center; } return e; }
        static void Kose(VisualElement e, float r) { e.style.borderTopLeftRadius = e.style.borderTopRightRadius = e.style.borderBottomLeftRadius = e.style.borderBottomRightRadius = Pt(r); }
        static void Dolgu(VisualElement e, float v, float h) { e.style.paddingTop = e.style.paddingBottom = Pt(v); e.style.paddingLeft = e.style.paddingRight = Pt(h); }
        static void Cerceve(VisualElement e, float w, Color c)
        {
            e.style.borderTopWidth = e.style.borderBottomWidth = e.style.borderLeftWidth = e.style.borderRightWidth = Pt(w);
            e.style.borderTopColor = e.style.borderBottomColor = e.style.borderLeftColor = e.style.borderRightColor = c;
        }
        // Top parası simgesi: altın daire, koyu altın kenar (yazıyla birlikte kullanılır; tek başına anlam taşımaz).
        // 2026-12-16 (GPT tasarımı): para birimi limon tenis topu (altın daire yerine): limon daire + beyaz dikiş çizimi.
        static VisualElement TopSimge(float cap)
        {
            if (cap < 24f) cap *= 1f + (yaziK - 1f) * .6f;
            var e = Kutu(); Erisim.Isle(e, ErisimRol.Top); e.style.width = e.style.height = Pt(cap); Kose(e, cap * .5f); e.style.backgroundColor = LIMON; Cerceve(e, Mathf.Max(.75f, cap * .07f), Color.Lerp(LIMON, Color.black, .35f));
            e.style.marginRight = Pt(4); e.style.flexShrink = 0; e.style.alignItems = Align.Center; e.style.justifyContent = Justify.Center;
            if (Doku("simge_top_dikis") != null) e.Add(Simge("simge_top_dikis", cap * .92f, new Color(1f, 1f, 1f, .92f)));
            return e;
        }

        // Düğme: VisualElement + ClickEvent (Birdie UiOge ile aynı neden: varsayılan Button teması karışmasın). Basılıyken %97
        // ölçek (Hareketi azalt'ta yok). Pasif düğme dokunmaya kapalıdır ve nedeni yazısında söyler.
        public static System.Action TikSes;
        const float DUDAK = 5f;   // 2026-12-15: 4 → 5, büyüyen düğmede dudak da kalın kalsın
        static readonly Color RAKIP_RENK = MOR;   // 2026-12-14: rakip kulüp moru (önce buz mavisi); üstündeki harf krem
        static string Ust(string s) { return Dil.Ust(Dil.T(s)); }   // dokunuş sesi + hafif titreşim (GameRoot bağlar)
        static VisualElement Dugme(float yuk, Color zemin, System.Action tik)
        {
            var d = new VisualElement(); if (!buyuk) d.style.height = Pt(yuk); d.style.minHeight = Pt(yuk); d.style.backgroundColor = zemin; Kose(d, 12); Erisim.Isle(d, ErisimRol.Dugme, tik, false, tik == null);
            d.style.flexDirection = FlexDirection.Row; d.style.alignItems = Align.Center; d.style.justifyContent = Justify.Center; Dolgu(d, 0, 16);
            if (tik == null) { d.pickingMode = PickingMode.Ignore; return d; }
            // Oyun düğmesi (2026-12-13, yasin: "menü tasarımları bir oyun için yetersiz"): dolu renkli düğmenin altında koyu bir dudak
            // (DUDAK pt) durur, basınca düğme dudağın içine çöker. Birdie'nin "Bir maç daha" düğmesiyle aynı dil: dokunulabilir olduğu
            // biçimden anlaşılır, yalnız renkten değil. Saydam / cam düğmede dudak yok.
            bool dolu = zemin.a > .9f; float dudak = dolu ? DUDAK : 0f;
            if (dolu) { d.style.borderBottomWidth = Pt(dudak); d.style.borderBottomColor = Color.Lerp(zemin, Color.black, .38f); d.style.paddingTop = Pt(dudak * .5f); }
            d.pickingMode = PickingMode.Position;
            d.RegisterCallback<PointerDownEvent>(e => { if (dolu) { d.style.borderBottomWidth = Pt(1); d.style.translate = new Translate(0f, Pt(dudak - 1f)); } else if (!Kamera.HareketAzalt) d.style.scale = new Scale(new Vector3(.97f, .97f, 1f)); d.style.opacity = .92f; });
            EventCallback<PointerUpEvent> birak = e => { d.style.borderBottomWidth = Pt(dudak); d.style.translate = new Translate(0f, 0f); d.style.scale = new Scale(Vector3.one); d.style.opacity = 1f; };
            d.RegisterCallback(birak);
            d.RegisterCallback<PointerLeaveEvent>(e => { d.style.borderBottomWidth = Pt(dudak); d.style.translate = new Translate(0f, 0f); d.style.scale = new Scale(Vector3.one); d.style.opacity = 1f; });
            d.RegisterCallback<ClickEvent>(e => { e.StopPropagation(); if (TikSes != null) TikSes(); tik(); });
            return d;
        }
        static VisualElement YaziDugme(string s, float yuk, Color zemin, Color yazi, System.Action tik, float pt = Y_GOVDE)
        { var d = Dugme(yuk, zemin, tik); var l = Yazi(s, pt, yazi, true); DugmeYazi(l); d.style.flexShrink = 0; d.Add(l); return d; }
        // Düğme yazısı: tek satır; büyük yazıda sarar ve düğme uzar (kesilmez).
        static void DugmeYazi(Label l)
        { l.style.unityTextAlign = TextAnchor.MiddleCenter; l.style.whiteSpace = TekSatir; if (buyuk) { l.style.flexShrink = 1; l.style.marginTop = l.style.marginBottom = Pt(8); } }

        static VisualElement Cubuk(float oran, float yuk, Color dolu)
        {
            var iz = Kutu(); iz.style.height = Pt(yuk); iz.style.backgroundColor = CUBUK; Kose(iz, yuk * .5f); iz.style.overflow = Overflow.Hidden;
            var d = Kutu(); d.style.height = Pt(yuk); d.style.width = Length.Percent(Mathf.Clamp01(oran) * 100f); d.style.backgroundColor = dolu; Kose(d, yuk * .5f); iz.Add(d); return iz;
        }

        // ---------- GPT tasarımı yapı taşları (2026-12-16) ----------
        // Birincil: limon, koyu kalın dar yazı, solda simge. Ekranda tek ana eylem (OYNA, Devam et, Al, BİR MAÇ DAHA).
        static VisualElement Birincil(string s, float yuk, string simge, System.Action tik, float pt = Y_GOVDE)
        { return SimgeDugme(s, yuk, simge, LIMON, LIMON_YAZI, tik, pt); }
        // İkincil: krem, orman yeşili yazı (Turnuvalar, Maçı yeniden başlat, Ana menü, Sıfırla).
        static VisualElement Ikincil(string s, float yuk, string simge, System.Action tik, float pt = Y_GOVDE)
        { return SimgeDugme(s, yuk, simge, KREM_D, ORMAN, tik, pt); }
        // Pasif: gri, dokunmaya kapalı; nedeni yazısında (Giyili, Tam, Seviye 9, 40 top eksik).
        static VisualElement Pasif(string s, float yuk, string simge, float pt = Y_YARDIM)
        { return SimgeDugme(s, yuk, simge, PASIF, PASIF_YAZI, null, pt); }
        static VisualElement SimgeDugme(string s, float yuk, string simge, Color zemin, Color yazi, System.Action tik, float pt)
        {
            var d = Dugme(yuk, zemin, tik); d.style.flexShrink = 0;
            if (simge == "top") d.Add(TopSimge(pt * .95f));
            else if (simge != null) { var sm = Simge(simge, pt * 1.05f, yazi); sm.style.marginRight = Pt(s.Length > 0 ? 8 : 0); d.Add(sm); }
            if (s.Length > 0) { var l = Baslik(s, pt, yazi); DugmeYazi(l); d.Add(l); }
            return d;
        }
        // Simge sağda (Aç ›, Sıfırla ↻, Giyili ✓).
        static VisualElement SagSimge(VisualElement d, string simge, Color c, float boy)
        { var sm = Simge(simge, boy, c); sm.style.marginLeft = Pt(8); d.Add(sm); return d; }
        // Oyun başlığı yazısı: dar kalın, koyu kontur ve alt gölge (oyun adı, GALİBİYET, ekran başlıkları). Görsel değil, yazı.
        static Label Parlak(string s, float pt, Color c, float kontur = 2f)
        {
            var l = Baslik(s, pt, c); l.style.whiteSpace = TekSatir; Erisim.Isle(l, ErisimRol.Baslik);
            if (kontur > 0f) { l.style.unityTextOutlineWidth = Pt(kontur); l.style.unityTextOutlineColor = new Color(KOYU.r * .6f, KOYU.g * .6f, KOYU.b * .6f, 1f); }
            l.style.textShadow = new TextShadow { offset = new Vector2(0f, Pt(2.5f)), blurRadius = Pt(2f), color = new Color(0f, 0f, 0f, .55f) };
            return l;
        }
        // Bölüm başlığı: altın simge + kalın krem başlık (Dükkan, Dünya turu, Ayarlar, Günün vitrini).
        static VisualElement BolumBaslik(string simge, string s, float pt = Y_BASLIK2)
        {
            var b = Kutu(true); var sm = Simge(simge, pt * 1.1f, ALTIN_P); sm.style.marginRight = Pt(8); b.Add(sm);
            var l = Parlak(s, pt, KREM, pt >= Y_BASLIK2 ? 1.5f : 0f); l.style.flexShrink = 1; b.Add(l); return b;
        }
        // Kart: koyu yeşil, ince altın çerçeve.
        static VisualElement KartKutu(float kose = 16f)
        { var k = Kutu(); k.style.backgroundColor = KART; Kose(k, kose); Cerceve(k, 1.5f, CERCEVE); return k; }
        // Bölümlü seçici (2026-12-17, yasin: "butonların şekli renkleri fontlar ... asimetrik garip duran yerler var"): Hareketi azalt
        // (Kapalı / Açık) ve Kamera açısı (Geniş / Yayın) iki ayrı yapıdaydı: biri satırın sağında dar (min 70 pt, başlığı iki
        // satıra itiyordu), öteki altta tam genişlik. Şimdi ikisi de aynı seçici: satırın altında tam genişlik, eşit bölümler,
        // seçili bölüm dolu limon ve kalın, diğerleri saydam ve soluk. Dokunulan bölüm seçilir; seçili bölüm dokunmaya kapalı.
        static VisualElement Secici(string[] adlar, int secim, System.Action<int> sec)
        {
            var s = Kutu(true); s.style.backgroundColor = KOYU; Kose(s, 16); Dolgu(s, 4, 4); Cerceve(s, 1, CERCEVE); s.style.flexShrink = 0; if (buyuk) { s.style.flexDirection = FlexDirection.Column; s.style.alignItems = Align.Stretch; }
            for (int i = 0; i < adlar.Length; i++)
            {
                int n = i; bool secili_ = n == secim;
                var d = SimgeDugme(adlar[n], D_KUCUK - 6, null, secili_ ? LIMON : new Color(0, 0, 0, 0), secili_ ? LIMON_YAZI : SOLUK, secili_ ? (System.Action)null : () => sec(n), Y_YARDIM);
                Kose(d, 12); d.style.flexGrow = 1; if (!buyuk) d.style.flexBasis = 0; d.style.flexShrink = buyuk ? 0 : 1; Dolgu(d, 0, 8);
                Erisim.Isle(d, ErisimRol.Dugme, secili_ ? (System.Action)null : () => sec(n), secili_);
                if (!secili_) d.style.minHeight = Pt(44);
                s.Add(d);
            }
            return s;
        }
        static VisualElement Segment(bool acik, System.Action<bool> sec)
        { return Secici(new[] { "Kapalı", "Açık" }, acik ? 1 : 0, i => sec(i == 1)); }
        static VisualElement AciSecici(System.Action<int> sec)
        {
            var adlar = new string[Kadraj.ACILAR.Length]; for (int i = 0; i < adlar.Length; i++) adlar[i] = Kadraj.ACILAR[i].ad;
            return Secici(adlar, Kamera.Aci, sec);
        }
        // Küçük durum çipi (Devam ediyor, Açık, Kilitli).
        static VisualElement Cip(string s, Color zemin, Color yazi, string simge)
        {
            var c = Kutu(true); c.style.backgroundColor = zemin; Kose(c, 8); Dolgu(c, 4, 8); c.style.flexShrink = buyuk ? 1 : 0;
            if (simge != null) { var sm = Simge(simge, 14, yazi); sm.style.marginRight = Pt(4); c.Add(sm); }
            var l = Yazi(s, Y_DIP, yazi, true); l.style.whiteSpace = TekSatir; l.style.flexShrink = 1; c.Add(l); return c;
        }
        // Defne: sol dal; sağ dal aynalanır.
        static VisualElement Defne(float boy, Color c, bool sag)
        { var d = Simge("simge_defne", boy, c); if (sag) d.style.scale = new Scale(new Vector3(-1f, 1f, 1f)); return d; }
        // Maçın üstündeki katmanlar (ödül, duraklat) kaydırılabilir: içerik kısa ekranda taşarsa kayar, sığarsa ortada durur.
        static ScrollView OrtaKaydir(VisualElement kok)
        {
            var sv = new ScrollView(ScrollViewMode.Vertical); sv.style.flexGrow = 1; sv.horizontalScrollerVisibility = ScrollerVisibility.Hidden; sv.verticalScrollerVisibility = ScrollerVisibility.Hidden;
            var ic = sv.contentContainer; ic.style.justifyContent = Justify.Center;
            sv.contentViewport.RegisterCallback<GeometryChangedEvent>(e => { ic.style.minHeight = sv.contentViewport.layout.height; });
            kok.Add(sv); return sv;
        }

        // ---------- aç / kapat ----------
        public void Ac(Ekran e)
        {
            if (e == Ekran.Kapali) { Kapat(); return; }
            bool ilk = !Acik; Durum = e; secili = -1; takimAcik = -1; OnizleSifirla();
            if (ilk) { kamGecis = Kamera.HareketAzalt ? 1f : 0f; }
            belir = Kamera.HareketAzalt ? 1f : 0f;
            Kur(); root.Giydir(Kayit.giyili); root.MenuSahnesi(!Katman);   // 2026-12-14: menü ekranlarında arkada çim kulüp kortu
        }
        // iCloud'dan kayıt gelince (2026-12-20, Kayit.Degisti): açık ekran yeni değerlerle yeniden kurulur, belirme ve kamera geçişi
        // yeniden oynamaz. Maçın üstündeki paneller (Katman) yenilenmez; GameRoot o sırada zaten uygulamaz.
        public void Yenile()
        {
            if (!Acik || Katman) return;
            secili = -1; OnizleSifirla(); Kur(); root.Giydir(Kayit.giyili);
        }
        // Maç ekranındaki alt karartma (2026-12-15, yasin: "oynama ekranında alttan gradient bir şekilde karanlık var"): Kapat
        // yalnız kökü (kok) gizliyordu; menü fonu (Fon: alt yarıda koyu yeşile yoğunlaşan geçiş) ve ana ekranın üst gölgesi
        // (UstGolge) kökün kardeşi olarak panelde kalıyor, menüden maça geçince maçın üstünde çiziliyordu. Ekran turu maçı
        // menüden açmadığı için görüntülerde çıkmadı. Şimdi kapanınca panel boşaltılır; Ac her açılışta baştan kurar.
        public void Kapat()
        {
            Durum = Ekran.Kapali; secili = -1; OnizleSifirla(); root.Giydir(Kayit.giyili); root.MenuSahnesi(false);
            if (kok != null) kok.style.display = DisplayStyle.None;
            if (doc != null && doc.rootVisualElement != null) doc.rootVisualElement.Clear();
            root.VitrinAc(false, Color.white, 0f, true); SporcuView.VitrinDon = donus = 0f; donT = -1f; tutan = -1; govde = oynaEl = armaEl = null; odulCubuk = null; kartlar.Clear(); sahneEl = eylemEl = null; dukkanAlt = null; bandUst = bandAlt = -1f;
        }
        // Ekran turu: menü kapalıyken panelde çizilen öğe sayısı (0 olmalı; maçın üstünde menü kalıntısı yok).
        public int KapaliKalinti { get { return doc != null && doc.rootVisualElement != null ? doc.rootVisualElement.childCount : 0; } }
        public void OdulGoster(MacOdul o, string skor) { VideoMacSonu(o); odul = o; odulSkor = skor; Ac(Ekran.Odul); }
        // Ekran turu: belirli bir alt durumu doğrudan aç.
        public void TurAc(bool yetenek, int kat, int sec) { yetenekSekme = yetenek; karakterSekme = false; kategori = kat; sevincSekme = !yetenek && kat == (int)Kategori.Sevinc; Durum = Ekran.Oyuncum; OnizleSifirla(); secili = sec; if (sec >= 0) onizle[(int)Kayit.P[sec].kat] = sec; Kur(); root.Giydir(onizle); root.MenuSahnesi(true); }

        // Ekran turu: kart dokunuşunun yeni yolunu (KartSec) sürer ve süresini döndürür (ms).
        public float TurKartSec(int i) { var sw = System.Diagnostics.Stopwatch.StartNew(); KartSec(i); return (float)sw.Elapsed.TotalMilliseconds; }
        public void TurDukkan(int sec) { Durum = Ekran.Dukkan; OnizleSifirla(); secili = sec; if (sec >= 0) onizle[(int)Kayit.P[sec].kat] = sec; Kur(); root.Giydir(onizle); root.MenuSahnesi(true); }
        static bool Sev(int i) { return Kayit.P[i].kat == Kategori.Sevinc; }
        static string ParcaAd(int i) { var p = Kayit.P[i]; if (p.kat >= Kategori.Bas) return Dil.T(p.ad); return Sev(i) ? Dil.F("{0} sevinci", Dil.T(p.ad)) : Dil.F("{0} {1}", Dil.T(p.ad), Dil.Kucuk(Dil.T(Kayit.KAT_AD[(int)p.kat]))); }
        public int SevincOnizle
        {
            get
            {
                if (Durum == Ekran.Oyuncum && sevincSekme && !yetenekSekme) return Kayit.Sira(onizle[(int)Kategori.Sevinc]);
                if (Durum == Ekran.Dukkan && secili >= 0 && Sev(secili)) return Kayit.Sira(secili);
                return -1;
            }
        }
        void OnizleSifirla() { for (int k = 0; k < onizle.Length; k++) onizle[k] = Kayit.giyili[k]; }

        void Update()
        {
            if (!kuruldu) { if (doc != null && doc.rootVisualElement != null && Acik) Kur(); return; }
            if (!Acik) return; ArkadasKare();
            // Ekran geçişi: gövde .16 sn'de belirir ve 10 pt yukarı oturur (yalnız geçiş sürerken stil yazılır).
            if (belir < 1f && govde != null)
            {
                belir = Mathf.Min(1f, belir + Saat.Dt / .16f); float u = 1f - (1f - belir) * (1f - belir);
                govde.style.opacity = u; govde.style.translate = new Translate(0f, Pt(10) * (1f - u));
            }
            // Ödül çubuğu (2026-12-16): seviye çubuğu .8 sn'de önceki doluluktan bugünküne dolar (yalnız dolarken genişlik yazılır).
            if (odulT < 1f && odulCubuk != null && Durum == Ekran.Odul)
            {
                odulT = Kamera.HareketAzalt ? 1f : Mathf.Min(1f, odulT + Saat.Dt / .8f); float uo = 1f - (1f - odulT) * (1f - odulT);
                odulCubuk.style.width = Length.Percent(Mathf.Lerp(odulBas, odulHedef, uo) * 100f);
            }
            // OYNA nefesi (2026-12-13, "menüler ilgi çekici ve modern olmalı"): tek birincil düğme 1,1 sn'de bir %3 büyüyüp küçülür,
            // göz nereye basacağını bilir. Hareketi azalt açıkken durur. Yalnız ölçek yazılır (değer tipi, ayırma yok).
            if (oynaEl != null) oynaEl.style.scale = new Scale(Vector3.one * (Kamera.HareketAzalt ? 1f : 1f + .03f * (.5f - .5f * Mathf.Cos(Saat.T * Mathf.PI * 2f / 1.1f))));
            var s = Hud.Guvenli;
            if (s != sonGuvenli || Screen.width != sonW || Screen.height != sonH) { Kur(); }   // döndürme / boyut: baştan kur (Pt değişir)
        }

        // Menü kamerası: oyuncumun önünde, hafif yandan. Oyuncum ekranında bakış noktası aşağı iner ki oyuncu ekranın üst
        // yarısında (panelin üstünde) kalsın. Ödül panelinde kamera maçta kaldığı yerde durur.
        float kamGecis; Vector3 kamP; Quaternion kamR;
        float belir = 1f; VisualElement govde, oynaEl;
        // 2026-12-24: sporcu gerçek boyunda (SporcuView.GERCEK_BOY, eskisinin 1/1,2'si); menü kadrajı aynı oranla küçülür ki
        // oyuncu ekranda eskisi kadar büyük dursun (ekran turu r247: ana ekranda baş kartın üstünde küçücük kalmıştı).
        static float BOY_K { get { return SporcuView.GERCEK_BOY ? 1f / 1.2f : 1f; } }
        static float KAM_BOY { get { return 2.3f * BOY_K; } }
        static float ANA_GOZ { get { return 1.05f * BOY_K; } }
        const float SAHNE_X = .69f, BAND_EN_AZ = .075f, BAND_DOLU = .86f, BAND_SAG = .70f, ANA_BEL = .48f, ANA_X = .32f, KAR_BEL = .50f, KAR_X = .74f;
        VisualElement armaEl;
        float bandUst = -1f, bandAlt = -1f;   // sahne bandı (panel pikseli, y aşağı): üst barın altı, gövde panelinin üstü
        void BandOlc(VisualElement ust, VisualElement alt)
        {
            if (ust != null) ust.RegisterCallback<GeometryChangedEvent>(e => { bandUst = ust.worldBound.yMax; });
            if (alt != null) alt.RegisterCallback<GeometryChangedEvent>(e => { bandAlt = alt.worldBound.yMin; });
        }
        void LateUpdate()
        {
            if (!Acik || Katman || root == null || root.Cam == null) return;
            // Kadraj (ekran turu r16: sabit 4,7 m uzaklıkta oyuncunun başı ekran dışında kalıyor, yalnız bacaklar görünüyordu).
            // Uzaklık ölçüden hesaplanır: oyuncu (raketle KAM_BOY m) ekran yüksekliğinin f kadarını kaplar ve ortası ekranın
            // üstünden c oranında durur. Oyuncum'da alt panel ekranın ~%62'sini kapladığı için oyuncu üst %8–%36'ya sığar.
            // 2026-12-14: ana ekranda oyuncu biraz aşağı ve küçük (f .52→.48, c .40→.44): üstteki oyun adı başını örtmesin.
            var a = root.Mac.me; Vector3 p = Kit.W(a.gx, a.gy, 0f); bool dar = Durum != Ekran.Ana;
            bool st = Sahneli; DonAdim(st ? Saat.Dt : 0f); OdakAdim(Saat.Dt); float od = 1f, oy = .5f, fov = st ? 30f : dar ? 50f : 40f, f = dar ? .27f : .48f, c = dar ? .22f : .44f, x = .5f, tanY = Mathf.Tan(fov * .5f * Mathf.Deg2Rad);
            // Ölçülen sahne bandı (2026-12-13, yasin: "menu tasarımında bir sorun var"; ekran turu r42): sabit oranlarla oyuncu ana
            // ekranda maç kartının arkasına (bacaklar kartın altında), Oyuncum'da set adının üstüne, Dünya turu'nda panelin üstünden
            // yarım kafa olarak taşıyordu. Şimdi oyuncu üst barın altı ile gövde panelinin üstü arasındaki banda sığar (yerleşimden
            // ölçülür, cihaz ve ekran ne olursa olsun); ana ekranda ortada, başlıklı ekranlarda sağda (başlık solda kalır).
            float H = doc != null && doc.rootVisualElement != null ? doc.rootVisualElement.worldBound.height : 0f;   // bant panel biriminde ölçülür
            bool ince = dar && !st && H > 1f && bandAlt > 0f && (bandAlt - bandUst) / H * BAND_DOLU < BAND_EN_AZ;
            if (ince)
            {   // 2026-12-26: panel yüksek, çentik payı büyük: oyuncuyu 25 pt'lik banda sığdırmak için kamera 100 m geri kaçıyor, kort yerine düz gri kalıyordu
                f = BAND_EN_AZ; c = bandUst / H + .012f + f * .5f; x = BAND_SAG;
            }
            else if (bandAlt > bandUst + 24f && H > 1f)
            {
                float yuk = (bandAlt - bandUst) / H; f = Mathf.Min(yuk * BAND_DOLU, dar ? .30f : .46f); c = (bandUst + bandAlt) * .5f / H + f * .02f;
                x = dar ? BAND_SAG : .5f;
                // Dükkan ve Oyuncum sahnesi (2026-12-26): bant paneller kısaldığı için iki kat yüksek; seçili parçaya yaklaşır (Menu.Vitrin.cs ODAK).
                if (st) { f = yuk * .97f; c = (bandUst + bandAlt) * .5f / H + yuk * .005f; x = SAHNE_X; od = odak.x; oy = odak.y; }
                // Karakter sekmesi (2026-12-22): yüz ve saç seçilirken bütün boy banda sığınca baş ~20 px kalıyordu; ana ekrandaki gibi
                // belden yukarısı, bandın sağında. Bacaklar panelin arkasında.
                if (Durum == Ekran.Oyuncum && karakterSekme && !sacOdak) { float ust = bandUst / H + .02f; f = Mathf.Clamp((bandAlt / H - ust) / KAR_BEL, .12f, .70f); c = ust + f * .5f; x = KAR_X; od = 1f; oy = .5f; }
                // Ana ekran (2026-12-17, yasin: "Önce oyuncuyu görünür yap"; ekran turu r71): bütün boy banda sığdırılınca gerçek
                // telefonda (çentik ve ev çubuğu payıyla bant ~125 pt) oyuncu ya çok küçük kalıyor ya kartın arkasına düşüyordu.
                // GPT tasarımındaki gibi belden yukarısı görünür: raket ucu bandın üstünde, bel kartın üst kenarında; bacaklar
                // kartın arkasında kalır. ANA_BEL: raket ucundan belin biraz altına kadar boyun oranı (vitrin duruşu, ekran turu
                // r71 Pro Max: uçtan şort beline .55). Oyuncu solda: ad sağ üstte.
                if (!dar)
                {
                    // Üst pay .045 (ekran turu r78): raket başı boy ölçüsünün (KAM_BOY) üstüne taşıyor; .012'de Pro Max'te seviye hapının arkasına giriyordu.
                    // .065 (ekran turu r89): aşağıdan bakışla raket başı daha yukarı düşüyor, .045'te Pro Max'te seviye hapına giriyordu.
                    float ust = bandUst / H + .065f, alt = bandAlt / H;
                    // 2026-12-17 (yasin: "Çok da küçük durmasın oranla biraz heybetli dursa"; ekran turu r81 SE ve 320'de oyuncu küçüktü):
                    // ANA_BEL .62→.48, görünen kısım raket ucundan belin biraz üstüne kadar, oyuncu ~%30 büyük; kamera göz hizası
                    // 1,5→ANA_GOZ m, hafif aşağıdan bakış oyuncuyu heybetli gösterir. x .36→.32: büyüyen dirsek sağ üstteki ada değmesin.
                    f = Mathf.Clamp((alt - ust) / ANA_BEL, .12f, .80f); c = ust + f * .5f; x = ANA_X;
                }
            }
            float tanX = tanY * Mathf.Max(.3f, root.Cam.aspect);
            float uz = KAM_BOY * od / f / (2f * tanY); Vector3 orta = p + new Vector3(0f, KAM_BOY * oy, 0f);
            Vector3 hedef = p + new Vector3(st ? 0f : .12f * uz, st ? KAM_BOY * oy + .07f * uz : dar ? 1.5f * BOY_K : Mathf.Lerp(ANA_GOZ, 1.5f, Mathf.InverseLerp(8f, 12f, uz)), uz);   // uzaktayken (küçük bant, SE) kamera filenin arkasına geçer: file oyunun adının üstüne düşmesin diye göz file bandının üstünde (r259)
            Quaternion bakis = Quaternion.LookRotation(orta - hedef) * Quaternion.AngleAxis(-Mathf.Atan((x - .5f) * 2f * tanX) * Mathf.Rad2Deg, Vector3.up)
                * Quaternion.AngleAxis(Mathf.Atan((.5f - c) * 2f * tanY) * Mathf.Rad2Deg, Vector3.right);
            var t = root.Cam.transform;
            if (kamGecis <= 0f) { kamP = t.position; kamR = t.rotation; }
            kamGecis = Mathf.Min(1f, kamGecis + Saat.Dt / .35f); float u = 1f - (1f - kamGecis) * (1f - kamGecis);
            if (kamGecis >= 1f) { kamP = hedef; kamR = bakis; t.position = hedef; t.rotation = bakis; }
            else { t.position = Vector3.Lerp(kamP, hedef, u); t.rotation = Quaternion.Slerp(kamR, bakis, u); }
            root.Cam.fieldOfView = fov; if (st && root.VitrinS != null) root.VitrinS.Yerles(root.Cam, p, Saat.Dt);
        }

        // ---------- kurulum ----------
        void Kur()
        {
            if (doc == null || doc.rootVisualElement == null) return;
            OlcekHesapla();
            var r = doc.rootVisualElement; r.pickingMode = PickingMode.Ignore; r.Clear();
            r.style.position = Position.Absolute; r.style.left = 0f; r.style.top = 0f; r.style.right = 0f; r.style.bottom = 0f;
            var s = Hud.Guvenli; sonGuvenli = s; sonW = Screen.width; sonH = Screen.height;
            // Dış katman dokunuşu yutar (maça gitmesin); güvenli alan dolgusu içeride.
            kok = new VisualElement(); kok.pickingMode = PickingMode.Position; kok.style.position = Position.Absolute;
            kok.style.left = 0f; kok.style.top = 0f; kok.style.right = 0f; kok.style.bottom = 0f;
            kok.style.paddingLeft = s.xMin; kok.style.paddingRight = Screen.width - s.xMax; kok.style.paddingTop = Screen.height - s.yMax;
            if (Durum == Ekran.Ana) r.Add(UstGolge(Pt(210) + (Screen.height - s.yMax)));   // kulüp gölgesi: kökün arkasında (önce eklenen altta çizilir)
            r.Add(kok); kuruldu = true; govde = null; kartlar.Clear(); sahneEl = eylemEl = null; dukkanAlt = null;
            if (Durum == Ekran.Odul) { OdulKur(); GovdeBasla(); return; }
            if (Durum == Ekran.Istatistik) { IstatKur(); GovdeBasla(); return; }   // 2026-12-20: maç sonu istatistiği (Menu.Istatistik.cs)
            if (Durum == Ekran.Duraklat) { DuraklatKur(); GovdeBasla(); return; }
            if (Durum == Ekran.Rehber) { kok.style.paddingBottom = s.yMin; RehberKur(); GovdeBasla(); return; }
            r.Insert(0, Fon());
            var ustEl = UstBar(); kok.Add(ustEl); if (Sahneli) r.Insert(1, UstSerit(ustEl)); oynaEl = null; armaEl = null; bandUst = bandAlt = -1f;
            if (Durum == Ekran.Ana) AnaKur(); else if (Durum == Ekran.Oyuncum) OyuncumKur(); else if (Durum == Ekran.Dukkan) DukkanKur(); else if (Durum == Ekran.Yol) YolKur(); else if (Durum == Ekran.Kariyer) KariyerKur(); else if (Durum == Ekran.Kupa) KupaKur(); else if (Durum == Ekran.Antrenman) AntrenmanKur(); else if (Durum == Ekran.Gorev) GorevKur(); else if (Durum == Ekran.Arkadas) ArkadasKur(); else if (Durum == Ekran.Canli) CanliKur(); else if (Durum == Ekran.Modlar) ModlarKur(); else AyarlarKur();
            Sikisma(); kok.Add(SekmeCubugu(s.yMin)); GovdeBasla(); BandOlc(ustEl, govde); SahneAc(false);   // 2026-12-17: Ana'da da üst bardan (ad köşede, oyuncunun yanında)
        }
        // Fon (2026-12-13, ekran turu r42): menüde kortun beyaz çizgileri kartın iki yanından ekran kenarına uzanıyor, düz lacivert
        // üst ve turuncu kort bandı yarım kalmış bir sahne gibi görünüyordu. Tam ekran dikey geçiş: üstte hafif koyu (üst bar
        // okunur), ortada açık (oyuncu sahnede), alt yarıda lacivert yoğunlaşır (kartlar sahneden ayrılır, çizgiler kaybolur).
        // Doku bir kez üretilir (1×128), kare başına iş yok. Ödül / duraklat / rehber maçın üstünde açılır: onlarda fon yok.
        static Texture2D fonDoku;
        static VisualElement Fon()
        {
            if (fonDoku == null)
            {
                const int N = 128; fonDoku = new Texture2D(1, N, TextureFormat.RGBA32, false); fonDoku.wrapMode = TextureWrapMode.Clamp; fonDoku.filterMode = FilterMode.Bilinear;
                for (int i = 0; i < N; i++)
                {   // i = 0 ekranın altı (doku v ekseni yukarı)
                    float y = 1f - (float)i / (N - 1);   // 0 üst, 1 alt
                    float a = y < .16f ? Mathf.Lerp(.55f, 0f, y / .16f) : y < .42f ? 0f : y < .78f ? Mathf.SmoothStep(0f, .9f, (y - .42f) / .36f) : Mathf.Lerp(.9f, 1f, (y - .78f) / .22f);
                    fonDoku.SetPixel(0, i, new Color(KOYU.r, KOYU.g, KOYU.b, a));
                }
                fonDoku.Apply(false, true);
            }
            var f = new VisualElement(); f.pickingMode = PickingMode.Ignore; f.style.position = Position.Absolute; f.style.left = f.style.top = f.style.right = f.style.bottom = 0f;
#pragma warning disable 618   // Unity 6'da backgroundSize önerilir; derleme kapısının 2021 başvuru DLL'lerinde yok (Acilis ile aynı)
            f.style.backgroundImage = new StyleBackground(fonDoku); f.style.unityBackgroundScaleMode = ScaleMode.StretchToFill;
#pragma warning restore 618
            return f;
        }
        // Sığmayan içerik ezilmesin (2026-12-26): panelin ve listelerin doğrudan çocukları büzülmez, fazlası kayar. Büyük yazıda başlıkla liste
        // arasındaki satırlar (not, kupa rafı, Hepsini topla) da listenin içine girer; yoksa listeye yer kalmıyor, yazılar üst üste biniyordu.
        void Sikisma()
        {
            if (govde == null) return; ScrollView sv = null; foreach (var c in govde.Children()) if (c is ScrollView && ((ScrollView)c).mode == ScrollViewMode.Vertical) { sv = (ScrollView)c; break; }
            if (buyuk && sv != null && (Durum == Ekran.Gorev || Durum == Ekran.Kariyer || Durum == Ekran.Yol || Durum == Ekran.Kupa || Durum == Ekran.Antrenman)) { int n = govde.IndexOf(sv) - 1; for (int i = 0; i < n; i++) sv.Insert(i, govde[1]); }
            foreach (var c in govde.Children()) if (!(c is ScrollView)) c.style.flexShrink = 0;
            govde.Query<ScrollView>().ForEach(s => { foreach (var c in s.Children()) c.style.flexShrink = 0; });
        }
        void GovdeBasla() { if (govde != null && belir < 1f) { govde.style.opacity = 0f; govde.style.translate = new Translate(0f, Pt(10)); } }

        VisualElement Hap()
        { var h = Kutu(true); Cam(h, .82f); Kose(h, 24); Dolgu(h, 8, 12); h.style.minHeight = Pt(46); Cerceve(h, 1, CERCEVE); return h; }

        VisualElement UstBar()
        {
            var I = Kayit.I; var ust = Kutu(true); ust.style.justifyContent = Justify.SpaceBetween; ust.style.marginLeft = ust.style.marginRight = Pt(kenar); ust.style.marginTop = Pt(12); ust.style.flexShrink = 0; if (buyuk) { ust.style.flexWrap = Wrap.Wrap; ust.style.justifyContent = Justify.FlexStart; }   // sığmazsa ikinci sıraya iner
            // 2026-12-12: seviye hapı Gelişim yoluna, Top hapı Dükkan'a götürür (dokunma alanı 44 pt; Birdie üst barıyla aynı).
            // 2026-12-16 (GPT tasarımı): seviye hapında yıldızlı kalkan simgesi, altında limon XP çubuğu; sıra Seviye, Top, Vuruşlar.
            // Hap iç kenarı 14 → 10: üç hap simgeleriyle 320 pt'ye sığsın.
            var sv = Hap(); Dokunur(sv, () => Ac(Ekran.Yol));
            var ys = Simge("simge_yildiz", 24, ALTIN_P); ys.style.marginRight = Pt(8); if (!buyuk && !dar) sv.Add(ys); YolNokta(ys);
            var sk = Kutu(); sk.Add(Yazi(Dil.F("Seviye {0}", I.Seviye), Y_YARDIM, KREM, true));
            int var_, gerek; I.SeviyeIci(out var_, out gerek);
            var c = Cubuk(gerek > 0 ? (float)var_ / gerek : 1f, 6, LIMON); c.style.width = Pt(48); c.style.marginTop = Pt(4); if (!buyuk) sk.Add(c); sv.Add(sk);
            if (Kayit.YolHazir > 0) Erisim.Ad(sv, null, Dil.T("ödülün hazır"));
            var tp = Hap(); Dokunur(tp, () => Ac(Ekran.Dukkan)); tp.Add(TopSimge(20f / (1f + (yaziK - 1f) * .6f))); tp.Add(Yazi(Bin(I.top), dar ? Y_YARDIM : Y_GOVDE, KREM, true));
            // 2026-12-13: Vuruşlar hapı, vuruş rehberine götürür (tek elle her vuruş nasıl yapılır). Üç hap yan yana sığsın diye yazısı Y_YARDIM.
            // 2026-12-26 (tasarım bulguları, 4. madde): üçüncü hap Görevler; toplanacak ödülün sayısı burada, ana ekranda tek ödül yeri.
            // Vuruş rehberi "Diğer modlar"da, Ayarlar'da ve duraklatta durur.
            var rh = Hap();
            Dokunur(rh, () => { if (Durum != Ekran.Gorev) Ac(Ekran.Gorev); }); rh.Add(Yazi("Görevler", Y_DIP, KREM, true)); GorevRozeti(rh);
            // 2026-12-15 (r61): büyük ölçekte 390 ve SE'de "Vuruşlar" iki satıra bölünüyordu. Çubuk 64→40, kenar 16→12, yazılar tek satır.
            foreach (var h in new[] { sv, rh, tp }) { h.style.flexShrink = 0f; Dolgu(h, 8, 8); foreach (var y in h.Children()) y.style.whiteSpace = WhiteSpace.NoWrap; }
            // 2026-12-26: üst bar sistem çubukları gibi en çok %20 büyür (üç hap tek sırada kalmalı); büyük yazıda yıldız ve XP çubuğu düşer.
            if (yaziK > 1.2f) foreach (var h in new[] { sv, rh, tp }) h.Query<Label>().ForEach(l => l.style.fontSize = Pt((l.parent == tp ? Y_GOVDE : l.parent == rh ? Y_DIP : Y_YARDIM) * 1.2f));
            sv.style.marginRight = tp.style.marginRight = Pt(dar ? 4 : 8);
            foreach (var y in sk.Children()) y.style.whiteSpace = WhiteSpace.NoWrap;
            ust.Add(sv); ust.Add(tp); ust.Add(rh); return ust;
        }
        void Dokunur(VisualElement e, System.Action tik)
        {
            e.pickingMode = PickingMode.Position; e.style.minHeight = Pt(44); Erisim.Isle(e, ErisimRol.Dugme, tik);
            e.RegisterCallback<ClickEvent>(ev => { ev.StopPropagation(); if (TikSes != null) TikSes(); tik(); });
        }
        static string Bin(int n) { return n >= 1000 ? (n / 1000) + (Dil.En ? "," : ".") + (n % 1000).ToString("000") : n.ToString(); }   // binlik ayırıcı: 1.240 / 1,240

        VisualElement SekmeCubugu(float altBosluk)
        {
            // 2026-12-13: yüzen hap (Birdie alt çubuğu): kenarlardan 12 pt içeride, yuvarlak.
            // 2026-12-14 (Kort Kulübü): koyu orman zemin, ince altın çerçeve. Seçili sekme: altın simge, kalın krem yazı ve altında
            // kısa altın çizgi (yalnız renk değil: kalınlık ve çizgi de değişir). Dolu sarı hap kaldırıldı, sakin ve asil dursun.
            // 2026-12-16 (GPT tasarımı): yüzen hap yerine alta yapışık tam genişlik çubuk (panel ile birleşir), üstünde ince altın
            // çizgi. Seçili sekme parlak altın simge ve kalın altın yazı, altında altın çizgi (yalnız renk değil: kalınlık ve çizgi).
            var dis = Kutu(); dis.name = "sekme"; dis.style.flexShrink = 0; dis.style.paddingBottom = Mathf.Max(Pt(8), altBosluk); dis.style.backgroundColor = SEKME_ZEMIN;
            dis.style.borderTopWidth = Pt(1); dis.style.borderTopColor = CERCEVE;
            // Kök güvenli alan dolgusu taşır; çubuk zemini ekran kenarına kadar uzansın (çentikli telefonda alt boşluk da koyu).
            dis.style.marginLeft = -Hud.Guvenli.xMin; dis.style.marginRight = -(Screen.width - Hud.Guvenli.xMax);
            var cb = Kutu(true); cb.style.paddingLeft = cb.style.paddingRight = Mathf.Max(Pt(4), Hud.Guvenli.xMin); dis.Add(cb);
            // 2026-12-12: dördüncü sekme Dükkan (günlük hediye + günün vitrini). Hediye hazırsa simgenin yanında altın nokta;
            // aynı bilgi Dükkan'da yazıyla durur (yalnız renkle anlam yok).
            string[] ad = { "Oyna", "Oyuncum", "Dükkan", "Ayarlar" }, sm = { "simge_oyna", "simge_oyuncum", "simge_dukkan", "simge_ayarlar" }; Ekran[] ek = { Ekran.Ana, Ekran.Oyuncum, Ekran.Dukkan, Ekran.Ayarlar };
            bool hediye = Kayit.I.HediyeHazir(Kayit.Gun()) || Kayit.TakimHazirAdet > 0;   // 2026-12-22: takım ödülü de
            for (int i = 0; i < 4; i++)
            {
                Ekran hedef = ek[i]; bool sec = Durum == hedef;
                var d = new VisualElement(); d.pickingMode = PickingMode.Position; d.style.flexGrow = 1; d.style.flexBasis = 0; d.style.height = Pt(64); d.style.alignItems = Align.Center; d.style.justifyContent = Justify.Center;
                var sm_ = Simge(sm[i], 26, sec ? LIMON : SOLUK); d.Add(sm_);
                if (hedef == Ekran.Dukkan && hediye) { var nk = Kutu(); nk.style.position = Position.Absolute; nk.style.right = Pt(-5); nk.style.top = Pt(-3); nk.style.width = nk.style.height = Pt(10); Kose(nk, 5); nk.style.backgroundColor = ALTIN_P; Cerceve(nk, 2, SEKME_ZEMIN); sm_.Add(nk); }
                var yz = Yazi(ad[i], Y_DIP, sec ? LIMON : SOLUK, sec); yz.style.marginTop = Pt(4); yz.style.whiteSpace = WhiteSpace.NoWrap; yz.style.fontSize = Pt(Y_DIP * Mathf.Min(yaziK, dar ? 1.1f : 1.25f)); d.Add(yz);   // sekme adı az büyür: dört ad yan yana sığmalı (iOS sekme çubuğu da büyümez)
                var cz = Kutu(); cz.style.width = Pt(30); cz.style.height = Pt(3); Kose(cz, 1.5f); cz.style.marginTop = Pt(4); cz.style.backgroundColor = sec ? LIMON : new Color(0, 0, 0, 0); d.Add(cz);
                Erisim.Isle(d, ErisimRol.Dugme, () => { if (Durum != hedef) { if (TikSes != null) TikSes(); Ac(hedef); } }, sec); if (hedef == Ekran.Dukkan && hediye) Erisim.Ad(d, null, Dil.T("ödülün hazır"));
                d.RegisterCallback<ClickEvent>(e => { e.StopPropagation(); if (Durum != hedef) { if (TikSes != null) TikSes(); Ac(hedef); } });
                cb.Add(d);
            }
            return dis;
        }

        // ---------- ana ekran ----------
        // Ana ekran (2026-12-13, yasin: "menü tasarımları bir oyun için yetersiz"): Birdie'nin maç kartı dili. Üstte turnuva ve kort,
        // ortada SEN – RAKİP karşılaşması (rozetler + büyük VS), altında tur yolu, kazanç rozetleri ve tek büyük OYNA düğmesi.
        // 2026-12-14 (yasin: "Kort Kulübü gibi olsun asil"; tasarım sayfası "Tennis Smash menü: 5 tasarım dili", 1. seçenek):
        // kart koyu camdan krem karta döndü (içte ince çift çerçeve, kulüp davetiyesi gibi). Başlıklar serif, vurgu mor, ayrıntı
        // altın. OYNA koyu orman yeşili, içinde ince altın çizgi, serif ve geniş harf aralığı. Üstte oyun adı ve altın süs çizgisi,
        // arkasında yukarıdan inen koyu yeşil gölge (sahne görünür kalır; yazı okunur). Bilgiler, düğmeler ve akış aynı.
        // Bilerek yok: tasarımdaki çim deseni zemini (oyuncu ve kort sahnesi menünün arkasında gerçek 3B olarak duruyor; üstüne
        // desen çizmek oyuncuyu örterdi) ve kart gölgesi (UI Toolkit'te box-shadow yok; yerine kartın altında koyu kenar).
        static Texture2D ustGolge;
        static Texture2D UstGolgeDoku()
        {
            if (ustGolge != null) return ustGolge;
            const int N = 64; ustGolge = new Texture2D(1, N, TextureFormat.RGBA32, false); ustGolge.wrapMode = TextureWrapMode.Clamp; ustGolge.filterMode = FilterMode.Bilinear;
            for (int y = 0; y < N; y++) { float u = y / (float)(N - 1); float a = .92f * u * u * (3f - 2f * u); ustGolge.SetPixel(0, y, new Color(KOYU.r, KOYU.g, KOYU.b, a)); }   // y=0 alt (saydam), üst koyu
            ustGolge.Apply(false, true); return ustGolge;
        }
        VisualElement UstGolge(float boy)
        {
            var g = Kutu(); g.style.position = Position.Absolute; g.style.left = 0f; g.style.right = 0f; g.style.top = 0f; g.style.height = boy;
            g.style.backgroundImage = new StyleBackground(UstGolgeDoku()); g.style.unityBackgroundScaleMode = ScaleMode.StretchToFill; return g;
        }
        // Oyun adı (2026-12-16, GPT tasarımı): "TENNIS / SMASH" iki satır, kalın dar yazı, koyu kontur ve gölge (görsel değil,
        // yazı; Türkçe ve ölçek bozulmaz). Altında altın çizgi – top – altın çizgi süsü.
        // 2026-12-17 (yasin: "Önce oyuncuyu görünür yap"; ekran turu r71): ortada duran ad, gerçek pt ölçüsüyle büyüyen maç kartıyla
        // birlikte oyuncuya yer bırakmıyordu; oyuncu yalnız Pro Max'te kartın üstünde görünüyor, 390 pt'de kartın arkasında
        // kalıyordu. GPT tasarımındaki gibi ad sahnenin bir köşesine geçti (sağ üst; raket oyuncunun sağ omzunda, ekranda solda
        // durduğu için sol köşe raketle çakışırdı) ve biraz küçüldü. Oyuncu adın yanında, belden yukarısı kartın üstünde durur.
        VisualElement Arma()
        {
            var a = Kutu(); a.style.alignItems = Align.FlexEnd; a.style.alignSelf = Align.FlexEnd;
            a.style.marginTop = Pt(kisa ? 4 : 10); a.style.marginRight = Pt(18); bool ufak = dar && cokKisa;   // 320×568: kart uzun, ad küçülür
            var u1 = Parlak("TENNIS", ufak ? 22 : kisa ? 30 : 38, KREM, 2.2f); u1.style.letterSpacing = Pt(1.5f); a.Add(u1);
            var u2 = Parlak("SMASH", ufak ? 26 : kisa ? 35 : 44, KREM, 2.4f); u2.style.letterSpacing = Pt(1.5f); u2.style.marginTop = Pt(kisa ? -10 : -12); a.Add(u2);
            var sus = Kutu(true); sus.style.marginTop = Pt(-2);
            var c1 = Kutu(); c1.style.width = Pt(28); c1.style.height = Pt(2); c1.style.backgroundColor = ALTIN_P; sus.Add(c1);
            var tp = TopSimge(12); tp.style.marginLeft = tp.style.marginRight = Pt(6); sus.Add(tp);
            var c2 = Kutu(); c2.style.width = Pt(28); c2.style.height = Pt(2); c2.style.backgroundColor = ALTIN_P; sus.Add(c2);
            a.Add(sus); return a;
        }
        VisualElement Madalyon(string yazi, Color zemin, Color yaziRenk, float cap, bool halka)
        {
            var m = Kutu(); m.style.width = m.style.height = Pt(cap); Kose(m, cap * .5f); m.style.backgroundColor = zemin; m.style.alignItems = Align.Center; m.style.justifyContent = Justify.Center; m.style.flexShrink = 0;
            Cerceve(m, 2.5f, halka ? ALTIN_P : CERCEVE);
            if (yazi == null) { m.Add(Simge("simge_oyuncum", cap * .5f, yaziRenk)); return m; }   // sen: kişi simgesi (adı altında yazar)
            Erisim.Isle(m, ErisimRol.Gizli);   // harf adın kısaltması, ad yanında okunur
            var l = Baslik(yazi, cap * .34f, yaziRenk); l.style.fontSize = Pt(cap * .34f); l.style.unityTextAlign = TextAnchor.MiddleCenter; l.style.whiteSpace = WhiteSpace.NoWrap; m.Add(l); return m;
        }
        // Madalyon harfi: adın ilk harfi, her ekranda aynı (2026-12-26, bulgular 8. madde: Can Ilgaz ana ekranda C, Rakipler'de I idi).
        static string Harf(string ad) { return string.IsNullOrEmpty(ad) ? "?" : char.IsUpper(ad[0]) ? ad.Substring(0, 1) : Dil.Ust(ad.Substring(0, 1)); }
        // Oyuncu adı madalyonun altında, yazıldığı gibi (2026-12-26: adlar büyük harfe çevrilmez; Türkçe büyütme yabancı adı bozuyordu, "DİEGO").
        VisualElement Oyuncu(string harf, string ad, Color zemin, bool halka, string alt = null, Color altRenk = default(Color))
        {
            var o = Kutu(); o.style.alignItems = Align.Center; o.style.flexGrow = 1; o.style.flexBasis = 0;
            o.Add(Madalyon(harf, zemin, KREM, cokKisa ? 40 : kisa ? 48 : 56, halka));
            var l = Baslik(ad, Y_YARDIM, KREM); l.style.marginTop = Pt(4); l.style.whiteSpace = TekSatir; l.style.unityTextAlign = TextAnchor.MiddleCenter; o.Add(l);
            // Karşılaşma geçmişi (2026-12-19): rakip adının altında tek satır, en küçük yazı boyu; satır taşmasın diye NoWrap.
            if (alt != null) { var a = Yazi(alt, Y_DIP, altRenk, altRenk == KREM); a.style.marginTop = Pt(4); a.style.whiteSpace = TekSatir; a.style.unityTextAlign = TextAnchor.MiddleCenter; o.Add(a); }
            return o;
        }
        // Sıradaki rakiple geçmiş: hiç oynanmadıysa "İlk karşılaşma", baş rakipse kalın krem "Baş rakibin · g–y".
        static string GecmisSatir(int no, out bool bas)
        {
            var K = Kayit.K; bas = no >= 0 && K.BasRakip == no; if (no < 0) return null;
            if (K.Oynanan(no) == 0) return "İlk karşılaşma";
            return bas ? Dil.F("Baş rakibin · {0}–{1}", K.gal[no], K.yen[no]) : Dil.F("Aranızda {0}–{1}", K.gal[no], K.yen[no]);
        }
        void AnaKur()
        {
            // Arka gölge kökün altında, güvenli alanın da üstünü örter (Kur'da kökten önce eklenir: bkz. UstGolge çağrısı).
            var arma = Arma(); kok.Add(arma); armaEl = arma; if (buyuk) arma.style.display = DisplayStyle.None;   // ad sahnenin sağ üst köşesinde; sahne bandı üst bardan başlar (BandOlc)
            var bos = Kutu(); bos.style.flexGrow = 1; kok.Add(bos);
            // 2026-12-16 (GPT tasarımı): maç kartı krem davetiyeden koyu yeşil panele döndü; üstte ince altın çizgi, alttaki sekme
            // çubuğuyla birleşik. Akış aynı: turnuva ve kort, SEN – VS – rakip, tur yolu, kazançlar, Turnuvalar + OYNA.
            var alt = Kutu(); alt.style.backgroundColor = new Color(PANEL.r, PANEL.g, PANEL.b, .97f);
            alt.style.borderTopLeftRadius = alt.style.borderTopRightRadius = Pt(24); Dolgu(alt, cokKisa ? 8 : kisa ? 12 : 16, kenar);
            alt.style.borderTopWidth = Pt(1.5f); alt.style.borderLeftWidth = alt.style.borderRightWidth = Pt(1.5f);
            alt.style.borderTopColor = alt.style.borderLeftColor = alt.style.borderRightColor = CERCEVE;
            // Büyük yazıda kart ekranı aşar: içerik kayar, OYNA altta hep görünür (2026-12-26).
            VisualElement dip = alt; if (buyuk) { alt.style.flexShrink = 1; alt.style.minHeight = 0; var asv = new ScrollView(ScrollViewMode.Vertical); asv.style.flexShrink = 1; asv.style.minHeight = 0; asv.horizontalScrollerVisibility = ScrollerVisibility.Hidden; asv.verticalScrollerVisibility = ScrollerVisibility.Hidden; alt.Add(asv); alt = asv; }
            // Başlık: defne + turnuva adı, altında kort.
            var ust = Kutu(true); ust.style.justifyContent = Justify.Center; if (buyuk) ust.style.flexWrap = Wrap.Wrap;
            var df = Simge("simge_defne", 24, ALTIN_P); df.style.marginRight = Pt(8); ust.Add(df);
            var tbas = Parlak(turnuva.Length > 0 ? turnuva : "Sıradaki maç", Y_BASLIK3, KREM, 0f); tbas.style.flexShrink = 1; ust.Add(tbas);
            // Kısa ekranda (2026-12-17, yasin: oyuncu "heybetli dursun"; gerçek iPhone 16 da güvenli alanla kısa sayılır) kort
            // başlığın yanında küçük yazı: bir satır kazanılır, oyuncunun bandı büyür. Dar (320) ekranda kort yazılmaz.
            if (kisa && zemin.Length > 0 && !dar)
            {
                var ks = Simge("simge_konum", 14, SOLUK); ks.style.marginLeft = Pt(12); ks.style.marginRight = Pt(4); ust.Add(ks);
                var zy = Yazi(Dil.Zemin(zemin), Y_YARDIM, SOLUK); zy.style.whiteSpace = WhiteSpace.NoWrap; ust.Add(zy);
            }
            ust.style.alignItems = Align.Center;
            alt.Add(ust);
            if (zemin.Length > 0 && !kisa)
            {
                var zr = Kutu(true); zr.style.justifyContent = Justify.Center; zr.style.marginTop = Pt(4);
                var ks = Simge("simge_konum", 14, SOLUK); ks.style.marginRight = Pt(4); zr.Add(ks); zr.Add(Yazi(Dil.F("{0} kort", Dil.Zemin(zemin)), Y_YARDIM, SOLUK)); alt.Add(zr);
            }
            // Karşılaşma: SEN (orman yeşili, altın halka) — VS (mor kutu) — rakip (mor). Ad madalyonun altında yazıyla.
            var vs = Kutu(true); vs.style.marginTop = Pt(kisa ? 8 : 12); vs.style.alignItems = Align.FlexStart;
            string rad = Dil.T(rakip.Length > 0 ? rakip : siradaki);
            vs.Add(Oyuncu(null, Dil.T("Sen"), ORMAN, true));
            var vk = Kutu(); vk.style.backgroundColor = MOR; Kose(vk, 12); Cerceve(vk, 2, CERCEVE); Dolgu(vk, 4, 12); vk.style.marginTop = Pt(kisa ? 8 : 12);
            vk.Add(Parlak("VS", Y_BASLIK2, KREM, 0f)); vs.Add(vk);
            // 2026-12-19 (adlı kadro): tam ad; dar (320) ekranda yalnız soyad, sütuna sığsın. Altında karşılaşma geçmişi.
            string rh = Harf(rad); if (dar && rakipNo >= 0) rad = Dil.T(Kadro.U[rakipNo].ad);
            bool basR; string gs = GecmisSatir(rakipNo, out basR);
            vs.Add(Oyuncu(rh, rad.Length > 0 ? rad : Dil.T("Rakip"), RAKIP_RENK, false, dar && cokKisa ? null : gs, basR ? KREM : SOLUK));
            alt.Add(vs);
            // İpucu: rakibin tarzı, tek satır (bilgi simgesiyle). Kısa ekranda yer açmak için gösterilmez; maç başında duyuru olarak da çıkar.
            // 2026-12-28 (Core/Tempo.cs): rakip yavaş ya da sert oynayacaksa burada açıkça o yazar; rakibin ipucu maç başı duyurusunda kalır.
            string ipTempo = rakipNo >= 0 ? Tempo.Durum(Kayit.K.tempo, Zorluk.Kip) : "", ipYazi = ipTempo.Length > 0 ? ipTempo : ipucu;
            if (ipYazi.Length > 0 && !kisa)
            {
                var ir = Kutu(true); ir.style.justifyContent = Justify.Center; ir.style.marginTop = Pt(8);
                var bs = Simge("simge_bilgi", 14, SOLUK); bs.style.marginRight = Pt(4); ir.Add(bs);
                var il = Yazi(ipYazi, Y_DIP, SOLUK); il.style.flexShrink = 1; ir.Add(il); alt.Add(ir);
            }

            // Tur yolu (2026-12-16): tek şerit, üç bölüm. Şimdiki tur limon çerçeveli ve kalın; geçilen onaylı; sıradakiler soluk.
            // 2026-12-26: dolu altın düğme gibi duruyordu; seçili olan her yerde limon, dolu limon yalnız dokunulanda.
            // Aralarda ok. Dar ekranda kısa adlar.
            if (turnuva.Length > 0)
            {
                var tc = Kutu(true); tc.style.marginTop = Pt(kisa ? 8 : 12); tc.style.backgroundColor = KOYU; Kose(tc, 16); Cerceve(tc, 1, CERCEVE); Dolgu(tc, 4, 4); if (buyuk) { tc.style.flexDirection = FlexDirection.Column; tc.style.alignItems = Align.Stretch; }
                string[] kisaAd = { "Çeyrek", "Yarı", "Final" };
                for (int k = 0; k < Kariyer.TUR_N; k++)
                {
                    bool gec = k < Kayit.K.tur, simdi = k == Kayit.K.tur;
                    var b = Kutu(true); b.style.flexGrow = 1; b.style.paddingLeft = b.style.paddingRight = Pt(dar ? 4 : 8); b.style.justifyContent = Justify.Center; b.style.minHeight = Pt(36); Kose(b, 12);
                    if (simdi) Cerceve(b, 2f, LIMON);
                    if (gec) { var on = Simge("simge_onay", 14, LIMON); on.style.marginRight = Pt(4); b.Add(on); }
                    var ad = Yazi(dar ? kisaAd[k] : Kariyer.TUR_AD[k], Y_DIP, simdi ? LIMON : gec ? KREM : SOLUK, simdi || gec); ad.style.whiteSpace = WhiteSpace.NoWrap; b.Add(ad);
                    tc.Add(b);
                    if (k < Kariyer.TUR_N - 1 && !buyuk) { var ok = Simge("simge_ileri", 12, SOLUK); ok.style.marginLeft = ok.style.marginRight = Pt(4); tc.Add(ok); }
                }
                alt.Add(tc);
            }
            alt.Add(KazancSerit());
            OynaAltKur(alt, dip); kok.Add(dip); govde = dip;
        }
        // Ana ekranın alt düzeni (2026-12-26, tasarım bulguları 4. madde: ekranda 12 dokunma yeri vardı, ödüller üç ayrı yerdeydi).
        // Yasin iki düzenden sakin olanı seçti: OYNA tam genişlik, altında iki ikincil, Turnuvalar ve Diğer modlar (Antrenman, Arkadaş maçı,
        // Vuruş rehberi).
        void OynaAltKur(VisualElement ic, VisualElement dip)
        {
            float ar = kisa ? 8 : 12;
            var oy = Birincil("OYNA", dar && cokKisa ? D_ORTA : kisa ? D_BUYUK : D_ANA, "simge_oyna", () => { if (OynaIstendi != null) OynaIstendi(); }, kisa ? 32 : 36); oy.style.marginTop = Pt(ar); oynaEl = oy;
            dip.Add(oy);
            var st = Kutu(true); st.style.marginTop = Pt(ar); st.style.marginBottom = Pt(4); st.style.alignItems = Align.Stretch; if (buyuk) st.style.flexDirection = FlexDirection.Column;
            var tb = TurnuvalarDugmesi(kisa ? D_KUCUK : D_ORTA); var dm = Ikincil("Diğer modlar", kisa ? D_KUCUK : D_ORTA, null, () => Ac(Ekran.Modlar), dar ? Y_YARDIM : Y_GOVDE);
            foreach (var d in new[] { tb, dm }) { d.style.flexGrow = 1; if (!buyuk) d.style.flexBasis = 0; d.style.flexShrink = buyuk ? 0 : 1; Dolgu(d, 0, 8); }
            if (buyuk) tb.style.marginBottom = Pt(12); else tb.style.marginRight = Pt(12); st.Add(tb); st.Add(dm); (buyuk ? ic : dip).Add(st);
        }
        // Kazanç şeridi (2026-12-26): üç kutu yerine tek şerit; bu maçı kazanınca gelen toplam, altında neyden geldiği. Rakamlar Core'dan
        // (uydurma sayı yok). Kupa yalnız finalde verilir: finalden önce "Finalde kupa" diye ayrıca yazar, toplama girmez.
        VisualElement KazancSerit()
        {
            bool kup = turnuva.Length > 0, fin = kup && Kayit.K.tur == Kariyer.TUR_N - 1, gun = Kayit.I.GalibiyetHak(Kayit.Gun()) > 0, bek = gun && Kayit.I.sonGun == Kayit.Gun(); int kt = Kayit.K.Simdi.kupaTop;
            int top = Ilerleme.TOP_OYNA + Ilerleme.TOP_KAZAN + Kariyer.TurTop(Kayit.K.turnuva) + (gun ? Ilerleme.TOP_GUN : 0) + (fin ? kt : 0);
            var k = KartKutu(16); Dolgu(k, 8, 12); k.style.marginTop = Pt(kisa ? 8 : 12); k.style.flexDirection = FlexDirection.Row; k.style.alignItems = Align.Center; k.style.flexShrink = 0;
            var o = Kutu(); o.style.flexGrow = 1; o.style.flexShrink = 1; o.style.flexBasis = 0; o.style.marginRight = Pt(12); o.Add(Yazi("Kazanırsan", Y_YARDIM, KREM, true));
            string s = fin ? Dil.F(bek ? "Kupa +{0} ve bekleyen galibiyet ödülü +{1} içinde" : gun ? "Kupa +{0} ve günün ilk galibiyeti +{1} içinde" : "Kupa +{0} içinde", kt, Ilerleme.TOP_GUN) : gun ? Dil.F(bek ? "Bekleyen galibiyet ödülü +{0} içinde" : "Günün ilk galibiyeti +{0} içinde", Ilerleme.TOP_GUN) : "";
            if (kup && !fin && !(kisa && s.Length > 0)) { string f = Dil.F("Finalde kupa +{0}", kt); s = s.Length > 0 ? Dil.F("{0} · {1}", s, f) : f; }
            if (cokKisa) s = "";   // SE ve 320: yalnız toplam; oyuncuya ve karşılaşmaya yer kalsın
            if (s.Length > 0) { var a = Yazi(s, Y_DIP, SOLUK); a.style.marginTop = Pt(4); o.Add(a); } k.Add(o);
            var t = Kutu(true); t.style.flexShrink = 0; t.Add(TopSimge(24)); var n = Baslik("+" + top, Y_BASLIK2, ALTIN_P); n.style.whiteSpace = WhiteSpace.NoWrap; t.Add(n); Yanina(k, o, t); return k;
        }
        // Diğer modlar sayfası (2026-12-26): alttan açılan panel, sağ üstte Kapat. Üç satır, hepsi eşit; ödül ve süre yok.
        void ModlarKur()
        {
            var bos = Kutu(); bos.style.flexGrow = 1; bos.style.minHeight = Pt(40); kok.Add(bos);
            var gv = Panel(58f); if (!buyuk) { gv.style.height = StyleKeyword.Auto; gv.style.paddingBottom = Pt(12); } gv.Add(EkranBasi("simge_oyna", "Diğer modlar"));
            var sv = new ScrollView(ScrollViewMode.Vertical); sv.style.flexGrow = 1; sv.style.flexShrink = 1; sv.style.marginTop = Pt(8); sv.horizontalScrollerVisibility = ScrollerVisibility.Hidden; sv.verticalScrollerVisibility = ScrollerVisibility.Hidden;
            sv.Add(ModSatir("simge_raket", "Antrenman", "Top makinesi, hedefli drill ve serbest ralli", () => Ac(Ekran.Antrenman)));
            sv.Add(ModSatir("simge_sohbet", "Arkadaş maçı", "Arkadaşının oyun tarzına karşı ya da canlı oyna", ArkadasAc));
            sv.Add(ModSatir("simge_bilgi", "Vuruş rehberi", "Her vuruş tek başparmakla nasıl yapılır.", () => RehberAc(Ekran.Modlar)));
            gv.Add(sv); kok.Add(gv);
        }
        VisualElement ModSatir(string simge, string ad, string ne, System.Action tik)
        {
            var k = new VisualElement(); k.style.flexDirection = FlexDirection.Row; k.style.alignItems = Align.Center; k.style.backgroundColor = KART; Kose(k, 16); Cerceve(k, 1.5f, CERCEVE); Dolgu(k, 12, 16); k.style.marginTop = Pt(8); k.style.flexShrink = 0; Dokunur(k, tik); k.style.minHeight = Pt(64);
            var s = Simge(simge, 28, KREM); s.style.marginRight = Pt(12); k.Add(s); var o = Kutu(); o.style.flexGrow = 1; o.style.flexShrink = 1; o.style.flexBasis = 0;
            o.Add(Yazi(ad, Y_GOVDE, KREM, true)); var a = Yazi(ne, Y_DIP, SOLUK); a.style.marginTop = Pt(4); o.Add(a); k.Add(o); return SagSimge(k, "simge_ileri", KREM, 16);
        }

        // ---------- oyuncum ----------
        void OyuncumKur()
        {
            // Sahne boşluğu: oyuncu burada görünür (sağda). Solda ekran başlığı, set adı / önizleme etiketi.
            var sahne = Kutu(); sahne.style.flexGrow = 1; sahne.style.minHeight = Pt(buyuk ? 64 : cokKisa ? 128 : 150); Dolgu(sahne, 8, 16); sahneEl = sahne;
            OyuncumSahne(sahne); CevirKur(sahne);
            kok.Add(sahne);

            var gv = Panel(cokKisa ? 60f : yetenekSekme ? 58f : kisa ? 57f : 50f);   // 2026-12-26: çentikli 390 pt telefonda ilk kart satırı bütün görünsün ("Giyili" kesiliyordu)
            gv.style.paddingTop = Pt(12);
            // Bölümlü denetim (2026-12-16, GPT tasarımı): seçili sekme dolu limon, kalın koyu yazı (2026-12-26: altından; seçili olan her yerde limon).
            var seg = Kutu(true); seg.style.backgroundColor = KOYU; Kose(seg, 16); Dolgu(seg, 4, 4); Cerceve(seg, 1, CERCEVE); if (buyuk) seg.style.flexWrap = Wrap.Wrap; seg.style.flexShrink = 0;
            // 2026-12-22 (Menu.Karakter.cs): dördüncü sekme "Karakter". Dört ad sığsın diye yazı bir kademe küçük, genişlik eşit değil
            // yazıya göre (artan yer eşit paylaşılır), düğmenin yan boşluğu 14 → 4 pt.
            string[] sekme = { "Karakter", "Görünüm", "Sevinç", "Yetenek" };
            int simdi = yetenekSekme ? 3 : sevincSekme ? 2 : karakterSekme ? 0 : 1;
            for (int i = 0; i < sekme.Length; i++)
            {
                int ii = i; bool sec = i == simdi;
                var d = SimgeDugme(sekme[i], D_KUCUK - 4, null, sec ? LIMON : new Color(0, 0, 0, 0), sec ? LIMON_YAZI : SOLUK, sec ? (System.Action)null : () =>
                {
                    yetenekSekme = ii == 3; sevincSekme = ii == 2; karakterSekme = ii == 0;
                    kategori = sevincSekme ? (int)Kategori.Sevinc : kategori == (int)Kategori.Sevinc ? 0 : kategori;
                    secili = -1; OnizleSifirla(); root.Giydir(Kayit.giyili); Kur();
                }, dar ? Y_DIP : Y_YARDIM);
                d.style.flexGrow = 1; d.style.flexShrink = 1; Dolgu(d, 0, 4); Kose(d, 12); { var eb = (ErisimBilgi)d.userData; eb.secili = sec; eb.pasif = false; } if (buyuk) d.style.width = Length.Percent(48); seg.Add(d);
            }
            gv.Add(seg);
            if (yetenekSekme) YetenekKur(gv); else if (karakterSekme) KarakterKur(gv); else GorunumKur(gv);
            kok.Add(gv);
        }

        // Sahne yazısı (set adı / önizleme etiketi): kart seçiminde yalnız bu yenilenir (tarama perf 2, 2026-12-13).
        // 2026-12-16: üstte defne + "Oyuncum" başlığı (GPT tasarımı), altında set adı ve durum.
        void OyuncumSahne(VisualElement sahne)
        {
            sahne.Clear();
            var bas = Kutu(); bas.style.alignItems = Align.FlexStart; bas.style.flexShrink = 0;
            if (!buyuk && !cokKisa) bas.Add(Defne(30, ALTIN_P, false));
            bas.Add(Parlak("Oyuncum", Y_BASLIK2, KREM, 1.5f)); sahne.Add(bas); if (buyuk) return;   // büyük yazı: parçanın adı ve durumu alttaki çubukta
            if (yetenekSekme) { var yn = Yazi("Maçla gelişen beş yetenek", Y_YARDIM, KREM); yn.style.marginTop = Pt(4); SahneYazi(yn); sahne.Add(yn); return; }
            if (karakterSekme)
            {
                var ks = Baslik(Kayit.kisi.beden == Kisi.KADIN ? "Kadın oyuncu" : "Erkek oyuncu", Y_GOVDE, KREM); ks.style.marginTop = Pt(8); sahne.Add(ks);
                sahne.Add(Yazi("Sadece görünüş", Y_YARDIM, KREM)); return;
            }
            bool oniz = secili >= 0 && Kayit.giyili[(int)Kayit.P[secili].kat] != secili;
            if (sevincSekme)
            {
                var ss = Baslik(Kayit.P[onizle[(int)Kategori.Sevinc]].ad, Y_GOVDE, KREM); ss.style.marginTop = Pt(8); if (!(dar && cokKisa)) sahne.Add(SahneYazi(ss));   // 320×568: ad alttaki çubukta var, sahnede satırlar biniyordu
                if (!oniz) sahne.Add(SahneYazi(Yazi("Sayı kazanınca oyuncun bunu yapar", Y_YARDIM, KREM)));
                if (oniz) { var et2 = Yazi("Önizleme", Y_YARDIM, ORMAN, true); et2.style.backgroundColor = KREM_D; Kose(et2, 8); Dolgu(et2, 4, 8); et2.style.alignSelf = Align.FlexStart; et2.style.marginTop = Pt(8); sahne.Add(et2); }
                return;
            }
            // Denerken parçanın adı alttaki satın alma satırındadır; burada formanın adı ikinci bir ad olurdu (320 pt'de başlığa biniyordu, r285).
            if (!oniz && !(dar && cokKisa)) { int f = onizle[(int)Kategori.Forma]; var sa = Baslik(Dil.F("{0} forma", Dil.T(Kayit.P[f].ad)), Y_GOVDE, KREM); sa.style.marginTop = Pt(8); sahne.Add(SahneYazi(sa)); }
            if (!oniz) sahne.Add(SahneYazi(Yazi("Üzerindeki takım", Y_YARDIM, KREM)));   // 2026-12-27 (r340): denerken yalnız "Önizleme" etiketi; durum alttaki çubukta yazıyor, üç satırlık cümle SE ve 390'da başlığa biniyordu
            if (oniz) { var et = Yazi("Önizleme", Y_YARDIM, ORMAN, true); et.style.backgroundColor = KREM_D; Kose(et, 8); Dolgu(et, 4, 8); et.style.alignSelf = Align.FlexStart; et.style.marginTop = Pt(8);   /* 2026-12-26 (r278): sağ üstte oyuncunun yüzünü örtüyordu */ sahne.Add(et); }
        }

        static readonly int[] CIP_SIRA = { 0, 1, 2, 3, 4, 6, 7, 8, 9 }; float cipKay;
        void GorunumKur(VisualElement gv)
        {
            // Kategori çipleri (2026-12-16; 2026-12-26 altın → limon): seçili limon çerçeve, limon yazı ve onay; diğerleri koyu, soluk çerçeveli. Yazı her zaman var. 2026-12-26: dört aksesuar yuvası
            // eklendi, dokuz çip 320 pt'ye sığmaz: satır yana kayar, sağda yarım görünen çip devamını söyler, seçili çip görünür yere kayar.
            var ray = new ScrollView(ScrollViewMode.Horizontal); ray.style.marginTop = Pt(8); ray.style.marginBottom = Pt(4); ray.style.flexShrink = 0; ray.style.flexGrow = 0; ray.style.height = Pt(buyuk ? 60 : 44); ray.horizontalScrollerVisibility = ScrollerVisibility.Hidden; ray.verticalScrollerVisibility = ScrollerVisibility.Hidden; ray.style.marginRight = Pt(-kenar);
            ray.contentContainer.style.flexDirection = FlexDirection.Row; VisualElement secCip = null;
            for (int j = 0; j < (sevincSekme ? 0 : CIP_SIRA.Length); j++)   // sevinç kendi sekmesinde, çipi yok
            {
                int kk = CIP_SIRA[j]; bool sec = kk == kategori;
                var d = new VisualElement(); d.pickingMode = PickingMode.Position; d.style.flexGrow = 0; d.style.flexShrink = 0; d.style.height = Pt(buyuk ? 60 : 44); d.style.alignItems = Align.Center; d.style.justifyContent = Justify.Center;
                var cip = Kutu(); cip.style.height = Pt(buyuk ? 52 : 36); cip.style.alignItems = Align.Center; cip.style.justifyContent = Justify.Center; Kose(cip, 8); cip.style.paddingLeft = cip.style.paddingRight = Pt(dar ? 8 : 12);
                cip.style.marginLeft = j == 0 ? 0f : Pt(4); cip.style.marginRight = Pt(j == CIP_SIRA.Length - 1 ? 16 : 4); cip.style.flexDirection = FlexDirection.Row;
                cip.style.backgroundColor = sec ? KART_SEC : KART; Cerceve(cip, sec ? 2f : 1f, sec ? LIMON : CERCEVE); if (sec) { secCip = d; var on = Simge("simge_onay", 14, LIMON); on.style.marginRight = Pt(4); cip.Add(on); }
                var l = Yazi(Kayit.KAT_AD[kk], Y_DIP, sec ? LIMON : KREM, true); l.style.whiteSpace = WhiteSpace.NoWrap; cip.Add(l); d.Add(cip);
                System.Action kt_ = () => { if (kategori != kk) { cipKay = ray.scrollOffset.x; if (TikSes != null) TikSes(); kategori = kk; secili = -1; OnizleSifirla(); root.Giydir(Kayit.giyili); Kur(); } };
                Erisim.Isle(d, ErisimRol.Dugme, kt_, sec); d.RegisterCallback<ClickEvent>(e => { e.StopPropagation(); kt_(); });
                ray.Add(d);
            }
            if (secCip != null) { EventCallback<GeometryChangedEvent> f = null; f = e => { ray.contentContainer.UnregisterCallback(f); ray.scrollOffset = new Vector2(cipKay, 0f); ray.ScrollTo(secCip); }; ray.contentContainer.RegisterCallback(f); }
            if (sevincSekme) ray.style.height = Pt(4);
            gv.Add(ray);

            var sv = new ScrollView(ScrollViewMode.Vertical); sv.style.flexGrow = 1; sv.horizontalScrollerVisibility = ScrollerVisibility.Hidden; sv.verticalScrollerVisibility = ScrollerVisibility.Hidden;
            // 2026-12-22: sıra Core/Katalog.Sirala (baştan gelen, sonra Klasik / Nadir / Efsane, erişim bedeli artan). Kartlar üçlü
            // satırlarda (sarmalı tek satır değil): ekran turu r181'de 18 formalık sarmal satır kaydırmanın içinde boyunu bildirip
            // paneli şişirdi, sekme seçici ve kategori çipleri üst üste bindi, eylem çubuğu kartların üstüne geldi.
            sv.style.flexShrink = 1; sv.style.flexBasis = 0; sv.style.minHeight = 0;
            kartlar.Clear();
            int tum = Katalog.Sirala(kategori, siraTmp), sn_ = 0;
            for (int j = 0; j < tum; j++) if (Listelenir(siraTmp[j])) siraTmp[sn_++] = siraTmp[j];   // alınamayan destekçi parçası listelenmez
            int sut = buyuk ? 2 : 3;   // büyük yazıda iki sütun
            for (int j = 0; j < sn_; j += sut)
            {
                var iz = Kutu(); iz.style.flexDirection = FlexDirection.Row; iz.style.marginLeft = iz.style.marginRight = Pt(-4); iz.style.alignItems = Align.FlexStart; iz.style.flexShrink = 0;
                for (int m = j; m < j + sut && m < sn_; m++) iz.Add(ParcaKart(siraTmp[m]));
                sv.Add(iz);
            }
            gv.Add(sv);
            eylemEl = EylemCubugu(); gv.Add(eylemEl);
        }

        readonly int[] siraTmp = new int[Katalog.P.Length];
        VisualElement ParcaKart(int i)
        {
            var p = Kayit.P[i]; bool giyili = Kayit.giyili[(int)p.kat] == i, acik = Kayit.Acik(i), kilit = Kayit.Kilitli(i);
            var dis = Kutu(); dis.style.width = Length.Percent(buyuk ? 50f : 33.333f); Dolgu(dis, 4, 4);
            var k = new VisualElement(); k.pickingMode = PickingMode.Position; Kose(k, 16); Dolgu(k, 8, 8); k.style.minHeight = Pt(104);
            KartStil(k, i); kartlar[i] = k;
            // Renk örneği: parçanın gerçek rengi (kilitliyse soluk). Koyu renkler zeminde kaybolmasın diye ince açık çerçeve.
            // 2026-12-11: önce parçanın oyuncu üstündeki gerçek görüntüsü (esya_<i>.png, gün batımı zeminli kare); dosya yoksa renk.
            var c = Kit.Hex(p.renk); var gr = Resim(i);   // 2026-12-22: resim yoksa desen kartı (Menu.Takim.cs)
            var or = Kutu(); float ry = cokKisa ? 56 : 74; or.style.height = Pt(gr != null ? ry : 40); Kose(or, 8); or.style.overflow = Overflow.Hidden;
            if (!UrunResim(or, i, kilit)) or.style.backgroundColor = kilit ? Color.Lerp(c, KART, .65f) : c;
            if (gr == null && Sev(i) && !kilit) { or.style.alignItems = Align.Center; or.style.justifyContent = Justify.Center; or.Add(Simge("simge_yildiz", 22, KREM)); }
            if (p.kat >= Kategori.Bas && p.model == null) { or.style.height = Pt(ry); or.style.alignItems = Align.Center; or.style.justifyContent = Justify.Center; or.Add(Simge("simge_kapat", 22, KREM)); }   // yuvayı boşaltan seçenek
            // Kilitliyse resmin ortasında kilit (aynı bilgi altta yazıyla da durur).
            if (kilit) { or.style.alignItems = Align.Center; or.style.justifyContent = Justify.Center; or.Add(Simge("simge_kilit", 24, KREM)); }
            if (gr != null) SinifEtiket(or, i);   // resimsiz kutuda (sevinç) etiket simgenin üstüne biniyordu (r197)
            k.Add(or);
            var ad = Yazi(p.ad, cokKisa ? Y_DIP : Y_YARDIM, kilit ? SOLUK : KREM, true); ad.style.marginTop = Pt(4); ad.style.unityTextAlign = TextAnchor.MiddleCenter; k.Add(ad);
            var dr = Kutu(true); dr.style.marginTop = Pt(4); dr.style.flexWrap = Wrap.Wrap; dr.style.justifyContent = Justify.Center;
            if (giyili) { dr.Add(Yazi(Sev(i) ? "Seçili" : "Giyili", Y_DIP, LIMON, true)); SagSimge(dr, "simge_onay", LIMON, 14); }
            else if (acik) dr.Add(Yazi("Sende var", Y_DIP, SOLUK));
            else if (p.seviye > 0) { var kl = Yazi(Dil.F("Seviye {0}", p.seviye), Y_DIP, SOLUK); kl.style.whiteSpace = WhiteSpace.NoWrap; dr.Add(kl); }
            else if (p.fiyat <= 0) { var il = Yazi(KaynakKisa(i), Y_DIP, SOLUK); il.style.unityTextAlign = TextAnchor.MiddleCenter; dr.Add(il); }   // 2026-12-20: Altın raket, satılmaz
            else { dr.Add(TopSimge(14)); dr.Add(Yazi(Bin(p.fiyat), Y_YARDIM, KREM, true)); }
            k.Add(dr);
            Erisim.Isle(k, ErisimRol.Dugme, () => KartSec(i), giyili || secili == i); k.RegisterCallback<ClickEvent>(e => { e.StopPropagation(); KartSec(i); });
            dis.Add(k); return dis;
        }
        // Kart çerçevesi: giyili limon kalın (2026-12-26, altından: altın yalnız para, ödül ve Efsane sınıfı), bakılan krem kalın, diğerleri soluk altın ince (yazı da durumu söyler).
        void KartStil(VisualElement k, int i)
        {
            bool giyili = Kayit.giyili[(int)Kayit.P[i].kat] == i, bak = secili == i && !giyili;
            k.style.backgroundColor = giyili || bak ? KART_SEC : KART; Cerceve(k, giyili || bak ? 2.5f : 1.5f, giyili ? LIMON : bak ? KREM : SinifRenk(Kayit.P[i].sinif));
        }
        // Kart dokunuşu: eskiden tüm menü Kur() ile baştan kuruluyordu (yüzlerce öğe + dize; tarama perf 2). Şimdi yalnız iki kartın
        // çerçevesi, sahne yazısı ve alt eylem çubuğu yenilenir. Liste/kategori/sekme değişince Kur() yine tam kurar.
        readonly Dictionary<int, VisualElement> kartlar = new Dictionary<int, VisualElement>();
        VisualElement sahneEl, eylemEl;
        void KartSec(int i)
        {
            var p = Kayit.P[i]; int eski = secili;
            if (TikSes != null && secili != i) TikSes();
            secili = i; takimOnay = -1; OnizleSifirla(); onizle[(int)p.kat] = i; root.Giydir(onizle); SahneAc(false); DonBaslat(p.kat);
            if (!kartlar.ContainsKey(i) || eylemEl == null || eylemEl.parent == null) { Kur(); return; }
            System.Action<VisualElement, int> stil = Durum == Ekran.Dukkan ? VitrinStil : (System.Action<VisualElement, int>)KartStil;
            if (eski >= 0 && kartlar.TryGetValue(eski, out var ke)) stil(ke, eski);
            stil(kartlar[i], i);
            if (Durum == Ekran.Oyuncum)
            {
                if (sahneEl != null) OyuncumSahne(sahneEl);
                var ust = eylemEl.parent; int sira = ust.IndexOf(eylemEl); ust.RemoveAt(sira); eylemEl = EylemCubugu(); ust.Insert(sira, eylemEl);
            }
            else if (Durum == Ekran.Dukkan)
            {
                if (dukkanAlt != null) dukkanAlt.text = Dil.T(DukkanAlt());
                var ust = eylemEl.parent; int sira = ust.IndexOf(eylemEl); ust.RemoveAt(sira); eylemEl = VitrinCubugu(i); ust.Insert(sira, eylemEl);
            }
        }

        // Alt eylem çubuğu: solda ne seçili ve ne olacağı, sağda tek düğme (ya da neden yapılamadığı).
        // 2026-12-16: Giy / Satın al limon birincil; yapılamayan durum gri pasif düğme, nedeni yazısında.
        VisualElement EylemCubugu()
        {
            int i = secili >= 0 ? secili : Kayit.giyili[kategori]; var p = Kayit.P[i]; var I = Kayit.I;
            bool giyili = Kayit.giyili[(int)p.kat] == i, acik = Kayit.Acik(i), kilit = Kayit.Kilitli(i);
            var cb = Kutu(true); cb.style.paddingTop = Pt(8); cb.style.paddingBottom = Pt(12); cb.style.borderTopWidth = Pt(1); cb.style.borderTopColor = new Color(1, 1, 1, .08f);
            var bil = Kutu(); bil.style.flexGrow = 1; bil.style.flexShrink = 1; bil.style.flexBasis = 0; bil.style.marginRight = Pt(12);
            bil.Add(Yazi(ParcaAd(i), Y_GOVDE, KREM, true));
            string alt; VisualElement dg; bool sv = Sev(i);
            if (giyili) { alt = sv ? "Sayı kazanınca bunu yapıyorsun" : "Şu an üzerinde"; dg = SagSimge(Pasif(sv ? "Seçili" : "Giyili", D_ORTA, null, Y_GOVDE), "simge_onay", PASIF_YAZI, 18); }
            else if (acik) { alt = sv ? "Senin, seçmek için dokun" : "Senin, giymek için dokun"; dg = Birincil(sv ? "Seç" : "Giy", D_ORTA, null, () => { Kayit.Giy(i); secili = -1; OnizleSifirla(); root.Giydir(Kayit.giyili); Kur(); }); }
            else if (kilit) { alt = Dil.F("Seviye {0} olunca açılır, satılmaz", p.seviye); dg = Pasif(Dil.F("Seviye {0}", p.seviye), D_ORTA, "simge_kilit"); }
            else if (p.fiyat <= 0) { alt = KaynakCumle(i); dg = Pasif(KaynakKisa(i), D_ORTA, "simge_kilit"); }   // 2026-12-20 (Core/IlkAdim.cs); alt yazı kısa: 320 pt'de iki satır sekme çubuğunun altına iniyordu (ekran turu r164)
            else if (I.top < p.fiyat) { alt = "Maç oynayarak top kazan"; dg = Pasif(Dil.F("{0} top eksik", p.fiyat - I.top), D_ORTA, null); }
            else
            {
                alt = Dil.F("Alınca {0} topun kalır", Bin(I.top - p.fiyat));
                dg = Birincil(Dil.F("{0} · Satın al", Bin(p.fiyat)), D_ORTA, "top", () => { if (Kayit.SatinAl(i)) { Kayit.Giy(i); SatinSonra(true); } });
            }
            if (!buyuk || !cokKisa) bil.Add(Yazi(alt, Y_YARDIM, SOLUK)); cb.Add(bil); dg.style.minWidth = Pt(124); dg.style.flexShrink = 0; Yanina(cb, bil, dg);
            return cb;
        }

        // Yetenek satırları (2026-12-16, GPT tasarımı): her yetenek bir kart; simge, ad, beş limon kademe kutusu, etki cümlesi ve
        // sağda fiyat hapı (altın) ya da neden alınamadığı (gri). Bilgi notu en altta.
        void YetenekKur(VisualElement gv)
        {
            var I = Kayit.I;
            var sv = new ScrollView(ScrollViewMode.Vertical); sv.style.flexGrow = 1; sv.style.marginTop = Pt(8); sv.horizontalScrollerVisibility = ScrollerVisibility.Hidden; sv.verticalScrollerVisibility = ScrollerVisibility.Hidden;
            for (int y = 0; y < Ilerleme.YETENEK_N; y++)
            {
                var yy = (Yetenek)y; int k = I.kademe[y]; var du = I.YukseltDurum(yy);
                var sat = KartKutu(16); sat.style.flexDirection = FlexDirection.Row; sat.style.alignItems = Align.Center; Dolgu(sat, 8, 12); sat.style.marginBottom = Pt(8);
                var sm = Simge(YET_SIMGE[y], 28, KREM); sm.style.marginRight = Pt(8); sat.Add(sm);
                var orta = Kutu(); orta.style.flexGrow = 1; orta.style.flexShrink = 1; orta.style.flexBasis = 0; orta.style.marginRight = Pt(12);
                var bas = Kutu(true); bas.style.justifyContent = Justify.SpaceBetween;
                bas.Add(Yazi(YET_AD[y], Y_GOVDE, KREM, true)); bas.Add(Yazi(k + " / " + Ilerleme.KADEME_MAX, Y_YARDIM, SOLUK)); orta.Add(bas);
                var pp = Kutu(true); pp.style.marginTop = Pt(4); pp.style.marginBottom = Pt(4);
                for (int j = 1; j <= Ilerleme.KADEME_MAX; j++)
                {
                    var kt = Kutu(); kt.style.flexGrow = 1; kt.style.flexBasis = 0; kt.style.height = Pt(12); Kose(kt, 3); kt.style.marginRight = j < Ilerleme.KADEME_MAX ? Pt(4) : 0;
                    bool dolu = j <= k, sira = j == k + 1 && du == Ilerleme.Durum.Alinabilir;
                    kt.style.backgroundColor = dolu ? LIMON : sira ? new Color(LIMON.r, LIMON.g, LIMON.b, .35f) : CUBUK;
                    if (sira) Cerceve(kt, 1, LIMON);
                    pp.Add(kt);
                }
                orta.Add(pp);
                orta.Add(Yazi(Etki(yy, k), Y_DIP, SOLUK));
                sat.Add(orta);
                VisualElement dg;
                if (du == Ilerleme.Durum.Tam) dg = Pasif("Tam", D_KUCUK, null);
                else if (du == Ilerleme.Durum.SeviyeYetmez) dg = Pasif(Dil.F("Seviye {0}", Ilerleme.Kapi(k)), D_KUCUK, "simge_kilit", Y_DIP);
                else if (du == Ilerleme.Durum.TopYetmez) dg = Pasif(Ilerleme.Bedel(k).ToString(), D_KUCUK, "top");
                else dg = SimgeDugme(Ilerleme.Bedel(k).ToString(), D_KUCUK, "top", ALTIN_P, ORMAN, () => { if (Kayit.I.Yukselt(yy)) { Kayit.Kaydet(); root.His_Satin(); Kur(); } }, Y_GOVDE);
                Erisim.Ad(dg, null, Dil.T(YET_AD[y])); dg.style.minWidth = Pt(84); dg.style.flexShrink = 0; Yanina(sat, orta, dg);
                sv.Add(sat);
            }
            var not = Kutu(true); not.style.marginTop = Pt(4); not.style.marginBottom = Pt(8); not.style.alignItems = Align.FlexStart;
            var bs = Simge("simge_bilgi", 16, ALTIN_P); bs.style.marginRight = Pt(8); not.Add(bs);
            var nl = Yazi("Yetenekler yalnız maç oynayarak gelişir. Top ve seviye gerekir.", Y_YARDIM, SOLUK); nl.style.flexShrink = 1; not.Add(nl); sv.Add(not);
            if (I.paketTop > 0) { var pn = Yazi(Dil.F("Paketten gelen {0} topun yetenekte geçmez.", Bin(I.paketTop)), Y_YARDIM, SOLUK); pn.style.marginBottom = Pt(8); pn.style.whiteSpace = WhiteSpace.Normal; sv.Add(pn); }   // 2026-12-22 (Core/Paket.cs)
            gv.Add(sv);
        }
        // Etki cümlesi: şimdiki değer ve bir sonraki kademe (oyuncu ne alacağını yazıyla görür).
        static string Etki(Yetenek y, int k)
        {
            int a = Ilerleme.EtkiYuzde(y, k), b = Ilerleme.EtkiYuzde(y, k + 1); bool son = k >= Ilerleme.KADEME_MAX;
            string ne = y == Yetenek.Servis ? "Servis hızı ve isabeti" : y == Yetenek.Forehand ? "Forehand isabeti" : y == Yetenek.Backhand ? "Backhand isabeti" : y == Yetenek.Ayak ? "Topa yetişme hızı" : "Vole ve smaç isabeti";
            ne = Dil.T(ne); return son ? Dil.F("{0} +%{1}", ne, a) : a == 0 ? Dil.F("{0}: ilk yükseltmede +%{1}", ne, b) : Dil.F("{0} +%{1}, sonra +%{2}", ne, a, b);
        }

        // ---------- dükkan (2026-12-12, yasin: "menü, level gelişimi, coin kazanımı, market, customize ekranlarını geliştir") ----------
        // Birdie'deki Dükkan'ın Top'la çalışan kısmı: günlük hediye, günün vitrini ve Top'un nereden geldiği. Gerçek parayla
        // Top paketi YOK: mağaza ürünleri (IAP) açılmadan satılmayan bir şey gösterilmez. Vitrin kartına dokununca parça oyuncunun
        // üstünde önizlenir; tek eylem alttaki çubukta (Satın al / neden alınamadığı).
        readonly int[] vitrin = new int[Kayit.VITRIN_N];
        void DukkanKur()
        {
            var I = Kayit.I; int gun = Kayit.Gun();
            var sahne = Kutu(); sahne.style.flexGrow = 1; sahne.style.minHeight = Pt(buyuk ? 64 : 110); Dolgu(sahne, 8, 16);
            sahne.Add(BolumBaslik("simge_dukkan", "Dükkan"));
            dukkanAlt = Yazi(DukkanAlt(), Y_YARDIM, KREM); dukkanAlt.style.marginTop = Pt(4); SahneYazi(dukkanAlt); if (!buyuk) sahne.Add(dukkanAlt); CevirKur(sahne);
            kok.Add(sahne);
            var gv = Panel(50f);
            var sv = new ScrollView(ScrollViewMode.Vertical); sv.style.flexGrow = 1; sv.horizontalScrollerVisibility = ScrollerVisibility.Hidden; sv.verticalScrollerVisibility = ScrollerVisibility.Hidden;
            sv.style.flexShrink = 1; sv.style.flexBasis = 0; sv.style.minHeight = 0;   // liste paneli şişirmesin: alttaki çubuk sekmelerin altına iniyordu (r277)

            // Günlük hediye (2026-12-26 kısaltıldı): tek satırda ad, açıklama ve "Al"; altında yedi günlük şerit. Hazırsa en üstte, alındıysa
            // listenin altında durur (ilk bakışta ürünler görünsün). Gün kaçırmak sırayı bozmaz, süre yok.
            bool hazir = I.HediyeHazir(gun); if (hazir) HediyeKart(sv, true);

            // Günün vitrini (2026-12-20): indirim ve "yenilenir" dili yok (süreli teklif kuralı); alt yazı parçanın Oyuncum'da da
            // aynı fiyata olduğunu söyler, gün bitince bir şey kaçmaz.
            int n = Kayit.Vitrin(gun, vitrin);
            var fb = BolumBaslik("simge_dukkan", "Günün vitrini", Y_BASLIK3); fb.style.marginTop = Pt(hazir ? 16 : 0); sv.Add(fb);
            var fa = Yazi("Öne çıkan parçalar. Hepsi Oyuncum'da da aynı fiyata.", Y_DIP, SOLUK); fa.style.marginTop = Pt(4); fa.style.whiteSpace = WhiteSpace.Normal; sv.Add(fa);
            if (n == 0) { var tm = Yazi("Satılan tüm parçalar sende. Seviye atladıkça yenileri açılır.", Y_YARDIM, SOLUK); tm.style.marginTop = Pt(8); tm.style.whiteSpace = WhiteSpace.Normal; sv.Add(tm); }
            else
            {
                var iz = Kutu(true); iz.style.marginTop = Pt(8); iz.style.marginLeft = iz.style.marginRight = Pt(-4); iz.style.alignItems = Align.FlexStart; if (buyuk) iz.style.flexWrap = Wrap.Wrap;
                for (int k = 0; k < n; k++) iz.Add(VitrinKart(vitrin[k]));
                sv.Add(iz);
            }

            TakimlarKur(sv);   // 2026-12-22 (Menu.Takim.cs)
            if (!hazir) HediyeKart(sv, false);
            PaketlerKur(sv);   // 2026-12-22 (Menu.Magaza.cs): ürünler App Store'da tanımlı değilse çizilmez

            // Top nereden gelir (2026-12-16): kapalı satır "Top kazanmanın yolları ›", dokununca yerinde açılır (yeniden kurulmaz,
            // kaydırma yeri korunur). Rakamlar Core'dan (uydurma sayı yok).
            var ys = new VisualElement(); ys.pickingMode = PickingMode.Position; ys.style.flexDirection = FlexDirection.Row; ys.style.alignItems = Align.Center; ys.style.minHeight = Pt(50);
            ys.style.backgroundColor = KART; Kose(ys, 16); Cerceve(ys, 1.5f, CERCEVE); Dolgu(ys, 8, 12); ys.style.marginTop = Pt(16);
            ys.Add(TopSimge(20)); var yl = Yazi("Top kazanmanın yolları", Y_GOVDE, KREM, true); yl.style.flexGrow = 1; yl.style.flexShrink = 1; ys.Add(yl);
            var ok = Simge("simge_ileri", 18, ALTIN_P); ys.Add(ok);
            var liste = Kutu(); liste.style.marginTop = Pt(4); liste.style.display = yollarAcik ? DisplayStyle.Flex : DisplayStyle.None;
            if (yollarAcik) ok.style.rotate = new Rotate(new Angle(90f, AngleUnit.Degree));
            YolSatir(liste, "Maç kazan", Dil.F("+{0}, kaybetsen de +{1}", Ilerleme.TOP_OYNA + Ilerleme.TOP_KAZAN, Ilerleme.TOP_OYNA));
            YolSatir(liste, "Günün ilk galibiyeti", "+" + Ilerleme.TOP_GUN);
            YolSatir(liste, "Sayı, ace, mükemmel vuruş", Dil.F("her biri +{0} ile +{1}", Ilerleme.TOP_SAYI, Ilerleme.TOP_ACE));
            YolSatir(liste, "Tur yolunda ilerle", Dil.F("+{0} ile +{1} arası", TurYolu.Top(0), TurYolu.SAMPIYON_TOP));
            YolSatir(liste, "Seviye atla", Dil.F("+{0} (seviye {1})", Ilerleme.SeviyeOdulu(I.Seviye + 1), I.Seviye + 1));
            YolSatir(liste, "Zor kipte oyna (Ayarlar)", Dil.F("Yarı yardımlı +%{0}, Pro +%{1}", Mathf.RoundToInt(Ilerleme.ZORLUK_PAY[1] * 100), Mathf.RoundToInt(Ilerleme.ZORLUK_PAY[2] * 100)));
            YolSatir(liste, "Takım tamamla", Dil.F("bir kez, +{0} ile +{1} arası", Katalog.T[0].odul, Katalog.T[5].odul));
            System.Action yolAc = () =>
            {
                if (TikSes != null) TikSes(); yollarAcik = !yollarAcik;
                liste.style.display = yollarAcik ? DisplayStyle.Flex : DisplayStyle.None; ok.style.rotate = new Rotate(new Angle(yollarAcik ? 90f : 0f, AngleUnit.Degree));
                if (yollarAcik) { EventCallback<GeometryChangedEvent> f = null; f = g => { liste.UnregisterCallback(f); sv.ScrollTo(liste); }; liste.RegisterCallback(f); }
            };
            Erisim.Isle(ys, ErisimRol.Dugme, yolAc); ys.RegisterCallback<ClickEvent>(e => { e.StopPropagation(); yolAc(); });
            sv.Add(ys); sv.Add(liste);
            var son = Kutu(); son.style.height = Pt(8); sv.Add(son);
            gv.Add(sv);
            if (secili >= 0) { eylemEl = VitrinCubugu(secili); gv.Add(eylemEl); }
            else if (takimAcik >= 0) { eylemEl = TakimCubugu(takimAcik); gv.Add(eylemEl); }
            else { eylemEl = Kutu(); gv.Add(eylemEl); }   // boş yer tutucu: ilk dokunuşta çubuk buraya girer
            kok.Add(gv);
        }
        void HediyeKart(ScrollView sv, bool hazir)
        {
            var I = Kayit.I; var hk = KartKutu(16); Dolgu(hk, 12, 12); if (hazir) Cerceve(hk, 2, ALTIN_P); else hk.style.marginTop = Pt(16);
            var hs = Kutu(true); hs.style.alignItems = Align.Center;
            var hsim = Simge("simge_hediye", 32, hazir ? ALTIN_P : SOLUK); hsim.style.marginRight = Pt(8); hs.Add(hsim);
            var hb = Kutu(); hb.style.flexGrow = 1; hb.style.flexShrink = 1; hb.style.flexBasis = 0; hb.style.marginRight = Pt(8);
            hb.Add(Yazi("Günlük hediye", Y_GOVDE, KREM, true));
            int adet = I.HediyeSayi(Kayit.Gun());   // 2026-12-31: bekleyen hediyeler (en çok üç) tek dokunuşta
            hb.Add(Yazi(adet > 1 ? "Bekleyen hediyelerin tek dokunuşta senin" : hazir ? Dil.F("Her gün biraz daha büyük, 7. gün {0} top", Ilerleme.HEDIYE[Ilerleme.HEDIYE.Length - 1]) : Dil.F("Bugün aldın. Yarın: {0} top", I.HediyeTutar), Y_DIP, SOLUK)); hs.Add(hb);
            VisualElement hd;
            if (hazir) hd = Birincil(Dil.F("Al · +{0}", I.HediyeToplam(Kayit.Gun())), D_ORTA, "top", () => { if (Kayit.HediyeAl() > 0) { root.His_Satin(); Kur(); } });
            else hd = SagSimge(Pasif("Alındı", D_KUCUK, null, Y_YARDIM), "simge_onay", PASIF_YAZI, 16);
            hd.style.flexShrink = 0; Yanina(hs, hb, hd); hk.Add(hs);
            // Yedili şerit: alınanlar limon onaylı, sıradaki altın çerçeveli.
            var hl7 = Kutu(true); hl7.style.marginTop = Pt(8); if (buyuk) hl7.style.flexWrap = Wrap.Wrap;
            for (int k = 0; k < Ilerleme.HEDIYE.Length; k++)
            {
                bool sira = (k - I.hediyeSira + Ilerleme.HEDIYE.Length) % Ilerleme.HEDIYE.Length < Mathf.Max(1, adet), alindi = !sira && k < I.hediyeSira;
                var g = Kutu(); g.style.flexGrow = 1; if (buyuk) { g.style.minWidth = Pt(64); g.style.marginBottom = Pt(4); g.style.paddingTop = g.style.paddingBottom = Pt(4); } else { g.style.flexBasis = 0; g.style.height = Pt(42); } g.style.marginRight = k < Ilerleme.HEDIYE.Length - 1 ? Pt(4) : 0; Kose(g, 8);
                g.style.alignItems = Align.Center; g.style.justifyContent = Justify.Center; g.style.backgroundColor = sira ? KART_SEC : KOYU;
                Cerceve(g, sira ? 2f : 1f, sira ? (hazir ? ALTIN_P : KREM) : CERCEVE);
                var gn = Yazi((k + 1) + ".", Y_DIP, sira ? KREM : SOLUK, sira); gn.style.whiteSpace = WhiteSpace.NoWrap; g.Add(gn);
                if (alindi) g.Add(Simge("simge_onay", 16, LIMON));
                else { var t = Yazi(Ilerleme.HEDIYE[k].ToString(), Y_YARDIM, sira ? KREM : SOLUK, true); t.style.whiteSpace = WhiteSpace.NoWrap; g.Add(t); }
                hl7.Add(g);
            }
            hk.Add(hl7); VideoHediyeDugmesi(hk); sv.Add(hk);
        }
        static bool yollarAcik;
        Label dukkanAlt;
        string DukkanAlt()
        {
            if (secili >= 0 && !Kayit.Acik(secili)) return "Önizleme, henüz senin değil";
            if (secili < 0 && takimAcik >= 0) return Dil.F("{0} takımı, önizleme", Dil.T(Katalog.T[takimAcik].ad));
            return "Top ile görünüm al";
        }
        // Alt panel (2026-12-16): koyu yeşil, üstte yuvarlak ve ince altın çizgi; alttaki sekme çubuğuyla birleşir.
        VisualElement Panel(float yuzde)
        {
            var gv = Kutu(); gv.style.backgroundColor = new Color(PANEL.r, PANEL.g, PANEL.b, .97f); gv.style.borderTopLeftRadius = gv.style.borderTopRightRadius = Pt(24); gv.style.paddingTop = Pt(16); gv.style.paddingLeft = gv.style.paddingRight = Pt(kenar);
            gv.style.borderTopWidth = gv.style.borderLeftWidth = gv.style.borderRightWidth = Pt(1.5f); gv.style.borderTopColor = gv.style.borderLeftColor = gv.style.borderRightColor = CERCEVE;
            gv.style.height = Length.Percent(buyuk ? Mathf.Max(yuzde, 78f) : yuzde); govde = gv; return gv;
        }
        static void YolSatir(VisualElement sv, string ad, string deger)
        {
            var s = Kutu(true); s.style.justifyContent = Justify.SpaceBetween; s.style.paddingTop = s.style.paddingBottom = Pt(8); s.style.paddingLeft = s.style.paddingRight = Pt(8); s.style.borderBottomWidth = Pt(1); s.style.borderBottomColor = new Color(1, 1, 1, .07f);
            var a = Yazi(ad, Y_YARDIM, KREM); a.style.flexShrink = 1; a.style.marginRight = Pt(8); s.Add(a);
            var r = Kutu(true); r.style.flexShrink = 0; r.Add(TopSimge(14)); r.Add(Yazi(deger, Y_YARDIM, ALTIN_P, true)); if (buyuk) { s.style.flexDirection = FlexDirection.Column; s.style.alignItems = Align.FlexStart; r.style.flexShrink = 1; } s.Add(r); sv.Add(s);
        }
        // Vitrin kartı (2026-12-16, 2026-12-20 indirimsiz): resim, ad ve tür, fiyat top ile. Eskiden sağ üstte kırmızı yüzde
        // etiketi ve üstü çizili eski fiyat vardı (süreli indirim; kaldırıldı).
        VisualElement VitrinKart(int i)
        {
            var p = Kayit.P[i];
            var dis = Kutu(); dis.style.width = Length.Percent(buyuk ? 50f : 33.333f); Dolgu(dis, buyuk ? 4 : 0, 4);
            var k = new VisualElement(); k.pickingMode = PickingMode.Position; Kose(k, 16); Dolgu(k, 8, 8);
            VitrinStil(k, i); kartlar[i] = k;
            var gr = Resim(i); var or = Kutu(); or.style.height = Pt(gr != null ? 74 : 40); Kose(or, 8); or.style.overflow = Overflow.Hidden;
            if (!UrunResim(or, i, false)) or.style.backgroundColor = Kit.Hex(p.renk);
            if (gr == null && Sev(i)) { or.style.alignItems = Align.Center; or.style.justifyContent = Justify.Center; or.Add(Simge("simge_yildiz", 22, KREM)); }
            if (gr != null) SinifEtiket(or, i);   // resimsiz kutuda (sevinç) etiket simgenin üstüne biniyordu (r197)
            k.Add(or);
            var ad = Yazi(p.ad, Y_YARDIM, KREM, true); ad.style.marginTop = Pt(4); k.Add(ad);
            k.Add(Yazi(gr == null && p.sinif > 0 ? Dil.F("{0}, {1}", Dil.T(Kayit.KAT_AD[(int)p.kat]), Dil.Kucuk(Dil.T(Katalog.SINIF_AD[p.sinif]))) : Kayit.KAT_AD[(int)p.kat], Y_DIP, SOLUK));
            var fr = Kutu(true); fr.style.marginTop = Pt(4);
            // 2026-12-22: takım satırından gelen kartta parça sende ya da seviyeyle açılıyor olabilir (fiyat yerine durum).
            if (Kayit.Acik(i)) fr.Add(Yazi("Sende var", Y_YARDIM, KREM, true));
            else if (p.seviye > 0) fr.Add(Yazi(Dil.F("Seviye {0}", p.seviye), Y_YARDIM, SOLUK, true));
            else if (p.fiyat <= 0) fr.Add(Yazi(KaynakKisa(i), Y_YARDIM, SOLUK, true));   // 2026-12-22: tur yolu parçası
            else { fr.Add(TopSimge(16)); fr.Add(Yazi(Bin(p.fiyat), Y_GOVDE, KREM, true)); }
            k.Add(fr);
            Erisim.Isle(k, ErisimRol.Dugme, () => KartSec(i), secili == i); k.RegisterCallback<ClickEvent>(e => { e.StopPropagation(); KartSec(i); });
            dis.Add(k); return dis;
        }
        void VitrinStil(VisualElement k, int i) { bool bak = secili == i; k.style.backgroundColor = bak ? KART_SEC : KART; Cerceve(k, bak ? 2.5f : 1.5f, bak ? KREM : SinifRenk(Kayit.P[i].sinif)); }
        VisualElement VitrinCubugu(int i)
        {
            var p = Kayit.P[i]; var I = Kayit.I; int fiyat = p.fiyat;
            var cb = Kutu(true); cb.style.paddingTop = Pt(8); cb.style.paddingBottom = Pt(12); cb.style.borderTopWidth = Pt(1); cb.style.borderTopColor = new Color(1, 1, 1, .08f);
            var bil = Kutu(); bil.style.flexGrow = 1; bil.style.flexShrink = 1; bil.style.flexBasis = 0; bil.style.marginRight = Pt(12);
            bil.Add(Yazi(ParcaAd(i), Y_GOVDE, KREM, true));
            string alt; VisualElement dg;
            if (Kayit.Acik(i)) { alt = "Sende var"; dg = Pasif("Sende", D_ORTA, null, Y_GOVDE); }
            else if (Kayit.Kilitli(i)) { alt = Dil.F("Seviye {0} olunca açılır, satılmaz", p.seviye); dg = Pasif(Dil.F("Seviye {0}", p.seviye), D_ORTA, "simge_kilit"); }
            else if (fiyat <= 0) { alt = KaynakCumle(i); dg = Pasif(KaynakKisa(i), D_ORTA, "simge_kilit"); }
            else if (I.top < fiyat) { alt = "Maç oynayarak top kazan"; dg = Pasif(Dil.F("{0} top eksik", fiyat - I.top), D_ORTA, null); }
            else
            {
                alt = Dil.F(Sev(i) ? "Alınca seçilir, {0} topun kalır" : "Alınca giyersin, {0} topun kalır", Bin(I.top - fiyat));
                dg = Birincil(Dil.F("{0} · Satın al", Bin(fiyat)), D_ORTA, "top", () => { if (Kayit.SatinAl(i)) { Kayit.Giy(i); SatinSonra(true); } });
            }
            if (!buyuk || !cokKisa) bil.Add(Yazi(alt, Y_YARDIM, SOLUK)); cb.Add(bil); dg.style.minWidth = Pt(124); dg.style.flexShrink = 0; Yanina(cb, bil, dg);
            return cb;
        }

        // ---------- kariyer (2026-12-13) ----------
        // Dört turnuva: kupa sayısı, kortu, şimdiki tur ya da kilit nedeni yazılı. Açık turnuvaya dokununca o turnuvanın ilk turu
        // kurulur (devam eden turnuvanın turu kaybolur; alt yazı bunu söyler). Kilitli turnuva Top'la açılmaz.
        public System.Action<int> KariyerSecIstendi;
        void KariyerKur()
        {
            var K = Kayit.K;
            var bos = Kutu(); bos.style.flexGrow = 1; bos.style.minHeight = Pt(40); kok.Add(bos);
            var gv = Panel(72f);
            gv.Add(EkranBasi("simge_kure", "Dünya turu"));
            var alt0 = Yazi(Dil.F("{0} kupa · Finali kazanınca sıradaki turnuva açılır", K.kupa), Y_YARDIM, SOLUK); alt0.style.marginTop = Pt(4); gv.Add(alt0);
            // Kupa rafı (2026-12-13): her turnuvanın kupası, kazanıldıysa parlak ve sayısıyla, kazanılmadıysa soluk ve "Henüz yok".
            // 2026-12-16 (GPT tasarımı): kupalar bronz, gümüş, altın, parlak altın; altta raf çizgisi. Anlam yalnız renkte değil:
            // altında sayı ya da "Henüz yok" yazar.
            // 2026-12-20 (yedi turnuva): raf iki sıra (dört + üç); tek sırada yedi kupa 320 pt ekranda adları sığdırmıyordu. Renk turnuva
            // gücüyle artar: bronz, gümüş, gümüş, altın, altın, altın, parlak altın (Dünya finali).
            Color[] kr = { BRONZ, GUMUS, GUMUS, ALTIN, ALTIN, ALTIN, ALTIN_P };
            var rafK = Kutu(); rafK.style.marginTop = Pt(8); rafK.style.backgroundColor = KOYU; Kose(rafK, 12); Dolgu(rafK, 8, 4);
            rafK.style.borderBottomWidth = Pt(4); rafK.style.borderBottomColor = ALTIN_KOYU;
            var raf = Kutu(true); raf.style.alignItems = Align.Stretch; rafK.Add(raf);
            for (int t = 0; t < Kariyer.T.Length; t++)
            {
                if (t > 0 && t % (buyuk ? 2 : RAF_SIRA) == 0) { raf = Kutu(true); raf.style.alignItems = Align.Stretch; raf.style.marginTop = Pt(8); rafK.Add(raf); }
                int n = K.kupaT[t]; var h = Kutu(); h.style.flexGrow = 1; h.style.flexBasis = 0; h.style.alignItems = Align.Center;
                var c = kr[t]; h.Add(Simge("simge_kupa", 34, n > 0 ? c : new Color(c.r, c.g, c.b, .28f)));
                var ka = Yazi(Kariyer.T[t].kisa, Y_DIP, n > 0 ? KREM : SOLUK, true); ka.style.marginTop = Pt(4); ka.style.unityTextAlign = TextAnchor.MiddleCenter; ka.style.whiteSpace = WhiteSpace.NoWrap; h.Add(ka);
                var sy = Yazi(n > 0 ? "×" + n : "Henüz yok", Y_DIP, n > 0 ? ALTIN_P : SOLUK, n > 0); sy.style.unityTextAlign = TextAnchor.MiddleCenter; sy.style.whiteSpace = WhiteSpace.NoWrap; h.Add(sy);
                // Pro kupası (2026-12-19): üç turu da Pro zorlukta kazanılan kupa ayrıca sayılır; yalnız varsa altında limon satır.
                int pn = K.proKupaT[t];
                if (pn > 0) { var py = Yazi(Dil.F("Pro ×{0}", pn), Y_DIP, LIMON, true); py.style.unityTextAlign = TextAnchor.MiddleCenter; py.style.whiteSpace = WhiteSpace.NoWrap; h.Add(py); }
                raf.Add(h);
            }
            gv.Add(rafK);
            var sv = new ScrollView(ScrollViewMode.Vertical); sv.style.flexGrow = 1; sv.style.marginTop = Pt(12); sv.horizontalScrollerVisibility = ScrollerVisibility.Hidden; sv.verticalScrollerVisibility = ScrollerVisibility.Hidden;
            // Turnuva simgeleri ve kort satırı (2026-12-20): İstanbul konum iğnesi, Gece yıldız, Salon çatı (ev); kort satırında sahne de yazar.
            string[] zad = { Dil.Zemin("Toprak"), Dil.Zemin("Sert"), Dil.Zemin("Çim") }; string[] ts = { "simge_defne", "simge_sehir", "simge_konum", "simge_yaprak", "simge_yildiz", "simge_ev", "simge_kure" };
            KupaSatiri(sv);   // 2026-12-23: özel kupalara giriş, yalnız açılmış kupa varken (Menu.Kupa.cs)
            for (int t = 0; t < Kariyer.T.Length; t++)
            {
                var tr = Kariyer.T[t]; bool acik = t <= K.acik, simdi = t == K.turnuva; int tt = t;
                var k = new VisualElement(); k.pickingMode = acik && !simdi ? PickingMode.Position : PickingMode.Ignore; k.style.backgroundColor = simdi ? KART_SEC : KART; Kose(k, 16); Dolgu(k, 12, 12); k.style.marginBottom = Pt(8); k.style.minHeight = Pt(64);
                Cerceve(k, simdi ? 2.5f : 1.5f, simdi ? LIMON : CERCEVE);
                var ust = Kutu(true);
                // Turnuva simgesi: koyu daire, krem halka (kilitliyse soluk).
                var sd = Kutu(); sd.style.width = sd.style.height = Pt(46); Kose(sd, 23); sd.style.backgroundColor = KOYU; sd.style.alignItems = Align.Center; sd.style.justifyContent = Justify.Center; sd.style.flexShrink = 0; sd.style.marginRight = Pt(12);
                Cerceve(sd, 1.5f, acik ? KREM : CERCEVE); sd.Add(Simge(ts[t], 26, acik ? KREM : SOLUK)); ust.Add(sd);
                var orta = Kutu(); orta.style.flexGrow = 1; orta.style.flexShrink = 1; orta.style.flexBasis = 0;
                orta.Add(Yazi(tr.ad, Y_GOVDE, acik ? KREM : SOLUK, true));
                var zr = Kutu(true); zr.style.marginTop = Pt(4); var zs = Simge("simge_konum", 13, SOLUK); zs.style.marginRight = Pt(4); zr.Add(zs); zr.Add(Yazi(KortSatir(tr, zad), Y_DIP, SOLUK)); orta.Add(zr);
                ust.Add(orta);
                var sag = Kutu(); sag.style.alignItems = Align.FlexEnd; sag.style.flexShrink = 0; sag.style.marginLeft = Pt(8);
                var od = Kutu(true); od.Add(TopSimge(14)); od.Add(Yazi("+" + tr.kupaTop, Y_YARDIM, acik ? KREM : SOLUK, true)); sag.Add(od);
                VisualElement cp = simdi ? Cip("Devam ediyor", LIMON, LIMON_YAZI, "simge_onay") : acik ? Cip("turnuva|Açık", KOYU, KREM, null) : Cip("Kilitli", PASIF, PASIF_YAZI, "simge_kilit");
                cp.style.marginTop = Pt(4); sag.Add(cp); if (buyuk) sag.style.alignItems = Align.FlexStart; Yanina(ust, orta, sag);
                k.Add(ust);
                string alt = simdi ? Dil.F("Şimdi: {0} · her tur +{1} top", Dil.Kucuk(Dil.T(Kariyer.TUR_AD[K.tur])), Kariyer.TurTop(t))
                    : acik ? "Oynamak için dokun. Baştan başlar." : Dil.F("{0} finalini kazanınca açılır", Dil.T(Kariyer.T[t - 1].ad));
                var al = Yazi(alt, Y_YARDIM, simdi ? LIMON : SOLUK, simdi); al.style.marginTop = Pt(8); k.Add(al);
                if (acik && !simdi) Dokunur(k, () => { if (KariyerSecIstendi != null) KariyerSecIstendi(tt); }); else Erisim.Isle(k, ErisimRol.Metin, null, simdi);
                k.style.minHeight = Pt(64);
                sv.Add(k);
            }
            SiralamaKur(sv);
            RakiplerKur(sv);
            kariyerSv = sv; gv.Add(sv); kok.Add(gv);
        }
        const int RAF_SIRA = 4;   // kupa rafının ikinci sırası bu turnuvadan başlar
        static string KortSatir(Turnuva tr, string[] zad)
        {
            switch (tr.sahne)
            {
                case Sahne.Istanbul: return Dil.F("{0} kort · İstanbul", zad[tr.zemin]);
                case Sahne.Gece: return Dil.F("{0} kort · ışıklar altında", zad[tr.zemin]);
                case Sahne.Salon: return Dil.F("{0} kort · kapalı salon", zad[tr.zemin]);
                default: return Dil.F("{0} kort", zad[tr.zemin]);
            }
        }
        // ---------- sıralama (2026-12-20, yol haritası madde 6: botlara karşı puan sıralaması) ----------
        // Turnuva kartlarıyla Rakipler arasında, aynı kaydırmalı listede (yeni gösterge yok, üst üste binme yok). Başlık satırı: senin
        // sıran ve puanın. Altında en çok beş satır: sen ve çevren (üstündeki iki, altındaki iki; zirvede ya da dipteysen kayar).
        // Ödül, süre ya da düşüş yok; satır yalnız bilgi. Puanın nereden geldiği tek satırla açıklanır.
        VisualElement siralamaBas;
        void SiralamaKur(ScrollView sv)
        {
            var K = Kayit.K; int sira = K.SiraNo, puan = K.Puan; var l = K.Siralama();
            var hb = Kutu(); hb.style.marginTop = Pt(12); hb.style.marginBottom = Pt(8); siralamaBas = hb;
            var bs = Kutu(true); bs.style.alignItems = Align.Center;
            var bt = Yazi("sıralama|Sıralama", Y_GOVDE, KREM, true); bt.style.flexGrow = 1; bs.Add(bt);
            bs.Add(Yazi(Dil.F("{0}. / {1}", sira, Kariyer.SiraKisi), Y_GOVDE, KREM, true)); hb.Add(bs);
            var ac = Yazi("Turları geçtikçe ve kupa aldıkça puanın artar. Puan hiç silinmez.", Y_DIP, SOLUK); ac.style.whiteSpace = WhiteSpace.Normal; ac.style.marginTop = Pt(4); hb.Add(ac);
            sv.Add(hb);
            int ben = sira - 1, bas = Mathf.Clamp(ben - 2, 0, Mathf.Max(0, l.Length - 5)), son = Mathf.Min(l.Length, bas + 5);
            for (int i = bas; i < son; i++)
            {
                bool sen = l[i] < 0; var r = sen ? null : Kadro.U[l[i]];
                var k = Kutu(true); k.style.backgroundColor = sen ? KART_SEC : KART; Kose(k, 12); Dolgu(k, 8, 12); k.style.marginBottom = Pt(4); k.style.alignItems = Align.Center;
                Cerceve(k, sen ? 2f : 1f, sen ? LIMON : CERCEVE); Erisim.Isle(k, ErisimRol.Metin); if (buyuk) k.style.flexWrap = Wrap.Wrap;
                var no = Yazi((i + 1) + ".", Y_GOVDE, sen ? LIMON : SOLUK, true); no.style.width = Pt(34 * yaziK); no.style.flexShrink = 0; k.Add(no);
                var ad = Yazi(sen ? "Sen" : r.TamAd, Y_GOVDE, KREM, sen); ad.style.flexGrow = 1; ad.style.flexShrink = 1; ad.style.whiteSpace = TekSatir; if (!buyuk) ad.style.overflow = Overflow.Hidden; k.Add(ad);
                var pu = Yazi(Dil.F("{0} puan", sen ? puan : Kariyer.RakipPuan(l[i])), Y_YARDIM, sen ? LIMON : SOLUK, sen); pu.style.flexShrink = 0; pu.style.marginLeft = Pt(8); k.Add(pu);
                sv.Add(k);
            }
        }
        // Ekran turu: Dünya turu açıkken Sıralama bölümüne kaydır.
        public void TurSiralamayaKaydir()
        {
            if (kariyerSv == null || siralamaBas == null) return; var sv = kariyerSv; var hb = siralamaBas;
            sv.schedule.Execute(() => { sv.scrollOffset = new Vector2(0f, hb.layout.y); }).ExecuteLater(50);
        }
        // ---------- rakipler (2026-12-19, yol haritası madde 3: adlı kadro ve karşılaşma geçmişi) ----------
        // Dünya turu ekranında turnuva kartlarının altında, aynı kaydırmalı listede (yeni gösterge yok, üst üste binme yok).
        // Her satır: baş harf madalyonu, ad, tarz ve turnuva, varsa son maç; sağda galibiyet–yenilgi ya da "Henüz karşılaşmadınız".
        // Baş rakip krem çerçeve ve mor çiple (2026-12-26, altından). Ödül, süre ya da kilit yok: liste yalnız bilgi.
        ScrollView kariyerSv; VisualElement rakiplerBas; readonly VisualElement[] rakipSatir = new VisualElement[Kadro.N];
        void RakiplerKur(ScrollView sv)
        {
            var K = Kayit.K; int bas = K.BasRakip;
            var hb = Kutu(); hb.style.marginTop = Pt(12); hb.style.marginBottom = Pt(8); rakiplerBas = hb;
            hb.Add(Yazi("Rakipler", Y_GOVDE, KREM, true));
            var ac = Yazi("Seni en çok yenen rakip baş rakibin olur.", Y_DIP, SOLUK); ac.style.whiteSpace = WhiteSpace.Normal; ac.style.marginTop = Pt(4); hb.Add(ac);
            sv.Add(hb);
            for (int i = 0; i < Kadro.N; i++)
            {
                var r = Kadro.U[i]; bool met = K.Oynanan(i) > 0, b = i == bas;
                var k = Kutu(true); k.style.backgroundColor = b ? KART_SEC : KART; Kose(k, 16); Dolgu(k, 8, 12); k.style.marginBottom = Pt(8); k.style.alignItems = Align.Center;
                Cerceve(k, b ? 2f : 1f, b ? KREM : CERCEVE); Erisim.Isle(k, ErisimRol.Metin);
                var md = Madalyon(Harf(Dil.T(r.TamAd)), met ? RAKIP_RENK : KOYU, met ? KREM : SOLUK, 36, false); md.style.marginRight = Pt(12); k.Add(md);
                var orta = Kutu(); orta.style.flexGrow = 1; orta.style.flexShrink = 1; orta.style.flexBasis = 0;
                var ad = Yazi(r.TamAd, Y_GOVDE, met ? KREM : SOLUK, true); ad.style.whiteSpace = TekSatir; orta.Add(ad);
                var tz = Yazi(Dil.F("{0} tarzı · {1}", Dil.T(Kadro.TIP_AD[r.tip]), Dil.T(Kariyer.T[Kadro.Turnuva(i)].kisa)), Y_DIP, SOLUK); tz.style.whiteSpace = WhiteSpace.Normal; orta.Add(tz);
                if (met && K.sonBen[i] >= 0) { var sm = Yazi(Dil.F("Son maç {0}–{1}", K.sonBen[i], K.sonO[i]), Y_DIP, SOLUK); orta.Add(sm); }
                k.Add(orta);
                var sag = Kutu(); sag.style.alignItems = Align.FlexEnd; sag.style.flexShrink = 0; sag.style.marginLeft = Pt(8);
                if (met) sag.Add(Yazi(Dil.F("{0}G {1}M", K.gal[i], K.yen[i]), Y_GOVDE, KREM, true));
                // Dar ekranda ad sütununu ezmesin diye iki satıra inebilir (sağa yaslı, en çok 96 pt).
                else { var hy = Yazi("Henüz karşılaşmadınız", Y_DIP, SOLUK); hy.style.whiteSpace = WhiteSpace.Normal; if (!buyuk) { hy.style.maxWidth = Pt(96); hy.style.unityTextAlign = TextAnchor.MiddleRight; } sag.Add(hy); }
                if (b) { var cp = Cip("Baş rakip", MOR, KREM, null); cp.style.marginTop = Pt(4); sag.Add(cp); }
                if (buyuk) sag.style.alignItems = Align.FlexStart; Yanina(k, orta, sag);
                sv.Add(k); rakipSatir[i] = k;
            }
        }
        // Ekran turu: Dünya turu açıkken Rakipler bölümüne kaydır (yerleşim bitince).
        public void TurRakiplereKaydir(int satir = -1)
        {
            if (kariyerSv == null || rakiplerBas == null) return; var sv = kariyerSv; var hb = satir >= 0 && satir < Kadro.N && rakipSatir[satir] != null ? rakipSatir[satir] : rakiplerBas;
            // ScrollTo yalnız görünür kılar (başlık altta kalıyordu, r136): başlık kaydırmanın tepesine gelir; sınırda ScrollView kendisi keser.
            sv.schedule.Execute(() => { sv.scrollOffset = new Vector2(0f, hb.layout.y); }).ExecuteLater(50);
        }
        // ---------- antrenman (2026-12-17) ----------
        // Üç kip (yasin: top makinesi, "Serbest de olmalı drill de"): Top makinesi seçilen vuruşu tekrar ettirir, Hedefli drill
        // 10 topluk sette altın halkaya puan verir (rekor cihazda), Serbest ralli rakiple sayı saymadan oynanır. Skor tablosu,
        // Top ve XP yok; ödül paneli açılmaz. Seçim oturum boyunca akılda kalır (Antrenman ekranına dönünce aynı kip ve vuruş).
        public System.Action<AntAyar> AntrenmanIstendi;
        static readonly AntAyar antSecim = new AntAyar();
        static readonly Vurus[] ANT_TIP = { Vurus.Guvenli, Vurus.Topspin, Vurus.Sert, Vurus.Slice, Vurus.Kisa, Vurus.Lob, Vurus.Vole, Vurus.Smac, Vurus.Servis };
        void AntrenmanKur()
        {
            var bos = Kutu(); bos.style.flexGrow = 1; bos.style.minHeight = Pt(40); kok.Add(bos);
            var gv = Panel(78f);
            gv.Add(EkranBasi("simge_raket", "Antrenman"));
            var not = Kutu(true); not.style.marginTop = Pt(4);
            var bs = Simge("simge_bilgi", 16, ALTIN_P); bs.style.marginRight = Pt(8); not.Add(bs);
            var nl = Yazi("Skor yok, ödül yok. Top ve XP yalnız maçta kazanılır.", Y_DIP, SOLUK); nl.style.flexShrink = 1; nl.style.whiteSpace = WhiteSpace.Normal; not.Add(nl); gv.Add(not);
            var sv = new ScrollView(ScrollViewMode.Vertical); sv.style.flexGrow = 1; sv.style.marginTop = Pt(8); sv.horizontalScrollerVisibility = ScrollerVisibility.Hidden; sv.verticalScrollerVisibility = ScrollerVisibility.Hidden;
            AntKip[] kipler = { AntKip.Makine, AntKip.Drill, AntKip.Serbest };
            string[] kad = { "Top makinesi", "Hedefli drill", "Serbest ralli" };
            string[] kac = { "Makine karşıdan top atar. Seçtiğin vuruşu tekrar tekrar çalış.",
                             "Kortta altın halka çıkar. 10 topluk sette halkaya 3, içeriye 1 puan.",
                             "Rakiple sayı saymadan ralli at. Servis yok, top kaçınca yenisi gelir." };
            string[] ksm = { "simge_top_dikis", "simge_yildiz", "simge_kosu" };
            for (int i = 0; i < 3; i++)
            {
                var kp = kipler[i]; bool sec = antSecim.kip == kp;
                var k = new VisualElement(); k.pickingMode = PickingMode.Position; k.style.backgroundColor = sec ? KART_SEC : KART; Kose(k, 16); Dolgu(k, 12, 12); k.style.marginBottom = Pt(8);
                Cerceve(k, sec ? 2.5f : 1.5f, sec ? LIMON : CERCEVE);
                var ust = Kutu(true);
                var sd = Kutu(); sd.style.width = sd.style.height = Pt(42); Kose(sd, 21); sd.style.backgroundColor = KOYU; sd.style.alignItems = Align.Center; sd.style.justifyContent = Justify.Center; sd.style.flexShrink = 0; sd.style.marginRight = Pt(12);
                Cerceve(sd, 1.5f, sec ? LIMON : CERCEVE); sd.Add(Simge(ksm[i], 24, sec ? LIMON : KREM)); ust.Add(sd);
                var orta = Kutu(); orta.style.flexGrow = 1; orta.style.flexShrink = 1; orta.style.flexBasis = 0;
                orta.Add(Yazi(kad[i], Y_GOVDE, KREM, true));
                var ac = Yazi(kac[i], Y_YARDIM, SOLUK); ac.style.whiteSpace = WhiteSpace.Normal; ac.style.marginTop = Pt(4); orta.Add(ac);
                ust.Add(orta);
                if (sec) { var cp = Cip("Seçili", LIMON, LIMON_YAZI, "simge_onay"); cp.style.marginLeft = Pt(8); Yanina(ust, orta, cp); }
                k.Add(ust);
                if (kp == AntKip.Drill)
                {
                    int r = AntKayit.Rekor(antSecim.karisik, antSecim.tip);
                    var rk = Yazi(r >= 0 ? Dil.F("Rekorun: {0} puan ({1})", r, Dil.T(AntKayit.TipAd(antSecim.karisik, antSecim.tip))) : "Henüz rekor yok", Y_YARDIM, sec ? KREM : SOLUK, sec); rk.style.marginTop = Pt(8); k.Add(rk);
                }
                Erisim.Isle(k, ErisimRol.Dugme, sec ? (System.Action)null : () => { antSecim.kip = kp; Kur(); }, sec); if (!sec) k.RegisterCallback<ClickEvent>(e => { e.StopPropagation(); if (TikSes != null) TikSes(); antSecim.kip = kp; Kur(); });
                sv.Add(k);
            }
            if (antSecim.kip != AntKip.Serbest)
            {
                var bb = Yazi("Hangi vuruş?", Y_GOVDE, KREM, true); bb.style.marginTop = Pt(4); bb.style.marginBottom = Pt(8); sv.Add(bb);
                var cs = Kutu(true); cs.style.flexWrap = Wrap.Wrap;
                cs.Add(AntCip("Karışık", antSecim.karisik, () => { antSecim.karisik = true; Kur(); }));
                for (int i = 0; i < ANT_TIP.Length; i++)
                {
                    var t = ANT_TIP[i];
                    cs.Add(AntCip(VurusTablo.Ad(t), !antSecim.karisik && antSecim.tip == t, () => { antSecim.karisik = false; antSecim.tip = t; Kur(); }));
                }
                sv.Add(cs);
                var ip = Yazi(AntKayit.Ipucu(antSecim.karisik, antSecim.tip), Y_YARDIM, SOLUK); ip.style.whiteSpace = WhiteSpace.Normal; ip.style.marginTop = Pt(4); sv.Add(ip);
            }
            gv.Add(sv);
            var bas = Birincil("BAŞLA", D_BUYUK, "simge_oyna", () => { if (AntrenmanIstendi != null) AntrenmanIstendi(new AntAyar { kip = antSecim.kip, karisik = antSecim.karisik, tip = antSecim.tip }); }, Y_BASLIK3);
            bas.style.marginTop = Pt(8); bas.style.marginBottom = Pt(4); gv.Add(bas);
            kok.Add(gv);
        }
        // Vuruş çipi: dokunulabilir, en az 44 pt yükseklik; seçili limon dolu, diğerleri koyu ve altın çerçeveli.
        VisualElement AntCip(string s, bool sec, System.Action tik)
        {
            var c = Kutu(true); c.style.backgroundColor = sec ? LIMON : KOYU; Kose(c, 12); Dolgu(c, 0, 12); c.style.minHeight = Pt(44); c.style.justifyContent = Justify.Center;
            c.style.marginRight = Pt(8); c.style.marginBottom = Pt(8); Cerceve(c, 1.5f, sec ? LIMON : CERCEVE);
            var l = Yazi(s, Y_YARDIM, sec ? LIMON_YAZI : KREM, true); l.style.whiteSpace = WhiteSpace.NoWrap; c.Add(l); Erisim.Isle(c, ErisimRol.Dugme, sec ? null : tik, sec);
            if (!sec) { c.pickingMode = PickingMode.Position; c.RegisterCallback<ClickEvent>(e => { e.StopPropagation(); if (TikSes != null) TikSes(); tik(); }); }
            return c;
        }
        // Panel başlığı. 2026-12-26 (tasarım bulguları 6. madde: Kapat ve Geri ekrandan ekrana yer değiştiriyordu) tek kural:
        //  • alttan açılan panel: başlık solda, sağ üstte "Kapat ×", ana ekrana döner;
        //  • bir panelin içinden açılan sayfa (UstEkran): sol üstte "‹ Geri", geldiği panele döner.
        // İki düğme aynı krem, aynı boy; yerleri bütün ekranlarda aynı.
        static Ekran UstEkran(Ekran e) { return e == Ekran.Kupa ? Ekran.Kariyer : e == Ekran.Canli ? Ekran.Arkadas : e == Ekran.Antrenman || e == Ekran.Arkadas ? Ekran.Modlar : Ekran.Ana; }
        VisualElement EkranBasi(string simge, string baslik)
        {
            Ekran u = UstEkran(Durum); if (u != Ekran.Ana) return SayfaBasi(simge, baslik, () => Ac(u));
            var bas = Kutu(true); bas.style.justifyContent = Justify.SpaceBetween; bas.style.flexShrink = 0; if (buyuk) bas.style.flexWrap = Wrap.WrapReverse;
            var b = BolumBaslik(simge, baslik); b.style.flexShrink = 1; b.style.marginRight = Pt(12); bas.Add(b);
            var kp = SagSimge(Ikincil("Kapat", D_KUCUK, null, () => Ac(Ekran.Ana), Y_YARDIM), "simge_kapat", ORMAN, 14); kp.style.minWidth = Pt(88); if (buyuk) kp.style.marginLeft = StyleKeyword.Auto; bas.Add(kp);
            return bas;
        }
        static VisualElement SayfaBasi(string simge, string baslik, System.Action geri)
        {
            var bas = Kutu(true); bas.style.flexShrink = 0; if (buyuk) bas.style.flexWrap = Wrap.Wrap;
            var g = Ikincil("Geri", D_KUCUK, "simge_geri", geri, Y_YARDIM); g.style.minWidth = Pt(88); g.style.marginRight = Pt(12); Dolgu(g, 0, 12); bas.Add(g);
            var b = BolumBaslik(simge, baslik, dar ? Y_BASLIK3 : Y_BASLIK2); b.style.flexShrink = 1; bas.Add(b); return bas;
        }

        // ---------- tur yolu (2026-12-12 "Gelişim yolu"; 2026-12-22 adı ve ara ödüller: Menu.TurYolu.cs) ----------
        // Seviye hapına dokununca açılır: her seviyenin Top ödülü, o seviyede açılan parçalar ve yetenek kademeleri. Geçilen
        // seviyeler onaylı, şimdiki seviye çerçeveli ve kalan XP yazılı, gelecekler soluk. Satın alınmaz, yalnız oynayarak ilerler.
        // 2026-12-16 (GPT tasarımı): üstte altın seviye pankartı (seviye, XP çubuğu ve sayısı), altında zaman çizgisi kartları:
        // geçilen limon onaylı, sıradaki dolu altın, gelecekler numaralı; açılanlar türünün simgesiyle.
        void YolKur()
        {
            var I = Kayit.I; int sev = I.Seviye, var_, gerek; I.SeviyeIci(out var_, out gerek);
            var bos = Kutu(); bos.style.flexGrow = 1; bos.style.minHeight = Pt(40); kok.Add(bos);
            var gv = Panel(76f);
            gv.Add(EkranBasi("simge_kupa", "Tur yolu"));
            var pk = Kutu(); pk.style.backgroundColor = ALTIN_P; Kose(pk, 16); Dolgu(pk, 8, 16); pk.style.marginTop = Pt(12); pk.style.alignItems = Align.Center;
            pk.Add(Baslik(Dil.F("Seviye {0}", sev), Y_BASLIK2, ORMAN));
            if (sev >= Ilerleme.SEVIYE_MAX) { gerek = TurYolu.SAMPIYON_XP; var_ = (I.xp - TurYolu.SeviyeBasi(sev)) % gerek; }   // 30'dan sonra çubuk sıradaki şampiyon basamağını sayar
            var c = Cubuk(gerek > 0 ? (float)var_ / gerek : 1f, 10, LIMON); c.style.backgroundColor = ORMAN; c.style.alignSelf = Align.Stretch; c.style.marginTop = Pt(4); pk.Add(c);
            pk.Add(Yazi(sev >= Ilerleme.SEVIYE_MAX ? Dil.F("Şampiyon {0} için {1} XP", TurYolu.Gecilen(I.xp) - TurYolu.ARA_N + 1, Bin(gerek - var_)) : Dil.F("{0} / {1} XP · sonraki seviyeye {2}", Bin(var_), Bin(gerek), gerek - var_), Y_DIP, ORMAN, true));
            gv.Add(pk); YolToplaDugmesi(gv);
            var not = Kutu(true); not.style.marginTop = Pt(8); not.style.marginBottom = Pt(8);
            var bs = Simge("simge_bilgi", 16, ALTIN_P); bs.style.marginRight = Pt(8); not.Add(bs);
            var nl = Yazi("XP yalnız maç oynayarak gelir. Ödülün süresi dolmaz, sen alana kadar bekler.", Y_DIP, SOLUK); nl.style.flexShrink = 1; not.Add(nl); gv.Add(not);
            var sv = new ScrollView(ScrollViewMode.Vertical); sv.style.flexGrow = 1; sv.horizontalScrollerVisibility = ScrollerVisibility.Hidden; sv.verticalScrollerVisibility = ScrollerVisibility.Hidden;
            VisualElement simdi = null;
            for (int n = 2; n <= Ilerleme.SEVIYE_MAX; n++)
            {
                bool gecti = n <= sev, sira = n == sev + 1;
                var sat = Kutu(true); sat.style.alignItems = Align.Center; Dolgu(sat, 8, 8); sat.style.marginBottom = Pt(4); Kose(sat, 16);
                if (sira) { sat.style.backgroundColor = ALTIN_P; simdi = sat; }   // 2026-12-26: alttaki koyu dudak kalktı, düğme gibi duruyordu
                else { sat.style.backgroundColor = KART; Cerceve(sat, n % 5 == 0 ? 1.5f : 1f, n % 5 == 0 ? ALTIN_P : CERCEVE); }   // 2026-12-22: beşin katı kilometre taşı (+100 top)
                var dz = Kutu(); dz.style.width = dz.style.height = Pt(34); Kose(dz, 17); dz.style.alignItems = Align.Center; dz.style.justifyContent = Justify.Center; dz.style.flexShrink = 0; dz.style.marginRight = Pt(12);
                if (gecti) { dz.style.backgroundColor = LIMON; dz.Add(Simge("simge_onay", 18, LIMON_YAZI)); }
                else { dz.style.backgroundColor = sira ? ORMAN : KOYU; Cerceve(dz, 1.5f, sira ? ORMAN : CERCEVE); var dn = Yazi(n.ToString(), Y_YARDIM, sira ? ALTIN_P : SOLUK, true); dn.style.fontSize = Pt(Y_YARDIM * Mathf.Min(yaziK, 1.25f)); dn.style.unityTextAlign = TextAnchor.MiddleCenter; dz.Add(dn); }
                sat.Add(dz);
                var sag = Kutu(); sag.style.flexGrow = 1; sag.style.flexShrink = 1; sag.style.flexBasis = 0;
                var ust = Kutu(true); ust.style.justifyContent = Justify.SpaceBetween; if (buyuk) ust.style.flexWrap = Wrap.Wrap;
                Color yz = sira ? ORMAN : gecti ? KREM : SOLUK;
                ust.Add(Yazi(Dil.F("Seviye {0}", n), Y_GOVDE, yz, true));
                ust.Add(Yazi(gecti ? "Açıldı" : sira ? Dil.F("{0} XP kaldı", gerek - var_) : "", Y_DIP, sira ? ORMAN : gecti ? LIMON : SOLUK, true)); sag.Add(ust);
                var ac = Kutu(true); ac.style.flexWrap = Wrap.Wrap; ac.style.marginTop = Pt(4);
                var tr = Kutu(true); tr.style.marginRight = Pt(12); tr.style.marginBottom = Pt(4);
                tr.Add(TopSimge(14)); tr.Add(Yazi(Dil.F("+{0} top", Ilerleme.SeviyeOdulu(n)), Y_YARDIM, yz, true)); ac.Add(tr);
                AcilanlarEkle(ac, n, !gecti, sira ? ORMAN : (Color?)null);
                sag.Add(ac); sat.Add(sag); sv.Add(sat);
                if (n >= TurYolu.ILK_SEVIYE && n < Ilerleme.SEVIYE_MAX) sv.Add(AraSatir(n - TurYolu.ILK_SEVIYE));   // 2026-12-22: bu seviyenin ortasındaki ara ödül
            }
            int once_ = sv.contentContainer.childCount; var samp = SampiyonKur(sv); yolSv = sv; sampiyonBas = sv.contentContainer.childCount > once_ ? sv.contentContainer[once_] : null; if (samp != null) simdi = samp;
            // Şimdiki seviyeye kaydır (yerleşim bittikten sonra bir kez).
            if (simdi != null) { var hedef = simdi; EventCallback<GeometryChangedEvent> f = null; f = e => { sv.UnregisterCallback(f); sv.ScrollTo(hedef); }; sv.RegisterCallback(f); }
            gv.Add(sv); kok.Add(gv);
        }
        // Bir seviyede açılanlar: o seviyenin parçaları (türünün simgesiyle) ve kapısı o seviye olan yetenek kademesi.
        static void AcilanlarEkle(VisualElement ac, int n, bool parlak, Color? renk = null)
        {
            for (int i = 0; i < Kayit.P.Length; i++) if (Kayit.P[i].seviye == n) ac.Add(AcHap(KAT_SIMGE[(int)Kayit.P[i].kat], Dil.F("{0} {1}", Dil.T(Kayit.P[i].ad), Dil.Kucuk(Dil.T(Kayit.KAT_AD[(int)Kayit.P[i].kat]))), parlak, renk));
            for (int k = 1; k < Ilerleme.KADEME_MAX; k++) if (Ilerleme.Kapi(k) == n) ac.Add(AcHap("simge_yukari", Dil.F("Yetenek {0}. kademe", k + 1), parlak, renk));
        }
        static VisualElement AcHap(string simge, string s, bool parlak, Color? renk)
        {
            Color c = renk ?? (parlak ? KREM : SOLUK);
            var h = Kutu(true); h.style.marginRight = Pt(12); h.style.marginBottom = Pt(4);
            var sm = Simge(simge, 16, renk ?? (parlak ? ALTIN_P : SOLUK)); sm.style.marginRight = Pt(4); h.Add(sm);
            var l = Yazi(s, Y_YARDIM, c, parlak); l.style.whiteSpace = TekSatir; l.style.flexShrink = 1; h.Add(l); return h;
        }

        // ---------- ayarlar ----------
        // 2026-12-16 (GPT tasarımı): başlık sahnede solda (oyuncu sağda), altta iki kart: ayar satırları (simge, ad, kısa açıklama,
        // sağda denetim) ve İstatistikler (maç ve galibiyet sayısı kutularda).
        void AyarlarKur()
        {
            var sahne = Kutu(); sahne.style.flexGrow = 1; sahne.style.flexBasis = 0; sahne.style.minHeight = Pt(70); Dolgu(sahne, 8, kenar);
            sahne.Add(BolumBaslik("simge_ayarlar", "Ayarlar")); kok.Add(sahne);
            var gv = Kutu(); gv.style.backgroundColor = new Color(PANEL.r, PANEL.g, PANEL.b, .97f); gv.style.borderTopLeftRadius = gv.style.borderTopRightRadius = Pt(24); Dolgu(gv, 12, kenar);
            gv.style.borderTopWidth = gv.style.borderLeftWidth = gv.style.borderRightWidth = Pt(1.5f); gv.style.borderTopColor = gv.style.borderLeftColor = gv.style.borderRightColor = CERCEVE; govde = gv;
            // 2026-12-17 (tutarlılık): panel içi kayar. Eskiden panel sabit yüksekliksizdi; SE'de içerik sığmayınca satırlar büzülüp
            // üst üste biniyordu ("Varsayılan", "titreşim kalır" ve İstatistikler başlığı kesik). Şimdi panel kalan yeri alır,
            // fazlası kayar; satırlar büzülmez.
            // 2026-12-26 (tasarım bulguları 2. madde): panelin yüksekliği içerikten geliyordu, içerik uzayınca alttaki sekme çubuğu ~26 pt
            // aşağı itiliyor, sekmeler öbür ekranlardaki yerinde durmuyordu. Şimdi panel öteki sekmeler gibi sabit pay alır, içi kayar.
            gv.style.height = Length.Percent(78f); gv.style.flexShrink = 1; gv.style.minHeight = 0; gv.style.paddingBottom = 0;
            var asv = new ScrollView(ScrollViewMode.Vertical); asv.style.flexGrow = 1; asv.style.flexShrink = 1; asv.style.flexBasis = 0; asv.style.minHeight = 0; asv.horizontalScrollerVisibility = ScrollerVisibility.Hidden; asv.verticalScrollerVisibility = ScrollerVisibility.Hidden;
            var ak = KartKutu(16); Dolgu(ak, 4, 12); ak.style.flexShrink = 0;
            // Seçimli ayarlar (Hareketi azalt, Kamera açısı) aynı biçimde: ad ve kısa tanım satırda, seçici altında tam genişlik.
            // Telefonun kendi Hareketi Azalt ayarı açıksa oyun ona uyar (2026-12-26): seçici yerine bunu söyleyen satır.
            AyarSatir(ak, "simge_kosu", "Hareketi azalt", Yerel.Hareket ? HAREKET_TELEFON : "Sarsıntı, ağır çekim ve donma kapanır. Ses ve titreşim kalır.", null, false);
            if (!Yerel.Hareket) { var hsg = Segment(Kamera.HareketAzalt, v => { Kamera.HareketAzaltAyarla(v); Kur(); }); hsg.style.marginBottom = Pt(8); ak.Add(hsg); }
            AyarSatir(ak, "simge_kamera", "Kamera açısı", Kadraj.ACILAR[Kamera.Aci].aciklama, null, true);
            var acs = AciSecici(i => { Kamera.AciAyarla(i); Kur(); }); acs.style.marginBottom = Pt(8); ak.Add(acs);
            // Zorluk (2026-12-19, yol haritası; Game/Zorluk.cs): seçim bir sonraki maçta geçerli, açıklama seçili kademeyi anlatır.
            AyarSatir(ak, "simge_yildiz", "Zorluk", Zorluk.ACIKLAMA[Zorluk.Sira], null, true);
            var zrs = Secici(Zorluk.AD, Zorluk.Sira, i => { Zorluk.Sec(i); Kur(); }); zrs.style.marginBottom = Pt(8); ak.Add(zrs);
            // Seçenekler eşit değil yazıya göre bölünür (ekran turu r140: "Semi-assisted" SE'de dilimine sığmaya zor yetiyordu, 320'de taşardı).
            foreach (var d in zrs.Children()) d.style.flexBasis = StyleKeyword.Auto;
            SesSatiri(ak);   // 2026-12-26 (Menu.Ses.cs)
            // Dil (2026-12-18, yasin: "Çeviri gelince İngilizce"): ilk açılışta telefonun dili (DilSecim). Seçenek adları kendi
            // dillerinde yazılır (Türkçe, English): yanlış dilde kalan oyuncu da kendi dilini tanısın. Seçim kaydedilir.
            AyarSatir(ak, "simge_kure", "Dil", "Oyunun yazıları bu dilde.", null, true);
            var dls = Secici(new[] { "Türkçe", "English" }, Dil.En ? 1 : 0, i => { DilSecim.Sec(i == 1 ? Lisan.Ingilizce : Lisan.Turkce); Kur(); }); dls.style.marginBottom = Pt(8); ak.Add(dls);
            // Eylemli ayarlar sağda aynı krem düğme, aynı genişlik. "Aç" önce limondu; limon ekranın tek ana eylemine ayrılı
            // (Ayarlar'da ana eylem yok), iki satır yan yana farklı renkte duruyordu.
            AyarSatir(ak, "simge_raket", "Vuruş rehberi", "Her vuruş tek başparmakla nasıl yapılır.", AyarDugme(SagSimge(Ikincil("Aç", D_KUCUK, null, () => RehberAc(Ekran.Ayarlar), Y_YARDIM), "simge_ileri", ORMAN, 14)), true);
            AyarSatir(ak, "simge_sohbet", "Koç ipuçları", "Maçta bir kez çıkan ipuçlarını yeniden göster.", AyarDugme(SagSimge(Ikincil("Sıfırla", D_KUCUK, null, () => { Hud.KocSifirla(); Kur(); }, Y_YARDIM), "simge_yeniden", ORMAN, 14)), true);
            // Reklam rızası (2026-12-22): satır yalnız rızanın sorulduğu ülkelerde çıkar (Game/Reklam.cs).
            if (Reklam.GizlilikGerekli) AyarSatir(ak, "simge_kilit", "Reklam gizliliği", "Reklam için verdiğin izni değiştir.", AyarDugme(SagSimge(Ikincil("Aç", D_KUCUK, null, Reklam.GizlilikAc, Y_YARDIM), "simge_ileri", ORMAN, 14)), true);
            SesKaynakSatiri(ak);
            GizlilikSatirlari(ak);   // 2026-12-28 (Menu.Gizlilik.cs)
            asv.Add(ak);
            var I = Kayit.I;
            var ik = KartKutu(16); Dolgu(ik, 12, 12); ik.style.marginTop = Pt(12); ik.style.marginBottom = Pt(12); ik.style.flexShrink = 0;
            ik.Add(BolumBaslik("simge_istatistik", "İstatistikler", Y_BASLIK3));
            var kutular = Kutu(true); kutular.style.marginTop = Pt(8); if (buyuk) { kutular.style.flexDirection = FlexDirection.Column; kutular.style.alignItems = Align.Stretch; }
            kutular.Add(Sayac("top", I.mac, "Maç")); var ara = Kutu(); ara.style.width = ara.style.height = Pt(8); kutular.Add(ara); kutular.Add(Sayac("simge_kupa", I.galibiyet, "Galibiyet"));
            ik.Add(kutular); asv.Add(ik);
            // Ekran ölçüsü (2026-12-17): menünün telefonda kaç pt'ye çizildiği. Boyut şikâyetinde ilk bakılacak satır; iPhone'un
            // gerçek nokta boyuyla (ör. 402 × 874 pt, 3x) aynı olmalı. Farklıysa pt dönüşümü yanlış demektir (Hud.CihazPt).
            float pk = Hud.Pt(1f);
            var ol = Yazi(Dil.F("Ekran {0} × {1} pt · {2}x", Mathf.RoundToInt(Screen.width / pk), Mathf.RoundToInt(Screen.height / pk), pk.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture)), Y_DIP, SOLUK);
            ol.style.alignSelf = Align.Center; ol.style.marginBottom = Pt(4); asv.Add(ol);
            gv.Add(asv); kok.Add(gv);
        }
        const string HAREKET_TELEFON = "Telefonunun ayarında açık, oyun da ona uyuyor.";
        static void AyarSatir(VisualElement kap, string simge, string ad, string aciklama, VisualElement denetim, bool cizgi)
        {
            var sat = Kutu(true); sat.style.paddingTop = sat.style.paddingBottom = Pt(8);
            if (cizgi) { sat.style.borderTopWidth = Pt(1); sat.style.borderTopColor = new Color(1, 1, 1, .08f); }
            var sm = Simge(simge, 26, KREM); sm.style.marginRight = Pt(8); sat.Add(sm);
            var bil = Kutu(); bil.style.flexGrow = 1; bil.style.flexShrink = 1; bil.style.flexBasis = 0; bil.style.marginRight = Pt(8);
            bil.Add(Yazi(ad, Y_GOVDE, KREM, true)); bil.Add(Yazi(aciklama, Y_DIP, SOLUK)); sat.Add(bil);
            sat.style.flexShrink = 0;
            if (denetim != null) { Erisim.Ad(denetim, null, Dil.T(ad)); denetim.style.flexShrink = 0; Yanina(sat, bil, denetim); }
            kap.Add(sat);
        }
        // Satır düğmesi: hep aynı genişlik (Aç ile Sıfırla alt alta aynı hizada bitsin).
        static VisualElement AyarDugme(VisualElement d) { d.style.minWidth = Pt(116); return d; }
        static VisualElement Sayac(string simge, int n, string ad)
        {
            var k = Kutu(true); k.style.flexGrow = 1; if (!buyuk) k.style.flexBasis = 0; k.style.backgroundColor = KOYU; Kose(k, 12); Cerceve(k, 1, CERCEVE); Dolgu(k, 8, 12); k.style.justifyContent = Justify.Center;
            if (simge == "top") k.Add(TopSimge(30)); else { var s = Simge(simge, 30, ALTIN_P); s.style.marginRight = Pt(8); k.Add(s); }
            var y = Kutu(); y.Add(Baslik(Bin(n), Y_BASLIK2, KREM)); y.Add(Yazi(ad, Y_YARDIM, SOLUK)); k.Add(y); return k;
        }

        // ---------- duraklat (2026-12-12, yasin: "durdurma ekranı yok, maçtan çıkamıyoruz") ----------
        // Tek birincil eylem Devam et. Maçtan çıkış ikincil ve sonucu yazıyla söylenir (ödül yok); yıkıcı bir işlem olmadığı
        // (kayıt silinmez) için ayrı onay sorulmaz, yanlış basış yalnız o maçı kaybettirir. Hareketi azalt buradan da değişir.
        // 2026-12-16 (GPT tasarımı): kart yok; maçın üstünde karartma, ortada duraklat simgesi ve defneli başlık, limon Devam et,
        // krem ikincil düğmeler (simgeli), uyarı kartı ve Hareketi azalt satırı. Vuruş rehberi düğmesi korunur (tasarımda yoktu).
        // 2026-12-26 (tasarım bulguları 3. madde): maçın skor tablosu başlığın üstüne biniyordu ve skor iki yerde yazıyordu. Yasin
        // iki düzenden birincisini seçti: maç göstergesi gizlenir, skor başlığın altında tek düzenli tablo.
        // En çok iki ikincil düğme; Vuruş rehberi, Hareketi azalt ve Kamera açısı altta tek "ayar" kartında.
        public string[] duraklatTablo;   // {ad, oyun, puan} × 2; antrenmanda null (GameRoot yazar)
        public string duraklatKort = "";
        void DuraklatKur()
        {
            var fon = Kutu(); fon.style.position = Position.Absolute; fon.style.left = fon.style.right = fon.style.top = fon.style.bottom = 0f; fon.style.backgroundColor = new Color(KOYU.r, KOYU.g, KOYU.b, duraklatCanli ? .90f : .86f); kok.Add(fon);   // canlı maçta arkada skor ve yazılar değişmeyi sürdürür
            var sv = OrtaKaydir(kok);
            var kt = Kutu(); kt.style.marginLeft = kt.style.marginRight = Pt(kenar); kt.style.paddingTop = kt.style.paddingBottom = Pt(16); govde = kt; sv.Add(kt);
            if (duraklatCanli) { CanliPanelKur(kt); OyunSecenek(kt); return; }   // canlı maçta oyun durmaz (Menu.Canli.cs)
            var br = Kutu(true); br.style.justifyContent = Justify.Center;
            if (!buyuk) br.Add(Defne(34, ALTIN_P, false)); var b = Parlak("Duraklat", 38, KREM, 2f); b.style.marginLeft = b.style.marginRight = Pt(8); br.Add(b); if (!buyuk) br.Add(Defne(34, ALTIN_P, true)); kt.Add(br);
            if (duraklatTablo != null) kt.Add(SkorTablo());
            else { var sk = Yazi(duraklatSkor, Y_GOVDE, SOLUK); sk.style.unityTextAlign = TextAnchor.MiddleCenter; sk.style.marginTop = Pt(4); kt.Add(sk); }
            var dv = Birincil("Devam et", D_BUYUK, "simge_oyna", () => { if (SurdurIstendi != null) SurdurIstendi(); }, Y_BASLIK3); dv.style.marginTop = Pt(16); kt.Add(dv);
            var yn = Ikincil(duraklatAnt ? "Baştan başla" : "Maçı yeniden başlat", D_ORTA, "simge_yeniden", () => { if (YenidenIstendi != null) YenidenIstendi(); }); yn.style.marginTop = Pt(12); kt.Add(yn);
            var ck = Ikincil(duraklatAnt ? "Antrenmandan çık" : "Maçtan çık", D_ORTA, "simge_cikis", () => { if (CikIstendi != null) CikIstendi(); }); ck.style.marginTop = Pt(12); kt.Add(ck);
            if (!duraklatAnt) { var not = Yazi("Çıkarsan ya da yeniden başlatırsan bu maçtan ödül almazsın.", Y_YARDIM, SOLUK); not.style.unityTextAlign = TextAnchor.MiddleCenter; not.style.marginTop = Pt(12); kt.Add(not); }
            OyunSecenek(kt);
        }
        // Skor: iki satır, üç sütun (ad, oyun, puan). Sayılar sağa yaslı aynı sütunda; ad kesilmez, sığmazsa iner.
        VisualElement SkorTablo()
        {
            var k = Kutu(); k.style.marginTop = Pt(12); k.style.backgroundColor = KOYU; Kose(k, 16); Cerceve(k, 1.5f, CERCEVE); Dolgu(k, 12, 16);
            string[] b = { duraklatKort, "skor|Oyun", "Puan" }; float gn = Pt(56 * Mathf.Min(yaziK, 1.6f));
            for (int i = -1; i < 2; i++)
            {
                var s = Kutu(true); if (i >= 0) { s.style.marginTop = Pt(8); Erisim.Isle(s, ErisimRol.Metin).ad = Dil.F("{0}: oyun {1}, puan {2}", duraklatTablo[i * 3], duraklatTablo[i * 3 + 1], duraklatTablo[i * 3 + 2]); } else Erisim.Isle(s, ErisimRol.Gizli);
                for (int j = 0; j < 3; j++)
                {
                    var l = i < 0 ? Yazi(b[j], Y_DIP, SOLUK) : j == 0 ? Yazi(duraklatTablo[i * 3], Y_GOVDE, KREM, true) : Baslik(duraklatTablo[i * 3 + j], Y_BASLIK3, KREM);
                    if (j == 0) { l.style.flexGrow = 1; l.style.flexShrink = 1; l.style.flexBasis = 0; } else { l.style.width = gn; l.style.flexShrink = 0; l.style.unityTextAlign = TextAnchor.MiddleRight; l.style.whiteSpace = WhiteSpace.NoWrap; }
                    s.Add(l);
                }
                k.Add(s);
            }
            return k;
        }
        void OyunSecenek(VisualElement kt)
        {
            // Hareketi azalt ve Kamera açısı aynı biçimde (2026-12-17, tutarlılık): üstte simge ve ad, altta tam genişlik seçici.
            // 2026-12-26: üç ayrı kart ve bir düğme yerine tek kart, Ayarlar'daki satırlarla aynı. Kamera açısı maçta da değişir:
            // seçim arkadaki maçta hemen görünür (Kadrajla aynı karede yeniden kurar).
            var k = KartKutu(16); k.style.backgroundColor = KOYU; Dolgu(k, 4, 12); k.style.marginTop = Pt(16); k.style.flexShrink = 0;
            if (!duraklatCanli) AyarSatir(k, "simge_raket", "Vuruş rehberi", "Her vuruş tek başparmakla nasıl yapılır.", SagSimge(Ikincil("Aç", D_KUCUK, null, () => RehberAc(Ekran.Duraklat), Y_YARDIM), "simge_ileri", ORMAN, 14), false);
            AyarSatir(k, "simge_kosu", "Hareketi azalt", Yerel.Hareket ? HAREKET_TELEFON : "Sarsıntı, ağır çekim ve donma kapanır. Ses ve titreşim kalır.", null, !duraklatCanli);
            if (!Yerel.Hareket) { var hs = Segment(Kamera.HareketAzalt, v => { Kamera.HareketAzaltAyarla(v); Kur(); }); hs.style.marginBottom = Pt(8); k.Add(hs); }
            AyarSatir(k, "simge_kamera", "Kamera açısı", Kadraj.ACILAR[Kamera.Aci].aciklama, null, true);
            var ac = AciSecici(i => { Kamera.AciAyarla(i); Kur(); }); ac.style.marginBottom = Pt(8); k.Add(ac); kt.Add(k);
        }

        // ---------- vuruş rehberi (2026-12-13) ----------
        // yasin: "İki oyunda da temel olay şu tek elle oynanabilirlik, tüm vuruş tiplerini bir şekilde yapabilmek ve bunu tutarlı
        // şekilde yapmak, muhteşem vuruşu nasıl yapacağını bilebilmeli oyuncu". Oyun her vuruşu tek başparmakla verir
        // (VurusTablo.Hareket) ama kural yalnız ilk maç ipuçlarında ve etiketlerde görünüyordu. Rehber hepsini bir yerde gösterir:
        // her tür için çizilmiş küçük bir kaydırma şeması (başlangıç noktası = parmağın bastığı yer, çizgi = yol, uzunluk ve
        // yazı = hız), servis, file oyunu ve mükemmel vuruşun koşulu. Metinler Core kuralının aynısıdır; eşik değişirse burası da.
        // Duraklat'tan açılınca maçın üstünde katman kalır (kamera maçta), Geri duraklat ekranına döner.
        Ekran rehberGeri = Ekran.Ana;
        static readonly Color KIL = Kit.Hex("#E2703A");   // rehberde hızlı kaydırma çizgisi (kil turuncusu), yavaşlar altın
        public void RehberAc(Ekran geri) { rehberGeri = geri == Ekran.Rehber ? Ekran.Ana : geri; Ac(Ekran.Rehber); }
        // Kaydırma şeması: kare içinde parmak noktası ve yol çizgisi. (dx, dy) birim yön (y aşağı), boy 0..1 kare oranı.
        // boy 0 = dokunma (yalnız nokta, çevresinde halka).
        static VisualElement Jest(float dx, float dy, float boy, bool hizli)
        {
            const float K = 64f; var kare = Kutu(); kare.style.width = kare.style.height = Pt(K); kare.style.flexShrink = 0; Kose(kare, 16);
            kare.style.backgroundColor = new Color(1, 1, 1, .06f); Cerceve(kare, 1, new Color(1, 1, 1, .1f));
            float l = Mathf.Sqrt(dx * dx + dy * dy); if (l < 1e-3f) { dx = 0f; dy = -1f; l = 1f; } dx /= l; dy /= l;
            float yol = boy * (K - 20f), bx = K * .5f - dx * yol * .5f, by = K * .5f - dy * yol * .5f;
            if (boy > 0f)
            {
                float kal = hizli ? 6f : 4f;
                var c = Kutu(); c.style.position = Position.Absolute; c.style.left = Pt(bx); c.style.top = Pt(by - kal * .5f); c.style.width = Pt(yol); c.style.height = Pt(kal);
                c.style.backgroundColor = hizli ? KIL : ALTIN; Kose(c, kal * .5f);
                c.style.transformOrigin = new TransformOrigin(Length.Percent(0), Length.Percent(50), 0f);
                c.style.rotate = new Rotate(new Angle(Mathf.Atan2(dy, dx) * Mathf.Rad2Deg, AngleUnit.Degree)); kare.Add(c);
                // Uç: yolun bittiği yerde küçük açık nokta (parmağın kalktığı yer).
                float ex = bx + dx * yol, ey = by + dy * yol; var u = Kutu(); u.style.position = Position.Absolute; u.style.width = u.style.height = Pt(10);
                u.style.left = Pt(ex - 5f); u.style.top = Pt(ey - 5f); Kose(u, 5); u.style.backgroundColor = hizli ? KIL : ALTIN; kare.Add(u);
            }
            else { var h = Kutu(); h.style.position = Position.Absolute; h.style.width = h.style.height = Pt(30); h.style.left = h.style.top = Pt(K * .5f - 15f); Kose(h, 15); Cerceve(h, 2, new Color(KREM.r, KREM.g, KREM.b, .5f)); kare.Add(h); }
            var p = Kutu(); p.style.position = Position.Absolute; p.style.width = p.style.height = Pt(16); p.style.left = Pt(bx - 8f); p.style.top = Pt(by - 8f);
            Kose(p, 8); p.style.backgroundColor = KREM; kare.Add(p);
            return kare;
        }
        // Rehber kartı (2026-12-16, GPT tasarımı): kaydırma şeması, vuruş adı ve nasıl yapıldığı, sağda ok. Karta dokununca
        // sonucu (ne işe yaradığı) yerinde açılır; menü yeniden kurulmaz, kaydırma yeri korunur.
        static void RehberSatir(VisualElement kap, VisualElement sema, string ad, string ne, string sonuc)
        {
            var k = new VisualElement(); k.pickingMode = PickingMode.Position; k.style.backgroundColor = KART; Kose(k, 16); Cerceve(k, 1.5f, CERCEVE); Dolgu(k, 8, 12); k.style.marginTop = Pt(8);
            var s = Kutu(true);
            s.Add(sema); var b = Kutu(); b.style.marginLeft = Pt(12); b.style.flexGrow = 1; b.style.flexShrink = 1; b.style.flexBasis = 0;
            b.Add(Baslik(ad, Y_BASLIK3, KREM)); var n = Yazi(ne, Y_YARDIM, KREM); n.style.marginTop = Pt(4); b.Add(n);
            s.Add(b);
            Label r = null; VisualElement ok = null;
            if (sonuc != null) { ok = Simge("simge_ileri", 20, ALTIN_P); ok.style.marginLeft = Pt(8); s.Add(ok); }
            k.Add(s);
            if (sonuc != null)
            {
                r = Yazi(sonuc, Y_YARDIM, SOLUK); r.style.marginTop = Pt(8); r.style.display = DisplayStyle.None; k.Add(r);
                System.Action cevir = () =>
                {
                    if (TikSes != null) TikSes(); bool ac = r.style.display == DisplayStyle.None;
                    r.style.display = ac ? DisplayStyle.Flex : DisplayStyle.None; ok.style.rotate = new Rotate(new Angle(ac ? 90f : 0f, AngleUnit.Degree));
                };
                Erisim.Isle(k, ErisimRol.Dugme, cevir); k.RegisterCallback<ClickEvent>(e => { e.StopPropagation(); cevir(); });
            }
            kap.Add(k);
        }
        static void RehberBolum(VisualElement kap, string baslik)
        { var b = Yazi(baslik, Y_YARDIM, ALTIN_P, true); Erisim.Isle(b, ErisimRol.Baslik); b.style.marginTop = Pt(16); b.style.letterSpacing = Pt(1f); kap.Add(b); }
        static void RehberMetin(VisualElement kap, string s)
        { var l = Yazi(s, Y_YARDIM, KREM); l.style.marginTop = Pt(8); kap.Add(l); }
        void RehberKur()
        {
            kok.style.backgroundColor = new Color(KOYU.r, KOYU.g, KOYU.b, .82f);
            var kt = Kutu(); kt.style.backgroundColor = new Color(PANEL.r, PANEL.g, PANEL.b, .98f); Cerceve(kt, 1.5f, CERCEVE); Kose(kt, 24); Dolgu(kt, 12, 16); kt.style.marginLeft = kt.style.marginRight = Pt(12); kt.style.marginTop = Pt(12); kt.style.marginBottom = Pt(12);
            kt.style.flexGrow = 1; kt.style.flexShrink = 1; govde = kt;
            kt.Add(SayfaBasi("simge_raket", "Vuruş rehberi", () => Ac(rehberGeri)));
            var alt = Yazi("Her vuruş tek başparmakla, ekranın her yerinden. Aynı hareket her zorlukta aynı vuruşu verir. Karta dokun, vuruşun ne işe yaradığı açılır.", Y_YARDIM, SOLUK); alt.style.marginTop = Pt(8); kt.Add(alt);
            var sv = new ScrollView(ScrollViewMode.Vertical); sv.style.flexGrow = 1; sv.style.flexShrink = 1; sv.style.marginTop = Pt(4);
            sv.horizontalScrollerVisibility = ScrollerVisibility.Hidden; sv.verticalScrollerVisibility = ScrollerVisibility.Hidden; kt.Add(sv);
            var c = sv.contentContainer;

            RehberBolum(c, "VURUŞLAR");
            RehberSatir(c, Jest(0f, 0f, 0f, false), "Güvenli", "Ekrana dokun.", "Orta hızda, fileyi rahat geçen top. Zor topta ilk dostun.");
            RehberSatir(c, Jest(.25f, -1f, .75f, false), "Topspin", "Yukarı, rakibe doğru kaydır.", "Yüksek kavisli, derine düşen ve sekince öne fırlayan top.");
            RehberSatir(c, Jest(.15f, -1f, 1f, true), "Sert", "Yukarı çok hızlı kaydır.", "En hızlı düz top. Filenin hemen üstünden geçer, ıskalama payı az.");
            RehberSatir(c, Jest(.2f, 1f, .7f, false), "Slice", "Aşağı doğru kaydır.", "Alçak süzülen kesik top. Rakibi eğilmeye zorlar, zamanı kazandırır.");
            RehberSatir(c, Jest(0f, -1f, .3f, false), "Drop", "Kısa kaydır (bir başparmak boyu).", "Top filenin dibine düşer ve ölür. Arkadaki rakibe karşı.");
            RehberSatir(c, Jest(0f, -1f, .8f, false), "Lob", "Yukarı it, bırakmadan önce bir an dur.", "Top yükselir, filedeki rakibin başının üstünden derine iner.");
            RehberSatir(c, Jest(-.7f, -1f, .75f, false), "Yön", "Kaydırmanın eğimi beş şeritten birini seçer.", "Düz kaydırma ortaya, biraz eğik iç şeride, çok eğik çizgiye. Küçük titreme hedefi kaydırmaz.");

            RehberBolum(c, "FİLEDE");
            RehberSatir(c, Jest(.25f, -1f, .75f, false), "Vole", "Top sekmeden önce aynı kaydırmalardan birini yap.", "Fileye yakın, sekmeden vurulan kısa ve hızlı top. Drop ve lob filede de olur.");
            RehberSatir(c, Jest(0f, -1f, 1f, true), "Smaç", "Başının üstündeki yüksek topa hızlı kaydır.", "En sert vuruş. Rakip lob atınca top düşmeden ya da yüksek sekince vur.");

            RehberBolum(c, "SERVİS");
            RehberSatir(c, Jest(0f, 0f, 0f, false), "1. Bas", "Parmağını ekrana bas: top havalanır.", "Kaydırmadan bırakırsan güvenli servis olur.");
            RehberSatir(c, Jest(.2f, -1f, .8f, false), "2. Tepede kaydır", "Top en yükseğe çıktığı an rakibe doğru kaydır.", "Tepede vurulan servis mükemmel olur: daha hızlı ve isabetli.");
            RehberSatir(c, Jest(1f, -.3f, .8f, false), "Slice servis", "İlk serviste yana kaydır.", "Top sekince yana kaçar ve rakibi kortun dışına çeker. İkinci servis kendiliğinden kick olur.");

            RehberBolum(c, "MÜKEMMEL VURUŞ");
            var mk = KartKutu(16); Dolgu(mk, 4, 12); mk.style.marginTop = Pt(8); c.Add(mk);
            RehberMetin(mk, "Top sana gelirken etrafında bir halka daralır. Halka topa kapandığı an parmağını kaldır: vuruş Mükemmel olur, daha hızlı ve daha isabetli gider.");
            RehberMetin(mk, "Erken yazarsa biraz bekle, Geç yazarsa daha önce kaydır. Uzandın ya da Koşarken yazarsa topun yanına daha erken git: dengesiz vuruş mükemmel olmaz.");
            RehberMetin(mk, "Her vuruş alttaki güç çubuğunu doldurur, mükemmel vuruş çok daha fazla. Çubuk dolunca ilk sert vuruşun ya da smaçın Süper vuruş olur.");
            RehberMetin(mk, "Aynı vuruşu hep aynı yere atarsan rakip okumaya başlar. Yönü ya da vuruşu değiştir.");
            var son = Kutu(); son.style.height = Pt(8); mk.Add(son);
            var son2 = Kutu(); son2.style.height = Pt(8); c.Add(son2);
            kok.Add(kt);
        }

        // ---------- maç sonu ödül ----------
        // 2026-12-16 (GPT tasarımı): kazanınca defneli kupa ve konturlu dev altın başlık (GALİBİYET / ŞAMPİYON), kaybedince
        // kırmızı kurdele içinde MAĞLUBİYET. SEN – skor (mor kutu) – RAKİP, kariyer kurdelesi, simgeli ödül tablosu (Top, XP),
        // altın Toplam satırı, dolan limon seviye çubuğu, limon BİR MAÇ DAHA ve krem Ana menü. Konfeti yok.
        VisualElement odulCubuk; float odulBas = -1f, odulHedef, odulT = 1f;
        void OdulKur()
        {
            kok.style.backgroundColor = new Color(KOYU.r, KOYU.g, KOYU.b, .78f);
            var I = Kayit.I; var o = odul; bool kazandi = o.kazandi;
            var sv0 = OrtaKaydir(kok);
            var kt = Kutu(); kt.style.marginLeft = kt.style.marginRight = Pt(kenar); kt.style.paddingTop = kt.style.paddingBottom = Pt(12); govde = kt; sv0.Add(kt);
            if (kazandi)
            {
                var kr = Kutu(true); kr.style.justifyContent = Justify.Center; kr.style.alignItems = Align.FlexEnd;
                kr.Add(Defne(40, ALTIN_P, false)); var ks_ = Simge("simge_kupa", kisa ? 44 : 56, ALTIN_P); ks_.style.marginLeft = ks_.style.marginRight = Pt(4); kr.Add(ks_); kr.Add(Defne(40, ALTIN_P, true)); kt.Add(kr);
                var b = Parlak(kariyer.kupaAldi ? "ŞAMPİYON" : "GALİBİYET", kisa ? 42 : 50, ALTIN_P, 3f); b.style.unityTextAlign = TextAnchor.MiddleCenter; b.style.letterSpacing = Pt(1.5f); kt.Add(b);
            }
            else
            {
                var kd = Kutu(); kd.style.alignSelf = Align.Center; kd.style.backgroundColor = KIRMIZI; Kose(kd, 12); Dolgu(kd, 4, 24); Cerceve(kd, 2, new Color(1f, .75f, .6f, .45f));
                kd.style.borderBottomWidth = Pt(4); kd.style.borderBottomColor = Color.Lerp(KIRMIZI, Color.black, .4f);
                var b = Parlak("MAĞLUBİYET", kisa ? 36 : 42, KREM, 2.5f); b.style.unityTextAlign = TextAnchor.MiddleCenter; kd.Add(b); kt.Add(kd);
            }
            // SEN – skor – RAKİP
            var sr = Kutu(true); sr.style.justifyContent = Justify.Center; sr.style.marginTop = Pt(12);
            // 2026-12-26: ana ekrandaki karşılaşmayla aynı (rakibin adı ve adının ilk harfi; önce "RAKİP" yazıyordu).
            sr.style.alignItems = Align.FlexStart; string rt = Dil.T(rakip); sr.Add(Oyuncu(null, Dil.T("Sen"), ORMAN, kazandi));
            var skk = Kutu(); skk.style.backgroundColor = MOR; Kose(skk, 16); Cerceve(skk, 2, CERCEVE); Dolgu(skk, 4, 16); skk.style.flexShrink = 0;
            skk.Add(Parlak(odulSkor, 38, KREM, 0f)); sr.Add(skk);
            sr.Add(Oyuncu(Harf(rt), rt.Length > 0 ? rt : Dil.T("Rakip"), RAKIP_RENK, !kazandi)); kt.Add(sr);
            // Kariyer kurdelesi: ne oldu ve sırada ne var (yazıyla). Geçtiysen altın, elendiysen koyu.
            string ks = odulTurnuva.Length == 0 ? odulArkadas : kariyer.kupaAldi ? (kariyer.sonrakiAcildi ? Dil.F(kariyer.proKupa ? "Pro kupası senin: {0}. Yeni turnuva açıldı: {1}" : "Kupa senin: {0}. Yeni turnuva açıldı: {1}", Dil.T(odulTurnuva), Dil.T(Kayit.K.Simdi.ad)) : Dil.F(kariyer.proKupa ? "Pro kupası senin: {0}" : "Kupa senin: {0}", Dil.T(odulTurnuva)))
                : kariyer.elendi ? Dil.F("{0} {1} turunda elendin. Turnuva baştan başlar.", Dil.T(odulTurnuva), Dil.Kucuk(Dil.T(odulTur))) : Dil.F("{0} geçildi. Sırada {1}.", Dil.T(odulTur), Dil.Kucuk(Dil.T(odulSonraki.Length > 0 ? odulSonraki : Kariyer.TUR_AD[Kayit.K.tur])));
            if (ks.Length > 0)
            {
                bool iyi = !kariyer.elendi;
                var kl = Yazi(ks, Y_GOVDE, iyi ? ORMAN : KREM, true); kl.style.unityTextAlign = TextAnchor.MiddleCenter; kl.style.whiteSpace = WhiteSpace.Normal; kl.style.marginTop = Pt(12);
                kl.style.backgroundColor = iyi ? ALTIN_P : KART; Kose(kl, 8); Dolgu(kl, 8, 12); if (!iyi) Cerceve(kl, 1.5f, CERCEVE); 
                kt.Add(kl);
            }
            // Rakip temposu (2026-12-28, Core/Tempo.cs): sıradaki rakip yavaşlıyor ya da sertleşiyorsa açıkça, kurdelenin altında tek satır.
            string ty0 = odulTurnuva.Length > 0 && kariyer.seri != 0 ? Tempo.MacSonu(kariyer.tempoOnce, kariyer.tempoSonra, kariyer.seri, o.kip) : "";
            if (ty0.Length > 0) { var tl = Yazi(ty0, Y_YARDIM, KREM, true); tl.style.unityTextAlign = TextAnchor.MiddleCenter; tl.style.whiteSpace = WhiteSpace.Normal; tl.style.marginTop = Pt(8); kt.Add(tl); }
            if (root.CanliMacta) kt.Add(CanliRovansKutu());   // 2026-12-23: arkadaş bekliyor olabilir, kaydırmadan görünsün (Menu.Canli.cs)
            // Sıralama (2026-12-20): en iyi aşama yükseldiyse kurdelenin altında tek satır (yalnız bilgi; ödül tablosuna girmez).
            if (odulTurnuva.Length > 0 && kariyer.puanArti > 0)
            {
                string sy = kariyer.siraSonra < kariyer.siraOnce ? Dil.F("Sıralama: +{0} puan, {1}. sıraya çıktın", kariyer.puanArti, kariyer.siraSonra) : Dil.F("Sıralama: +{0} puan, {1}. sıradasın", kariyer.puanArti, kariyer.siraSonra);
                var sl2 = Yazi(sy, Y_YARDIM, KREM, true); sl2.style.unityTextAlign = TextAnchor.MiddleCenter; sl2.style.whiteSpace = WhiteSpace.Normal; sl2.style.marginTop = Pt(8); kt.Add(sl2);
            }
            if (!kazandi) KayipKarti(kt);   // 2026-12-31: neden, çare ve en yakın hedef (Menu.Kayip.cs)
            // Ödül tablosu
            var tb = KartKutu(16); Dolgu(tb, 12, 16); tb.style.marginTop = Pt(12);
            var bs = Kutu(true); Erisim.Isle(bs, ErisimRol.Gizli); var bsb = Kutu(); bsb.style.flexGrow = 1; bs.Add(bsb);
            var t1 = Yazi("Top", Y_YARDIM, SOLUK, true); t1.style.width = Pt(TOP_SUT * Mathf.Min(yaziK, 1.5f)); t1.style.unityTextAlign = TextAnchor.MiddleRight; var x1 = Yazi("XP", Y_YARDIM, SOLUK, true); x1.style.width = Pt(XP_SUT * Mathf.Min(yaziK, 1.5f)); x1.style.unityTextAlign = TextAnchor.MiddleRight;
            bs.Add(t1); bs.Add(x1); tb.Add(bs);
            Kalem(tb, kazandi ? "simge_kupa" : "simge_raket", kazandi ? "Galibiyet" : "Maçı tamamladın", o.xpMac, o.topMac);
            Kalem(tb, "simge_istatistik", Dil.F("{0} sayı", o.sayi), o.xpSayi, o.topSayi);
            if (o.xpBeceri > 0 || o.topBeceri > 0) Kalem(tb, "simge_yildiz", Dil.F("Beceri: {0} ace, {1} mükemmel", o.ace, o.mukemmel), o.xpBeceri, o.topBeceri);
            // Uzun ralli (2026-12-17): Top'u sayı anında yazıldı (Ilerleme.UzunRalliOdul); burada ayrı satırda gösterilir, toplama girer.
            if (o.topUzunRalli > 0) Kalem(tb, "simge_top_dikis", Dil.F("Uzun ralli × {0}", o.uzunRalliSayi), 0, o.topUzunRalli);
            if (o.topZorluk > 0) Kalem(tb, "simge_yukari", o.kip == Kip.Pro ? "Pro payı" : "Yarı yardımlı payı", 0, o.topZorluk);   // 2026-12-22 (Ilerleme.ZorlukTop)
            if (o.topGun > 0) Kalem(tb, "simge_hediye", o.bekleyen ? "Bekleyen galibiyet ödülü" : "Günün ilk galibiyeti", 0, o.topGun);
            if (o.topSeviye > 0) Kalem(tb, "simge_yukari", "Seviye ödülü", 0, o.topSeviye);
            if (kariyer.ekTop > 0) Kalem(tb, "simge_defne", kariyer.kupaAldi ? Dil.F("Kupa ve {0}", Dil.Kucuk(Dil.T(odulTur))) : Dil.F("{0} galibiyeti", Dil.T(odulTur)), 0, kariyer.ekTop);
            // Toplam (2026-12-26, tasarım bulguları 9. madde): üstünde ince çizgi, sayılar yukarıdakilerle aynı iki sütunda. Önce altın şeritti:
            // dolgusu sütunları kaydırıyor, "top" ve "XP" ikinci kez yazılıyor, basılacak bir düğme gibi duruyordu.
            Kalem(tb, null, "Toplam", o.xp, o.top + o.topSeviye + o.topUzunRalli + kariyer.ekTop); var tp = tb[tb.childCount - 1];
            tp.style.marginTop = Pt(12); tp.style.paddingTop = Pt(12); tp.style.borderTopWidth = Pt(1); tp.style.borderTopColor = CERCEVE;
            kt.Add(tb);
            if (!kazandi) KayipHedefKarti(kt);
            VideoMacDugmesi(kt);   // 2026-12-22: isteğe bağlı ödüllü video, ödülü ayrı satırda (Menu.Video.cs)
            OdulGorevSatiri(kt);   // 2026-12-19: bu maçla tamamlanan görev varsa tek satır (Game/MenuGorev.cs)
            OdulIstatSatiri(kt);   // 2026-12-20: maç istatistiği satırı, dokununca ayrı panel (Game/Menu.Istatistik.cs)
            // Seviye çubuğu: önceki doluluktan bugünkü doluluğa dolar (.8 sn; Hareketi azalt'ta doğrudan son hali).
            int var_, gerek; I.SeviyeIci(out var_, out gerek);
            var svs = Kutu(true); svs.style.justifyContent = Justify.SpaceBetween; svs.style.marginTop = Pt(12);
            bool atladi = o.seviyeSonra > o.seviyeOnce;
            svs.Add(Yazi(atladi ? Dil.F("Seviye atladın: Seviye {0}", o.seviyeSonra) : Dil.F("Seviye {0}", o.seviyeSonra), Y_GOVDE, atladi ? ALTIN_P : KREM, true));
            svs.Add(Yazi(Bin(var_) + " / " + Bin(gerek) + " XP", Y_YARDIM, SOLUK)); kt.Add(svs);
            odulHedef = gerek > 0 ? (float)var_ / gerek : 1f; odulBas = atladi ? 0f : Mathf.Max(0f, gerek > 0 ? (float)(var_ - o.xp) / gerek : 0f);
            odulT = Kamera.HareketAzalt ? 1f : 0f;
            var c = Cubuk(odulT >= 1f ? odulHedef : odulBas, 10, LIMON); c.style.marginTop = Pt(8); kt.Add(c); odulCubuk = c.ElementAt(0);
            // Seviye atlandıysa o seviyelerde açılanlar (2026-12-12): parça ve yetenek kapısı, adıyla. Oyuncu ne kazandığını görür.
            if (atladi)
            {
                var ac = Kutu(true); ac.style.flexWrap = Wrap.Wrap; ac.style.marginTop = Pt(8);
                for (int sv_ = o.seviyeOnce + 1; sv_ <= o.seviyeSonra; sv_++) AcilanlarEkle(ac, sv_, true);
                if (ac.childCount > 0) { var ab = Yazi("Yeni açılanlar", Y_YARDIM, SOLUK, true); ab.style.marginTop = Pt(12); kt.Add(ab); kt.Add(ac); }
            }
            // Birincil: BİR MAÇ DAHA (sıradaki maç doğrudan başlar; Birdie ile aynı). İkincil: ana menü (yükseltme, dükkan).
            if (!root.CanliMacta) {
            var dv = Birincil(root.ArkadasMaci ? "RÖVANŞ" : "BİR MAÇ DAHA", D_ANA, "simge_oyna", () => { if (root.ArkadasMaci) { if (YenidenIstendi != null) YenidenIstendi(); return; } if (root.KupaMaci) { root.KupaOyna(root.KupaNo); return; } if (DevamIstendi != null) DevamIstendi(); if (OynaIstendi != null) OynaIstendi(); }, Y_BASLIK2); 
            // 2026-12-26: ana düğme altta sabit, kaydırmadan hep görünür (çentikli telefonda yarısı ekranın altında kalıyordu).
            var dip = Kutu(); dip.style.flexShrink = 0; dip.style.paddingLeft = dip.style.paddingRight = Pt(kenar); dip.style.paddingTop = Pt(8); dip.style.paddingBottom = Mathf.Max(Pt(12), Hud.Guvenli.yMin);
            // 2026-12-31: Ana menü de altta sabit. Listenin sonundaydı, küçük telefonda ve uzun kartta kaydırmadan görünmüyordu. Telefonda
            // ve büyük yazıda yalnız ev simgesi kalır (adı ekran okuyucuda), tablette yazısıyla; ana düğme hep daha geniş.
            string an = root.ArkadasMaci ? "Arkadaşlar" : root.KupaMaci ? "Özel kupalar" : "Ana menü"; bool simge = kenar < 24f || buyuk;
            var alt = Kutu(true); var av = Ikincil(simge ? "" : an, D_ANA, "simge_ev", () => { if (DevamIstendi != null) DevamIstendi(); }, simge ? Y_BASLIK2 : Y_GOVDE);
            if (simge) { av.style.width = Pt(D_ANA); av.style.paddingLeft = av.style.paddingRight = 0f; Erisim.Ad(av, Dil.T(an)); }
            av.style.marginRight = Pt(12); av.style.alignSelf = Align.Stretch; dv.style.flexGrow = 1; dv.style.flexShrink = 1; dv.style.flexBasis = 0; dv.style.paddingLeft = dv.style.paddingRight = Pt(8);
            alt.Add(av); alt.Add(dv); dip.Add(alt); kok.Add(dip); }
            KlipDugmesi(kt);   // 2026-12-19: en iyi sayının klibi (Menu.Klip.cs)
            if (!root.CanliMacta) return;
            var am = Ikincil(root.ArkadasMaci ? "Arkadaşlar" : root.KupaMaci ? "Özel kupalar" : "Ana menü", D_ORTA, "simge_ev", () => { if (DevamIstendi != null) DevamIstendi(); }); am.style.marginTop = Pt(12); kt.Add(am);
        }
        const float TOP_SUT = 84f, XP_SUT = 60f;   // ödül tablosunun iki sayı sütunu
        // simge null: Toplam satırı (kalın, bir boy büyük, simgesiz).
        static void Kalem(VisualElement kt, string simge, string ad, int xp, int top)
        {
            bool tm = simge == null; float pt = tm ? Y_BASLIK3 : Y_GOVDE, bk = Mathf.Min(yaziK, 1.5f);
            var s = Kutu(true); s.style.marginTop = Pt(8); if (buyuk) { s.style.flexWrap = Wrap.Wrap; s.style.justifyContent = Justify.FlexEnd; }
            var sol = Kutu(true); sol.style.flexGrow = 1; sol.style.flexShrink = 1; if (buyuk) { sol.style.width = Length.Percent(100); sol.style.flexShrink = 0; } else sol.style.flexBasis = 0; s.Add(sol);
            if (!tm) { var sm = Simge(simge, 18, ALTIN_P); sm.style.marginRight = Pt(8); sol.Add(sm); }
            var l = tm ? Baslik(ad, pt, KREM) : Yazi(ad, Y_YARDIM, KREM); l.style.flexShrink = 1; l.style.flexGrow = 1; l.style.flexBasis = 0; sol.Add(l);
            var t = Kutu(true); t.style.width = Pt(TOP_SUT * bk); t.style.justifyContent = Justify.FlexEnd; t.style.flexShrink = 0;
            if (top > 0) { t.Add(TopSimge(tm ? 18 : 14)); var ty = tm ? Baslik("+" + top, pt, ALTIN_P) : Yazi("+" + top, pt, KREM, true); ty.style.whiteSpace = WhiteSpace.NoWrap; t.Add(ty); } else t.Add(Yazi("–", Y_GOVDE, SOLUK));
            s.Add(t);
            string xs = xp > 0 ? "+" + xp : "–"; var x = tm ? Baslik(xs, pt, KREM) : Yazi(xs, pt, xp > 0 ? KREM : SOLUK, xp > 0); x.style.width = Pt(XP_SUT * bk); x.style.unityTextAlign = TextAnchor.MiddleRight; x.style.whiteSpace = WhiteSpace.NoWrap; x.style.flexShrink = 0; s.Add(x);
            Erisim.Isle(s, ErisimRol.Metin).ek = xp > 0 ? "XP" : null; kt.Add(s);
        }
    }
}
