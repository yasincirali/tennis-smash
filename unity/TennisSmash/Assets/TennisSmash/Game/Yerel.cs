// Yerel iOS köprüsü (2026-12-09): titreşim. Her olay üç kanal kuralının (ses + titreşim + görsel) eksik kanalıydı; His.cs
// türü seçer, burası Plugins/iOS/TenisYerel.mm'e iletir. iOS dışında (Editor, Linux ekran turu) köprü yoktur: TitresimYok kalır,
// böylece DllImport hiç çözülmez. Aynı darbe türü aynı karede iki kez gelirse (vuruş + mükemmel) ikincisi yutulur: üst üste
// binen iki darbe elde tek, bulanık bir titreme olarak okunur.
using UnityEngine;
#if UNITY_IOS && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

namespace TennisSmash.Game
{
    public static class Yerel
    {
#if UNITY_IOS && !UNITY_EDITOR
        [DllImport("__Internal")] static extern void TenisTitresimHazirla();
        [DllImport("__Internal")] static extern void TenisTitresim(int tur);
        sealed class IosTitresim : ITitresim
        {
            int sonKare = -1; Tit sonTur;
            public void Titret(Tit t)
            {
                int k = Time.frameCount;
                if (k == sonKare && t <= sonTur) return;   // aynı karede yalnız daha güçlü olan geçer
                sonKare = k; sonTur = t; TenisTitresim((int)t);
            }
        }
        public static ITitresim Titresim() { TenisTitresimHazirla(); return new IosTitresim(); }
        [DllImport("__Internal")] static extern float TenisEkranUzunPt();
        static float ptK = -1f; static int ptKBoy = -1;
        // Piksel/pt, UIKit'in nokta boyundan (TenisYerel.mm notu). Okunamazsa ya da akla yatkın değilse (1x–4x dışı) 0: Hud.Pt dpi'a düşer.
        public static float PikselPt()
        {
            int boy = Mathf.Max(Screen.width, Screen.height);
            if (boy != ptKBoy) { ptKBoy = boy; float u = TenisEkranUzunPt(); float k = u > 1f ? boy / u : 0f; ptK = k >= 1f && k <= 4.01f ? k : 0f; }
            return ptK;
        }
#else
        public static ITitresim Titresim() { return new TitresimYok(); }
        public static float PikselPt() { return 0f; }
#endif
    }
}
