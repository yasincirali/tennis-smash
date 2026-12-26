// Görünüm kataloğu: parçalar, desenler, sınıflar ve takımlar. Saf C# (UnityEngine yok): fiyat, seviye yolu ve takım kuralları
// Core testinde (tool/unity_test/KatalogTest.cs) ölçülür. Sahiplik ve kayıt Game/Kayit'ta, desen dokusu Game/Desen'de.
// Neden Core'a taşındı (2026-12-22, yasin: "marketi, level dizaynı ve top kazanma mekanizmasını inşa edelim. Marketi de
// dolduralım kaliteli skinlerle"): katalog 31 parçadan 82'ye çıktı; her seviyede açılan bir şey olması, takımların beş
// parçası ve fiyat bantları elle değil testle tutulsun diye. Eskiden Game/Kayit.cs içindeydi; Kayit.P aynı diziyi gösterir.
// Ölçüm (main b4626cf, BotMac + CI core günlüğü): bot 60 kariyer maçında 14.238 Top kazanıyordu (~237/maç, seviye, tur ve
// kupa dahil) + görev 2.430. Harcanacak her şey (beş yetenek 7.000 + 19 satılık parça 7.350) ~60 maçta bitiyordu, 13–30
// arası seviyelerde yalnız Top açılıyordu ve bütün parçalar tek renkti.
// Kurallar:
//  • Görünüm parçası güç vermez (güç yalnız yetenekten; Ilerleme.cs başı). Seviyeyle açılan parça satılmaz (Birdie kararı,
//    yasin 2026-11-01: seviye kapısı parayla aşılmaz). Süreli teklif, indirim, sezon ya da kaçırılınca giden parça yok.
//  • Parça kimliği dizideki sırasıdır: sona eklenir, araya eklenmez, silinmez (kayıt kimlikle tutulur). İlk 31 parça
//    (2026-12-10..20) olduğu gibi durur; KatalogTest değişmediklerini denetler. Kimlik arkadaş kodunda 8 bit: en çok 256 parça.
//  • Sınıf (Klasik / Nadir / Efsane) yalnız görünüş ve fiyat bandıdır. Efsane parça biraz parlak kumaş alır (Game/SporcuView).
//  • Takım: beş parça (forma, şort, raket, ayakkabı, bant). Beşi de sende olunca takım ödülü bir kez alınır; süresizdir, düğme
//    kaybolmaz. Satılan takımın ödülü fiyatının ~%8'i (yine harcamanın küçük bir geri dönüşü). Üç takım satılmaz, tur
//    yolunda parça parça açılır (Buz, Altın kuşak): uzun yolun hedefi.
//  • Desen formada ve şortta, oyuncu ile rakibin aynı ağında (oy_forma__forma, oy_sort__sort; ek katman yok). Raket deseni
//    üç renktir: çerçeve, boğaz ve sap, kordaj. Ayakkabı ve bant tek renktir (ayakkabının ikinci yuvası gövde atlası).
// Yeni parça = BURADA sona ekle + Core/Dil.cs EN adı + (resim) Resources/ui/esya_<kimlik>.png (Game/EsyaFoto ile çekilir).
using System;

namespace TennisSmash.Core
{
    // 2026-12-26 (yasin: "aksesuarlar falan da seçişebilmeli"): sona dört aksesuar yuvası. Her yuvada baştan gelen "yok" seçeneği var: parça çıkarılabilir.
    public enum Kategori { Forma, Sort, Raket, Ayakkabi, Bant, Sevinc, Bas, Goz, Bilek, Kulak }
    // Desenin uv anlamı (Editor/KarakterImport): u = 0 göğüs ortası … 1 sırt ortası (sağ ve sol aynalı), v = 0 etek … 1 yaka.
    public enum Desen { Duz, Bant, Cizgili, Ince, Panel, YanSerit, Degrade, Sevron }

