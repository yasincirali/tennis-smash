// Kamera yönetmeni (2026-12-10). Neden: yasin ilk TestFlight'tan sonra "Dinamik kamera açıları olmalı", "Arcade olabilmeli".
// Kadraj taban pozu (ekran başına, Kadraj.Hesapla) değişmez kalır; yönetmen onun üstüne küçük sapmalar ekler:
//   Servis   : ben atarken biraz alçak ve önde, servisçiye doğru kayık; top vurulunca yay ralli hedefine bırakır (yumuşak çıkış).
//   Ralli    : top ve yakın oyuncuya yanal takip (kort eninin birkaç yüzdesi), top bana yaklaştıkça hafif ileri itiş.
//   Darbe    : vuruşta kısa FOV daralması, vuruş gücüyle ölçekli; smaçta güçlü + sarsıntı, sert vuruşta orta; kısa top / slice'ta
//              yavaş ve yumuşak bir oturma. Rakibin vuruşu yarım güçte.
//   Sayı sonu: kazanan bensem bana, kaybettiysem topun son sekmesine doğru yavaş itiş; sonraki servisten önce geri döner.
// Kurallar:
//  · Düz perspektif, yalnız eğim (Birdie tuzağı: eksen dışı izdüşüm kortu çarpık gösterdi). Yönetmen yalnız konumu ve dikey FOV'u
//    oynatır; eğim taban eğimidir, yaw/roll yok.
//  · Her sapma Kadraj.KameraKorumasi'nın ekran başına verdiği ölçekle kırpılır: yakın arka çizgi, yakın oyuncu ve bütün kort
//    (topun inebileceği her yer) ralli boyunca ekranda kalır. Kutu sabitleri aşağıda; ölçek 19,5:9'da ~0,75, 4:3'te ~0,81.
//  · Hareketi azalt (HareketAzalt, PlayerPrefs "ts_hareket_azalt" = 1): kamera taban pozda durur; takip, darbe, itiş ve sarsıntı
//    kapanır, His.hareketAzalt da aynı bayrağı alır (tek anahtar). Ayar ekranı yokken bayrak PlayerPrefs'ten okunur.
//    TODO: iOS UIAccessibilityIsReduceMotionEnabled köprüsü (His'teki TODO ile aynı).
//  · Saat: kadraj yayları (yanal, ileri, alçalma) oyun saatiyle (dt × zamanK) akar, ağır çekim penceresinde kamera da dünyayla
//    birlikte yavaşlar (PlayerView ile tutarlı). Darbe ve sarsıntı gerçek saatle akar: vuruş ağır çekimin dibinde olur, darbe
//    yavaşlarsa "vuruş hissi" yerine sünen bir zoom görünür.
// Sakin yayın kamerası (2026-12-14, yasin PR #27 TestFlight'ından sonra: "Tennis kamera olayını beğenmedim", sorunun
// "kameranın hareketleri" olduğunu seçti). Önceki yönetmen her vuruşta (iki tarafın da) FOV darbesi, sert vuruşta sarsıntı,
// topun yarı sahasına göre ileri-geri "nefes", ω 6 ile topun 0,25 sn sonraki yerini kovalayan takip ve taşma bitince hemen
// geri dönüş yapıyordu; ekran turu r43'te takip FOV'u bir rallide 10,9°'ye açılıp kapanıyordu. Sonuç: kamera her vuruşta
// kıpırdıyor, oyuncu kortu sabit bir yerden göremiyordu. Yeni kural, TV yayın kamerası gibi: kort sabit durur, kamera yalnız
// gerektiğinde ve yavaş kayar.
//  · FOV darbesi yalnız benim smaçımda ve küçük (en çok ~1,5°); rakibin vuruşu, düz / sert / kesme vuruşlar kamerayı oynatmaz.
//  · Sarsıntı yalnız benim smaçımda (.03 m); His'in sarsıntısı (mükemmel vuruş, oyun, maç) yarıya iner.
//  · Rallide ileri-geri nefes yok; yanal kayma ω 1,4 ile yavaş (yayın kameracısının çevirmesi).
//  · Ekranda tutma: öngörü yalnız yatayda, top yukarıda ekran kenarına yakın çıkabilir (lob için FOV az açar), FOV en çok 8°;
//    taşma bitince kamera TUT_SURE kadar bekler, sonra ω × DONUS_K ile yavaşça döner (vuruştan vuruşa pompalamaz). Taşarken
//    ω 4 (6 yerine): ilk denemede ω 2,5 ile ekran turu r46'da ralli karelerinin %2,2'sinde top ya da oyuncu ekran dışındaydı
//    (r45 eski kamera: 0); kamera yalnız gerektiğinde ama zamanında kayar.
//  · Servis ve sayı sonu yayları yavaş (ω 1,5), sayı sonu itişi ve kazanana yakın plan yarıya yakın inik.
//  · Karede ayırma yok: yaylar float alan, olaylar Core'un sabit tamponundan okunur. Ek kamera / render texture yok.
// Sabit geniş kamera (2026-12-15, yasin TestFlight'tan sonra: "Dinamik kamera sağa sola çok yalpalıyor. Belki biraz daha
// geniş bir açıdan oynamayan bir kamerayı tercih edebilirsin"). Ekran turu r60 ölçümü: sakin yayın kamerasında bile yanal
// ekranda tutma kayması rallide 2,87 m'ye çıkıyor, kamera saniyede 0,6 kez yön değiştiriyor, konum ortalama 0,49 m/sn
// kayıyordu (topu ve kenara koşan oyuncuyu ekranda tutmak için). Yeni varsayılan (Sabit = true):
//  · Taban poz daha geniş: kortun iki yanında SABIT_YAN m pay (Kadraj.Hesapla yanPay), yakın köşeler taşmaz. Kenara açılan
//    top ve koşan oyuncu kamera kıpırdamadan ekranda kalır. Bedeli kortun ekranda biraz küçülmesi.
//  · Yönetmen kapalı (ölçek 0): servis kayması, sayı arası yakın plan, smaç darbesi ve sarsıntı yok. His'in sarsıntısı da yok.
//  · Yanal takip yok. Bir nokta yine de ekran kenarına taşarsa kamera kaymaz, FOV yavaşça biraz açılır (merkezden, yalpalamaz),
//    taşma bitince TUT_SABIT bekler ve yavaşça kapanır.
// Eski dinamik yönetmen kodda duruyor (Sabit = false); yasin isterse ayar olarak geri gelebilir.
using TennisSmash.Core;
using UnityEngine;

