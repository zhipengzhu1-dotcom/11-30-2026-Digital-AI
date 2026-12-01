# AI motion models for the Companion (December 2026)

Research ticket #25. Serves the decision in #10 (AI-generated motion, baked offline into clips, mapped onto her own MMD skeleton). Written 2026-12-01.

Method: primary sources only (GitHub repos read through the API, the files in them, Hugging Face model cards, the SMPL-X licence page). Every claim names the file it came from. Anything not checked is marked **UNVERIFIED**. Nothing here comes from running the models: no model was installed or executed for this note.

## Verdict

| Job | Recommended | Why | Fallback |
|---|---|---|---|
| Video-to-motion | **ExMR** (twehrbein/ExMR) | SMPL-X with 15 finger joints per hand, BVH and AMASS export, world frame with foot contacts, pinned to torch 2.8 + CUDA 12.8 with sm_120 in its build list, about 8 GB, maintained (last push 2026-10-30). A third-party app measured ExMR on an RTX 5090. | GVHMR (the base ExMR is derived from; torch 2.3 pin breaks on 5090 until ported); FlowHMR |
| Text-to-motion | **HY-Motion-1.0** (Tencent) | Newest, billion-parameter, SMPL-H skeleton (52 joints incl. fingers), FBX out, maintained. **Blocked if the owner lives in the EU, UK or South Korea** (licence excludes them). | **Kimodo-SMPLX** (Apache-2.0 code, AMASS output; model licence is "NVIDIA R&D", UNVERIFIED terms), then MDM or MoMask (MIT, body only, old environments) |
| Retarget onto MMD in Blender 5.2 | **ExMR BVH (or SMPL-X AMASS) into Blender, then the Toyxyz Blender Retargeter** with a saved bone-map JSON, baked to an Action on the MMD Tools armature, then our own script for leg IK, feet and the 0.45 m seat | It recognises MMD Tools Japanese bone names, SMPL-X names, proportion-aware root travel, foot contact, bakes to Actions, GPL-3.0, Blender 5.0+. | Own bone-map script (section 4); RGB MoCap (Windows app, PMX to VMD, has a CLI) |
| Footage | Walk: **marginal but usable** from one 3.7 s shot. Rest and Fringe: **usable, hands are the weak part**. Seated: **usable as a held pose from about 2.5 s of wide shot**. | See section 5. | Text-to-motion for Walk |

Licence reading that matters for all of it: the SMPL-X (and SMPL, MANO) licence allows "non-commercial scientific research", and lists non-commercial education and non-commercial artistic projects; it forbids commercial, pornographic, military and surveillance use and forbids redistributing the model. It does not mention hobby or personal use directly, and it does not say what happens to output. A personal, never-distributed desktop companion fits "non-commercial artistic" on a plain reading; that is not legal advice, and any plan to ship the app or the clips changes the answer. Source: https://smpl-x.is.tue.mpg.de/modellicense.html (read 2026-12-01).

## 1. Video-to-motion

Facts per model. "5090" means: does the pinned environment contain kernels for sm_120. Blackwell consumer needs PyTorch built with CUDA 12.8 or newer (cu128 wheels, torch 2.7 or later).

### ExMR (recommended)

