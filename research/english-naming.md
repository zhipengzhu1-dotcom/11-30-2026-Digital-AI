# Do Japanese and Chinese names survive the pipeline, and how are they renamed to English?

Research for issue #19 (wayfinder map, issue #1). Facts only; no tool or route is chosen here. Date of research: 2026-11-30. Target: macOS 15, Apple Silicon, runtime code in C#, route PMX to Blender 5.2 with MMD Tools, then glTF, FBX or VRM, then Godot 4.7 .NET or Unity 6.

The real model was never opened (third-party, git-ignored). The names used below are the ones quoted in the ticket plus standard MMD names; where I ran something it was on a synthetic armature, mesh and image built in a throwaway Blender session, never on the real PMX.

Evidence labels used throughout:

- **tested**: I ran it on this machine (Blender 5.2.2 LTS, macOS arm64, MMD Tools 4.5.14) on synthetic data.
- **source**: read from the tool's own source code, spec or docs. Local paths are relative to the MMD Tools extension folder ("MMD Tools: ...") or to the Blender app bundle ("Blender.app: ...").
- **secondary**: forum or search-result text, not a first-party document. Used only where nothing first-party exists, and said so.
- **UNVERIFIED**: could only be settled by running a tool I did not have or could not run on the real model.

## 1. Short answer

- **Everything in the pipeline carries non-ASCII names intact.** Blender, the glTF exporter, the FBX exporter, Godot's glTF and FBX importers, the glTF and VRM specs and the VRM add-on all treat names as Unicode strings. The one place Japanese or Chinese file names need care is a few engine-side character substitutions (section 5), which touch `.`, `:`, `/` and a few other punctuation marks, not kanji or kana. Unity's importers could not be checked (UNVERIFIED).
- **MMD Tools can turn many bone names into English but leaves most morph names and all of this model's Chinese material and texture names alone.** Its dictionary is a plain Japanese-to-English substring table of 185 entries (section 2). It has no Chinese entries, no texture-file renaming, and it stops at "is the result pure ASCII", not "is it a sensible name".
- **Left and right become `.L` / `.R` on import by default** (the `左` / `右` character is removed from wherever it sits in the name and a suffix is appended). If a dictionary is also selected on import, the dictionary then rewrites `.` to `_`, so the result is `Arm_L`, not `Arm.L`.
- **English names are not what the humanoid routes need.** VRM and the Unity `HumanDescription` API map by explicit assignment (any names work). Godot's BoneMap can be filled by hand, and its auto-mapping works from English keyword patterns plus hierarchy and side words. Mixamo's rigged-upload mapping works from names similar to HIK or Biped conventions.
- **The VRM add-on already knows MMD.** It auto-maps humanoid bones from the MMD Tools `name_j` field (the original Japanese name), and auto-assigns expressions by exact Japanese shape-key names. Renaming shape keys to English before using it would defeat the expression auto-assign.

## 2. MMD Tools translation (v4.5.14, the version installed here)

The `translations.py` file in the installed extension is byte-identical to the upstream file at tag v4.5.14. Source: MMD Tools: `translations.py`; https://github.com/MMD-Blender/blender_mmd_tools/blob/v4.5.14/mmd_tools/translations.py (diffed, no differences). The README and CHANGELOG have no section on translation. https://github.com/MMD-Blender/blender_mmd_tools/blob/main/README.md

### 2.1 Where translation happens (UI and Python operators)

| Place | UI | Operator | What it touches |
|---|---|---|---|
| PMX/PMD import | File > Import > MMD model: "Rename Bones - L / R Suffix" (default on), "Rename Bones - Use Underscore" (default off), "Rename Bones To English" dropdown (default **Disabled**) | `bpy.ops.mmd_tools.import_model(rename_bones=, use_underscore=, dictionary=)` | Bone names only. L/R rename first, then dictionary. |
| Translate button | 3D viewport sidebar, tab "MMD", panel "Model Production", button "Translate" | `bpy.ops.mmd_tools.translate_mmd_model(dictionary=, types=, modes=, use_morph_prefix=, overwrite=, allow_fails=)` | Selectable types: BONE, MORPH, MATERIAL, DISPLAY (display frames), PHYSICS (rigid bodies, joints), INFO (model name and comments). Defaults: all but INFO. |
| Global Translation popup | Same panel, icon button next to "Translate"; also "(Experimental) Global Translation" in panel "Model Setup" | `bpy.ops.mmd_tools.global_translation_popup`, with `execute_translation_batch`, `export_translation_csv`, `import_translation_csv` | A table of every bone, morph, material, display frame, rigid body, joint and info field with three editable columns (Blender name, Japanese name, English name). Batch scripts and a CSV round trip. |
| VMD / VPD import | import dialog options with the same three names | `bpy.ops.mmd_tools.import_vmd(rename_bones=, use_underscore=, dictionary=)` | Recomputes each VMD bone name with the same L/R rename plus dictionary to find the Blender bone. |

Sources: MMD Tools: `operators/fileio.py` (class `ImportPmx` properties `rename_bones`, `use_underscore`, `dictionary`; `ImportVmd` and `ImportVpd` carry the same three), `operators/translations.py` (classes `TranslateMMDModel`, `GlobalTranslationPopup`, `ExecuteTranslationBatchOperator`, `ExportTranslationCSVOperator`, `ImportTranslationCSVOperator`), `panels/sidebar/model_production.py`, `panels/sidebar/model_setup.py`, `panels/sidebar/__init__.py` (`bl_category = "MMD"`).

The "Disabled" entry exists only for import operators: `DictionaryEnum.get_dictionary_items` adds it when the property's operator identifier contains "import". Source: MMD Tools: `translations.py`.

### 2.2 Two different kinds of rename (important)

