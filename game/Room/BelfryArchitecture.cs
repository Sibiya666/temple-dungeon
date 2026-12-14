using Godot;

namespace Dialoid.Game.Room;

public partial class BelfryHall
{
    private readonly TorusMesh _link = new() { Rings = 12, RingSegments = 5, InnerRadius = .32f, OuterRadius = .5f };
    private readonly CylinderMesh _spire = new() { Height = 1, RadialSegments = 8, Rings = 0, TopRadius = 0, BottomRadius = .5f };
    private readonly StandardMaterial3D _lantern = Lit("c57640", .21f);
    private readonly StandardMaterial3D _mist = Lit("64878f", .025f);
    private readonly ShaderMaterial _vault = new();
    private ArrayMesh _ogive = null!;

    private void Architecture(float x, int index, GraphicsQuality quality)
    {
        if (index == 0)
        {
            _ogive = CarveArch();
            // Cool reflected light from the shaft falls away with depth. Only masonry beneath the
            // walkable floor uses this shader, so no additional lights or shadows reach the fight.
            _vault.Shader = new Shader { Code = """
                shader_type spatial;
                render_mode cull_disabled;
                uniform sampler2D blocks : source_color, repeat_enable, filter_linear_mipmap;
                varying vec3 pos;
                void vertex() { pos = (MODEL_MATRIX * vec4(VERTEX, 1.)).xyz; }
                void fragment() {
                    vec3 n = (INV_VIEW_MATRIX * vec4(NORMAL, 0.)).xyz;
                    vec3 weights = pow(abs(n), vec3(5.));
                    weights /= max(0.001, dot(weights,vec3(1.)));
                    vec3 s = pos * vec3(0.55,-0.55,0.55);
                    vec3 stone = texture(blocks, s.zy).rgb * weights.x
                               + texture(blocks, s.xz).rgb * weights.y
                               + texture(blocks, s.xy).rgb * weights.z;
                    float near_factor = smoothstep(-8., -0.5, pos.y);
                    float side = max(0., dot(n, vec3(-0.49,0.82,0.29)));
                    float pool = 0.62 + 0.38*cos(pos.x*0.83 - pos.z*0.62);
                    ALBEDO = stone * 0.42 * near_factor;
                    EMISSION = vec3(.0009,.0017,.0025) + stone * vec3(.04,.081,.099)
                               * (0.18 + side) * (0.08 + near_factor * pool);
                    ROUGHNESS = .91;
                }
                """ };
            _vault.SetShaderParameter("blocks", _stone.AlbedoTexture);
        }

        // The two camera-facing elevations are dressed from the parapet downwards.
        Arcade(new(x, 0, 7.61f), 0, index, quality, false);
        Arcade(new(x + 7.61f, 0, 0), Mathf.Pi / 2, index, quality, index > 0);
        if (index < 2) Drawbridge(x - 8, index);
        else BellFrame(x - 7);

        // Upper arches echo the bays of the tower below. They stand behind the collision line.
        for (int bay = -1; bay <= 1; bay++)
        {
            var centre = new Vector3(x + 4 * bay, 2.45f, -6.48f);
            Piece(_stone, centre, new(1.85f, 1.65f, .8f), mesh: _ogive);
            if (index == 1)
            {
                Piece(_bronze, centre + Vector3.Back * .07f, new(1.52f, 1.42f, .24f), mesh: _ogive);
                foreach (int side in new[] { -1, 1 })
                    Piece(_bronze, centre + new Vector3(1.49f * side, -.87f, .12f), new(.09f, 1.75f, .09f), mesh: _drum);
            }
        }
    }

