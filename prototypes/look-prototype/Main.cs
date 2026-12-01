// PROTOTYPE, throwaway. Three looks for her and the Chair in the transparent overlay at ~250 pt, switchable with ←/→.
// Answers issue #16 "How should she look in real time, with lighting and shadows?". Not the app.
// Args after `--`: --model=<glb> --tex=<model folder with spa/ and normalmap/> [--shots <dir>] [--variant=1|2|3] [--bloom] [--standing]
// Keys: ←/→ or 1/2/3 variant, S seated/standing, Z 3x inspect zoom, B bloom, G glint overlays, H hide pill, Q quit.
using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

public partial class Main : Node3D
{
    const float StripPt = 300f, StandPt = 250f, HeightM = 1.576f, SeatTop = 0.45f;
    static readonly string[] VariantNames = { "A Fineline flat", "B Fineline + cast shadows", "C Lit 3D" };

    // PMX material order (render_priority for blended layers) and per-material facts from pmx_parse.json
    static readonly string[] PmxOrder = { "颜","颜2","睫眉","目","瞳","目光","目光2","白目","口舌","齿","星目","照れ","前髮","髮","体","肌","饰","饰2","珠","袖","足","宝石","结晶","鞋","裙","裙2","裙内","裙2内","裙2+","裙2内+","裙饰","裙饰2","麦克风1","麦克风1宝石","麦克风2","髮+" };
    static readonly HashSet<string> Skin = new() { "颜", "口舌", "照れ", "肌", "足" };            // PMX toon skin.bmp
    static readonly HashSet<string> Hair = new() { "睫眉", "前髮", "髮", "髮+" };                 // PMX toon hair.bmp
    static readonly HashSet<string> Unlit = new() { "目", "瞳", "目光", "目光2", "白目", "星目" }; // PMX: no toon, no shadows
    static readonly HashSet<string> Iris = new() { "目", "瞳" };
    static readonly HashSet<string> SingleSided = new() { "裙内", "裙2内", "裙2内+" };
    static readonly HashSet<string> Edge = new() { "颜","前髮","髮","体","肌","饰","饰2","珠","袖","足","宝石","鞋","裙","裙2","裙饰","麦克风1","麦克风1宝石" };
    static readonly HashSet<string> Glints = new() { "髮+", "裙2+", "裙2内+" };
    static readonly HashSet<string> BodyUv = new() { "体","肌","饰2","足","宝石","鞋","裙2","裙2内","麦克风1","麦克风1宝石","结晶" }; // tex 体.png layout
    static readonly Dictionary<string, string> Sphere = new()
    {
        ["珠"] = "spa/s1.bmp", ["宝石"] = "spa/jewel3.png", ["结晶"] = "spa/jewel3.png", ["裙2+"] = "spa/spa2.png",
        ["裙2内+"] = "spa/jewel2.png", ["麦克风1宝石"] = "spa/jewel3.png", ["髮+"] = "spa/hair_s.bmp",
    };
    static readonly Dictionary<string, float> ViewOffset = new() { ["瞳"] = 0.0003f, ["目光"] = 0.0006f, ["目光2"] = 0.0009f, ["髮+"] = 0.0003f, ["裙2+"] = 0.0003f, ["裙2内+"] = 0.0003f };
    // Glint overlays (髮+, 裙2+, 裙2内+): texture alpha tops out at 0.27, so even with their additive sphere
    // maps they vanish. Drawn additively with the alpha boosted x4 (the inspection sheet viewed them at x6-x8).
    const float GlintGain = 4f;
    static readonly Dictionary<string, float> Morphs = new() { ["にやり"] = 0.6f, ["口角上げ"] = 0.5f, ["あ"] = 0.45f, ["にこり"] = 0.6f };

    // style/fineline.json
    static readonly Vector3 ShSkin = new(0.84f, 0.71f, 0.72f), ShHair = new(0.46f, 0.5f, 0.72f), ShCloth = new(0.78f, 0.71f, 0.83f);
    static readonly Vector3 GHair = new(1.32f, 1.32f, 1.4f), GIris = new(1.85f, 1.7f, 1.15f), GSkin = new(0.97f, 0.93f, 0.93f), GCloth = new(0.86f, 0.86f, 0.86f);
    static readonly Vector3 ContactColor = new(0.72f, 0.66f, 0.74f);
    const float ContactOpacity = 0.55f, ContactSoft = 0.6f;
    // The raw contact colour (sRGB ~0.87) is lighter than most desktops (it read as a pale patch over the
    // busy test background), so shadows use the same hue at ~25% sRGB value: a darkening over any desktop.
    static readonly Vector3 ShadowInk = ContactColor * 0.06f;

