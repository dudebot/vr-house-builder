#!/usr/bin/env bash
# The C# kernel and its JavaScript translation must give the same bytes for every sample.
set -euo pipefail
cd "$(dirname "$0")/.."; mkdir -p out; rc=0
# a few random houses as well, for the wiring and pipes
for k in 4 7 12 19 32; do ./hb services house $k "out/house-$k.json"; done
for l in samples/*.json out/house-{4,7,12,19,32}.json; do n=$(basename "$l" .json)
  ./hb digest "$l" > "out/$n.cs.txt"; node checks/digest.mjs "$l" > "out/$n.js.txt"
  if diff --strip-trailing-cr "out/$n.cs.txt" "out/$n.js.txt" > "out/$n.diff"; then echo "$n: $(wc -l < "out/$n.cs.txt") results identical in C# and JavaScript"; else echo "$n: DIFFERENT"; head -20 "out/$n.diff"; rc=1; fi
done; exit $rc
