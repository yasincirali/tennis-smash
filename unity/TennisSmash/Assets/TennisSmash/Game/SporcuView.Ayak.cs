// Basan ayak yerde kalır (2026-12-28, yasin: "adımlamalar ... süper gerçekçi olmasını istiyorum"). Yalnız görünüm.
// Ölçüm (oyunun kendi koduyla 32 dk bot maçı, kare kare): düz ve sabit hızda basan ayak zaten duruyordu (0,1 m/s), ama maçta hız ve yön hep değişir:
// kalkış, fren, çapraz gidiş ve vuruşa yerleşme sırasında 2,5 m/s üstünde koşan oyuncunun en yavaş ayağı ortalama 2,5 m/s kayıyor, çaprazda 4 cm yere
// giriyordu. Klip karışımı her yön ve hız için ayrı ayrı doğru olamaz; gerçek ayak ise bastığı yere kilitlidir.
// Kural: parmak ucu (ball) yere inince bulunduğu yer kilitlenir; klip ayağı kaldırana kadar bacak iki kemikli çözümle oraya uzanır (diz yönü klipten),
// kalkan ayak KILIT_BIRAK sn'de klibine döner. Fark KILIT_EN'i geçerse ayak sürünmez, o kadar geride kalır (kısa sürtünme). Yere giren ayak yukarı alınır.
using UnityEngine;

namespace TennisSmash.Game
{
    public partial class SporcuView
    {
        const float KILIT_BAS = .030f, KILIT_KALK = .048f, KILIT_EN = .45f, KILIT_BIRAK = .07f;   // m, m, m, sn
        struct AyakKilit { public Transform uyluk, baldir, bilek, uc; public bool basili; public Vector3 yer, fark, fark0, ac; public float sure, adim; }
        const float ADIM_ESIK = .08f, ADIM_BEKLE = .1f, ADIM_SN = .17f, ADIM_YUK = .045f;   // yerinde düzeltme adımı
        AyakKilit kilitL, kilitR; bool kilitArandi; float kilitZemin;
        void AyakKilitle(float dt, bool sifirla)
        {
            if (!kilitArandi)
            {
                kilitArandi = true; kilitL = Kilit("_l"); kilitR = Kilit("_r");
                kilitZemin = .02f;   // Olc: hazır duruşta ball kemiği zeminden 2 cm yukarıda
            }
            if (kilitL.uc == null || kilitR.uc == null) return;
            if (sifirla) { kilitL.basili = kilitR.basili = false; kilitL.fark = kilitR.fark = Vector3.zero; }
            if (sifirla) kilitL.adim = kilitR.adim = 0f;
            TabanAc(dt, sifirla);
            Kilitle(ref kilitL, dt, kilitR.adim > 0f); Kilitle(ref kilitR, dt, kilitL.adim > 0f);
        }
        // Vuruşta taban: koşu ve vuruş bacakları karışırken ya da kilitli ayağın yanına basınca iki ayak aynı noktada toplanıyor, alçak topta oyuncu ayakları
        // bitişik, dizleri açık çömeliyordu. Gerçekte alçak topa geniş tabanla inilir: ayaklar TABAN'dan yakınsa kalça ekseninde açılır. Basan ayak kaymaz;
        // havadaki ayak açık yere iner, ikisi de basıyorsa biri küçük bir adımla açılır.
        const float TABAN_AL = .46f, TABAN_DIK = .28f, TABAN_Y0 = .66f, TABAN_Y1 = .86f; float tabanW, tabanS;   // ayak arası (alçakta, dikken) ve kalça yüksekliği, m
        void TabanAc(float dt, bool sifirla)
        {
            Vector3 l = kilitL.uyluk.position, r = kilitR.uyluk.position, R = Duzlem(r - l), d = Duzlem(kilitR.uc.position - kilitL.uc.position); float zem = transform.parent != null ? transform.parent.position.y : 0f, s = 0f;
            float en = Mathf.Lerp(TABAN_AL, TABAN_DIK, Mathf.InverseLerp(TABAN_Y0, TABAN_Y1, (l.y + r.y) * .5f - zem)); if (R.sqrMagnitude < 1e-6f) R = transform.right; R.Normalize();
            if (d.sqrMagnitude < en * en) { float yan = Vector3.Dot(d, R); s = Mathf.Sqrt(Mathf.Max(0f, en * en - d.sqrMagnitude + yan * yan)) - yan; }
            tabanS = sifirla ? 0f : tabanS + (s * tabanW - tabanS) * (1f - Mathf.Exp(-dt / .04f)); kilitR.ac = R * (tabanS * .5f); kilitL.ac = -kilitR.ac;
        }
        AyakKilit Kilit(string y) { return new AyakKilit { uyluk = Bul("thigh" + y), baldir = Bul("calf" + y), bilek = Bul("foot" + y), uc = Bul("ball" + y) }; }
        void Kilitle(ref AyakKilit k, float dt, bool otekiAdimda)
        {
            if (k.uyluk == null || k.baldir == null || k.bilek == null) return;
            Vector3 p = k.uc.position + k.ac; float zem = transform.parent != null ? transform.parent.position.y : 0f, h = p.y - zem - kilitZemin;
            float yuk = 0f;
            if (k.adim > 0f)
            {   // düzeltme adımı: ayak kalkar, klipteki yerine basar
                k.adim += dt; float u = Mathf.Clamp01(k.adim / ADIM_SN); k.fark = k.fark0 * (1f - Duz(0f, 1f, u)); yuk = ADIM_YUK * Mathf.Sin(Mathf.PI * u);
                if (u >= 1f) { k.adim = 0f; k.basili = false; }
            }
            if (k.adim <= 0f)
            {
                if (k.basili ? h > KILIT_KALK : h < KILIT_BAS)
                {
                    if (!k.basili) { k.yer = Duzlem(p) + k.fark; k.sure = 0f; }   // indiği yer: sönmekte olan farkla birlikte (sıçrama yok)
                    k.basili = !k.basili;
                }
                if (k.basili)
                {
                    k.sure += dt; k.fark = Vector3.ClampMagnitude(k.yer - Duzlem(p), KILIT_EN); k.yer = Duzlem(p) + k.fark;
                    // Duruş değişince (vuruştan beklemeye geçiş) ayak eski yerinde kalıp dizler içe çökmesin: sırayla küçük bir adımla yerine basar.
                    if ((ayakW < .5f || tabanW > .5f) && k.sure > ADIM_BEKLE && !otekiAdimda && k.fark.magnitude > ADIM_ESIK) { k.adim = 1e-4f; k.fark0 = k.fark; }
                }
                else k.fark *= Mathf.Exp(-dt / KILIT_BIRAK);
            }
            Vector3 d = k.fark + k.ac; d.y = yuk + (h < 0f ? -h : 0f);
            if (d.sqrMagnitude > 1e-6f) ElKaydir(k.uyluk, k.baldir, k.bilek, d);
        }
    }
}
