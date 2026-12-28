// Tenis maçı (tekler): servis, ralli, sayı kararı, kaydırmayla vuruş, yardım kademeleri, rakip.
// Neden Birdie'nin Match'i kopyalanmadı (2026-12-08): o dosya tüy topa, ralli skoruna ve havada vuruşa gömülü. Taşınan
// şey mekaniklerin hissi (yasin 8 Ara: "oyun mekanikleri benzer olsun, zevk alma açısından"): kaydırmanın yönü hedef,
// hızı vuruş türü; vuruş anında ağır çekim penceresi; Yardımlı / Yarı yardımlı / Pro koşu kademeleri; her olay görünüme
// GameEvent ile gider (ses + titreşim + görsel üç kanal). Tenise özel olan: top sekince vurulur, iki servis hakkı, kare
// kuralı, let, 15-30-40 (Skor.cs).
// Taraflar: 0 = ben (y ≈ L, kameraya yakın), 1 = rakip (y ≈ 0). Gerçek teniste taraf değişir; telefonda oyuncu hep
// yakında kalır, Skor'un TarafDegis olayı yalnız görünüme bilgi (2026-12-08; kamera ve okuma tutarlı kalsın).
// Sabit adım (2026-12-08): Update gelen süreyi 1/240'lık Tik'lere böler. Birdie değişken dt'yi Core'a geçiriyordu;
// burada sekme ve vuruş penceresi kare hızından bağımsız olsun diye baştan sabit (takılma kuralı: sonuç fps'e bağlı olamaz).
using System;
using System.Collections.Generic;

namespace TennisSmash.Core
{
    public enum Faz { Servis, Ralli, Ara, Bitti }
    public enum Kip { Yardimli, YariYardimli, Pro }
    public enum Vurus { Guvenli, Topspin, Sert, Slice, Kisa, Lob, Vole, Smac, Servis }
    public enum Ev { Vurus, Sekme, File, Bant, Servis, Hata, CiftHata, Let, Sayi, Oyun, Set, MacSonu, Split, Mukemmel, Ace, Yetisemedi, Disari, Savur, Atis, Super, FileCikis, Kritik }
    // Önemli sayı (2026-12-17, yasin: "Break, set ve maç sayısında kısa ağır çekim ve yazı. Online maçta oyunu durduran bir şey olmasın").
    // Ev.Kritik sayı bitince Ev.Sayi'den önce gelir: guc = (float)Kritik, taraf = sayıyı alan, mukemmel = önemli sayıya sahip olan aldı mı.
    public enum Kritik { Yok, Break, Set, Mac }

    // Görünüme giden olay (değer tipi, sabit tampon: Update içinde tahsis yok).
    // Ek alanlar (2026-12-10, vuruş hissi): görünüm, kamera ve animasyon türü tahmin etmesin, Core söylesin.
    //  Vurus: vurus = tür, guc = normalize güç (çıkış hızı / 42 m/s, 0..1), hiz = çıkış hızı (m/s), donus = topspin rpm
    //         (+ topspin, − geri dönüş), mukemmel = zamanlama tam, zamanlama = parmak − ideal temas (maç sn; NaN = ölçülmedi).
    //  Sekme: hiz = çarpma hızı (m/s), aci = geliş açısı (°), donus = çarpmadan hemen önceki topspin rpm, vx/vy = sekme
    //         sonrası yatay hız (iz yönü ve uzunluğu), zemin = kort zemini, vurus = sekmeden önceki vuruşun türü.
    public struct GameEvent
    {
        public Ev tip; public int taraf; public float x, y, z, guc; public Vurus vurus;
        public float hiz, donus, aci, vx, vy, zamanlama; public bool mukemmel, super; public Surface zemin;
        public float falso;    // oyuncunun falsosu −1..+1 (VurusTablo.Falso; + ekranda sağa kıvrılır), öteki 0
        public float kavis;    // hız kavisi g (−1 ağır topspin / süzülen slice .. +1 drive / keskin slice); yalnız topspin ve slice'ta, öteki 0
        public string neden;   // benim zayıf vuruşumun baskın nedeni (Match.NEDEN_*); iyi vuruşta null
        // Servis türü (2026-12-13): Servis olayında 0 düz, 1 kick (ikinci servis), 2 slice. Görünüm radar yazısını buna göre kurar.
        public byte servisK;
        // Çizgi payı (2026-12-13, çizgi kararı): ilk sekmede topun en yakın geçerli çizgiye uzaklığı (m). + içeride, − dışarıda;
        // top çizgiye değiyorsa 0..CIZGI arası (çizgi içeri sayılır, ITF Kural 12). Fileye bakan kenar sayılmaz. Öteki olaylarda NaN.
        public float cizgi;
        public float kalite;   // Vurus: temas kalitesi 0..1 (Kalite + zamanlama); öteki olaylarda 0. Görünüm temas sınıfını buradan okur (Core/VurusHis.cs)
    }

    // Birim (2026-12-10): pt ve pt/ms (iOS noktası; Game/Girdi.cs). ekranda yukarı = dy < 0. ms: basıştan kalkışa süre.
    // bekle (2026-12-15, vuruş standardı): parmağın bırakmadan önce yerinde durduğu süre (ms). Lob "yukarı it, dur, bırak" ile seçilir.
    public struct SwipeInput { public float dx, dy, speed, dist, ms, bekle, egri; public bool tap; }   // egri: kaydırma yayı (VurusTablo FALSO), + ekranda sağa

    public class Athlete
    {
        public float x, y, vx, vy, hx, hy;       // konum, hız, koşu hedefi
        public float hiz = 5.2f, tepkiT, split, manualT;
        public string klip = "idle_ready"; public float klipT; public bool bh;
        public float prepT = float.NaN;           // temasa kalan süre (sn); NaN = hazırlık yok
        public bool savur;                        // boş savurma sürüyor (kaydırdım, top henüz erişimde değil): görünüm savurmayı hemen oynatır
        public float toparT, thx, thy;            // vuruş sonrası yerinde kalma süresi ve ertelenen toparlanma hedefi
        public bool file;                         // file oyununda (kısa topun ardından fileye çıktı): toparlanma hedefi file önü
        public float nefes = 1f, nefesH = 1f;     // nefes 0..1 ve sayı arasında dolacağı yer (Core/Nefes.cs)
        public float px, py, gx, gy;              // önceki Tik konumu ve görünüm konumu (Match.Update ara değerler)
        public float Surat { get { return (float)Math.Sqrt(vx * vx + vy * vy); } }
    }

    // Rakip karakteri: Birdie Style'ın tenis karşılığı (hız, hata, hücum, tepki). Üretilmiş rakipler (Rakipler) bunu doldurur.
    public class Style
    {
        public string ad = "Rakip";
        public float hiz = 4.8f, hata = 1f, hucum = .35f, tepki = .22f, servis = .6f;
        public float efor = 1f;     // nefes harcama çarpanı (Core/Nefes.cs): Duvar dayanıklıdır, Topçu çabuk yorulur; oyuncu, arkadaş ve canlı rakip 1
        public float kesme, kisa;   // slice ve drop eğilimi (0 = varsayılan seçim)
        public float kose;          // topu açık köşeye oynama payına ek (2026-12-28, Core/Tempo.cs: sert rakip); kadroda hep 0
        public bool fileci;   // 2026-12-23 (Core/OzelKupa.cs, Çim ve Vole Kupası): maça File planıyla başlar (RakipTaktik.cs; servis-vole, yaklaşma), beklemeden
        public string ipucu = "";   // maç başında oyuncuya tek satır: güçlü yanı ve nasıl yenilir
        // Adlı kadro (2026-12-19, Core/Kadro.cs): ad skor kutusuna sığan soyaddır, tamAd menüde görünür; tip Duvar/Topçu/Kesici
        // sırası (Rakipler dizisi), -1 = adsız (ölçüm rakipleri).
        public string tamAd = ""; public int tip = -1;
        // Servis rutini (2026-12-23, Core/ServisRutini.cs): adlı rakip Kadro'da kendi rutinini taşır; yoksa tipinin rutini.
        public Rutin rutin;
        public Rutin Rutin { get { return rutin.bel > 0f ? rutin : tip >= 0 && tip < ServisRutini.TIP.Length ? ServisRutini.TIP[tip] : ServisRutini.ADSIZ; } }
        public TarzOzet tarz;   // 2026-12-22 arkadaş maçı (Core/Tarz.cs): vuruş, yön ve servis seçimi arkadaşın alışkanlığından; null = kişilikli rakip
        public string TamAd { get { return tamAd.Length > 0 ? tamAd : ad; } }
        public Style Clone() { return (Style)MemberwiseClone(); }

        // Kişilikli rakipler (2026-12-10, yasin: "arcade", tasarım planı "her maç ayrı biri: bir güçlü bir zayıf yan"). Üç tip,
        // aynı zorluk bandında (BotMac: Yardımlı bot üçüne de hem kazanır hem kaybeder), farkı oyunun tadı yapar:
        //  Duvar: hızlı ve hatasız ama saldırmaz; ralli uzar, sayıyı senin açman gerekir.
        //  Topçu: servis ve sert vuruş (vuruşlarının ~%20'si sert); ralli kısa, ayağı ağır.
        //  Kesici: slice ve drop; top alçak ve kısa gelir, fileye çekilirsin.
        public static readonly Style Duvar = new Style { tip = 0, ad = "Duvar", efor = .9f, hiz = 5.1f, hata = .95f, hucum = .1f, tepki = .22f, servis = .4f, ipucu = "Duvar her topu çevirir. Sabırlı ol, köşeleri aç." };
        public static readonly Style Topcu = new Style { tip = 1, ad = "Topçu", efor = 1.1f, hiz = 4.6f, hata = .82f, hucum = .7f, tepki = .24f, servis = .98f, ipucu = "Topçu sert vurur, servisi hızlıdır. Ayağı ağır, köşeye oynat." };
        // 2026-12-15 (yasin: "Kesici'yi ayarla"): #26 + #27 + #31 birleşince Yardımlı bot Kesici'yi 16/18 yeniyordu (bant 4–15);
        // hata .95 → .90 (daha az hata): 12/18, öteki bot denetimleri değişmedi.
        public static readonly Style Kesici = new Style { tip = 2, ad = "Kesici", hiz = 4.8f, hata = .9f, hucum = .3f, tepki = .22f, servis = .55f, kesme = .45f, kisa = .14f, ipucu = "Kesici alçak ve kısa oynar. Dizlerini kır, öne hazır ol." };
        public static readonly Style[] Rakipler = { Duvar, Topcu, Kesici };
    }

    public class MatchOptions
    {
        public Kip kip = Kip.Yardimli; public Surface zemin = Surface.Sert; public SkorAyar skor; public Style stil = new Style();
        public int ilkServis = 0;
        public int[] yetenek;   // benim yetenek kademelerim (Core/Ilerleme.Yetenek sırası, 1..5); null = hepsi 1
        public AntAyar ant;     // antrenman (Core/Antrenman.cs); null = maç
        public bool taktik = true;   // rakip maç içinde plan değiştirir (Core/RakipTaktik.cs); false yalnız ölçüm için (BotMac karşılaştırması)
        public bool degisimArasi = true;   // tek oyunlardan sonra taraf değişimi arası (Match.DEGISIM_SURE); ileride online maç false verir
        // Online maç (2026-12-17; 2026-12-22 arkadaş maçı bununla açılır, GameRoot.Arkadas.cs): Core saati hiç yavaşlamaz ve donmaz (ağır çekim penceresi,
        // hit-stop, önemli sayı ağır çekimi kapalı; zamanK hep 1). Yazılar ve ses kalır, oyunu durdurmaz. BotMac sınar.
        public bool online;
        // Canlı maç (2026-12-23, Core/Match.Canli.cs): rakibi öbür telefondaki arkadaş oynar. online ile birlikte açılır; rakibin gücü ve
        // koşusu oyuncununkiyle aynıdır (yetenek ve kip iki telefonda eşit gelir), yapay rakip hiçbir karar vermez.
        public bool canli;
        public bool final;   // kariyer finali (GameRoot): kazanılınca maç sonu sevinci uzar (Match.MAC_SONU_FINAL)
    }

    // Karşılayanın topu nerede karşılayacağı: vuruş anında bir kez hesaplanır (tahmin = canlı uçuş).
    public struct Gelen
    {
        public bool gecerli, yetisir, vole, bh;
        public float x, y, z, t, sx, sy;          // temas noktası, maç saatiyle temas zamanı, duruş noktası
        public float ix, iy;                       // ilk sekme (görünüm: iniş işareti)
        public float baski;                        // bu topa yetişmek için gereken ortalama hız (m/s): koşturulan oyuncu kötü vurur
    }

