// Vuruş türleri: tek parmak hareketi → tür (Hareket), tür → top (Param), tür → his ipuçları (Ad, donma).
// Neden ayrı dosya (2026-12-10, yasin TestFlight 1: "vuruş hissi çok önemli; kesme/slice, backhand, drop, smaç ayırt
// edilebilmeli", "arcade olmalı", "zemin ve top hissi çok kritik"): tablo hem Match'in (vuruş), hem FizikOlc'un (gerçek
// sayılarla ölçüm), hem görünümün (ad, iz rengi) okuduğu tek kaynak olsun. Önceden Match içinde özel bir diziydi; ölçüm
// aracı aynı sayıları kopyalamak zorunda kalıyordu.
// Ayrım üç katmanda (2026-12-10): (1) parmak: yön hep nişan, hız/yol/yön türü seçer (Hareket); (2) top: hız, kalkış,
// dönüş işareti/büyüklüğü ve file payı türe özgü, sekme zeminle birlikte gerçek fizikten çıkar (Ball.Sek, Court.Surface);
// (3) his: ses, titreşim, iz rengi, donma (Game/His.cs, BallView.cs) türe ve olayın taşıdığı dönüş/hıza bakar.
using System;

namespace TennisSmash.Core
{
    // v m/s (aci > 0 ise hız çözülür), top rpm (+ topspin, − backspin), derin = hedefin fileden uzaklığı / (NET − 0,6),
    // pay = bandın üstünden istenen en az boşluk (m), aci = sabit kalkış açısı (rad, 0 = hız sabit, açı çözülür),
    // sapma = isabet hatası çarpanı (risk), donma = vuruş anı donması (sn, gerçek süre; hit-stop).
    public struct VurusParam
    {
        public float v, top, derin, pay, aci, sapma, donma;
        public VurusParam(float v, float top, float derin, float pay, float aci, float sapma, float donma)
        { this.v = v; this.top = top; this.derin = derin; this.pay = pay; this.aci = aci; this.sapma = sapma; this.donma = donma; }
    }

    public static class VurusTablo
    {
        // Tablo (2026-12-10). Kaynak ölçek gerçek tenis (yaklaşık; profesyonel rally ölçüleri, Cross & Lindsey 2005
        // "Technical Tennis", Brody/Cross/Lindsey 2002 "The Physics and Technology of Tennis"):
        //  • Topspin drive: 30–34 m/s, 2500–3500 rpm, fileyi ~1 m geçer, sekmede öne-yukarı fırlar. Arcade için 3200 rpm:
        //    yüksek kavis telefonda uzaktan da okunsun.
        //  • Sert (düz): 36–42 m/s, < 1000 rpm, filenin hemen üstü; en hızlı ama en riskli (sapma 1,45).
        //  • Slice: 20–27 m/s, −2000 / −3500 rpm geri dönüş: Magnus kaldırır (süzülür), alçak gelir, sekmede alçak kalır ve
        //    çimde kayar, toprakta frenlenir. İlk deneme 22 m/s −2800 süzülüp 22°'yle iniyor, 0,8 m sekiyordu (yüksek); 26 m/s
        //    −2400 ile alçak kavis (15° iniş), sertte 0,52 m: topspin tepesinin %45'i (FizikOlc 11).
        //  • Drop (Kisa): 10–16 m/s, yukarı ~20°, yoğun geri dönüş (−3000): fileye yakın düşer, sekmede ölür
        //    (ikinci sekme ~1–3 m içinde). Açı sabit, hız çözülür (Court.AimAci).
        //  • Lob: ~45–50°, topspin lob 2000–3000 rpm; derine, fileyi 1,5 m+ geçer.
        //  • Vole: 18–24 m/s, hafif geri dönüş (punch, kısa backswing).
        //  • Smaç: 40–50 m/s, neredeyse düz; yüksek toptan aşağı.
        //  • Güvenli: dokunma; orta hız, ~1 m pay, küçük hata (Yardımlı oyuncunun ilk dostu). Dönüş 800 rpm: ilk denemede
        //    1600 rpm + 0,55 pay topspin'den yüksek sekiyordu; "öne-yukarı fırlayan" top topspin'in imzası kalsın.
        //  • Drop sekmesi sertte ~1,1 m çıkıyor (gerçekte diz–bel): arka çizgiden fileyi geçmek için kavis gerekiyor ve modelde
        //    düşey geri sekme dönüşten bağımsız. Ölme yataydan okunur: sekme sonrası 2–4 m/s, ikinci sekme ~2 m içinde.
        // Donma (Birdie Match 473–477, 2026-10/11): smaç 80 ms, sert vuruş 25–30 ms "tok temas"; ötekiler akışı bozmasın diye 0.
        public static readonly VurusParam[] P = {
            new VurusParam(25f,   800f, .70f, .50f, 0f,   .70f, 0f),     // Guvenli
            new VurusParam(29f,  3200f, .84f, .45f, 0f,   1.0f, .02f),   // Topspin
            new VurusParam(37f,   700f, .88f, .15f, 0f,   1.45f, .03f),  // Sert
            new VurusParam(26f, -2400f, .72f, .20f, 0f,   .90f, 0f),     // Slice
            new VurusParam(0f,  -3000f, .18f, .22f, .36f, 1.1f, 0f),     // Kisa (drop)
            new VurusParam(0f,   2200f, .88f, 1.5f, .85f, 1.1f, 0f),     // Lob
            new VurusParam(21f,  -900f, .66f, .20f, 0f,   .80f, .015f),  // Vole
            new VurusParam(40f,   400f, .62f, .12f, 0f,   1.1f, .08f),   // Smac
        };