    // Parçanın nereden geldiği (2026-12-22, tur yolu ve destekçi paketi). Normal: baştan, Top'la, seviyeyle ya da İlk adımlar'la.
    public enum Kaynak { Normal, TurYolu, Destek }

    public struct Parca
    {
        public Kategori kat; public string ad, renk; public int fiyat, seviye; public bool bastan;
        // 2026-12-22: ikinci ve üçüncü renk (null = yok: forma/şortta desen rengi, rakette boğaz ve kordaj varsayılanı), desen,
        // sınıf (0 Klasik, 1 Nadir, 2 Efsane) ve takım (-1 = yok).
        public string renk2, renk3; public Desen desen; public int sinif, takim; public Kaynak kaynak;
        public string model;   // aksesuar ağı (Resources/kesim/ak_<model>); null = yuva boş ya da (saç bandı, bant bilekliği) Bant parçasının rengi
        public Parca(Kategori k, string ad, string renk, int fiyat, int seviye, bool bastan = false)
        { kat = k; this.ad = ad; this.renk = renk; this.fiyat = fiyat; this.seviye = seviye; this.bastan = bastan; renk2 = renk3 = null; desen = Desen.Duz; sinif = 0; takim = -1; kaynak = Kaynak.Normal; model = null; }
        public Parca(Kategori k, string ad, Desen d, string renk, string renk2, string renk3, int sinif, int takim, int fiyat, int seviye)
        { kat = k; this.ad = ad; desen = d; this.renk = renk; this.renk2 = renk2; this.renk3 = renk3; this.sinif = sinif; this.takim = takim; this.fiyat = fiyat; this.seviye = seviye; bastan = false; kaynak = Kaynak.Normal; model = null; }
        // Aksesuar: model, üç renk (renk3 gözlükte cam), sınıf, fiyat (0 = baştan).
        public Parca(Kategori k, string ad, string model, string renk, string renk2, string renk3, int sinif, int fiyat) : this(k, ad, renk, fiyat, 0, fiyat == 0) { this.model = model; this.renk2 = renk2; this.renk3 = renk3; this.sinif = sinif; }
    }

    public struct Takim
    {
        public string ad; public int sinif, odul; public bool satilir;
        public Takim(string ad, int sinif, int odul, bool satilir) { this.ad = ad; this.sinif = sinif; this.odul = odul; this.satilir = satilir; }
    }

    public static class Katalog
    {
        public const int KATEGORI_N = 10, AKSESUAR_ILK = (int)Kategori.Bas;
        public static readonly string[] KAT_AD = { "Forma", "Şort", "Raket", "Ayakkabı", "Bant", "Sevinç", "Şapka", "Gözlük", "Bileklik", "Küpe" };
        public static readonly string[] SINIF_AD = { "Klasik", "Nadir", "Efsane" };
        public const int KLASIK = 0, NADIR = 1, EFSANE = 2;
        // Fiyat bantları (satılan yeni parçalar; KatalogTest). Eski 31 parça 200–900 arasıdır.
        public static readonly int[] BANT_ALT = { 200, 700, 1800 }, BANT_UST = { 900, 2500, 6000 };

        const Kategori F = Kategori.Forma, S = Kategori.Sort, R = Kategori.Raket, A = Kategori.Ayakkabi, B = Kategori.Bant, V = Kategori.Sevinc;
        const int K_ = KLASIK, N_ = NADIR, E_ = EFSANE;

        public static readonly Takim[] T = {
            new Takim("Kulüp klasik", KLASIK, 150, true),
            new Takim("Toprak ustası", NADIR, 500, true),
            new Takim("Gece seansı", NADIR, 500, true),
            new Takim("Boğaz", NADIR, 500, true),
            new Takim("Retro", EFSANE, 1200, true),
            new Takim("Lav", EFSANE, 1500, true),
            new Takim("Buz", EFSANE, 1000, false),
            new Takim("Altın kuşak", EFSANE, 1000, false),
            new Takim("Tur şampiyonu", EFSANE, 1000, false),   // 2026-12-22: şampiyon basamakları (Core/TurYolu.cs)
        };

