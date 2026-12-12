// Kalıcı oyuncu durumu: ilerleme (Core/Ilerleme), sahip olunan ve giyili görünüm parçaları. PlayerPrefs üstünde ince katman.
// Neden ayrı (2026-12-10, yasin: "customize ekranı gelmeli ... yetenek setini kazandıkça geliştirmeliyiz"): Core saf C# kalır
// (PlayerPrefs bilmez), menü ve maç sonu aynı tek kaynağı okur. Kaydet yalnız menüde ve maç sonunda çağrılır; ralli karesinde
// disk işi yok (takılma kuralı; Birdie'de zafer karesine düşen PlayerPrefs.Save takılma yapmıştı, 2026-12-05).
// Katalog: görünüm parçaları güç vermez (güç yalnız yetenekten; Ilerleme.cs başı). Seviye kilitli parça Top'la alınamaz
// (Birdie kararı, yasin 2026-11-01). Parça kimliği dizideki sırasıdır: sona eklenir, araya eklenmez (kayıt bozulmasın).
using TennisSmash.Core;
using UnityEngine;

namespace TennisSmash.Game
{
    public enum Kategori { Forma, Sort, Raket, Ayakkabi }

    public struct Parca
    {
        public Kategori kat; public string ad, renk; public int fiyat, seviye; public bool bastan;
        public Parca(Kategori k, string ad, string renk, int fiyat, int seviye, bool bastan = false) { kat = k; this.ad = ad; this.renk = renk; this.fiyat = fiyat; this.seviye = seviye; this.bastan = bastan; }
    }

    public static class Kayit
    {
        const string K_ILERLEME = "ts_ilerleme", K_DOLAP = "ts_dolap";
        public const int KATEGORI_N = 4;
        public static readonly string[] KAT_AD = { "Forma", "Şort", "Raket", "Ayakkabı" };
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
        };

        public static readonly Ilerleme I = new Ilerleme();
        public static readonly bool[] sahip = new bool[P.Length];
        public static readonly int[] giyili = new int[KATEGORI_N];
        public static bool gecici;   // ekran turu: değerler yalnız bellekte, PlayerPrefs'e yazılmaz

        public static int Gun() { var d = System.DateTime.Now; return d.Year * 10000 + d.Month * 100 + d.Day; }

        public static void Yukle()
        {
            for (int i = 0; i < P.Length; i++) sahip[i] = P[i].bastan;
            for (int k = 0; k < KATEGORI_N; k++) giyili[k] = Ilk(k);
            if (gecici) return;
            I.Yukle(PlayerPrefs.GetString(K_ILERLEME, ""));
            // Dolap: "sahip kimlikleri virgülle;giyili kimlikleri virgülle". Tanınmayan kimlik atlanır.
            string[] b = PlayerPrefs.GetString(K_DOLAP, "").Split(';');
            if (b.Length >= 2)
            {
                foreach (string s in b[0].Split(',')) { int v; if (int.TryParse(s, out v) && v >= 0 && v < P.Length) sahip[v] = true; }
                string[] g = b[1].Split(',');
                for (int k = 0; k < KATEGORI_N && k < g.Length; k++) { int v; if (int.TryParse(g[k], out v) && v >= 0 && v < P.Length && (int)P[v].kat == k && Acik(v)) giyili[k] = v; }
            }
        }

        public static void Kaydet()
        {
            if (gecici) return;
            var sb = new System.Text.StringBuilder(64);
            for (int i = 0; i < P.Length; i++) if (sahip[i]) { if (sb.Length > 0) sb.Append(','); sb.Append(i); }
            sb.Append(';'); for (int k = 0; k < KATEGORI_N; k++) { if (k > 0) sb.Append(','); sb.Append(giyili[k]); }
            PlayerPrefs.SetString(K_ILERLEME, I.Kaydet()); PlayerPrefs.SetString(K_DOLAP, sb.ToString());
            bekliyor = true; bekleT = Time.unscaledTime;
        }

        // Disk yazımı ertelenir (2026-12-12, performans taraması bulgu 3): Kaydet maç sonu ödül karesinde ve menü dokunuşunda
        // çağrılıyordu, PlayerPrefs.Save iOS'ta eşzamanlı plist yazımıdır (Birdie'de zafer karesi takılması, 2026-12-05).
        // Değerler bellekte hemen güncellenir; diske GameRoot ERTELE sn sonra maç dışındayken ya da uygulama arka plana geçerken yazar.
        public const float ERTELE = 1.5f;
        static bool bekliyor; static float bekleT;
        public static bool YazmaZamani { get { return bekliyor && Time.unscaledTime - bekleT >= ERTELE; } }
        public static void DiskeYaz() { if (!bekliyor) return; bekliyor = false; PlayerPrefs.Save(); }

        static int Ilk(int kat) { for (int i = 0; i < P.Length; i++) if ((int)P[i].kat == kat && P[i].bastan) return i; return 0; }
        // Parça kullanılabilir mi: satın alınmış, baştan verilmiş ya da seviyesi gelmiş.
        public static bool Acik(int i) { return sahip[i] || (P[i].seviye > 0 && I.Seviye >= P[i].seviye); }
        public static bool Kilitli(int i) { return !sahip[i] && P[i].seviye > 0 && I.Seviye < P[i].seviye; }
        public static bool SatinAl(int i)
        {
            if (Acik(i) || P[i].fiyat <= 0 || P[i].seviye > 0 || !I.Harca(P[i].fiyat)) return false;
            sahip[i] = true; Kaydet(); return true;
        }
        public static bool Giy(int i) { if (!Acik(i)) return false; giyili[(int)P[i].kat] = i; Kaydet(); return true; }
    }
}
