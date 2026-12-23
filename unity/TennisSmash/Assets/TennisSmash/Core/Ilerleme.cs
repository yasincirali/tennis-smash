// Oyuncu ilerlemesi: seviye (XP), oyun parası ("Top") ve beş yetenek. Saf C#; kalıcılık metni Game katmanında PlayerPrefs'e yazılır.
// Neden (2026-12-10, yasin: "customize ekranı gelmeli, karakterimizin tipini geliştirebilmeliyiz, yetenek setini de kazandıkça
// geliştirmeliyiz"; seçimi "A B A": beş yetenek çubuğu; "level tenis coin kazanımı ve level kazanımı dinamiklerini de kur").
// Kurallar:
//  • Seviye ve Top ayrı sistemlerdir (Birdie kararı, yasin 2026-11-01: seviye kapısı parayla aşılmaz). XP yalnız maç oynayarak
//    gelir. Top hem maçtan gelir hem (ileride) satılır; görünüm parçaları Top'la alınır.
//  • Güç yalnız yetenekten gelir ve her kademe bir seviye kapısına bağlıdır: Top satın alan oyuncu seviyesinin izin verdiği
//    kademenin üstüne çıkamaz (ödeyen kazanır olmaz). Görünüm parçaları güç vermez.
//  • Kademe etkisi küçük ve ölçülüdür (BotMac/IlerlemeTest: beş yetenek de tam iken orta rakibe karşı kazanma oranı en çok
//    ~+25 puan artar); rakipler ilerledikçe zaten güçlenir (Tur yapısı, sonraki adım).
// Yeni kural = burada değişiklik + tool/unity_test/IlerlemeTest.cs satırı.
using System;

namespace TennisSmash.Core
{
    public enum Yetenek { Servis, Forehand, Backhand, Ayak, File }

    // Bir maçın getirdiği ödül: görünüm satır satır gösterir (kalem adı + XP + Top), toplamı Ilerleme.Uygula yazar.
    public struct MacOdul
    {
        public bool kazandi, gununIlki;
        public int sayi, ace, mukemmel, uzunRalli;        // kazanılan sayı, ace, mükemmel vuruş, en uzun ralli
        public int xp, top;                                // toplam
        public int xpMac, xpSayi, xpBeceri, topMac, topSayi, topBeceri, topGun;   // kalemler
        public int topZorluk; public Kip kip;              // zorluk payı (2026-12-22): top'a dahil, ayrı satırda gösterilir
        public int seviyeOnce, seviyeSonra, topSeviye;     // Uygula doldurur: seviye atlandıysa ödül Top'u
        public int uzunRalliSayi, topUzunRalli;            // kazanılan uzun ralli sayısı ve Top'u: sayı anında yazıldı, top'a dahil DEĞİL
    }

