using Godot;

namespace Dialoid.Game.Room;

/// <summary>Removable expedition equipment. One owner on the rig, one draw per finish and bone.</summary>
internal static class BelfryCostumes
{
    internal static Node3D? Dress(CharacterModel model, bool sorcerer = false)
    {
        if (model.Skeleton is not { } sk || model.Id is not ("hero" or "rogach" or "shaman")) return null;
        const string name = "BelfryCostume";
        if (sk.GetNodeOrNull<Node3D>(name) is { } existing)
        {
            if (!existing.IsQueuedForDeletion()) return existing;
            existing.Name = "RetiredCostume";
            existing.Hide();
        }
        var outfit = new Node3D { Name = name };
        sk.AddChild(outfit);
        var hero = model.Id == "hero";
        var seer = model.Id == "shaman";
        float width = hero ? .31f : seer ? .36f : .45f;
        float offset = hero ? .13f : 0;
        var chest = Socket("Spine2");
        if (chest == null) return outfit;
        using var iron = new Detail();
        using var silk = new Detail();
        string cloth = hero ? (sorcerer ? "493950" : "334d5e") : seer ? "21565c" : "763128";
        string edge = hero ? "afbec1" : seer ? "a99569" : "a48459";
        float fall = seer ? 1.03f : hero ? .66f : .56f;
        // A pleated cloak with a split, scalloped hem. Shorter on the two mobile fighters.
        Vector3 Fold(float s, float t)
        {
            float wave = Mathf.Cos(s * Mathf.Pi * 5);
            float taper = Mathf.Abs(s);
            return new Vector3(width * s * (1f + .24f * t),
                offset + width * .19f - t * fall * (1f - .22f * taper + .042f * wave - .18f * Mathf.Exp(-120 * s * s)),
                width * (-.68f + .38f * s * s + .084f * wave - .58f * t));
        }
        for (int i = 0; i < 40; i++)
        {
            float a = i / 20f - 1, b = a + .05f;
            foreach (var (top,bottom,color) in new[] { (0f,.8f,cloth), (.8f,.815f,edge),
                (.815f,.88f,cloth), (.88f,.91f,edge), (.91f,1f,cloth) })
                silk.Quad(Fold(a,top), Fold(b,top), Fold(b,bottom), Fold(a,bottom), color);
            if (i is >= 12 and < 28)
            {
                Vector3 Thread(float s, int side)
                {
                    float t = .45f + side*(.235f-.585f*Mathf.Abs(s));
                    return Fold(s,t) + Vector3.Forward*.012f;
                }
                foreach (int side in new[] { -1, 1 })
                    silk.Tube(Thread(a,side),Thread(b,side),.008f,edge);
            }
        }
        // A russet baldric supports the overlapping shoulder plates.
        Vector3 Strap(float t, float s) => new Vector3(0,offset,0) + width * new Vector3(
            .58f - 1.05f * t + .13f * s, .32f - 1.44f * t - .08f * s,
            .32f + .38f * Mathf.Sin(Mathf.Pi * t));
        for (int i = 0; i < 16; i++)
        {
            float t = i / 16f, next = (i+1)/16f;
            silk.Quad(Strap(t,-1),Strap(t,1),Strap(next,1),Strap(next,-1),"563629");
            if (i % 3 == 0) iron.Jewel(Strap(t,.66f),width * .038f,width * .039f,edge);
        }
        iron.Jewel(Strap(.45f,0),width * .17f,width * .225f,edge);
        silk.Mount(chest, "Vesture", .02f, .9f);
        foreach (int side in new[] { -1, 1 })
        {
            // Overlapping lames with turned, contrasting edges.
            int plates = seer ? 1 : side > 0 && !hero ? 1 : 3;
            for (int i = 0; i < plates; i++)
            {
                float bulge = 1.02f - .066f * i;
                Vector3 Point(float u,float v) => new Vector3(0,offset,0) + width * new Vector3(
                    side * (.55f + (.33f + i * .116f + v * .14f) * Mathf.Cos(u)),
                    .49f - i * .176f - .24f * v - .29f * Mathf.Abs(Mathf.Sin(u)),
                    .72f * Mathf.Sin(u)) * bulge;
                for (int k = 0; k < 16; k++)
                {
                    float a = (k - 8) * .265f, b = a + .265f;
                    iron.Quad(Point(a,0),Point(b,0),Point(b,.79f),Point(a,.79f), seer ? "5c665b" : "58616a");
                    iron.Quad(Point(a,.79f),Point(b,.79f),Point(b,1),Point(a,1),edge);
                    var crown = new Vector3(side * width * .59f,offset + width * .68f,0);
                    if (i == 0)
                    {
                        iron.Face(Point(a,0),Point(b,0),crown, k%2 == 0 ? "4d4137" : "312c2e");
                        if (k%3 == 0) iron.Tube(Point(a,0),crown,width*.018f,edge);
                    }
                    if (k % 4 == 0) iron.Jewel(Point(a,.70f),width * .064f,width * .064f,edge);
                }
            }
        }
        iron.Mount(chest, "Lamellar", .65f, .39f);

        if (hero && Socket("RightHand", true) is { } hand)
        {
            if (sorcerer) Lantern(hand);
            else SilverGlass(hand);
        }
        if (seer && Socket("LeftHand", true) is { } palm) Lantern(palm);
        return outfit;

        Node3D? Socket(string bone, bool local = false)
        {
            var index = sk.FindBone("mixamorig_" + bone);
            if (index < 0) return null;
            var mount = new BoneAttachment3D { Name = bone };
            outfit.AddChild(mount);
            mount.UseExternalSkeleton = true;
            mount.ExternalSkeleton = mount.GetPathTo(sk);
            mount.BoneName = sk.GetBoneName(index);
            // External attachments start following at the next skeleton update.
            mount.Transform = sk.GetBoneGlobalPose(index);
            var rest = AssetLibrary.Relative(sk,model) * sk.GetBoneGlobalRest(index);
            var axes = new Node3D { Basis = local ? Basis.Identity.Scaled(Vector3.One / model.ModelScale) : rest.Basis.Inverse() };
            mount.AddChild(axes);
            return axes;
        }
    }

