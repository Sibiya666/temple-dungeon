using Dialoid.Core.Tower;
using Godot;

namespace Dialoid.Game.Room;

/// <summary>Original in-place combat choreography for the three bell tower rigs.
/// Bake into the actor's private library, never alter the shared GLB animation resources.
/// The clock in BelfryRun maps the contact key at 0.70 to the damage tick.</summary>
internal static class BelfryMotion
{
    internal static void Install(CharacterModel model)
    {
        if (model.Id is not ("rogach" or "warden" or "shaman") ||
            model.Skeleton is not { } sk || model.Player is not { } player ||
            !player.HasAnimationLibrary(CharacterModel.Library)) return;

        var library = player.GetAnimationLibrary(CharacterModel.Library);
        bool warden = model.Id == "warden", shaman = model.Id == "shaman";
        var rig = new Rig(sk, player, model.Id == "rogach");
        float scale = shaman ? .84f : 1f;
        Pose ready = shaman
            ? new(0, .08f, 4, -10, new(.48f, .05f, .31f), new(-.28f, -.3f, .41f))
            : new(0, .1f, 14, 0, new(.42f,-.48f,.31f), new(-.42f,-.48f,.31f));

        // Times in seconds, pelvis drop, forward inclination and axial twist in degrees.
        // Hand offsets use chest centre, with +X towards the actor's left, +Z forwards.
        Pose[] crush =
        [
            ready,
            new(.14f,.22f, 31, -8, new(.60f,-.40f,.38f), new(-.58f,-.47f,.27f)),
            new(.32f,.11f,  1, -6, new(.83f, .14f,.21f), new(-.86f,.08f,.18f)),
            new(.45f,.041f,-18, 1, new(.39f, .66f,.21f), new(-.37f,.66f,.20f)),
            new(.515f,.054f,-21, 0, new(.24f, .68f,.12f), new(-.25f,.68f,.10f)),
            new(.586f,.140f, 10, 0, new(.27f, .42f,.57f), new(-.26f,.43f,.57f)),
            new(.70f,.44f,90, 0, new(.34f,-.67f,.18f), new(-.34f,-.67f,.18f)),
            new(.75f,.428f,69, 0, new(.40f,-.59f,.30f), new(-.40f,-.59f,.30f)),
            new(.83f,.396f,51,-2, new(.43f,-.52f,.39f), new(-.47f,-.59f,.34f)),
            ready with { Time=1 }
        ];
        Pose[] swipe =
        [
            ready,
            new(.2f,.17f,19,-18, new(.35f,-.16f,.48f),new(-.70f,-.38f,.06f)),
            new(.42f,.13f,7,-46, new(.44f,-.02f,.41f),new(-.74f,.25f,-.12f)),
            new(.54f,.23f,15,-52,new(.35f,-.15f,.46f),new(-.82f,.16f,-.12f)),
            new(.62f,.17f,13,-12,new(.60f,-.21f,.31f),new(-.72f,.09f,.48f)),
            new(.70f,.18f,26,26,new(.52f,-.3f,.21f),new(-.08f,-.14f,.67f)),
            new(.78f,.24f,37,44,new(.39f,-.47f,.15f),new(.22f,-.39f,.31f)),
            ready with { Time=1 }
        ];
        Pose[] invocation =
        [
            ready,
            new(.19f,.24f,24,-14,new(.15f,-.18f,.51f),new(-.16f,-.10f,.51f)),
            new(.36f,.08f,-3,  8,new(.57f,.36f,.38f),new(-.47f,.20f,.52f)),
            new(.53f,.04f,-17, 7,new(.43f,.64f,.18f),new(-.61f,.56f,.19f)),
            new(.62f,.09f,-8, -8,new(.25f,.57f,.36f),new(-.45f,.34f,.5f)),
            new(.70f,.19f,15,-18,new(.29f,.08f,.65f),new(-.36f,.00f,.63f)),
            new(.79f,.18f,17,-16,new(.26f,.04f,.65f),new(-.38f,-.04f,.62f)),
            ready with { Time=1 }
        ];
        Pose[] fall =
        [
            ready,
            new(.16f,.07f,-22, 14, new(.62f,.06f,.29f),new(-.76f,-.14f,.09f)),
            new(.34f,.32f,  7, 21, new(.61f,-.24f,.27f),new(-.59f,-.38f,.23f)),
            new(.53f,.64f, 22,  8, new(.47f,-.49f,.31f),new(-.41f,-.51f,.20f)),
            new(.62f,.58f, 13,  3, new(.49f,-.48f,.24f),new(-.50f,-.45f,.28f)),
            new(.77f,.63f, 49, -6, new(.53f,-.36f,.42f),new(-.64f,-.4f,.32f)),
            new(.94f,.78f, 88, -7, new(.57f,-.220f,.54f),new(-.81f,-.237f,.11f)),
            new(1.02f,.73f,81, -6, new(.58f,-.30f,.53f),new(-.85f,-.32f,.09f)),
            new(1.15f,.78f,87, -5, new(.61f,-.25f,.54f),new(-.86f,-.255f,.09f))
        ];

        // The Warden's cast skirt stops the pelvis higher. His breastplate folds
        // over it while the hands stay braced, then slide apart as the arms buckle.
        if (warden)
        {
            fall =
            [
                ready,
                new(.18f,.064f,-14,8, new(.64f,.06f,.34f),new(-.77f,-.08f,.1f)),
                new(.36f,.25f,22,13, new(.62f,-.30f,.27f),new(-.56f,-.37f,.23f)),
                new(.50f,.49f,46, 9, new(.47f,-.54f,.31f),new(-.39f,-.60f,.16f)),
                new(.62f,.42f,28, 4, new(.42f,-.50f,.30f),new(-.52f,-.51f,.28f)),
                new(.76f,.45f,60,-5, new(.50f,-.51f,.34f),new(-.59f,-.52f,.30f)),
                new(.94f,.44f,107,-7,new(.59f,-.43f,.40f),new(-.74f,-.39f,.08f)),
                new(1.02f,.42f,97,-6,new(.60f,-.45f,.40f),new(-.77f,-.43f,.10f)),
                new(1.15f,.44f,108,-5,new(.65f,-.44f,.42f),new(-.78f,-.42f,.06f))
            ];
        }
        Pose inhale = ready with
        {
            Time=1.1f, Drop=ready.Drop-.035f, Lean=ready.Lean-4, Twist=ready.Twist+3,
            Left=ready.Left+new Vector3(.045f,.053f,.02f),
            Right=ready.Right+new Vector3(-.052f,.025f,-.014f)
        };
        rig.Bake(library, "zombie_idle", [ready, inhale, ready with { Time=2.6f }], scale, loop:true);
        var stagger = ready with
        {
            Time=.10f, Drop=ready.Drop+.075f, Lean=warden ? 2 : -11, Twist=warden ? 9 : 19,
            Left=ready.Left+new Vector3(.085f,.13f,.06f),
            Right=ready.Right+new Vector3(-.14f,.22f,-.05f)
        };
        rig.Bake(library, "hit_react", [ready, stagger, ready with { Time=.325f }], scale);
        var encounter = new BelfryEncounter(warden ? 2 : shaman ? 1 : 0);
        rig.Bake(library, "zombie_walk", [ready, ready with { Time=StepCycle }], scale, loop:true,
            speed:encounter.Speed/model.ModelScale);
        rig.Bake(library, "zombie_attack", warden ? crush : swipe, scale);
        rig.Bake(library, "hero_cast", invocation, scale);
        rig.Bake(library, "belfry_fall", fall, scale, fall:true);
    }

