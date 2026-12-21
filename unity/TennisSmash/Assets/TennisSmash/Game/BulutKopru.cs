// iCloud köprüsü (2026-12-20, yol haritası madde 9): Plugins/iOS/TenisBulut.mm'e ince katman. iOS dışında (Editor, Linux ekran
// turu, bot) köprü yoktur: Hazir hep false kalır, DllImport hiç çözülmez ve oyun yalnız yerel kayıtla çalışır.
// Hazir = imza profili iCloud anahtar-değer yetkisini taşıyor (synchronize YES). Yetki gelene kadar false: oyun eskisi gibi çalışır.
#if UNITY_IOS && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

namespace TennisSmash.Game
{
    public static class BulutKopru
    {
        public static bool Hazir { get; private set; }
        static bool basladi;
#if UNITY_IOS && !UNITY_EDITOR
        [DllImport("__Internal")] static extern int TenisBulutBasla();
        [DllImport("__Internal")] static extern string TenisBulutOku(string anahtar);
        [DllImport("__Internal")] static extern void TenisBulutYaz(string anahtar, string deger);
        [DllImport("__Internal")] static extern int TenisBulutDegisti();
        public static void Basla() { if (basladi) return; basladi = true; try { Hazir = TenisBulutBasla() != 0; } catch (System.Exception) { Hazir = false; } }
        public static string Oku(string anahtar) { if (!Hazir) return null; try { return TenisBulutOku(anahtar); } catch (System.Exception) { return null; } }
        public static void Yaz(string anahtar, string deger) { if (!Hazir) return; try { TenisBulutYaz(anahtar, deger); } catch (System.Exception) { } }
        public static bool Degisti() { if (!Hazir) return false; try { return TenisBulutDegisti() != 0; } catch (System.Exception) { return false; } }
#else
        public static void Basla() { basladi = true; Hazir = false; }
        public static string Oku(string anahtar) { return null; }
        public static void Yaz(string anahtar, string deger) { }
        public static bool Degisti() { return false; }
#endif
    }
}
