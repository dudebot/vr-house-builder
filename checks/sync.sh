#!/usr/bin/env bash
# Runs the real HBHouse.cs for several players on a pretend, unreliable VRChat network.
set -euo pipefail
cd "$(dirname "$0")/.."; export PATH="$HOME/.dotnet:$PATH" DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1; mkdir -p out; rc=0
dotnet build tools/netsim -c Release -v q -clp:ErrorsOnly > out/build-sync.txt || { cat out/build-sync.txt; exit 1; }
dotnet tools/netsim/bin/Release/net8.0/netsim.dll unity/Assets/HouseBuilder/Data/two-storey.txt "${1:-60}" || rc=1
# the way out of the world: log lines back to JSON
./hb unpack out/output_log_sim.txt out/from-log.json; ./hb unpack out/sim.bin out/from-bin.json
if diff <(grep -v '"name"' out/from-log.json) <(grep -v '"name"' out/from-bin.json); then echo "ok    the house read back from the log is the house in the world"; else rc=1; fi
exit $rc
