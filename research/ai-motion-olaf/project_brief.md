# Project brief: an ambient 3D desktop companion

A personal desktop app (one Apple Silicon MacBook, macOS 15, never distributed) shows an anime-style 3D character who lives on the desktop. Vocabulary is in `glossary.md`; use it.

## Standing decisions (fixed)
- Real-time 3D in Godot 4 .NET; runtime code is C#. Offline asset prep may use any tool (Blender 5.2 with the MMD Tools add-on is installed; Python is fine).
- The Model is an MMD rig: 603 bones, Japanese bone names, leg IK, 65 face morphs. It has no animations of its own.
- She is drawn about 250 pt tall in a transparent click-through Overlay strip at the bottom of the screen, moving only left/right along the Floor.
- v1 is Ambient: no chat, voice, LLM calls or reactions to clicks. She acts on her own.
- Keep everything very simple: when two options both work, the simpler one wins.
- Sway (hair, skirt, Tails) is a separate decision: engine spring bones are the leading candidate.

## Behaviour set (decided)
Seated Rest (home state, 3-8 min at a time), Get up, Walk (slow stroll, in 1-3 legs, 15-40% of screen width each), Standing Rest (2-6 s), Sit down (onto a conjured round backless Chair, seat top 0.45 m). One seated Gesture: tidying her Fringe, every 40-90 s. Layers under everything: a 2 s breathing loop, blinks (~0.25 s every 3-6 s), an occasional closed-eye smile. Mostly still. Weighted-random scheduling within ranges is already decided and is plain code.

## The open decision: the motion source
The motion source is where each motion (the clips above plus the breathing layer) comes from and how it gets onto her skeleton. The researched options so far were all human- or stock-authored: MMD .vmd clips from creators baked in Blender, Mixamo clips retargeted in Blender, or hand-keying in Blender.

The project owner now wants the motion source to be **completely AI driven**, and points to Disney's robotic Olaf, shown at the end of Jensen Huang's NVIDIA GTC 2026 keynote (16 March 2026), as the inspiration. Reference video of her in the game exists locally (gameplay captures of her rest pose, two idle animations, walking, a seated pose), which a video-to-motion model could read.
