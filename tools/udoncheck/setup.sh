#!/usr/bin/env bash
# Downloads the VRChat Worlds SDK and Unity reference assemblies into .cache/udon (never committed)
# and prepares them so the real UdonSharp compiler and Udon VM can be hosted by plain .NET.
set -euo pipefail
here=$(cd "$(dirname "$0")" && pwd); C="$here/../../.cache/udon"; SDK=3.10.7
export PATH="$HOME/.dotnet:$PATH" DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
rm -rf "$C"; mkdir -p "$C/dl" "$C/unityeditor" "$C/unity-ref" "$C/pkg/textmeshpro" "$C/pkg/mathematics" "$C/patched"
get() { curl -fsSL --retry 3 "$1" -o "$C/dl/$2"; }
get https://github.com/vrchat/packages/releases/download/$SDK/com.vrchat.base-$SDK.zip base.zip &
get https://github.com/vrchat/packages/releases/download/$SDK/com.vrchat.worlds-$SDK.zip worlds.zip &
get https://nuget.bepinex.dev/v3/package/unityengine.modules/2022.3.22/unityengine.modules.2022.3.22.nupkg ue.zip &
get https://api.nuget.org/v3-flatcontainer/unity3d.sdk/2021.1.14.1/unity3d.sdk.2021.1.14.1.nupkg editor.zip &
get https://api.nuget.org/v3-flatcontainer/unity3d.unityengine.ui/2020.3.21/unity3d.unityengine.ui.2020.3.21.nupkg ui.zip &
get https://download.packages.unity.com/com.unity.textmeshpro/-/com.unity.textmeshpro-3.0.6.tgz tmp.tgz &
get https://download.packages.unity.com/com.unity.mathematics/-/com.unity.mathematics-1.2.6.tgz math.tgz &
for j in $(jobs -p); do wait "$j"; done
unzip -q "$C/dl/base.zip" -d "$C/base"; unzip -q "$C/dl/worlds.zip" -d "$C/worlds"
unzip -q -j "$C/dl/ue.zip" 'lib/net45/*.dll' -d "$C/unity-ref"
unzip -q -j "$C/dl/ui.zip" 'lib/UnityEngine.UI.dll' -d "$C/unity-ref"
unzip -q -j "$C/dl/editor.zip" 'lib/UnityEditor.dll' -d "$C/unityeditor"; unzip -q -j "$C/dl/editor.zip" 'lib/UnityEngine.dll' -d "$C/unityfull"
tar xzf "$C/dl/tmp.tgz" -C "$C/pkg/textmeshpro" --strip-components=1 2>/dev/null
tar xzf "$C/dl/math.tgz" -C "$C/pkg/mathematics" --strip-components=1 2>/dev/null
rm -rf "$C/dl"
# Mono-only private field lookup; harmless to skip on .NET. 
sed 's/info\.GetValue(AppDomain/info?.GetValue(AppDomain/' "$C/worlds/Integrations/UdonSharp/Editor/UdonSharpUtils.cs" > "$C/patched/UdonSharpUtils.cs"
# The editor finds its message texts through the asset database; point at the file instead.
sed 's#string localeDir = UdonSharpLocator.LocalizationPath;#string localeDir = System.IO.Path.Combine(System.AppContext.BaseDirectory, "../../../../../../.cache/udon/worlds/Integrations/UdonSharp/Editor/Resources/Localization");#; s#fileContents = LoadLocale(#fileContents = File.ReadAllText(#' "$C/worlds/Integrations/UdonSharp/Runtime/Localization/LocaleManager.cs" > "$C/patched/LocaleManager.cs"
dotnet build "$here/patch" -v q -clp:ErrorsOnly
P="$here/patch/bin/Debug/net8.0/patch.dll"
dotnet "$P" "$C/unity-ref" "$C/unity" "$C/unityfull/UnityEngine.dll"
dotnet "$P" stub "$C/unity" "$C/worlds/Runtime/Udon/External,$C/worlds/Editor/Udon/External,$C/worlds/Runtime/VRCSDK/Plugins,$C/base/Runtime/VRCSDK/Plugins" \
  Cinemachine DOTween.Modules UniTask Unity.AI.Navigation Unity.Burst Unity.Collections Unity.Postprocessing.Runtime Microsoft.Win32.Registry
dotnet build "$here/host" -v q -clp:ErrorsOnly
echo "ready: SDK $SDK"
