# Conjure prototype (PROTOTYPE, throwaway)

The Chair's Conjure and Dismiss in the transparent Overlay at about 250 pt, in her chosen look (variant B of #16,
"Fineline + cast shadows", bloom off). Three structurally different variants, switchable live.
It answers issue #23, "How do Conjure and Dismiss look in the engine?". It is not the app.

**Question:** do Conjure and Dismiss read as her water magic at 250 pt over light and dark desktops, without the
particles' soft alpha going muddy or haloed? What starting scale and spring look right, what should the timings be,
and can the ripple, micro-bubbles or stars be cut and still read?

## Run

```sh
./run.sh                 # the Overlay across the bottom of the screen; Space plays a cycle
./run.sh --autoplay      # same, and plays one cycle straight away
./run.sh --shots [DIR]   # render every variant's Conjure and Dismiss at a fixed 60 fps, composite, quit
```

The model is third-party and git-ignored. `run.sh` finds it in the main working copy
(`vodyanitsa_genshin_impact_character/`). It reuses a `model/vodyanitsa.glb` another checkout has already exported,
or exports one with Blender (`renders/conversion/gltf-route/export_glb.py`). Then it builds the C# and starts
Godot 4.7.2 .NET.

Shots go to `renders/conjure-prototype/shots/` in the main working copy (git-ignored, under `renders/`):
- `frames/` straight-alpha PNG per frame: `<A|B|C>_<conjure|dismiss>_<mix|add>_<frame>.png`
- `sheets/` one contact sheet per variant × sequence × blend. It has one block per background (white, mid-grey,
  dark busy) and shows every 2nd frame with its time.
- `zoom/` 3× nearest-neighbour crops of the Chair region (real pixels, to judge fringes): Conjure over each
  background, Dismiss over white and dark.
- `video/` `<V>_<bg>.mp4` Conjure then Dismiss at 60 fps, plus `_slow4x`. Needs ffmpeg.

Composites are premultiplied "over" in sRGB, which is how the macOS window server does it.

## Keys

Click her first so the window has keyboard focus. Clicks elsewhere in the strip pass through to the desktop.

| Key | Does |
|---|---|
| Space | one full cycle: standing → Conjure → sit (once the Chair has been whole 0.1 s) → hold 2 s → stand → Dismiss → hold 1.5 s |
| C / D | Conjure only (from standing) / Dismiss only (from seated) |
| ← / → or 1 2 3 | variant A, B, C |
| T | time scale 1× / 0.5× / 0.25× |
| [ / ] | Chair starting scale −/+ 0.05 (default 0.85) |
| - / = | spring stiffness −/+ 50 (default 600) |
| , / . | spring damping −/+ 2 (default 28, ζ ≈ 0.57: a small bounce, ~1.7% overshoot from 0.85) |
| P | particle blend: mix (premultiplied, sRGB-compensated) / additive |
| H | hide the pill |
| Q / Esc | quit |

Every change prints the full state (variant, timings, scale, spring, blend, time scale) to stdout and updates the pill.
All timings and look numbers live in one block at the top of `Main.cs`.

## Variants

- **A As specified** (#8): Floor ripple 0–0.25 s. The Chair starts at 0.20 s: it springs from 0.85 scale and fades
  in over 0.12 s. Eye-close (`まばたき` morph) for 0.2 s from the Chair's start. In the last 20% of the Chair's move,
  4 four-point stars (cyan, green, gold) and 5 micro-bubbles appear, all gone within 0.45 s. Dismiss (0.2 s):
  ripple, the Chair swells 5% and fades out over 0.12 s, and 22 cyan wisps fly off its surface.
- **B Pared down**: the Chair spring plus the ripple only. Dismiss is the reverse spring (back to the starting
  scale) with a fade, plus the ripple. It answers "what can be cut and still read".
- **C Water-formed**: the Chair doesn't scale. It condenses out of water: a noisy height threshold sweeps up
  (ease-out, 0.25 s) with a bright cyan edge, and the fresh part is tinted water-cyan, fading out over 0.25 s.
  Dismiss sweeps the threshold down (ease-in, 0.2 s) and wisps break off the edge. Ripple and micro-bubbles, no stars.

## How the blending is kept honest

Godot blends a transparent viewport premultiplied in linear space, but the window server composites premultiplied sRGB.
- **Particles and ripple (mix):** they emit `to_lin(c·a)/a`, so the stored pixel is exactly the sRGB `c·a`.
  Soft edges keep their colour instead of going pale over dark desktops.
- **Additive (P):** Godot's add mode only adds a² to alpha. On white it mostly adds light to white, so it nearly
  vanishes. That is the comparison P shows.
- **The fading Chair (A/B):** it uses `blend_premul_alpha`, with its linear colour scaled by a^2.2 and alpha a.
  A plain alpha fade went milky and pale on dark backgrounds; this fade stays a true fade.

## Placeholder / known rough edges

- **No sit or stand clips.** The pose is a 0.3 s smoothstep slerp across bones between two hand-posed placeholders.
  Her legs pass through the cushion mid-lerp, the seated skirt doesn't follow the thighs, and the hair and Tails pass
  through the Chair.
- **Chair look:** the procedural pearl-shell Chair from the look prototype. Its hull outline is switched off while it
  fades or dissolves.
- **Chair shadow:** the Chair's cast shadow switches on and off at 50% opacity, and its contact blob fades with it.
- **"Whole":** opaque and within 2% of full size. With the default spring that is about 0.12 s after the Chair starts,
  so she sits at ~0.42 s, slightly before the stars (0.40–0.85 s) are done.
- **Time scale only:** T slows the simulation. Real time is unchanged.
- **Shadow maps:** stair-stepping on the Floor shadow, carried over from the look prototype.
