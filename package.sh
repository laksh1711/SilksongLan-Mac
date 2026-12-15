#!/bin/bash
set -eu
cd "$(dirname "$0")"
unset LAB_SOURCE
bash build.sh
stage=$(mktemp -d "$PWD/.build/package.XXXXXX")
out="$stage/SilkLAN"
mkdir -p "$out/BepInEx/plugins"
cp Play.command Join.command README.md LICENSE libdoorstop.dylib "$out/"
cp -R BepInEx/core BepInEx/patchers "$out/BepInEx/"
cp .build/bin/*.dll BepInEx/plugins/TeammateIcon.png "$out/BepInEx/plugins/"
(cd "$stage";COPYFILE_DISABLE=1 zip -qr SilkLAN-Mac.zip SilkLAN -x '*/.DS_Store' '*/._*')
unzip -tq "$stage/SilkLAN-Mac.zip"
cp .build/bin/*.dll BepInEx/plugins/
mv "$stage/SilkLAN-Mac.zip" .
