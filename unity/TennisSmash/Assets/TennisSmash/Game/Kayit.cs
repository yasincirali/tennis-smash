// Kalıcı oyuncu durumu: ilerleme (Core/Ilerleme), sahip olunan ve giyili görünüm parçaları. PlayerPrefs üstünde ince katman.
// Neden ayrı (2026-12-10, yasin: "customize ekranı gelmeli ... yetenek setini kazandıkça geliştirmeliyiz"): Core saf C# kalır
// (PlayerPrefs bilmez), menü ve maç sonu aynı tek kaynağı okur. Kaydet yalnız menüde ve maç sonunda çağrılır; ralli karesinde
// disk işi yok (takılma kuralı; Birdie'de zafer karesine düşen PlayerPrefs.Save takılma yapmıştı, 2026-12-05).
// Katalog: görünüm parçaları güç vermez (güç yalnız yetenekten; Ilerleme.cs başı). Seviye kilitli parça Top'la alınamaz
// (Birdie kararı, yasin 2026-11-01). Parça kimliği dizideki sırasıdır: sona eklenir, araya eklenmez (kayıt bozulmasın).
// iCloud (2026-12-20, yol haritası madde 9 "iCloud kaydı"): kaynak yine PlayerPrefs'tir; aynı kayıt iCloud anahtar-değer deposuna da
// tek paket olarak yazılır (Core/Bulut.cs biçimi ve çakışma kuralı: ilerleme asla geri gitmez). Eşitleme açılışta, ertelenmiş disk
// yazımında ve başka cihaz yazınca (bildirim, GameRoot yoklar) olur; maç sürerken ya da duraklatılmışken uzak kayıt uygulanmaz.
// Ayarlar (dil, kamera, zorluk, hareketi azalt, koç ipucu) telefona özeldir, buluta gitmez. iCloud yetkisi imzada yoksa (bugün)
// BulutKopru.Hazir false kalır ve buradaki her şey eskisi gibi yalnız telefonda çalışır.
using TennisSmash.Core;
using UnityEngine;

namespace TennisSmash.Game
{
    public enum Kategori { Forma, Sort, Raket, Ayakkabi, Bant, Sevinc }

    public struct Parca
    {
        public Kategori kat; public string ad, renk; public int fiyat, seviye; public bool bastan;
        public Parca(Kategori k, string ad, string renk, int fiyat, int seviye, bool bastan = false) { kat = k; this.ad = ad; this.renk = renk; this.fiyat = fiyat; this.seviye = seviye; this.bastan = bastan; }
    }

