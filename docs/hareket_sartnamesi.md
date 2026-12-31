# Tennis Smash: Hareket Şartnamesi v1 (tekler)

Durum: taslak, 2026-12-08. Sahibi: animasyon lideri. Kaynak hat: Birdie Smash `tool/karakter/` (Blender bpy, anahtar poz, `sample()`, FBX → Unity) ve `Core/Match.cs` klip sözleşmesi. Bu belge kod değildir; Core ve karakter hattı bunu okuyup uygular.

## 0. Kırmızı çizgiler

| Kural | Anlamı |
|---|---|
| Sahibin çıtası | Güçlü taraf oynanış. Hareket sporun doğasına uyar: servis atışı, forehand/backhand, split step, vole. |
| "Kalas yok" | Hiçbir klip tek uzuv pozu olamaz. Her fazda kalça, gövde, omuz, dirsek, bilek, boş kol, baş ve ayaklar birlikte hareket eder (bölüm 2 tabloları, kapı bölüm 5). |
| Raket HEP sağ elde | Backhand kendi klibidir, aynalama yok. İki elli backhandde sağ el alt el olarak sapı tutar; sol el yalnız destek ekler, rakete tek başına sahip olmaz. |
| Titreme yok | Klip geçişleri kütleli (bölüm 4 geçiş süreleri), faz yolla ilerler, kare atlama kapısı var. |
| Core hesaplar, klip gösterir | Temas anı, yeri ve zamanı Core'dan gelir; klip o noktaya yetişecek şekilde çizilir. |

Birdie ile fark: badmintonda raket hafif, vuruş kısa, ayak işi sıçrama ağırlıklıdır. Tenis'te raket ağır ve vuruş zinciri uzundur (bacak, kalça, gövde, kol); hazırlık erken başlar, temas noktası gövdeden uzak ve öndedir, ayaklar sahada daha çok koşar. Birdie klibini yeniden adlandırarak kullanmayız.

## 1. Klip listesi (48 klip)

Örnekleme: Birdie ile aynı. 30 fps, anahtar poz kare ızgarasına oturur, Unity arayı doldurur. `n` = poz sayısı, `hit` = temas pozunun indeksi, `CLIP_HIT = (hit + 0,05) / n`, `PREP_KARE` = hazırlık bekleme karesi (geri salınım tepesi). Süre sütunu klibin Core'dan bağımsız nominal oynatma süresidir; ileri salınım süresini Core `SALINIM` ile ezer. El: `S` = yalnız sağ, `S+L` = sağ tutar, sol destek (sapta veya boğazda). Öncelik: P0 ilk oynanabilir, P1 v1 tamamı, P2 cila.

Kare sayıları ve süreler başlangıç değeridir, Blender'da ölçülüp ezilir.

### 1.1 Duruş ve ayak işi

| id | Amaç | Tür | n | Süre | Temas | El | Ö |
|---|---|---|---|---|---|---|---|
| idle_ready | Hazır duruş (atletik, 2026-12-17): ayaklar omuzdan biraz geniş, kalça geride, gövde öne eğik, dizler bükük, raket gövdenin ortasında önde | döngü | 8 | 1,6 sn | yok | S+L (iki el sapta, §10) | P0 |
| ready_return | Karşılama duruşu (atletik): idle_ready tabanı, ağırlık iki ayak arasında daha belirgin salınır | döngü | 8 | 1,4 sn | yok | S+L | P0 |
| bekle_<tip>, karsi_<tip> | Rakibin bekleme duruşları (2026-12-17): alcak (geniş, alçak, salınım), dik (dik, rahat, raket ucu yukarı), zipla (parmak ucunda sekme; karşılamada da). Rakip maç başına birini rastgele seçer | döngü | 8 | | yok | S+L | P1 |
| split | Split step: rakip temasına zamanla küçük sıçrama, yerinde | tek atış | 7 | 0,30 sn (hava ~0,12) | iniş kare 4 (`LAND_KARE`) | S+L | P0 |
| shuffle_r / shuffle_l | Yan kayma (2 adım/döngü), omuz net'e dönük | döngü | 8 | 0,70 sn | yok | S+L | P0 |
| kros_r / kros_l | Çapraz koşu (hızlı yan hareket) | döngü | 8 | 0,60 sn | yok | S | P1 |
| sprint_fwd | Öne koşu, hafif eğim, raket kolu yakın | döngü | 8 | 0,55 sn | yok | S | P0 |
| backpedal | Kısa geri adım, yüz net'e dönük | döngü | 8 | 0,80 sn | yok | S+L | P1 |
| turn_back_r / turn_back_l | Dön ve geri koş (lob): kalça önde, omuz ve baş sonra dönüş | tek atış | 8 | 0,35 sn | yok | S | P1 |
| run_back_r / run_back_l | Sırtı net'e koşu (lob takibi), baş omuz üstünden topa bakar | döngü | 8 | 0,60 sn | yok | S | P1 |
| adj_step_r / adj_step_l | Küçük ayar adımı (~0,25 m), vuruş öncesi ince konumlama | tek atış | 5 | 0,25 sn | yok | S+L | P1 |
| recover_kros_r / recover_kros_l | Geniş vuruş sonrası merkeze çapraz toparlanma | döngü (2 devir) | 6 | 0,50 sn | yok | S | P2 |

### 1.2 Yer vuruşları

| id | Amaç | n | Süre | hit | PREP | El | Ö |
|---|---|---|---|---|---|---|---|
| fh_open | Açık duruş forehand drive (varsayılan ritim vuruşu) | 12 | 1,0 sn | 7 | 3 | S (bırakma sonrası sol boğaza döner) | P0 |
| fh_topspin | Alçaktan yükseğe topspin (diz hizası topa) | 12 | 1,0 sn | 7 | 3 | S | P0 |
| fh_high | Omuz üstü forehand (yüksek sekme) | 12 | 1,0 sn | 6 | 3 | S | P1 |
| fh_slice | Forehand slice (kısa top, savunma) | 10 | 0,9 sn | 5 | 2 | S | P1 |
| bh2_drive | Varsayılan backhand, iki elli, drive/topspin | 12 | 1,0 sn | 7 | 3 | S+L (sağ alt el sapta, sol üst el sapta) | P0 |
| bh2_high | İki elli yüksek backhand (omuz hizası) | 12 | 1,0 sn | 6 | 3 | S+L | P1 |
| bh1_slice | Tek elli backhand slice (ayrı klip) | 10 | 0,9 sn | 5 | 2 | S (sol kol geriye açılır) | P0 |
| return_block_fh / return_block_bh | Kompakt servis karşılama: kısa geri salınım, gövde bloğu | 6 | 0,5 sn | 3 | 1 | S / S+L | P0 |

Neden iki elli varsayılan: modern tenis ve amatör oyuncuların büyük çoğunluğu iki elli oynar (yaklaşık, genel gözlem). İki el sapı kilitlediği için yüksek tempolu servis karşılamada ve uzak topta raket yüzü daha az döner, bu da tek parmakla yönlendirilen oyunda kontak hatası ve görsel tutarlılık demektir. Tek elli slice ayrı klip olarak kalır: kaçan savunma vuruşunun gerçek tenis karşılığıdır ve erişim menzilini artırır (bh_stretch de tek elli). Karar sahibe açık soru 1.

