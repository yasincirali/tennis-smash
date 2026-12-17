// Kariyer: Dünya turu (2026-12-13, yasin: "menü, level gelişimi, coin kazanımı ... geliştir, iteratif olarak durma"; tur kaydı
// /mnt/project-files/tennis-smash/arge/tur-2-menu.md madde 7). Birdie'deki Dünya Turu'nun tenis karşılığı: dört turnuva, her biri
// üç tur (çeyrek final, yarı final, final). Turnuva kendi kortunda oynanır, rakipler turnuva ilerledikçe güçlenir.
// Kurallar:
//  • Maç kaybedilirse turnuvadan elenirsin ve turnuva baştan başlar; başka ceza yok (Top/XP maç ödülü yine gelir).
//  • Finali kazanınca kupa + kupa ödülü, sonraki turnuva açılır. Son turnuva (Dünya finali) tekrar tekrar oynanır; kupa sayısı birikir.
//  • Turnuva açılması yalnız oynayarak olur (Top'la açılmaz; seviye kuralıyla aynı çizgi).
//  • Güç rakibin Style'ını bozmaz, kopyasını sertleştirir: daha az hata, biraz daha hızlı ayak, daha erken tepki. Kişilik aynı kalır.
// Saf C#; kalıcılık metni Game katmanında (Kayit). Yeni kural = burada + tool/unity_test/BotMac.cs satırı.
using System;

namespace TennisSmash.Core
{
    public class Turnuva
    {
        public string ad, kisa; public int zemin; public float guc; public int kupaTop;
        public Turnuva(string ad, string kisa, int zemin, float guc, int kupaTop) { this.ad = ad; this.kisa = kisa; this.zemin = zemin; this.guc = guc; this.kupaTop = kupaTop; }
    }

    public class Kariyer
    {
        // zemin: 0 toprak, 1 sert, 2 çim (GameRoot.ZEMINLER sırası).
        public static readonly Turnuva[] T = {
            new Turnuva("Kulüp turnuvası", "Kulüp", 0, 0f, 120),
            new Turnuva("Şehir açık", "Şehir", 1, 1f, 180),
            new Turnuva("Çim kupası", "Çim", 2, 2f, 260),
            new Turnuva("Dünya finali", "Dünya", 1, 3f, 400),
        };
        public const int TUR_N = 3;
        public static readonly string[] TUR_AD = { "Çeyrek final", "Yarı final", "Final" };
        // Güç adımı başına: hata çarpanı (küçük = daha az hata), ayak hızı, tepki. BotMac "Kariyer" bölümü ölçer.
        public const float GUC_HATA = .07f, GUC_HIZ = .18f, GUC_TEPKI = .01f;
        // Tur galibiyeti ek Top'u (maç ödülünün üstüne): turnuva güçlendikçe artar.
        public static int TurTop(int t) { return 15 + 10 * t; }

        public int turnuva, tur, kupa;     // açık en ileri turnuva içinde şu anki turnuva ve tur; toplam kupa
        public int acik;                   // açılmış en ileri turnuva
        // Turnuva başına kupa (2026-12-13, kupa vitrini). Toplam `kupa` ile her zaman eşit tutulur.
        public readonly int[] kupaT = new int[T.Length];

        public Turnuva Simdi { get { return T[turnuva]; } }
        public static Style Rakip(int t, int tur)
        {
            var s = Style.Rakipler[(t + tur) % Style.Rakipler.Length].Clone(); float g = T[t].guc + tur * .25f;
            s.hata *= 1f - GUC_HATA * g; s.hiz += GUC_HIZ * g; s.tepki = Math.Max(.14f, s.tepki - GUC_TEPKI * g);
            return s;
        }
        public Style SimdiRakip { get { return Rakip(turnuva, tur); } }

