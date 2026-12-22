#!/usr/bin/env bash
# Every check, side by side. Logs land in out/check-*.txt. Exit code 1 if any of them fails.
#   parity   C# and JavaScript kernels give identical results
#   udon     the kernel on the SDK's Udon VM gives the same results as plain C#
#   unity    the in-world scripts compile with the real UdonSharp compiler
#   sync     the real HBHouse.cs for several players on an unreliable network
#   export   plan, panels, BTLx and cut lists read back by independent tools
#   preview  the browser page driven with mouse and keyboard, screenshots to docs/screenshots
cd "$(dirname "$0")/.."; mkdir -p out
[ -d .cache/udon/unity ] || tools/udoncheck/setup.sh || exit 1
./hb sample two-storey samples/two-storey.json > /dev/null && ./hb sample hexagon samples/hexagon.json > /dev/null || exit 1
web/build.sh > out/check-build.txt 2>&1 || { cat out/check-build.txt; exit 1; }
"$HOME/.dotnet/dotnet" build tools/udoncheck/host -v q -clp:ErrorsOnly > out/build-host.txt || { cat out/build-host.txt; exit 1; }
names=(parity udon unity sync export preview); pids=()
renice -n 10 $$ > /dev/null 2>&1 # leave room for whatever else runs here
one() { if [ "$1" = preview ]; then node checks/preview.mjs; else "checks/$1.sh"; fi; local rc=$?; echo "took ${SECONDS}s"; return $rc; }
SECONDS=0; for n in "${names[@]}"; do one "$n" > "out/check-$n.txt" 2>&1 & pids+=($!); done
rc=0; for i in "${!names[@]}"; do if wait "${pids[$i]}"; then echo "ok    ${names[$i]}, $(tail -1 "out/check-${names[$i]}.txt")"; else echo "WRONG ${names[$i]}: see out/check-${names[$i]}.txt"; rc=1; fi; done; exit $rc