    public static class Kayit
    {
        const string K_ILERLEME = "ts_ilerleme", K_DOLAP = "ts_dolap", K_KARIYER = "ts_kariyer", K_GOREV = "ts_gorev", K_ILK = "ts_ilkadim";
        // iCloud (2026-12-20): cihaz kimliği (cüzdan defterinde bu telefonun satırı), Top defteri, son yerel kayıt zamanı, bulut anahtarı.
        const string K_CIHAZ = "ts_cihaz", K_CUZDAN = "ts_cuzdan", K_ZAMAN = "ts_kayit_zaman", K_BULUT = "ts_bulut";
        public const int KATEGORI_N = 6;
        public static readonly string[] KAT_AD = { "Forma", "Şort", "Raket", "Ayakkabı", "Bant", "Sevinç" };
        // fiyat > 0: Top'la alınır. seviye > 0: o seviyede kendiliğinden açılır (satılmaz). bastan: ilk açılışta sende.
        public static readonly Parca[] P = {
            new Parca(Kategori.Forma, "Klasik beyaz", "#F6F1E7", 0, 0, true),
            new Parca(Kategori.Forma, "Toprak", "#E2703A", 400, 0),
            new Parca(Kategori.Forma, "Gece", "#1B2A52", 300, 0),
            new Parca(Kategori.Forma, "Çim kulübü", "#2F7D4F", 0, 6),
            new Parca(Kategori.Forma, "Kaptan", "#B3262E", 900, 0),
            new Parca(Kategori.Forma, "Şampiyon", "#D7F23C", 0, 12),
            new Parca(Kategori.Sort, "Lacivert", "#14213D", 0, 0, true),
            new Parca(Kategori.Sort, "Beyaz", "#F6F1E7", 250, 0),
            new Parca(Kategori.Sort, "Toprak", "#C25A2B", 350, 0),
            new Parca(Kategori.Sort, "Kömür", "#2B2F36", 0, 4),
            new Parca(Kategori.Raket, "Klasik", "#14213D", 0, 0, true),
            new Parca(Kategori.Raket, "Toprak", "#E2703A", 500, 0),
            new Parca(Kategori.Raket, "Neon", "#D7F23C", 650, 0),
            new Parca(Kategori.Raket, "Beyaz", "#F6F1E7", 0, 8),
            new Parca(Kategori.Ayakkabi, "Beyaz", "#F6F1E7", 0, 0, true),
            new Parca(Kategori.Ayakkabi, "Kırmızı", "#D0342C", 300, 0),
            new Parca(Kategori.Ayakkabi, "Neon", "#D7F23C", 300, 0),
            new Parca(Kategori.Ayakkabi, "Lacivert", "#14213D", 0, 3),
            // 2026-12-13 (yasin: "customize ekranlarını da geliştir"): saç bandı ve bileklikler tek parça (modelde zaten ayrı ağ:
            // "__bant", "__bilek"; yeni model işi gerekmez). Beyaz baştan sende (önceki görünüm), ikisi satılır, ikisi seviyeyle.
            new Parca(Kategori.Bant, "Beyaz", "#F6F1E7", 0, 0, true),
            new Parca(Kategori.Bant, "Limon", "#D7F23C", 200, 0),
            new Parca(Kategori.Bant, "Toprak", "#E2703A", 200, 0),
            new Parca(Kategori.Bant, "Lacivert", "#14213D", 0, 5),
            new Parca(Kategori.Bant, "Kırmızı", "#D0342C", 350, 0),
            new Parca(Kategori.Bant, "Siyah", "#22252B", 0, 10),
            // Sevinç hareketleri (2026-12-17, yasin: "sayı olduktan sonra yine sevinç hareketi olsun ve bunu coinle alabilsin"):
            // sayı kazanınca oyuncum bunu yapar (SporcuView.Sevinc; sıra = hareket, SevincSira). Yumruk baştan; diğerleri Top'la,
            // fiyatlar forma ile raket arasında (300–800: bir iki maçlık kazanç), en gösterişlisi en pahalı. Kimlikler 24'ten
            // başlar, eklenirken sona eklenir (kayıt kimlikle tutulur). Fırsatlara da girer (fiyatlı, seviyesiz).
            new Parca(Kategori.Sevinc, "Yumruk", "#D8B75E", 0, 0, true),
            new Parca(Kategori.Sevinc, "Selam", "#4D8F6A", 300, 0),
            new Parca(Kategori.Sevinc, "Raket selamı", "#2F6E8F", 400, 0),
            new Parca(Kategori.Sevinc, "Hadi!", "#C25A2B", 500, 0),
            new Parca(Kategori.Sevinc, "Raket çevirme", "#7A4E9E", 650, 0),
            new Parca(Kategori.Sevinc, "Zafer", "#B3262E", 800, 0),
            // İlk adımlar ödülü (2026-12-20, Core/IlkAdim.cs): sekiz adımın sonunda verilir; satılmaz (fiyat 0), seviyeyle açılmaz,
            // fırsatlara girmez. Kulüp altını (menü paletinin ALTIN rengi). Görünüm parçası: güç vermez, yalnız raket rengi.
            new Parca(Kategori.Raket, "Altın", "#D8B75E", 0, 0),
        };
        public const int ALTIN_RAKET = 30;   // P içindeki sırası (kimlik); IlkAl verir

        public static readonly Ilerleme I = new Ilerleme();
        public static readonly Kariyer K = new Kariyer();
        public static readonly Gorev G = new Gorev();   // görev defteri (2026-12-19, Core/Gorev.cs)
        public static readonly IlkAdim A = new IlkAdim();   // ilk adımlar (2026-12-20, Core/IlkAdim.cs)
        public static readonly Cuzdan C = new Cuzdan();   // Top defteri (2026-12-20, Core/Bulut.cs): iki telefonda kazanılan Top toplanır
        static string cihaz;
        public static System.Action Degisti;   // iCloud'dan gelen kayıt uygulandı: menü ve giyili görünüm yenilensin (GameRoot bağlar)
        public static readonly bool[] sahip = new bool[P.Length];
        public static readonly int[] giyili = new int[KATEGORI_N];
        public static bool gecici;   // ekran turu: değerler yalnız bellekte, PlayerPrefs'e yazılmaz