- Repo: https://github.com/twehrbein/ExMR. Created Oct 2026, last push 2026-10-30, releases v0.1.3 to v0.1.5 within ten days. Young; expect churn. Code is a journal extension of FootMR (3DV 2026), arXiv 2610.26213. The repo says it holds demo code only for now, training and evaluation code to follow.
- Runs on a 5090: **likely yes, not first-party verified.** INSTALL.md pins `torch==2.8.0` from the `cu128` index, Python 3.12, driver 570 or newer, and lists `12.0` (RTX 50 series) in `TORCH_CUDA_ARCH_LIST`. The authors tested on an RTX 4090. The third-party app RGB MoCap documents measurements "using an RTX 5090 32 GB" for its ExMR and FlowHMR workflows on Windows (toyxyz/toyxyz_RGBMocap, docs/models/EXMR.md). Peak about 7.4 GB.
- Output: SMPL-X parameters in camera and gravity-aligned world frames (`results.pt` and `.npz`), `<name>_amass.npz` (AMASS SMPL-X layout, 165 pose values), and `<name>.bvh` (55 SMPL-X joints including fingers, T-pose rest, centimetres, y up). `foot_contact` flags per frame. `--export_fps` resamples to 24, 30 or 60. Source: docs/OUTPUTS.md.
- Hands: yes, 15 finger joints per hand, from HaMeR features (HandMR refinement). Face (jaw, eyes, expression) not estimated. Each hand's pose is "relative to the flat hand".
- Camera: `-s` flag for a static camera gives the best world trajectory; otherwise SimpleVO (CPU) or optional DPVO.
- Licences: code is a GVHMR derivative, "educational, research and non-profit purposes only", modifications must stay open source (LICENSE). Weights carry the same terms (Hugging Face card: exmr-license; "SMPL-X body model ... non-commercial research only"). Depends on SAM 3D Body (gated, manual approval on Hugging Face, SAM Licence), HaMeR/MANO and SMPL-X (free registration), and Ultralytics YOLO (AGPL-3.0). Personal non-distributed use is non-profit; **we should not commit or publish weights, raw outputs or a derived repo.**
- Setup (Linux or WSL2 Ubuntu; native Windows unsupported by the repo): request SAM 3D Body access first; register at smpl-x.is.tue.mpg.de and mano.is.tue.mpg.de; `git clone --recursive`; conda env Python 3.12; `pip install torch==2.8.0 torchvision==0.23.0 --index-url https://download.pytorch.org/whl/cu128`; conda ffmpeg; `pip install -r requirements.txt -c constraints.txt`; pinned HaMeR and Sapiens2 with `--no-deps`; prebuilt nvdiffrast wheel for torch 2.8 cu128 (only needed for render videos; `--no_render` skips it); `pip install -e .`; `python tools/download_models.py --smplx_zip ... --mano_zip ...` (about 12 GB). Run: `python tools/demo.py --video clip.mp4 -s --snap_to_ground --start S --end E --export_fps 30`.
- Windows without WSL2: RGB MoCap (below) bundles ExMR with its own installer.

### FlowHMR (alternative)

- Repo: https://github.com/flowhmr/flowhmr. Last push 2026-11-25, Apache-2.0 **code**. Weights: "FlowHMR Model Weights License", non-commercial educational, research and non-profit only (Hugging Face card). Built on HY-Motion-1.0 and SAM 3D Body.
- Body SMPL-H (fingers included), output `.npz` plus `.fbx` (FBX SDK, Python 3.10 only). 
- 5090: **install pins `torch 2.5.1+cu118`** (docs/install.md), which has no sm_120 kernels, so the stock environment would fail on Blackwell exactly as GVHMR does. RGB MoCap measured it on a 5090, so its own runtime evidently differs. We would have to upgrade torch ourselves. UNVERIFIED that the code then runs.
- Needs SAM 3D Body and SMPL-H access. Weights are the headline "physically plausible" feature; for our offline foot-locking pass that matters less.

### GVHMR

- Repo: https://github.com/zju3dv/GVHMR. Last push 2026-09-15, 37 open issues; README news stops in Mar 2025, so slow maintenance. SMPL-X output, **no fingers** (the RGB MoCap guide says it "does not infer fingers on its own"; their HandFlow add-on adds them).
- 5090: **no out of the box.** requirements.txt pins `torch==2.3.0+cu121`; issue #88 "Support NVIDIA Blackwell" is open and shows `no kernel image is available ... supports sm_50 ... sm_90`. Users report manual installs with newer torch work for the two demos only (issue comments, Jan and May 2026; one reporter said their first fix was fragile). The maintainers have not merged a fix.
- Licence: GVHMR LICENSE (zhejiang university), educational, research and non-profit only; modifications open source.
- Setup is the same pattern as ExMR minus SAM 3D Body: conda Python 3.10, HMR2, ViTPose-H, YOLOv8x, GVHMR checkpoint from Google Drive, SMPL and SMPL-X from the MPI sites; DPVO optional (CUDA 12.1 build instructions).
- Role: reference baseline and the code ExMR is built on. Use ExMR instead.

### WHAM

