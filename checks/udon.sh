#!/usr/bin/env bash
# Compiles the kernel with the real UdonSharp compiler, runs it on the real Udon VM and compares every
# result with plain C#. Needs tools/udoncheck/setup.sh to have run once.
set -euo pipefail
cd "$(dirname "$0")/.."; export PATH="$HOME/.dotnet:$PATH" DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1; mkdir -p out
dotnet build tools/udoncheck/host -v q -clp:ErrorsOnly > out/build-udon.txt || { cat out/build-udon.txt; exit 1; }
pids=(); for l in two-storey hexagon; do
  ./hb pack samples/$l.json out/$l.bin
  dotnet tools/udoncheck/host/bin/Debug/net8.0/UdonSharp.Editor.dll --compare unity/Assets/HouseBuilder/Core/*.cs tools/udoncheck/bench/KernelProbe.cs out/$l.bin > out/udon-$l.txt 2>&1 & pids+=($!)
done
rc=0; for p in "${pids[@]}"; do wait "$p" || rc=1; done
cat out/udon-two-storey.txt out/udon-hexagon.txt | cut -c1-240; exit $rc
