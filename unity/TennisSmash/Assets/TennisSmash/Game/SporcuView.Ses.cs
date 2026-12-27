// Ayak sesi için yere basma anı (2026-12-26, His.Adimlar). Kemikten okunur, klibe ve poza dokunmaz: ayak ucu kalktıktan sonra yere
// indiği karede bir kez doğru verir. Böylece adım sesi hızdan tahmin edilmez, görünen ayakla aynı karede duyulur.
using UnityEngine;

namespace TennisSmash.Game
{
    public partial class SporcuView
    {
        const float ADIM_KALK = .045f, ADIM_BAS = .02f; Transform sesL, sesR; bool sesBakildi, havaL, havaR; float zeminL = float.NaN, zeminR = float.NaN;
        // Bu karede yere basan ayak sayısı (0, 1, 2). Zemin payı: ayak ucunun görülen en alçak yeri; yavaşça yükselir (poz değişince uyar).
        public int AyakBasti(float dt)
        {
            if (!sesBakildi) { sesBakildi = true; sesL = Bul("ball_l"); sesR = Bul("ball_r"); }
            if (sesL == null || sesR == null) return 0;
            return Basti(sesL.position.y, ref zeminL, ref havaL, dt) + Basti(sesR.position.y, ref zeminR, ref havaR, dt);
        }
        static int Basti(float y, ref float zemin, ref bool hava, float dt)
        {
            zemin = float.IsNaN(zemin) || y < zemin ? y : zemin + .02f * dt; float h = y - zemin;
            if (h > ADIM_KALK) { hava = true; return 0; }
            if (hava && h < ADIM_BAS) { hava = false; return 1; }
            return 0;
        }
    }
}
