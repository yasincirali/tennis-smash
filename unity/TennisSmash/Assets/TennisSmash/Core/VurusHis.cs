// Temas anının sırası ve üç temas sınıfı (2026-12-28, yasin: "vuruş hissinden haz almalıyım"). His.cs (ses, titreşim, görsel), BallView.cs
// (topun çizimi) ve Match (donma) aynı sayıları okur; tool/unity_test/VurusHisTest.cs ölçer.
// Ölçüm (main b509767, 5.063 bot vuruşu, 60 kare/sn; çizilen topun hızı):
//  1. Ses, titreşim, halka ve donma parmağın karesinde geliyordu, raket topa GIRIS sn sonra değiyordu: donma raket daha geriye çekiliyken
//     bitiyor, vurma sesi boşa çalıyordu.
//  2. Top raketten kayarak çıkıyordu: 1, 5, 13, 20 m/sn … gerçek hızına 8 karede (0,13 sn) varıyordu. En yavaş çıkan Mükemmel vuruştu
//     (donma + ek ağır çekim), yani en iyi vuruş en yumuşak hissediliyordu.
//  3. Vuruşların %45'i "zayıf" ses ve çerçeve tıkırtısı alıyordu (kalite < Match.NEDEN_Q: koşturulmak da sayılıyordu), temiz sınıf %3'tü.
//  4. Mükemmel ve smaçta tam ekran parlama oyuncuyu ve vuruşunu örtüyordu.
// Şimdi sıra: parmak → raket topa girer (GIRIS) → aynı karede vurma sesi, titreşim, halka → donma raket topun üstündeyken → top tam hızıyla çıkar.
// Oyunun kuralı, topun yolu ve maç saati değişmez; yalnız görünüm ve donmanın yeri. Online'da donma yine yok, sıra aynı.
using System;

namespace TennisSmash.Core
{
    // Zayif: zamanı kaçan ya da gövdeden çok uzakta karşılanan top. Temiz: geri kalan her vuruş (koşturulmak oyuncunun hatası değil).
    public enum TemasSinif { Zayif, Temiz, Mukemmel }

    public static class VurusHis
    {
        // Raketin bekleme pozundan topa girmesi (gerçek sn; SporcuView.Temas.cs aynı sabiti okur). SES_ON: ses donanımı komuttan ~1–2 kare sonra
        // duyulur (Unity DSP tamponu 512 örnek), bu yüzden vurma sesi temastan bir kare (60 Hz) önce istenir. Telefonda kulakla denenmedi.
        public const float GIRIS = .05f, SES_ON = .017f;
        // Top çizimi: temas bitince top Core yolundaki yerine Ak sn'de yetişir; geride kaldığı süre doğrusal erir, böylece ilk kareden kendi hızının
        // (1 + ITIS) katıyla çıkar ve yavaşlar. Eski yumuşak geçiş (u²(3 − 2u)) sıfır hızla başlıyordu. ITIS sınıfa göre: zayıf top ağır ayrılır, mükemmel
        // fırlar. Süre geride kalınan süreden çıkar; sabit süreyle raketi geç gelen temiz vuruş mükemmelden hızlı çıkıyordu (servis hareketiyle birlikte ölçüldü).
        static readonly float[] ITIS = { .15f, .28f, .4f }; public const float AK_MIN = .04f;
        public static float Ak(TemasSinif s, float geri) { return Math.Max(AK_MIN, geri / ITIS[(int)s]); }
        // Bunun altı: kolun ucuyla yetişilen top. Volede top çok hızlı geldiği için 0,09 sn'lik küçük zaman farkı bile kaliteyi .17'ye indiriyor (sınır .1);
        // yer vuruşunun ölçüsüyle volelerin temizi hiç yoktu (makinede 250 zayıfa 5 temiz).
        public const float ZAYIF_Q = .2f, ZAYIF_Q_VOLE = .13f;
        // Donma (gerçek sn) temasın sınıfından: zayıfta yok, temizde türün kendisi (VurusTablo), mükemmelde Match.MUKEMMEL_DONMA.
        // Slice, drop, lob ve güvenlide de temiz temas bir kare tutulur: raketin topu tuttuğu görünsün.
        public const float TEMIZ_EN_AZ = .016f;

        public static TemasSinif Sinif(GameEvent e)
        {
            if (e.mukemmel) return TemasSinif.Mukemmel;
            if (e.super) return TemasSinif.Temiz;   // dolu güçle vurulan top zayıf duyulmaz
            if (e.tip == Ev.Servis) return !float.IsNaN(e.zamanlama) && Math.Abs(e.zamanlama) > Match.SERVIS_ZAMAN_ARALIK * .7f ? TemasSinif.Zayif : TemasSinif.Temiz;
            if (!float.IsNaN(e.zamanlama) && Math.Abs(e.zamanlama) > Match.ZAMAN_KOTU) return TemasSinif.Zayif;
            return e.kalite > 0f && e.kalite < (e.vurus == Vurus.Vole ? ZAYIF_Q_VOLE : ZAYIF_Q) ? TemasSinif.Zayif : TemasSinif.Temiz;
        }

        public static float Donma(TemasSinif s, float tur) { return s == TemasSinif.Zayif ? 0f : Math.Max(tur, TEMIZ_EN_AZ); }

        // Çizilen topun temas noktasından Core konumuna payı (0..1). mac = vuruştan beri maç sn, geri = temas bittiği anda maç saatinin ne kadar
        // önde olduğu (maç sn), t = temas bittikten sonra geçen gerçek sn, ak = Ak(sınıf, geri).
        public static float TopPay(float mac, float geri, float t, float ak)
        {
            if (mac <= 1e-5f) return 0f; float kalan = geri * Math.Max(0f, 1f - t / ak), u = 1f - kalan / mac;
            return u < 0f ? 0f : u > 1f ? 1f : u;
        }
    }
}
