# How does the PMX model get into each candidate engine?

Research for issue #3. Facts only; no engine choice is made here. Date of research: 2026-11-30. Target: macOS 15, Apple Silicon, runtime code in C#.

The real model was never touched (third-party, git-ignored). Everything marked "tested" below was run on a small synthetic MMD model I built in Blender (one sphere, one material with base/sphere/toon textures, three shape keys, a handful of MMD-named bones), not on the real PMX.

Evidence labels used throughout:

- **tested**: I ran it on this machine (Blender 5.2.2 LTS, macOS arm64, MMD Tools 4.5.14, VRM add-on 4.10.5, synthetic model).
- **source**: read from the tool's own source code, spec or docs.
- **unverified**: could not be checked; stated plainly.

## 1. Short answer

There are only three real pipelines. Everything else is a variant or a long shot.

| Path | Output | Engines that load it | Verdict |
|---|---|---|---|
| A. Blender + MMD Tools, then glTF or FBX | plain skinned mesh with shape keys | all four (Unity via FBX or a glTF package; Godot glTF/FBX; Stride FBX/glTF; native via glTF library) | Works, but materials, IK, append bones and physics are all lost or must be rebuilt by hand. |
| B. Blender + MMD Tools, then VRM 1.0 (VRM add-on) | glTF plus humanoid, expressions, MToon, spring bones | Unity (UniVRM), Godot (godot-vrm), native (parse the glTF JSON yourself). Not Stride. | Best automation of the hard parts: humanoid mapping, expression mapping and a spring-bone skeleton are generated from MMD data. Toon ramp and sphere maps still lost. |
| C. Direct PMX importer | engine-native | Godot only has a usable one (Godot-MMD, C#). Unity options are stale. Stride has none. Native route has parsers but no renderer. | Only Godot-MMD is current; it keeps IK, append bones and Bullet physics but reduces materials to a plain albedo texture. |

In every path the toon ramp, sphere maps and PMX outline ("edge") settings are **not** carried by the file format; they must be re-created as a shader in the engine. The model's normal map is not a PMX material field either (see section 8), so it has to be wired by hand in every path.

## 2. Blender and MMD Tools

**MMD Tools** (the maintained fork is `MMD-Blender/blender_mmd_tools`, GPL-3.0-or-later):

- Latest release v4.5.14, 2026-09-02; last push 2026-11-19; not archived. Releases roughly monthly through 2026. [repo](https://github.com/MMD-Blender/blender_mmd_tools), [releases](https://github.com/MMD-Blender/blender_mmd_tools/releases)
- Supported Blender: the README table says "Blender 4.2-5.2: MMD Tools v4.x (latest), branch main"; Blender 3.6 uses the frozen v2.x branch. The extension manifest has `blender_version_min = "4.2.0"` and no max. [README](https://github.com/MMD-Blender/blender_mmd_tools/blob/main/README.md)
- Blender 5.0 regressions (SDEF shape keys defaulting to 1.0 and exploding the mesh, hidden bones, material-morph node IDs) were all closed in late 2025. [#303](https://github.com/MMD-Blender/blender_mmd_tools/issues/303), [#301](https://github.com/MMD-Blender/blender_mmd_tools/issues/301), [#304](https://github.com/MMD-Blender/blender_mmd_tools/issues/304)
- **tested**: installed the 4.5.14 extension into Blender 5.2.2 on arm64 headless (`blender -b --command extension install-file ...`), created a model, converted materials, exported PMX and re-imported that PMX. All operators ran without error. A real third-party PMX was not imported. The whole pipeline is scriptable headless, which matters for an offline asset-preparation step.
- Blender 5.2.2 LTS is the version installed on this machine; both the glTF and FBX exporters still ship inside it (`io_scene_gltf2`, `io_scene_fbx`; **tested** by listing the app bundle).
- Documented limits the maintainers state themselves: Blender's rigid-body physics cannot reproduce PMX physics (MMD uses old Bullet 2.75 soft constraints; the README recommends the separate MMDBridge tool and disabling Blender's rigid body world), and Blender's IK solver differs from MMD's, so VMD poses come out different. Out of project scope: Rigify support, a PMX editor replacement, material library. [README, Known Issues](https://github.com/MMD-Blender/blender_mmd_tools/blob/main/README.md)
- Open issues that touch this ticket: material morphs do not work with plain Blender materials ([#289](https://github.com/MMD-Blender/blender_mmd_tools/issues/289), open); default shader redesign ([#67](https://github.com/MMD-Blender/blender_mmd_tools/issues/67), open).

### What MMD Tools does with each PMX feature on import (source: `core/pmx/importer.py`)

| PMX feature | Result in Blender |
|---|---|
| Bones, hierarchy, display groups | Armature. Import options: fix bone order, rename L/R, translate to English. |
| IK bones | Blender IK constraints with converted angle limits; invalid chains are auto-fixed with warnings. |
| Append (付与) bones | Kept as MMD data; "Apply Additional Transform" builds Blender constraints/shadow bones from it. |
| Vertex weights BDEF1/2/4 | Vertex groups. |
| SDEF weights | Plain weights plus three helper shape keys `mmd_sdef_c`, `mmd_sdef_r0`, `mmd_sdef_r1`; true SDEF is a Blender driver, not exportable. |
| Vertex morphs | Real shape keys, named with the Japanese morph name. |
| Group, bone, UV, material morphs | **Not** shape keys. Stored in MMD Tools' own property groups; "Morph Slider Setup" emulates them with drivers/nodes inside Blender only. |
| Materials | A custom node group `MMDShaderDev` (node `mmd_shader`) with separate texture nodes `mmd_base_tex`, `mmd_sphere_tex`, `mmd_toon_tex`; diffuse/specular/ambient, edge colour and edge size stored as MMD properties. Sphere mode (multiply/add/subtexture) and shared-toon index are stored. |
| Rigid bodies and joints | Blender rigid-body objects and constraint empties (Build Rig is optional and warned as crash-prone). |

## 3. Path A: MMD Tools to glTF or FBX

### glTF (Blender built-in exporter)

Documented scope: meshes, **Principled BSDF** materials and unlit, textures, cameras, lights, extras, animation of "keyframe, shape key, and skinning". Animation of "other properties, like physics, lights, or materials, will be ignored." Shape keys export as morph targets (optionally with sparse accessors). Bone influences are limited to 4 or 8 for compatibility. Option "Export Deformation Bones only" exists. The exporter does not write any physics, IK constraint or MMD extension. [Blender manual, glTF](https://projects.blender.org/blender/blender-manual/src/branch/main/manual/addons/scene_gltf2.rst)

**tested**, synthetic model, Blender 5.2.2:

1. Exporting a material straight out of MMD Tools' `MMDShaderDev` node group gave `{"doubleSided": true, "name": ...}` with **no textures, no images, no colour**. All of base, sphere and toon were dropped, because the exporter only reads Principled BSDF inputs.
2. Running MMD Tools' `Convert Materials` (default: convert to Principled BSDF, clean nodes) first produced a material with `baseColorTexture` intact. Sphere and toon nodes were removed by the conversion. The converted material was also marked `alphaMode: BLEND` even though the test material was opaque, so alpha mode must be audited per material.
3. Shape keys exported as morph targets with their Japanese names preserved in `extras.targetNames` (`smile` in the test).
4. Skin attributes `JOINTS_0`/`WEIGHTS_0` were written.

Survival summary for glTF:

| Feature | Survives? |
|---|---|
| Skeleton and skinning (BDEF) | Yes. SDEF becomes ordinary linear skinning; delete or zero the `mmd_sdef_*` helper shape keys before export or they ship as junk morph targets (source-based inference, not tested). |
| IK | No (constraints are not exported; only baked animation). Rest-pose mesh is unaffected. |
| Append bones (D bones, twist, etc.) | No, same reason. **Risk**: many MMD models weight legs/arms to the D bones; if skin weights sit on bones that only move through an append constraint, an engine that drives only the control bones will not deform the mesh. Model-dependent, cannot check without the real file. |
| Vertex morphs | Yes, as morph targets with original names. |
| Group/material/bone/UV morphs | No. Group morphs can be rebuilt as multi-bind expressions (VRM) or in game code. |
| Diffuse texture | Only after converting to Principled BSDF. |
| Sphere maps, toon ramps | No. |
| Outline (edge) settings | No (stored only as MMD Tools properties). |
| Rigid bodies, joints | No. |

### FBX (Blender built-in exporter, Python add-on in 5.2)

- The docs list the new FBX importer in C++ and say "To export FBX files use the FBX Add-on". Docs warn that constraints are exported only as their keyframe result "however the constraints themselves are not saved in the FBX"; the legacy page lists shape keys as unsupported on *import*, while the exporter source writes a `BlendShape` deformer (**source**: `io_scene_fbx/export_fbx_bin.py`, `fbx_data_mesh_shapes_elements`). Bone-axis and leaf-bone options exist because FBX bone orientation differs from Blender's. [FBX](https://projects.blender.org/blender/blender-manual/src/branch/main/manual/files/import_export/fbx.rst), [FBX legacy](https://projects.blender.org/blender/blender-manual/src/branch/main/manual/files/import_export/fbx_legacy.rst)
- Survival is the same as glTF in practice: skeleton, skin and shape keys yes; IK, append bones, physics, sphere/toon/outline no. FBX materials are a fixed pipeline model ("Blender now only supports complex node-based shading. FBX having a fixed pipeline-like support of materials, this importer / exporter converts between them"), so the MMD node group does not translate either. Re-assign materials in the engine. I did not run an FBX export or import it into any engine.

## 4. Path B: MMD Tools to VRM

**VRM Add-on for Blender** (`saturday06/VRM-Addon-for-Blender`, MIT/GPL):

- v4.10.5 released 2026-11-11 ("support blender 5.3"); last push 2026-11-30. Manifest: Blender 4.2.0 to 5.4.0. [repo](https://github.com/saturday06/VRM-Addon-for-Blender), [manifest](https://github.com/saturday06/VRM-Addon-for-Blender/blob/main/src/io_scene_vrm/blender_manifest.toml)
- **tested** on Blender 5.2.2 arm64 with the synthetic MMD model:
  - `Assign humanoid bones automatically` mapped MMD names to VRM humanoid (センター to hips, 頭 to head, 左手首 to left hand, etc.) from MMD Tools' per-bone `name_j`. [mapping source](https://github.com/saturday06/VRM-Addon-for-Blender/blob/main/src/io_scene_vrm/common/human_bone_mapper/mmd_mapping.py)
  - `Assign auto-detected shape keys` bound まばたき to blink, あ to aa and 笑い to happy. The mapping table covers あ い う え お, まばたき, ウィンク, 笑い, にこり, なごみ, 怒り, 困る, びっくり, and look up/down/left/right. [mapping source](https://github.com/saturday06/VRM-Addon-for-Blender/blob/main/src/io_scene_vrm/common/shape_key_mapper/mmd_mapping.py)
  - `Export VRM` produced a VRM 1.0 file with `VRMC_vrm`, humanoid, expressions and morph target names.
- **Materials**: the exporter recognises MMD Tools' `mmd_shader` group directly (`MmdMaterial`). It reads base texture, diffuse colour, alpha and double-sided only; **sphere and toon textures are set to `None`** in the parse. For a textured material it writes `baseColorFactor [0,0,0]` plus `emissiveFactor [1,1,1]` and `emissiveTexture` = the base texture (**tested**; confirmed in `vrm1_exporter.py`), i.e. an unlit-looking glTF material, not MToon. To get MToon you enable "VRM MToon Material" per material in the add-on UI and set it by hand; the add-on has a code path that seeds MToon base texture/colour from the MMD material when you enable it (source: `editor/mtoon1/property_group.py`).
- **Spring bones**: the add-on has an operator `vrm.assign_spring_bone1_from_mmd` ("Copy MMD spring bone data to VRM 1.0 Spring Bone"). By source: static rigid bodies bound to bones become sphere/capsule colliders grouped per bone; dynamic rigid bodies bound to bones become spring chains (a chain follows parent-child links between dynamic bones), and collider groups from ancestor bones are attached. **Only structure is created**: no stiffness, drag, gravity or hit radius is read from the rigid bodies, so the parameters need tuning. Rigid-body joints (e.g. a skirt ring tying neighbouring chains) are not represented because VRM springs are independent chains. Not exercised in my test (the synthetic model had no rigid bodies); this is source-read only.
- Open add-on issues of note: custom spring bone not animating ([#1144](https://github.com/saturday06/VRM-Addon-for-Blender/issues/1144)), exported textures missing in a specific case ([#1294](https://github.com/saturday06/VRM-Addon-for-Blender/issues/1294)), MToon outline texture inheritance ([#1280](https://github.com/saturday06/VRM-Addon-for-Blender/issues/1280)).

### What VRM 1.0 gives (spec)

[vrm-specification](https://github.com/vrm-c/vrm-specification) (`VRMC_springBone` status is "Complete"; repo last pushed 2026-10-02):

- **`VRMC_springBone`**: procedural spring chains with stiffness, drag, gravity, sphere/capsule colliders and collider groups. Extensions `VRMC_springBone_extended_collider` and `VRMC_springBone_limit` exist. [spec](https://github.com/vrm-c/vrm-specification/blob/master/specification/VRMC_springBone-1.0/README.md)
- **`VRMC_materials_mtoon`**: lit colour plus shade colour (`shadeColorFactor` and `shadeMultiplyTexture`), shading boundary position and width (`shadingShiftFactor`, `shadingToonyFactor`), normal map, **MatCap** (additive blend only), parametric rim light, outline (world/screen width, lighting mix). **No toon ramp texture**: the lit-to-shade step is parametric (two-tone with adjustable softness). So PMX toon ramps map to shade colour plus toony only if the ramp is a simple two-tone; a PMX `.sph` multiply sphere map has no equivalent, and `.spa` additive can only be approximated by MatCap. [spec](https://github.com/vrm-c/vrm-specification/blob/master/specification/VRMC_materials_mtoon-1.0/README.md)
- **Expressions** (`VRMC_vrm.expressions`): named presets (happy, angry, sad, relaxed, surprised, aa/ih/ou/ee/oh, blink/blinkLeft/blinkRight, lookUp/Down/Left/Right) and custom ones, each a set of morph-target binds, material-colour binds and texture-transform binds, with blink/lookAt/mouth override rules. This is where PMX group morphs can be flattened. [spec](https://github.com/vrm-c/vrm-specification/blob/master/specification/VRMC_vrm-1.0/expressions.md)
- **Humanoid**, **lookAt** (eye bone or expression driven), **`VRMC_node_constraint`** (roll/aim/rotation constraints, the nearest VRM analogue of PMX append bones). I found no code in the add-on that converts MMD append bones into node constraints (unverified; absence of evidence only).
- **No IK**, no rigid-body physics other than spring bones.

### Third-party PMX-to-VRM converters (not tested)

- `JiGuang283/VRMify`: pure-Python converter with GUI, GPL-3.0, created 2026-10-08, last push 2026-10-15, 79 stars. Claims PMX rigid bodies to VRM 1.0 SpringBone, MToon built from toon textures, expression presets, humanoid mapping. The packaged build targets Windows 10/11 (badge); whether the Python source runs on macOS is **unverified**, and I did not run it. [repo](https://github.com/JiGuang283/VRMify)
- Several tiny repos (`yomotsu/mmd-to-vrm`, `Crushedice/mmdConvert`, etc.) turned up in search; not evaluated.

## 5. Unity

**Unity loads**: FBX natively (blend shapes imported with the "Import BlendShapes" model option; mesh becomes a SkinnedMeshRenderer). glTF/VRM needs a package. [Unity manual, Model tab](https://docs.unity3d.com/Manual/FBXImporter-Model.html). Editor supports Apple silicon natively on macOS Big Sur 11 or newer ([system requirements, Unity 6.0 docs](https://docs.unity.com/en-us/engine/6000.0/manual/get-started/install-and-upgrade/getting-started-installing-unity/system-requirements)).

| Route | Detail | Status |
|---|---|---|
| Blender, FBX, native importer | Skeleton, skin, blend shapes arrive; materials come in as defaults and must be rebuilt with a toon shader; no IK, no append bones, no physics. Spring-bone replacement is a separate library choice (not researched here). | FBX importer is core Unity. Works on Apple silicon. |
| Blender, VRM, **UniVRM** | UniVRM v0.131.4 (2026-10-19), supports Unity 2022.3 LTS or later, Standalone Mac listed as a supported target. Imports VRM 1.0 and 0.x, glTF, with `MToon10` shaders for Built-in (`vrmc_materials_mtoon.shader`) and URP (`vrmc_materials_mtoon_urp.shader`), spring bones (FastSpringBone), expressions, look-at. [repo](https://github.com/vrm-c/UniVRM) | Actively maintained. Best-fit for hair/skirt physics. |
| Blender, glTF, glTFast | `com.atteneder.gltfast` 6.20.0 (2026-09-18), custom Shader Graph materials; PBR only, so no toon. | Maintained. Only useful if physics/toon are done by hand. |
| Direct PMX: **MMD4Mecanim** | Converts PMX/PMD and VMD to FBX plus Mecanim scripts, with Bullet physics. Author's page lists latest `MMD4Mecanim_Beta_20200105`, no Unity version list, download restricted ("do not upload to github"). I found no evidence of Unity 6 or Apple silicon support. | Effectively dormant since Jan 2020. **unverified** on current Unity/macOS. |
| Direct PMX: `zutozuto/Pmx2Fbx` | Unity editor plugin converting PMX to FBX, claims it keeps skinning, shape keys and material textures; last push 2026-07-03; 8 stars; **no licence**; single author. | Unproven. Not tested. |
| Direct PMX: `hobosore/UnityPMXAutoImporter`, `Chaika9/PMXLoaderUnity` | Last pushes 2020-04 and 2023-03. PMXLoaderUnity's own checklist shows bones and morphs not applied. | Stale. |
| `MidraLab/uDesktopMascot` | A Unity desktop-mascot open project (360 stars, last push 2026-03-15). Mentioned only as possible prior art for the engine ticket; its model format and platform support were not checked. | n/a |

## 6. Godot .NET

Godot 4.7.2-stable (2026-08-18) ships a `mono_macos.universal` build. glTF is the recommended format; FBX imports through ufbx (default for new files since 4.3); a `.blend` can be imported directly by calling Blender (3.0+, 3.5+ recommended). The docs say that for models with blend shapes "Export Deformation Bones Only" must be enabled on the Blender glTF export or shading will be wrong. [docs](https://docs.godotengine.org/en/stable/tutorials/assets_pipeline/importing_3d_scenes/available_formats.html)

| Route | Detail | Status |
|---|---|---|
| Blender, glTF, native importer | Skeleton, skin, blend shapes arrive as `ArrayMesh` blend shapes. Spring physics: Godot has a built-in `SpringBoneSimulator3D` (present in 4.4-stable and later; bone chains plus `SpringBoneCollision3D`), configured by hand or script. Built-in 3D IK modifiers (`CCDIK3D`, `FABRIK3D`, `TwoBoneIK3D`, etc.) are present in 4.6-stable and absent in 4.4-stable (4.5 not checked). Toon look needs a custom shader. | Core engine. |
| Blender, VRM, **godot-vrm** (`V-Sekai/godot-vrm`) | GDScript addon (works in the .NET build alongside C#). VRM 0.x/1.0 import and export; MToon shader included; `VRMC_springBone` "Implemented, but needs optimization"; `VRMC_node_constraint` "Buggy: known issues when combined with retargeting"; expressions implemented as animation tracks for a BlendTree; lookAt only creates animation tracks. Updated for Godot 4.7 on 2026-06 and 2026-07. 489 stars. [repo](https://github.com/V-Sekai/godot-vrm) | Maintained. |
| Direct PMX: **Godot-MMD** (`sselecirPyM/Godot-MMD`, MIT) | C# plugin `MMDImport` for Godot 4.4+ .NET with .NET SDK 8+. Imports meshes, materials, skeleton, morphs, **IK, append bones, Bullet rigid bodies and joints** (physics via `BulletSharp.PureCSharp` 0.1.0 NuGet, pure C#, no native lib). The README says it evaluates models at runtime rather than converting to Godot animation/physics nodes and is "designed primarily for rendering and recording videos, so it may not be suitable for real-time gameplay". Materials: the importer creates a `StandardMaterial3D` per PMX material using the diffuse texture only (plus transparency detection, cull mode, render priority). It parses sphere, toon and edge fields but does not use them (**source**: `PMXImporter.cs`, `CollectMaterial`). A per-material "use external material" hook lets you substitute your own toon material. Last commit 2026-11-24 ("update dependencies"), v0.2 tag is from 2024-10, 46 stars. One open issue (a user on Godot 4.6 for macOS saw the add-on fail to load; the reply is to build the C# project once and reopen the editor, and another comment points at a macOS libbulletc build, which the pure-C# package should make unnecessary: **unverified**). [repo](https://github.com/sselecirPyM/Godot-MMD) | Single maintainer, alive. Not tested by me. |
| Direct PMX: `V-Sekai/godot-pmx` | A C++ engine module that must be compiled into a custom Godot build; README says "incomplete support for PMX models"; a GDExtension conversion was committed and reverted on 2026-01-27. | Not viable for a stock Godot. |

## 7. Stride

- Latest stable 4.4.3 (2026-11-17). Docs: **Game Studio (the editor) does not run on macOS** ("being rewritten to be cross-platform"), but code-only building and running is supported ("Starting with 4.4, MacOS is no longer in an experimental state. All engine features are fully supported on it" with the caveat that few people look after macOS and regressions can slip by). [platforms](https://github.com/stride3d/stride-docs/blob/master/en/manual/platforms/index.md), [macOS](https://github.com/stride3d/stride-docs/blob/master/en/manual/platforms/macos/index.md). The macOS rendering path is Vulkan through MoltenVK (the repo builds MoltenVK as a dependency); I found no Metal backend.
- Model import: Stride imports FBX and glTF, including morph targets ("Stride imports morph targets from FBX and glTF files along with the model by default"), via its `Stride.Importer.3D` project. [morph targets](https://github.com/stride3d/stride-docs/blob/master/en/manual/animation/morph-targets.md)
- The community toolkit's code-only projects include an asset-compiler build step, which is the likely no-editor route for compiling a glTF/FBX into Stride assets. Its docs note that on Stride 4.4 the first build fails inside the asset compiler with NuGet signature errors and needs a verification workaround. [toolkit docs](https://github.com/stride3d/stride-community-toolkit/blob/main/docs/manual/code-only/create-project.md)
- A dedicated macOS test workflow exists in the repo, but it is manual-dispatch only and the two runs on 2026-11-30 show as failed; the README build table lists Windows, Linux and iOS but not macOS. I did not look into why.
- **No PMX importer, no VRM loader, no spring-bone system found** in the repo, docs or community tools list. Path A is the only route; hair and skirt motion would have to be written or done with Stride's Bullet/Bepu physics.
- **Unverified**: that a skinned, morph-target glTF actually imports and animates correctly end to end on macOS without the editor. I did not run Stride.

## 8. Native rendering from .NET

There is no engine, so the question is how to get data into your own renderer.

- **PMX parsing in C#**: `ikorin24/PMXParser` on NuGet (v1.1.1, targets netstandard 2.0/2.1 and net5.0; MIT; last release 2020-10, last push 2020-12; "just a parser"). Godot-MMD's `PMXFormat.cs` is another C# parser (MIT, uses only `System.Numerics`, reads materials with sphere and toon fields, edge colour and size, per-vertex edge scale, morphs, bones, IK, rigid bodies and joints) and can be lifted out of the Godot project. PMX 2.1 extras (soft bodies, QDEF) coverage in either parser is **unverified**.
- **glTF/VRM in C#**: `vpenades/SharpGLTF` v1.0.7 (2026-09-12), active; reading VRM extensions would mean parsing the extension JSON yourself (support for `VRMC_*` types in the library is **unverified**). Blender-exported morph targets, skins and animation are standard glTF.
- **Physics**: spring bones are simple enough to write by hand; PMX-faithful physics would need Bullet (`BulletSharp.PureCSharp` 0.1.0 is the only release on NuGet; used by Godot-MMD; arm64 macOS behaviour **unverified**).
- IK, append-bone evaluation, morph blending, toon/sphere/outline shading, sorting and alpha handling would all be written from scratch. Godot-MMD's `MMDModel.cs` is a readable reference for IK and append-bone evaluation.

## 9. Where the normal map and outline settings go

- The PMX material record (per the two parsers' field lists) holds diffuse, specular, ambient, flags, edge colour, edge size, one texture index, a sphere texture index plus sphere mode, and toon (shared index or texture). It has **no normal-map slot**. How this particular model's normal map is bound (extra material, naming convention, MME effect) is not something I can determine without the file. [PMXFormat.cs](https://github.com/sselecirPyM/Godot-MMD/blob/master/addons/MMDImport/PMXFormat.cs) (the full PMX specification text was not fetched; this is from parser fields). Practically: wire it in the Blender material as Image Texture (Non-Color) into a Normal Map node into Principled BSDF's Normal, which the glTF exporter documents as supported; MToon in VRM and Godot/Unity materials all take a normal texture.
- PMX edge (outline) flags and sizes survive only inside Blender as MMD Tools properties. None of glTF, FBX or VRM-as-exported carries them; VRM has MToon outline settings you set by hand, and other engines need an inverted-hull or post-process outline.

## 10. Consolidated survival matrix

Y = survives automatically, P = partly or after a manual step, N = lost. "Eng" columns apply to the engine-native step after import.

| PMX feature | Blender then glTF | Blender then FBX | Blender then VRM | Godot-MMD (direct) |
|---|---|---|---|---|
| Skeleton + BDEF skin | Y | Y | Y | Y |
| SDEF skin | P (linear) | P (linear) | P (linear) | P (SDEF flag parsed; handling unverified) |
| IK | N | N | N | Y (runtime evaluation) |
| Append (付与) bones | N | N | N (node constraint not generated, unverified) | Y |
| Vertex morphs / shape keys | Y | Y | Y (+ expression presets mapped from Japanese names) | Y |
| Group morphs | N | N | P (rebuild as multi-bind expression) | Y (stored as morph meta) |
| Material / bone / UV morphs | N | N | N (VRM has material-colour and UV binds: manual) | Bone morphs stored in morph meta; material and UV morph handling unverified |
| Diffuse texture | P (convert to Principled first) | P (re-assign in engine) | Y (as emissive-lit base) | Y |
| Sphere map | N | N | N (MatCap only approximates additive) | N (parsed, unused) |
| Toon ramp | N | N | N (MToon two-tone, parametric) | N (parsed, unused) |
| Outline (edge) | N | N | N (set MToon outline by hand) | N |
| Rigid bodies + joints | N | N | P (spring-bone chains and colliders, structure only, params default) | Y (Bullet) |
| Normal map | manual | manual | manual (MToon supports normalTexture) | N (importer does not use it) |
| Spring bones for hair/skirt at runtime | not in file; engine side (Godot built-in, Unity UniVRM or other) | same | Y (UniVRM, godot-vrm) | Bullet-based |

## 11. What I could not verify

- Anything about the real model: its bone naming (needed for the VRM humanoid auto-map), whether leg weights sit on D bones, whether it has SDEF vertices or group morphs, how its normal map is bound, and the actual morph names (the auto expression mapping only matches the exact Japanese names in the table).
- Real-PMX import into MMD Tools on Blender 5.2.2. Only a synthetic round trip was tested.
- `Assign MMD Spring Bones` behaviour (source-read only; no rigid bodies in my test).
- FBX export from Blender into any engine, VRM load in UniVRM or godot-vrm, Godot-MMD on macOS, Stride on macOS end to end. No engine is installed and I installed none.
- MMD4Mecanim on Unity 6 or Apple silicon; Pmx2Fbx's actual output quality.
- Whether VRMify's Python source runs on macOS, and its output quality.
- PMX 2.1 extra features in the C# parsers; SharpGLTF handling of `VRMC_*` extensions; BulletSharp.PureCSharp on arm64 macOS.
- The `fineline.json` toon look target was not read (out of scope), so I did not judge which shading approach can reproduce it.
