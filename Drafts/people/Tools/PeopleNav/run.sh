#!/bin/bash
# People walking the test town, judged: bash Tools/PeopleNav/run.sh <scratch folder> [minutes] [people]
set -e
HERE="$(cd "$(dirname "$0")" && pwd)"; ROOT="${ROOT:-$(cd "$HERE/../.." && pwd)}"; OUT="${1:?scratch folder}"
NAV="${NAV:-$ROOT/Assets/HardGraft/Scripts/Game/People/Nav}"
U="/c/Program Files/Unity/Hub/Editor/6000.7.1f1/Editor/Data"; SDK="$U/DotNetSdk/dotnet.exe"
CORE="$(cygpath -m "$(find "$U/Managed/UnityEngine" "$U/Resources/Scripting/Managed/UnityEngine" -name UnityEngine.CoreModule.dll 2>/dev/null | head -1)")"
export DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
B="$OUT/navbuild"; mkdir -p "$B"; rm -f "$B"/*.cs
G="$ROOT/Assets/HardGraft/Scripts/Game"
cp "$NAV"/*.cs "$HERE/Soak.cs" "$G/World/WorldContracts.cs" "$G/Traffic/TestTown.cs" "$G/Traffic/TrafficNet.cs" "$B/"
cat > "$B/Stubs.cs" <<Q
namespace UnityEngine { enum RuntimeInitializeLoadType { SubsystemRegistration, BeforeSceneLoad } sealed class RuntimeInitializeOnLoadMethodAttribute : System.Attribute { public RuntimeInitializeOnLoadMethodAttribute(RuntimeInitializeLoadType t) { } } }
Q
cat > "$B/nav.csproj" <<P
<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><OutputType>Exe</OutputType><TargetFramework>net10.0</TargetFramework><LangVersion>9</LangVersion><AssemblyName>nav</AssemblyName><InvariantGlobalization>true</InvariantGlobalization><DefineConstants>UNITY_EDITOR;HEADLESS</DefineConstants></PropertyGroup>
<ItemGroup><Reference Include="UnityEngine.CoreModule"><HintPath>$CORE</HintPath></Reference></ItemGroup></Project>
P
"$SDK" build "$(cygpath -m "$B/nav.csproj")" -c Release -v q --nologo 2>&1 | grep -E "error|rror\(s\)" | sort -u | head -20 || true
"$SDK" "$(cygpath -m "$B/bin/Release/net10.0/nav.dll")" "$(cygpath -m "$OUT")" "${@:2}"