        public static int Gun() { var d = System.DateTime.Now; return d.Year * 10000 + d.Month * 100 + d.Day; }

        public static void Yukle()
        {
            Varsayilan();
            if (gecici) return;
            YukleMetin(PlayerPrefs.GetString(K_ILERLEME, ""), PlayerPrefs.GetString(K_DOLAP, ""), PlayerPrefs.GetString(K_KARIYER, ""), PlayerPrefs.GetString(K_GOREV, ""), PlayerPrefs.GetString(K_ILK, ""));
            C.Yukle(PlayerPrefs.GetString(K_CUZDAN, ""));
            // Cihaz kimliği hemen diske: bulutta bu kimlikle satır varken telefonda kimlik kaybolursa aynı Top iki kez sayılırdı.
            cihaz = PlayerPrefs.GetString(K_CIHAZ, "");
            if (cihaz.Length == 0) { cihaz = System.Guid.NewGuid().ToString("N"); PlayerPrefs.SetString(K_CIHAZ, cihaz); PlayerPrefs.Save(); }
            BulutKopru.Basla(); BulutEsitle(true);
        }
        static void Varsayilan()
        {
            for (int i = 0; i < P.Length; i++) sahip[i] = P[i].bastan;
            for (int k = 0; k < KATEGORI_N; k++) giyili[k] = Ilk(k);
            A.Sifirla();
        }
        static void YukleMetin(string ilerleme, string dolap, string kariyer, string gorev, string ilk)
        {
            I.Yukle(ilerleme); K.Yukle(kariyer);
            if (!G.Yukle(gorev)) G.Tohum(I.mac, I.galibiyet, K.kupa);   // ilk açılış: eski maçlar da sayılır
            A.Yukle(ilk);   // yoksa sıfırdan: eski oyuncu yaptıklarının ödülünü sırayla toplar (aşağıda Guncelle)
            // Dolap: "sahip kimlikleri virgülle;giyili kimlikleri virgülle". Tanınmayan kimlik atlanır.
            string[] b = dolap.Split(';');
            if (b.Length >= 2)
            {
                foreach (string s in b[0].Split(',')) { int v; if (int.TryParse(s, out v) && v >= 0 && v < P.Length) sahip[v] = true; }
                string[] g = b[1].Split(',');
                for (int k = 0; k < KATEGORI_N && k < g.Length; k++) { int v; if (int.TryParse(g[k], out v) && v >= 0 && v < P.Length && (int)P[v].kat == k && Acik(v)) giyili[k] = v; }
            }
            if (A.Bitti) sahip[ALTIN_RAKET] = true;   // kayıt dolaptan bağımsız da tutarlı kalsın
            A.Guncelle(IlkDurumu());
        }
        static string DolapMetin()
        {
            var sb = new System.Text.StringBuilder(64);
            for (int i = 0; i < P.Length; i++) if (sahip[i]) { if (sb.Length > 0) sb.Append(','); sb.Append(i); }
            sb.Append(';'); for (int k = 0; k < KATEGORI_N; k++) { if (k > 0) sb.Append(','); sb.Append(giyili[k]); }
            return sb.ToString();
        }
        static long SimdiMs() { return (long)(System.DateTime.UtcNow - new System.DateTime(1970, 1, 1, 0, 0, 0, System.DateTimeKind.Utc)).TotalMilliseconds; }
        // Bellekteki durumu PlayerPrefs'e (diske değil; disk DiskeYaz'da). Top farkı önce bu cihazın defter satırına yazılır.
        static void YereleYaz()
        {
            if (cihaz != null) C.Hesapla(cihaz, I.top);
            PlayerPrefs.SetString(K_ILERLEME, I.Kaydet()); PlayerPrefs.SetString(K_DOLAP, DolapMetin()); PlayerPrefs.SetString(K_KARIYER, K.Kaydet()); PlayerPrefs.SetString(K_GOREV, G.Kaydet()); PlayerPrefs.SetString(K_ILK, A.Kaydet());
            PlayerPrefs.SetString(K_CUZDAN, C.Kaydet());
        }

        public static void Kaydet()
        {
            A.Guncelle(IlkDurumu());   // her değişiklikte (giy, yükselt, ödül, maç sonu): sağlanan adım işaretli kalsın
            if (gecici) return;
            PlayerPrefs.SetString(K_ZAMAN, SimdiMs().ToString());
            YereleYaz();
            bekliyor = true; bekleT = Time.unscaledTime;
        }

