#!/usr/bin/env bash
# Unity'siz C# derleme kapısı (2026-12-08, Birdie Smash tool/unity_test/derleme/derle.sh'ten uyarlandı). Neden: bulutta Unity
# yok; Game kodu yalnız TestFlight derlemesinde derlenirse kırık PR yeşil görünür (Birdie 29 Kas: #203, #204).
# Roslyn (dotnet SDK) + Unity 2021.3 modül başvuru DLL'leri ile Core + Game derlenir. Editor/ dışarıda: nuget paketinde
# UnityEditor.dll yok. Hedef: derleme_taban.txt BOŞ (bilinen hata yok); listede olmayan her hata kırmızıdır.
# Gerçek motor Unity 6000.0: yalnız iki sürümde de olan ve Unity 6'da hata düzeyinde eskimiş sayılmayan API kullanılır.
# Kullanım: bash tool/unity_test/derleme/derle.sh          (kapı)
#           bash tool/unity_test/derleme/derle.sh --taban  (bilinçli API değişikliğinden sonra tabanı yeniden yaz)
set -euo pipefail
cd "$(dirname "$0")"
if [ ! -d ue_dll/lib/net35 ]; then
  curl -fsSL -o /tmp/ue.nupkg https://api.nuget.org/v3-flatcontainer/unityengine.modules/2021.3.33/unityengine.modules.2021.3.33.nupkg
  rm -rf ue_dll && mkdir ue_dll && unzip -q /tmp/ue.nupkg "lib/*" -d ue_dll && chmod -R u+rwX,go+rX ue_dll   # nupkg izinleri okumayı kapatabiliyor (Birdie CI MSB3246)
fi
{ echo '<Project><ItemGroup>'; for f in ue_dll/lib/net35/*.dll; do n=$(basename "$f" .dll); echo "<Reference Include=\"$n\"><HintPath>$PWD/$f</HintPath><Private>false</Private></Reference>"; done; echo '</ItemGroup></Project>'; } > ue_dll/basvuru.props
touch derleme_taban.txt
dotnet build -nologo -v q "-clp:NoSummary;ForceNoAlign" Derleme.csproj > /tmp/ts_derleme.log 2>&1 || true
grep -E ': error ' /tmp/ts_derleme.log | sed -E 's#^.*/Assets/TennisSmash/##; s/\([0-9]+,[0-9]+\)//; s/ \[[^]]*\]$//' | sort -u > /tmp/ts_derleme_hata.txt || true
if [ "${1:-}" = "--taban" ]; then cp /tmp/ts_derleme_hata.txt derleme_taban.txt; echo "taban: $(wc -l < derleme_taban.txt) satır"; exit 0; fi
yeni=$(comm -23 /tmp/ts_derleme_hata.txt <(sort -u derleme_taban.txt) || true)
if [ -n "$yeni" ]; then
  echo "Yeni derleme hatası (Unity bunları derlemede kırar):"
  grep -E ': error ' /tmp/ts_derleme.log | sed -E 's#^.*/Assets/TennisSmash/##; s/ \[[^]]*\]$//' | sort -u | while read -r l; do
    k=$(echo "$l" | sed -E 's/\([0-9]+,[0-9]+\)//'); grep -qxF "$k" <<<"$yeni" && echo "  $l"; done
  exit 1
fi
if ! grep -q 'Derleme.dll\|0 Error\|Build succeeded' /tmp/ts_derleme.log && grep -qE 'error (MSB|NU)' /tmp/ts_derleme.log; then
  echo "Derleme koşmadı (MSBuild/NuGet hatası):"; grep -E 'error (MSB|NU)' /tmp/ts_derleme.log | head -5; exit 1
fi
echo "Derleme kapısı: yeni hata yok ($(wc -l < /tmp/ts_derleme_hata.txt) bilinen)."
