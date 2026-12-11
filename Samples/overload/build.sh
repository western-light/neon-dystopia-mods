#!/usr/bin/env bash
# Builds Assemblies/Overload.dll with the C# compiler Unity ships.
#   UNITY_EDITOR  the Unity 6000.6.4f1 editor folder (the one holding Data/)
#   GAME_MANAGED  the assemblies to compile against: the game's <Game>_Data/Managed folder
#   UNITY_MANAGED optional second folder of references, such as <editor>/Data/Managed/UnityEngine
#   HARMONY_DLL   optional, defaults to GAME_MANAGED/0Harmony.dll
set -euo pipefail
here="$(cd "$(dirname "$0")" && pwd)"
: "${UNITY_EDITOR:?set UNITY_EDITOR to the Unity editor folder}"
: "${GAME_MANAGED:?set GAME_MANAGED to the folder holding NeonDystopia.Game.dll}"
data="$UNITY_EDITOR/Data"
dotnet_bin="$data/DotNetSdk/dotnet"
csc="$(ls "$data"/DotNetSdk/sdk/*/Roslyn/bincore/csc.dll | head -n1)"
harmony="${HARMONY_DLL:-$GAME_MANAGED/0Harmony.dll}"

# Harmony targets .NET Framework 4.7.2: the netfx shim maps its mscorlib onto netstandard.
refs=(-r:"$data/NetStandard/ref/2.1.0/netstandard.dll" -r:"$data/NetStandard/compat/2.1.0/shims/netfx/mscorlib.dll" -r:"$harmony")
# Everything the game's assemblies stand on, minus the runtime itself (netstandard above replaces it).
for dir in "$GAME_MANAGED" ${UNITY_MANAGED:+"$UNITY_MANAGED"}; do
  for dll in "$dir"/*.dll; do
    case "$(basename "$dll")" in
      mscorlib.dll|netstandard.dll|System.*|Mono.*|*Tests*|*Editor*|0Harmony.dll) continue ;;
    esac
    refs+=(-r:"$dll")
  done
done

mkdir -p "$here/Assemblies"
"$dotnet_bin" "$csc" -nologo -noconfig -nostdlib -target:library -langversion:9 -optimize+ \
  -out:"$here/Assemblies/Overload.dll" "${refs[@]}" "$here"/src/*.cs
echo "built $here/Assemblies/Overload.dll"