    public partial class Match
    {
        // Vuruş tablosu Core/VurusTablo.cs'te (2026-12-10: Match, FizikOlc ve görünüm aynı tabloyu okusun).
        public const float TEMAS_YAN = .75f, TEMAS_YAN_BH = .6f, ERISIM = 1.15f, UZAN = .7f, Z_MIN = .15f, Z_MAX = 2.9f, Z_IDEAL = .95f;
        public const float BASKI_ESIK = 1.5f, BASKI_OLCEK = 2.6f, SAPMA_TABAN = 1.0f, SAPMA_KALITE = 1.8f;
        public const float YUKSELIS_TABAN = .55f, YUKSELIS_KALITE = 1.3f, RAKIP_ERISIM = .8f, IVME = 11f;
        // Servis atışı (2026-12-12, yasin: "oyun servis kullanımı tenisin kurallarına göre olmalı ve arcade olacak"): gerçek teniste
        // servis top havaya atılıp düşmeden vurulur (ITF Kural 16); atılan topu tutup yeniden atmak hata değildir. Parmak ekrana
        // değince top atılır (ATIS_V0 ile ~1,9 m yükselir, tepe ATIS_IDEAL sn), kaydırma vuruştur. Tepeye ne kadar yakın vurulursa
        // servis o kadar hızlı ve isabetli (SERVIS_MUK penceresi: Mükemmel, +%6 hız, sapma ×0,8); erken ya da geç vuruşta hız en
        // çok %12 düşer, sapma en çok ×1,9 olur. ATIS_MIN'den önce gelen kaydırma o ana kadar bekler (top elden çıkmadan vurulmaz).
        // Top ATIS_SON'a kadar vurulmazsa tutulur, hak yanmaz. Dokunma (kaydırmasız) güvenli servistir ve tepe anında kendiliğinden
        // vurulur. Bot ve testler OnTouchDown çağırmadan kaydırır: atış o an başlar, tepe anında nötr zamanlamayla vurulur.
        // 2026-12-28 (yasin: "servislerde bir sorun var ... süper gerçekçi olmasını istiyorum"): atış .62 → .80 sn. Gerçekte topun elden çıkışından vuruşa
        // ~0,8–1 sn geçer; .62'de hazırlık, diz bükme ve raket düşüşü sığmıyor, oyuncu bir karede zıplayıp vuruyordu. İki girdi kusuru da düzeldi:
        //  • Tek harekette atıp kaydıran parmak (dokunuş + kaydırma < ATIS_MIN) hep "erken" sayılıp cezalanıyordu: artık tepeye kadar beklenir, nötr zamanlamayla vurulur.
        //  • Topu kısa bir dokunuşla atan parmağın kalkışı güvenli servis sayılıp tepe anında kendiliğinden vuruyordu; tepede ya da biraz sonra gelen
        //    kaydırma boşa gidiyordu. Artık güvenli servis tepeden ATIS_TAP sn sonra gider ve atıştan sonraki ikinci dokunuş onu iptal eder (parmak karar verir).
        public const float SERVIS_ON = .3f, SERVIS_SAG = .25f;   // servis teması oyuncunun önünde ve sağında (m)
        public bool ServisSagdan { get { return Sagdan; } }   // görünüm (2026-12-26): servis hangi yarıdan (servisçinin sağı)
        public const float ATIS_V0 = 5.8f, ATIS_Z0 = 1.2f, ATIS_IDEAL = .80f, ATIS_MIN = .62f, ATIS_SON = 1.15f, ATIS_TAP = .12f;
        public static readonly float[] SERVIS_MUK = { .10f, .07f, .06f };   // Pro .05 → .06 (2026-12-19, Pro dengesi)
        public const float SERVIS_MUK_HIZ = 1.06f, SERVIS_MUK_SAPMA = .8f, SERVIS_ZAMAN_HIZ = .12f, SERVIS_ZAMAN_SAPMA = .9f, SERVIS_ZAMAN_ARALIK = .3f;
        public const float SERVIS_ZAMAN_DERIN = 6f, SERVIS_ZAMAN_YAN = 1f, SERVIS_GUC_DAR = .8f;
        public const string ATIS_IPUCU = "Top tepedeyken kaydır";
        public float atisT = -1f; bool atisDokunma, atisOlay, atisTek;
        // Bekleyen kaydırma ya da dokunuş hangi anda vuracak (yoksa NaN); görünüm raketi o ana saatle götürür (SporcuView.AtisPoz).
        float AtisVurAn { get { return !atisDokunma || atisTek ? ATIS_IDEAL : tampon.tap ? ATIS_IDEAL + ATIS_TAP : ATIS_MIN; } }
        public float AtisPlan { get { return faz != Faz.Servis || atisT < 0f || o.canli && Servisci == 1 ? float.NaN : Servisci == 1 ? ATIS_IDEAL : tamponT > -1f ? Math.Max(AtisVurAn, atisT) : float.NaN; } }
        // Süper vuruş (2026-12-12, yasin: "arcade olacak şekilde vuruş dinamikleri"): temiz vuruşlar güç çubuğunu doldurur (her
        // vuruşum GUC_VURUS, mükemmel zamanlama GUC_MUKEMMEL). Çubuk dolunca ilk Sert vuruş ya da smaç süper vuruştur: SUPER_HIZ
        // kat hızlı, sapması SUPER_SAPMA kat, kısa donma. Güç yalnız oynayarak dolar (satılmaz), sayı kaybedince boşalmaz.
        public const float GUC_VURUS = .07f, GUC_MUKEMMEL = .27f, SUPER_HIZ = 1.14f, SUPER_SAPMA = .55f, SUPER_DONMA = .09f;
        public float guc01; public bool GucHazir { get { return guc01 >= 1f; } } public int superBen;
        public const float SERVIS_Z = 2.7f, HATA_SURE = .8f, TAMPON = .3f;
        // Boş savurmanın topu hâlâ karşılayabildiği süre (maç sn). Yardımlı eski tamponla aynı (denge değişmesin); Yarı ve Pro'da
        // savurma gerçekten "o an"dır.
        public static readonly float[] SAVUR_PENCERE = { .3f, .2f, .12f };
        // Ağır çekim penceresi (Birdie Pencereler(): hız tek karede inmez, ~0,12 sn'de iner, ~0,15 sn'de çıkar).
        // 2026-12-10 akşam (yasin TestFlight 2: "top mekaniği gerçekçi değil, zeminle etkileşimi, yerçekimi ... sorunlu"):
        // fizik ölçümleri gerçek sayılarda (FizikOlc), ama her gelen topta saat 0,45'e iniyor ve 0,30 maç sn sürüyordu. Göz
        // düşüşü hızın karesiyle okur: 0,45 hızda yerçekimi 9,81 × 0,45² ≈ 2 m/s² görünür, top sekmeden sonra "ay yüzeyinde"
        // gibi süzülür; sekmenin tepesi ve inişi tam bu pencereye denk gelir. Taban yükseltildi (görünen yerçekimi Yardımlı
        // %20 → %46, Yarı %30 → %58, Pro %49 → %74) ve pencere kısaltıldı (0,30 → 0,20 maç sn): ağır çekim
        // artık temasın hemen önündeki kısa vurgudur, sekmenin tamamını kaplamaz. Zamanlama pencereleri maç saatiyle aynı
        // kaldı; gerçek sürede Yardımlı ±0,16 → ±0,10 sn (insan tepki dağılımı σ ~0,06 sn ile hâlâ çoğunluk içeride).
        public const float PENCERE_ON = .20f, PENCERE_IN = .10f, PENCERE_OUT = .12f;
        public static readonly float[] PENCERE_TABAN = { .68f, .76f, .86f };   // Yardımlı, Yarı, Pro
        // Zorluk seçimi (2026-12-19): Yarı .85 → .75. Menüye açılınca bot ölçümünde Yarı 54 maçın 1'ini kazanıyordu (Yardımlı 31);
        // farkları tek tek Yardımlı'ya çekince en büyük etki buydu (→ 21/54). .75 ile 11/54: belirgin zor, her rakip yenilir.
        // Pro 1 → .8 (aynı gün, Pro menüye açılınca): eski Pro sayılarıyla bot 54 maçın hiçbirini kazanamıyordu.
        public static readonly float[] KIP_SAPMA = { .7f, .75f, .8f };
        // Kademe başına koşu yardımı (2026-12-19, zorluk seçimi: eski satır içi sabitler adlandı, değerler aynı): rakip vurunca
        // benim oyuncumun topa koşmaya başlama gecikmesi (sn) ve otomatik koşunun hız çarpanı (elle koşuda 1).
        // Pro (2026-12-19, yasin: "Koşu otomatik, geç başlar"): elle koşu girdisi yok; Pro koşuyu en geç ve en yavaş başlatır.
        public static readonly float[] KIP_TEPKI = { .08f, .15f, .2f }, KIP_KOSU = { 1f, .9f, .9f };
        // Benim erişimim kademeye göre (2026-12-10): zamanlama ödülü gelince geç kalan parmak topu kaçırmaya başladı (bot
        // ölçümü: 0,1 maç sn'den geç kalkan parmakların yarısı ıska). Yardımlı'da top gövdeyi biraz geçmiş olsa da uzanarak
        // vurulur; uzak temas Kalite'de (uzak / ERISIM) zaten zayıf vuruş olur, yani ceza kalır, ıska gider. Pro gerçek erişim.
        public static readonly float[] ERISIM_BEN = { 1.4f, 1.25f, ERISIM };
        // Zamanlama (2026-12-10, yasin: "vuruş hissi çok önemli"): parmağın kalktığı an ile ideal temas anı (gelen.t) farkı,
        // maç saatiyle (ağır çekimde gerçek süre 1/zamanK kat uzar: Yardımlı'da ±0,07 maç sn ≈ ±0,16 gerçek sn).
        //  • |fark| ≤ MUKEMMEL_PENCERE[kip] ve temas kalitesi ≥ MUKEMMEL_Q_MIN (0,45 = zorlanmış klip eşiği: uzanarak kurtarılan
        //    top mükemmel sayılmaz; 0,55 ile bot vuruşlarının yalnız %40'ı mükemmeldi, dakik zamanlama az ödüllendiriliyordu): "Mükemmel": kalite +MUKEMMEL_Q, hız ×MUKEMMEL_HIZ,
        //    isabet hatası ×MUKEMMEL_SAPMA ve kısa donma (2026-12-28'e kadar ek ağır çekim de vardı). Ödül ölçülü: bot ölçümünde
        //    güçlü rakibe karşı denge bandı (BotMac) bozulmasın; amaç his, kolay kazanç değil.
        //  • |fark| > ZAMAN_KOTU: kalite (|fark| − ZAMAN_KOTU)·ZAMAN_CEZA kadar düşer, en çok ZAMAN_CEZA_MAX. Nazik: geç/erken
        //    vuruş topu kaçırtmaz, yalnız biraz daha az isabetli ve yavaş yapar (Birdie'de de ceza yumuşaktı).
        public static readonly float[] MUKEMMEL_PENCERE = { .07f, .055f, .05f };   // Pro .04 → .05 (2026-12-19, Pro dengesi; sıra korunur)
        public const float MUKEMMEL_Q_MIN = .45f, MUKEMMEL_Q = .08f, MUKEMMEL_HIZ = 1.05f, MUKEMMEL_SAPMA = .7f;
        public const float ZAMAN_KOTU = .16f, ZAMAN_CEZA = 1f, ZAMAN_CEZA_MAX = .2f;
        // Donma (hit-stop, 2026-12-10; Birdie Match 473–477 ve 705): tür donması VurusTablo.P[].donma; mükemmelde en az
        // MUKEMMEL_DONMA, mükemmel smaçta SMAC_MUKEMMEL_DONMA. Rakibin vuruşlarında yalnız smaç donar (RAKIP_SMAC_DONMA):
        // her rakip vuruşunda donma akışı keser. Gerçek süre; donarken Tik koşmaz (top, oyuncular, saat birlikte durur).
        // hitStopKapali (Hareketi Azalt; His her kare yazar) açıkken donma ve ek ağır çekim yok, ses ve titreşim kalır.
        public const float MUKEMMEL_DONMA = .06f, SERVIS_MUKEMMEL_DONMA = .08f, SMAC_MUKEMMEL_DONMA = .14f, RAKIP_SMAC_DONMA = .05f, DONMA_MAX = .16f;
        // Önemli sayı ağır çekimi (2026-12-17): break, set ya da maç sayısını sahibi alınca sayı arasının başı AGIR_SURE gerçek sn
        // AGIR_TABAN hıza iner (AGIR_IN sn'de iner, bitince AGIR_OUT sn'de çıkar). Top son sekmesini, oyuncular durup sevinmeyi
        // ağır yapar; araT maç saniyesi değişmez, yani kesme ve servis aynı akışla gelir. Gerçek süre: ara 1,2 sn → ~1,8 sn,
        // maç sonu 2,6 → ~3,2 sn (yaklaşık; BotMac ölçer). Kaçırılan (kurtarılan) önemli sayıda ağır çekim yok. Online ve antrenmanda yok.
        // Hareketi Azalt'ta da kalır: zaman yavaşlar, ekranda sarsıntı ya da büyüme yok (pencere ağır çekimi gibi).
        public const float AGIR_TABAN = .3f, AGIR_SURE = .8f, AGIR_IN = .12f, AGIR_OUT = .3f;
        public Kritik SonKritik { get; private set; } public bool SonKritikAlindi { get; private set; } public float AgirKalan => agirT;
        public const float PATLA_OUT = .05f;   // kendi vuruşumdan sonra pencere ağır çekiminin açılma süresi (gerçek sn; öteki vuruşlarda PENCERE_OUT)

        public readonly Skor skor = new Skor();
        public readonly Ball b = new Ball();
        public readonly Athlete me = new Athlete(), op = new Athlete();
        public readonly MatchOptions o; public readonly Style stil; public readonly Surface zemin;
        public Faz faz; public float t, zamanK = 1f, araT, servisT;
        public int sonVuran = -1, sekme, ralli, servisHata; public bool servis, topCanli, letAday;
        public Gelen gelen; public int gelenTaraf = -1;
        public Vurus sonVurus; public string sonNeden = "";
        // Kamera ve animasyon kancaları (2026-12-10): son vuruş ve son sekme olayının kopyası (olay tamponu yalnız bir kare
        // geçerli, bunlar kalıcı). Donma > 0 iken maç saati durur (hit-stop): kamera bunu "darbe anı" olarak okuyabilir.
        public GameEvent sonVurusEv, sonSekmeEv;
        public float Donma { get { return donma; } }
        public float VurusGecen { get { return t - vurusT; } }   // son vuruştan beri maç sn (BallView: topun raketten çıkışı)
        // Görünüm konumu (2026-12-10 akşam): Tik 1/240 sn, kare 1/60 sn. Ağır çekimde kare başına 1,8–3 Tik düşer; görünüm
        // doğrudan b.x okuyunca top bir karede 2, ötekinde 3 adım ilerliyor, hız %30–50 dalgalanıyordu (ağır çekimde titrek
        // top; takılma kuralı). Görünüm artık son iki Tik arasında birikim oranıyla ara değer okur: top (gbx, gby, gbz) ve
        // oyuncular (Athlete.gx, gy). Kurallar ve tahmin b.x'i kullanmaya devam eder; bu yalnız çizim konumudur.
        public float gbx, gby, gbz; float pbx, pby, pbz;
        public bool hitStopKapali;
        public readonly GameEvent[] ev = new GameEvent[32]; public int evN;
        // İstatistik (maç sonu özeti ve BotMac)
        public readonly int[] ace = new int[2], ciftHata = new int[2], kazanan = new int[2], hataSayi = new int[2];
        public int ilkServisAtilan, ilkServisIceri, enUzunRalli, sayiAdet, ralliToplam, mukemmelBen;
        // Uzun ralli (2026-12-17, yasin: "10 vuruşu geçen rallilerde kamera yakınlaşsın, seyirci sesi yükselsin, sayıyı alana ekstra
        // ödül"). Eşik görünen sayaçtır (Hud "Ralli N", servis sayılmaz): sayaç 10'u geçince, yani 11. karşılıkta uzun ralli başlar.
        // Kamera ve seyirci UzunRalli'yi rallinin içinde okur; sayı bitince kazanan taraf uzunRalliKazanilan'a yazılır (ödül Game'de).
        public const int UZUN_RALLI = 11;
        public readonly int[] uzunRalliKazanilan = new int[2];
        // Görev defteri sayaçları (2026-12-19, Core/Gorev.cs): smaçla kazanılan sayı (son vuruş smaç ve sayıyı vuran aldı) ve
        // kırılan servis (oyunu karşılayan taraf aldı; tie-break oyunu sayılmaz, orada servis sayı sayı değişir).
        public readonly int[] smacSayi = new int[2], servisKirdi = new int[2];
        public bool UzunRalli { get { return ralli >= UZUN_RALLI; } }

        readonly Random rng; float birikim, vurusT, donma, donmaSira, donmaBekle, agirT, oncekiRpm; SwipeInput tampon; float tamponT = -9f; bool dokundu, savurOlay, patla;

        // Sayı klibi (2026-12-19, Core/SayiKlibi.cs): tohum ve girdi kaydı. Kayıt yalnız KaydiBaslat çağrılınca tutulur (GameRoot maçta).
        public readonly int Tohum; public MacKaydi Kaydi { get; private set; }
        public void KaydiBaslat() { if (!Antrenman && Kaydi == null) Kaydi = new MacKaydi(Tohum, o); }

        public Match(int seed, MatchOptions opt)
        {
            Tohum = seed; o = opt ?? new MatchOptions(); stil = o.stil ?? new Style(); zemin = o.zemin ?? Surface.Sert; rng = new Random(seed);
            skorAyar = o.skor ?? new SkorAyar { ciftler = false }; skor.Sifirla(skorAyar, o.ilkServis);   // skorAyar: taktik maç uzunluğunu okur (RakipTaktik.cs)
            me.hiz *= Ilerleme.Carpan(Yet(Yetenek.Ayak), Ilerleme.AYAK_HIZ);
            op.hiz = o.canli ? me.hiz : stil.hiz; me.x = op.x = Court.MID; me.y = Court.L + .8f; op.y = -.8f;
            me.px = me.gx = me.x; me.py = me.gy = me.y; op.px = op.gx = op.x; op.py = op.gy = op.y;
            if (stil.fileci && o.taktik && !Antrenman) PlanKur(Taktik.File);
            ServisKur();
            if (Antrenman)
            {   // antrenman maçtaki gibi servis yerinden başlamaz (2026-12-17 kesme): oyuncular kurulum yerinde kalır, eskisi gibi
                me.x = me.px = me.gx = Court.MID; me.y = me.py = me.gy = Court.L + .8f; op.x = op.px = op.gx = Court.MID; op.y = op.py = op.gy = -.8f;
                AntBaslat();
            }
        }

