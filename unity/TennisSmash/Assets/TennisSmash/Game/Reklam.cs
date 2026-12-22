// Ödüllü video köprüsü (2026-12-22, yol haritası madde 15; yasin: "AdMob'u ekle"; Birdie Smash Game/ReklamSdk.cs düzeni).
// Kural Core/OdulluVideo.cs'te, düğmeler Game/Menu.Video.cs'te; burası yalnız Google Mobile Ads eklentisiyle konuşur.
//  • Eklenti yalnız kimlikler girilince derlemeye girer (Game/ReklamKimlik.cs, tool/reklam_paket.py; TS_ADMOB tanımı oradan gelir).
//    Tanım yokken Hazir hep false: düğme çizilmez, ağ isteği yok, rıza ya da izin penceresi açılmaz.
//  • Yalnız ödüllü video. Banner, geçiş reklamı ve kendiliğinden açılan video kodda da yok.
//  • Baslat: rıza sorusu (UMP; AB, BK ve İsviçre'de gerekir) ve SDK açılışı, ikinci maçtan sonraki menü dönüşünde: oyuncu önce
//    oyunu görsün. Rıza vermeyen oyuncu videosuz oynar, hiçbir şey kilitlenmez. İzleme izni (ATT) istenmez: reklam kimliği
//    okunmaz, App Privacy'de "Tracking" hayır kalır; bedeli biraz düşük gelir.
//  • Hazirla: maç başında sıradaki videoyu yükler (arka planda). Goster: bitti(true) yalnız SDK "ödül kazanıldı" dediyse;
//    yarıda kapanırsa false. Video boyunca oyun ve sesi durur. Reklam içeriği genel izleyici (G) sınırında.
//  • GizlilikGerekli / GizlilikAc: verilen rızayı değiştirme satırı (Ayarlar); gerekmeyen ülkede satır yok.
// Ekran turu (TurZorla): düğmeli hâl çizilsin diye video varmış gibi davranır; mağaza derlemesinde hiç açılmaz.
// Telefonda denenmedi.
using System;
using UnityEngine;
#if TS_ADMOB && UNITY_IOS && !UNITY_EDITOR
using GoogleMobileAds.Api;
using GoogleMobileAds.Ump.Api;
#endif

namespace TennisSmash.Game
{
    public static class Reklam
    {
        public static bool TurZorla;
#if TS_ADMOB && UNITY_IOS && !UNITY_EDITOR
        const float BEKLE = 60f;   // başarısız yüklemeden sonra (ağsız oyuncuyu yormaz)
        static bool basladi, acik, yukleniyor; static float sonDeneme = -999f; static RewardedAd video;

        public static bool Hazir { get { return video != null && video.CanShowAd(); } }
        public static void Baslat()
        {
            if (basladi) return; basladi = true;
            try
            {
                ConsentInformation.Update(new ConsentRequestParameters(), hata =>
                {
                    if (hata != null) Debug.LogWarning("Reklam rızası güncellenemedi: " + hata.Message);
                    ConsentForm.LoadAndShowConsentFormIfRequired(f =>
                    {
                        if (f != null) Debug.LogWarning("Reklam rıza formu: " + f.Message);
                        if (ConsentInformation.CanRequestAds()) Ac();
                    });
                });
                if (ConsentInformation.CanRequestAds()) Ac();   // önceki oturumda verilmiş rıza: beklemeden
            }
            catch (Exception e) { Debug.LogWarning("Reklam başlatılamadı: " + e.Message); }
        }
        static void Ac()
        {
            if (acik) return; acik = true;
            MobileAds.RaiseAdEventsOnUnityMainThread = true;
            MobileAds.SetiOSAppPauseOnBackground(true);
            MobileAds.SetRequestConfiguration(new RequestConfiguration { MaxAdContentRating = MaxAdContentRating.G });
            MobileAds.Initialize(durum => Hazirla());
        }
        public static void Hazirla()
        {
            if (!acik || yukleniyor || Hazir || Time.realtimeSinceStartup - sonDeneme < BEKLE) return;
            yukleniyor = true; sonDeneme = Time.realtimeSinceStartup;
            RewardedAd.Load(ReklamKimlik.ODULLU, new AdRequest(), (ad, hata) =>
            {
                yukleniyor = false;
                if (hata != null || ad == null) { Debug.LogWarning("Ödüllü video yüklenemedi: " + (hata != null ? hata.GetMessage() : "boş")); return; }
                video = ad; sonDeneme = -999f;
            });
        }
        public static void Goster(Action<bool> bitti)
        {
            if (!Hazir) { bitti(false); return; }
            var ad = video; video = null; bool kazandi = false, kapandi = false;
            Action kapat = () =>
            {
                if (kapandi) return; kapandi = true; AudioListener.pause = false;
                ad.Destroy(); sonDeneme = -999f; Hazirla(); bitti(kazandi);
            };
            ad.OnAdFullScreenContentClosed += () => kapat();
            ad.OnAdFullScreenContentFailed += h => { Debug.LogWarning("Ödüllü video açılamadı: " + h.GetMessage()); kazandi = false; kapat(); };
            AudioListener.pause = true;
            ad.Show(odul => kazandi = true);
        }
        public static bool GizlilikGerekli { get { try { return ConsentInformation.PrivacyOptionsRequirementStatus == PrivacyOptionsRequirementStatus.Required; } catch (Exception) { return false; } } }
        public static void GizlilikAc()
        {
            try { ConsentForm.ShowPrivacyOptionsForm(hata => { if (hata != null) Debug.LogWarning("Reklam gizliliği açılamadı: " + hata.Message); if (ConsentInformation.CanRequestAds()) Ac(); }); }
            catch (Exception e) { Debug.LogWarning("Reklam gizliliği açılamadı: " + e.Message); }
        }
#else
        public static bool Hazir { get { return TurZorla; } }
        public static bool GizlilikGerekli { get { return TurZorla; } }
        public static void Baslat() { }
        public static void Hazirla() { }
        public static void Goster(Action<bool> bitti) { if (bitti != null) bitti(TurZorla); }
        public static void GizlilikAc() { }
#endif
    }
}
