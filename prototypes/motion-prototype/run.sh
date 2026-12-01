#!/bin/bash
# PROTOTYPE, throwaway (#26). One command: ./run.sh            play clips.glb (or the test clips) in the overlay
#                                           ./run.sh --rebuild  build the hand-keyed SitDown/GetUp/SeatedRest (keyed_sit.py)
#                                                               and retarget every clip in renders/ai-motion/raw/ first
#                                           ./run.sh --test     rebuild the synthetic/CMU test clips first
# Extra args go to the app: --clip=<name> --sway=off --t=<seconds> --snap=<dir>
set -euo pipefail
HERE="$(cd "$(dirname "$0")" && pwd)"
export PATH="/usr/local/share/dotnet:$PATH"
GODOT="${GODOT:-/Applications/Godot_mono.app/Contents/MacOS/Godot}"
BLENDER="${BLENDER:-/Applications/Blender.app/Contents/MacOS/Blender}"
MAIN="$(cd "$HERE" && cd "$(git rev-parse --git-common-dir)/.." && pwd)"   # main working copy (also from a worktree)
MODEL_DIR="${MODEL_DIR:-$MAIN/vodyanitsa_genshin_impact_character}"
AI="$MAIN/renders/ai-motion"                                            # git-ignored: clips, glb, test data
mkdir -p "$AI/raw" "$AI/glb"
RT="$HERE/retarget/retarget.py"

if [ "${1:-}" = "--rebuild" ]; then
  shift
  shopt -s nullglob nocaseglob
  files=("$AI"/raw/*.npz "$AI"/raw/*.bvh "$AI"/raw/*.fbx "$AI"/raw/*/*.npz)   # raw/hy-motion/*.npz (its .fbx twins skipped)
  echo "[run] keyed SitDown/GetUp/SeatedRest + retargeting ${#files[@]} clip(s) -> $AI/glb/clips.glb"
  "$BLENDER" -b --python "$RT" -- ${files[@]+"${files[@]}"} "$AI/glb/clips.glb" --keyed > "$AI/glb/clips.log" 2>&1 || { tail -30 "$AI/glb/clips.log"; exit 1; }
  grep '^\[' "$AI/glb/clips.log"
elif [ "${1:-}" = "--test" ] || [ ! -f "$AI/glb/clips.glb" -a ! -f "$AI/glb/test_clips.glb" ]; then
  [ "${1:-}" = "--test" ] && shift
  echo "[run] building test clips (synthetic SMPL-H poses + walk, and CMU 07_01 walk if present)"
  "$BLENDER" -b --python "$HERE/retarget/make_test_motion.py" -- "$AI/test-motion" > /dev/null 2>&1
  extra=(); [ -f "$AI/cmu/07_01.bvh" ] && extra=("$AI/cmu/07_01.bvh@CMU_Walk")
  "$BLENDER" -b --python "$RT" -- "$AI/test-motion/test_poses.npz@TestPoses" "$AI/test-motion/test_walk.npz@TestWalk" "$AI/test-motion/test_seated.npz@TestSeated" ${extra[@]+"${extra[@]}"} \
    "$AI/glb/test_clips.glb" > "$AI/glb/test_clips.log" 2>&1 || { tail -30 "$AI/glb/test_clips.log"; exit 1; }
fi
GLB="${GLB:-$AI/glb/clips.glb}"; [ -f "$GLB" ] || GLB="$AI/glb/test_clips.glb"
[ -f "$AI/sway_bones.json" ] || python3 -I "$HERE/retarget/sway_bones.py" "$MODEL_DIR/沃雅妮莎.pmx" "$AI/sway_bones.json"

if [ ! -d "$HERE/.godot" ]; then "$GODOT" --headless --path "$HERE" --import > /dev/null 2>&1 || true; fi
dotnet build "$HERE/MotionPrototype.csproj" -nologo -v q > /dev/null
echo "[run] $GLB"
"$GODOT" --path "$HERE" -- --model="$GLB" --meta="${GLB%.glb}.json" --swaybones="$AI/sway_bones.json" --tex="$MODEL_DIR" "$@"
