// iCloud kaydı (2026-12-20, yasin: yol haritası "İyileştirmelere devam et tüm planı tamamlaman lazım", madde 9 "iCloud kaydı":
// telefon değişince ilerleme kaybı rakip oyunlarda sık şikayet). Saf C#: bulut paketinin biçimi, Top cüzdanı ve birleştirme kuralı.
// iOS köprüsü Game/BulutKopru.cs + Plugins/iOS/TenisBulut.mm (iCloud anahtar-değer deposu), bağlantı Game/Kayit.cs.
// Çakışma kuralı: birleşen kayıt hiçbir alanda iki taraftan birinin gerisinde kalmaz (ilerleme asla geri gitmez).
//  • Yalnız artan alanlar: iki taraftan büyüğü. XP, maç, galibiyet, yetenek kademesi, açık turnuva, kupalar (turnuva ve Pro),
//    turnuvada ulaşılan en iyi aşama (sıralama puanı),
//    rakip başına galibiyet / yenilgi, görev sayaçları ve alınan görev kademeleri, en uzun ralli, antrenman rekorları, son hediye
//    günü ve günün ilk galibiyeti günü (büyüğü = daha yeni gün).
//  • Sahip olunan görünüm parçaları: birleşim (bir telefonda alınan öbüründe de sende).
//  • Top bakiyesi hem artar hem azalır (harcama): büyüğünü almak harcanan Top'u geri getirir, birini seçmek öbür telefonda kazanılanı
//    siler. Bu yüzden Cuzdan: her cihaz kendi toplam kazancını ve toplam harcamasını tutar (ikisi de yalnız artar); birleşimde cihaz
//    başına büyüğü alınır, bakiye = Σ kazanç − Σ harcama. Aynı kayıt kaç kez gelirse gelsin bir kez sayılır; iki telefonda ayrı ayrı
//    kazanılan Top toplanır.
//  • Seçim alanları (giyili parçalar, süren turnuva ve tur, rakip sırası, son maç skoru, Pro serisi, hediye sırası): "öndeki"
//    kayıttan. Önde = daha çok maç oynamış kayıt; eşitse daha yeni yazılan.
// Bilinen sınır: iki telefon aynı anda çevrimdışıyken ikisinde de aynı parça ya da aynı yetenek kademesi alınırsa iki harcama da
// sayılır, parça / kademe bir kez gelir (Top kaybı, ilerleme kaybı değil). Çok seyrek; tam çözüm alım başına defter ister.
// Paket biçimi (iCloud'da tek anahtar, satır satır "ad=değer"): v=1, z=yazma zamanı (Unix ms), i= Ilerleme.Kaydet, d= dolap
// ("sahip kimlikleri;giyili kimlikleri", Game/Kayit), k= Kariyer.Kaydet, g= Gorev.Kaydet, c= Cuzdan.Kaydet, a= antrenman rekorları
// ("ad:puan,…"), o= özel kupalar (Core/OzelKupa.cs). Değerler kendi biçimlerinde satır sonu taşımaz. Bilinmeyen satır atlanır (yeni alan eski build'i bozmaz).
// Yeni kalıcı alan = burada birleştirme satırı + tool/unity_test/BulutTest.cs kontrolü.
using System;
using System.Collections.Generic;
using System.Text;

namespace TennisSmash.Core
{
    // Top cüzdanı: cihaz kimliği → { toplam kazanç, toplam harcama }.
    public class Cuzdan
    {
        public readonly Dictionary<string, long[]> satir = new Dictionary<string, long[]>();

        long Ham { get { long s = 0; foreach (var v in satir.Values) s += v[0] - v[1]; return s; } }
        public int Bakiye { get { return (int)Math.Max(0L, Math.Min(int.MaxValue, Ham)); } }

        long[] Satir(string cihaz) { long[] v; if (!satir.TryGetValue(cihaz, out v)) { v = new long[2]; satir[cihaz] = v; } return v; }

        // Bu cihazın bakiyesi (top) defterden farklıysa farkı kendi satırına yazar: artış kazanç, azalış harcama. İlk çalışmada defter
        // boştur, mevcut Top bu cihazın kazancı olur (iCloud öncesi oyuncunun bakiyesi korunur).
        public void Hesapla(string cihaz, int top)
        {
            if (string.IsNullOrEmpty(cihaz)) return;
            long fark = top - Ham; if (fark == 0) return;
            var v = Satir(cihaz); if (fark > 0) v[0] += fark; else v[1] -= fark;
        }