        // Disk yazımı ertelenir (2026-12-12, performans taraması bulgu 3): Kaydet maç sonu ödül karesinde ve menü dokunuşunda
        // çağrılıyordu, PlayerPrefs.Save iOS'ta eşzamanlı plist yazımıdır (Birdie'de zafer karesi takılması, 2026-12-05).
        // Değerler bellekte hemen güncellenir; diske GameRoot ERTELE sn sonra maç dışındayken ya da uygulama arka plana geçerken yazar.
        public const float ERTELE = 1.5f;
        static bool bekliyor; static float bekleT;
        public static bool YazmaZamani { get { return bekliyor && Time.unscaledTime - bekleT >= ERTELE; } }
        // uygula: maç yokken (menüde) true. Maç sürerken ya da duraklatılmışken false: kayıt buluta yine gider ama oradan gelen
        // (süren turnuva ve tur dahil) bu maça karışmaz; bir sonraki menü eşitlemesinde uygulanır.
        public static void DiskeYaz(bool uygula = true) { if (!bekliyor) return; bekliyor = false; PlayerPrefs.Save(); BulutEsitle(uygula); }

        // Yerel kayıt ile iCloud'dakini birleştirir (Core/Bulut.Birlestir; ilerleme asla geri gitmez), sonucu önce telefona sonra
        // buluta yazar. uygula false: yalnız buluta yazar, bellekteki durum değişmez. Dönen: telefondaki ilerleme değişti mi.
        // Yetki yoksa (BulutKopru.Hazir false) hiçbir şey yapmaz.
        public static bool BulutEsitle(bool uygula)
        {
            if (gecici || cihaz == null || !BulutKopru.Hazir) return false;
            C.Hesapla(cihaz, I.top);
            long z; long.TryParse(PlayerPrefs.GetString(K_ZAMAN, "0"), out z);
            var yerel = new BulutPaket { zaman = z, ilerleme = I.Kaydet(), dolap = DolapMetin(), kariyer = K.Kaydet(), gorev = G.Kaydet(), cuzdan = C.Kaydet(), antrenman = AntKayit.Metin(), ilk = A.Kaydet() };
            var uzak = BulutPaket.Oku(BulutKopru.Oku(K_BULUT));
            var son = Bulut.Birlestir(yerel, uzak);
            bool degisti = uygula && !son.Ayni(yerel);
            if (degisti)
            {
                Varsayilan(); YukleMetin(son.ilerleme, son.dolap, son.kariyer, son.gorev, son.ilk);
                C.Yukle(son.cuzdan); I.top = C.Bakiye; AntKayit.Birlestir(son.antrenman);
                PlayerPrefs.SetString(K_ZAMAN, son.zaman.ToString());
            }
            // Önce telefon: buluttaki defter satırları telefonda da olsun (yarım kalan yazımda Top iki kez sayılmasın).
            YereleYaz(); PlayerPrefs.Save(); bekliyor = false;
            if (uzak == null || !son.Ayni(uzak)) BulutKopru.Yaz(K_BULUT, son.Yaz());
            if (degisti && Degisti != null) Degisti();
            return degisti;
        }

