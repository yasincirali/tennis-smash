// Görev defteri (2026-12-19, yasin: yol haritası "Hepsini yap paralelde", 1. madde: "Görev defteri ve Game Center: süresi
// dolmayan hedefler ve sıralama"). Saf C#; kalıcılık metni Game katmanında (Kayit) PlayerPrefs'e yazılır.
// Kurallar:
//  • Süre yok (yasin kalıcı kuralı: "süreli teklif ya da kaçırılınca giden ödül yok"). Görevin günü, haftası, sayacı sıfırlayan
//    bir şeyi yok. Hedefe ulaşılan görevin ödülü oyuncu Görev defterinde "Al"a basana kadar bekler; beklerken sayaç işlemeye
//    devam eder (sonraki kademeye sayılır, hiçbir şey boşa gitmez).
//  • Dokuz zincir, her birinde üç kademe. Defterde her zincirin yalnız sıradaki kademesi görünür (dokuz satır, kısa liste).
//    Üçüncü kademe alınınca zincir "Tamamlandı" olur.
//  • Sayaçlar birikimlidir ve maçtan gelir: maç bitince (ödülle aynı an) ya da maçtan çıkınca / yeniden başlatınca o maçın
//    becerileri (ace, mükemmel, file, smaç, uzun ralli, break) yazılır; çıkılan maç "oynandı" ve "kazanıldı" sayılmaz (maç
//    sonu ödülüyle aynı kural). Antrenman sayılmaz (skor ve ödül yok).
//  • Maç, galibiyet ve kupa sayaçları ilk açılışta mevcut kayıttan başlar (Tohum): eski oyuncu da yaptığının hakkını alır.
//  • Ödül yalnız Top'tur, XP yok: seviye eğrisi (BotMac 6. bölüm) yalnız maçla ilerler. Kademe ödülleri 60 / 150 / 300 Top:
//    ilki bir galibiyet kadar, sonuncusu dört beş galibiyet kadar. Dokuz zincirin tamamı 9 × 510 = 4590 Top (bugünkü beş
//    yeteneği doldurmanın 7000 Top'unun altında; yetenek kademeleri seviye kapılı kaldığı için güç parayla öne alınmaz).
//  • Hedefler bot ölçümüyle seçildi (BotMac "Görev defteri"): her zincirin ilk kademesi ilk 3 günde (8–10 maç, yol haritası
//    madde 4) çoğunlukla gelir; üçüncü kademeler aylar sürer. Gerçek oyuncu verisi yok, telefonda denenmedi.
//  • Game Center (Game/OyunMerkezi.cs): her zincir bir başarımdır, ilerleme yüzdesi üçüncü kademeye göre gönderilir.
// Yeni zincir = BURADA sona eklenir (kayıt sırayla tutulur, araya eklenmez) + Dil.cs EN satırı + BotMac kontrol satırı +
// App Store Connect'te aynı kimlikle başarım (YAPMAN_GEREKENLER.md "Game Center").
using System;

namespace TennisSmash.Core
{
    public enum GorevTur { Mac, Galibiyet, Ace, Mukemmel, File, Smac, UzunRalli, Break, Kupa }

    public struct GorevTanim
    {
        public GorevTur tur; public string kalip, simge, basarim; public int[] hedef;
        public GorevTanim(GorevTur tur, string kalip, string simge, string basarim, params int[] hedef) { this.tur = tur; this.kalip = kalip; this.simge = simge; this.basarim = basarim; this.hedef = hedef; }
    }

    public class Gorev
    {
        public const int KADEME = 3;
        public static readonly int[] ODUL = { 60, 150, 300 };
        // Hedefler (2026-12-19, ilk bot ölçümü 60 kariyer maçı, BotMac 9. bölüm): ilk denemede mükemmel 25/150/500 ve uzun ralli
        // 1/10/30 yirmi maçta bitiyordu (bot maç başına ~25 mükemmel, ~1,5 uzun ralli alıyor), smaç 3/15/50 ve file 5/30/100 ise
        // 60 maçta ikinci kademeye varmıyordu (bot 60 maçta 4 smaç sayısı aldı). Bot insan değil: gerçek oyuncu verisi gelince
        // yeniden bakılır (tahmin, telefonda denenmedi).
        // kalip: oyuncuya görünen hedef cümlesi, {0} = hedef sayısı (Dil.F; EN "tekil|çoğul"). Sıra = kayıt sırası.
        public static readonly GorevTanim[] T = {
            new GorevTanim(GorevTur.Mac, "{0} maç oyna", "simge_raket", "ts_gorev_mac", 5, 25, 100),
            new GorevTanim(GorevTur.Galibiyet, "{0} maç kazan", "simge_kupa", "ts_gorev_galibiyet", 3, 15, 50),
            new GorevTanim(GorevTur.Ace, "{0} ace at", "simge_servis", "ts_gorev_ace", 5, 25, 100),
            new GorevTanim(GorevTur.Mukemmel, "{0} mükemmel vuruş yap", "simge_yildiz", "ts_gorev_mukemmel", 50, 300, 1000),
            new GorevTanim(GorevTur.File, "Filede {0} sayı al", "simge_file", "ts_gorev_file", 5, 20, 60),
            new GorevTanim(GorevTur.Smac, "Smaçla {0} sayı al", "simge_yukari", "ts_gorev_smac", 2, 10, 30),
            new GorevTanim(GorevTur.UzunRalli, "{0} uzun ralli kazan", "simge_top_dikis", "ts_gorev_uzun_ralli", 3, 20, 60),
            new GorevTanim(GorevTur.Break, "Rakibin servisini {0} kez kır", "simge_forehand", "ts_gorev_break", 3, 15, 50),
            new GorevTanim(GorevTur.Kupa, "{0} kupa kazan", "simge_defne", "ts_gorev_kupa", 1, 4, 12),
        };
        public static int N { get { return T.Length; } }

