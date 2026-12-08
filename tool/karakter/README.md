# Oyuncu modeli: A · Atlet

yasin 2026-12-08: "free modellerden bir oyuncu modeli bulalım" → üç aday (Atlet, Oyuncak, Gerçekçi) → "A ile ilerleyelim".

- **Gövde:** Mesh2Motion mankeni (`model-human.glb` + `rig-human.glb`, CC0), UE adlı iskelet. Düz renkli bölgeler, doku yok.
- **Hat:** Birdie Smash `tool/karakter/` (yalnız okunur, kopyalanmadı): `sade.py` gövdeyi keser ve boyar, `karakter.py` poz
  sözlüklerini iskelete uygular, `unity_fbx.py` tek FBX + klip aralıklarını yazar.
- **Şimdiki FBX geçicidir:** klipler Birdie'nin badminton pozlarıdır. Tenise özgü ilk 11 klip (`docs/hareket_sartnamesi.md`)
  yazılınca aynı adımla yeniden üretilir; oyunda yalnız `Game/SporcuView.cs` `Esle` tablosu değişir.

## Yeniden üretim (bulut)

```bash
python3 -m pip install "bpy==5.2.2" scipy
# birdie-smash/tool/bulut_kurulum.sh içindeki mesh2motion satırları (~/AnimationLibrary/mesh2motion)
cd birdie-smash/tool/karakter
BS_MODEL=sade python3 -I unity_fbx.py -- /tmp/fbx_atlet atlet      # ~4 dk CPU
cp /tmp/fbx_atlet/atlet.fbx <tennis-smash>/unity/TennisSmash/Assets/Resources/karakter/
# atlet_clips.json: hitK/hold null ise -1/0 yazılır (JsonUtility null int okumaz), drop alanı atılır
```

Unity içe aktarımı `Editor/KarakterImport.cs` (Legacy animasyon, klip bölme). Boy (1,85 m) ve ileri yönü çalışma anında
iskeletten ölçülür; badminton raketi gizlenir, tenis raketi `raket_pivot` altında kodla kurulur.