        // Yetenek kademesi (2026-12-10, Core/Ilerleme.cs): yalnız benim tarafım; rakibin gücü Style'dan gelir.
        int Yet(Yetenek y) { return o.yetenek != null && o.yetenek.Length > (int)y ? o.yetenek[(int)y] : 1; }
        Athlete A(int taraf) { return taraf == 0 ? me : op; }
        static int Taraf(float y) { return y > Court.NET ? 0 : 1; }
        static float Sag(int taraf) { return taraf == 0 ? 1f : -1f; }   // oyuncunun sağı +x mi (raket hep sağ elde)
        float Rnd() { return (float)rng.NextDouble(); }
        float Gauss() { double u = 1.0 - rng.NextDouble(), v = rng.NextDouble(); return (float)(Math.Sqrt(-2.0 * Math.Log(u)) * Math.Cos(2.0 * Math.PI * v)); }
        static float Clamp(float v, float a, float c) { return v < a ? a : v > c ? c : v; }
        static float Hyp(float a, float c) { return (float)Math.Sqrt(a * a + c * c); }
        void Emit(Ev tip, int taraf, float x, float y, float z, float guc = 0, Vurus v = Vurus.Guvenli)
        { if (evN < ev.Length) ev[evN++] = new GameEvent { tip = tip, taraf = taraf, x = x, y = y, z = z, guc = guc, vurus = v, zemin = zemin, zamanlama = float.NaN, cizgi = float.NaN }; }
        void Emit(GameEvent g) { if (evN < ev.Length) ev[evN++] = g; }
        void FileAlan(int n, BallEv e) { if (evN > n) { ev[n].hiz = e.fv; ev[n].vy = e.fvy; } }

        // ---------- servis ----------
        public int Servisci { get { return AntServis ? 0 : skor.ServisciTaraf; } }
        public bool IkinciServis { get { return servisHata >= 1; } }
        // Servis karesinin orta x'i: sağdan (deuce) atan ben isem kare x < MID, rakipse x > MID (Court.InServiceBox ile aynı).
        float KareX(int sv, bool sagdan) { bool buyuk = sv == 0 ? !sagdan : sagdan; return buyuk ? Court.MID * 1.5f : Court.MID * .5f; }

        // Sayı arası (2026-12-17, yasin: "sayı olduktan sonra sevinç ve servis anına geçiş olsun, yürümesinler normaldeki gibi, bu
        // nabzı ve heyecanı düşürüyor"): eskiden (2026-12-13) iki oyuncu sayıdan ARA_YURU sn sonra servis yerine YURU_HIZ ile
        // yürüyordu, sayı sonundan servis hazıra ortalama ~2 sn (BotMac). Şimdi sayı biter, oyuncular olduğu yerde durur, kazanan
        // SEVINC_SURE boyunca sevinir (görünüm: SporcuView sevinç hareketi; benimki dükkandan alınan), sonra yayındaki gibi kesme:
        // iki oyuncu servis yerinde belirir (Kesme sayacı artar; görünüm ara değer almaz, kamera yayları oturur) ve servis hemen
        // hazırdır. Rakibin servisi kesmeden RAKIP_SERVIS_BEKLE (+ rastgele RAKIP_SERVIS_OYNA) sn sonra (eskiden 1,3–1,8 sn; atış
        // ATIS_IDEAL'den uzun kalmalı ki kupa pozu ve atış görünsün). Servis hatası ve let arası (HATA_SURE) sevinçsiz, aynı kesmeyle.
        // YURU_HIZ yalnız sayı arası hız sınırı olarak kalır (oyuncu durana kadar koşmaz).
        // 2026-12-28: servis atışı gerçekçi uzunluğa çıktı (ATIS_IDEAL .62 → .80). Maç uzamasın diye sayı arası 1,2 → 1,1 sn (sevinç klibi 1,1 sn) ve rakibin rasgele
        // beklemesi 0–0,2 → 0–0,1 sn: özel kupalarda medyan 3,1–4,0 dk (sınır 4).
        // 2026-12-17 (yasin: "sayı aralarında minimal bir sevinç ve maç sonunda da bir sevinç olacak ... daha hızlanması lazım,
        // odak kaybı olmaması lazım"): sayı arası sevinç kısa kaldı; maçı bitiren sayıdan sonra MAC_SONU_SURE boyunca büyük
        // sevinç (görünüm: SporcuView), sonra maç sonu ekranı. Rakibin servis beklemesi 0,8–1,1 sn yerine 0,7–0,9 sn (atış
        // ATIS_IDEAL = 0,62 sn hâlâ sığar, rakip atıştan önce 0,1–0,3 sn durur).
        // 2026-12-22 maç sonu çekimi (yasin: "Maç sonu sevinç için sevince yaklaşan bir plan"; Game/SonCekim.cs): kamera kazanana
        // kesip yaklaştığı için sevinç okunacak kadar uzar: galibiyet 2,6 → 3,2 sn, kariyer finali galibiyeti 4,6 (raket selamı ve
        // kortun açılışı), kayıp 3,0. Oyun sn; maç sayısının ağır çekimi üstüne ~0,6 gerçek sn ekler. Oyuncu MAC_SONU_GEC'ten
        // sonra dokunursa sevinç biter, maç sonu ekranı gelir (kart ya da yazı yok; son vuruşun parmağı erken geçirmesin diye beklenir).
        public const float SEVINC_SURE = 1.1f, MAC_SONU_SURE = 3.2f, MAC_SONU_FINAL = 4.6f, MAC_SONU_KAYIP = 3.0f, MAC_SONU_GEC = 1.3f, YURU_HIZ = 2.2f, KARSILAYAN_PAY = .5f, RAKIP_SERVIS_BEKLE = .85f, RAKIP_SERVIS_OYNA = .1f;
        public int Kesme { get; private set; }
        public float MacSonuSure { get { return skor.MacKazanan == 0 ? o.final ? MAC_SONU_FINAL : MAC_SONU_SURE : MAC_SONU_KAYIP; } }
        // Maçı bitiren sayıdan beri geçen oyun sn (sevinç bitince MacSonuSure'de kalır); maç sürerken −1. Çekim, sevinç ve HUD okur.
        public float MacSonuT { get { return !skor.MacBitti || Antrenman ? -1f : macSonuGec >= 0f ? macSonuGec : faz == Faz.Bitti ? MacSonuSure : faz == Faz.Ara ? Math.Max(0f, MacSonuSure - Math.Max(0f, araT)) : -1f; } }
        float macSonuGec = -1f;   // oyuncu sevinci geçtiyse o andaki MacSonuT: kamera olduğu planda kalır, sonraki plana sıçramaz

        // Servis rutini (2026-12-19, yasin: "tennise cepten top çıkarma veya kenardan top isteme sahneleri eklensin mi bu hızı biraz
        // düşürebilir, bir de servis sahnesinde de hazırlık ve servis anına kadar olan kısmı tekrardan değerlendirelim"; seçim
        // "Önerilen paket"). Eskiden servisçi kesmeden hemen sonra kupa pozunda donup bekliyor, top sağ kalçanın yanında duruyordu;
        // atış kolu ve ağırlık sallanması maçta hiç oynamıyordu. Gerçek teniste sağ elli servisçi topu sol elinde tutar, birkaç kez
        // sektirir, sonra ağırlığını geri verip sol kolla atar, kupa pozuna top tepedeyken varır; ilk servis hatasından sonra ikinci
        // topu cebinden (sol şort cebi) çıkarır. Core yalnız zamanı ve durumu verir, hareket görünümdedir (SporcuView prosedürel kol,
        // BallView elde top):
        //  - Rakip her servisten önce bir kez sektirir: servis beklemesi SEKTIR_SURE uzar (RakipSektir 0→1). Online'da ve
        //    antrenmanda yok (Sektirir). Bot ölçümü (BotMac, 2026-12-19): sayı başına +0,28 sn, kariyer maçına ~+4–5 sn.
        //  - Benim servisimde sektirme yalnız görünümdür: parmağımı beklerken döngüde sektiririm, dokununca atış hemen başlar
        //    (süre eklemez, girdi gecikmez).
        //  - Cepten top: ilk servis hatasının arasında (HATA_SURE, süre değişmez) servisçi ikinci topu cebinden alır (CepT).
        //  2026-12-23 (yasin: "Tüm rakiplerin servis rutini farklılaşmalı ... bizim oyuncumuz da bazen sektirmeli, bazen düz"):
        //  tek sabit sektirme (SEKTIR_SURE 0,55 sn) yerine rakibin kendi rutini (Style.Rutin, Core/ServisRutini.cs): sektirme sayısı,
        //  tempo, eğilme, bakış. Servis beklemesi RAKIP_SERVIS_BEKLE + rutinin süresi (+ en çok RAKIP_SERVIS_OYNA); RakipRutinT
        //  rutinin saatidir (0'dan Sure'ye), RakipSektir aynı saatin 0–1 oranı. Benim kaç kez sektireceğim BenSektir (görünüm).
        public const float SEKTIR_SURE = .55f;   // eski sabit (#58); BotMac karşılaştırması için kalır
        float servisT0, rutinSure; bool cepAra; int sayiNo = -1;
        public bool Sektirir { get { return (!o.online || o.canli) && !Antrenman; } }   // canlı: süre eklemez, servisi arkadaş atar
        public Rutin RakipRutin { get { return stil.Rutin; } }
        public float RakipRutinSure { get { return rutinSure; } }
        public float RakipRutinT { get { if (faz != Faz.Servis || Servisci != 1 || !Sektirir || atisT >= 0f) return float.NaN; float g = servisT0 - servisT; return g < rutinSure ? g : float.NaN; } }
        public float RakipSektir { get { float g = RakipRutinT; return float.IsNaN(g) || rutinSure <= 0f ? float.NaN : g / rutinSure; } }
        public int RutinSayi(int taraf) { return taraf == 1 ? RakipRutin.Sayi(IkinciServis) : BenSektir; }
        public int BenSektir { get; private set; }
        public bool TopElde { get { return faz == Faz.Servis && atisT < 0f; } }
        public float CepT { get { return cepAra && faz == Faz.Ara ? HATA_SURE - araT : float.NaN; } }

        // Taraf değişimi arası (2026-12-17, yasin: "gerçek tenisteki gibi tek oyunlardan sonra taraf değiştirmede kısa bir ara:
        // skor özeti ve rakibin zaafına dair tek satırlık koç ipucu"). Skor tek toplamlı oyun bitince Olay.TarafDegis verir
        // (set sonu ve biten tie-break dahil); o sayının arası sevinçten sonra DEGISIM_SURE uzar, görünüm (Hud) bu sürede skor
        // özeti ve KocIpucu kartını gösterir. Tie-break içindeki 6 sayılık değişimde ara yok (Oyun olayı yok; gerçekte de
        // oyuncular dinlenmeden yer değiştirir), maçı bitiren sayıda yok (maç sonu sevinci). Oyuncu karta dokunursa
        // DEGISIM_GEC_MIN sonra ara biter. MatchOptions.degisimArasi false ise ara hiç yok (online maç oyunu durdurmasın).
        public const float DEGISIM_SURE = 2.8f, DEGISIM_GEC_MIN = .4f;
        bool degisim;
        public bool Degisim { get { return degisim; } }
        public bool DegisimGoster { get { return degisim && faz == Faz.Ara && araT <= DEGISIM_SURE; } }
        public int DegisimSayisi { get; private set; }
        public string KocIpucu { get; private set; } = "";
        public bool KocVeri { get; private set; }   // ipucu maçtaki sayılardan mı çıktı (false: rakibin tarzından)

        // Rakibin zaafı (maç boyunca birikir): rakip hatası, son vuruşunun kalite nedeniyle sayılır (Kalite: Uzandın, Zorlandın /
        // Koşarken, Alçak top, Yüksek top); benim vuruşuma yetişemediği sayı köşe ya da kısa top (drop) sayılır. Backhand
        // tarafı ayrıca: hata oranı forehand'in 1,5 katıysa. File: fileye çıkıp kazandığım sayılar.
        public const int Z_KOSE = 0, Z_BASKI = 1, Z_ALCAK = 2, Z_YUKSEK = 3, Z_KISA = 4, ZAAF_N = 5, KOC_ESIK = 2;
        public readonly int[] zaaf = new int[ZAAF_N];
        public int rakipBhVurus, rakipFhVurus, rakipBhHata, rakipFhHata;
        int rakipNeden = -1; bool rakipBh;
        void RakipHata() { if (rakipNeden >= 0) zaaf[rakipNeden]++; if (rakipBh) rakipBhHata++; else rakipFhHata++; }

        void KocSec()
        {
            int en = -1, n = 0;
            for (int i = 0; i < ZAAF_N; i++) if (zaaf[i] > n) { n = zaaf[i]; en = i; }
            int bh = rakipBhHata * Math.Max(1, rakipFhVurus) * 2 >= rakipFhHata * Math.Max(1, rakipBhVurus) * 3 ? rakipBhHata : 0;
            if (bh > n) { n = bh; en = 10; }
            if (fileKazandi[0] > n) { n = fileKazandi[0]; en = 11; }
            KocVeri = n >= KOC_ESIK;
            if (!KocVeri) { KocIpucu = Dil.T(stil.ipucu != "" ? stil.ipucu : KOC_GENEL); return; }
            switch (en)
            {
                case Z_KOSE: KocIpucu = Dil.F("Köşede zorlanıyor ({0} sayı). Topu iki yana aç.", n); break;
                case Z_BASKI: KocIpucu = Dil.F("Koşunca {0} hata yaptı. Onu sağa sola koştur.", n); break;
                case Z_ALCAK: KocIpucu = Dil.F("Alçak topta {0} hata yaptı. Slice ile alçak oyna.", n); break;
                case Z_YUKSEK: KocIpucu = Dil.F("Yüksek topta {0} hata yaptı. Topspin ile yükselt.", n); break;
                case Z_KISA: KocIpucu = Dil.F("{0} kez kısa topa yetişemedi. Drop dene.", n); break;
                case 10: KocIpucu = Dil.F("Backhand'den {0} hata yaptı. Backhand'ine oyna.", n); break;
                default: KocIpucu = Dil.F("Filede {0} sayı aldın. Kısa toptan sonra fileye çık.", n); break;
            }
        }
        public const string KOC_GENEL = "Topu köşelere dağıt, onu koştur.";
        const float ANT_YURU = .35f; float antAraGecen = -1f; bool antYurudu;   // yalnız antrenman: arada hazır yere yürüyüş (eski ARA_YURU)
        void ServisYeri()
        {
            int sv = Servisci, al = 1 - sv; bool sag = Sagdan; Athlete s = A(sv), r = A(al);
            float yan = sag ? 1f : -1f;
            s.hx = Court.MID + Sag(sv) * yan * 1.0f; s.hy = sv == 0 ? Court.L + .35f : -.35f;
            r.hx = KareX(sv, sag) + (KareX(sv, sag) - Court.MID) * .35f; r.hy = al == 0 ? Court.L + 1.5f : -1.5f;
            s.manualT = r.manualT = 0; s.toparT = r.toparT = 0; s.file = r.file = false;
        }

        void ServisKur()
        {
            int sv = Servisci, al = 1 - sv; Athlete s = A(sv), r = A(al);
            ServisYeri(); NefesServis(); s.prepT = r.prepT = float.NaN; s.klip = "serve_setup"; r.klip = "ready_return";
            Yerles(s); Yerles(r); Kesme++;
            faz = Faz.Servis; servis = true; topCanli = false; sekme = 0; ralli = 0; letAday = false; sonVuran = -1; gelenTaraf = -1; gelen = new Gelen();
            degisim = false; rakipNeden = -1; rakipBh = false;
            benBaski = rakipBaski = 0f;   // baskı sayı içindir; okuma sayılar arası sürer (rakip maç boyunca kalıbını okur)
            if (!IkinciServis) sayiNo++;
            rutinSure = Sektirir ? ServisRutini.Sure(RakipRutin, IkinciServis) : 0f;
            bool onemli = (skor.OyunNoktaMaske & (1 << al)) != 0 || skor.SetNoktaMaske != 0 || skor.MacNoktaMaske != 0;
            BenSektir = Sektirir ? ServisRutini.BenSayi(sayiNo, IkinciServis, onemli, skor.PuanHam(0) + skor.PuanHam(1) == 0 && !skor.TieBreakMi) : 0;
            servisT = RAKIP_SERVIS_BEKLE + rutinSure + Rnd() * RAKIP_SERVIS_OYNA; servisT0 = servisT; cepAra = false; tamponT = -9f; atisT = -1f; atisDokunma = false;
            b.vx = b.vy = b.vz = b.wx = b.wy = b.wz = 0;
        }

