// Oyuncumun kişisi: gövde (erkek / kadın), ten, saç biçimi ve saç rengi. Saf C# (UnityEngine yok); çizim Game/SporcuView'de,
// seçim ekranı Game/Menu.Karakter.cs'te, kayıt Game/Kayit'ta (dolap metninin "b=" alanı), birleştirme Core/Bulut.cs'te.
// Neden (2026-12-22, yol haritası madde 13: "Oyuncu yaratma: kadın oyuncu, ten ve saç seçimi"; yasin: "ikinci, üçüncü fazları
// bulunan geliştirmelerin hepsini de tamamla"). O güne kadar tek erkek gövde, tek ten ve tek saç vardı; seçim yoktu.
// Kurallar:
//  • Kişi satılmaz ve kilitlenmez: hepsi baştan açık (Birdie kararı "kimlik satılmaz"). Güç vermez, maçı etkilemez: Core'un
//    fiziği ve erişimi gövdeden habersizdir.
//  • Varsayılan, 2026-12-22 öncesinin oyuncusudur (erkek, TEN[2], dağınık saç, kestane): eski kayıt aynı görünür.
//  • Sıralar kimliktir: sona eklenir, araya eklenmez, silinmez (kayıt sırayla tutulur; KisiTest denetler).
//  • Saç biçimleri Resources/kesim/sac_<id>.bytes (Game/SporcuView.Sac.cs); hepsi iki gövdede de var ve her baş parçasının altına oturur. Her gövde kendi saç
//    seçimini hatırlar: gövde değişince öbürünün saçı kaybolmaz.
//  • Rakip aynı görünüm yolundan geçer (SporcuView), ek katman almaz. Kariyer rakibi varsayılan kişidir, arkadaş
//    maçında rakip arkadaşın kodundaki kişidir (Kod, KodOku).
using System;

namespace TennisSmash.Core
{
    public struct Kisi
    {
        public const int ERKEK = 0, KADIN = 1;
        public int beden, ten, sacE, sacK, renk;
        public bool secildi;   // oyuncu bu ekrandan bir kez seçti (kayda yazılır; false = hiç dokunulmadı, varsayılan)

        public static readonly string[] BEDEN_AD = { "Erkek", "Kadın" };
        // Açıktan koyuya. 2 = bugünkü ten (tool/karakter/tenis_tip.py RENK 'oy_ten').
        public static readonly string[] TEN = { "#F1CBAE", "#E6B18A", "#D9996B", "#B97B50", "#8B5636", "#5F3C28" };
        public const int TEN_ILK = 2;
        // Saç biçimi kimliği (FBX parça adı) ve oyuncunun gördüğü ad.
        public static readonly string[] SAC = { "anime", "kisa", "yan", "kazima", "orgu", "topuz", "atkuyrugu", "iki_orgu",
            "uzun", "kut", "afro", "kivircik", "mohikan", "rasta", "tek_orgu", "pompadur" };   // 2026-12-26: 8 yeni (tool/karakter/sac.py). 16 ile dolu: arkadaş kodunda saç 4 bit
        public static readonly string[] SAC_AD = { "Dağınık", "Kısa", "Yana taralı", "Kazıtma", "Sıkı örgü", "Topuz", "At kuyruğu", "İki örgü",
            "Dalgalı uzun", "Küt", "Afro", "Kıvırcık", "Mohikan", "Burgu", "Tek örgü", "Kabarık" };
        // Gövdenin saç listesi (gösterim sırası; ilk = varsayılan).
        // 2026-12-26: on altı saçın hepsi iki gövdede de vardır (aynı tarif, o gövdenin başına oturur); yalnız sıra farklıdır.
        static readonly int[] SAC_E = { 0, 1, 2, 15, 11, 3, 4, 10, 12, 13, 5, 8, 6, 9, 14, 7 }, SAC_K = { 6, 5, 7, 8, 14, 9, 11, 10, 4, 13, 1, 2, 0, 15, 12, 3 };
        public static int[] Saclar(int beden) { return beden == KADIN ? SAC_K : SAC_E; }
        public static readonly string[] RENK = { "#5B341F", "#1C1614", "#3A2416", "#8A5B34", "#CFA25A", "#A4482B", "#E6D8BC", "#8E8F92" };
        public static readonly string[] RENK_AD = { "Kestane", "Siyah", "Koyu kahve", "Kumral", "Sarı", "Kızıl", "Platin", "Gri" };

        public static Kisi Ilk { get { return new Kisi { beden = ERKEK, ten = TEN_ILK, sacE = SAC_E[0], sacK = SAC_K[0], renk = 0, secildi = false }; } }
        public int Sac { get { return beden == KADIN ? sacK : sacE; } }
        public Kisi SacSec(int sac) { var k = this; if (beden == KADIN) k.sacK = sac; else k.sacE = sac; return k; }
        public bool AyniGorunus(Kisi o) { return beden == o.beden && ten == o.ten && Sac == o.Sac && renk == o.renk; }

        // Kayıt: "beden,ten,sacE,sacK,renk". Eksik, bozuk ya da bu sürümün bilmediği değer varsayılana döner (diğerleri kalır).
        public string Yaz() { return beden + "," + ten + "," + sacE + "," + sacK + "," + renk; }
        public static Kisi Oku(string s)
        {
            var k = Ilk; if (string.IsNullOrEmpty(s)) return k; var p = s.Split(','); if (p.Length < 5) return k;
            k.secildi = true; k.beden = Al(p[0], BEDEN_AD.Length, k.beden); k.ten = Al(p[1], TEN.Length, k.ten);
            int e = Al(p[2], SAC.Length, k.sacE), d = Al(p[3], SAC.Length, k.sacK); if (Array.IndexOf(SAC_E, e) >= 0) k.sacE = e; if (Array.IndexOf(SAC_K, d) >= 0) k.sacK = d;
            k.renk = Al(p[4], RENK.Length, k.renk); return k;
        }
        // Arkadaş kodundaki 12 bit (Core/ArkadasKod.cs "kisi"): beden 1, ten 3, görünen saç 4, renk 4. Ten varsayılandan sayılır, böylece
        // 0 = varsayılan kişi: kişi seçimi olmayan sürümün kodu bugünkü rakip gibi görünür. Bilinmeyen değer varsayılana döner.
        public int Kod() { return beden << 11 | ((ten - TEN_ILK) & 7) << 8 | (Sac & 15) << 4 | (renk & 15); }
        public static Kisi KodOku(int v)
        {
            var k = Ilk; k.beden = (v >> 11) & 1; int t = (((v >> 8) & 7) + TEN_ILK) & 7, s = (v >> 4) & 15, r = v & 15;
            if (t < TEN.Length) k.ten = t; if (Array.IndexOf(Saclar(k.beden), s) >= 0) k = k.SacSec(s); if (r < RENK.Length) k.renk = r; return k;
        }
        static int Al(string s, int n, int yoksa) { int v; return int.TryParse(s, out v) && v >= 0 && v < n ? v : yoksa; }

        // Dolap metnindeki "b=" alanı ("sahip;giyili[;t=maske][;b=kişi]", Core/Bulut.cs). Yoksa null.
        public static string DolapAlani(string dolap)
        {
            if (string.IsNullOrEmpty(dolap)) return null;
            foreach (var p in dolap.Split(';')) if (p.StartsWith("b=", StringComparison.Ordinal) && p.Length > 2) return p.Substring(2);
            return null;
        }
    }
}
