#!/usr/bin/env bash
# Everything the browser preview is tested with, four browsers at a time. Build it first: web/build.sh. Takes about two minutes.
# Each part has its own browser and its own folder in out/, so nothing is shared but the page. `all.sh menu walk` runs only those.
cd "$(dirname "$0")" || exit 1; out=$(cd ../..; pwd)/out/test; rm -rf "$out"; mkdir -p "$out"; page=../preview.html; before=$(md5sum < $page)
run() { local n="$*"; n=${n// /-}; node "${1}.mjs" "${@:2}" > "$out/$n.txt" 2>&1 && touch "$out/$n.ok"; }
export -f run; export out
if [ $# = 0 ]; then set -- every "change 3d" "change top" "change walk" "change rest" feel menu more walk walkthrough "walkthrough sets" flow draft plan editor; fi
printf '%s\n' "$@" | xargs -P 4 -I{} bash -c 'run {}'
rc=0; for p in "$@"; do f="$out/${p// /-}"; echo "== $p: $(tail -1 "$f.txt")"; [ -f "$f.ok" ] || { rc=1; grep -E "WRONG|NOTHING|Error|PAGE" "$f.txt" | head -20; }; done
[ "$before" = "$(md5sum < $page)" ] || { echo "WRONG the page was rebuilt while the tests ran: run them again"; rc=1; }
exit $rc