        // fiyat > 0: Top'la alınır. seviye > 0: o seviyede kendiliğinden açılır (satılmaz). bastan: ilk açılışta sende.
        public static readonly Parca[] P = {
            // 0–30: 2026-12-10..20 (değişmez; eskiden Game/Kayit.cs)
            new Parca(F, "Klasik beyaz", "#F6F1E7", 0, 0, true),
            new Parca(F, "Toprak", "#E2703A", 400, 0),
            new Parca(F, "Gece", "#1B2A52", 300, 0),
            new Parca(F, "Çim kulübü", "#2F7D4F", 0, 6),
            new Parca(F, "Kaptan", "#B3262E", 900, 0) { sinif = N_ },
            new Parca(F, "Şampiyon", "#D7F23C", 0, 12) { sinif = N_ },
            new Parca(S, "Lacivert", "#14213D", 0, 0, true),
            new Parca(S, "Beyaz", "#F6F1E7", 250, 0),
            new Parca(S, "Toprak", "#C25A2B", 350, 0),
            new Parca(S, "Kömür", "#2B2F36", 0, 4),
            new Parca(R, "Klasik", "#14213D", 0, 0, true),
            new Parca(R, "Toprak", "#E2703A", 500, 0),
            new Parca(R, "Neon", "#D7F23C", 650, 0),
            new Parca(R, "Beyaz", "#F6F1E7", 0, 8),
            new Parca(A, "Beyaz", "#F6F1E7", 0, 0, true),
            new Parca(A, "Kırmızı", "#D0342C", 300, 0),
            new Parca(A, "Neon", "#D7F23C", 300, 0),
            new Parca(A, "Lacivert", "#14213D", 0, 3),
            new Parca(B, "Beyaz", "#F6F1E7", 0, 0, true),
            new Parca(B, "Limon", "#D7F23C", 200, 0),
            new Parca(B, "Toprak", "#E2703A", 200, 0),
            new Parca(B, "Lacivert", "#14213D", 0, 5),
            new Parca(B, "Kırmızı", "#D0342C", 350, 0),
            new Parca(B, "Siyah", "#22252B", 0, 10) { sinif = N_ },
            new Parca(V, "Yumruk", "#D8B75E", 0, 0, true),
            new Parca(V, "Selam", "#4D8F6A", 300, 0),
            new Parca(V, "Raket selamı", "#2F6E8F", 400, 0),
            new Parca(V, "Hadi!", "#C25A2B", 500, 0),
            new Parca(V, "Raket çevirme", "#7A4E9E", 650, 0),
            new Parca(V, "Zafer", "#B3262E", 800, 0) { sinif = N_ },
            new Parca(R, "Altın", "#D8B75E", 0, 0) { sinif = N_ },   // 30: ilk adımlar ödülü (Core/IlkAdim.cs), satılmaz

            // 31–35 Kulüp klasik (menü paleti: orman, krem, altın)
            new Parca(F, "Kulüp yakası", Desen.Bant, "#F4EEDF", "#0F3B29", "#D8B75E", K_, 0, 450, 0),
            new Parca(S, "Kulüp", Desen.YanSerit, "#0F3B29", "#F4EEDF", "#D8B75E", K_, 0, 350, 0),
            new Parca(R, "Kulüp", Desen.Duz, "#0F3B29", "#D8B75E", "#F4EEDF", K_, 0, 500, 0),
            new Parca(A, "Krem", Desen.Duz, "#F4EEDF", null, null, K_, 0, 300, 0),
            new Parca(B, "Orman", Desen.Duz, "#0F3B29", null, null, K_, 0, 200, 0),
            // 36–40 Toprak ustası
            new Parca(F, "Toprak ustası", Desen.Degrade, "#A8432A", "#F08A4B", "#F4EEDF", N_, 1, 1400, 0),
            new Parca(S, "Kil", Desen.YanSerit, "#F4EEDF", "#C25A2B", "#A8432A", N_, 1, 1000, 0),
            new Parca(R, "Kil", Desen.Duz, "#E2703A", "#4A2A1A", "#F4EEDF", N_, 1, 1600, 0),
            new Parca(A, "Kil", Desen.Duz, "#B8552A", null, null, N_, 1, 1000, 0),
            new Parca(B, "Kiremit", Desen.Duz, "#A8432A", null, null, N_, 1, 700, 0),
            // 41–45 Gece seansı
            new Parca(F, "Gece seansı", Desen.Degrade, "#10163A", "#4B2A7A", "#D7F23C", N_, 2, 1500, 0),
            new Parca(S, "Gece seansı", Desen.YanSerit, "#10163A", "#D7F23C", "#4B2A7A", N_, 2, 1100, 0),
            new Parca(R, "Gece seansı", Desen.Duz, "#1B1F3B", "#D7F23C", "#D7F23C", N_, 2, 1800, 0),
            new Parca(A, "Mor", Desen.Duz, "#4B2A7A", null, null, N_, 2, 1000, 0),
            new Parca(B, "Mor", Desen.Duz, "#7A4E9E", null, null, N_, 2, 700, 0),
            // 46–50 Boğaz (lacivert ve kırmızı çizgi)
            new Parca(F, "Boğaz", Desen.Cizgili, "#14213D", "#B3262E", "#F6F1E7", N_, 3, 1600, 0),
            new Parca(S, "Boğaz", Desen.Bant, "#14213D", "#B3262E", "#F6F1E7", N_, 3, 1000, 0),
            new Parca(R, "Boğaz", Desen.Duz, "#B3262E", "#14213D", "#F6F1E7", N_, 3, 1600, 0),
            new Parca(A, "Martı grisi", Desen.Duz, "#9AA5B1", null, null, N_, 3, 900, 0),
            new Parca(B, "Bordo", Desen.Duz, "#7A1E2C", null, null, N_, 3, 700, 0),
            // 51–55 Retro
            new Parca(F, "Retro", Desen.Bant, "#F6F1E7", "#2BB3A3", "#E8508F", E_, 4, 3200, 0),
            new Parca(S, "Retro", Desen.YanSerit, "#2BB3A3", "#F6F1E7", "#E8508F", E_, 4, 2600, 0),
            new Parca(R, "Retro", Desen.Duz, "#E8508F", "#2BB3A3", "#F6F1E7", E_, 4, 3800, 0),
            new Parca(A, "Turkuaz", Desen.Duz, "#2BB3A3", null, null, E_, 4, 2400, 0),
            new Parca(B, "Pembe", Desen.Duz, "#E8508F", null, null, E_, 4, 1800, 0),
            // 56–60 Lav
            new Parca(F, "Lav", Desen.Degrade, "#1A1A1E", "#D0342C", "#FF8A2A", E_, 5, 4200, 0),
            new Parca(S, "Lav", Desen.Bant, "#1A1A1E", "#FF8A2A", "#D0342C", E_, 5, 2800, 0),
            new Parca(R, "Lav", Desen.Duz, "#FF5A1F", "#1A1A1E", "#FFB347", E_, 5, 4800, 0),
            new Parca(A, "Lav", Desen.Duz, "#D0342C", null, null, E_, 5, 2600, 0),
            new Parca(B, "Kor", Desen.Duz, "#FF8A2A", null, null, E_, 5, 2000, 0),
            // 61–65 Buz (seviye yolu, satılmaz)
            new Parca(F, "Buz", Desen.Sevron, "#DDF0FB", "#7FC8F8", "#FFFFFF", E_, 6, 0, 30),
            new Parca(S, "Buz", Desen.YanSerit, "#DDF0FB", "#7FC8F8", "#FFFFFF", E_, 6, 0, 26),
            new Parca(R, "Buz", Desen.Duz, "#BFE6FF", "#2E6E9E", "#FFFFFF", E_, 6, 0, 28),
            new Parca(A, "Buz", Desen.Duz, "#BFE6FF", null, null, E_, 6, 0, 22),
            new Parca(B, "Buz", Desen.Duz, "#7FC8F8", null, null, E_, 6, 0, 18),
            // 66–70 Altın kuşak (seviye yolu, satılmaz)
            new Parca(F, "Altın kuşak", Desen.Panel, "#17181C", "#D8B75E", "#F4EEDF", E_, 7, 0, 25),
            new Parca(S, "Altın kuşak", Desen.YanSerit, "#17181C", "#D8B75E", "#F4EEDF", E_, 7, 0, 20),
            new Parca(R, "Gece altını", Desen.Duz, "#17181C", "#D8B75E", "#D8B75E", E_, 7, 0, 15),
            new Parca(A, "Altın", Desen.Duz, "#D8B75E", null, null, E_, 7, 0, 23),
            new Parca(B, "Altın", Desen.Duz, "#D8B75E", null, null, E_, 7, 0, 16),
            // 71–81 seviye yolunun tek parçaları (her seviyede bir şey açılsın: 2, 7, 11, 13, 14, 17, 19, 21, 24, 27, 29)
            new Parca(S, "Antrenman", Desen.Duz, "#5A6270", null, null, K_, -1, 0, 2),
            new Parca(F, "Kulüp çizgisi", Desen.Ince, "#F4EEDF", "#0F3B29", "#0F3B29", K_, -1, 0, 7),
            new Parca(R, "Orman", Desen.Duz, "#2F7D4F", "#0F3B29", "#F4EEDF", K_, -1, 0, 11),
            new Parca(A, "Çim", Desen.Duz, "#2F7D4F", null, null, K_, -1, 0, 13),
            new Parca(F, "Kort çizgisi", Desen.YanSerit, "#F6F1E7", "#14213D", "#D8B75E", N_, -1, 0, 14),
            new Parca(S, "Gece çizgisi", Desen.Panel, "#14213D", "#D7F23C", "#F6F1E7", N_, -1, 0, 17),
            new Parca(F, "Fırtına", Desen.Cizgili, "#3A4250", "#14213D", "#C9CED6", N_, -1, 0, 19),
            new Parca(R, "Zümrüt", Desen.Duz, "#1E8C6E", "#0F3B29", "#DDF0E8", N_, -1, 0, 21),
            new Parca(F, "Gün batımı", Desen.Degrade, "#E2703A", "#7A4E9E", "#F4EEDF", E_, -1, 0, 24),
            new Parca(B, "Gümüş", Desen.Duz, "#C9CED6", null, null, N_, -1, 0, 27),
            new Parca(A, "Gümüş", Desen.Duz, "#C9CED6", null, null, N_, -1, 0, 29),
            // 82–86 Tur şampiyonu (şampiyon basamakları, satılmaz; Core/TurYolu.cs PARCA sırasıyla gelir). Kulüp moru ve altın.
            new Parca(F, "Tur şampiyonu", Desen.Sevron, "#4F1C7E", "#D8B75E", "#F4EEDF", E_, 8, 0, 0) { kaynak = Kaynak.TurYolu },
            new Parca(S, "Tur şampiyonu", Desen.YanSerit, "#F4EEDF", "#4F1C7E", "#D8B75E", E_, 8, 0, 0) { kaynak = Kaynak.TurYolu },
            new Parca(R, "Tur şampiyonu", Desen.Duz, "#4F1C7E", "#D8B75E", "#F4EEDF", E_, 8, 0, 0) { kaynak = Kaynak.TurYolu },
            new Parca(A, "Tur şampiyonu", Desen.Duz, "#5E2A93", null, null, E_, 8, 0, 0) { kaynak = Kaynak.TurYolu },
            new Parca(B, "Tur şampiyonu", Desen.Duz, "#4F1C7E", null, null, E_, 8, 0, 0) { kaynak = Kaynak.TurYolu },
            // 87–89 Destekçi paketi (tek seferlik satın alma, Core/Paket.cs). Yalnız görünüm.
            new Parca(F, "Destekçi", Desen.Panel, "#F4EEDF", "#B3262E", "#D8B75E", E_, -1, 0, 0) { kaynak = Kaynak.Destek },
            new Parca(R, "Destekçi", Desen.Duz, "#B3262E", "#D8B75E", "#F4EEDF", E_, -1, 0, 0) { kaynak = Kaynak.Destek },
            new Parca(B, "Destekçi", Desen.Duz, "#B3262E", null, null, E_, -1, 0, 0) { kaynak = Kaynak.Destek },
            // 90–117 Aksesuarlar (2026-12-26). Baştakiler bedava; fiyatlar sınıf bandında. Seviye ve takım bağı yok.
            new Parca(Kategori.Bas, "Saç bandı", "bant", "#F6F1E7", null, null, K_, 0),   // rengi ve baskısı Bant parçasından
            new Parca(Kategori.Bas, "Başı açık", null, "#4B7F69", null, null, K_, 0),
            new Parca(Kategori.Bas, "Beyaz şapka", "sapka", "#F4EEDF", "#0F3B29", "#D8B75E", K_, 0),
            new Parca(Kategori.Bas, "Lacivert şapka", "sapka", "#14213D", "#F4EEDF", "#B3262E", K_, 350),
            new Parca(Kategori.Bas, "Kulüp şapkası", "sapka", "#0F3B29", "#D8B75E", "#F4EEDF", K_, 600),
            new Parca(Kategori.Bas, "Ters şapka", "sapka_ters", "#B3262E", "#14213D", "#F4EEDF", N_, 900),
            new Parca(Kategori.Bas, "Beyaz siperlik", "siperlik", "#F6F1E7", "#14213D", "#D7F23C", K_, 300),
            new Parca(Kategori.Bas, "Limon siperlik", "siperlik", "#D7F23C", "#14213D", "#F4EEDF", K_, 450),
            new Parca(Kategori.Bas, "Kiremit bandana", "bandana", "#A8432A", "#F4EEDF", "#F0B45A", N_, 800),
            new Parca(Kategori.Bas, "Gece bandanası", "bandana", "#1B1F3B", "#D7F23C", "#7A4E9E", N_, 1200),
            new Parca(Kategori.Bas, "Altın şapka", "sapka", "#17181C", "#D8B75E", "#D8B75E", E_, 2200),
            new Parca(Kategori.Goz, "Gözlüksüz", null, "#4B7F69", null, null, K_, 0),
            new Parca(Kategori.Goz, "Koyu cam", "gozluk", "#17181C", "#17181C", "#23272E", K_, 500),
            new Parca(Kategori.Goz, "Turuncu cam", "gozluk", "#F4EEDF", "#F4EEDF", "#E2571E", N_, 900),
            new Parca(Kategori.Goz, "Mavi ayna", "gozluk", "#14213D", "#14213D", "#2E8FD0", N_, 1300),
            new Parca(Kategori.Goz, "Altın ayna", "gozluk", "#17181C", "#17181C", "#D8A83C", E_, 2000),
            new Parca(Kategori.Bilek, "Bant bilekliği", "bilek", "#F6F1E7", null, null, K_, 0),   // rengi ve baskısı Bant parçasından
            new Parca(Kategori.Bilek, "Bileksiz", null, "#4B7F69", null, null, K_, 0),
            new Parca(Kategori.Bilek, "Uzun bileklik", "bilek_genis", "#F6F1E7", "#0F3B29", "#D8B75E", K_, 250),
            new Parca(Kategori.Bilek, "Şeritli bileklik", "bilek_genis", "#14213D", "#F4EEDF", "#D7F23C", K_, 450),
            new Parca(Kategori.Bilek, "Kort saati", "saat", "#17181C", "#C9CED6", "#F4EEDF", N_, 1000),
            new Parca(Kategori.Bilek, "Altın saat", "saat", "#5A2E1C", "#D8B75E", "#F4EEDF", E_, 2400),
            new Parca(Kategori.Bilek, "Zincir bileklik", "zincir", "#D8B75E", null, null, N_, 800),
            new Parca(Kategori.Kulak, "Küpesiz", null, "#4B7F69", null, null, K_, 0),
            new Parca(Kategori.Kulak, "Küçük küpe", "kupe", "#D8B75E", null, null, K_, 0),
            new Parca(Kategori.Kulak, "Gümüş halka", "kupe_halka", "#C9CED6", null, null, K_, 500),
            new Parca(Kategori.Kulak, "Altın halka", "kupe_halka", "#D8B75E", null, null, N_, 900),
            new Parca(Kategori.Kulak, "Top küpe", "kupe_top", "#D8B75E", "#D7F23C", "#F4EEDF", N_, 1100),
        };
        public const int AKS_ILK = 90;
        public const int TUR_ILK = 82, DESTEK_ILK = 87, DESTEK_N = 3;
        public const int ALTIN_RAKET = 30;   // P içindeki sırası (kimlik); Kayit.IlkAl verir
        public const int ESKI_N = 31;        // 2026-12-22 öncesi parça sayısı (KatalogTest: bunlar değişmez)