### 1.3 Ağ oyunu ve özel vuruşlar

| id | Amaç | n | Süre | hit | PREP | El | Ö |
|---|---|---|---|---|---|---|---|
| fh_volley / bh_volley | Kısa blok vole, bilek sabit, adım önde. Backhand vole tek elli | 6 | 0,45 sn | 3 | 1 | S | P1 |
| fh_half_volley / bh_half_volley | Yarım vole (sekme dibi), diz çok bükük, yüz yere yakın | 6 | 0,45 sn | 3 | 1 | S | P2 |
| overhead | Smaç (ayakta), servisin kısaltılmış kupa pozu | 12 | 1,0 sn | 7 | 3 | S, sol kol topu işaret eder | P0 |
| overhead_jump | Sıçrayarak smaç, yüksek lob | 14 | 1,1 sn | 8 | 3 | S | P2 |
| fh_lob / bh2_lob | Lob: dikey yay, alçak başlayıp yüksek biter | 10 | 0,9 sn | 6 | 2 | S / S+L | P1 |
| fh_drop / bh_drop | Drop shot: slice gövdesi, yavaşlayan temas (Birdie `drop`, `yavas=True`) | 10 | 0,9 sn | 5 | 2 | S | P1 |
| fh_stretch / bh_stretch | Savunma uzanması: geniş adım, alçak, tek kol (backhand tek elli) | 8 | 0,8 sn | 4 | 2 | S | P0 (fh), P1 (bh) |

### 1.4 Servis

Karar: tek servis gövde hattı, üç klip. Üç klibin ilk 9 pozu (kurulum, ağırlık sallanması, atış, kupa) aynıdır. Gerçek tenis'te rakip servis yönünü atıştan okuyamaz, bu yüzden klipler kupa pozundan sonra ayrışır. Kick'te atış hafif geride ve gövde daha çok arkaya eğilir; bu tek fark atıştan görünür, kupadan önce aynı. İkinci servis ayrı klip değildir: kick ya da slice klibi Core'da daha düşük genlik ve süre (SALINIM × 1,15) ile çalar, rutin daha sakin (ball_bounce 2 vuruş).

| id | Amaç | Tür | n | Süre | hit | TOSS | PREP | El | Ö |
|---|---|---|---|---|---|---|---|---|---|
| serve_setup | Servis duruşu, sol ayak ön, topu tutan sol el | döngü | 6 | 1,5 sn | yok | yok | yok | S, sol top | P0 |
| ball_bounce | Servis öncesi top sektirme rutini (1 sekme) | tek atış | 8 | 1,1 sn | yok | yok | yok | S, sol top | P1 |
| serve_flat | Düz servis, birinci servis | tek atış | 20 | 1,9 sn | 13 | 5 | 8 | S, sol atış kolu | P0 |
| serve_slice | Slice servis (kupaya kadar flat ile aynı) | tek atış | 20 | 1,9 sn | 13 | 5 | 8 | S | P1 |
| serve_kick | Kick/topspin servis, ikinci servis varsayılanı | tek atış | 22 | 2,0 sn | 14 | 5 | 9 | S | P1 |

