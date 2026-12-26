# Oyuncu modeli: A · Atlet

yasin 2026-12-08: "free modellerden bir oyuncu modeli bulalım" → üç aday (Atlet, Oyuncak, Gerçekçi) → "A ile ilerleyelim".

- **Gövde:** Mesh2Motion mankeni (`model-human.glb` + `rig-human.glb`, CC0), UE adlı iskelet. Düz renkli bölgeler, doku yok.
- **Hat:** Birdie Smash `tool/karakter/` (yalnız okunur, kopyalanmadı): `sade.py` gövdeyi keser ve boyar, `karakter.py` poz
  sözlüklerini iskelete uygular, `unity_fbx.py` tek FBX + klip aralıklarını yazar.
- **Klipler tenise özgüdür (2026-12-09):** pozlar `tenis_pozlar.py` (bu klasör), Birdie'nin ad alanında çalışır; Birdie dosyaları
  değişmez. 20 klip: hazır duruş, karşılama, split, yan kayma, öne koşu, geri adım, forehand (açık duruş, topspin, slice, uzanma),
  iki elli backhand, tek elli slice, backhand uzanması, iki vole, smaç, servis duruşu, düz servis, kick servis. Yeni klip listenin SONUNA eklenir.

- **Görünüm (2026-12-11, yasin'in konsept görseli):** `tenis_model.py`, `sade.py` gövdeyi kurduktan hemen sonra çalışır: baş
  büyür, yüz (göz, kaş, burun, ağız, kulak), hacimli saç, geniş saç bandı, iki bileklik, dolgun ayakkabı ve taban şeridi
  eklenir. İskelet, klipler ve boyanabilir etiketler (forma, sort, taban, bant, bilek) aynı kalır. `TS_MODEL=0` eski yalın
  mankeni verir. Önizleme ayarları: `RX RY SMP OS KZ BAKIS SAYDAM` (tenis.py).

## Yeniden üretim (bulut)

```bash
python3 -m pip install "bpy==5.2.2" scipy
# birdie-smash/tool/bulut_kurulum.sh içindeki mesh2motion satırları (~/AnimationLibrary/mesh2motion)
export BIRDIE=<birdie-smash yolu> BS_MODEL=sade
python3 -I tool/karakter/tenis.py -- /tmp/tk onizle fh,bh,sv     # anahtar pozlar, dört bakış (poz başına ~1 sn)
python3 -I tool/karakter/tenis.py -- /tmp/fbx_tenis fbx          # atlet.fbx + atlet_clips.json (~1 dk)
cp /tmp/fbx_tenis/atlet.fbx /tmp/fbx_tenis/atlet_clips.json unity/TennisSmash/Assets/Resources/karakter/
```

Ayak kayması ölçümü (2026-12-10, yasin TestFlight 1: "kayıyor zeminde"): `fbx` günlüğünde `ADIM <klip>` satırı ayak işi
döngüsünün adım boyunu (oyun metresi, 1,85 m sporcu) ve döngü içi sapmayı, `KAYMA <klip>` satırı vuruş kliplerinde basılı ayağın
klip içi toplam kaymasını ve 2 cm'yi aşan poz çiftlerini verir. `atlet_clips.json`: `boy` (Olc ile aynı ölçü) ve ayak işi
kliplerinde `adim` (model birimi); SporcuView evreyi yol / (adim / boy × 1,85) ile sürer. 23 klip (2026-12-10: `kros_r`,
`kros_l` hızlı yan koşu, `step_fwd` kısa öne adım).

Günlükteki "adım yayı: … komşu karelerde" satırı = ayak tek karede yer değiştiriyor (kayma). 0,07 birimin üstü düzeltilir
(adım bir önceki anahtara taşınır ya da araya kare eklenir).

Unity içe aktarımı `Editor/KarakterImport.cs` (Legacy animasyon, klip bölme). Boy (1,85 m) ve ileri yönü çalışma anında
iskeletten ölçülür; badminton raketi gizlenir, tenis raketi `raket_pivot` altında kodla kurulur.

## Gerçek insan gövdesi (2026-12-12)

yasin manken tabanlı modeli beğenmedi ("gerçek bir tenis oyuncusu gibi durmuyor ... anatomi olarak benzemiyor"). Oyundaki
`atlet.fbx` artık Birdie'nin MakeHuman (CC0) hattından gelir: `BS_MODEL=oyuncak`, tip `tenisci` (`tenis_tip.py`, gerçek
oranlar, yaklaşık 7 baş boyu). Kemik adları ve klip sözlüğü aynı.