        // Kesme: oyuncu servis yerine konur, hız sıfır; önceki Tik ve görünüm konumu da oraya (Gorunum bir kare ara değer almasın).
        static void Yerles(Athlete a) { a.x = a.px = a.gx = a.hx; a.y = a.py = a.gy = a.hy; a.vx = a.vy = 0f; }

        public bool ServisHazir { get { Athlete s = A(Servisci), r = A(1 - Servisci); return faz == Faz.Servis && Hyp(s.x - s.hx, s.y - s.hy) < .25f && Hyp(r.x - r.hx, r.y - r.hy) < KARSILAYAN_PAY; } }

        // Benim servisim: kaydırma hızı = güç, yatay yön = nişan (Birdie SwipeServe ile aynı fikir). Dokunma = güvenli servis.
        public bool SwipeServe(SwipeInput sw)
        {
            if (Kaydi != null && faz != Faz.Bitti) Kaydi.Ekle(new KayitAdim { op = KayitOp.Servis, sw = sw });
            return ServisGirdi(sw);
        }
        bool ServisGirdi(SwipeInput sw)
        {
            if (faz != Faz.Servis || Servisci != 0 || !ServisHazir || !CanliServisAcik) return false;
            atisTek = atisT < ATIS_MIN && atisDokunma && !sw.tap; tampon = sw; tamponT = t; return true;   // girdi bir sonraki Tik'te işlenir: olaylar Update'in olay tamponuna düşsün
        }
        void BenServis(SwipeInput sw)
        {
            // pt birimi (2026-12-10): eski referans piksel eşikleri × 1,33 (hız .4 → .55, aralık 1,8 → 2,4; nişan payı 40 → 53).
            // Yön standardı (2026-12-15): servis de rallideki 5 sabit şeridi kullanır (VurusTablo.Serit); aynı jest kareye hep aynı yere.
            float guc = sw.tap ? .3f : Clamp((sw.speed - .55f) / 2.4f, 0f, 1f), nisan = sw.tap ? 0f : VurusTablo.Serit(sw);
            float zaman = atisDokunma && !sw.tap && !atisTek ? atisT - ATIS_IDEAL : float.NaN;
            bool slice = !sw.tap && Math.Abs(sw.dx) >= SLICE_SERVIS_YAN * Math.Max(1f, Math.Abs(sw.dy)) && Math.Abs(sw.dx) >= SLICE_SERVIS_MIN;
            tamponT = -9f; TarzServis(guc, nisan, slice); ServisAt(0, guc, nisan, zaman, slice);
        }

        // İki servis hakkı (ITF Kural 15–16): ilk servis düz ve hızlı (38–55 m/s), ikinci kick (30–36 m/s, yoğun üst + yan dönüş):
        // FizikOlc'ta kick fileyi ~0,5 m üstten geçip karede kalıyor, bu yüzden ikinci servis kendiliğinden güvenli.
        // Slice servis (2026-12-13, yasin: "vuruşlar tenise uygun olmalı"): gerçek teniste ilk servisin üçüncü türü. Topun yanına
        // vurulur, yan dönüş (~2.800 rpm; profesyonel slice servis 2.000–3.000) topu nişan yönünde dışa kıvırır; düz servisten ~%8 yavaştır ama sekmeden sonra da kaçar
        // ve sağdan atılınca karşılayanı kortun dışına çeker. Hareket: hangi yöne olursa olsun yana baskın kaydırma (yön nişandır) (|dx| ≥ SLICE_SERVIS_YAN·|dy|, en az SLICE_SERVIS_MIN pt);
        // aşağı-yukarı kaydırma eskisi gibi düz servistir. Klip adı serve_flat kalır; görünüm servisK = 2 ise serve_slice oynatır (SporcuView.ServisKlip, 2026-12-26). İkinci serviste
        // yana kaydırma kick'i değiştirmez (güvenli ikinci servis kuralı korunur). Kesen rakip (Style.kesme > 0, ör. Kesici)
        // geniş nişanlı ilk servislerinin kesme × RAKIP_SLICE kadarını slice atar; öteki rakipler eskisi gibi (denge bantları,
        // BotMac Kariyer satırı: her rakibe slice verince ilk turnuva 18/36 → 17/36 düştü). Bot (BotMac) dikey kaydırır.
        public const float SLICE_SERVIS_YAN = 1f, SLICE_SERVIS_MIN = 90f, SLICE_SERVIS_HIZ = .92f, SLICE_SERVIS_RPM = 2800f, SLICE_SERVIS_UST = 400f, RAKIP_SLICE = 1f;
        // Yan dönüşün işareti (Ball: ω × v Magnus): +1 topu +x'e kıvırır. Ölçüm tool/unity_test/BotMac.cs "Slice servis" satırı.
        static float YanIsaret(float dis) { return dis * YAN_X; }
        const float YAN_X = 1f;
        // Ralli falsosu (VurusTablo FALSO): ekranda sağa (+1) bombe → top kendi sağına kıvrılsın. Ölçüm (17 Ara, Court.Aim + Ball,
        // −y'ye vuran oyuncu): yan +2.500 rpm yolu −x'e 0,37 m büker, yani sağa kıvırmak için yan eksi. Rakip falso atmaz; ona
        // açılırsa +y yönü için işaret yeniden ölçülmeli (BotMac "Falso" satırı yalnız oyuncuyu ölçer).
        static float FalsoYan(int taraf, float falso) { return taraf != 0 || falso == 0f ? 0f : -VurusTablo.FALSO_RPM * falso * YAN_X; }
        void ServisAt(int sv, float guc, float nisan, float zaman = float.NaN, bool slice = false)
        {
            bool muk = false; float zHiz = 1f, zSap = 1f;
            if (!float.IsNaN(zaman))
            {
                float az = Math.Abs(zaman), pen = SERVIS_MUK[(int)o.kip] * (1f - SERVIS_GUC_DAR * guc);
                if (az <= pen) { muk = true; zHiz = SERVIS_MUK_HIZ; zSap = SERVIS_MUK_SAPMA; }
                else { float c = Math.Min(1f, (az - pen) / SERVIS_ZAMAN_ARALIK); zHiz = 1f - SERVIS_ZAMAN_HIZ * c; zSap = 1f + SERVIS_ZAMAN_SAPMA * c; }
            }
            atisT = -1f; atisDokunma = false;
            Athlete s = A(sv); bool ikinci = IkinciServis, sag = Sagdan; slice = slice && !ikinci;
            float cx = KareX(sv, sag), tx = cx + nisan * (Court.MID * .5f - .3f);
            float d = Court.SERVIS * (.80f + .17f * guc), ty = sv == 0 ? Court.NET - d : Court.NET + d;
            float sig = (.48f + 2.0f * guc * guc) * (ikinci ? .9f : 1f) * (sv == 0 ? KIP_SAPMA[(int)o.kip] : stil.hata);
            if (sv == 0) sig /= Ilerleme.Carpan(Yet(Yetenek.Servis), Ilerleme.SERVIS_SAPMA);
            if (sv == 0)
            {   // Tutarlı servis (2026-12-12): zar yok. Pencere içinde top nişana gider; geç kalan servis uzar (top düşerken
                // raket yüzü açık) ve dışa kaçar, erken servis de uzar (top yükselirken alttan vurulur) ve içe kaçar. Sapma güçle
                // büyür (sig) ve sert servisin Mükemmel penceresi daralır (SERVIS_GUC_DAR): güç, zamanlama hassasiyetiyle ödenir.
                float zo = float.IsNaN(zaman) ? 0f : (zaman > 0 ? 1f : -1f) * Math.Min(1f, Math.Max(0f, Math.Abs(zaman) - SERVIS_MUK[(int)o.kip] * (1f - SERVIS_GUC_DAR * guc)) / SERVIS_ZAMAN_ARALIK);
                ty -= Math.Abs(zo) * sig * SERVIS_ZAMAN_DERIN; tx += zo * sig * SERVIS_ZAMAN_YAN * Sag(0);
            }
            else { sig *= zSap; tx += Gauss() * sig; ty += Gauss() * sig * .9f; }
            float v = zHiz * (ikinci ? 30f + 6f * guc : 38f + 17f * guc) * (sv == 0 ? Ilerleme.Carpan(Yet(Yetenek.Servis), Ilerleme.SERVIS_HIZ) : 1f), top = ikinci ? 3600f : 600f, yan = ikinci ? 1400f * Sag(sv) : 0f;
            if (slice)
            {   // Sağ elli oyuncunun slice'ı hep servis atanın soluna kıvrılır: sağdan (deuce) atınca karenin dışına, soldan
                // (avantaj) atınca T'ye ve karşılayanın gövdesine. Raket hep sağ elde (CLAUDE.md), yani yön Sag(sv)'den gelir.
                v *= SLICE_SERVIS_HIZ; top = SLICE_SERVIS_UST; yan = SLICE_SERVIS_RPM * YanIsaret(-Sag(sv));
            }
            b.x = s.x + Sag(sv) * SERVIS_SAG; b.y = s.y + (sv == 0 ? -SERVIS_ON : SERVIS_ON); b.z = SERVIS_Z;
            float vx, vy, vz; AimInfo info;
            Court.Aim(b.x, b.y, b.z, tx, ty, v, top, yan, ikinci ? .25f : .06f, out vx, out vy, out vz, out info);
            b.vx = vx; b.vy = vy; b.vz = vz; b.wx = info.wx; b.wy = info.wy; b.wz = info.wz;
            faz = Faz.Ralli; topCanli = true; servis = true; sekme = 0; sonVuran = sv; sonVurus = Vurus.Servis; vurusT = t; letAday = false;
            if (!ikinci) { ilkServisAtilan++; ilkAtilan[sv]++; }   // taraf ayrımlı sayaç: Core/MacIstat.cs
            NefesVur(sv, Vurus.Servis); s.klip = ikinci ? "serve_kick" : "serve_flat"; s.klipT = 0;
            bool svVole = sv == 1 && !ikinci && FileTaktik && Rnd() < (stil.fileci ? FILECI_SV : TAKTIK_SV) * TaktikGuc;   // servis-vole (RakipTaktik.cs); zar yalnız File taktiğinde
            if (svVole) { s.file = true; fileCikis[1]++; taktikFile[(int)RakipTaktik]++; }
            Toparlan(sv, tx);
            GelenHesapla(1 - sv);
            var g = new GameEvent { tip = Ev.Servis, taraf = sv, x = b.x, y = b.y, z = b.z, guc = v / 55f, vurus = Vurus.Servis, hiz = v, donus = top, aci = info.elev * 57.29578f, vx = b.vx, vy = b.vy, zemin = zemin, zamanlama = zaman, mukemmel = muk, servisK = (byte)(ikinci ? 1 : slice ? 2 : 0), cizgi = float.NaN };
            Emit(g); sonVurusEv = g;
            if (svVole) { g.tip = Ev.FileCikis; Emit(g); g.tip = Ev.Servis; }
            if (muk && sv == 0) { g.tip = Ev.Mukemmel; g.guc = 1f; Emit(g); mukemmelBen++; guc01 = Math.Min(1f, guc01 + GUC_MUKEMMEL); }
            // Benim sert ilk servisim kısa "tok temas" alır (Sert vuruşla aynı 30 ms); ikinci servis ve rakip servisi donmaz.
            // 2026-12-28: tam zamanında atılan servis de (hangi hak olursa olsun) Mükemmel vuruş kadar tutulur.
            // Temiz servisin hepsi (kick, slice, yumuşak ilk servis) en az bir kare tutulur; mükemmel servis oyunun en büyük vuruşu, öteki mükemmellerden uzun.
            if (sv == 0) { DonmaSirala(muk ? SERVIS_MUKEMMEL_DONMA : VurusHis.Donma(VurusHis.Sinif(g), !ikinci && guc > .6f ? VurusTablo.P[(int)Vurus.Sert].donma : 0f)); patla = true; }
            if (sv == 0 && Antrenman) AntVurdu(Vurus.Servis, muk);
            if (o.canli && sv == 0) CanliVurdum(g, false, false, 1f);
        }

        // ---------- karşılama tahmini ----------
        // Okuma ve toparlanma (2026-12-13, yasin kartta "Kazanan vuruş + rakip koştursun"). ML ajanı (ml-sonuc r5/r6) yalnız
        // ortaya topspin oynayıp kazanıyordu: sayıların neredeyse tamamı rakip hatasıydı, kazanan vuruş yoktu. Ölçülen kök neden:
        //  • Rakip tekrarı cezalandırmıyordu. Artık art arda aynı türde ve aynı bölgeye (OKUMA_ESIK m) gelen topu "okur": her
        //    tekrarda kalitesi OKUMA_Q artar (en çok OKUMA_MAX tekrar); hatası azalır, hücumu artar. Tekdüze bot %52 → %38.
        //  • Zorlanan oyuncu hemen merkeze dönüyordu, açık kort hiç oluşmuyordu. Artık vuruştaki baskı (Kalite cB, 0..1) kadar
        //    geç toparlanır (rakip TOPAR_BASKI_R, ben TOPAR_BASKI_B sn): rakibi köşeye koşturup açık tarafa vurmak kazanan vuruş
        //    olur (açık köşe botu: kazanan vuruş sayıların %3ü → %19u). Ben de aynı kurala tabiyim (oyuncu zorlanırsa açık kalır). Tahmin değil BotMac tanı ölçümü; cihazda hissi bak.
        //    Taban hatası, yan çizgi sınırı, derin karşılama sınırı ve koşarken isabet cezası da denendi; ya etkisizdi ya
        //    çeşitli oynayanı da aynı ölçüde cezalandırdı (tool/unity_test/BotMac.cs "Tekdüze sömürü" bloğu).
        public const float OKUMA_Q = .2f, OKUMA_ESIK = 1.6f, TOPAR_BASKI_R = 1.2f, TOPAR_BASKI_B = 1.2f;
        public const int OKUMA_MAX = 4;
        int okuma; float okumaX = -99f; Vurus okumaTip;
        float benBaski, rakipBaski;
        public int Okuma => okuma;
        void GelenHesapla(int al)
        {
            if (al == 1 && Makineli) { gelenTaraf = -1; gelen = new Gelen(); return; }   // antrenman makinesi topu geri vurmaz
            Athlete a = A(al); gelenTaraf = al; gelen = new Gelen();
            var sim = Court.Simulate(b, zemin, true); if (o.canli) CanliUcus(al, sim, false);
            a.tepkiT = al == 0 || o.canli ? KIP_TEPKI[(int)o.kip] : stil.tepki; a.split = 1f; Emit(Ev.Split, al, a.x, a.y, 0);
            if (!sim.net.var || !sim.net.ok || !sim.sekti || sim.disari || Taraf(sim.y) != al) return;   // dışarı / file: karşılayan bırakır
            if (servis && !Court.InServiceBox(sim.x, sim.y, sonVuran == 0, Sagdan)) return;
            gelen.ix = sim.x; gelen.iy = sim.y;
            if (al == 1 && !servis && !o.canli) { okuma = Math.Abs(sim.x - okumaX) < OKUMA_ESIK && sonVurus == okumaTip ? okuma + 1 : 0; okumaX = sim.x; okumaTip = sonVurus; }
            bool filede = !servis && (a.file || Math.Abs(a.y - Court.NET) < 5f);
            float sag = Sag(al), enIyi = -1e9f, pz = 0; int n = sim.path.Count;
            for (int i = 0; i < n; i++)
            {
                PathPt p = sim.path[i]; bool cikiyor = p.z > pz; pz = p.z;
                if (Taraf(p.y) != al) continue;
                bool once = p.t < sim.t;
                if (once) { if (!filede || p.z < (a.file ? VOLE_Z_MIN : .7f) || p.z > 2.6f) continue; }
                else if (p.z < .3f || p.z > 2.4f) continue;
                if (al == 0 ? p.y > Court.L + 5f : p.y < -5f) continue;
                bool bh = (p.x - a.x) * sag < -.2f;
                float sx = p.x - sag * (bh ? -TEMAS_YAN_BH : TEMAS_YAN), uzakS = Hyp(sx - a.x, p.y - a.y), need = a.tepkiT + uzakS / KosuHiz(a) * 1.05f;
                // Koşu yönü (2026-12-12): ters yöne koşan oyuncu önce durur (ivme IVME); süre hesabı bunu saymazsa fileye
                // koşarken arkasına düşen top "yetişir" görünüp kaçıyordu. Hedefe doğru olmayan hız bileşeni / ivme kadar ek süre.
                if (uzakS > .3f) need += Math.Max(0f, a.Surat - (a.vx * (sx - a.x) + a.vy * (p.y - a.y)) / uzakS) / IVME * DONUS_PAY;
                float pay = p.t - need;
                float puan = -Math.Abs(p.z - Z_IDEAL) - (!once && cikiyor ? .3f : 0f) + (pay < 0 ? pay * 6f : 0f) + (once ? .15f : 0f);
                // Filedeki oyuncu topu erken alır: yükseklik ikinci planda, yetişebildiği en erken nokta öne geçer (yoksa ideal
                // yükseklik arkasına düşen noktada kalıyor, top başının üstünden geçip gidiyordu; voleye çıkışların %35'i).
                if (once && a.file) puan = -Math.Abs(p.z - Z_IDEAL) * VOLE_Z_AGIRLIK - p.t * VOLE_ERKEN + (pay < 0 ? pay * 6f : VOLE_ONCELIK);
                if (al == 0 && AntFile) puan = AntPuan(once, p.z, p.t, pay);
                if (puan > enIyi) { enIyi = puan; gelen.gecerli = true; gelen.x = p.x; gelen.y = p.y; gelen.z = p.z; gelen.t = t + p.t; gelen.sx = sx; gelen.sy = p.y; gelen.bh = bh; gelen.vole = once; gelen.yetisir = pay > -.2f; gelen.baski = Hyp(sx - a.x, p.y - a.y) / Math.Max(.2f, p.t - a.tepkiT); }
            }
            if (o.canli) CanliUcus(al, sim, true);
        }