    private const float StepCycle = .65f;

    private readonly record struct Pose(float Time, float Drop, float Lean, float Twist, Vector3 Left, Vector3 Right)
    {
        public static Pose Between(Pose from, Pose to, float t)
        {
            float u = Mathf.SmoothStep(from.Time, to.Time, t);
            return new(t, Mathf.Lerp(from.Drop,to.Drop,u), Mathf.Lerp(from.Lean,to.Lean,u),
                Mathf.Lerp(from.Twist,to.Twist,u),from.Left.Slerp(to.Left,u),from.Right.Slerp(to.Right,u));
        }
    }

    private sealed class Rig
    {
        private readonly Skeleton3D _sk;
        private readonly Basis _axes;
        private readonly string _path;
        private readonly Dictionary<string,int> _bones = [];
        private readonly Vector3[] _rest, _position;
        private readonly Basis[] _bind, _delta;
        private readonly int[] _parent;
        private readonly int _hips;

        private readonly bool _rollHoof;

        public Rig(Skeleton3D sk, AnimationPlayer player, bool rollHoof)
        {
            _rollHoof = rollHoof;
            _sk = sk;
            var root = player.GetNode(player.RootNode);
            _path = root.GetPathTo(sk).ToString();
            _axes = Basis.Identity;
            for (Node node=sk; node!=root; node=node.GetParent())
                if (node is Node3D part) _axes = part.Basis.Orthonormalized()*_axes;
            int count = sk.GetBoneCount();
            _rest = new Vector3[count];
            _position = new Vector3[count];
            _bind = new Basis[count];
            _delta = new Basis[count];
            _parent = new int[count];
            for (int i=0; i<count; i++)
            {
                _bones[sk.GetBoneName(i).ToString().Replace("mixamorig_", "")] = i;
                var rest = sk.GetBoneGlobalRest(i);
                _rest[i] = _axes * rest.Origin;
                _bind[i] = _axes * rest.Basis.Orthonormalized();
                _parent[i] = sk.GetBoneParent(i);
            }
            _hips = _bones["Hips"];
        }

