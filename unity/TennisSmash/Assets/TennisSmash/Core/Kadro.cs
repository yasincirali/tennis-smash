// Adlı rakip kadrosu (2026-12-19, yasin: yol haritası madde 3 "Rakip kadrosu: 10–12 adlı rakip ve her biriyle karşılaşma
// geçmişi", "Hepsini yap paralelde"). Dünya turunun 12 maçı (4 turnuva × 3 tur) artık 3 tip yerine 12 adlı rakiple oynanır.
// 2026-12-20: yedi turnuva, 21 rakip (yeni üç turnuvanın dokuzu sonda).
// Kurallar:
//  • Adlar uydurmadır, gerçek oyunculara benzemez. Skor kutusu dar (Hud: 64 pt) olduğu için Style.ad soyaddır (≤ 5 harf),
//    tam ad Style.tamAd'dadır (Oyna ekranı, Rakipler listesi). Adlar çevrilmez; Dil.EN'de kendilerine eşlenir.
//  • Her rakip üç tipten birinin (Style.Duvar / Topcu / Kesici) kopyasıdır, tipin kimliğini bozmayan küçük bir farkla
//    (ör. daha hızlı ayak, daha sert servis, daha çok kısa top). Farklar tip değerlerinden en çok FARK_MAX oranında sapar;
//    BotMac "Rakip kadrosu" satırları her rakibin yenilebilir ve yenebilir kaldığını ölçer.
//  • Her turnuvada üç tipin üçü de vardır. Tur sırası (Kariyer.Rakip deneme 0) eski tip sırasıyla aynıdır ((t + tur) % 3),
//    bu yüzden kariyer denge ve maç süresi ölçümleri ilk denemede aynı tiplerle koşar. Turnuva yeniden başlayınca sıra döner.
//  • Görünüm: rakip ve oyuncu aynı katmanları kullanır; kadro yeni katman eklemez (yasin'in kuralı).
// Saf C#. Karşılaşma geçmişi Core/Kariyer.cs'te.
using System;

namespace TennisSmash.Core
{
    public static class Kadro
    {
        public const float FARK_MAX = .2f;   // bir rakibin değeri tipinin değerinden en çok %20 sapar (BotMac denetler)
        public static readonly string[] TIP_AD = { "Duvar", "Topçu", "Kesici" };

        static Style Yap(int tip, string tamAd, string ad, string ipucu, Action<Style> fark)
        {
            var s = Style.Rakipler[tip].Clone(); s.tip = tip; s.tamAd = tamAd; s.ad = ad; s.ipucu = ipucu; if (fark != null) fark(s); return s;
        }