        // Cihaz başına büyüğü alır. Değişti mi döner.
        public bool Birlestir(Cuzdan o)
        {
            bool d = false;
            foreach (var kv in o.satir)
            {
                var v = Satir(kv.Key);
                if (kv.Value[0] > v[0]) { v[0] = kv.Value[0]; d = true; }
                if (kv.Value[1] > v[1]) { v[1] = kv.Value[1]; d = true; }
            }
            return d;
        }

        // "kimlik:kazanç:harcama,…" kimliğe göre sıralı (aynı defter hep aynı metin).
        public string Kaydet()
        {
            var ad = new List<string>(satir.Keys); ad.Sort(StringComparer.Ordinal);
            var sb = new StringBuilder();
            foreach (var k in ad) { if (sb.Length > 0) sb.Append(','); var v = satir[k]; sb.Append(k).Append(':').Append(v[0]).Append(':').Append(v[1]); }
            return sb.ToString();
        }
        public void Yukle(string s)
        {
            satir.Clear(); if (string.IsNullOrEmpty(s)) return;
            foreach (var p in s.Split(','))
            {
                var f = p.Split(':'); long a, b;
                if (f.Length < 3 || f[0].Length == 0 || !long.TryParse(f[1], out a) || !long.TryParse(f[2], out b)) continue;
                var v = Satir(f[0]); v[0] = Math.Max(v[0], Math.Max(0L, a)); v[1] = Math.Max(v[1], Math.Max(0L, b));
            }
        }
    }

    public class BulutPaket
    {
        public const string SURUM = "1";
        public long zaman;
        public string ilerleme = "", dolap = "", kariyer = "", gorev = "", cuzdan = "", antrenman = "", ilk = "", yol = "", paket = "", arkadas = "", kupa = "";   // ilk: ilk adımlar (2026-12-20, Core/IlkAdim.cs; eski sürüm "l" satırını yok sayar); yol ("y") ve paket ("p") 2026-12-22, Core/TurYolu.cs ve Core/Paket.cs; arkadas ("f") Core/Arkadas.cs; kupa ("o") 2026-12-23, Core/OzelKupa.cs

        public string Yaz()
        {
            return "v=" + SURUM + "\nz=" + zaman + "\ni=" + ilerleme + "\nd=" + dolap + "\nk=" + kariyer + "\ng=" + gorev + "\nc=" + cuzdan + "\na=" + antrenman + "\nl=" + ilk + "\ny=" + yol + "\np=" + paket + "\nf=" + arkadas + "\no=" + kupa;
        }
        // Boş, bozuk ya da bilinmeyen sürüm: null (bulutta kayıt yok sayılır; yerel kayıt aynen kalır).
        public static BulutPaket Oku(string s)
        {
            if (string.IsNullOrEmpty(s)) return null;
            var p = new BulutPaket(); bool surum = false;
            foreach (var satir in s.Split('\n'))
            {
                int e = satir.IndexOf('='); if (e < 1) continue;
                string ad = satir.Substring(0, e), v = satir.Substring(e + 1);
                switch (ad)
                {
                    case "v": surum = v == SURUM; break;
                    case "z": long.TryParse(v, out p.zaman); break;
                    case "i": p.ilerleme = v; break;
                    case "d": p.dolap = v; break;
                    case "k": p.kariyer = v; break;
                    case "g": p.gorev = v; break;
                    case "c": p.cuzdan = v; break;
                    case "a": p.antrenman = v; break;
                    case "l": p.ilk = v; break;
                    case "y": p.yol = v; break;
                    case "p": p.paket = v; break;
                    case "f": p.arkadas = v; break;
                    case "o": p.kupa = v; break;
                }
            }
            return surum ? p : null;
        }
        // Yazma zamanı dışında aynı mı (zaman tek başına değiştiyse yeniden yazmaya gerek yok).
        public bool Ayni(BulutPaket o)
        {
            return o != null && ilerleme == o.ilerleme && dolap == o.dolap && kariyer == o.kariyer && gorev == o.gorev && cuzdan == o.cuzdan && antrenman == o.antrenman && ilk == o.ilk && yol == o.yol && paket == o.paket && arkadas == o.arkadas && kupa == o.kupa;
        }
    }

