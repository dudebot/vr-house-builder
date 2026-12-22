#!/usr/bin/env bash
# Builds the command line tool when needed and runs it.
here=$(cd "$(dirname "$0")" && pwd); export PATH="$HOME/.dotnet:$PATH" DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
dll="$here/src/hb/bin/Release/net8.0/hb.dll"
if [ ! -f "$dll" ] || [ -n "$(find "$here/src/hb" "$here/unity/Assets/HouseBuilder/Core" \( -name '*.cs' -o -name '*.csproj' \) -not -path '*/obj/*' -newer "$dll" -print -quit)" ]; then
  dotnet build "$here/src/hb" -c Release -v q -clp:ErrorsOnly >&2 || exit 1
fi
exec dotnet "$dll" "$@"
