// Graybox oynanabilir katman: sahne koddan kurulur (Birdie GameRoot.Boot/Awake yaklaşımı), Core maçı sürülür.
// Kare sırası (2026-12-08): girdi → match.Update(dt) → görünümler → olaylar (His) → HUD. Olay tamponu (ev[0..evN)) yalnız
// son Update'ten sonra geçerli olduğu için His ve HUD aynı karede, Update'in hemen ardından okur.
// Time.timeScale'e dokunulmaz: ağır çekimi Core kendi saatine uygular (zamanK); görünüm gerçek süreyle akar.
// dt sınırı .05 sn: uzun takılmada top ışınlanmasın (Core ayrıca 1/240'lık sabit adıma böler).
// Kamera (2026-12-10): konum/FOV'u yalnız Kamera yazar (taban poz Kadraj, sapmalar Kamera yönetmeni); His.Sarsinti oraya geçer.
// Hareketi azalt tek anahtar: Kamera.HareketAzalt (PlayerPrefs) Awake'te His.hareketAzalt'a da yazılır.
using TennisSmash.Core;
using UnityEngine;

namespace TennisSmash.Game
{
    public partial class GameRoot : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot() { if (FindFirstObjectByType<GameRoot>() == null) new GameObject("TennisSmash").AddComponent<GameRoot>(); }