        // Oyuncuya görünen kısa ad (HUD etiketi). Türkçe sporda yerleşik adlar: slice, drop, lob İngilizce kalır.
        static readonly string[] AD = { "Güvenli", "Topspin", "Sert", "Slice", "Drop", "Lob", "Vole", "Smaç", "Servis" };
        public static string Ad(Vurus v) { int i = (int)v; return i >= 0 && i < AD.Length ? AD[i] : ""; }

        // ---------- hareket → tür: VURUŞ STANDARDI (2026-12-15) ----------
        // Neden (yasin 14 Ara: "vuruşlarda yönlendirme ve vuruş tipini ayırt etme çok zor oluyor, orada bir standart getirmeliyiz";
        // üç seçenekten "1, net şekiller"): eski tablo beş türü parmağın hissedilmeyen hız eşikleriyle ayırıyordu (lob ile topspin
        // yalnız hızla, drop kısa VE yavaş), eşikler zorluk kademesiyle kayıyordu, hangi vuruşun çıkacağı ancak vuruştan sonra
        // görünüyordu. Standart: her tür görünür bir ŞEKİL; tek hız sınırı "hızlı fırlat = sert" ve o da canlı önizlemede görünür.
        //   1. dokunma (Girdi: yol < 20 pt)                          → Güvenli (karşı tarafa iç şerit, çapraz)
        //   2. kısa fiske (yol < KISA_YOL, her yöne, hız ne olursa)    → Drop. Yol < KISA_MIN ise dokunma sayılır (titrek başparmak
        //      istemeden drop atmasın, 2026-12-13 bulgu 5). Erken tanıma (Girdi) KISA_YOL'dan önce vurmaz: kısa = drop kesin.
        //   3. aşağı çek (dy > SLICE_DY, dy > |dx|)                   → Slice
        //   4. yukarı it, dur, bırak (−dy > LOB_DY, −dy > |dx|, parmak bırakmadan ≥ LOB_BEKLE ms yerinde)  → Lob. Sakin itiş:
        //      hızlı savurma (tepe ≥ Girdi.ERKEN_HIZ) erken tanınıp topspin olur, durmayı beklemez (gecikmesiz savurma kalır).
        //   5. hızlı fırlat (hız > SERT_HIZ)                          → Sert (düz)
        //   6. geri kalan her kaydırma (yukarı, çapraz)               → Topspin
        // Bağlam (Sec) aynı: top sekmeden geliyorsa vole, yüksekse smaç; sekmiş çok yüksek topa hızlı kaydırma smaç. Önizleme
        // (Match.Onizle) aynı Sec'i planlı temasla çağırır: oyuncu parmağı ekrandayken "Vole", "Smaç" yazısını görür.
        // Kademeler (Yardımlı/Yarı/Pro) artık şekli DEĞİŞTİRMEZ: aynı jest her kademede aynı vuruştur; kademe yalnız hata payını
        // (Match.KIP_SAPMA, erişim, zamanlama penceresi) değiştirir. kip parametresi imza uyumu için kalır.
        public const float KISA_YOL = 60f, KISA_MIN = 32f, SLICE_DY = 40f, SLICE_ORAN = 1f, LOB_DY = 60f, LOB_BEKLE = 100f, SERT_HIZ = 2.1f;
        public const float YAVAS_HIZ = .6f;   // güç ölçeğinin alt ucu (topspin güç −1); tür seçmez
        public const float SMAC_Z = 1.9f, SMAC_Z_SEKME = 2.25f, SMAC_HIZ = 1.0f;

