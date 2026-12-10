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
//  · Karede ayırma yok: yaylar float alan, olaylar Core'un sabit tamponundan okunur. Ek kamera / render texture yok.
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
        public const float RALLI_OYUNCU = .6f, RALLI_TOP = .4f, RALLI_YAN_K = .12f, RALLI_ILERI = .55f;
        // Yay açısal frekansları (rad/sn, kritik sönüm; 1/ω ≈ tepki süresi): servis 2,2 (yavaş süzülme), ralli yanal 3 (topu
        // kovalamaz, izler), ileri 2, sayı sonu 2,5 (ARA_SURE 1,15 sn içinde ~%75'e varır).
        public const float W_SERVIS = 2.2f, W_YAN = 3f, W_ILERI = 2f, W_SAYI = 2.5f;
        // Darbe: tepe FOV daralması = DARBE_FOV × güç × tür çarpanı; ω 16 → tepe ~60 ms'de, ~0,3 sn'de söner. Kısa top / slice ayrı,
        // yavaş yay (ω 5, tepe ~0,2 sn): yumuşak oturma. Rakibin vuruşu ×0,45 (bilgi verir, dikkat çalmaz).
        public const float DARBE_FOV = 2.2f, W_DARBE = 16f, W_YUMUSAK = 5f, SMAC_K = 1.8f, SERT_K = 1.3f, YUMUSAK_FOV = .9f, RAKIP_K = .45f;
        // Sarsıntı (m, gerçek saatle e^(−12t) söner): smaç .06, sert vuruş .03, ace .05 (yalnız benim vuruşlarım). His.Sarsinti
        // (mükemmel vuruş, oyun, maç) üstüne eklenir; toplam kutu × ölçekle kırpılır.
        public const float SARS_SMAC = .06f, SARS_SERT = .03f, SARS_ACE = .05f, SARS_SONUM = 12f;
        // Sayı sonu: hedefe doğru yanal (sapmanın %15'i) + tam ileri itiş.
        public const float SAYI_YAN_K = .15f, SAYI_ILERI = 1f;

        const string ANAHTAR = "ts_hareket_azalt";
        static int azalt = -1;   // -1: henüz okunmadı

        // Hareketi azalt: tek anahtar. Okuma ilk erişimde bir kez (PlayerPrefs ana iş parçacığında, Awake'ten sonra güvenli).
        public static bool HareketAzalt
        {
            get { if (azalt < 0) azalt = PlayerPrefs.GetInt(ANAHTAR, 0) == 1 ? 1 : 0; return azalt == 1; }
        }
        public static void HareketAzaltAyarla(bool acik)
        {
            azalt = acik ? 1 : 0; PlayerPrefs.SetInt(ANAHTAR, azalt); PlayerPrefs.Save(); His.hareketAzalt = acik;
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
        public float SonDarbeT { get; private set; } = -9f;   // Time.unscaledTime

        public static Kamera Kur(Camera c) { var k = c.gameObject.AddComponent<Kamera>(); k.cam = c; return k; }

        // Kadrajla'dan (ekran değişince): yeni taban ve koruma ölçeği. Yaylar sıfırlanmaz, yeni ölçeğe kırpılır.
        public void Taban(KadrajSonuc k, float korumaOlcek)
        {
            taban = k; olcek = HareketAzalt ? 0f : Mathf.Clamp01(korumaOlcek); tabanVar = true;
            Uygula(0f);
        }

        public void Sync(Match M, float dt, float hisSarsinti)
        {
            if (!tabanVar) return;
            if (HareketAzalt || olcek <= 0f)
            {   // taban poz, tüm durum sıfır (bayrak açılınca kamera bir karede tabana oturur: hareket yok, sıçrama tek sefer)
                yan = yanV = ileri = ileriV = alcal = alcalV = darbe = darbeV = yumusak = yumusakV = sars = 0f;
                Durum = M.faz == Faz.Ralli ? KameraDurum.Ralli : KameraDurum.Servis;
                Uygula(0f); return;
            }
            Olaylar(M);
            float dtO = dt * M.zamanK;   // oyun saati (kadraj yayları)

            // Durum ve hedefler
            float hYan, hIleri, hAlcal, w;
            if (M.faz == Faz.Servis) sayiOldu = false;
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
            yan = Yay(yan, ref yanV, hYan, w, dtO);
            ileri = Yay(ileri, ref ileriV, hIleri, Durum == KameraDurum.Ralli ? W_ILERI : w, dtO);
            alcal = Yay(alcal, ref alcalV, hAlcal, w, dtO);
            // Kritik sönüm durgundan aşmaz ama hedef koşarken hızı taşır: çıktı da kutuya kırpılır (koruma her karede kesin).
            yan = Kirp(yan, ref yanV, -mYan, mYan); ileri = Kirp(ileri, ref ileriV, 0f, mIleri); alcal = Kirp(alcal, ref alcalV, 0f, mAlcal);
            // Darbe ve sarsıntı: gerçek saat
            darbe = Yay(darbe, ref darbeV, 0f, W_DARBE, dt); yumusak = Yay(yumusak, ref yumusakV, 0f, W_YUMUSAK, dt);
            sars *= Mathf.Exp(-SARS_SONUM * dt);
            Uygula(Mathf.Min(KUTU_SARS * olcek, sars + hisSarsinti));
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
                        bool yumusakTur = e.vurus == Vurus.Kisa || e.vurus == Vurus.Slice;
                        float k = (ben ? 1f : RAKIP_K) * Mathf.Clamp(e.guc, 0f, 1.2f);
                        // Tepe = genlik: kritik sönümlü yay durgundan v0 ile itilirse tepesi v0/(ω·e)'de, 1/ω anında.
                        if (yumusakTur) yumusakV += YUMUSAK_FOV * (ben ? 1f : RAKIP_K) * W_YUMUSAK * 2.71828f;
                        else darbeV += DARBE_FOV * k * (e.vurus == Vurus.Smac ? SMAC_K : e.vurus == Vurus.Sert ? SERT_K : 1f) * W_DARBE * 2.71828f;
                        if (ben && e.vurus == Vurus.Smac) sars = Mathf.Max(sars, SARS_SMAC);
                        else if (ben && e.vurus == Vurus.Sert) sars = Mathf.Max(sars, SARS_SERT);
                        SonDarbeTur = e.vurus; SonDarbeTaraf = e.taraf; SonDarbeT = Time.unscaledTime;
                        break;
                    }
                    case Ev.Ace: if (ben) sars = Mathf.Max(sars, SARS_ACE); break;
                    case Ev.Sekme: sonSekmeX = e.x; sonSekmeY = e.y; break;
                    case Ev.Sayi: kazanan = e.taraf; sayiOldu = true; break;
                }
            }
        }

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
            float fov = taban.fov - Mathf.Clamp(darbe + yumusak, 0f, KUTU_FOV * olcek);
            float sx = 0f, sy = 0f;
            if (sr > 0f) { float t = Time.unscaledTime; sx = Mathf.Sin(t * 53f) * sr; sy = Mathf.Sin(t * 41f + 1.3f) * sr; }   // rastgele değil sinüs (ayırma yok)
            cam.transform.localPosition = new Vector3(yan + sx, taban.y - ileri * sn - alcal + sy, taban.z + ileri * cs);
            cam.transform.localRotation = Quaternion.Euler(taban.egim, 0f, 0f);
            cam.fieldOfView = fov;
        }
    }
}
