// Rakibin maç içi taktik değişimi (2026-12-17, yasin: "Rakip maçın ikinci yarısında ya da geride kalınca taktik değiştirsin
// (örneğin fileye çıkmak, kısa top)"). Gerçek teniste kaybeden oyuncu B planına geçer: arka çizgide sayı kaybeden fileye
// yüklenir (servis-vole, yaklaşma vuruşu, chip and charge), dipte bekleyen rakibi kısa topla öne çekip lobla geçer.
// Kural (Core, deterministik; yalnız taktik açıkken ek zar atılır, yoksa rasgele dizi eskisiyle aynı kalır):
//  • Karar oyun sonlarında verilir (taraf değiştirme anı, gerçek teniste plan orada değişir); sayı ortasında taktik değişmez.
//    Yalnız tie-break maçında (kariyer biçimi) oyun sonu olmadığından karar her TAKTIK_TB_ADIM sayıda bir verilir.
//  • Tetik: rakip geride (set geride, sette ≥ TAKTIK_GERIDE oyun geride ya da tie-break'te ≥ TAKTIK_GERIDE_TB sayı geride)
//    ya da maçın ikinci yarısı (önde olanın kazanmak için gereken oyunların ≥ TAKTIK_YARI'sını almış olması; maç uzunluğu
//    SkorAyar'dan okunur, kısa set ve süper tie-break'te de aynı kural çalışır).
//  • İlk plan kişilikten: kesen (Style.kesme > 0, chip and charge) ya da hücumcu (hucum ≥ TAKTIK_HUCUM) rakip fileye yüklenir,
//    öteki (Duvar gibi bekleyen) kısa topla öne çeker.
//  • Plan tutmazsa (en az TAKTIK_SURE oyun denendi, rakip hâlâ geride ve bu planla aldığından çok sayı kaybetti) öteki plana
//    geçer; maçta en çok TAKTIK_PLAN plan (ilk plan + iki geçiş). Önde giden rakip planını bırakmaz.
// Etkisi (yalnız rakip):
//  • File: yaklaşma eşiği derinleşir (arka çizgiden de çıkar), çıkma olasılığı ve kalite eşiği gevşer; güvenli topu yaklaşma
//    vuruşuna (slice ya da topspin) çevirir; ilk serviste TAKTIK_SV olasılıkla servis-vole. Vole ve smaç klipleri zaten var.
//  • Kısa: oyuncu arka çizgideyken drop eğilimi TAKTIK_KISA_EK artar (iyi temasla, q ≥ TAKTIK_KISA_Q); öne gelen oyuncuya eski
//    lob kuralı işler (Match.RakipVur).
//  • Style.fileci (2026-12-23, Çim ve Vole Kupası): maça File planıyla başlar, ilk serviste FILECI_SV olasılıkla servis-vole.
// Ekrana yazı yok (yeni metin + gösterge çakışması kuralı): oyuncu farkı kortta görür. Görünüm ve koç ipucu RakipTaktik'i okuyabilir.
// Ölçüm: tool/unity_test/BotMac.cs "Rakip taktiği" satırları.
using System;

namespace TennisSmash.Core
{
    public enum Taktik { Yok, File, Kisa }

    public partial class Match
    {
        public const float TAKTIK_YARI = .5f, TAKTIK_HUCUM = .5f;
        public const int TAKTIK_GERIDE = 2, TAKTIK_GERIDE_TB = 3, TAKTIK_SURE = 2, TAKTIK_PLAN = 3, TAKTIK_TB_ADIM = 3;
        public const float TAKTIK_FILE_DERIN = 1.5f, TAKTIK_FILE_Q = .1f, TAKTIK_FILE_EK = .45f, TAKTIK_SV = .45f, FILECI_SV = .85f, TAKTIK_YAKLAS_Q = .5f;
        public const float TAKTIK_KISA_EK = .16f, TAKTIK_KISA_Y = .5f, TAKTIK_KISA_Q = .55f;

