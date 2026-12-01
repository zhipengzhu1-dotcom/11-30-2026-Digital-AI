# Look prototype (PROTOTYPE, throwaway)

Three looks for her and the Chair in the transparent overlay at ~250 pt, switchable with ←/→.
Answers issue #16, "How should she look in real time, with lighting and shadows?". It is not the app.

## Run

```sh
./run.sh                # the overlay, across the bottom of the screen
./run.sh --shots [DIR]  # render every variant to PNGs (default renders/look-prototype/shots/), then quit
```

The model is third-party and git-ignored. `run.sh` finds it in the main working copy
(`vodyanitsa_genshin_impact_character/`), exports `model/vodyanitsa.glb` with Blender on first run
(using `renders/conversion/gltf-route/export_glb.py`), builds the C# and starts Godot 4.7.2 .NET.

## Keys

Click her first so the window has keyboard focus. Clicks elsewhere in the strip pass through to the desktop.

| Key | Does |
|---|---|
| ← / → or 1 2 3 | variant A Fineline flat, B Fineline + cast shadows, C Lit 3D |
| S | seated on the Chair / standing |
| Z | 3x inspect zoom on head and chest |
| B | bloom on/off (style params; C starts with it on) |
| G | glint overlays (髮+, 裙2+, 裙2内+) on/off |
| H | hide the pill label |
| Q / Esc | quit |

Every change prints the full state to stdout.

## Variants

- **A Fineline flat**: toon shader from `style/fineline.json`, one sun, no shadow maps, soft contact blob.
- **B Fineline + cast shadows**: A plus shadow mapping quantised through the same ramp, and a shadow catcher on the Floor.
- **C Lit 3D**: softer ramp (0.15), key + cool fill + back rim lights, body normal map, cast shadows, bloom on.

Shots: each variant × seated/standing × normal/zoom × bloom off/on, saved as straight-alpha PNGs
plus `_grey` and `_busy` composites (premultiplied "over", as the window server does).
