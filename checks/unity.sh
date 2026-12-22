#!/usr/bin/env bash
# Compiles the in-world scripts with the real UdonSharp compiler and type-checks the scene builder.
# Needs tools/udoncheck/setup.sh to have run once. This is not Unity: see unity/SETUP.md.
set -uo pipefail
cd "$(dirname "$0")/.."; export PATH="$HOME/.dotnet:$PATH" DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1; mkdir -p out
[ -d .cache/udon/unity ] || tools/udoncheck/setup.sh
rc=0
( dotnet build tools/udoncheck/editorcheck 2>&1 | grep "error" | grep "HouseBuilder/" | sort -u | sed 's/ \[.*//' > out/editor-errors.txt ) & ed=$!
dotnet build tools/udoncheck/host -v q -clp:ErrorsOnly | grep -E "error"
dotnet tools/udoncheck/host/bin/Debug/net8.0/UdonSharp.Editor.dll unity/Assets/HouseBuilder/Core/*.cs unity/Assets/HouseBuilder/Scripts/*.cs || rc=1
wait $ed; if [ -s out/editor-errors.txt ]; then cat out/editor-errors.txt; rc=1; else echo "HouseBuilderScene.cs: no type errors"; fi
exit $rc
