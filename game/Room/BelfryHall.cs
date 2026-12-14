using Godot;

namespace Dialoid.Game.Room;

/// <summary>Three galleries above a shaft. The camera looks from +X,+Z, so only the far
/// walls rise above parapet height. All dimensions use the room's metre grid.</summary>
public partial class BelfryHall : Node3D
{
    private readonly StaticBody3D[] _gates = new StaticBody3D[2];
    private readonly OmniLight3D[] _beacons = new OmniLight3D[3];
    private readonly StandardMaterial3D[] _seals = new StandardMaterial3D[3];
    private readonly StaticBody3D _shell = new() { Name = "Galleries" };
    private readonly BoxMesh _block = new();
    private readonly CylinderMesh _drum = new() { Height = 1, RadialSegments = 16, Rings = 0 };
    private readonly CylinderMesh _bell = new() { Height = 1, TopRadius = 0.31f, BottomRadius = 0.5f, RadialSegments = 32, Rings = 0 };
    private readonly Dictionary<(Mesh, Material), List<Transform3D>> _pieces = new();
    private readonly StandardMaterial3D _iron = Metal("313339", 0.7f);
    private readonly StandardMaterial3D _bronze = Metal("948069", 0.6f);
    private readonly StandardMaterial3D _patina = Metal("354d4f", 0.4f);
    private readonly StandardMaterial3D _wax = new() { AlbedoColor = new("d1b690") };
    private readonly StandardMaterial3D _wick = Lit("ffa85b", 2.8f);
    private StandardMaterial3D _floor = null!, _wall = null!, _stone = null!, _wood = null!;
    private readonly ShaderMaterial _foundation = new();
    private readonly AudioStreamPlayer _chime = new() { Name = "Chime", VolumeDb = -15 };

    public void Build(AssetLibrary assets, GraphicsQuality quality)
    {
        _floor = assets.Surface("floor");
        _wall = assets.Surface("wall");
        _stone = assets.Surface("stone");
        _wood = assets.Surface("wood");
        _wood.AlbedoColor = new("9b745c");
        foreach (var metal in new[] { _bronze, _patina, _iron })
        {
            metal.Uv1Triplanar = metal.Uv1WorldTriplanar = true;
            metal.Uv1Scale = Vector3.One * 1.4f;
            metal.NormalEnabled = true;
            metal.NormalTexture = _stone.NormalTexture;
            metal.NormalScale = .41f;
            metal.RoughnessTexture = _stone.RoughnessTexture;
            metal.RoughnessTextureChannel = BaseMaterial3D.TextureChannel.Green;
            metal.Roughness = .87f;
        }
        _foundation.Shader = new Shader { Code = """
            shader_type spatial;
            uniform sampler2D masonry : source_color, repeat_enable, filter_linear_mipmap;
            varying vec3 world;
            void vertex() { world = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz; }
            void fragment() {
                vec3 n = abs((INV_VIEW_MATRIX * vec4(NORMAL, 0.0)).xyz);
                vec2 plane = n.y > 0.7 ? world.xz : vec2(n.x > n.z ? world.z : world.x, -world.y);
                float fade = smoothstep(-3.9, 0.65, world.y);
                ALBEDO = texture(masonry, plane * 0.4).rgb * vec3(0.55,0.61,0.66) * fade;
                EMISSION = vec3(0.001,0.002,0.003) * (1.0 - fade);
                ROUGHNESS = 0.92;
            }
            """ };
        _foundation.SetShaderParameter("masonry", _wall.AlbedoTexture);
        AddChild(_chime);
        _chime.Stream = BellTone();
        AddChild(_shell);
        for (int i = 0; i < 3; i++)
        {
            float x = 64 - 18 * i;
            _seals[i] = Lit("b34d39", 0.6f);
            Gallery(x, i, quality);
            if (i < 2) Bridge(x - 8, i);
            else Sanctuary();
            Flush(this);
        }
    }

