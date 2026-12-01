// PROTOTYPE, throwaway. Conjure and Dismiss of the Chair in the transparent overlay at ~250 pt, in her
// chosen look (variant B of #16, "Fineline + cast shadows", bloom off). Answers issue #23. Not the app.
// Three structurally different variants, switchable with ←/→ or 1/2/3: A as specified, B pared down, C water-formed.
// Args after `--`: --model=<glb> --tex=<model folder> [--shots <dir>] [--variant=1|2|3] [--autoplay]
// Keys: Space cycle, C conjure, D dismiss, T time scale, [ ] start scale, - = stiffness, , . damping, P blend, H pill, Q quit.
using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

public partial class Main : Node3D
{
    // ======================= tuning: every timing and look number in one place =======================
    // Conjure (seconds from the start of Conjure)
    static float RippleDur = 0.25f, RippleR0 = 0.12f, RippleR1 = 0.44f;  // Floor ripple: first, it is the cause
    static float ChairStart = 0.20f;          // the Lead starts just before the ripple ends
    static float ChairDur = 0.25f;            // nominal length of the Chair's move (C: the dissolve sweep)
    static float ChairFade = 0.12f;           // A/B: opacity 0 -> 1, ease-out, while it springs from StartScale
    static float StartScale = 0.85f;          // never from zero: fades in from near full size   ([ ])
    static float Stiffness = 600f;            // spring k, mass 1                                  (- =)
    static float Damping = 28f;               // spring c; zeta = c / (2 sqrt k)                   (, .)
    static float WholeTol = 0.02f;            // "whole" = opaque and within 2% of full size
    static float EyeDur = 0.20f;              // eye-close (blink morph) hooked to the Chair's start
    static float DecoAt = 0.80f;              // stars + bubbles start in the last 20% of the Chair's move
    static float DecoLife = 0.45f;            // ... and are all gone within 0.45 s of starting
    static int StarCount = 4, BubbleCount = 5;
    static float StarSize = 0.065f;           // m, <= a third of her head (~0.23 m)
    // Sit and the cycle
    static float SitDelay = 0.10f;            // she sits once the Chair has been whole this long
    static float PoseLerp = 0.30f;            // pose lerp across bones (placeholder for sit/stand clips); 0 = snap
    static float LeadIn = 0.40f, HoldSeated = 2.0f, HoldEnd = 1.5f;
    // Dismiss (seconds from the start of Dismiss; everything starts at once)
    static float DismissDur = 0.20f;          // Chair gone, ripple done
    static float BurstDur = 0.12f;            // A: Chair opacity 1 -> 0 while it swells by BurstSwell
    static float BurstSwell = 0.05f;
    static int WispCount = 22;
    static float WispLife = 0.24f;            // max; each wisp lives 65-100% of this
    // C water-formed
    static float DissolveLo = -0.06f, DissolveHi = 0.56f;   // chair-local threshold sweep (m)
    static float WaterFade = 0.25f;           // the water tint fades this long after the Chair is formed
    static float CWispRate = 150f;            // wisps per second off the breaking edge
    // Palette (straight sRGB): her water colours
    static readonly Color Cyan = new(0.32f, 0.86f, 1.0f), Green = new(0.45f, 0.95f, 0.62f), Gold = new(1.0f, 0.80f, 0.28f);
    static readonly Color RippleCol = new(0.30f, 0.82f, 1.0f), WispCol = new(0.30f, 0.82f, 1.0f), BubbleCol = new(0.50f, 0.90f, 1.0f);
    // Staging
    static float StandZ = 0.26f;              // standing, she is this far in front of the Chair's spot
    static readonly float[] TimeScales = { 1f, 0.5f, 0.25f };
    // ===================================================================================================

    const float StripPt = 300f, StandPt = 250f, HeightM = 1.576f, SeatTop = 0.45f;
    static readonly string[] VariantNames = { "A As specified", "B Pared down", "C Water-formed" };
    const string BlinkMorph = "まばたき";

    // PMX material order (render_priority for blended layers) and per-material facts from pmx_parse.json
    static readonly string[] PmxOrder = { "颜","颜2","睫眉","目","瞳","目光","目光2","白目","口舌","齿","星目","照れ","前髮","髮","体","肌","饰","饰2","珠","袖","足","宝石","结晶","鞋","裙","裙2","裙内","裙2内","裙2+","裙2内+","裙饰","裙饰2","麦克风1","麦克风1宝石","麦克风2","髮+" };
    static readonly HashSet<string> Skin = new() { "颜", "口舌", "照れ", "肌", "足" };
    static readonly HashSet<string> Hair = new() { "睫眉", "前髮", "髮", "髮+" };
    static readonly HashSet<string> Unlit = new() { "目", "瞳", "目光", "目光2", "白目", "星目" };
    static readonly HashSet<string> Iris = new() { "目", "瞳" };
    static readonly HashSet<string> SingleSided = new() { "裙内", "裙2内", "裙2内+" };
    static readonly HashSet<string> Edge = new() { "颜","前髮","髮","体","肌","饰","饰2","珠","袖","足","宝石","鞋","裙","裙2","裙饰","麦克风1","麦克风1宝石" };
    static readonly HashSet<string> Glints = new() { "髮+", "裙2+", "裙2内+" };
    static readonly Dictionary<string, string> Sphere = new()
    {
        ["珠"] = "spa/s1.bmp", ["宝石"] = "spa/jewel3.png", ["结晶"] = "spa/jewel3.png", ["裙2+"] = "spa/spa2.png",
        ["裙2内+"] = "spa/jewel2.png", ["麦克风1宝石"] = "spa/jewel3.png", ["髮+"] = "spa/hair_s.bmp",
    };
    static readonly Dictionary<string, float> ViewOffset = new() { ["瞳"] = 0.0003f, ["目光"] = 0.0006f, ["目光2"] = 0.0009f, ["髮+"] = 0.0003f, ["裙2+"] = 0.0003f, ["裙2内+"] = 0.0003f };
    const float GlintGain = 4f;
    static readonly Dictionary<string, float> Morphs = new() { ["にやり"] = 0.6f, ["口角上げ"] = 0.5f, ["あ"] = 0.45f, ["にこり"] = 0.6f };

    // style/fineline.json
    static readonly Vector3 ShSkin = new(0.84f, 0.71f, 0.72f), ShHair = new(0.46f, 0.5f, 0.72f), ShCloth = new(0.78f, 0.71f, 0.83f);
    static readonly Vector3 GHair = new(1.32f, 1.32f, 1.4f), GIris = new(1.85f, 1.7f, 1.15f), GSkin = new(0.97f, 0.93f, 0.93f), GCloth = new(0.86f, 0.86f, 0.86f);
    static readonly Vector3 ContactColor = new(0.72f, 0.66f, 0.74f);
    const float ContactOpacity = 0.55f, ContactSoft = 0.6f;
    static readonly Vector3 ShadowInk = ContactColor * 0.06f;