    public class Ilerleme
    {
        public const int YETENEK_N = 5, KADEME_MAX = 5, SEVIYE_MAX = 30;
        // Seviye eğrisi: n → n+1 için 150 + 90·(n−1) XP. Bir setlik maç ~110–190 XP getirir (bot ölçümü, BotMac 6. bölüm): ilk
        // seviye ilk maçta, 5. seviye ~8 maçta, 10. seviye ~30 maçta. İlk deneme (100 + 60) ile 10. seviye 16 maçta geliyordu.
        // 2026-12-22 (yasin: "level dizaynı"): eğri 16. seviyeden sonra 1.500 XP'de düzleşir (XP_TAVAN). Eskiden 29 → 30 tek başına
        // 2.670 XP (~18 maç) istiyordu ve 30. seviye ~270 maçtı; şimdi her geç seviye ~10 maç, 30. seviye ~220 maç. Seviye toplam
        // XP'den hesaplandığı için eski oyuncu bu değişiklikle yalnız ilerler, hiç geri gitmez.
        public const int XP_TAVAN = 1500;
        public static int SeviyeXp(int seviye) { return Math.Min(XP_TAVAN, 150 + 90 * (seviye - 1)); }
        // Maç XP'si: oynamak 40, kazanmak +60; kazanılan sayı başına 2; beceri: ace 3, mükemmel 1 (en çok 20), 8+ vuruşluk ralli 10.
        public const int XP_OYNA = 40, XP_KAZAN = 60, XP_SAYI = 2, XP_ACE = 3, XP_MUKEMMEL = 1, XP_MUKEMMEL_MAX = 20, XP_RALLI = 10;
        // Maç Top'u: kaybeden de kazanır (20) ki kötü gün boş geçmesin; kazanan 60. Sayı başına 1, ace 2, mükemmel 1 (en çok 15),
        // uzun ralli 5. Günün ilk galibiyeti +50 (günlük dönüş nedeni; süreli baskı değil, kaçınca ceza yok).
        public const int TOP_OYNA = 20, TOP_KAZAN = 60, TOP_SAYI = 1, TOP_ACE = 2, TOP_MUKEMMEL = 1, TOP_MUKEMMEL_MAX = 15, TOP_RALLI = 5, TOP_GUN = 50;
        public const int RALLI_ESIK = 8;
        // Uzun ralli ödülü (2026-12-17, yasin: "10 vuruşu geçen rallilerde ... sayıyı alana ekstra ödül"; "kaçırılınca giden ödül yok"):
        // Match.UZUN_RALLI'yi geçen ve benim kazandığım her sayı +5 Top. Sayı biter bitmez UzunRalliOdul ile bakiyeye yazılır, maçtan
        // çıkılsa da kalır (maç sonu ödülü çıkışta verilmez; bu ekranda gösterilen ödül kaybolmasın diye ayrı). Yalnız Top, XP yok:
        // seviye eğrisi (BotMac 6. bölüm) değişmesin. Tutar bir sayılık ödülün (1) beş katı, maç başına ödülün (≥20) altında.
        public const int TOP_UZUN_RALLI = 5;
        // Tavan (2026-12-17, yasin: "+5 en çok 3"): maçta en çok 3 uzun ralli ödüllenir (en çok 15 Top); dördüncüden sonra sayı
        // yine yazılır, kamera ve uğultu sürer, yalnız Top ve banttaki ödül satırı gelmez.
        public const int UZUN_RALLI_ODUL_MAX = 3;
        public static int UzunOdulluAdet(int kazanilan) { return Math.Min(Math.Max(0, kazanilan), UZUN_RALLI_ODUL_MAX); }
        public int UzunRalliOdul(int adet) { if (adet <= 0) return 0; int t = adet * TOP_UZUN_RALLI; top += t; return t; }
        // 2026-12-22: beşin katı seviyeler kilometre taşı (+100 Top); her seviyede ayrıca bir parça ya da yetenek kademesi açılır
        // (Core/Katalog.cs, KatalogTest denetler).
        public const int SEVIYE_TAS = 100;
        public static int SeviyeOdulu(int yeniSeviye) { return 40 + 10 * yeniSeviye + (yeniSeviye % 5 == 0 ? SEVIYE_TAS : 0); }
        // Zorluk Top payı (2026-12-22, top kazanımı): zor kipte oynayana maç Top'u (maç + sayı + beceri) %25 / %50 fazla. XP aynı
        // (seviye hızı kipten bağımsız), güç satılmaz; yalnız becerinin karşılığı. Günün ilk galibiyeti ve uzun ralli bu paya girmez.
        public static readonly float[] ZORLUK_PAY = { 0f, .25f, .5f };   // Kip sırası: Yardımlı, Yarı yardımlı, Pro
        public static int ZorlukTop(Kip k, int taban) { int i = (int)k; return i <= 0 || i >= ZORLUK_PAY.Length ? 0 : (int)Math.Round(taban * ZORLUK_PAY[i]); }
        // Yetenek: kademe k → k+1 bedeli ve gereken oyuncu seviyesi (k = 1..4). Beş yeteneği tam yapmak 5 × 1400 = 7000 Top;
        // seviye kapıları 1, 3, 6, 9. Bot ölçümü: tüm yetenekler ~35–45 maçta dolar (görünüme Top harcamazsa). İlk deneme
        // (80/120/180/260, kapı 1/3/5/8) 13 maçta bitiyordu: gelişim iki oturumda tükeniyordu.
        static readonly int[] BEDEL = { 150, 250, 400, 600 }, KAPI = { 1, 3, 6, 9 };
        public static int Bedel(int kademe) { return kademe >= 1 && kademe < KADEME_MAX ? BEDEL[kademe - 1] : 0; }
        public static int Kapi(int kademe) { return kademe >= 1 && kademe < KADEME_MAX ? KAPI[kademe - 1] : int.MaxValue; }

