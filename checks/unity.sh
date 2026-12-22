#!/usr/bin/env bash
# Compiles the in-world scripts with the real UdonSharp compiler and type-checks the scene builder.
# Needs tools/udoncheck/setup.sh to have run once. This is not Unity: see unity/SETUP.md.
set -uo pipefail
cd "$(dirname "$0")/.."; export PATH="$HOME/.dotnet:$PATH" DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1; mkdir -p out
[ -d .cache/udon/unity ] || tools/udoncheck/setup.sh
rc=0
# This build always fails: a few SDK files want a newer UnityEditor than is public. Those known files are
# listed here; an error anywhere else, or none at all, means the check did not do its job.
known='UdonEditorManager.cs|UdonSharpBehaviourFormatterEmitter.cs|UdonSharpEditorManager.cs'
dotnet build tools/udoncheck/editorcheck > out/build-editor.txt 2>&1 & ed=$!
dotnet build tools/udoncheck/host -v q -clp:ErrorsOnly > out/build-unity.txt || { cat out/build-unity.txt; exit 1; }
dotnet tools/udoncheck/host/bin/Debug/net8.0/UdonSharp.Editor.dll unity/Assets/HouseBuilder/Core/*.cs unity/Assets/HouseBuilder/Scripts/*.cs || rc=1
wait $ed; grep 'error ' out/build-editor.txt | grep -vE "$known" | sort -u | sed 's/ \[.*//' > out/editor-errors.txt || true
if [ -s out/editor-errors.txt ] || ! grep -qE "($known).*error CS" out/build-editor.txt; then cat out/editor-errors.txt; echo "scene builder: check failed"; rc=1; else echo "HouseBuilderScene.cs: no type errors"; fi
exit $rc
