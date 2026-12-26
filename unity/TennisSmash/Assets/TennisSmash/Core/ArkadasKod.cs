// Arkadaş kodu: oyuncunun adı, tarzı, yetenek kademeleri ve giydiği görünüm tek satır metinde (2026-12-22, yol haritası madde 18).
// Neden kod, neden Game Center değil: Game Center sıralama girdisi yalnız 64 bitlik bir ek değer taşır ve tablo ister (App Store
// Connect'te tanım yok); Game Center'ın sıralı maçı 64 KB taşır ama iki tarafın sırayla oynamasını ve davetin kabulünü ister; ikisi
// de sunucusuz "arkadaşımın tarzına karşı şimdi oyna" akışını vermez. Kod mesajla gider, hesap, sunucu ve izin istemez, iki telefon
// aynı anda açık olmasa da çalışır. Canlı online gelirse aynı özet orada da kullanılır.
// Biçim: "TS1" + 32'lik abece (0-9, A-Z; I L O U yok, okunurken I ve L 1, O 0 sayılır). Sabit uzunluk, sonda 20 bit sağlama: yarım
// ya da değiştirilmiş kod reddedilir. Kod bir mesajın içinde de bulunur (Bul). Alan sırası DEĞİŞMEZ; yeni alan = TS2.
// Kod dışarıdan gelir: her alan okunurken sınıra kırpılır, ad yalnız ABECE'deki harflerden oluşur.
using System;
using System.Text;

namespace TennisSmash.Core
{
    public class ArkadasKod
    {
        public const string BAS = "TS", SURUM = "1"; const string A32 = "0123456789ABCDEFGHJKMNPQRSTVWXYZ";
        public const int AD_MAX = 10, GIYSI_N = 6;
        // Adda izin verilen harfler (yedi bit, sıra kimliktir: yalnız sona eklenir). 0 = boş.
        public const string ABECE = " ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyzÇĞİÖŞÜçğıöşü0123456789.-";

        public int kimlik;              // 24 bit, telefonda bir kez üretilir: aynı arkadaşın yeni kodu eskisinin yerine geçer
        public int mac;                 // tarzı besleyen maç sayısı (12 bit): büyük olan yenidir
        public string ad = "";
        public int seviye = 1; public Kip kip;
        public readonly int[] kademe = { 1, 1, 1, 1, 1 }, giyili = new int[GIYSI_N];
        // Aksesuar eki (2026-12-26): kodun SONUNA eklenen 8 harf (dört yuva × 8 bit + 8 bit sağlama). Eski sürüm sabit uzunluktan sonrasını okumaz:
        // aynı kod orada da geçer, yalnız aksesuarlar görünmez. Ek yoksa ya da bozuksa dört yuva baştaki parçasındadır.
        public const int AKS_N = 4, EK = 8; public readonly int[] aksesuar = AksBos();
        static int[] AksBos() { var a = new int[AKS_N]; for (int i = 0; i < AKS_N; i++) a[i] = GiysiGecer(Katalog.AKSESUAR_ILK + i, -1); return a; }
        // Giyilenlerin tamamı, katalog yuvası sırasıyla (Game/GameRoot.Cozumle).
        public int[] Giyim() { var g = new int[Katalog.KATEGORI_N]; for (int i = 0; i < GIYSI_N; i++) g[i] = giyili[i]; for (int i = 0; i < AKS_N; i++) g[Katalog.AKSESUAR_ILK + i] = aksesuar[i]; return g; }
        public int kisi;                // 12 bit, kişi görünümü (gövde, ten, saç); 0 = varsayılan. Game doldurur
        public TarzOzet tarz = new TarzOzet();

        const int BIT = 24 + 12 + 4 + AD_MAX * 7 + 5 + 2 + 5 * 3 + GIYSI_N * 8 + 12 + TarzOzet.YER * 5 + 2 * TarzOzet.SERIT * 5 + TarzOzet.YON * 5 + 5 * 5, SAGLAMA = 20;
        public const int UZUN = (BIT + SAGLAMA + 4) / 5;

