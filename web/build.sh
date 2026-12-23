#!/usr/bin/env bash
# Regenerates web/kernel.js from the C# kernel and packs everything into the single file web/preview.html.
set -euo pipefail
here=$(cd "$(dirname "$0")" && pwd); export PATH="$HOME/.dotnet:$PATH" DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
dotnet run --project "$here/../tools/kernel2js" -c Release -- "$here/kernel.js" "$here"/../unity/Assets/HouseBuilder/Core/HB*.cs
node --check "$here/kernel.js" && echo "web/kernel.js written"
# a comment put in the middle of a long line silently takes the rest of the line with it: a comment never ends in code
if grep -nE "(^|[^:'\"\`])//[^'\"\`]*[;{}]\s*$" "$here"/src/*.js "$here"/test/*.mjs; then echo 'ERROR: code after a // comment (see above)'; exit 1; fi
cd "$here"; [ -d node_modules ] || npm ci --silent
node --input-type=module -e '
import { readFileSync, writeFileSync } from "node:fs"; const { readLayout } = await import("./layout.js"), { HBPack } = await import("./kernel.js"); let s = "";
for (const [k, f] of [["example", "two-storey"], ["hexagon", "hexagon"]]) { const { table, name } = readLayout(readFileSync(`../samples/${f}.json`, "utf8")), b = HBPack.Pack(table); s += `export const ${k} = ${JSON.stringify({ name, code: HBPack.ToText(b, 0, b.length) })};\n`; }
writeFileSync("node_modules/.samples.js", s);'
npx esbuild src/app.js --bundle --format=esm --minify --legal-comments=inline --loader:.json=text --outfile=node_modules/.bundle.js --log-level=warning
node -e '
const fs = require("fs"), js = fs.readFileSync("node_modules/.bundle.js", "utf8").replaceAll("</script", "<\\/script");
fs.writeFileSync("preview.html", fs.readFileSync("src/page.html", "utf8").replace("/*BUNDLE*/", () => js)); console.log("web/preview.html", js.length, "characters of script");' --input-type=commonjs