        public static bool Satilir(int i) { return P[i].fiyat > 0 && P[i].seviye == 0; }
        // Bir takımın parçaları (katalog sırasıyla). Ayırmasız: çağıran diziyi verir, dönen adet.
        public static int TakimParca(int t, int[] cikti)
        {
            int n = 0; for (int i = 0; i < P.Length && n < cikti.Length; i++) if (P[i].takim == t) cikti[n++] = i;
            return n;
        }
        public static int TakimFiyat(int t) { int f = 0; for (int i = 0; i < P.Length; i++) if (P[i].takim == t) f += P[i].fiyat; return f; }
        // Takımın beş parçası da açık mı (acik: Kayit.Acik; Core sahipliği bilmez).
        public static bool TakimTamam(int t, Func<int, bool> acik)
        {
            int n = 0; for (int i = 0; i < P.Length; i++) if (P[i].takim == t) { if (!acik(i)) return false; n++; }
            return n > 0;
        }
        public static int TakimSahip(int t, Func<int, bool> acik) { int n = 0; for (int i = 0; i < P.Length; i++) if (P[i].takim == t && acik(i)) n++; return n; }
        public static int TakimAdet(int t) { int n = 0; for (int i = 0; i < P.Length; i++) if (P[i].takim == t) n++; return n; }

