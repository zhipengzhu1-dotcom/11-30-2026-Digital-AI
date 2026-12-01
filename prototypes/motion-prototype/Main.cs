// PROTOTYPE, throwaway. Issue #26: does AI-made motion on her rig look right at 250 pt?
// Plays retargeted clips (from retarget/retarget.py) on her in the transparent overlay, in look B of #16, with
// the pearl-shell Chair, and spring-bone Sway on the physics bones that deform the mesh (Fringe rigid, no colliders).
// Args after `--`: --model=<glb> --meta=<clips json> --swaybones=<sway json> --tex=<model folder>
//                  [--clip=<name>] [--sway=on|off] [--stiffness= --drag= --gravity= --heavy= --center=<bone|""> --breeze=] [--t=<s>] [--snap=<dir>] (snap: save viewport PNGs over 4 s, then quit)
// Keys: ←/→ or 1-9 clip, S sway on/off, Space pause, R restart clip, C chair always/auto, H label, Q quit.
using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;

public partial class Main : Node3D
{
    // ======================= tuning =======================
    const int Fps = 30;                         // fixed frame rate: spring bones depend on it (godot#103229)
    // Sway (#26 tuning pass): 8/0.8 in world space whipped hair a body-width out on the 0.4 s SitDown drop
    static float Stiffness = 12.0f, Drag = 0.9f, Gravity = 0.0f, Radius = 0.01f;
    static float HeavyK = 3f;                   // stiffness multiplier for the long chains (back hair, Tails, skirt: >= HeavyJoints joints)
    const int HeavyJoints = 10;
    static string CenterBone = "センター";       // springs simulate relative to the center bone, so the body's drop/rise doesn't fling them
    static float Breeze = 0.3f;                 // slow external force in SeatedRest only: the subtle drift at rest
    const int ChairMargin = 20;                 // frames before/after the seated range the Chair is shown
    // ======================================================
    const float StripPt = 300f, StandPt = 250f, HeightM = 1.576f, SeatTop = 0.50f;   // seat top raised from 0.45 (keyed Sit down, #26)

    // look B of #16 (as in the look / conjure prototypes)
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
    static readonly Vector3 ShSkin = new(0.84f, 0.71f, 0.72f), ShHair = new(0.46f, 0.5f, 0.72f), ShCloth = new(0.78f, 0.71f, 0.83f);
    static readonly Vector3 GHair = new(1.32f, 1.32f, 1.4f), GIris = new(1.85f, 1.7f, 1.15f), GSkin = new(0.97f, 0.93f, 0.93f), GCloth = new(0.86f, 0.86f, 0.86f);
    static readonly Vector3 ContactColor = new(0.72f, 0.66f, 0.74f);
    const float ContactOpacity = 0.55f, ContactSoft = 0.6f;
    static readonly Vector3 ShadowInk = ContactColor * 0.06f;

    string _modelPath, _metaPath, _swayPath, _texDir, _snapDir, _startClip;
    bool _sway = true, _label = true, _paused, _chairAlways;
    Camera3D _cam;
    Node3D _model, _chair;
    Skeleton3D _skel;
    MeshInstance3D _mesh, _catcher, _blobChair, _blobFeet;
    AnimationPlayer _anim;
    SpringBoneSimulator3D _sim;
    readonly Dictionary<string, Shader> _shaders = new();
    PanelContainer _pillBox;
    Label _pillLabel;
    float _orthoM;
    Vector2 _vp;
    string[] _clips = Array.Empty<string>();
    int _clip;
    Dictionary<string, JsonElement> _meta = new();
    int _swayChains, _swayJoints, _swayTargets;
    float _startT;

    static float F(string v) => float.Parse(v, System.Globalization.CultureInfo.InvariantCulture);

