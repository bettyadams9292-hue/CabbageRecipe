#!/bin/bash
# The people about against the web game: bash Tools/PeopleParity/run.sh <scratch folder>
set -e
HERE="$(cd "$(dirname "$0")" && pwd)"; ROOT="${ROOT:-$(cd "$HERE/../.." && pwd)}"; OUT="${1:?scratch folder}"
WEB="${WEB:-/c/Users/Derek/Desktop/HardGraft/street-fight-uk}"
SRC="${SRC:-$ROOT/Assets/HardGraft/Scripts/Game/People}"
U="/c/Program Files/Unity/Hub/Editor/6000.7.1f1/Editor/Data"
SDK="$U/DotNetSdk/dotnet.exe"
NEWT="$(cygpath -m "$(ls "$ROOT"/Library/PackageCache/com.unity.nuget.newtonsoft-json@*/Runtime/Newtonsoft.Json.dll | head -1)")"
export DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
B="$OUT/build"; mkdir -p "$B"
cp "$ROOT"/Assets/HardGraft/Scripts/Sim/*.cs "$SRC/CivilianBrain.cs" "$SRC/PeopleData.cs" "$HERE/Check.cs" "$B/"
cat > "$B/check.csproj" <<P
<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><OutputType>Exe</OutputType><TargetFramework>net10.0</TargetFramework><LangVersion>9</LangVersion><AssemblyName>check</AssemblyName><InvariantGlobalization>true</InvariantGlobalization><DefineConstants>HEADLESS</DefineConstants></PropertyGroup>
<ItemGroup><Reference Include="Newtonsoft.Json"><HintPath>$NEWT</HintPath></Reference></ItemGroup></Project>
P
(cd "$WEB" && npx tsx "$(cygpath -m "$HERE")/trace.mts" . "$(cygpath -m "$OUT")")
"$SDK" build "$(cygpath -m "$B/check.csproj")" -c Release -v q --nologo 2>&1 | grep -E "error|rror\(s\)" | sort -u | head -20 || true
"$SDK" "$(cygpath -m "$B/bin/Release/net10.0/check.dll")" "$(cygpath -m "$ROOT/Assets/HardGraft/Resources/Data/people.json")" "$(cygpath -m "$OUT/people.jsonl")"