    private static void SilverGlass(Node3D hand)
    {
        // The imported Ronin's palm closes across the local X/Z diagonal.
        var axis = new Vector3(.78f, .24f, .58f).Normalized();
        var side = axis.Cross(Vector3.Up).Normalized();
        var normal = side.Cross(axis);
        Vector3 P(float t,float x = 0,float y = 0) =>
            new Vector3(-.018f,.086f,.032f) + axis * t + side * (x + .09f * t * t) + normal * y;
        using var glass = new Detail();
        using var metal = new Detail();
        metal.Tube(P(-.24f), P(.19f), .03f, "472e30");
        metal.Jewel(P(-.24f),.048f,.058f,"baa480");
        foreach (int sign in new[] { -1, 1 })
        {
            metal.Tube(P(.135f),P(.19f,sign * .18f),.028f,"bea67f");
            metal.Tube(P(.19f,sign * .18f),P(.27f,sign * .21f),.015f,"dfd4ad");
            for (int i = 0; i < 12; i++)
            {
                float a = .16f + .096f * i, b = a + .096f;
                float Width(float t) => .081f * Mathf.Pow(Mathf.Max(0,1.312f-t),.52f);
                glass.Quad(P(a,sign * Width(a)), P(b,sign * Width(b)), P(b,0,.033f), P(a,0,.033f), sign > 0 ? "e6f4f3" : "7098ae");
                glass.Quad(P(a,sign * Width(a)), P(b,sign * Width(b)), P(b,0,-.033f), P(a,0,-.033f), sign > 0 ? "638da8" : "d4edf1");
                if (i % 3 == 0)
                    glass.Tube(P(a,0,sign * .035f), P(b,.029f,sign * .026f), .009f, "fffed7");
            }
        }
        metal.Mount(hand,"Filigree",.55f,.34f);
        glass.Mount(hand,"SilverGlass",.26f,.26f,"6da7bb",.74f);
    }

    private static void Lantern(Node3D hand)
    {
        using var brass = new Detail();
        using var glass = new Detail();
        var center = new Vector3(0,.27f,.10f);
        glass.Jewel(center,.105f,.205f,"9feee7");
        for (int i = 0; i < 6; i++)
        {
            var point = center + Vector3.Right.Rotated(Vector3.Up, i * Mathf.Tau / 6) * .20f;
            brass.Tube(center + Vector3.Up * .29f, point, .021f,"bca66c");
            brass.Tube(center - Vector3.Up * .25f, point, .018f,"917448");
            glass.Jewel(point,.034f,.064f,"7bb5ad");
        }
        brass.Mount(hand,"Cage",.6f,.37f);
        glass.Mount(hand,"Soul",.14f,.22f,"46d8da",1.3f);
    }

    internal sealed class Detail : IDisposable
    {
        private readonly SurfaceTool _mesh = new();
        public Detail()
        {
            _mesh.Begin(Mesh.PrimitiveType.Triangles);
            _mesh.SetSmoothGroup(uint.MaxValue);
        }

        public void Face(Vector3 a, Vector3 b, Vector3 c, string color)
        {
            _mesh.SetColor(new Color(color));
            _mesh.AddVertex(a);
            _mesh.AddVertex(b);
            _mesh.AddVertex(c);
        }

        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, string color)
        {
            Face(a,b,c,color);
            Face(a,c,d,color);
        }

        public void Jewel(Vector3 center,float radius,float height,string color)
        {
            Vector3 Equator(int i) => center + Vector3.Right.Rotated(Vector3.Up, i * Mathf.Tau / 6) * radius;
            for (int i = 0; i < 6; i++)
            {
                Face(Equator(i),Equator(i+1),center + Vector3.Up * height,color);
                Face(Equator(i+1),Equator(i),center - Vector3.Up * height,color);
            }
        }

        public void Tube(Vector3 a, Vector3 b,float radius,string color)
        {
            var axis = (b-a).Normalized();
            var orthogonal = axis.Cross(Mathf.Abs(axis.Y) < .9f ? Vector3.Up : Vector3.Right).Normalized();
            Vector3 Offset(int i) => orthogonal.Rotated(axis, i * Mathf.Tau / 6) * radius;
            for (int i = 0; i < 6; i++)
                Quad(a+Offset(i),a+Offset(i+1),b+Offset(i+1),b+Offset(i),color);
        }

        public void Mount(Node3D parent, string name, float metal, float rough, string? glow = null, float energy = 0)
        {
            _mesh.GenerateNormals();
            var material = new StandardMaterial3D
            {
                VertexColorUseAsAlbedo = true, VertexColorIsSrgb = true,
                Metallic = metal, Roughness = rough, CullMode = BaseMaterial3D.CullModeEnum.Disabled,
            };
            if (glow != null)
            {
                material.EmissionEnabled = true;
                material.Emission = new Color(glow);
                material.EmissionEnergyMultiplier = energy;
            }
            parent.AddChild(new MeshInstance3D { Name = name, Mesh = _mesh.Commit(), MaterialOverride = material });
        }
        public void Dispose() => _mesh.Dispose();
    }
}
