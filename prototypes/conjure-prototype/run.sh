#!/bin/bash
# PROTOTYPE, throwaway. Launch the Conjure/Dismiss prototype: ./run.sh             (interactive overlay)
#                                                            ./run.sh --shots [DIR] (render every variant's frames, composite, quit)
set -euo pipefail
HERE="$(cd "$(dirname "$0")" && pwd)"
export PATH="/usr/local/share/dotnet:$PATH"
GODOT="${GODOT:-/Applications/Godot_mono.app/Contents/MacOS/Godot}"
BLENDER="${BLENDER:-/Applications/Blender.app/Contents/MacOS/Blender}"
# The model is third-party and git-ignored: it lives in the main working copy (also found from a worktree).
MAIN="$(cd "$(git -C "$HERE" rev-parse --git-common-dir)/.." && pwd)"
MODEL_DIR="${MODEL_DIR:-$MAIN/vodyanitsa_genshin_impact_character}"
GLB="$HERE/model/vodyanitsa.glb"

if [ ! -f "$GLB" ]; then
  # reuse a glb another checkout already exported, else export one with Blender
  for c in "$MAIN"/prototypes/*/model/vodyanitsa.glb "$MAIN"/.claude/worktrees/*/prototypes/*/model/vodyanitsa.glb; do
    if [ -f "$c" ]; then mkdir -p "$HERE/model" && touch "$HERE/model/.gdignore" && cp "$c" "$GLB" && echo "[run] copied $c" && break; fi
  done
fi
if [ ! -f "$GLB" ]; then
  echo "[run] exporting the glb (one-off, ~1 min)"
  mkdir -p "$HERE/model" && touch "$HERE/model/.gdignore"
  "$BLENDER" -b --python "$MAIN/renders/conversion/gltf-route/export_glb.py" -- "$MODEL_DIR/沃雅妮莎.pmx" "$GLB" > "$HERE/model/export.log" 2>&1
fi
if [ ! -d "$HERE/.godot" ]; then "$GODOT" --headless --path "$HERE" --import > /dev/null 2>&1 || true; fi
dotnet build "$HERE/ConjurePrototype.csproj" -nologo -v q > /dev/null

if [ "${1:-}" = "--shots" ]; then
  OUT="${2:-$MAIN/renders/conjure-prototype/shots}"
  mkdir -p "$OUT/raw"
  rm -f "$OUT"/raw/*.raw.png
  "$GODOT" --path "$HERE" -- --model="$GLB" --tex="$MODEL_DIR" --shots "$OUT/raw"
  python3 "$HERE/composite.py" "$OUT"
else
  "$GODOT" --path "$HERE" -- --model="$GLB" --tex="$MODEL_DIR" "$@"
fi
