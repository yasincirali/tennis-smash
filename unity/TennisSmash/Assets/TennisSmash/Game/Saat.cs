// Görünüm saati (2026-12-18, tanıtım videosu çekimi). Oyun gerçek süreyle akar (Time.unscaledDeltaTime; ağır çekimi Core kendi
// saatine uygular). Video çekiminde (VideoTuru, -tsvideo) kareler Time.captureFramerate ile 1/30 sn'ye kilitlenir, ama
// unscaledDeltaTime gerçek saatte kalır: yazılım GL yavaş olduğundan maç videoda 5 kat hızlı akıyordu (r1: unscaled_dt 0,19).
// Sabit açıkken saat kareye kilitli Time.deltaTime/Time.time olur. Normal oyunda Sabit hep false: davranış değişmez.
using UnityEngine;

namespace TennisSmash.Game
{
    internal static class Saat
    {
        internal static bool Sabit;
        internal static float Dt { get { return Sabit ? Time.deltaTime : Time.unscaledDeltaTime; } }
        internal static float T { get { return Sabit ? Time.time : Time.unscaledTime; } }
    }
}