namespace TennisSmash.Game
{
    public enum KameraDurum { Servis, Ralli, SayiSonu }

    public class Kamera : MonoBehaviour
    {
        // ---------- sabitler (2026-12-10, ilk değerler; ekran turu karelerine göre ayarlanır) ----------
        // Sapma kutusu: kamera ~30 m uzakta, yer değiştirmeler bu yüzden metre mertebesinde küçük görünür; asıl his FOV darbesinden.
        // YAN .35 m = kort eninin %4'ü ("birkaç yüzde"). ILERI .8 m ≈ %2,7 büyüme. ALCAL .6 m servis alçalması. FOV 4°: 46°'nin
        // ~%9'u, smaç tavanı. SARS .06 m. Kutu Kadraj.KameraKorumasi'na verilir; köşelerinde bile koruma noktaları sığmazsa ölçek iner.
        public const float KUTU_YAN = .35f, KUTU_ILERI = .8f, KUTU_ALCAL = .6f, KUTU_FOV = 4f, KUTU_SARS = .06f;
        // Ek kenar payı (NDC): yönetmen açıkken taban poz %4 daha geride durur. Ölçüm (/tmp harness, Kadraj.KameraKorumasi):
        // ekPay 0'da ölçek 9:16'da 0,29 (yanal 10 cm, darbe 1,1°: görünmez), .04'te 0,79. Bedeli kortun ~%4,5 küçülmesi;
        // hareketi azalt açıkken ek pay 0, kort en büyük haliyle.
        public const float EK_PAY = .04f;
        // Servis: ben atarken tam ileri + tam alçalma, servisçiye doğru (oyuncu x'inin yarısı); rakip atarken hafif, karşılayana doğru.
        public const float SERVIS_ILERI = 1f, SERVIS_ALCAL = 1f, SERVIS_YAN_K = .5f, RAKIP_SERVIS_ILERI = .4f, RAKIP_SERVIS_ALCAL = .3f, RAKIP_SERVIS_YAN_K = .25f;
        // Ralli: yanal hedef = (0,6·oyuncu + 0,4·top) sapmasının %12'si (kort kenarında ~0,45 m → kutuya kırpılır). Top bana
        // yaklaştıkça ileri itiş kutunun %55'ine kadar (gerilim), top karşıdayken taban.
        public const float RALLI_OYUNCU = .6f, RALLI_TOP = .4f, RALLI_YAN_K = .12f, RALLI_ILERI = 0f;   // nefes kapalı (2026-12-14)
        // Yay açısal frekansları (rad/sn, kritik sönüm; 1/ω ≈ tepki süresi): servis 2,2 (yavaş süzülme), ralli yanal 3 (topu
        // kovalamaz, izler), ileri 2, sayı sonu 2,5 (sayı arası şimdi Match.SEVINC_SURE).
        public const float W_SERVIS = 1.5f, W_YAN = 1.4f, W_ILERI = 1.5f, W_SAYI = 1.5f;   // 2026-12-14: hepsi yavaşladı (2,2 / 3 / 2 / 2,5)
        // Darbe: tepe FOV daralması = DARBE_FOV × güç × tür çarpanı; ω 16 → tepe ~60 ms'de, ~0,3 sn'de söner. Kısa top / slice ayrı,
        // yavaş yay (ω 5, tepe ~0,2 sn): yumuşak oturma. Rakibin vuruşu ×0,45 (bilgi verir, dikkat çalmaz).
        public const float DARBE_FOV = .85f, W_DARBE = 9f, W_YUMUSAK = 5f, SMAC_K = 1.8f, SERT_K = 1.3f, YUMUSAK_FOV = .9f, RAKIP_K = .45f;   // 2026-12-14: darbe yalnız benim smaçımda (Olaylar), tepe ~1,5°, ω 9 (yumuşak)
        // Sarsıntı (m, gerçek saatle e^(−12t) söner): smaç .06, sert vuruş .03, ace .05 (yalnız benim vuruşlarım). His.Sarsinti
        // (mükemmel vuruş, oyun, maç) üstüne eklenir; toplam kutu × ölçekle kırpılır.
        public const float SARS_SMAC = .03f, SARS_SERT = 0f, SARS_ACE = 0f, SARS_SONUM = 12f, HIS_SARS_K = .5f;   // 2026-12-14: yalnız smaç, yarı genlik
        // Sayı sonu: hedefe doğru yanal (sapmanın %15'i) + tam ileri itiş.
        public const float SAYI_YAN_K = .15f, SAYI_ILERI = .4f;   // 2026-12-14: itiş 1 → ,4