        // Sıra: turnuva t'nin k. rakibi U[t * 3 + k], tipi (t + k) % 3 (0 Duvar, 1 Topçu, 2 Kesici).
        public static readonly Style[] U = {
            // Kulüp turnuvası (toprak)
            Yap(0, "Can Ilgaz", "Ilgaz", "Ilgaz her topa yetişir ama servisi zayıftır. Servisini karşıla, köşeleri sabırla aç.", s => { s.hiz = 5.2f; s.servis = .37f; s.hata = .92f; }),
            Yap(1, "Tobi Marsh", "Marsh", "Marsh çok sert servis atar ama yavaş koşar. Kısa topla öne çek.", s => { s.servis = 1f; s.hiz = 4.45f; }),
            Yap(2, "Luca Ferri", "Ferri", "Ferri hemen her topu keser, top alçak gelir. Dizlerini kır, sabırlı ol.", s => { s.kesme = .5f; s.kisa = .12f; }),
            // Şehir açık (sert)
            Yap(1, "Sven Ekdal", "Ekdal", "Ekdal her topa yüklenir ve sık hata yapar. Topu oyunda tut.", s => { s.hucum = .76f; s.hata = .86f; }),
            Yap(2, "Diego Sola", "Sola", "Sola sık kısa top atar. Öne hazır bekle, kısa topu derine it.", s => { s.kisa = .165f; s.kesme = .42f; }),
            Yap(0, "Kenji Mori", "Mori", "Mori çok az hata yapar ve erken hazırlanır. Ralliyi uzat, açığı bekle.", s => { s.hata = .92f; s.tepki = .21f; }),
            // Çim kupası (çim)
            Yap(2, "Oskar Lind", "Lind", "Lind keser ve fileye gelir. Lobla üstünden geç ya da yanından pas at.", s => { s.hucum = .36f; s.kesme = .47f; }),
            Yap(0, "Ilya Volk", "Volk", "Volk hiç saldırmaz, her topu geri yollar. Sayıyı sen aç, sert vuruşla bitir.", s => { s.hucum = .08f; s.hiz = 5.0f; }),
            Yap(1, "Noah Reed", "Reed", "Reed sert servis ve sert vuruşla kısa sayı arar. Servisi karşıla, ralliyi uzat.", s => { s.hiz = 4.7f; s.hata = .8f; }),
            // Dünya finali (sert)
            Yap(0, "Theo Laval", "Laval", "Laval sabırlı ve sağlamdır. Onu sağa sola koştur, açık köşeye bitir.", s => { s.hata = .93f; s.tepki = .21f; }),
            Yap(1, "Milo Varga", "Varga", "Varga sert vurur, hızlı servis atar. Ayağı ağır, köşeden köşeye oynat.", s => { s.hucum = .66f; s.servis = .95f; }),
            Yap(2, "Emre Doruk", "Doruk", "Doruk keser, kısa atar ve az hata yapar. Alçak topa hazır ol, derin oyna.", s => { s.hata = .87f; s.kisa = .15f; }),
            // 2026-12-20 (yol haritası madde 6): üç yeni turnuvanın rakipleri. Sona eklenir: kayıttaki karşılaşma geçmişi kadro sırasıyla
            // yazıldığı için eski on iki rakibin yeri değişmez. Blok b'nin k. rakibinin tipi (b + k) % 3 (eskilerle aynı kural).
            // Toprak kupası (toprak; 2026-12-23'e dek "İstanbul kupası"), blok 4. İlk ölçümde (CI 2026-12-20) toprakta Yardımlı bot bu rakiplerden Şehir açıktakinden çok
            // sayı alıyordu (kademe 1: %52,4 / Şehir %49,3); üçünün de hatası azaltıldı (tipten en çok %12–13).
            Yap(1, "Kerem Tunç", "Tunç", "Tunç toprakta ağır topspinle vurur, top yüksek sıçrar. Topu erken karşıla, geri çekilme.", s => { s.hucum = .78f; s.servis = .9f; s.hata = .72f; }),
            Yap(2, "Nico Avila", "Avila", "Avila keser ve kısa top atar, toprakta top yavaşlar. Öne hazır bekle, kısa topu derine it.", s => { s.kisa = .16f; s.hiz = 5.0f; s.hata = .8f; }),
            Yap(0, "Selim Aras", "Aras", "Aras toprakta her topu geri getirir. Sabırlı ol, açığı bulunca sert bitir.", s => { s.hata = .84f; s.hiz = 5.3f; }),
            // Gece kupası (sert, ışıklar altında), blok 5
            Yap(2, "Jonas Wirt", "Wirt", "Wirt alçak keser ve fileye gelir. Topu ayaklarına indir ya da lobla geç.", s => { s.hucum = .35f; s.kesme = .5f; }),
            Yap(0, "Mateo Cruz", "Cruz", "Cruz çok az hata yapar ve erken hazırlanır. Ralliyi uzat, köşeleri değiştir.", s => { s.tepki = .2f; s.servis = .45f; }),
            Yap(1, "Liam Hart", "Hart", "Hart sert servis atar ve ilk vuruşta bitirmek ister. Servisi derin karşıla, ralliyi uzat.", s => { s.servis = 1.05f; s.hiz = 4.4f; }),
            // Salon şampiyonası (kapalı sert kort), blok 6
            Yap(0, "Pavel Rusu", "Rusu", "Rusu salonda çok hızlı koşar ama saldırmaz. Sayıyı sen aç, açık köşeye bitir.", s => { s.hiz = 5.5f; s.hucum = .09f; }),
            Yap(1, "Felix Brand", "Brand", "Brand servisle sayı arar, rallide ayağı ağırdır. İlk topu geri yolla, köşeden köşeye oynat.", s => { s.servis = 1.08f; s.hata = .78f; }),
            Yap(2, "Yusuf Erol", "Erol", "Erol kısa ve kesik toplarla ritmi bozar. Dizlerini kır, topu oyunda tut.", s => { s.kisa = .15f; s.kesme = .49f; s.hata = .88f; }),
        };
        public static int N { get { return U.Length; } }
        public const int TURNUVA_BASI = 3;

        // Turnuva t, tur ve deneme (turnuvanın kaçıncı kez baştan başladığı) için kadro sırası. 2026-12-20: turnuvanın bloğu
        // Kariyer.T[t].kadro'dan (yeni turnuvalar araya girdi; eski turnuvalar eski bloklarını, yani eski rakiplerini korur).
        public static int No(int t, int tur, int deneme) { return Kariyer.T[t].kadro * TURNUVA_BASI + ((tur + Math.Max(0, deneme)) % TURNUVA_BASI); }
        public static int Blok(int no) { return no / TURNUVA_BASI; }
        public static int Turnuva(int no) { return Kariyer.Sira(Blok(no)); }
    }
}