    private void Arcade(Vector3 origin, float yaw, int hall, GraphicsQuality quality, bool bridge)
    {
        Vector3 At(float x, float y, float z) => origin + new Vector3(x, y, z).Rotated(Vector3.Up, yaw);
        for (int i = -2; i < 2; i++)
        {
            if (bridge && (i == -1 || i == 0)) continue;
            float mid = 3 * i + 1.5f;
            Piece(_vault, At(mid, -2.91f, .33f), new(1.42f, 1.32f, .73f), yaw, mesh: _ogive);
            Piece(_vault, At(mid, -2.91f, .08f), new(1.12f, 1.10f, .33f), yaw, mesh: _ogive);
            Piece(_vault, At(mid, -.16f, .04f), new(3f, .19f, .62f), yaw);
            Piece(_vault, At(mid, -.44f, .04f), new(3f, .33f, .46f), yaw);
            if (quality == GraphicsQuality.High)
            {
                for (int k = -1; k <= 1; k++)
                {
                    float u = mid + k * .36f;
                    Piece(_vault, At(u, -2.8f, .02f), new(.18f, .23f, .2f), yaw, mesh: _ogive);
                    Piece(_vault, At(u + .18f, -4.35f, .02f), new(.08f, 3.1f, .13f), yaw, mesh: _drum);
                    if ((hall + i) % 2 == 0)
                        Piece(_mist, At(u, -3.88f, -.072f), new(.17f, 2.25f, .09f), yaw);
                }
            }
        }

        for (int n = -2; n <= 2; n++)
        {
            if (bridge && n == 0) continue;
            float u = n * 3;
            Piece(_vault, At(u, -5.8f, .28f), new(.72f, 10.6f, .9f), yaw);
            Piece(_vault, At(u, -5.9f, .78f), new(.42f, 10, .45f), yaw, mesh: _drum);
            Piece(_vault, At(u, -2.92f, .33f), new(.96f, .24f, 1.23f), yaw);
            Piece(_vault, At(u, -3.18f, .33f), new(.85f, .26f, 1.1f), yaw, mesh: _drum);
            Piece(_vault, At(u, -.55f, .46f), new(.87f, .28f, 1.25f), yaw);
            // Flying buttress to an older ring of piers across the drop.
            if (n % 2 == 0 && !bridge)
            {
                Piece(_vault, At(u, -1.99f, 2.41f), new(4.25f, .53f, .59f), yaw - Mathf.Pi / 2, -.55f);
                Piece(_vault, At(u, -1.68f, 2.41f), new(4.25f, .13f, .76f), yaw - Mathf.Pi / 2, -.55f);
                Piece(_vault, At(u, -7, 4.12f), new(1.32f, 9.2f, 1.32f), yaw, mesh: _drum);
                Piece(_vault, At(u, -2.51f, 4.12f), new(1.52f, .37f, 1.52f), yaw);
                Piece(_vault, At(u, -1.37f, 4.12f), new(1.2f, 2.1f, 1.2f), yaw, mesh: _spire);
                if (quality == GraphicsQuality.High)
                    Chain(At(u, -.47f, 1), At(u, -2.49f, 4.13f), 1.5f, yaw - Mathf.Pi / 2);
            }
            if (hall == 0 && !bridge && n < 2)
                Chain(At(u, -.63f, 1), At(u + 3, -.63f, 1), .92f, yaw);
            if (hall == 2 && n % 2 != 0)
            {
                Chain(At(u, -.44f, 1.21f), At(u, -2.05f, 1.21f), 0, yaw);
                Cage(At(u, -2.24f, 1.21f), _lantern);
            }
        }
    }

