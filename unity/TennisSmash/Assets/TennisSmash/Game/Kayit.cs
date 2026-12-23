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
    public static class Kayit
    {
        const string K_ILERLEME = "ts_ilerleme", K_DOLAP = "ts_dolap", K_KARIYER = "ts_kariyer", K_GOREV = "ts_gorev", K_ILK = "ts_ilkadim";
        // 2026-12-22: tur yolu (Core/TurYolu.cs), paket defteri (Core/Paket.cs), video sayaçları (Core/OdulluVideo.cs; telefona özel).
        const string K_YOL = "ts_turyolu", K_PAKET = "ts_paket", K_VIDEO = "ts_video", K_ARKADAS = "ts_arkadas", K_KUPA = "ts_ozelkupa";
        // iCloud (2026-12-20): cihaz kimliği (cüzdan defterinde bu telefonun satırı), Top defteri, son yerel kayıt zamanı, bulut anahtarı.
        const string K_CIHAZ = "ts_cihaz", K_CUZDAN = "ts_cuzdan", K_ZAMAN = "ts_kayit_zaman", K_BULUT = "ts_bulut";
        // Katalog Core'da (2026-12-22, Core/Katalog.cs): parçalar, desenler, takımlar. Buradaki adlar eski çağıranlar içindir.
        public const int KATEGORI_N = Katalog.KATEGORI_N;
        public static readonly string[] KAT_AD = Katalog.KAT_AD;
        public static readonly Parca[] P = Katalog.P;
        public const int ALTIN_RAKET = Katalog.ALTIN_RAKET;
        // Takım ödülü alınanlar (bit t = Katalog.T[t]; 2026-12-22). Dolap kaydının üçüncü alanı "t=<maske>", iCloud'da birleşir (OR).
        public static int takimAlinan;

        public static readonly Ilerleme I = new Ilerleme();
        public static readonly Kariyer K = new Kariyer();
        public static readonly Gorev G = new Gorev();   // görev defteri (2026-12-19, Core/Gorev.cs)
        public static readonly IlkAdim A = new IlkAdim();   // ilk adımlar (2026-12-20, Core/IlkAdim.cs)
        public static readonly Cuzdan C = new Cuzdan();   // Top defteri (2026-12-20, Core/Bulut.cs): iki telefonda kazanılan Top toplanır
        public static readonly TurYolu Y = new TurYolu();
        public static readonly PaketDefter D = new PaketDefter();
        public static readonly OdulluVideo V = new OdulluVideo();
        public static readonly ArkadasDefter AD = new ArkadasDefter();   // arkadaş maçı (2026-12-22, Core/Arkadas.cs)
        public static readonly OzelKupa O = new OzelKupa();   // özel kupalar (2026-12-23, Core/OzelKupa.cs)
        static string cihaz;
        public static System.Action Degisti;   // iCloud'dan gelen kayıt uygulandı: menü ve giyili görünüm yenilensin (GameRoot bağlar)
        public static readonly bool[] sahip = new bool[P.Length];
        public static readonly int[] giyili = new int[KATEGORI_N];
        public static Kisi kisi = Kisi.Ilk;   // oyuncumun gövdesi, teni, saçı (2026-12-22, Core/Kisi.cs); dolap kaydının "b=" alanı
        public static bool gecici;   // ekran turu: değerler yalnız bellekte, PlayerPrefs'e yazılmaz

        public static int GunZorla;   // ekran turu: kupa açılış günleri denensin (yalnız gecici)
        public static bool kupaDeneme;   // oturumluk, kaydedilmez (OzelKupa.Deneme)
        public static int KupaGun() { return kupaDeneme ? OzelKupa.DENEME_GUN : Gun(); }
        public static int Gun() { if (gecici && GunZorla > 0) return GunZorla; var d = System.DateTime.Now; return d.Year * 10000 + d.Month * 100 + d.Day; }

        public static void Yukle()
        {
            Varsayilan(); AD.Yukle(""); O.Yukle("");
            if (gecici) return;
            YukleMetin(PlayerPrefs.GetString(K_ILERLEME, ""), PlayerPrefs.GetString(K_DOLAP, ""), PlayerPrefs.GetString(K_KARIYER, ""), PlayerPrefs.GetString(K_GOREV, ""), PlayerPrefs.GetString(K_ILK, ""), PlayerPrefs.GetString(K_YOL, ""), PlayerPrefs.GetString(K_PAKET, ""));
            V.Yukle(PlayerPrefs.GetString(K_VIDEO, ""));
            AD.Yukle(PlayerPrefs.GetString(K_ARKADAS, "")); O.Yukle(PlayerPrefs.GetString(K_KUPA, ""));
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
            takimAlinan = 0; kisi = Kisi.Ilk;
            A.Sifirla(); Y.alinan = 0; D.Yukle(""); I.paketTop = 0;
        }
        static void YukleMetin(string ilerleme, string dolap, string kariyer, string gorev, string ilk, string yol, string paket)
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
                kisi = Kisi.Oku(Kisi.DolapAlani(dolap));
                takimAlinan = Bulut.DolapTakim(dolap) & ((1 << Katalog.T.Length) - 1);
            }
            if (A.Bitti) sahip[ALTIN_RAKET] = true;   // kayıt dolaptan bağımsız da tutarlı kalsın
            Y.Yukle(yol); foreach (int p in TurYolu.PARCA) if (TurYolu.ParcaSampiyon(p) <= Y.alinan - TurYolu.ARA_N) sahip[p] = true;
            D.Yukle(paket); if (D.destek) DestekVer();
            I.paketTop = Mathf.Min(D.kasa.Bakiye, I.top);
            A.Guncelle(IlkDurumu());
        }
        static string DolapMetin()
        {
            var sb = new System.Text.StringBuilder(64);
            for (int i = 0; i < P.Length; i++) if (sahip[i]) { if (sb.Length > 0) sb.Append(','); sb.Append(i); }
            sb.Append(';'); for (int k = 0; k < KATEGORI_N; k++) { if (k > 0) sb.Append(','); sb.Append(giyili[k]); }
            if (takimAlinan != 0) sb.Append(";t=").Append(takimAlinan);   // 2026-12-22: eski sürüm üçüncü alanı yok sayar
            if (kisi.secildi) sb.Append(";b=").Append(kisi.Yaz());
            return sb.ToString();
        }
        static long SimdiMs() { return (long)(System.DateTime.UtcNow - new System.DateTime(1970, 1, 1, 0, 0, 0, System.DateTimeKind.Utc)).TotalMilliseconds; }
        // Bellekteki durumu PlayerPrefs'e (diske değil; disk DiskeYaz'da). Top farkı önce bu cihazın defter satırına yazılır.
        static void YereleYaz()
        {
            if (cihaz != null) { C.Hesapla(cihaz, I.top); D.kasa.Hesapla(cihaz, I.paketTop); }
            PlayerPrefs.SetString(K_ILERLEME, I.Kaydet()); PlayerPrefs.SetString(K_DOLAP, DolapMetin()); PlayerPrefs.SetString(K_KARIYER, K.Kaydet()); PlayerPrefs.SetString(K_GOREV, G.Kaydet()); PlayerPrefs.SetString(K_ILK, A.Kaydet());
            PlayerPrefs.SetString(K_CUZDAN, C.Kaydet()); PlayerPrefs.SetString(K_YOL, Y.Kaydet()); PlayerPrefs.SetString(K_PAKET, D.Kaydet()); PlayerPrefs.SetString(K_VIDEO, V.Kaydet()); PlayerPrefs.SetString(K_ARKADAS, AD.Kaydet()); PlayerPrefs.SetString(K_KUPA, O.Kaydet());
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
            C.Hesapla(cihaz, I.top); D.kasa.Hesapla(cihaz, I.paketTop);
            long z; long.TryParse(PlayerPrefs.GetString(K_ZAMAN, "0"), out z);
            var yerel = new BulutPaket { zaman = z, ilerleme = I.Kaydet(), dolap = DolapMetin(), kariyer = K.Kaydet(), gorev = G.Kaydet(), cuzdan = C.Kaydet(), antrenman = AntKayit.Metin(), ilk = A.Kaydet(), yol = Y.Kaydet(), paket = D.Kaydet(), arkadas = AD.Kaydet(), kupa = O.Kaydet() };
            var uzak = BulutPaket.Oku(BulutKopru.Oku(K_BULUT));
            var son = Bulut.Birlestir(yerel, uzak);
            bool degisti = uygula && !son.Ayni(yerel);
            if (degisti)
            {
                Varsayilan(); YukleMetin(son.ilerleme, son.dolap, son.kariyer, son.gorev, son.ilk, son.yol, son.paket);
                C.Yukle(son.cuzdan); I.top = C.Bakiye; I.paketTop = Mathf.Min(D.kasa.Bakiye, I.top); AntKayit.Birlestir(son.antrenman); AD.Yukle(son.arkadas); O.Yukle(son.kupa);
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
        // Günün vitrini (2026-12-20; eskiden 2026-12-12 "Günün fırsatları"): satılan ve henüz sende olmayan parçalardan güne bağlı
        // en çok üç tanesi, TAM fiyatla. Eskiden %25 indirimliydi ve "her gün yenilenir" yazıyordu: gün bitince giden indirim,
        // yasin'in kuralına göre süreli teklif ("Süreli teklif ya da kaçırılınca giden ödül yok"); yol haritası "Kurallara
        // uygunluk" bulgusu. Vitrin yalnız öne çıkarır: her parça Oyuncum'da da aynı fiyata satılır, gün bitince hiçbir şey
        // kaçmaz. Aynı gün hep aynı üçlü (gün tohumlu, kayıt gerekmez); alınan parça düşer, yerine yenisi gelmez. Seviyeyle açılan
        // parça satılmaz, vitrine de girmez (Birdie kuralı). Alım Kayit.SatinAl ile (ayrı fiyat yolu yok).
        public const int VITRIN_N = 3;
        static readonly int[] vitrinTmp = new int[128];
        public static int Vitrin(int gun, int[] cikti)
        {
            int n = 0;
            for (int i = 0; i < P.Length && n < vitrinTmp.Length; i++) if (P[i].fiyat > 0 && P[i].seviye == 0 && !P[i].bastan) vitrinTmp[n++] = i;
            // Gün tohumlu karıştırma (xorshift): her gün başka sıra, aynı gün aynı sıra.
            uint x = (uint)gun * 2654435761u + 1u;
            for (int i = n - 1; i > 0; i--) { x ^= x << 13; x ^= x >> 17; x ^= x << 5; int j = (int)(x % (uint)(i + 1)); int t = vitrinTmp[i]; vitrinTmp[i] = vitrinTmp[j]; vitrinTmp[j] = t; }
            int m = 0; for (int i = 0; i < n && m < VITRIN_N; i++) if (!sahip[vitrinTmp[i]]) cikti[m++] = vitrinTmp[i];
            return m;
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
        // Takım ödülü (2026-12-22, Core/Katalog.cs): beş parça da açıkken bir kez; süresiz bekler. Dönen: verilen Top (0 = hazır değil).
        public static bool TakimTamam(int t) { return Katalog.TakimTamam(t, Acik); }
        public static bool TakimAlindi(int t) { return (takimAlinan & (1 << t)) != 0; }
        public static bool TakimHazir(int t) { return !TakimAlindi(t) && TakimTamam(t); }
        public static int TakimHazirAdet { get { int n = 0; for (int t = 0; t < Katalog.T.Length; t++) if (TakimHazir(t)) n++; return n; } }
        public static int TakimAl(int t)
        {
            if (t < 0 || t >= Katalog.T.Length || !TakimHazir(t)) return 0;
            int o = Katalog.T[t].odul; I.top += o; takimAlinan |= 1 << t; Kaydet(); return o;
        }
        // Kişi seçimi (Menu.Karakter): bedelsiz, hemen kayda geçer. Dönen: değişti mi.
        public static bool KisiSec(Kisi k) { if (k.AyniGorunus(kisi) && kisi.secildi) return false; k.secildi = true; kisi = k; Kaydet(); return true; }
        // Tur yolu (2026-12-22, Core/TurYolu.cs): geçilen basamakların hepsi bir kerede toplanır, parçalar dolaba girer.
        public static int YolHazir { get { return Y.Hazir(I.xp); } }
        public static int YolTopla() { int t = Y.Topla(I, p => sahip[p] = true); if (t > 0) Kaydet(); return t; }
        // Ödüllü video (Core/OdulluVideo.cs): ödül yalnız video sonuna kadar izlenince yazılır (Game/Menu.Video.cs).
        public static void VideoMac(int top) { V.MacIzlendi(Gun()); I.top += top; Kaydet(); }
        public static void VideoHediye() { V.HediyeSay(Gun()); I.top += OdulluVideo.HEDIYE_TOP; Kaydet(); }
        // Mağaza teslimi (Core/Paket.cs). Kayıt hemen diske: işlem mağazada ancak bundan sonra kapanır (Game/Magaza.cs).
        static void DestekVer() { for (int i = 0; i < Katalog.DESTEK_N; i++) sahip[Katalog.DESTEK_ILK + i] = true; }
        public static int PaketTeslim(string urun, string kimlik, bool geri, bool uygula)
        {
            int t = D.Teslim(urun, kimlik, geri, I); if (D.destek) DestekVer();
            Kaydet(); DiskeYaz(uygula); return t;
        }
        public static int HediyeAl() { int t = I.HediyeAl(Gun()); if (t > 0) Kaydet(); return t; }

        // Parçanın kategorisindeki sırası (sevinç kimliği → SporcuView hareket numarası).
        public static int Sira(int i) { int n = 0; for (int j = 0; j < i && j < P.Length; j++) if (P[j].kat == P[i].kat) n++; return n; }
        public static bool Giy(int i) { if (!Acik(i)) return false; giyili[(int)P[i].kat] = i; Kaydet(); return true; }
    }
}
