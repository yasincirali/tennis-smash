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
using TennisSmash.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace TennisSmash.Game
{
    public class Menu : MonoBehaviour
    {
        public enum Ekran { Kapali, Ana, Oyuncum, Ayarlar, Odul, Duraklat }
        public Ekran Durum { get; private set; }
        public bool Acik { get { return Durum != Ekran.Kapali; } }
        public System.Action OynaIstendi, DevamIstendi, SurdurIstendi, YenidenIstendi, CikIstendi;
        public bool Katman { get { return Durum == Ekran.Odul || Durum == Ekran.Duraklat; } }   // maçın üstüne açılan panel: kamera maçta kalır, sekme yok
        public string duraklatSkor = "";
        public string siradaki = "";   // "Duvar · Toprak kort" (GameRoot yazar)

        static readonly Color LAC = Kit.Hex("#14213D"), KOYU = Kit.Hex("#0f1930"), KART = Kit.Hex("#1a2747"), KART_SEC = Kit.Hex("#22315a"), TOPRAK = Kit.Hex("#E2703A"),
            SARI = Kit.Hex("#D7F23C"), BEJ = Kit.Hex("#F6F1E7"), SOLUK = Kit.Hex("#9aa5bd"), CUBUK = Kit.Hex("#27365f"), SEKME = Kit.Hex("#0b1326");
        static readonly string[] YET_AD = { "Servis", "Forehand", "Backhand", "Ayak hızı", "File oyunu" };

        public string rakip = "", zemin = "", ipucu = "";   // ana ekran maç kartı (GameRoot yazar)
        GameRoot root; UIDocument doc; VisualElement kok; bool kuruldu;
        bool yetenekSekme; int kategori, secili = -1; MacOdul odul; string odulSkor = "";
        Rect sonGuvenli; int sonW, sonH;
        readonly int[] onizle = new int[Kayit.KATEGORI_N];

        public static Menu Build(Transform parent, GameRoot root)
        {
            var g = new GameObject("menu"); g.SetActive(false); g.transform.SetParent(parent, false);
            var m = g.AddComponent<Menu>(); m.root = root; m.doc = g.AddComponent<UIDocument>(); m.doc.panelSettings = Hud.Panel(); m.doc.sortingOrder = 10;
            g.SetActive(true); return m;
        }

        static float Pt(float v) { return Hud.Pt(v); }

        // ---------- yapı taşları ----------
        // Yazı tipi: kalınlık ayrı dosyadan gelir (sahte kalın yok), bu yüzden stil hep Normal. Dosya yoksa sistem yazısına düşer.
        static Font fNormal, fKalin, fBaslik; static bool fYuklendi;
        static void FontYukle()
        {
            if (fYuklendi) return; fYuklendi = true;
            fNormal = Resources.Load<Font>("fonts/Barlow-Medium"); fKalin = Resources.Load<Font>("fonts/Barlow-Bold"); fBaslik = Resources.Load<Font>("fonts/BarlowSemiCondensed-Bold");
            if (fNormal == null || fKalin == null || fBaslik == null) Debug.LogWarning("Tennis Smash: menü yazı tipi eksik, sistem yazısı kullanılıyor");
        }
        static Label Yazi(string s, float pt, Color c, bool kalin = false)
        {
            FontYukle();
            var l = new Label(s); l.pickingMode = PickingMode.Ignore; l.style.color = c; l.style.fontSize = Pt(pt);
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
        static readonly System.Collections.Generic.Dictionary<string, Texture2D> doku = new System.Collections.Generic.Dictionary<string, Texture2D>();
        static Texture2D Doku(string ad) { Texture2D t; if (!doku.TryGetValue(ad, out t)) { t = Resources.Load<Texture2D>("ui/" + ad); doku[ad] = t; } return t; }
        // Simge: beyaz çizim, renk kodda verilir. Dosya yoksa boş kutu döner (yerleşim bozulmaz; anlamı yanındaki yazı taşır).
        static VisualElement Simge(string ad, float boy, Color c)
        {
            var e = Kutu(); e.style.width = e.style.height = Pt(boy); e.style.flexShrink = 0; var t = Doku(ad);
            if (t != null) { e.style.backgroundImage = new StyleBackground(t); e.style.unityBackgroundImageTintColor = c; }
            return e;
        }
        // Cam yüzey: yarı saydam koyu zemin, üst kenarda ışık çizgisi, diğer kenarlarda çok ince açık çerçeve.
        static void Cam(VisualElement e, float alfa)
        {
            e.style.backgroundColor = new Color(KOYU.r, KOYU.g, KOYU.b, alfa); Cerceve(e, 1, new Color(1, 1, 1, .1f)); e.style.borderTopColor = new Color(1, 1, 1, .26f);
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
        // Top parası simgesi: sarı daire (yazıyla birlikte kullanılır; tek başına anlam taşımaz).
        static VisualElement TopSimge(float cap)
        { var e = Kutu(); e.style.width = e.style.height = Pt(cap); Kose(e, cap * .5f); e.style.backgroundColor = SARI; e.style.marginRight = Pt(5); e.style.flexShrink = 0; return e; }

        // Düğme: VisualElement + ClickEvent (Birdie UiOge ile aynı neden: varsayılan Button teması karışmasın). Basılıyken %97
        // ölçek (Hareketi azalt'ta yok). Pasif düğme dokunmaya kapalıdır ve nedeni yazısında söyler.
        public static System.Action TikSes;   // dokunuş sesi + hafif titreşim (GameRoot bağlar)
        static VisualElement Dugme(float yuk, Color zemin, System.Action tik)
        {
            var d = new VisualElement(); d.style.height = Pt(yuk); d.style.minHeight = Pt(yuk); d.style.backgroundColor = zemin; Kose(d, yuk >= 52 ? 16 : 12);
            d.style.flexDirection = FlexDirection.Row; d.style.alignItems = Align.Center; d.style.justifyContent = Justify.Center; Dolgu(d, 0, 14);
            if (tik == null) { d.pickingMode = PickingMode.Ignore; return d; }
            d.pickingMode = PickingMode.Position;
            d.RegisterCallback<PointerDownEvent>(e => { if (!Kamera.HareketAzalt) d.style.scale = new Scale(new Vector3(.97f, .97f, 1f)); d.style.opacity = .88f; });
            d.RegisterCallback<PointerUpEvent>(e => { d.style.scale = new Scale(Vector3.one); d.style.opacity = 1f; });
            d.RegisterCallback<PointerLeaveEvent>(e => { d.style.scale = new Scale(Vector3.one); d.style.opacity = 1f; });
            d.RegisterCallback<ClickEvent>(e => { e.StopPropagation(); if (TikSes != null) TikSes(); tik(); });
            return d;
        }
        static VisualElement YaziDugme(string s, float yuk, Color zemin, Color yazi, System.Action tik, float pt = 16)
        { var d = Dugme(yuk, zemin, tik); var l = Yazi(s, pt, yazi, true); l.style.unityTextAlign = TextAnchor.MiddleCenter; l.style.whiteSpace = WhiteSpace.NoWrap; d.style.flexShrink = 0; d.Add(l); return d; }

        static VisualElement Cubuk(float oran, float yuk, Color dolu)
        {
            var iz = Kutu(); iz.style.height = Pt(yuk); iz.style.backgroundColor = CUBUK; Kose(iz, yuk * .5f); iz.style.overflow = Overflow.Hidden;
            var d = Kutu(); d.style.height = Pt(yuk); d.style.width = Length.Percent(Mathf.Clamp01(oran) * 100f); d.style.backgroundColor = dolu; Kose(d, yuk * .5f); iz.Add(d); return iz;
        }

        // ---------- aç / kapat ----------
        public void Ac(Ekran e)
        {
            if (e == Ekran.Kapali) { Kapat(); return; }
            bool ilk = !Acik; Durum = e; secili = -1; OnizleSifirla();
            if (ilk) { kamGecis = Kamera.HareketAzalt ? 1f : 0f; }
            belir = Kamera.HareketAzalt ? 1f : 0f;
            Kur(); root.Giydir(Kayit.giyili);
        }
        public void Kapat() { Durum = Ekran.Kapali; secili = -1; OnizleSifirla(); root.Giydir(Kayit.giyili); if (kok != null) kok.style.display = DisplayStyle.None; }
        public void OdulGoster(MacOdul o, string skor) { odul = o; odulSkor = skor; Ac(Ekran.Odul); }
        // Ekran turu: belirli bir alt durumu doğrudan aç.
        public void TurAc(bool yetenek, int kat, int sec) { yetenekSekme = yetenek; kategori = kat; Durum = Ekran.Oyuncum; OnizleSifirla(); secili = sec; if (sec >= 0) onizle[(int)Kayit.P[sec].kat] = sec; Kur(); root.Giydir(onizle); }

        void OnizleSifirla() { for (int k = 0; k < onizle.Length; k++) onizle[k] = Kayit.giyili[k]; }

        void Update()
        {
            if (!kuruldu) { if (doc != null && doc.rootVisualElement != null && Acik) Kur(); return; }
            if (!Acik) return;
            // Ekran geçişi: gövde .16 sn'de belirir ve 10 pt yukarı oturur (yalnız geçiş sürerken stil yazılır).
            if (belir < 1f && govde != null)
            {
                belir = Mathf.Min(1f, belir + Time.unscaledDeltaTime / .16f); float u = 1f - (1f - belir) * (1f - belir);
                govde.style.opacity = u; govde.style.translate = new Translate(0f, Pt(10) * (1f - u));
            }
            var s = Screen.safeArea;
            if (s != sonGuvenli || Screen.width != sonW || Screen.height != sonH) { Kur(); }   // döndürme / boyut: baştan kur (Pt değişir)
        }

        // Menü kamerası: oyuncumun önünde, hafif yandan. Oyuncum ekranında bakış noktası aşağı iner ki oyuncu ekranın üst
        // yarısında (panelin üstünde) kalsın. Ödül panelinde kamera maçta kaldığı yerde durur.
        float kamGecis; Vector3 kamP; Quaternion kamR;
        float belir = 1f; VisualElement govde;
        const float KAM_BOY = 2.3f;
        void LateUpdate()
        {
            if (!Acik || Katman || root == null || root.Cam == null) return;
            // Kadraj (ekran turu r16: sabit 4,7 m uzaklıkta oyuncunun başı ekran dışında kalıyor, yalnız bacaklar görünüyordu).
            // Uzaklık ölçüden hesaplanır: oyuncu (raketle KAM_BOY m) ekran yüksekliğinin f kadarını kaplar ve ortası ekranın
            // üstünden c oranında durur. Oyuncum'da alt panel ekranın ~%62'sini kapladığı için oyuncu üst %8–%36'ya sığar.
            var a = root.Mac.me; Vector3 p = Kit.W(a.gx, a.gy, 0f); bool dar = Durum != Ekran.Ana;
            float fov = dar ? 50f : 40f, f = dar ? .27f : .52f, c = dar ? .22f : .40f, tanY = Mathf.Tan(fov * .5f * Mathf.Deg2Rad);
            float uz = KAM_BOY / f / (2f * tanY); Vector3 orta = p + new Vector3(0f, KAM_BOY * .5f, 0f);
            Vector3 hedef = p + new Vector3(.12f * uz, 1.5f, uz);
            Quaternion bakis = Quaternion.LookRotation(orta - hedef) * Quaternion.Euler(Mathf.Atan((.5f - c) * 2f * tanY) * Mathf.Rad2Deg, 0f, 0f);
            var t = root.Cam.transform;
            if (kamGecis <= 0f) { kamP = t.position; kamR = t.rotation; }
            kamGecis = Mathf.Min(1f, kamGecis + Time.unscaledDeltaTime / .35f); float u = 1f - (1f - kamGecis) * (1f - kamGecis);
            if (kamGecis >= 1f) { kamP = hedef; kamR = bakis; t.position = hedef; t.rotation = bakis; }
            else { t.position = Vector3.Lerp(kamP, hedef, u); t.rotation = Quaternion.Slerp(kamR, bakis, u); }
            root.Cam.fieldOfView = fov;
        }

        // ---------- kurulum ----------
        void Kur()
        {
            if (doc == null || doc.rootVisualElement == null) return;
            var r = doc.rootVisualElement; r.pickingMode = PickingMode.Ignore; r.Clear();
            r.style.position = Position.Absolute; r.style.left = 0f; r.style.top = 0f; r.style.right = 0f; r.style.bottom = 0f;
            var s = Screen.safeArea; sonGuvenli = s; sonW = Screen.width; sonH = Screen.height;
            // Dış katman dokunuşu yutar (maça gitmesin); güvenli alan dolgusu içeride.
            kok = new VisualElement(); kok.pickingMode = PickingMode.Position; kok.style.position = Position.Absolute;
            kok.style.left = 0f; kok.style.top = 0f; kok.style.right = 0f; kok.style.bottom = 0f;
            kok.style.paddingLeft = s.xMin; kok.style.paddingRight = Screen.width - s.xMax; kok.style.paddingTop = Screen.height - s.yMax;
            r.Add(kok); kuruldu = true; govde = null;
            if (Durum == Ekran.Odul) { OdulKur(); GovdeBasla(); return; }
            if (Durum == Ekran.Duraklat) { DuraklatKur(); GovdeBasla(); return; }
            kok.Add(UstBar());
            if (Durum == Ekran.Ana) AnaKur(); else if (Durum == Ekran.Oyuncum) OyuncumKur(); else AyarlarKur();
            kok.Add(SekmeCubugu(s.yMin)); GovdeBasla();
        }
        void GovdeBasla() { if (govde != null && belir < 1f) { govde.style.opacity = 0f; govde.style.translate = new Translate(0f, Pt(10)); } }

        VisualElement Hap()
        { var h = Kutu(true); Cam(h, .78f); Kose(h, 18); Dolgu(h, 6, 12); h.style.minHeight = Pt(36); return h; }

        VisualElement UstBar()
        {
            var I = Kayit.I; var ust = Kutu(true); ust.style.justifyContent = Justify.SpaceBetween; ust.style.marginLeft = ust.style.marginRight = Pt(16); ust.style.marginTop = Pt(10);
            var sv = Hap(); sv.Add(Yazi("Seviye " + I.Seviye, 15, BEJ, true));
            int var_, gerek; I.SeviyeIci(out var_, out gerek);
            var c = Cubuk(gerek > 0 ? (float)var_ / gerek : 1f, 6, SARI); c.style.width = Pt(64); c.style.marginLeft = Pt(8); sv.Add(c);
            var tp = Hap(); tp.Add(TopSimge(14)); tp.Add(Yazi(Bin(I.top), 15, BEJ, true));
            ust.Add(sv); ust.Add(tp); return ust;
        }
        static string Bin(int n) { return n >= 1000 ? (n / 1000) + "." + (n % 1000).ToString("000") : n.ToString(); }

        VisualElement SekmeCubugu(float altBosluk)
        {
            var cb = Kutu(true); cb.style.backgroundColor = SEKME; cb.style.paddingBottom = altBosluk; cb.style.borderTopWidth = Pt(1); cb.style.borderTopColor = new Color(1, 1, 1, .1f);
            string[] ad = { "Oyna", "Oyuncum", "Ayarlar" }, sm = { "simge_oyna", "simge_oyuncum", "simge_ayarlar" }; Ekran[] ek = { Ekran.Ana, Ekran.Oyuncum, Ekran.Ayarlar };
            for (int i = 0; i < 3; i++)
            {
                Ekran hedef = ek[i]; bool sec = Durum == hedef;
                var d = new VisualElement(); d.pickingMode = PickingMode.Position; d.style.flexGrow = 1; d.style.flexBasis = 0; d.style.height = Pt(60); d.style.alignItems = Align.Center; d.style.justifyContent = Justify.FlexStart;
                // Seçili sekme: üstte sarı çizgi + sarı simge + kalın yazı (yalnız renk değil: çizgi ve kalınlık da değişir).
                var cz = Kutu(); cz.style.height = Pt(3); cz.style.width = Pt(32); Kose(cz, 2); cz.style.backgroundColor = sec ? SARI : new Color(0, 0, 0, 0); cz.style.marginBottom = Pt(5); d.Add(cz);
                d.Add(Simge(sm[i], 24, sec ? SARI : SOLUK));
                var yz = Yazi(ad[i], 12, sec ? SARI : SOLUK, sec); yz.style.marginTop = Pt(2); d.Add(yz);
                d.RegisterCallback<ClickEvent>(e => { e.StopPropagation(); if (Durum != hedef) { if (TikSes != null) TikSes(); Ac(hedef); } });
                cb.Add(d);
            }
            return cb;
        }

        // ---------- ana ekran ----------
        void AnaKur()
        {
            var bos = Kutu(); bos.style.flexGrow = 1; kok.Add(bos);
            // Maç kartı (cam): kimle, hangi kortta, rakibin tarzı ve bu maçtan ne kazanılır. Tek birincil eylem: Oyna.
            var I = Kayit.I; var alt = Kutu(); Cam(alt, .84f); Kose(alt, 22); Dolgu(alt, 16, 16); alt.style.marginLeft = alt.style.marginRight = Pt(12); alt.style.marginBottom = Pt(12);
            var ust = Kutu(true); ust.style.justifyContent = Justify.SpaceBetween;
            ust.Add(Yazi("Sıradaki maç", 13, SOLUK, true));
            if (zemin.Length > 0) { var zh = Yazi(zemin + " kort", 13, BEJ, true); zh.style.backgroundColor = new Color(1, 1, 1, .1f); Kose(zh, 10); Dolgu(zh, 3, 9); zh.style.whiteSpace = WhiteSpace.NoWrap; ust.Add(zh); }
            alt.Add(ust);
            var b = Baslik(rakip.Length > 0 ? rakip : siradaki, 30, BEJ); b.style.marginTop = Pt(4); alt.Add(b);
            if (ipucu.Length > 0) { var ip = Yazi(ipucu, 14, SOLUK); ip.style.marginTop = Pt(2); alt.Add(ip); }
            // Kazanç satırı: galibiyet ödülü ve varsa günün ilk galibiyeti (rakam Core'dan; uydurma sayı yok).
            var kz = Kutu(true); kz.style.marginTop = Pt(12); kz.style.flexWrap = Wrap.Wrap;
            kz.Add(Rozet("Galibiyet", "+" + (Ilerleme.TOP_OYNA + Ilerleme.TOP_KAZAN), false));
            if (I.sonGun != Kayit.Gun()) kz.Add(Rozet("Günün ilk galibiyeti", "+" + Ilerleme.TOP_GUN, true));
            alt.Add(kz);
            var oy = Dugme(56, TOPRAK, () => { if (OynaIstendi != null) OynaIstendi(); }); oy.style.marginTop = Pt(14);
            var os = Simge("simge_oyna", 22, LAC); os.style.marginRight = Pt(8); oy.Add(os);
            var ol = Baslik("Oyna", 22, LAC); ol.style.whiteSpace = WhiteSpace.NoWrap; oy.Add(ol); alt.Add(oy);
            kok.Add(alt); govde = alt;
        }
        // Küçük ödül rozeti: ad + top simgesi + miktar. Vurgulu olan sarı çerçevelidir (ve adı farklıdır; yalnız renk değil).
        static VisualElement Rozet(string ad, string miktar, bool vurgu)
        {
            var r = Kutu(true); r.style.backgroundColor = new Color(1, 1, 1, .07f); Kose(r, 10); Dolgu(r, 5, 9); r.style.marginRight = Pt(6); r.style.marginBottom = Pt(4);
            if (vurgu) Cerceve(r, 1, new Color(SARI.r, SARI.g, SARI.b, .6f));
            var a = Yazi(ad, 13, BEJ); a.style.whiteSpace = WhiteSpace.NoWrap; a.style.marginRight = Pt(7); r.Add(a); r.Add(TopSimge(11));
            var m = Yazi(miktar, 13, SARI, true); m.style.whiteSpace = WhiteSpace.NoWrap; r.Add(m); return r;
        }

        // ---------- oyuncum ----------
        void OyuncumKur()
        {
            // Sahne boşluğu: oyuncu burada görünür. Üstünde set adı / önizleme etiketi.
            var sahne = Kutu(); sahne.style.flexGrow = 1; sahne.style.minHeight = Pt(150); Dolgu(sahne, 8, 16);
            if (!yetenekSekme)
            {
                bool oniz = secili >= 0 && Kayit.giyili[(int)Kayit.P[secili].kat] != secili;
                int f = onizle[(int)Kategori.Forma];
                sahne.Add(Baslik(Kayit.P[f].ad + " forma", 20, BEJ));
                sahne.Add(Yazi(oniz ? (Kayit.Acik(secili) ? "Deniyorsun, henüz giymedin" : "Önizleme, henüz senin değil") : "Üzerindeki takım", 13, BEJ));
                if (oniz) { var et = Yazi("Önizleme", 13, LAC, true); et.style.backgroundColor = BEJ; Kose(et, 8); Dolgu(et, 4, 9); et.style.position = Position.Absolute; et.style.right = Pt(16); et.style.top = Pt(8); sahne.Add(et); }
            }
            kok.Add(sahne);

            var gv = Kutu(); gv.style.backgroundColor = new Color(KOYU.r, KOYU.g, KOYU.b, .96f); gv.style.borderTopLeftRadius = gv.style.borderTopRightRadius = Pt(22); gv.style.paddingTop = Pt(12); gv.style.paddingLeft = gv.style.paddingRight = Pt(14);
            gv.style.borderTopWidth = Pt(1); gv.style.borderTopColor = new Color(1, 1, 1, .22f);
            gv.style.height = Length.Percent(yetenekSekme ? 58f : 56f); govde = gv;
            // Bölümlü denetim
            var seg = Kutu(true); seg.style.backgroundColor = KART; Kose(seg, 13); Dolgu(seg, 3, 3);
            for (int i = 0; i < 2; i++)
            {
                bool yet = i == 1, sec = yet == yetenekSekme;
                var d = YaziDugme(yet ? "Yetenek" : "Görünüm", 44, sec ? BEJ : new Color(0, 0, 0, 0), sec ? LAC : SOLUK, () => { if (yetenekSekme != yet) { yetenekSekme = yet; secili = -1; OnizleSifirla(); root.Giydir(Kayit.giyili); Kur(); } }, 15);
                d.style.flexGrow = 1; d.style.flexBasis = 0; Kose(d, 10); seg.Add(d);
            }
            gv.Add(seg);
            if (yetenekSekme) YetenekKur(gv); else GorunumKur(gv);
            kok.Add(gv);
        }

        void GorunumKur(VisualElement gv)
        {
            // Kategori şeridi: dört eşit sekme, seçili olan kalın + alt çizgi.
            var ray = Kutu(true); ray.style.marginTop = Pt(6);
            for (int k = 0; k < Kayit.KATEGORI_N; k++)
            {
                int kk = k; bool sec = k == kategori;
                var d = new VisualElement(); d.pickingMode = PickingMode.Position; d.style.flexGrow = 1; d.style.flexBasis = 0; d.style.height = Pt(44); d.style.alignItems = Align.Center; d.style.justifyContent = Justify.Center;
                d.Add(Yazi(Kayit.KAT_AD[k], 14, sec ? BEJ : SOLUK, sec));
                var cz = Kutu(); cz.style.height = Pt(3); cz.style.width = Pt(26); Kose(cz, 2); cz.style.marginTop = Pt(4); cz.style.backgroundColor = sec ? SARI : new Color(0, 0, 0, 0); d.Add(cz);
                d.RegisterCallback<ClickEvent>(e => { e.StopPropagation(); if (kategori != kk) { kategori = kk; secili = -1; OnizleSifirla(); root.Giydir(Kayit.giyili); Kur(); } });
                ray.Add(d);
            }
            gv.Add(ray);

            var sv = new ScrollView(ScrollViewMode.Vertical); sv.style.flexGrow = 1; sv.horizontalScrollerVisibility = ScrollerVisibility.Hidden; sv.verticalScrollerVisibility = ScrollerVisibility.Hidden;
            var iz = Kutu(); iz.style.flexDirection = FlexDirection.Row; iz.style.flexWrap = Wrap.Wrap; iz.style.marginLeft = iz.style.marginRight = Pt(-4);
            for (int i = 0; i < Kayit.P.Length; i++) if ((int)Kayit.P[i].kat == kategori) iz.Add(ParcaKart(i));
            sv.Add(iz); gv.Add(sv);
            gv.Add(EylemCubugu());
        }

        VisualElement ParcaKart(int i)
        {
            var p = Kayit.P[i]; bool giyili = Kayit.giyili[(int)p.kat] == i, acik = Kayit.Acik(i), kilit = Kayit.Kilitli(i), bak = secili == i && !giyili;
            var dis = Kutu(); dis.style.width = Length.Percent(33.333f); Dolgu(dis, 4, 4);
            var k = new VisualElement(); k.pickingMode = PickingMode.Position; k.style.backgroundColor = giyili ? KART_SEC : KART; Kose(k, 14); Dolgu(k, 8, 8); k.style.minHeight = Pt(104);
            Cerceve(k, 2, giyili ? SARI : bak ? BEJ : new Color(0, 0, 0, 0));
            // Renk örneği: parçanın gerçek rengi (kilitliyse soluk). Koyu renkler zeminde kaybolmasın diye ince açık çerçeve.
            // 2026-12-11: önce parçanın oyuncu üstündeki gerçek görüntüsü (esya_<i>.png, gün batımı zeminli kare); dosya yoksa renk.
            var c = Kit.Hex(p.renk); var gr = Doku("esya_" + i);
            var or = Kutu(); or.style.height = Pt(gr != null ? 72 : 40); Kose(or, 10); or.style.overflow = Overflow.Hidden; Cerceve(or, 1, new Color(1, 1, 1, .16f));
            if (gr != null) { or.style.backgroundImage = new StyleBackground(gr); or.style.unityBackgroundScaleMode = ScaleMode.ScaleAndCrop; if (kilit) or.style.unityBackgroundImageTintColor = new Color(.42f, .45f, .55f, 1f); }
            else or.style.backgroundColor = kilit ? Color.Lerp(c, KART, .65f) : c;
            // Durum rozeti (sağ üst): kilit ya da giyili onayı. Aynı bilgi altta yazıyla da durur.
            if (kilit || giyili)
            {
                var rz = Kutu(); rz.style.position = Position.Absolute; rz.style.right = Pt(4); rz.style.top = Pt(4); rz.style.width = rz.style.height = Pt(22); Kose(rz, 11);
                rz.style.backgroundColor = giyili ? SARI : new Color(KOYU.r, KOYU.g, KOYU.b, .85f); rz.style.alignItems = Align.Center; rz.style.justifyContent = Justify.Center;
                rz.Add(Simge(giyili ? "simge_onay" : "simge_kilit", 14, giyili ? LAC : BEJ)); or.Add(rz);
            }
            k.Add(or);
            var ad = Yazi(p.ad, 14, kilit ? SOLUK : BEJ, true); ad.style.marginTop = Pt(6); k.Add(ad);
            var dr = Kutu(true); dr.style.marginTop = Pt(2); dr.style.flexWrap = Wrap.Wrap;
            if (giyili) dr.Add(Yazi("Giyili", 12, SARI, true));
            else if (acik) dr.Add(Yazi("Sende var", 12, SOLUK));
            else if (p.seviye > 0) { var kl = Yazi("Kilitli · Sv " + p.seviye, 12, SOLUK); kl.style.whiteSpace = WhiteSpace.NoWrap; dr.Add(kl); }
            else { dr.Add(TopSimge(10)); dr.Add(Yazi(Bin(p.fiyat), 12, BEJ, true)); }
            k.Add(dr);
            k.RegisterCallback<ClickEvent>(e => { e.StopPropagation(); if (TikSes != null && secili != i) TikSes(); secili = i; OnizleSifirla(); onizle[(int)p.kat] = i; root.Giydir(onizle); Kur(); });
            dis.Add(k); return dis;
        }

        // Alt eylem çubuğu: solda ne seçili ve ne olacağı, sağda tek düğme (ya da neden yapılamadığı).
        VisualElement EylemCubugu()
        {
            int i = secili >= 0 ? secili : Kayit.giyili[kategori]; var p = Kayit.P[i]; var I = Kayit.I;
            bool giyili = Kayit.giyili[(int)p.kat] == i, acik = Kayit.Acik(i), kilit = Kayit.Kilitli(i);
            var cb = Kutu(true); cb.style.paddingTop = Pt(8); cb.style.paddingBottom = Pt(10);
            var bil = Kutu(); bil.style.flexGrow = 1; bil.style.flexShrink = 1; bil.style.flexBasis = 0; bil.style.marginRight = Pt(10);
            bil.Add(Yazi(p.ad + " " + Kayit.KAT_AD[(int)p.kat].ToLowerInvariant(), 15, BEJ, true));
            string alt; VisualElement dg;
            if (giyili) { alt = "Şu an üzerinde"; dg = YaziDugme("Giyili", 48, KART, SOLUK, null); }
            else if (acik) { alt = "Senin, giymek için dokun"; dg = YaziDugme("Giy", 48, SARI, LAC, () => { Kayit.Giy(i); secili = -1; OnizleSifirla(); root.Giydir(Kayit.giyili); Kur(); }); }
            else if (kilit) { alt = "Seviye " + p.seviye + " olunca açılır, satılmaz"; dg = YaziDugme("Seviye " + p.seviye, 48, KART, SOLUK, null); }
            else if (I.top < p.fiyat) { alt = "Maç oynayarak top kazan"; dg = YaziDugme((p.fiyat - I.top) + " top eksik", 48, KART, SOLUK, null, 14); }
            else
            {
                alt = "Alınca " + Bin(I.top - p.fiyat) + " topun kalır";
                dg = Dugme(48, TOPRAK, () => { if (Kayit.SatinAl(i)) { Kayit.Giy(i); secili = -1; OnizleSifirla(); root.Giydir(Kayit.giyili); root.His_Satin(); Kur(); } });
                dg.Add(TopSimge(14)); var l = Yazi(Bin(p.fiyat) + " · Satın al", 15, LAC, true); l.style.whiteSpace = WhiteSpace.NoWrap; dg.style.flexShrink = 0; dg.Add(l);
            }
            bil.Add(Yazi(alt, 13, SOLUK)); cb.Add(bil); dg.style.minWidth = Pt(124); dg.style.flexShrink = 0; cb.Add(dg);
            return cb;
        }

        void YetenekKur(VisualElement gv)
        {
            var I = Kayit.I;
            var not = Yazi("Yetenekler yalnız maç oynayarak gelişir. Top ve seviye gerekir.", 13, SOLUK); not.style.marginTop = Pt(8); not.style.marginBottom = Pt(2); gv.Add(not);
            var sv = new ScrollView(ScrollViewMode.Vertical); sv.style.flexGrow = 1; sv.horizontalScrollerVisibility = ScrollerVisibility.Hidden; sv.verticalScrollerVisibility = ScrollerVisibility.Hidden;
            for (int y = 0; y < Ilerleme.YETENEK_N; y++)
            {
                var yy = (Yetenek)y; int k = I.kademe[y]; var du = I.YukseltDurum(yy);
                var sat = Kutu(true); sat.style.paddingTop = sat.style.paddingBottom = Pt(8); if (y > 0) { sat.style.borderTopWidth = Pt(1); sat.style.borderTopColor = new Color(1, 1, 1, .08f); }
                var orta = Kutu(); orta.style.flexGrow = 1; orta.style.flexShrink = 1; orta.style.flexBasis = 0; orta.style.marginRight = Pt(10);
                var bas = Kutu(true); bas.style.justifyContent = Justify.SpaceBetween;
                bas.Add(Yazi(YET_AD[y], 15, BEJ, true)); bas.Add(Yazi(k + " / " + Ilerleme.KADEME_MAX, 13, SOLUK)); orta.Add(bas);
                var pp = Kutu(true); pp.style.marginTop = Pt(5); pp.style.marginBottom = Pt(4);
                for (int j = 1; j <= Ilerleme.KADEME_MAX; j++)
                { var kt = Kutu(); kt.style.flexGrow = 1; kt.style.flexBasis = 0; kt.style.height = Pt(7); Kose(kt, 3); kt.style.marginRight = j < Ilerleme.KADEME_MAX ? Pt(3) : 0; kt.style.backgroundColor = j <= k ? SARI : j == k + 1 && du == Ilerleme.Durum.Alinabilir ? TOPRAK : CUBUK; pp.Add(kt); }
                orta.Add(pp);
                orta.Add(Yazi(Etki(yy, k), 13, SOLUK));
                sat.Add(orta);
                VisualElement dg;
                if (du == Ilerleme.Durum.Tam) { dg = YaziDugme("Tam", 44, new Color(0, 0, 0, 0), SARI, null, 14); Cerceve(dg, 1.5f, new Color(SARI.r, SARI.g, SARI.b, .5f)); }
                else if (du == Ilerleme.Durum.SeviyeYetmez) dg = YaziDugme("Seviye " + Ilerleme.Kapi(k), 44, KART, SOLUK, null, 13);
                else if (du == Ilerleme.Durum.TopYetmez) { dg = Dugme(44, KART, null); dg.Add(TopSimge(11)); dg.Add(Yazi(Ilerleme.Bedel(k).ToString(), 14, SOLUK, true)); }
                else { dg = Dugme(44, new Color(BEJ.r, BEJ.g, BEJ.b, .1f), () => { if (Kayit.I.Yukselt(yy)) { Kayit.Kaydet(); root.His_Satin(); Kur(); } }); Cerceve(dg, 1.5f, new Color(BEJ.r, BEJ.g, BEJ.b, .45f)); dg.Add(TopSimge(11)); dg.Add(Yazi(Ilerleme.Bedel(k).ToString(), 14, BEJ, true)); }
                dg.style.minWidth = Pt(84); dg.style.flexShrink = 0; sat.Add(dg);
                sv.Add(sat);
            }
            gv.Add(sv);
        }
        // Etki cümlesi: şimdiki değer ve bir sonraki kademe (oyuncu ne alacağını yazıyla görür).
        static string Etki(Yetenek y, int k)
        {
            int a = Ilerleme.EtkiYuzde(y, k), b = Ilerleme.EtkiYuzde(y, k + 1); bool son = k >= Ilerleme.KADEME_MAX;
            string ne = y == Yetenek.Servis ? "Servis hızı ve isabeti" : y == Yetenek.Forehand ? "Forehand isabeti" : y == Yetenek.Backhand ? "Backhand isabeti" : y == Yetenek.Ayak ? "Topa yetişme hızı" : "Vole ve smaç isabeti";
            return son ? ne + " +%" + a : a == 0 ? ne + ": ilk yükseltmede +%" + b : ne + " +%" + a + ", sonra +%" + b;
        }

        // ---------- ayarlar ----------
        void AyarlarKur()
        {
            var bos = Kutu(); bos.style.flexGrow = 1; kok.Add(bos);
            var gv = Kutu(); Cam(gv, .9f); Kose(gv, 22); Dolgu(gv, 16, 16); gv.style.marginLeft = gv.style.marginRight = Pt(12); gv.style.marginBottom = Pt(12); govde = gv;
            gv.Add(Baslik("Ayarlar", 24, BEJ));
            bool az = Kamera.HareketAzalt;
            var sat = Kutu(true); sat.style.marginTop = Pt(12);
            var bil = Kutu(); bil.style.flexGrow = 1; bil.style.flexShrink = 1; bil.style.flexBasis = 0; bil.style.marginRight = Pt(10);
            bil.Add(Yazi("Hareketi azalt", 16, BEJ, true)); bil.Add(Yazi("Kamera sarsıntısı, ağır çekim ve donma kapanır. Ses ve titreşim kalır.", 13, SOLUK));
            sat.Add(bil);
            var dg = YaziDugme(az ? "Açık" : "Kapalı", 48, az ? SARI : KART, az ? LAC : BEJ, () => { Kamera.HareketAzaltAyarla(!Kamera.HareketAzalt); Kur(); }); dg.style.minWidth = Pt(96); dg.style.flexShrink = 0; sat.Add(dg);
            gv.Add(sat);
            var I = Kayit.I; var ist = Yazi(I.mac + " maç, " + I.galibiyet + " galibiyet", 14, SOLUK); ist.style.marginTop = Pt(16); gv.Add(ist);
            kok.Add(gv);
        }

        // ---------- duraklat (2026-12-12, yasin: "durdurma ekranı yok, maçtan çıkamıyoruz") ----------
        // Tek birincil eylem Devam et. Maçtan çıkış ikincil ve sonucu yazıyla söylenir (ödül yok); yıkıcı bir işlem olmadığı
        // (kayıt silinmez) için ayrı onay sorulmaz, yanlış basış yalnız o maçı kaybettirir. Hareketi azalt buradan da değişir.
        void DuraklatKur()
        {
            kok.style.backgroundColor = new Color(KOYU.r, KOYU.g, KOYU.b, .72f); kok.style.justifyContent = Justify.Center;
            var kt = Kutu(); Cam(kt, .97f); Kose(kt, 22); Dolgu(kt, 20, 18); kt.style.marginLeft = kt.style.marginRight = Pt(16); govde = kt;
            var b = Baslik("Duraklatıldı", 30, BEJ); b.style.unityTextAlign = TextAnchor.MiddleCenter; kt.Add(b);
            var sk = Yazi(duraklatSkor, 16, SOLUK); sk.style.unityTextAlign = TextAnchor.MiddleCenter; sk.style.marginBottom = Pt(14); sk.style.whiteSpace = WhiteSpace.Normal; kt.Add(sk);
            kt.Add(YaziDugme("Devam et", 56, TOPRAK, LAC, () => { if (SurdurIstendi != null) SurdurIstendi(); }, 19));
            var yn = YaziDugme("Maçı yeniden başlat", 48, KART, BEJ, () => { if (YenidenIstendi != null) YenidenIstendi(); }); yn.style.marginTop = Pt(10); kt.Add(yn);
            var ck = YaziDugme("Maçtan çık", 48, KART, BEJ, () => { if (CikIstendi != null) CikIstendi(); }); ck.style.marginTop = Pt(10); kt.Add(ck);
            var not = Yazi("Çıkarsan ya da yeniden başlatırsan bu maçtan ödül almazsın.", 13, SOLUK); not.style.marginTop = Pt(8); not.style.whiteSpace = WhiteSpace.Normal; not.style.unityTextAlign = TextAnchor.MiddleCenter; kt.Add(not);
            bool az = Kamera.HareketAzalt; var sat = Kutu(true); sat.style.marginTop = Pt(16); sat.style.alignItems = Align.Center;
            var yz = Yazi("Hareketi azalt", 16, BEJ, true); yz.style.flexGrow = 1; sat.Add(yz);
            var dg = YaziDugme(az ? "Açık" : "Kapalı", 44, az ? SARI : KART, az ? LAC : BEJ, () => { Kamera.HareketAzaltAyarla(!Kamera.HareketAzalt); Kur(); }); dg.style.minWidth = Pt(96); sat.Add(dg);
            kt.Add(sat); kok.Add(kt);
        }

        // ---------- maç sonu ödül ----------
        void OdulKur()
        {
            kok.style.backgroundColor = new Color(KOYU.r, KOYU.g, KOYU.b, .72f); kok.style.justifyContent = Justify.Center;
            var I = Kayit.I; var o = odul;
            var kt = Kutu(); Cam(kt, .97f); Kose(kt, 22); Dolgu(kt, 20, 18); kt.style.marginLeft = kt.style.marginRight = Pt(16); govde = kt;
            var b = Baslik(o.kazandi ? "Maçı kazandın" : "Maçı kaybettin", 30, o.kazandi ? SARI : BEJ); b.style.unityTextAlign = TextAnchor.MiddleCenter; kt.Add(b);
            var sk = Yazi(odulSkor, 18, BEJ); sk.style.unityTextAlign = TextAnchor.MiddleCenter; sk.style.marginBottom = Pt(12); kt.Add(sk);
            var bs = Kutu(true); bs.style.justifyContent = Justify.SpaceBetween; bs.Add(Yazi("", 13, SOLUK));
            var sagBas = Kutu(true); var x1 = Yazi("XP", 13, SOLUK, true); x1.style.width = Pt(56); x1.style.unityTextAlign = TextAnchor.MiddleRight; var t1 = Yazi("Top", 13, SOLUK, true); t1.style.width = Pt(56); t1.style.unityTextAlign = TextAnchor.MiddleRight; sagBas.Add(x1); sagBas.Add(t1); bs.Add(sagBas); kt.Add(bs);
            Kalem(kt, o.kazandi ? "Galibiyet" : "Maçı tamamladın", o.xpMac, o.topMac);
            Kalem(kt, o.sayi + " sayı", o.xpSayi, o.topSayi);
            if (o.xpBeceri > 0 || o.topBeceri > 0) Kalem(kt, "Beceri: " + o.ace + " ace, " + o.mukemmel + " mükemmel", o.xpBeceri, o.topBeceri);
            if (o.topGun > 0) Kalem(kt, "Günün ilk galibiyeti", 0, o.topGun);
            if (o.topSeviye > 0) Kalem(kt, "Seviye ödülü", 0, o.topSeviye);
            var cz = Kutu(); cz.style.height = Pt(1); cz.style.backgroundColor = new Color(1, 1, 1, .14f); cz.style.marginTop = Pt(6); cz.style.marginBottom = Pt(6); kt.Add(cz);
            Kalem(kt, "Toplam", o.xp, o.top + o.topSeviye, true);
            // Seviye çubuğu
            int var_, gerek; I.SeviyeIci(out var_, out gerek);
            var sv = Kutu(true); sv.style.justifyContent = Justify.SpaceBetween; sv.style.marginTop = Pt(14);
            sv.Add(Yazi(o.seviyeSonra > o.seviyeOnce ? "Seviye atladın: Seviye " + o.seviyeSonra : "Seviye " + o.seviyeSonra, 15, o.seviyeSonra > o.seviyeOnce ? SARI : BEJ, true));
            sv.Add(Yazi(var_ + " / " + gerek + " XP", 13, SOLUK)); kt.Add(sv);
            var c = Cubuk(gerek > 0 ? (float)var_ / gerek : 1f, 8, SARI); c.style.marginTop = Pt(6); kt.Add(c);
            var dv = YaziDugme("Devam", 56, TOPRAK, LAC, () => { if (DevamIstendi != null) DevamIstendi(); }, 19); dv.style.marginTop = Pt(18); kt.Add(dv);
            kok.Add(kt);
        }
        static void Kalem(VisualElement kt, string ad, int xp, int top, bool kalin = false)
        {
            var s = Kutu(true); s.style.justifyContent = Justify.SpaceBetween; s.style.marginTop = Pt(4);
            var l = Yazi(ad, 15, BEJ, kalin); l.style.flexShrink = 1; l.style.flexGrow = 1; l.style.flexBasis = 0; s.Add(l);
            var sag = Kutu(true); sag.style.flexShrink = 0;
            var x = Yazi(xp > 0 ? "+" + xp : "", 15, BEJ, kalin); x.style.width = Pt(56); x.style.unityTextAlign = TextAnchor.MiddleRight;
            var t = Yazi(top > 0 ? "+" + top : "", 15, SARI, true); t.style.width = Pt(56); t.style.unityTextAlign = TextAnchor.MiddleRight;
            sag.Add(x); sag.Add(t); s.Add(sag); kt.Add(s);
        }
    }
}
