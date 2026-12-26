// Skin baskıları (2026-12-26, yasin: "skin kısmı daha göze hitap eder olmalı, burada yine diğer oyunları düşün best
// practiceleri uygula"). Ölçüm (r274 kareleri): Efsane takımların ayakkabı, bant ve raketi düz renkti, desenler göğse çizilmişti ama
// maçta oyuncu arkadan görülür. Yöntem (Riot tema ve okunurluk yazıları, Naavik kozmetik yazısı, 2025 turnuva formaları):
//  • Her takım TEK fikirdir ve beş parçada sürer (Lav: kızgın top taşa çarpmış; Boğaz: gün batımında köprü ...).
//  • Büyük motif sırttadır; siluet, raket ölçüsü ve gövde değişmez. Işıyan yer azdır, top ve vuruş yönünü örtmez.
//  • Sınıf malzemeyle de okunur: Efsane'de altın yaldız, kor ışıması ya da cilalı kristal; Nadir'de baskı; Klasik'te örgü ve biye.
// Parça kimliği, adı, rengi, fiyatı ve yolu değişmedi (Core/Katalog.cs): sahip olunan parça sende kalır, yalnız çizimi yenilendi.
// Baskı dosyaları Resources/skin/<anahtar>_<parça>.png ve _m.png (maske: R metal, G ışıma, B parlaklık); çizen tool/skin/takimlar.py.
// Burada: hangi parçanın hangi baskıyı giydiği ve gövde atlasında boyadığı hücreler. KatalogTest dosyaların varlığını denetler.
using System.Collections.Generic;

namespace TennisSmash.Core
{
    public static class Skin
    {
        // Takım sırası Katalog.T ile aynı.
        static readonly string[] TAKIM = { "kulup", "toprak", "gece", "bogaz", "retro", "lav", "buz", "altin", "tur" };
        // Takımsız parçalar: katalog kimliği → baskı.
        static readonly Dictionary<int, string> TEK = new Dictionary<int, string> {
            { 4, "kaptan" }, { 5, "sampiyon" }, { Katalog.ALTIN_RAKET, "altinraket" }, { 75, "kort" }, { 77, "firtina" }, { 79, "gunbatimi" }, { 80, "gumus" }, { 81, "gumus" },
            { Katalog.DESTEK_ILK, "destek" }, { Katalog.DESTEK_ILK + 1, "destek" }, { Katalog.DESTEK_ILK + 2, "destek" } };
        public static readonly string[] KAT_DOSYA = { "forma", "sort", "raket", "ayakkabi", "bant" };

        // Parçanın baskı anahtarı; yoksa null (düz renk ya da eski desen).
        public static string Anahtar(int parca)
        {
            var p = Katalog.P[parca]; if (p.kat == Kategori.Sevinc) return null; string a;
            return p.takim >= 0 ? TAKIM[p.takim] : TEK.TryGetValue(parca, out a) ? a : null;
        }
        public static string Dosya(int parca) { string a = Anahtar(parca); return a == null ? null : a + "_" + KAT_DOSYA[(int)Katalog.P[parca].kat]; }

        // Gövde atlasının hücreleri (parça ağları gövdeyle ortak; ayrı yüzey eklenmez): forma yaka ve kol biyesini, ayakkabı çorabı, orta tabanı,
        // alt lastiği ve bağcığı boyar. null = varsayılan renk. tool/skin/takimlar.py EK ile aynı.
        public struct Ek { public string biye, corap, taban, lastik, bagcik; public Ek(string b, string c, string t, string l, string g) { biye = b; corap = c; taban = t; lastik = l; bagcik = g; } }
        static readonly Dictionary<string, Ek> EK = new Dictionary<string, Ek> {
            { "kulup", new Ek("#0F3B29", "#F4EEDF", "#F4EEDF", "#D8B75E", "#0F3B29") },
            { "toprak", new Ek("#F4EEDF", "#F4EEDF", "#F4EEDF", "#A8432A", "#5E2212") },
            { "gece", new Ek("#D7F23C", "#10163A", "#F1ECFF", "#D7F23C", "#D7F23C") },
            { "bogaz", new Ek("#F6F1E7", "#F6F1E7", "#F6F1E7", "#B3262E", "#B3262E") },
            { "retro", new Ek("#2B2F6B", "#F6F1E7", "#F6F1E7", "#E8508F", "#FFC83D") },
            { "lav", new Ek("#D0342C", "#1A1A1E", "#26262B", "#FF6A1A", "#FF8A2A") },
            { "buz", new Ek("#2E6E9E", "#FFFFFF", "#FFFFFF", "#4AA3E4", "#FFFFFF") },
            { "altin", new Ek("#D8B75E", "#17181C", "#17181C", "#D8B75E", "#17181C") },
            { "tur", new Ek("#E3B64C", "#F4EEDF", "#F4EEDF", "#D8B75E", "#F4EEDF") },
            { "destek", new Ek("#D8B75E", null, null, null, null) },
            { "firtina", new Ek("#F2F6FF", null, null, null, null) },
            { "gunbatimi", new Ek("#3B1C5A", null, null, null, null) },
            { "kort", new Ek("#14213D", null, null, null, null) },
            { "kaptan", new Ek("#F6F1E7", null, null, null, null) },
            { "sampiyon", new Ek("#14213D", null, null, null, null) },
            { "gumus", new Ek(null, "#F6F1E7", "#F6F1E7", "#14213D", "#F6F1E7") },
        };
        public static Ek EkRenk(string anahtar) { Ek e; return anahtar != null && EK.TryGetValue(anahtar, out e) ? e : default(Ek); }

        // Kor ışıması rallide nefes alır (yalnız Lav ve neon çizgiler): taban 1, ralli uzadıkça en çok 1,35. Güç vermez, topu örtmez.
        public static float Isi(float sn, int ralli, bool hareketAzalt)
        {
            float k = 1f + .35f * System.Math.Min(1f, ralli / 14f); if (hareketAzalt) return k;
            return k * (.90f + .10f * (float)System.Math.Sin(sn * 2.4f));
        }
    }
}
