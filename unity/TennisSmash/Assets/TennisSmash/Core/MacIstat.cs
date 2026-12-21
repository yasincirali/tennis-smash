// Maç sonu istatistiği (2026-12-20, yol haritası madde 14, yasin: "İyileştirmelere devam et tüm planı tamamlaman lazım"):
// ilk servis yüzdesi, vuruş dağılımı ve hata nedenleri. Match zaten ace, çift hata, kazanılan sayı ve ralli hatasını taraf
// başına tutuyordu; ilk servis yalnız iki tarafın toplamıydı, vuruş türü ve hata nedeni maç boyunca hiç tutulmuyordu (neden
// yalnız GameEvent.neden ile anlık etikete gidiyordu). Bu dosya Match'e taraf ayrımlı sayaçları ekler ve maç bitince Game'in
// okuyacağı anlık görüntüyü (MacIstat) verir. Eski sayaçlar (ilkServisAtilan, ilkServisIceri) BotMac ölçümleri değişmesin diye
// olduğu gibi kalır.
//  • Vuruş adları gerçek tenisteki gibi (CLAUDE.md, raket hep sağ elde): smaç; topa sekmeden vurulan her vuruş vole (drop vole,
//    lob vole dahil, klipte de vole); öteki yer vuruşları elin tarafına göre forehand ya da backhand (Vur'daki bh: sol taraf ve
//    gövde topları backhand). Servis ayrı satırda (ilk servis yüzdesi, ace, çift hata).
//  • Kazanan vuruş: rakibin yetişemediği ralli vuruşu (ace ayrı sayılır). Hata: ralli vuruşunun fileye takılması ya da dışarı
//    düşmesi (Match.hataSayi ile aynı yerler); çift hata ayrı.
//  • Hata nedeni (yalnız benim vuruşum): oyuncunun ekranda gördüğü etiketin aynısı (His.cs sırası): zamanlama kötüyse Erken /
//    Geç, değilse kalitenin baskın cezası (Uzandın, Alçak top, Yüksek top, Koşarken, Zorlandın). Etiketsiz hata (temas iyiydi)
//    nedensiz sayılır; ekran yalnız etiketlileri sıralar, uydurma neden yazmaz.
//  • Let: tekrar edilen servis ilk servis sayılmaz (Kural 22); taraf ayrımlı sayaçta let'li atış geri alınır.
// Saf C# (UnityEngine yok).
using System;

namespace TennisSmash.Core
{
    public enum Darbe { Forehand, Backhand, Vole, Smac }

    public partial class Match
    {
        public const int DARBE_N = 4;
        public readonly int[] ilkAtilan = new int[2], ilkIceri = new int[2];                 // taraf ayrımlı ilk servis (let hariç)
        public readonly int[,] darbe = new int[2, DARBE_N], darbeKazanan = new int[2, DARBE_N], darbeHata = new int[2, DARBE_N];
        public readonly int[] hataFile = new int[2], hataAut = new int[2];                 // ralli hatasının türü (toplam = hataSayi)
        public readonly int[] hataNeden = new int[MacIstat.NEDEN_N];                       // benim ralli hatalarımın nedeni
        readonly int[] sonDarbe = new int[2]; int benSonNeden = -1;

        public static Darbe DarbeTur(Vurus tip, bool bh, bool havada)
        {
            if (tip == Vurus.Smac) return Darbe.Smac;
            if (tip == Vurus.Vole || havada) return Darbe.Vole;
            return bh ? Darbe.Backhand : Darbe.Forehand;
        }

        // Vur'dan: q zamanlama düzeltmesinden sonraki kalite, kaliteNeden bu vuruşun Kalite() çağrısından.
        void IstatVurus(int taraf, Vurus tip, bool bh, bool havada, bool muk, float zaman, float q)
        {
            int d = (int)DarbeTur(tip, bh, havada); sonDarbe[taraf] = d; darbe[taraf, d]++;
            if (taraf != 0) return;
            benSonNeden = -1;
            if (muk) return;
            if (!float.IsNaN(zaman) && Math.Abs(zaman) > ZAMAN_KOTU) benSonNeden = zaman < 0f ? MacIstat.N_ERKEN : MacIstat.N_GEC;
            else if (q < NEDEN_Q) benSonNeden = MacIstat.NedenNo(kaliteNeden);
        }
        // Ralli hatası (hataSayi[v]++ ile aynı yerde): v vuran taraf.
        void IstatHata(int v, bool file)
        {
            if (file) hataFile[v]++; else hataAut[v]++;
            darbeHata[v, sonDarbe[v]]++;
            if (v == 0 && benSonNeden >= 0) hataNeden[benSonNeden]++;
        }
        void IstatKazanan(int v) { darbeKazanan[v, sonDarbe[v]]++; }
    }

