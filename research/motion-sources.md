# Where can sit, idle and walk motions come from?

Research for issue #4 (wayfinder map, issue #1). Facts only; the choice is made in another ticket.
Researched 2026-11-30.

Need: seated idle on a chair, standing idle, walk loop, sit-down and stand-up transitions, ideally a couple of cute idle variations. Character is an MMD `.pmx` with a standard MMD skeleton (Japanese bone names, IK legs) and no animations. Runtime code is C#; engine not chosen (Unity, Godot .NET, Stride, native .NET). Blender is available for offline work. Personal, non-distributed use on one machine.

Legend for evidence: **[read]** = I read the page or file itself. **[snippet]** = only seen in a search-result excerpt, not opened. **[background]** = general knowledge, not backed by a source I read. **[estimate]** = my own judgement.

## Short answer

Four sources can produce all five needed motions. Nothing I found blocks personal, non-distributed use, but each source has its own terms (VMD terms are per file, so they must be read per file) and its own friction.

| Source | Format into pipeline | Retargeting effort onto the MMD skeleton | Loop quality | Personal non-distributed use |
|---|---|---|---|---|
| MMD `.vmd` motions (Japanese creator sites) | `.vmd`, authored for the MMD skeleton | None for bones with standard names (Blender `mmd_tools` binds by bone name). Chair height and foot placement may need hand fixes. | Varies per file. Some are explicitly not loops. Must check each. | Per-creator terms. Typical free terms allow use and modification, ask for credit, forbid resale. No single licence. |
| Mixamo (Adobe) | FBX on the Mixamo skeleton | Real: Blender retarget add-on, Blender 5.0+, MMD preset exists. Leg IK and the MMD A-pose cause fixes. | Walk and idle clips are loop-friendly by design [background]; confirm per clip. | Allowed free, including personal use, per Adobe FAQ. Raw files may not be redistributed. |
| Humanoid-standard route (Unity Humanoid, VRM, VRMA) | FBX with Humanoid avatar, or `.vrm` + `.vrma` | One-time model conversion (T-pose, bone mapping), then stock clips apply with little per-clip work | Depends on the stock clip | MIT for UniVRM; Unity and VRM-spec terms for the rest; clip licence is per clip. |
| Hand-keyed in Blender | Blender action, baked to glTF/FBX | None (keyed directly on the model's own rig) | Full control | Fully yours. |

Chair-and-sit clips are the weak spot for every stock library. They assume a chair of some height, so expect to adjust Center/Groove height for the actual chair in the scene.

## 1. MMD `.vmd` motions

### What they are and where they are found
- `.vmd` is the MikuMikuDance motion format: bone and morph keyframes keyed to MMD bone names, plus optional camera tracks. It is authored for the MMD skeleton, so applying it to a PMX with standard bone names needs no retargeting [background].
- Distribution venues named in search results [snippet]: BowlRoll (file host), BOOTH (shop, free and paid), Niconico video pages plus Niconi Commons and Niconi Solid ("MMDモーション配布あり" tag), and the VPVP wiki motion lists (daily-life, walk, sit categories).
- Concrete examples found, none downloaded or licence-checked by me:
  - A free sit motion on BowlRoll, posted 2021-12-05, 10.66 KB zip. I opened the page; it shows no terms text, only a comments box [read]. https://bowlroll.net/file/267453
  - A chair-sit motion, 2015, on Niconico, made with the semi-standard bone set, hosted on BowlRoll [snippet]. https://www.nicovideo.jp/watch/sm25902256
  - A walk motion on Niconi Commons (an add-on to a motion pack) and a "全親移動" (all-parents locomotion) walk/run motion [snippet]. https://commons.nicovideo.jp/works/sm30621689 and https://commons.nicovideo.jp/works/sm42567967 (the first page loaded but showed no terms text to me [read]).
  - A waiting-pose pack ("待機モーションパック") on Niconico [snippet]. https://www.nicovideo.jp/watch/sm37601286
  - A VPVP wiki table of daily-life motion data, listing required bones per pack, for example walk sets and run sets with counts. The wiki returned HTTP 403 to my fetch, so I saw it only in a search excerpt [snippet]. https://w.atwiki.jp/vpvpwiki/pages/389.html
  - A "general-purpose motion collection" described as four ~10-second walk motions that are explicitly no-loop and need only the standard bones plus 上半身2 [snippet]. https://sub-nicoapple.ssl-lolipop.jp/seiga/5938332
- No single pack I found covers idle, walk, sit-down, seated idle and stand-up together [snippet]. Expect to assemble from several authors.

### Terms
- There is no common licence. Each creator sets terms on their own page or readme. Wikipedia's MikuMikuDance article states the same principle: independently released models, motions and scenery may be subject to their creators' own rules [snippet]. https://wikipedia.com/wiki/MikuMikuDance
- Example terms seen on BOOTH listings [snippet] (not exhaustive, not the files I would use):
  - Use in MMD/MMM/VRM Live Viewer, modification and posting allowed, credit asked when used as material. https://booth.pm/ja/items/5997798
  - Credit the author and link the product page; Niconico parent-registration asked. https://booth.pm/ja/items/4982021
  - Redistribution after modification allowed, resale and commercial use not.
- Practical reading: free everyday-motion packs are usually fine for private use. Check each readme. Some terms ban redistribution of the raw file. **This repo is public**, so do not commit third-party `.vmd` files, only keep them locally.
- Dance motions often carry music and lip data with separate rights holders [snippet]. Everyday motions are less affected, but read the page.

### Loading in Blender with MMD Tools
- MMD Tools extension: version 4.5.14 published 2026-09-02, requires Blender 4.2 LTS or newer, GPL-3.0-or-later, imports/exports `.pmx`, `.pmd`, `.vmd`, `.vpd` [read]. https://extensions.blender.org/add-ons/mmd-tools/
- The GitHub README lists Blender 4.2 to 5.2 supported by v4.x on `main`; Blender 3.6 on a legacy branch, no longer maintained [read]. https://github.com/MMD-Blender/blender_mmd_tools
- Import procedure from the project wiki (older documentation, but the options still match the extension) [read]: select the model's root object, Import Motion, pick the `.vmd`. Options: Scale (use the same as the model import), Margin (empty frames before the first key so physics can settle), Bone Map (Renamed Bones / PMX / Blender names), Treat Current Pose as Rest Pose (useful for T-pose motion on an A-pose model), Mirror Motion, Update Scene Settings (sets 30 fps and fits the frame range). https://github.com/powroupi/blender_mmd_tools/wiki/Documentation
- Known limits [read]: only morphs with matching shape keys are keyed; Blender uses its own IK solver, so leg and arm poses differ from MMD's, "especially for legs and arms". The project suggests MMDBridge to use MMD's native solver. So expect to inspect feet and knees after import.
- Not verified: that VMD import specifically works in Blender 5.x. The extension and README claim 5.x compatibility but I found no 5.x-specific confirmation of VMD import, only the compatibility range.

### Baking to glTF/FBX
- Blender's glTF 2.0 exporter exports actions, and several actions stashed on NLA tracks become several glTF animations in one file (named by the NLA track) [read, from the Blender 3.2 manual; current manual returned HTTP 403/404 to my fetches so wording may have changed]. https://docs.blender.org/manual/en/3.2/addons/import_export/scene_gltf2.html
- Forum and bug-tracker snippets say bone animation can break unless sampling is on ("Always Sample Animations") and that non-deform bones can still deform; see glTF-Blender-IO issue 260 [snippet]. I did not verify current option names in the Blender 5.x exporter.
- MMD rigs contain IK bones, "append rotation" helper bones and rigid-body bones. The usual approach is to bake the pose to deform bones only before export [background]. Whether a clean bake survives the exporter for this specific model is untested.
- Result is FK bone rotation/translation keys, which any engine can play.

### Engine paths that read VMD directly
- **Unity MMD Tools** (Candidum Games, package listed free on the Asset Store, v0.5.0, latest release 2026-07-10; Unity 6000.3, 2023.x, 2022.3) imports PMX by drag-and-drop and converts VMD to AnimationClip [read]. https://assetstore.unity.com/packages/package/9648399
  - Source repo: MIT, Unity 2022.3+, built-in or URP. Converts VMD either "runtime-solved" (sparse curves plus IK toggles) or baked to FK, can bake physics, builds an optional humanoid Avatar. Does not say whether clips are humanoid or generic [read]. https://github.com/CandidumGames/UnityMMDTools
  - **macOS caveat [read]:** prebuilt native binaries ship for Windows x64, Android arm64 and Web/WASM only. macOS is on the TODO list. On other platforms "you can still import models and convert motion without physics solving", or compile the plugin yourself. A desktop companion on macOS would lose live hair/skirt physics unless the plugin is built locally.
- **Godot-MMD** (sselecirPyM): PMX + VMD import, Bullet physics via a pure-C# NuGet package, Godot 4.4+ .NET edition, .NET SDK 8+, MIT [read]. https://github.com/sselecirPyM/Godot-MMD
  - VMD becomes a `VMDResource` assigned in the Inspector. Models and animations are "evaluated at runtime rather than converted into standard Godot animation/physics nodes", so Godot AnimationPlayer and AnimationTree do not drive it. The README says it is "intended mainly for rendering and video recording" and may not suit real-time gameplay. No release dates visible. macOS use not stated either way.
- **VMDMotionGD**: Godot 3.x only, GDScript, MIT, for VRM humanoids; the 4.0 port is unchecked in its roadmap [read]. Not usable on Godot 4. https://github.com/EIRTeam/VMDMotionGD/
- **mmd-anim** (Rust, MIT): loads PMX/VMD, evaluates skinning matrices, morph weights and IK per frame; exposes a C ABI, WASM and Python; "evaluation stage", APIs not frozen [read]. A .NET host could call it via P/Invoke; I found no sample doing that. https://github.com/yohawing/mmd-anim
- **Stride / plain .NET:** only a PMX parser (PMXParser on NuGet, no rendering and no VMD mentioned) turned up [snippet]. I found no VMD-capable Stride or .NET library. Baking in Blender is the realistic route for these engines.
- Third-party VMD-to-Unity-Humanoid tools exist on BOOTH ("MMD Humanoid Bridge", "VMDAnimMapper") [snippet only]; terms, prices and Unity 6 support unchecked.

### Effort and loop quality
- Effort once a good VMD is found: import, check feet/IK, adjust height, bake, export: roughly an hour per clip after the first one [estimate].
- Loops: authors rarely guarantee them. Make a loop by matching first and last frames, or crossfade [estimate]. Look for "ループ" in the description.
- Style: most free everyday motions are tuned to Miku-like proportions; the "cute" idle sets (e.g. the waiting-pose pack above) are the closest match to the brief.

## 2. Mixamo (Adobe)

### Availability and terms
- Free with an Adobe ID, no Creative Cloud subscription. Not available for Enterprise or Federated IDs or for China country codes. "You can use both characters and animations royalty free for personal, commercial, and non-profit projects" [read; Adobe help page last updated 2021-09-14]. https://helpx.adobe.com/creative-cloud/faq/mixamo-faq.html
- Adobe-hosted community FAQ (posted 2022-09-29) says the one thing not allowed is distributing the raw character and animation files; no giving files to customers or non-team members; no engine asset packs or stock-site packs that ship raw files; no free distribution of raw files; and the one research exclusion is training machine-learning models [read]. https://community.adobe.com/t5/mixamo-discussions/mixamo-faq-licensing-royalties-ownership-eula-and-tos/td-p/13234775
  - A reply dated 2026-11-08 on that thread says "no rules are changed till now", but it is from a community member, not Adobe [read].
  - Personal use is not discussed by name, but personal projects are listed on the help page [read].
- **Public repo caution:** the raw FBX clips must not be committed to this public repo. Keep them local, or commit only baked animation in a form you are comfortable calling a derivative. Whether baked clips count as "raw files" is not answered by Adobe [unverified].
- Status: no shutdown announcement found. Adobe help pages still describe it as current. A mid-2025 forum report claimed Mixamo moves to another app and would no longer be supported, secondhand and unconfirmed [snippet]. A thread was still active in September-November 2026 [read]. Treat availability as likely but not guaranteed.

### Does it accept an MMD-rigged character?
- Upload formats: FBX, OBJ, ZIP (OBJ + MTL + textures). Turn on "embed media" for FBX [read; same Adobe help set, last updated 2021-09-14]. https://helpx.adobe.com/creative-cloud/help/mixamo-rigging-animation.html
- The auto-rigger needs a clean bipedal humanoid in a neutral pose, centred at the origin, no helper objects, no gaps between parts, no large extras (wings, tails, "large hair and clothing items may not work") [read]. Anime hair, skirts and ribbons are likely to trip this. You can place wrist, elbow, knee and groin markers by hand [read].
- Uploading an already-rigged FBX: "Rigged characters will have their skeleton automatically mapped to the Mixamo system" [read]. Whether that mapping recognises MMD's Japanese bone names, or the センター/上半身/下半身 spine layout, is **not documented and I could not verify**. [estimate] Expect failure or a poor mapping and plan for the Blender route below instead.
- Practical Mixamo options therefore: (a) upload a stripped body-only mesh to auto-rig, download clips on the Mixamo skeleton, and retarget in Blender to the real MMD armature; or (b) skip rigging and just download clips for a Mixamo stock character, and retarget. Both end in Blender.
- Download formats, "in place" option and loop behaviour: my fetches of the animation-download help page showed only "speed and arm spacing" settings, not formats [read]. FBX and an in-place option are widely known [background] but not confirmed by the pages I read.

### Retargeting route onto an MMD skeleton in Blender
- **Retarget** add-on (KBS-DEV, a fork of Expy Kit and Animaide): Blender 5.0 and newer only, GPL-3.0-or-later, "many presets (Mixamo, Unreal, Vroid, MMD, Daz, Auto Rig Pro etc...)", user presets possible [read]. Latest listed 6.0.1 (6.0.0 released 2026-11-28; 5.2.0 2026-08-23) [read]. https://extensions.blender.org/add-ons/retarget/ and https://extensions.blender.org/add-ons/retarget/versions/
  - Features include bind/unbind to the active armature, bake constrained actions, fit height, apply as rest pose, and a foot-slide "Stabilize" function (added 6.0.0) [read].
  - An MMD preset was added in a release dated 2026-02-22 [snippet]. A reviewer reported it stopped working in Blender 5.1 and the author said they would look; another post says the author uses 5.1 fine [snippet]. Current 5.1+ status unverified.
  - The FAQ says the Expy Kit preset needs a manual edit to work [read]. https://github.com/KBSBAUDRICE/Retarget
  - Not verified: any end-to-end Mixamo to MMD-PMX result with this add-on on a real PMX.
- **QuickMO** (paid, $35, 12 months of updates, Blender 4.3 to 5.2): takes Mixamo, MMD/VMD, Unreal and other mocap **onto Rigify or RIG2U5 rigs** [read]. https://superhivemarket.com/products/quickmo
  - Target direction is Rigify, not an MMD armature, so it does not by itself solve Mixamo to MMD. Legs are retargeted as FK, so floating feet can result with different leg proportions [read]. MMD profile is in the full version only [read].
- **Rokoko, Auto-Rig Pro:** I found no current source for their Blender 5 status or an MMD target. Unverified.
- **Mixaify** (free): Mixamo to Rigify only, Blender 5+ [snippet].
- Blender 5.0 added no built-in retargeting that I could find in the release notes search; 5.0 removed the legacy Action API [snippet]. https://developer.blender.org/docs/release_notes/5.0/animation_rigging/ (not opened; the 5.2 notes page returned 403).
- Manual alternative: copy-rotation constraints from the Mixamo armature to MMD bones, then bake [background]. MMD's A-pose and Mixamo's T-pose differ at the shoulders, which is the main cause of arm clipping [background].

### Effort and loop quality
- First clip: about a day of learning plus fixes; later clips about 1 to 2 hours each [estimate]. Leg IK needs a baked FK-to-IK step [background].
- Mixamo walk and idle clips are generally loop-friendly and have an "in place" toggle [background, unverified from Adobe pages]. Sit-down and stand-up clips exist in the library [background]; I did not enumerate them.
- Style: Mixamo clips are realistic adult motion; they read less "cute" on an anime proportioned model [estimate].

## 3. Convert the model to a humanoid standard

### Unity Humanoid
- Humanoid needs at least 15 bones loosely matching a human skeleton; the model must be in a T-pose when configured; steps are Rig tab, Humanoid, Create From This Model, Configure, Mapping (Clear, Automap, Enforce T-Pose), then drag bones manually where red [read]. https://docs.unity.com/en-us/engine/current/manual/assets-and-media/asset-types/models/importing/configuringthe-avatar
- Unity's own wording: name bones to reflect body parts; "Hip" ambiguity is why the centre bone needs checking [read/snippet]. For MMD, mapping センター/上半身/下半身 to Hips/Spine by hand is expected [estimate; no source discusses PMX mapping].
- Retargeting then works between any two configured Humanoid avatars; the target model must be in a T-stance during configuration [read]. https://docs.unity.com/en-us/engine/current/manual/animation-section/animation-mecanim/avatar-creationand-setup/retargeting
- Path: PMX to Blender (mmd_tools) to FBX (or Unity MMD Tools' optional humanoid avatar) to Unity, mark Humanoid. After that any stock Humanoid clip (Mixamo FBX, asset-store packs) plays through the Animator with no per-clip work.
- Cost: MMD models are A-pose. Enforcing T-pose can distort shoulders, and hair/skirt bones sit outside Humanoid and need their own handling [estimate]. Humanoid retargeting is muscle-space, so foot placement and sit height still need tuning.
- Unity Humanoid clips cannot be converted back from Generic or Legacy (stated for one BOOTH converter) [snippet].

### VRM humanoid and VRMA
- VRM 1.0 humanoid: required bones are hips, spine, head, both upper/lower legs and feet, both upper/lower arms and hands; chest, upperChest, neck, shoulders, toes, eyes, jaw optional [read]. https://github.com/vrm-c/vrm-specification/blob/master/specification/VRMC_vrm-1.0/humanoid.md
- VRMA (`VRMC_vrm_animation` 1.0): glTF extension for animation-only files, status Complete. Humanoid bones, expressions and look-at; only the Hips bone may carry translation, no scale on humanoid bones; the rest pose must be the VRM T-pose; suggests 30 fps; recommends Unity-Humanoid-style retargeting, or plain FK transfer if that is hard [read]. https://github.com/vrm-c/vrm-specification/tree/master/specification/VRMC_vrm_animation-1.0 (the spec page states no licence).
- Blender: VRM Add-on for Blender 4.10.5 (2026-11-11) adds Blender 5.3 support, dual MIT/GPL-3.0, has a VRM Animation tutorial, and the extension page lists the Animation category [read]. https://extensions.blender.org/add-ons/vrm/ and https://github.com/saturday06/VRM-Addon-for-Blender
  - A reviewer says some versions did not work with 5.0 [read, review text]; fixed per the listing now. Exact VRMA import/export steps: I could not open the tutorial page (404 on the URLs I tried), so detail is **unverified**.
- PMX to VRM: one forum user reported importing PMX with mmd_tools and exporting VRM "without extra steps" [snippet]; guides say a T-pose is needed and physics/rigid bodies do not carry over [snippet]. https://blenderartists.org/t/issues-converting-mmd-to-vrm-in-blender-3-6-for-mate-engine/1640327
- **Unity:** UniVRM (MIT) lists VRM-Animation (`.vrma`) as supported, runtime and editor import; latest needs Unity 2022.3 LTS or newer [read]. https://github.com/vrm-c/UniVRM Unity 6 not named, wording implies it works.
- **Godot:** V-Sekai godot-vrm (GDScript) imports and exports VRM, **but its README lists `VRMC_vrm_animation` as "Not yet implemented"** [read]; version as of my fetch, not dated. https://github.com/V-Sekai/godot-vrm Godot C# support not mentioned. A maintained fork exists but I could not tell if it handles VRMA [snippet].
- **Stride/.NET:** no VRM/VRMA loader found. glTF-based `.vrma` is parseable by hand, but nothing exists to cite.
- Prior art: Desktop Homunculus, a desktop-mascot project, uses Blender + VRM Add-on to author `.vrma` clips and plays them via its own runtime; it is Rust/TypeScript, not C# [read]. https://not-elm.github.io/desktop-homunculus/mod-development/asset-preparation/create-vrma
- Stock VRMA clips: VRoid's shop on BOOTH gives 7 free `.vrma` files (greeting, peace sign, etc., meant for photo-booth poses), and many paid VRMA packs exist [snippet]. https://vroid.com/en/news/6HozzBIV0KkcKf9dc1fZGW None of the free ones I saw are sit or walk. Licence of each pack is per pack.
- Effort: one-time model conversion (T-pose fix, bone naming, VRM metadata) could be half a day to a day [estimate]. Per clip afterward: near zero in engines that load VRMA. VRMA's FK-only transfer is a quality limit when proportions differ.
- Loop quality and licence: per clip.

## 4. Engine-side retargeting

- **Unity:** Humanoid retargeting described above; `Copy From Other Avatar` reuses an avatar between models with the same bone structure [read]. Requires a configured Avatar on each model.
- **Godot 4:** Retargeting uses a `BoneMap` and `SkeletonProfile` (preset `SkeletonProfileHumanoid`, T-pose, +Z facing) in the advanced scene import dialog. Auto-mapping uses name pattern matching and "common English names work best", so Japanese MMD names will need manual mapping [read]. https://docs.godotengine.org/en/stable/tutorials/assets_pipeline/retargeting_3d_skeletons.html
  - Rest Fixer options: Overwrite Axis ("the most important"), Fix Silhouette (mainly for A-pose; "cannot fix silhouettes which are too different", "may not work for fixing bone roll"), Normalize Position Tracks (scales by Hips height, to cut foot slip). Remove Tracks options for libraries [read].
  - Limits [read]: Overwrite Axis can give "horrible results" if the original rest matters (Realtime Retarget Module is the alternative); foot fixes for A-pose models may need a `filter` array, bent knees may need `base_height_adjustment`. The page does not discuss MMD or non-humanoid rigs.
  - A glTF file can be imported as an AnimationLibrary instead of a scene [read]. https://docs.godotengine.org/en/stable/tutorials/assets_pipeline/importing_3d_scenes/import_configuration.html The page does not document a loop-mode suffix, so how to flag loops on import is unverified.
- **Stride and native .NET:** I found no engine-side humanoid retargeting for either. Retargeting would have to be done offline in Blender.

## 5. Hand-keying a small set in Blender

- Keyed directly on the model's own armature, so no retargeting and no foreign licence. The MMD rig has IK legs and many helper bones; key IK controls and leave helper bones alone, then bake [background].
- Minimum set for the brief: standing idle (breathing loop), seated idle (breathing, head tilt), walk loop, sit-down, stand-up. Cute variations: two or three extra idles (look around, stretch, small wave) [estimate].
- Realistic effort for a person comfortable with Blender posing but not a trained animator [estimate; not from a source]:
  - Standing idle loop, subtle: 2 to 4 hours.
  - Seated idle loop: 2 to 4 hours (chair contact and leg IK).
  - Walk loop (24 to 32 frames, planted feet, hip sway): 1 to 2 days to look good on a short-skirt anime character.
  - Sit-down and stand-up: 0.5 to 1 day each, since they must meet the chair at a fixed height.
  - Each extra idle variation: 2 to 4 hours.
  - Total: about 4 to 7 working days for the full set; a rougher "good enough" pass could be 2 to 3 days. Larger if prior animation experience is none.
- Loop quality: best, because first and last frames are matched by design (Cycles F-curve modifier or copied keys) [background].
- Hybrid is cheaper: take a walk or sit from Mixamo or VMD, retarget it, then hand-fix the contacts in Blender [estimate].
- Licence: yours. No extra licence considerations beyond Blender's (GPL output is not encumbered) [background].

## 6. Cross-cutting facts and constraints

- **Blender versions (as of 2026-11-30):** MMD Tools 4.5.14 (Blender 4.2+, README up to 5.2), VRM Add-on 4.10.5 (Blender 5.3 support), Retarget 6.0.1 (Blender 5.0+) [read]. Which Blender is installed is unknown to me, so check that it covers 5.0+ for the Retarget add-on.
- **VMD does not cover everything:** bone morphs and non-vertex morphs in VMD may not import (Blender shape keys only) [read]. Facial motions may be dropped.
- **Public repo:** third-party `.vmd` and Mixamo FBX clips should stay out of version control. Keep a local `assets/` folder in `.gitignore`, or commit only hand-made clips. [estimate / policy suggestion]
- **macOS:** Unity MMD Tools' native Bullet solver is not prebuilt for macOS [read]. Godot-MMD uses a pure-C# Bullet port [read], which helps cross-platform use but was not checked on macOS. Baking to glTF/FBX avoids both issues; physics for hair then moves to the engine's own spring-bone or physics system (separate ticket).
- **Chair interaction:** all stock sit clips are authored against some seat height. Adjusting hip height per clip in Blender is simple; adjusting at runtime across engines is not.

## 7. What I could not verify

- Current Mixamo availability and the current Adobe Terms of Use text: Adobe help pages are dated 2021-09-14, the community FAQ 2022-09-29; Adobe's main terms page was not read. Whether baked Mixamo animation counts as "raw files": not answered by Adobe.
- Mixamo animation download format list, "in place" toggle and loop behaviour: not on the pages I could read.
- Whether Mixamo's rigged-FBX auto-mapping accepts MMD Japanese bone names: no documentation found.
- That `mmd_tools` VMD import works on Blender 5.x: only compatibility claims found, no test report.
- Retarget add-on's MMD preset against a real PMX, and its Blender 5.1+ behaviour: conflicting snippets.
- Current Blender glTF exporter option names in 5.x: current manual returned 403/404, older 3.2 manual read.
- VRM Add-on tutorial text for VRMA import/export: URL returned 404 to me.
- godot-vrm VRMA support today (README read is undated); the fork's status; any Godot C#-friendly VRMA loader.
- Unity MMD Tools: whether its clips drive Humanoid avatars; whether it builds on Unity 6.3 on macOS (native plugin source available).
- Godot-MMD: release dates, macOS operation, suitability for a real-time overlay.
- Licence terms of any specific `.vmd` file (BowlRoll and Niconi Commons pages showed no terms text to me). The VPVP wiki and Adobe help pages blocked automated fetching or returned only partial text, so excerpts marked [snippet] are secondhand.
- Hand-keying and retargeting time estimates: mine, with no benchmark source.

## Sources

Read directly:
- MMD Tools extension: https://extensions.blender.org/add-ons/mmd-tools/
- MMD Tools repo: https://github.com/MMD-Blender/blender_mmd_tools
- MMD Tools wiki (older): https://github.com/powroupi/blender_mmd_tools/wiki/Documentation
- Unity MMD Tools listing and repo: https://assetstore.unity.com/packages/package/9648399 , https://github.com/CandidumGames/UnityMMDTools
- Godot-MMD: https://github.com/sselecirPyM/Godot-MMD
- VMDMotionGD: https://github.com/EIRTeam/VMDMotionGD/
- mmd-anim: https://github.com/yohawing/mmd-anim
- Adobe Mixamo FAQ, rigging help, animate help: https://helpx.adobe.com/creative-cloud/faq/mixamo-faq.html , https://helpx.adobe.com/creative-cloud/help/mixamo-rigging-animation.html , https://helpx.adobe.com/creative-cloud/help/animate-characters-mixamo.html
- Adobe community licensing FAQ: https://community.adobe.com/t5/mixamo-discussions/mixamo-faq-licensing-royalties-ownership-eula-and-tos/td-p/13234775
- Retarget add-on: https://extensions.blender.org/add-ons/retarget/ , https://extensions.blender.org/add-ons/retarget/versions/ , https://github.com/KBSBAUDRICE/Retarget
- QuickMO: https://superhivemarket.com/products/quickmo
- Blender VMD Retargeting (VMD onto Daz/CC characters): https://github.com/butaixianran/Blender-Vmd-Retargeting
- VRM Add-on: https://extensions.blender.org/add-ons/vrm/ , https://github.com/saturday06/VRM-Addon-for-Blender
- VRM humanoid spec and VRMA spec: https://github.com/vrm-c/vrm-specification/blob/master/specification/VRMC_vrm-1.0/humanoid.md , https://github.com/vrm-c/vrm-specification/tree/master/specification/VRMC_vrm_animation-1.0
- UniVRM: https://github.com/vrm-c/UniVRM
- godot-vrm: https://github.com/V-Sekai/godot-vrm
- Desktop Homunculus VRMA authoring: https://not-elm.github.io/desktop-homunculus/mod-development/asset-preparation/create-vrma
- Unity avatar configuration and retargeting: https://docs.unity.com/en-us/engine/current/manual/assets-and-media/asset-types/models/importing/configuringthe-avatar , https://docs.unity.com/en-us/engine/current/manual/animation-section/animation-mecanim/avatar-creationand-setup/retargeting
- Godot retargeting and import docs: https://docs.godotengine.org/en/stable/tutorials/assets_pipeline/retargeting_3d_skeletons.html , https://docs.godotengine.org/en/stable/tutorials/assets_pipeline/importing_3d_scenes/import_configuration.html
- Blender 3.2 glTF manual: https://docs.blender.org/manual/en/3.2/addons/import_export/scene_gltf2.html
- BowlRoll sit motion page: https://bowlroll.net/file/267453

Search snippets only (not opened or blocked): Niconico, Niconi Commons, VPVP wiki and BOOTH pages listed above; Blender 5.0 and 5.2 animation release notes; Wikipedia MikuMikuDance; VRoid news; MMD to VRM forum thread; PMXParser on NuGet.
