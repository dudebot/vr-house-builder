#!/usr/bin/env bash
# Regenerates web/kernel.js from the C# kernel.
set -euo pipefail
here=$(cd "$(dirname "$0")" && pwd); export PATH="$HOME/.dotnet:$PATH" DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
dotnet run --project "$here/../tools/kernel2js" -c Release -- "$here/kernel.js" "$here"/../unity/Assets/HouseBuilder/Core/HB*.cs
node --check "$here/kernel.js" && echo "web/kernel.js written"