        // ---------- vuruş ----------
        // Topa erişim: oyuncu merkezinden değil ideal temas noktasından (gövdenin yanında) ölçülür; böylece "topun içinden
        // geçen" vuruş değil, doğru mesafede karşılanan top iyi vuruştur (tenisin doğası: ayak işi vuruşun yarısı).
        public bool ErisimBilgi(int taraf, out float uzak, out bool bh)
        {
            Athlete a = A(taraf); uzak = 99; bh = false;
            if (faz != Faz.Ralli || !topCanli || sonVuran == taraf || sekme > 1 || (servis && sekme == 0)) return false;
            if (b.z < Z_MIN || b.z > Z_MAX || Taraf(b.y) != taraf) return false;
            float sag = Sag(taraf); bh = (b.x - a.x) * sag < 0f;
            float cx = a.x + sag * (bh ? -TEMAS_YAN_BH : TEMAS_YAN);
            uzak = Hyp(b.x - cx, b.y - a.y);
            return uzak <= (taraf == 0 ? ERISIM_BEN[(int)o.kip] : ERISIM);
        }
        public bool HitWindow() { float u; bool bh; return ErisimBilgi(0, out u, out bh); }
        public float BenKalan { get { return gelenTaraf == 0 && gelen.gecerli ? gelen.t - t : float.NaN; } }
        // Servis atışında ideal vuruş anına kalan süre (yalnız parmakla atılan topta; görünüm zamanlama halkasını bununla çizer).
        public float AtisKalan { get { return faz == Faz.Servis && Servisci == 0 && atisT >= 0f && atisDokunma ? ATIS_IDEAL - atisT : float.NaN; } }

        // Hareket → tür: kurallar ve eşikler Core/VurusTablo.cs (Hareket, Sec). Bu imza geriye uyum için (orta kademe eşikleri).
        public static Vurus SwipeTur(SwipeInput s) { return VurusTablo.Hareket(s, Kip.YariYardimli); }
        public static Vurus SwipeTur(SwipeInput s, Kip kip) { return VurusTablo.Hareket(s, kip); }

        public void OnTouchDown()
        {
            if (Kaydi != null && faz != Faz.Bitti) Kaydi.Ekle(new KayitAdim { op = KayitOp.Dokun });
            dokundu = true;
            if (DegisimGoster && DEGISIM_SURE - araT >= DEGISIM_GEC_MIN) araT = 0f;   // karta dokunan arayı geçer
            if (skor.MacBitti && faz == Faz.Ara && MacSonuT >= MAC_SONU_GEC) { macSonuGec = MacSonuT; araT = 0f; }   // maç sonu sevincini geçer
            if (faz == Faz.Servis && Servisci == 0 && ServisHazir && CanliServisAcik && atisT < 0f) { atisT = 0f; atisDokunma = true; atisOlay = true; atisTek = false; }
            else if (faz == Faz.Servis && Servisci == 0 && atisT >= 0f && atisDokunma && tampon.tap) tamponT = -9f;   // atıştan sonraki ikinci dokunuş: güvenli servis iptal, vuruşu bu parmak yapar
        }

        // Kaydırma: top erişimdeyse hemen vurur; biraz erken geldiyse TAMPON süresince bekler (Birdie "bekle" tamponu).
        public bool SwipeShot(SwipeInput sw)
        {
            if (Kaydi != null && faz != Faz.Bitti) Kaydi.Ekle(new KayitAdim { op = KayitOp.Kaydir, sw = sw });
            if (faz == Faz.Servis) return ServisGirdi(sw);
            if (faz != Faz.Ralli || sonVuran == 0) return false;
            float u; bool bh;
            // Birebir savurma (2026-12-11, yasin: "swipe hareketlerimin birebir anında gecikme olmadan oyuncunun yapabilmesi"):
            // kaydırma her zaman savurmadır. Top erişimdeyse bir sonraki Tik'te (≤ 4 ms) vurulur; değilse oyuncu yine o an
            // savurur (boş savurma: klip + Ev.Savur, ses ve hafif titreşim) ve top SAVUR_PENCERE içinde erişime girerse
            // aynı savurma topu karşılar. Eskiden erken kaydırma 0,3 sn sessizce bekliyor, oyuncu kıpırdamıyor, top sonra
            // "kendiliğinden" vuruluyordu: parmakla oyuncu arasındaki bağ kopuyordu.
            tampon = sw; tamponT = t; bool var = ErisimBilgi(0, out u, out bh);
            if (!var && topCanli && sonVuran == 1)
            {
                bool sol = gelenTaraf == 0 && gelen.gecerli ? gelen.bh : (b.x - me.x) * Sag(0) < 0f;
                me.savur = true; me.bh = sol; me.klipT = 0; me.klip = sw.dy > VurusTablo.SLICE_DY ? (sol ? "bh1_slice" : "fh_slice") : (sol ? "bh2_drive" : "fh_topspin");
                savurOlay = true;   // olay bir sonraki Tik'te (Update olay tamponunu kare başında sıfırlar)
            }
            return var;
        }

        void BenVur(SwipeInput sw, float uzak, bool bh)
        {
            Vurus tip = VurusTablo.Sec(sw, o.kip, sekme, b.z); float g = VurusTablo.Guc(sw, o.kip, tip);
            // Yön standardı (2026-12-15, yasin: "yönlendirme ... çok zor, bir standart getirmeliyiz"): kaydırma açısı 5 sabit
            // şeritten birini seçer (VurusTablo.Serit); eskiden açı sürekliydi ve 5° titreme topu ~0,3 m kaydırıyordu.
            // Dokunma: karşı tarafa iç şerit (güvenli çapraz; eskiden .35).
            float tx = SeritX(BenNisan(sw)); TarzVur(tip, bh, BenNisan(sw));   // 2026-12-22 tarz kaydı (Core/Tarz.cs)
            float zaman = gelenTaraf == 0 && gelen.gecerli ? tamponT - gelen.t : float.NaN;
            benHedefX = tx; benHedefY = HedefY(0, tip, g); benHedefNo++;   // görünüm: korttaki hedef işareti (sapma öncesi nişan)
            tamponT = -9f; Vur(0, tip, tx, Kalite(0, uzak), bh, zaman, g, VurusTablo.Falsolu(tip) && !sw.tap ? VurusTablo.Falso(sw.egri) : 0f);
        }

        // ---------- yön ve hedef (vuruşta ve önizlemede aynı hesap) ----------
        float BenNisan(SwipeInput sw) { return sw.tap ? (me.x < Court.MID ? VurusTablo.SERIT_IC : -VurusTablo.SERIT_IC) : VurusTablo.Serit(sw); }
        public static float SeritX(float nisan) { return Clamp(Court.MID + nisan * (Court.MID - .5f), .35f, Court.CW - .35f); }
        // Türün derinliği (fileden uzaklık) ve güç payı: Vur ile aynı formül.
        public static float HedefY(int taraf, Vurus tip, float guc)
        {
            VurusParam T = VurusTablo.P[(int)tip]; float yon = taraf == 0 ? -1f : 1f;
            return Court.NET + yon * Math.Min(Math.Max(T.derin, VurusTablo.DERIN_MAX), T.derin + VurusTablo.GUC_DERIN * guc) * (Court.NET - .6f);
        }
        // Son vuruşumun nişanı (sapma öncesi); benHedefNo her vuruşta artar (görünüm yeni vuruşu bununla anlar).
        public float benHedefX, benHedefY; public int benHedefNo;

        // Canlı önizleme (2026-12-15, vuruş standardı): parmak ekrandayken "bu kaydırma şimdi bırakılsa hangi vuruş, nereye".
        // Tür bağlamı topun planlı temasından (gelen: sekmeden mi, hangi yükseklikte), yani vuruşta Sec'in göreceği değerlerle.
        // Top bana gelmiyorsa false (görünüm yalnız izi çizer).
        public bool Onizle(SwipeInput sw, out Vurus tip, out float x, out float y) { float g; return Onizle(sw, out tip, out x, out y, out g); }
        public bool Onizle(SwipeInput sw, out Vurus tip, out float x, out float y, out float guc)
        {
            tip = Vurus.Guvenli; x = y = guc = 0f;
            if (faz != Faz.Ralli || sonVuran != 1 || gelenTaraf != 0 || !gelen.gecerli) return false;
            tip = VurusTablo.Sec(sw, o.kip, gelen.vole ? 0 : 1, gelen.z); guc = VurusTablo.Guc(sw, o.kip, tip);
            x = SeritX(BenNisan(sw)); y = HedefY(0, tip, guc); return true;
        }

        // Vuruş kalitesi 0..1: temas noktasına uzaklık, yükseklik ve koşarken vurma. Hata ve hız buna bağlanır.
        // Neden etiketi (2026-12-13, tarama tur-1 vuruş bulgu 6: "neden kötü gitti" ekranda yoktu): kalitenin en büyük ceza terimi.
        // Sabit dizgeler (ayırma yok); görünüm (His) q < NEDEN_Q ise vuruş adının altında yazar. Erken/Geç önceliklidir.
        public const string NEDEN_UZAN = "Uzandın", NEDEN_ALCAK = "Alçak top", NEDEN_YUKSEK = "Yüksek top", NEDEN_KOSU = "Koşarken", NEDEN_BASKI = "Zorlandın";
        public const float NEDEN_Q = .5f;   // .6 botta vuruşların yarısını etiketliyordu (gürültü); .5 yalnız belirgin zayıfları
        string kaliteNeden;
        static int NedenNo(string n) { return n == NEDEN_UZAN ? Z_KOSE : n == NEDEN_ALCAK ? Z_ALCAK : n == NEDEN_YUKSEK ? Z_YUKSEK : Z_BASKI; }
        // Planlı temasın beklenen kalitesi (görünüm: oyuncu uzanarak mı karşılayacak, hazırlık ona göre; vuruşun kendi hesabı Kalite'dir).
        public float TahminKalite(int taraf)
        {
            Athlete a = A(taraf); if (gelenTaraf != taraf || !gelen.gecerli) return 1f;
            float yol = Hyp(gelen.sx - a.x, gelen.sy - a.y), sure = Math.Max(0f, gelen.t - t - Math.Max(0f, a.tepkiT)), v = KosuHiz(a), pay = sure - yol / v;   // pay: durmaya kalan süre
            float son = pay > 0f ? (float)Math.Exp(-pay / .12f) : 1f, eksik = pay > 0f ? 0f : -pay * v;   // Kos: son 0,12 sn'de fren
            float cU = Clamp(eksik / ERISIM, 0, 1) * .55f, cY = Clamp(Math.Abs(gelen.z - Z_IDEAL) / 2.2f, 0, .3f), cK = Clamp((v * son - 2.5f) / 6f, 0, .25f), cB = Clamp((gelen.baski - BASKI_ESIK) / BASKI_OLCEK, 0, .45f);
            return 1f - cU - cY - cK - cB + (taraf == 1 ? OKUMA_Q * Math.Min(okuma, OKUMA_MAX) : 0f);
        }
        // Oyuncunun topu karşılayacağı an nerede olacağı: planlı duruşa yetişemiyorsa yolda kalır (görünüm: gövde uzanmaya önceden yerleşir).
        public void TahminYer(int taraf, out float x, out float y)
        {
            Athlete a = A(taraf); x = a.x; y = a.y; if (gelenTaraf != taraf || !gelen.gecerli) return;
            float dx = gelen.sx - a.x, dy = gelen.sy - a.y, d = Hyp(dx, dy), k = d < 1e-3f ? 1f : Math.Min(1f, KosuHiz(a) * Math.Max(0f, gelen.t - t - Math.Max(0f, a.tepkiT)) / d); x += dx * k; y += dy * k;
        }
        float Kalite(int taraf, float uzak)
        {
            Athlete a = A(taraf);
            float cU = Clamp(uzak / ERISIM, 0, 1) * .55f, cY = Clamp(Math.Abs(b.z - Z_IDEAL) / 2.2f, 0, .3f), cK = Clamp((a.Surat - 2.5f) / 6f, 0, .25f), cB = 0f;
            // Baskı (2026-12-08): rakibi koşturmak hata getirir. Bot ölçümü: bu terim yokken iki taraf da her topa rahat yetişip
            // hatasız vuruyordu (sayı başına 25 vuruş); tenisin sayıları zorlanmış hatadan gelir.
            if (gelenTaraf == taraf && gelen.gecerli) cB = Clamp((gelen.baski - BASKI_ESIK) / BASKI_OLCEK, 0, .45f);
            if (taraf == 0) benBaski = cB / .45f; else rakipBaski = cB / .45f;
            float q = 1f - cU - cY - cK - cB;
            float m = Math.Max(Math.Max(cU, cY), Math.Max(cK, cB));
            kaliteNeden = m == cU ? NEDEN_UZAN : m == cB ? NEDEN_BASKI : m == cK ? NEDEN_KOSU : b.z < Z_IDEAL ? NEDEN_ALCAK : NEDEN_YUKSEK;
            return Clamp(q, .1f, 1f);
        }