    string _modelPath, _texDir, _shotsDir;
    int _variant;
    bool _pill = true, _additive, _autoplay;
    int _tsIdx;
    Camera3D _cam;
    DirectionalLight3D _key;
    Node3D _model, _chair;
    Skeleton3D _skel;
    MeshInstance3D _mesh, _catcher, _blobChair, _blobFeet;
    int _blinkIdx = -1;
    readonly Dictionary<int, Quaternion> _rest = new();
    readonly Dictionary<string, Shader> _shaders = new();
    PanelContainer _pillBox;
    Label _pillLabel;
    float _orthoM;
    Vector2 _vp;

    public override void _Ready()
    {
        var args = OS.GetCmdlineUserArgs();
        for (int i = 0; i < args.Length; i++)
        {
            if (args[i].StartsWith("--model=")) _modelPath = args[i][8..];
            else if (args[i].StartsWith("--tex=")) _texDir = args[i][6..];
            else if (args[i] == "--shots" && i + 1 < args.Length) _shotsDir = args[++i];
            else if (args[i].StartsWith("--variant=")) _variant = Math.Clamp(int.Parse(args[i][10..]) - 1, 0, 2);
            else if (args[i] == "--autoplay") _autoplay = true;   // play one cycle at start, as if Space was pressed
        }
        Engine.MaxFps = 60;
        PlaceStrip();
        BuildWorld();
        LoadModel();
        BuildPoses();
        BuildChair();
        BuildFx();
        BuildPill();
        ResetStanding();
        ApplyVisuals();
        UpdatePassthrough();
        OnChange();
        if (_shotsDir != null) StartShots();
        else if (_autoplay) Play(Chain.Full);
    }

    void PlaceStrip()
    {
        int screen = DisplayServer.WindowGetCurrentScreen();
        Rect2I usable = DisplayServer.ScreenGetUsableRect(screen);
        float scale = DisplayServer.ScreenGetScale(screen);
        int h = Mathf.RoundToInt(StripPt * scale);
        DisplayServer.WindowSetSize(new Vector2I(usable.Size.X, h));
        DisplayServer.WindowSetPosition(new Vector2I(usable.Position.X, usable.End.Y - h));
        _vp = new Vector2(usable.Size.X, h);
        GD.Print($"[conjure] screen {screen} usable {usable} scale {scale} window {_vp}");
    }

    // ---------------------------------------------------------------- world, look B of #16
    void BuildWorld()
    {
        _orthoM = StripPt / StandPt * HeightM;
        _cam = new Camera3D { Projection = Camera3D.ProjectionType.Orthogonal, Size = _orthoM, Near = 0.05f, Far = 12f, Current = true };
        AddChild(_cam);

        // style.sun.rot (50, 0, -30) Blender XYZ euler -> travel direction, converted to Godot Y-up
        float rx = Mathf.DegToRad(50), rz = Mathf.DegToRad(-30);
        Vector3 v1 = new(0, Mathf.Sin(rx), -Mathf.Cos(rx));
        Vector3 bd = new(-v1.Y * Mathf.Sin(rz), v1.Y * Mathf.Cos(rz), v1.Z);
        Vector3 dir = new Vector3(bd.X, bd.Z, -bd.Y).Normalized();
        _key = new DirectionalLight3D { LightEnergy = 1f, ShadowEnabled = true, ShadowBias = 0.02f, ShadowNormalBias = 1.0f, ShadowBlur = 0.5f,
            DirectionalShadowMode = DirectionalLight3D.ShadowMode.Orthogonal, DirectionalShadowMaxDistance = 8f };
        AddChild(_key);
        _key.LookAtFromPosition(Vector3.Zero, dir, Mathf.Abs(dir.Y) > 0.99f ? Vector3.Forward : Vector3.Up);

        var e = new Godot.Environment
        {
            BackgroundMode = Godot.Environment.BGMode.ClearColor,
            AmbientLightSource = Godot.Environment.AmbientSource.Color,
            AmbientLightColor = Colors.Black,
            TonemapMode = Godot.Environment.ToneMapper.Linear,
            GlowEnabled = false,   // bloom is off in the chosen look (transparent-glow halo)
        };
        AddChild(new WorldEnvironment { Environment = e });

        _catcher = new MeshInstance3D
        {
            Mesh = new PlaneMesh { Size = new Vector2(6, 6) },
            Position = new Vector3(0, 0.0005f, 0),
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            Layers = 2,
        };
        var cm = new ShaderMaterial { Shader = GD.Load<Shader>("res://catcher.gdshader") };
        cm.SetShaderParameter("color", ShadowInk);
        cm.SetShaderParameter("opacity", ContactOpacity);
        _catcher.MaterialOverride = cm;
        AddChild(_catcher);

        _blobChair = MakeBlob(new Vector2(0.62f, 0.62f));
        _blobFeet = MakeBlob(new Vector2(0.5f, 0.36f));
        _blobChair.Position = new Vector3(0, 0.001f, 0);
    }

    MeshInstance3D MakeBlob(Vector2 size)
    {
        var m = new MeshInstance3D { Mesh = new PlaneMesh { Size = size }, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, Layers = 2 };
        var sm = new ShaderMaterial { Shader = GD.Load<Shader>("res://blob.gdshader") };
        sm.SetShaderParameter("color", ShadowInk);
        sm.SetShaderParameter("soft", ContactSoft);
        sm.SetShaderParameter("opacity", ContactOpacity * 0.5f);
        m.MaterialOverride = sm;
        AddChild(m);
        return m;
    }

    Shader ToonShader(bool alpha, bool cullBack, bool add = false, bool chair = false)
    {
        string key = $"{alpha}{cullBack}{add}{chair}";
        if (_shaders.TryGetValue(key, out var s)) return s;
        string body = FileAccess.GetFileAsString("res://toon.gdshader.txt");
        string rm = "render_mode " + (cullBack ? "cull_back" : "cull_disabled") + ", specular_disabled, ambient_light_disabled, fog_disabled"
                    + (add ? ", blend_add, depth_draw_never" : alpha ? (chair ? ", blend_premul_alpha, depth_draw_always" : ", blend_mix, depth_draw_never") : ", depth_draw_opaque") + ";\n";
        string defs = (add ? "#define ADD_LAYER\n" : alpha ? "#define ALPHA_LAYER\n" : "") + (chair ? "#define CHAIR\n" : "") + (chair && alpha ? "#define FADE_PREMUL\n" : "");
        s = new Shader { Code = "shader_type spatial;\n" + rm + defs + body };
        _shaders[key] = s;
        return s;
    }

    Texture2D LoadTex(string rel)
    {
        var img = Image.LoadFromFile(System.IO.Path.Combine(_texDir, rel));
        if (img == null) { GD.PrintErr($"[conjure] missing texture {rel}"); return null; }
        if (img.IsCompressed()) img.Decompress();
        img.GenerateMipmaps();
        return ImageTexture.CreateFromImage(img);
    }