        // Ekranda tutma (2026-12-13, yasin: "Kamerada bazı vuruşlar için karakter ve top ekran dışına çıkıyor. Ekrandan çıkacak olursa
        // kamera oraya kayabilmeli"): koruma kutusu yalnız kortu sayıyordu; kort dışına koşan oyuncu, uzak lob ve kenara açılan top
        // ekrandan çıkabiliyordu. Her karede top ve iki oyuncu (ayak + baş) kamera uzayına izdüşer; bir nokta güvenli alanın
        // (yanlarda %8, üst/altta %6 pay) dışına taşacaksa kamera o yana kayar (TAKIP_YAN_MAX m'ye kadar) ve gerekirse FOV açılır
        // (TAKIP_FOV_MAX dereceye kadar). Taşma bitince yay geri bırakır. Bu işlevsel bir takip: hareketi azalt açıkken de çalışır,
        // yalnız daha yavaş yayla.
        public const float TAKIP_PAY_X = .84f, TAKIP_PAY_Y = .88f, TAKIP_YAN_MAX = 5f, TAKIP_FOV_MAX = 8f, W_TAKIP = 4f, W_TAKIP_AZALT = 2.5f, BAS = 1.85f, ONGORU = .25f;
        // 2026-12-14: top için dikey pay 1 (lob ekranın tepesine kadar çıkar, FOV açılmaz); taşma bitince TUT_SURE bekle.
        // TAKIP_YAN_MAX 3,5 → 5 (2026-12-14, r50: ekran dışı karelerin çoğu tavana dayanmış yanal kaymada kenara açılan top; eski
        // kamera bunu 11° FOV açarak saklıyordu). Kayma yalnız taşma varken büyür, kort ortadayken kamera kıpırdamaz.
        public const float TOP_PAY_Y = .95f, TUT_SURE = .9f, DONUS_K = .3f;
        float tYan, tYanV, tFov, tFovV, tutYan, tutFov;

        // Sayı arası yakın plan (2026-12-13, yasin: "sayılar arası animasyonlar ... kamera açılarında bir sorun var"; ekran turu
        // r42: "kamera sayı sonu" karesi sayı içi kareden ayırt edilemiyordu, itiş kutu × ölçekle ~0,6 m'de kalıyordu). Sayı bitince
        // top oyunda değildir, kortun tamamı ekranda olmak zorunda değil: kamera sayıyı kazanana doğru (göğüs hizası) yol alır,
        // eğim ve dönüş aynı (düz perspektif), kazanan ekranda aynı yerde kalıp büyür. Pay: yolun ARA_K'si (yakın oyuncuya ~5 m,
        // uzağa ~%35 daha çok, ekranda benzer büyüme), büyük sayıda (ace, kazanan vuruş, oyun / set / maç) ARA_K_BUYUK. Servis fazı
        // başlayınca W_ARA_DON ile tabana döner (~1 sn'de %90; servis sayacı ve atış bundan uzun). Hareketi azalt açıkken yok.
        public const float ARA_K = .12f, ARA_K_BUYUK = .18f, ARA_UZAK = 1.35f, W_ARA = 1.5f, W_ARA_DON = 2.5f, ARA_GOGUS = 1.2f, ARA_BAK = 1.2f;   // 2026-12-14: daha az ve yavaş (,2 / ,3 / ω 2,2)
        float aK, aKV; bool aBuyuk; Vector3 aHedef;
        public float AraK { get { return aK; } }