- https://github.com/yohanshin/WHAM. Last push **2024-04-18**, MIT code per the GitHub licence field (SMPL and training data terms still apply). SMPL body (no hands). Install pins torch 1.11 + CUDA 11.3, Python 3.9, Ubuntu 20.04/22.04.
- 5090: **no** (CUDA 11.3 wheels have no sm_120; porting WHAM, DPVO and ViTPose builds is real work). Superseded by GVHMR and ExMR on accuracy in the 2026 papers that compare them (a CRISP search snippet said better than WHAM on EMDB; UNVERIFIED, I did not read the paper). Not recommended.

### CameraHMR

- https://github.com/pixelite1201/CameraHMR. Last push 2025-11-21, no LICENSE file in the repo (GitHub licence field empty; terms are on the MPI project site behind registration, **UNVERIFIED**). It is a per-image SMPL regressor (`demo.py --image_folder`), with a BEDLAM2 page for SMPL-X; no video, no temporal model, no world trajectory in the README. Install pins torch 2.0.0 + cu118 (no sm_120). Not suited to clips; skip.

### Newer models seen (not tested)

- **GEM-X** (NVlabs/GEM-X, 2026-10-21 hand-pose release, last push 2026-11-02, Apache-2.0 with per-file exceptions): body, hand and world motion, but it outputs NVIDIA's **SOMA** skeleton (Native77), not SMPL. RGB MoCap says "fast processing, relatively low motion quality in our tests". Retargeting from SOMA is possible (the Toyxyz retargeter recognises Kimodo SOMA names) but adds a hop.
- **GEM / GENMO** (NVlabs/GENMO): SMPL only (no hands), video plus text in one model, NVIDIA one-way non-commercial licence, torch cu124 pin (no sm_120 kernels). Skip.
- **DanceHMR** (arXiv 2605.18102) was only seen in a search snippet; no code checked.
- **RGB MoCap** (toyxyz/toyxyz_RGBMocap, MIT, last push 2026-11-30): a Windows desktop app bundling ExMR, FlowHMR and GVHMR, with contact editing, **PMX retargeting and VMD export**, FBX/BVH export and a CLI (`RGBMoCapCLI.cmd reconstruct`, `export`). Its tests rank ExMR and FlowHMR above GVHMR for quality. Linux AppImage is experimental, tested on WSL 2. It reads as the best fast path if the 5090 box runs Windows.

## 2. Text-to-motion

### HY-Motion-1.0 (recommended if the territory allows it)

- https://github.com/Tencent-Hunyuan/HY-Motion-1.0. Released 2025-12-30; last push 2026-11-13. Flow-matching DiT, 1.0B (and 0.46B Lite), text encoders CLIP-L and Qwen3-8B.
- Output: SMPL-H joint layout (`smplh2woodfbx.py` maps 52 joints, 22 body plus 30 finger) converted to FBX through the Autodesk FBX SDK (`fbxsdkpy`), plus an NPZ and metadata path; the runtime falls back to a dict when the FBX SDK is missing. Whether the generated fingers carry meaningful motion is **UNVERIFIED** (the README never mentions hands). For Sit down and Get up we do not need them.
- Limits stated by the authors: English prompts under 60 words; no seamless loops or in-place mode; no emotions, clothing, objects, scenes or multi-person motion.
- 5090: **needs a manual torch override.** requirements.txt pins `torch==2.5.1`, `torchvision==0.20.1`, `bitsandbytes==0.49.0`, `numpy<2`; torch 2.5.1 wheels have no sm_120. The README says to install PyTorch from pytorch.org first, so install a cu128 build and remove the torch pins from requirements.txt. Memory: minimum 26 GB (Standard) or 24 GB (Lite) per the model table, excluding the optional LLM prompt rewriting; the 5090 has 32 GB, so run with `--num_seeds=1`, `DISABLE_PROMPT_ENGINEERING=True` or `--disable_rewrite --disable_duration_est`, and motions under 5 s. UNVERIFIED on Blackwell.
- Licence: "Tencent HY-Motion 1.0 Community License". **Territory excludes the European Union, United Kingdom and South Korea; use of the Works or the Output outside the Territory is unlicensed** (sections 1l, 5c). Not allowed to use the Works or Output to improve another AI model (5b). Over 1M monthly users needs a licence (4). Tencent claims no rights in Outputs (6d). Personal non-distributed use is otherwise fine. SMPL/SMPL-H terms from MPI also apply to the body model it references.
- Setup: install torch (cu128), clone, `git lfs pull`, `pip install -r requirements.txt` (edited), download weights per ckpts/README.md (HY-Motion from `tencent/HY-Motion-1.0` on Hugging Face; Qwen3-8B and CLIP-L are fetched automatically), `python3 local_infer.py --model_path ckpts/tencent/HY-Motion-1.0 --input_text_dir prompts/ --disable_rewrite --disable_duration_est`.
- Related: FlowHMR is a video-to-motion model built on it (above).