    public static class Bulut
    {
        // a = bu cihazın paketi (cüzdanı Hesapla ile güncel), b = iCloud'daki. Sonuç yeni pakettir; a ve b değişmez.
        public static BulutPaket Birlestir(BulutPaket a, BulutPaket b)
        {
            if (b == null) return a; if (a == null) return b;
            Ilerleme ia = new Ilerleme(), ib = new Ilerleme(); bool va = ia.Yukle(a.ilerleme), vb = ib.Yukle(b.ilerleme);
            // Önde olan: daha çok maç; eşitse daha yeni yazılan (eşit zamanda bu cihaz).
            bool bOnde = vb && (!va || ib.mac > ia.mac || (ib.mac == ia.mac && b.zaman > a.zaman));
            BulutPaket on = bOnde ? b : a, arka = bOnde ? a : b;

            var c = new Cuzdan(); c.Yukle(a.cuzdan); var cb = new Cuzdan(); cb.Yukle(b.cuzdan); c.Birlestir(cb);

            var r = new BulutPaket { zaman = Math.Max(a.zaman, b.zaman), cuzdan = c.Kaydet() };
            r.ilerleme = IlerlemeBirlestir(bOnde ? ib : ia, bOnde ? ia : ib, va || vb, c.Bakiye);
            r.kariyer = KariyerBirlestir(on.kariyer, arka.kariyer);
            r.gorev = GorevBirlestir(on.gorev, arka.gorev);
            r.dolap = DolapBirlestir(on.dolap, arka.dolap);
            r.antrenman = AntrenmanBirlestir(a.antrenman, b.antrenman);
            r.ilk = IlkAdim.Birlestir(a.ilk, b.ilk);
            r.yol = TurYolu.Birlestir(a.yol, b.yol); r.paket = PaketDefter.Birlestir(a.paket, b.paket);
            r.arkadas = ArkadasDefter.Birlestir(on.arkadas, arka.arkadas);
            r.kupa = OzelKupa.Birlestir(on.kupa, arka.kupa);
            return r;
        }

        static string IlerlemeBirlestir(Ilerleme on, Ilerleme arka, bool var_, int bakiye)
        {
            if (!var_) return "";
            on.xp = Math.Max(on.xp, arka.xp); on.mac = Math.Max(on.mac, arka.mac); on.galibiyet = Math.Max(on.galibiyet, arka.galibiyet);
            // Bekleyen galibiyet ödülü sonGun'e bağlı: daha yeni günle gelir, aynı günse az olanı (iki telefonda iki kez ödenmesin).
            if (arka.sonGun > on.sonGun) { on.sonGun = arka.sonGun; on.galStok = arka.galStok; } else if (arka.sonGun == on.sonGun) on.galStok = Math.Min(on.galStok, arka.galStok);
            for (int i = 0; i < Ilerleme.YETENEK_N; i++) on.kademe[i] = Math.Max(on.kademe[i], arka.kademe[i]);
            // Hediye: daha yeni gün kazanır, sırası onunla gelir (aynı gün iki telefonda alındıysa öndekinin sırası).
            if (arka.hediyeGun > on.hediyeGun) { on.hediyeGun = arka.hediyeGun; on.hediyeSira = arka.hediyeSira; }
            on.top = bakiye;
            return on.Kaydet();
        }

        static string KariyerBirlestir(string on, string arka)
        {
            var r = new Kariyer(); var o = new Kariyer();
            bool vr = r.Yukle(on), vo = o.Yukle(arka);
            if (!vr && !vo) return string.IsNullOrEmpty(on) ? arka : on;
            if (!vr) return arka; if (!vo) return on;
            r.acik = Math.Max(r.acik, o.acik);
            int toplam = 0;
            for (int t = 0; t < Kariyer.T.Length; t++)
            {
                r.kupaT[t] = Math.Max(r.kupaT[t], o.kupaT[t]); r.proKupaT[t] = Math.Max(r.proKupaT[t], o.proKupaT[t]); toplam += r.kupaT[t];
                r.enIyi[t] = Math.Max(r.enIyi[t], o.enIyi[t]);   // sıralama puanı (2026-12-20, #63): ulaşılan en iyi aşama hiç düşmez
            }
            // Toplam kupa turnuva kupalarının toplamıyla eşit tutulur (Kariyer.kupaT notu); eski kayıtta toplam daha büyükse o kalır.
            r.kupa = Math.Max(Math.Max(r.kupa, o.kupa), toplam);
            for (int i = 0; i < Kadro.N; i++) { r.gal[i] = Math.Max(r.gal[i], o.gal[i]); r.yen[i] = Math.Max(r.yen[i], o.yen[i]); }
            return r.Kaydet();
        }