        // Uzun ralli yakınlaşması (2026-12-17, yasin: "10 vuruşu geçen rallilerde kamera yakınlaşsın"). Match.UzunRalli açılınca
        // (görünen sayaç 10'u geçti) FOV yavaşça RALLI_ZOOM oranında daralır: Geniş 46°'de ~4,6°, Yayın 30°'de ~3° (görüntü ~%11
        // büyür). Konum ve eğim değişmez, yalnız mercek: iki açıda da aynı his, kadraj ortadan büyür. Taşma koruması (Takip) bu
        // daralmayı bilir: top ya da oyuncu kenara yaklaşırsa önce yakınlaşmayı geri alır (tavan RALLI_ZOOM kadar yükselir),
        // koruma kuralı (her şey ekranda) yakınlaşmadan önce gelir. Sayı bitince Ara boyunca kalır (sevinç ve skor bandı yakın),
        // servis kesmesinde (Match.Kesme) bir karede tabana döner: kesme geri dönüşü saklar. Oyun saatiyle akar (ağır çekimde yavaş).
        // Hareketi azalt açıkken yok. W_ZOOM 1,2: ~2 sn'de %90 (bir iki vuruşta fark edilir, sıçrama yok).
        public const float RALLI_ZOOM = .1f, W_ZOOM = 1.2f, W_ZOOM_DON = 2.5f;
        float rz, rzV, zFov;
        public float RalliZoom { get { return rz; } }
        public float RalliZoomFov { get { return zFov; } }
        void RalliZoomIsle(Match M, float dtO, bool kesme)
        {
            if (HareketAzalt || kesme) { rz = rzV = zFov = 0f; return; }
            bool uzun = M.UzunRalli && (M.faz == Faz.Ralli || M.faz == Faz.Ara) && !M.Antrenman;
            rz = Yay(rz, ref rzV, uzun ? 1f : 0f, uzun ? W_ZOOM : W_ZOOM_DON, dtO);
            if (rz < 0f) { rz = 0f; rzV = 0f; } else if (rz > 1f) { rz = 1f; rzV = 0f; }
            zFov = rz * RALLI_ZOOM * taban.fov;
        }

        public static bool Sabit = true;
        public const float SABIT_YAN = 1.1f, W_TAKIP_SABIT = 2f, TUT_SABIT = 2f, SABIT_FOV_MAX = 6f;

        // Kamera açısı (2026-12-17, yasin: "Çeşitli kamera açılarını da bulundur"). Tanımlar Kadraj.ACILAR'da (saf matematik,
        // KadrajTest ölçer); seçim PlayerPrefs "ts_kamera_aci". AciUygula Kadraj.Egim ve Kadraj.Fov'u yazar, GameRoot.Kadrajla
        // açı değişince tabanı yeniden kurar. Sabit kamerada yan pay açıdan gelir (Geniş 1,1 m = eski SABIT_YAN).
        const string ACI_ANAHTAR = "ts_kamera_aci";
        static int aci = -1;
        public static int Aci
        {
            get { if (aci < 0) { aci = PlayerPrefs.GetInt(ACI_ANAHTAR, Kadraj.VARSAYILAN_ACI); if (aci < 0 || aci >= Kadraj.ACILAR.Length) aci = Kadraj.VARSAYILAN_ACI; } return aci; }
            // 2026-12-17 akşam: varsayılan Yayın. Anahtar yalnız oyuncu seçince yazılır (AciAyarla); kendisi Geniş'i seçmiş oyuncunun
            // seçimine dokunulmaz (seçim saygısı; açı yalnız TestFlight'ta birkaç saat açıktı). Listede olmayan eski seçim (Yakın) Yayın'a döner.
        }
        public static void AciAyarla(int i)
        {
            aci = Mathf.Clamp(i, 0, Kadraj.ACILAR.Length - 1); PlayerPrefs.SetInt(ACI_ANAHTAR, aci); PlayerPrefs.Save(); AciUygula();
        }
        public static void AciUygula() { var a = Kadraj.ACILAR[Aci]; Kadraj.Egim = a.egim; Kadraj.Fov = a.fov; }
        public static float AciYanPay { get { return Kadraj.ACILAR[Aci].yan; } }

        const string ANAHTAR = "ts_hareket_azalt";
        static int azalt = -1;   // -1: henüz okunmadı

