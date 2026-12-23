#!/usr/bin/env bash
# usage: bash check.sh [quick]     (Git Bash, from the world's folder; Unity must be closed for this project)
# Compiles, builds the scene, plays it and builds the Quest bundle. "quick" stops after compiling. Fails on the first problem.
cd "$(dirname "$0")"; U="/c/Program Files/Unity/Hub/Editor/2022.3.22f1/Editor/Unity.exe"; mkdir -p Logs
run() { # log name, build target, Unity arguments
  local log="Logs/$1.log" t="$2" s=$SECONDS; shift 2
  "$U" -batchmode -buildTarget "$t" -projectPath "$(pwd -W)" -logFile "$log" "$@"; local rc=$?
  local n; n=$(grep -c 'error CS' "$log")
  # a first pass may name types that Unity compiles a moment later; Unity's own exit code decides then
  echo "$log: exit $rc, $((SECONDS - s)) s$([ $rc -ne 0 ] && echo ", $n compiler errors")"
  grep -h '^\[ProjectChecks\]\|^\[WorldStarter\]' "$log" | sort -u
  [ $rc -eq 0 ] || { grep -h 'error CS\|UdonSharp.*rror' "$log" | sort -u | head -20; exit 1; }
}
W=StandaloneWindows64
run programs $W -executeMethod WorldStarter.MakePrograms -quit
run udon     $W -executeMethod ProjectChecks.CompileUdon
[ "$1" = quick ] && exit 0
run scene    $W -executeMethod WorldStarter.BuildScene -quit
run smoke    $W -executeMethod WorldStarter.Smoke
run android  Android -executeMethod ProjectChecks.BuildSceneBundle -checkScene Assets/World/World.unity
echo "ALL PASS"
