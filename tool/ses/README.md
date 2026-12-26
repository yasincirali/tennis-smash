# Oyun sesleri

Klipler `unity/TennisSmash/Assets/Resources/ses/` altında; `uret.py` açık lisanslı gerçek kayıtlardan üretir. Oyuncu kaynakları
Ayarlar > Ses kayıtları'nda görür (`Resources/ses/LISANSLAR.txt`). Yeni kayıt eklenirse üç yer birlikte değişir: `uret.py`, `LISANSLAR.txt`, bu tablo.

## Kaynaklar ve lisanslar

Lisans metinleri depoların içindeki lisans dosyalarından okundu (2026-12-26). İki dolaylı yer var: 656112 numaralı kaydın lisansı
MinimumTennis'in `Bound Sound/license.txt` dosyasında, Freesound CC0 kliplerininki ESC-50'nin LICENSE dosyasında yazıyor; Freesound
sayfaları açılıp karşılaştırılmadı. TennisServeSound videolarında aynı kişi aynı kortta servis atıyor (sahibinin ders projesi çekimi). Hepsi ticari kullanıma ve herkese açık depoda durmaya izin verir.

| Kaynak (sürüm) | Sahibi | Lisans | Ne ister | Oyunda nerede |
|---|---|---|---|---|
| [TennisServeSound](https://github.com/TyeolRik/TennisServeSound) (cd96379), 30 gerçek servis videosunun sesi | TyeolRik | MIT | lisans metni ürünle gider | bütün vuruşlar, servis, uzak vuruşlar, file, bant, sekme |
| [Get Tension](https://github.com/sugi-juku/get-tension) (070f18e), tenis raketi teline tık | Yukihiko Sugimura | MIT | lisans metni ürünle gider | drop, vole, sert vuruş ve bantta tel tınısı |
| [Oculus Audio Pack 01](https://github.com/facebookincubator/Meta-open-sound/tree/main/corpora/oculus-audio-pack) (a35af6c) | Oculus VR, LLC | CC BY 4.0 | sahibinin adı ve lisans bağlantısı | ayak, iniş, savurma, soluk, kort ortamı, tribün mırıltısı |
| [Bounceing Ball 656112](https://freesound.org/people/ItsTheGoodstuff/sounds/656112/) (MinimumTennis deposundaki kesilmiş hali, af08642) | ItsTheGoodstuff | CC BY 4.0 | sahibinin adı ve lisans bağlantısı | sekmenin yakın katmanı |
| Freesound 115920, 115921 (issalcake), 25292, 25293 (freesound), 130330 (dianadesim), 138114 (snakebarney), 149465 (Clagnut), 181278 (toiletrolltube), 221567, 221568 (AlaskaRobotics) | parantez içinde | CC0 | yok | alkış, coşku, uğultu |
| Freesound 94343, 94344 (Ryding) | Ryding | CC0 | yok | kayma |
| Retail Therapy Sample Pack, Bouncy Ball 1–3 | Ben Burnes (abstractionmusic.com) | CC0 | yok | sekmenin lastik katmanı |
| Impact Sounds | Kenney (kenney.nl) | CC0 | yok | çerçeveye değen vuruş |
| [VCSL](https://github.com/sgossner/VCSL) (7f9e4b5), vibrafon ve marimba | Versilian Studios | CC0 | yok | menü, sayı, oyun, set, maç, mükemmel |

Freesound klipleri [ESC-50](https://github.com/karolpiczak/ESC-50) (33c8ce9) kopyasından alındı. O setin tamamı CC BY-NC'dir (ticari
kullanım yok) ama LICENSE dosyası her klibin kendi lisansını ayrı yazar: **yalnız `[CC0]` yazanlar** kullanılır, ötekiler hiç açılmaz.

## Sentez katmanları

Üç yerde ayrı kaydı bulunmayan katman kodla üretilir, gerçek kaydın altında kısık durur: topspin, slice ve lob'daki tel fırçası
(`firca`), açık kort ve salon yankısı (`oda`). Bunların dışındaki her ses gerçek kayıttan kesilir, süzülür ve perdesi değişir.

## Yeniden üretme

Kaynak depoları bir klasöre al (`git clone --filter=blob:none`), sonra `python3 tool/ses/uret.py <klasör>`; tek küme için sonuna adını yaz.
`uret.py` her klibin algılanan gücünü ve tepesini yazar. Dengeyi oyunun gerçek karışımından ölçmek için `VideoTuru -tssahne ses`.