        Camera cam; Match match; CourtView kort; BallView top; PlayerView ben, rakip; His his; Hud hud; Acilis acilis; VurusOnizle onizle; AntrenmanView antV; readonly NefesGosterge nefesG = new NefesGosterge();
        public static System.Action<Match> Bot;
        public Match Mac { get { return match; } }
        // Menü (2026-12-10, yasin: "A B A şeklinde ilerle, level tenis coin kazanımı ve level kazanımı dinamiklerini de kur"):
        // akış Açılış → Ana ekran → Oyna → maç → maç sonu ödül → Ana ekran. Menü açıkken maç saati durur, dokunuş maça gitmez,
        // kamerayı Menu sürer (oyuncumun önü). Ödül maç biter bitmez bir kez hesaplanıp yazılır (Kayit).
        Menu menu; bool odulVerildi, gorevYazildi; int uzunYazilan; public Menu Men { get { return menu; } }
        public Camera Cam { get { return cam; } }
        public PlayerView Ben { get { return ben; } }
        public AntrenmanView AntV { get { return antV; } }   // ekran turu: antrenmanda makine ve hedef halkası etkin mi (2026-12-23)   // 2026-12-22: ekran turu desen ölçümü ve parça resmi (EsyaFoto)
        public void Giydir(int[] parca)
        {
            if (ben == null) return;
            ben.KisiKur(Kayit.kisi); ben.Giy(Cozumle(parca));   // gövde kıyafetten önce: yeni model boyasız gelir
            sevincNo = Kayit.Sira(parca[(int)Kategori.Sevinc]);
        }
        int sevincNo;
        // Parça kimliklerinden giyilen görünüş (2026-12-22, Core/Katalog.cs): desen, üç renk, Efsane parlaklığı. Rakette boş ikinci ve
        // üçüncü renk eski görünüşü verir (koyu boğaz #14213D, beyaz kordaj).
        public static Gorunus Cozumle(int[] parca)
        {
            Parca f = Kayit.P[parca[(int)Kategori.Forma]], s = Kayit.P[parca[(int)Kategori.Sort]], r = Kayit.P[parca[(int)Kategori.Raket]];
            return new Gorunus
            {
                forma = Kit.Hex(f.renk), forma2 = Kit.Hex(f.renk2 ?? f.renk), forma3 = Kit.Hex(f.renk3 ?? f.renk2 ?? f.renk), formaDesen = f.desen, formaParlak = f.sinif == Katalog.EFSANE,
                sort = Kit.Hex(s.renk), sort2 = Kit.Hex(s.renk2 ?? s.renk), sort3 = Kit.Hex(s.renk3 ?? s.renk2 ?? s.renk), sortDesen = s.desen, sortParlak = s.sinif == Katalog.EFSANE,
                ayakkabi = Kit.Hex(Kayit.P[parca[(int)Kategori.Ayakkabi]].renk), bant = Kit.Hex(Kayit.P[parca[(int)Kategori.Bant]].renk),
                cerceve = Kit.Hex(r.renk), bogaz = Kit.Hex(r.renk2 ?? "#14213D"), kordaj = Kit.Hex(r.renk3 ?? "#FFFFFF"), raketParlak = r.sinif == Katalog.EFSANE,
                formaSkin = Skin.Anahtar(parca[(int)Kategori.Forma]), sortSkin = Skin.Anahtar(parca[(int)Kategori.Sort]), raketSkin = Skin.Anahtar(parca[(int)Kategori.Raket]), ayakkabiSkin = Skin.Anahtar(parca[(int)Kategori.Ayakkabi]), bantSkin = Skin.Anahtar(parca[(int)Kategori.Bant]),
                bas = Aks(parca, Kategori.Bas), goz = Aks(parca, Kategori.Goz), bilek = Aks(parca, Kategori.Bilek), kulak = Aks(parca, Kategori.Kulak),
            };
        }
        static Aksesuar Aks(int[] parca, Kategori k) { if ((int)k >= parca.Length) return new Aksesuar(); var p = Kayit.P[parca[(int)k]]; return new Aksesuar { model = p.kat == k ? p.model : null, r1 = Kit.Hex(p.renk), r2 = Kit.Hex(p.renk2 ?? p.renk), r3 = Kit.Hex(p.renk3 ?? p.renk2 ?? p.renk) }; }
        public void His_Satin() { if (his != null) his.Satin(); }
        internal static int Tohum = -1;   // yalnız çekim turu (VideoTuru -tssahne ses): aynı maç iki derlemede de aynı oynansın
        public void His_Tik() { if (his != null) his.Tik(); }   // menü dokunuşu (2026-12-11): kısa ses + hafif titreşim
        // 2026-12-19 (adlı kadro): menüde tam ad ve karşılaşma geçmişi; kariyer dışı (ZeminSec) maçta kadro sırası -1.
        string Siradaki() { menu.rakip = match.stil.TamAd; menu.rakipNo = match.stil.tamAd.Length > 0 && match.stil.tamAd == Kayit.K.SimdiRakip.tamAd ? Kayit.K.SimdiRakipNo : -1; menu.zemin = match.zemin.ad; menu.ipucu = match.stil.ipucu; return Dil.F("{0} · {1} kort", Dil.T(match.stil.ad), Dil.Zemin(match.zemin.ad)); }
        void Oyna()
        {   // Yetenek menüde değişmiş olabilir: maç aynı kort ve rakiple, güncel kademelerle yeniden kurulur (kort yeniden kurulmaz).
            Reklam.Hazirla();   // 2026-12-22: maç sonunda teklif edilebilecek video (SDK yokken boş)
            antAyar = null; MacKur(); odulVerildi = false; menu.Kapat(); hud.Goster(true); hud.Duyuru(MacDuyuru());
        }
        // Maç başı duyurusu: rakibin ipucu. İlk maçta (2026-12-28, Core/Tempo.cs) rakibin şimdilik yavaş olduğu baştan söylenir.
        string MacDuyuru() { string td = Kayit.I.mac == 0 && !Kayit.gecici ? Tempo.Durum(Kayit.K.tempo, Zorluk.Kip) : ""; return td.Length > 0 ? td : match.stil.ipucu; }
        void Devam() { if (arkadas != null) { if (CanliMacta) CanliKapat(); ArkadasBitir(); return; } if (kupaNo >= 0) { KupaBitir(); return; } YeniMac(); menu.siradaki = Siradaki(); menu.Ac(Menu.Ekran.Ana); hud.Goster(false); if (Kayit.I.mac >= 2) Reklam.Baslat(); }
        // Duraklat (2026-12-12, yasin: "durdurma ekranı yok, maçtan çıkamıyoruz"): maç saati durur (menü açıkken Update maçı
        // sürmez), kamera olduğu yerde kalır. Devam: kaldığı yerden. Yeniden başlat: aynı rakip ve kort, sıfırdan. Çık: ana
        // ekran, aynı maç sırada kalır; ikisinde de ödül yazılmaz. Uygulama arka plana gidince de duraklar (telefon çalarsa sayı kaybolmasın).
        bool durYut;
        public bool MacSuruyor { get { return match != null && match.faz != Faz.Bitti && menu != null && !menu.Acik && !AcilisAcik; } }
        public void Duraklat()
        {
            if (!MacSuruyor) return;
            menu.duraklatAnt = match.Antrenman;
            menu.duraklatTablo = null; menu.duraklatKort = Dil.F("{0} kort", Dil.Zemin(match.zemin.ad));
            if (match.Antrenman) menu.duraklatSkor = Dil.F("{0} · {1} kort", AntKayit.Baslik(antAyar), Dil.Zemin(match.zemin.ad));
            else { var sk = match.skor; bool tb = sk.TieBreakMi; menu.duraklatSkor = Dil.F("Sen {0} – {1} {2} · {3} kort", tb ? sk.TieBreakPuan(0) : sk.SetOyunu(0), tb ? sk.TieBreakPuan(1) : sk.SetOyunu(1), Dil.T(match.stil.ad), Dil.Zemin(match.zemin.ad));
                menu.duraklatTablo = new[] { Dil.T("Sen"), sk.SetOyunu(0).ToString(), tb ? sk.TieBreakPuan(0).ToString() : Hud.PuanAd(sk.EkranIndeksi(0)), Dil.T(match.stil.TamAd), sk.SetOyunu(1).ToString(), tb ? sk.TieBreakPuan(1).ToString() : Hud.PuanAd(sk.EkranIndeksi(1)) }; }
            menu.duraklatCanli = CanliMacta; menu.Ac(Menu.Ekran.Duraklat);
            hud.Goster(false); hud.DurGoster(false);   // 2026-12-26: maç göstergesi panelin altından görünmez (skor başlıkla çakışıyordu); Surdur geri açar
            his.Tik();   // canlı maçta maç sürer (GameRoot.Canli.cs)
        }
        void Surdur() { menu.Kapat(); hud.Goster(true); }
        // Ekran okuyucuya skor: set, oyun ya da tie-break puanı, tek cümle.
        string SkorOku() { if (match.Antrenman) return Dil.T(AntKayit.Baslik(antAyar)); var sk = match.skor; if (sk.TieBreakMi) return Dil.F("Sen {0}, {1} {2}", sk.TieBreakPuan(0), Dil.T(match.stil.ad), sk.TieBreakPuan(1)); return Dil.F("Oyunlar {0}, {1}. Puan: sen {2}, {3} {4}", sk.SetOyunu(0), sk.SetOyunu(1), Hud.PuanAd(sk.EkranIndeksi(0)), Dil.T(match.stil.ad), Hud.PuanAd(sk.EkranIndeksi(1))); }
        void Yeniden() { if (CanliMacta) { CanliRovans(); return; } MacKur(); menu.Kapat(); hud.Goster(true); hud.Duyuru(antAyar != null ? AntDuyuru(antAyar) : match.stil.ipucu); }
        void Cik() { if (arkadas != null) { if (CanliMacta) CanliKapat(); MacKur(); ArkadasBitir(); return; } if (kupaNo >= 0) { MacKur(); KupaBitir(); return; } bool ant = antAyar != null; antAyar = null; MacKur(); if (ant) { menu.Ac(Menu.Ekran.Antrenman); hud.Goster(false); return; } menu.siradaki = Siradaki(); menu.Ac(Menu.Ekran.Ana); hud.Goster(false); }
        void OnApplicationPause(bool durdu) { CanliArka(durdu); if (durdu) { if (kfaz == KlipFaz.Oynuyor) KlipIptal(); if (!CanliMacta) Duraklat(); Kayit.DiskeYaz(KayitBos); } }
        // Telefonun yazı boyu ya da Hareketi azalt ayarı arka plandayken değişmiş olabilir (2026-12-26).
        void OnApplicationFocus(bool odak) { if (odak) AyarYenile(); }
        public void AyarYenile() { if (!Yerel.AyarOku()) return; His.hareketAzalt = Kamera.HareketAzalt; if (menu != null) menu.AyarDegisti(); }
        void OnApplicationQuit() { Kayit.DiskeYaz(false); }
        // iCloud'dan gelen kaydın uygulanabileceği an (2026-12-20): menü açık ve maçın üstüne açılan bir panel değil (duraklat, maç
        // sonu, maçtan açılan rehber). Süren maçın turnuvası ve turu maç ortasında değişmesin.
        bool KayitBos { get { return menu != null && menu.Acik && !menu.Katman; } }
        float bulutYokla;
        void BulutDegisti() { if (menu != null) menu.Yenile(); Giydir(Kayit.giyili); OyunMerkezi.Gonder(); }
        const float DOLGU = .8f, DOLGU_KAYBEDEN = .95f; Light dolgu;
        void CekimIsik() { bool a = kamera.Cekim != SonPlan.Genel; if (dolgu.enabled != a) dolgu.enabled = a; if (!a) return;
            bool k = kamera.Cekim == SonPlan.Kaybeden;   // kaybedenin yüzü tam gölgede (güneş arkasından): ışık daha güçlü ve daha karşıdan
            dolgu.intensity = Mathf.Lerp(k ? DOLGU_KAYBEDEN : DOLGU, .3f, 1.4f * Vector3.Dot(gunes.transform.forward, cam.transform.forward)); /* güneş zaten karşıdan vuruyorsa dolgu kısılır (toprakta kaybedenin yüzü patlıyordu, r190) */ dolgu.transform.rotation = cam.transform.rotation * Quaternion.Euler(k ? 14f : 22f, k ? -8f : -28f, 0f); }   // kameranın sağ üstünden
        Kamera kamera; bool sonAzalt; Light gunes; int macSayisi;
        int sonAci = -1;   // 2026-12-17: son kurulan kamera açısı (Kadrajla)
        public Kamera Kam { get { return kamera; } }
        public NefesGosterge NefesG { get { return nefesG; } }
        public Hud HudG { get { return hud; } }   // ekran turu (2026-12-17, uzun ralli bandı)
        public His HisG { get { return his; } }
        readonly Girdi girdi = new Girdi();
        Rect sonGuvenli; int sonW, sonH;

