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
#else
        public static ITitresim Titresim() { return new TitresimYok(); }
#endif
    }
}
