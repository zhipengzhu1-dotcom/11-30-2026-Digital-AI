# Which C# engines can run a transparent click-through overlay on macOS?

Research for issue #2 of the wayfinder map. Facts only; the engine choice is made in a separate ticket.
Researched 2026-11-30. Target: Apple Silicon (M4 Max), macOS 15 (Sequoia), personal use, runtime code in C#.

Nothing was run on a machine for this ticket (no engine or .NET SDK is installed). Every statement below comes from engine docs, engine or library source code, issue trackers, or release notes. Anything that could only be settled by running a prototype is marked **UNVERIFIED** in the text and collected at the end.

## Summary table

| | Per-pixel window transparency on macOS | Click-through where nothing is drawn | Bloom keeps correct alpha | Setup cost | Licence (personal use) |
|---|---|---|---|---|---|
| **Godot 4.7 .NET** | Built in (project settings and `DisplayServer` flags), macOS implemented | Built in, but as a polygon region or whole-window flag, polled each frame by the engine; not true per-pixel | Source suggests glow adds colour and leaves alpha untouched; a 2019 tracker issue about glow with transparent backgrounds is still open; needs a test | Low: one download plus .NET SDK | MIT, free |
| **Unity 6 (URP)** | Not a Unity feature; needs a native plugin (maintained open-source one exists) | Via plugin: per-pixel opacity hit test or raycast hit test | Yes, if HDR is off and URP "Alpha Processing" is on; bloom code is alpha-aware | Medium: Unity Hub, account, large editor, plugin, URP settings | Personal plan free under 200k USD revenue and funding |
| **Stride 4.4** | macOS is supported as a code-only target; the window is a plain SDL2 window with only a whole-window opacity setter; the swapchain is hard-coded opaque. Needs engine source changes | None built in; would need native code | Not verified | High: no macOS editor, code-only workflow, `net10.0-macos` workload needs Xcode | MIT, free |
| **Native .NET (AppKit and Metal, or GLFW based library)** | Full control (`NSWindow` is directly reachable); with GLFW a one-hint setting | Whole-window `ignoresMouseEvents` only; per-pixel needs your own cursor polling | You write the post-process yourself, so yes by construction | Very high for AppKit plus Metal (write the renderer); medium for a GLFW library, but no shadows, toon or bloom out of the box | .NET and bindings are free open source; library licences not individually checked |

## Facts about the platform that apply to every option

- **Click-through is whole-window on macOS.** `NSWindow.ignoresMouseEvents` is a single boolean per window. Godot, GLFW and the Unity plugin all use it (sources below). Apple's reference page for it could not be fetched for this ticket (the page returned only its title), so the semantics are confirmed from how three independent codebases use it, not from Apple's wording.
- **Per-pixel click-through is therefore an app-side trick:** each frame, read where the cursor is, decide whether it is over the character, and flip `ignoresMouseEvents`. Once the window ignores events it receives no mouse-move events, so the cursor position has to come from a global query, not from window events.
- **Default behaviour of a clear window is not reliable.** An Apple Developer Forums thread (September 2023) reports that a fully transparent borderless `NSWindow` passed clicks through on macOS 13 and earlier but stopped doing so on Sonoma after repeated redraws; no Apple reply or fix is in the thread. A separate thread suggests that click-through effects depend on style mask flags and window properties and were fixed in macOS 26.3. So relying on the window server to click through alpha-0 pixels automatically is **UNVERIFIED on macOS 15**; every engine below explicitly toggles `ignoresMouseEvents` instead.
- **Always-on-top level differs between options.** Godot sets `NSFloatingWindowLevel` (above normal windows). The Unity plugin sets `popUpMenu` level plus the `fullScreenAuxiliary` collection behaviour (which lets the window appear over full-screen apps). Godot's macOS code sets collection behaviour only to `FullScreenPrimary`/`FullScreenAuxiliary` in fullscreen and popup paths, never "all Spaces".
- **macOS-side toolchain constraint on macOS 15.** The .NET for macOS workload (`dotnet/macios`) requires a matching Xcode. Release notes show Xcode 26.3 requires macOS 15.6 or newer, Xcode 26.4 and later require macOS 26.2 or newer, and the newest release (Xcode 27.2) requires macOS 26.6 or newer. So on macOS 15 the newest usable workload pairing is the Xcode 26.3 line (workload 26.2.10233, April 2026), installed via a workload set. This matters for any option that builds with the `macos` workload (Stride, native .NET). Godot and Unity (Mono backend) do not use that workload.
- **.NET versions (Microsoft Learn, updated 2026-11):** .NET 11 is the latest, .NET 10 is the supported LTS; .NET 8 and 9 are listed as no longer supported. Both 10 and 11 support macOS 15.