        public void Bake(AnimationLibrary library, string name, Pose[] poses, float scale, bool fall=false,
            bool loop=false,float speed=0)
        {
            var anim = new Animation { Length=poses[^1].Time,
                LoopMode=loop ? Animation.LoopModeEnum.Linear : Animation.LoopModeEnum.None };
            string Path(int i) => $"{_path}:{_sk.GetBoneName(i)}";
            int root = anim.AddTrack(Animation.TrackType.Position3D);
            anim.TrackSetPath(root,Path(_hips));
            int[] tracks = new int[_rest.Length];
            foreach (var (bone,i) in _bones)
            {
                if (bone.EndsWith("_End",StringComparison.Ordinal) || bone.Contains("Hand") && !bone.EndsWith("Hand",StringComparison.Ordinal)) continue;
                tracks[i] = anim.AddTrack(Animation.TrackType.Rotation3D);
                anim.TrackSetPath(tracks[i],Path(i));
            }
            int frames = Mathf.RoundToInt(anim.Length*40);
            for (int f=0, j=1; f<=frames; f++)
            {
                float t = poses[^1].Time * ((float)f/frames);
                while (t > poses[j].Time && j < poses.Length-1) j++;
                Solve(Pose.Between(poses[j-1],poses[j],t),scale,fall,speed);
                anim.PositionTrackInsertKey(root,t,_axes.Inverse()*_position[_hips]);
                for (int i=0; i<tracks.Length; i++)
                {
                    if (tracks[i] == 0) continue;
                    int parent = _parent[i];
                    var basis = parent<0 ? _axes : _delta[parent]*_bind[parent];
                    var local = basis.Inverse()*_delta[i]*_bind[i];
                    anim.RotationTrackInsertKey(tracks[i],t,local.Orthonormalized().GetRotationQuaternion());
                }
            }
            library.AddAnimation(name,anim);
        }

