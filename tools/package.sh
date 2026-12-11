#!/usr/bin/env bash
# Assemble the player archive: BepInEx + plugin + data + font + install notes.
#   BEPINEX_DIST  unpacked BepInEx_win_x64_5.4.x zip (winhttp.dll, doorstop_config.ini, BepInEx/)
#   VERSION       e.g. 1.2.0
set -euo pipefail
: "${BEPINEX_DIST:?set BEPINEX_DIST}" "${VERSION:?set VERSION}"
root="$(cd "$(dirname "$0")/.." && pwd)"
stage="$root/build/stage"; rm -rf "$stage"; mkdir -p "$stage"
cp -R "$BEPINEX_DIST"/. "$stage/"
find "$stage" -name "*.xml" -delete
p="$stage/BepInEx/plugins/BtbRussian"; mkdir -p "$p"
cp "$root/build/BtbRussian.dll" "$root/plugin/RussianLocalization.cs" "$root/data/ru.csv" "$root/data/fixes.csv" \
   "$root/font/BTBPixelCyrillic.ttf" "$p/"
cp "$root/release/УСТАНОВКА.txt" "$stage/"
out="$root/build/BeyondTheBlight-RU-v$VERSION.zip"; rm -f "$out"
# Python's zipfile marks non-ASCII names as UTF-8, so Windows shows УСТАНОВКА.txt correctly.
python3 - "$stage" "$out" <<'PY'
import os, sys, zipfile
stage, out = sys.argv[1], sys.argv[2]
with zipfile.ZipFile(out, "w", zipfile.ZIP_DEFLATED) as z:
    for d, _, files in sorted(os.walk(stage)):
        for f in sorted(files):
            full = os.path.join(d, f)
            z.write(full, os.path.relpath(full, stage))
PY
echo "packed $out"