        // 2026-12-26 (tasarım şartnamesi): telefonun "Hareketi azalt" ayarı da sayılır; ikisinden biri açıksa hareket azalır.
        // Hareketi azalt: tek anahtar. Okuma ilk erişimde bir kez (PlayerPrefs ana iş parçacığında, Awake'ten sonra güvenli).
        public static bool HareketAzalt
        {
            get { if (azalt < 0) azalt = PlayerPrefs.GetInt(ANAHTAR, 0) == 1 ? 1 : 0; return azalt == 1 || Yerel.Hareket; }
        }
        public static void HareketAzaltAyarla(bool acik)
        {
            azalt = acik ? 1 : 0; PlayerPrefs.SetInt(ANAHTAR, azalt); PlayerPrefs.Save(); His.hareketAzalt = HareketAzalt;
        }

        Camera cam; KadrajSonuc taban; float olcek; bool tabanVar;
        float yan, yanV, ileri, ileriV, alcal, alcalV, darbe, darbeV, yumusak, yumusakV, sars;
        float sonSekmeX = Court.MID, sonSekmeY = Court.L * .75f; int kazanan = -1; bool sayiOldu;

        public KameraDurum Durum { get; private set; }
        public float Olcek { get { return olcek; } }
        public float Yan { get { return yan; } }
        public float Ileri { get { return ileri; } }
        public float FovDarbe { get { return darbe + yumusak; } }
        public Vurus SonDarbeTur { get; private set; }
        public int SonDarbeTaraf { get; private set; }
        public float SonDarbeT { get; private set; } = -9f;   // Saat.T

        public static Kamera Kur(Camera c) { var k = c.gameObject.AddComponent<Kamera>(); k.cam = c; return k; }

        // Kadrajla'dan (ekran değişince): yeni taban ve koruma ölçeği. Yaylar sıfırlanmaz, yeni ölçeğe kırpılır.
        public void Taban(KadrajSonuc k, float korumaOlcek)
        {
            taban = k; olcek = HareketAzalt || Sabit ? 0f : Mathf.Clamp01(korumaOlcek); tabanVar = true;
            Uygula(0f);
        }

        // Servis kesmesi (2026-12-17, yasin: sayıdan sonra yürümeden servis anına geçilsin): Core oyuncuları servis yerine koyunca
        // (Match.Kesme artar) kamera da yayın kurgusu gibi keser: yakın plan, takip ve kadraj yayları o karede hedefe oturur, yavaş
        // dönüş yok (yoksa ışınlanan oyuncunun ardından kamera süzülür, kesme hissi kaybolur).
        int sonKesme = -1;
        // Maç sonu çekimi (2026-12-22, Game/SonCekim.cs): önce taban kamera her zamanki gibi kurulur, çekim açıksa pozu ve merceği
        // o karede üstüne yazar. Durum taşımaz: maç sonu ekranından yeni maça geçince taban poz kendiliğinden geri gelir.
        SonPlan cekim; Vector3 cekimBas; float cekimKafa;
        public float bantAlt = -1f;   // açık skor bandının alt kenarı / ekran boyu (GameRoot, Hud.BantAltY): yüz bandın altında kalsın
        public int sevincTur;   // kendi sevincim (kadraj hareketin enine ve raketin boyuna göre)
        public SonPlan Cekim { get { return cekim; } }
        public Vector3 CekimYer { get; private set; }   // çekilen oyuncunun yeri (çim telleri, CourtView.Yakin)
        public void Sync(Match M, float dt, float hisSarsinti)
        {
            if (!tabanVar) return;
            TabanSync(M, dt, hisSarsinti);
            var p = SonCekim.Plan(M); if (p == SonPlan.Genel) { cekim = p; return; }
            var a = (p == SonPlan.RakipYakin) ? M.op : M.me; var s = Kit.W(a.gx, a.gy, 0f); CekimYer = s;
            if (p != cekim) { cekim = p; cekimBas = s; cekimKafa = SonCekim.Kafa(bantAlt); }
            var k = SonCekim.Poz(p, M.MacSonuT, s.x, s.z, cekimBas.x, cekimBas.z, cam.aspect, sevincTur, HareketAzalt, cekimKafa);
            cam.transform.localPosition = new Vector3(k.x, k.y, k.z); cam.transform.localRotation = Quaternion.Euler(k.pitch, k.yaw, 0f); cam.fieldOfView = k.fov;
        }

