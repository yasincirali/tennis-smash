// AdMob kimlikleri (2026-12-22, yasin: "AdMob'u ekle"). Gizli değildir (istemci kodunda zaten bulunur). İkisi de boşken reklam
// tümüyle kapalıdır: tool/reklam_paket.py eklentiyi derlemeye eklemez, oyunda video düğmesi çizilmez, ağ isteği yapılmaz.
// Yasin AdMob'da uygulamayı ve "Ödüllü" birimini açınca iki değer buraya yazılır; sonraki TestFlight derlemesi eklentiyi
// (Google Mobile Ads 11.6.0, OpenUPM; Birdie Smash ile aynı) kendiliğinden ekler. Adımlar: YAPMAN_GEREKENLER.md "Ödüllü video".
namespace TennisSmash.Game
{
    public static class ReklamKimlik
    {
        public const string UYGULAMA = "";   // ca-app-pub-…~…
        public const string ODULLU = "";     // ca-app-pub-…/…
    }
}
