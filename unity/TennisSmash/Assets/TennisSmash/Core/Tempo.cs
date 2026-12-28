// Rakip temposu (2026-12-28, yasin: "kazanma kaybetme oranlarını oyuncunun oyunda tutulacağı şekilde güncelle bunun için birdie deki
// araştırmaları kullanabilirsin"). Kaybedince sıradaki rakip yavaşlar, kazandıkça hızlanır; oyun bunu maç sonunda açıkça yazar.
// Neden (simülasyon, bot maçları, gerçek oyuncu verisi yok): ilk galibiyet desteği ilk galibiyette birden bitiyordu; yeni oyuncu botu
// ilk maçı %85, ikinciyi %32 kazanıyor, 25 maçta %54'ü en az beş maç üst üste kaybediyordu. İyi oynayan bot ise hemen her maçı alıyordu.
// Birdie araştırması: üç kayıptan sonra bir haftada bırakma %5,1, iki kayıptan sonra gelen galibiyette %2,6–2,7 (EA, 36,9 milyon maç).
// Kurallar:
//  • Tek sayı: tempo. 0 = rakip kendi hızında, eksi = yavaş, artı = daha sert. Yeni oyuncu ILK'ten başlar (eski desteğin gücü).
//  • Kayıp: bir kademe iner, üst üste ikinci kayıptan sonra iki kademe (artıdayken KAYIP_ARTI, en çok 0'a).
//    Galibiyet: eksideyken bir kademe çıkar; 0 ve üstünde ancak üst üste SERI_SERT galibiyetten sonra.
//  • Sınır zorluğa göre (ALT): Yardımlı'da en çok dört, Yarı yardımlı'da üç, Pro'da tek kademe yavaş. Artı yön üçünde de aynı.
//    Yarı −2 ve Pro 0 iken 25 maçta beş maçlık kayıp serisi Yarı'da yeni botta %10, Pro'da orta botta %50 idi; −3 ve −1 ile %3 ve %8.
//    Pro −2 denendi: orta bot %62 kazanıyor, Pro Yarı'dan ayrılmıyor.
//  • Rakibin tipi, taktiği, kesme ve kısa top eğilimi değişmez; hücumu en çok HUCUM_EK artar (Kesici Topçu'ya dönmesin).
//  • Sayı ve zar kayırması yok: yalnız rakibin hızı, hatası, tepkisi, servisi ve hücumu maç başlamadan ayarlanır, maç içinde değişmez.
//  • Dünya turu ve özel kupalar. Arkadaş maçı, canlı maç ve antrenman hiç kullanmaz (iki taraf eşit).
//  • Yarıda bırakılan maç tempoyu değiştirmez. Kayıt Kariyer.Kaydet içinde ("h="); iCloud'da öndeki kayıttan gelir.
// Ölçüm: tool/unity_test/TempoTest.cs (kapı) ve başlığındaki tablo.
using System;

namespace TennisSmash.Core
{
    public static class Tempo
    {
        public const int ILK = -3, UST = 4, SERI_SERT = 3, KAYIP_ARTI = 2;
        public static readonly int[] ALT = { -4, -3, -1 };   // Kip sırası: Yardımlı, Yarı yardımlı, Pro
        // Eksi yön: kademe ILK'te eski "ilk galibiyet desteği"nin gücü (hata ×1,9, hız −1, tepki +,08, servis ×,7), arası doğrusal.
        public const float YAVAS_HATA = .3f, YAVAS_HIZ = 1f / 3f, YAVAS_TEPKI = .08f / 3f, YAVAS_SERVIS = .1f, HIZ_ALT = 3.6f;
        // Artı yön, kademe başına: rakip daha çok saldırır, daha iyi servis atar, topu daha sık açık köşeye oynar (toplam en çok KOSE_UST)
        // ve biraz daha az hata yapar. Hız ve tepki aynı kalır: yasin'in kuralı "finaller 3-4 dakikayı aşmasın"; hızlı ve hatasız rakip
        // ralliyi uzatıyor. Denenen (iyi bot, kazanma % / final %90 dk; destekli eski hâl 95 / 4,45): hata + hız + tepki 92 / 4,8,
        // yalnız hücum ve servis 95,5 / 4,35 (zorlaşmıyor), hücum + köşe 95 / 4,1–4,2, hücum + köşe + hata 93 / 4,4 (seçilen).
        public const float SERT_HUCUM = .42f, HUCUM_EK = .3f, HUCUM_UST = .95f, SERT_SERVIS = .15f, SERVIS_UST = 1.1f, SERT_HATA = .035f, SERT_KOSE = .12f, KOSE_UST = .85f;

