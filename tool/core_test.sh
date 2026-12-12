#!/usr/bin/env bash
# Unity'siz Core kapısı: fizik ölçümleri, skor testi, bot maçları. Depo kökünden: bash tool/core_test.sh
set -euo pipefail
cd "$(dirname "$0")/.."
C=unity/TennisSmash/Assets/TennisSmash/Core
mcs -nowarn:0219,0414,0649,0169 -out:/tmp/ts_fizik.exe tool/unity_test/FizikOlc.cs $C/*.cs && mono /tmp/ts_fizik.exe | tail -1
mcs -nowarn:0219,0414,0649,0169 -out:/tmp/ts_skor.exe tool/unity_test/SkorKos.cs tool/unity_test/SkorTest.cs $C/Skor.cs && mono /tmp/ts_skor.exe | tail -1
mcs -nowarn:0219,0414,0649,0169 -out:/tmp/ts_bot.exe tool/unity_test/BotMac.cs $C/*.cs && mono /tmp/ts_bot.exe > /tmp/ts_bot.txt || { grep FAIL /tmp/ts_bot.txt; tail -1 /tmp/ts_bot.txt; exit 1; }
grep FAIL /tmp/ts_bot.txt || true; tail -1 /tmp/ts_bot.txt   # kırılan satır CI günlüğünde görünsün (2026-12-12)