    void LoadModel()
    {
        var doc = new GltfDocument();
        var state = new GltfState();
        var err = doc.AppendFromFile(_modelPath, state);
        if (err != Error.Ok) { GD.PrintErr($"[conjure] cannot load {_modelPath}: {err}"); GetTree().Quit(1); return; }
        _model = (Node3D)doc.GenerateScene(state);
        AddChild(_model);
        _skel = FindFirst<Skeleton3D>(_model);
        _mesh = FindFirst<MeshInstance3D>(_model);
        _mesh.CustomAabb = new Aabb(new Vector3(-2, -2, -2), new Vector3(4, 4, 4));

        var white = WhiteTex();
        var sphereCache = new Dictionary<string, Texture2D>();
        var outlineShader = GD.Load<Shader>("res://outline.gdshader");
        var mesh = _mesh.Mesh;
        for (int i = 0; i < mesh.GetSurfaceCount(); i++)
        {
            var src = mesh.SurfaceGetMaterial(i) as BaseMaterial3D;
            string name = src?.ResourceName ?? "";
            bool alpha = src != null && src.Transparency != BaseMaterial3D.TransparencyEnum.Disabled;
            bool glint = Glints.Contains(name);
            var m = new ShaderMaterial { Shader = ToonShader(alpha, SingleSided.Contains(name), glint) };
            if (glint) m.SetShaderParameter("glint_gain", GlintGain);
            m.ResourceName = name;
            m.SetShaderParameter("albedo_tex", src?.AlbedoTexture);
            m.SetShaderParameter("albedo_color", src?.AlbedoColor ?? Colors.White);
            Vector3 sh = Skin.Contains(name) ? ShSkin : Hair.Contains(name) ? ShHair : ShCloth;
            Vector3 g = Iris.Contains(name) ? GIris : Skin.Contains(name) ? GSkin : Hair.Contains(name) ? GHair : Unlit.Contains(name) ? Vector3.One : GCloth;
            m.SetShaderParameter("shadow_tint", sh);
            m.SetShaderParameter("gain", g);
            m.SetShaderParameter("unlit", Unlit.Contains(name) ? 1f : 0f);
            m.SetShaderParameter("glow_mult", name is "目光" or "目光2" ? 1.6f : 1f);
            m.SetShaderParameter("view_offset", ViewOffset.GetValueOrDefault(name, 0f));
            m.SetShaderParameter("alpha_mult", name == "照れ" ? 0f : 1f);
            m.SetShaderParameter("cast_shadows", 1f);
            if (Sphere.TryGetValue(name, out var sp))
            {
                if (!sphereCache.TryGetValue(sp, out var st)) sphereCache[sp] = st = LoadTex(sp);
                m.SetShaderParameter("sphere_tex", st);
                m.SetShaderParameter("sphere_strength", 1.0f);
            }
            int k = Array.IndexOf(PmxOrder, name);
            if (alpha) m.RenderPriority = Math.Clamp(k - 18, -127, 127);
            if (Edge.Contains(name))
            {
                var o = new ShaderMaterial { Shader = outlineShader };
                o.SetShaderParameter("albedo_tex", src?.AlbedoTexture ?? white);
                o.SetShaderParameter("albedo_color", src?.AlbedoColor ?? Colors.White);
                m.NextPass = o;
            }
            mesh.SurfaceSetMaterial(i, m);
        }
        foreach (var (n, v) in Morphs)
        {
            int idx = _mesh.FindBlendShapeByName(n);
            if (idx >= 0) _mesh.SetBlendShapeValue(idx, v);
        }
        _blinkIdx = _mesh.FindBlendShapeByName(BlinkMorph);
        if (mesh is ArrayMesh am)
        {
            var eyeish = Enumerable.Range(0, am.GetBlendShapeCount()).Select(i => (string)am.GetBlendShapeName(i))
                .Where(n => n.Contains("まばたき") || n.Contains("ウィンク") || n.Contains("笑い") || n.Contains("目")).ToList();
            GD.Print($"[conjure] eye morph candidates: {string.Join(", ", eyeish)}");
        }
        GD.Print($"[conjure] model loaded: bones {_skel.GetBoneCount()} morphs {_mesh.GetBlendShapeCount()}; eye-close morph {BlinkMorph} idx={_blinkIdx}");
        for (int i = 0; i < _skel.GetBoneCount(); i++) _rest[i] = _skel.GetBonePoseRotation(i);
    }

    static Texture2D WhiteTex()
    {
        var img = Image.CreateEmpty(1, 1, false, Image.Format.Rgba8);
        img.Fill(Colors.White);
        return ImageTexture.CreateFromImage(img);
    }

    static T FindFirst<T>(Node n) where T : class
    {
        if (n is T t) return t;
        foreach (var c in n.GetChildren()) { var r = FindFirst<T>(c); if (r != null) return r; }
        return null;
    }

    // ---------------------------------------------------------------- poses (placeholder: no sit clips yet)
    Quaternion[] _standQ, _sitQ;
    Vector3 _standPos, _sitPos, _standFeet, _sitFeet;

    void Rot(string bone, Vector3 axis, float deg)
    {
        int i = _skel.FindBone(bone);
        if (i < 0) { GD.PrintErr($"[conjure] no bone {bone}"); return; }
        _skel.SetBonePoseRotation(i, _rest[i] * new Quaternion(axis.Normalized(), Mathf.DegToRad(deg)));
    }

    Vector3 BonePos(string bone) => _skel.GlobalTransform * _skel.GetBoneGlobalPose(_skel.FindBone(bone)).Origin;

    void BuildPoses()
    {
        int n = _skel.GetBoneCount();
        // standing
        foreach (var (i, q) in _rest) _skel.SetBonePoseRotation(i, q);
        _model.Position = Vector3.Zero;
        Rot("左腕", Vector3.Right, ArmDown); Rot("右腕", Vector3.Right, -ArmDown);
        Rot("左ひじ", Vector3.Back, 12f); Rot("右ひじ", Vector3.Back, 12f);
        _standQ = Enumerable.Range(0, n).Select(i => _skel.GetBonePoseRotation(i)).ToArray();
        _standPos = new Vector3(0, 0, StandZ);
        _standFeet = new Vector3(0, 0.0012f, StandZ + 0.01f);
        // seated on the Chair at the origin
        foreach (var (i, q) in _rest) _skel.SetBonePoseRotation(i, q);
        Rot("左腕", Vector3.Right, ArmDown); Rot("右腕", Vector3.Right, -ArmDown);
        foreach (var s in new[] { "左", "右" }) { Rot(s + "足D", Vector3.Right, -Thigh); Rot(s + "ひざD", Vector3.Right, Knee); }
        Rot("左ひじ", Vector3.Back, Elbow); Rot("右ひじ", Vector3.Back, Elbow);
        _skel.ForceUpdateAllBoneTransforms();
        Vector3 hip = (BonePos("左足D") + BonePos("右足D")) / 2f;
        _sitPos = new Vector3(0, SeatTop + HipClear - hip.Y, -hip.Z - HipBack);
        _model.Position = _sitPos;
        _skel.ForceUpdateAllBoneTransforms();
        Vector3 a = (BonePos("左足首D") + BonePos("右足首D")) / 2f;
        _sitFeet = new Vector3(a.X, 0.0012f, a.Z + 0.03f);
        _sitQ = Enumerable.Range(0, n).Select(i => _skel.GetBonePoseRotation(i)).ToArray();
    }
    const float HipClear = 0.075f, HipBack = 0.02f;
    static float Thigh = 90f, Knee = 90f, ArmDown = 42f, Elbow = 35f;