    public override void _Ready()
    {
        foreach (var a in OS.GetCmdlineUserArgs())
        {
            if (a.StartsWith("--model=")) _modelPath = a[8..];
            else if (a.StartsWith("--meta=")) _metaPath = a[7..];
            else if (a.StartsWith("--swaybones=")) _swayPath = a[12..];
            else if (a.StartsWith("--tex=")) _texDir = a[6..];
            else if (a.StartsWith("--clip=")) _startClip = a[7..];
            else if (a.StartsWith("--sway=")) _sway = a[7..] != "off";
            else if (a.StartsWith("--snap=")) _snapDir = a[7..];
            else if (a.StartsWith("--stiffness=")) Stiffness = F(a[12..]);
            else if (a.StartsWith("--drag=")) Drag = F(a[7..]);
            else if (a.StartsWith("--gravity=")) Gravity = F(a[10..]);
            else if (a.StartsWith("--heavy=")) HeavyK = F(a[8..]);
            else if (a.StartsWith("--center=")) CenterBone = a[9..];
            else if (a.StartsWith("--breeze=")) Breeze = F(a[9..]);
            else if (a.StartsWith("--t=")) _startT = float.Parse(a[4..], System.Globalization.CultureInfo.InvariantCulture);
        }
        Engine.MaxFps = Fps;
        Engine.PhysicsTicksPerSecond = Fps;
        PlaceStrip();
        BuildWorld();
        LoadModel();
        BuildChair();
        BuildSway();
        BuildPill();
        if (_metaPath != null && System.IO.File.Exists(_metaPath))
            _meta = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(System.IO.File.ReadAllText(_metaPath));
        string[] first = { "SitDown", "GetUp", "SeatedRest" };   // the hand-keyed clips lead the switcher
        var all = _anim.GetAnimationList().Where(n => n != "RESET").ToList();
        _clips = first.Where(all.Contains).Concat(all.Where(n => !first.Contains(n))).ToArray();
        foreach (var n in _clips) _anim.GetAnimation(n).LoopMode = first.Contains(n) ? Animation.LoopModeEnum.None : Animation.LoopModeEnum.Linear;
        // the keyed clips chain SitDown -> SeatedRest -> GetUp -> SitDown, so no pose jumps kick the springs
        _anim.AnimationFinished += name =>
        {
            int i = Array.IndexOf(first, name.ToString());
            if (i < 0) return;
            string next = first[new[] { 2, 0, 1 }[i]];
            _clip = Array.IndexOf(_clips, next);
            _anim.Play(next);
            UpdatePill();
        };
        GD.Print($"[motion] clips: {string.Join(", ", _clips)}");
        _clip = Math.Max(0, Array.IndexOf(_clips, _startClip));
        PlayClip();
        UpdatePassthrough();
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
        GD.Print($"[motion] screen {screen} usable {usable} scale {scale} window {_vp}");
    }

    // ---------------------------------------------------------------- world, look B of #16
    void BuildWorld()
    {
        _orthoM = StripPt / StandPt * HeightM;
        _cam = new Camera3D { Projection = Camera3D.ProjectionType.Orthogonal, Size = _orthoM, Near = 0.05f, Far = 12f, Current = true };
        AddChild(_cam);
        float rx = Mathf.DegToRad(50), rz = Mathf.DegToRad(-30);
        Vector3 v1 = new(0, Mathf.Sin(rx), -Mathf.Cos(rx));
        Vector3 bd = new(-v1.Y * Mathf.Sin(rz), v1.Y * Mathf.Cos(rz), v1.Z);
        Vector3 dir = new Vector3(bd.X, bd.Z, -bd.Y).Normalized();
        var key = new DirectionalLight3D { LightEnergy = 1f, ShadowEnabled = true, ShadowBias = 0.02f, ShadowNormalBias = 1.0f, ShadowBlur = 0.5f,
            DirectionalShadowMode = DirectionalLight3D.ShadowMode.Orthogonal, DirectionalShadowMaxDistance = 8f };
        AddChild(key);
        key.LookAtFromPosition(Vector3.Zero, dir, Mathf.Abs(dir.Y) > 0.99f ? Vector3.Forward : Vector3.Up);
        var e = new Godot.Environment
        {
            BackgroundMode = Godot.Environment.BGMode.ClearColor,
            AmbientLightSource = Godot.Environment.AmbientSource.Color,
            AmbientLightColor = Colors.Black,
            TonemapMode = Godot.Environment.ToneMapper.Linear,
            GlowEnabled = false,
        };
        AddChild(new WorldEnvironment { Environment = e });
        _catcher = new MeshInstance3D { Mesh = new PlaneMesh { Size = new Vector2(6, 6) }, Position = new Vector3(0, 0.0005f, 0),
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, Layers = 2 };
        var cm = new ShaderMaterial { Shader = GD.Load<Shader>("res://catcher.gdshader") };
        cm.SetShaderParameter("color", ShadowInk);
        cm.SetShaderParameter("opacity", ContactOpacity);
        _catcher.MaterialOverride = cm;
        AddChild(_catcher);
        _blobChair = MakeBlob(new Vector2(0.62f, 0.62f));
        _blobChair.Position = new Vector3(0, 0.001f, 0);
        _blobFeet = MakeBlob(new Vector2(0.5f, 0.36f));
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
                    + (add ? ", blend_add, depth_draw_never" : alpha ? ", blend_mix, depth_draw_never" : ", depth_draw_opaque") + ";\n";
        string defs = (add ? "#define ADD_LAYER\n" : alpha ? "#define ALPHA_LAYER\n" : "") + (chair ? "#define CHAIR\n" : "");
        s = new Shader { Code = "shader_type spatial;\n" + rm + defs + body };
        _shaders[key] = s;
        return s;
    }

