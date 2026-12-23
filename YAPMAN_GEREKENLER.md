# Yapman gerekenler (yasin)

Claude'un yapamadığı, senin elinle yapılacak adımlar. Biten satır silinir.

## TestFlight (2026-12-09)

1. **Bundle id kararı.** Kodda `com.tennissmash.app` yazılı (Editor/CiBuild.cs `Bundle`, ios/fastlane Fastfile + Matchfile + Appfile).
   İlk yüklemeden sonra değişmez; başka bir değer istiyorsan ilk build'den önce söyle.
2. **Repo secret'ları** (Settings > Secrets and variables > Actions). Birdie Smash reposundakilerle aynı değerler:
   `ASC_KEY_ID`, `ASC_ISSUER_ID`, `ASC_KEY_CONTENT`, `APPLE_ID`, `APPLE_TEAM_ID`, `ITC_TEAM_ID`,
   `MATCH_GIT_URL`, `MATCH_GIT_BASIC_AUTH`, `MATCH_PASSWORD`. Unity secret'ları (`UNITY_LICENSE`, `UNITY_EMAIL`,
   `UNITY_PASSWORD`) zaten var.
3. **Profil.** Actions > "iOS — Setup Match (one-time)" > Run workflow. Bundle id'yi Apple'a kaydeder ve imza profilini üretir.
   (Claude da tetikleyebilir; secret'lar girilince haber vermen yeter.)
4. **App Store Connect uygulama kaydı.** Apps > + > New App: platform iOS, ad (mağaza adı kararın), birincil dil,
   bundle id listeden `com.tennissmash.app` (3. adımdan sonra görünür), SKU serbest (ör. `tennissmash`).
   Bu adım API anahtarıyla yapılamıyor; kayıt olmadan yükleme reddedilir.
5. Sonra `main`'e birleşen ilk uygulama değişikliği TestFlight'a gider. TestFlight'ta iç test grubuna kendini ekle.

## Game Center: görev başarımları ve sıralama (2026-12-19)

Kod hazır: Görev defteri (Core/Gorev.cs) yerelde sayar, Game/OyunMerkezi.cs ilk maçtan sonra Game Center girişi ister ve
başarım yüzdesi ile iki tablo puanını gönderir. App Store Connect'te tanım yokken oyun yine sayar; tanım yapılınca bir sonraki
girişte hepsi gider, kayıp olmaz. Claude bu adımları yapamaz (ASC arayüzü).

1. **Developer › Identifiers › com.tennissmash.app › Capabilities › Game Center** işaretli mi bak (yeni App ID'lerde
   varsayılan açık). Kapalıysa işaretle, Save, sonra Actions › "iOS — Setup Match (one-time)" › force: true ile profili yenile.
   TestFlight günlüğünde "Profil Game Center yetkisi taşımıyor" uyarısı varsa bu adım eksik demektir; oyun yine yüklenir.
2. **ASC › Tennis Smash › Services › Game Center**: aç. Sürüm sayfasında Game Center kutusunu işaretle.
3. **Leaderboards › +** (Classic, Integer, Best Score, High to Low). **ID birebir aynı olmalı.**

| ID | TR ad | EN ad | Birim (TR / EN) |
|---|---|---|---|
| ts_sira_galibiyet | Toplam galibiyet | Total wins | galibiyet / wins |
| ts_sira_uzun_ralli | En uzun ralli | Longest rally | vuruş / shots |

4. **Achievements › +** ile 9 başarım (Hidden: No, Achievable More Than Once: No; toplam 750 puan, sınır 1000). İlerleme
   yüzdesi oyundan gelir (üçüncü kademeye göre). Her birine 1024×1024 görsel gerekir; istersen Claude üretir.

| ID | Puan | TR başlık / açıklama | EN başlık / açıklama |
|---|---|---|---|
| ts_gorev_mac | 40 | Kort müdavimi / 100 maç oyna. | Court Regular / Play 100 matches. |
| ts_gorev_galibiyet | 80 | Kazanan / 50 maç kazan. | Winner / Win 50 matches. |
| ts_gorev_ace | 80 | Ace ustası / 100 ace at. | Ace Master / Hit 100 aces. |
| ts_gorev_mukemmel | 80 | Tam zamanlama / 1000 mükemmel vuruş yap. | Perfect Timing / Make 1000 perfect shots. |
| ts_gorev_file | 80 | File hâkimi / Filede 60 sayı al. | Net Master / Win 60 points at the net. |
| ts_gorev_smac | 80 | Smaç kralı / Smaçla 30 sayı al. | Smash King / Win 30 points with a smash. |
| ts_gorev_uzun_ralli | 80 | Maratoncu / 60 uzun ralli kazan. | Marathoner / Win 60 long rallies. |
| ts_gorev_break | 80 | Servis kıran / Rakibin servisini 50 kez kır. | Breaker / Break serve 50 times. |
| ts_gorev_kupa | 150 | Kupa avcısı / 12 kupa kazan. | Trophy Hunter / Win 12 trophies. |

## Canlı maç: Game Center ve iki telefon (2026-12-23)

Sunucu, ücret ya da ek hesap yok; eşleşmeyi ve bağlantıyı Apple'ın Game Center'ı kurar (Plugins/iOS/TenisCanli.mm). Kod iki sahte
telefonla sınandı, gerçek Game Center'la **denenmedi**.

1. Yukarıdaki "Game Center" bölümünün 1. ve 2. adımı canlı maç için de şart: App ID'de yetki ve ASC'de sürüm sayfasındaki Game Center
   kutusu. Başarım ve tablo tanımları canlı maç için gerekmez.
2. Farklı sürümlerdeki iki oyuncu buluşsun istersen ASC › Services › Game Center'da "Multiplayer Compatibility" altında bu sürümleri birlikte işaretle.
   İşaretlenmezse Game Center yalnız aynı sürümü eşleştirir. Buluşan sürümler uyuşmuyorsa oyun kimin güncelleyeceğini yazar.
3. İki iPhone, iki ayrı Game Center hesabı, ikisinde de aynı TestFlight derlemesi. Denenecekler: davetle başlama, oda koduyla
   başlama, uygulama kapalıyken davet kabulü, Wi-Fi ile mobil internet arasında maç, uygulamadan 5 sn çıkıp dönme, uçak modu
   (20 sn sonra maç yarım kalmalı), rövanş, bir telefonda eski sürüm.

## iCloud kaydı: telefon değişince ilerleme kaybolmasın (2026-12-20)

Kod hazır: kayıt telefonda durmaya devam eder, aynısı iCloud'a da yazılır (Core/Bulut.cs, Plugins/iOS/TenisBulut.mm). Yetki
gelene kadar oyun bugünkü gibi yalnız telefonda kaydeder; hiçbir şey bozulmaz. Claude bu adımları yapamaz (Apple hesabı).

1. **Developer › Certificates, Identifiers & Profiles › Identifiers › com.tennissmash.app › Capabilities › iCloud**: işaretle.
   Açılan seçenekte CloudKit gerekmez (oyun yalnız anahtar-değer deposunu kullanır), kap (container) seçme. Save, onay
   penceresinde Confirm. Game Center işaretli kalsın.
2. **Profili yenile:** GitHub › Actions › "iOS — Setup Match (one-time)" › Run workflow › force: true. Eski profil iCloud'u
   taşımaz, yenisi taşır.
3. Sonraki TestFlight build'inde günlükte "iCloud açık" yazar. "Profil iCloud anahtar-değer yetkisi taşımıyor" uyarısı varsa
   1. ya da 2. adım eksik demektir; oyun yine yüklenir, kayıt yalnız telefonda kalır.
4. Telefonda Ayarlar › [adın] › iCloud'da oturum açık olmalı. App Store Connect'te ayrıca bir şey açılmaz.

Deneme: iki cihazda aynı Apple hesabıyla oyunu kur, birinde maç oyna, öbürünü aç (eşitleme birkaç saniye ile birkaç dakika
sürebilir; menüdeyken gelir).

## Ödüllü video: AdMob (2026-12-22)

Kod hazır (Core/OdulluVideo.cs, Game/Reklam.cs), kimlikler boş olduğu için kapalı: eklenti derlemeye girmez, oyunda düğme çıkmaz.

1. **admob.google.com** (Birdie'deki hesabın) › Apps › Add app › iOS › yayında değil › ad: Tennis Smash.
2. O uygulamada **Ad units › Add ad unit › Rewarded**. Ad: "Reward". Miktar ve ad serbest (oyun kendi ödülünü yazar).
3. **Privacy & messaging**: AB / BK rıza mesajını (GDPR) Tennis Smash için yayınla. iOS "IDFA açıklaması" mesajını açma: oyun izleme
   izni istemiyor.
4. İki kimliği Claude'a yaz (gizli değiller): uygulama kimliği `ca-app-pub-…~…` ve birim kimliği `ca-app-pub-…/…`.
   Claude bunları Game/ReklamKimlik.cs'e girer; sonraki TestFlight derlemesinde video açılır.
5. `murphysoft.app/app-ads.txt` Birdie için zaten varsa ek iş yok (yayıncı kimliği aynı).
6. Reklamlı derleme mağazaya gitmeden önce App Store Connect › **App Privacy** "Yes, we collect data": Identifiers › Device ID,
   Usage Data › Advertising Data ve Product Interaction, Diagnostics › Crash ve Performance. Hepsinde amaç Third-Party
   Advertising, Linked: No, Tracking: No. Age Rating › Advertising: Yes. Gizlilik metnine reklam paragrafı eklenir.
   (Liste Birdie'nin store_listing/app_privacy.md dosyasından; Google'ın "App Store data disclosure" sayfasıyla o gün karşılaştır.)

Kendi reklamına TestFlight'ta dokunma (geçersiz trafik sayılır).

## Uygulama içi ürünler: Top paketleri ve Destekçi paketi (2026-12-22)

Kod hazır (Core/Paket.cs, Game/Magaza.cs, Plugins/iOS/TenisMagaza.mm). Ürünler App Store Connect'te açılana kadar Dükkan'da paket bölümü
hiç görünmez.

1. App Store Connect › **Business**: Paid Apps anlaşması, banka ve vergi bilgisi etkin mi bak (Birdie'de satış varsa etkindir).
2. Tennis Smash › **Monetization › In-App Purchases › +**. **Kimlikler birebir aynı olmalı**, sonradan değişmez. Fiyatlar öneri, karar senin.

| Product ID | Tür | TR ad | EN ad | TR / EN açıklama | Öneri |
|---|---|---|---|---|---|
| com.tennissmash.app.top1500 | Consumable | Top tüpü | Can of balls | Görünüm için 1.500 top / 1,500 balls for looks | $0.99 |
| com.tennissmash.app.top4500 | Consumable | Top kutusu | Box of balls | Görünüm için 4.500 top / 4,500 balls for looks | $2.99 |
| com.tennissmash.app.top12000 | Consumable | Top sepeti | Basket of balls | Görünüm için 12.000 top / 12,000 balls for looks | $5.99 |
| com.tennissmash.app.destekci | Non-Consumable | Destekçi paketi | Supporter pack | Özel forma, raket, bant / Exclusive outfit | $4.99 |

3. Her ürüne inceleme görseli gerekir (Dükkan ekranı; Claude üretir). İlk ürünler bir uygulama sürümüyle birlikte incelemeye gider.
4. TestFlight'ta satın alma ücretsiz sınama ortamında çalışır (gerçek para çekilmez).

## App Store etkinlikleri: özel kupalar (2026-12-23)

Kupalar uygulamanın içinde hazır ve açılış günleri kodda (`Core/OzelKupa.cs`). Etkinliği App Store Connect'te sen oluşturursun
(Uygulama içi etkinlikler); "derin bağlantı" alanına aşağıdaki adres yazılır. Etkinlik bitince kupa oyunda açık kalır.

| Kupa | Açılış | Etkinliğin son günü | Bağlantı |
|---|---|---|---|
| İki Yaka Kupası / Two Shores Cup | 3 Mayıs 2027 | 16 Mayıs | `tennissmash://kupa/iki-yaka` |
| Toprak Maratonu / Clay Marathon | 21 Mayıs 2027 | 6 Haziran | `tennissmash://kupa/toprak-maratonu` |
| Çim ve Vole Kupası / Grass and Volley Cup | 25 Haziran 2027 | 11 Temmuz | `tennissmash://kupa/cim-ve-vole` |
| Projektör Kupası / Floodlight Cup | 27 Ağustos 2027 | 12 Eylül | `tennissmash://kupa/projektor` |
| Salon Sezonu Kupası / Indoor Season Cup | 12 Kasım 2027 | 28 Kasım | `tennissmash://kupa/salon-sezonu` |

Tarihi değiştirirsen `Core/OzelKupa.cs` içindeki `acilis`, `acilisAd` ve `onde` da değişmeli (KupaTest yazıyı denetler). Bağlantı
telefonda denenmedi: `tennissmash://kupa/iki-yaka?deneme` açılış gününden önce bütün kupaları o oturumda açar.

## Mağaza sayfası: destek ve gizlilik adresi

App Store Connect'te **Support URL** ve **Privacy Policy URL** boş. Adresleri Claude'a yaz ya da doğrudan gir; ikisi de yayın için şart.

## Unity MCP (isteğe bağlı, 2026-12-12)

Claude'un açık Unity Editor'ını görmesi için (gerçek kare süresi, konsol, sahne). Yalnız bilgisayarında, repoya girmez:
Unity'de **Window > Package Manager > + > Add package from git URL** → `https://github.com/CoderGamester/mcp-unity.git`,
sonra **Tools > MCP Unity > Server Window** → **Configure Claude Code**. Claude'u o bilgisayarda bu projede çalıştırınca bağlanır.
Kararın gerekçesi `docs/oyun_studyosu_araclari.md`.