        void TabanSync(Match M, float dt, float hisSarsinti)
        {
            if (!tabanVar) return;
            bool kesme = M.Kesme != sonKesme && sonKesme >= 0; sonKesme = M.Kesme;
            if (kesme) { tYan = tYanV = tFov = tFovV = tutYan = tutFov = 0f; aK = aKV = 0f; }
            RalliZoomIsle(M, dt * M.zamanK, kesme);
            if (HareketAzalt || olcek <= 0f)
            {   // taban poz, tüm durum sıfır (bayrak açılınca kamera bir karede tabana oturur: hareket yok, sıçrama tek sefer)
                yan = yanV = ileri = ileriV = alcal = alcalV = darbe = darbeV = yumusak = yumusakV = sars = 0f; aK = aKV = 0f;
                Durum = M.faz == Faz.Ralli ? KameraDurum.Ralli : KameraDurum.Servis;
                DarbeKaydi(M);   // 2026-12-15: sabit/azalt kamerada darbe yok ama son vuruş kaydı sürer (tur 07c bunu bekliyor, r61'de 90 sn zaman aşımı)
                if (Sabit) Takip(M, dt * M.zamanK, W_TAKIP_SABIT, false); else Takip(M, dt * M.zamanK, W_TAKIP_AZALT); Uygula(0f); return;
            }
            Olaylar(M);
            float dtO = dt * M.zamanK;   // oyun saati (kadraj yayları)

            // Durum ve hedefler
            float hYan, hIleri, hAlcal, w;
            if (M.faz == Faz.Servis) { sayiOldu = false; aBuyuk = false; }
            if (M.faz == Faz.Servis)
            {
                Durum = KameraDurum.Servis; w = W_SERVIS;
                bool ben = M.Servisci == 0; Athlete a = M.me;   // ben atarken servisçiye, rakip atarken karşılayana (ikisinde de bana) doğru
                hYan = (a.x - Court.MID) * (ben ? SERVIS_YAN_K : RAKIP_SERVIS_YAN_K);
                hIleri = (ben ? SERVIS_ILERI : RAKIP_SERVIS_ILERI) * KUTU_ILERI; hAlcal = (ben ? SERVIS_ALCAL : RAKIP_SERVIS_ALCAL) * KUTU_ALCAL;
            }
            else if (M.faz == Faz.Ralli || !sayiOldu)
            {   // ralli; servis hatası sonrası Ara'da da ralli kadrajı sürer (sayı yok, itiş yok)
                Durum = KameraDurum.Ralli; w = W_YAN;
                hYan = ((M.me.x - Court.MID) * RALLI_OYUNCU + (M.b.x - Court.MID) * RALLI_TOP) * RALLI_YAN_K;
                float yakin = Mathf.Clamp01((M.b.y - Court.NET) / Court.NET);
                hIleri = RALLI_ILERI * KUTU_ILERI * yakin; hAlcal = 0f;
            }
            else
            {
                Durum = KameraDurum.SayiSonu; w = W_SAYI;
                float tx = kazanan == 0 ? M.me.x : sonSekmeX;
                hYan = (tx - Court.MID) * SAYI_YAN_K; hIleri = SAYI_ILERI * KUTU_ILERI; hAlcal = 0f;
            }
            float mYan = KUTU_YAN * olcek, mIleri = KUTU_ILERI * olcek, mAlcal = KUTU_ALCAL * olcek;
            hYan = Mathf.Clamp(hYan, -mYan, mYan); hIleri = Mathf.Clamp(hIleri, 0f, mIleri); hAlcal = Mathf.Clamp(hAlcal, 0f, mAlcal);
            if (kesme) { yan = hYan; ileri = hIleri; alcal = hAlcal; yanV = ileriV = alcalV = 0f; }
            yan = Yay(yan, ref yanV, hYan, w, dtO);
            ileri = Yay(ileri, ref ileriV, hIleri, Durum == KameraDurum.Ralli ? W_ILERI : w, dtO);
            alcal = Yay(alcal, ref alcalV, hAlcal, w, dtO);
            // Kritik sönüm durgundan aşmaz ama hedef koşarken hızı taşır: çıktı da kutuya kırpılır (koruma her karede kesin).
            yan = Kirp(yan, ref yanV, -mYan, mYan); ileri = Kirp(ileri, ref ileriV, 0f, mIleri); alcal = Kirp(alcal, ref alcalV, 0f, mAlcal);
            // Darbe ve sarsıntı: gerçek saat
            darbe = Yay(darbe, ref darbeV, 0f, W_DARBE, dt); yumusak = Yay(yumusak, ref yumusakV, 0f, W_YUMUSAK, dt);
            sars *= Mathf.Exp(-SARS_SONUM * dt);
            Takip(M, dtO, W_TAKIP);
            // Sayı arası yakın plan: hedef kazananın göğsü (yürürken onu izler); oyun saatiyle (ağır çekimde de yavaş).
            // Taraf değişimi kartı açıkken (Match.DegisimGoster) yakın plan biter, kamera geniş görüşe döner: kart ortada okunur.
            bool araYakin = Durum == KameraDurum.SayiSonu && kazanan >= 0 && M.faz == Faz.Ara && !M.DegisimGoster;
            if (araYakin) { var w0 = kazanan == 0 ? M.me : M.op; aHedef = Kit.W(w0.gx, w0.gy, ARA_GOGUS); }
            float hK = araYakin ? (aBuyuk ? ARA_K_BUYUK : ARA_K) * (kazanan == 1 ? ARA_UZAK : 1f) : 0f;
            aK = Yay(aK, ref aKV, hK, araYakin ? W_ARA : W_ARA_DON, dtO); if (aK < 0f) { aK = 0f; aKV = 0f; }
            Uygula(Mathf.Min(KUTU_SARS * olcek, sars + hisSarsinti * HIS_SARS_K));
        }

