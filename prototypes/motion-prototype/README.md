# Motion prototype (PROTOTYPE, throwaway)

Answers issue #26, "Does AI-made motion on her rig look right at 250 pt?". It is not the app.
Two parts: a Blender retarget script that puts SMPL-family motion (HY-Motion, ExMR, AMASS, CMU) on her MMD skeleton
and exports a `.glb`, and a Godot 4.7.2 .NET overlay that plays those clips on her at about 250 pt in look B
(#16), with the pearl-shell Chair (#9) and spring-bone Sway (#11).

## Run

```sh
./run.sh                    # play renders/ai-motion/glb/clips.glb (falls back to the test clips; builds them if missing)
./run.sh --rebuild          # hand-keyed SitDown/GetUp/SeatedRest (retarget/keyed_sit.py) + every .npz/.bvh/.fbx in renders/ai-motion/raw/ (and raw/*/*.npz) into clips.glb, then play
./run.sh --test             # rebuild the synthetic test clips (and the CMU walk if renders/ai-motion/cmu/07_01.bvh exists)
./run.sh --clip=Walk --sway=off --t=2.0      # start state; --stiffness= --drag= --gravity= --heavy= --center= --breeze= override the springs
./run.sh --snap=/abs/dir    # save 12 viewport PNGs over 4 s, then quit
```

Everything big or third-party stays in git-ignored places: the Model in `vodyanitsa_genshin_impact_character/`,
clips, test data, the `.glb` and its `.json` sidecar, and `sway_bones.json` in `renders/ai-motion/`. `run.sh` finds
them from the main working copy, also when run from a worktree.

## Keys

Click her first so the window has focus. Clicks elsewhere in the strip pass through.

| Key | Does |
|---|---|
| ← / → or 1–9 | previous / next clip |
| S | Sway on / off |
| Space | pause |
| R | restart the clip |
| C | Chair always shown / only around the clip's seated frames |
| H | hide the label |
| Q / Esc | quit |

The label shows the clip, the frame, in-place speed or seated range, and whether Sway is on, with its settings.

## Retarget (`retarget/retarget.py`)

```sh
Blender -b --python retarget/retarget.py -- <motion> [<motion> ...] <out.glb> [--inplace] [--loop|--no-loop] [--seat off] [--up y|z]
Blender -b --python retarget/retarget.py -- a.npz@SeatedRest b.fbx@SitDown <out.glb> --no-export --render <dir> --frames 0,30
```

Route B of `research/ai-motion-models.md` section 4: our own bone map, no add-on.

1. **Load.** NPZ (AMASS/HY-Motion style `poses` or split `root_orient`/`pose_body`/`pose_hand`, plus `trans`; 22, 24,
   52 or 55 joints) uses the joint rotations directly with an approximate SMPL template. BVH and FBX are imported by
   Blender and sampled. Names are matched for SMPL/SMPL-H/SMPL-X (`pelvis`, `L_Hip`, `left_hip`, prefixes stripped)
   and CMU/Mixamo. Everything is resampled to 30 fps.
2. **Rest-pose conjugation.** Per mapped bone, the source's world rotation from its own rest, `D = Ws · Rs⁻¹`, is
   applied to her matching bone's calibrated rest: `Wt = Y · D · Y⁻¹ · RtT`, where `Y` is a yaw onto her forward.
   `RtT` is her rest with the upper arm, forearm, hand, thigh and shin swung onto the source rest directions.
   That handles her A-pose against the SMPL T-pose, and CMU's splayed zero pose. The foot is not calibrated, so
   she keeps her heel pitch.
3. **Root.** The hip midpoint carries translation onto `センター`, scaled by leg length (hers over the source's).
4. **Cleanup.** Ground her: the median frame's lowest ankle goes to her rest ankle height. Seated frames are those
   with the hip under about 0.7 m and the thighs over about 50°. In those, the hips go onto the 0.50 m seat top and
   the seated hip midpoint goes over the Chair's centre. Feet lock to the Floor during contact (ankle low and slow),
   by two-bone IK on `足D`/`ひざD` that keeps the foot's world rotation. No foot goes below the Floor in any frame.
   In-place clips (name contains "walk") get their forward travel trend stripped and the clip turned to face travel.
   Looped clips are cut at the frame closest to frame 0, with the residual spread over the loop.
5. **Seated drape.** In seated frames the back hair (`f` chains), skirt and Tails (`q_` grid, `qd1`) and bow tails
   (`qd`, `RibbonD`) are solved as ropes against the cushion (a 0.215 m cylinder to 0.475 m): they keep their
   hanging pose until they would enter it, lie over the top going outward, then fall off its edge. This is blended
   in by the seated weight. Sway rides on top.
6. **Bake and export.** Each clip is one action and one NLA track, exported like `export_glb.py` (same material
   fixes, `export_def_bones=False`, the 照れ BLEND patch). Animation mode is NLA tracks. Writes `<out>.json` with
   per-clip facts: frames, seated range, in-place, loop, stride speed.

### Bone map

| SMPL joint | Her bone |
|---|---|
| pelvis | 下半身 (rotation); the hip midpoint drives センター (translation) |
| spine1 / spine2 / spine3 | 上半身 / 上半身1 / 上半身2 |
| neck / head | 首 / 頭 |
| left/right_collar | 左肩 / 右肩 |
| left/right_shoulder, elbow, wrist | 左腕, 左ひじ, 左手首 (and 右) |
| left/right_hip, knee, ankle, foot | 左足D, 左ひざD, 左足首D, 左足先EX (D bones: the only leg bones with skin) |
| thumb1–3 | 親指０, 親指１, 親指２ |
| index / middle / ring / pinky 1–3 | 人指 / 中指 / 薬指 / 小指 １–３ |

CMU: LowerBack, Spine, Spine1 go to spine1, spine2, spine3. Twist bones, IK bones and helpers are not keyed (the
export strips their links). The hand's forearm twist rides on ひじ.

### Other scripts

- `retarget/make_test_motion.py <dir>`: synthetic SMPL-H clips with known poses (`test_poses`, `test_seated`,
  `test_walk`), plus `test_poses` as BVH and FBX to exercise those loaders.
- `retarget/sway_bones.py <pmx> <out.json>`: the 251 physics bones that carry skin weight, the 10 Fringe bones,
  and the parent map. It uses `renders/pmx-inspection/scripts/pmx_parse.py`.

## Sway

Godot's `SpringBoneSimulator3D` on the skeleton. The physics forest (459 dynamic bones, weight tips dropped) is
split into 46 paths. A branch starts a new chain, each chain ends at its last bone that carries skin, and Fringe
chains are skipped. That simulates 241 of the 251 skin-carrying physics bones (the other 10 are the Fringe, which
stays rigid) plus the 118 mid-chain links between them, which a chain can't skip. There are no colliders. The frame
rate is fixed at 30 fps (`Engine.MaxFps` and physics ticks).

The defaults (tuning pass on the keyed SitDown/GetUp, #26):

- **Center bone `センター`.** Each chain simulates relative to the center bone instead of world space, so the body's
  0.4 s drop onto the Chair and the rise off it no longer fling the springs. Only rotations relative to the hips
  make hair and skirt lag. In world space (the old 8 / 0.8 / 0) a hair mass shot about a body-width to the left on
  every SitDown and the tips hooked; stiffer springs alone (40 / 0.95) still pushed it 22 px past her silhouette.
- **Stiffness 12, drag 0.9, gravity 0; x3 stiffness (36) on chains of 10+ joints** (the long back hair, Tails and
  skirt panels), so the heavy chains settle fast on GetUp.
- **Breeze 0.3**: a slow sine external force, only in SeatedRest and faded over its first and last 0.6 s, so at
  rest the long hair drifts a little. Without it, Sway at rest is invisible (the springs sit on the animated pose).

Sway stays at full influence through SitDown and GetUp. `--center=""` restores world-space springs. Frames,
measurements and the before/after videos are in `renders/ai-motion/sway-tune/`. The older defaults (8 / 0.8 / 0)
were tuned on the CMU walk, where 2 / 0.5 / 0.15 whipped the hair up to hip height.

## Placeholder and known rough edges

- The test clips are synthetic SMPL-H poses and one public CMU walk (07_01, kept in `renders/ai-motion/cmu/`).
  No HY-Motion or ExMR output has been through it yet.
- The NPZ key names for HY-Motion are guessed (the loader prints the keys it finds). The SMPL template joints are
  approximate.
- The legs follow the source's rest stance, so she stands as wide as the actor. Her own feet-together rest is not
  restored.
- There are no body colliders, so the legs pass through the skirt and Tails on a walk.
- The seated hand pose of the test clip is crude. Fingers are mapped only when the source has them (NPZ SMPL-H/X).
- Shadow-map stair-stepping is carried over from the look prototype.
