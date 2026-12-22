#!/usr/bin/env bash
# Exports every sample and reads the files back with independent tools.
set -euo pipefail
cd "$(dirname "$0")/.."; S=.cache/btlx; mkdir -p "$S" out
[ -d .cache/py ] || { python3 -m venv .cache/py; .cache/py/bin/pip -q install lxml ezdxf; }
if [ ! -f "$S/BTLx_2_3_1.local.xsd" ]; then
  curl -fsSL https://design2machine.com/btlx/BTLx_2_3_1.xsd -o "$S/BTLx_2_3_1.xsd"
  # The schema includes the whole X3D schema for optional 3D shapes, which these files do not use.
  sed -e 's#<xs:include schemaLocation="https://www.web3d.org[^>]*/>#<xs:complexType name="X3DShapeNode"/>#' "$S/BTLx_2_3_1.xsd" > "$S/BTLx_2_3_1.local.xsd"
fi
./hb sample joints out/joints.json > /dev/null; pids=()
for l in samples/*.json out/joints.json; do n=$(basename "$l" .json); ( ./hb export "$l" "out/$n" > "out/$n.log"; .cache/py/bin/python -I checks/export.py "out/$n" "$l" "$S" >> "out/$n.log" 2>&1 ) & pids+=($!); done
rc=0; for p in "${pids[@]}"; do wait "$p" || rc=1; done
for l in samples/*.json out/joints.json; do n=$(basename "$l" .json); echo "== $n"; cat "out/$n.log"; done
./hb leaks 60 || rc=1
exit $rc