        public static Vurus Hareket(SwipeInput s, Kip kip)
        {
            if (s.tap) return Vurus.Guvenli;
            if (s.dist < KISA_YOL) return s.dist < KISA_MIN ? Vurus.Guvenli : Vurus.Kisa;
            if (s.dy > SLICE_DY && s.dy > Math.Abs(s.dx) * SLICE_ORAN) return Vurus.Slice;
            if (s.bekle >= LOB_BEKLE && -s.dy > LOB_DY && -s.dy > Math.Abs(s.dx)) return Vurus.Lob;
            return s.speed > SERT_HIZ ? Vurus.Sert : Vurus.Topspin;
        }

        // ---------- yön: 5 sabit şerit (2026-12-15) ----------
        // Kaydırmanın dikeyden açısı (dx / max(53 pt, |dy|); 53 pt payı kısa fiskenin tam yana gitmesini önler) üç banda düşer:
        // |açı| < SERIT_ORTA° orta, < SERIT_CIZGI° iç şerit (SERIT_IC: ortadan ~1,6 m), üstü çizgi şeridi (SERIT_DIS: yan çizgiye
        // ~1,2 m). Böylece başparmağın birkaç derecelik titremesi hedefi oynatmaz: aynı jest = aynı şerit. Rallide ve serviste aynı.
        // Değerler (2026-12-15, BotMac 4 varyant): .5/1 (çizgiye 0,5 m) açık köşe oyununu %63'ten %44'e düşürdü (dışarı kaçan top),
        // kariyerin ilk turnuvası kazanılamaz oldu; .45/.8 main'in dengesini veriyor (orta rakip 30/6, açık köşe %61, tekdüze %36).
        public const float SERIT_ORTA = 12f, SERIT_CIZGI = 32f, SERIT_IC = .45f, SERIT_DIS = .8f;
        public static float Serit(SwipeInput s)
        {
            float r = s.dx / Math.Max(53f, Math.Abs(s.dy)), a = (float)(Math.Atan(Math.Abs(r)) * 57.29578);
            float n = a < SERIT_ORTA ? 0f : a < SERIT_CIZGI ? SERIT_IC : SERIT_DIS;
            return r < 0f ? -n : n;
        }

        // Hareket + topun durumu (havada mı, yükseklik) → vurulacak tür. sekme 0 = top sekmeden karşılanıyor (vole bölgesi).
        public static Vurus Sec(SwipeInput s, Kip kip, int sekme, float z)
        {
            Vurus h = Hareket(s, kip);
            if (sekme == 0)
            {
                if (h == Vurus.Kisa || h == Vurus.Lob) return h;   // drop vole, lob vole: oyuncu bilerek istedi
                return z > SMAC_Z && !s.tap ? Vurus.Smac : Vurus.Vole;
            }
            if (z > SMAC_Z_SEKME && !s.tap && s.speed >= SMAC_HIZ && (h == Vurus.Topspin || h == Vurus.Sert)) return Vurus.Smac;
            return h;
        }

