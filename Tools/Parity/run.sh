#!/bin/bash
# Combat parity: the web game's sim against Assets/HardGraft/Scripts/Sim. Uses the .NET SDK inside the Unity editor.
#   bash Tools/Parity/run.sh <scratch folder> [trace]      ("trace" re-runs the TypeScript side first)
# Start from an empty scratch folder if a Sim file has been removed or renamed.
set -e
HERE="$(cd "$(dirname "$0")" && pwd)"; ROOT="$(cd "$HERE/../.." && pwd)"; OUT="${1:?scratch folder}"
WEB="${WEB:-/c/Users/Derek/Desktop/HardGraft/street-fight-uk}"
SDK="${SDK:-/c/Program Files/Unity/Hub/Editor/6000.7.1f1/Editor/Data/DotNetSdk/dotnet.exe}"
NEWT="$(cygpath -m "$(ls "$ROOT"/Library/PackageCache/com.unity.nuget.newtonsoft-json@*/Runtime/Newtonsoft.Json.dll | head -1)")"
export DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
if [ "$2" = trace ]; then (cd "$WEB" && npx tsx "$(cygpath -m "$HERE")/trace.mts" . "$(cygpath -m "$OUT")"); fi
for kind in double float; do
  B="$OUT/build_$kind"; mkdir -p "$B"
  cp "$ROOT"/Assets/HardGraft/Scripts/Sim/*.cs "$HERE"/Parity.cs "$B"/
  # 3D only: past this distance you roam freely instead of circling your man. The web game faces him however far off he is.
  sed -i 's/SQUARE_UP_RANGE = 6f/SQUARE_UP_RANGE = 1000f/' "$B/Fighter.cs"
  if [ $kind = double ]; then sed -i -E 's/\bfloat\b/double/g; s/([^A-Za-z0-9_])([0-9]+(\.[0-9]+)?(e-?[0-9]+)?)f\b/\1\2d/g' "$B"/*.cs; fi
  sed "s|@NEWTONSOFT@|$NEWT|" "$HERE/parity.csproj.in" > "$B/parity.csproj"
  "$SDK" build "$(cygpath -m "$B/parity.csproj")" -c Release -v q --nologo 2>&1 | grep -E "error|rror\(s\)" | sort -u | head -20 || true
done
D="$(cygpath -m "$ROOT/Assets/HardGraft/Resources/Data")"; T="$(cygpath -m "$OUT/traces.jsonl")"
echo "== doubles (the logic, exactly)"; "$SDK" "$(cygpath -m "$OUT/build_double/bin/Release/net10.0/parity.dll")" "$D" "$T" 1e-7 ${SHOW:-8} || true
echo "== floats (as shipped)"; "$SDK" "$(cygpath -m "$OUT/build_float/bin/Release/net10.0/parity.dll")" "$D" "$T" ${EPS:-0.02} ${SHOW:-8} || true
