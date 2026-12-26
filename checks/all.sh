#!/usr/bin/env bash
# Every check, side by side. Logs land in out/check-*.txt. Exit code 1 if any of them fails.
# What this machine lacks the parts for is named as skipped, never as ok. Nothing is downloaded by itself:
# tools/udoncheck/setup.sh (udon, unity) and a first checks/export.sh (export) fetch what they need.
# On a PC with Unity, HBTestGuard.Check compiles the scripts with the same UdonSharp, and HBTest.Run plays them.
#   parity   C# and JavaScript kernels give identical results
#   udon     the kernel on the SDK's Udon VM gives the same results as plain C#
#   unity    the in-world scripts compile with the real UdonSharp compiler
#   sync     the real HBHouse.cs for several players on an unreliable network
#   code     the house code: random houses written and read back, damaged codes refused
#   export   plan, panels, BTLx and cut lists read back by independent tools
#   web      the browser version driven with mouse and keyboard, both walkthrough lists (about 5 minutes)
#   looks    every look and size of every piece is drawn, in place and unlike the others
#   draft    air and warmth on cases whose answer is known, and on random houses
#   feng     the feng shui rules on small houses made for them
cd "$(dirname "$0")/.."; mkdir -p out
./hb sample two-storey samples/two-storey.json > /dev/null && ./hb sample hexagon samples/hexagon.json > /dev/null || exit 1
web/build.sh > out/check-build.txt 2>&1 || { cat out/check-build.txt; exit 1; }
export PATH="$HOME/.dotnet:$PATH"; names=(parity sync code looks draft); pids=()
skip() { echo "skip  $1: $2"; }
if [ -d .cache/udon/unity ]; then dotnet build tools/udoncheck/host -v q -clp:ErrorsOnly > out/build-host.txt || { cat out/build-host.txt; exit 1; }; names+=(udon unity); else skip "udon, unity" "tools/udoncheck/setup.sh has not run here"; fi
if [ -x .cache/py/bin/python ]; then names+=(export); else skip export "no .cache/py; run checks/export.sh once"; fi
if [ -f web/test/all.sh ]; then names+=(web); else skip web "web/test/all.sh is not in this tree"; fi
if grep -q fengtest src/hb/Program.cs; then names+=(feng); else skip feng "hb has no fengtest in this tree"; fi
renice -n 10 $$ > /dev/null 2>&1 # leave room for whatever else runs here
one() { case "$1" in code) ./hb codetest 2000;; looks) ./hb looks all;; draft) ./hb drafttest;; web) bash web/test/all.sh;; feng) ./hb fengtest out/feng;; *) "checks/$1.sh";; esac; local rc=$?; echo "took ${SECONDS}s"; return $rc; }
SECONDS=0; for n in "${names[@]}"; do one "$n" > "out/check-$n.txt" 2>&1 & pids+=($!); done
rc=0; for i in "${!names[@]}"; do if wait "${pids[$i]}"; then echo "ok    ${names[$i]}, $(tail -1 "out/check-${names[$i]}.txt")"; else echo "WRONG ${names[$i]}: see out/check-${names[$i]}.txt"; rc=1; fi; done; exit $rc