        void Awake()
        {
            Yerel.AyarOku();   // 2026-12-26: telefonun yazı boyu ve Hareketi azalt ayarı (Game/Yerel.cs)
            DilSecim.Kur();   // 2026-12-18: dil ilk metinden önce (telefonun dili ya da Ayarlar'daki seçim)
            // 120 Hz (2026-12-13, fikir turu 6. madde: dokunuş gecikmesi yarıya iner). iOS hedefi cihazın en yükseğine kırpar: 60 Hz
            // ekranda 60, ProMotion'da 120. iPhone'da 120'ye izin için Info.plist'e CADisableMinimumFrameDurationOnPhone gerekir
            // (CiBuild.PlistSifreleme + Fastfile yazar). Core sabit 1/240 adımla ilerlediği için fizik kare hızından bağımsızdır.
            Application.targetFrameRate = 120; Screen.sleepTimeout = SleepTimeout.NeverSleep;
            // Sahnede başka kamera/ışık varsa kapat (boş Demo sahnesi beklenir; elle eklenen nesne kadrajı bozmasın).
            foreach (var c in FindObjectsByType<Camera>(FindObjectsSortMode.None)) if (c.transform.root != transform) c.gameObject.SetActive(false);
            foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None)) if (l.transform.root != transform) l.gameObject.SetActive(false);
            var cg = new GameObject("kamera"); cg.transform.SetParent(transform, false); cam = cg.AddComponent<Camera>(); cg.AddComponent<AudioListener>();
            cam.clearFlags = CameraClearFlags.SolidColor; cam.nearClipPlane = .3f; cam.farClipPlane = 90f;
            His.hareketAzalt = Kamera.HareketAzalt; kamera = Kamera.Kur(cam);
            // Tek yönlü ışık: önden-yandan, gölge yumuşak; oyuncunun gölgesi sağa-arkaya düşer, vuruş yayı okunur.
            var lg = new GameObject("isik"); lg.transform.SetParent(transform, false); var sun = lg.AddComponent<Light>(); sun.type = LightType.Directional; gunes = sun;
            // Maç sonu çekiminin dolgu ışığı (2026-12-22, Game/SonCekim.cs): güneş çoğu kortta oyuncunun arkasından gelir, yakın planda
            // yüz gölgede kalırdı. Yalnız çekim açıkken yanar; ForceVertex: ek çizim geçişi ve gölge yok (küresel harmoniğe katılır).
            var dg = new GameObject("dolgu_isigi"); dg.transform.SetParent(transform, false); dolgu = dg.AddComponent<Light>(); dolgu.type = LightType.Directional;
            dolgu.renderMode = LightRenderMode.ForceVertex; dolgu.shadows = LightShadows.None; dolgu.color = new Color(1f, .95f, .88f); dolgu.intensity = DOLGU; dolgu.enabled = false;
            // Gün batımı ışığı (2026-12-08, yasin: atmosfer; açılış görseli): güneş solda ve alçakta (28°), sıcak renk; gölgeler sağa ve
            // kameraya doğru uzar. Ortam ışığı soğuk mor-lacivert: gölgeler siyaha değil akşam mavisine döner. İlk turda (r3) düz beyaz
            // ışık + yüksek ortam toprağı soluk pembe gösteriyordu (yayılan > 1). Top gölgesi ışıktan bağımsızdır (BallView lekesi, dik iner).
            sun.color = new Color(1f, .78f, .56f); sun.intensity = 1.5f; sun.shadows = LightShadows.Soft; sun.shadowStrength = .42f;
            lg.transform.rotation = Quaternion.LookRotation(new Vector3(.83f, -.47f, -.30f));
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat; RenderSettings.ambientLight = new Color(.30f, .28f, .40f);
            QualitySettings.shadowDistance = 75f;   // tribün ve ağaç gölgeleri de (kamera ~45 m uzağı görür)

            YeniMac(false);
            Color arka; kort = CourtView.Build(transform, match.zemin, out arka); cam.backgroundColor = arka;
            top = BallView.Build(transform); top.cam = cam;
            ben = PlayerView.Build(transform, 0, Kit.Hex("#F6F1E7")); rakip = PlayerView.Build(transform, 1, Kit.Hex("#14213D"));   // lacivert: toprak üstünde kırmızı kayboluyordu (açılıştaki rakip silüeti)
            RakipDurus();   // ilk maç rakip kurulmadan önce açıldı (YeniMac yukarıda)
            hud = Hud.Build(transform); onizle = VurusOnizle.Build(transform); antV = AntrenmanView.Build(transform);
            acilis = Acilis.Build(transform); acilis.Dokun = AcilisKapat;   // açılış perdesi: ilk dokunuşa kadar maç başlamaz
            his = His.Build(transform, cg.transform); his.kort = kort; his.hud = hud; his.cam = cam; his.onizle = onizle; his.top = top;
            hud.Ipucu(SonrakiIpucu()); hud.Rakip(match.stil.ad); Hava();
            Kayit.Yukle(); Kayit.Degisti = BulutDegisti; menu = Menu.Build(transform, this); menu.OynaIstendi = Oyna; menu.DevamIstendi = Devam; menu.SurdurIstendi = Surdur; menu.YenidenIstendi = Yeniden; menu.CikIstendi = Cik; menu.KariyerSecIstendi = KariyerSec; menu.AntrenmanIstendi = AntrenmanBasla; Menu.TikSes = His_Tik; Giydir(Kayit.giyili);
            Magaza.Degisti = menu.MagazaDegisti; Magaza.Verildi = t => His_Satin(); Magaza.Basla();   // 2026-12-22: işlem gözcüsü ve ürün listesi (ürün yoksa Dükkan'da bölüm yok)
            ErisimKopru.Kur(transform, () => AcilisAcik ? acilis.Kok : menu.Acik ? menu.Kok : null, SkorOku, Duraklat, () => MacSuruyor && !KlipAcik);   // 2026-12-26: VoiceOver (Game/Erisim.cs)
            OyunMerkezi.Giris();   // 2026-12-19: en az bir maç bitmişse, perde açıkken (maçta değil); ilk oyuncuya ilk maç sonunda
            BaglantiKur();   // 2026-12-23: tennissmash://kupa/… (GameRoot.Kupa.cs)
            KlipKur();   // 2026-12-19: sayı klibi (GameRoot.Klip.cs)
            Kadrajla();
        }

        public bool AcilisAcik { get { return acilis != null && acilis.Acik; } }
        public void AcilisKapat() { if (acilis != null && acilis.Acik) { acilis.Kapat(); KariyerUygula(); menu.siradaki = Siradaki(); menu.Ac(Menu.Ekran.Ana); hud.Goster(false); } }
        // Ekran turu: menüyü atlayıp maça gir.
        public void MacaGir() { if (menu.Acik) Oyna(); }

        // Üç zemin (2026-12-10, yasin: "var olan tüm çim, kum, sert zemin kortlar bulunsun"): menü gelene kadar her maç sıradaki
        // kortta oynanır (toprak, sert, çim), maç sonu ekranı sıradakini yazar. İlk açılış hep toprak (2026-12-08: simge ve
        // açılış görseli "gün batımı toprak kortu"; perde kalkınca aynı kort görünsün), bu yüzden sıra kaydedilmez.
        static readonly Surface[] ZEMINLER = { Surface.Toprak, Surface.Sert, Surface.Cim };
        int zeminSira;
        // Rakip sırası zeminle aynı adımda dönmesin (3 zemin × 3 rakip hep aynı eşleşirdi): her üç maçta bir rakip bir kayar.
        // 2026-12-13: kort ve rakip Kariyer'den (Core/Kariyer.cs: turnuva kortu, tur rakibi). İlk maç açılış görseli için hep toprak
        // ve Duvar; perde kalkınca kayıtlı kariyerin maçı kurulur (KariyerUygula). Ekran turu ZeminSec ile kortu kendisi seçer.
        Style stil = Style.Rakipler[0];
        string SonrakiIpucu() { return Dil.F("{0} · {1}\nOynamak için dokun", Dil.T(Kayit.K.Simdi.ad), Dil.T(Kariyer.TUR_AD[Kayit.K.tur])); }
        // Sahne (2026-12-20, yol haritası madde 17): turnuvanın kort görünümü ve ışığı (İstanbul, Gece, Salon); fizik zeminden.
        Sahne sahne = Sahne.Zemin;
        // Çizilen sahne (2026-12-23): sahnesi olmayan her çim maç da (arkadaş maçı gibi) çim turnuva kortunda oynanır; düz çim yalnız
        // menünün kulüp kortudur (menuKort, sahnesiz kurulur).
        bool duzCim; Sahne GorSahne { get { return sahne == Sahne.Zemin && !duzCim && match.zemin.id == "grass" ? Sahne.Cim : sahne; } }
        void KariyerUygula(bool kortHep = false)
        {
            var tn = Kayit.K.Simdi; int z = tn.zemin; bool kortDegisti = z != zeminSira || tn.sahne != sahne; zeminSira = z; sahne = tn.sahne; stil = Kayit.K.SimdiRakip;
            MacKur(); if ((kortHep || kortDegisti) && kort != null) KortKur(); else { hud.Rakip(match.stil.ad); }
            menu.turnuva = Kayit.K.Simdi.ad; menu.tur = Kariyer.TUR_AD[Kayit.K.tur];
        }
        // Kariyer ekranından açık bir turnuva seçildi: maç o turnuvanın ilk turuyla kurulur.
        public void KariyerSec(int t) { if (Kayit.K.Sec(t)) { Kayit.Kaydet(); KariyerUygula(); menu.siradaki = Siradaki(); menu.Ac(Menu.Ekran.Ana); } }

        void YeniMac(bool sonraki = true)
        {
            if (sonraki) { macSayisi++; KariyerUygula(true); return; }
            // Tohum zamandan (her maç farklı); Yardımlı, tek set tekler.
            MacKur();
            if (kort != null) KortKur();
        }

        // Rakibin bekleme duruşu (2026-12-17, yasin: "her rakip random şekilde dursun"): her maç dört tipten biri (alçak salınım,
        // atletik, dik-rahat, zıplayan). Benim oyuncum hep atletik. Maç tohumundan bağımsız: Core'un yazısı değişmez.
        void RakipDurus() { if (rakip != null) rakip.Durus(Random.Range(0, SporcuView.DURUS.Length)); }

        void MacKur()
        {
            // Görev defteri: bitmeden bırakılan maçın (Çık, Yeniden başlat) becerileri de sayılır, "kaçırılınca giden" olmasın;
            // maç ve galibiyet sayılmaz (maç sonu ödülüyle aynı kural). Antrenman ve hiç sayı oynanmamış maç sayılmaz.
            if (match != null && !gorevYazildi && !match.Antrenman && match.sayiAdet > 0) { Kayit.G.MacEkle(match, false, false, false); ArkadasKayit.TarzEkle(match); Kayit.Kaydet(); }
            gorevYazildi = false;
            odulVerildi = false; uzunYazilan = 0; if (hud != null) { hud.BantKapat(); hud.IpucuSil(); } if (his != null) his.EtiketKapat();   // önceki maçın yazıları
            // 2026-12-28 Rakip temposu (Core/Tempo.cs): kaybedince rakip yavaşlar, kazandıkça hızlanır. Dünya turu ve özel kupalar; arkadaş, canlı ve antrenman hiç.
            bool kariyerMaci = antAyar == null && arkadas == null && kupaNo < 0 && !Kayit.gecici && stil.tamAd.Length > 0 && stil.tamAd == Kayit.K.SimdiRakip.tamAd;
            var mStil = kariyerMaci || (kupaNo >= 0 && !Kayit.gecici) ? Tempo.Uygula(stil, Kayit.K.tempo, Zorluk.Kip) : stil;
            match = new Match(Tohum >= 0 ? Tohum : System.Environment.TickCount, CanliAyar() ?? new MatchOptions { kip = Zorluk.Kip, zemin = ZEMINLER[zeminSira], stil = mStil, yetenek = Kayit.I.KademeKopya(), skor = Kayit.K.SimdiBicim, ant = antAyar, final = kupaNo >= 0 ? Kariyer.FinalMi(Kayit.O.d[kupaNo].tur) : kariyerMaci && Kariyer.FinalMi(Kayit.K.tur), online = arkadas != null, degisimArasi = arkadas == null });   // kariyer biçimi: 2 oyunu ilk alan mini set, 40-40 altın puan (Kariyer.Bicim)
            antSet = 0;
            if (antAyar == null) match.KaydiBaslat(); KlipSifirla();   // 2026-12-19: sayı klibi için girdi kaydı (Core/SayiKlibi.cs)
            if (rakip != null) rakip.gameObject.SetActive(!match.Makineli);   // makine kiplerinde topu makine atar, rakip kortta yok
            RakipDurus();
        }

        // Antrenman (2026-12-17, yasin: "Antrenman modu da olmalı"; seçim top makinesi + hedefli drill + serbest ralli): aynı kort
        // ve rakiple, skorsuz ve ödülsüz (Core/Antrenman.cs maçı bitirmez, ödül bloğu Bitti'ye bağlı). Duraklat'taki Çık
        // Antrenman ekranına döner. Drill seti bitince en iyi puan cihaza yazılır; yeni rekor duyurulur.
        AntAyar antAyar; int antSet;
        public void AntrenmanBasla(AntAyar a)
        {
            antAyar = a; MacKur(); menu.Kapat(); hud.Goster(true);
            hud.Antrenman(AntKayit.Baslik(a)); hud.antRekor = a.kip == AntKip.Drill ? AntKayit.Rekor(a.karisik, a.tip) : -1;
            hud.Duyuru(AntDuyuru(a));
        }
        static string AntDuyuru(AntAyar a) { return a.kip == AntKip.Serbest ? "Serbest ralli: skor yok. Top kaçınca rakip yenisini atar." : AntKayit.Ipucu(a.karisik, a.tip); }
        void AntrenmanIzle()
        {
            if (antAyar == null || match.AntMod != AntKip.Drill || match.ant.setNo == antSet) return;
            antSet = match.ant.setNo;
            if (AntKayit.Kaydet(antAyar.karisik, antAyar.tip, match.ant.sonSetPuan)) { hud.antRekor = match.ant.sonSetPuan; hud.Duyuru(Dil.F("Yeni rekor: {0} puan", match.ant.sonSetPuan)); his.titresim.Titret(Tit.Basari); }
        }

        // Kort ve çevresi yalnız maç değişirken yeniden kurulur (maç sonu ekranının arkasında; rallide iş yok).
        void KortKur()
        {
            Destroy(kort.gameObject);
            Color arka; kort = CourtView.Build(transform, match.zemin, GorSahne, out arka); cam.backgroundColor = arka;
            his.kort = kort; hud.Ipucu(SonrakiIpucu()); hud.Rakip(match.stil.ad); hud.Duyuru(match.stil.ipucu); Hava();
            MenuSahneUygula();   // menü açıkken kort yenilendiyse (kariyer seçimi, maç sonu) kulüp sahnesi yerinde kalsın
        }

        // Menü sahnesi (2026-12-14, yasin: menü Kort Kulübü diline geçince "Arka sahneyi de değiştir"): menü ekranları açıkken
        // (ana ekran, Oyuncum, Dükkan, Ayarlar, Gelişim yolu, Dünya turu) oyuncu sıradaki maçın kortunda değil, çim kulüp
        // kortunda durur; gök koyu orman yeşili (menü paletinin ORMAN rengi), ışık ikindi güneşi. Maç sahnesi değişmez: OYNA'ya
        // basınca, duraklatma ve maç sonu panelinde (maçın üstüne açılan katman) maçın kendi kortu ve havası görünür.
        // Neden ayrı kort ve SetActive: çim kort bir kez kurulur ve saklanır; menüye girip çıkarken yalnız iki nesne açılıp
        // kapanır, mesh kurma ya da ayırma yok (OYNA dokunuşunda takılma olmasın). Sıradaki maç zaten düz çimdeyse onun kortu kullanılır.
        CourtView menuKort; bool menuSahne;
        public void MenuSahnesi(bool acik) { SporcuView.KesimDuzeyi(acik ? 1 : 2); if (acik == menuSahne) return; menuSahne = acik; MenuSahneUygula(); }
        // Dükkan ve Oyuncum'un kendi sahnesi (2026-12-26, Game/VitrinSahne.cs): açıkken iki kort da çizilmez.
        VitrinSahne vitrinS; bool vitrinAcik;
        public VitrinSahne VitrinS { get { return vitrinAcik ? vitrinS : null; } }
        public void VitrinAc(bool a, Color c, float huzme, bool hemen) { if (a && vitrinS == null) vitrinS = VitrinSahne.Kur(transform); if (vitrinS != null && a) vitrinS.Renk(c, huzme, hemen || !vitrinAcik); if (a == vitrinAcik) return; vitrinAcik = a; MenuSahneUygula(); }
        public void VitrinParla() { if (vitrinAcik) vitrinS.Parla(); }
        public void MenuDuzeyi(int d) { if (menuSahne) SporcuView.KesimDuzeyi(d); }   // Menu.Vitrin.OdakAdim: ana ekranda oyuncu küçük (2), Dükkan'da 1, parçaya yaklaşınca tam ağ (0)
        void MenuSahneUygula()
        {
            if (kort == null) return; bool st = menuSahne && vitrinAcik;
            bool ayri = menuSahne && !(match.zemin.id == "grass" && GorSahne == Sahne.Zemin);   // 2026-12-23: çim turnuva kortu menüye gelmez, menü hep kulüp kortunda
            if (ayri && menuKort == null) { Color a; menuKort = CourtView.Build(transform, Surface.Cim, out a); }
            if (menuKort != null) menuKort.gameObject.SetActive(ayri && !st);
            kort.gameObject.SetActive(!ayri && !st); if (vitrinS != null) vitrinS.gameObject.SetActive(st);
            if (st) vitrinS.Isikla(gunes, cam); else if (menuSahne) Kulup(); else Hava();
            if (ben != null) ben.Vitrin = menuSahne;   // 2026-12-17: menüde servis hazırlığı değil, özgüvenli vitrin duruşu
            if (rakip != null && rakip.Sporcu != null) rakip.Sporcu.MenudeUzak(menuSahne);
            if (top != null) top.gameObject.SetActive(!menuSahne);   // 2026-12-26: maç topu menüde oyuncunun kalçasının yanında havada duruyordu (r296)
        }
        // Kulüp havası: çimin üstünde sıcak ikindi güneşi (yandan, orta yükseklikte; gölgeler uzun ve yumuşak), ortam ışığı hafif
        // yeşil (gölgeler çimle aynı tonda kalır). Zemin parlaklığı diğer kortların bandında: N·L ≈ .62 × 1,0 ≈ toprak .70, çim .64.
        void Kulup()
        {
            gunes.color = new Color(1f, .88f, .70f); gunes.intensity = 1.0f; gunes.shadowStrength = .45f;
            gunes.transform.rotation = Quaternion.LookRotation(new Vector3(.70f, -.62f, -.36f));
            RenderSettings.ambientLight = new Color(.26f, .31f, .28f); cam.backgroundColor = Kit.Hex("#0F3B29");
        }

        // Korta göre ışık (2026-12-10, yasin: "var olan tüm kortlar"; üçü de aynı gün batımında aynı yer gibi duruyordu).
        // Toprak: gün batımı (açılış görseli, 2026-12-08 ayarı). Sert: gece maçı, tepeden soğuk beyaz projektör, koyu ortam.
        // Çim: öğle güneşi, yüksek ve nötr ışık, aydınlık ortam, açık gökyüzü. Yalnız kort kurulurken çalışır.
        // Şiddet (ekran turu r12): tepeden gelen ışık zemini toprağın yatık güneşinin iki katı aydınlatır (N·L ≈ .9'a karşı .47);
        // ilk değerlerde (1,25 / 1,3) sert kort soluk maviye, çim neon yeşile yandı. Zemin parlaklığı toprakla aynı banda çekildi.
        // Sahne ışığı (2026-12-20): İstanbul öğle güneşi (yüksek, sıcak-nötr; gölge kısa ve net), Gece projektör (neredeyse tepeden,
        // beyaz, net gölge; ortam ışığı çok koyu; aydınlığı kortun üstündeki ışık havuzları verir, CourtView.IsikKur), Salon tavan
        // ışığı (tepeden, düz; gölge soluk, ortam ışığı yüksek: salonda ışık her yandan gelir). Zemin parlaklığı öteki kortların
        // bandında tutulur (N·L × şiddet ≈ .70–.90); ekran turu 18_turnuva_* karelerinde iki kamerada ölçülür.
        bool SahneHava()
        {
            switch (GorSahne)
            {
                case Sahne.Istanbul:
                    gunes.color = new Color(1f, .93f, .80f); gunes.intensity = 1.0f; gunes.shadowStrength = .5f;
                    gunes.transform.rotation = Quaternion.LookRotation(new Vector3(.55f, -.72f, -.42f));
                    RenderSettings.ambientLight = new Color(.30f, .29f, .31f); cam.backgroundColor = Kit.Hex("#8fb8d8"); return true;
                case Sahne.Gece:
                    gunes.color = new Color(.90f, .94f, 1f); gunes.intensity = .80f; gunes.shadowStrength = .55f;
                    gunes.transform.rotation = Quaternion.LookRotation(new Vector3(.12f, -.96f, .25f));
                    RenderSettings.ambientLight = new Color(.08f, .09f, .14f); cam.backgroundColor = Kit.Hex("#05070d"); return true;
                case Sahne.Salon:
                    gunes.color = new Color(1f, 1f, .97f); gunes.intensity = .78f; gunes.shadowStrength = .25f;
                    gunes.transform.rotation = Quaternion.LookRotation(new Vector3(.08f, -.98f, .15f));
                    RenderSettings.ambientLight = new Color(.25f, .26f, .29f); cam.backgroundColor = Kit.Hex("#0b0c0f"); return true;
                // 2026-12-23 (Core/OzelKupa.cs). İki Yaka: güneş karşı yakadan (sağdan) ve alçakta, pembe-turuncu; gölgeler sola uzar, ortam mor.
                // Projektör: Gece'nin ışığı, kort kendi kobalt mavisinde (CourtView).
                case Sahne.IkiYaka:
                    gunes.color = new Color(1f, .66f, .50f); gunes.intensity = 1.5f; gunes.shadowStrength = .42f;
                    gunes.transform.rotation = Quaternion.LookRotation(new Vector3(-.82f, -.48f, -.31f));
                    RenderSettings.ambientLight = new Color(.33f, .27f, .43f); cam.backgroundColor = Kit.Hex("#3b2450"); return true;
                case Sahne.Projektor:
                    gunes.color = new Color(.92f, .95f, 1f); gunes.intensity = .85f; gunes.shadowStrength = .55f;
                    gunes.transform.rotation = Quaternion.LookRotation(new Vector3(-.14f, -.96f, .22f));
                    RenderSettings.ambientLight = new Color(.09f, .10f, .17f); cam.backgroundColor = Kit.Hex("#03040a"); return true;
                // Çim turnuva kortu (2026-12-23, Game/CimKort.cs): açık yaz öğleden sonrası. Güneş kameranın solundan ve arkasından, orta
                // yükseklikte: iki oyuncunun da görünen yanı aydınlık, gölgeler sağa uzar, çizgilerin üstüne ağaç gölgesi düşmez.
                case Sahne.Cim:
                    gunes.color = new Color(1f, .95f, .83f); gunes.intensity = .92f; gunes.shadowStrength = .5f;
                    gunes.transform.rotation = Quaternion.LookRotation(new Vector3(.52f, -.76f, .36f));
                    RenderSettings.ambientLight = new Color(.30f, .33f, .34f); cam.backgroundColor = Kit.Hex("#a9cbe2"); return true;
            }
            return false;
        }
        void Hava()
        {
            if (his != null) his.Ortam(sahne, match.zemin, kupaNo >= 0 || match.o.final);   // 2026-12-26: kortun sesi (His.Ortam)
            if (SahneHava()) return;
            string id = match.zemin.id;
            if (id == "hard")
            {
                gunes.color = new Color(.90f, .94f, 1f); gunes.intensity = .70f; gunes.shadowStrength = .30f;
                gunes.transform.rotation = Quaternion.LookRotation(new Vector3(.25f, -.90f, .35f));
                RenderSettings.ambientLight = new Color(.17f, .19f, .28f); cam.backgroundColor = Kit.Hex("#0d1420");
            }
            else if (id == "grass")
            {
                gunes.color = new Color(1f, .97f, .90f); gunes.intensity = .80f; gunes.shadowStrength = .5f;
                gunes.transform.rotation = Quaternion.LookRotation(new Vector3(.45f, -.80f, .40f));
                RenderSettings.ambientLight = new Color(.30f, .33f, .34f); cam.backgroundColor = Kit.Hex("#9cc3e0");
            }
            else
            {
                gunes.color = new Color(1f, .78f, .56f); gunes.intensity = 1.5f; gunes.shadowStrength = .42f;
                gunes.transform.rotation = Quaternion.LookRotation(new Vector3(.83f, -.47f, -.30f));
                RenderSettings.ambientLight = new Color(.30f, .28f, .40f); cam.backgroundColor = Kit.Hex("#14213D");
            }
        }

        // Ekran turu ve ileride kort seçimi menüsü: verilen sıradaki zeminde yeni maç.
        // duz: ekran turunda çimin önce / sonra karşılaştırması (GorSahne).
        public void ZeminSec(int sira, bool duz = false) { duzCim = duz; zeminSira = ((sira % ZEMINLER.Length) + ZEMINLER.Length) % ZEMINLER.Length; sahne = Sahne.Zemin; stil = Style.Rakipler[(sira % 3 + 3) % 3]; YeniMac(false); }
        // Ekran turu (2026-12-20): turnuva t'nin kortunda, sahnesinde ve ilk rakibiyle yeni maç (kariyer kaydına dokunmaz).
        public void TurnuvaSahne(int t) { var tn = Kariyer.T[t]; zeminSira = tn.zemin; sahne = tn.sahne; stil = Kariyer.Rakip(t, 0); YeniMac(false); }
        public void KadrajYenile() { sonW = 0; Kadrajla(); }

        // Kadraj yalnız ekran/güvenli alan değişince (Kadraj.Hesapla ~1 ms; karede koşmaz).
        // Hareketi azalt değişince de yeniden: o kipte yönetmenin ek payı (Kamera.EK_PAY) düşer, kort en büyük haliyle görünür.
        void Kadrajla()
        {
            var s = Screen.safeArea; bool az = Kamera.HareketAzalt;
            int ac = Kamera.Aci;   // 2026-12-17: kamera açısı değişince de yeniden (Ayarlar / Duraklat)
            if (s == sonGuvenli && Screen.width == sonW && Screen.height == sonH && az == sonAzalt && ac == sonAci) return;
            sonGuvenli = s; sonW = Screen.width; sonH = Screen.height; sonAzalt = az; sonAci = ac; Kamera.AciUygula();
            float W = Mathf.Max(1, Screen.width), H = Mathf.Max(1, Screen.height);
            // Üst bant: skor tablosu uzak arka çizginin üstüne binmesin. 2026-12-13: tablo iki satıra indi (servis satırı ve rozetler
            // sağ sütuna, Hud.UST_PT), bant 118 → 88 pt; kort o kadar yukarı uzanır. Alt bant (Hud.ALT_PT): Güç çubuğu; arka çizginin
            // 3 m gerisindeki oyuncum onun üstünde kalır (Kadraj.GERI_ALT).
            float pt = Hud.CihazPt(), ustBos = 2f * Mathf.Min(Hud.UST_PT * pt, H * .2f) / H, altBos = 2f * Mathf.Min(Hud.ALT_PT * pt, H * .15f) / H;
            float sl = 2f * s.xMin / W - 1f, sg = 2f * s.xMax / W - 1f, al = 2f * s.yMin / H - 1f, us = 2f * s.yMax / H - 1f;
            // 2026-12-15: sabit geniş kamera (Kamera.Sabit) yönetmen payı almaz, kortun yanlarına Kamera.SABIT_YAN m pay alır.
            bool sb = Kamera.Sabit; float yp = sb ? Kamera.AciYanPay : 0f;   // 2026-12-17: yan pay seçili açıdan (Geniş = SABIT_YAN)
            var k = Kadraj.Hesapla(W / H, sl, sg, al, us, ustBos, az || sb ? 0f : Kamera.EK_PAY, altBos, yp);
            if (!k.ok && sb) k = Kadraj.Hesapla(W / H, sl, sg, al, us, ustBos, 0f, altBos);   // yan pay sığmadı: eski taban
            if (!k.ok && !az) k = Kadraj.Hesapla(W / H, sl, sg, al, us, ustBos, 0f, altBos);   // ek pay sığmadı: yönetmensiz taban (ölçek aşağıda 0'a iner)
            if (!k.ok) k = Kadraj.Hesapla(W / H, sl, sg, al, us, ustBos);   // alt bant da sığmadı (çok basık ekran): eski kural
            if (!k.ok) { k = Kadraj.Hesapla(W / H, -1f, 1f, -1f, 1f, 0f); sl = al = -1f; sg = us = 1f; ustBos = 0f; }   // aşırı güvenli alan: tam ekranla dene
            var g = Kadraj.KameraKorumasi(k, W / H, sl, sg, al, us, ustBos,
                new KameraKutu { yan = Kamera.KUTU_YAN, ileri = Kamera.KUTU_ILERI, alcal = Kamera.KUTU_ALCAL, fov = Kamera.KUTU_FOV, sars = Kamera.KUTU_SARS });
            kamera.Taban(k, g.ok ? g.olcek : 0f);
            Hud.KortOrtaY = H - cam.WorldToScreenPoint(Kit.W(Court.MID, Court.NET + Court.SERVIS * .5f, 0f)).y;   // ipucu kutusunun yeri (kamera taban pozunda)
        }

        void Update()
        {
            if (Kayit.YazmaZamani && !MacSuruyor && !CanliSuruyor) Kayit.DiskeYaz(KayitBos);   // ertelenmiş kayıt, rallide değil
            // Başka cihaz iCloud'a yazdı ya da yeni kurulumda ilk eşitleme geldi (2026-12-20): saniyede bir yokla, menüdeyken uygula.
            // Bayrak bu arada inmez; maç bitip menü açılınca yakalanır.
            if (KayitBos && Time.unscaledTime >= bulutYokla) { bulutYokla = Time.unscaledTime + 1f; if (BulutKopru.Degisti()) Kayit.BulutEsitle(true); }
            if (bekleyenKupa >= 0) KupaBaglantiAc();   // 2026-12-23: etkinlik bağlantısı (GameRoot.Kupa.cs)
            if (KayitBos) Magaza.Yokla();   // 2026-12-22: satın alma olayları yalnız menüde işlenir
            float dt = Saat.Dt;
            Kadrajla();
            girdi.Oku(); CanliKare();   // 2026-12-23: canlı maç (GameRoot.Canli.cs); klipten ve menüden önce, bağlantı hep yaşar
            if (KlipAcik) { KlipKare(dt); return; }   // 2026-12-19: en iyi sayının tekrarı oynuyor (maç bitti, maç saati durur)
            bool perde = AcilisAcik;   // perde açıkken dokunuş yalnız perdeyi kapatır, maç saati durur
            bool men = menu != null && menu.Acik;
            if (perde) { if (girdi.Birakti) AcilisKapat(); perde = true; }
            else if (men) { }   // dokunuşlar menünün (UI Toolkit)
            else if (girdi.Basti && hud.DuraklatIcinde(girdi.BasisEkran)) durYut = true;   // duraklat düğmesi: bu dokunuş maça gitmez
            else if (girdi.Basti && match.faz != Faz.Bitti) match.OnTouchDown();
            if (durYut) { if (girdi.Birakti) { durYut = false; Duraklat(); men = menu.Acik; } }
            onizle.Oku(match, girdi, !perde && !men && !durYut && match.faz != Faz.Bitti);   // vuruş işlenmeden önce (Match.Onizle planlı teması okur)
            if (!durYut && !perde && !men && girdi.Birakti && match.faz != Faz.Bitti) match.SwipeShot(girdi.Son);   // servis de buradan (Match.SwipeShot → SwipeServe)
            // Maç bitti: ödül bir kez hesaplanır, yazılır ve panel açılır (disk işi burada; rallide değil).
            if (!perde && !men && match.faz == Faz.Bitti && !odulVerildi && !match.Antrenman)
            {
                odulVerildi = true; int gun = Kayit.Gun(); var od = Kayit.I.Hesapla(match, gun); Kayit.I.Uygula(ref od, gun);
                // Kariyer: tur galibiyeti/kupa ek Top'u, elenme. Ödül paneli turnuva satırını gösterir (önceki turnuva/tur adıyla).
                if (arkadas != null) { int asn = match.skor.TamamlananSet - 1; ArkadasMacBitti(od.kazandi, asn >= 0 ? match.skor.SetSkoru(0, asn) : -1, asn >= 0 ? match.skor.SetSkoru(1, asn) : -1); }   // 2026-12-22: kariyere yazılmaz (GameRoot.Arkadas.cs)
                else if (kupaNo >= 0) KupaMacBitti(od.kazandi);   // 2026-12-23: Dünya turu değişmez (GameRoot.Kupa.cs)
                else {
                menu.odulSonraki = ""; menu.odulTurnuva = Kayit.K.Simdi.ad; menu.odulTur = Kariyer.TUR_AD[Kayit.K.tur];
                Kayit.K.proMac = match.o.kip == Kip.Pro;   // Pro kupası: üç tur da Pro'da (Kariyer.proSeri)
                int msn = match.skor.TamamlananSet - 1;
                menu.kariyer = msn >= 0 ? Kayit.K.MacBitti(od.kazandi, match.skor.SetSkoru(0, msn), match.skor.SetSkoru(1, msn)) : Kayit.K.MacBitti(od.kazandi); Kayit.I.top += menu.kariyer.ekTop; }
                ArkadasKayit.TarzEkle(match);   // 2026-12-22: oyun tarzım (Core/Tarz.cs)
                // Görev defteri (2026-12-19, Core/Gorev.cs): maçın sayaçları; yeni hazır olan görev ödül panelinde tek satır.
                menu.gorevYeni = Kayit.G.MacEkle(match, true, od.kazandi, menu.kariyer.kupaAldi); gorevYazildi = true; Kayit.Kaydet();
                OyunMerkezi.Giris(); OyunMerkezi.Gonder();   // eşzamansız; maç bitti, ralli karesi değil
                int sn = match.skor.TamamlananSet - 1; string skor = sn >= 0 ? match.skor.SetSkoru(0, sn) + " – " + match.skor.SetSkoru(1, sn) : "";
                menu.istat = MacIstat.Al(match);   // 2026-12-20: maç sonu istatistiği (Core/MacIstat.cs)
                KlipSec(); hud.Goster(false); menu.OdulGoster(od, skor); men = true;
            }
            if (men && durYut) durYut = false;
            perde = perde || (men && !CanliAkar && menu.Durum != Menu.Ekran.Odul && menu.Durum != Menu.Ekran.Istatistik) || AcilisAcik;   // istatistik paneli de maç sonunun üstünde: arkada maç sahnesi sürer
            if (Bot != null && !perde) Bot(match);   // yalnız ekran turu (EkranTuru, -tsekran): maçı bot oynar, mağaza derlemesinde null
            if (!perde) match.Update(Mathf.Min(.05f, dt)); CanliSonra();
            // Uzun ralli ödülü sayı biter bitmez bakiyeye (Ilerleme.UzunRalliOdul): maçtan çıkılsa da kalır. Disk yazımı ertelenir.
            if (!match.Antrenman && Ilerleme.UzunOdulluAdet(match.uzunRalliKazanilan[0]) > uzunYazilan)
            { int hak = Ilerleme.UzunOdulluAdet(match.uzunRalliKazanilan[0]); Kayit.I.UzunRalliOdul(hak - uzunYazilan); uzunYazilan = hak; Kayit.Kaydet(); }
            ben.Sevinc(sevincNo, men ? menu.SevincOnizle : -1);   // menüde Sevinç sekmesi / dükkanda seçili sevinç döngüde oynar
            if (ben.Sporcu != null) ben.Sporcu.Parmak = girdi.CanliVar && !perde && !men ? (girdi.Canli.dist - 8f) / 45f : 0f;   // savurma parmakla başlar (SporcuView.Ritim.cs)
            top.Sync(match, dt); ben.Sync(match, dt); rakip.Sync(match, dt); top.ElTop(match, ben, rakip, dt); antV.Sync(match, perde ? 0f : dt); AntrenmanIzle();
            // servis rutini (ElTop): top sporcunun elinde, kemikler bu karede örneklendi. 2026-12-23: #58 bu yorumu satırın ortasına koymuştu,
            // antV.Sync ve AntrenmanIzle yorumda kalıp hiç çağrılmıyordu (antrenmanda top makinesi ve hedef halkası yok, drill rekoru yazılmıyordu).
            if (!perde) his.Soluk(match, dt, ben.Sporcu == null || ben.Sporcu.Beden == Kisi.ERKEK, rakip.Sporcu == null || rakip.Sporcu.Beden == Kisi.ERKEK);   // yalnız ses (Core/Nefes.cs)
            if (!perde) his.Adimlar(match, ben.Sporcu, rakip.Sporcu, dt);   // ayak sesleri (2026-12-26)
            if (!perde) his.Isle(match);   // duraklatılmış maçta olay tamponu eski karede kalır: yeniden çalınmasın
            hud.Sync(match); onizle.Ciz(match, girdi);
            // Kamera yönetmeni: olaylar His ile aynı karede (olay tamponu yalnız bu Update'ten sonra geçerli). Perde açıkken
            // maç saati durur, olay işlenmez: kamera dt 0 ile taban/servis pozunda bekler.
            kamera.sevincTur = sevincNo; { float ba = hud.BantAltY; kamera.bantAlt = ba > 0f ? ba / Mathf.Max(1, Screen.height) : -1f; }   // panel pikseli = ekran pikseli (Hud.GuvenliAlan)
            if (!(men && !menu.Katman)) { kamera.Sync(match, perde ? 0f : dt, his.Sarsinti); CekimIsik(); } else if (dolgu.enabled) dolgu.enabled = false;
            nefesG.Sync(match, hud, cam, ben.Sporcu, rakip.Sporcu, men || SonCekim.Plan(match) != SonPlan.Genel, dt);   // kameradan sonra (NefesGosterge.cs)
            if (!menuSahne) SporcuView.KesimDuzeyi(dolgu.enabled ? 0 : 2);   // maç sonu yakın planında tam ağ
            kort.Yakin(dolgu.enabled, kamera.CekimYer);   // yakın plan açıkken çim telleri (Game/CimKort.cs)
        }
    }
}