        // Bu zorlukta gerçekten uygulanan tempo.
        public static int Gecerli(int tempo, Kip kip) { return Math.Max(ALT[(int)kip], Math.Min(UST, tempo)); }
        // seri: bu maç dahil üst üste galibiyet (+) ya da kayıp (−).
        public static int Sonra(int tempo, int seri, bool kazandi)
        {
            if (kazandi) return tempo < 0 ? tempo + 1 : seri >= SERI_SERT ? Math.Min(UST, tempo + 1) : tempo;
            return tempo > 0 ? Math.Max(0, tempo - KAYIP_ARTI) : Math.Max(ALT[0], tempo - (seri <= -2 ? 2 : 1));
        }
        // Rakibin kopyası; tempo 0'da kendisi.
        public static Style Uygula(Style ham, int tempo, Kip kip)
        {
            int t = Gecerli(tempo, kip); if (t == 0) return ham; var s = ham.Clone();
            if (t < 0)
            {
                float k = -t; s.hata *= 1f + YAVAS_HATA * k; s.hiz = Math.Max(HIZ_ALT, s.hiz - YAVAS_HIZ * k); s.tepki += YAVAS_TEPKI * k; s.servis *= 1f - YAVAS_SERVIS * k;
                return s;
            }
            s.hucum = Math.Max(s.hucum, Math.Min(HUCUM_UST, Math.Min(s.hucum + HUCUM_EK, s.hucum * (1f + SERT_HUCUM * t)))); s.servis = Math.Max(s.servis, Math.Min(SERVIS_UST, s.servis * (1f + SERT_SERVIS * t)));
            s.hata *= 1f - SERT_HATA * t; s.kose += Math.Max(0f, Math.Min(SERT_KOSE * t, KOSE_UST - Match.KOSE_TABAN - s.hucum * Match.KOSE_HUCUM - s.kose));
            return s;
        }

        // ---------- oyuncuya söylenen ----------
        // Ana ekranda rakibin ipucu yerine (tempo 0'da boş) ve ilk maçın başında.
        public static string Durum(int tempo, Kip kip)
        {
            int t = Gecerli(tempo, kip);
            return t < 0 ? Dil.T("Rakip şimdilik yavaş. Sen kazandıkça hızlanacak.") : t > 0 ? Dil.T("Kazandıkça rakip sertleşiyor.") : "";
        }
        // Maç sonu kartında tek satır; söylenecek değişiklik yoksa boş.
        public static string MacSonu(int once, int sonra, int seri, Kip kip)
        {
            int a = Gecerli(once, kip), b = Gecerli(sonra, kip);
            if (seri < 0)
            {
                // Zor kademede yardım sınıra dayandıysa: kolay kademe Ayarlar'da, seçim oyuncunun.
                if (kip != Kip.Yardimli && b == ALT[(int)kip] && seri <= -3) return Dil.F(kip == Kip.Pro ? "Üst üste {0} kayıp. Ayarlar'da Yarı yardımlı da var." : "Üst üste {0} kayıp. Ayarlar'da Yardımlı da var.", -seri);
                return b < 0 ? Dil.T("Sıradaki rakip yavaş oynayacak. Sen kazandıkça hızlanacak.") : b < a ? Dil.T("Sıradaki rakip daha az sert oynayacak.") : "";
            }
            if (b < 0) return Dil.T("Rakipler şimdilik yavaş. Sen kazandıkça hızlanıyorlar.");
            if (a < 0) return Dil.T("Artık rakipler kendi hızında oynayacak.");
            if (b > a) return Dil.F("Üst üste {0} galibiyet. Sıradaki rakip daha sert oynayacak.", seri);
            if (b == UST && kip != Kip.Pro && seri % 5 == 0) return Dil.F("Üst üste {0} galibiyet. Ayarlar'da daha zoru var, orada Top ödülü de artar.", seri);
            return "";
        }
    }
}