        // Sürekli güç (2026-12-10 akşam, yasin TestFlight 2: "vuruş hızına göre aksiyonları sorunlu"): tür ayrık kalıyor ama
        // aynı türün içinde parmak hızı topa yansımıyordu; yavaş ve hızlı topspin kaydırması aynı topu atıyordu. Birdie'de
        // kaydırma hızı derinliği sürekli değiştirir (Match.cs clear: (sp − .75)·1.4). Burada −1..+1 arası güç:
        //  • Topspin: YAVAS_HIZ ile sert eşiği (SERT_HIZ) arası doğrusal; ortası 0 (2026-12-15: kademeden bağımsız).
        //  • Slice: .5–2.0 pt/ms aynı biçimde. Sert: eşiğin üstü 0..+1 (1,2 pt/ms'de tavan). Vole ve smaç: topspin ölçeği.
        //  • Dokunma, drop, lob: 0 (drop ve lob açıyla çözülür; hızı hedef belirler).
        // Etki Match.Vur'da: hız ×(1 + GUC_HIZ·g) (topspin ve slice'ta 2026-12-17'den beri HIZ KAVİSİ, aşağıda), derinlik + GUC_DERIN·g, isabet hatası ×(1 + GUC_SAPMA·max(g,0)).
        // Ölçülü tutuldu (±%10 hız): tür kimliği bozulmasın (yavaş topspin slice hızına inmesin), fark sekmede ve uçuş
        // süresinde görünsün (FizikOlc: yavaş topspin ile hızlı topspin arası uçuş süresi farkı ≥ 0,12 sn).
        public const float GUC_HIZ = .10f, GUC_DERIN = .05f, GUC_SAPMA = .15f, DERIN_MAX = .92f;
        public static float Guc(SwipeInput s, Kip kip, Vurus tip)
        {
            if (s.tap || tip == Vurus.Guvenli || tip == Vurus.Kisa || tip == Vurus.Lob || tip == Vurus.Servis) return 0f;
            float g;
            if (tip == Vurus.Sert) g = (s.speed - SERT_HIZ) / 1.2f;
            else if (tip == Vurus.Slice) g = (s.speed - 1.25f) / .75f;
            else { float a = YAVAS_HIZ, c = SERT_HIZ; g = (s.speed - (a + c) * .5f) / ((c - a) * .5f); }
            if (tip == Vurus.Sert && g < 0f) g = 0f;
            return g < -1f ? -1f : g > 1f ? 1f : g;
        }