        public Taktik RakipTaktik { get; private set; }
        public int TaktikDegisim { get; private set; }   // kurulan plan sayısı (0 = hep ilk oyun)
        // Ölçüm (BotMac): taktik başına (Taktik sırası) oynanan / rakibin kazandığı sayı, rakip vuruşu, drop ve fileye çıkış.
        public readonly int[] taktikSayi = new int[3], taktikKazandi = new int[3], taktikVurus = new int[3], taktikKisa = new int[3], taktikFile = new int[3];
        SkorAyar skorAyar; int oyunSay, taktikOyun, planKaz, planKay;

        // Önde olanın maçı kazanmak için gereken oyunların ne kadarını aldığı (0..1).
        public float MacIlerleme
        {
            get
            {
                var a = skorAyar; if (a == null) return 0f; float hedef = a.kazanilacakSet * a.setOyun, en = 0f;
                for (int i = 0; i < 2; i++)
                {
                    float tb = skor.TieBreakMi ? skor.TieBreakPuan(i) / (float)Math.Max(1, skor.SuperTieBreakMi ? a.superTieBreak : a.tieBreak) * (skor.SuperTieBreakMi ? a.setOyun : 1f) : 0f;
                    en = Math.Max(en, (skor.SetKazanilan(i) * a.setOyun + skor.SetOyunu(i) + tb) / hedef);
                }
                return Math.Min(1f, en);
            }
        }

        public bool RakipGeride
        {
            get
            {
                int s0 = skor.SetKazanilan(0), s1 = skor.SetKazanilan(1);
                if (s1 != s0) return s1 < s0;
                if (skor.SetOyunu(0) - skor.SetOyunu(1) >= TAKTIK_GERIDE) return true;
                return skor.TieBreakMi && skor.TieBreakPuan(0) - skor.TieBreakPuan(1) >= TAKTIK_GERIDE_TB;
            }
        }

        bool RakipOnde
        {
            get
            {
                int s0 = skor.SetKazanilan(0), s1 = skor.SetKazanilan(1);
                return s1 != s0 ? s1 > s0 : skor.SetOyunu(1) > skor.SetOyunu(0);
            }
        }

        Taktik IlkPlan { get { return stil.kesme > 0f || stil.hucum >= TAKTIK_HUCUM ? Taktik.File : Taktik.Kisa; } }

        // Match.Sayi'dan, skor güncellendikten hemen sonra.
        void TaktikSayi(int kim, Olay ol)
        {
            int k = (int)RakipTaktik; taktikSayi[k]++; if (kim == 1) { taktikKazandi[k]++; planKaz++; } else planKay++;
            // Tie-break maçında (kariyer biçimi, 2026-12-17) oyun sonu yok: karar her TAKTIK_TB_ADIM sayıda bir verilir
            // (yarım taraf değiştirme; 7'lik maç ~12 sayı sürer, plan kurulup bir kez değişebilsin diye).
            bool karar = (ol & Olay.Oyun) != 0 || (skor.SuperTieBreakMi && (skor.TieBreakPuan(0) + skor.TieBreakPuan(1)) % TAKTIK_TB_ADIM == 0);
            if (!karar) return;
            oyunSay++; if (skor.MacBitti || Antrenman || !o.taktik) return;
            if (RakipTaktik == Taktik.Yok)
            {
                if (RakipGeride || MacIlerleme >= TAKTIK_YARI) PlanKur(IlkPlan);
            }
            else if (TaktikDegisim < TAKTIK_PLAN && oyunSay - taktikOyun >= TAKTIK_SURE && RakipGeride && !RakipOnde && planKay > planKaz)
                PlanKur(RakipTaktik == Taktik.File ? Taktik.Kisa : Taktik.File);
        }

        void PlanKur(Taktik p) { RakipTaktik = p; TaktikDegisim++; taktikOyun = oyunSay; planKaz = planKay = 0; }

        // Taktik gücü: savunmacı rakip (Duvar) planı yarı şiddetle uygular, kimliği (uzun ralli, az kesme) korunur.
        // Ölçüm (CI, 2026-12-17): tam şiddette Duvar'ın drop + slice payı %21'e çıktı, botun Duvar'a galibiyeti 14 → 16/18.
        public float TaktikGuc { get { return Math.Min(1f, Math.Max(.5f, .4f + stil.hucum + stil.kesme)); } }
        bool FileTaktik { get { return RakipTaktik == Taktik.File; } }
        bool KisaTaktik { get { return RakipTaktik == Taktik.Kisa; } }
    }
}
