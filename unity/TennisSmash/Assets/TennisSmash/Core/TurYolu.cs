// Tur yolu (2026-12-22, yasin: "ikinci, üçüncü fazları bulunan geliştirmelerin hepsini de tamamla"; yol haritası madde 12
// "Kalıcı tur yolu: ücretsiz basamaklar, süresi dolmaz"). Rakiplerdeki sezon geçişinin süresiz hali. Saf C#.
// Neden ayrı ekran değil: oyunda zaten seviye yolu (Gelişim yolu ekranı), Görev defteri ve İlk adımlar var; dördüncü bir ödül
// listesi aynı şeyin ikizi olurdu. Bu yüzden seviye yolu Tur yolu oldu: aynı ekran, aynı XP, tek çizgi. Eklenen iki şey:
//  • Ara ödül: 5. seviyeden sonra her seviyenin tam ortasında bir Top ödülü (geç seviyeler ~10 maç sürer, arada boşluk vardı).
//  • Şampiyon basamakları: 30. seviyeden sonra yol bitmez; her SAMPIYON_XP'de bir basamak, sonu yok. İlk on basamağın çiftleri
//    Tur şampiyonu takımının parçalarını verir (Core/Katalog.cs, satılmaz, güç vermez).
// Kurallar:
//  • Süre, sezon, gün yok ("süreli teklif ya da kaçırılınca giden ödül yok"). Hazır ödül oyuncu "Topla"ya basana kadar bekler;
//    basamak toplam XP'den hesaplanır, bu yüzden eski oyuncu geçtiği bütün basamakların ödülünü bir kerede toplar.
//  • Ücretli basamak yok. Ödül yalnız Top ve görünüm; XP yok (seviye eğrisi değişmez).
//  • Kayıt tek sayıdır: toplanan basamak sayısı (basamaklar sırayla geçilir). iCloud'da büyüğü alınır.
// Ölçü (tool/unity_test/YolTest.cs): 30. seviyeye kadar ara ödüllerin toplamı maç gelirinin ~%4'ü. Telefonda denenmedi.
using System;

namespace TennisSmash.Core
{
    public class TurYolu
    {
        public const int ILK_SEVIYE = 5;                                   // ara ödül bu seviyeden başlar
        public const int ARA_N = Ilerleme.SEVIYE_MAX - ILK_SEVIYE;         // 5..29 arası her seviyede bir ara ödül
        public const int SAMPIYON_XP = Ilerleme.XP_TAVAN, SAMPIYON_TOP = 250, SAMPIYON_PARCA_TOP = 100;
        public const int PARCA_ARA = 2;                                    // çift şampiyon basamakları parça verir
        // Tur şampiyonu takımının geliş sırası: bant, ayakkabı, şort, raket, forma (en görünen parça en sonda).
        public static readonly int[] PARCA = { Katalog.TUR_ILK + 4, Katalog.TUR_ILK + 3, Katalog.TUR_ILK + 1, Katalog.TUR_ILK + 2, Katalog.TUR_ILK };

        // n. seviyenin başladığı toplam XP.
        public static int SeviyeBasi(int n) { int t = 0; for (int s = 1; s < n && s < Ilerleme.SEVIYE_MAX; s++) t += Ilerleme.SeviyeXp(s); return t; }
        public static bool Sampiyon(int adim) { return adim >= ARA_N; }
        public static int SampiyonNo(int adim) { return adim - ARA_N + 1; }          // 1, 2, 3 …
        public static int AraSeviye(int adim) { return ILK_SEVIYE + adim; }          // ara ödülün seviyesi (n ile n+1 arası)
        // Basamağın istediği toplam XP.
        public static int Esik(int adim)
        {
            if (!Sampiyon(adim)) { int n = AraSeviye(adim); return SeviyeBasi(n) + Ilerleme.SeviyeXp(n) / 2; }
            return SeviyeBasi(Ilerleme.SEVIYE_MAX) + SampiyonNo(adim) * SAMPIYON_XP;
        }
        // Bu XP ile geçilmiş basamak sayısı.
        public static int Gecilen(int xp)
        {
            int a = 0; while (a < ARA_N && xp >= Esik(a)) a++;
            int bas = SeviyeBasi(Ilerleme.SEVIYE_MAX);
            return a < ARA_N || xp < bas ? a : ARA_N + (xp - bas) / SAMPIYON_XP;
        }
        // Basamağın verdiği parça (-1 = yok) ve Top.
        public static int Parca(int adim)
        {
            if (!Sampiyon(adim)) return -1; int m = SampiyonNo(adim);
            return m % PARCA_ARA == 0 && m / PARCA_ARA <= PARCA.Length ? PARCA[m / PARCA_ARA - 1] : -1;
        }
        public static int Top(int adim)
        {
            if (Sampiyon(adim)) return Parca(adim) >= 0 ? SAMPIYON_PARCA_TOP : SAMPIYON_TOP;
            int n = AraSeviye(adim); return n < 10 ? 50 : n < 20 ? 70 : 100;
        }
        // Parçanın geldiği şampiyon basamağı (kartta "Şampiyon 4"); yoldan gelmiyorsa 0.
        public static int ParcaSampiyon(int parca) { for (int i = 0; i < PARCA.Length; i++) if (PARCA[i] == parca) return (i + 1) * PARCA_ARA; return 0; }

        public int alinan;   // toplanan basamak sayısı
        public int Hazir(int xp) { return Math.Max(0, Gecilen(xp) - alinan); }
        public void HazirToplam(int xp, out int top, out int parca)
        { top = parca = 0; int g = Gecilen(xp); for (int a = alinan; a < g; a++) { top += Top(a); if (Parca(a) >= 0) parca++; } }
        // Hazır basamakların hepsini toplar: Top bakiyeye, parçalar ver() ile (sahiplik Game/Kayit'ta). Dönen: verilen Top.
        public int Topla(Ilerleme I, Action<int> ver)
        {
            int g = Gecilen(I.xp), t = 0;
            for (; alinan < g; alinan++) { t += Top(alinan); int p = Parca(alinan); if (p >= 0 && ver != null) ver(p); }
            I.top += t; return t;
        }

        // Kalıcılık: "1;alinan". Boş ya da bilinmeyen sürüm false (oyuncu geçtiği basamakları toplar).
        public string Kaydet() { return "1;" + alinan; }
        public bool Yukle(string s)
        {
            if (string.IsNullOrEmpty(s)) return false; var p = s.Split(';'); int v;
            if (p.Length < 2 || p[0] != "1" || !int.TryParse(p[1], out v)) return false;
            alinan = Math.Max(0, v); return true;
        }
        public static string Birlestir(string a, string b)
        {
            var x = new TurYolu(); var y = new TurYolu(); bool vx = x.Yukle(a), vy = y.Yukle(b);
            if (!vx && !vy) return ""; x.alinan = Math.Max(x.alinan, y.alinan); return x.Kaydet();
        }
    }
}
