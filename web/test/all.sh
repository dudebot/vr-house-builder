#!/usr/bin/env bash
# Everything the browser preview is tested with. Build it first: web/build.sh. Takes about five minutes; pictures go to out/.
cd "$(dirname "$0")" || exit 1; rc=0
run() { echo "== $*"; node "$@" > ../../out/test.txt 2>&1 || { rc=1; grep -E "WRONG|NOTHING|Error|PAGE" ../../out/test.txt | head -20; }; tail -1 ../../out/test.txt; }
mkdir -p ../../out; run every.mjs; run feel.mjs; run more.mjs; run walk.mjs; run walkthrough.mjs; run walkthrough.mjs sets
exit $rc
