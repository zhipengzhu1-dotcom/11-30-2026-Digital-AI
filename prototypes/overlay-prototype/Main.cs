// PROTOTYPE, throwaway. Not the app. Answers the wayfinder ticket
// "Does the transparent overlay work on this Mac?":
// transparent, borderless, on top, click-through except a per-frame grab rectangle
// around the Scene, on every Space, hidden over full-screen apps, menu bar only.
// Args after `--`: --fps=30 (frame cap), --behaviour=default|aux (full-screen auxiliary on).
using Godot;
using System;
using System.Linq;
using System.Runtime.InteropServices;

public partial class Main : Node3D
{
    const float StripPt = 300f;       // Overlay strip height in points
    const float StandPt = 250f;       // her standing height in points
    const float HeightM = 1.6f;       // placeholder height in metres

    Camera3D _cam;
    Node3D _actor;                    // placeholder Companion + Chair, moved together
    MeshInstance3D _body, _chair;
    float _orthoM;                    // camera vertical extent in metres
    Rect2 _grab;                      // grab rectangle in window pixels
    bool _dragging;
    float _wanderTarget, _pauseLeft = 2f;
    double _logT;
    int _frames;
    bool _hidden;          // Hidden by the menu
    bool _fsHidden;        // Hidden because a full-screen app owns the Space
    double _pollT;
    bool _lastMenuBar = true, _lastFs;
    double _clearFor = 1.0;
    int _indicator;
    string _behaviour = "default";

    public override void _Ready()
    {
        int fps = 30;
        foreach (var a in OS.GetCmdlineUserArgs())
        {
            if (a.StartsWith("--fps=")) fps = int.Parse(a[6..]);
            if (a.StartsWith("--behaviour=")) _behaviour = a[12..];
        }
        Engine.MaxFps = fps;
        ProcessMode = ProcessModeEnum.Always; // keeps polling while Hidden

        PlaceStrip();
        BuildScene();
        MenuBarOnly();
        SetupStatusIndicator();
        GD.Print($"[proto] fps cap {fps}, behaviour {_behaviour}, renderer {RenderingServer.GetCurrentRenderingMethod()}, " +
                 $"adapter {RenderingServer.GetVideoAdapterName()}");
    }

    // The Overlay: one strip across the bottom of the built-in display, sitting on the Floor.
    void PlaceStrip()
    {
        int screen = DisplayServer.WindowGetCurrentScreen();
        Rect2I usable = DisplayServer.ScreenGetUsableRect(screen);
        Rect2I full = new(DisplayServer.ScreenGetPosition(screen), DisplayServer.ScreenGetSize(screen));
        float scale = DisplayServer.ScreenGetScale(screen);
        int h = Mathf.RoundToInt(StripPt * scale);
        // Floor = bottom of the usable rect (top of the Dock).
        var size = new Vector2I(usable.Size.X, h);
        var pos = new Vector2I(usable.Position.X, usable.End.Y - h);
        DisplayServer.WindowSetSize(size);
        DisplayServer.WindowSetPosition(pos);
        GD.Print($"[proto] screen {screen} full {full} usable {usable} scale {scale} -> window pos {pos} size {size}");
    }

    void BuildScene()
    {
        // Straight-on orthographic camera: StandPt points == HeightM metres.
        _orthoM = StripPt / StandPt * HeightM;
        _cam = new Camera3D { Projection = Camera3D.ProjectionType.Orthogonal, Size = _orthoM, Current = true };
        
        AddChild(_cam);

        var sun = new DirectionalLight3D { ShadowEnabled = true, LightEnergy = 1.2f };
        sun.RotationDegrees = new Vector3(-50, 35, 0);
        AddChild(sun);
        var env = new WorldEnvironment
        {
            Environment = new Godot.Environment
            {
                BackgroundMode = Godot.Environment.BGMode.ClearColor,
                AmbientLightSource = Godot.Environment.AmbientSource.Color,
                AmbientLightColor = new Color(0.55f, 0.6f, 0.7f),
            }
        };
        AddChild(env);

        _actor = new Node3D();
        AddChild(_actor);

        _body = new MeshInstance3D
        {
            Mesh = new CapsuleMesh { Radius = 0.22f, Height = HeightM },
            MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color(0.35f, 0.6f, 0.95f) },
            Position = new Vector3(0, HeightM / 2f, 0),
        };
        _actor.AddChild(_body);