    private void Drawbridge(float x, int index)
    {
        // Stone gatehouses with winding drums and iron-caged lamps. Keep the centre span open.
        foreach (int sign in new[] { -1, 1 })
        {
            var p = new Vector3(x, 0, 2.38f * sign);
            foreach (float y in new[] { .64f, 1.53f })
                Piece(_stone, p + Vector3.Up * y, new(.96f, .19f, .92f));
            for (int i = -1; i <= 1; i++)
                Piece(_stone, p + new Vector3(.35f, 1.08f, i * .23f), new(.16f, .8f, .16f), mesh: _drum);
            if (sign < 0)
            {
                Piece(_iron, p + Vector3.Up * 1.89f, new(.83f, .12f, .83f));
                Cage(p + Vector3.Up * 2.22f, _seals[index]);
            }
            var drum = p + new Vector3(-.84f, .92f, sign * .11f);
            Piece(_wood, drum, new(.55f, .81f, .55f), Mathf.Pi / 2, Mathf.Pi / 2, _drum);
            foreach (int end in new[] { -1, 1 })
            {
                Piece(_bronze, drum + Vector3.Back * (.36f * end), new(.74f, .08f, .74f),
                    Mathf.Pi / 2, Mathf.Pi / 2, _drum);
                Piece(_iron, drum + Vector3.Back * (.4f * end), new(.24f, .115f, .24f),
                    Mathf.Pi / 2, Mathf.Pi / 2, _drum);
            }
            for (int tooth = 0; tooth < 12; tooth++)
            {
                var radial = Vector3.Right.Rotated(Vector3.Back, tooth * Mathf.Tau / 12);
                Piece(_iron, drum + radial * .38f + Vector3.Back * .36f,
                    new(.11f, .087f, .09f), tilt: tooth * Mathf.Tau / 12);
            }
            Piece(_stone, drum - Vector3.Up * .5f, new(.77f, .85f, .61f));
            var bollard = p + new Vector3(-2.78f, .52f, 0);
            Piece(_stone, bollard, new(.64f, 1, .7f));
            Piece(_bronze, bollard + Vector3.Up * .45f, new(.72f, .15f, .74f));
            Chain(bollard + Vector3.Up * .48f, drum + Vector3.Up * .21f, .39f, 0);
            Chain(drum + new Vector3(0, 0, sign * .33f), drum + new Vector3(0, -6, sign * .33f), 0, 0);
            Piece(_vault, p + new Vector3(-1, -3.1f, .39f * sign), new(1.68f, 1.25f, .8f), mesh: _ogive);
            for (int j = 0; j < 10; j++)
                Piece(_bronze, new(x + .8f - j * .4f, .005f, sign * 1.7f), new(.076f, .009f, .076f), mesh: _drum);
        }
        // Across the far end of the cleft a high pointed arch frames a distant stair.
        var endWall = new Vector3(x - 1, .65f, -8.65f);
        Piece(_stone, endWall, new(2.07f, 2.4f, 1.04f), mesh: _ogive);
        for (int j = 0; j < 12; j++)
            Piece(_vault, endWall + new Vector3(0, -.45f - j * .24f, j * .39f), new(3.28f, .26f, .42f));
        foreach (int s in new[] { -1, 1 })
            Piece(_vault, endWall + new Vector3(s * 2, -4, 0), new(.77f, 8, 1.24f));
    }

    private void Cage(Vector3 p, Material light)
    {
        Piece(light, p, new(.28f, .46f, .28f), mesh: _drum);
        Piece(_bronze, p + Vector3.Up * .24f, new(.51f, .09f, .51f), mesh: _drum);
        Piece(_iron, p + Vector3.Up * .43f, new(.51f, .37f, .51f), mesh: _spire);
        Piece(_bronze, p + Vector3.Down * .24f, new(.5f, .11f, .5f), mesh: _drum);
        for (int j = 0; j < 6; j++)
            Piece(_iron, p + Vector3.Right.Rotated(Vector3.Up, j * Mathf.Pi / 3) * .17f, new(.033f, .46f, .033f));
    }