        static string GorevBirlestir(string on, string arka)
        {
            var r = new Gorev(); var o = new Gorev();
            bool vr = r.Yukle(on), vo = o.Yukle(arka);
            if (!vr && !vo) return "";   // ikisinde de yok: Kayit ilk açılıştaki gibi Tohum'lar
            if (!vr) return arka; if (!vo) return on;
            for (int i = 0; i < Gorev.T.Length; i++) { r.sayac[i] = Math.Max(r.sayac[i], o.sayac[i]); r.alinan[i] = Math.Max(r.alinan[i], o.alinan[i]); }
            r.enUzunRalli = Math.Max(r.enUzunRalli, o.enUzunRalli);
            return r.Kaydet();
        }

        // Dolap: "sahip;giyili[;t=maske][;b=kişi]". Sahipler birleşir (sıralı), giyili öndekinden (yoksa öbüründen). Geçerlilik (kimlik sınırı, açık mı)
        // Game/Kayit yüklerken denetlenir.
        public static string DolapBirlestir(string on, string arka)
        {
            string[] a = (on ?? "").Split(';'), b = (arka ?? "").Split(';');
            var sahip = new SortedSet<int>();
            if (a.Length >= 2) Kimlikler(a[0], sahip); if (b.Length >= 2) Kimlikler(b[0], sahip);
            string giyili = a.Length >= 2 ? a[1] : b.Length >= 2 ? b[1] : null;
            if (giyili == null) return string.IsNullOrEmpty(on) ? (arka ?? "") : on;
            // 2026-12-26: eski sürüm yalnız ilk altı yuvayı yazar; sonraki yuvalar (aksesuar) öbür kayıttan tamamlanır, seçim kaybolmaz.
            if (a.Length >= 2 && b.Length >= 2) { string[] ga = a[1].Split(','), gb = b[1].Split(','); for (int i = ga.Length; i < gb.Length; i++) giyili += "," + gb[i]; }
            int t = DolapTakim(on) | DolapTakim(arka);   // 2026-12-22: alınan takım ödülleri birleşir (bir cihazda alınan ikinci kez alınmaz)
            // 2026-12-22 (Core/Kisi.cs): kişi, giyilenler gibi öndekinden; önde alan yoksa (eski sürüm ya da hiç seçilmemiş) öbüründen.
            string kisi = Kisi.DolapAlani(on) ?? Kisi.DolapAlani(arka);
            return string.Join(",", new List<int>(sahip).ConvertAll(v => v.ToString()).ToArray()) + ";" + giyili + (t != 0 ? ";t=" + t : "") + (kisi != null ? ";b=" + kisi : "");
        }
        // Dolabın "t=<maske>" alanı (takım ödülleri, Core/Katalog.cs). Yoksa ya da okunamazsa 0.
        public static int DolapTakim(string dolap)
        {
            if (string.IsNullOrEmpty(dolap)) return 0; int v;
            foreach (var p in dolap.Split(';')) if (p.StartsWith("t=") && int.TryParse(p.Substring(2), out v) && v > 0) return v;
            return 0;
        }
        static void Kimlikler(string s, SortedSet<int> c) { foreach (var p in s.Split(',')) { int v; if (int.TryParse(p, out v) && v >= 0) c.Add(v); } }

        // Antrenman rekorları "ad:puan,…": ad başına büyüğü, ada göre sıralı.
        public static string AntrenmanBirlestir(string a, string b)
        {
            var m = AntrenmanOku(a); foreach (var kv in AntrenmanOku(b)) { int v; if (!m.TryGetValue(kv.Key, out v) || kv.Value > v) m[kv.Key] = kv.Value; }
            return AntrenmanYaz(m);
        }
        public static SortedDictionary<string, int> AntrenmanOku(string s)
        {
            var m = new SortedDictionary<string, int>(StringComparer.Ordinal); if (string.IsNullOrEmpty(s)) return m;
            foreach (var p in s.Split(','))
            {
                int e = p.LastIndexOf(':'); int v; if (e < 1 || !int.TryParse(p.Substring(e + 1), out v)) continue;
                string ad = p.Substring(0, e); int eski; if (!m.TryGetValue(ad, out eski) || v > eski) m[ad] = v;
            }
            return m;
        }
        public static string AntrenmanYaz(SortedDictionary<string, int> m)
        {
            var sb = new StringBuilder(); foreach (var kv in m) { if (sb.Length > 0) sb.Append(','); sb.Append(kv.Key).Append(':').Append(kv.Value); }
            return sb.ToString();
        }
    }
}
