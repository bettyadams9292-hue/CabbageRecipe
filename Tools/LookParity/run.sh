#!/bin/bash
# Look parity: people from the web game's code against Assets/HardGraft/Scripts/Game/Look, vertex by vertex, outside Unity.
#   bash Tools/LookParity/run.sh <scratch folder> [trace]      ("trace" re-runs the TypeScript side first)
set -e
HERE="$(cd "$(dirname "$0")" && pwd)"; ROOT="$(cd "$HERE/../.." && pwd)"; OUT="${1:?scratch folder}"
WEB="${WEB:-/c/Users/Derek/Desktop/HardGraft/street-fight-uk}"; LOOK="${LOOK:-$ROOT/Assets/HardGraft/Resources/Look}"
SDK="${SDK:-/c/Program Files/Unity/Hub/Editor/6000.7.1f1/Editor/Data/DotNetSdk/dotnet.exe}"
NEWT="$(cygpath -m "$(ls "$ROOT"/Library/PackageCache/com.unity.nuget.newtonsoft-json@*/Runtime/Newtonsoft.Json.dll | head -1)")"
export DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
B="$OUT/build_look"; mkdir -p "$B"
if [ "$2" = trace ]; then (cd "$WEB" && npx tsx "$(cygpath -m "$HERE")/trace.mts" . "$(cygpath -m "$OUT")"); fi
S="$ROOT/Assets/HardGraft/Scripts"
cp "$S"/Game/Look/{Appearance,FromAppearance,Garments,HumanCompute,HumanPacks,LookData,Looks}.cs "$HERE/Check.cs" "$B"/
# Only the dice are needed from the sim.
{ echo "namespace HardGraft.Sim {"; sed -n '/public sealed class Rng/,/^    }/p' "$S/Sim/Core.cs"; echo "}"; } > "$B/Rng.cs"
sed "s|@NEWTONSOFT@|$NEWT|" "$HERE/look.csproj.in" > "$B/look.csproj"
"$SDK" build "$(cygpath -m "$B/look.csproj")" -c Release -v q --nologo 2>&1 | grep -E "error" | sort -u | head -20 || true
"$SDK" "$(cygpath -m "$B/bin/Release/net10.0/look.dll")" "$(cygpath -m "$LOOK")" "$(cygpath -m "$OUT")"