        // Etkiler (kademe 1 = taban, her kademe aynı adım). Match bu çarpanları okur.
        public const float SERVIS_HIZ = .03f, SERVIS_SAPMA = .04f, VURUS_SAPMA = .05f, VURUS_HIZ = .015f, AYAK_HIZ = .025f, FILE_SAPMA = .07f;
        public static float Carpan(int kademe, float adim) { return 1f + adim * (Math.Max(1, Math.Min(KADEME_MAX, kademe)) - 1); }
        // Oyuncuya görünen etki cümlesi için yüzde (kademe 1'de 0).
        public static int EtkiYuzde(Yetenek y, int kademe)
        {
            float a = y == Yetenek.Servis ? SERVIS_HIZ : y == Yetenek.Ayak ? AYAK_HIZ : y == Yetenek.File ? FILE_SAPMA : VURUS_SAPMA;
            return (int)Math.Round(100f * a * (Math.Max(1, Math.Min(KADEME_MAX, kademe)) - 1));
        }

        // Günlük hediye (2026-12-12, yasin: "menü, level gelişimi, coin kazanımı, market ... geliştir"; Birdie'deki günlük hediye):
        // günde bir kez, maç oynamadan alınan küçük Top. Sabit yedili liste sırayla döner; gün kaçırmak sırayı sıfırlamaz, ceza ve
        // süre baskısı yok (yalnız "yarın yine gel" nedeni). Tutar bir maçın yarısını geçmez: ilerlemenin ana kaynağı oynamak kalır.
        public static readonly int[] HEDIYE = { 30, 40, 50, 60, 80, 100, 150 };
        public int hediyeGun, hediyeSira;                  // son alınan gün (yyyymmdd) ve listede sıradaki adım
        public bool HediyeHazir(int gun) { return gun != hediyeGun; }
        public int HediyeTutar { get { return HEDIYE[hediyeSira % HEDIYE.Length]; } }
        public int HediyeAl(int gun)
        {
            if (!HediyeHazir(gun)) return 0;
            int t = HediyeTutar; top += t; hediyeGun = gun; hediyeSira = (hediyeSira + 1) % HEDIYE.Length; return t;
        }

        // Paketten (gerçek parayla) gelen ve henüz harcanmamış Top (2026-12-22, Core/Paket.cs): top'un içindedir, yetenek almaz
        // (güç satılmaz), görünüm alırken önce o düşer. Burada kayda yazılmaz; Kayit defterden (PaketDefter.kasa) doldurur.
        public int paketTop;
        public int YetenekTop { get { return Math.Max(0, top - Math.Max(0, paketTop)); } }

        public int xp, top, mac, galibiyet, sonGun;        // xp = toplam; sonGun = günün ilk galibiyeti verilen gün (yyyymmdd)
        public readonly int[] kademe = { 1, 1, 1, 1, 1 };

        public int Seviye { get { int s = 1, k = xp; while (s < SEVIYE_MAX && k >= SeviyeXp(s)) { k -= SeviyeXp(s); s++; } return s; } }
        // Seviye içi ilerleme: (kazanılan, gereken). Son seviyede çubuk dolu.
        public void SeviyeIci(out int var, out int gerek)
        { int s = 1, k = xp; while (s < SEVIYE_MAX && k >= SeviyeXp(s)) { k -= SeviyeXp(s); s++; } gerek = SeviyeXp(s); var = s >= SEVIYE_MAX ? gerek : k; }

        public enum Durum { Alinabilir, TopYetmez, SeviyeYetmez, Tam }
        public Durum YukseltDurum(Yetenek y)
        {
            int k = kademe[(int)y];
            if (k >= KADEME_MAX) return Durum.Tam;
            if (Seviye < Kapi(k)) return Durum.SeviyeYetmez;
            return YetenekTop < Bedel(k) ? Durum.TopYetmez : Durum.Alinabilir;
        }
        public bool Yukselt(Yetenek y)
        {
            if (YukseltDurum(y) != Durum.Alinabilir) return false;
            top -= Bedel(kademe[(int)y]); kademe[(int)y]++; return true;
        }
        // Görünüm parçası alımı: yalnız bakiye denetimi; hangi parçanın alındığını Game katmanı (Dolap) tutar.
        public bool Harca(int tutar) { if (tutar < 0 || top < tutar) return false; top -= tutar; paketTop = Math.Max(0, paketTop - tutar); return true; }

