// Dokunma + fare → SwipeInput. Birdie GameRoot.ReadInput / SwipeVec anlamıyla aynı (2026-12-08), birim 2026-12-10'da değişti:
//  • Konumlar iOS noktası (pt = 1/163 inç; Hud.Pt ile aynı dönüşüm: dpi okunamazsa ekran yüksekliği 852 pt), y aşağı.
//    Neden (2026-12-10, yasin TestFlight 1: "tek parmakla rahat kontrol"): önceki "referans piksel" ekran yüksekliğine
//    bağlıydı; aynı parmak yolu iPad'de kısa, küçük telefonda uzun sayılıyordu. Nokta parmağın gerçek yoluna yakındır;
//    Core eşikleri (VurusTablo: drop < 70 pt, slice dy > 30 pt, sert > 2,1 pt/ms …) bu birimdedir.
//  • dx, dy ve hız son PENCERE_MS (90 ms) örneklerinden (parmağın kalkıştaki hareketi; yavaş başlayıp hızlanan kaydırma hızlı
//    sayılır). Sağlamlık (2026-12-10): parmak kalkmadan önce durursa son 90 ms neredeyse sıfır yol verir ve uzun bir kaydırma
//    "yavaş/dokunma" sanılırdı. Bu yüzden pencere yolu DURMA_YOL'dan kısaysa yön tüm hareketten (kalkış − basış) alınır ve
//    hız en az tüm hareketin ortalama hızının ORT_HIZ_K katıdır.
//  • dist: basıştan kalkışa düz yol (pt); TAP_YOL'dan kısa ve TAP_MS'den kısa basış = dokunma. Uzun basılı tutup kıpırdatmadan
//    bırakmak da dokunmadır (güvenli vuruş); TAP_MS yalnız hızlı dokunmayı "kısa drop" ile karıştırmamak için yol eşiğini
//    gevşetir: çok kısa sürede (≤ TAP_MS) TAP_YOL_HIZLI'ya kadar kayan parmak da dokunmadır (titrek başparmak).
//  • ms: basıştan kalkışa süre (Core bilgi olarak taşır).
// Kalkışta GameRoot match.SwipeShot(sw) çağırır (servis de oradan geçer). Pro kipinde elle koşu (RunTo) TODO: Birdie'de
// sürükleme koşudur (GameRoot ~1061), tenis için hangi hareketin koşu, hangisinin vuruş olduğu tasarım kararı bekliyor.
//  • Erken tanıma (2026-12-11, yasin: "swipe hareketlerimin birebir anında gecikme olmadan oyuncunun yapabilmesi"): vuruş artık
//    parmağın kalkmasını beklemez. Hızlı bir kaydırma (pencere hızı ≥ ERKEN_HIZ) ERKEN_YOL'u geçip yavaşlamaya başladığı an
//    (hız tepe değerinin ERKEN_DUSUS katına indi: savurmanın sonu) ya da ERKEN_UZUN yolu aştığı an tamamlanmış sayılır;
//    parmak ekrandayken Birakti olur ve o dokunuşun kalkışı yok sayılır. Kazanç tipik bir kaydırmada 60–150 ms.
//    Yavaş hareketler (drop, lob) ve dokunma bilerek kalkışı bekler: türleri yolun tamamından okunur. Tepe hız beklendiği için
//    sert vuruş (hız eşiği) erken kesilip topspin sanılmaz.
// Karede ayırma yok: örnekler sabit halka tamponda.
using TennisSmash.Core;
using UnityEngine;

namespace TennisSmash.Game
{
    public class Girdi
    {
        public const float PENCERE_MS = 90f, TAP_YOL = 20f, TAP_YOL_HIZLI = 28f, TAP_MS = 120f, DURMA_YOL = 8f, ORT_HIZ_K = .8f;
        public const float ERKEN_YOL = 48f, ERKEN_HIZ = .9f, ERKEN_DUSUS = .85f, ERKEN_UZUN = 130f;
        const int N = 64;
        readonly Vector3[] iz = new Vector3[N]; int bas, say;   // (x pt, y pt, ms)
        Vector2 p0; float t0, tepe; bool basili, atildi; int parmak = -1;

        public bool Basti { get; private set; }
        public bool Birakti { get; private set; }
        public SwipeInput Son;   // Birakti true iken geçerli
        public Vector2 BasisEkran { get; private set; }   // son basışın ekran pikseli (y yukarı): HUD düğmesi sınaması

        // Parmak izi okuma (2026-12-13, IzView): basıştan beri örnekler (en çok N), pt ve y aşağı. Ayırma yok.
        public int IzSayisi { get { return say; } }
        public Vector2 IzNokta(int k) { var p = iz[(bas + Mathf.Clamp(k, 0, Mathf.Max(0, say - 1))) % N]; return new Vector2(p.x, p.y); }
        public bool Basili { get { return basili; } }

        // Piksel → pt (Hud.Pt'nin tersi).
        static float PtK { get { float d = Screen.dpi; return d > 1f ? 163f / d : 852f / Mathf.Max(1, Screen.height); } }
        static Vector2 PtPos(Vector2 s) { float k = PtK; return new Vector2(s.x * k, (Screen.height - s.y) * k); }