`TranslateMMDModel` has `modes`: **MMD** (default) and **BLENDER** ("experimental"). Source: MMD Tools: `operators/translations.py`.

- **MMD mode** fills only the MMD-side English fields (`mmd_bone.name_e`, `mmd_material.name_e`, morph `name_e`, display frame `name_e`, rigid body and joint `name_e`). These are the names written to a PMX on export. **It does not change any Blender bone, shape key or material name**, so nothing exported to glTF, FBX or VRM changes. Source: same file, methods `translate_bone`, `translate_morph`, `translate_material`, `translate_display`, `translate_physics`, `translate_info`.
- **BLENDER mode** renames the Blender datablocks: pose bones (via `Model.renameBone`, which also renames the matching vertex groups and display-frame items), every shape key, every material, armature bone collections (this is what MMD display frames become), rigid body and joint objects, and with INFO the root, armature and mesh objects. Source: same file, `translate_blender_names`; MMD Tools: `core/model.py` (`renameBone`).
- Importing at PMX time with a dictionary renames Blender bone names directly (not through MMD mode). Source: MMD Tools: `core/pmx/importer.py` (`__translateBoneNames`). The original Japanese bone name is kept in `mmd_bone.name_j`, assigned before any rename. Source: same file, `__importBones` (`mmd_bone.name_j = b_bone.name`).

### 2.3 The dictionary

