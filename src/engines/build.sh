#!/usr/bin/env bash
set -euo pipefail
cd -- "$(dirname -- "${BASH_SOURCE[0]}")"
ROOT=$PWD
PC=$(realpath "${1:?Usage: bash build.sh PC_GAME_DIR ANDROID_REFERENCE_DIR MONO_CECIL_DLL}")
ANDROID=$(realpath "${2:?Android reference directory required}")
CECIL=$(realpath "${3:?Path to Mono.Cecil.dll required}")
if [[ -n "${CSC_OVERRIDE:-}" ]]; then
  CSC=$(realpath "$CSC_OVERRIDE")
else
SDK=$(dotnet --version)
SDKROOT=$(dotnet --list-sdks | awk -v v="$SDK" '$1==v {sub(/^[^[]*\[/, ""); sub(/\]$/, ""); print; exit}')
CSC="$SDKROOT/$SDK/Roslyn/bincore/csc.dll"
fi
HARMONY="$PC/smapi-internal/0Harmony.dll"; [[ -f "$HARMONY" ]] || HARMONY="$PC/0Harmony.dll"
for f in "$CSC" "$HARMONY" "$PC/Stardew Valley.dll" "$PC/StardewModdingAPI.dll" "$PC/MonoGame.Framework.dll" "$ANDROID/StardewValley.dll" "$ANDROID/MonoGame.Framework.dll" "$ANDROID/StardewValley.GameData.dll" "$CECIL"; do [[ -f "$f" ]] || { echo "Missing: $f" >&2; exit 1; }; done
F=(-nologo -noconfig -nostdlib+ -langversion:10 -nullable:enable)
C=("-r:$PC/System.Private.CoreLib.dll" "-r:$PC/System.Runtime.dll" "-r:$PC/System.Collections.dll" "-r:$PC/System.Text.RegularExpressions.dll" "-r:$PC/System.Linq.dll")
API=("-r:$PC/StardewModdingAPI.dll" "-r:$HARMONY")
DESKTOP=("-r:$PC/Stardew Valley.dll" "-r:$PC/MonoGame.Framework.dll" "-r:$PC/System.Reflection.Emit.ILGeneration.dll" "-r:$PC/System.Reflection.Primitives.dll")
MOBILE=("-r:$ANDROID/StardewValley.dll" "-r:$ANDROID/MonoGame.Framework.dll" "-r:$PC/System.Reflection.Emit.ILGeneration.dll" "-r:$PC/System.Reflection.Primitives.dll")
OUT="$ROOT/dist"; H="$OUT/Ukrainska Dolyna - Hyphenation"; B="$OUT/Ukrainska Dolyna - Language Bridge"
mkdir -p "$ROOT/build" "$H/platform" "$B/platform"
compile(){ dotnet "$CSC" "${F[@]}" "$@"; }
run(){ dotnet exec --runtimeconfig "$(dirname "$CSC")/csc.runtimeconfig.json" "$@"; }
RESOURCE="-resource:$ROOT/dictionary.tsv,UkrainianValley.Dictionary.tsv"
compile -target:exe "-out:$ROOT/build/Tests.dll" "${C[@]}" "-r:$PC/System.Console.dll" "-r:$PC/System.Linq.dll" "$RESOURCE" hyphen/Hyphenator.cs hyphen/UiContext.cs hyphen/SpriteSpacing.cs hyphen/Inspection.cs hyphen/TextShadowPolicy.cs tests.cs
run "$ROOT/build/Tests.dll" | tee "$ROOT/build/test_results.txt"
compile -target:exe "-out:$ROOT/build/BridgeTests.dll" "${C[@]}" "-r:$PC/System.Console.dll" bridge/LanguagePreference.cs bridge_tests.cs
run "$ROOT/build/BridgeTests.dll" | tee "$ROOT/build/bridge_test_results.txt"
compile -target:library "-out:$H/UkrainianValley.Hyphenation.dll" "${C[@]}" "-r:$PC/System.Runtime.Loader.dll" "-r:$PC/StardewModdingAPI.dll" loader/*.cs
compile -define:BRIDGE -target:library "-out:$B/UkrainianValley.LanguageBridge.dll" "${C[@]}" "-r:$PC/System.Runtime.Loader.dll" "-r:$PC/StardewModdingAPI.dll" loader/ModEntry.cs bridge/AssemblyInfo.cs
compile -target:library "-out:$H/platform/UkrainianValley.Hyphenation.Desktop.dll" "${C[@]}" "${API[@]}" "${DESKTOP[@]}" "$RESOURCE" hyphen/*.cs
compile -define:ANDROID -target:library "-out:$H/platform/UkrainianValley.Hyphenation.Android.dll" "${C[@]}" "${API[@]}" "${MOBILE[@]}" "$RESOURCE" hyphen/*.cs
compile -target:library "-out:$B/platform/UkrainianValley.LanguageBridge.Android.dll" "${C[@]}" "${API[@]}" "${MOBILE[@]}" "-r:$ANDROID/StardewValley.GameData.dll" bridge/*.cs
cp "$CECIL" "$ROOT/build/Mono.Cecil.dll"
compile -target:exe "-out:$ROOT/build/NormalizeApiReference.dll" "${C[@]}" "-r:$PC/System.Console.dll" "-r:$PC/netstandard.dll" "-r:$CECIL" tools/NormalizeApiReference.cs
run "$ROOT/build/NormalizeApiReference.dll" "$H/UkrainianValley.Hyphenation.dll" "$B/UkrainianValley.LanguageBridge.dll" "$H/platform/UkrainianValley.Hyphenation.Android.dll" "$B/platform/UkrainianValley.LanguageBridge.Android.dll"
cp manifests/hyphen.json "$H/manifest.json"; cp manifests/bridge.json "$B/manifest.json"; cp config.json README_UK.md "$H/"; cp README_UK.md "$B/"
printf 'Built both modules in %s\n' "$OUT"
