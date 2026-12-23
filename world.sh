#!/usr/bin/env bash
# The Unity side of the house builder, without clicking. Git Bash on Windows; Unity must not have this project open.
#   ./world.sh              all of it: setup, build, quick test, Quest build
#   ./world.sh setup        fetch the VRChat SDK and import the project (once, or after an SDK change)
#   ./world.sh build        compile the scripts and write the scene
#   ./world.sh test PART [desktop|vr] [more HBTest arguments]     play it; "test" alone plays owner on both
#   ./world.sh quest        build the scene for Quest, to see that it does
#   ./world.sh upload       update the world on VRChat, PC and Quest (needs a desktop session and a signed-in SDK)
#   ./world.sh open         open the project in Unity
# Logs: unity/Logs. UNITY=path overrides where Unity is.
set -uo pipefail
cd "$(dirname "$0")/unity" || exit 1
V=$(sed -n 's/^m_EditorVersion: //p' ProjectSettings/ProjectVersion.txt | tr -d '\r')
UNITY="${UNITY:-/c/Program Files/Unity/Hub/Editor/$V/Editor/Unity.exe}"; PC=StandaloneWindows64
export PATH="$HOME/.dotnet/tools:$PATH"; mkdir -p Logs
die() { echo "FAILED: $*" >&2; exit 1; }
[ -x "$UNITY" ] || die "Unity $V is not at $UNITY. Install it with Android Build Support."
closed() { [ ! -e Temp/UnityLockfile ] || rm -f Temp/UnityLockfile 2>/dev/null || die "Unity has this project open. Close it first."; }

# VRChat's tools rewrite this file so that Git would take in one of their packages
tidy() { git checkout -q -- Packages/.gitignore 2> /dev/null; }

unity() { # name, build target, Unity arguments
  local log="Logs/$1.log" t="$2" s=$SECONDS rc; closed; shift 2
  "$UNITY" -batchmode -accept-apiupdate -buildTarget "$t" -projectPath "$(pwd -W)" -logFile "$log" "$@"; rc=$?; tidy
  echo "$(basename "$log" .log): exit $rc, $((SECONDS - s)) s"
  grep -h -E '^\[(ProjectChecks|PlayTest)\] .*(PASS|FAIL|clean|bundle)' "$log" | sort -u | cut -c1-300
  # a first pass may name types that Unity compiles a moment later, so the exit code decides
  [ $rc -eq 0 ] || { grep -h -E 'error CS|UdonSharp.*rror|error occurred while resolving' "$log" | sort -u | head -20; die "see unity/$log"; }
}
setup() {
  command -v vpm > /dev/null || die "vpm is missing: dotnet tool install -g vrchat.vpm.cli"
  vpm resolve project "$(pwd -W)" > Logs/vpm.log 2>&1 || { tail -20 Logs/vpm.log; die "vpm resolve"; }
  for p in base worlds; do [ -f Packages/com.vrchat.$p/package.json ] || die "vpm left no com.vrchat.$p, see unity/Logs/vpm.log"; done
  # Unity and the SDK rewrite these on their own: ids of generated files, PC or Quest values
  git update-index --skip-worktree ProjectSettings/{EditorBuildSettings,AudioManager,QualitySettings}.asset 2> /dev/null
  unity setup-1-import $PC -executeMethod ProjectChecks.Configure
  # Unity would quit before MakePrograms' own import of the menu text finishes
  local tmp; tmp=$(ls -d Library/PackageCache/com.unity.textmeshpro*/Package*Resources | head -1)
  unity setup-2-text $PC -importPackage "$(pwd -W)/$tmp/TMP Essential Resources.unitypackage" -quit
}
ready() { [ -d "Assets/TextMesh Pro" ] || setup; }
build() {
  ready
  unity build-1-programs $PC -executeMethod HouseBuilderScene.MakePrograms -quit
  unity build-2-udon $PC -executeMethod ProjectChecks.CompileUdon
  unity build-3-scene $PC -executeMethod HouseBuilderScene.BuildScene -quit
}
play() { local part="$1" who="${2:-desktop}"; shift; [ $# -gt 0 ] && shift; unity "test-$part-$who" $PC -executeMethod HBTest.Run -part "$part" -player "$who" -shots "Logs/shots-$part-$who" "$@"; }
quest() {
  unity quest-1-settings Android -executeMethod ProjectChecks.Configure
  unity quest-2-bundle Android -executeMethod ProjectChecks.BuildSceneBundle -checkScene Assets/HouseBuilder/HouseBuilder.unity
}
upload() {
  closed; [ -f Assets/HouseBuilder/HouseBuilder.unity ] || die "no scene yet: ./world.sh build"
  [ -s Upload/world-id.txt ] || die "Upload/world-id.txt is missing; without it this would make a second world"
  [ -f Upload/log.txt ] && mv Upload/log.txt "Upload/log-$(date -r Upload/log.txt +%Y%m%d-%H%M%S).txt"
  cp Upload/world.json Upload/request.json
  local id; id=$(powershell.exe -NoProfile -Command "(Start-Process '$(cygpath -w "$UNITY")' -ArgumentList '-projectPath','\"$(cygpath -w "$PWD")\"','-buildTarget','$PC' -PassThru).Id" | tr -d '\r')
  for _ in $(seq 1 240); do sleep 5; grep -q 'DONE\|STOPPED' Upload/log.txt 2>/dev/null && break; done
  cat Upload/log.txt 2>/dev/null; grep -q DONE Upload/log.txt 2>/dev/null || { rm -f Upload/request.json; die "the upload did not finish; Unity is left open"; }
  powershell.exe -NoProfile -Command "\$p = Get-Process -Id $id -ErrorAction SilentlyContinue; if (\$p) { [void]\$p.CloseMainWindow() }"
}
case "${1:-all}" in
  all) setup; build; play owner desktop; play owner vr; quest; echo "ALL PASS";;
  setup) setup;; build) build;; quest) quest;; upload) upload;;
  test) shift; if [ $# -eq 0 ]; then play owner desktop; play owner vr; else play "$@"; fi;;
  open) closed; powershell.exe -NoProfile -Command "Start-Process '$(cygpath -w "$UNITY")' -ArgumentList '-projectPath','\"$(cygpath -w "$PWD")\"','-buildTarget','$PC'";;
  *) sed -n '2,10p' ../world.sh; exit 2;;
esac