        public readonly int[] sayac = new int[T.Length];   // birikimli sayaç (zincir başına)
        public readonly int[] alinan = new int[T.Length];  // ödülü alınmış kademe sayısı (0..KADEME)
        public int enUzunRalli;                             // Game Center "En uzun ralli" tablosu (kariyer maçlarında, vuruş sayısı)

        public bool Tamam(int i) { return alinan[i] >= KADEME; }
        public int Hedef(int i) { return T[i].hedef[Math.Min(alinan[i], KADEME - 1)]; }
        public int Odul(int i) { return ODUL[Math.Min(alinan[i], KADEME - 1)]; }
        public bool Hazir(int i) { return !Tamam(i) && sayac[i] >= Hedef(i); }
        public int HazirAdet { get { int n = 0; for (int i = 0; i < T.Length; i++) if (Hazir(i)) n++; return n; } }
        public int TamamAdet { get { int n = 0; for (int i = 0; i < T.Length; i++) if (Tamam(i)) n++; return n; } }
        // Defter satırındaki çubuk: sıradaki kademeye (bir önceki kademenin hedefinden değil, sıfırdan; sayaç birikimli).
        public float Oran(int i) { return Tamam(i) ? 1f : Math.Min(1f, sayac[i] / (float)Hedef(i)); }
        // Game Center başarım yüzdesi: üçüncü kademeye göre (0..100). Ödülü alınmamış olsa da sayaç kadar ilerler.
        public double Yuzde(int i) { return Math.Min(100.0, 100.0 * sayac[i] / T[i].hedef[KADEME - 1]); }

        // Ödülü al: Top bakiyeye yazılır, zincir sıradaki kademeye geçer. Hazır değilse 0 (bir kez basmak bir kez verir).
        public int Al(int i, Ilerleme I)
        {
            if (i < 0 || i >= T.Length || !Hazir(i)) return 0;
            int t = Odul(i); I.top += t; alinan[i]++; return t;
        }

        // Bir maçın sayaçları. bitti: maç sonuna kadar oynandı (maç ve galibiyet ancak o zaman sayılır). kupa: bu maçla kupa alındı.
        // Dönen: bu maçla yeni hazır olan görev sayısı (maç sonu panelinde tek satır).
        public int MacEkle(Match m, bool bitti, bool kazandi, bool kupa)
        {
            int once = HazirAdet; if (m.enUzunRalli > enUzunRalli) enUzunRalli = m.enUzunRalli;
            Ekle(GorevTur.Ace, m.ace[0]); Ekle(GorevTur.Mukemmel, m.mukemmelBen); Ekle(GorevTur.File, m.fileKazandi[0]);
            Ekle(GorevTur.Smac, m.smacSayi[0]); Ekle(GorevTur.UzunRalli, m.uzunRalliKazanilan[0]); Ekle(GorevTur.Break, m.servisKirdi[0]);
            if (bitti) { Ekle(GorevTur.Mac, 1); if (kazandi) Ekle(GorevTur.Galibiyet, 1); if (kupa) Ekle(GorevTur.Kupa, 1); }
            return Math.Max(0, HazirAdet - once);
        }
        public void Ekle(GorevTur tur, int n)
        {
            if (n <= 0) return;
            for (int i = 0; i < T.Length; i++) if (T[i].tur == tur) sayac[i] = (int)Math.Min(int.MaxValue / 2L, (long)sayac[i] + n);
        }
        // İlk açılış (kayıtta görev yok): oynanmış maç, galibiyet ve kupa mevcut ilerlemeden gelir.
        public void Tohum(int mac, int galibiyet, int kupa)
        {
            for (int i = 0; i < T.Length; i++)
            {
                if (T[i].tur == GorevTur.Mac) sayac[i] = Math.Max(sayac[i], mac);
                else if (T[i].tur == GorevTur.Galibiyet) sayac[i] = Math.Max(sayac[i], galibiyet);
                else if (T[i].tur == GorevTur.Kupa) sayac[i] = Math.Max(sayac[i], kupa);
            }
        }

        // Kalıcılık: "1;s0,s1,…;a0,a1,…;enUzunRalli". Eksik alan 0 kalır (zincir sona eklenince eski kayıt okunur); bozuk sayı atlanır.
        // Bilinmeyen sürüm ya da boş metin false döner, durum değişmez (Kayit o zaman Tohum çağırır).
        public string Kaydet() { return "1;" + string.Join(",", Array.ConvertAll(sayac, v => v.ToString())) + ";" + string.Join(",", Array.ConvertAll(alinan, v => v.ToString())) + ";" + enUzunRalli; }
        public bool Yukle(string s)
        {
            if (string.IsNullOrEmpty(s)) return false;
            string[] p = s.Split(';'); if (p.Length < 3 || p[0] != "1") return false;
            string[] a = p[1].Split(','), b = p[2].Split(','); int v;
            for (int i = 0; i < T.Length; i++)
            {
                if (i < a.Length && int.TryParse(a[i], out v)) sayac[i] = Math.Max(0, v);
                if (i < b.Length && int.TryParse(b[i], out v)) alinan[i] = Math.Max(0, Math.Min(KADEME, v));
            }
            if (p.Length >= 4 && int.TryParse(p[3], out v)) enUzunRalli = Math.Max(0, v);
            return true;
        }
    }
}
