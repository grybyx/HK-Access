#!/bin/sh
# HKAccess bauen unter Linux mit Roslyn aus PowerShell 7 (ohne .NET-SDK).
# Pfade über Parameter oder Umgebungsvariablen:
#   GAME_MANAGED  hollow_knight_Data/Managed des Spiels (Assembly-CSharp.dll und Unity-DLLs)
#   BEPINEX_CORE  BepInEx/core von BepInEx 5.4.23.x (BepInEx.dll, 0Harmony.dll)
#   PWSH          PowerShell 7 (bringt Microsoft.CodeAnalysis.CSharp.dll mit)
# Aufruf: ./build.sh [Managed] [BepInEx/core] [Ausgabe]
# Die Auslieferung braucht zusätzlich prism.dll 0.18.3 (Windows x64, https://github.com/ethindp/prism/releases)
# neben HKAccessSpeech64.exe.
set -e
HERE="$(cd "$(dirname "$0")" && pwd)"
MANAGED="${1:-$GAME_MANAGED}"
BEP="${2:-$BEPINEX_CORE}"
OUT="${3:-$HERE/out}"
PW="${PWSH:-pwsh}"
if [ -z "$MANAGED" ] || [ -z "$BEP" ]; then
  echo "Aufruf: $0 <Managed> <BepInEx/core> [Ausgabe]  (oder GAME_MANAGED und BEPINEX_CORE setzen)"
  exit 1
fi
mkdir -p "$OUT"
"$PW" -NoProfile -File "$HERE/tools/roslyn_build.ps1" -Managed "$MANAGED" -Bep "$BEP" -Src "$HERE/src" -Out "$OUT"
# Hilfsprogramm der Szenenbeschreibung (.NET Framework 4.5) mit mcs aus Mono; das Spiel lädt es nicht
A="${MONO_API:-/usr/lib/mono/4.5-api}"
mcs -nologo -nostdlib -noconfig -target:exe -platform:anycpu -optimize+ -langversion:5 -warn:1 -codepage:utf8 -out:"$OUT/HKAccessScene.exe" \
  -r:$A/mscorlib.dll -r:$A/System.dll -r:$A/System.Core.dll -r:$A/System.Drawing.dll -r:$A/System.Web.Extensions.dll \
  -r:$A/System.IO.Compression.dll -r:$A/System.IO.Compression.FileSystem.dll "$HERE"/src/Scene/*.cs
cp "$HERE"/dist/catalog.json "$OUT"/
cp "$HERE"/dist/*.exe.config "$OUT"/ 2>/dev/null || true
cp "$HERE"/dist/HKAccess_Raumkarte.txt "$OUT"/
echo "Fertig: $OUT"
