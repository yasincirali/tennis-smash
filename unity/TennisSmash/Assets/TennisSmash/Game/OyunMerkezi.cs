// Game Center: görev başarımları ve iki sıralama tablosu (2026-12-19, yasin: yol haritası 1. madde "Görev defteri ve Game
// Center: süresi dolmayan hedefler ve sıralama"). Birdie Smash Game/Basarim.cs yöntemi (Unity 6000.0.58f2'de TestFlight'ta
// çalışıyor): Unity'nin Social API'si iOS'ta GameCenterPlatform'dur (GameKit); Editor'de ve iOS dışında hiçbir şey çağrılmaz.
// Game Center yetkisi (com.apple.developer.game-center) fastlane beta_unity'de Xcode projesine eklenir, yalnız imza profili
// taşıyorsa (Birdie'deki blok; ios/fastlane/Fastfile). App Store Connect'te başarım ve tablo tanımları yasin'in adımı:
// YAPMAN_GEREKENLER.md "Game Center". Tanım yokken gönderilen değer kaybolmaz: kaynak yerel kayıttır, her girişte yeniden gider.
// Kurallar:
//  • Giriş isteği ilk açılışta değil: ilk maç bitince gelir (oyuncu oyunu görmeden izin ekranı görmesin); sonraki açılışlarda
//    perde açıkken istenir (maçtayken değil). Canlı maç ekranı girişi ayrıca ister (GirisIste). Çağrılar eşzamansız, oyunu durdurmaz.
//  • Gönderim yalnız maç sonunda, görev ödülü alınınca ve girişte. Ralli karesinde GameKit çağrısı yok (takılma kuralı).
//  • Aynı değer iki kez gönderilmez (son gönderilen bellekte).
//  • Başarım = görev zinciri (Core/Gorev.cs, 9 tane), ilerleme yüzdesi üçüncü kademeye göre. Tablolar: toplam galibiyet ve
//    en uzun ralli (kariyer maçında, kazanılmış ya da kaybedilmiş).
using TennisSmash.Core;
using UnityEngine;

namespace TennisSmash.Game
{
    public static class OyunMerkezi
    {
        public const string SIRA_GALIBIYET = "ts_sira_galibiyet", SIRA_RALLI = "ts_sira_uzun_ralli";
        public static bool Acik { get; private set; }   // giriş tamam: Görev defterinde Sıralama ve Başarımlar düğmeleri
        public static bool Destekli { get { return Application.platform == RuntimePlatform.IPhonePlayer; } }
        public static bool TurZorla;   // ekran turu: düğmeli hali çizilsin (Linux oyuncusunda Game Center yok)
        public static bool Gorunur { get { return Acik || TurZorla; } }
        static bool istendi;
        static readonly double[] gidenYuzde = new double[Gorev.N];
        static long gidenGal = -1, gidenRalli = -1;

        // Oyuncu en az bir maç bitirdiyse giriş istenir (bir kez; iOS reddedileni kendisi bir daha sormaz).
        public static void Giris()
        {
            if (istendi || Kayit.I.mac < 1 || !Destekli) return; istendi = true;
#if UNITY_IOS && !UNITY_EDITOR
            try { Social.localUser.Authenticate(GirisSonuc); }
            catch (System.Exception) { Acik = false; }
#endif
        }
        static void GirisSonuc(bool ok) { Acik = ok; if (ok) { Sifirla(); Gonder(); CanliBag.Hazirla(); } }
        // Canlı maç (2026-12-23): oyuncu istediği anda giriş, ilk maçı beklemeden. Sonuç bir kez bildirilir; iOS daha önce reddedilen
        // girişi kendisi yeniden sormayabilir, o zaman hayır döner ve ekran nereden açılacağını yazar.
        public static void GirisIste(System.Action<bool> bitti)
        {
            if (Acik || CanliBag.Sahte != null) { CanliBag.Hazirla(); bitti(true); return; }
            if (!Destekli) { bitti(false); return; } istendi = true;
#if UNITY_IOS && !UNITY_EDITOR
            try { Social.localUser.Authenticate((bool ok) => { GirisSonuc(ok); if (bitti != null) { var b = bitti; bitti = null; b(ok); } }); }
            catch (System.Exception) { bitti(false); }
#endif
        }
        static void Sifirla() { for (int i = 0; i < gidenYuzde.Length; i++) gidenYuzde[i] = -1; gidenGal = gidenRalli = -1; }

        // Yerel kayıttan Game Center'a: değişen başarım yüzdeleri ve tablo puanları.
        public static void Gonder()
        {
            if (!Acik) return;
            var G = Kayit.G;
            for (int i = 0; i < Gorev.N; i++)
            {
                double y = System.Math.Round(G.Yuzde(i), 1); if (y <= 0 || y <= gidenYuzde[i]) continue;
                gidenYuzde[i] = y; Basarim(Gorev.T[i].basarim, y);
            }
            long gal = Kayit.I.galibiyet; if (gal > 0 && gal != gidenGal) { gidenGal = gal; Puan(SIRA_GALIBIYET, gal); }
            long ral = G.enUzunRalli; if (ral > 0 && ral != gidenRalli) { gidenRalli = ral; Puan(SIRA_RALLI, ral); }
        }
        static void Basarim(string id, double yuzde)
        {
#if UNITY_IOS && !UNITY_EDITOR
            try { Social.ReportProgress(id, yuzde, (bool ok) => { }); } catch (System.Exception) { }
#endif
        }
        static void Puan(string tablo, long deger)
        {
#if UNITY_IOS && !UNITY_EDITOR
            try { Social.ReportScore(deger, tablo, (bool ok) => { }); } catch (System.Exception) { }
#endif
        }
        public static void SiralamaGoster()
        {
            if (!Acik) return;
#if UNITY_IOS && !UNITY_EDITOR
            try { Social.ShowLeaderboardUI(); } catch (System.Exception) { }
#endif
        }
        public static void BasarimGoster()
        {
            if (!Acik) return;
#if UNITY_IOS && !UNITY_EDITOR
            try { Social.ShowAchievementsUI(); } catch (System.Exception) { }
#endif
        }
    }
}