        // Kategorinin görünüm sırası (Oyuncum): baştan gelen önce, sonra sınıf, sonra erişim bedeli (fiyat; seviye parçası
        // seviye × 250 Top sayılır: seviye yolunda nerede olduğu). Eşitlikte kimlik sırası. Sonuç her çağrıda aynı.
        public static int Sirala(int kat, int[] cikti)
        {
            int n = 0; for (int i = 0; i < P.Length && n < cikti.Length; i++) if ((int)P[i].kat == kat) cikti[n++] = i;
            for (int a = 1; a < n; a++) { int x = cikti[a], b = a - 1; while (b >= 0 && Anahtar(cikti[b]) > Anahtar(x)) { cikti[b + 1] = cikti[b]; b--; } cikti[b + 1] = x; }
            return n;
        }
        static long Anahtar(int i)
        {
            var p = P[i]; long bedel = p.bastan ? 0 : p.fiyat > 0 ? p.fiyat : p.seviye > 0 ? p.seviye * 250L : 1000L;
            return ((p.bastan ? 0L : 1L + p.sinif) * 1000000L + bedel) * 1000L + i;
        }

        // Seviyede açılan parçalar (seviye yolu ve maç sonu "Yeni açılanlar").
        public static int SeviyeParca(int seviye, int[] cikti)
        {
            int n = 0; for (int i = 0; i < P.Length && n < cikti.Length; i++) if (P[i].seviye == seviye) cikti[n++] = i;
            return n;
        }
    }
}