    Texture2D LoadTex(string rel)
    {
        var img = Image.LoadFromFile(System.IO.Path.Combine(_texDir, rel));
        if (img == null) { GD.PrintErr($"[motion] missing texture {rel}"); return null; }
        if (img.IsCompressed()) img.Decompress();
        img.GenerateMipmaps();
        return ImageTexture.CreateFromImage(img);
    }

    void LoadModel()
    {
        var doc = new GltfDocument();
        var state = new GltfState();
        var err = doc.AppendFromFile(_modelPath, state);
        if (err != Error.Ok) { GD.PrintErr($"[motion] cannot load {_modelPath}: {err}"); GetTree().Quit(1); return; }
        _model = (Node3D)doc.GenerateScene(state);
        AddChild(_model);
        _skel = FindFirst<Skeleton3D>(_model);
        _mesh = FindFirst<MeshInstance3D>(_model);
        _anim = FindFirst<AnimationPlayer>(_model);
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
        GD.Print($"[motion] model loaded: bones {_skel.GetBoneCount()} morphs {_mesh.GetBlendShapeCount()} anim player {_anim != null}");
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

    // ---------------------------------------------------------------- Sway: spring bones on the deforming physics bones
    void BuildSway()
    {
        var doc = JsonDocument.Parse(System.IO.File.ReadAllText(_swayPath)).RootElement;
        var sway = doc.GetProperty("sway").EnumerateArray().Select(x => x.GetString()).ToHashSet();
        var fringe = doc.GetProperty("fringe").EnumerateArray().Select(x => x.GetString()).ToHashSet();
        var dyn = doc.GetProperty("dynamic").EnumerateArray().Select(x => x.GetString()).Where(n => !n.Contains('錘')).ToHashSet();
        int Idx(string n) => _skel.FindBone(n);
        var kids = new Dictionary<int, List<int>>();
        foreach (var n in dyn)
        {
            int i = Idx(n); if (i < 0) { GD.PrintErr($"[motion] no bone {n}"); continue; }
            int p = _skel.GetBoneParent(i);
            if (!kids.TryGetValue(p, out var l)) kids[p] = l = new List<int>();
            l.Add(i);
        }
        int Depth(int i) => kids.TryGetValue(i, out var l) ? 1 + l.Max(Depth) : 1;
        // decompose the physics forest into paths; a branch starts a new chain; trim each chain after its last
        // bone that carries skin; skip the Fringe
        var chains = new List<List<int>>();
        var starts = new Queue<int>(dyn.Select(Idx).Where(i => i >= 0 && !dyn.Contains(_skel.GetBoneName(_skel.GetBoneParent(i)))));
        while (starts.Count > 0)
        {
            int s = starts.Dequeue();
            var path = new List<int> { s };
            int cur = s;
            while (kids.TryGetValue(cur, out var l) && l.Count > 0)
            {
                var ordered = l.OrderByDescending(Depth).ToList();
                foreach (var b in ordered.Skip(1)) starts.Enqueue(b);
                cur = ordered[0]; path.Add(cur);
            }
            int last = path.FindLastIndex(i => sway.Contains(_skel.GetBoneName(i)));
            if (last < 0 || fringe.Contains(_skel.GetBoneName(s))) continue;
            chains.Add(path.GetRange(0, last + 1));
        }
        _sim = new SpringBoneSimulator3D();
        _skel.AddChild(_sim);
        _sim.SettingCount = chains.Count;
        for (int c = 0; c < chains.Count; c++)
        {
            var ch = chains[c];
            _sim.SetRootBone(c, ch[0]);
            _sim.SetEndBone(c, ch[^1]);
            _sim.SetExtendEndBone(c, true);
            _sim.SetEndBoneDirection(c, SkeletonModifier3D.BoneDirection.FromParent);
            float len = ch.Count > 1 ? _skel.GetBoneRest(ch[^1]).Origin.Length() : 0.04f;
            _sim.SetEndBoneLength(c, Mathf.Max(len, 0.02f));
            _sim.SetStiffness(c, ch.Count >= HeavyJoints ? Stiffness * HeavyK : Stiffness);
            _sim.SetDrag(c, Drag);
            _sim.SetGravity(c, Gravity);
            _sim.SetRadius(c, Radius);
            if (CenterBone != "" && _skel.FindBone(CenterBone) >= 0)
            {
                _sim.SetCenterFrom(c, SpringBoneSimulator3D.CenterFrom.Bone);
                _sim.SetCenterBone(c, _skel.FindBone(CenterBone));
            }
            _swayJoints += ch.Count;
            _swayTargets += ch.Count(i => sway.Contains(_skel.GetBoneName(i)));
        }
        _swayChains = chains.Count;
        _sim.Active = _sway;
        GD.Print($"[motion] sway: {chains.Count} chains, {_swayJoints} simulated bones, {_swayTargets} of {sway.Count} skin-carrying physics bones " +
                 $"({fringe.Count} Fringe bones rigid), stiffness {Stiffness} (x{HeavyK} on chains of {HeavyJoints}+) drag {Drag} gravity {Gravity}, " +
                 $"center {(CenterBone == "" ? "world" : CenterBone)}, breeze {Breeze}, no colliders");
    }

    // ---------------------------------------------------------------- the Chair (pearl-shell, from a lathe; as the conjure prototype)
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
        const float BaseTop = SeatTop - 0.075f;    // the pedestal rises with the seat; cushion size unchanged
        var basep = new List<Vector2> { new(0f, 0f) };
        for (int j = 0; j <= 20; j++)
        {
            float y = BaseTop * j / 20f;
            float t = y / BaseTop;
            basep.Add(new Vector2(0.065f + 0.105f * Mathf.Pow(1f - t, 2.2f) + 0.05f * Mathf.Pow(t, 6f), y));
        }
        basep.Add(new Vector2(0f, BaseTop));
        AddLathe(basep, 10, 0.0f, new Color(0.10f, 0.33f, 0.36f), white);
    }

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
        var m = new ShaderMaterial { Shader = ToonShader(false, true, false, true) };
        m.SetShaderParameter("albedo_tex", white);
        m.SetShaderParameter("albedo_color", col);
        m.SetShaderParameter("shadow_tint", ShCloth);
        m.SetShaderParameter("gain", GCloth);
        m.SetShaderParameter("teal_on", 0f);
        m.SetShaderParameter("cast_shadows", 1f);
        var o = new ShaderMaterial { Shader = GD.Load<Shader>("res://outline.gdshader") };
        o.SetShaderParameter("albedo_tex", white);
        o.SetShaderParameter("albedo_color", col);
        m.NextPass = o;
        _chair.AddChild(new MeshInstance3D { Mesh = am, MaterialOverride = m });
    }

    // ---------------------------------------------------------------- playback
    string Clip => _clips.Length > 0 ? _clips[_clip] : "";
    int ClipFrames => _anim.HasAnimation(Clip) ? Mathf.RoundToInt((float)_anim.GetAnimation(Clip).Length * Fps) : 0;

    (int a, int b) SeatedRange()
    {
        if (_meta.TryGetValue(Clip, out var m) && m.GetProperty("seated").GetBoolean())
        {
            var r = m.GetProperty("seated_frames").EnumerateArray().Select(x => x.GetInt32()).ToArray();
            if (r.Length == 2) return (r[0], r[1]);
        }
        return (-1, -1);
    }

    void PlayClip()
    {
        if (_clips.Length == 0) return;
        _anim.Play(Clip);
        _anim.Seek(_startT, true);
        _startT = 0;
        _sim.Reset();
        GD.Print($"[motion] play {Clip}: {ClipFrames} frames, meta {(_meta.TryGetValue(Clip, out var m) ? m.ToString() : "none")}");
        UpdatePill();
    }

    int Frame => _anim.IsPlaying() || _paused ? Mathf.FloorToInt((float)_anim.CurrentAnimationPosition * Fps + 0.001f) : 0;

    void UpdateScene()
    {
        var (a, b) = SeatedRange();
        int f = Frame;
        bool seatedClip = a >= 0;
        _chair.Visible = _chairAlways || (seatedClip && f >= a - ChairMargin && f <= b + ChairMargin);
        _blobChair.Visible = _chair.Visible;
        // contact blob under her feet
        int l = _skel.FindBone("左足首D"), r = _skel.FindBone("右足首D");
        Vector3 feet = (_skel.GlobalTransform * _skel.GetBoneGlobalPose(l).Origin + _skel.GlobalTransform * _skel.GetBoneGlobalPose(r).Origin) / 2f;
        _blobFeet.Position = new Vector3(feet.X, 0.0012f, feet.Z + 0.01f);
    }

    // ---------------------------------------------------------------- label, input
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

    void UpdatePill()
    {
        if (_pillLabel == null) return;
        var (a, b) = SeatedRange();
        string kind = _meta.TryGetValue(Clip, out var m) ? (m.GetProperty("inplace").GetBoolean() ? $" · in place ({m.GetProperty("stride_speed_mps").GetDouble():F2} m/s)" : "") + (a >= 0 ? $" · seated {a}-{b}" : "") : "";
        _pillLabel.Text = $"PROTOTYPE · clip {Clip} ({_clip + 1}/{_clips.Length}) · frame {Frame:000}/{ClipFrames}{kind} · SWAY {(_sway ? "ON" : "OFF")} ({_swayTargets} bones, k {Stiffness:0.##} drag {Drag:0.##} g {Gravity:0.##}){(_paused ? " · PAUSED" : "")}" +
                          $"   [←/→ 1-9 clip · S sway · Space pause · R restart · C chair · H · Q]";
        _pillBox.Visible = _label;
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
        Rect2 r = new(_cam.UnprojectPosition(Vector3.Zero), Vector2.Zero);
        foreach (float x in new[] { -0.8f, 0.8f }) foreach (float y in new[] { 0f, 1.7f }) foreach (float z in new[] { -0.8f, 0.8f })
            r = r.Expand(_cam.UnprojectPosition(new Vector3(x, y, z)));
        r = r.Expand(_cam.UnprojectPosition(new Vector3(1.4f, 0, -1.8f)));
        return r.Intersection(new Rect2(Vector2.Zero, _vp));
    }

    void UpdatePassthrough()
    {
        if (_snapDir != null) return;
        Rect2 r = SceneRect().Grow(4).Intersection(new Rect2(Vector2.Zero, _vp));
        DisplayServer.WindowSetMousePassthrough(new[] { r.Position, new Vector2(r.End.X, r.Position.Y), r.End, new Vector2(r.Position.X, r.End.Y) });
    }

    public override void _UnhandledInput(InputEvent e)
    {
        if (e is not InputEventKey k || !k.Pressed || k.Echo) return;
        switch (k.Keycode)
        {
            case Key.Right: _clip = (_clip + 1) % _clips.Length; PlayClip(); break;
            case Key.Left: _clip = (_clip + _clips.Length - 1) % _clips.Length; PlayClip(); break;
            case >= Key.Key1 and <= Key.Key9:
                int c = (int)(k.Keycode - Key.Key1);
                if (c < _clips.Length) { _clip = c; PlayClip(); }
                break;
            case Key.S: _sway = !_sway; _sim.Active = _sway; _sim.Reset(); GD.Print($"[motion] sway {(_sway ? "on" : "off")}"); break;
            case Key.Space: _paused = !_paused; if (_paused) _anim.Pause(); else _anim.Play(); break;
            case Key.R: PlayClip(); break;
            case Key.C: _chairAlways = !_chairAlways; break;
            case Key.H: _label = !_label; break;
            case Key.Q: case Key.Escape: GetTree().Quit(); return;
        }
        UpdatePill();
    }

    double _swayT;
    void UpdateSway(double delta)   // the breeze
    {
        _swayT += delta;
        float t = (float)_swayT;
        // the breeze only blows in Rest, faded in and out over its first and last 0.6 s so GetUp starts from the drape
        float restW = 0f;
        if (Clip == "SeatedRest" && _anim.HasAnimation(Clip))
        {
            float pos = (float)_anim.CurrentAnimationPosition, len = (float)_anim.GetAnimation(Clip).Length;
            restW = Mathf.SmoothStep(0f, 0.6f, pos) * Mathf.SmoothStep(0f, 0.6f, len - 0.4f - pos);
        }
        _sim.ExternalForce = restW * Breeze * new Vector3(Mathf.Sin(t * 0.9f) + 0.5f * Mathf.Sin(t * 2.3f + 1f), 0, 0.6f * Mathf.Sin(t * 0.6f + 2f));
    }

    bool _camPlaced;
    int _snapN;
    public override void _Process(double delta)
    {
        if (!_camPlaced) { PlaceCamera(); _camPlaced = true; UpdatePassthrough(); }
        UpdateScene();
        UpdateSway(delta);
        UpdatePill();
        if (_snapDir != null) SnapTick();
    }

    // snap mode: save the viewport (straight alpha) every 10th frame for 4 s, then quit
    void SnapTick()
    {
        _snapN++;
        if (_snapN % 10 != 0) return;
        System.IO.Directory.CreateDirectory(_snapDir);
        var img = GetViewport().GetTexture().GetImage();
        img.SavePng(System.IO.Path.Combine(_snapDir, $"{Clip}_sway{(_sway ? "on" : "off")}_{_snapN:000}.png"));
        if (_snapN >= 120) GetTree().Quit();
    }
}

