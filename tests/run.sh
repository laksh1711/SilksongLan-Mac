#!/bin/bash
set -eu
cd "$(dirname "$0")/.."
fixture=${1:?Provide the path to a copy of the Bellway_08 test save}
test -f "$fixture"
LAB_SOURCE=tests/Lab.cs bash build.sh
run="$PWD/.build/run$(date +%s)"
mkdir "$run"
echo "$run" > .build/current
pids=""
trap 'for p in $pids;do kill "$p" 2>/dev/null || :;done' EXIT
for i in 1 2 3 4;do
 d="$run/$i"
 mkdir -p "$d/BepInEx/plugins"
 cp -R BepInEx/core BepInEx/patchers "$d/BepInEx/"
 cp .build/bin/*.dll BepInEx/plugins/*.png "$d/BepInEx/plugins/"
 cp Play.command libdoorstop.dylib "$d/"
 role=guest
 if [[ $i = 1 ]];then role=host;cp "$fixture" "$d/test.dat";fi
 SILK_LAB=$role SILK_PRIVATE_WORLD="$d" "$d/Play.command" -screen-fullscreen 0 -screen-width 640 -screen-height 400 -logFile "$d/run.log" >"$d/stdout" 2>&1 &
 pids="$pids $!"
 sleep 2
done
for ((i=0;i<240;i++));do
 if [[ -f "$run/stop" ]];then break;fi
 if grep -q 'TRIAL .* saved ' "$run/1/run.log";then sleep 5;break;fi
 sleep 1
done