        // Maç biçimi (2026-12-17, yasin: "Kariyerde normal maçlar kısa (tek set ya da kısa set), finaller daha uzun ama 3-4
        // dakikayı aşmasın"; seçim: "Tie-break maçları"). Bot ölçümü (tool/unity_test/BotMac.cs "Maç süresi", sayı başı ~15 sn):
        // 6 oyunluk set medyan 15,3 dk, 2 oyunluk kısa set bile 3,6 dk (%90'ı 9,3 dk); hedefe yalnız tie-break maçı sığar.
        // Çeyrek ve yarı final 7'lik tie-break (medyan ~3 dk), final 10'luk tie-break (medyan ~4,1 dk). İki fark kuralı geçerli.
        // Maç baştan süper tie-break olarak başlar (Skor.Sifirla: kazanilacakSet 1 + sonSetSuperTieBreak); taraflar her 6 sayıda değişir.
        public const int TB_TUR = 7, TB_FINAL = 10;
        public static bool FinalMi(int tur) { return tur >= TUR_N - 1; }
        public static SkorAyar Bicim(int turnuva, int tur)
        { return new SkorAyar { ciftler = false, kazanilacakSet = 1, sonSetSuperTieBreak = true, superTieBreak = FinalMi(tur) ? TB_FINAL : TB_TUR }; }
        public SkorAyar SimdiBicim { get { return Bicim(turnuva, tur); } }

        public struct Sonuc { public bool elendi, kupaAldi, sonrakiAcildi; public int ekTop; }
        public Sonuc MacBitti(bool kazandi)
        {
            var r = new Sonuc();
            if (!kazandi) { r.elendi = true; tur = 0; return r; }
            r.ekTop = TurTop(turnuva);
            if (tur < TUR_N - 1) { tur++; return r; }
            r.kupaAldi = true; kupa++; kupaT[turnuva]++; r.ekTop += T[turnuva].kupaTop; tur = 0;
            if (turnuva < T.Length - 1) { if (acik <= turnuva) { acik = turnuva + 1; r.sonrakiAcildi = true; } turnuva++; }
            return r;
        }
        // Açık bir turnuvayı seç (tur baştan). Açık değilse false.
        public bool Sec(int t) { if (t < 0 || t > acik || t >= T.Length) return false; if (t != turnuva) { turnuva = t; tur = 0; } return true; }

        public string Kaydet() { return "1;" + turnuva + ";" + tur + ";" + kupa + ";" + acik + ";" + string.Join(",", kupaT); }
        public bool Yukle(string s)
        {
            if (string.IsNullOrEmpty(s)) return false; var p = s.Split(';'); if (p.Length < 5 || p[0] != "1") return false; int v;
            if (int.TryParse(p[4], out v)) acik = Math.Max(0, Math.Min(T.Length - 1, v));
            if (int.TryParse(p[1], out v)) turnuva = Math.Max(0, Math.Min(acik, v));
            if (int.TryParse(p[2], out v)) tur = Math.Max(0, Math.Min(TUR_N - 1, v));
            if (int.TryParse(p[3], out v)) kupa = Math.Max(0, v);
            Array.Clear(kupaT, 0, kupaT.Length); int top = 0;
            if (p.Length > 5) { var q = p[5].Split(','); for (int i = 0; i < kupaT.Length && i < q.Length; i++) if (int.TryParse(q[i], out v)) { kupaT[i] = Math.Max(0, v); top += kupaT[i]; } }
            if (top != kupa)
            {
                // Eski kayıt (vitrin öncesi) yalnız toplamı tutuyordu: açılan her turnuvanın önceki finali kazanılmıştır (en az bir kupa),
                // artan kupalar en son kazanılabilecek turnuvaya yazılır. Toplam hiç değişmez.
                Array.Clear(kupaT, 0, kupaT.Length); int kalan = kupa;
                for (int i = 0; i < acik && kalan > 0; i++) { kupaT[i] = 1; kalan--; }
                if (kalan > 0) kupaT[acik == T.Length - 1 ? acik : Math.Max(0, acik - 1)] += kalan;
            }
            return true;
        }
    }
}