        // Yazar ve okur aynı sırayı gezer: yaz ? değeri bitlere döker : bitlerden okur.
        class Bitler { public readonly bool[] b = new bool[UZUN * 5]; public int n; public bool yaz;
            public int X(int v, int bit) { if (yaz) { for (int i = bit - 1; i >= 0; i--) b[n++] = ((v >> i) & 1) != 0; return v; } int r = 0; for (int i = 0; i < bit; i++) r = r << 1 | (b[n++] ? 1 : 0); return r; } }
        static int Kirp(int v, int a, int c) { return v < a ? a : v > c ? c : v; }
        void Gez(Bitler g)
        {
            kimlik = g.X(kimlik & 0xFFFFFF, 24); mac = g.X(Kirp(mac, 0, 4095), 12);
            string a = Temizle(ad); int boy = Kirp(g.X(a.Length, 4), 0, AD_MAX); var sb = new StringBuilder();
            for (int i = 0; i < AD_MAX; i++) { int h = g.X(i < a.Length ? ABECE.IndexOf(a[i]) : 0, 7); if (i < boy && h < ABECE.Length) sb.Append(ABECE[h]); }
            ad = Temizle(sb.ToString());
            seviye = Kirp(g.X(Kirp(seviye, 0, 31), 5), 1, Ilerleme.SEVIYE_MAX); kip = (Kip)Kirp(g.X((int)kip, 2), 0, 2);
            for (int i = 0; i < kademe.Length; i++) kademe[i] = Kirp(g.X(kademe[i], 3), 1, Ilerleme.KADEME_MAX);
            for (int i = 0; i < GIYSI_N; i++) giyili[i] = GiysiGecer(i, g.X(giyili[i] & 255, 8));
            kisi = g.X(kisi & 4095, 12);
            for (int i = 0; i < TarzOzet.YER; i++) tarz.vurus[i] = g.X(tarz.vurus[i], 5);
            for (int k = 0; k < 2; k++) for (int i = 0; i < TarzOzet.SERIT; i++) tarz.serit[k, i] = g.X(tarz.serit[k, i], 5);
            for (int i = 0; i < TarzOzet.YON; i++) tarz.servisYon[i] = g.X(tarz.servisYon[i], 5);
            tarz.acik = g.X(tarz.acik, 5); tarz.servisGuc = g.X(tarz.servisGuc, 5); tarz.servisSlice = g.X(tarz.servisSlice, 5); tarz.file = g.X(tarz.file, 5); tarz.hata = g.X(tarz.hata, 5);
        }
        // Bu sürümün bilmediği ya da yanlış kategorideki parça o kategorinin baştaki parçasına döner.
        static int GiysiGecer(int kat, int v)
        {
            if (v >= 0 && v < Katalog.P.Length && (int)Katalog.P[v].kat == kat) return v;
            for (int i = 0; i < Katalog.P.Length; i++) if ((int)Katalog.P[i].kat == kat && Katalog.P[i].bastan) return i; return 0;
        }

        static int Ozet(bool[] b, int n) { uint h = 2166136261u; for (int i = 0; i < n; i++) { h ^= b[i] ? 49u : 48u; h *= 16777619u; } return (int)((h ^ (h >> 20)) & 0xFFFFF); }