        void DarbeKaydi(Match M)
        {
            for (int i = 0; i < M.evN; i++)
            {
                var e = M.ev[i];
                if (e.tip == Ev.Vurus || e.tip == Ev.Servis) { SonDarbeTur = e.vurus; SonDarbeTaraf = e.taraf; SonDarbeT = Saat.T; }
            }
        }

        void Olaylar(Match M)
        {
            for (int i = 0; i < M.evN; i++)
            {
                var e = M.ev[i]; bool ben = e.taraf == 0;
                switch (e.tip)
                {
                    case Ev.Vurus: case Ev.Servis:
                    {
                        float k = (ben ? 1f : RAKIP_K) * Mathf.Clamp(e.guc, 0f, 1.2f);
                        // Tepe = genlik: kritik sönümlü yay durgundan v0 ile itilirse tepesi v0/(ω·e)'de, 1/ω anında.
                        // 2026-12-14 (sakin yayın kamerası): yalnız benim smaçım kamerayı oynatır (kısa top / slice oturması da kapalı).
                        if (ben && e.vurus == Vurus.Smac) { darbeV += DARBE_FOV * k * SMAC_K * W_DARBE * 2.71828f; sars = Mathf.Max(sars, SARS_SMAC); }
                        SonDarbeTur = e.vurus; SonDarbeTaraf = e.taraf; SonDarbeT = Saat.T;
                        break;
                    }
                    case Ev.Ace: aBuyuk = true; break;
                    case Ev.Sekme: sonSekmeX = e.x; sonSekmeY = e.y; break;
                    case Ev.Sayi: kazanan = e.taraf; sayiOldu = true; break;
                    case Ev.Yetisemedi: case Ev.Oyun: case Ev.Set: case Ev.MacSonu: aBuyuk = true; break;
                }
            }
        }