- Dictionary choices are: "INTERNAL" (the built-in table), any text datablock in the .blend whose name ends `.csv`, and any `.csv` file in the folder set by the add-on preference "Dictionary Folder". Source: MMD Tools: `translations.py` (`DictionaryEnum`), `preferences.py` (`dictionary_folder`).
- A custom CSV is rows of `japanese,english` (two or more columns; later columns ignored). Source: same file, `MMDTranslator.load_from_stream`.
- The internal table `jp_to_en_tuples` has 185 **substring** replacements (**tested**: counted by loading the module in Blender's Python). The translator sorts keys longest first, then replaces each key wherever it appears in the name. It first converts half-width katakana to full-width. Source: MMD Tools: `translations.py` (`MMDTranslator.translate`, `sort`, `half_to_full`, `replace_from_tuples`).
- Coverage is body parts, basic clothing and accessory words, directions, full-width digits, full-width Latin letters and a few symbols, for example 全ての親 to ParentNode, センター to Center, 上半身 to UpperBody, 腕 to Arm, ひじ to Elbow, 手首 to Wrist, 足 to Leg, ひざ to Knee, 足首 to Ankle, 右 to Right, 左 to Left, and last `.` to `_`. All entries are Japanese; there is no Chinese entry. Source: same file, `jp_to_en_tuples`.
- Success test: `is_translated(name)` is true if the result encodes as ASCII. A name that still contains any non-ASCII character is recorded as a failure and (unless `allow_fails`) the **whole original name is kept**; failures are written to a text datablock `bl_ext.blender_org.mmd_tools.translations.fails` and a warning is shown. With `allow_fails=True` a partial result is applied. Source: MMD Tools: `translations.py` (`translate`, `is_translated`, `save_fails`); `operators/translations.py` (`translate`, `allow_fails`).
- Names that do not need translating are skipped unless `overwrite=True`. Source: `operators/translations.py` (`translate`).
- Morph prefixes (`G_`, `B_`, `UV_`, `M_`) are only added or stripped in MMD mode through `use_morph_prefix`. Source: same file, `translate_morph`.
- The Traditional-to-Japanese (OpenCC `t2jp`) data bundled in the extension is used only by the "Fix Model Issues" model-validation operators to make PMX names encodable in cp932; it is not part of translation. Source: MMD Tools: `operators/model_validation.py` (`cc_t2jp`, `_fix_text`), `data/opencc/`.

### 2.4 Left and right

- `rename_bones` (default **on**) calls `convertNameToLR`: if the name contains `左` anywhere, remove it and append `.L` (`_L` with `use_underscore`); same for `右` and `.R`. So 左腕 becomes 腕.L, 右ひざ becomes ひざ.R and 腰キャンセル左 becomes 腰キャンセル.L. Source: MMD Tools: `utils.py` (`convertNameToLR`, regexes `^(.*)左(.*)$` and `^(.*)右(.*)$`), `core/pmx/importer.py` (`__renameLRBones`).
- The reverse helpers `convertLRToName` and the batch presets "MMD L/R to Blender L/R" / "Blender L/R to MMD L/R" exist in the Global Translation popup. Source: MMD Tools: `properties/translations.py` (`BATCH_OPERATION_SCRIPT_PRESETS`), `core/translations.py` (`execute_translation_batch`: functions `to_english`, `to_mmd_lr`, `to_blender_lr`).
- If L/R rename and dictionary are both on at import, the order is L/R rename, then dictionary, and the dictionary's final `.`-to-`_` rule turns `.L` into `_L`. With no L/R rename, the dictionary writes `Left` / `Right` as prefix words (LeftArm). Source: `core/pmx/importer.py` (`execute`, order of `__renameLRBones` then `__translateBoneNames`); `translations.py` (entry `(".", "_")`, with a comment that it should be combined with the underscore option). Results in 2.5 are **tested**.
- The VMD and VPD importers repeat the same two steps on each incoming bone name, so motion import only finds the bone if the import options match how the model's bones were named. Source: MMD Tools: `core/vmd/importer.py` (`RenamedBoneMapper.get`). VMD morph tracks are matched by the **shape key name as it is in Blender** with no translation step, so renaming shape keys to English before importing a VMD with morphs would leave those tracks unmatched (logged as "not found shape key"). Source: `core/vmd/importer.py` (`shapeKeyDict` and the "not found shape key" warnings, around lines 596 to 617).
- Renaming a bone or shape key afterwards rewrites existing animation curve paths. **tested**: keyframed a bone rotation and a shape key value in Blender 5.2.2, renamed both, and the F-curve data paths followed (`pose.bones["UpperArm_L"]...`, `key_blocks["aa"]...`).

### 2.5 What the dictionary does to names like the ones in the ticket

**tested**: the real `DictionaryEnum` and `convertNameToLR` from the installed extension, run inside Blender 5.2.2 on a list of names. "LR then dict" is what PMX import gives with both options on. "Dict only" is what the Translate button's BLENDER mode or an import with L/R rename off gives. Names are the ticket's plus standard MMD names; none came from reading the model file.

| Name | Import: L/R rename + dictionary | Dictionary only |
|---|---|---|
| 全ての親 | ParentNode | ParentNode |
| センター | Center | Center |
| グルーブ | Groove | Groove |
| 腰 | Waist | Waist |
| 上半身 / 上半身2 | UpperBody / UpperBody2 | same |
| 下半身 | LowerBody | LowerBody |
| 首 / 頭 / 両目 | Neck / Head / Eyes | same |
| 左目 | Eye_L | LeftEye |
| 左腕 | Arm_L | LeftArm |
| 左ひじ | Elbow_L | LeftElbow |
| 左手首 | Wrist_L | LeftWrist |
| 左腕捩 | ArmTwist_L | LeftArmTwist |
| 左親指１ | Thumb1_L | LeftThumb1 |
| 左人指１ | IndexFinger1_L | LeftIndexFinger1 |
| 左足 | Leg_L | LeftLeg |
| 右ひざ | Knee_R | RightKnee |
| 左足首 | Ankle_L | LeftAnkle |
| 左つま先 | ToeTip_L | LeftToeTip |
| 左足ＩＫ / 左足IK親 | LegIK_L / LegIKParent_L | LeftLegIK / LeftLegIKParent |
| 左足D / 左足先EX | LegD_L / LegTipEX_L | LeftLegD / LeftLegTipEX |
| 腰キャンセル左 | WaistCancel_L | WaistCancelLeft |
| 左f_1 | f_1_L | Leftf_1 |
| q_0_3, Bone_HairA01_L | unchanged (already ASCII) | unchanged |

Every standard-name bone becomes ASCII, but upper arm, lower arm, hand, upper leg, lower leg and foot come out as **Arm, Elbow, Wrist, Leg, Knee, Ankle**, not the VRM, Godot or Unity words (UpperArm, LowerArm, Hand, UpperLeg, LowerLeg, Foot). 左f_1 becomes `f_1_L` or `Leftf_1`: ASCII, so counted as translated, but not meaningful. Two different Japanese names that map to the same English word (for example the table maps both 腕 and うで to Arm) end up with a `.001` suffix from Blender's uniqueness rule (Blender behaviour; **UNVERIFIED** whether any such pair exists in the real 603-bone list).

Morphs and materials:

| Name | Dictionary result | Note |
|---|---|---|
| まばたき, あ, い, う, え, お, にやり, 笑い, ウィンク, 困る, 悲しい, ぺろっ | unchanged | kana and kanji not in the table |
| 照れ | Blush | one of the few morphs in the table |
| 怒り | `Angerり` | partial: 怒 is in the table, り is not. Rejected as a failure unless `allow_fails` |
| ウィンク右 | `ウィンクRight` (partial) | with the L/R rename helper: `ウィンク.R` |
| ｳｨﾝｸ | ウィンク | half-width converted, still Japanese |
| 顔 (Japanese form) / 髪 | Face / Hair | |
| 颜 (simplified Chinese), 髮, 裙2内+, 体 | unchanged | not in the table; 颜 and 髮 are Chinese-script variants of 顔 and 髪 |
| 衣服 | `衣Clothes` (partial) | 服 matched, 衣 not |

**tested** through the real operator on a synthetic armature (converted with `convert_to_mmd_model`, so `name_j` was empty and MMD mode produced nothing; only BLENDER mode results are meaningful): with default settings the bones with standard names were renamed (ParentNode, Center, UpperBody, LeftArm, LeftElbow, RightKnee, LeftLegIK, Leftf_1), `q_0_3` and `Bone_HairA01_L` stayed, `裙2内+` stayed, shape key 照れ became Blush while まばたき, あ, にやり, ウィンク右 stayed, material 顔 became Face while 颜, 髮, 裙2内+ and 体 stayed. With `allow_fails=True`, `ウィンク右` became `ウィンクRight`.

**tested**, side effect: renaming a shape key with BLENDER mode left the MMD morph list entry (`mmd_root.vertex_morphs[i].name`) at the old Japanese name (`照れ`) while the shape key was `Blush`. The MMD morph property setter, which renames the shape key too, is used by the Global Translation popup path (`MMDMorphHandler.set_names` sets `morph.name`), not by BLENDER mode. Source: MMD Tools: `properties/morph.py` (`_morph_base_set_name`), `core/translations.py` (`MMDMorphHandler.set_names`), `operators/translations.py` (`translate_blender_names` sets `kb.name`).

### 2.6 What MMD Tools does not translate

- Texture file names: no code renames image files or image datablocks. A Chinese-named PNG stays Chinese-named on disk and in Blender. Source: MMD Tools: `core/pmx/importer.py` (`__importMaterials` loads the path as stored), `core/translations.py` (no image handler among the six `MMDTranslationElementType` values: BONE, MORPH, MATERIAL, DISPLAY, PHYSICS, INFO).
- The `.pmx` file name: becomes the root and armature object name through `display_name_from_filepath`, truncated to 54 bytes. Source: `core/pmx/importer.py` (`__createObjects`).
- Chinese text of any kind (section 2.3).
- Names are truncated by byte count: material names to 50 bytes on import (about 16 Chinese or Japanese characters), object names to 54 bytes. Source: `core/pmx/importer.py` (`__safe_name`, `max_length=50` and `54`). Bone names are not truncated by MMD Tools but Blender itself keeps 63 bytes: **tested**, a 30-character Japanese bone name (90 bytes) came back as 21 characters (63 bytes). Source for the limit not read; observed only.
- Helper bones: the import runs `apply_additional_transformation`, which creates `_dummy_<bone name>` and `_shadow_<bone name>` bones for bones with append transform (付与), all with `use_deform = False`, placed in bone collections `mmd_dummy` and `mmd_shadow`. These are ASCII-prefixed names that embed the (possibly translated) bone name. This is a plausible source of the 665 versus 603 bone count seen on import; I did not count them (**UNVERIFIED**). Source: MMD Tools: `core/bone.py` (`_AT_ShadowBoneCreate`, `set_edit_bone_to_dummy`, `set_edit_bone_to_shadow`); `core/pmx/importer.py` (`FnBone.apply_additional_transformation`).

## 3. Exporters

### 3.1 Blender glTF 2.0 exporter (version 5.2.40, bundled)

- Node, bone, skin, material, image and mesh names are written exactly as the Blender names, with no sanitising. Source: Blender.app: `Contents/Resources/5.2/scripts/addons_core/io_scene_gltf2/blender/exp/nodes.py` (`__gather_name`: `blender_object.name`), `blender/exp/joints.py` (`name=blender_bone.name`), `blender/exp/material/material_utils.py` (`gather_name`: `blender_material.name`), `blender/exp/skins.py`.
- Shape key names go into `meshes[].extras.targetNames` in order (not into glTF `name` fields), skipping muted keys and Basis. Source: same folder, `blender/exp/obj_data.py` (line `extras['targetNames'] = [k.name ...]`), `blender/com/data_path.py` (`get_sk_exported`, `skip_sk`). The glTF spec says targetNames is a tool convention, not a spec feature: "the glTF 2.0 Specification currently does not provide a way to specify names, many tools add a `targetNames` array of strings to the `extras` object". https://registry.khronos.org/glTF/specs/2.0/glTF-2.0.html (Morph Targets, implementation note; text also in https://github.com/KhronosGroup/glTF/blob/main/specification/2.0/Specification.adoc)
- Image files: with "glTF Separate" the image is copied with its original base name and the `uri` is percent-encoded UTF-8 (`path_to_uri` uses `urllib.parse.quote`); the image's glTF `name` is the base name (or the combined Blender image names). **tested**: a texture file named `颜.png` produced `"name": "颜"` and `"uri": "%E9%A2%9C.png"` and a copied file `颜.png` next to the .gltf. Source: Blender.app: `.../io_scene_gltf2/io/com/path.py` (`path_to_uri`), `blender/exp/material/image.py` (`__gather_name`, `set_real_uri`, `__gather_uri`), `io/exp/image_data.py` (`set_adjusted_name`).
- JSON text: written with Python `json.dumps` with default `ensure_ascii`, so non-ASCII names appear as `\uXXXX` escapes in the file (valid JSON, decodes to the same strings). **tested**: the bone node name `あ` appeared as `"あ"` in the .gltf. Source: Blender.app: `.../io_scene_gltf2/io/exp/export.py` (`json.dumps(...)`, no `ensure_ascii`). The glTF spec allows this: "Non-ASCII characters stored in glTF JSON **MAY** be escaped", while recommending UTF-8 output; names are optional and not unique. https://registry.khronos.org/glTF/specs/2.0/glTF-2.0.html (JSON Encoding; Indices and Names)
- **tested** (synthetic armature with 全ての親, センター, 上半身, 左腕, 右ひざ, 左f_1, q_0_3, Bone_HairA01_L, 裙2内+, あ and a long name; mesh named `mesh体`; shape keys まばたき, あ, にやり; material `颜`; image `颜.png`): glTF Separate and GLB export both ran without error, and reading the JSON back gave every bone node name, the material name, `targetNames` and the image name unchanged.
- Known bugs: I found none for non-ASCII names. The GitHub issue search on KhronosGroup/glTF-Blender-IO returned no issue about Unicode or non-ASCII names or file names (search terms: non-ASCII, unicode, japanese, utf-8, special characters; the search is coarse, so this is absence of evidence). https://github.com/KhronosGroup/glTF-Blender-IO/issues
- Option "Export Deformation Bones only" (`export_def_bones`) drops non-deform bones, which would drop the `_dummy_` and `_shadow_` helper bones. Source: Blender.app: `.../io_scene_gltf2/__init__.py` (`export_def_bones`); MMD Tools: `core/bone.py` (`use_deform = False`).

### 3.2 Blender FBX exporter (version 5.15.0, bundled Python add-on)

- Names are written as UTF-8 bytes: model, bone, node attribute, geometry, material, video and blend-shape sub-deformer names are all `name.encode()` (Python's default is UTF-8) joined to their class with the `\x00\x01` separator; layer, texture file name and relative file name use `add_string_unicode` (`.encode('utf8')`). Source: Blender.app: `Contents/Resources/5.2/scripts/addons_core/io_scene_fbx/export_fbx_bin.py` (for example `fbx_name_class(ob_obj.name.encode(), b"Model")`, `fbx_name_class(shape.name.encode(), b"SubDeformer")`, `elem_data_single_string_unicode(fbx_tex, b"RelativeFilename", fname_rel)`), `encode_bin.py` (`add_string_unicode`), `fbx_utils.py` (`FBX_NAME_CLASS_SEP`, `get_bid_name`).
- Blend shapes are exported as a `BlendShape` deformer with one channel per shape key, named after the shape key. Source: same file, `fbx_data_mesh_shapes_elements` (lines around 799 to 844).
- Texture files: `path_mode` COPY copies the file (optionally embedding); `AUTO` keeps a path. **tested**: with `path_mode="COPY", embed_textures=False` a `t.fbm` folder with `颜.png` appeared, and the binary FBX contained the UTF-8 byte sequences for 全ての親, 左腕, 颜, 裙2内+, まばたき and にやり. Source: same file, `fbx_data_texture_file_elements`, `ExportSettings` media settings.
- Known bugs: none found for the exporter. FBX has no formal text-encoding rule in the exporter or the bundled docs; readers decide. Unreal and PlayCanvas forum posts report Unicode names becoming `?` or breaking publishing on import (secondary, other engines, 2015 and earlier): https://forums.unrealengine.com/t/importing-fbx-file-containing-unicode-names/311011 , https://forum.playcanvas.com/t/fbx-import-issue/1155
- Constraints (IK, append) are not carried as constraints, only as baked animation (Blender FBX docs: https://projects.blender.org/blender/blender-manual/src/branch/main/manual/files/import_export/fbx.rst). The exporter source does no name filtering, so `.` in `Arm.L` is written as is.

### 3.3 VRM Add-on for Blender (v4.10.5, released 2026-11-11)

Not installed in the local Blender, so everything here is read from the tagged source. https://github.com/saturday06/VRM-Addon-for-Blender/releases/tag/v4.10.5

- Export goes through Blender's own glTF exporter (`bpy.ops.export_scene.gltf`), so node, bone, material and shape-key names are the Blender names as in 3.1. Source: `src/io_scene_vrm/external/io_scene_gltf2_support.py` (`_invoke_export_scene_gltf`).
- The add-on then rewrites the GLB JSON with `ensure_ascii=False`, with the comment "UniVRM 0.56.3 cannot import a json containing unicode escape chars into Unity Editor." So VRM output carries raw UTF-8, not `\u` escapes. Source: `src/io_scene_vrm/common/gltf.py` (`json.dumps(..., ensure_ascii=False)`). The matching UniVRM bug (texture names with `\u` escapes broke import) was closed in 2021: https://github.com/vrm-c/UniVRM/issues/476 and https://github.com/vrm-c/UniVRM/pull/719 . Both are old; the escape issue concerns UniVRM, not the glTF files Blender writes.
- **Humanoid bones**: the add-on has an automatic assignment (operator `vrm.assign_vrm1_humanoid_human_bones_automatically`, label "Automatic Bone Assignment") that tries a list of rig-family mappings and keeps the one with the most matches: MMD, Biped, Mixamo, MPFB, Unreal, Ready Player Me, Reallusion, CATS, Rocketbox, Rigify meta-rig, VRoid and the add-on's own naming; if the required count is short it falls back to a structure-based guess. Source: `src/io_scene_vrm/common/human_bone_mapper/human_bone_mapper.py` (`create_human_bone_mapping`), `src/io_scene_vrm/editor/vrm1/ops.py`.
- The **MMD mapping reads MMD Tools' `name_j`**, not the Blender bone name, so L/R renaming or English translation of Blender names does not matter for it. It maps 頭 to head, 首 to neck, センター to hips, 上半身 to spine, 上半身2 to chest, 左右肩, 左右腕 (upper arm), 左右ひじ, 左右手首 (or 左右手) to hand, 左右足 (upper leg), 左右ひざ, 左右足首, 左右つま先 or 左右足先EX to toes, 左右目 to eyes, and the finger bones 親指０ to 小指３. It returns an empty mapping unless **all** VRM-required bones are found. Source: `src/io_scene_vrm/common/human_bone_mapper/mmd_mapping.py` (`MMD_BONE_NAME_AND_HUMAN_BONE_SPECIFICATION_PAIRS`, `create_config`). Not mapped: 全ての親, 下半身, twist bones, D bones.
- The general (non-MMD) matcher canonicalises names (full-width to ASCII, camel case split, case folded, and the tokens `l`, `左` become `left`, `r`, `右` become `right`), then compares. Source: same folder, `human_bone_mapper.py` (`_canonicalize_bone_name`).
- **Expressions**: the automatic assignment (operator `vrm.assign_vrm1_expressions_automatically`, label "Assign Auto-Detected Shape Keys"; also `vrm.assign_vrm1_expressions_from_mmd`, label "Assign MMD Shape Keys") matches **exact Blender shape key names**: あ to aa, い to ih, う to ou, え to ee (or えー at 0.5), お to oh, まばたき to blink, ウィンク and ウィンク右 (also the `２` forms and half-width ｳｨﾝｸ２) to blink left and right, 笑い or にこり to happy, なごみ to relaxed, 怒り to angry, 困る to sad, びっくり to surprised, 上 and 下 to look up and down. Source: `src/io_scene_vrm/common/shape_key_mapper/mmd_mapping.py` (`VRM1_PRESET_TO_MMD_SHAPE_KEY_MAPPING`), `src/io_scene_vrm/editor/vrm1/ops.py` (`_add_shape_keys_to_vrm1_expressions`: `key_block_name in existing_key_block_names`). にやり is not in the table. Shape keys renamed to English first would not match this table (they could match the VRChat, Ready Player Me or ARKit tables if the names happen to equal theirs, same file).
- MMD rigid bodies can also feed spring bones (`_assign_spring_bone1_from_mmd`); that is the previous ticket's concern. Source: `src/io_scene_vrm/editor/spring_bone1/ops.py`.
- In the VRM file itself, humanoid bones, expression binds and spring bones refer to **glTF node and morph indices**, never to names. https://github.com/vrm-c/vrm-specification/blob/master/specification/VRMC_vrm-1.0/humanoid.md (`"hips": {"node": 1}`), https://github.com/vrm-c/vrm-specification/blob/master/specification/VRMC_vrm-1.0/expressions.md (`morphTargetBinds`: `node`, `index`, `weight`). Custom expression names are free text apart from not equalling a preset name (same page, "Custom Expressions"). The spec puts no ASCII rule on node, bone or material names.

## 4. What humanoid retargeting expects, per route

| Route | Mapping mechanism | What it needs from names | Source |
|---|---|---|---|
| VRM 1.0 (VRM add-on) | The file lists humanoid bones by node index. Required: hips, spine, head, and on each side upper leg, lower leg, foot, upper arm, lower arm, hand. Shoulders, chest, upper chest, neck, toes, eyes, jaw and fingers are optional. Parent chain is fixed, but non-humanoid bones may sit between humanoid bones. Each humanoid bone must be unique. | Nothing at runtime. In Blender, assignment is by hand, or auto (section 3.3), where the MMD mapping uses `name_j`. | https://github.com/vrm-c/vrm-specification/blob/master/specification/VRMC_vrm-1.0/humanoid.md |
| Godot 4.7 BoneMap + SkeletonProfileHumanoid | Scene import dialog, Skeleton3D node, "Retarget > Bone Map": new BoneMap, new SkeletonProfile, preset SkeletonProfileHumanoid. Profile has 56 bones incl. `Root`; required: Hips, Spine, Head, Left/Right Shoulder, UpperArm, LowerArm, Hand, UpperLeg, LowerLeg, Foot. Auto-mapping runs when the profile is set; any missing or duplicate mapping is flagged but does not block import. Mapped bones can be renamed to the profile names (Bone Renamer). | Can map arbitrary names by hand. Auto-mapping is **pattern matching on English words** (docs: "we recommend to use common English names for bones"). Hips guess uses the words `hip`, `pelvis`, `waist`, `torso`, `spine`; **if no Hips candidate is found, auto-mapping aborts**. Other picks use `foot|ankle`, `knee`, `leg`, `thigh`, `toe`, `hand|wrist`, `shoulder|clavicle|collar`, `elbow`, `arm`, `neck`, `head|face`, `eye`, `jaw`, with side detected from `left`/`right` or a lone `l`/`r` token, plus the hierarchy. The VRM route skips this: godot-vrm builds the BoneMap from the file's humanBones node indices. | https://github.com/godotengine/godot-docs/blob/4.7/tutorials/assets_pipeline/retargeting_3d_skeletons.rst ; https://github.com/godotengine/godot/blob/4.7.2-stable/editor/scene/3d/bone_map_editor_plugin.cpp (`BoneMapper::auto_mapping_process`, `search_bone_by_name`, `guess_bone_segregation`) ; https://github.com/godotengine/godot/blob/4.7.2-stable/scene/resources/skeleton_profile.cpp (`SkeletonProfileHumanoid`) ; https://github.com/V-Sekai/godot-vrm/blob/master/addons/vrm/1.0/VRMC_vrm.gd (around line 1002 to 1013: `BoneMap.new()`, `set_skeleton_bone_name` from `humanBones[...]["node"]`) |
| Unity 6 Humanoid avatar | Model importer Rig tab, Animation Type Humanoid, Avatar Definition "Create From This Model". Unity "tries to match up the existing bone structure to the Avatar bone structure", usually "by analyzing the connections between bones in the rig". Needs at least 15 bones loosely like a human skeleton, and a T-pose for good results. Manual mapping in Avatar Mapping tab (Clear, Sample Bind-pose, Automap, Enforce T-Pose). Scripts can supply the mapping through `ModelImporter.humanDescription` or build an avatar from a `HumanDescription` (`HumanBone.humanName` plus `boneName`, the Transform name). | Names are a hint, not a requirement: "name your bones in a way that reflects the body parts they represent. For example, "LeftArm" and "RightForearm"". Auto-matching by names for Japanese bone names is not documented (UNVERIFIED). Explicit `HumanDescription` mapping accepts any Transform names (this is how UniVRM builds the avatar from VRM humanBones). | https://docs.unity.com/en-us/engine/6000.0/manual/assets-and-media/asset-types/models/importing/configuringthe-avatar ; https://docs.unity.com/en-us/engine/current/script-reference/unityeditor/modelimporter/humandescription ; https://docs.unity.com/en-us/engine/current/script-reference/unityengine/humanbone/boneName ; https://github.com/vrm-c/UniVRM/blob/master/Packages/UniGLTF/Runtime/UniHumanoid/AvatarDescription.cs (`HumanBone`, `boneName`, `humanName`) |
| Mixamo upload | Unrigged FBX, OBJ or ZIP: Mixamo's auto-rigger places its own skeleton from marker positions, so the mesh's bone names are irrelevant. A rigged FBX (embed media on) is mapped to Mixamo's system instead. | For a rigged upload, mapping works from names "similar to the HIK or Biped" conventions; an Adobe employee reply says it fails "in less than 5% of cases" and that "using a standard naming convention helps". It is not documented whether MMD Japanese names or MMD Tools' English words (Arm, Knee, UpperBody) are recognised (UNVERIFIED). | https://helpx.adobe.com/creative-cloud/help/mixamo-rigging-animation.html (**secondary**: page returned 403 to my fetch tool; the wording on upload formats and "Map a rigged character" is from a search-result excerpt); https://community.adobe.com/t5/mixamo-discussions/pre-rigged-blender-character-quot-unable-to-map-your-existing-skeleton-quot/td-p/12171238 (read; staff reply 2021-07-23) |

Godot's SkeletonProfileHumanoid marks Shoulder as required, which VRM 1.0 does not (skeleton_profile.cpp and humanoid.md links above).

## 5. Importers

### 5.1 Godot 4.7 (read at tag 4.7.2-stable)

glTF importer (`modules/gltf/`):

- Scene (non-bone) node names go through `String::validate_node_name()`, which replaces `.`, `:`, `@`, `/`, `"` and the unique-name prefix `%` with `_`. Kanji, kana and Chinese characters are untouched. So a mesh object `体.001` becomes `体_001`. Source: https://github.com/godotengine/godot/blob/4.7.2-stable/core/string/ustring.cpp (`invalid_node_name_characters`, `validate_node_name`), https://github.com/godotengine/godot/blob/4.7.2-stable/modules/gltf/gltf_document.cpp (`_assign_node_names`, `_gen_unique_name_static`).
- **Bone names** are handled separately: joint nodes skip `_assign_node_names`, and the skeleton builder only replaces `:` and `/` with `_`, then makes the name unique per skeleton (naming version 2, the default value in the 4.7 source). So `.L` and `.R` suffixes and kana or kanji survive in bone names; `:` and `/` do not. Source: https://github.com/godotengine/godot/blob/4.7.2-stable/modules/gltf/skin_tool.cpp (`_create_skeletons`, `_gen_unique_bone_name`, `_sanitize_bone_name`); https://github.com/godotengine/godot/blob/4.7.2-stable/modules/gltf/gltf_document.h (`_naming_version = 2`).
- Blend shape names come from `extras.targetNames` as written (fallback `morph_<n>`). The editor and C# can look one up with `MeshInstance3D.find_blend_shape_by_name(name)` (C#: `FindBlendShapeByName`) and set it with `set_blend_shape_value(idx, value)`; the property path form is `blend_shapes/<name>`. Source: `gltf_document.cpp` (`add_blend_shape(bs_name)` with `target_names`); https://github.com/godotengine/godot/blob/4.7.2-stable/scene/3d/mesh_instance_3d.cpp (`find_blend_shape_by_name`, `blend_shapes/%s` properties); https://github.com/godotengine/godot/blob/4.7.2-stable/doc/classes/MeshInstance3D.xml.
- Material names are used as given (`material->set_name(material_dict["name"])`). Image names are reduced to base name and `validate_filename()` (replaces filesystem-reserved characters only). External image `uri` values are percent-decoded and loaded through `ResourceLoader` by path, so `%E9%A2%9C.png` finds `颜.png`. Source: `gltf_document.cpp` (`_parse_images`, `_parse_materials`).
- Animations in glTF address nodes by index; Godot builds NodePath tracks of the form `Skeleton3D:<bone name>`, so tracks follow whatever the sanitised bone name is. Source: `gltf_document.cpp` (bone TRS tracks use `A/B/C/Skeleton3D:bone_name`).
- Known bugs: the GitHub issue search for Unicode, Japanese and non-ASCII names in godotengine/godot returned nothing about glTF bone, blend shape or material names (search is coarse). A closed 2021 change relaxed over-strict scene name sanitising in the glTF document (#45545, for #45544). https://github.com/godotengine/godot/pull/45545

FBX importer (`modules/fbx/`, uses ufbx):

- Names are decoded as UTF-8 (`String::utf8(...)`), blend shape names come from the blend channel name (fallback `morph_<n>`), material names as given, texture file paths use the file name part and are loaded by `ResourceLoader`. Scene node names go through the same `validate_node_name`. Source: https://github.com/godotengine/godot/blob/4.7.2-stable/modules/fbx/fbx_document.cpp (`_as_string`, `_gen_unique_name`, `_parse_images`).

macOS file names:

- Godot's macOS directory listing normalises file names to Unicode NFC (precomposed) with `precomposedStringWithCanonicalMapping`, which is the fix for macOS file systems that can hand back decomposed names. This matters for kana with dakuten (が, ぱ), not for CJK ideographs such as 颜.png. Source: https://github.com/godotengine/godot/blob/4.7.2-stable/platform/macos/dir_access_macos.mm (`fix_unicode_name`). Whether any issue remains for the specific file names of this model: **UNVERIFIED** (Godot is not installed).

### 5.2 Unity 6

- No first-party statement about non-ASCII names was found in the Unity manual pages read (Avatar configuration, blend shapes, `Mesh.GetBlendShapeIndex`, `Transform.Find`) and the Unity issue tracker searches returned nothing on non-ASCII bone, blend shape, material or texture names. Behaviour of Unity's FBX importer (closed source) with Japanese or Chinese names is **UNVERIFIED**; so are asset-database effects of Chinese texture and file names on macOS.
- Name lookups in C# are by exact string: `Mesh.GetBlendShapeIndex(string)` returns -1 when absent and "The name comparison is case-sensitive". https://docs.unity.com/en-us/engine/current/script-reference/unityengine/mesh/getblendshapeindex
- `Transform.Find` treats `/` as a path separator and "does not work properly if you have '/' in the name of a GameObject". https://docs.unity.com/en-us/engine/current/script-reference/unityengine/transform/find
- glTF in Unity needs a package (no built-in importer is documented here). glTFast reads `extras.targetNames` and passes each name to `Mesh.AddBlendShapeFrame(name, ...)`, falling back to the index. Source: https://github.com/atteneder/glTFast/blob/main/Runtime/Scripts/MorphTargetsGenerator.cs and `Runtime/Scripts/Schema/Mesh.cs` (`targetNames`). Whether it accepts the `\uXXXX` escapes Blender's exporter writes: UNVERIFIED (UniVRM had the issue in 2021 and fixed it; the VRM add-on's comment concerns UniVRM 0.56.3).
- Unity's FBX importer also exposes names that matter for Humanoid: a Humanoid avatar needs unique Transform names for mapped bones (secondary reports of "Ambiguous Transform" errors with duplicate bone names: https://www.daz3d.com/forums/discussion/comment/8476606 ; not first-party).

## 6. Summary table (facts only)

| Item | Non-ASCII survives? | English rename available? | Humanoid mapping needs English? | Source section |
|---|---|---|---|---|
| Bone names in Blender after MMD Tools import | Yes (stored as Unicode); `.L`/`.R` suffix by default | Yes: import dictionary, Translate button (BLENDER mode), Global Translation popup, custom CSV | n/a | 2 |
| Morph / shape key names | Yes | Table covers few of this model's names (照れ yes; まばたき, あ, にやり no); custom CSV or batch script possible | VRM auto-assign needs the exact Japanese names | 2.5, 3.3 |
| Material names (Chinese) | Yes | No Chinese entries; manual or CSV | No | 2.5 |
| Texture file names (Chinese) | Yes (glTF percent-encodes the uri; FBX copies the file) | No tool renames them | No | 2.6, 3.1, 3.2 |
| `.pmx` file name | Yes | No | No | 2.6 |
| glTF export | Yes, raw names, `\u` escaped in JSON | n/a | n/a | 3.1 |
| FBX export | Yes, UTF-8 | n/a | n/a | 3.2 |
| VRM add-on export | Yes, raw UTF-8 JSON | n/a | VRM stores node indices | 3.3 |
| Godot glTF / FBX import | Yes; scene nodes: `.`, `:`, `@`, `/`, `"`, `%` become `_`; bones: only `:` and `/` | n/a | BoneMap by hand or by English-word auto-mapping | 5.1 |
| Unity import | UNVERIFIED | n/a | Hint only; explicit `HumanDescription` maps any names | 5.2 |
| Mixamo | UNVERIFIED for file names | n/a | Rigged upload expects HIK/Biped-like names; unrigged upload gets Mixamo's own rig | 4 |

## 7. Unverified

- Everything about the real model: which standard MMD bones exist (腰, 上半身2, 肩, 足先EX), whether any two Japanese bone names collapse to one English name, the exact count and names of helper bones behind 665 versus 603, and the full list of morph names the dictionary would leave in Japanese.
- Auto-mapping outcomes in Godot (BoneMap auto-mapping on MMD Tools' English names) and Unity (Humanoid automap on those names): no engine installed, none run. Only the code paths and documented rules are stated. Whether Godot's Hips guess succeeds depends on a bone named with `hip`, `pelvis`, `waist`, `torso` or `spine`; with the dictionary that can only come from 腰 (Waist), and I could not check that the model has one.
- Unity importers and the Unity asset database with Japanese or Chinese bone, blend shape, material and file names, including how an FBX blend shape name is presented; glTFast with `\u`-escaped JSON.
- Mixamo: whether a rigged upload with MMD names maps (documented only as "HIK or Biped-like names"), and how Mixamo treats Chinese texture file names in a ZIP. The Adobe help page could not be fetched (403); its text is from a search excerpt.
- Whether the macOS file system and Godot's editor handle every file name in the real `tex/` folder (the NFC fix covers kana with dakuten, not anything else I could check).
- VRM add-on behaviour was read from v4.10.5 source on GitHub, not run; the add-on is not installed in this Blender, so the VRM export path was not exercised and the MMD humanoid auto-map was not tested against a real MMD Tools model.
- End-to-end run of PMX import with a dictionary, then glTF, FBX or VRM export on the real model.
- Whether Blender's 63-byte name limit truncates any bone, shape key or material name of the real model (observed only on a synthetic 90-byte bone name; I did not locate the limit's source).
- Non-ASCII bug reports for Blender's glTF and FBX exporters and for Godot's importers: none found, but the issue-tracker searches I could run were coarse, and the Blender bug tracker (projects.blender.org) was not searched.

## 8. Sources

- MMD Tools v4.5.14 (installed extension; upstream https://github.com/MMD-Blender/blender_mmd_tools): `translations.py`, `utils.py`, `operators/translations.py`, `operators/fileio.py`, `operators/model_validation.py`, `core/translations.py`, `core/model.py`, `core/bone.py`, `core/pmx/importer.py`, `core/vmd/importer.py`, `properties/translations.py`, `properties/morph.py`, `panels/sidebar/model_production.py`, `panels/sidebar/model_setup.py`.
- Blender 5.2.2 LTS app bundle: `Contents/Resources/5.2/scripts/addons_core/io_scene_gltf2/` (version 5.2.40) and `.../io_scene_fbx/` (version 5.15.0).
- glTF 2.0 specification: https://registry.khronos.org/glTF/specs/2.0/glTF-2.0.html ; source text https://github.com/KhronosGroup/glTF/blob/main/specification/2.0/Specification.adoc
- VRM 1.0 specification: https://github.com/vrm-c/vrm-specification/tree/master/specification/VRMC_vrm-1.0
- VRM Add-on for Blender v4.10.5: https://github.com/saturday06/VRM-Addon-for-Blender/tree/v4.10.5
- Godot 4.7.2-stable source: https://github.com/godotengine/godot/tree/4.7.2-stable ; docs: https://github.com/godotengine/godot-docs/blob/4.7/tutorials/assets_pipeline/retargeting_3d_skeletons.rst ; godot-vrm: https://github.com/V-Sekai/godot-vrm
- Unity 6 docs on docs.unity.com (links inline); UniVRM https://github.com/vrm-c/UniVRM ; glTFast https://github.com/atteneder/glTFast
- Adobe Mixamo help and community thread (links inline).