    void ApplyPose(float w)
    {
        float s = w * w * (3f - 2f * w);
        for (int i = 0; i < _standQ.Length; i++) _skel.SetBonePoseRotation(i, _standQ[i].Slerp(_sitQ[i], s));
        _model.Position = _standPos.Lerp(_sitPos, s);
        _blobFeet.Position = _standFeet.Lerp(_sitFeet, s);
    }

    // ---------------------------------------------------------------- the Chair (pearl-shell, from a lathe)
    class ChairPart { public MeshInstance3D Mi; public ShaderMaterial Opaque, Fade, Outline; }
    readonly List<ChairPart> _parts = new();

    void BuildChair()
    {
        _chair = new Node3D();
        AddChild(_chair);
        var white = WhiteTex();
        var cushion = new List<Vector2> { new(0f, SeatTop + 0.002f) };
        for (int j = 0; j <= 24; j++)
        {
            float phi = Mathf.Pi / 2 - Mathf.Pi * j / 24f;
            float c = Mathf.Cos(phi), s = Mathf.Sin(phi);
            float r = 0.13f + 0.07f * Mathf.Sign(c) * Mathf.Pow(Mathf.Abs(c), 2f / 3.5f);
            float y = SeatTop - 0.04f + 0.04f * Mathf.Sign(s) * Mathf.Pow(Mathf.Abs(s), 2f / 3.5f);
            cushion.Add(new Vector2(r, y));
        }
        cushion.Add(new Vector2(0f, SeatTop - 0.08f));
        AddLathe(cushion, 10, 0.035f, new Color(0.94f, 0.93f, 0.91f), white);
        var basep = new List<Vector2> { new(0f, 0f) };
        for (int j = 0; j <= 20; j++)
        {
            float y = 0.375f * j / 20f;
            basep.Add(new Vector2(BaseRadius(y), y));
        }
        basep.Add(new Vector2(0f, 0.375f));
        AddLathe(basep, 10, 0.0f, new Color(0.10f, 0.33f, 0.36f), white);
    }

    static float BaseRadius(float y) { float t = y / 0.375f; return 0.065f + 0.105f * Mathf.Pow(1f - t, 2.2f) + 0.05f * Mathf.Pow(t, 6f); }
    static float ChairRadiusAt(float y) => y > SeatTop - 0.08f ? 0.20f : BaseRadius(Mathf.Min(y, 0.375f));

