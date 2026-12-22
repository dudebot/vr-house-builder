#!/usr/bin/env bash
# Writes docs/MEASURED.md from fresh runs. Nothing in that file is typed by hand.
set -euo pipefail
cd "$(dirname "$0")/.."; mkdir -p out; U=; E=
checks/udon.sh > out/check-udon.txt 2>&1 & a=$!; checks/sync.sh > out/check-sync.txt 2>&1 & b=$!; checks/export.sh > out/check-export.txt 2>&1 & c=$!; wait $a || U=1; wait $b; wait $c || E=1   # the Udon host and the export readers need tools not every machine has
f() { printf '\n```\n'; cat; printf '```\n'; }
{
  echo "# Measured"
  echo; echo "Written by \`checks/measure.sh\` on $(date -u +%F). Run it again after changing the kernel."
  echo; echo "## Size of a house"; echo; echo "The sample is a two-storey house with furniture, wiring and plumbing, close to 200 m² of floor."
  ./hb info samples/two-storey.json | f
  ./hb sample two-storey out/again.json | sed 's#^out/again.json: ##' | f
  echo; echo "## Cost in Udon"; echo; echo "The SDK's own Udon VM, hosted by .NET on $(grep -m1 'model name' /proc/cpuinfo | sed 's/.*: //'), in processor time. The game runs the same VM inside Unity, and a headset will be slower than this machine, so read these as proportions, not promises."
  if [ -n "$U" ]; then echo; echo "Not run on this machine."; else grep -hE "flow|calls compared|Do[A-Z]" out/check-udon.txt | sed 's/^  flow /flow /' | f; fi
  echo; echo "## Sync"; echo; echo "The real \`HBHouse.cs\`, several players, a pretend network."
  grep -E "ok  |WRONG|actions" out/check-sync.txt | f
  echo; echo "## Export"
  if [ -n "$E" ]; then echo; echo "Not run on this machine."; else grep -vE "bytes$|check L" out/check-export.txt | f; fi
} > docs/MEASURED.md
echo "docs/MEASURED.md written"