    private void BellFrame(float x)
    {
        Piece(_stone, new(x, 2.98f, 0), new(2.29f, 2.05f, 1.28f), Mathf.Pi / 2, mesh: _ogive);
        Piece(_bronze, new(x - .1f, 1.97f, 0), new(2.21f, .08f, 2.21f), mesh: _drum);
        foreach (int s in new[] { -1, 1 })
        {
            // Narrow blind bays flank the bell, cast into the stone beyond the rail.
            var recess = new Vector3(x - .18f, 2.63f, s * 4.7f);
            Piece(_stone, recess, new(1.68f, 1.56f, .75f), Mathf.Pi / 2, mesh: _ogive);
            foreach (int edge in new[] { -1, 1 })
                Piece(_stone, recess + new Vector3(0, -1.32f, edge * 1.63f), new(.44f, 2.64f, .44f), mesh: _drum);
            Chain(recess + Vector3.Up * 2.24f, recess + Vector3.Down * .42f, 0, Mathf.Pi / 2);
            Cage(recess + Vector3.Down * .81f, _lantern);
            var basePoint = new Vector3(x + .22f, 0, s * 2.35f);
            Piece(_stone, basePoint + Vector3.Up * .36f, new(1.23f, .72f, 1.25f));
            Piece(_bronze, basePoint + Vector3.Up * .77f, new(1.27f, .1f, 1.28f));
            Piece(_stone, basePoint + Vector3.Up * 2.97f, new(1.25f, .26f, 1.25f));
            for (int i = -1; i <= 1; i++)
                Piece(_stone, basePoint + new Vector3(.4f, 1.8f, i * .29f), new(.31f, 2.09f, .31f), mesh: _drum);
            Chain(new(x + .17f, 5.34f, s * .75f), new(x + .17f, .51f, s * 1.69f), .7f, -s * Mathf.Pi / 2);
        }
    }

    private void Chain(Vector3 start, Vector3 end, float sag, float yaw)
    {
        Vector3 Point(float t) => start.Lerp(end, t) + Vector3.Down * (sag * 4 * t * (1 - t));
        int count = Mathf.CeilToInt(start.DistanceTo(end) / .185f);
        for (int i = 0; i < count; i++)
        {
            Vector3 a = Point((float)i / count), b = Point((i + 1f) / count);
            var delta = (b - a).Rotated(Vector3.Up, -yaw);
            float tilt = Mathf.Atan2(delta.Y, delta.X);
            var rotation = Basis.FromEuler(new(0, yaw, tilt)) * new Basis(Vector3.Right, i % 2 == 0 ? .31f : 1.88f);
            var key = (_link, _bronze);
            if (!_pieces.TryGetValue(key, out var links)) _pieces[key] = links = [];
            links.Add(new Transform3D(rotation * Basis.FromScale(new(delta.Length() * 1.44f, .23f, .158f)), (a + b) / 2));
        }
    }

    // Two circular spans meet in a point. Sweep the moulding profile through each wedge,
    // leaving a hairline joint at the exposed face. The same mesh serves every span.
    private static ArrayMesh CarveArch()
    {
        Vector2[] profile = [new(-.13f, -.29f), new(-.13f, .2f), new(-.095f, .28f),
            new(-.05f, .28f), new(-.02f, .35f), new(.045f, .35f), new(.085f, .27f),
            new(.11f, .27f), new(.15f, .2f), new(.15f, -.29f)];
        var surface = new SurfaceTool();
        surface.Begin(Mesh.PrimitiveType.Triangles);
        foreach (int side in new[] { -1, 1 })
        {
            Vector3 Point(Vector2 edge, float t)
            {
                float radius = 2 + edge.X;
                float angle = t * Mathf.Acos(1 / radius);
                return new(side * (radius * Mathf.Cos(angle) - 1), radius * Mathf.Sin(angle), edge.Y);
            }
            for (int i = 0; i < 12; i++)
            for (int j = 0; j < profile.Length; j++)
            {
                var p = profile[j];
                var q = profile[(j + 1) % profile.Length];
                float t0 = i / 12f, t1 = (i + .984f) / 12;
                Vector3 a = Point(p, t0), b = Point(p, t1), c = Point(q, t1), d = Point(q, t0);
                if (side < 0) (b, d) = (d, b);
                surface.SetNormal((c - a).Cross(b - a).Normalized());
                surface.AddVertex(a); surface.AddVertex(b); surface.AddVertex(c);
                surface.AddVertex(c); surface.AddVertex(d); surface.AddVertex(a);
            }
        }
        return surface.Commit();
    }
}