        // guc: −1..+1, kaydırma hızının tür içindeki yeri (VurusTablo.Guc); rakipte 0.
        void Vur(int taraf, Vurus tip, float tx, float q, bool bh, float zaman = float.NaN, float guc = 0f, float falso = 0f)
        {
            Athlete a = A(taraf); VurusParam T = VurusTablo.P[(int)tip]; bool havada = sekme == 0;
            // Zamanlama (yalnız benim vuruşum; rakip planlı temas anında vurur): ödül ve nazik ceza, sabitler yukarıda.
            bool muk = false; float hizK = 1f, sapK = 1f;
            if (!float.IsNaN(zaman))
            {
                float az = Math.Abs(zaman);
                if (az <= MUKEMMEL_PENCERE[(int)o.kip] && q >= MUKEMMEL_Q_MIN) { muk = true; q = Math.Min(1f, q + MUKEMMEL_Q); hizK = MUKEMMEL_HIZ; sapK = MUKEMMEL_SAPMA; }
                else if (az > ZAMAN_KOTU) q = Math.Max(.1f, q - Math.Min(ZAMAN_CEZA_MAX, (az - ZAMAN_KOTU) * ZAMAN_CEZA));
            }
            else if (taraf == 1 && q > .92f) muk = true;   // rakibin kusursuz teması (görünüm: halka); ödül yok, q zaten yüksek
            float yon = taraf == 0 ? -1f : 1f, ty = HedefY(taraf, tip, guc);
            sapK *= 1f + VurusTablo.GUC_SAPMA * Math.Max(0f, guc); hizK *= VurusTablo.KavisHiz(tip, guc);   // hız kavisi: topspin/slice'ta hız ↔ dönüş (VurusTablo)
            bool super = taraf == 0 && GucHazir && (tip == Vurus.Sert || tip == Vurus.Smac);
            if (super) { hizK *= SUPER_HIZ; sapK *= SUPER_SAPMA; guc01 = 0f; superBen++; }
            else if (taraf == 0) guc01 = Math.Min(1f, guc01 + (muk ? GUC_MUKEMMEL : GUC_VURUS));
            if (taraf == 0)
            {   // yetenek: file vuruşları File'dan, yer vuruşları elin tarafına göre Forehand / Backhand'den
                if (tip == Vurus.Vole || tip == Vurus.Smac || havada) sapK /= Ilerleme.Carpan(Yet(Yetenek.File), Ilerleme.FILE_SAPMA);
                else { int k = Yet(bh ? Yetenek.Backhand : Yetenek.Forehand); sapK /= Ilerleme.Carpan(k, Ilerleme.VURUS_SAPMA); hizK *= Ilerleme.Carpan(k, Ilerleme.VURUS_HIZ); }
            }
            float gelenHiz = b.Speed, dvz;
            // Uzun rallide yorulma (2026-12-20: ralli 10'u geçince iki tarafın sapması vuruş başına +%10; 2026-12-24'ten beri nefesten,
            // Core/Nefes.cs). İki tarafa birden: yalnız rakip yorulunca bot kazanma oranı %66'dan %71'e çıkıyordu. Antrenmanda yok.
            float yk = YorgunCarpan(a.nefes); NefesVur(taraf, tip);
            if (taraf == 0)
            {   // Tutarlı vuruş (aşağıda "TUTARLI VURUŞ"): zar yok; sapma yalnız koşullardan çıkar.
                float risk = T.sapma * sapK * KIP_SAPMA[(int)o.kip] * yk, dx, dy;
                VurusSapma(a, tip, q, bh, zaman, gelenHiz, b.z, out dx, out dy, out dvz);
                tx += dx * risk; ty += yon * dy * risk; dvz *= risk;
            }
            else
            {
                float sig = (SAPMA_TABAN + (1f - q) * SAPMA_KALITE) * T.sapma * sapK * stil.hata * RAKIP_SAPMA * yk;
                tx += Gauss() * sig; ty += Gauss() * sig * .5f;
                dvz = Gauss() * (YUKSELIS_TABAN + (1f - q) * YUKSELIS_KALITE) * T.sapma * sapK * stil.hata * RAKIP_SAPMA * yk;
            }
            float vx, vy, vz; AimInfo info; float v = T.v * (.82f + .18f * q) * hizK;
            if (T.aci > 0) Court.AimAci(b.x, b.y, b.z, tx, ty, T.aci, T.top, 0, T.pay, out vx, out vy, out vz, out info);
            else Court.Aim(b.x, b.y, b.z, tx, ty, v, VurusTablo.KavisTop(tip, guc) * (.7f + .3f * q), FalsoYan(taraf, falso), VurusTablo.KavisPay(tip, guc) * (.5f + .5f * q), out vx, out vy, out vz, out info);
            // Yükseliş hatası (2026-12-08): nişan fileyi hep geçirir (Court.Aim), fileye takmak ve uzun atmak kötü vuruşun
            // sonucudur. Raket yüzü açısındaki küçük sapma dikey hıza eklenir; aynı sapma hem file hem uzun hatayı üretir.
            vz += dvz;
            b.vx = vx; b.vy = vy; b.vz = vz; b.wx = info.wx; b.wy = info.wy; b.wz = info.wz;
            sonVuran = taraf; sonVurus = tip; servis = false; sekme = 0; ralli++; vurusT = t; a.bh = bh; a.prepT = float.NaN; if (!(a.savur && a.klipT < SAVUR_PENCERE[(int)o.kip])) a.klipT = 0; a.savur = false;   // süren boş savurma topu karşıladıysa klip baştan başlamaz (çift savurma olmasın)
            // Klip türü izler (2026-12-10, yasin: backhand slice ile iki el drive ayırt edilsin): slice/drop tek el kesme,
            // öteki yer vuruşları iki el drive; sekmeden drop/lob (drop vole, lob vole) vole klibi. Adlar atlet_clips.json'daki
            // set (docs/hareket_sartnamesi.md); yeni ad eklenmez.
            a.klip = tip == Vurus.Smac ? "overhead" : tip == Vurus.Vole || (havada && (tip == Vurus.Kisa || tip == Vurus.Lob)) ? (bh ? "bh_volley" : "fh_volley") : tip == Vurus.Slice || tip == Vurus.Kisa ? (bh ? "bh1_slice" : "fh_slice") : q < .45f ? (bh ? "bh_stretch" : "fh_stretch") : bh ? "bh2_drive" : (tip == Vurus.Topspin || tip == Vurus.Lob ? "fh_topspin" : "fh_open");
            IstatVurus(taraf, tip, bh, havada, muk, zaman, q);   // maç sonu istatistiği (Core/MacIstat.cs)
            if (taraf == 1) { rakipNeden = q < NEDEN_Q ? NedenNo(kaliteNeden) : -1; rakipBh = bh; if (bh) rakipBhVurus++; else rakipFhVurus++; }
            bool cikti = FileKarar(taraf, tip, q);
            Toparlan(taraf, tx);
            var g = new GameEvent { tip = Ev.Vurus, taraf = taraf, x = b.x, y = b.y, z = b.z, guc = Clamp(info.v / 42f, 0f, 1f), vurus = tip, hiz = info.v, donus = b.TopRpm, aci = info.elev * 57.29578f, vx = b.vx, vy = b.vy, kavis = VurusTablo.Kavisli(tip) ? guc : 0f, falso = falso, zamanlama = zaman, mukemmel = muk, super = super, zemin = zemin, neden = taraf == 0 && !muk && q < NEDEN_Q ? kaliteNeden : null, cizgi = float.NaN, kalite = q };
            Emit(g); sonVurusEv = g;
            if (super) { g.tip = Ev.Super; Emit(g); g.tip = Ev.Vurus; }
            if (cikti) { g.tip = Ev.FileCikis; Emit(g); g.tip = Ev.Vurus; }
            if (muk) { g.tip = Ev.Mukemmel; g.guc = q; Emit(g); if (taraf == 0) mukemmelBen++; }
            // Donma ve ek ağır çekim (sabitler yukarıda).
            // 2026-12-28: donma temasın sınıfından (Core/VurusHis.cs) ve raket topa girince başlar (DonmaSirala). Mükemmel ve smaçtan sonraki ek
            // ağır çekim (MUKEMMEL_YAVAS) kalktı: en iyi vuruşta top raketten en yavaş çıkıyordu. Şimdi donma biter, saat PATLA_OUT'ta açılır.
            float dn = taraf == 0 ? VurusHis.Donma(VurusHis.Sinif(g), T.donma) : tip == Vurus.Smac ? RAKIP_SMAC_DONMA : 0f;
            if (taraf == 0 && muk) dn = Math.Max(dn, tip == Vurus.Smac ? SMAC_MUKEMMEL_DONMA : MUKEMMEL_DONMA);
            if (super) dn = Math.Max(dn, SUPER_DONMA);
            patla = taraf == 0;
            if (taraf == 0) DonmaSirala(dn); else if (!hitStopKapali && !o.online) donma = Math.Min(DONMA_MAX, Math.Max(donma, dn));
            if (taraf == 0 && Antrenman) AntVurdu(tip, muk);
            if (o.canli && taraf == 0) CanliVurdum(g, bh, havada, q);
            GelenHesapla(1 - taraf);
        }

        // File oyunu (2026-12-12, yasin: "vuruşları, saha içi karakterin hareketi, fileye vuruşlar, topun fiziği sürekli
        // gelişmeli"). Ölçüm: toparlanma hep arka çizgiye döndüğü için 6.900 vuruşta 156 vole, 8 smaç vardı; kısa top gelince
        // oyuncu vurup geri kaçıyordu. Kural tenisteki gibi: servis çizgisinin içinden (FILE_GIRIS) baskılı bir vuruş yapan
        // fileye çıkar (approach), file önünde (FILE_Y; split step mesafesi ~2-3 m) bekler; lob, drop ya da güvenli vuruş
        // (dokunma) yapan, kötü temas eden (q < FILE_Q) çıkmaz: oyuncu için kaydırmak = hücum et ve çık, dokunmak = geride kal.
        // İlk deneme (eşik servis çizgisi) hiç tetiklenmedi: 51.000 temasın 278'i servis çizgisinin içindeydi ve hepsi
        // uzanarak kurtarılan toplardı; eşik arka çizginin 1,5 m içi (FILE_GIRIS) olunca maç başına ~3 çıkış oluyor.
        // Fileden çıkış: arka çizgiye yakın (FILE_CIKIS) vurmak zorunda kaldıysa (lobla geri itildi). Ölçüm (36 maç): vole
        // 156 → 228, smaç 8 → 19; filede biten sayıların %58'i fileye çıkanın. Rakip her fırsatta çıkmaz: olasılığı hücum eğilimidir (Duvar nadiren, Topçu sık). Pro kipte de
        // (2026-12-19) koşu otomatik, kural aynı.
        public const float FILE_GIRIS = Court.NET - 1.5f, FILE_CIKIS = Court.NET - .6f, FILE_Y = 2.7f, FILE_Q = .6f, FILE_YAN = .32f, FILE_YAN_MAX = 2.2f;
        public const float VOLE_Z_MIN = .35f, VOLE_ONCELIK = .6f, VOLE_Z_AGIRLIK = .35f, VOLE_ERKEN = .4f, DONUS_PAY = .8f;   // filedeki oyuncu alçak voleyi de alır ve topu sektirmeden karşılamayı yeğler
        public const float FILE_RAKIP_TABAN = .15f, FILE_RAKIP_HUCUM = .7f;
        public int[] fileCikis = new int[2];      // ölçüm (BotMac): fileye çıkış sayısı
        public int[] fileBitti = new int[2], fileKazandi = new int[2];   // ölçüm: taraf filedeyken biten ve kazandığı sayılar
        bool FileKarar(int taraf, Vurus tip, float q)
        {
            Athlete a = A(taraf); float d = Math.Abs(b.y - Court.NET);
            if (a.file) { if (d > FILE_CIKIS) a.file = false; return false; }
            bool ft = taraf == 1 && FileTaktik;   // File taktiği: arka çizgiden de yaklaşır, daha sık çıkar (RakipTaktik.cs)
            if (d > FILE_GIRIS + (ft ? TAKTIK_FILE_DERIN : 0f) || q < FILE_Q - (ft ? TAKTIK_FILE_Q : 0f) || tip == Vurus.Lob || tip == Vurus.Kisa || tip == Vurus.Guvenli) return false;
            if (taraf == 1 && Rnd() > FILE_RAKIP_TABAN + stil.hucum * FILE_RAKIP_HUCUM + (ft ? TAKTIK_FILE_EK * TaktikGuc : 0f)) return false;
            a.file = true; fileCikis[taraf]++; if (taraf == 1) taktikFile[(int)RakipTaktik]++; return true;
        }

        // Vuruştan sonra toparlanma: rakibin açılarının açıortayı (çapraz vurduysan ortaya tam dönmezsin).
        public const float TOPARLAN_GECIKME = .18f;   // sn; gerçek teniste bitiriş + toparlanma adımı ~0,2-0,3 sn
        void Toparlan(int taraf, float tx)
        {
            Athlete a = A(taraf);   // Pro da toparlanır (2026-12-19: Pro'da koşu otomatik, geç başlar; elle koşu yok)
            // Gecikme (2026-12-10, yasin: "hareketler zeminde kayıyor"): temas anında koşu başlarsa vuruşun bitiriş adımı
            // görünmez, gövde vuruş pozunda kayar. Oyuncu TOPARLAN_GECIKME kadar yerinde fren yapar, hedef sonra verilir (Kos).
            a.thx = Court.MID - (tx - Court.MID) * .28f; a.thy = taraf == 0 ? Court.L + .8f : -.8f;
            // File oyunu: file önünde beklenir ve topun gittiği yana kayılır (çizgi boyu geçişi kapatmak için; arka çizgide tersine
            // ortaya dönülür). Hedef x kendi konumundan en çok FILE_YAN_MAX uzaklaşır: fileye çıkış çapraz koşuya dönmesin.
            if (a.file) { a.thx = Clamp(Court.MID + (tx - Court.MID) * FILE_YAN, a.x - FILE_YAN_MAX, a.x + FILE_YAN_MAX); a.thy = Court.NET + (taraf == 0 ? FILE_Y : -FILE_Y); }
            a.toparT = (TOPARLAN_GECIKME + (taraf == 1 ? rakipBaski * TOPAR_BASKI_R : benBaski * TOPAR_BASKI_B)) * (1f + YORGUN_TOPAR * YorgunPay(a.nefes)); a.hx = a.x; a.hy = a.y;
        }