        _chair = new MeshInstance3D
        {
            Mesh = new CylinderMesh { TopRadius = 0.2f, BottomRadius = 0.16f, Height = 0.45f },
            MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color(0.92f, 0.9f, 0.86f) },
            Position = new Vector3(0.55f, 0.225f, 0),
        };
        _actor.AddChild(_chair);

        // Soft contact blob: tests partial per-pixel alpha against the desktop.
        var blob = new MeshInstance3D
        {
            Mesh = new QuadMesh { Size = new Vector2(1.6f, 0.16f) },
            Position = new Vector3(0.25f, 0f, -0.5f),
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        };
        var sh = new Shader
        {
            Code = @"shader_type spatial; render_mode unshaded, blend_mix, depth_draw_never;
void fragment(){ vec2 d = (UV - 0.5) * 2.0; float a = 1.0 - smoothstep(0.0, 1.0, length(d));
ALBEDO = vec3(0.0); ALPHA = a * 0.45; }"
        };
        blob.MaterialOverride = new ShaderMaterial { Shader = sh };
        _actor.AddChild(blob);
        // Feet sit 0.1 m above the bottom of the strip, so the blob has room.
        _cam.Position = new Vector3(0, _orthoM / 2f - 0.1f, 10f);
    }

    // No Dock icon, not in Cmd-Tab; on every Space; hidden over full-screen apps.
    void MenuBarOnly()
    {
        IntPtr app = Objc.Send(Objc.Class("NSApplication"), Objc.Sel("sharedApplication"));
        IntPtr ok = Objc.SendL(app, Objc.Sel("setActivationPolicy:"), 1); // NSApplicationActivationPolicyAccessory
        GD.Print($"[proto] setActivationPolicy:accessory returned {(long)ok & 0xff}, now {(long)Objc.SendRetU(app, Objc.Sel("activationPolicy"))}, main thread {(long)Objc.SendRetU(Objc.Class("NSThread"), Objc.Sel("isMainThread")) & 0xff}");

        IntPtr win = (IntPtr)DisplayServer.WindowGetNativeHandle(DisplayServer.HandleType.WindowHandle);
        ulong before = Objc.SendRetU(win, Objc.Sel("collectionBehavior"));
        ulong cb = before;
        cb |= 1UL;     // canJoinAllSpaces
        cb |= 16UL;    // stationary (stays put in Mission Control)
        cb |= 64UL;    // ignoresCycle
        cb &= ~128UL;  // not fullScreenPrimary
        if (_behaviour == "aux") cb |= 256UL; else cb &= ~256UL; // fullScreenAuxiliary
        Objc.SendL(win, Objc.Sel("setCollectionBehavior:"), (long)cb);
        long level = (long)Objc.SendRetU(win, Objc.Sel("level"));
        GD.Print($"[proto] NSWindow collectionBehavior {before} -> {Objc.SendRetU(win, Objc.Sel("collectionBehavior"))}, level {level}");
    }

    void SetupStatusIndicator()
    {
        var img = Image.CreateEmpty(36, 38, false, Image.Format.Rgba8);
        for (int y = 0; y < 38; y++)
        for (int x = 0; x < 36; x++)
        {
            // water drop: circle bottom + tapered top
            Func<float, bool> inDrop = grow =>
            {
                float cx = x - 17.5f, cy = y - 22f;
                bool circle = cx * cx + cy * cy <= (10f + grow) * (10f + grow);
                bool tip = y >= 3 - grow && y < 22 && Mathf.Abs(cx) <= (y - 3 + grow) * 10f / 19f + grow * 0.6f;
                return circle || tip;
            };
            Color c = inDrop(0f) ? Colors.White : inDrop(2.5f) ? Colors.Black : new Color(0, 0, 0, 0);
            img.SetPixel(x, y, c);
        }
        var menu = NativeMenu.CreateMenu();
        NativeMenu.AddItem(menu, "Hide / Show", Callable.From((Variant _) => ToggleHidden()));
        NativeMenu.AddItem(menu, "Quit", Callable.From((Variant _) => GetTree().Quit()));
        _indicator = DisplayServer.CreateStatusIndicator(ImageTexture.CreateFromImage(img), "Overlay prototype", new Callable());
        DisplayServer.StatusIndicatorSetMenu(_indicator, menu);
    }

    void ToggleHidden()
    {
        _hidden = !_hidden;
        ApplyHidden();
    }

    void ApplyHidden()
    {
        bool hide = _hidden || _fsHidden;
        IntPtr win = (IntPtr)DisplayServer.WindowGetNativeHandle(DisplayServer.HandleType.WindowHandle);
        Objc.SendD(win, Objc.Sel("setAlphaValue:"), hide ? 0.0 : 1.0);
        Objc.SendL(win, Objc.Sel("setIgnoresMouseEvents:"), hide ? 1 : 0);
        // Paused and not drawn while Hidden.
        GetTree().Paused = hide;
        RenderingServer.RenderLoopEnabled = !hide;
        GD.Print($"[proto] menuHidden={_hidden} fullScreenHidden={_fsHidden}");
    }

    void Poll()
    {
        IntPtr app = Objc.Send(Objc.Class("NSApplication"), Objc.Sel("sharedApplication"));
        if ((long)Objc.SendRetU(app, Objc.Sel("activationPolicy")) != 1)
        {
            Objc.SendL(app, Objc.Sel("setActivationPolicy:"), 1);
            GD.Print($"[proto] re-applied accessory policy at frame {Engine.GetProcessFrames()}");
        }
        // Full-screen app: another app's normal-layer window covers the whole built-in display.
        bool fs = Cg.OtherAppCoversScreen(out string why);
        bool menuBar = (long)Objc.SendRetU(Objc.Class("NSMenu"), Objc.Sel("menuBarVisible")) != 0;
        if (fs != _lastFs || menuBar != _lastMenuBar)
            GD.Print($"[proto] t={Time.GetTicksMsec()} fullScreenApp={fs} ({why}) menuBarVisible={menuBar}");
        _lastMenuBar = menuBar; _lastFs = fs;
        // Hide at once; show only after 1 s with no full-screen window (the Space slide flips it briefly).
        _clearFor = fs ? 0 : _clearFor + 0.25;
        bool want = fs || _clearFor < 1.0;
        if (want != _fsHidden) { _fsHidden = want; ApplyHidden(); }
    }

    public override void _Process(double delta)
    {
        _pollT += delta;
        if (_pollT >= 0.25) { _pollT = 0; Poll(); }
        if (_hidden || _fsHidden) return;
        float dt = (float)delta;
        // Wander left/right so the grab rectangle visibly tracks a moving Scene.
        if (!_dragging)
        {
            if (_pauseLeft > 0) _pauseLeft -= dt;
            else
            {
                float x = _actor.Position.X;
                float step = Mathf.Sign(_wanderTarget - x) * 0.6f * dt;
                if (Mathf.Abs(_wanderTarget - x) <= Mathf.Abs(step))
                {
                    _actor.Position = new Vector3(_wanderTarget, 0, 0);
                    _pauseLeft = 3f;
                    float half = HalfWidthM() - 0.8f;
                    _wanderTarget = (float)GD.RandRange(-half, half);
                }
                else _actor.Position += new Vector3(step, 0, 0);
            }
        }
        UpdateGrabRect();

        _frames++;
        _logT += delta;
        if (_logT >= 2.0)
        {
            IntPtr win = (IntPtr)DisplayServer.WindowGetNativeHandle(DisplayServer.HandleType.WindowHandle);
            IntPtr app = Objc.Send(Objc.Class("NSApplication"), Objc.Sel("sharedApplication"));
            int scr = DisplayServer.WindowGetCurrentScreen();
            GD.Print($"[proto] fps {_frames / _logT:F1} grab {_grab} mouse {DisplayServer.MouseGetPosition() - DisplayServer.WindowGetPosition()} " +
                     $"ignoresMouse {(long)Objc.SendRetU(win, Objc.Sel("ignoresMouseEvents")) & 0xff} policy {(long)Objc.SendRetU(app, Objc.Sel("activationPolicy"))} " +
                     $"usable {DisplayServer.ScreenGetUsableRect(scr)} onActiveSpace {(long)Objc.SendRetU(win, Objc.Sel("isOnActiveSpace")) & 0xff} cb {Objc.SendRetU(win, Objc.Sel("collectionBehavior"))}");
            _frames = 0; _logT = 0;
        }
    }

    float HalfWidthM()
    {
        var vp = GetViewport().GetVisibleRect().Size;
        return _orthoM * vp.X / vp.Y / 2f;
    }

    // Per-frame rectangle around the Scene; everything else in the Overlay passes clicks through.
    void UpdateGrabRect()
    {
        var aabbs = new[] { _body, _chair }.Select(m => m.GlobalTransform * m.GetAabb());
        Rect2 r = new();
        bool first = true;
        foreach (var bb in aabbs)
            for (int i = 0; i < 8; i++)
            {
                Vector2 p = _cam.UnprojectPosition(bb.GetEndpoint(i));
                if (first) { r = new Rect2(p, Vector2.Zero); first = false; }
                else r = r.Expand(p);
            }
        r = r.Grow(6);
        _grab = r;
        // Viewport pixels == window pixels here (no stretch), so pass straight through.
        DisplayServer.WindowSetMousePassthrough(new[]
        {
            r.Position, new Vector2(r.End.X, r.Position.Y), r.End, new Vector2(r.Position.X, r.End.Y),
        });
    }

    // Drag slides her and the Chair along the Floor, clamped on screen.
    public override void _Input(InputEvent e)
    {
        if (e is InputEventMouseButton mb && mb.ButtonIndex == MouseButton.Left)
        {
            _dragging = mb.Pressed && _grab.HasPoint(mb.Position);
            GD.Print($"[proto] mouse {(mb.Pressed ? "down" : "up")} at {mb.Position}, dragging={_dragging}");
        }
        else if (e is InputEventMouseMotion mm && _dragging)
        {
            float mPerPx = _orthoM / GetViewport().GetVisibleRect().Size.Y;
            float half = HalfWidthM() - 0.8f;
            float x = Mathf.Clamp(_actor.Position.X + mm.Relative.X * mPerPx, -half, half);
            _actor.Position = new Vector3(x, 0, 0);
            _wanderTarget = x;
        }
    }
}