```
export BIRDIE=<birdie-smash yolu> BS_MODEL=oyuncak
python3 -I tool/karakter/tenis.py -- /tmp/cikti onizle hazir,fh,bh,sv     # önizleme (RX RY OS KZ BAKIS)
python3 -I tool/karakter/tenis.py -- /tmp/cikti fbx                       # ~10 dk; atlet.fbx, atlet_clips.json, oyuncak_govde.png
```
Çıktıdan `atlet.fbx`, `atlet_clips.json` ve `oyuncak_govde.png` (adı `atlet_govde.png` yapılır) `Assets/Resources/karakter/` altına kopyalanır.

- **Parçalar:** `oy_govde__govde` (ten, yüz, çorap; tek malzeme `oy_body` + 8×8 renk atlası, boyanmaz), `oy_forma__forma`,
  `oy_sort__sort` (Birdie'de atlastaydı, burada ayrı: şort boyanır), `ayk_klasik__ayakkabi` (yuva 0 saya boyanır, yuva 1
  atlas), `oy_bant__bant`, `oy_bilek__bilek`, `sac_anime__sac`. Birdie'nin 16 saçından
  `tenis_tip.SACLAR` (8 biçim, oyundaki sıra `Core/Kisi.cs`), 5 ayakkabısından yalnız seçili olan kalır.
