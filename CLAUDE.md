# Claude Development Guidelines — Tenis (çalışma adı Tennis Smash)

Bağımsız tenis mobil oyunu (yasin 2026-12-08: "Birdie dinamiklerini örnek alarak padel ve tenis", "hepsi ayrı uygulama",
"güçlü yanımız oynanış, animasyonlar o sporun doğasına uygun", "HTML değil, Birdie gibi Unity", "tasarım dili farklı
olabilir ama mekanikler benzer olsun"). Ad, bundle id ve mağaza kaydı yasin'in kararı; `Tennis Smash` geçici addır.
Çalışma biçimi, push saatleri (hafta içi 08:00–18:30 TR push/PR/merge yok) ve HIG kontrolü Birdie Smash ile aynıdır.

- **Unity 6 (6000.0.58f2)**, proje `unity/TennisSmash`. `Core/` saf C# (UnityEngine yok), sabit adım 1/240, float;
  `Game/` yalnız görünüm ve girdi. Yeni kural = Core değişikliği + `tool/unity_test/BotMac.cs` kontrol satırı.
- **Doğrulama:** `bash tool/core_test.sh` (FizikOlc: gerçek tenis sayıları; SkorTest; BotMac: bot maçları). Unity bulutta yok.
- **Ortak dosyalar (padel ile):** `Core/Ball.cs` (bizde yazılır) ve `Core/Skor.cs` + `SkorTest.cs` (padelde yazılır);
  kopyalar `/mnt/project-files/raket-ortak/` üzerinden eşitlenir, yalnız namespace satırı değişir. Ortak paket henüz yok.
- **Birdie'den alınan his:** kaydırmanın yönü hedef, hızı vuruş türü; vuruş anında ağır çekim; Yardımlı / Yarı yardımlı /
  Pro; her olay üç kanal (ses + titreşim + görsel). Performans ve takılma sorunu olmaz; hareket anatomik akıcı olur
  (tek uzuv pozu yok), raket hep sağ elde. Klip sözleşmesi `docs/hareket_sartnamesi.md`.
- **TestFlight (2026-12-09):** `main`'e birleşme → `ios-testflight.yml` (ubuntu'da Unity Xcode projesi, macOS'ta fastlane
  `beta_unity`; match dalı `harcliklarim`, Birdie ile ortak). Secret eksikse kapı atlar. Testçi notu `store_listing/whats_new.txt`
  (sade dil, simge yok), sürüm adı `store_listing/surum.txt`. Bundle id tek karar: `CiBuild.Bundle` + `ios/fastlane`.
  yasin'in elle adımları `YAPMAN_GEREKENLER.md`.
- Kaynak yorumları karar kaydıdır ("neden", tarihle). Repoya secret yazılmaz. Birdie reposuna dokunulmaz (yalnız okunur).
- Skill: Unity işi `birdie-unity` (yöntem aynı), karakter `3d-animator` + `birdie-karakter`, arayüz `ui-ux-pro-max`,
  `unslop`, hareket `animate` / `apple-design`; kod keşfi önce `codebase-memory-mcp`.
