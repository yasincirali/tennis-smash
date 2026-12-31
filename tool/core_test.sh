#!/usr/bin/env bash
# Unity'siz Core kapısı: fizik ölçümleri, skor testi, bot maçları. Depo kökünden: bash tool/core_test.sh
set -euo pipefail
cd "$(dirname "$0")/.."
C=unity/TennisSmash/Assets/TennisSmash/Core
# Dil (2026-12-18): oyuncuya görünen her Türkçe metnin İngilizce karşılığı Core/Dil.cs'te olmalı ("her yeni metin tüm dillerde").
python3 tool/dil_kontrol.py
# Aralık (2026-12-26): menüdeki her boşluk ve köşe tek ölçekten (4 8 12 16 24 32 48).
python3 tool/aralik_kontrol.py
# Mağaza metni (2026-12-23): Apple sınırları ve reklam / satın alma sözünün iki hali (store_listing/odeme.txt).
python3 tool/asc/metin.py
mcs -nowarn:0219,0414,0649,0169 -out:/tmp/ts_dil.exe tool/unity_test/DilTest.cs $C/Dil.cs && LANG=C.UTF-8 mono /tmp/ts_dil.exe
mcs -nowarn:0219,0414,0649,0169 -out:/tmp/ts_fizik.exe tool/unity_test/FizikOlc.cs $C/*.cs && mono /tmp/ts_fizik.exe | tail -1
mcs -nowarn:0219,0414,0649,0169 -out:/tmp/ts_skor.exe tool/unity_test/SkorKos.cs tool/unity_test/SkorTest.cs $C/Skor.cs && mono /tmp/ts_skor.exe | tail -1
mcs -nowarn:0219,0414,0649,0169 -out:/tmp/ts_bot.exe tool/unity_test/BotMac.cs $C/*.cs && mono /tmp/ts_bot.exe > /tmp/ts_bot.txt || { grep -E "FAIL|SÜRE|ariyer|Tie-break maçında|Uzun ralli|Yarı yardımlı|Pro|ilk maç|ilk adım|ilk üç" /tmp/ts_bot.txt; tail -1 /tmp/ts_bot.txt; exit 1; }
grep -E "FAIL|SÜRE|ariyer|Tie-break maçında|Uzun ralli|Yarı yardımlı|Pro|[Gg]örev|İlk|ilk maç|ilk adım|ilk üç" /tmp/ts_bot.txt || true; tail -1 /tmp/ts_bot.txt   # kırılan satır CI günlüğünde görünsün (2026-12-12); maç süresi ölçümü de (2026-12-17)
# Sayı klibi (2026-12-19): kaydedilen maç kare kare aynı tekrar oynar, en iyi sayı ve klip sınırları (Core/SayiKlibi.cs).
mcs -nowarn:0219,0414,0649,0169 -out:/tmp/ts_tekrar.exe tool/unity_test/TekrarTest.cs $C/*.cs && LANG=C.UTF-8 mono /tmp/ts_tekrar.exe > /tmp/ts_tekrar.txt || { grep FAIL /tmp/ts_tekrar.txt; exit 1; }
tail -1 /tmp/ts_tekrar.txt
# Temas anı (2026-12-28): donma raket topa girince başlar, top tam hızla çıkar, üç temas sınıfı; 30/60/120 kare/sn (Core/VurusHis.cs).
mcs -nowarn:0219,0414,0649,0169 -out:/tmp/ts_vurushis.exe tool/unity_test/VurusHisTest.cs $C/*.cs && LANG=C.UTF-8 mono /tmp/ts_vurushis.exe > /tmp/ts_vurushis.txt || { grep FAIL /tmp/ts_vurushis.txt; exit 1; }
tail -1 /tmp/ts_vurushis.txt
# İpucu sırası (2026-12-29): servis beklenirken açık, top oyuna girince kapalı, okunmayan geri gelir (Core/IpucuSira.cs).
mcs -nowarn:0219,0414,0649,0169 -out:/tmp/ts_ipucu.exe tool/unity_test/IpucuTest.cs $C/*.cs && LANG=C.UTF-8 mono /tmp/ts_ipucu.exe > /tmp/ts_ipucu.txt || { grep FAIL /tmp/ts_ipucu.txt; exit 1; }
tail -1 /tmp/ts_ipucu.txt
# Katalog ve ekonomi (2026-12-22): eski parçalar, seviye yolu, takımlar, fiyat bantları, XP eğrisi, zorluk payı (Core/Katalog.cs).
mcs -nowarn:0219,0414,0649,0169 -out:/tmp/ts_katalog.exe tool/unity_test/KatalogTest.cs $C/*.cs && LANG=C.UTF-8 mono /tmp/ts_katalog.exe > /tmp/ts_katalog.txt || { grep FAIL /tmp/ts_katalog.txt; exit 1; }
grep -E "Harcama|Seviye eğrisi|Takımlar" /tmp/ts_katalog.txt; tail -1 /tmp/ts_katalog.txt
# Kişi (2026-12-22): gövde, ten, saç; eski kayıt aynı görünür, bozuk alan, iCloud birleşmesi (Core/Kisi.cs).
mcs -nowarn:0219,0414,0649,0169 -out:/tmp/ts_kisi.exe tool/unity_test/KisiTest.cs $C/*.cs && LANG=C.UTF-8 mono /tmp/ts_kisi.exe > /tmp/ts_kisi.txt || { grep FAIL /tmp/ts_kisi.txt; exit 1; }
tail -1 /tmp/ts_kisi.txt
# Tur yolu, ödüllü video, paketler (2026-12-22): Core/TurYolu.cs, Core/OdulluVideo.cs, Core/Paket.cs.
mcs -nowarn:0219,0414,0649,0169 -out:/tmp/ts_yol.exe tool/unity_test/YolTest.cs $C/*.cs && LANG=C.UTF-8 mono /tmp/ts_yol.exe > /tmp/ts_yol.txt || { cat /tmp/ts_yol.txt; exit 1; }
grep -E "ara ödül maç|günde 6 maç|YOL OK" /tmp/ts_yol.txt
# Kayıp kartı (2026-12-31): neden, çare, en yakın hedef (Core/KayipSoz.cs).
mcs -nowarn:0219,0414,0649,0169 -out:/tmp/ts_kayip.exe tool/unity_test/KayipTest.cs $C/*.cs && LANG=C.UTF-8 mono /tmp/ts_kayip.exe > /tmp/ts_kayip.txt || { cat /tmp/ts_kayip.txt; exit 1; }
tail -1 /tmp/ts_kayip.txt
# iCloud kaydı (2026-12-20): paket biçimi, ilerleme asla geri gitmez, Top cüzdanı (Core/Bulut.cs).
mcs -nowarn:0219,0414,0649,0169 -out:/tmp/ts_bulut.exe tool/unity_test/BulutTest.cs $C/*.cs && LANG=C.UTF-8 mono /tmp/ts_bulut.exe > /tmp/ts_bulut.txt || { grep FAIL /tmp/ts_bulut.txt; exit 1; }
tail -1 /tmp/ts_bulut.txt
# Arkadaş maçı (2026-12-22): kod, defter, tarzın taşınması ve denge (Core/Tarz.cs, Core/ArkadasKod.cs, Core/Arkadas.cs).
mcs -nowarn:0219,0414,0649,0169 -out:/tmp/ts_arkadas.exe tool/unity_test/ArkadasTest.cs $C/*.cs && LANG=C.UTF-8 mono /tmp/ts_arkadas.exe > /tmp/ts_arkadas.txt || { cat /tmp/ts_arkadas.txt; exit 1; }
grep -E "kazandı|taşınır|Güçlü" /tmp/ts_arkadas.txt; tail -1 /tmp/ts_arkadas.txt
# Canlı maç (2026-12-23): iki sahte telefon, gecikme, kayıp, kopma, arka plan, rövanş (Core/Canli.cs, Match.Canli.cs, CanliOturum.cs).
mcs -nowarn:0219,0414,0649,0169 -out:/tmp/ts_canli.exe tool/unity_test/CanliTest.cs $C/*.cs && LANG=C.UTF-8 mono /tmp/ts_canli.exe > /tmp/ts_canli.txt || { cat /tmp/ts_canli.txt; exit 1; }
grep -E "rtt" /tmp/ts_canli.txt; tail -1 /tmp/ts_canli.txt
# Özel kupalar (2026-12-23): açılış günü, akış, kayıt, bağlantı, maç süresi (Core/OzelKupa.cs). Maçları BotMac'in botu oynar.
mcs -main:KupaTest -nowarn:0219,0414,0649,0169 -out:/tmp/ts_kupa.exe tool/unity_test/KupaTest.cs tool/unity_test/BotMac.cs $C/*.cs && LANG=C.UTF-8 mono /tmp/ts_kupa.exe > /tmp/ts_kupa.txt || { cat /tmp/ts_kupa.txt; exit 1; }
grep -E "SÜRE" /tmp/ts_kupa.txt; tail -1 /tmp/ts_kupa.txt
# Rakip temposu (2026-12-28): kaybedince yavaşlar, kazandıkça hızlanır; kişilik, kayıt, metin ve bot kariyeriyle denge (Core/Tempo.cs).
mcs -optimize+ -main:TempoTest -nowarn:0219,0414,0649,0169 -out:/tmp/ts_tempo.exe tool/unity_test/TempoTest.cs tool/unity_test/BotMac.cs $C/*.cs && LANG=C.UTF-8 mono /tmp/ts_tempo.exe > /tmp/ts_tempo.txt || { cat /tmp/ts_tempo.txt; exit 1; }
grep -E "oyuncu \(" /tmp/ts_tempo.txt; tail -1 /tmp/ts_tempo.txt
# Kadraj (2026-12-13): skor ve Güç bantları, köşe taşması, dikey denge; 4 ekran oranı. Game/Kadraj.cs saf matematik.
mcs -nowarn:0219,0414,0649,0169 -out:/tmp/ts_kad.exe tool/unity_test/KadrajTest.cs unity/TennisSmash/Assets/TennisSmash/Game/Kadraj.cs && LANG=C.UTF-8 mono /tmp/ts_kad.exe > /tmp/ts_kad.txt || { grep FAIL /tmp/ts_kad.txt; exit 1; }
tail -1 /tmp/ts_kad.txt
# Maç sonu çekimi (2026-12-22): planların kadrajı, file ve zemin payı, sıçrama, plan süreleri; 4 ekran oranı (Game/SonCekim.cs saf matematik).
mcs -nowarn:0219,0414,0649,0169 -out:/tmp/ts_son.exe tool/unity_test/SonCekimTest.cs unity/TennisSmash/Assets/TennisSmash/Game/SonCekim.cs $C/*.cs && LANG=C.UTF-8 mono /tmp/ts_son.exe > /tmp/ts_son.txt || { grep FAIL /tmp/ts_son.txt; exit 1; }
tail -1 /tmp/ts_son.txt
