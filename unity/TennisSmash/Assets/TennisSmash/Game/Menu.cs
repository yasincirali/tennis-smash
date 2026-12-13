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
using System.Collections.Generic;
using TennisSmash.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace TennisSmash.Game
{
    public class Menu : MonoBehaviour
    {
        public enum Ekran { Kapali, Ana, Oyuncum, Ayarlar, Odul, Duraklat, Dukkan, Yol, Kariyer, Rehber }
        public Ekran Durum { get; private set; }
        public bool Acik { get { return Durum != Ekran.Kapali; } }
        public System.Action OynaIstendi, DevamIstendi, SurdurIstendi, YenidenIstendi, CikIstendi;
        public bool Katman { get { return Durum == Ekran.Odul || Durum == Ekran.Duraklat || (Durum == Ekran.Rehber && rehberGeri == Ekran.Duraklat); } }   // maçın üstüne açılan panel: kamera maçta kalır, sekme yok
        public string duraklatSkor = "";
        public string siradaki = "";   // "Duvar · Toprak kort" (GameRoot yazar)

        static readonly Color LAC = Kit.Hex("#14213D"), KOYU = Kit.Hex("#0f1930"), KART = Kit.Hex("#1a2747"), KART_SEC = Kit.Hex("#22315a"), TOPRAK = Kit.Hex("#E2703A"),
            SARI = Kit.Hex("#D7F23C"), BEJ = Kit.Hex("#F6F1E7"), SOLUK = Kit.Hex("#9aa5bd"), CUBUK = Kit.Hex("#27365f"), SEKME = Kit.Hex("#0b1326");
        static readonly string[] YET_AD = { "Servis", "Forehand", "Backhand", "Ayak hızı", "File oyunu" };

        public string rakip = "", zemin = "", ipucu = "";
        public string turnuva = "", tur = "", odulTurnuva = "", odulTur = "";   // kariyer (GameRoot yazar)
        public Kariyer.Sonuc kariyer;   // ana ekran maç kartı (GameRoot yazar)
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
        public static System.Action TikSes;
        const float DUDAK = 4f;
        static readonly Color RAKIP_RENK = Kit.Hex("#9CC3E6");   // sanat yönü: rakip buz mavisi
        static string Ust(string s) { return s.ToUpper(new System.Globalization.CultureInfo("tr-TR")); }   // dokunuş sesi + hafif titreşim (GameRoot bağlar)
        static VisualElement Dugme(float yuk, Color zemin, System.Action tik)
        {
            var d = new VisualElement(); d.style.height = Pt(yuk); d.style.minHeight = Pt(yuk); d.style.backgroundColor = zemin; Kose(d, yuk >= 52 ? 18 : 14);
            d.style.flexDirection = FlexDirection.Row; d.style.alignItems = Align.Center; d.style.justifyContent = Justify.Center; Dolgu(d, 0, 14);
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

        // Ekran turu: kart dokunuşunun yeni yolunu (KartSec) sürer ve süresini döndürür (ms).
        public float TurKartSec(int i) { var sw = System.Diagnostics.Stopwatch.StartNew(); KartSec(i); return (float)sw.Elapsed.TotalMilliseconds; }
        public void TurDukkan(int sec) { Durum = Ekran.Dukkan; OnizleSifirla(); secili = sec; if (sec >= 0) onizle[(int)Kayit.P[sec].kat] = sec; Kur(); root.Giydir(onizle); }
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
            // OYNA nefesi (2026-12-13, "menüler ilgi çekici ve modern olmalı"): tek birincil düğme 1,1 sn'de bir %3 büyüyüp küçülür,
            // göz nereye basacağını bilir. Hareketi azalt açıkken durur. Yalnız ölçek yazılır (değer tipi, ayırma yok).
            if (oynaEl != null) oynaEl.style.scale = new Scale(Vector3.one * (Kamera.HareketAzalt ? 1f : 1f + .03f * (.5f - .5f * Mathf.Cos(Time.unscaledTime * Mathf.PI * 2f / 1.1f))));
            var s = Screen.safeArea;
            if (s != sonGuvenli || Screen.width != sonW || Screen.height != sonH) { Kur(); }   // döndürme / boyut: baştan kur (Pt değişir)
        }

        // Menü kamerası: oyuncumun önünde, hafif yandan. Oyuncum ekranında bakış noktası aşağı iner ki oyuncu ekranın üst
        // yarısında (panelin üstünde) kalsın. Ödül panelinde kamera maçta kaldığı yerde durur.
        float kamGecis; Vector3 kamP; Quaternion kamR;
        float belir = 1f; VisualElement govde, oynaEl;
        const float KAM_BOY = 2.3f, BAND_DOLU = .86f, BAND_SAG = .70f;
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
            var a = root.Mac.me; Vector3 p = Kit.W(a.gx, a.gy, 0f); bool dar = Durum != Ekran.Ana;
            float fov = dar ? 50f : 40f, f = dar ? .27f : .52f, c = dar ? .22f : .40f, x = .5f, tanY = Mathf.Tan(fov * .5f * Mathf.Deg2Rad);
            // Ölçülen sahne bandı (2026-12-13, yasin: "menu tasarımında bir sorun var"; ekran turu r42): sabit oranlarla oyuncu ana
            // ekranda maç kartının arkasına (bacaklar kartın altında), Oyuncum'da set adının üstüne, Dünya turu'nda panelin üstünden
            // yarım kafa olarak taşıyordu. Şimdi oyuncu üst barın altı ile gövde panelinin üstü arasındaki banda sığar (yerleşimden
            // ölçülür, cihaz ve ekran ne olursa olsun); ana ekranda ortada, başlıklı ekranlarda sağda (başlık solda kalır).
            float H = doc != null && doc.rootVisualElement != null ? doc.rootVisualElement.worldBound.height : 0f;   // bant panel biriminde ölçülür
            if (bandAlt > bandUst + 24f && H > 1f)
            {
                float yuk = (bandAlt - bandUst) / H; f = Mathf.Min(yuk * BAND_DOLU, dar ? .30f : .46f); c = (bandUst + bandAlt) * .5f / H + f * .02f;
                x = dar ? BAND_SAG : .5f;
            }
            float tanX = tanY * Mathf.Max(.3f, root.Cam.aspect);
            float uz = KAM_BOY / f / (2f * tanY); Vector3 orta = p + new Vector3(0f, KAM_BOY * .5f, 0f);
            Vector3 hedef = p + new Vector3(.12f * uz, 1.5f, uz);
            Quaternion bakis = Quaternion.LookRotation(orta - hedef) * Quaternion.AngleAxis(-Mathf.Atan((x - .5f) * 2f * tanX) * Mathf.Rad2Deg, Vector3.up)
                * Quaternion.AngleAxis(Mathf.Atan((.5f - c) * 2f * tanY) * Mathf.Rad2Deg, Vector3.right);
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
            r.Add(kok); kuruldu = true; govde = null; kartlar.Clear(); sahneEl = eylemEl = null; dukkanAlt = null;
            if (Durum == Ekran.Odul) { OdulKur(); GovdeBasla(); return; }
            if (Durum == Ekran.Duraklat) { DuraklatKur(); GovdeBasla(); return; }
            if (Durum == Ekran.Rehber) { kok.style.paddingBottom = s.yMin; RehberKur(); GovdeBasla(); return; }
            r.Insert(0, Fon());
            var ustEl = UstBar(); kok.Add(ustEl); oynaEl = null; bandUst = bandAlt = -1f;
            if (Durum == Ekran.Ana) AnaKur(); else if (Durum == Ekran.Oyuncum) OyuncumKur(); else if (Durum == Ekran.Dukkan) DukkanKur(); else if (Durum == Ekran.Yol) YolKur(); else if (Durum == Ekran.Kariyer) KariyerKur(); else AyarlarKur();
            kok.Add(SekmeCubugu(s.yMin)); GovdeBasla(); BandOlc(ustEl, govde);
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
        void GovdeBasla() { if (govde != null && belir < 1f) { govde.style.opacity = 0f; govde.style.translate = new Translate(0f, Pt(10)); } }

        VisualElement Hap()
        { var h = Kutu(true); Cam(h, .78f); Kose(h, 18); Dolgu(h, 6, 12); h.style.minHeight = Pt(36); return h; }

        VisualElement UstBar()
        {
            var I = Kayit.I; var ust = Kutu(true); ust.style.justifyContent = Justify.SpaceBetween; ust.style.marginLeft = ust.style.marginRight = Pt(16); ust.style.marginTop = Pt(10);
            // 2026-12-12: seviye hapı Gelişim yoluna, Top hapı Dükkan'a götürür (dokunma alanı 44 pt; Birdie üst barıyla aynı).
            var sv = Hap(); Dokunur(sv, () => Ac(Ekran.Yol)); sv.Add(Yazi("Seviye " + I.Seviye, 15, BEJ, true));
            int var_, gerek; I.SeviyeIci(out var_, out gerek);
            var c = Cubuk(gerek > 0 ? (float)var_ / gerek : 1f, 6, SARI); c.style.width = Pt(64); c.style.marginLeft = Pt(8); sv.Add(c);
            var tp = Hap(); Dokunur(tp, () => Ac(Ekran.Dukkan)); tp.Add(TopSimge(14)); tp.Add(Yazi(Bin(I.top), 15, BEJ, true));
            // 2026-12-13: Vuruşlar hapı, vuruş rehberine götürür (tek elle her vuruş nasıl yapılır).
            var rh = Hap(); Dokunur(rh, () => RehberAc(Durum)); rh.Add(Yazi("Vuruşlar", 15, BEJ, true));
            ust.Add(sv); ust.Add(rh); ust.Add(tp); return ust;
        }
        void Dokunur(VisualElement e, System.Action tik)
        {
            e.pickingMode = PickingMode.Position; e.style.minHeight = Pt(44);
            e.RegisterCallback<ClickEvent>(ev => { ev.StopPropagation(); if (TikSes != null) TikSes(); tik(); });
        }
        static string Bin(int n) { return n >= 1000 ? (n / 1000) + "." + (n % 1000).ToString("000") : n.ToString(); }

        VisualElement SekmeCubugu(float altBosluk)
        {
            // 2026-12-13: yüzen hap (Birdie alt çubuğu): kenarlardan 12 pt içeride, yuvarlak; seçili sekmenin simgesi sarı dairede.
            var dis = Kutu(); dis.style.paddingBottom = Mathf.Max(Pt(10), altBosluk); dis.style.paddingLeft = dis.style.paddingRight = Pt(12);
            var cb = Kutu(true); cb.style.backgroundColor = SEKME; Kose(cb, 28); Dolgu(cb, 6, 6); Cerceve(cb, 1, new Color(1, 1, 1, .12f)); cb.style.borderTopColor = new Color(1, 1, 1, .24f); dis.Add(cb);
            // 2026-12-12: dördüncü sekme Dükkan (günlük hediye + günün fırsatları). Hediye hazırsa simgenin yanında sarı nokta;
            // aynı bilgi Dükkan'da yazıyla durur (yalnız renkle anlam yok).
            string[] ad = { "Oyna", "Oyuncum", "Dükkan", "Ayarlar" }, sm = { "simge_oyna", "simge_oyuncum", "simge_dukkan", "simge_ayarlar" }; Ekran[] ek = { Ekran.Ana, Ekran.Oyuncum, Ekran.Dukkan, Ekran.Ayarlar };
            bool hediye = Kayit.I.HediyeHazir(Kayit.Gun());
            for (int i = 0; i < 4; i++)
            {
                Ekran hedef = ek[i]; bool sec = Durum == hedef;
                var d = new VisualElement(); d.pickingMode = PickingMode.Position; d.style.flexGrow = 1; d.style.flexBasis = 0; d.style.height = Pt(58); d.style.alignItems = Align.Center; d.style.justifyContent = Justify.Center;
                // Seçili sekme: sarı daire içinde lacivert simge + kalın yazı (yalnız renk değil: biçim ve kalınlık da değişir).
                var dr = Kutu(); dr.style.width = Pt(sec ? 38 : 30); dr.style.height = Pt(sec ? 30 : 30); Kose(dr, 15); dr.style.alignItems = Align.Center; dr.style.justifyContent = Justify.Center;
                if (sec) { dr.style.width = Pt(52); dr.style.backgroundColor = SARI; }
                var sm_ = Simge(sm[i], 22, sec ? LAC : SOLUK); dr.Add(sm_); d.Add(dr);
                if (hedef == Ekran.Dukkan && hediye) { var nk = Kutu(); nk.style.position = Position.Absolute; nk.style.right = Pt(-5); nk.style.top = Pt(-3); nk.style.width = nk.style.height = Pt(10); Kose(nk, 5); nk.style.backgroundColor = SARI; Cerceve(nk, 2, SEKME); sm_.Add(nk); }
                var yz = Yazi(ad[i], 12, sec ? BEJ : SOLUK, sec); yz.style.marginTop = Pt(3); d.Add(yz);
                d.RegisterCallback<ClickEvent>(e => { e.StopPropagation(); if (Durum != hedef) { if (TikSes != null) TikSes(); Ac(hedef); } });
                cb.Add(d);
            }
            return dis;
        }

        // ---------- ana ekran ----------
        // Ana ekran (2026-12-13, yasin: "menü tasarımları bir oyun için yetersiz"): Birdie'nin maç kartı dili. Üstte turnuva ve kort,
        // ortada SEN – RAKİP karşılaşması (rozetler + büyük VS), altında tur yolu (geçilen turlar onaylı daire, şimdiki sarı halka,
        // final kupa), kazanç rozetleri ve tek büyük OYNA düğmesi. Kart eskisinden alçak: oyuncu sahnede dizlerine kadar görünür.
        VisualElement Madalyon(string yazi, Color zemin, Color yaziRenk, float cap, bool halka)
        {
            var m = Kutu(); m.style.width = m.style.height = Pt(cap); Kose(m, cap * .5f); m.style.backgroundColor = zemin; m.style.alignItems = Align.Center; m.style.justifyContent = Justify.Center; m.style.flexShrink = 0;
            if (halka) Cerceve(m, 3, SARI);
            var l = Baslik(yazi, cap * .38f, yaziRenk); l.style.unityTextAlign = TextAnchor.MiddleCenter; l.style.whiteSpace = WhiteSpace.NoWrap; m.Add(l); return m;
        }
        void AnaKur()
        {
            var bos = Kutu(); bos.style.flexGrow = 1; kok.Add(bos);
            var I = Kayit.I; var alt = Kutu(); Cam(alt, .9f); Kose(alt, 24); Dolgu(alt, 14, 14); alt.style.marginLeft = alt.style.marginRight = Pt(12); alt.style.marginBottom = Pt(8);
            var ust = Kutu(true); ust.style.justifyContent = Justify.SpaceBetween;
            ust.Add(Yazi(turnuva.Length > 0 ? turnuva : "Sıradaki maç", 13, SOLUK, true));
            if (zemin.Length > 0) { var zh = Yazi(zemin + " kort", 12, BEJ, true); zh.style.backgroundColor = new Color(1, 1, 1, .1f); Kose(zh, 10); Dolgu(zh, 3, 9); zh.style.whiteSpace = WhiteSpace.NoWrap; ust.Add(zh); }
            alt.Add(ust);

            // Karşılaşma: SEN (sarı halka) — VS — rakip (buz mavisi). Ad ve tarz yazıyla, rozet yalnız süs değil kimlik.
            var vs = Kutu(true); vs.style.marginTop = Pt(10); vs.style.justifyContent = Justify.SpaceBetween;
            var sol = Kutu(true); sol.style.flexGrow = 1; sol.style.flexBasis = 0;
            sol.Add(Madalyon("SEN", TOPRAK, LAC, 46, true));
            var sy = Kutu(); sy.style.marginLeft = Pt(8); sy.Add(Yazi("Sen", 15, BEJ, true)); sy.Add(Yazi("Seviye " + I.Seviye, 12, SOLUK)); sol.Add(sy); vs.Add(sol);
            var v = Baslik("VS", 22, SARI); v.style.marginLeft = v.style.marginRight = Pt(6); vs.Add(v);
            var sag = Kutu(true); sag.style.flexGrow = 1; sag.style.flexBasis = 0; sag.style.justifyContent = Justify.FlexEnd;
            string rad = rakip.Length > 0 ? rakip : siradaki;
            var ry = Kutu(); ry.style.marginRight = Pt(8); ry.style.alignItems = Align.FlexEnd; ry.style.flexShrink = 1;
            var rl = Yazi(rad, 15, BEJ, true); rl.style.unityTextAlign = TextAnchor.MiddleRight; ry.Add(rl);
            if (tur.Length > 0) { var tl = Yazi(tur, 12, SOLUK); tl.style.unityTextAlign = TextAnchor.MiddleRight; ry.Add(tl); }
            sag.Add(ry); sag.Add(Madalyon(rad.Length > 0 ? Ust(rad.Substring(0, 1)) : "?", RAKIP_RENK, LAC, 46, false)); vs.Add(sag);
            alt.Add(vs);
            if (ipucu.Length > 0) { var ip = Yazi(ipucu, 13, SOLUK); ip.style.marginTop = Pt(8); alt.Add(ip); }

            // Tur yolu: Çeyrek — Yarı — Final(kupa). Geçilen onaylı, şimdiki sarı halkalı ve adı kalın, sıradakiler soluk.
            if (turnuva.Length > 0)
            {
                var tc = Kutu(true); tc.style.marginTop = Pt(12);
                for (int k = 0; k < Kariyer.TUR_N; k++)
                {
                    bool gec = k < Kayit.K.tur, simdi = k == Kayit.K.tur, son = k == Kariyer.TUR_N - 1;
                    var hc = Kutu(); hc.style.alignItems = Align.Center; hc.style.width = Pt(54);
                    var d = Kutu(); d.style.width = d.style.height = Pt(30); Kose(d, 15); d.style.alignItems = Align.Center; d.style.justifyContent = Justify.Center;
                    d.style.backgroundColor = gec ? BEJ : simdi ? KART_SEC : new Color(1, 1, 1, .06f); if (simdi) Cerceve(d, 2.5f, SARI);
                    if (gec) d.Add(Simge("simge_onay", 16, LAC)); else if (son) d.Add(Simge("simge_kupa", 16, simdi ? SARI : SOLUK)); else d.Add(Yazi((k + 1).ToString(), 13, simdi ? SARI : SOLUK, true));
                    hc.Add(d);
                    var ad = Yazi(k == 0 ? "Çeyrek" : k == 1 ? "Yarı" : "Final", 12, simdi ? SARI : gec ? BEJ : SOLUK, simdi); ad.style.marginTop = Pt(3); ad.style.whiteSpace = WhiteSpace.NoWrap; hc.Add(ad);
                    tc.Add(hc);
                    if (k < Kariyer.TUR_N - 1) { var cz = Kutu(); cz.style.flexGrow = 1; cz.style.height = Pt(3); Kose(cz, 2); cz.style.marginBottom = Pt(16); cz.style.backgroundColor = gec ? BEJ : CUBUK; tc.Add(cz); }
                }
                alt.Add(tc);
            }
            // Kazanç satırı: rakam Core'dan (uydurma sayı yok).
            var kz = Kutu(true); kz.style.marginTop = Pt(10); kz.style.flexWrap = Wrap.Wrap;
            kz.Add(Rozet("Galibiyet", "+" + (Ilerleme.TOP_OYNA + Ilerleme.TOP_KAZAN + Kariyer.TurTop(Kayit.K.turnuva)), false));
            if (Kayit.K.tur == Kariyer.TUR_N - 1) kz.Add(Rozet("Kupa", "+" + Kayit.K.Simdi.kupaTop, true));
            if (I.sonGun != Kayit.Gun()) kz.Add(Rozet("Günün ilk galibiyeti", "+" + Ilerleme.TOP_GUN, true));
            alt.Add(kz);
            var sat2 = Kutu(true); sat2.style.marginTop = Pt(12); sat2.style.alignItems = Align.FlexEnd;
            var tb = Dugme(60, KART, () => Ac(Ekran.Kariyer)); tb.style.marginRight = Pt(10); tb.style.flexShrink = 0; tb.style.flexDirection = FlexDirection.Column; Dolgu(tb, 0, 10);
            tb.style.minWidth = Pt(92);   // 2026-12-13: "Turnuvalar" yazısı düğmenin kenarına yapışıktı (r42)
            tb.Add(Simge("simge_kupa", 22, BEJ)); var tbl = Yazi("Turnuvalar", 12, BEJ, true); tbl.style.whiteSpace = WhiteSpace.NoWrap; tbl.style.marginTop = Pt(1); tb.Add(tbl); sat2.Add(tb);
            var oy = Dugme(60, TOPRAK, () => { if (OynaIstendi != null) OynaIstendi(); }); oy.style.flexGrow = 1;
            var os = Simge("simge_oyna", 24, LAC); os.style.marginRight = Pt(10); oy.Add(os);
            var ol = Baslik("OYNA", 26, LAC); ol.style.whiteSpace = WhiteSpace.NoWrap; oy.Add(ol); sat2.Add(oy); alt.Add(sat2); oynaEl = oy;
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
            var sahne = Kutu(); sahne.style.flexGrow = 1; sahne.style.minHeight = Pt(150); Dolgu(sahne, 8, 16); sahneEl = sahne;
            OyuncumSahne(sahne);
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

        // Sahne yazısı (set adı / önizleme etiketi): kart seçiminde yalnız bu yenilenir (tarama perf 2, 2026-12-13).
        void OyuncumSahne(VisualElement sahne)
        {
            sahne.Clear();
            if (yetenekSekme) return;
            bool oniz = secili >= 0 && Kayit.giyili[(int)Kayit.P[secili].kat] != secili;
            int f = onizle[(int)Kategori.Forma];
                sahne.Add(Baslik(Kayit.P[f].ad + " forma", 20, BEJ));
            sahne.Add(Yazi(oniz ? (Kayit.Acik(secili) ? "Deniyorsun, henüz giymedin" : "Önizleme, henüz senin değil") : "Üzerindeki takım", 13, BEJ));
            if (oniz) { var et = Yazi("Önizleme", 13, LAC, true); et.style.backgroundColor = BEJ; Kose(et, 8); Dolgu(et, 4, 9); et.style.position = Position.Absolute; et.style.right = Pt(16); et.style.top = Pt(8); sahne.Add(et); }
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
            kartlar.Clear();
            for (int i = 0; i < Kayit.P.Length; i++) if ((int)Kayit.P[i].kat == kategori) iz.Add(ParcaKart(i));
            sv.Add(iz); gv.Add(sv);
            eylemEl = EylemCubugu(); gv.Add(eylemEl);
        }

        VisualElement ParcaKart(int i)
        {
            var p = Kayit.P[i]; bool giyili = Kayit.giyili[(int)p.kat] == i, acik = Kayit.Acik(i), kilit = Kayit.Kilitli(i);
            var dis = Kutu(); dis.style.width = Length.Percent(33.333f); Dolgu(dis, 4, 4);
            var k = new VisualElement(); k.pickingMode = PickingMode.Position; Kose(k, 14); Dolgu(k, 8, 8); k.style.minHeight = Pt(104);
            KartStil(k, i); kartlar[i] = k;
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
            k.RegisterCallback<ClickEvent>(e => { e.StopPropagation(); KartSec(i); });
            dis.Add(k); return dis;
        }
        void KartStil(VisualElement k, int i)
        {
            bool giyili = Kayit.giyili[(int)Kayit.P[i].kat] == i, bak = secili == i && !giyili;
            k.style.backgroundColor = giyili ? KART_SEC : KART; Cerceve(k, 2, giyili ? SARI : bak ? BEJ : new Color(0, 0, 0, 0));
        }
        // Kart dokunuşu: eskiden tüm menü Kur() ile baştan kuruluyordu (yüzlerce öğe + dize; tarama perf 2). Şimdi yalnız iki kartın
        // çerçevesi, sahne yazısı ve alt eylem çubuğu yenilenir. Liste/kategori/sekme değişince Kur() yine tam kurar.
        readonly Dictionary<int, VisualElement> kartlar = new Dictionary<int, VisualElement>();
        VisualElement sahneEl, eylemEl;
        void KartSec(int i)
        {
            var p = Kayit.P[i]; int eski = secili;
            if (TikSes != null && secili != i) TikSes();
            secili = i; OnizleSifirla(); onizle[(int)p.kat] = i; root.Giydir(onizle);
            if (!kartlar.ContainsKey(i) || eylemEl == null || eylemEl.parent == null) { Kur(); return; }
            System.Action<VisualElement, int> stil = Durum == Ekran.Dukkan ? FirsatStil : (System.Action<VisualElement, int>)KartStil;
            if (eski >= 0 && kartlar.TryGetValue(eski, out var ke)) stil(ke, eski);
            stil(kartlar[i], i);
            if (Durum == Ekran.Oyuncum)
            {
                if (sahneEl != null) OyuncumSahne(sahneEl);
                var ust = eylemEl.parent; int sira = ust.IndexOf(eylemEl); ust.RemoveAt(sira); eylemEl = EylemCubugu(); ust.Insert(sira, eylemEl);
            }
            else if (Durum == Ekran.Dukkan)
            {
                if (dukkanAlt != null) dukkanAlt.text = DukkanAlt();
                var ust = eylemEl.parent; int sira = ust.IndexOf(eylemEl); ust.RemoveAt(sira); eylemEl = FirsatCubugu(i, Kayit.Gun()); ust.Insert(sira, eylemEl);
            }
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

        // ---------- dükkan (2026-12-12, yasin: "menü, level gelişimi, coin kazanımı, market, customize ekranlarını geliştir") ----------
        // Birdie'deki Dükkan'ın Top'la çalışan kısmı: günlük hediye, günün fırsatları ve Top'un nereden geldiği. Gerçek parayla
        // Top paketi YOK: mağaza ürünleri (IAP) açılmadan satılmayan bir şey gösterilmez. Fırsat kartına dokununca parça oyuncunun
        // üstünde önizlenir; tek eylem alttaki çubukta (Satın al / neden alınamadığı).
        readonly int[] firsat = new int[Kayit.FIRSAT_N];
        void DukkanKur()
        {
            var I = Kayit.I; int gun = Kayit.Gun();
            var sahne = Kutu(); sahne.style.flexGrow = 1; sahne.style.minHeight = Pt(120); Dolgu(sahne, 8, 16);
            sahne.Add(Baslik("Dükkan", 24, BEJ));
            dukkanAlt = Yazi(DukkanAlt(), 13, BEJ); sahne.Add(dukkanAlt);
            kok.Add(sahne);
            var gv = Panel(60f);
            var sv = new ScrollView(ScrollViewMode.Vertical); sv.style.flexGrow = 1; sv.horizontalScrollerVisibility = ScrollerVisibility.Hidden; sv.verticalScrollerVisibility = ScrollerVisibility.Hidden;

            // Günlük hediye: hazırsa tek sarı düğme; değilse yarının tutarı yazılı, düğme pasif.
            bool hazir = I.HediyeHazir(gun);
            var hk = Kutu(); hk.style.backgroundColor = KART; Kose(hk, 16); Dolgu(hk, 12, 12); if (hazir) Cerceve(hk, 1.5f, new Color(SARI.r, SARI.g, SARI.b, .55f));
            var hs = Kutu(true);
            var hsim = Simge("simge_hediye", 30, hazir ? SARI : SOLUK); hsim.style.marginRight = Pt(10); hs.Add(hsim);
            var hb = Kutu(); hb.style.flexGrow = 1; hb.style.flexShrink = 1; hb.style.flexBasis = 0; hb.style.marginRight = Pt(10);
            hb.Add(Yazi("Günlük hediye", 16, BEJ, true));
            hb.Add(Yazi(hazir ? "Bugünün hediyesi hazır" : "Bugün aldın. Yarın: " + I.HediyeTutar + " top", 13, SOLUK));
            hs.Add(hb);
            VisualElement hd;
            if (hazir)
            {
                hd = Dugme(48, SARI, () => { if (Kayit.HediyeAl() > 0) { root.His_Satin(); Kur(); } });
                hd.Add(TopSimge(14)); var hl = Yazi("+" + I.HediyeTutar + " · Al", 15, LAC, true); hl.style.whiteSpace = WhiteSpace.NoWrap; hd.Add(hl);
            }
            else hd = YaziDugme("Alındı", 48, new Color(0, 0, 0, 0), SOLUK, null, 14);
            hd.style.minWidth = Pt(108); hd.style.flexShrink = 0; hs.Add(hd); hk.Add(hs);
            // Yedili liste: alınanlar onaylı ve soluk, sıradaki çerçeveli. Gün kaçırmak sırayı bozmaz (cezası yok).
            var hl7 = Kutu(true); hl7.style.marginTop = Pt(10);
            for (int k = 0; k < Ilerleme.HEDIYE.Length; k++)
            {
                bool alindi = k < I.hediyeSira, sira = k == I.hediyeSira;
                var g = Kutu(); g.style.flexGrow = 1; g.style.flexBasis = 0; g.style.height = Pt(40); g.style.marginRight = k < Ilerleme.HEDIYE.Length - 1 ? Pt(4) : 0; Kose(g, 8);
                g.style.alignItems = Align.Center; g.style.justifyContent = Justify.Center; g.style.backgroundColor = sira ? KART_SEC : new Color(1, 1, 1, .05f);
                if (sira) Cerceve(g, 1.5f, hazir ? SARI : BEJ);
                if (alindi) g.Add(Simge("simge_onay", 14, SOLUK));
                else { var t = Yazi(Ilerleme.HEDIYE[k].ToString(), 13, sira ? BEJ : SOLUK, sira); t.style.whiteSpace = WhiteSpace.NoWrap; g.Add(t); }
                hl7.Add(g);
            }
            hk.Add(hl7); sv.Add(hk);

            // Günün fırsatları
            int n = Kayit.Firsatlar(gun, firsat);
            var fb = Kutu(true); fb.style.justifyContent = Justify.SpaceBetween; fb.style.marginTop = Pt(16);
            fb.Add(Yazi("Günün fırsatları", 16, BEJ, true)); fb.Add(Yazi("%" + Mathf.RoundToInt(Kayit.FIRSAT_INDIRIM * 100) + " indirim, her gün yenilenir", 12, SOLUK));
            sv.Add(fb);
            if (n == 0) { var tm = Yazi("Satılan tüm parçalar sende. Seviye atladıkça yenileri açılır.", 13, SOLUK); tm.style.marginTop = Pt(6); tm.style.whiteSpace = WhiteSpace.Normal; sv.Add(tm); }
            else
            {
                var iz = Kutu(true); iz.style.marginTop = Pt(6); iz.style.marginLeft = iz.style.marginRight = Pt(-4); iz.style.alignItems = Align.FlexStart;
                for (int k = 0; k < n; k++) iz.Add(FirsatKart(firsat[k]));
                sv.Add(iz);
            }

            // Top nereden gelir: rakamlar Core'dan (uydurma sayı yok). Oyuncu parayı oynayarak kazandığını burada görür.
            var nb = Yazi("Top kazanmanın yolları", 16, BEJ, true); nb.style.marginTop = Pt(16); sv.Add(nb);
            YolSatir(sv, "Maç kazan", "+" + (Ilerleme.TOP_OYNA + Ilerleme.TOP_KAZAN) + ", kaybetsen de +" + Ilerleme.TOP_OYNA);
            YolSatir(sv, "Günün ilk galibiyeti", "+" + Ilerleme.TOP_GUN);
            YolSatir(sv, "Sayı, ace, mükemmel vuruş", "her biri +" + Ilerleme.TOP_SAYI + " ile +" + Ilerleme.TOP_ACE);
            YolSatir(sv, "Seviye atla", "+" + Ilerleme.SeviyeOdulu(I.Seviye + 1) + " (seviye " + (I.Seviye + 1) + ")");
            gv.Add(sv);
            if (secili >= 0) { eylemEl = FirsatCubugu(secili, gun); gv.Add(eylemEl); }
            else { eylemEl = Kutu(); gv.Add(eylemEl); }   // boş yer tutucu: ilk dokunuşta çubuk buraya girer
            kok.Add(gv);
        }
        Label dukkanAlt;
        string DukkanAlt() { return secili >= 0 && !Kayit.Acik(secili) ? "Önizleme, henüz senin değil" : "Top ile görünüm al"; }
        VisualElement Panel(float yuzde)
        {
            var gv = Kutu(); gv.style.backgroundColor = new Color(KOYU.r, KOYU.g, KOYU.b, .96f); gv.style.borderTopLeftRadius = gv.style.borderTopRightRadius = Pt(22); gv.style.paddingTop = Pt(14); gv.style.paddingLeft = gv.style.paddingRight = Pt(14);
            gv.style.borderTopWidth = Pt(1); gv.style.borderTopColor = new Color(1, 1, 1, .22f); gv.style.height = Length.Percent(yuzde); govde = gv; return gv;
        }
        static void YolSatir(VisualElement sv, string ad, string deger)
        {
            var s = Kutu(true); s.style.justifyContent = Justify.SpaceBetween; s.style.paddingTop = s.style.paddingBottom = Pt(7); s.style.borderBottomWidth = Pt(1); s.style.borderBottomColor = new Color(1, 1, 1, .07f);
            var a = Yazi(ad, 14, BEJ); a.style.flexShrink = 1; a.style.marginRight = Pt(8); s.Add(a);
            var r = Kutu(true); r.style.flexShrink = 0; r.Add(TopSimge(10)); r.Add(Yazi(deger, 13, SARI, true)); s.Add(r); sv.Add(s);
        }
        VisualElement FirsatKart(int i)
        {
            var p = Kayit.P[i];
            var dis = Kutu(); dis.style.width = Length.Percent(33.333f); Dolgu(dis, 0, 4);
            var k = new VisualElement(); k.pickingMode = PickingMode.Position; Kose(k, 14); Dolgu(k, 8, 8);
            FirsatStil(k, i); kartlar[i] = k;
            var gr = Doku("esya_" + i); var or = Kutu(); or.style.height = Pt(gr != null ? 72 : 40); Kose(or, 10); or.style.overflow = Overflow.Hidden; Cerceve(or, 1, new Color(1, 1, 1, .16f));
            if (gr != null) { or.style.backgroundImage = new StyleBackground(gr); or.style.unityBackgroundScaleMode = ScaleMode.ScaleAndCrop; } else or.style.backgroundColor = Kit.Hex(p.renk);
            var iet = Yazi("-%" + Mathf.RoundToInt(Kayit.FIRSAT_INDIRIM * 100), 11, LAC, true); iet.style.position = Position.Absolute; iet.style.left = Pt(4); iet.style.top = Pt(4); iet.style.backgroundColor = SARI; Kose(iet, 6); Dolgu(iet, 2, 5); or.Add(iet);
            k.Add(or);
            var ad = Yazi(p.ad, 14, BEJ, true); ad.style.marginTop = Pt(6); k.Add(ad);
            k.Add(Yazi(Kayit.KAT_AD[(int)p.kat], 12, SOLUK));
            var fr = Kutu(true); fr.style.marginTop = Pt(2); fr.style.flexWrap = Wrap.Wrap;
            fr.Add(TopSimge(10)); fr.Add(Yazi(Bin(Kayit.FirsatFiyat(i)), 13, SARI, true));
            var es = Yazi(Bin(p.fiyat), 12, SOLUK); es.style.marginLeft = Pt(5); fr.Add(es);   // eski fiyat (soluk; "indirim" etiketi üstte yazılı)
            k.Add(fr);
            k.RegisterCallback<ClickEvent>(e => { e.StopPropagation(); KartSec(i); });
            dis.Add(k); return dis;
        }
        void FirsatStil(VisualElement k, int i) { bool bak = secili == i; k.style.backgroundColor = bak ? KART_SEC : KART; Cerceve(k, 2, bak ? BEJ : new Color(0, 0, 0, 0)); }
        VisualElement FirsatCubugu(int i, int gun)
        {
            var p = Kayit.P[i]; var I = Kayit.I; int fiyat = Kayit.FirsatFiyat(i);
            var cb = Kutu(true); cb.style.paddingTop = Pt(8); cb.style.paddingBottom = Pt(10); cb.style.borderTopWidth = Pt(1); cb.style.borderTopColor = new Color(1, 1, 1, .08f);
            var bil = Kutu(); bil.style.flexGrow = 1; bil.style.flexShrink = 1; bil.style.flexBasis = 0; bil.style.marginRight = Pt(10);
            bil.Add(Yazi(p.ad + " " + Kayit.KAT_AD[(int)p.kat].ToLowerInvariant(), 15, BEJ, true));
            string alt; VisualElement dg;
            if (Kayit.Acik(i)) { alt = "Sende var"; dg = YaziDugme("Sende", 48, KART, SOLUK, null); }
            else if (I.top < fiyat) { alt = "Maç oynayarak top kazan"; dg = YaziDugme((fiyat - I.top) + " top eksik", 48, KART, SOLUK, null, 14); }
            else
            {
                alt = "Alınca giyersin, " + Bin(I.top - fiyat) + " topun kalır";
                dg = Dugme(48, TOPRAK, () => { if (Kayit.FirsatAl(i, gun)) { Kayit.Giy(i); secili = -1; OnizleSifirla(); root.Giydir(Kayit.giyili); root.His_Satin(); Kur(); } });
                dg.Add(TopSimge(14)); var l = Yazi(Bin(fiyat) + " · Satın al", 15, LAC, true); l.style.whiteSpace = WhiteSpace.NoWrap; dg.Add(l);
            }
            bil.Add(Yazi(alt, 13, SOLUK)); cb.Add(bil); dg.style.minWidth = Pt(124); dg.style.flexShrink = 0; cb.Add(dg);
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
            var gv = Panel(70f);
            var bas = Kutu(true); bas.style.justifyContent = Justify.SpaceBetween;
            bas.Add(Baslik("Dünya turu", 24, BEJ));
            var kp = YaziDugme("Kapat", 44, KART, BEJ, () => Ac(Ekran.Ana), 14); kp.style.minWidth = Pt(84); bas.Add(kp); gv.Add(bas);
            gv.Add(Yazi(K.kupa + " kupa · Finali kazanınca sıradaki turnuva açılır", 13, SOLUK));
            // Kupa rafı (2026-12-13): her turnuvanın kupası, kazanıldıysa limon ve sayısıyla, kazanılmadıysa soluk ve "Henüz yok".
            // Anlam yalnız renkte değil: altında sayı ya da "Henüz yok" yazar.
            var raf = Kutu(true); raf.style.marginTop = Pt(8); raf.style.alignItems = Align.Stretch;
            for (int t = 0; t < Kariyer.T.Length; t++)
            {
                int n = K.kupaT[t]; var h = Kutu(); h.style.flexGrow = 1; h.style.flexBasis = 0; h.style.alignItems = Align.Center; h.style.backgroundColor = KART; Kose(h, 12); Dolgu(h, 8, 4);
                if (t > 0) h.style.marginLeft = Pt(6);
                h.Add(Simge("simge_kupa", 30, n > 0 ? SARI : CUBUK));
                var ka = Yazi(Kariyer.T[t].kisa, 12, n > 0 ? BEJ : SOLUK, true); ka.style.marginTop = Pt(4); ka.style.unityTextAlign = TextAnchor.MiddleCenter; ka.style.whiteSpace = WhiteSpace.NoWrap; h.Add(ka);
                var sy = Yazi(n > 0 ? "×" + n : "Henüz yok", 11, n > 0 ? SARI : SOLUK, n > 0); sy.style.unityTextAlign = TextAnchor.MiddleCenter; sy.style.whiteSpace = WhiteSpace.NoWrap; h.Add(sy);
                raf.Add(h);
            }
            gv.Add(raf);
            var sv = new ScrollView(ScrollViewMode.Vertical); sv.style.flexGrow = 1; sv.style.marginTop = Pt(8); sv.horizontalScrollerVisibility = ScrollerVisibility.Hidden; sv.verticalScrollerVisibility = ScrollerVisibility.Hidden;
            string[] zad = { "Toprak", "Sert", "Çim" };
            for (int t = 0; t < Kariyer.T.Length; t++)
            {
                var tr = Kariyer.T[t]; bool acik = t <= K.acik, simdi = t == K.turnuva; int tt = t;
                var k = new VisualElement(); k.pickingMode = acik && !simdi ? PickingMode.Position : PickingMode.Ignore; k.style.backgroundColor = simdi ? KART_SEC : KART; Kose(k, 16); Dolgu(k, 12, 12); k.style.marginBottom = Pt(8); k.style.minHeight = Pt(64);
                Cerceve(k, 2, simdi ? SARI : new Color(0, 0, 0, 0));
                var ust = Kutu(true); ust.style.justifyContent = Justify.SpaceBetween;
                var ad = Kutu(true); var no = Yazi((t + 1).ToString(), 13, acik ? LAC : SOLUK, true); no.style.unityTextAlign = TextAnchor.MiddleCenter; no.style.width = no.style.height = Pt(24); Kose(no, 12); no.style.backgroundColor = acik ? BEJ : CUBUK; no.style.marginRight = Pt(8); ad.Add(no);
                ad.Add(Yazi(tr.ad, 17, acik ? BEJ : SOLUK, true)); ust.Add(ad);
                var zh = Yazi(zad[tr.zemin] + " kort", 12, BEJ, true); zh.style.backgroundColor = new Color(1, 1, 1, .1f); Kose(zh, 8); Dolgu(zh, 3, 8); zh.style.whiteSpace = WhiteSpace.NoWrap; ust.Add(zh);
                k.Add(ust);
                string alt = simdi ? "Şimdi: " + Kariyer.TUR_AD[K.tur].ToLowerInvariant() : acik ? "Oynamak için dokun. Baştan başlar." : "Kilitli: " + Kariyer.T[t - 1].ad + " finalini kazan";
                var al = Yazi(alt, 13, simdi ? SARI : SOLUK, simdi); al.style.marginTop = Pt(6); k.Add(al);
                var od = Kutu(true); od.style.marginTop = Pt(6); od.Add(TopSimge(10)); od.Add(Yazi("Kupa +" + tr.kupaTop + ", her tur +" + Kariyer.TurTop(t), 12, acik ? SARI : SOLUK, true)); k.Add(od);
                if (acik && !simdi) k.RegisterCallback<ClickEvent>(e => { e.StopPropagation(); if (TikSes != null) TikSes(); if (KariyerSecIstendi != null) KariyerSecIstendi(tt); });
                sv.Add(k);
            }
            gv.Add(sv); kok.Add(gv);
        }

        // ---------- gelişim yolu (2026-12-12) ----------
        // Seviye hapına dokununca açılır: her seviyenin Top ödülü, o seviyede açılan parçalar ve yetenek kademeleri. Geçilen
        // seviyeler onaylı, şimdiki seviye çerçeveli ve kalan XP yazılı, gelecekler soluk. Satın alınmaz, yalnız oynayarak ilerler.
        void YolKur()
        {
            var I = Kayit.I; int sev = I.Seviye, var_, gerek; I.SeviyeIci(out var_, out gerek);
            var bos = Kutu(); bos.style.flexGrow = 1; bos.style.minHeight = Pt(40); kok.Add(bos);
            var gv = Panel(76f);
            var bas = Kutu(true); bas.style.justifyContent = Justify.SpaceBetween;
            bas.Add(Baslik("Gelişim yolu", 24, BEJ));
            var kp = YaziDugme("Kapat", 44, KART, BEJ, () => Ac(Ekran.Ana), 14); kp.style.minWidth = Pt(84); bas.Add(kp);
            gv.Add(bas);
            gv.Add(Yazi(sev >= Ilerleme.SEVIYE_MAX ? "En üst seviyedesin" : "Seviye " + sev + " · sonraki seviyeye " + (gerek - var_) + " XP", 13, SOLUK));
            var c = Cubuk(gerek > 0 ? (float)var_ / gerek : 1f, 8, SARI); c.style.marginTop = Pt(6); c.style.marginBottom = Pt(8); gv.Add(c);
            var not = Yazi("XP yalnız maç oynayarak gelir. Seviye parayla atlanmaz.", 12, SOLUK); not.style.marginBottom = Pt(6); gv.Add(not);
            var sv = new ScrollView(ScrollViewMode.Vertical); sv.style.flexGrow = 1; sv.horizontalScrollerVisibility = ScrollerVisibility.Hidden; sv.verticalScrollerVisibility = ScrollerVisibility.Hidden;
            VisualElement simdi = null;
            for (int n = 2; n <= Ilerleme.SEVIYE_MAX; n++)
            {
                bool gecti = n <= sev, sira = n == sev + 1;
                var sat = Kutu(true); sat.style.alignItems = Align.FlexStart; sat.style.paddingTop = sat.style.paddingBottom = Pt(8); sat.style.borderBottomWidth = Pt(1); sat.style.borderBottomColor = new Color(1, 1, 1, .07f);
                if (sira) { sat.style.backgroundColor = new Color(1, 1, 1, .05f); Kose(sat, 12); Dolgu(sat, 8, 8); simdi = sat; }
                var dz = Kutu(); dz.style.width = dz.style.height = Pt(36); Kose(dz, 18); dz.style.alignItems = Align.Center; dz.style.justifyContent = Justify.Center; dz.style.flexShrink = 0; dz.style.marginRight = Pt(10);
                dz.style.backgroundColor = gecti ? SARI : sira ? KART_SEC : CUBUK; if (sira) Cerceve(dz, 2, SARI);
                var dn = Yazi(n.ToString(), 15, gecti ? LAC : sira ? BEJ : SOLUK, true); dn.style.unityTextAlign = TextAnchor.MiddleCenter; dz.Add(dn); sat.Add(dz);
                var sag = Kutu(); sag.style.flexGrow = 1; sag.style.flexShrink = 1; sag.style.flexBasis = 0;
                var ust = Kutu(true); ust.style.justifyContent = Justify.SpaceBetween;
                ust.Add(Yazi("Seviye " + n, 15, gecti || sira ? BEJ : SOLUK, true));
                ust.Add(Yazi(gecti ? "Açıldı" : sira ? (gerek - var_) + " XP kaldı" : "", 12, gecti ? SARI : SOLUK, gecti)); sag.Add(ust);
                var ac = Kutu(true); ac.style.flexWrap = Wrap.Wrap; ac.style.marginTop = Pt(4);
                var tr = Kutu(true); tr.style.backgroundColor = new Color(1, 1, 1, .07f); Kose(tr, 8); Dolgu(tr, 3, 7); tr.style.marginRight = Pt(5); tr.style.marginBottom = Pt(4);
                tr.Add(TopSimge(10)); tr.Add(Yazi("+" + Ilerleme.SeviyeOdulu(n), 12, gecti ? SOLUK : SARI, true)); ac.Add(tr);
                AcilanlarEkle(ac, n, !gecti);
                sag.Add(ac); sat.Add(sag); sv.Add(sat);
            }
            // Şimdiki seviyeye kaydır (yerleşim bittikten sonra bir kez).
            if (simdi != null) { var hedef = simdi; EventCallback<GeometryChangedEvent> f = null; f = e => { sv.UnregisterCallback(f); sv.ScrollTo(hedef); }; sv.RegisterCallback(f); }
            gv.Add(sv); kok.Add(gv);
        }
        // Bir seviyede açılanlar: o seviyenin parçaları ve kapısı o seviye olan yetenek kademesi. Yazılı hap, simgesiz.
        static void AcilanlarEkle(VisualElement ac, int n, bool parlak)
        {
            for (int i = 0; i < Kayit.P.Length; i++) if (Kayit.P[i].seviye == n) ac.Add(AcHap(Kayit.P[i].ad + " " + Kayit.KAT_AD[(int)Kayit.P[i].kat].ToLowerInvariant(), parlak));
            for (int k = 1; k < Ilerleme.KADEME_MAX; k++) if (Ilerleme.Kapi(k) == n) ac.Add(AcHap("Yetenek " + (k + 1) + ". kademe", parlak));
        }
        static VisualElement AcHap(string s, bool parlak)
        {
            var h = Kutu(true); h.style.backgroundColor = parlak ? new Color(BEJ.r, BEJ.g, BEJ.b, .12f) : new Color(1, 1, 1, .05f); Kose(h, 8); Dolgu(h, 3, 7); h.style.marginRight = Pt(5); h.style.marginBottom = Pt(4);
            var l = Yazi(s, 12, parlak ? BEJ : SOLUK, parlak); l.style.whiteSpace = WhiteSpace.NoWrap; h.Add(l); return h;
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
            var rs = Kutu(true); rs.style.marginTop = Pt(12);
            var rbil = Kutu(); rbil.style.flexGrow = 1; rbil.style.flexShrink = 1; rbil.style.flexBasis = 0; rbil.style.marginRight = Pt(10);
            rbil.Add(Yazi("Vuruş rehberi", 16, BEJ, true)); rbil.Add(Yazi("Her vuruş tek başparmakla nasıl yapılır, mükemmel vuruş nasıl gelir.", 13, SOLUK)); rs.Add(rbil);
            var rd = YaziDugme("Aç", 48, KART, BEJ, () => RehberAc(Ekran.Ayarlar)); rd.style.minWidth = Pt(96); rd.style.flexShrink = 0; rs.Add(rd); gv.Add(rs);
            var ks = Kutu(true); ks.style.marginTop = Pt(12);
            var kbil = Kutu(); kbil.style.flexGrow = 1; kbil.style.flexShrink = 1; kbil.style.flexBasis = 0; kbil.style.marginRight = Pt(10);
            kbil.Add(Yazi("Koç ipuçları", 16, BEJ, true)); kbil.Add(Yazi("Maçta yeri gelince bir kez çıkan ipuçlarını yeniden göster.", 13, SOLUK)); ks.Add(kbil);
            var kd = YaziDugme("Sıfırla", 48, KART, BEJ, () => { Hud.KocSifirla(); Kur(); }); kd.style.minWidth = Pt(96); kd.style.flexShrink = 0; ks.Add(kd); gv.Add(ks);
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
            var rb = YaziDugme("Vuruş rehberi", 48, KART, BEJ, () => RehberAc(Ekran.Duraklat)); rb.style.marginTop = Pt(10); kt.Add(rb);
            var not = Yazi("Çıkarsan ya da yeniden başlatırsan bu maçtan ödül almazsın.", 13, SOLUK); not.style.marginTop = Pt(8); not.style.whiteSpace = WhiteSpace.Normal; not.style.unityTextAlign = TextAnchor.MiddleCenter; kt.Add(not);
            bool az = Kamera.HareketAzalt; var sat = Kutu(true); sat.style.marginTop = Pt(16); sat.style.alignItems = Align.Center;
            var yz = Yazi("Hareketi azalt", 16, BEJ, true); yz.style.flexGrow = 1; sat.Add(yz);
            var dg = YaziDugme(az ? "Açık" : "Kapalı", 44, az ? SARI : KART, az ? LAC : BEJ, () => { Kamera.HareketAzaltAyarla(!Kamera.HareketAzalt); Kur(); }); dg.style.minWidth = Pt(96); sat.Add(dg);
            kt.Add(sat); kok.Add(kt);
        }

        // ---------- vuruş rehberi (2026-12-13) ----------
        // yasin: "İki oyunda da temel olay şu tek elle oynanabilirlik, tüm vuruş tiplerini bir şekilde yapabilmek ve bunu tutarlı
        // şekilde yapmak, muhteşem vuruşu nasıl yapacağını bilebilmeli oyuncu". Oyun her vuruşu tek başparmakla verir
        // (VurusTablo.Hareket) ama kural yalnız ilk maç ipuçlarında ve etiketlerde görünüyordu. Rehber hepsini bir yerde gösterir:
        // her tür için çizilmiş küçük bir kaydırma şeması (başlangıç noktası = parmağın bastığı yer, çizgi = yol, uzunluk ve
        // yazı = hız), servis, file oyunu ve mükemmel vuruşun koşulu. Metinler Core kuralının aynısıdır; eşik değişirse burası da.
        // Duraklat'tan açılınca maçın üstünde katman kalır (kamera maçta), Geri duraklat ekranına döner.
        Ekran rehberGeri = Ekran.Ana;
        public void RehberAc(Ekran geri) { rehberGeri = geri == Ekran.Rehber ? Ekran.Ana : geri; Ac(Ekran.Rehber); }
        // Kaydırma şeması: kare içinde parmak noktası ve yol çizgisi. (dx, dy) birim yön (y aşağı), boy 0..1 kare oranı.
        // boy 0 = dokunma (yalnız nokta, çevresinde halka).
        static VisualElement Jest(float dx, float dy, float boy, bool hizli)
        {
            const float K = 64f; var kare = Kutu(); kare.style.width = kare.style.height = Pt(K); kare.style.flexShrink = 0; Kose(kare, 14);
            kare.style.backgroundColor = new Color(1, 1, 1, .06f); Cerceve(kare, 1, new Color(1, 1, 1, .1f));
            float l = Mathf.Sqrt(dx * dx + dy * dy); if (l < 1e-3f) { dx = 0f; dy = -1f; l = 1f; } dx /= l; dy /= l;
            float yol = boy * (K - 20f), bx = K * .5f - dx * yol * .5f, by = K * .5f - dy * yol * .5f;
            if (boy > 0f)
            {
                float kal = hizli ? 6f : 4f;
                var c = Kutu(); c.style.position = Position.Absolute; c.style.left = Pt(bx); c.style.top = Pt(by - kal * .5f); c.style.width = Pt(yol); c.style.height = Pt(kal);
                c.style.backgroundColor = hizli ? TOPRAK : SARI; Kose(c, kal * .5f);
                c.style.transformOrigin = new TransformOrigin(Length.Percent(0), Length.Percent(50), 0f);
                c.style.rotate = new Rotate(new Angle(Mathf.Atan2(dy, dx) * Mathf.Rad2Deg, AngleUnit.Degree)); kare.Add(c);
                // Uç: yolun bittiği yerde küçük açık nokta (parmağın kalktığı yer).
                float ex = bx + dx * yol, ey = by + dy * yol; var u = Kutu(); u.style.position = Position.Absolute; u.style.width = u.style.height = Pt(10);
                u.style.left = Pt(ex - 5f); u.style.top = Pt(ey - 5f); Kose(u, 5); u.style.backgroundColor = hizli ? TOPRAK : SARI; kare.Add(u);
            }
            else { var h = Kutu(); h.style.position = Position.Absolute; h.style.width = h.style.height = Pt(30); h.style.left = h.style.top = Pt(K * .5f - 15f); Kose(h, 15); Cerceve(h, 2, new Color(BEJ.r, BEJ.g, BEJ.b, .5f)); kare.Add(h); }
            var p = Kutu(); p.style.position = Position.Absolute; p.style.width = p.style.height = Pt(16); p.style.left = Pt(bx - 8f); p.style.top = Pt(by - 8f);
            Kose(p, 8); p.style.backgroundColor = BEJ; kare.Add(p);
            return kare;
        }
        static void RehberSatir(VisualElement kap, VisualElement sema, string ad, string ne, string sonuc)
        {
            var s = Kutu(true); s.style.marginTop = Pt(10); s.style.alignItems = Align.FlexStart;
            s.Add(sema); var b = Kutu(); b.style.marginLeft = Pt(12); b.style.flexGrow = 1; b.style.flexShrink = 1; b.style.flexBasis = 0;
            b.Add(Yazi(ad, 17, BEJ, true)); var n = Yazi(ne, 15, BEJ); n.style.marginTop = Pt(2); b.Add(n);
            if (sonuc != null) { var r = Yazi(sonuc, 13, SOLUK); r.style.marginTop = Pt(2); b.Add(r); }
            s.Add(b); kap.Add(s);
        }
        static void RehberBolum(VisualElement kap, string baslik)
        { var b = Yazi(baslik, 13, SARI, true); b.style.marginTop = Pt(18); kap.Add(b); }
        static void RehberMetin(VisualElement kap, string s)
        { var l = Yazi(s, 15, BEJ); l.style.marginTop = Pt(6); kap.Add(l); }
        void RehberKur()
        {
            kok.style.backgroundColor = new Color(KOYU.r, KOYU.g, KOYU.b, .82f);
            var kt = Kutu(); Cam(kt, .97f); Kose(kt, 22); Dolgu(kt, 16, 16); kt.style.marginLeft = kt.style.marginRight = Pt(12); kt.style.marginTop = Pt(10); kt.style.marginBottom = Pt(10);
            kt.style.flexGrow = 1; kt.style.flexShrink = 1; govde = kt;
            var ust = Kutu(true); ust.style.justifyContent = Justify.SpaceBetween;
            ust.Add(Baslik("Vuruş rehberi", 26, BEJ));
            var geri = YaziDugme("Geri", 44, KART, BEJ, () => Ac(rehberGeri), 16); geri.style.minWidth = Pt(88); ust.Add(geri); kt.Add(ust);
            var alt = Yazi("Her vuruş tek başparmakla, ekranın her yerinden. Aynı hareket her seferinde aynı vuruşu verir.", 15, SOLUK); alt.style.marginTop = Pt(4); kt.Add(alt);
            var sv = new ScrollView(ScrollViewMode.Vertical); sv.style.flexGrow = 1; sv.style.flexShrink = 1; sv.style.marginTop = Pt(6);
            sv.horizontalScrollerVisibility = ScrollerVisibility.Hidden; sv.verticalScrollerVisibility = ScrollerVisibility.Hidden; kt.Add(sv);
            var c = sv.contentContainer;

            RehberBolum(c, "VURUŞLAR");
            RehberSatir(c, Jest(0f, 0f, 0f, false), "Güvenli", "Ekrana dokun.", "Orta hızda, fileyi rahat geçen top. Zor topta ilk dostun.");
            RehberSatir(c, Jest(.25f, -1f, .75f, false), "Topspin", "Rakibe doğru orta hızda kaydır.", "Yüksek kavisli, derine düşen ve sekince öne fırlayan top.");
            RehberSatir(c, Jest(.15f, -1f, 1f, true), "Sert", "Rakibe doğru çok hızlı kaydır.", "En hızlı düz top. Filenin hemen üstünden geçer, ıskalama payı az.");
            RehberSatir(c, Jest(.2f, 1f, .7f, false), "Slice", "Aşağı doğru kaydır.", "Alçak süzülen kesik top. Rakibi eğilmeye zorlar, zamanı kazandırır.");
            RehberSatir(c, Jest(0f, -1f, .3f, false), "Drop", "Kısa ve yavaş kaydır.", "Top filenin dibine düşer ve ölür. Arkadaki rakibe karşı.");
            RehberSatir(c, Jest(0f, -1f, 1f, false), "Lob", "Rakibe doğru uzun ve yavaş kaydır.", "Top yükselir, filedeki rakibin başının üstünden derine iner.");
            RehberSatir(c, Jest(-.7f, -1f, .75f, false), "Yön", "Kaydırmanın sağa ya da sola eğimi nişandır.", "Sola eğik kaydırma topu sola, düz kaydırma ortaya yollar.");

            RehberBolum(c, "FİLEDE");
            RehberSatir(c, Jest(.25f, -1f, .75f, false), "Vole", "Top sekmeden önce aynı kaydırmalardan birini yap.", "Fileye yakın, sekmeden vurulan kısa ve hızlı top. Drop ve lob filede de olur.");
            RehberSatir(c, Jest(0f, -1f, 1f, true), "Smaç", "Başının üstündeki yüksek topa hızlı kaydır.", "En sert vuruş. Rakip lob atınca top düşmeden ya da yüksek sekince vur.");

            RehberBolum(c, "SERVİS");
            RehberSatir(c, Jest(0f, 0f, 0f, false), "1. Bas", "Parmağını ekrana bas: top havalanır.", "Kaydırmadan bırakırsan güvenli servis olur.");
            RehberSatir(c, Jest(.2f, -1f, .8f, false), "2. Tepede kaydır", "Top en yükseğe çıktığı an rakibe doğru kaydır.", "Tepede vurulan servis mükemmel olur: daha hızlı ve isabetli.");
            RehberSatir(c, Jest(1f, -.3f, .8f, false), "Slice servis", "İlk serviste yana kaydır.", "Top sekince yana kaçar ve rakibi kortun dışına çeker. İkinci servis kendiliğinden kick olur.");

            RehberBolum(c, "MÜKEMMEL VURUŞ");
            RehberMetin(c, "Top sana gelirken etrafında bir halka daralır. Halka topa kapandığı an parmağını kaldır: vuruş Mükemmel olur, daha hızlı ve daha isabetli gider.");
            RehberMetin(c, "Erken yazarsa biraz bekle, Geç yazarsa daha önce kaydır. Uzandın ya da Koşarken yazarsa topun yanına daha erken git: dengesiz vuruş mükemmel olmaz.");
            RehberMetin(c, "Her vuruş alttaki güç çubuğunu doldurur, mükemmel vuruş çok daha fazla. Çubuk dolunca ilk sert vuruşun ya da smaçın Süper vuruş olur.");
            RehberMetin(c, "Aynı vuruşu hep aynı yere atarsan rakip okumaya başlar. Yönü ya da vuruşu değiştir.");
            var son = Kutu(); son.style.height = Pt(8); c.Add(son);
            kok.Add(kt);
        }

        // ---------- maç sonu ödül ----------
        void OdulKur()
        {
            kok.style.backgroundColor = new Color(KOYU.r, KOYU.g, KOYU.b, .72f); kok.style.justifyContent = Justify.Center;
            var I = Kayit.I; var o = odul;
            var kt = Kutu(); Cam(kt, .97f); Kose(kt, 22); Dolgu(kt, 20, 18); kt.style.marginLeft = kt.style.marginRight = Pt(16); govde = kt;
            // 2026-12-13 (oyun dili): dev başlık (GALİBİYET / ŞAMPİYON / MAĞLUBİYET), altında SEN skor RAKİP satırı.
            if (kariyer.kupaAldi) { var ks_ = Simge("simge_kupa", 44, SARI); ks_.style.alignSelf = Align.Center; ks_.style.marginBottom = Pt(4); kt.Add(ks_); }
            var b = Baslik(kariyer.kupaAldi ? "ŞAMPİYON" : o.kazandi ? "GALİBİYET" : "MAĞLUBİYET", 44, o.kazandi ? SARI : BEJ); b.style.unityTextAlign = TextAnchor.MiddleCenter; kt.Add(b);
            var sr = Kutu(true); sr.style.justifyContent = Justify.Center; sr.style.marginTop = Pt(8);
            sr.Add(Madalyon("SEN", TOPRAK, LAC, 40, o.kazandi));
            var sk = Baslik(odulSkor, 34, BEJ); sk.style.marginLeft = sk.style.marginRight = Pt(14); sk.style.whiteSpace = WhiteSpace.NoWrap; sr.Add(sk);
            sr.Add(Madalyon(rakip.Length > 0 ? Ust(rakip.Substring(0, 1)) : "?", RAKIP_RENK, LAC, 40, !o.kazandi)); kt.Add(sr);
            // Kariyer satırı: ne oldu ve sırada ne var (yazıyla).
            string ks = odulTurnuva.Length == 0 ? "" : kariyer.kupaAldi ? odulTurnuva + " kupası senin" + (kariyer.sonrakiAcildi ? ". Yeni turnuva açıldı: " + Kayit.K.Simdi.ad : "")
                : kariyer.elendi ? odulTurnuva + " " + odulTur.ToLowerInvariant() + " turunda elendin. Turnuva baştan başlar." : odulTur + " geçildi. Sırada " + Kariyer.TUR_AD[Kayit.K.tur].ToLowerInvariant() + ".";
            if (ks.Length > 0) { var kl = Yazi(ks, 14, kariyer.kupaAldi ? SARI : SOLUK, kariyer.kupaAldi); kl.style.unityTextAlign = TextAnchor.MiddleCenter; kl.style.whiteSpace = WhiteSpace.Normal; kl.style.marginTop = Pt(4); kt.Add(kl); }
            var ara = Kutu(); ara.style.height = Pt(12); kt.Add(ara);
            var bs = Kutu(true); bs.style.justifyContent = Justify.SpaceBetween; bs.Add(Yazi("", 13, SOLUK));
            var sagBas = Kutu(true); var x1 = Yazi("XP", 13, SOLUK, true); x1.style.width = Pt(56); x1.style.unityTextAlign = TextAnchor.MiddleRight; var t1 = Yazi("Top", 13, SOLUK, true); t1.style.width = Pt(56); t1.style.unityTextAlign = TextAnchor.MiddleRight; sagBas.Add(x1); sagBas.Add(t1); bs.Add(sagBas); kt.Add(bs);
            Kalem(kt, o.kazandi ? "Galibiyet" : "Maçı tamamladın", o.xpMac, o.topMac);
            Kalem(kt, o.sayi + " sayı", o.xpSayi, o.topSayi);
            if (o.xpBeceri > 0 || o.topBeceri > 0) Kalem(kt, "Beceri: " + o.ace + " ace, " + o.mukemmel + " mükemmel", o.xpBeceri, o.topBeceri);
            if (o.topGun > 0) Kalem(kt, "Günün ilk galibiyeti", 0, o.topGun);
            if (o.topSeviye > 0) Kalem(kt, "Seviye ödülü", 0, o.topSeviye);
            if (kariyer.ekTop > 0) Kalem(kt, kariyer.kupaAldi ? "Kupa ve " + odulTur.ToLowerInvariant() : odulTur + " galibiyeti", 0, kariyer.ekTop);
            var cz = Kutu(); cz.style.height = Pt(1); cz.style.backgroundColor = new Color(1, 1, 1, .14f); cz.style.marginTop = Pt(6); cz.style.marginBottom = Pt(6); kt.Add(cz);
            Kalem(kt, "Toplam", o.xp, o.top + o.topSeviye + kariyer.ekTop, true);
            // Seviye çubuğu
            int var_, gerek; I.SeviyeIci(out var_, out gerek);
            var sv = Kutu(true); sv.style.justifyContent = Justify.SpaceBetween; sv.style.marginTop = Pt(14);
            sv.Add(Yazi(o.seviyeSonra > o.seviyeOnce ? "Seviye atladın: Seviye " + o.seviyeSonra : "Seviye " + o.seviyeSonra, 15, o.seviyeSonra > o.seviyeOnce ? SARI : BEJ, true));
            sv.Add(Yazi(var_ + " / " + gerek + " XP", 13, SOLUK)); kt.Add(sv);
            var c = Cubuk(gerek > 0 ? (float)var_ / gerek : 1f, 8, SARI); c.style.marginTop = Pt(6); kt.Add(c);
            // Seviye atlandıysa o seviyelerde açılanlar (2026-12-12): parça ve yetenek kapısı, adıyla. Oyuncu ne kazandığını görür.
            if (o.seviyeSonra > o.seviyeOnce)
            {
                var ac = Kutu(true); ac.style.flexWrap = Wrap.Wrap; ac.style.marginTop = Pt(10);
                for (int sv_ = o.seviyeOnce + 1; sv_ <= o.seviyeSonra; sv_++) AcilanlarEkle(ac, sv_, true);
                if (ac.childCount > 0) { var ab = Yazi("Yeni açılanlar", 13, SOLUK, true); ab.style.marginTop = Pt(10); kt.Add(ab); kt.Add(ac); }
            }
            // Birincil: BİR MAÇ DAHA (sıradaki maç doğrudan başlar; Birdie ile aynı). İkincil: ana menü (yükseltme, dükkan).
            var dv = Dugme(60, TOPRAK, () => { if (DevamIstendi != null) DevamIstendi(); if (OynaIstendi != null) OynaIstendi(); }); dv.style.marginTop = Pt(18);
            var dl = Baslik("BİR MAÇ DAHA", 24, LAC); dl.style.whiteSpace = WhiteSpace.NoWrap; dv.Add(dl); kt.Add(dv);
            var am = YaziDugme("Ana menü", 48, new Color(0, 0, 0, 0), BEJ, () => { if (DevamIstendi != null) DevamIstendi(); }, 15); am.style.marginTop = Pt(8); Cerceve(am, 1.5f, new Color(1, 1, 1, .22f)); kt.Add(am);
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
