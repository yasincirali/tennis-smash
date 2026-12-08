// Dokunma + fare → SwipeInput. Birdie GameRoot.ReadInput / SwipeVec anlamıyla aynı (2026-12-08):
//  • Konumlar "referans piksel": ekran yüksekliği 640 birim (Ref = 640 / Screen.height), y aşağı; böylece Core'daki eşikler
//    (SwipeTur: dy > 30, dist < 60, hız .45 / .5 / 1.5 px/ms) cihaz çözünürlüğünden ve DPI'dan bağımsız.
//  • dx, dy ve hız son 90 ms'lik örneklerden (parmağın kalkıştaki hareketi; yavaş başlayıp hızlanan kaydırma hızlı sayılır).
//  • dist: basıştan kalkışa toplam yol; 24 birimden kısa = dokunma (tap).
// Kalkışta GameRoot match.SwipeShot(sw) çağırır (servis de oradan geçer). Pro kipinde elle koşu (RunTo) TODO: Birdie'de
// sürükleme koşudur (GameRoot ~1061), tenis için hangi hareketin koşu, hangisinin vuruş olduğu tasarım kararı bekliyor.
// Karede ayırma yok: örnekler sabit halka tamponda.
using TennisSmash.Core;
using UnityEngine;

namespace TennisSmash.Game
{
    public class Girdi
    {
        public const float REF_YUKSEKLIK = 640f, PENCERE_MS = 90f, TAP_YOL = 24f;
        const int N = 64;
        readonly Vector3[] iz = new Vector3[N]; int bas, say;   // (x, y, ms)
        Vector2 p0; bool basili; int parmak = -1;

        public bool Basti { get; private set; }
        public bool Birakti { get; private set; }
        public SwipeInput Son;   // Birakti true iken geçerli

        static float Ref { get { return REF_YUKSEKLIK / Mathf.Max(1, Screen.height); } }
        static Vector2 RefPos(Vector2 s) { return new Vector2(s.x * Ref, (Screen.height - s.y) * Ref); }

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
            float now = Time.unscaledTime * 1000f; var q = RefPos(pos);
            if (down) { basili = true; p0 = q; say = 0; Ekle(q, now); Basti = true; }
            else if (held && basili) Ekle(q, now);
            else if (up && basili)
            {
                basili = false; Ekle(q, now);
                float far = Vector2.Distance(q, p0), dx, dy, sp; Vektor(out dx, out dy, out sp);
                Son = new SwipeInput { dx = dx, dy = dy, speed = sp, dist = far, tap = far < TAP_YOL };
                Birakti = true;
            }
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