- **Renk:** `tenis_tip.RENK` atlas pişmeden önce uygulanır (malzeme kurucusuna yama).
- **El ve raket (yasin: "reketi de katı cisim gibi algılamalı, eli içinden geçmemeli"):** `tenis_tip.el_raket_kur` Birdie
  çözücüsünden sonra sol eli ve ön kolu raketin sapına, boynuna, çerçevesine ve kordajına ölçer, giren eli dışa iter.
  `TS_EL_IZ=1` kare başına önce/sonra basar (ilk üretim: 658 karenin 38'i giriyordu, en çok 2,1 cm; sonra hepsi 0).
- Eski manken hattı (`BS_MODEL=sade` + `tenis_model.py`) depoda durur, oyunda kullanılmaz.


## Bekleme duruşları (2026-12-17)

yasin: "vuruş bekleme pozisyonu bir garip duruyor", "her rakip random şekilde dursun". `tenis_pozlar.py` `_DUR` dört tip
çizer: `alcak` (geniş, alçak, yana salınım), `atletik` (ders kitabı: kalça geride, gövde öne eğik, raket ortada önde; benim
oyuncum ve `idle_ready`/`ready_return`), `dik` (dik, rahat, raket ucu yukarı), `zipla` (parmak ucunda sekme). Öbür üçü
`bekle_<tip>` ve `karsi_<tip>` klipleri olarak listenin sonuna eklenir (`zipla` karşılamada da aynı klip). Rakip maç
başına birini seçer (`GameRoot.RakipDurus` → `SporcuView.DurusSec`). Raket ucu öne ve hafif sola: Geniş maç kamerası
(33° arkadan) öne dik tutulan raketi başın üstünde gösteriyordu. Maç kamerası eğiminden önizleme: `BAKIS=oyun,oyunon`.
```
python3 -I tool/karakter/tenis.py -- /tmp/cikti onizle durus,zp                                  # dört tip + sekme tepesi
ICTEN=yalniz ICTEN_KLIP=1 python3 -I tool/karakter/tenis.py -- /tmp/ic onizle idle_ready,bekle_alcak,…   # raket-gövde
```

## İki gövde: erkek ve kadın (2026-12-22, yol haritası 13)

`BS_OY_TIP=tenisci_kadin` aynı ağı, iskeleti, klipleri ve parça adlarını kadın oranlarıyla verir (`atlet_kadin.fbx`). Kemik ve etiket
sözleşmesi ortak olduğu için kıyafet, raket ve sevinçler iki gövdede aynı koddan çalışır (`Game/SporcuView.cs`). İki gövdeyi birlikte üret:
```
export BIRDIE=<birdie-smash yolu> BS_MODEL=oyuncak
python3 -I tool/karakter/tenis.py -- /tmp/erkek fbx & BS_OY_TIP=tenisci_kadin python3 -I tool/karakter/tenis.py -- /tmp/kadin fbx & wait
# /tmp/kadin/oyuncak_govde.png → atlet_kadin_govde.png
```
- **Yüz ve saç çizgisi:** `tenis_tip.ORTAM_TIP` (göz, dudak, burun) ve `kadin_saci_kur` (şakakta inen çizgi, yüzü çerçeveleyen tutam).
- **Sap ölçümü:** `ICTEN` artık raketin sapını da ölçer (eli ve ön kolu dışındaki yüzeylere göre, `sap×parça:kemik`). Önceden sayılmıyordu:
  smacın hazırlık geçişinde sap başın, menü duruşunda omuzdaki formanın içindeydi. Düzeltme `tenis_pozlar.py` `SAP_ORTAK`/`SAP_KADIN`;
  `SAP_DENE='{"fh_open":{"10":[0,0.03,-0.04]}}'` tek kareyi denemek için. İki gövdede bütün klipler 0 kesişmeli.
- **Ara kareler (2026-12-23):** `fbx_icten.py` FBX'i pozların arasında da örnekler; servis atışı, forehand savurması, uzanma ve kick
  bitişindeki içten geçmeler böyle bulundu (`tenis_pozlar.py` `RAKET_DIS`, deneme: `RAKET_DENE`, tek klip üretimi: `BS_KLIPLER=idle_ready,fh_open`).
- **Raketin savrulması (2026-12-23):** istenen raket yüzü bilek sınırını aşınca çözücü raketi bir iki karede ters yöne atıyordu (temastan
  sonra ileri geri savrulma, ara karede başın içinden geçiş). `savrul.py` ölçer, 0 olmalı; düzeltme `tenis_pozlar.YUZ_DON` (kare başına yüz
  dönüşü, `YUZ_DENE` ile tek klip denenir). Yeni vuruşta `fbx_icten.py`'yi kare başına 6 örnekle de çalıştır (3 örnek ara kareyi kaçırdı);
  `KOL_R=.045` kolda 1,5 cm pay arar.
- **Kollar ve geçişler (2026-12-23):** `fbx_icten.py` artık ön kolları da sayar; iki elli backhandde el eleyse ayrı yazar. `gecis_icten.py`
  bekleme, ayak işi ve vuruşlar arasındaki 0,12 sn'lik karışımı kurup ölçer (`-sina`: yöntemin kendi sınaması). Düzeltmeler
  `tenis_pozlar.py` `DIRSEK_MIN` ve `KOL_DIS` (deneme: `KOL_DENE`). Yeni ya da değişen klipte ikisi de iki gövdede 0 olmalı.
- **Atlas FBX'le birlikte alınır:** renk hücrelerinin sırası üretimden üretime değişebilir. `atlet*.fbx` yenilenince aynı üretimin
  `oyuncak_govde.png` dosyası da `atlet_govde.png` / `atlet_kadin_govde.png` olarak kopyalanır, yoksa ten ve kaş renkleri kayar.

## Fizik turu (2026-12-23)

- `akis()`: anahtar pozlardan kesintisiz yol (30 kare/sn ara kareler `.ince`, FBX'e aynen pişer: `TENIS_ARA`). `sample()` yalnız duruş döngülerinde.
- `kol()`, `egil()`, poz kanalı `legen` (öne °, sağa °): gövde yatışı leğen ve omurgaya bölünür (`tenis.py` Birdie'nin `insan.py`'sini bellekte yamalar).
- Basan ayak leğenle dönmez, taban kökünde döner; bacak bacağa değince havadaki ayak itilir (yine bellekte yama, Birdie dosyası değişmez).
- `atlet_clips.json` `boyDik`: dik iskelette boy. `boy` çömelik duruşta ölçülür; oyun ölçeği `SporcuView.GERCEK_BOY` ile `boyDik`'ten kurulur.
- Ölçü ve denetim: `vucut_olc.py`, `fbx_icten.py`, `gecis_icten.py`, `savrul.py`.

## Kumaş turu (2026-12-24): forma, şort, ayakkabı, raket

yasin: "oyuncuları ve skinleri blenderla üretebilir misin". Eski forma ve şort gövdeye yapışık boyanmış yüzeydi, ayakkabı düz bir blok, raket
borulardan kuruluydu. Şimdi:

- `kumas.py -- <eski kıyafetli fbx> <çıktı öneki>`: gövdenin hacmi bollaştırılır, Blender kumaş benzetimiyle üstüne düşürülür, 700–900 üçgene
  sadeleşir; kıvrım, gölge, dikiş ve yaka fitili ikinci açılımın (UV1) dokularına pişer: `<önek>_kumas.png` (gri çarpan, .5 = etkisiz) ve
  `<önek>_kivrim.png` (normal). Ağ, açılım ve kemik ağırlıkları `<önek>.npz`. Girdi eski kıyafetli FBX'tir: `TS_KIYAFET=0 python3 tenis.py -- … fbx`.
  npz `kiyafet_veri/` altına, dokular `Resources/karakter/` altına kopyalanır.
- `tenis_tip.kiyafet_giy()` her üretimde veriyi giydirir. Ad, etiket, malzeme ve UV0 (desen) sözleşmesi aynı: Dükkan'ın bütün renk ve desenleri
  çalışır. Çarpışma çözücüsü eski ağların kopyasıyla çalışır, hareketler kıyafetten etkilenmez.
- Beyaz yaka ve kol bantları formanın kendi yüzeyinden ayrılıp gövde ağına (atlas rengi) geçer: ek çizim çağrısı yok.
- Paça, kol ve yakanın içinde koyu bir koni var: Unity arka yüzü çizmez, içinden kort görünmesin.
- `kort_ayakkabisi.py`: ayakkabı hesapla kurulur (yuva 0 saya, yuva 1 atlas); dokusu iki gövdede ortak. `raket_agi.py <Resources/karakter>`:
  `raket.bytes` + `raket_doku.png`; ölçüler eskisiyle aynı, `Game/SporcuView.Kumas.cs` okur.
- Marka işareti ve gerçek ürün tasarımı yoktur.

## Kesimler, ten, saç ve aksesuar (2026-12-26)

yasin: "Kaliteyi artıralım blender kullanmalısın", "Yine saç modelleri ve aksesuarlar falan da seçişebilmeli". Oyuncunun görünen bütün yüzeyi artık
FBX'ten değil `Resources/kesim/*.bytes` ağlarından gelir; FBX iskeleti, klipleri ve (kapalı duran) eski ağları verir. Kumaş turunun
`_kumas.png` / `_kivrim.png` dokuları bu yüzden kaldırıldı. Kurulum: `pip install bpy scipy pillow`; MakeHuman verisi (CC0).

- `kesim.py`, `takim_kesim.py`: her takımın üst, şort, etek kalıbı erkek gövdede dikilir (kumaş benzetimi; `KESIM_SAKLA=<dizin>` benzetimi saklar), sonra
  yüzeye bağlı olarak kadına taşınır. Köşe, üçgen, açılım ve doku iki gövdede aynı. `ayakkabi2.py`: ayakkabı ve çorap. `deri.py`: yüz, el, kol, bacak, göz.
- `kesim_uret.py -- <b_e.npz> <b_k.npz> <kes> <parça:takım>`: ağ + pişmiş normal ve gölge. `../skin/doku.py <kes> <bas> <parça:takım>`: dikiş ve baskı kabartmasıyla birleşir (`_n.png`).
- `sac.py`: on altı saç, iki gövde; kuyruk ve örgünün kendi eklemleri ('@' ile başlar) vardır, oyunda yayla sallanır (`SporcuView.Sac.cs`), boyna ve sırta
  dinlenme duruşundan fazla yaklaşamaz. `aksesuar.py`: şapka, siperlik, bandana, bant, gözlük, bileklik, saat, zincir, küpe. Baş parçası saçın
  çıkabileceği en uzak yeri de taşır: saç o sınırın altına bastırılır, böylece her baş parçası her saça oturur.
- `oyuna.py <kes> <deri> <Resources/kesim> <ad…>`: hepsini tek biçime yazar ('TSK1', `SporcuView.Kesim.cs` okur). Kıyafetin altında kalan deri üçgenleri
  işaretlidir ve çizilmez; sondaki iki sade üçgen listesi menünün bütün boyu (sapma ~5 mm) ve maç kamerası içindir (10 mm); köşeler eskilerin alt kümesi; oyun yalnız kullanılan köşeleri tutar. Deride her sade üçgen dört tam üçgene bağlıdır, dördü de gizliyse çizilmez. `kesim_icten.py` Unity'siz içten geçme ölçümüdür: on üst ve alt, bütün klipler. Kemer ve bel 11 mm içeri çekilir: her üst her altla giyilir.
- Yeni saç `Core/Kisi.cs` SAC dizisinin, yeni parça `Core/Katalog.cs` dizisinin SONUNA eklenir (kayıt, iCloud ve arkadaş kodu sırayı kullanır).
- Tasarımlar bize ait; gerçek marka, başka oyunun karakteri ya da ulusal simge yoktur.

## Sol el ve sap (2026-12-24)

Karşılama ve hazır duruşta iki el de saptadır: sağ el dipte, sol el hemen üstünde; raket başı ellerden yukarıda ve önde. Kaynaklar: docs/hareket_sartnamesi.md §10.

- Pozda `el2` (akis anahtarı) ya da `_sol_el(p, uzaklık)` sol eli rakete bağlar; ikisi de `sol = (ağırlık, uzaklık)` kanalına yazılır. Uzaklık iki avucun
  raket boyunca arası (birim): `SAP` sapta sağ elin üstünde, `BOGAZ` boğazda. Ağırlık 0 iken `wrL`/`elL` geçerlidir (serbest el).
- `tenis_tip.sol_tutus_kur`: sol elin yönü, bileği, dirseği ve parmakları tutuştan çözülür. `tenis_tip.sap_yeri`: elin topuğu tenis raketinin dibinde.
- Tanı: `TS_SOL_IZ=1` her pozda bilek bükülmesi, ön kol burulması ve elin saptan açığını (cm) basar; ağırlık 1 iken açık 1 cm'yi geçmemeli.
- Dirsek: hazır, karşılama ve adım kliplerinde sol dirsek dışa açık ve omuzdan aşağıda (`duz`); vuruşta serbest, uçlarda hazır çözüme yaslanır (`kapan`).
  `sol_sicrama.py`: iki el sapta iken elin raketteki dönüşü (°/kare) ve dirseğin yolu (cm/kare). `sevinc_icten.py`: altı sevinç duruşların üstünde.
- Oyunda ölçü: KisiTuru `TUTUS` satırı (sol orta parmağın sap eksenine uzaklığı, cm).

## Servis iki yarıdan (2026-12-26)

yasin: "servis vuruş anında oyuncunun raket tutuş vücut ve bacakların duruşu servis kullandığı alana uygun durmalı". `tenis_pozlar._servis(yari, tip)` altı klibi tek
tariften kurar (sağdan / soldan × düz, kick, slice); `don()` pozu hedefe çevirir. Ölçü ve kaynaklar: `servis_olc.py`, `docs/hareket_sartnamesi.md` §11. Oyunda klibi
`SporcuView.ServisKlip` seçer; oyun içi ölçü `KisiTuru` "yari" bölümü (rapor satırı `YARI`).
