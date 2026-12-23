#!/bin/bash
# People walking the test town, judged: bash Tools/PeopleNav/run.sh <scratch folder> [minutes] [people] [seed offset] [traffic]
set -e
HERE="$(cd "$(dirname "$0")" && pwd)"; UP="$(cd "$HERE/../.." && pwd)"; ROOT="${ROOT:-${UP%/Drafts/*}}"; OUT="${1:?scratch folder}"
NAV="${NAV:-$UP/Assets/HardGraft/Scripts/Game/People/Nav}"      # beside this script: the draft's own, or the landed one
# Someone timing frames in Unity (Tools/book.mjs): this would slow the PC under them.
measuring() { (cd "$ROOT" && node Tools/book.mjs who) | grep -q "^booked.*measuring"; }
if measuring; then echo "someone is measuring: run this later"; exit 4; fi
U="/c/Program Files/Unity/Hub/Editor/6000.7.1f1/Editor/Data"; SDK="$U/DotNetSdk/dotnet.exe"
CORE="$(cygpath -m "$(find "$U/Managed/UnityEngine" "$U/Resources/Scripting/Managed/UnityEngine" -name UnityEngine.CoreModule.dll 2>/dev/null | head -1)")"
export DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
B="$OUT/navbuild"; mkdir -p "$B"; rm -f "$B"/*.cs
G="$ROOT/Assets/HardGraft/Scripts/Game"
cp "$NAV"/*.cs "$HERE/Soak.cs" "$G/World/WorldContracts.cs" "$G/Traffic/TestTown.cs" "$G/Traffic/TrafficNet.cs" "$G/Traffic/TrafficSim.cs" "$G/World/MoverField.cs" "$B/"
# The vehicle library without Unity: the same class, its sizes read out of the asset.
sed -e 's/ : ScriptableObject//' -e 's/Load() => .*/Load() => Headless.Library();/' -e '/static VehicleLibrary cached;/d' "$G/Traffic/VehicleLibrary.cs" > "$B/VehicleLibrary.cs"
{ echo 'namespace HardGraft.Game.Traffic { static class Headless { public static VehicleLibrary Library() { var l = new VehicleLibrary(); VehicleModel m = null;'
  tr -d '\r' < "$ROOT/Assets/HardGraft/Traffic/Resources/VehicleLibrary.asset" | sed -nE \
    -e 's/^  - id: (.*)$/l.models.Add(m = new VehicleModel { id = "\1" });/p' -e 's/^    name: (.*)$/m.name = "\1";/p' -e 's/^    kind: (.*)$/m.kind = (VehicleKind)\1;/p' \
    -e 's/^    size: \{x: (.*), y: (.*), z: (.*)\}$/m.size = new UnityEngine.Vector3(\1f, \2f, \3f);/p' -e 's/^    (frontAxle|rearAxle|wheelRadius|track|parked|driving): (.*)$/m.\1 = \2f;/p'
  echo 'return l; } } }'; } > "$B/Headless.cs"
cat > "$B/Stubs.cs" <<Q
namespace UnityEngine { enum RuntimeInitializeLoadType { SubsystemRegistration, BeforeSceneLoad } sealed class RuntimeInitializeOnLoadMethodAttribute : System.Attribute { public RuntimeInitializeOnLoadMethodAttribute(RuntimeInitializeLoadType t) { } } }
Q
cat > "$B/nav.csproj" <<P
<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><OutputType>Exe</OutputType><TargetFramework>net10.0</TargetFramework><LangVersion>9</LangVersion><AssemblyName>nav</AssemblyName><InvariantGlobalization>true</InvariantGlobalization><DefineConstants>UNITY_EDITOR;HEADLESS</DefineConstants></PropertyGroup>
<ItemGroup><Reference Include="UnityEngine.CoreModule"><HintPath>$CORE</HintPath></Reference></ItemGroup></Project>
P
rm -f "$B/bin/Release/net10.0/nav.dll"      # a failed build must not run the last one
"$SDK" build "$(cygpath -m "$B/nav.csproj")" -c Release -v q --nologo 2>&1 | grep -E "error|rror\(s\)" | sort -u | head -20 || true
[ -f "$B/bin/Release/net10.0/nav.dll" ] || { echo "did not build"; exit 1; }
"$SDK" "$(cygpath -m "$B/bin/Release/net10.0/nav.dll")" "$(cygpath -m "$OUT")" "${@:2}" & RUN=$!
while kill -0 $RUN 2>/dev/null; do
  sleep 3
  if measuring; then kill $RUN 2>/dev/null || true; echo "STOPPED: someone began measuring. Not a result"; exit 4; fi
done
wait $RUN