## Godot 4.7 .NET

Current stable is 4.7.2 (2026-08-18). A macOS universal .NET build is shipped as a ~191 MB zip in the official release assets (`Godot_v4.7.2-stable_mono_macos.universal.zip`). Godot's own Metal driver runs on Apple Silicon for both Forward+ and Mobile renderers (Godot docs, internal rendering architecture).

**Transparency.**
- Settings: `display/window/per_pixel_transparency/allowed` (default false), `display/window/size/transparent` (a hint) and `rendering/viewport/transparent_background` must all be enabled; `display/window/size/borderless` and `display/window/size/always_on_top` exist as project settings (ProjectSettings docs).
- `DisplayServer.WINDOW_FLAG_TRANSPARENT` doc: "Transparency support is implemented on Linux (X11/Wayland), macOS, and Windows, but availability might vary depending on GPU driver, display manager, and compositor capabilities." `is_window_transparency_available()` exists to check at runtime.
- macOS source (`platform/macos/display_server_macos.mm`): sets `setOpaque:NO`, window background to clear colour, and the layer to non-opaque. For a bordered window it uses a 0.004 alpha background so the shadow draws; a borderless window uses full clear.
- Known tracker items: a macOS transparent-window-turns-borderless bug (#103658) is closed. Embedded-game-window making transparency opaque in the editor (#104680) is closed. For a throwaway test, run the game as a separate window rather than embedded in the editor (the closed issue concerned the embedded window).

**Click-through.**
- `WINDOW_FLAG_MOUSE_PASSTHROUGH`: all mouse events go to whatever is behind; implemented on macOS.
- `DisplayServer.window_set_mouse_passthrough(PackedVector2Array region)`: "Sets a polygonal region of the window which accepts mouse events. Mouse events outside the region will be passed through." Doc note: on Windows the part outside the region is not drawn, on Linux X11 and macOS it is drawn (so the character stays visible).
- macOS implementation: every event-loop iteration the engine compares the cursor (`mouseLocationOutsideOfEventStream`) to the polygon and toggles `setIgnoresMouseEvents`. So it is a polygon test, not a per-pixel alpha test. A moving character needs the polygon updated by the game (for example from the silhouette or a simplified hull). Per-pixel alpha hit testing would have to be built on top (UNVERIFIED how well; e.g. polling the global cursor and sampling or ray-casting).
- The native `NSWindow` is not exposed directly: `DisplayServer.window_get_native_handle` offers an `NSView*` via `WINDOW_VIEW`, from which an `NSWindow` can be reached with Objective-C calls from C# (P/Invoke). That would be the way to add collection behaviour such as "all Spaces" or "over full-screen apps". UNVERIFIED in practice.

**Bloom/glow and alpha.**
- Godot tracker issue #28141 "WorldEnvironment Glow not working when background is transparent" is **open and labelled confirmed**, created 2019, last updated 2026-05-18. A Godot rendering maintainer's first reply: "The post-processing effects don't work with a transparent background, this is intentional. Its due to the way the effects are implemented." A user confirmed it still happens in 4.5.
- Current master source tells a more nuanced story: the Forward+ code explicitly disables **depth of field, screen-space reflections, sub-surface scattering, fog and the sky** in viewports with a transparent background (warnings in `renderer_scene_render_rd.cpp` and `render_forward_clustered.cpp`) but there is **no such guard for glow**; the glow code path runs, and the tonemap shader adds glow only to RGB (`frag_color = color`, alpha untouched). On macOS, a non-opaque Metal layer is composited as premultiplied alpha, so RGB glow over alpha 0 would likely show as an additive halo. This is an inference from reading code, **UNVERIFIED by running**; the open issue says the observed result is otherwise. A prototype is needed to settle bloom.
- Other known limit: 2D HDR mode changes alpha blending behaviour (#80868, open).

**Shading, outlines, shadows (spatial shader reference).** `diffuse_toon` and `specular_toon` render modes exist. `cull_front` allows inverted-hull outlines. `shadow_to_opacity` ("Lighting modifies the alpha so shadowed areas are opaque and non-shadowed areas are transparent") gives a shadow-catcher ground plane that composites a real cast shadow onto the desktop. Stencil-based outlines exist but docs say "Stencil support is experimental". Real-time directional light shadows are standard.

**Setup cost.** Download one zip; install a .NET SDK (docs page says Godot 4.5 requires .NET 8 or later; .NET 8 is now out of support, so install .NET 10; whether 4.7 raised the minimum was not verified). No Xcode is needed to run from the editor. C# is a first-class language in the .NET build; web export of C# is not supported (irrelevant here).

**Licence.** MIT (repository `LICENSE.txt`). Free.

## Unity 6 (URP)

**Editor/player facts (Unity 6.3 system requirements page).** Editor on macOS needs Ventura 13 or newer, Apple M1 or above supported. The page states Rosetta 2 is required for Apple Silicon devices running the Editor; a Unity forum thread (2026) says the Apple Silicon Editor still relies on Rosetta 2 for some components, and a Unity staff reply says that dependency will be removed for releases after macOS 27. The macOS player needs Monterey 12 or newer, Apple Silicon supported, Metal. IL2CPP builds need Xcode; the Mono backend does not (UNVERIFIED which backend the plugin below works best with).

**Transparency.** There is no Unity API for it. A Unity issue-tracker entry ("mac application with a transparent background will become black when the application's window size is changed", status Won't Fix) says window transparency is not a Unity feature and behaviour may change across versions if you set `NSWindow` properties yourself. The standard approach is a native plugin that sets `isOpaque = false`, clear window background, and clear non-opaque layer background on the content view (as in the open-source library below), with the camera clearing to alpha 0.

**Maintained plugin: UniWindowController (UniWinC).** MIT licence, 762 stars, last push 2026-05-11, last tagged release v0.9.8 (2025-11-17). Supports Windows and macOS standalone builds; development environment stated as Unity 2022.3.22f1 with macOS 15.3. Source for the macOS bundle is in the repo (Swift, `Xcode/LibUniWinC`). Relevant behaviour:
- Settings: `isTransparent`, `isTopmost`, `isClickThrough`, `isHitTestEnabled`, window position and size, window drag helper.
- Click-through: automatic hit test with two modes. "Opacity" reads whether the pixel under the cursor is transparent (matches appearance, "heavy processing") and flips click-through; "Raycast" tests colliders (lightweight). This is the per-pixel behaviour the ticket asked about.
- Topmost on macOS sets `fullScreenAuxiliary` plus `popUpMenu` level (shows above full-screen apps). Open request #111: make it stay below the menu bar.
- Limitations stated by the author: transparency does not work in the Unity Editor (build to test); single window only; "not fully tested, may be unstable".
- Recent macOS issues: crash on Unity 6 on macOS (fixed in PR/issue #105, 2026-03-04, hits clicking another window in Play Mode and sometimes quitting a build with Cmd+Q); builds made on Windows can fail to load the bundle because of code-signature mismatch (#92; fix is ad-hoc re-signing); an Apple-Silicon-only rebuild of the bundle was later rebuilt to include Intel (#106). Open: "Testing in editor on macOS" (#99).
- A Unity forum thread from January 2026 about a transparent click-through window on Unity 6.3 concerns Windows only (the answer notes DX12 has been the default since Unity 6.1); it says nothing about macOS.

**Bloom and alpha in URP.** The README says to keep alpha: turn **HDR off** on the camera and turn **Alpha Processing on** in the URP asset (the README links a tracker comment that on Unity 6000 series HDR-off alone is not enough; Alpha Processing was added in Unity 6000.0 beta and is listed as released on Unity's roadmap on 2025-04-02). URP source (`UberPost.shader`, `Bloom.shader`): with `_ENABLE_ALPHA_OUTPUT`, bloom input is premultiplied by alpha (so zero-alpha regions generate no bloom), but "bloom should also spread in areas with zero alpha", so the final bloomed colour is stored and mixed back, and output alpha is `saturate(inputColor.a)`. So bloom colour can spill onto alpha-0 pixels while alpha itself stays 0; whether that shows on macOS depends on premultiplied versus straight alpha composition and is **UNVERIFIED**. Known Unity tracker issue: post-processing is not applied when Alpha Processing is on and the upscaling filter is Spatial-Temporal (STP). Also: HDR off weakens bloom and toon highlights; the README itself says the author would prefer HDR on but found no way to keep transparency with it.

**Shading, outlines, shadows.** URP supports real-time directional shadows, custom shaders and Shader Graph, and Renderer Features for outline passes (inverted hull via an extra pass, or a full-screen pass). A shadow-only ground catcher for a transparent window was not verified for URP (UNVERIFIED).

**Setup cost.** Unity Hub plus an Editor install (multi-GB), a Unity account sign-in for the Personal licence, the UniWinC package via a git URL, URP project settings (HDR off, Alpha Processing on, Metal), Mac build. The editor cannot preview the transparent window, so every iteration is a build.

**Licence.** Unity Personal: "available to customers with up to $200,000 in revenue and funding" (2026 pricing page), free; the Runtime Fee was cancelled on 2024-09-12; splash screen optional with Unity 6. UniWinC is MIT.

## Stride 4.4

**macOS support today.** Stride's own pages: the FAQ says Stride "currently supports Windows, Linux, macOS, Android and iOS" but that the Game Studio editor is Windows-only; on macOS you can "write code and build games" without it. The platform page lists macOS as a **partial** development host (no editor) and a supported target. The macOS page says that starting with 4.4 macOS is no longer experimental, and also: "there aren't currently many people looking after MacOS" and regressions can slip by. Latest release is 4.4.3 (2026-11-17). The repo has a manually-triggered "Test macOS Game (Vulkan)" CI workflow. So: yes, Stride runs on macOS today, code-only, on Vulkan through a bundled MoltenVK (the repo ships `libvulkan.1.dylib` and MoltenVK 1.4.x for `osx-arm64`; default `StrideGraphicsApi` is Vulkan). It builds with the `net10.0-macos` target framework, i.e. the macOS workload and Xcode (see platform facts above; on macOS 15 that means the Xcode 26.3 line).

**Transparency.** Stride's window is an SDL2 window (via `Silk.NET.Sdl`). Its `Window.cs` creates the window with `AllowHighdpi | Vulkan` flags and exposes `Opacity` (whole-window opacity via `SDL_SetWindowOpacity`) and `TopMost`; there is no per-pixel transparency option. The Vulkan swapchain code picks `VK_COMPOSITE_ALPHA_OPAQUE` first whenever it is supported. MoltenVK does support `POST_MULTIPLIED` composite alpha (it sets `CAMetalLayer.opaque` accordingly), so the capability exists below Stride, but Stride would need a source change (MIT, so possible) plus native `NSWindow` changes (clear background, non-opaque) for transparency. Nobody was found doing this; UNVERIFIED.

**Click-through.** Nothing built in. Would need Objective-C calls on the `NSWindow` (`ignoresMouseEvents`) from C#.

**Bloom/outline/shadows.** The engine source has `Bloom` and `Outline` post effects and shadow maps. Alpha behaviour of these effects was not checked (UNVERIFIED). No built-in toon shading was found (custom SDSL shader needed).

**Setup cost.** High: no macOS editor (Game Studio is Windows-only), so scenes and materials are written in code or built in another tool; contributors on macOS are described as few.

**Licence.** MIT (stated on stride3d.net FAQ). Free.

## Native macOS from .NET (no engine)

**What exists.** `dotnet/macios` provides .NET for macOS bindings of AppKit, Metal, MetalKit and QuartzCore (workload `macos`, part of .NET MAUI's support policy; Xamarin.Mac ended 2024-05-01). Everything about `NSWindow` (transparent, borderless, level, collection behaviour, `ignoresMouseEvents`) is directly callable from C#. Cost: Xcode required; on macOS 15 the usable pairing is the Xcode 26.3 line (see platform facts). A renderer, a PMX or converted-model loader, skinning, toon shading, outline, shadow maps and bloom would all have to be written (Metal shading language). There is no engine to lean on.

**Lighter variant: GLFW-based libraries.** GLFW 3.5.1 (docs updated 2026-07-31) offers `GLFW_TRANSPARENT_FRAMEBUFFER`, `GLFW_MOUSE_PASSTHROUGH` ("only supported for undecorated windows") and `GLFW_FLOATING`. macOS source (`cocoa_window.m`) implements them with `setOpaque:NO`, `setIgnoresMouseEvents:`, and `NSFloatingWindowLevel`. C# bindings: Raylib-cs (v8.1.0, 2026-09-05; raylib itself is v6.2) and Silk.NET (v2.23.0, 2026-01-22). Click-through is whole-window only, so per-pixel behaviour needs the same cursor-polling trick. These provide drawing, not toon shading, cast shadows or a bloom post-process; those would be hand-written. They use OpenGL on macOS, which Apple has deprecated (still shipped on macOS 15; its state on newer macOS versions was not checked). Whether raylib or Silk.NET expose all flags as named API was not checked.

**Other C# engines seen in passing.** Evergine (C#, has a Metal backend) has a proprietary licence and a Windows-only editor per search results; not investigated further.

**Licence.** .NET and the macios bindings are free open-source Microsoft projects; GLFW, Raylib-cs and Silk.NET are open-source libraries whose exact licence texts were not individually checked for this ticket (all are permissive as far as known; UNVERIFIED). No fees for personal use.

## Which options are clearly viable or clearly not (facts only)

- **Clearly viable today with documented support for the overlay itself:** Godot .NET (everything needed is a built-in API; bloom behaviour to be proven).
- **Viable with a maintained third-party macOS plugin:** Unity 6 + UniWinC (tested by its author on macOS 15.3; Unity 6 crash fixed March 2026; URP alpha settings required).
- **Not viable without engine source modification and native code:** Stride (no per-pixel transparency path, opaque swapchain, no macOS editor).
- **Viable but costly:** native .NET; fully capable, but all rendering features would be built by hand.

## Could not verify

- Any actual rendering result on macOS 15 (nothing is installed): glow/bloom halo over transparent pixels in Godot and Unity, edge fringing from MSAA with alpha, shadow-catcher output.
- Apple's own wording for `ignoresMouseEvents` and any Apple-documented per-pixel hit-test behaviour; the Apple docs page returned no body text.
- Whether the window server clicks through alpha-0 pixels by itself on macOS 15 (reports conflict across versions).
- Whether Godot 4.7 .NET requires .NET 8, 9 or 10 (docs text found referred to Godot 4.5 and ".NET 8 or later").
- Whether Unity's Editor still needs Rosetta 2 on current 6.x (docs and forum posts conflict in wording).
- Whether Stride's Bloom, Outline and other post effects keep alpha; whether anyone has made Stride transparent on macOS.
- Whether a Stride-on-macOS setup on macOS 15 works end to end with the Xcode 26.3 workload pairing.
- Frame-cost of per-pixel hit testing in each engine, and idle cost of a transparent window.

## Sources

- Godot: DisplayServer class reference (docs.godotengine.org, stable 4.7) and `doc/classes/DisplayServer.xml`, `ProjectSettings.xml` in the godotengine/godot repository; `platform/macos/display_server_macos.mm`; `servers/rendering/renderer_rd/renderer_scene_render_rd.cpp`, `forward_clustered/render_forward_clustered.cpp`, `shaders/effects/tonemap.glsl`; spatial shader reference; C# basics page; releases page (4.7.2-stable assets); issues #28141, #80868, #103658, #104680; `LICENSE.txt`.
- Unity: Unity 6.3 system requirements (docs.unity.com); pricing updates page (unity.com); Unity issue tracker entry on macOS transparent background (Won't Fix); Unity Discussions threads (Apple Silicon/Rosetta, January 2026 Windows transparency thread); `UberPost.shader` and `Bloom.shader` in Unity-Technologies/Graphics; Unity roadmap entry "Alpha processing for post-processing"; kirurobo/UniWindowController repository (README, `Xcode/LibUniWinC/LibUniWinC.swift`, issues #42, #92, #99, #100, #105, #106, #111).
- Stride: stride3d.net FAQ; doc.stride3d.net platform pages (macOS, platforms index); stride3d/stride repository (`Stride.Graphics/SDL/Window.cs`, `Vulkan/SwapChainGraphicsPresenter.Vulkan.cs`, `Stride.Frameworks.props`, `Stride.Graphics.props`, `deps/MoltenVK`, workflow `test-macos-game.yml`, release 4.4.3); KhronosGroup/MoltenVK `MVKDevice.mm` and `MVKSwapchain.mm`.
- Native: Microsoft Learn "Install .NET on macOS"; dotnet/macios README and release notes; GLFW window guide and `src/cocoa_window.m`; raylib cheat sheet; GitHub releases for Raylib-cs and Silk.NET.
- Apple Developer Forums thread 737584 (transparent window click-through on Sonoma).
