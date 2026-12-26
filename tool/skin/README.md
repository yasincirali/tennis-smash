# Skin baskıları (2026-12-26)

yasin: "skin kısmı daha göze hitap eder olmalı, burada yine diğer oyunları düşün best practiceleri uygula"

## Ne nerede
- `kalip.py`: formanın ve şortun dikiş kalıbı (ön, arka, iki kol ayrı pano, sabit 900 px/m). `Core/Kalip.cs` ile aynı hesap; Unity bunu FBX içe
  alınırken uv3'e yazar (`Editor/KarakterImport.cs`). İki gövde aynı kalıbı kullanır: tek doku ikisine de oturur.
- `ciz.py`: çizim kitaplığı. `takimlar.py`: bütün takımlar ve `EK` (gövde atlasında boyanan hücreler; `Core/Skin.cs` ile aynı, KatalogTest denetler).
- Üretim: `python3 -I tool/skin/takimlar.py <klasör> [anahtar...]` (numpy, scipy, pillow; ~20 sn). `duz_*` yalnız önizleme içindir.
  Çıktı `unity/TennisSmash/Assets/Resources/skin/` altına alınır: `<anahtar>_<parça>.png` ve `_m.png` (R metal, G ışıma, B parlaklık).
- `onizle.py`: Blender Cycles ile hızlı önizleme. Son söz oyunun karesinde: `-tsskin <klasör>` (Game/SkinTuru.cs), ürün resimleri `-tsesya` (Game/EsyaFoto.cs).

## Kurallar
- Her takım tek fikir; büyük motif sırtta (maçta oyuncu arkadan görülür). Siluet ve ölçü değişmez, güç vermez.
- Işıyan yer az: topun okunurluğu SkinTuru'nda düz kıyafetle aynı maçta ölçülür.
- Parça kimliği, adı, fiyatı ve yolu baskıyla değişmez. Başka oyunların tasarımı, logo, marka, ulusal simge yok.

## Kaynaklar
Riot: takım tek tema ve oyunda okunurluk yazıları; Naavik: kozmetik satışı; Game Developer: mağaza vitrini; Mobile Matters: Brawl Stars nadirlik sınıfları;
Sports Illustrated: 2025'in formaları. Alınan yöntemdir, çizim değil.