        // TUTARLI VURUŞ (2026-12-12, yasin: "vuruş ... topun geliş açısı, oyuncunun konumu, topun yüksekliği ve swipe'a göre
        // farklı kombinasyonlarla gitsin ama tutarlı olsun; aynı koşul gerçekleştiğinde aynı şekilde vurabileceğimi bilmeliyim").
        // Eskiden oyuncunun her vuruşuna zar atılıyordu (hedefe Gauss: kusursuz temasta bile yanal σ 0,7 m, zorlanmışta
        // 1,3 m; dikey hıza ayrıca σ 0,4-1 m/s): aynı kaydırma aynı topta başka yere gidiyordu. Artık oyuncunun vuruşunda
        // rastgelelik yok; top nişandan yalnız aşağıdaki, her biri tenisteki karşılığı olan ve ekranda görülen nedenlerle sapar:
        //  • Zamanlama: geç kalan raket yüzü dışa açıktır, top vuruş elinin tarafına (forehand'de sağa, backhand'de sola) kaçar
        //    ve uzar; erken vuruş topu çapraza çeker ve kısaltır. Mükemmel penceresinin içinde sapma yok. Gelen top ne kadar
        //    hızlıysa aynı gecikme o kadar çok saptırır (GELEN_HIZ_REF'e göre).
        //  • Koşarken vurmak: gövdenin yanal hızı topa biner (koştuğun yöne kaçar).
        //  • Uzanarak / kötü yükseklikte vurmak (kalite q): top kısalır (hız zaten q ile düşer) ve raket yüzü açılır (yükselir).
        //  • Alçak toptan düz vuruş (Sert, Smaç): file payı erir (bel altından düz vuran fileye takar); topspin ve slice
        //    kavisle kurtarır. Yüksek toptan sorun yok.
        // Çarpanlar: türün riski (VurusTablo sapma), kip (Yardımlı .7) ve yetenek; rakip eski zar modelinde kalır (onun hata
        // oranı kişiliğidir). Birimler: dx, dy metre (dy > 0 = daha derine), dvz m/s.
        public const float ZAMAN_YAN = 16f, ZAMAN_DERIN = 19f, GELEN_HIZ_REF = 20f, KOSU_YAN = .18f, UZAN_KISA = 2.5f, UZAN_YUKSEL = 2.8f, ALCAK_DUZ = 2.4f, KISA_TOP = Court.SERVIS + .8f, KISA_HUCUM = .3f, KISA_HUCUM_STIL = .9f, RAKIP_SAPMA = .92f, ZAMAN_OLU = .7f;
        void VurusSapma(Athlete a, Vurus tip, float q, bool bh, float zaman, float gelenHiz, float z, out float dx, out float dy, out float dvz)
        {
            float zo = 0f;
            if (!float.IsNaN(zaman)) { float pen = MUKEMMEL_PENCERE[(int)o.kip] * ZAMAN_OLU, az = Math.Abs(zaman); if (az > pen) zo = (zaman > 0 ? 1f : -1f) * (az - pen); }
            zo *= Clamp(gelenHiz / GELEN_HIZ_REF, .7f, 1.4f);
            dx = (bh ? -1f : 1f) * Sag(0) * zo * ZAMAN_YAN + a.vx * KOSU_YAN;
            dy = zo * ZAMAN_DERIN - (1f - q) * UZAN_KISA;
            dvz = (1f - q) * UZAN_YUKSEL;
            if (tip == Vurus.Sert || tip == Vurus.Smac) dvz -= Math.Max(0f, Z_IDEAL - z) * ALCAK_DUZ;
        }

        // Deneme topu (BotMac tutarlılık ölçümü, ileride öğretici): rakip vurmuş gibi hazır bir top verir.
        public void Besle(float x, float y, float z, float vx, float vy, float vz, float topRpm, float benX, float benY)
        {
            me.x = me.hx = benX; me.y = me.hy = benY; me.vx = me.vy = 0; me.toparT = 0; me.manualT = 0; me.file = false;
            b.x = x; b.y = y; b.z = z; b.vx = vx; b.vy = vy; b.vz = vz; b.SpinVer(topRpm, 0f);
            faz = Faz.Ralli; topCanli = true; servis = false; sekme = 0; sonVuran = 1; sonVurus = Vurus.Topspin; vurusT = t; tamponT = -9f; letAday = false;
            GelenHesapla(0);
        }

        // Rakibin vuruş seçimi: yükseklik ve konuma göre tür, benden uzağa hedef; hata stil.hata ve kaliteyle büyür.
        public const float KOSE_TABAN = .45f, KOSE_HUCUM = .4f;   // rakibin topu açık köşeye oynama payı: taban + hücum + Style.kose
        void RakipVur(float uzak, bool bh)
        {
            float q = Math.Min(1f, Kalite(1, uzak) + OKUMA_Q * Math.Min(okuma, OKUMA_MAX)); Vurus tip; float r = Rnd();
            if (sekme == 0) tip = b.z > VurusTablo.SMAC_Z ? Vurus.Smac : Vurus.Vole;
            else if (b.z > VurusTablo.SMAC_Z_SEKME && q > .5f) tip = Vurus.Smac;   // yüksek sekmeye smaç (2026-12-10)
            else if (q < .45f) tip = r < .5f ? Vurus.Slice : Vurus.Guvenli;
            else if (Math.Abs(me.y - Court.NET) < 4.5f && r < .45f) tip = Vurus.Lob;
            else if (stil.tarz == null && me.y > Court.L + 1.5f && r < .05f + stil.hucum * .1f + stil.kisa) tip = Vurus.Kisa;
            // Kısa taktiği (RakipTaktik.cs): oyuncu arka çizgide beklerken iyi temasla drop; öne gelirse yukarıdaki lob kuralı işler.
            else if (KisaTaktik && me.y > Court.L + TAKTIK_KISA_Y && q >= TAKTIK_KISA_Q && r < .05f + stil.hucum * .1f + stil.kisa + TAKTIK_KISA_EK * TaktikGuc) tip = Vurus.Kisa;
            // Kısa top cezası (2026-12-12): tutarlı vuruşta oyuncunun hatası çoğunlukla kısa kalan toptur (uzanma, kötü
            // zamanlama). Benim topum servis çizgisinin önüne (KISA_TOP) sekerse ve rakip iyi temas ederse hücum eder; yoksa kısa
            // top bedava kalır, ralli uzar (ölçüm: kuralsız sayı başına 8,2 vuruş).
            else if (Math.Abs(gelen.iy - Court.NET) < KISA_TOP && q > .55f && r < KISA_HUCUM + stil.hucum * KISA_HUCUM_STIL) tip = Vurus.Sert;
            else if (stil.tarz != null) tip = TarzVurus(q);   // arkadaş maçı (2026-12-22, Core/Tarz.cs): vuruşu arkadaşın alışkanlığı seçer
            else if (stil.kesme > 0f && Rnd() < stil.kesme) tip = Vurus.Slice;   // yalnız kesme eğilimli rakipte ek zar (öbürlerinde rasgele dizi değişmez)
            else if (r < stil.hucum * .5f && q > .6f) tip = Vurus.Sert;
            else tip = r < .6f + stil.hucum * .3f ? Vurus.Topspin : Vurus.Guvenli;
            // File taktiği: dipteki güvenli top yaklaşma vuruşuna döner (alçak slice ya da derin topspin), ardından fileye çıkar (FileKarar).
            if (FileTaktik && !op.file && sekme > 0 && tip == Vurus.Guvenli && q >= TAKTIK_YAKLAS_Q) tip = stil.kesme > 0f && Rnd() < .5f ? Vurus.Slice : Vurus.Topspin;   // kesmesiz rakip topspinle yaklaşır
            taktikVurus[(int)RakipTaktik]++; if (tip == Vurus.Kisa) taktikKisa[(int)RakipTaktik]++;
            float kenar = 1.1f + stil.hata * .5f, tx = stil.tarz != null ? TarzHedef(bh) : Rnd() < KOSE_TABAN + stil.hucum * KOSE_HUCUM + stil.kose ? (me.x < Court.MID ? Court.CW - kenar : kenar) : Court.MID + (Rnd() - .5f) * 4f;
            Vur(1, tip, tx, q, bh);
        }

        // ---------- hareket ----------
        public void RunTo(float x, float y, float manualFor) { if (Kaydi != null && faz != Faz.Bitti) Kaydi.Ekle(new KayitAdim { op = KayitOp.Kos, x = x, y = y, sure = manualFor }); me.hx = x; me.hy = y; me.manualT = manualFor; }

        void Kos(Athlete a, int taraf, float dt)
        {
            if (a.tepkiT > 0) a.tepkiT -= dt; if (a.manualT > 0) a.manualT -= dt; if (a.split > 0) a.split -= dt * 3f; a.klipT += dt; if (a.savur && a.klipT > .55f) a.savur = false;
            const bool oto = true;   // 2026-12-19 (yasin: "Koşu otomatik, geç başlar"): Pro da otomatik koşar; RunTo (manualT) hâlâ önceliklidir
            if (a.toparT > 0) { a.toparT -= dt; if (a.toparT <= 0 && a.manualT <= 0) { a.hx = a.thx; a.hy = a.thy; } }
            if (faz == Faz.Ralli && gelenTaraf == taraf && gelen.gecerli && oto && a.manualT <= 0 && a.tepkiT <= 0) { a.hx = gelen.sx; a.hy = gelen.sy; }
            a.prepT = faz == Faz.Ralli && gelenTaraf == taraf && gelen.gecerli && sonVuran != taraf ? gelen.t - t : float.NaN;
            float dx = a.hx - a.x, dy = a.hy - a.y, d = Hyp(dx, dy), hiz = KosuHiz(a) * ((taraf == 0 || o.canli) && a.manualT <= 0 ? KIP_KOSU[(int)o.kip] : 1f);
            if (faz == Faz.Ara || faz == Faz.Servis) hiz = Math.Min(hiz, YURU_HIZ);   // sayı arası: yürüyüş, koşu değil
            // Hedef hız mesafeyle yumuşar (son 0,12 sn'de fren), ivme sınırlı: ışınlanma ve titreme olmaz.
            float ist = a.tepkiT > 0 && faz == Faz.Ralli && gelenTaraf == taraf ? 0f : Math.Min(hiz, d / .12f), ivme = IVME * dt;
            float ivx = d > 1e-4f ? dx / d * ist : 0f, ivy = d > 1e-4f ? dy / d * ist : 0f, ex = ivx - a.vx, ey = ivy - a.vy, e = Hyp(ex, ey);
            if (e > ivme) { ex *= ivme / e; ey *= ivme / e; }
            a.vx += ex; a.vy += ey; a.x += a.vx * dt; a.y += a.vy * dt; NefesTik(a, dt);
            a.x = Clamp(a.x, -3.5f, Court.CW + 3.5f);
            a.y = taraf == 0 ? Clamp(a.y, Court.NET + .6f, Court.L + 5f) : Clamp(a.y, -5f, Court.NET - .6f);
        }

        // ---------- sayı ----------
        Kritik KritikIcin(int t, int sv)
        {
            int bit = 1 << t;
            if ((skor.MacNoktaMaske & bit) != 0) return Kritik.Mac;
            if ((skor.SetNoktaMaske & bit) != 0) return Kritik.Set;
            if (!skor.TieBreakMi && t != sv && (skor.OyunNoktaMaske & bit) != 0) return Kritik.Break;
            return Kritik.Yok;
        }
        void Sayi(int kim, string neden, Ev ek)
        {
            if (Antrenman) { AntSayi(kim, neden, ek); return; }
            if (faz != Faz.Ralli) return;
            for (int i = 0; i < 2; i++) if (A(i).file) { fileBitti[i]++; if (kim == i) fileKazandi[i]++; }
            sonNeden = neden; kazanan[kim]++; sayiAdet++; ralliToplam += ralli; if (ralli > enUzunRalli) enUzunRalli = ralli;
            if (ralli >= UZUN_RALLI) uzunRalliKazanilan[kim]++;
            if (!servis && kim == sonVuran && sonVurus == Vurus.Smac) smacSayi[kim]++;
            if (ek != Ev.Sayi) Emit(ek, kim, b.x, b.y, b.z);
            // Önemli sayı: sayıdan önceki skordan (Skor maskeleri), taraf başına: maç > set > break; break yalnız karşılayanın oyun sayısı
            // (altın puanda iki tarafın da oyun sayısı var: karşılayan için yine break sayısıdır; tie-break'te break yok). Sayıyı alanın
            // bir önemli sayısı varsa alınmıştır; yoksa rakibinki (varsa) kurtarılmıştır. Hud.BaskiKod ile aynı okuma.
            int sv = skor.ServisciTaraf; Kritik kK = KritikIcin(kim, sv), kD = KritikIcin(1 - kim, sv);
            Kritik kt = kK != Kritik.Yok ? kK : kD; bool alindi = kK != Kritik.Yok;
            SonKritik = kt; SonKritikAlindi = alindi;
            if (kt != Kritik.Yok) Emit(new GameEvent { tip = Ev.Kritik, taraf = kim, x = b.x, y = b.y, z = b.z, guc = (float)kt, mukemmel = alindi, zemin = zemin, zamanlama = float.NaN, cizgi = float.NaN });
            if (alindi && !o.online) agirT = AGIR_SURE;
            bool tbOnce = skor.TieBreakMi;
            Olay ol = skor.SayiVer(kim); TaktikSayi(kim, ol);
            if ((ol & Olay.Oyun) != 0 && !tbOnce && skor.OlayTaraf != sv) servisKirdi[skor.OlayTaraf]++;   // rakip taktiği oyun sonunda değişir (RakipTaktik.cs)
            Emit(Ev.Sayi, kim, b.x, b.y, b.z);
            if ((ol & Olay.Oyun) != 0) Emit(Ev.Oyun, skor.OlayTaraf, 0, 0, 0);
            if ((ol & Olay.Set) != 0) Emit(Ev.Set, skor.OlayTaraf, 0, 0, 0);
            if ((ol & Olay.Mac) != 0) Emit(Ev.MacSonu, skor.OlayTaraf, 0, 0, 0);
            NefesDinlen((ol & Olay.TarafDegis) != 0 && (ol & Olay.Oyun) != 0);
            degisim = o.degisimArasi && (ol & Olay.TarafDegis) != 0 && (ol & Olay.Oyun) != 0 && !skor.MacBitti;
            if (degisim) { DegisimSayisi++; KocSec(); }
            servisHata = 0; faz = Faz.Ara; araT = skor.MacBitti ? MacSonuSure : SEVINC_SURE + (degisim ? DEGISIM_SURE : 0f); gelenTaraf = -1; me.prepT = op.prepT = float.NaN;
            Dur(me); Dur(op);   // sayı bitti: oyuncu olduğu yerde yavaşlayıp durur (koşu hedefi ralliden kalmasın)
        }

        // Yalnız ekran turu (Game/MacSonuTuru.cs): skoru kim'in maç sayısına getirir, süren sayıyı kim'e yazar.
        public void TurMacSayisi(int kim)
        { for (int i = 0; i < 400 && !skor.MacBitti && (skor.MacNoktaMaske & (1 << kim)) == 0; i++) skor.SayiVer(kim); if (!skor.MacBitti) ServisKur(); }
        public void TurSayi(int kim) { turSayi = kim; }   // sonraki Tik'te işlenir: olaylar Update içinde doğar, görünüm onları görür
        int turSayi = -1;

        // Toparlanma süresi (toparT) sürer: vuruşla aynı karede biten sayıda bitiriş adımı yine yerinde kalır; toparlanma hedefi de
        // durduğu yer olur (sayı arasında ortaya yürümez).
        static void Dur(Athlete a) { if (a.toparT <= 0f) { a.hx = a.x + a.vx * .12f; a.hy = a.y + a.vy * .12f; } a.thx = a.hx; a.thy = a.hy; a.manualT = 0; }

        void ServisHatasi(string neden)
        {
            if (Antrenman) { AntServisHatasi(neden); return; }
            int sv = sonVuran; servisHata++; Emit(Ev.Hata, sv, b.x, b.y, b.z);
            if (servisHata >= 2) { ciftHata[sv]++; Sayi(1 - sv, "Çift hata", Ev.CiftHata); return; }
            sonNeden = neden; faz = Faz.Ara; araT = HATA_SURE; gelenTaraf = -1; cepAra = true;   // ikinci top cepten (servis rutini)
        }