    /// <summary>The gameplay layer decides when the lock releases. The final seal marks the exit.</summary>
    public void OpenGate(int index)
    {
        if (_beacons[index].Visible) return;
        _beacons[index].Visible = true;
        _chime.PitchScale = index switch { 0 => 1.5f, 1 => 1.25f, _ => 1f };
        _chime.Play();
        _seals[index].Emission = new Color("73b8b2");
        _seals[index].EmissionEnergyMultiplier = index == 2 ? .95f : .52f;
        if (index == 2) return;
        var gate = _gates[index];
        gate.CollisionLayer = 0;
        gate.CollisionMask = 0;
        gate.CreateTween().SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out)
            .TweenProperty(gate, "position:y", -2.6f, 0.6);
    }

    private void Gallery(float x, int index, GraphicsQuality quality)
    {
        Piece(_foundation, new(x, -3.1f, 0), new(14, 6, 14));
        // The supports continue down into the shaft. Leave the bridge mouths open.
        for (int p = -6; p <= 6; p += 3)
        {
            Pier(new(x + p, 0, 7.55f));
            if (p != 0 || index == 0) Pier(new(x + 7.55f, 0, p));
        }
        Solid(new(x, -0.5f, 0), new(14, 1, 14));
        Paving(x, index);
        foreach (int side in new[] { -1, 1 })
        {
            bool end = side > 0 ? index == 0 : index == 2;
            foreach (int sign in new[] { -1, 1 })
                Parapet(new(x + side * 7.24f, 0, sign * 4.5f), new(0.48f, 0.55f, 5));
            if (end) Parapet(new(x + side * 7.24f, 0, 0), new(0.48f, 0.55f, 4));
        }
        Parapet(new(x, 0, 7.24f), new(14, 0.55f, 0.48f));
        Piece(_wall, new(x, 2, -7.7f), new(15, 14, 0.8f));
        Solid(new(x, 1.5f, -7.3f), new(15, 3, 0.9f));
        Piece(_stone, new(x, 0.34f, -7), new(14, 0.68f, 0.68f));
        Piece(_stone, new(x, 4.8f, -7), new(14, 0.32f, 0.72f));
        for (int p = -6; p <= 6; p += 4)
        {
            Buttress(x + p);
            if (Math.Abs(p) == 2 && index != 1) Banner(x + p);
        }
        for (int p = -4; p <= 4; p += 4)
            Lancet(x + p, index == 1 || p == 0);

        Architecture(x, index, quality);
        Moonlight(x, index, quality);
        Candles(new(x + 4.2f, 0, -6.25f));
        Candles(new(x - 3.8f, 0, 6.42f));
        if (quality == GraphicsQuality.High)
        {
            Candles(new(x - 5.85f, 0, -5.8f));
            Scatter(x);
        }
        var key = new SpotLight3D
        {
            LightColor = index == 1 ? new Color("a1c8cc") : new Color("9bcae8"),
            LightEnergy = 9.1f, SpotAngle = 32, SpotRange = 20, SpotAttenuation = 0.7f,
            ShadowEnabled = quality == GraphicsQuality.High, ShadowOpacity = .92f, ShadowBlur = 1.15f, LightSize = .43f,
            SpotAngleAttenuation = 1.15f, Position = new(x + 2.2f, 6, -6.4f),
        };
        AddChild(key);
        key.LookAt(new(x, 0, .8f));
        Lamp(new(x, 2.9f, -5.6f), "9bbcc6", 1.4f, 7);
        Lamp(new(x+3.1f, 2.4f, 3.2f), "ffd7af", 1.13f, 6);
    }

    private void Parapet(Vector3 p, Vector3 size)
    {
        Solid(p + Vector3.Up * 1.5f, size with { Y = 3 });
        Piece(_foundation, p - Vector3.Up * 2.8f, size with { Y = 6.5f });
        Piece(_stone, p + Vector3.Up * 0.49f, size with { Y = 0.14f });
    }

    private void Pier(Vector3 top)
    {
        Piece(_foundation, top + Vector3.Down * 3.2f, new(.76f, 6, .76f), mesh: _drum);
        Piece(_foundation, top + Vector3.Down * .42f, new(.89f, .52f, .89f));
        Piece(_stone, top + Vector3.Down * .12f, new(1, .14f, 1));
        Piece(_bronze, top + Vector3.Down * .23f, new(.95f, .05f, .95f));
    }

    // Original mono bell. The higher, inharmonic partials fade before the low strike.
    private static AudioStreamWav BellTone()
    {
        const int rate = 22050;
        var pcm = new byte[rate * 3 * 2];
        for (int i = 0; i < pcm.Length / 2; i++)
        {
            double t = (double)i / rate;
            double phase = t * Math.Tau * 147;
            double tone = .45 * Math.Sin(phase) * Math.Exp(-1.5 * t)
                + .3 * Math.Sin(phase * 2.01) * Math.Exp(-2 * t)
                + .17 * Math.Sin(phase * 2.406) * Math.Exp(-2.6 * t)
                + .08 * Math.Sin(phase * 5.37) * Math.Exp(-6 * t);
            short sample = (short)(tone * short.MaxValue * Math.Min(1, t * 160) * Math.Min(1, (3 - t) * 8));
            System.Buffers.Binary.BinaryPrimitives.WriteInt16LittleEndian(pcm.AsSpan(2 * i), sample);
        }
        return new AudioStreamWav { MixRate = rate, Format = AudioStreamWav.FormatEnum.Format16Bits, Data = pcm };
    }

    private void Buttress(float x)
    {
        Solid(new(x, 1.5f, -6.64f), new(1.16f, 3, 1.16f));
        Piece(_stone, new(x, 0.22f, -6.64f), new(1.22f, 0.44f, 1.22f));
        Piece(_stone, new(x, 0.6f, -6.64f), new(1, 0.32f, 1));
        Piece(_stone, new(x, 4, -6.72f), new(0.87f, 8, 0.87f), mesh: _drum);
        for (int i = -1; i <= 1; i++)
            Piece(_stone, new(x + i * 0.33f, 4, -6.36f), new(0.25f, 7, 0.25f), mesh: _drum);
        foreach (float y in new[] { 0.82f, 2.6f, 4.5f, 4.72f })
            Piece(_stone, new(x, y, -6.64f), new(1.13f, 0.16f, 1.13f));
    }

    // Real pleats and a split hem cast broken shadows against the piers.
    private readonly ShaderMaterial _brocade = new() { Shader = new Shader { Code = """
        shader_type spatial;
        render_mode cull_disabled;
        uniform sampler2D thread : source_color, repeat_enable, filter_linear_mipmap;
        void vertex() {
            VERTEX.z += .06*UV.y*UV.y*sin(TIME*1.35+UV.x*5.+UV.y*2.);
        }
        void fragment() {
            vec2 p = (UV-vec2(.5,.53))*vec2(1.,2.8);
            float fibre = texture(thread,UV*vec2(1.,3.)).r;
            float radius = length(p);
            float star = abs(p.x)+abs(p.y)*.65;
            float mark = min(abs(radius-.28),abs(star-.18));
            mark = min(mark,abs(abs(p.x)-.411));
            mark = min(mark,abs(abs(p.x)-.453));
            float embroidery = (1.-smoothstep(.006,.019,mark)) * smoothstep(.024,.23,fibre);
            if (radius < .22) embroidery += .62*pow(abs(cos(atan(p.y,p.x)*6.)),14.);
            ALBEDO = mix(vec3(.21,.012,.017),vec3(.61,.33,.09),embroidery)*(.38+fibre);
            ROUGHNESS = .91-.53*embroidery;
            METALLIC = embroidery*.51;
        }
        """ } };
    private void Banner(float x)
    {
        Piece(_bronze, new(x, 4.2f, -5.88f), new(1.63f, .061f, .061f));
        _brocade.SetShaderParameter("thread", _stone.AlbedoTexture);
        const int strips = 58;
        using var cloth = new SurfaceTool();
        cloth.Begin(Mesh.PrimitiveType.Triangles);
        var random = new Random((int)x);
        float[] fray = new float[strips+1];
        for (int i = 0; i <= strips; i++)
            fray[i] = random.NextSingle()*.18f + (i%13 == 3 ? .39f : 0f);
        void Point(int i, int j)
        {
            float u = (float)i / strips, v = j / 12f;
            float depth = .077f * Mathf.Cos(u*31.4f+v*.78f) + .09f*v*v;
            float length = 3.19f - .69f*Mathf.Abs(2*u-1);
            cloth.SetUV(new(u,v));
            cloth.AddVertex(new((u-.5f)*1.32f, -v*length + fray[i]*Mathf.Pow(v,10),depth));
        }
        for (int i = 0; i < strips; i++)
            for (int j = 0; j < 12; j++)
            {
                Point(i,j); Point(i+1,j); Point(i+1,j+1);
                Point(i,j); Point(i+1,j+1); Point(i,j+1);
            }
        cloth.GenerateNormals();
        Piece(_brocade, new(x,4.2f,-5.85f),Vector3.One,mesh:cloth.Commit());
    }

    private void Lancet(float x, bool glazed)
    {
        // Three narrow lights, a taller central cusp and individually leaded glass lozenges.
        for (int i = -1; i <= 1; i++)
        {
            float u = x + i * 0.56f;
            int rows = i == 0 ? 6 : 5;
            float h = 0.48f * rows;
            Piece(_iron, new(u, 0.8f + h / 2, -7.19f), new(0.56f, h, 0.18f));
            if (!glazed) continue;
            Piece(_leadedGlass, new(u, 0.8f + h / 2, -7.08f), new(0.47f, h, 0.03f));
        }
        Piece(_stone, new(x, 0.72f, -6.94f), new(2.6f, 0.18f, 0.78f));
        foreach (int side in new[] { -1, 1 })
        {
            Piece(_stone, new(x + side, 1.89f, -7), new(0.28f, 2.2f, 0.55f));
            for (int j = 0; j < 8; j++)
            {
                float angle = (j + 0.5f) * Mathf.Pi / 24;
                Piece(_stone, new(x + side * (2 * Mathf.Cos(angle) - 1), 2.99f + 2 * Mathf.Sin(angle), -7),
                    new(0.3f, 0.27f, 0.56f), tilt: side * angle);
            }
        }
    }

    private void Bridge(float x, int index)
    {
        // Passage runs from x+1 to x-3, with a threshold just inside its eastern end.
        Solid(new(x - 1, -0.5f, 0), new(4, 1, 4));
        Piece(_wall, new(x - 1, -0.53f, 0), new(4, 0.84f, 4));
        for (int j = 0; j < 10; j++)
            Piece(_wood, new(x + 0.8f - j * 0.4f, -0.08f, 0), new(0.38f, 0.16f, 4));
        foreach (int side in new[] { -1, 1 })
        {
            Parapet(new(x - 1, 0, side * 2.24f), new(4, 0.5f, 0.48f));
            Inlay(_iron, new(x - 1, 0, side * 1.7f), 4, 0.15f);
            Piece(_stone, new(x, 0.9f, side * 2.32f), new(0.72f, 1.8f, 0.72f));
            Piece(_bronze, new(x, 1.78f, side * 2.32f), new(0.82f, 0.12f, 0.82f));
        }
        _beacons[index] = Lamp(new(x - 1.3f, 2, 0), "95d2d3", 1.55f, 5.6f);
        _beacons[index].Hide();
        Flush(this);
        var gate = _gates[index] = new StaticBody3D { Name = $"Portcullis{index}", Position = new(x, 0, 0) };
        AddChild(gate);
        gate.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new(0.3f, 3, 4.2f) }, Position = new(0, 1.5f, 0) });
        for (int j = -5; j <= 5; j++)
        {
            Piece(_iron, new(0, 1, j * 0.36f), new(0.14f, 2, 0.14f));
            Piece(_bronze, new(0, 2.05f, j * 0.36f), new(0.18f, 0.18f, 0.18f), tilt: Mathf.Pi / 4);
        }
        foreach (float h in new[] { 0.26f, 1.45f, 1.68f })
            Piece(_iron, new(0, h, 0), new(0.2f, 0.12f, 4.08f));
        Piece(_bronze, new(0.15f, 1, 0), new(0.08f, 0.66f, 0.66f));
        Piece(_seals[index], new(0.2f, 1, 0), new(0.04f, 0.42f, 0.08f));
        Flush(gate);
    }

    private void Sanctuary()
    {
        // Suspended bell behind the walkable exit seal.
        Piece(_wall, new(20.3f, 2, 0), new(0.64f, 12, 14));
        foreach (int side in new[] { -1, 1 })
        {
            Piece(_stone, new(20.9f, 3, side * 2.35f), new(1, 6, 1));
            Piece(_wood, new(20.9f, 4.7f, side * 0.64f), new(0.2f, 2.7f, 0.2f));
            Candles(new(22, 0, side * 1.7f));
        }
        Piece(_wood, new(20.9f, 5.55f, 0), new(0.8f, 0.55f, 5));
        // Cast lip, waist and engraved ribs, turned around the suspension axis.
        var profile = new (float Y, float Radius)[]
        {
            (1.64f,1.22f), (1.72f,1.26f), (1.8f,1.12f), (1.98f,1.01f),
            (2.24f,.88f), (2.57f,.80f), (3.32f,.74f), (3.55f,.65f), (3.63f,.44f),
        };
        for (int i = 1; i < profile.Length; i++)
        {
            var (y, r) = profile[i-1];
            var (top, outer) = profile[i];
            var casting = new CylinderMesh { Height = top-y, TopRadius = outer, BottomRadius = r,
                CapTop = i == profile.Length-1, CapBottom = false, RadialSegments = 48, Rings = 0 };
            Piece(i < 3 ? _bronze : _patina, new(20.9f,(y+top)*.5f,0), Vector3.One, mesh: casting);
            if (i is 3 or 4 or 6 or 7)
                Piece(_bronze, new(20.9f,top,0), new(outer*2+.06f,.055f,outer*2+.06f), mesh: _drum);
        }
        for (int i = 0; i < 36; i++)
        {
            float a = Mathf.Tau * i / 36;
            Piece(_bronze, new Vector3(20.9f,2.1f,0) + Vector3.Right.Rotated(Vector3.Up,a)*.94f,
                new(.06f,.12f,.09f),a,-.45f,_drum);
        }
        Piece(_bronze, new(20.9f, 3.6f, 0), new(1.56f, 0.22f, 1.56f), mesh: _drum);
        Piece(_iron, new(20.9f, 1.39f, 0), new(0.31f, 0.69f, 0.31f), mesh: _drum);
        var seal = new Vector3(23, 0, 0);
        Ring(seal, 1.34f, 0.1f, _bronze);
        Ring(seal, 1.23f, 0.029f, _seals[2]);
        Ring(seal, 0.8f, 0.038f, _seals[2]);
        for (int n = 0; n < 24; n++)
        {
            float a = n * Mathf.Tau / 24;
            Inlay(_seals[2], seal + Vector3.Right.Rotated(Vector3.Up, a) * .98f,
                n % 3 == 0 ? .31f : .12f, .025f, a);
        }
        _beacons[2] = Lamp(new(23, 2.4f, 0), "a9e3dd", 2.25f, 6);
        _beacons[2].Hide();
    }

    // Keep the inlays below the hero's ground halo.
    private void Inlay(Material material, Vector3 p, float width, float depth, float yaw = 0, int layer = 1)
    {
        const float relief = HeroView.GroundHaloElevation / 4;
        Piece(material, p + Vector3.Up * (relief * layer - 0.01f), new(width, 0.02f, depth), yaw);
    }

    private void Ring(Vector3 centre, float radius, float width, Material material)
    {
        const int count = 64;
        float length = 2 * (radius + width / 2) * Mathf.Tan(Mathf.Pi / count);
        for (int n = 0; n < count; n++)
        {
            float a = Mathf.Tau * n / count;
            Inlay(material, centre + Vector3.Right.Rotated(Vector3.Up, a) * radius, width, length, a);
        }
    }

    private void Candles(Vector3 pos)
    {
        Solid(pos + Vector3.Up * 0.5f, new(0.84f, 1, 0.7f));
        Piece(_stone, pos + Vector3.Up * 0.16f, new(0.84f, 0.32f, 0.7f));
        Piece(_bronze, pos + Vector3.Up * .31f, new(.87f,.035f,.73f));
        var rng = new Random((int)(pos.X*100) + (int)(pos.Z*10));
        for (int i = 0; i < 12; i++)
        {
            float angle = Mathf.Tau * i / 12;
            float h = .07f + Mathf.Pow(rng.NextSingle(), 1.8f)*.38f;
            var c = pos + new Vector3(Mathf.Sin(angle)*.36f,.325f, Mathf.Cos(angle)*.27f);
            Piece(_wax, c + Vector3.Up*h*.5f, new(.067f,h,.067f), mesh: _drum);
            if (i%3 != 0) Piece(_wick, c + Vector3.Up*(h+.034f), new(.032f,.082f,.032f), mesh: _spire);
        }
        for (int i = -1; i <= 1; i++)
        {
            float h = i == 0 ? 0.43f : 0.27f + 0.07f * i;
            var p = pos + new Vector3(i * 0.22f, 0.32f, i == 0 ? -0.1f : 0.1f);
            Piece(_wax, p + Vector3.Up * (h / 2), new(0.12f, h, 0.12f), mesh: _drum);
            Piece(_wick, p + Vector3.Up * (h + 0.055f), new(0.05f, 0.11f, 0.05f), mesh: _bell);
        }
        Piece(_halo, pos + Vector3.Up * .76f, new(2.35f, 2.35f, 1), mesh: _billboard);
        Lamp(pos + Vector3.Up, "ff9746", 2.4f, 4.7f);
    }

    private void Scatter(float x)
    {
        var random = new Random((int)x);
        for (int i = 0; i < 260; i++)
        {
            float scale = 0.028f + Mathf.Pow(random.NextSingle(), 3) * .32f;
            var p = new Vector3(x + random.NextSingle() * 13 - 6.5f, 0, (i % 2 == 0 ? 1 : -1) * (5.5f + random.NextSingle() * 1.4f - (i%7 == 0 ? 1.48f : 0f)));
            Piece(_stone, p, new(scale, scale * 0.41f, scale * 0.73f), random.NextSingle() * Mathf.Pi, random.NextSingle());
        }
    }

    private OmniLight3D Lamp(Vector3 p, string hex, float energy, float range)
    {
        var lamp = new OmniLight3D { Position = p, LightColor = new Color(hex), LightEnergy = energy, OmniRange = range };
        AddChild(lamp);
        return lamp;
    }

    private static StandardMaterial3D Lit(string hex, float energy) => new()
    {
        AlbedoColor = new Color("1e262b"), EmissionEnabled = true, Emission = new Color(hex),
        EmissionEnergyMultiplier = energy, Roughness = 0.42f,
    };

    private static StandardMaterial3D Metal(string hex, float metallic) =>
        new() { AlbedoColor = new Color(hex), Metallic = metallic, Roughness = 0.51f };

    private void Solid(Vector3 centre, Vector3 size) =>
        _shell.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = size }, Position = centre });

    // Batch the masonry, tracery and floor inserts by material and gallery, so dozens of small
    // elements share one draw call and the renderer can cull whole rooms beyond the camera.
    private void Piece(Material material, Vector3 p, Vector3 size, float yaw = 0, float tilt = 0, Mesh? mesh = null)
    {
        var key = (mesh ?? _block, material);
        if (!_pieces.TryGetValue(key, out var parts)) _pieces[key] = parts = [];
        parts.Add(new Transform3D(Basis.FromEuler(new(0, yaw, tilt)) * Basis.FromScale(size), p));
    }

    private void Flush(Node3D parent)
    {
        foreach (var ((mesh, material), parts) in _pieces)
        {
            var batch = new MultiMesh
            {
                TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = mesh, InstanceCount = parts.Count,
            };
            for (int i = 0; i < parts.Count; i++) batch.SetInstanceTransform(i, parts[i]);
            parent.AddChild(new MultiMeshInstance3D { Multimesh = batch, MaterialOverride = material });
        }
        _pieces.Clear();
    }
}
