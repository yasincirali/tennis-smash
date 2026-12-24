// Soluma (2026-12-24, yasin: "Yorgunluk da dinamiklere eklenmeli ralli uzadıkça nefes azalmalı"; kural Core/Nefes.cs). İki oyuncu aynı kodu
// kullanır, ek katman ya da parça yok: klip örneklendikten sonra göğüs (kollar ve baş onunla), iki köprücük ve baş birlikte solur.
//  • Tempo dinçken ~0,35 Hz (dakikada 21), nefes bitince ~0,95 Hz (57; ağır eforda 50–60). Soluk alma döngünün %40'ı.
//  • Yoğunluk SOLUMA_BAS'ın altında başlar ve artar: göğüs açılır kapanır, omuzlar kalkar, gövde öne düşer (yorgun oyuncu eğilir).
//  • Vuruş, hazırlık ve servis pozlarında ağırlık 0: raket topa Core'un temas noktasında değer. Sevinç ve üzüntüde de 0. Koşarken az.
// İçten geçme: göğse bağlı kol ve raket göğüsle döner; ölçüm Game/NefesTuru.cs (IctenOlc, solumalı ve solumasız aynı ralli).
using TennisSmash.Core;
using UnityEngine;

namespace TennisSmash.Game
{
    public partial class SporcuView
    {
        public const float SOLUMA_BAS = .85f, SOLUK_HZ0 = .35f, SOLUK_HZ1 = .95f, SOLUK_AL = .4f, SOLUK_GOGUS = 7f, SOLUK_OMUZ = 13f, SOLUK_EGIL = 13f, SOLUK_KOSU = .45f;
        // Genlik (2026-12-24, ekran turu r263): ilk değerler (göğüs 4,5°, omuz 5°) oyun kamerasında 1–2 pt kalıyordu, seçilmiyordu.
        public static bool SolumaKapali;   // yalnız ekran turu: aynı an solumasız
        float solukFaz, solukW, solukGuc; Transform kopL, kopR; bool kopArandi;
        // His okur: bu karede soluk alma (1) ya da verme (2) başladı; güç 0..1.
        public int SolukOlay { get; private set; }
        public float SolukGuc { get { return solukGuc; } }
        public static float Soluma(float nefes) { return Mathf.Clamp01((SOLUMA_BAS - nefes) / SOLUMA_BAS); }

        void Soluk(Match M, float dt, float sur, bool serbest)
        {
            SolukOlay = 0; if (dt <= 0f) return;
            solukGuc += ((M.Antrenman ? 0f : Soluma(M.Nefes(taraf))) - solukGuc) * (1f - Mathf.Exp(-3f * dt));
            float once = solukFaz; solukFaz += Mathf.Lerp(SOLUK_HZ0, SOLUK_HZ1, solukGuc) * dt;
            if (solukFaz >= 1f) { solukFaz -= 1f; SolukOlay = 1; } else if (once < SOLUK_AL && solukFaz >= SOLUK_AL) SolukOlay = 2;
            float hedef = serbest && !SolumaKapali ? Mathf.Lerp(1f, SOLUK_KOSU, Mathf.Clamp01((sur - .5f) / 2.5f)) : 0f;
            solukW += (hedef - solukW) * (1f - Mathf.Exp((hedef < solukW ? -18f : -6f) * dt));   // vuruşa girerken hızlı bırakır
            float g = solukGuc * solukW; if (g < .01f) return;
            KemikBul(); if (!kopArandi) { kopArandi = true; kopL = Bul("clavicle_l"); kopR = Bul("clavicle_r"); }
            // s: 0 boş, 1 dolu ciğer; alış ve veriş yumuşak.
            float s = solukFaz < SOLUK_AL ? Duz(0f, SOLUK_AL, solukFaz) : 1f - Duz(SOLUK_AL, 1f, solukFaz);
            if (gogus != null) gogus.rotation = Quaternion.AngleAxis(g * (SOLUK_EGIL - SOLUK_GOGUS * 2f * s), transform.right) * gogus.rotation;
            Omuz(kopL, ustL, g * SOLUK_OMUZ * s); Omuz(kopR, ustR, g * SOLUK_OMUZ * s);
        }
        static void Omuz(Transform kop, Transform ust, float aci)
        {
            if (kop == null || ust == null) return; Vector3 d = ust.position - kop.position, e = Vector3.Cross(d, Vector3.up); if (e.sqrMagnitude < 1e-8f) return;
            kop.rotation = Quaternion.AngleAxis(aci, e.normalized) * kop.rotation;
        }
    }
}
