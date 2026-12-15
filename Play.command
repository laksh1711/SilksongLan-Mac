#!/bin/sh
set -eu
cd "$(dirname "$0")"
ROOT="$PWD"
APP="${SILKSONG_HOME:-$HOME/Games/Hollow Knight Silksong}/Hollow Knight Silksong.app"
for candidate in "$ROOT/../Hollow Knight Silksong.app" "$APP" "/Applications/Hollow Knight Silksong.app"; do
    if [ -x "$candidate/Contents/MacOS/Hollow Knight Silksong" ]; then
        APP="$candidate"
        break
    fi
done
if [ ! -f "$APP/Contents/Resources/Data/Managed/Assembly-CSharp.dll" ]; then
    echo "Put the SilkLAN folder next to Hollow Knight Silksong.app and try again."
    exit 1
fi
cd "$APP/.."
export DOORSTOP_ENABLED=1 DOORSTOP_TARGET_ASSEMBLY="$ROOT/BepInEx/core/BepInEx.Preloader.dll"
exec /usr/bin/arch -x86_64 -e DYLD_INSERT_LIBRARIES="$ROOT/libdoorstop.dylib" "$APP/Contents/MacOS/Hollow Knight Silksong" "$@"
