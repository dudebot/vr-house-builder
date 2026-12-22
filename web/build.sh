#!/usr/bin/env bash
# Regenerates web/kernel.js from the C# kernel and packs everything into the single file web/preview.html.
set -euo pipefail
here=$(cd "$(dirname "$0")" && pwd); export PATH="$HOME/.dotnet:$PATH" DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
dotnet run --project "$here/../tools/kernel2js" -c Release -- "$here/kernel.js" "$here"/../unity/Assets/HouseBuilder/Core/HB*.cs
node --check "$here/kernel.js" && echo "web/kernel.js written"
cd "$here"; [ -d node_modules ] || npm ci --silent
npx esbuild src/app.js --bundle --format=esm --minify --legal-comments=inline --loader:.json=text --outfile=node_modules/.bundle.js --log-level=warning
node -e '
const fs = require("fs"), js = fs.readFileSync("node_modules/.bundle.js", "utf8").replaceAll("</script", "<\\/script");
fs.writeFileSync("preview.html", fs.readFileSync("src/page.html", "utf8").replace("/*BUNDLE*/", () => js)); console.log("web/preview.html", js.length, "characters of script");' --input-type=commonjs