    string _modelPath, _texDir, _shotsDir, _only;
    int _variant;
    bool _seated = true, _zoom, _bloom, _glints = true, _pill = true, _normalMap = true;
    Camera3D _cam;
    DirectionalLight3D _key;
    DirectionalLight3D _fill, _back;
    WorldEnvironment _env;
    Node3D _model, _chair;
    Skeleton3D _skel;
    MeshInstance3D _mesh, _catcher, _blobChair, _blobFeet;
    readonly List<ShaderMaterial> _toon = new();
    readonly List<ShaderMaterial> _glintMats = new();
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
            else if (args[i].StartsWith("--only=")) _only = args[i][7..];
            else if (args[i].StartsWith("--variant=")) SetVariant(int.Parse(args[i][10..]) - 1);
            else if (args[i] == "--bloom") _bloom = true;
            else if (args[i] == "--standing") _seated = false;
            else if (args[i].StartsWith("--pose="))
            {
                var f = args[i][7..].Split(',').Select(float.Parse).ToArray();
                (Thigh, Knee, ArmDown, Elbow) = (f[0], f[1], f[2], f[3]);
            }
        }
        Engine.MaxFps = 30;
        PlaceStrip();
        BuildWorld();
        LoadModel();
        BuildChair();
        BuildPill();
        ApplyAll();
        if (_shotsDir != null) StartShots();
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
        GD.Print($"[look] screen {screen} usable {usable} scale {scale} window {_vp}");
    }

    void BuildWorld()
    {
        _orthoM = StripPt / StandPt * HeightM;
        _cam = new Camera3D { Projection = Camera3D.ProjectionType.Orthogonal, Size = _orthoM, Near = 0.05f, Far = 12f, Current = true };
        AddChild(_cam);

        // style.sun.rot (50, 0, -30) Blender XYZ euler -> travel direction, converted to Godot Y-up
        // Blender applies X then Z: (0,0,-1) -Rx(50)-> (0, sin50, -cos50) -Rz(-30)->
        float rx = Mathf.DegToRad(50), rz = Mathf.DegToRad(-30);
        Vector3 v1 = new(0, Mathf.Sin(rx), -Mathf.Cos(rx));
        Vector3 bd = new(-v1.Y * Mathf.Sin(rz), v1.Y * Mathf.Cos(rz), v1.Z); // Blender coords (Z up)
        Vector3 dir = new Vector3(bd.X, bd.Z, -bd.Y).Normalized(); // Godot coords
        _key = new DirectionalLight3D { LightEnergy = 1f, ShadowBias = 0.02f, ShadowNormalBias = 1.0f, ShadowBlur = 0.5f,
            DirectionalShadowMode = DirectionalLight3D.ShadowMode.Orthogonal, DirectionalShadowMaxDistance = 8f };
        AddChild(_key);
        _key.LookAtFromPosition(Vector3.Zero, dir, Mathf.Abs(dir.Y) > 0.99f ? Vector3.Forward : Vector3.Up);
        GD.Print($"[look] key light travel dir {dir}");

        // Variant C only: cool fill from her left-front, warm back rim from behind-above. Not on the catcher (layer 2).
        _fill = new DirectionalLight3D { LightEnergy = 0.25f, LightColor = new Color(0.62f, 0.75f, 1f), LightCullMask = 1 };
        AddChild(_fill);
        _fill.LookAtFromPosition(Vector3.Zero, new Vector3(-0.7f, -0.25f, -0.6f).Normalized(), Vector3.Up);
        _back = new DirectionalLight3D { LightEnergy = 0.9f, LightColor = new Color(1f, 0.95f, 0.88f), LightCullMask = 1 };
        AddChild(_back);
        _back.LookAtFromPosition(Vector3.Zero, new Vector3(-0.35f, -0.45f, 0.82f).Normalized(), Vector3.Up);

        var e = new Godot.Environment
        {
            BackgroundMode = Godot.Environment.BGMode.ClearColor,
            AmbientLightSource = Godot.Environment.AmbientSource.Color,
            AmbientLightColor = Colors.Black,   // all materials disable ambient anyway
            TonemapMode = Godot.Environment.ToneMapper.Linear,
            // style.bloom: threshold 0.86, strength 0.45, size 0.7 (mapped to the upper glow levels)
            GlowHdrThreshold = 0.86f,
            GlowIntensity = 0.45f,
            GlowStrength = 1f,
            GlowBloom = 0f,
            GlowBlendMode = Godot.Environment.GlowBlendModeEnum.Additive,
            GlowHdrScale = 1.0f,
        };
        float[] lv = { 0f, 0.3f, 0.6f, 1f, 1f, 0.7f, 0.3f };
        for (int i = 0; i < 7; i++) e.SetGlowLevel(i, lv[i]);
        _env = new WorldEnvironment { Environment = e };
        AddChild(_env);

        // Shadow catcher: invisible floor that shows only the key light's shadow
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
    }

    MeshInstance3D MakeBlob(Vector2 size)
    {
        var m = new MeshInstance3D
        {
            Mesh = new PlaneMesh { Size = size },
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            Layers = 2,
        };
        var sm = new ShaderMaterial { Shader = GD.Load<Shader>("res://blob.gdshader") };
        sm.SetShaderParameter("color", ShadowInk);
        sm.SetShaderParameter("soft", ContactSoft);
        m.MaterialOverride = sm;
        AddChild(m);
        return m;
    }

    Shader ToonShader(bool alpha, bool cullBack, bool add = false)
    {
        string key = $"{alpha}{cullBack}{add}";
        if (_shaders.TryGetValue(key, out var s)) return s;
        string body = FileAccess.GetFileAsString("res://toon.gdshader.txt");
        string rm = "render_mode " + (cullBack ? "cull_back" : "cull_disabled") + ", specular_disabled, ambient_light_disabled, fog_disabled"
                    + (add ? ", blend_add, depth_draw_never" : alpha ? ", blend_mix, depth_draw_never" : ", depth_draw_opaque") + ";\n";
        string code = "shader_type spatial;\n" + rm + (add ? "#define ADD_LAYER\n" : alpha ? "#define ALPHA_LAYER\n" : "") + body;
        s = new Shader { Code = code };
        _shaders[key] = s;
        return s;
    }

    Texture2D LoadTex(string rel, bool mipmaps = true)
    {
        var img = Image.LoadFromFile(System.IO.Path.Combine(_texDir, rel));
        if (img == null) { GD.PrintErr($"[look] missing texture {rel}"); return null; }
        if (img.IsCompressed()) img.Decompress();
        if (mipmaps) img.GenerateMipmaps();
        return ImageTexture.CreateFromImage(img);
    }

    void LoadModel()
    {
        var doc = new GltfDocument();
        var state = new GltfState();
        var err = doc.AppendFromFile(_modelPath, state);
        if (err != Error.Ok) { GD.PrintErr($"[look] cannot load {_modelPath}: {err}"); GetTree().Quit(1); return; }
        _model = (Node3D)doc.GenerateScene(state);
        AddChild(_model);
        _skel = FindFirst<Skeleton3D>(_model);
        _mesh = FindFirst<MeshInstance3D>(_model);
        _mesh.CustomAabb = new Aabb(new Vector3(-2, -2, -2), new Vector3(4, 4, 4));
        GD.Print($"[look] model loaded: bones {_skel.GetBoneCount()} surfaces {_mesh.Mesh.GetSurfaceCount()} meshScale {_mesh.GlobalTransform.Basis.Scale}");

        var normalTex = LoadTex("normalmap/Avatar_Girl_Catalyst_Vodyanitsa_Tex_Body01_Normalmap.png");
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
            m.SetShaderParameter("alpha_mult", name == "照れ" ? 0f : 1f);   // blush stays off
            if (Sphere.TryGetValue(name, out var sp))
            {
                if (!sphereCache.TryGetValue(sp, out var st)) sphereCache[sp] = st = LoadTex(sp);
                m.SetShaderParameter("sphere_tex", st);
                m.SetShaderParameter("sphere_strength", 1.0f);   // style.toon.sphere
            }
            if (BodyUv.Contains(name)) m.SetMeta("bodyuv", true);
            m.SetShaderParameter("normal_tex", normalTex);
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
            _toon.Add(m);
            if (Glints.Contains(name)) _glintMats.Add(m);
            GD.Print($"[look] surf {i} {name} alpha={alpha} prio={m.RenderPriority} tex={(src?.AlbedoTexture != null)} col={src?.AlbedoColor}");
        }

        foreach (var (n, v) in Morphs)
        {
            int idx = _mesh.FindBlendShapeByName(n);
            GD.Print($"[look] morph {n} idx={idx} -> {v}");
            if (idx >= 0) _mesh.SetBlendShapeValue(idx, v);
        }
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

    // ---- the Chair: pearl-shell cushion on a flared dark-teal base, from a lathe ----
    void BuildChair()
    {
        _chair = new Node3D();
        AddChild(_chair);
        var white = WhiteTex();

        // cushion profile: superellipse ring section, top at SeatTop, outer radius 0.20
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
        AddLathe(cushion, 10, 0.035f, new Color(0.94f, 0.93f, 0.91f), ShCloth, white);

        // base: wide foot, slim waist, small flare under the cushion
        var basep = new List<Vector2> { new(0f, 0f) };
        for (int j = 0; j <= 20; j++)
        {
            float y = 0.375f * j / 20f;
            float t = y / 0.375f;
            float r = 0.065f + 0.105f * Mathf.Pow(1f - t, 2.2f) + 0.05f * Mathf.Pow(t, 6f);
            basep.Add(new Vector2(r, y));
        }
        basep.Add(new Vector2(0f, 0.375f));
        AddLathe(basep, 10, 0.0f, new Color(0.10f, 0.33f, 0.36f), ShCloth, white);
    }

    void AddLathe(List<Vector2> prof, int lobes, float scallop, Color col, Vector3 shadowTint, Texture2D white)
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
                n = n.Normalized();
                verts.Add(p); norms.Add(n); uvs.Add(new Vector2((float)i / N, (float)j / M));
            }
        for (int j = 0; j < M - 1; j++)
            for (int i = 0; i < N; i++)
            {
                int a = j * N + i, b2 = j * N + (i + 1) % N, c = (j + 1) * N + i, d = (j + 1) * N + (i + 1) % N;
                idx.AddRange(new[] { a, b2, c, b2, d, c });   // clockwise = front in Godot
            }
        var arr = new Godot.Collections.Array();
        arr.Resize((int)Mesh.ArrayType.Max);
        arr[(int)Mesh.ArrayType.Vertex] = verts.ToArray();
        arr[(int)Mesh.ArrayType.Normal] = norms.ToArray();
        arr[(int)Mesh.ArrayType.TexUV] = uvs.ToArray();
        arr[(int)Mesh.ArrayType.Index] = idx.ToArray();
        var am = new ArrayMesh();
        am.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arr);
        var m = new ShaderMaterial { Shader = ToonShader(false, true) };
        m.SetShaderParameter("albedo_tex", white);
        m.SetShaderParameter("albedo_color", col);
        m.SetShaderParameter("shadow_tint", shadowTint);
        m.SetShaderParameter("gain", GCloth);
        m.SetShaderParameter("teal_on", 0f);
        var o = new ShaderMaterial { Shader = GD.Load<Shader>("res://outline.gdshader") };
        o.SetShaderParameter("albedo_tex", white);
        o.SetShaderParameter("albedo_color", col);
        m.NextPass = o;
        _toon.Add(m);
        var mi = new MeshInstance3D { Mesh = am, MaterialOverride = m };
        _chair.AddChild(mi);
    }

    void BuildPill()
    {
        var layer = new CanvasLayer();
        AddChild(layer);
        float scale = DisplayServer.ScreenGetScale();
        _pillBox = new PanelContainer();
        var sb = new StyleBoxFlat { BgColor = new Color(0.05f, 0.05f, 0.08f, 0.85f), BorderColor = new Color(1f, 0.85f, 0.1f), };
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

    // ---- state ----
    void ApplyAll()
    {
        // lights / shadows per variant
        bool shadows = _variant >= 1;
        _key.ShadowEnabled = shadows;
        _fill.Visible = _back.Visible = _variant == 2;
        _key.LightEnergy = _variant == 2 ? 0.85f : 1f;
        _catcher.Visible = shadows;
        foreach (var m in _toon)
        {
            m.SetShaderParameter("cast_shadows", shadows ? 1f : 0f);
            m.SetShaderParameter("ramp_width", _variant == 2 ? 0.15f : 0.02f);
            bool nm = _variant == 2 && _normalMap && m.HasMeta("bodyuv");
            m.SetShaderParameter("normal_strength", nm ? 1f : 0f);
        }
        foreach (var m in _glintMats) m.SetShaderParameter("alpha_mult", _glints ? 1f : 0f);
        foreach (var bm in new[] { _blobChair, _blobFeet })
            ((ShaderMaterial)bm.MaterialOverride).SetShaderParameter("opacity", ContactOpacity * (shadows ? 0.5f : 1f));
        _env.Environment.GlowEnabled = _bloom;

        // pose
        _chair.Visible = _seated;
        Pose(_seated);
        _blobChair.Visible = _seated;
        _blobChair.Position = new Vector3(0, 0.001f, 0);
        _blobFeet.Position = _seated ? FeetFloor() + new Vector3(0, 0.0012f, 0) : new Vector3(0, 0.0012f, 0.01f);

        PlaceCamera();
        UpdatePill();
        UpdatePassthrough();
        PrintState();
    }

    void Rot(string bone, Vector3 axis, float deg)
    {
        int i = _skel.FindBone(bone);
        if (i < 0) { GD.PrintErr($"[look] no bone {bone}"); return; }
        _skel.SetBonePoseRotation(i, _rest[i] * new Quaternion(axis.Normalized(), Mathf.DegToRad(deg)));
    }

    Vector3 BonePos(string bone)
    {
        int i = _skel.FindBone(bone);
        return _skel.GlobalTransform * _skel.GetBoneGlobalPose(i).Origin;
    }

    void Pose(bool seated)
    {
        foreach (var (i, q) in _rest) _skel.SetBonePoseRotation(i, q);
        _model.Position = Vector3.Zero;
        Rot("左腕", Vector3.Right, ArmDown);   // arms down beside her (local X lowers this rig's arms)
        Rot("右腕", Vector3.Right, -ArmDown);
        if (!seated)
        {
            Rot("左ひじ", Vector3.Back, 12f);
            Rot("右ひじ", Vector3.Back, 12f);
            _skel.ForceUpdateAllBoneTransforms();
            return;
        }
        foreach (var s in new[] { "左", "右" })
        {
            Rot(s + "足D", Vector3.Right, -Thigh);   // thigh forward
            Rot(s + "ひざD", Vector3.Right, Knee);   // knee back
        }
        Rot("左ひじ", Vector3.Back, Elbow);    // forearms forward
        Rot("右ひじ", Vector3.Back, Elbow);
        _skel.ForceUpdateAllBoneTransforms();
        // hips on the cushion: hip joint ~ thigh half-thickness above the seat top, over the cushion centre
        Vector3 hip = (BonePos("左足D") + BonePos("右足D")) / 2f;
        _model.Position = new Vector3(0, SeatTop + HipClear - hip.Y, -hip.Z - HipBack);
        GD.Print($"[look] seated: hip {BonePos("左足D")} knee {BonePos("左ひざD")} ankle {BonePos("左足首D")} wrist {BonePos("左手首")}");
    }
    const float HipClear = 0.075f, HipBack = 0.02f;
    static float Thigh = 90f, Knee = 90f, ArmDown = 42f, Elbow = 35f;

    Vector3 FeetFloor()
    {
        Vector3 a = (BonePos("左足首D") + BonePos("右足首D")) / 2f;
        return new Vector3(a.X, 0, a.Z + 0.03f);
    }

    Vector3 Focus() => _zoom ? BonePos("頭") + new Vector3(0, -0.12f, 0) : Vector3.Zero;

    void PlaceCamera()
    {
        // front three-quarter from her left, slightly above
        float yaw = Mathf.DegToRad(25), pitch = Mathf.DegToRad(10);
        Vector3 d = new(Mathf.Sin(yaw) * Mathf.Cos(pitch), Mathf.Sin(pitch), Mathf.Cos(yaw) * Mathf.Cos(pitch));
        _cam.Size = _orthoM / (_zoom ? 3f : 1f);
        Vector3 target = _zoom ? Focus() : new Vector3(0, HeightM / 2f, 0);
        _cam.LookAtFromPosition(target + d * 5f, target, Vector3.Up);
        var bs = _cam.GlobalTransform.Basis;
        Vector3 up = bs.Y, right = bs.X;
        float mPerPx = _cam.Size / _vp.Y;
        if (!_zoom)
        {
            // Floor (feet) 10 pt above the window bottom
            float want = -(_vp.Y / 2f - 10f * DisplayServer.ScreenGetScale()) * mPerPx;
            float have = (Vector3.Zero - _cam.GlobalPosition).Dot(up);
            _cam.GlobalPosition += up * (have - want);
        }
        // put her at 30% of the window width, so the pill (bottom-centre) stays clear of her
        float wantX = (0.30f - 0.5f) * _vp.X * mPerPx;
        float haveX = (target - _cam.GlobalPosition).Dot(right);
        _cam.GlobalPosition += right * (haveX - wantX);
    }

    Rect2 SceneRect()
    {
        float top = _seated ? 1.3f : 1.65f;
        var pts = new List<Vector3>();
        foreach (float x in new[] { -0.6f, 0.6f }) foreach (float y in new[] { 0f, top }) foreach (float z in new[] { -0.6f, 0.6f })
            pts.Add(new Vector3(x, y, z));
        if (_variant >= 1) { pts.Add(new Vector3(1.4f, 0, -1.8f)); pts.Add(new Vector3(-0.3f, 0, -1.8f)); } // floor shadow
        Rect2 r = new(_cam.UnprojectPosition(pts[0]), Vector2.Zero);
        foreach (var p in pts) r = r.Expand(_cam.UnprojectPosition(p));
        return r.Intersection(new Rect2(Vector2.Zero, _vp));
    }

    void UpdatePassthrough()
    {
        if (_shotsDir != null) return;
        Rect2 r = SceneRect().Grow(4);
        r = r.Intersection(new Rect2(Vector2.Zero, _vp));
        DisplayServer.WindowSetMousePassthrough(new[] { r.Position, new Vector2(r.End.X, r.Position.Y), r.End, new Vector2(r.Position.X, r.End.Y) });
    }

    string State() =>
        $"variant={VariantNames[_variant]} pose={(_seated ? "seated" : "standing")} bloom={(_bloom ? "on" : "off")} " +
        $"glints={(_glints ? "on" : "off")} zoom={(_zoom ? "3x" : "1x")} fps={Engine.GetFramesPerSecond():F0}";

    void PrintState() => GD.Print("[look] " + State());

    void UpdatePill()
    {
        _pillLabel.Text = $"PROTOTYPE · {VariantNames[_variant]} · {(_seated ? "seated" : "standing")} · bloom {(_bloom ? "on" : "off")} · glints {(_glints ? "on" : "off")} · {(_zoom ? "3x" : "1x")}   [←/→ S Z B G H]";
        _pillBox.Visible = _pill && _shotsDir == null;
        _pillBox.ResetSize();
        var sz = _pillBox.GetCombinedMinimumSize();
        _pillBox.Position = new Vector2((_vp.X - sz.X) / 2f + _vp.X * 0.08f, _vp.Y - sz.Y - 4f * DisplayServer.ScreenGetScale());
    }

    void SetVariant(int v)
    {
        _variant = (v + 3) % 3;
        _bloom = _variant == 2;   // C has bloom on by default
    }

    public override void _UnhandledInput(InputEvent e)
    {
        if (e is not InputEventKey k || !k.Pressed || k.Echo || _shotsDir != null) return;
        switch (k.Keycode)
        {
            case Key.Right: SetVariant(_variant + 1); break;
            case Key.Left: SetVariant(_variant - 1); break;
            case Key.Key1: SetVariant(0); break;
            case Key.Key2: SetVariant(1); break;
            case Key.Key3: SetVariant(2); break;
            case Key.S: _seated = !_seated; break;
            case Key.Z: _zoom = !_zoom; break;
            case Key.B: _bloom = !_bloom; break;
            case Key.G: _glints = !_glints; break;
            case Key.H: _pill = !_pill; break;
            case Key.Q: case Key.Escape: GetTree().Quit(); return;
            default: return;
        }
        ApplyAll();
    }

    double _fpsT;
    public override void _Process(double delta)
    {
        if (_shotsDir != null) { ShotsTick(); return; }
        _fpsT += delta;
        if (_fpsT > 5) { _fpsT = 0; PrintState(); }
    }

    // ---- shots mode ----
    readonly List<(string name, Action setup, bool side)> _shots = new();
    int _shotIdx = -1, _wait;
    bool _firstShot = true;

    void StartShots()
    {
        System.IO.Directory.CreateDirectory(_shotsDir);
        string[] vn = { "A", "B", "C" };
        for (int v = 0; v < 3; v++)
            foreach (bool seated in new[] { true, false })
                foreach (bool zoom in new[] { false, true })
                    foreach (bool bloom in new[] { false, true })
                    {
                        int vv = v; bool s = seated, z = zoom, b = bloom;
                        _shots.Add(($"{vn[v]}_{(s ? "seated" : "standing")}_{(z ? "zoom" : "normal")}_bloom{(b ? "on" : "off")}",
                            () => { _variant = vv; _seated = s; _zoom = z; _bloom = b; _glints = true; }, false));
                    }
        // debug: glints off, and side views to check she sits on the cushion
        _shots.Add(("A_seated_zoom_bloomoff_glintsoff", () => { _variant = 0; _seated = true; _zoom = true; _bloom = false; _glints = false; }, false));
        _shots.Add(("C_standing_normal_bloomoff_nonormalmap", () => { _variant = 2; _seated = false; _zoom = false; _bloom = false; _glints = true; _normalMap = false; }, false));
        _shots.Add(("C_standing_normal_bloomoff_withnormalmap", () => { _variant = 2; _seated = false; _zoom = false; _bloom = false; _glints = true; _normalMap = true; }, false));
        _shots.Add(("B_seated_side", () => { _variant = 1; _seated = true; _zoom = false; _bloom = false; _glints = true; }, true));
        _shots.Add(("A_seated_front", () => { _variant = 0; _seated = true; _zoom = false; _bloom = false; _glints = true; }, true));
    }

    void ShotsTick()
    {
        if (_wait > 0) { _wait--; if (_wait == 0) Capture(); return; }
        _shotIdx++;
        while (_only != null && _shotIdx < _shots.Count && !_shots[_shotIdx].name.Contains(_only)) _shotIdx++;
        if (_shotIdx >= _shots.Count) { GD.Print("[look] shots done"); GetTree().Quit(); return; }
        var (name, setup, side) = _shots[_shotIdx];
        setup();
        ApplyAll();
        if (side)
        {
            Vector3 dir = name.EndsWith("side") ? new Vector3(1, 0.05f, 0) : new Vector3(0, 0.1f, 1);
            Vector3 t = new(0, 0.62f, 0);
            _cam.Size = 1.3f;
            _cam.LookAtFromPosition(t + dir.Normalized() * 5f, t, Vector3.Up);
        }
        _wait = _shotIdx == 0 || _firstShot ? 90 : 14;   // first capture: let shaders compile
        _firstShot = false;
    }

    void Capture()
    {
        var (name, _, side) = _shots[_shotIdx];
        var img = GetViewport().GetTexture().GetImage();
        Rect2I crop;
        if (side) { int w = (int)(_vp.Y * 1.2f); crop = new Rect2I((int)(_cam.UnprojectPosition(new Vector3(0, 0.62f, 0)).X - w / 2), 0, w, (int)_vp.Y); }
        else if (_zoom) { Vector2 c = _cam.UnprojectPosition(Focus()); int w = (int)(_vp.Y * 1.6f); crop = new Rect2I((int)c.X - w / 2, 0, w, (int)_vp.Y); }
        else
        {
            Rect2 r = SceneRect().Grow(30);
            crop = new Rect2I((int)r.Position.X, 0, (int)r.Size.X, (int)_vp.Y);
        }
        crop = crop.Intersection(new Rect2I(0, 0, img.GetWidth(), img.GetHeight()));
        img = img.GetRegion(crop);
        string p = System.IO.Path.Combine(_shotsDir, name + ".raw.png");
        img.SavePng(p);
        GD.Print($"[look] SHOT {p} {crop} state: {State()}");
    }
}
