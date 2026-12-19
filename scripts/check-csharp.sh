#!/bin/bash
set -eu
cd "$(dirname "$0")/.."
version=$(awk '/^m_EditorVersion:/ {print $2}' Unity/ProjectSettings/ProjectVersion.txt)
app="Unity/Hub/Editor/$version/Unity.app"
root="$HOME/Applications/$app"
if [[ ! -d "$root" ]]; then root="/Applications/$app"; fi
editor="${UNITY_EDITOR:-$root/Contents/MacOS/Unity}"
sdk="$(dirname "$editor")/../Resources/Scripting"
mono="$sdk/MonoBleedingEdge/bin/mono"
out=$(mktemp -d)
trap 'rm -rf "$out"' EXIT
echo 'class Runner { public static void Main(){ LostDrive.SimulationTests.Run(); System.Console.WriteLine("Simulation checks passed"); } }' > "$out/main.cs"
refs=()
for file in "$sdk"/Managed/UnityEngine/*.dll "$sdk/MonoBleedingEdge/lib/mono/4.5/Facades/netstandard.dll"; do
 refs+=("-r:$file")
done
# Match Unity's runtime/editor assembly boundary when compiling simulation tests.
compile_lost_drive() {
  "$sdk/NetCoreRuntime/dotnet" "$sdk/DotNetSdkRoslyn/csc.dll" -nologo -langversion:9 -noconfig -nostdlib+ \
  -r:"$sdk/MonoBleedingEdge/lib/mono/4.5/mscorlib.dll" -r:"$sdk/MonoBleedingEdge/lib/mono/4.5/System.dll" \
  -r:"$sdk/MonoBleedingEdge/lib/mono/4.5/System.Core.dll" -r:"$sdk/MonoBleedingEdge/lib/mono/4.5/System.Xml.dll" \
  "${refs[@]}" "$@"
}
if [[ "${1:-}" == --benchmark ]]; then
  compile_lost_drive -optimize+ -out:"$out/check.exe" Unity/Assets/Scripts/*.cs scripts/benchmark.cs
else
  compile_lost_drive -target:library -out:"$out/LostDrive.dll" Unity/Assets/Scripts/*.cs
  compile_lost_drive -r:"$out/LostDrive.dll" -out:"$out/check.exe" Unity/Assets/Editor/*.cs "$out/main.cs"
fi
MONO_PATH="$sdk/Managed/UnityEngine:$sdk/Managed" "$mono" "$out/check.exe"