static class Objc
{
    const string Lib = "/usr/lib/libobjc.A.dylib";
    [DllImport(Lib, EntryPoint = "objc_getClass")] public static extern IntPtr Class(string name);
    [DllImport(Lib, EntryPoint = "sel_registerName")] public static extern IntPtr Sel(string name);
    [DllImport(Lib, EntryPoint = "objc_msgSend")] public static extern IntPtr Send(IntPtr r, IntPtr s);
    [DllImport(Lib, EntryPoint = "objc_msgSend")] public static extern IntPtr SendL(IntPtr r, IntPtr s, long a);
    [DllImport(Lib, EntryPoint = "objc_msgSend")] public static extern IntPtr SendD(IntPtr r, IntPtr s, double a);
    [DllImport(Lib, EntryPoint = "objc_msgSend")] public static extern ulong SendRetU(IntPtr r, IntPtr s);
}

static class Cg
{
    const string CG = "/System/Library/Frameworks/CoreGraphics.framework/CoreGraphics";
    const string CF = "/System/Library/Frameworks/CoreFoundation.framework/CoreFoundation";
    [StructLayout(LayoutKind.Sequential)] struct CGRect { public double X, Y, W, H; }
    [DllImport(CG)] static extern IntPtr CGWindowListCopyWindowInfo(uint option, uint relativeTo);
    [DllImport(CG)] static extern bool CGRectMakeWithDictionaryRepresentation(IntPtr dict, out CGRect rect);
    [DllImport(CG)] static extern uint CGMainDisplayID();
    [DllImport(CG)] static extern CGRect CGDisplayBounds(uint display);
    [DllImport(CF)] static extern long CFArrayGetCount(IntPtr a);
    [DllImport(CF)] static extern IntPtr CFArrayGetValueAtIndex(IntPtr a, long i);
    [DllImport(CF)] static extern IntPtr CFDictionaryGetValue(IntPtr d, IntPtr key);
    [DllImport(CF)] static extern bool CFNumberGetValue(IntPtr n, long type, out long value);
    [DllImport(CF)] static extern IntPtr CFStringCreateWithCString(IntPtr alloc, string s, uint enc);
    [DllImport(CF)] static extern void CFRelease(IntPtr o);
    static readonly IntPtr KLayer = Str("kCGWindowLayer"), KBounds = Str("kCGWindowBounds"), KPid = Str("kCGWindowOwnerPID");
    static IntPtr Str(string s) => CFStringCreateWithCString(IntPtr.Zero, s, 0x08000100);
    static long Num(IntPtr d, IntPtr k) { var n = CFDictionaryGetValue(d, k); long v = -1; if (n != IntPtr.Zero) CFNumberGetValue(n, 4 /*SInt64*/, out v); return v; }

    public static bool OtherAppCoversScreen(out string why)
    {
        why = "";
        CGRect screen = CGDisplayBounds(CGMainDisplayID());
        long me = System.Environment.ProcessId;
        IntPtr list = CGWindowListCopyWindowInfo(1 | 16, 0); // on screen only, exclude desktop elements
        try
        {
            for (long i = 0, n = CFArrayGetCount(list); i < n; i++)
            {
                IntPtr w = CFArrayGetValueAtIndex(list, i);
                if (Num(w, KLayer) != 0 || Num(w, KPid) == me) continue;
                if (!CGRectMakeWithDictionaryRepresentation(CFDictionaryGetValue(w, KBounds), out var r)) continue;
                // Full-screen windows on a notched display start below the notch strip (y≈37), so test
                // full width and reaching the bottom edge (where the Dock would otherwise be).
                if (r.X <= screen.X && r.W >= screen.W && r.Y <= screen.Y + 50 && r.Y + r.H >= screen.Y + screen.H)
                { why = $"pid {Num(w, KPid)} {r.W}x{r.H}"; return true; }
            }
        }
        finally { CFRelease(list); }
        return false;
    }
}
