# Unity ML-Agents (tenis)

2026-12-13, yasin: "ml-agents'ı ekleyelim ve rapor çıkarttıralım". Kaynak: https://github.com/Unity-Technologies/ml-agents
(paket `com.unity.ml-agents` 4.1.0, `"unity": "6000.0"`, bağımlılık `com.unity.ai.inference` 2.6.1; Python eğitici
`mlagents` 1.2.0.dev0, Python 3.10.1-3.10.12, torch 2.1.1-2.8.0). Sabit commit `4649106d` (paket ve eğitici aynı commit).

## Neden ana manifest'te değil
Paket ve Inference Engine mağaza derlemesine girerse IPA büyür ve iOS hattına ölçülmemiş bir risk eklenir; oyunda henüz
eğitilmiş model yok. Bu yüzden paket yalnız `ml-egitim.yml` içinde geçici olarak manifest'e yazılır, ajan kodu
(`Game/ML/TenisAjan.cs`) `TS_ML` tanımıyla yalnız `CiBuild.LinuxEgitim` derlemesinde derlenir. Bir model oyuna girdiğinde
(rakip YZ) paket ana manifest'e alınır ve TestFlight boyutu ölçülür.

## Ortam
- Görüntüsüz: her ajan bir `Core/Match` (BotMac döngüsü), Yardımlı kip (koşuyu yardım yapar, ajan kaydırır).
- Karar: her gelen topta ve her servisimde bir. Gözlem 18 (top konum/hız, iki oyuncu, gelen temas noktası, servis, rakip tipi,
  temasa kalan süre, ralli). Eylem 4 sürekli: yön, hız, dikey (yukarı topspin/lob, aşağı slice), parmağın kalkış anı.
- Ödül: sayı ±1, ajanın her vuruşu +0,05. Bölüm 8 sayı; rakip (Duvar/Topçu/Kesici) ve zemin her bölüm rastgele.
- Bulutta sahte API ile ölçüldü: tek çekirdekte ~2.400 karar/sn; sabit orta kaydırma Yardımlı'da sayıların ~2/3'ünü alıyor
  (Yardımlı kolay; Pro ortamı sonraki adım).

## Çalıştırma
- `ml/**` dalına push ya da Actions › "ML-Agents — tenis eğitimi" › Run (adım, ortam sayısı). Sonuç `ml-sonuc` dalında `r<run>/`
  (`Tenis.onnx`, `training_status.json`, `oyuncu_ozet.txt`: her 200 bölümde ortalama sayı kazanma).
- Yerelde (yasin PC): `pip install` aynı commit'ten, `mlagents-learn ml/tenis_ppo.yaml --run-id=tenis`, sonra Editor'da Play
  (sahnede `-tsegitim` yok; Editor'dan eğitim için Egitim bileşeni elle eklenir).