    // Maç bitince alınan anlık görüntü: Game (Menu) bunu gösterir, Match bir sonraki maçta yenilenir. Ekran turu örnek doldurur.
    public class MacIstat
    {
        public const int N_ERKEN = 0, N_GEC = 1, NEDEN_N = 7;
        // Etiketler oyuncunun maçta gördüğü yazılardır (Dil.cs'te İngilizceleri var: Early, Late, Stretched ...).
        public static readonly string[] NEDEN_AD = { "Erken", "Geç", Match.NEDEN_UZAN, Match.NEDEN_ALCAK, Match.NEDEN_YUKSEK, Match.NEDEN_KOSU, Match.NEDEN_BASKI };
        public static readonly string[] DARBE_AD = { "Forehand", "Backhand", "Vole", "Smaç" };
        public static int NedenNo(string n)
        {
            for (int i = 2; i < NEDEN_N; i++) if (NEDEN_AD[i] == n) return i;
            return -1;
        }

        public readonly int[] ilkAtilan = new int[2], ilkIceri = new int[2], ace = new int[2], ciftHata = new int[2], kazanan = new int[2], hata = new int[2], sayi = new int[2];
        public readonly int[] darbe = new int[Match.DARBE_N], darbeKazanan = new int[Match.DARBE_N], darbeHata = new int[Match.DARBE_N];   // benim
        public readonly int[] neden = new int[NEDEN_N];
        public int hataFile, hataAut, enUzunRalli;

        public static MacIstat Al(Match m)
        {
            var s = new MacIstat();
            for (int t = 0; t < 2; t++)
            {
                s.ilkAtilan[t] = m.ilkAtilan[t]; s.ilkIceri[t] = m.ilkIceri[t]; s.ace[t] = m.ace[t]; s.ciftHata[t] = m.ciftHata[t];
                s.hata[t] = m.hataSayi[t]; s.sayi[t] = m.kazanan[t];
                for (int d = 0; d < Match.DARBE_N; d++) s.kazanan[t] += m.darbeKazanan[t, d];
            }
            for (int d = 0; d < Match.DARBE_N; d++) { s.darbe[d] = m.darbe[0, d]; s.darbeKazanan[d] = m.darbeKazanan[0, d]; s.darbeHata[d] = m.darbeHata[0, d]; }
            for (int i = 0; i < NEDEN_N; i++) s.neden[i] = m.hataNeden[i];
            s.hataFile = m.hataFile[0]; s.hataAut = m.hataAut[0]; s.enUzunRalli = m.enUzunRalli;
            return s;
        }

        // Yüzde (yuvarlak); payda 0 ise -1 (ekran "–" yazar).
        public static int Yuzde(int pay, int payda) { return payda > 0 ? (int)Math.Round(100.0 * pay / payda, MidpointRounding.AwayFromZero) : -1; }
        public int IlkYuzde(int t) { return Yuzde(ilkIceri[t], ilkAtilan[t]); }
        public int VurusToplam { get { int n = 0; for (int d = 0; d < darbe.Length; d++) n += darbe[d]; return n; } }
        public int HataToplam { get { return hataFile + hataAut + ciftHata[0]; } }
        public int NedenliHata { get { int n = 0; for (int i = 0; i < NEDEN_N; i++) n += neden[i]; return n; } }

        // En sık k neden (sayısı 0 olan yazılmaz); eşitlikte önceki sıra (Erken, Geç, Uzandın ...) önde.
        public int[] EnSikNeden(int k)
        {
            var sira = new int[NEDEN_N]; for (int i = 0; i < NEDEN_N; i++) sira[i] = i;
            Array.Sort(sira, (a, b) => neden[a] != neden[b] ? neden[b].CompareTo(neden[a]) : a.CompareTo(b));
            int n = 0; while (n < k && n < NEDEN_N && neden[sira[n]] > 0) n++;
            var r = new int[n]; Array.Copy(sira, r, n); return r;
        }
    }
}