        // ---------- HIZ KAVİSİ (2026-12-17) ----------
        // Neden (yasin 17 Ara: "vuruş hissi, vuruş dinamikleri ... daha kavisli vuruşlar ... fizik gerçekçilikten dışarı çıkmamalı ve
        // tutarlı olmalı"; üç yoldan "Hız kavisi belirlesin"): topspin ve slice'ta kaydırma hızı yalnız topun hızını ±%10 oynatıyordu,
        // yavaş ve hızlı topspin aynı yolu çiziyordu (FizikOlc ölçümü: file üstü 1,16–1,32 m). Gerçek teniste aynı raket hızı ya topa
        // "fırçalanır" (çok dönüş, az hız) ya "içinden geçilir" (az dönüş, çok hız): Nadal'ın ağır topspini ~4.000–5.000 rpm, fileyi
        // 1,5–2 m geçer, omuz hizasına sıçrar; düz drive ~2.000 rpm, fileye yakın ve hızlı (Cross & Lindsey 2005, "Technical Tennis";
        // yaklaşık, sayfa doğrulanmadı). Kaydırma şekli tür seçer (değişmedi), aynı türün içinde hız g (Guc, −1..+1) bu dengeyi seçer:
        //   Topspin  g −1: 23 m/s, 4.400 rpm, file payı .90 (ağır topspin: file +2,5 m, sekme 1,7 m, 0,4 sn daha uzun uçuş)
        //            g  0: 29 m/s, 3.200 rpm, .45 (eski topspin, değişmedi)    g +1: 30,5 m/s, 2.200 rpm, .40 (drive: file +1,0 m)
        //   Slice    g −1: 22 m/s, −3.200 rpm, .30 (süzülen: fileyi rahat geçer, yavaş)   g +1: 29 m/s, −1.600 rpm, .15 (keskin: alçak, kayar)
        // Hız, dönüş ve pay g'ye göre iki parçalı doğrusal (g = 0 eski tablo: bot rakibin vuruşu, guc 0, birebir aynı kalır). Fizik
        // (Ball.Step Magnus + Cd, Ball.Sek) değişmedi: kavis, iniş açısı ve sekme yüksekliği dönüş ve hızdan kendiliğinden çıkar.
        // Vole ve smaç eski GUC_HIZ ölçeğinde kalır (punch/düz vuruş; fırçalama yok).
        // Denge (BotMac, 17 Ara): drive önce 32 m/s .35 idi; bot oyuncu kademe 1'de bile 37/48 kazandı, yetenek etkisi +%6'ya indi
        // (sınır +%10). 30,5 m/s .40 ile 76/76. Gelen topun hızını çıkışa katan "tok temas" da denendi; dengeyi oynattığı için çıkarıldı.
        public const float AGIR_HIZ = 23f / 29f, AGIR_TOP = 4400f, AGIR_PAY = .90f, DRIVE_HIZ = 30.5f / 29f, DRIVE_TOP = 2200f, DRIVE_PAY = .40f;
        public const float YUZEN_HIZ = 22f / 26f, YUZEN_TOP = -3200f, YUZEN_PAY = .30f, KESKIN_HIZ = 29f / 26f, KESKIN_TOP = -1600f, KESKIN_PAY = .15f;
        public static bool Kavisli(Vurus tip) { return tip == Vurus.Topspin || tip == Vurus.Slice; }
        static float Iki(float g, float alt, float orta, float ust) { return g < 0f ? orta + (orta - alt) * g : orta + (ust - orta) * g; }
        // Hız çarpanı (tablodaki v'ye), dönüş (rpm, tablonun top'u yerine) ve file payı (m, tablonun pay'ı yerine).
        public static float KavisHiz(Vurus tip, float g)
        {
            if (tip == Vurus.Topspin) return Iki(g, AGIR_HIZ, 1f, DRIVE_HIZ);
            if (tip == Vurus.Slice) return Iki(g, YUZEN_HIZ, 1f, KESKIN_HIZ);
            return 1f + GUC_HIZ * g;
        }
        public static float KavisTop(Vurus tip, float g)
        {
            if (tip == Vurus.Topspin) return Iki(g, AGIR_TOP, P[(int)tip].top, DRIVE_TOP);
            if (tip == Vurus.Slice) return Iki(g, YUZEN_TOP, P[(int)tip].top, KESKIN_TOP);
            return P[(int)tip].top;
        }
        public static float KavisPay(Vurus tip, float g)
        {
            if (tip == Vurus.Topspin) return Iki(g, AGIR_PAY, P[(int)tip].pay, DRIVE_PAY);
            if (tip == Vurus.Slice) return Iki(g, YUZEN_PAY, P[(int)tip].pay, KESKIN_PAY);
            return P[(int)tip].pay;
        }
        // Ad: kavis uçlarında oyuncu farkı yazıda da görsün (önizleme ve vuruş etiketi). Sabit dizgeler, ayırma yok.
        public const float KAVIS_AD = .45f;
        public static string Ad(Vurus v, float g)
        {
            if (v == Vurus.Topspin) return g <= -KAVIS_AD ? "Ağır topspin" : g >= KAVIS_AD ? "Drive" : AD[1];
            if (v == Vurus.Slice) return g <= -KAVIS_AD ? "Süzülen slice" : g >= KAVIS_AD ? "Keskin slice" : AD[3];
            return Ad(v);
        }
        // Ad sınıfı −1 / 0 / +1 (görünüm önbelleği: yalnız sınıf değişince yazı yenilenir).
        public static int KavisSinif(Vurus v, float g) { return !Kavisli(v) ? 0 : g <= -KAVIS_AD ? -1 : g >= KAVIS_AD ? 1 : 0; }