        public void Oku()
        {
            Basti = Birakti = false;
            bool down = false, held = false, up = false; Vector2 pos = Vector2.zero;
            if (Input.touchCount > 0)
            {
                for (int i = 0; i < Input.touchCount; i++)
                {
                    var t = Input.GetTouch(i);
                    if (parmak < 0 && t.phase == TouchPhase.Began) { parmak = t.fingerId; pos = t.position; down = true; break; }
                    if (t.fingerId != parmak) continue;
                    pos = t.position;
                    if (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled) { up = true; parmak = -1; } else held = true;
                    break;
                }
            }
            else
            {
                if (parmak >= 0) { parmak = -1; if (basili) { up = true; pos = Input.mousePosition; } }   // dokunuş izsiz kayboldu
                else { pos = Input.mousePosition; down = Input.GetMouseButtonDown(0); up = Input.GetMouseButtonUp(0); held = Input.GetMouseButton(0) && !down; }
            }
            float now = Time.unscaledTime * 1000f; var q = PtPos(pos);
            if (down) { BasisEkran = pos; basili = true; atildi = false; tepe = 0f; p0 = q; t0 = now; say = 0; Ekle(q, now); Basti = true; }
            else if (held && basili)
            {
                Ekle(q, now);
                if (!atildi)
                {
                    float far = Vector2.Distance(q, p0), dx, dy, sp; Vektor(out dx, out dy, out sp); if (sp > tepe) tepe = sp; Yon(ref dx, ref dy, q);
                    if ((far >= ERKEN_YOL && sp >= ERKEN_HIZ && sp < tepe * ERKEN_DUSUS) || far >= ERKEN_UZUN)
                    {
                        float sure = Mathf.Max(1f, now - t0);
                        Son = new SwipeInput { dx = dx, dy = dy, speed = Mathf.Max(tepe, ORT_HIZ_K * far / Mathf.Max(16f, sure)), dist = far, ms = sure, tap = false };
                        Birakti = true; atildi = true;
                    }
                }
            }
            else if (up && basili && atildi) basili = false;   // erken tanınan kaydırmanın kalkışı: ikinci vuruş üretmez
            else if (up && basili)
            {
                basili = false; Ekle(q, now);
                float far = Vector2.Distance(q, p0), sure = Mathf.Max(1f, now - t0), dx, dy, sp; Vektor(out dx, out dy, out sp);
                if (Mathf.Sqrt(dx * dx + dy * dy) < DURMA_YOL && far >= TAP_YOL) { dx = q.x - p0.x; dy = q.y - p0.y; }   // durup bırakılan kaydırma
                else Yon(ref dx, ref dy, q);
                sp = Mathf.Max(sp, ORT_HIZ_K * far / Mathf.Max(16f, sure));
                bool tap = far < TAP_YOL || (sure <= TAP_MS && far < TAP_YOL_HIZLI);
                Son = new SwipeInput { dx = dx, dy = dy, speed = sp, dist = far, ms = sure, tap = tap };
                Birakti = true;
            }
        }

        // Kaydırma yönü iki vektörün yarı yarıya karışımı (2026-12-12, vuruş taraması bulgu 8, yasin: "aynı koşulda aynı şekilde
        // vurabileceğimi bilmem gerekir"): son 90 ms penceresi tek başına başparmağın bitişteki yayını taşıyordu, aynı jest ±5° oynayıp
        // topu ~0,5 m başka yere atıyordu. Basış → şimdiki nokta doğrusu jestin niyetini taşır. Boy pencereden kalır (eşikler pt cinsinden).
        void Yon(ref float dx, ref float dy, Vector2 q)
        {
            float pl = Mathf.Sqrt(dx * dx + dy * dy); var t = q - p0; float tl = t.magnitude;
            if (pl < 1e-3f || tl < 1e-3f) return;
            float ux = .5f * dx / pl + .5f * t.x / tl, uy = .5f * dy / pl + .5f * t.y / tl, ul = Mathf.Sqrt(ux * ux + uy * uy);
            if (ul < 1e-3f) return;
            dx = ux / ul * pl; dy = uy / ul * pl;
        }

        void Ekle(Vector2 q, float ms)
        {
            int i = (bas + say) % N; if (say == N) bas = (bas + 1) % N; else say++;   // dolunca en eskinin yerine yazılır
            iz[i] = new Vector3(q.x, q.y, ms);
        }

        // Son örneğe göre PENCERE_MS içindeki en eski örnekten vektör (Birdie SwipeVec).
        void Vektor(out float dx, out float dy, out float sp)
        {
            dx = dy = sp = 0; if (say == 0) return;
            var son = iz[(bas + say - 1) % N]; var a = son;
            for (int k = 0; k < say; k++) { var p = iz[(bas + k) % N]; if (son.z - p.z <= PENCERE_MS) { a = p; break; } }
            float dt = Mathf.Max(16f, son.z - a.z); dx = son.x - a.x; dy = son.y - a.y; sp = Mathf.Sqrt(dx * dx + dy * dy) / dt;
        }
    }
}
