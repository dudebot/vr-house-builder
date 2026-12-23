#!/usr/bin/env bash
# usage: bash new-world.sh NAME [PARENT-FOLDER]     (Git Bash)   makes a VRChat world project that builds and plays without clicking
set -euo pipefail
K="$(cd "$(dirname "$0")" && pwd)"; NAME="$1"; PARENT="$(cd "${2:-$K/../..}" && pwd)"; P="$PARENT/$NAME"
[ -e "$P" ] && { echo "$P already exists"; exit 1; }
export PATH="$HOME/.dotnet/tools:$PATH"
# a full path, or the Creator Companion loses the project from its list
vpm new "$NAME" "$LOCALAPPDATA/VRChatCreatorCompanion/VRCTemplates/World 2022" -p "$(cygpath -w "$PARENT")"
mkdir -p "$P/Assets/Editor" "$P/Assets/World/Scripts"
cp "$K"/Editor/*.cs "$P/Assets/Editor/"; cp "$K"/Scripts/*.cs "$P/Assets/World/Scripts/"; cp "$K/check.sh" "$P/"
cp "$K/AGENTS.md" "$P/AGENTS.md"; printf '@AGENTS.md\n' > "$P/CLAUDE.md"
grep -q '^/Upload/' "$P/.gitignore" || printf '\n/Upload/\n*.csproj\n*.sln\n.vsconfig\n' >> "$P/.gitignore"
cd "$P" && bash check.sh