        // ---------- FALSO (2026-12-17) ----------
        // Neden (yasin 17 Ara: "falso slice bombeli vuruşlar da gözden geçirilsin"; iki yoldan "İkisi de": kavisi görünür yap ve
        // rallide falso ekle): ralli vuruşlarında yan dönüş yoktu (yalnız servis), top hep dümdüz bir düzlemde uçuyordu. Gerçek
        // teniste raket topu çapraz fırçalayınca (yandan "sarma") ~1.000–2.500 rpm yan dönüş oluşur, top havada yana kıvrılır ve
        // sekince yana kaçar. Hareket: kaydırmanın yayı. Parmak düz çizgiden (kirişten) sağa bombe yaparsa top sağa, sola yaparsa
        // sola kıvrılır. Egri = yayın en uzak noktasının kiriş dışındaki ekran-x payı / kiriş boyu (Girdi her örnekten EgriNokta ile
        // bulur). Başparmağın doğal yayı ~%5–8 olduğu için FALSO_ESIK altında falso yok; FALSO_TAM'da tam (FALSO_RPM). Kiriş
        // FALSO_MIN_YOL'dan kısaysa yok (kısa vuruşta titreme yay sayılmasın). Nişan değişmez: Court.Aim yan dönüşte yönü düzeltir,
        // top yine şeride düşer, yalnız yolu bombeli olur (topspin 29 m/s, 2.500 rpm: yolun ortasında ~0,37 m yana; ölçüm BotMac
        // "Falso" satırı). Yalnız oyuncunun topspin ve slice'ında (Falsolu); rakip falso atmaz (denge bantları değişmesin diye).
        public const float FALSO_RPM = 2500f, FALSO_ESIK = .10f, FALSO_TAM = .30f, FALSO_MIN_YOL = 60f;
        public static bool Falsolu(Vurus tip) { return tip == Vurus.Topspin || tip == Vurus.Slice; }
        // Bir örneğin (px,py) kirişe (p0→q) dik uzaklığının ekran-x bileşeni / kiriş boyu; nokta pt, y aşağı. Kiriş kısaysa 0.
        public static float EgriNokta(float p0x, float p0y, float qx, float qy, float px, float py)
        {
            float cx = qx - p0x, cy = qy - p0y, L2 = cx * cx + cy * cy;
            if (L2 < FALSO_MIN_YOL * FALSO_MIN_YOL) return 0f;
            float vx = px - p0x, vy = py - p0y, u = (vx * cx + vy * cy) / L2;
            if (u <= 0f || u >= 1f) return 0f;   // kirişin dışında kalan örnek (başlangıç titremesi, geri dönüş) yay sayılmaz
            return (vx - u * cx) / (float)Math.Sqrt(L2);
        }
        // Egri → falso −1..+1 (işaret: + ekranda sağa). Eşik altı 0, FALSO_TAM'dan sonra tam.
        public static float Falso(float egri)
        {
            float a = Math.Abs(egri); if (a <= FALSO_ESIK) return 0f;
            float f = Math.Min(1f, (a - FALSO_ESIK) / (FALSO_TAM - FALSO_ESIK)); return egri < 0f ? -f : f;
        }
        public const string AD_FALSO_TS = "Falsolu topspin", AD_FALSO_AGIR = "Falsolu ağır topspin", AD_FALSO_DRIVE = "Falsolu drive";
        public const string AD_FALSO_SL = "Falsolu slice", AD_FALSO_YUZEN = "Falsolu süzülen slice", AD_FALSO_KESKIN = "Falsolu keskin slice";
        public static string Ad(Vurus v, float g, float falso)
        {
            if (falso == 0f || !Falsolu(v)) return Ad(v, g);
            if (v == Vurus.Topspin) return g <= -KAVIS_AD ? AD_FALSO_AGIR : g >= KAVIS_AD ? AD_FALSO_DRIVE : AD_FALSO_TS;
            return g <= -KAVIS_AD ? AD_FALSO_YUZEN : g >= KAVIS_AD ? AD_FALSO_KESKIN : AD_FALSO_SL;
        }

        // Görünüm ipucu: dönüşe göre iz tonu −1 (geri dönüş) .. +1 (topspin). rpm ölçeği 3000.
        public static float DonusTon(float rpm) { float u = rpm / 3000f; return u < -1f ? -1f : u > 1f ? 1f : u; }
    }
}
