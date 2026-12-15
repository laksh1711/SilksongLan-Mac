#!/bin/bash
set -eu
cd "$(dirname "$0")"
M="${SILKSONG_HOME:-$HOME/Games/Hollow Knight Silksong}/Hollow Knight Silksong.app/Contents/Resources/Data/Managed"
mkdir -p .build/bin
sdk=$(dotnet --list-sdks|tail -1)
path=$(echo "$sdk"|cut -d'[' -f2|cut -d']' -f1)
refs=()
for f in mscorlib System System.Core netstandard UnityEngine Assembly-CSharp PlayMaker Newtonsoft.Json TeamCherry.SharedUtils TeamCherry.TK2D UnityEngine.{CoreModule,Physics2DModule,InputLegacyModule,IMGUIModule,UI,UIModule,ImageConversionModule,TextRenderingModule,AnimationModule};do refs+=("-r:$M/$f.dll");done
compile(){ dotnet "$path/${sdk%% *}/Roslyn/bincore/csc.dll" -nologo -target:library -optimize+ -nowarn:0618,8632,0436,0649 -nostdlib+ "${refs[@]}" -r:BepInEx/core/0Harmony.dll -r:BepInEx/core/BepInEx.dll "$@"; }
compile -out:.build/bin/LanBridge.dll src/LanBridge.cs src/Players.cs src/Party.cs ${LAB_SOURCE:-}
compile -out:.build/bin/SilksongLanCoop.dll -r:.build/bin/LanBridge.dll src/SilksongLanCoop.cs src/Enemies.cs
