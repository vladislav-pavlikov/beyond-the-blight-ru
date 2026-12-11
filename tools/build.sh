#!/usr/bin/env bash
# Build BtbRussian.dll with Roslyn from the .NET SDK, against the game's own assemblies.
#   GAME_DIR      folder that contains "Beyond The Blight_Data"
#   BEPINEX_CORE  BepInEx/core folder of BepInEx 5.4.x (BepInEx.dll, 0Harmony.dll)
#   CSC           path to csc.dll (default: found in the newest installed .NET SDK)
set -euo pipefail
: "${GAME_DIR:?set GAME_DIR}" "${BEPINEX_CORE:?set BEPINEX_CORE}"
root="$(cd "$(dirname "$0")/.." && pwd)"
m="$GAME_DIR/Beyond The Blight_Data/Managed"
if [ -z "${CSC:-}" ]; then
  sdk="$(dotnet --list-sdks | tail -1)"            # e.g. 10.0.107 [/usr/local/share/dotnet/sdk]
  CSC="$(echo "$sdk" | sed -E 's/^([^ ]+) \[(.*)\]$/\2\/\1/')/Roslyn/bincore/csc.dll"
fi
csc="$CSC"
mkdir -p "$root/build"
refs=()
for a in mscorlib netstandard System System.Core UnityEngine UnityEngine.CoreModule UnityEngine.UI \
         UnityEngine.TextRenderingModule UnityEngine.TextCoreFontEngineModule UnityEngine.UnityWebRequestModule \
         Unity.TextMeshPro Unity.InputSystem Assembly-CSharp; do
  refs+=("-r:$m/$a.dll")
done
dotnet "$csc" -nologo -target:library -optimize+ -nostdlib+ -noconfig -langversion:9 \
  -out:"$root/build/BtbRussian.dll" "${refs[@]}" -r:"$BEPINEX_CORE/BepInEx.dll" -r:"$BEPINEX_CORE/0Harmony.dll" \
  "$root/plugin/RussianLocalization.cs"
echo "built $root/build/BtbRussian.dll"
