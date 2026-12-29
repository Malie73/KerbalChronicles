#!/usr/bin/env bash
# Builds KerbalChronicles.dll against KSP 1.12.5. Usage: KSP_DIR=/path/to/KSP bash build.sh
set -euo pipefail
cd "$(dirname "$0")"
m="${KSP_DIR:?Set KSP_DIR to your KSP 1.12.5 folder}/KSP_x64_Data/Managed"
o=GameData/KerbalChronicles/Plugins; mkdir -p "$o"
refs=(); for r in mscorlib System System.Core Assembly-CSharp Assembly-CSharp-firstpass UnityEngine UnityEngine.CoreModule UnityEngine.IMGUIModule UnityEngine.TextRenderingModule UnityEngine.ImageConversionModule UnityEngine.JSONSerializeModule UnityEngine.InputLegacyModule UnityEngine.AnimationModule UnityEngine.UI; do refs+=(-r:"$m/$r.dll"); done
# -nostdlib: only use framework methods that really exist in KSP 1.12.5
mcs -noconfig -nostdlib -target:library -optimize+ -langversion:7 -out:"$o/KerbalChronicles.dll" "${refs[@]}" Source/*.cs
echo "built $o/KerbalChronicles.dll"
