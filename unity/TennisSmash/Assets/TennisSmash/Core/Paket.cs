// Gerçek parayla alınanlar (2026-12-22, yol haritası madde 15: "yalnız kozmetik Top paketleri, tek seferlik destekçi paketi").
// Ürün listesi, teslim defteri ve "paket Top'u güce harcanmaz" kuralı. Saf C#; mağazayla konuşan Game/Magaza.cs.
// Kurallar:
//  • Güç satılmaz. Yetenek yükseltmesi de Top'la alındığı için paketten gelen Top ayrı bir kasada izlenir (kasa): görünüm
//    alırken önce o harcanır, yetenek yükseltirken hiç sayılmaz (Ilerleme.YetenekTop). Oyuncu tek bakiye görür.
//  • Destekçi paketi bir kez alınır: üç özel parça (Core/Katalog.cs) + DESTEK_TOP (o da kasaya girer). Geri yüklemede yalnız
//    parçalar gelir; Top ikinci kez verilmez.
//  • Süreli fiyat, "ilk alıma özel" ya da geri sayım yok. Fiyat hep App Store'un yerel fiyat metni; oyun fiyat yazmaz.
//  • Aynı işlem kimliği ikinci kez Top vermez (StoreKit bitmemiş işlemi yeniden teslim eder).
// Ürün kimlikleri App Store Connect'te birebir aynı açılır (YAPMAN_GEREKENLER.md "Uygulama içi ürünler"); açılana kadar Dükkan'da
// paket bölümü hiç görünmez.
using System;
using System.Collections.Generic;

namespace TennisSmash.Core
{
    public struct TopPaket
    {
        public string id, ad; public int top;
        public TopPaket(string id, string ad, int top) { this.id = id; this.ad = ad; this.top = top; }
    }

    public class PaketDefter
    {
        public const string DESTEK = "com.tennissmash.app.destekci"; public const int DESTEK_TOP = 1500;
        // Tutarlar Dükkan fiyatlarına göre: küçük paket bir Nadir parça, orta bir Efsane parça, büyük bir Efsane takımın çoğu.
        public static readonly TopPaket[] P = {
            new TopPaket("com.tennissmash.app.top1500", "Top tüpü", 1500),
            new TopPaket("com.tennissmash.app.top4500", "Top kutusu", 4500),
            new TopPaket("com.tennissmash.app.top12000", "Top sepeti", 12000),
        };
        public static int PaketTop(string urun) { foreach (var p in P) if (p.id == urun) return p.top; return urun == DESTEK ? DESTEK_TOP : 0; }

        public readonly Cuzdan kasa = new Cuzdan();        // paketten gelen Top: cihaz başına giren ve görünüme harcanan
        public readonly SortedSet<string> islem = new SortedSet<string>(StringComparer.Ordinal);
        public bool destek;

        // Mağazanın teslim ettiği işlem. geri: "Satın alımları geri yükle". Dönen: verilen Top (tanınmayan ürün, tekrar ya da geri
        // yükleme 0). Çağıran kaydı yazdıktan sonra işlemi mağazada kapatır.
        public int Teslim(string urun, string kimlik, bool geri, Ilerleme I)
        {
            int t = PaketTop(urun); if (t <= 0 || string.IsNullOrEmpty(kimlik)) return 0;
            bool ilk = islem.Add(kimlik); while (islem.Count > ISLEM_MAX) islem.Remove(islem.Min);
            if (urun == DESTEK) { bool vardi = destek; destek = true; if (vardi || geri) return 0; }
            if (!ilk || geri) return 0;
            I.top += t; I.paketTop += t; return t;
        }
        public const int ISLEM_MAX = 200;   // sırayla artan App Store kimlikleri: en eskiler düşer

        // Kalıcılık: "1;kasa;işlem,işlem;destek".
        public string Kaydet() { return "1;" + kasa.Kaydet() + ";" + string.Join(",", new List<string>(islem).ToArray()) + ";" + (destek ? 1 : 0); }
        public bool Yukle(string s)
        {
            kasa.Yukle(""); islem.Clear(); destek = false;
            if (string.IsNullOrEmpty(s)) return false; var p = s.Split(';'); if (p.Length < 4 || p[0] != "1") return false;
            kasa.Yukle(p[1]); foreach (var k in p[2].Split(',')) if (k.Length > 0) islem.Add(k); destek = p[3] == "1"; return true;
        }
        public static string Birlestir(string a, string b)
        {
            var x = new PaketDefter(); var y = new PaketDefter(); bool vx = x.Yukle(a), vy = y.Yukle(b);
            if (!vx && !vy) return ""; x.kasa.Birlestir(y.kasa); x.islem.UnionWith(y.islem); x.destek |= y.destek;
            while (x.islem.Count > ISLEM_MAX) x.islem.Remove(x.islem.Min); return x.Kaydet();
        }
    }
}
