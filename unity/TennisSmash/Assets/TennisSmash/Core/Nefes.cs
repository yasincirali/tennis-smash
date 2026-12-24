// Nefes ve yorgunluk (2026-12-24, yasin: "Yorgunluk da dinamiklere eklenmeli ralli uzadıkça nefes azalmalı"). 2026-12-20'nin uzun
// ralli yorgunluğunun (10 vuruştan sonra iki tarafın sapması vuruş başına +%10) üstüne kurulur: sayaç yerine her oyuncunun kendi nefesi.
// Gerçek tenis: sayının içinde yük koşulan yoldan ve sert vuruştan gelir; sayı arası 25 sn nefesin çoğunu, 90 sn'lik taraf değişimi
// kalanını geri verir. Yorulan oyuncunun önce isabeti, sonra ayağı düşer (isabet kaybı hız kaybından çok daha büyüktür).
// Kural (iki tarafa aynı, yalnız harcama rakibin kişiliğine göre ±%10; canlı maçta iki telefonda aynı):
//  • Azalma, yalnız rallide: metre başına NEFES_METRE + vuruş başına NEFES_VURUS (servis dahil), sert vuruş ve smaçta NEFES_SERT fazlası.
//    Durduğu yerde bekleyen (< NEFES_DUR_HIZ) az az toparlar: rakibi koşturmak onu yorar, yüksek ve yavaş top sana nefes aldırır.
//  • Etki NEFES_ESIK'in altında başlar (ortalama rallide ~10. vuruş, eski eşikle aynı yer), 0'da tamdır: sapma ×(1 + YORGUN_SAPMA),
//    koşu hızı −YORGUN_HIZ, vuruştan sonra yerinden kalkış ×(1 + YORGUN_TOPAR). Tepki ve zamanlama penceresi değişmez: parmak hep aynı.
//  • Sayı arası eksiğin NEFES_KALAN'ı kalır; taraf değişiminde (tek oyunlardan sonra) tam dolar. Ara online'da kısaysa da kural aynı.
//    Servis hatası ve let'te dolmaz. Antrenmanda yorgunluk yok.
//  • Rakip kişiliği (Style.efor): Duvar %10 az, Topçu %10 çok harcar (gerçekte de savunmacı oyuncu en dayanıklısıdır). Oyuncu hep 1.
//  • Satılmaz: dayanıklılık yeteneği, eşya ya da videoyla nefes yok.
// Ekran ve ses: Match.Nefes(taraf) 0..1, Match.Yorgun(taraf) 0..1. Ölçüm: tool/unity_test/BotMac.cs "Nefes" satırları.
using System;

namespace TennisSmash.Core
{
    public partial class Match
    {
        public const float NEFES_METRE = .009f, NEFES_VURUS = .028f, NEFES_SERT = .018f, NEFES_DUR = .02f, NEFES_DUR_HIZ = .5f, NEFES_ESIK = .6f, NEFES_KALAN = .3f;
        public const float YORGUN_SAPMA = 1.8f, YORGUN_HIZ = .15f, YORGUN_TOPAR = .5f, NEFES_DOLUS = .45f;

        public float Nefes(int taraf) { return A(taraf).nefes; }
        // 0 = dinç, 1 = nefesi bitti. Eşiğin üstünde hep 0.
        public static float YorgunPay(float nefes) { return nefes >= NEFES_ESIK ? 0f : Math.Min(1f, (NEFES_ESIK - nefes) / NEFES_ESIK); }
        public float Yorgun(int taraf) { return YorgunPay(A(taraf).nefes); }
        public static float YorgunCarpan(float nefes) { return 1f + YORGUN_SAPMA * YorgunPay(nefes); }
        static float KosuHiz(Athlete a) { return a.hiz * (1f - YORGUN_HIZ * YorgunPay(a.nefes)); }

        void NefesVur(int taraf, Vurus tip) { if (!Antrenman) NefesAl(A(taraf), NEFES_VURUS + (tip == Vurus.Sert || tip == Vurus.Smac ? NEFES_SERT : 0f)); }
        void NefesAl(Athlete a, float n) { a.nefes = Math.Max(0f, a.nefes - n * (a == op && !o.canli ? stil.efor : 1f)); }
        // Kos'tan her Tik. Rallide yol harcar; sayı arasında hedefe (NefesDinlen) dolar.
        void NefesTik(Athlete a, float dt)
        {
            if (Antrenman) return;
            if (faz == Faz.Ralli)
            {
                float s = a.Surat;
                if (s < NEFES_DUR_HIZ) a.nefes = Math.Min(1f, a.nefes + NEFES_DUR * dt); else NefesAl(a, s * dt * NEFES_METRE);
                a.nefesH = a.nefes;
            }
            else if (faz == Faz.Ara) a.nefes += (a.nefesH - a.nefes) * Math.Min(1f, dt / NEFES_DOLUS);
        }
        // Sayı bitti: servise kadar ulaşılacak nefes. ServisKur hedefi yazar (arayı erken geçmek nefes kaybettirmez).
        void NefesDinlen(bool degisim_) { for (int i = 0; i < 2; i++) { var a = A(i); a.nefesH = degisim_ ? 1f : 1f - (1f - a.nefes) * NEFES_KALAN; } }
        void NefesServis() { me.nefes = me.nefesH; op.nefes = op.nefesH; }
    }
}
