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
        [DllImport("__Internal")] static extern void TenisDarbe(int stil, float siddet);
        sealed class IosTitresim : ITitresim
        {
            int sonKare = -1; Tit sonTur;
            public void Titret(Tit t)
            {
                int k = Time.frameCount;
                if (k == sonKare && t <= sonTur) return;   // aynı karede yalnız daha güçlü olan geçer
                sonKare = k; sonTur = t; TenisTitresim((int)t);
            }
            // Vuruş darbesi (2026-12-28): aynı karede daha güçlü bir darbe geçtiyse yutulur (kural Titret ile aynı).
            public void Vur(Darbe d, float siddet)
            {
                int k = Time.frameCount; Tit t = d == Darbe.Agir || d == Darbe.Kati ? Tit.Guclu : d == Darbe.Orta ? Tit.Orta : Tit.Hafif;
                if (k == sonKare && t <= sonTur) return;
                sonKare = k; sonTur = t; TenisDarbe((int)d, Mathf.Clamp01(siddet));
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
        [DllImport("__Internal")] static extern float TenisYaziOlcek();
        [DllImport("__Internal")] static extern int TenisHareketAzalt();
        static float SistemYazi() { return TenisYaziOlcek(); }
        static bool SistemHareket() { return TenisHareketAzalt() == 1; }
#else
        public static ITitresim Titresim() { return new TitresimYok(); }
        public static float PikselPt() { return 0f; }
        static float SistemYazi() { return 1f; }
        static bool SistemHareket() { return false; }
#endif
        // Telefonun erişilebilirlik ayarları (2026-12-26): yazı boyu (1 = varsayılan) ve Hareketi azalt. Açılışta ve oyuna her dönüşte
        // okunur (oyuncu ayarı değiştirip geri gelebilir), karede okunmaz. Zorla alanları yalnız ekran turu içindir.
        internal static float YaziZorla; internal static bool HareketZorla;
        public static float Yazi { get; private set; } = 1f;
        public static bool Hareket { get; private set; }
        // Dönen: bir şey değişti mi (menü açıksa yeniden kurulsun).
        public static bool AyarOku()
        {
            float y = YaziZorla > 0f ? YaziZorla : SistemYazi(); bool h = HareketZorla || SistemHareket();
            if (y <= 0f) y = 1f; if (Mathf.Approximately(y, Yazi) && h == Hareket) return false; Yazi = y; Hareket = h; return true;
        }
    }
}
