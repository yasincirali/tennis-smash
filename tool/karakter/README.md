# Oyuncu modeli: A · Atlet

yasin 2026-12-08: "free modellerden bir oyuncu modeli bulalım" → üç aday (Atlet, Oyuncak, Gerçekçi) → "A ile ilerleyelim".

- **Gövde:** Mesh2Motion mankeni (`model-human.glb` + `rig-human.glb`, CC0), UE adlı iskelet. Düz renkli bölgeler, doku yok.
- **Hat:** Birdie Smash `tool/karakter/` (yalnız okunur, kopyalanmadı): `sade.py` gövdeyi keser ve boyar, `karakter.py` poz
  sözlüklerini iskelete uygular, `unity_fbx.py` tek FBX + klip aralıklarını yazar.
- **Klipler tenise özgüdür (2026-12-09):** pozlar `tenis_pozlar.py` (bu klasör), Birdie'nin ad alanında çalışır; Birdie dosyaları
  değişmez. 20 klip: hazır duruş, karşılama, split, yan kayma, öne koşu, geri adım, forehand (açık duruş, topspin, slice, uzanma),
  iki elli backhand, tek elli slice, backhand uzanması, iki vole, smaç, servis duruşu, düz servis, kick servis. Yeni klip listenin SONUNA eklenir.

## Yeniden üretim (bulut)

```bash
python3 -m pip install "bpy==5.2.2" scipy
# birdie-smash/tool/bulut_kurulum.sh içindeki mesh2motion satırları (~/AnimationLibrary/mesh2motion)
export BIRDIE=<birdie-smash yolu> BS_MODEL=sade
python3 -I tool/karakter/tenis.py -- /tmp/tk onizle fh,bh,sv     # anahtar pozlar, dört bakış (poz başına ~1 sn)
python3 -I tool/karakter/tenis.py -- /tmp/fbx_tenis fbx          # atlet.fbx + atlet_clips.json (~1 dk)
cp /tmp/fbx_tenis/atlet.fbx /tmp/fbx_tenis/atlet_clips.json unity/TennisSmash/Assets/Resources/karakter/
```

Günlükteki "adım yayı: … komşu karelerde" satırı = ayak tek karede yer değiştiriyor (kayma). 0,07 birimin üstü düzeltilir
(adım bir önceki anahtara taşınır ya da araya kare eklenir).

Unity içe aktarımı `Editor/KarakterImport.cs` (Legacy animasyon, klip bölme). Boy (1,85 m) ve ileri yönü çalışma anında
iskeletten ölçülür; badminton raketi gizlenir, tenis raketi `raket_pivot` altında kodla kurulur.