    void AddLathe(List<Vector2> prof, int lobes, float scallop, Color col, Texture2D white)
    {
        const int N = 120;
        int M = prof.Count;
        Vector3 P(int i, int j)
        {
            float th = Mathf.Tau * i / N;
            float k = 1f + scallop * Mathf.Cos(lobes * th);
            return new Vector3(Mathf.Sin(th) * prof[j].X * k, prof[j].Y, Mathf.Cos(th) * prof[j].X * k);
        }
        var verts = new List<Vector3>(); var norms = new List<Vector3>(); var uvs = new List<Vector2>(); var idx = new List<int>();
        for (int j = 0; j < M; j++)
            for (int i = 0; i < N; i++)
            {
                Vector3 p = P(i, j);
                Vector3 ds = P(i, Math.Min(j + 1, M - 1)) - P(i, Math.Max(j - 1, 0));
                Vector3 dt = P((i + 1) % N, j) - P((i + N - 1) % N, j);
                Vector3 n = ds.Cross(dt);
                if (prof[j].X < 1e-4f || n.LengthSquared() < 1e-12f) n = new Vector3(0, j == 0 ? 1 : -1, 0);
                verts.Add(p); norms.Add(n.Normalized()); uvs.Add(new Vector2((float)i / N, (float)j / M));
            }
        for (int j = 0; j < M - 1; j++)
            for (int i = 0; i < N; i++)
            {
                int a = j * N + i, b2 = j * N + (i + 1) % N, c = (j + 1) * N + i, d = (j + 1) * N + (i + 1) % N;
                idx.AddRange(new[] { a, b2, c, b2, d, c });
            }
        var arr = new Godot.Collections.Array();
        arr.Resize((int)Mesh.ArrayType.Max);
        arr[(int)Mesh.ArrayType.Vertex] = verts.ToArray();
        arr[(int)Mesh.ArrayType.Normal] = norms.ToArray();
        arr[(int)Mesh.ArrayType.TexUV] = uvs.ToArray();
        arr[(int)Mesh.ArrayType.Index] = idx.ToArray();
        var am = new ArrayMesh();
        am.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arr);
        ShaderMaterial Mat(bool fade)
        {
            var m = new ShaderMaterial { Shader = ToonShader(fade, true, false, true) };
            m.SetShaderParameter("albedo_tex", white);
            m.SetShaderParameter("albedo_color", col);
            m.SetShaderParameter("shadow_tint", ShCloth);
            m.SetShaderParameter("gain", GCloth);
            m.SetShaderParameter("teal_on", 0f);
            m.SetShaderParameter("cast_shadows", 1f);
            return m;
        }
        var o = new ShaderMaterial { Shader = GD.Load<Shader>("res://outline.gdshader") };
        o.SetShaderParameter("albedo_tex", white);
        o.SetShaderParameter("albedo_color", col);
        var part = new ChairPart { Mi = new MeshInstance3D { Mesh = am }, Opaque = Mat(false), Fade = Mat(true), Outline = o };
        _chair.AddChild(part.Mi);
        _parts.Add(part);
    }

    // ---------------------------------------------------------------- effects: ripple + particles
    enum Kind { Star = 0, Bubble = 1, Wisp = 2, Ripple = 3 }
    class P { public Kind K; public Vector3 Pos, Vel; public float Age, Life, Size, Size2, Rot, RotVel, Drag, Phase; public Color Col; }
    readonly List<P> _ps = new();
    readonly List<MeshInstance3D> _quads = new();
    MeshInstance3D _ripple;
    ShaderMaterial _fxMix, _fxAdd, _ripMix, _ripAdd;
    float _rippleT = -1f, _rippleDur = 0.25f;
    Random _rng = new(1);

    void BuildFx()
    {
        string body = FileAccess.GetFileAsString("res://fx.gdshader.txt");
        Shader Mk(string blend) => new() { Code = "shader_type spatial;\nrender_mode unshaded, " + blend + ", depth_draw_never, cull_disabled, shadows_disabled, fog_disabled;\n" + body };
        Shader mix = Mk("blend_mix"), add = Mk("blend_add");
        _fxMix = new ShaderMaterial { Shader = mix, RenderPriority = 2 };
        _fxAdd = new ShaderMaterial { Shader = add, RenderPriority = 2 };
        _ripMix = new ShaderMaterial { Shader = mix, RenderPriority = 1 };
        _ripAdd = new ShaderMaterial { Shader = add, RenderPriority = 1 };
        var quad = new QuadMesh { Size = Vector2.One };
        for (int i = 0; i < 96; i++)
        {
            var q = new MeshInstance3D { Mesh = quad, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, Visible = false };
            AddChild(q);
            _quads.Add(q);
        }
        float ext = RippleR1 * 1.25f;
        _ripple = new MeshInstance3D { Mesh = new PlaneMesh { Size = new Vector2(2 * ext, 2 * ext) }, Position = new Vector3(0, 0.002f, 0),
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, Visible = false };
        AddChild(_ripple);
        _ripple.SetInstanceShaderParameter("kind", 3f);
        _ripple.SetInstanceShaderParameter("extent", ext);
        ApplyBlend();
    }

    void ApplyBlend()
    {
        foreach (var q in _quads) q.MaterialOverride = _additive ? _fxAdd : _fxMix;
        _ripple.MaterialOverride = _additive ? _ripAdd : _ripMix;
    }

    float Rnd(float a, float b) => a + (float)_rng.NextDouble() * (b - a);

    void StartRipple(float dur) { _rippleT = 0f; _rippleDur = dur; }

    Vector3 CamDirXZ() { var z = _cam.GlobalTransform.Basis.Z; return new Vector3(z.X, 0, z.Z).Normalized(); }

    void SpawnStars()
    {
        Color[] cols = { Cyan, Green, Gold };
        float yaw0 = Mathf.Atan2(CamDirXZ().X, CamDirXZ().Z);
        for (int i = 0; i < StarCount; i++)
        {
            float th = yaw0 + Rnd(-1.7f, 1.7f), r = Rnd(0.22f, 0.32f);
            float delay = Rnd(0f, 0.07f);
            _ps.Add(new P { K = Kind.Star, Pos = new Vector3(Mathf.Sin(th) * r, Rnd(0.06f, 0.5f), Mathf.Cos(th) * r), Vel = new Vector3(0, 0.08f, 0),
                Age = -delay, Life = Mathf.Min(Rnd(0.28f, 0.36f), DecoLife - delay), Size = StarSize * Rnd(0.7f, 1f),
                Rot = Rnd(-0.3f, 0.3f), RotVel = Rnd(-2.5f, 2.5f), Col = cols[i % 3] });
        }
    }

    void SpawnBubbles(int n, float yLo, float yHi)
    {
        float yaw0 = Mathf.Atan2(CamDirXZ().X, CamDirXZ().Z);
        for (int i = 0; i < n; i++)
        {
            float th = yaw0 + Rnd(-1.9f, 1.9f), y = Rnd(yLo, yHi), r = ChairRadiusAt(y) + Rnd(0.01f, 0.06f);
            float delay = Rnd(0f, 0.08f);
            _ps.Add(new P { K = Kind.Bubble, Pos = new Vector3(Mathf.Sin(th) * r, y, Mathf.Cos(th) * r), Vel = new Vector3(0, Rnd(0.35f, 0.6f), 0),
                Age = -delay, Life = Mathf.Min(Rnd(0.32f, 0.45f), DecoLife - delay), Size = Rnd(0.028f, 0.04f), Phase = Rnd(0, 6.28f), Col = BubbleCol });
        }
    }

    void SpawnWisp(float y, float delay)
    {
        float th = Rnd(0, Mathf.Tau), r = ChairRadiusAt(y) * Rnd(0.8f, 1.0f) * _chair.Scale.X;
        Vector3 radial = new(Mathf.Sin(th), 0, Mathf.Cos(th));
        _ps.Add(new P { K = Kind.Wisp, Pos = radial * r + new Vector3(0, y * _chair.Scale.Y, 0),
            Vel = radial * Rnd(0.25f, 0.6f) + new Vector3(Rnd(-0.1f, 0.1f), Rnd(0.35f, 0.8f), 0), Drag = 4f,
            Age = -delay, Life = WispLife * Rnd(0.65f, 1f), Size = Rnd(0.07f, 0.11f), Size2 = Rnd(0.022f, 0.032f), Col = WispCol });
    }

    void StepFx(float dt)
    {
        if (_rippleT >= 0f) { _rippleT += dt; if (_rippleT > _rippleDur) _rippleT = -1f; }
        for (int i = _ps.Count - 1; i >= 0; i--)
        {
            var p = _ps[i];
            p.Age += dt;
            if (p.Age < 0f) continue;
            if (p.Age >= p.Life) { _ps.RemoveAt(i); continue; }
            p.Vel *= Mathf.Exp(-p.Drag * dt);
            p.Pos += p.Vel * dt;
            p.Rot += p.RotVel * dt;
        }
    }

    void ApplyFx()
    {
        // ripple
        _ripple.Visible = _rippleT >= 0f;
        if (_ripple.Visible)
        {
            float u = Mathf.Clamp(_rippleT / _rippleDur, 0f, 1f);
            float e = 1f - Mathf.Pow(1f - u, 3f);
            float a = Mathf.Min(_rippleT / 0.03f, 1f) * Mathf.Pow(1f - u, 1.3f);
            _ripple.SetInstanceShaderParameter("radius", Mathf.Lerp(RippleR0, RippleR1, e));
            _ripple.SetInstanceShaderParameter("tint", new Color(RippleCol, a));
        }
        // billboards
        var cb = _cam.GlobalTransform.Basis;
        int qi = 0;
        foreach (var p in _ps)
        {
            if (p.Age < 0f || qi >= _quads.Count) continue;
            var q = _quads[qi++];
            float u = p.Age / p.Life;
            float sx, sy, rot = p.Rot, alpha = 1f;
            Vector3 pos = p.Pos;
            switch (p.K)
            {
                case Kind.Star:
                    float grow = u < 0.25f ? 1f - Mathf.Pow(1f - u / 0.25f, 2f) : 1f;
                    float shrink = u > 0.55f ? 1f - (u - 0.55f) / 0.45f : 1f;
                    sx = sy = p.Size * grow * shrink;
                    break;
                case Kind.Bubble:
                    sx = sy = p.Size * Mathf.Min(1f, 0.4f + u * 6f);
                    alpha = 1f - Mathf.SmoothStep(0.6f, 1f, u);
                    pos += cb.X * Mathf.Sin(p.Phase + p.Age * 22f) * 0.006f;
                    break;
                default: // wisp, stretched along its screen-space velocity
                    Vector2 vs = new(p.Vel.Dot(cb.X), p.Vel.Dot(cb.Y));
                    rot = Mathf.Atan2(vs.Y, vs.X);
                    sx = p.Size * (0.6f + 0.4f * Mathf.Min(vs.Length(), 1f)) * (1f - 0.3f * u);
                    sy = p.Size2 * (1f - 0.5f * u);
                    alpha = Mathf.Min(p.Age / 0.025f, 1f) * Mathf.Pow(1f - u, 1.5f);
                    break;
            }
            var basis = cb * new Basis(Vector3.Back, rot) * Basis.FromScale(new Vector3(Mathf.Max(sx, 1e-4f), Mathf.Max(sy, 1e-4f), 1f));
            q.GlobalTransform = new Transform3D(basis, pos);
            q.SetInstanceShaderParameter("kind", (float)(int)p.K);
            q.SetInstanceShaderParameter("tint", new Color(p.Col, alpha));
            q.Visible = true;
        }
        for (; qi < _quads.Count; qi++) _quads[qi].Visible = false;
    }

    // ---------------------------------------------------------------- the sequence
    enum Ph { Idle, Lead, Conjure, Hold, StandUp, Dismiss, HoldEnd }
    enum Chain { Full, ConjureOnly, DismissOnly }
    Ph _ph = Ph.Idle;
    Chain _chain;
    float _pt;                         // time in the current phase
    float _poseW, _poseTarget;         // 0 standing, 1 seated
    // chair state
    bool _chairOn, _chairStarted;
    float _scale = 1f, _vel, _alpha = 1f, _dissY = DissolveHi, _water;
    bool _dissOn;
    float _wholeAt = -1f, _sitAt = -1f, _decoAt = -1f, _cWispAcc, _blink;
    bool _decoDone;

    void ResetStanding()
    {
        _ps.Clear(); _rippleT = -1f;
        _chairOn = false; _poseW = _poseTarget = 0f; _blink = 0f; _dissOn = false;
        _ph = Ph.Idle;
    }

    void ResetSeated()
    {
        _ps.Clear(); _rippleT = -1f;
        _chairOn = true; _scale = 1f; _vel = 0f; _alpha = 1f; _dissOn = false; _water = 0f;
        _poseW = _poseTarget = 1f; _blink = 0f;
        _ph = Ph.Idle;
    }

    void Begin(Ph ph)
    {
        _ph = ph; _pt = 0f;
        if (ph == Ph.Conjure)
        {
            _rng = new Random(23);
            _chairOn = false; _chairStarted = false; _wholeAt = _sitAt = -1f; _decoDone = false;
            _decoAt = ChairStart + DecoAt * ChairDur;
            StartRipple(RippleDur);
        }
        else if (ph == Ph.Dismiss)
        {
            _rng = new Random(8);
            StartRipple(DismissDur);
            _vel = 0f; _cWispAcc = 0f;
            if (_variant == 0) for (int i = 0; i < WispCount; i++) SpawnWisp(Rnd(0.04f, SeatTop), Rnd(0f, 0.04f));
        }
        else if (ph == Ph.StandUp) _poseTarget = 0f;
        else if (ph == Ph.Idle) PrintState("done");
    }

    void Step(float dt)
    {
        if (dt <= 0f) return;
        _pt += dt;
        switch (_ph)
        {
            case Ph.Lead: if (_pt >= LeadIn) Begin(Ph.Conjure); break;
            case Ph.Conjure:
                ConjureTick(dt);
                if (_sitAt >= 0f && _pt >= _sitAt + PoseLerp && _pt >= _decoAt + DecoLife)
                    Begin(_chain == Chain.Full ? Ph.Hold : Ph.Idle);
                break;
            case Ph.Hold: if (_pt >= HoldSeated) Begin(Ph.StandUp); break;
            case Ph.StandUp: if (_pt >= PoseLerp) Begin(Ph.Dismiss); break;
            case Ph.Dismiss:
                DismissTick(dt);
                if (_pt >= DismissDur && _ps.Count == 0) Begin(_chain == Chain.Full ? Ph.HoldEnd : Ph.Idle);
                break;
            case Ph.HoldEnd: if (_pt >= HoldEnd) Begin(Ph.Idle); break;
        }
        _poseW = PoseLerp <= 0f ? _poseTarget : Mathf.MoveToward(_poseW, _poseTarget, dt / PoseLerp);
        StepFx(dt);
    }

    void IntegrateSpring(float target, float dt)
    {
        const int sub = 8;
        float h = dt / sub;
        for (int i = 0; i < sub; i++)
        {
            float acc = -Stiffness * (_scale - target) - Damping * _vel;
            _vel += acc * h;
            _scale += _vel * h;
        }
    }

    static float EaseOut3(float u) => 1f - Mathf.Pow(1f - Mathf.Clamp(u, 0f, 1f), 3f);
    static float EaseIn2(float u) { u = Mathf.Clamp(u, 0f, 1f); return u * u; }

    void ConjureTick(float dt)
    {
        float tc = _pt;
        float u = (tc - ChairStart) / ChairDur;
        if (tc >= ChairStart)
        {
            if (!_chairStarted)
            {
                _chairStarted = true; _chairOn = true;
                _scale = _variant == 2 ? 1f : StartScale; _vel = 0f; _alpha = _variant == 2 ? 1f : 0f;
                _dissOn = _variant == 2; _dissY = DissolveLo; _water = 1f;
            }
            else if (_variant == 2)
            {
                _dissY = Mathf.Lerp(DissolveLo, DissolveHi, EaseOut3(u));
                _water = u < 1f ? 1f : 1f - Mathf.Clamp((tc - ChairStart - ChairDur) / WaterFade, 0f, 1f);
                if (u >= 1f && _water <= 0f) _dissOn = false;
            }
            else
            {
                IntegrateSpring(1f, dt);
                _alpha = EaseOut3((tc - ChairStart) / ChairFade);
            }
            bool whole = _variant == 2 ? u >= 1f : _alpha >= 0.999f && Mathf.Abs(_scale - 1f) <= WholeTol;
            if (whole && _wholeAt < 0f) { _wholeAt = tc; _sitAt = tc + SitDelay; }
        }
        // eye-close hooked to the Chair's start
        float eu = (tc - ChairStart) / EyeDur;
        _blink = eu > 0f && eu < 1f ? Mathf.Pow(Mathf.Sin(Mathf.Pi * eu), 0.7f) : 0f;
        // decoration in the last ~20% of the Chair's move
        if (!_decoDone && tc >= _decoAt)
        {
            _decoDone = true;
            if (_variant == 0) { SpawnStars(); SpawnBubbles(BubbleCount, 0.05f, SeatTop); }
            if (_variant == 2) SpawnBubbles(BubbleCount, SeatTop - 0.1f, SeatTop);
        }
        if (_sitAt >= 0f && tc >= _sitAt) _poseTarget = 1f;
    }

    void DismissTick(float dt)
    {
        float td = _pt, u = td / DismissDur;
        switch (_variant)
        {
            case 0:
                float b = td / BurstDur;
                _alpha = 1f - EaseOut3(b);
                _scale = 1f + BurstSwell * EaseOut3(b);
                if (b >= 1f) _chairOn = false;
                break;
            case 1:
                IntegrateSpring(StartScale, dt);
                _alpha = 1f - EaseIn2(u);
                if (u >= 1f) _chairOn = false;
                break;
            default:
                _dissOn = true; _water = 1f;
                _dissY = Mathf.Lerp(DissolveHi, DissolveLo, EaseIn2(u));
                if (u < 1f)
                {
                    _cWispAcc += CWispRate * dt;
                    for (; _cWispAcc >= 1f; _cWispAcc -= 1f) SpawnWisp(Mathf.Clamp(_dissY + Rnd(-0.03f, 0.01f), 0.02f, SeatTop), 0f);
                }
                else _chairOn = false;
                break;
        }
    }

    void ApplyVisuals()
    {
        ApplyPose(_poseW);
        if (_blinkIdx >= 0) _mesh.SetBlendShapeValue(_blinkIdx, _blink);
        _chair.Visible = _chairOn;
        _blobChair.Visible = _chairOn;
        if (_chairOn)
        {
            _chair.Scale = Vector3.One * _scale;
            bool fading = _alpha < 0.999f;
            bool whole = !fading && !_dissOn && Mathf.Abs(_scale - 1f) <= WholeTol;
            foreach (var p in _parts)
            {
                p.Mi.MaterialOverride = fading ? p.Fade : p.Opaque;
                p.Fade.SetShaderParameter("alpha_mult", _alpha);
                p.Opaque.SetShaderParameter("dissolve_on", _dissOn ? 1f : 0f);
                p.Opaque.SetShaderParameter("dissolve_y", _dissY);
                p.Opaque.SetShaderParameter("water", _water);
                p.Opaque.NextPass = whole ? p.Outline : null;   // the hull outline can't fade or dissolve
                p.Mi.CastShadow = _alpha >= 0.5f ? GeometryInstance3D.ShadowCastingSetting.On : GeometryInstance3D.ShadowCastingSetting.Off;
            }
            float formed = _dissOn ? Mathf.Clamp((_dissY - DissolveLo) / (DissolveHi - DissolveLo), 0f, 1f) : 1f;
            ((ShaderMaterial)_blobChair.MaterialOverride).SetShaderParameter("opacity", ContactOpacity * 0.5f * _alpha * formed);
            _blobChair.Scale = Vector3.One * _scale;
        }
        ApplyFx();
    }

    // ---------------------------------------------------------------- pill, state, input
    void BuildPill()
    {
        var layer = new CanvasLayer();
        AddChild(layer);
        float scale = DisplayServer.ScreenGetScale();
        _pillBox = new PanelContainer();
        var sb = new StyleBoxFlat { BgColor = new Color(0.05f, 0.05f, 0.08f, 0.85f), BorderColor = new Color(1f, 0.85f, 0.1f) };
        sb.SetBorderWidthAll(Mathf.RoundToInt(2 * scale));
        sb.SetCornerRadiusAll(Mathf.RoundToInt(14 * scale));
        sb.ContentMarginLeft = sb.ContentMarginRight = 14 * scale;
        sb.ContentMarginTop = sb.ContentMarginBottom = 4 * scale;
        _pillBox.AddThemeStyleboxOverride("panel", sb);
        _pillLabel = new Label();
        _pillLabel.AddThemeFontSizeOverride("font_size", Mathf.RoundToInt(10 * scale));
        _pillLabel.AddThemeColorOverride("font_color", new Color(1f, 0.9f, 0.3f));
        _pillBox.AddChild(_pillLabel);
        layer.AddChild(_pillBox);
    }

    float Zeta => Damping / (2f * Mathf.Sqrt(Stiffness));

    string State() =>
        $"variant={VariantNames[_variant]} blend={(_additive ? "additive" : "mix")} timescale={TimeScales[_tsIdx]}x " +
        $"start_scale={StartScale:F2} spring k={Stiffness:F0} c={Damping:F0} (zeta {Zeta:F2}) | " +
        $"ripple 0-{RippleDur:F2}s r {RippleR0:F2}-{RippleR1:F2}m, chair @{ChairStart:F2}s ~{ChairDur:F2}s fade {ChairFade:F2}s, eye {EyeDur:F2}s, " +
        $"deco @{DecoAt * 100:F0}% of chair <= {DecoLife:F2}s ({StarCount} stars, {BubbleCount} bubbles), sit +{SitDelay:F2}s after whole, pose lerp {PoseLerp:F2}s, " +
        $"dismiss {DismissDur:F2}s (A burst {BurstDur:F2}s, {WispCount} wisps <= {WispLife:F2}s) | phase={_ph}";

    void PrintState(string why) => GD.Print($"[conjure] {why}: {State()}");

    void OnChange()
    {
        PrintState("state");
        UpdatePill();
    }

    void UpdatePill()
    {
        _pillLabel.Text = $"PROTOTYPE · {VariantNames[_variant]} · {TimeScales[_tsIdx]}x · start {StartScale:F2} · k {Stiffness:F0} c {Damping:F0} (ζ {Zeta:F2}) · {(_additive ? "additive" : "mix")} · " +
                          $"sit = pose lerp, no clips   [Space C D · ←/→ 1-3 · T · [ ] · - = · , . · P · H · Q]";
        _pillBox.Visible = _pill && _shotsDir == null;
        _pillBox.ResetSize();
        var sz = _pillBox.GetCombinedMinimumSize();
        _pillBox.Position = new Vector2((_vp.X - sz.X) / 2f + _vp.X * 0.1f, _vp.Y - sz.Y - 4f * DisplayServer.ScreenGetScale());
    }

    void PlaceCamera()
    {
        float yaw = Mathf.DegToRad(25), pitch = Mathf.DegToRad(10);
        Vector3 d = new(Mathf.Sin(yaw) * Mathf.Cos(pitch), Mathf.Sin(pitch), Mathf.Cos(yaw) * Mathf.Cos(pitch));
        _cam.Size = _orthoM;
        Vector3 target = new(0, HeightM / 2f, 0);
        _cam.LookAtFromPosition(target + d * 5f, target, Vector3.Up);
        var bs = _cam.GlobalTransform.Basis;
        float mPerPx = _cam.Size / _vp.Y;
        float want = -(_vp.Y / 2f - 10f * DisplayServer.ScreenGetScale()) * mPerPx;
        float have = (Vector3.Zero - _cam.GlobalPosition).Dot(bs.Y);
        _cam.GlobalPosition += bs.Y * (have - want);
        float wantX = (0.30f - 0.5f) * _vp.X * mPerPx;
        float haveX = (target - _cam.GlobalPosition).Dot(bs.X);
        _cam.GlobalPosition += bs.X * (haveX - wantX);
    }

    Rect2 SceneRect()
    {
        var pts = new List<Vector3>();
        foreach (float x in new[] { -0.6f, 0.6f }) foreach (float y in new[] { 0f, 1.68f }) foreach (float z in new[] { -0.6f, 0.7f })
            pts.Add(new Vector3(x, y, z));
        pts.Add(new Vector3(1.4f, 0, -1.8f)); pts.Add(new Vector3(-0.3f, 0, -1.8f));   // floor shadow
        Rect2 r = new(_cam.UnprojectPosition(pts[0]), Vector2.Zero);
        foreach (var p in pts) r = r.Expand(_cam.UnprojectPosition(p));
        return r.Intersection(new Rect2(Vector2.Zero, _vp));
    }

    Rect2 BoxRect(float hx, float top, float z0, float z1)
    {
        Rect2 r = new(_cam.UnprojectPosition(Vector3.Zero), Vector2.Zero);
        foreach (float x in new[] { -hx, hx }) foreach (float y in new[] { 0f, top }) foreach (float z in new[] { z0, z1 })
            r = r.Expand(_cam.UnprojectPosition(new Vector3(x, y, z)));
        return r;
    }

    string MetaRect(Rect2 c) => $"[{(int)c.Position.X - _crop.Position.X}, {Math.Max(0, (int)c.Position.Y - _crop.Position.Y)}, {(int)c.Size.X}, {(int)c.Size.Y}]";

    void UpdatePassthrough()
    {
        if (_shotsDir != null) return;
        Rect2 r = SceneRect().Grow(4).Intersection(new Rect2(Vector2.Zero, _vp));
        DisplayServer.WindowSetMousePassthrough(new[] { r.Position, new Vector2(r.End.X, r.Position.Y), r.End, new Vector2(r.Position.X, r.End.Y) });
    }

    void Play(Chain c)
    {
        _chain = c;
        switch (c)
        {
            case Chain.Full: ResetStanding(); _chain = c; Begin(Ph.Lead); break;
            case Chain.ConjureOnly: ResetStanding(); _chain = c; Begin(Ph.Conjure); break;
            case Chain.DismissOnly: ResetSeated(); _chain = c; Begin(Ph.StandUp); break;
        }
        PrintState($"play {c}");
    }

    public override void _UnhandledInput(InputEvent e)
    {
        if (e is not InputEventKey k || !k.Pressed || k.Echo || _shotsDir != null) return;
        switch (k.Keycode)
        {
            case Key.Space: Play(Chain.Full); return;
            case Key.C: Play(Chain.ConjureOnly); return;
            case Key.D: Play(Chain.DismissOnly); return;
            case Key.Right: _variant = (_variant + 1) % 3; break;
            case Key.Left: _variant = (_variant + 2) % 3; break;
            case Key.Key1: _variant = 0; break;
            case Key.Key2: _variant = 1; break;
            case Key.Key3: _variant = 2; break;
            case Key.T: _tsIdx = (_tsIdx + 1) % TimeScales.Length; break;
            case Key.Bracketleft: StartScale = Mathf.Max(0.5f, StartScale - 0.05f); break;
            case Key.Bracketright: StartScale = Mathf.Min(1f, StartScale + 0.05f); break;
            case Key.Minus: Stiffness = Mathf.Max(50f, Stiffness - 50f); break;
            case Key.Equal: Stiffness += 50f; break;
            case Key.Comma: Damping = Mathf.Max(2f, Damping - 2f); break;
            case Key.Period: Damping += 2f; break;
            case Key.P: _additive = !_additive; ApplyBlend(); break;
            case Key.H: _pill = !_pill; break;
            case Key.Q: case Key.Escape: GetTree().Quit(); return;
            default: return;
        }
        OnChange();
    }

    bool _camPlaced;
    public override void _Process(double delta)
    {
        if (!_camPlaced) { PlaceCamera(); _camPlaced = true; UpdatePassthrough(); }
        if (_shotsDir != null) { ShotsTick(); return; }
        Step((float)delta * TimeScales[_tsIdx]);
        ApplyVisuals();
    }

    // ---------------------------------------------------------------- shots mode: fixed 60 fps sequences
    readonly List<(string name, Action setup, int frames)> _seqs = new();
    int _seqIdx = -1, _frame, _warm;
    string _pending;
    Rect2I _crop;
    const float ShotDt = 1f / 60f;

    void StartShots()
    {
        System.IO.Directory.CreateDirectory(_shotsDir);
        string[] vn = { "A", "B", "C" };
        foreach (bool add in new[] { false, true })
            for (int v = 0; v < 3; v++)
            {
                int vv = v; bool a = add;
                _seqs.Add(($"{vn[v]}_conjure_{(add ? "add" : "mix")}", () => { _variant = vv; _additive = a; ApplyBlend(); Play(Chain.ConjureOnly); }, 66));
                _seqs.Add(($"{vn[v]}_dismiss_{(add ? "add" : "mix")}", () => { _variant = vv; _additive = a; ApplyBlend(); Play(Chain.DismissOnly); }, 48));
            }
        // warm-up: every material on screen once (both blends, fading + dissolving chair), so no pipeline
        // compiles inside a sequence
        _variant = 0; Play(Chain.ConjureOnly);
        for (int i = 0; i < 40; i++) Step(ShotDt);
        SpawnWisp(0.3f, 0f);
        _warm = 60;
    }

    void ShotsTick()
    {
        if (_pending != null) { Capture(_pending); _pending = null; }
        if (_warm > 0)
        {
            _warm--;
            if (_warm == 30) { _additive = true; ApplyBlend(); _variant = 2; Play(Chain.DismissOnly); for (int i = 0; i < 25; i++) Step(ShotDt); }
            ApplyVisuals();
            return;
        }
        if (_seqIdx < 0 || _frame >= _seqs[_seqIdx].frames)
        {
            _seqIdx++;
            if (_seqIdx >= _seqs.Count)
            {
                string meta = $"{{\"chair\": {MetaRect(BoxRect(0.45f, 0.7f, -0.45f, 0.45f))}, \"figure\": {MetaRect(BoxRect(0.55f, 1.7f, -0.55f, 0.6f))}, \"fps\": 60}}";
                System.IO.File.WriteAllText(System.IO.Path.Combine(_shotsDir, "meta.json"), meta);
                GD.Print("[conjure] shots done");
                GetTree().Quit();
                return;
            }
            _seqs[_seqIdx].setup();
            _frame = 0;
            Rect2 r = SceneRect().Grow(10);
            _crop = new Rect2I((int)r.Position.X, (int)r.Position.Y, (int)r.Size.X, (int)r.Size.Y);
        }
        else Step(ShotDt);
        ApplyVisuals();
        _pending = $"{_seqs[_seqIdx].name}_{_frame:000}";
        _frame++;
    }

    void Capture(string name)
    {
        var img = GetViewport().GetTexture().GetImage();
        var crop = _crop.Intersection(new Rect2I(0, 0, img.GetWidth(), img.GetHeight()));
        img = img.GetRegion(crop);
        img.SavePng(System.IO.Path.Combine(_shotsDir, name + ".raw.png"));
        if (name.EndsWith("_000")) GD.Print($"[conjure] SEQ {name} crop {crop} state: {State()}");
    }
}