### Kimodo (NVIDIA, fallback)

- https://github.com/nv-tlabs/kimodo. Apache-2.0 code, last push 2026-10-15. Models: SOMA 77-joint (default), Unitree G1, and **Kimodo-SMPLX-RP-v1** (2026-03-16, SMPL-X). Per the README: SMPL-X motion saves as the standard AMASS npz, which the same Blender route can import; ~17 GB VRAM (text encoder), `TEXT_ENCODER_DEVICE=cpu` drops it below 3 GB; "most extensively tested on RTX 3090, 4090 and A100".
- Model licences: SOMA models "NVIDIA Open Model"; the SMPL-X model is an "NVIDIA R&D Model" licence whose terms I did not read. **UNVERIFIED**, treat as research only until read. Hands: SMPL-X skeleton, whether fingers move is UNVERIFIED.
- 5090: README gives no Blackwell note; torch pin not read. UNVERIFIED.

### MoMask, MDM, MotionGPT (old, body only)

All three train on HumanML3D, so output is **22 joints, no hands**. 

| Model | Code licence | Last push | Output | Environment pin |
|---|---|---|---|---|
| MoMask (EricGuo5513/momask-codes) | MIT | 2024-09-13 | `(frames, 22, 3)` joints npy, **BVH** files via its own IK | Python 3.7 + PyTorch 1.7.1 (README also mentions 3.10) |
| MDM (GuyTevet/motion-diffusion-model) | MIT | 2025-10-01 | `results.npy` xyz joints; SMPL mesh via a fitting script | Python 3.7 |
| MotionGPT (OpenMotionLab/MotionGPT) | MIT | 2025-07-01 | `(frames, 22, 3)` npy, SMPL meshes by fitting | Python 3.10, PyTorch 2.0.0 |

- 5090: **none of them run unmodified** (torch 1.7, 2.0 predate sm_120). Models are small, so porting to torch 2.8 cu128 is plausible but UNVERIFIED. Weights are trained on HumanML3D (AMASS, HumanAct12, SMPL-based): the data licence is non-commercial research.
- Output is joint positions, not rotations; MoMask ships BVH, which is the easier hop. Position-only outputs need IK fitting, which adds foot jitter. The MoMask README itself notes that Rokoko retargeting "usually leads to large error on foot" and suggests Keemap.
- Judgment: use only if HY-Motion and Kimodo are both ruled out.

## 3. Cross-cutting setup notes for the 5090