        public string Yaz()
        {
            var g = new Bitler { yaz = true }; Gez(g); g.X(Ozet(g.b, BIT), SAGLAMA);
            var sb = new StringBuilder(BAS + SURUM); for (int i = 0; i < UZUN; i++) { int v = 0; for (int j = 0; j < 5; j++) v = v << 1 | (g.b[i * 5 + j] ? 1 : 0); sb.Append(A32[v]); } EkYaz(sb); return sb.ToString();
        }
        static int EkOzet(int[] a) { uint h = 2166136261u; foreach (int v in a) { h ^= (uint)v; h *= 16777619u; } return (int)((h ^ (h >> 13)) & 255); }
        void EkYaz(StringBuilder sb)
        {
            ulong v = 0; for (int i = 0; i < AKS_N; i++) v = v << 8 | (uint)(aksesuar[i] & 255); v = v << 8 | (uint)EkOzet(aksesuar); for (int i = EK - 1; i >= 0; i--) sb.Append(A32[(int)(v >> (5 * i) & 31)]);
        }
        void EkOku(string m, int j)
        {
            ulong v = 0; int n = 0; for (; j < m.Length && n < EK; j++) { int x = Hane(m[j]); if (x == -2) continue; if (x < 0) return; v = v << 5 | (uint)x; n++; } if (n < EK) return;
            var a = new int[AKS_N]; int o = (int)(v & 255); v >>= 8; for (int i = AKS_N - 1; i >= 0; i--) { a[i] = (int)(v & 255); v >>= 8; } if (EkOzet(a) != o) return; for (int i = 0; i < AKS_N; i++) aksesuar[i] = GiysiGecer(Katalog.AKSESUAR_ILK + i, a[i]);
        }
        // Kod harfinin değeri; -2 atlanır (boşluk, tire, satır sonu), -1 kod dışı.
        static int Hane(char c) { c = char.ToUpperInvariant(c); if (c == '-' || c == ' ' || c == '\n' || c == '\r' || c == '\u00A0' || c == '\u200B') return -2; if (c == 'O') c = '0'; else if (c == 'I' || c == 'L') c = '1'; return A32.IndexOf(c); }

        public enum Sonuc { Tamam, Yok, Bozuk, YeniSurum }
        // Metnin (bütün mesaj olabilir) içindeki ilk geçerli kod. Harf arası boşluk, satır sonu ve tire atlanır.
        public static Sonuc Bul(string metin, out ArkadasKod kod)
        {
            kod = null; if (string.IsNullOrEmpty(metin)) return Sonuc.Yok; var s = Sonuc.Yok;
            if (metin.Length > 4000) metin = metin.Substring(0, 4000);
            for (int i = 0; i + 2 < metin.Length; i++)
            {
                if ((metin[i] != 'T' && metin[i] != 't') || (metin[i + 1] != 'S' && metin[i + 1] != 's') || !char.IsDigit(metin[i + 2]) || (i > 0 && char.IsLetterOrDigit(metin[i - 1]))) continue;
                var g = new Bitler(); int n = 0, j = i + 3;
                for (; j < metin.Length && n < UZUN; j++)
                {
                    int v = Hane(metin[j]); if (v == -2) continue; if (v < 0) break;
                    for (int b = 4; b >= 0; b--) g.b[n * 5 + 4 - b] = ((v >> b) & 1) != 0; n++;
                }
                if (metin[i + 2] != SURUM[0]) { if (n >= 20 && metin[i + 2] > SURUM[0]) s = Sonuc.YeniSurum; continue; }
                if (n < UZUN) { if (n >= 8) s = Sonuc.Bozuk; continue; }
                g.n = BIT; if (g.X(0, SAGLAMA) != Ozet(g.b, BIT) || g.X(0, UZUN * 5 - BIT - SAGLAMA) != 0) { s = Sonuc.Bozuk; continue; }
                g.n = 0; kod = new ArkadasKod(); kod.Gez(g); kod.EkOku(metin, j); return Sonuc.Tamam;
            }
            return s;
        }

        // Ad: izinli harfler, baştaki, sondaki ve art arda boşluklar atılır, en çok AD_MAX harf.
        public static string Temizle(string s)
        {
            var sb = new StringBuilder(); foreach (char c in s ?? "") { if (sb.Length >= AD_MAX) break; if (ABECE.IndexOf(c) < 0 || (c == ' ' && (sb.Length == 0 || sb[sb.Length - 1] == ' '))) continue; sb.Append(c); }
            return sb.ToString().TrimEnd(' ');
        }
        // Maçta görünen kısa ad: ilk sözcük. Skor kutusuna sığmazsa Hud ölçüp kısaltır (Hud.AdSigdir), harf sayısı genişliği vermez.
        public static string KisaAd(string ad) { int b = ad.IndexOf(' '); return b > 0 ? ad.Substring(0, b) : ad; }
        public Style Stil() { return Tarz.StilYap(tarz, kademe, seviye, kip, KisaAd(ad), ad); }
    }
}