        void TopOlayi(BallEv e)
        {
            int v = sonVuran;
            // File olayları (2026-12-17): hiz = file düzlemine geliş hızı, vy = boyuna bileşeni (görünüm cebin yönünü ve derinliğini
            // buradan alır), guc = 1 top bandın kablosundan geri döndü, 0 ağa gömüldü / bant sıyırması.
            if (e.Has(TopOlay.FileSiyirdi)) { int n0 = evN; Emit(Ev.Bant, v, e.fx, Court.NET, e.fz); FileAlan(n0, e); if (servis && sekme == 0) letAday = true; }
            // Sekmeden sonra fileye takılan top (2026-12-17): top karşılayanın yarısında geçerli sekmiş, ters dönüş ya da
            // yükselişle fileye geri gelmiş. Kural 24 (iki sekme) ve 25 (top fileye geri dönerse): top oyunda kalır, vuranın hatası
            // değil; karşılayanın yarısında ikinci kez sekerse sayı vuranındır. Önceden sayı karşılayana veriliyordu (yanlış).
            if (e.Has(TopOlay.FileyeTakildi) && sekme >= 1) { int n2 = evN; Emit(Ev.File, v, e.fx, Court.NET, e.fz, e.Has(TopOlay.BanttanDondu) ? 1f : 0f); FileAlan(n2, e); return; }
            if (e.Has(TopOlay.FileyeTakildi)) { int n1 = evN; Emit(Ev.File, v, e.fx, Court.NET, e.fz, e.Has(TopOlay.BanttanDondu) ? 1f : 0f); FileAlan(n1, e); KararVer(servis ? Karar.ServisFile : Karar.File); return; }
            if (!e.Has(TopOlay.Sekti)) return;
            sekme++;
            float cz = float.NaN;
            if (sekme == 1 && Taraf(e.sy) != v) cz = servis ? Court.KarePayi(e.sx, e.sy, v == 0, Sagdan) : Court.SahaPayi(e.sx, e.sy, v == 0);
            var g = new GameEvent { tip = Ev.Sekme, taraf = v, x = e.sx, y = e.sy, z = 0f, guc = e.vIn / 40f, vurus = sonVurus, hiz = e.vIn, aci = e.aciIn, donus = oncekiRpm, vx = b.vx, vy = b.vy, zemin = zemin, zamanlama = float.NaN, cizgi = cz };
            Emit(g); sonSekmeEv = g;
            if (AntSekme(e)) return;
            if (sekme == 1)
            {
                bool yanlis = e.disari || Taraf(e.sy) == v;
                if (servis)
                {
                    bool kare = !yanlis && Court.InServiceBox(e.sx, e.sy, v == 0, Sagdan);
                    if (!kare) { KararVer(e.disari ? Karar.ServisAut : Karar.ServisKare); return; }
                    if (letAday) { KararVer(Karar.Let); return; }   // Kural 22: tekrar, hak yanmaz
                    if (!CanliKarsida) ServisIceri(v);   // canlı: benim servisim içeri mi, karşılayan söyler
                }
                else if (yanlis) KararVer(e.disari ? Karar.Aut : Karar.KendiSaha);
            }
            else
            {   // ikinci sekme: sayı vuranın. Karşılayan hiç dokunamadıysa servis ace'tir.
                KararVer(servis ? Karar.Ace : Karar.Yetisemedi);
            }
        }

        void ServisIceri(int v) { if (servisHata == 0) { ilkServisIceri++; ilkIceri[v]++; } }

        // Topun sonu tek yerden (2026-12-23, canlı maç için TopOlayi'ndan ayrıldı; kurallar ve sıra aynı). v = topu vuran.
        // Canlı maçta kararı yalnız karşılayan telefon verir: benim topumda bu çağrı bir şey yapmaz, karar ağdan gelir (kararUzak).
        void KararVer(Karar k)
        {
            int v = sonVuran; if (o.canli && !CanliKarar(k)) return;
            switch (k)
            {
                case Karar.File: hataSayi[v]++; IstatHata(v, true); if (v == 1) RakipHata(); Sayi(1 - v, "File", Ev.Sayi); break;
                case Karar.KendiSaha: hataSayi[v]++; IstatHata(v, true); if (v == 1) RakipHata(); Sayi(1 - v, "File", Ev.Disari); break;
                case Karar.Aut: hataSayi[v]++; IstatHata(v, false); if (v == 1) RakipHata(); Sayi(1 - v, "Aut", Ev.Disari); break;
                case Karar.ServisFile: ServisHatasi("File"); break;
                case Karar.ServisAut: ServisHatasi("Aut"); break;
                case Karar.ServisKare: ServisHatasi("Kare dışı"); break;
                case Karar.Let: case Karar.Tekrar:
                    if (servis && servisHata == 0) ilkAtilan[v]--;
                    if (k == Karar.Let) Emit(Ev.Let, v, sonSekmeEv.x, sonSekmeEv.y, 0);
                    sonNeden = k == Karar.Let ? "Let" : TEKRAR_YAZI; faz = Faz.Ara; araT = HATA_SURE; gelenTaraf = -1; if (k == Karar.Tekrar) { me.prepT = op.prepT = float.NaN; Dur(me); Dur(op); } break;
                case Karar.Ace: ace[v]++; Sayi(v, "Ace", Ev.Ace); break;   // karşılayan hiç dokunamadı
                default: if (v == 0) zaaf[sonVurus == Vurus.Kisa ? Z_KISA : Z_KOSE]++; IstatKazanan(v); Sayi(v, "Yetişemedi", Ev.Yetisemedi); break;
            }
            if (o.canli) CanliKararBitti();
        }

        // ---------- döngü ----------
        public void Update(float dt)
        {
            if (Kaydi == null || faz == Faz.Bitti) { Guncelle(dt); return; }
            Kaydi.Kare(dt, hitStopKapali); Guncelle(dt); Kaydi.Izle(this);
        }
        void Guncelle(float dt)
        {
            evN = 0; if (faz == Faz.Bitti) return;
            float gd = Math.Min(dt, .05f);
            // Donma (hit-stop): maç saati, top ve oyuncular gerçek süreyle donar; ağır çekim rampası da bekler (BotMac: zamanK
            // tek karede sıçramaz kuralı donmada da tutar).
            if (o.online || hitStopKapali) donmaSira = 0f;
            if (o.online) { donma = 0f; agirT = 0f; }   // online: saat hep gerçek hız (MatchOptions.online)
            // Kendi vuruşumun tutuşunda saat donarken pencere ağır çekimi açılır: top bırakıldığı karede tam hızda (raket topa çabuk girince yarı hızla çıkıyordu).
            if (donma > 0f && patla && agirT <= 0f && sonVuran == 0) zamanK = Math.Min(1f, zamanK + (1f - PENCERE_TABAN[(int)o.kip]) / PATLA_OUT * dt);
            if (donma > 0f) { donma = Math.Max(0f, donma - gd); if (hitStopKapali) donma = 0f; dokundu = false; return; }
            if (agirT > 0f) agirT = Math.Max(0f, agirT - gd);
            // Ağır çekim: top bana geliyor ve temasa PENCERE_ON'dan az kaldıysa taban hıza iner (gerçek süreyle rampalanır).
            // Kendi vuruşumdan sonra (patla) saat PATLA_OUT'ta açılır: top raketten tam hızla fırlar.
            float kalan = BenKalan; bool pencere = (faz == Faz.Ralli && !float.IsNaN(kalan) && kalan < PENCERE_ON && kalan > -.15f && sonVuran == 1);
            if (sonVuran != 0) patla = false;
            float taban = PENCERE_TABAN[(int)o.kip], hedef = o.online ? 1f : agirT > 0f ? AGIR_TABAN : pencere ? taban : 1f;
            // Önemli sayı ağır çekimi (ya da ondan çıkış: zamanK pencere tabanının altında) kendi rampasıyla; öteki pencere rampası.
            float hizK = agirT > 0f || zamanK < taban - 1e-4f ? (1f - AGIR_TABAN) / (hedef < zamanK ? AGIR_IN : AGIR_OUT) * dt
                       : (1f - taban) / (hedef < zamanK ? PENCERE_IN : patla ? PATLA_OUT : PENCERE_OUT) * dt;
            zamanK = hedef < zamanK ? Math.Max(hedef, zamanK - hizK) : Math.Min(hedef, zamanK + hizK);
            birikim += gd * zamanK;
            while (birikim >= Ball.DT && faz != Faz.Bitti)
            {
                birikim -= Ball.DT; pbx = b.x; pby = b.y; pbz = b.z; me.px = me.x; me.py = me.y; op.px = op.x; op.py = op.y;
                Tik(Ball.DT); if (o.canli) CanliTikSonu();
            }
            if (o.canli) CanliGorunum(birikim / Ball.DT); else Gorunum(birikim / Ball.DT);
            dokundu = false;
            if (donmaSira > 0f && (donmaBekle -= gd) <= 1e-4f) { donma = Math.Max(donma, donmaSira); donmaSira = 0f; }   // raket topa girdi: tutuş başlar
        }
        // Benim vuruşumun donması (2026-12-28): parmağın karesinde değil, raket topa girdiği karede başlar (VurusHis.GIRIS gerçek sn sonra;
        // SporcuView aynı sürede temas pozuna gelir). Hareketi Azalt ve online'da yok.
        void DonmaSirala(float sn) { donmaSira = hitStopKapali || o.online ? 0f : Math.Min(DONMA_MAX, sn); donmaBekle = GirisSure = VurusHis.GIRIS; }
        // Raketin bu vuruşta topa girme süresi (gerçek sn). Görünüm vuruş karesinde raketin gerçek yolundan yazar (uzaktaki raket geç, planlı servis hemen
        // değer); ses, titreşim, topun tutulması ve donma aynı süreyi okur. Yazılmazsa GIRIS. Donmanın yeri kareleri kaydırdığı için kayda girer (SayiKlibi).
        public float GirisSure { get; private set; } = VurusHis.GIRIS;
        internal bool girisKayittan;   // sayı tekrarı: süre kayıttan gelir, görünümünki sayılmaz (tekrar maçla kare kare aynı kalsın)
        public void GirisYaz(float sn, bool kayittan = false)
        {
            if (girisKayittan && !kayittan) return; sn = Clamp(sn, 0f, GIRIS_MAX); if (sn == GirisSure) return; if (Kaydi != null && faz != Faz.Bitti) Kaydi.Ekle(new KayitAdim { op = KayitOp.Giris, sure = sn });
            donmaBekle += sn - GirisSure; GirisSure = sn; if (donmaSira > 0f && donmaBekle <= 1e-4f) { donma = Math.Max(donma, donmaSira); donmaSira = 0f; }   // raket zaten topta: tutuş hemen
        }
        public const float GIRIS_MAX = .15f;

        // Ara değer: u = birikmiş kesir (0..1); çizim son iki Tik arasında, yani en çok bir Tik (4 ms) geriden gelir. İleriye
        // uzatma (b + d·u) seçilmedi: sekme karesinde top zeminin altına taşardı. Konum bir Tik'te 2 m'den fazla sıçradıysa (servis kurulumu: top
        // ele, oyuncu yerine alınır) ara değer alınmaz, yoksa top bir kare boyunca kortu boydan boya uçar görünürdü.
        void Gorunum(float u)
        {
            float dx = b.x - pbx, dy = b.y - pby, dz = b.z - pbz;
            if (dx * dx + dy * dy + dz * dz > 4f) { gbx = b.x; gby = b.y; gbz = b.z; }
            else { gbx = pbx + dx * u; gby = pby + dy * u; gbz = pbz + dz * u; }
            me.gx = me.px + (me.x - me.px) * u; me.gy = me.py + (me.y - me.py) * u;
            op.gx = op.px + (op.x - op.px) * u; op.gy = op.py + (op.y - op.py) * u;
        }

        void Tik(float dt)
        {
            t += dt; if (o.canli) CanliTik(dt); if (faz != Faz.Ara) { antAraGecen = -1f; antYurudu = false; } Kos(me, 0, dt); Kos(op, 1, dt);
            if (faz == Faz.Servis)
            {
                Athlete s = A(Servisci); b.x = s.x + Sag(Servisci) * .3f; b.y = s.y; b.z = 1f;
                if (atisOlay) { atisOlay = false; Emit(Ev.Atis, Servisci, b.x, b.y, ATIS_Z0); if (o.canli && Servisci == 0) cikis.Add(new CanliOlay { op = CanliOp.Atis }); }
                if (atisT >= 0f)
                {   // atış: top elden çıkar, yükselir ve düşer; gövdenin biraz önüne (fileye doğru) gider
                    atisT += dt; b.z = ATIS_Z0 + ATIS_V0 * atisT - 4.905f * atisT * atisT;
                    b.y = s.y + (Servisci == 0 ? -SERVIS_ON : SERVIS_ON) * Math.Min(1f, atisT / ATIS_IDEAL);
                }
                if (Servisci == 0)
                {
                    if (tamponT > -1f && ServisHazir)
                    {
                        if (atisT < 0f) { atisT = 0f; atisDokunma = false; atisOlay = true; }
                        if (atisT >= AtisVurAn) { BenServis(tampon); return; }
                    }
                    else if (atisT > ATIS_SON) { atisT = -1f; atisDokunma = false; sonNeden = ATIS_IPUCU; if (o.canli) cikis.Add(new CanliOlay { op = CanliOp.AtisIptal }); }   // top tutuldu: hak yanmaz
                }
                if (Servisci == 1 && o.canli) CanliAtisBekle(dt);   // arkadaşın servisi ağdan gelir
                else if (Servisci == 1 && ServisHazir) { servisT -= dt; if (atisT < 0f && servisT <= ATIS_IDEAL) { atisT = 0f; atisOlay = true; } if (servisT <= 0) { float gs = IkinciServis ? .3f : Clamp(stil.servis + (Rnd() - .5f) * .4f, .1f, 1f), rn = stil.tarz != null ? TarzServisNisan() : Rnd() * 1.8f - .9f; ServisAt(1, gs, rn, float.NaN, !IkinciServis && (stil.tarz != null ? Rnd() < TarzOzet.Pay(stil.tarz.servisSlice) : stil.kesme > 0f && Math.Abs(rn) > .6f && Rnd() < stil.kesme * RAKIP_SLICE)); } }
                return;
            }
            if (topCanli && (!o.canli || CanliTopAdim())) { oncekiRpm = b.TopRpm; var e = Court.Adim(b, zemin, dt); if (faz == Faz.Ralli && e.olay != TopOlay.Yok) TopOlayi(e); }
            if (faz == Faz.Ara)
            {
                if (Antrenman)
                {   // antrenman kendi hazır yerine yürür (makine topu oyuncunun hazır yerine göre atılır); maçta yürüyüş yok
                    if (antAraGecen < 0f) antAraGecen = 0f;
                    antAraGecen += dt; if (antAraGecen >= ANT_YURU && !antYurudu) { antYurudu = true; AntHazirYer(); }
                }
                araT -= dt; if (araT > 0) return;
                if (Antrenman) { AntSonraki(); return; }
                if (skor.MacBitti) { faz = Faz.Bitti; return; }
                ServisKur(); return;
            }
            if (turSayi >= 0) { int k = turSayi; turSayi = -1; Sayi(k, "Yetişemedi", Ev.Yetisemedi); }
            if (faz != Faz.Ralli) return;
            float u; bool bh;
            // Benim tamponlu kaydırmam
            if (savurOlay) { savurOlay = false; Emit(Ev.Savur, 0, me.x, me.y, 0); }
            if (tamponT > -1f) { if (t - tamponT > SAVUR_PENCERE[(int)o.kip]) tamponT = -9f; else if (ErisimBilgi(0, out u, out bh)) BenVur(tampon, u, bh); }
            // Rakip: planlanan temas anında (ya da top uzaklaşmaya başladıysa) vurur
            if (!o.canli && faz == Faz.Ralli && gelenTaraf == 1 && gelen.gecerli && t >= gelen.t - dt && ErisimBilgi(1, out u, out bh) && u <= RAKIP_ERISIM) RakipVur(u, bh);
            // Güvenlik: sekip duran / çok uzun süren top
            if (o.canli) { if (faz == Faz.Ralli && sonVuran == 1 && t - vurusT > 7f) KararVer(servis && sekme == 0 ? Karar.ServisAut : servis ? Karar.Ace : sekme >= 1 ? Karar.Yetisemedi : Karar.Aut); }
            else if (faz == Faz.Ralli && t - vurusT > 7f) { if (servis && sekme == 0) ServisHatasi("Aut"); else if (sekme >= 1 && !servis) Sayi(sonVuran, "Yetişemedi", Ev.Yetisemedi); else if (servis) { ace[sonVuran]++; Sayi(sonVuran, "Ace", Ev.Ace); } else Sayi(1 - sonVuran, "Aut", Ev.Disari); }
        }
    }
}