        private void Solve(Pose pose,float scale,bool fall,float speed)
        {
            bool walk = speed>0;
            float phase = pose.Time/StepCycle;
            float swing = walk ? Mathf.Cos(phase*Mathf.Tau) : 0;
            float shift = walk ? Mathf.Sin(phase*Mathf.Tau) : 0;
            if (walk)
            {
                pose = pose with
                {
                    Lean=pose.Lean+5+3*swing*swing, Twist=pose.Twist+13*swing, Drop=.105f+.093f*swing*swing,
                    Left=pose.Left + new Vector3(.065f, .06f*shift, -.22f*swing),
                    Right=pose.Right + new Vector3(-.065f, -.06f*shift, .22f*swing)
                };
            }
            float lean = Mathf.DegToRad(pose.Lean), turn = Mathf.DegToRad(pose.Twist);
            float collapse = fall ? Mathf.SmoothStep(.36f,.96f,pose.Time) : 0;
            Basis Angle(float pitch, float yaw) => new Basis(Vector3.Up,yaw)*new Basis(Vector3.Right,pitch);
            _position[_hips] = _rest[_hips] + new Vector3(.052f*shift,-pose.Drop, .48f*collapse+.08f*Mathf.Sin(lean))*scale;
            _delta[_hips] = Angle(lean*.36f,turn*(walk ? -.5f : .27f));
            void Joint(string bone,Basis delta)
            {
                int i = _bones[bone], p = _parent[i];
                _position[i] = _position[p]+_delta[p]*(_rest[i]-_rest[p]);
                _delta[i] = delta;
            }
            float bend = lean*(1+.18f*collapse);
            Joint("Spine",Angle(.57f*bend,.54f*turn));
            Joint("Spine1",Angle(.84f*bend,.77f*turn));
            Joint("Spine2",Angle(bend,turn));
            Joint("Neck",Angle(lean*.73f,turn*.54f));
            Joint("Head",Angle(lean*.49f,turn*.33f));
            var chest = _position[_bones["Spine2"]];
            for (int side=-1; side<=1; side+=2)
            {
                string prefix = side>0 ? "Left" : "Right";
                var shoulder = Angle(bend,turn);
                Joint(prefix+"Shoulder",shoulder);
                Joint(prefix+"Arm",shoulder);
                var palm = chest + Angle(0,turn)*(side>0 ? pose.Left : pose.Right)*scale;
                palm.Y -= collapse*(1-scale)*.68f;
                var pole = Angle(0,turn)*new Vector3(side,-.45f,-.58f);
                Bend(prefix+"Arm",prefix+"ForeArm",prefix+"Hand",palm,pole);
                _delta[_bones[prefix+"Hand"]] = _delta[_bones[prefix+"ForeArm"]];
                Joint(prefix+"UpLeg",Basis.Identity);
                var foot = _rest[_bones[prefix+"Foot"]] + new Vector3(side*.096f,0,side*.084f)*scale;
                if (walk)
                {
                    // Toe-off and landing have the same local velocity as stance. During
                    // stance this exactly cancels the scene's linear advance.
                    float step = (phase + (side>0 ? 0 : .5f)) % 1;
                    float lift = Mathf.Max(0,2*step-1);
                    foot.Z = speed*StepCycle*(.25f-step+Mathf.SmoothStep(0,1,lift));
                    foot.Y += scale*.165f*Mathf.Pow(Mathf.Sin(Mathf.Pi*lift),2);
                }
                // Roll the hoof onto its toe as the knee drops.
                float roll = fall && _rollHoof ? Mathf.SmoothStep(.425f,.505f,pose.Time) : 0;
                float press = Mathf.SmoothStep(.43f,.5f,pose.Time)*(1-Mathf.SmoothStep(.53f,.66f,pose.Time));
                foot.Y += roll*(.033f+.084f*press);
                Bend(prefix+"UpLeg",prefix+"Leg",prefix+"Foot",foot,new Vector3(side*.36f,0,1));
                _delta[_bones[prefix+"Foot"]] = Angle(roll*.44f,0);
                _delta[_bones[prefix+"ToeBase"]] = Basis.Identity;
            }
        }

        // Two-link analytic IK. The pole selects the bend plane and prevents the elbows
        // and knees from flipping when the wrists pass above the shoulder line.
        private void Bend(string upper,string lower,string end,Vector3 target,Vector3 pole)
        {
            int i = _bones[upper], j = _bones[lower], k = _bones[end];
            var a = _rest[j]-_rest[i];
            var b = _rest[k]-_rest[j];
            var offset = target-_position[i];
            var axis = offset.Normalized();
            float d = Mathf.Clamp(offset.Length(),Mathf.Abs(a.Length()-b.Length())+.001f,a.Length()+b.Length()-.001f);
            float u = (a.LengthSquared()-b.LengthSquared()+d*d)/(2*d);
            float h = Mathf.Sqrt(Mathf.Max(0,a.LengthSquared()-u*u));
            var middle = axis*u+pole.Slide(axis).Normalized()*h;
            _delta[i] = new Basis(new Quaternion(a.Normalized(),middle.Normalized()));
            _delta[j] = new Basis(new Quaternion(b.Normalized(),(axis*d-middle).Normalized()));
        }
    }
}