- Needs: NVIDIA driver 570 or newer, PyTorch 2.7 or newer with cu128 wheels (ExMR uses torch 2.8.0 + cu128). Blackwell is sm_120 / compute 12.0; build CUDA extensions (nvdiffrast, DPVO) with `TORCH_CUDA_ARCH_LIST` including `12.0` and nvcc 12.8 with gcc 14 or older (ExMR INSTALL.md).
- Windows: ExMR says native Windows is untested; use WSL2 Ubuntu with the Windows driver, or RGB MoCap for native Windows.
- Registrations needed (free, manual): SMPL-X, MANO (ExMR); SMPL-H (FlowHMR, HY-Motion refers to SMPL-H); SAM 3D Body access on Hugging Face (ExMR, FlowHMR). Start the SAM request first, it can take days.
- Keep weights, raw output and footage-derived clips git-ignored (per #10).

## 4. Retarget route: SMPL-family output to her MMD skeleton in Blender 5.2

No existing "SMPL to MMD" script turned up on GitHub (searches for smpl2mmd, smplx2vmd, bvh-to-vmd found only one tiny bvh-to-vmd repo, 1 star). The working tools are general retargeters that already know MMD names.

Compatibility: MMD Tools main branch (v4.5.14, 2026-09-02, GPL-3.0) lists Blender 4.2 to 5.2 as supported. It imports and exports PMX, VMD and VPD; it has no SMPL or BVH retarget of its own (README). It lists IK solver differences between Blender and MMD as a known issue, which matters for leg IK.

### Route A (recommended)

1. Generate motion (ExMR or HY-Motion). Export BVH from ExMR (`<name>.bvh`) or the AMASS npz; HY-Motion gives FBX.
2. Blender 5.2 headless: import her PMX with MMD Tools; import the BVH (Scale 0.01 for ExMR's centimetres, ticking Update Scene FPS); both armatures in Pose Position, uniform positive scale.
3. Retarget with **Toyxyz Blender Retargeter** (https://github.com/toyxyz/toyxyz-blender-retargeter, GPL-3.0, last push 2026-11-29, Blender 5.0+, 88 stars). Its USER_GUIDE says Build Bones List recognises Japanese and English MMD bone names, MMD Tools bone-name metadata, and SMPL-X names; for rigs with a `D` leg chain you map the deform chain. It has an editable T-pose to A-pose reference calibration (her MMD rig is A-pose, SMPL-X is T-pose), proportion-aware Root Travel ("Scale to Proportions"), foot contact, Position Reach, and **Bake to Action**, with bone-map presets as JSON. It is an interactive add-on: I did not verify that its operators can be called from `blender --background --python`; the Python module is in the repo and a scripted call is **UNVERIFIED**. If not, fall back to Route B for the batch.
4. Our own script, after the bake: disable or bake leg IK onto FK (MMD `左足ＩＫ`, `右足ＩＫ`), lock feet to the Floor using ExMR's `foot_contact` flags, shift the pelvis (`センター` / `下半身`) so her hips sit on the 0.45 m seat top for Sit clips, leave sway bones out, loop the walk, export to Godot.
5. Fingers: ExMR gives 15 joints per hand; her PMX has finger bones (`左親指０` and so on in MMD naming, UNVERIFIED for her particular model). The retargeter's preset covers "fingers"; the flat-hand reference must be set as the rest pose.

### Route B (own bone map, fully scripted, no add-on)

Known to work in principle; **UNVERIFIED in Blender 5.2**. Per bone, copy rotation deltas through a rest-pose conjugation: for each mapped pair (source SMPL joint, target MMD bone) with rest world rotations `Rs`, `Rt`, set the target's pose rotation to `Rt^-1 * Rs * q_src * Rs^-1 * Rt` in the target's local space, then add the root from the pelvis translation scaled by leg length ratio. Suggested map (SMPL-X name to MMD name): pelvis to `センター` (translation) and `下半身` (rotation); spine1 to `上半身`; spine2 to `上半身2`; spine3 to `上半身3` if present else fold into `上半身2`; neck to `首`; head to `頭`; left/right_collar to `左肩`/`右肩`; left/right_shoulder to `左腕`/`右腕`; elbow to `左ひじ`/`右ひじ`; wrist to `左手首`/`右手首`; hip to `左足`/`右足`; knee to `左ひざ`/`右ひざ`; ankle to `左足首`/`右足首`; foot to `左つま先`/`右つま先`; fingers 1 to 3 per finger to the three MMD finger bones. The leg chain must drive FK bones with IK disabled, then re-enable IK for foot locking. The two rigs' A/T-pose difference of about 45 degrees at the shoulders is the part most likely to go wrong; the retargeter's reference calibration exists for exactly that.

### Route C (Windows only, GUI plus CLI)

RGB MoCap: reconstruct, correct foot contacts, import the PMX, Retarget, then Export Character as **VMD**, import that VMD with MMD Tools. Its guide mentions handling the `上半身3` torso layout and exporting a VMD with no master-root keys. MIT, last push 2026-11-30. Retargets to Mixamo, VRM and PMX. This is the shortest path to a first clip if the 5090 box is Windows; its CLI means it can be driven by agents over SSH. Sampling is 30 fps for VMD.

## 5. Footage check (local only)

Nothing from the footage is in the repo or on this branch: no frames, no copies. Frames were cut to a scratch folder and viewed locally. Times are mm:ss in `04_story_quest_full/video.mp4` unless stated. Source facts from ffprobe: story quest 1280x536, 60 fps, 64 min 44 s (cinematic crop); idle showcase 1280x720, 60 fps, 55.3 s; Bilibili video BV1zutz6mEcT 1920x1080, 60 fps, 118.9 s.

Standard I judged against: GVHMR/ExMR need the whole body in frame, a person at least roughly 250 px tall, ideally 3 s or more of continuous shot, and a steady camera or at least a camera whose rotation can be estimated (ExMR `-s` for static). Short cuts reset tracking.

### Walk

Walk candidate 1, **43:01.6 to 43:05.3 (about 3.7 s, one shot)** is the best in the folder:
- Back view, walking away from the camera along a flat paved plaza, full body, head to feet in frame the whole time, figure about 350 px tall.
- Camera essentially **static** (background fixed across the 3.7 s). Good for `-s`.
- Occlusion: from behind, her skirt Tails and long hair hang behind her hips and cover the back of the thighs; knees to ankles are visible between and below them. Cloth moves with her stride and flares at the sides.
- Rhythm: about 6 steps at the 0.55 to 0.6 s per step measured in SUMMARY.md, so about 3 strides. Enough for one clean loop cycle, thin for two. Starts from black (fade-in at about 43:01.4), so the first step may have no history.
- Ends on a hard cut to a feet-only close-up of the same walk (43:05.4 to 43:08, shoes and shins only, no body above the knee), then a cut to a high-angle wide.

Walk candidate 2, **43:13.7 to 43:15.7 (about 2 s)**:
- Front view, walking toward the camera at the ground-level shot SUMMARY.md points at. The camera tilts and dollies, so the figure grows and her head is cropped out of frame for the first ~0.8 s; she is fully visible only about 1.2 s (about 2 steps). Too short, and the camera moves. The front view is better for the legs (skirt split at the front shows both legs), but it is the weaker clip.

Other walks seen, not as good:
- Cutscene 03, 0:02.0 to 0:04.5: walks away down a corridor carpet, static camera, 1920x1080, about 2.5 s, small figure and then a cut. Back view, Tails over the legs again.
- 44:46.9 to 44:49.5: side-on walk past other characters with a tracking camera; a character walks in front of her at about 44:49.7. Tracked, partly occluded, about 2.5 s.
- 17:22 to 17:27 (walks out of frame right) and 50:48 to 50:53 (walks along a sofa): listed in the analysis notes, **not inspected**.

Verdict: **marginal**. No uninterrupted walk longer than about 3.7 s exists in the folder. Candidate 1 gives one usable stride cycle. Run it first (cheap, minutes), judge by eye, and keep text-to-motion ("a person walks forward, relaxed pace, small steps") as the fallback already named in #10. Caveat: this is a cinematic shot, and the game animation of her walk may be stylised, so a monocular model may flatten it (narrow steps near one line, little arm swing are exactly what the model regresses poorly).

### Character-screen rest pose and Fringe tidy (`05_idle_showcase_zhou_game/video.mp4`)

- Rest pose: 0 to about 7 s, front view, static camera, fully visible, figure about 550 px tall on a 720 px frame, feet together, no occlusion of the legs (skirt open at the front, Tails behind and to the sides). The pose breathes on a 2 s loop (IDLE_SUMMARY.md). Uniform dark blue backdrop, strong contrast against pale clothing. **Usable.** Because it is a near-static pose, the output is mostly the standing pose and the breathing is too small for a monocular model to recover (head moves 0.2 to 0.3 percent of her height); breathing stays an agent-written overlay as #10 already says.
- Fringe tidy, 37.75 to 40.5 s (2.75 s): static camera, 3/4 front view, figure about 500 px tall, **one hand raised to the face** (fingertips at the fringe and cheek), the other hand holding a hand fan or mirror at shoulder height. The mirror idle begins here, so this window is the mirror idle, not an empty-handed tidy; "bare hand" in the ticket holds for the tidying hand only. The tidying hand is about 25 to 35 px across, its fingers are seen against her face and hair, so finger joints will be uncertain (HaMeR works on crops this size but struggles on self-occlusion). 2.75 s covers raise, touch and lower. **Usable for body and wrist, weak for fingers.** Plan to land the hand on the Fringe in a scripted pass (as #10 says) and take only the gesture timing from the model.
- Both are 720p H.264 with UI text overlay at the top and right of frame; the figure does not overlap the text, so no masking needed.

### Seated pose in the game world (BV1zutz6mEcT, 1:41 to 1:46.5)

- Front view, she sits upright in the centre of a theatre sofa, knees together, hands clasped at the waist (agrees with IDLE_SUMMARY.md). 1920x1080 at 60 fps, about 5.5 s total.
- **1:41.0 to about 1:43.3 wide shot**: full body including shoes, near-static camera; figure about 250 to 300 px tall in the wide frame. About 2.3 s of the usable stretch.
- **1:43.5 to 1:46.3**: the camera pushes in, the figure grows, and the lower legs and feet leave the frame at the bottom while a hard-subbed caption overlays the lower torso.
- Occlusion: the sofa back sits behind her torso and arms but not in front of her; her Tails and hair hang down the front of the seat and over the knees. The legs are partly behind the hair tips. A Bilibili watermark and subtitles sit at top-right and bottom, not on her.
- Caveat: **hard-burned subtitles and a creator watermark** are in the frame; harmless to pose estimation but this clip is lower resolution and was re-encoded (a Bilibili stream, 480p copy also stored); use the 1080p file.
- Verdict: **usable as a held pose reference**, not as motion. The best path is a single stable frame or the 2.3 s wide stretch through ExMR (static camera flag) and then reading the sitting-pose joint angles for Seated Rest, rather than expecting any movement. Another still of her seated is in the story quest per IDLE_SUMMARY.md, **not inspected here**. For Sit down and Get up, the transition clips come from text-to-motion; this pose is the target they should end on.

Frame-level checks I did: contact sheets at 4 fps, 2 fps and 0.7 fps, and full-resolution stills at 43:02.5, 43:14.25 and 43:15.25. I did not compute camera motion numerically; "static" and "tilting" are by eye across frames.

## 6. What remains unverified

- Whether ExMR actually runs on an RTX 5090 with the pinned environment. The repo tested a 4090 and lists sm_120 in its build list; a third-party app measured a 5090, in its own runtime.
- Whether HY-Motion-1.0 runs on Blackwell after replacing torch 2.5.1, and whether its fingers carry real motion.
- Kimodo-SMPLX licence text, whether it generates fingers, and its torch pin.
- FlowHMR weights licence text beyond "non-commercial educational, research and non-profit"; CameraHMR licence; WHAM's weights terms.
- Whether the Toyxyz retargeter can be called without the UI from `blender --background`; whether it behaves on her specific PMX (603 bones, `D` leg chain); my Route B formula and bone map are from knowledge, not tested on Blender 5.2.
- Her PMX's exact finger bone names.
- The owner's location (HY-Motion territory) and OS (WSL2, native Windows or Linux).
- Whether any monocular model reproduces her stylised walk well enough; and the 17:22 and 50:48 walks, the story-quest seated moments, which were not inspected.
- The CRISP-vs-WHAM comparison and DanceHMR (search snippets only).

## Sources

- https://github.com/twehrbein/ExMR (README.md, docs/INSTALL.md, docs/OUTPUTS.md, LICENSE) and https://huggingface.co/twehrbein/ExMR
- https://github.com/zju3dv/GVHMR (docs/INSTALL.md, requirements.txt, LICENSE, issue 88)
- https://github.com/yohanshin/WHAM (README.md, docs/INSTALL.md)
- https://github.com/pixelite1201/CameraHMR (ReadMe.md)
- https://github.com/flowhmr/flowhmr (README.md, docs/install.md, docs/inference.md) and https://huggingface.co/fafsaf1/flowhmr-0.46B
- https://github.com/Tencent-Hunyuan/HY-Motion-1.0 (README.md, License.txt, requirements.txt, hymotion/utils/smplh2woodfbx.py, ckpts/README.md)
- https://github.com/nv-tlabs/kimodo (README.md)
- https://github.com/NVlabs/GEM-X and https://github.com/NVlabs/GENMO (README.md)
- https://github.com/EricGuo5513/momask-codes, https://github.com/GuyTevet/motion-diffusion-model, https://github.com/OpenMotionLab/MotionGPT (README.md)
- https://github.com/MMD-Blender/blender_mmd_tools (README.md)
- https://github.com/toyxyz/toyxyz-blender-retargeter (README.md, docs/USER_GUIDE.md)
- https://github.com/toyxyz/toyxyz_RGBMocap (README.md, docs/CLI.md, docs/USER_GUIDE.md, docs/models/EXMR.md, docs/models/GVHMR.md)
- https://smpl-x.is.tue.mpg.de/modellicense.html