        static int Ilk(int kat) { for (int i = 0; i < P.Length; i++) if ((int)P[i].kat == kat && P[i].bastan) return i; return 0; }
        // Parça kullanılabilir mi: satın alınmış, baştan verilmiş ya da seviyesi gelmiş.
        public static bool Acik(int i) { return sahip[i] || (P[i].seviye > 0 && I.Seviye >= P[i].seviye); }
        public static bool Kilitli(int i) { return !sahip[i] && P[i].seviye > 0 && I.Seviye < P[i].seviye; }
        public static bool SatinAl(int i)
        {
            if (Acik(i) || P[i].fiyat <= 0 || P[i].seviye > 0 || !I.Harca(P[i].fiyat)) return false;
            sahip[i] = true; Kaydet(); return true;
        }
        // Günün fırsatları (2026-12-12, Dükkan): satılan ve henüz sende olmayan parçalardan güne bağlı en çok üç tanesi, %25
        // indirimle. Aynı gün hep aynı üçlü (gün tohumlu, kayıt gerekmez); alınan parça listeden düşer, yerine yenisi gelmez
        // (gün içinde "yenile" baskısı yok). Seviyeyle açılan parça satılmaz, fırsata da girmez (Birdie kuralı).
        public const int FIRSAT_N = 3; public const float FIRSAT_INDIRIM = .25f;
        static readonly int[] firsatTmp = new int[32];
        public static int Firsatlar(int gun, int[] cikti)
        {
            int n = 0;
            for (int i = 0; i < P.Length && n < firsatTmp.Length; i++) if (P[i].fiyat > 0 && P[i].seviye == 0 && !P[i].bastan) firsatTmp[n++] = i;
            // Gün tohumlu karıştırma (xorshift): her gün başka sıra, aynı gün aynı sıra.
            uint x = (uint)gun * 2654435761u + 1u;
            for (int i = n - 1; i > 0; i--) { x ^= x << 13; x ^= x >> 17; x ^= x << 5; int j = (int)(x % (uint)(i + 1)); int t = firsatTmp[i]; firsatTmp[i] = firsatTmp[j]; firsatTmp[j] = t; }
            int m = 0; for (int i = 0; i < n && m < FIRSAT_N; i++) if (!sahip[firsatTmp[i]]) cikti[m++] = firsatTmp[i];
            return m;
        }
        public static int FirsatFiyat(int i) { return Mathf.Max(10, Mathf.RoundToInt(P[i].fiyat * (1f - FIRSAT_INDIRIM) / 10f) * 10); }
        // Fırsat seçimi her gün yeniden hesaplanır; burada yalnız fiyatı doğrularız: parça bugünün listesinde değilse tam fiyat.
        public static bool FirsatAl(int i, int gun)
        {
            var f = new int[FIRSAT_N]; int n = Firsatlar(gun, f); bool var_ = false; for (int k = 0; k < n; k++) if (f[k] == i) var_ = true;
            int fiyat = var_ ? FirsatFiyat(i) : P[i].fiyat;
            if (Acik(i) || P[i].fiyat <= 0 || P[i].seviye > 0 || !I.Harca(fiyat)) return false;
            sahip[i] = true; Kaydet(); return true;
        }
        // Görev ödülü (Görev defterinde "Al"): Top bakiyeye, kayıt ertelenir (Kaydet). Dönen: verilen Top (0 = hazır değildi).
        public static int GorevAl(int i) { int t = G.Al(i, I); if (t > 0) Kaydet(); return t; }
        // İlk adımlar (2026-12-20): oyuncunun durumu Core'a (IlkAdim sayaç tutmaz, durumu okur). Ucuz: dizi taraması, ayırma yok.
        public static IlkDurum IlkDurumu()
        {
            var d = new IlkDurum { galibiyet = I.galibiyet, kupa = K.kupaT[0] };
            for (int i = 0; i < Gorev.N; i++)
            {
                if (Gorev.T[i].tur == GorevTur.Ace) d.ace = G.sayac[i];
                else if (Gorev.T[i].tur == GorevTur.UzunRalli) d.uzunRalli = G.sayac[i];
                d.gorevAlinan += G.alinan[i];
            }
            for (int y = 0; y < Ilerleme.YETENEK_N; y++) d.yetenekArtis += I.kademe[y] - 1;
            for (int no = 0; no < Kadro.N; no++) if (Kadro.Turnuva(no) == 1) d.sehirGalibiyet += K.gal[no];
            for (int k = 0; k < KATEGORI_N; k++) if (giyili[k] != Ilk(k)) d.yeniParca = true;
            return d;
        }
        // Sıradaki adımın ödülü (Görev defterinde "Topla"). Son adımla Altın raket sende olur. Dönen: verilen Top (0 = hazır değildi).
        public static int IlkAl()
        {
            A.Guncelle(IlkDurumu()); int t = A.Al(I);
            if (t > 0) { if (A.Bitti) sahip[ALTIN_RAKET] = true; Kaydet(); }
            return t;
        }
        public static int HediyeAl() { int t = I.HediyeAl(Gun()); if (t > 0) Kaydet(); return t; }

        // Parçanın kategorisindeki sırası (sevinç kimliği → SporcuView hareket numarası).
        public static int Sira(int i) { int n = 0; for (int j = 0; j < i && j < P.Length; j++) if (P[j].kat == P[i].kat) n++; return n; }
        public static bool Giy(int i) { if (!Acik(i)) return false; giyili[(int)P[i].kat] = i; Kaydet(); return true; }
    }
}