        // Maç istatistiğinden ödül. gun = yerel takvim günü (yyyymmdd); Core saat okumaz (deterministik kalsın).
        // uzunKazanilan: kazandığım uzun ralli sayısı (tavana kırpılır); Top'u UzunRalliOdul ile zaten yazıldı, burada yalnız gösterim için dolar.
        public MacOdul Hesapla(bool kazandi, int sayi, int ace, int mukemmel, int enUzunRalli, int gun, int uzunKazanilan = 0, Kip kip = Kip.Yardimli)
        {
            var o = new MacOdul { kazandi = kazandi, sayi = sayi, ace = ace, mukemmel = mukemmel, uzunRalli = enUzunRalli, kip = kip };
            o.uzunRalliSayi = UzunOdulluAdet(uzunKazanilan); o.topUzunRalli = o.uzunRalliSayi * TOP_UZUN_RALLI;
            bool uzun = enUzunRalli >= RALLI_ESIK;
            o.xpMac = XP_OYNA + (kazandi ? XP_KAZAN : 0); o.xpSayi = sayi * XP_SAYI;
            o.xpBeceri = ace * XP_ACE + Math.Min(XP_MUKEMMEL_MAX, mukemmel * XP_MUKEMMEL) + (uzun ? XP_RALLI : 0);
            o.topMac = TOP_OYNA + (kazandi ? TOP_KAZAN : 0); o.topSayi = sayi * TOP_SAYI;
            o.topBeceri = ace * TOP_ACE + Math.Min(TOP_MUKEMMEL_MAX, mukemmel * TOP_MUKEMMEL) + (uzun ? TOP_RALLI : 0);
            o.gununIlki = kazandi && gun != sonGun; o.topGun = o.gununIlki ? TOP_GUN : 0;
            o.topZorluk = ZorlukTop(kip, o.topMac + o.topSayi + o.topBeceri);
            o.xp = o.xpMac + o.xpSayi + o.xpBeceri; o.top = o.topMac + o.topSayi + o.topBeceri + o.topGun + o.topZorluk;
            return o;
        }
        public MacOdul Hesapla(Match m, int gun)
        { return Hesapla(m.skor.MacBitti && m.skor.MacKazanan == 0, m.kazanan[0], m.ace[0], m.mukemmelBen, m.enUzunRalli, gun, m.uzunRalliKazanilan[0], m.o.kip); }

        // Ödülü yazar; seviye atlandıysa her yeni seviyenin ödül Top'u eklenir (odul.topSeviye, odul.top'a dahil DEĞİL: ayrı satır).
        public void Uygula(ref MacOdul o, int gun)
        {
            o.seviyeOnce = Seviye; xp += o.xp; top += o.top; mac++; if (o.kazandi) galibiyet++; if (o.gununIlki) sonGun = gun;
            o.seviyeSonra = Seviye; o.topSeviye = 0;
            for (int s = o.seviyeOnce + 1; s <= o.seviyeSonra; s++) o.topSeviye += SeviyeOdulu(s);
            top += o.topSeviye;
        }

        // Yeteneklerin maça etkisi: MatchOptions.yetenek olarak verilir (null = hepsi 1).
        public int[] KademeKopya() { return (int[])kademe.Clone(); }

        // Kalıcılık: "1;xp;top;mac;galibiyet;sonGun;k0,k1,k2,k3,k4;hediyeGun;hediyeSira" (son iki alan 2026-12-12'de eklendi;
        // eski kayıtta yoksa 0 kalır, sürüm aynı "1" ki eski build yeni kaydı da okuyabilsin: fazla alanı yok sayar). Bozuk ya da eski metin sıfırdan başlatmaz, okunabilen alanı
        // alır (oyuncu ilerlemesi silinmez); bilinmeyen sürüm false döner ve durum değişmez.
        public string Kaydet() { return "1;" + xp + ";" + top + ";" + mac + ";" + galibiyet + ";" + sonGun + ";" + string.Join(",", Array.ConvertAll(kademe, k => k.ToString())) + ";" + hediyeGun + ";" + hediyeSira; }
        public bool Yukle(string s)
        {
            if (string.IsNullOrEmpty(s)) return false;
            string[] p = s.Split(';'); if (p.Length < 7 || p[0] != "1") return false;
            int v;
            if (int.TryParse(p[1], out v)) xp = Math.Max(0, v);
            if (int.TryParse(p[2], out v)) top = Math.Max(0, v);
            if (int.TryParse(p[3], out v)) mac = Math.Max(0, v);
            if (int.TryParse(p[4], out v)) galibiyet = Math.Max(0, v);
            if (int.TryParse(p[5], out v)) sonGun = v;
            string[] k = p[6].Split(',');
            for (int i = 0; i < YETENEK_N && i < k.Length; i++) if (int.TryParse(k[i], out v)) kademe[i] = Math.Max(1, Math.Min(KADEME_MAX, v));
            if (p.Length >= 9) { if (int.TryParse(p[7], out v)) hediyeGun = v; if (int.TryParse(p[8], out v)) hediyeSira = Math.Max(0, v) % HEDIYE.Length; }
            return true;
        }
    }
}