Servis rutini (2026-12-19, yasin "Önerilen paket"): `ball_bounce` ve cepten top klibi çizilmedi; ikisi de `SporcuView.Rutin`'de
prosedüreldir (sevinçlerle aynı yöntem: klip örneklendikten sonra sol kol iki kemikli IK, göğüs hafif öne). Bekleyişte top sol
avuçta (serve_setup), sektirmede el ~18 cm iter, top sol ayağın önünde seker ve ele döner (SEKTIR_SURE 0,55 sn; rakip servisten
önce bir kez, ben parmağımı beklerken döngüde; online'da yok). Atış başlayınca serve_flat / serve_kick ağırlık sallanması (poz 3)
→ kupa (poz 9) atış saatiyle akar, kupaya top tepedeyken varılır. İlk servis hatasının arasında (HATA_SURE) sol el sol şort
cebinden ikinci topu alır. İçten geçme: ekran turu avuç, ön kol ve topu yaklaşık gövde kapsüllerine ölçer (rapor.txt
`servis_rutini icten`).

Servis rutinleri (2026-12-23, yasin: "Tüm rakiplerin servis rutini farklılaşmalı. Bizim oyuncumuz da bazen sektirmeli, bazen düz
kullanmalı, şu an top sektirirken elinde top kalıyor gibi görünüyor"): tek sabit sektirme yerine `Core/ServisRutini.cs`. Sektirme
gerçek fizikle: el ~10 cm bastırıp bel hizasında (0,75–1,05 m) bırakır, top yerçekimiyle iner, sekme katsayısı 0,78 ile ele
döner; serbest uçuş 0,48–0,59 sn (eskisi 0,25 sn), bir sektirme 0,6–0,7 sn. Top sol ayağın 30 cm önüne, 12 cm dışına değer.
Her adlı rakibin rutini `Kadro.cs`'te: ilk ve ikinci serviste sektirme sayısı (0–3), tempo (bel yüksekliği), bakış (0–0,45 sn),
eğilme (0–15°); Duvar çok ve sabırlı, Topçu az ve uzun bakışlı, Kesici alçak ve hızlı, dördü ilk serviste hiç sektirmez. Benim
oyuncum: önemli sayıda 3, ikinci serviste 1, oyunun ilk sayısında 2, öteki sayılarda sırayla düz / 1 / 2; rutin bitip parmağım
gecikirse 3,5 sn sonra iki kez daha. Ekran turu art arda kare dizileriyle topun ekranda elden ayrıldığını ve görünürlüğünü ölçer.

### 1.5 Sayı arası

| id | Amaç | Tür | n | Süre | El | Ö |
|---|---|---|---|---|---|---|
| walk_to_pos | Pozisyona yavaş yürüyüş (~1,2 m/s), raket aşağıda | döngü | 8 | 1,0 sn | S | P1 |
| idle_tired | Yorgun: eller dizde değil, belde (Birdie `yorgun` dersi: servis anında anatomi bozulmaz) | döngü | 10 | 2,4 sn | S | P2 |
| react_win_fist | Kazanılan sayı: sol yumruk, hafif omuz silkme | tek atış | 10 | 1,0 sn | S | P2 |
| react_lose_shake | Kaybedilen sayı: baş sallama, raket aşağı | tek atış | 10 | 1,1 sn | S | P2 |
| react_error_slap | Kendi hatası: sol elle uyluğa vurma | tek atış | 8 | 0,8 sn | S | P2 |

Sayım: 1.1 = 17, 1.2 = 9, 1.3 = 12, 1.4 = 5, 1.5 = 5, toplam 48 klip (çiftler `_r/_l` ve `fh/bh` iki klip sayılır). Ölçüt: ilk üretimde `meta.json` yazılır ve klip listesinin tek kaynağı o olur.

## 2. Kinetik zincir tabloları

Tüm süreler ms, sağ elli oyuncu. Kaynak: tenis biyomekaniği literatüründen genel örüntü (Elliott, Reid ve Crespo; Kibler vd.); sayılar kişiler ve vuruşlar arası değişir, birebir değerler yaklaşıktır. "Zincir" sırası: bacak, kalça, gövde, omuz, dirsek, bilek, raket.

### 2.1 Forehand (fh_open, fh_topspin, fh_high)

| Faz | ms (yaklaşık) | Kalça | Gövde | Omuz | Dirsek | Bilek | Boş kol (sol) | Baş/göz | Ayaklar |
|---|---|---|---|---|---|---|---|---|---|
| Birim dönüş (unit turn) | 300–500 (top sekmeden önce başlar) | sağa 30–45° döner | omuz çizgisi 70–90° döner | sağ omuz geriye | 90–110° bükük | hafif arkaya | raketi boğazda yönlendirir, sonra ileri uzanır | topa kilitli | ağırlık sağ ayağa, split sonrası itiş |
| Yükleme (geri salınım tepesi, düşüş) | 120–150 | sağ dize yüklenir, çökme | gövde en çok dönmüş (kalça-omuz ayrışması 20–40°) | geriye, hafif dışa | ~90°, raket başı aşağı düşer | arkaya gevşek | göğse yaklaşır, denge | göz topta, baş sabit | iç ayak ile iter |
| İleri salınım | 100–150 hızlanma (toplam ~250–300 ile birlikte) | önce döner (omuzdan 20–40 ms önde) | ardından döner | iç dönüş başlar | uzar 110°→150° | gecikmeli, sonra öne atar | gövdeye çekilir (kalça-gövde frenleme) | baş yerinde, göz teması noktasında | ön ayak itişi, ağırlık öne |
| Temas | ~10 | hedefe dönük | ~60–90° ileri dönük | tam iç dönüş | 150–170°, kilitsiz | nötr, sapa dik | gövde yanında | baş temas noktasında, göz sapta | ön ayak yerde, topa yan |
| Takip | 150–250 | tam döner | karşı omuza, göğüs hedefe | karşı omuz üstünde biter | büküm yeniden | gevşer | dengede açık | dönerek bakar | ağırlık ön ayakta, arka ayak sürüklenir |
| Toparlanma | 300–500 | dengeye | dik | raket nötre | 90° | nötr | boğaza döner | rakibe | recover_kros ya da split |

Not: Topspin yükselişi (düşük→yüksek) raket yolu 20–30° yukarı, diz çok bükük (fh_topspin). Yüksek top (fh_high) omuz üstü, dirsek daha yüksek, gövde hafif arkaya yaslanır.

### 2.2 İki elli backhand (bh2_drive, bh2_high)

| Faz | ms (yaklaşık) | Kalça | Gövde | Omuz | Dirsek | Bilek | Boş el (sol, üst el) | Baş/göz | Ayaklar |
|---|---|---|---|---|---|---|---|---|---|
| Birim dönüş | 300–450 | sola döner 30–40° | sağ omuz çenenin altına | sağ omuz öne, sol omuz geriye | sol dirsek bükük, sağ hafif bükük | sol bilek ters | sola gider, sapı tutar | topa kilitli | sol ayak dışa, ağırlık sola |
| Yükleme | 100–130 | sol dize yüklenir | kalça-omuz ayrışması | iki omuz yan yana | sol kol sağdan geride | geri kıvrık | sapın üstünde, güç kaynağı | baş sabit | iç ayak itiş |
| İleri salınım | 90–130 (toplam ~220–260) | önce döner | döner | sol (üst) omuz çeker | sol dirsek uzar | sol bilek burar | çeker | baş geride kalır | ön (sağ) ayak itişi |
| Temas | ~10 | hedefe | ~45–60° | iki omuz uzamış | sol kol uzamış, sağ hafif bükük | nötr | sapı tutar | göz topta | sağ ayak ön |
| Takip | 150–250 | tam döner | göğüs hedefe | sol omuz yukarıda | iki kol omuz üstünde biter | gevşer | raketi omuza taşır | bakar | sol ayak takip |
| Toparlanma | 300–400 | dengeye | dik | iki el ayrılır | | | boğaza | rakibe | |

### 2.3 Tek elli slice (fh_slice, bh1_slice) ve drop

| Faz | ms (yaklaşık) | Kalça | Gövde | Omuz | Dirsek | Bilek | Boş kol | Baş/göz | Ayaklar |
|---|---|---|---|---|---|---|---|---|---|
| Birim dönüş | 350–500 | yan | omuz çizgisi 80° | raket omuzda yukarı | ~100° | sabit | boğazdan uzanır, sonra geriye (backhand) | topa kilitli | ağırlık arka ayakta |
| Geri salınım | 100–150 | hafif yükleme | kilitli | yukarı, geride | ~90° | sabit, yüz yukarı açık | dengede geriye | sabit | dizler bükük |
| İleri salınım | 120–180 (yavaş, aşağı doğru) | az döner | ~40° | aşağı-ileri çeker | uzar | sabit (yüz 20–30° açık) | geride denge | baş sabit | ön ayak adım atar |
| Temas | ~10 | | | | 150–160° | | | | ön ayak yerde |
| Takip | 200–300 (uzun, ileri) | | omuz önde | | tam uzar | | dengede açık | | arka ayak havada |
| Drop | temas yavaşlar, takip kısa (yaklaşık 150) | az | az | kısa | kısa uzar | gevşek | | | |

### 2.4 Servis (serve_flat / slice / kick)

| Faz | ms (yaklaşık) | Kalça | Gövde | Omuz | Dirsek | Bilek | Boş kol (sol, atış) | Baş/göz | Ayaklar |
|---|---|---|---|---|---|---|---|---|---|
| Kurulum ve sallanma (rock) | 500–700 | yan, hafif geride | dik | omuz çizgisi net'e 45° | iki kol aşağı | gevşek | topu tutar, ağırlıkla birlikte sallanır | hedefe, sonra topa | sol ayak önde, ağırlık geri ayaktan öne |
| Atış (toss) | 600–800 serbest bırakmadan temasa (yaklaşık; atışın yaklaşık tepe 0,6 sn) | yükselir | uzar | sol omuz yukarı | sol kol tam uzar, sağ kol aşağı çekilir | sol bilek yüksek bırakır | topu yükseğe uzatır, bırakır, hareketsiz kalır | baş yukarı, göz topta | dizler bükülmeye başlar |
| Kupa pozisyonu (trophy) | 300–400 temasa kadar | sağa kayık, dizler ~110–130° bükük | arkaya kavisli, omuzlar ~30° yatık | sol omuz yüksek, sağ omuz alçak | sağ dirsek omuz hizasında ~90° | raket yukarıda | sol kol hâlâ yukarıda, topu işaret eder | göz topta | ağırlık yükleme ayağında |
| Raket düşüşü | 120–180 | bacak itişi başlar (kalça yukarı-öne) | gövde öne yükselir | iç dönüş hazırlanır | dirsek 90°'den bükük, raket sırtın arkasında | maksimum arkaya fleksiyon | göğse çekilir | göz topta | iki ayak itişi (yaklaşık 200 ms önce başlar) |
| İleri salınım | 80–120 | tam uzamış, öne döner | omuz çizgisi tam döner | iç dönüş maks. (yaklaşık 1500–2500°/sn, doğrulanmadı) | uzar ~170° | pronasyon ve el bileği fleksiyonu | gövdeye kilitler | baş yukarı | sağ ayak yerden kalkar (bazen) |
| Temas | ~5 | ayaklar ve dizler tam uzamış | maksimum uzanım | tam uzamış | ~170° | pronasyon sonu | karnın yanında | topa bakar | ayak parmak ucu |
| Takip | 200–300 | öne ve sola döner | öne katlanır | karşı yana iner | büküm | gevşer | dengede | topun gittiği yere | sağ ayak öne iner, inişte dizler yumuşar |
| Toparlanma | 400+ | | | | | | | | 1–2 adım, ready_return/idle_ready |

Servis varyantı farkı: flat (atış ~12 cm önde ve hafif sağda, vuruş topun arkasından tam arkadan), slice (atış sağda, raket topun yan-dışından, bilek burgusu), kick (atış başın arkasında/solunda, gövde daha çok yay, raket aşağıdan yukarı). Kupa pozuna kadar anahtar pozlar aynı.

### 2.5 Vole, yarım vole, karşılama bloğu

| Faz | ms (yaklaşık) | Kalça | Gövde | Omuz | Dirsek | Bilek | Boş kol | Baş/göz | Ayaklar |
|---|---|---|---|---|---|---|---|---|---|
| Birim dönüş (kısa) | 100–200 | az | omuz 45° | omuz çizgisi dönük | ~100° | sabit | raketi destekler, dengede | topa kilitli | ön ayak adımı başlar |
| İleri hareket | 60–100 | adım içinde | gövde öne | omuz kilitli | uzar | sabit | dengede | sabit | ön ayak yere |
| Temas | ~5 | yüklü | az dönük | sabit | 110–130° | kilitli | geride | topta | ön ayak yerde, dizler bükük |
| Takip | 80–150 | | | | | | | | toparlanma ve dönüş |
| Yarım vole farkı | | diz çok bükük, kalça alçak | öne yaslı | | | | | baş yere yakın | |
| Karşılama bloğu | geri salınım ~100, ileri ~80 | az | az | omuz hafif | ~120° | sabit | sol el destek (backhand) | topa | split sonrası ağırlık öne |

### 2.6 Smaç (overhead, overhead_jump) ve lob

| Faz | ms (yaklaşık) | Kalça | Gövde | Omuz | Dirsek | Bilek | Boş kol | Baş/göz | Ayaklar |
|---|---|---|---|---|---|---|---|---|---|
| Birim dönüş/pozisyon | 300–500 | yan | omuz çizgisi dönük | raket yukarı kupa | 90° | sabit | topu işaret eder | topa kilitli | sırtı net'e adım ya da sıçrama |
| Kupa → düşüş | 120–150 | yükselir | kavis | iç dönüş hazırlığı | düşer | arkaya fleksiyon | göğse çeker | topta | sıçramada kalkış |
| İleri salınım | 80–120 | | | | | | | | |
| Temas | ~5 | | | tam uzamış, temas ~2,4–2,7 m | ~170° | | | | havada: bacaklar makas, sonra iniş |
| Lob farkı | ileri salınım 150–200 | yükselir | | yukarı | | | | | diz çökme, yukarı yay |

### 2.7 Split step, ayak işi ve uzanma

| Hareket | Faz ve ms (yaklaşık) | Bütün vücut |
|---|---|---|
| Split step | Ağırlıksızlaşma 60–80, havada 100–150, iniş ve yükleme 80–120, ilk adım itişi 100–200 | Dizler, kalça, ayak bilekleri birlikte; kollar hafif yukarı denge; gövde dik; baş sabit rakibe; iniş zamanı rakip temasına yaklaşık 0–50 ms (Core zamanlar) |
| Yan kayma | döngü 0,7 sn, iki adım | Kalça alçak sabit, gövde dik, omuz net'e açık, kollar denge, baş yatay |
| Çapraz koşu | 0,6 sn | Kalça döner, gövde yana eğik, ayaklar çapraz, raket kolu yakın |
| Geri dön-koş | dönüş 350 ms | Kalça 90° döner (ilk 120 ms), omuz ve baş +60 ms ile, ilk adım dönüşle |
| Savunma uzanması | geniş adım 200 ms, vuruş, geri itiş 250 ms | Uzaktaki ayak adım atar, kalça alçak, gövde yana yatar, kol uzar, boş kol dengede geride; temasta iç ayak itişi hazır (yaklaşık) |

## 3. Temas geometrisi (1,80 m oyuncu)

Eksenler oyuncu çerçevesinde: `x` yan (sağ +), `y` ileri (net yönü +), `z` yükseklik (zeminden). Raket yüzü merkezi (tatlı nokta) m cinsinden; Core oyuncuyu topun gelişine göre konumlandırır. Değerler başlangıçtır, hareket yakalama ölçüsü ve görsel kontrolle ezilir; "yaklaşık" işaretlidir. Başka boyda oyuncu için çarpan `boy / 1,80` (yatay erişim ve yükseklik).

| Klip | z bandı | x (yan) | y (ileri) | Not |
|---|---|---|---|---|
| fh_open | 0,80–1,05 | +0,60 … +0,80 | +0,35 … +0,55 | kalça hizası, gövdenin sağında |
| fh_topspin | 0,45–0,85 | +0,60 … +0,80 | +0,35 … +0,55 | diz–kalça arası |
| fh_high | 1,15–1,60 | +0,55 … +0,75 | +0,25 … +0,45 | omuz üstü, gövdeye daha yakın |
| fh_slice | 0,60–1,00 | +0,60 … +0,80 | +0,40 … +0,60 | |
| bh2_drive | 0,75–1,05 | −0,40 … −0,60 | +0,45 … +0,65 | iki el, öne temas |
| bh2_high | 1,10–1,50 | −0,35 … −0,55 | +0,35 … +0,55 | |
| bh1_slice | 0,65–1,05 | −0,55 … −0,75 | +0,45 … +0,65 | tek el, daha uzak |
| return_block_fh / bh | 0,70–1,05 | +0,45…+0,65 / −0,35…−0,55 | +0,30…+0,45 | kompakt, gövdeye yakın |
| fh_volley / bh_volley | 0,95–1,45 | +0,50…+0,70 / −0,45…−0,65 | +0,50…+0,70 | gövdenin önünde, geç değil |
| fh_half_volley / bh_half_volley | 0,12–0,35 | +0,50…+0,70 / −0,45…−0,65 | +0,40…+0,60 | |
| overhead | 2,30–2,70 | +0,15…+0,35 | +0,15…+0,35 | kolu uzat, hafif önde |
| overhead_jump | 2,50–2,95 | +0,15…+0,40 | +0,15…+0,40 | sıçrama tepesine yakın |
| fh_lob / bh2_lob | 0,60–1,10 | +0,60…+0,80 / −0,40…−0,60 | +0,35…+0,55 | alçaktan |
| fh_drop / bh_drop | 0,55–0,95 | +0,60…+0,80 / −0,55…−0,75 | +0,40…+0,60 | |
| fh_stretch | 0,40–1,00 | +0,95 … +1,25 | +0,20 … +0,50 | tam açılma |
| bh_stretch | 0,40–1,00 | −0,90 … −1,15 | +0,20 … +0,50 | tek el |
| serve_flat | 2,60–2,80 (~1,5× boy) | +0,15…+0,30 | +0,30…+0,50 | kortun içine, ayak çizgisinin önüne uzanır |
| serve_slice | 2,55–2,75 | +0,25…+0,40 | +0,25…+0,45 | |
| serve_kick | 2,50–2,70 | −0,05…+0,15 | 0,00…+0,20 | başın üstünde, daha geride |

Servis atışı (top bırakıldığı yerden): bırakma ~1,70–1,90 m (tam uzamış sol kol), atış tepesi flat ~3,10–3,40 m (temas tepeden ~0,4–0,6 m altta, yaklaşık), kick ~3,30–3,60 m (daha yüksek ve başın arkasında). Atış tepesi ile temas zamanı farkı Core'dan: ball tepede 0,05–0,10 sn bekler gibi görünür, vuruş inişe başlayan topa yapılır. Atışın yatay yeri: flat başın önünde sağda, kick başın solunda ve geride. `TOSS_KARE` anında sol elin açılması, topun Core'daki çıkış zamanına bağlanır.

## 4. Core ↔ klip sözleşmesi önerisi (Birdie `Match.cs` aynası)

Birdie mantığı aynen: hazırlık, geri salınım tepesindeki `PREP_KARE`'de temasa kalan süre `SALINIM`'den büyük olduğu sürece bekler; ileri salınım yalnız son `SALINIM` saniyesinde oynar; temas karesi ancak gerçek temasta (vuruş dalı) gelir. Ayak işi fazı kat edilen yolla ilerler (`faz = yol / ADIM_BOY`), böylece ayak kaymaz. Split yerinde oynar.

Yeni sözleşme alanları (Birdie'de yok):

| Alan | Anlamı |
|---|---|
| `LAND_KARE` | split iniş karesi; Core iniş zamanını rakip temasına denk getirir (başlangıç: iniş = temas ± 40 ms, `SPLIT_ONCE` ≈ 0,18 sn) |
| `TOSS_KARE` | servis atışında sol elin bıraktığı kare; top fiziği o anda başlar |
| `HIT_GEO[klip]` = (zmin, zmax, x, y) | bölüm 3, Core oyuncuyu buna göre koyar |
| `SALINIM_2` | ikinci servis çarpanı (başlangıç ×1,15) |
| `iki_el` bayrağı | klibin sol eli sapta tuttuğu kareler, Core bunu okumaz; yalnız görünüm ve kapı |

Başlangıç değerleri (hepsi ayarlanır):

| Sabit | Değer | Not |
|---|---|---|
| `CLIP_HIT` | `(hit+0,05)/n` | örn. fh_open (7+0,05)/12 = 0,5875; serve_flat 13,05/20 = 0,6525 |
| `PREP_KARE` | fh/bh: 3, slice/lob/drop: 2, vole/blok: 1, servis: kupa 8–9 | Birdie `PREP_KARE` mantığı |
| `SALINIM` (sn) | fh_open .22, fh_topspin .22, fh_high .22, bh2 .20, slice .22, volley .10, half_volley .09, block .08, overhead .22, jump .26, lob .24, drop .24, stretch .22, serve .30 (kupa → temas) | biyomekanikten (bölüm 2) |
| `SALINIM_V` varsayılan | .12 | listede olmayan klip |
| `CLIP_N` | bölüm 1 | `_clips.json` ile ezilir |
| `ADIM_BOY` (m/döngü) | shuffle .90, kros 1,70, sprint_fwd 2,40, backpedal 1,10, run_back 2,20, recover_kros 1,70, walk_to_pos 1,25 | FBX ölçümüyle ezilir (Birdie `ADIM_BOY` gibi); uçuş evresi düzeltmeli |
| `AYAK_TUR_MAX` | 3,6 döngü/sn | ışınlanma koruması |
| `YURU_GIR/CIK/BEKLE` | .6 / .3 / .12 | Birdie ile aynı |
| `KROS_GIR/CIK` | 2,6 / 2,2 m/s | yan hızda shuffle → kros |
| `KOSU_GIR/CIK` | 3,4 / 2,9 m/s | öne sprint |
| `GERI_GIR/CIK` | .42 / .26 | fileye hız bileşeni; Birdie aynı |
| `BACKPEDAL_MAX` | 1,8 m/s | üstü turn_back + run_back |
| `TURN_BACK_GIR` | geri hız ≥ 2,2 m/s ve yol > 3 m | lob takibi |
| `ADJ_BAND` | .6–1,4 m/s ve hedef < 0,5 m | küçük ayar adımı |
| Geçiş süreleri (sn) | temas girişi .06, vuruştan toparlanma .22, hazırlık değişimi .12, ayak işi ↔ ayak işi .10 | Birdie `GecisSure` aynı; ağır raket için toparlanma .26 denenebilir |
| Alt beden katmanı | `ALT_HIZ` 25; bacağı vuruşun olduğu klipler: `serve_*`, `overhead_jump`, `*_stretch`, `split` | Birdie `BACAK_VURUS` mantığı |

## 5. Kalite kapıları (Unity editör olmadan ölçülür)

Birdie `AnimOlc` / `GecisOlc` / `BotMac` hattının tenis eşleniği: `tool/unity_test/TenisOlc.cs` (mono, Core'u derler; bot maçı, PickClip kararını taklit eder) ve bpy tarafında klip başına `tool/karakter/klip_kapi.py` (FBX/BVH okur, sayı üretir). Eşikler başlangıçtır; ilk ölçümden sonra gerçek veriyle sıkılaştırılır.

| Kapı | Ölçü | Eşik |
|---|---|---|
| Ayak kayması (klip içi) | basılı ayağın yatay kayması, basma karesi boyunca | ≤ 2 cm / basma |
| Ayak kayması (oyunda) | gövde hızı ile klibin ima ettiği hız farkı; Birdie `AnimOlc` eşiği 0,3 m/s "görünür" | ayak işi karelerinin ≤ %5'i > 0,15 m/s; hiçbir kare > 0,3 m/s'yi %1'in üstünde geçmez |
| Geçiş sürekliliği | geçiş karesinde eklem açısal hızı değişimi | herhangi bir eklemde kare başına ≤ 180°/sn sıçrama (başlangıç); kök yükseklik sıçraması ≤ 3 cm |
| Klip titremesi | 0,15 sn içinde geri dönen klip değişimi | maç başına ≤ 5 (Birdie'de ~60 idi, bkz. split kalıcı çıkış) |
| Raket başı hız tepesi | raket başı hızı; tepe temas karesinin ±1 karesinde | tepe karesi ∈ [hit−1, hit+1]; tepe/hit hızı ≥ 0,92; mutlak hız: groundstroke ≥ 14 m/s, servis ≥ 20 m/s, smaç ≥ 18, vole ≥ 5, drop ≥ 2 (gerçek: servis 30+, forehand 20–30 m/s yaklaşık; oyun içi oran yavaşlatılabilir, ama oran korunur) |
| Raket yüzü hatası | temas karesinde raket yüzü merkezi ile Core temas noktası | ≤ 4 cm (hizalama değeri `HIT_GEO` ortasıdır) ve yüz normali hedef yönüne ≤ 12° |
| Tek uzuv yok | faz başına 15°'den fazla dönen eklem sayısı | birim dönüş ≥ 8, yükleme ≥ 8, ileri salınım ≥ 10, takip ≥ 8 (kalça, omurga ×2, boyun, iki omuz, dirsek, bilek, bacaklar dahil); en çok dönen tek eklem toplam açısal hareketin ≤ %45'i |
| Kinetik sıra | tepe açısal hız zamanı sırası | kalça < gövde < omuz < dirsek < bilek < raket başı (her adım ≥ 1 kare) |
| Baş/göz | temasta baş yönü ile top yönü | ≤ 15° |
| Raket sağ elde | avuç–sap mesafesi her karede; sol elin sapa temas kareleri yalnız `iki_el` listesinde | ≤ 1 cm; ihlal 0 |
| Aynalama yok | backhand klibinin kemik eğrileri forehand'in aynası değil | karşılaştırma: aynalı eğrilerle farkın norm ≥ eşik |
| Eklem sınırı | dirsek 5°–160°, diz hiperekstansiyon ≤ 5°, bilek ±80° | ihlal 0 kare |
| Kare atlama | temasa kalan ileri salınımda poz karesi atlama sayısı | `SALINIM` süresinde ≥ 4 poz oynar (100 ms'de kareler atlanıyordu, Birdie dersi) |
| Işınlanma | kare başına yer değiştirme (servis dizilişi dışında) | ≤ 12 m/s |

## 6. Hareket kaynakları (öncelik sırası)

Birdie kuralı: kendi anahtar pozlarımız → açık mocap (CMU, Mesh2Motion, 100STYLE, CC0/serbest) → Mixamo (elle, sahibin hesabı). Ücretli araç veya varlık sahibin onayı olmadan alınmaz. Uygunluk "doğrulanmadı" ise indirilmeden güvenilmez.

| Hareket | Kaynak önerisi | Durum |
|---|---|---|
| Servis, forehand, backhand, slice, vole, smaç, lob, drop, uzanma, split, karşılama, reaksiyonlar | Kendi anahtar pozlarımız (karakter.py tarzı poz sözlüğü + kinetik zincir tabloları). Mocap raket tutuşu ve tenis temas geometrisini vermez | el ile anahtarlanır |
| Boş kol, hazırlık duruşu, solunum ve idle | Kendi pozlarımız; CMU idle ve Mixamo idle yalnız kütle/yavaş solunum referansı | doğrulanmadı (tenis özel yok) |
| Koşu, öne sprint, yürüyüş, sırtı net'e koşu, turn | CMU yürüme/koşu/dönme klipleri ve 100STYLE (ileri, geri, yan, geçişler; CC BY 4.0, kredi) ile retarget, faza çevir (`3d-animator` locomotion) | CMU/100STYLE genel olarak var (skill dosyaları), tenise özel kayma/yan kayma doğrulanmadı |
| Shuffle ve çapraz koşu | 100STYLE yan klipleri (SW) taban, sonra raket pozu üstüne; elle düzeltme | doğrulanmadı |
| Servis ve forehand referansı | CMU'da golf/beyzbol/basketbol spor sınıfı var, tenis kayıtlı mı kontrol edilmedi; kinetik zincir referansı için baseball/golf kullanılabilir ama raket aksı farklıdır | doğrulanmadı |
| Mixamo | Tenis veya benzer spor klibi var mı bilinmiyor (kullanıcı hesabıyla elle bakılır); yalnız referans/hızlı taslak, final klipler anahtarlanır | doğrulanmadı |
| Mesh2Motion | Genel insan kütüphanesi (yürü, koş, idle); tenise özel yok sayılır | doğrulanmadı |

Mocap'in zayıf noktası: vuruş klipleri raket başı yoluna ve temas geometrisine (bölüm 3) uymaz; kesip yapıştırmak "kalas" üretir. Bu yüzden vuruşların hepsi anahtar poz, mocap yalnız ayak işi tabanı ve ağırlık hissi referansıdır. Mocap lisansı (CMU veriyi yeniden dağıtmak yok) ve kredi (100STYLE) `docs/` kredi sayfasına yazılır.

## 7. Üretim sırası

Birinci oynanabilir (11 klip: yer vuruşları, servis, karşılama, uzanma, smaç; ağ oyunu yok):

| Sıra | Klip | Neden |
|---|---|---|
| 1 | idle_ready | referans poz ve diğer her klibin başlangıcı |
| 2 | split | tenis "hissi"; zaman Core'dan |
| 3 | shuffle_r, shuffle_l | oyunun %80'i yan hareket |
| 4 | sprint_fwd | öne ve kısa top |
| 5 | fh_open | ritim vuruşu, kinetik zincirin ilk kanıtı |
| 6 | bh2_drive | ikinci ana vuruş, iki el kuralı |
| 7 | serve_setup + serve_flat | maçın başlangıcı ve en tanınan hareket |
| 8 | return_block_fh | servis karşılama (Core'un ikinci temas türü) |
| 9 | fh_stretch | uzak top: oynanışın "kurtardım" anı |
| 10 | overhead | lob karşısı cezası |

İkinci dalga (~8 klip): fh_topspin, bh1_slice, ready_return, return_block_bh, kros_r/l, fh_volley, bh_volley, serve_kick. Sonra P1 kalanı, en son P2.

## 8. Açık sorular (sahibe)

| # | Soru | Önerim |
|---|---|---|
| 1 | Varsayılan backhand iki elli mi, tek elli mi? İki elli, tek elli slice ayrı klip. Karakter seçimine göre tek elli varsayılan da yapılabilir (ek ~4 klip). | İki elli |
| 2 | Karakter stili: Birdie "oyuncak 3B / sportif arcade" modelini yeniden mi kullanıyoruz, yeni ve daha gerçekçi oranlı mı? Raket ağır ve zincir uzun; tıknaz oran (3,5 baş boyu) uzuv uzunluğu ve temas yüksekliklerini (bölüm 3) değiştirir. | Aynı rig ve iskelet, oran tenis için ~5–6 baş (atletik), kıyafet yeni |
| 3 | Sol elli oyuncu v1'de olacak mı? Raket hep sağ elde kuralı yüzünden sol elli oyuncu ayrı klip seti (veya ayrı rig) ister, aynalama yok. | v1'de yok, v2'de |
| 4 | Çift (double) ve çift servis hattı kapsam dışı mı? Çift oyun ağ hareketi ve ikinci oyuncuyu çoğaltır. | v1 tekler, çift sonra |

## 9. Fizik turu (2026-12-23, yasin: "fizikleri düzelt servis ve vuruş ve adımlamalarda")

Ölçü: `python3 -I tool/karakter/vucut_olc.py -- <fbx> <clips.json> <boy m> [klipler|-] [json]` (kalça ve omuz dönüşü, ayrışma, gövde yatışı,
diz, dirsek, kol açıları, kütle merkezi, raket başı yolu ve hızı, basan ayağın kayması). Oyunda temas: `Game/SporcuView.Temas.cs`.

| Ölçü (erkek) | Önce | Şimdi | Kaynak |
|---|---|---|---|
| Servis: temasta gövdenin yana yatışı | ~1° | 24–31° | gövde yatayın ~48° üstünde (Kovacs ve Ellenbecker 2011) |
| Servis: temasta kolun gövdeyle açısı | 169° | ~143° | omuz abdüksiyonu 101 ± 13° (aynı; kalan fark leğenin yatışında) |
| Forehand: en çok kalça–omuz ayrışması / temasta | 61° / 41° | ~35° / 13° | 27–33°, temastan ~0,15 sn önce (Landlinger 2010) |
| İki elli backhand: temasta ayrışma | 47° | ~20° | omuz ~65°, kalça ~36° döner (PMC4306773'teki tablo) |
| Hazıra dönüşte iki ayağın birden havada kalması | 3–10 cm | yok | yürüyüşte bir ayak hep yerde |
| Çapraz adımda basan ayağın yana kayması | 9 cm | 0,2 cm | ayak yerdeyken kaymaz |
| Vuruşta basan ayağın klip içi toplam süpürmesi (fh_open) | 19 cm | 4 cm | taban kökünde döner |
| Temas anında raket kafası–top (4.299 bot vuruşu, hesap) | 1,06 / 0,86 m (ben / rakip) | 0,06 / 0,02 m | raket topa değer |

Kaynaklar: Kovacs ve Ellenbecker 2011 (PMC3445225), Landlinger ve ark. 2010 (PMC3761808), backhand dönüş tablosu (PMC4306773), Human Kinetics
"major movements" (split step: önce uzak ayak basar). "Önce" değerleri #75'in FBX'inden ölçüldü. Cihazda denenmedi.

Kurallar: (1) kanallar `akis()` ile kesintisiz akar; yalnız uçlarda ve bekleme karesinde hız sıfırdır. (2) Kol `kol()` ile gövde çerçevesinde
eklem yönlerinden kurulur, dünyada bilek yazılmaz. (3) Basan ayak taban kökünde döner; iki ayak birden yer değiştirmez. (4) Temas pozunda raket
kafası Core'un topuna yakın durur (yerde ~0,75–1,2 m, serviste ~2,7 m); kalan farkı oyun kodu kapatır. (5) Her klip `fbx_icten.py`,
`gecis_icten.py` ve `savrul.py`'de iki gövdede 0 olmalı.

## 10. Hazır ve karşılama duruşunda eller (2026-12-24, yasin: "Karşılama pozisyonunda raket el ve diğer el sporun doğasına uygun olmalı")

Eskiden sol el raketi hiç kavramıyordu (avuç açık, parmaklar sap ekseninden ~14 cm uzakta), raketin dibi sağ avucun ortasında bitiyordu, raket kalça
hizasında ve yatıktı. Oyuncularımız iki elli backhand vuruyor; bu oyuncular hazırda iki elini de sapta tutar.

| Ölçüt | Kaynak |
|---|---|
| Alt el forehand tutuşunda, üst el backhand tutuşunda; iki elli backhand'de üst el sapta, tek ellide boğazda; her toptan sonra buraya dönülür | playyourcourt.com (ready position), ftptennis.net, longislandtennismagazine.com |
| Raket başı ellerin üstünde, önde ve gövdenin ortasında; karınla raket arasında bir futbol topu kadar yer | longislandtennismagazine.com, ftptennis.net |
| Dirsekler gövdeden açık, omuzlar gevşek | ftptennis.net |
| Birim dönüşte sol el rakettedir, forehand'de eller göğsün ortasını geçince ayrılır | tennisplayer.net (Yandell, Djokovic), USTA tutuş broşürü (sol el tutuşu ayarlar) |
| Dilim ve backhand volesi hazırlığında sol el boğazda | USTA broşürü, ftptennis.net |

Uygulama: `tenis_pozlar.py` `sol` kanalı, `tenis_tip.sol_tutus_kur` (README "Sol el ve sap"). İki gövde, rakip ve bütün bekleme tipleri aynı yoldan. Duruşta iki dirsek de gövdeden açıktır; vuruş sonunda sol el rakete iki adımda döner.
Ek düzeltme: raket vuruşa girerken elde bir karede 50–80° burulmaz (tek tutuş, `yuz_ara`). Cihazda denenmedi.

## 11. Servis iki yarıdan (2026-12-26, yasin: "servis vuruş anında oyuncunun raket tutuş vücut ve bacakların duruşu servis kullandığı alana uygun durmalı")

Ölçü: `vucut_olc.py … serve_flat,serve_flat_av,… /tmp/v.json`, sonra `servis_olc.py -- /tmp/v.json <clips.json>`. Kaynak: Fett ve ark. 2021, PLoS One 16(7)
(PMC8297898), 14 elit genç, aynı oyuncu iki yarıdan; açılar taban çizgisine göre (0 = göğüs fileye, + = sola açık). Sağ / soldan:

| Ölçü (erkek, düz servis) | Önce (iki yarı aynı) | Şimdi | Kaynak |
|---|---|---|---|
| Ön ayağın çizgiyle açısı | 57° | 40° / 30° | 40° / 31° |
| Arka ayağın topu ön ayağınkinin solunda | −30 cm (sağında) | 16 / 27 cm | 16 / 26 cm (yan, kaynakta yalnız büyüklük; yön kapalı duruştan çıkarım) |
| Omuz çizgisi başta | −54° | −58° / −67° | −61° / −70° |
| Omuz çizgisi en geride | −80° | −106° / −121° | −106° / −121° |
| Omuz çizgisi temasta | −4° | +23° / +4° | +25° / +6° |
| Temas ön ayağın önünde / solunda | −17 / 7 cm (gerisinde) | 53 / 47 cm, 29 / −3 cm | 52 / 50 cm, 30 / 10 ± 24 cm |
| Dirsek temasta | 33° | 21° / 6° | 18° |
| Üst kol–gövde temasta | 130° | 121° / 126° | 114° |

- **Klipler:** `serve_setup`, `serve_flat`, `serve_kick`, `serve_slice` sağdan (eşitlik); sonuna `_av` gelen soldan (avantaj). Poz iki yarının ortasına yazılır,
  `don()` her anahtarı hedefe çevirir: ayaklar 5°, omuzlar 7,5–9,5°. Kick'te top daha solda ve daha az önde (s40798-020-00295-2), slice'ta sağda ve yüz sola dönük;
  üçü kupaya kadar aynıdır.
- **Tutuş:** serviste kıta (continental) tutuşu, forehand tutuşundan 45° (`tenis_tip.KLIP_KITA`).
- **Yer:** gövde baştan vuruş noktasına göre durur (`SporcuView.ServisYeri`), atışta ayak kaymaz; iniş kortun içinde, oradan yerine adımlarla döner (`KokTasi`).

## 12. Oyunda oynandığı gibi (2026-12-28, yasin: "adımlamalar, backhand, forehand, overhead, servisler hepsinin süper gerçekçi olmasını istiyorum, servislerde bir sorun var")

Klipler tek başına doğruydu; kusur oyunun onları birleştirmesindeydi. Ölçüm: oyunun kendi C# kodu (Core + SporcuView + BallView) Unity'siz küçük bir
UnityEngine taklidiyle derlendi, 8 bot maçı (32 dk) 60 kare/sn oynatıldı. Telefon ölçümü değildir.

| Ölçü | Önce | Sonra |
|---|---|---|
| Benim servisimde temastan önce en yüksek raket hızı, maç ortalaması | 73 m/s, öncesinde ~9 kare donuk | 51 m/s (tam zamanında 47), donuk kare 0 |
| Benim servisimde gövdenin en hızlı karesi, ortalama | 11 m/s | 5,3 m/s |
| Servis: topun vuruş karesinde atlaması | 40 cm | 0 |
| Uzanarak vuruşta raket–top arası (benim fh / bh), ekranda çizilen top | 28 / 37 cm | 6 / 7 cm |
| Benim volemde raket–top arası (fh / bh), ekranda çizilen top | 46 / 30 cm | 12 / 10 cm, en çok 29 |
| Benim forehandimde temastan önce en yüksek raket hızı, ortalama | 61–71 m/s | ~30 m/s |
| Basan ayağın kayması, bütün maç ortalaması (uçuş fazı dahil) | 1,10 m/s | 0,42 m/s |
| Raket ya da ön kol gövdeden geçen kare | 0 | 0 |

Kurallar:

- **Servis saati.** Elden çıkıştan vuruşa .80 sn (`Match.ATIS_IDEAL`, eskiden .62). Top `ATIS_BIRAK`'a kadar avuçta, sonra yerçekimiyle raketin temas noktasından
  geçer. Klip atış saatiyle durmadan akar (`AtisPoz`). Raket kolu yarım geri çekişle kupaya kalkar.
- **Servis girdisi.** Tek harekette atıp kaydıran parmak tepeyi bekler, ceza almaz. Dokunuştan sonraki ikinci parmak güvenli servisi iptal eder, vuruşu o yapar.
- **Vuruş ritmi** (`SporcuView.Ritim.cs`). Raket temasa kadar hızlanır, en hızlı an temastır. Savurma parmak kayarken başlar (`Parmak`).
- **Doğru hazırlık.** Uzanma ve smaç Core'un planından önceden bilinir (`TahminKalite`, `TahminYer`); son adım vuruşun kendi hamlesidir (`HamleBacak`). Eskiden koşarken
  leğen hep ayak işi klibinden geliyor, hamle hiç görünmüyordu: raketin topa yetişmemesinin asıl nedeni buydu.
- **Omuz dönüşü.** Koşarken kaybolan leğen dönüşü bele eklenir (`OmuzDon`): bacaklar koşar, omuzlar yan döner.
- **Alçak ve yüksek top.** Fark kolla değil dizle ve kısa sıçramayla kapanır (`dikey`).
- **Plansız top.** Core dışarı gidecek topa plan yapmaz ama parmağım vurabilir: oyuncu topun hızına bakıp yine hazırlanır (`BosTop`).
- **Son anda vurulan top.** Hamle, diz ve kol yetmezse kalan yolu top gelir (`TemasEk`, en çok 70 cm): raket savrulurken çizilen top bana doğru uçmayı sürdürür, raketin
  olduğu yerde buluşurlar. Top, raketin o vuruştaki yolu kadar bekler (`GirisSure`, .05–.07 sn; eskiden sabit .045, raket gelmeden kalkıyordu). Core topu ve saati değişmez.
- **Geç kalan servis** (`ServisGec`). Tepeden .20 sn'den fazla sonra vurulan top temas pozunun çok altındadır; raket üstünden geçiyordu (atış 1,02 sn'de 8-12 cm, son anda
  31-46 cm). Oyuncu düşen topla birlikte dizlerini büker (en çok 34 cm), kol dirsekten bükülüp en çok 40 cm iner, kalan birkaç santimi top bekler (`servisEk`): fark en çok
  4 cm. Dirsek, ön kol raketle aynı hizada kalacak yana bükülür (`ElKaydir` onKol); eskiden geç serviste bilek 116-145° kıvrılıyordu, şimdi en çok 56°. Zamanında vurulan servis aynıdır. Core değişmedi. Kişi turu her gövdede üç geç servis ölçer (`GECSERVIS`).
- **Uzanılan ve alçak top** (2026-12-29, `UzanSec`, `KatmanPay`, `BILEK_MAX`). Rakip alçak topa uzanıp slice vururken raket temas noktasından 58 cm'ye kadar uzakta kalıyordu: hazırlık
  uzanma klibinde, vuruş temas noktası daha yüksekte olan slice klibindeydi. Yetişmiyorsa vuruş, hazırlandığı uzanma hareketiyle biter. Koşarken bacak katmanı gövdenin öne yatışını aldığı için
  raket 8-20 cm geride kalıyordu; gövde bu payı baştan yerleşerek verir, kolun erişimi alçak topa kalır. Son santimlerde raketin başı bilekten topa döner (en çok 24°, iki elli ve backhand volede
  34°; orada eller dizlere ve göğse çekilmez). İki oyuncuda aynıdır.
- Vuruş anında taban: iki ayak alçakta 46, dikken 28 santimden yakınsa kalça ekseninde açılır (`TabanAc`); basan ayak kaymaz, havadaki açık basar, ikisi de basıyorsa biri küçük bir adım atar.
- **Rakibin topu raketi bekler** (`BallView.RakipTut`). Core topu vuruş anında yola çıkarır, rakibin raketi 1-3 kare sonra girer; çizilen top raketten ortalama 32 cm uzakta yön değiştiriyordu.
  Benimkindeki gibi top raket değene kadar temas noktasında durur, sonra `RALLI_AK` sn'de Core yoluna yetişir. Core topu, saati ve denge değişmez. Kişi turu ölçer (`rakip temas karesi`).
- **Ayak kilidi** (`SporcuView.Ayak.cs`). Basan ayak yerinde kalır; dururken duruş değişirse ayak sürünmez, küçük bir düzeltme adımı atar.
- **Tarama.** `fbx_icten.py` raketin nesne dönüşünü artık Unity gibi kare kare dörteve alır; Euler eğrisi iki kare arasında uzun yoldan dönüp oyunda olmayan bir
  içten geçme gösteriyordu. Yeni servis: iki gövdede 0, klip geçişlerinde (11.060 kare) 0.

Servis atışı uzayınca denge (aynı parmak hatası, sapma .04 sn, 450'şer maç; Yardımlı / Pro): mükemmel servis %83,5 / %60,3 → %84,1 / %60,7; servis hızı aynı;
galibiyet %49,8 / %14,9 → %50,2 / %15,1. Mükemmel penceresi (`SERVIS_MUK`) ve cezalar değişmedi.