        // Taşma ölçümü: noktayı şimdiki pozla (takip payı dahil) kamera uzayına çevir, gereken yanal kayma ve yarım FOV tanjantını bul.
        float gerekYan, gerekTan; bool yanalTakip = true;
        void Nokta(Vector3 p, Vector3 kp, Quaternion ters, float tanY, float tanX, float payY = TAKIP_PAY_Y)
        {   // payY 0: yalnız yatay (öngörü noktası)
            var c = ters * (p - kp); if (c.z < .5f) return;
            float x = c.x / c.z, limX = tanX * TAKIP_PAY_X;
            if (!yanalTakip) { if (Mathf.Abs(x) > limX) gerekTan = Mathf.Max(gerekTan, Mathf.Abs(x) / (TAKIP_PAY_X * Mathf.Max(.1f, tanX / Mathf.Max(1e-4f, tanY)))); }   // sabit: yana taşma da FOV ile çözülür (kayma yok)
            else if (x > limX) gerekYan = Mathf.Max(gerekYan, (x - limX) * c.z); else if (x < -limX) gerekYan = Mathf.Min(gerekYan, (x + limX) * c.z);
            if (payY > 0f) gerekTan = Mathf.Max(gerekTan, Mathf.Abs(c.y / c.z) / payY);
        }
        void Takip(Match M, float dt, float w, bool yanal = true)
        {
            if (cam == null) return;
            yanalTakip = yanal;
            float eg = taban.egim * Mathf.Deg2Rad;
            var kp = new Vector3(yan + tYan, taban.y - ileri * Mathf.Sin(eg) - alcal, taban.z + ileri * Mathf.Cos(eg));
            var ters = Quaternion.Inverse(Quaternion.Euler(taban.egim, 0f, 0f));
            float fov = taban.fov + tFov - zFov - (darbe + yumusak), tanY = Mathf.Tan(fov * .5f * Mathf.Deg2Rad), tanX = tanY * cam.aspect;
            gerekYan = 0f; gerekTan = 0f;
            Nokta(Kit.W(M.gbx, M.gby, M.gbz), kp, ters, tanY, tanX, TOP_PAY_Y);
            if (M.faz == Faz.Ralli) Nokta(Kit.W(M.gbx + M.b.vx * ONGORU, M.gby + M.b.vy * ONGORU, Mathf.Max(0f, M.gbz + M.b.vz * ONGORU)), kp, ters, tanY, tanX, 1f);   // yay gecikmesini önden karşıla; dikeyde ekran kenarı payı (2026-12-14, r48: payY 0'da lob tepede geç yakalanıyordu, %1,25 ekran dışı kare)
            Nokta(Kit.W(M.me.gx, M.me.gy, 0f), kp, ters, tanY, tanX); Nokta(Kit.W(M.me.gx, M.me.gy, BAS), kp, ters, tanY, tanX);
            Nokta(Kit.W(M.op.gx, M.op.gy, 0f), kp, ters, tanY, tanX); Nokta(Kit.W(M.op.gx, M.op.gy, BAS), kp, ters, tanY, tanX);
            // Yanal hedef: şimdiki kayma + taşma (iki yana birden taşıyorsa kayma değil FOV çözer). Dikey: gereken FOV − şimdiki taban.
            bool tasma = Mathf.Abs(gerekYan) > 1e-4f;
            // Bekleme (2026-12-14): taşma bitince TUT_SURE boyunca kayma ve FOV yerinde kalır; top bir sonraki vuruşta aynı yana
            // dönerse kamera gidip gelmez. Sonra yavaşça merkeze döner.
            float tut = yanal ? TUT_SURE : TUT_SABIT;
            if (tasma) tutYan = tut; else tutYan -= dt;
            float hYan = !yanal ? 0f : tasma ? Mathf.Clamp(tYan + gerekYan, -TAKIP_YAN_MAX, TAKIP_YAN_MAX) : tutYan > 0f ? tYan : 0f;
            float tabanFov = taban.fov - zFov - (darbe + yumusak), tabanTan = Mathf.Tan(tabanFov * .5f * Mathf.Deg2Rad);   // uzun ralli yakınlaşması dahil: kenara gelen önce onu geri alır
            float hFov = gerekTan > tabanTan ? Mathf.Clamp(2f * Mathf.Atan(gerekTan) * Mathf.Rad2Deg - tabanFov, 0f, zFov + (yanal ? TAKIP_FOV_MAX : SABIT_FOV_MAX * taban.fov / Kadraj.FOV)) : 0f;   // 2026-12-17: tavan merceğe oranlı (Yayın 30°'de 6° açılma %20 zoom olurdu)
            if (hFov >= tFov - .05f) tutFov = tut; else { tutFov -= dt; if (tutFov > 0f) hFov = tFov; }
            float wy = tasma ? w : w * DONUS_K, wf = hFov > tFov ? w : w * DONUS_K;
            tYan = Yay(tYan, ref tYanV, hYan, wy, dt); tFov = Yay(tFov, ref tFovV, hFov, wf, dt);
        }
        public float TakipYan { get { return tYan; } }
        public float TakipFov { get { return tFov; } }

        // Kritik sönümlü yay, kapalı biçim (kare hızından bağımsız, aşma yok): x(t) = (n + (v0 + ω·n)·t)·e^(−ωt), n = x − hedef.
        static float Yay(float x, ref float v, float hedef, float w, float dt)
        {
            float n = x - hedef, e = Mathf.Exp(-w * dt), t = (v + w * n) * dt;
            v = (v - w * t) * e; return hedef + (n + t) * e;
        }

        static float Kirp(float x, ref float v, float a, float b) { if (x < a) { v = 0f; return a; } if (x > b) { v = 0f; return b; } return x; }

        void Uygula(float sr)
        {
            float eg = taban.egim * Mathf.Deg2Rad, sn = Mathf.Sin(eg), cs = Mathf.Cos(eg);
            float fov = taban.fov + tFov - zFov - Mathf.Clamp(darbe + yumusak, 0f, KUTU_FOV * olcek);
            float sx = 0f, sy = 0f;
            if (sr > 0f) { float t = Saat.T; sx = Mathf.Sin(t * 53f) * sr; sy = Mathf.Sin(t * 41f + 1.3f) * sr; }   // rastgele değil sinüs (ayırma yok)
            var cp = new Vector3(yan + tYan + sx, taban.y - ileri * sn - alcal + sy, taban.z + ileri * cs);
            var rot = Quaternion.Euler(taban.egim, 0f, 0f);
            if (aK > 1e-4f)
            {   // yakın plan: kazanana doğru. 2026-12-13 ekran turu r43: yalnız konum kayınca uzak kazanan ekranın tepesinde kalıp
                // büyüyor, sahnenin ortası boş görünüyordu. Bakış da kazanana ARA_BAK × aK oranında döner (aK .2'de yolun %40'ı).
                cp += (aHedef - cp) * aK; var bak = aHedef - cp;
                if (bak.sqrMagnitude > 1f) rot = Quaternion.Slerp(rot, Quaternion.LookRotation(bak), Mathf.Min(1f, aK * ARA_BAK));
            }
            cam.transform.localPosition = cp;
            cam.transform.localRotation = rot;
            cam.fieldOfView = fov;
        }
    }
}
