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

## Unity MCP (isteğe bağlı, 2026-12-12)

Claude'un açık Unity Editor'ını görmesi için (gerçek kare süresi, konsol, sahne). Yalnız bilgisayarında, repoya girmez:
Unity'de **Window > Package Manager > + > Add package from git URL** → `https://github.com/CoderGamester/mcp-unity.git`,
sonra **Tools > MCP Unity > Server Window** → **Configure Claude Code**. Claude'u o bilgisayarda bu projede çalıştırınca bağlanır.
Kararın gerekçesi `docs/oyun_studyosu_araclari.md`.
