using Dialoid.Game.Room;
using Godot;

namespace Dialoid.Game;

public partial class SelfTest
{
    // Export only the authored joint tracks. The source rig's library may contain
    // external motions which must not be copied to the distributable GLBs.
    private Task BelfryModels()
    {
        var export = System.Environment.GetEnvironmentVariable("DIALOID_BELFRY_TRACKS");
        foreach (var id in new[] { "rogach", "shaman", "warden" })
        {
            var actor = Assets.Character(id);
            Room.AddChild(actor);
            try
            {
                Check(!actor.IsStub && actor.Skeleton?.GetBoneCount() == 65, $"нет рига {id}");
                var library = actor.Player!.GetAnimationLibrary(CharacterModel.Library);
                var clips = new Dictionary<string, List<object>>();
                foreach (string name in library.GetAnimationList())
                {
                    var anim = library.GetAnimation(name);
                    Check(AssetLibrary.UnresolvedTracks(anim, actor).Count == 0, $"потеряны кости {id}/{name}");
                    var tracks = clips[name] = [];
                    for (int i = 0; i < anim.GetTrackCount(); i++)
                    {
                        var bone = anim.TrackGetPath(i).GetConcatenatedSubNames().ToString();
                        bool rotation = anim.TrackGetType(i) == Animation.TrackType.Rotation3D;
                        var values = new List<float>();
                        var times = new List<float>();
                        Quaternion? last = null;
                        for (int key = 0; key < anim.TrackGetKeyCount(i); key++)
                        {
                            times.Add((float)anim.TrackGetKeyTime(i,key));
                            var value = anim.TrackGetKeyValue(i,key);
                            if (rotation)
                            {
                                var q = value.AsQuaternion().Normalized();
                                if (last.HasValue && q.Dot(last.Value) < 0) q = -q;
                                values.AddRange([q.X,q.Y,q.Z,q.W]);
                                last = q;
                            }
                            else
                            {
                                var v = value.AsVector3();
                                values.AddRange([v.X,v.Y,v.Z]);
                            }
                        }
                        tracks.Add(new { bone, path = rotation ? "rotation" : "translation", times, values });
                    }
                }
                Check(clips.Count == 6, $"ожидалось 6 клипов для {id}");
                if (!string.IsNullOrEmpty(export))
                {
                    Directory.CreateDirectory(export);
                    File.WriteAllText(Path.Combine(export, id + ".json"), System.Text.Json.JsonSerializer.Serialize(clips));
                }
                else
                {
                    foreach (var name in clips.Keys)
                        Check(actor.Player.HasAnimation(name) &&
                            Math.Abs(actor.Player.GetAnimation(name).Length-library.GetAnimation(name).Length) < .001,
                            $"неверная длина или нет встроенного клипа {id}/{name}");
                }
            }
            finally { actor.Free(); }
        }
        if (System.Environment.GetEnvironmentVariable("DIALOID_BELFRY_POSES") is { Length: >0 } path)
            WriteWardenPoses(path);
        return Task.CompletedTask;
    }

    // Round trip the game's rigid joint transforms to Baku, using a private
    // actor so authoring a preview cannot seek or alter the live fight.
    private void WriteWardenPoses(string path)
    {
        var actor = _main.Assets!.Character("warden");
        Room.AddChild(actor);
        try
        {
            var skeleton = actor.Skeleton!;
            var relative = AssetLibrary.Relative(skeleton, actor.Model!);
            var axes = new Transform3D(new Basis(Vector3.Right, Mathf.Pi/2), Vector3.Zero) * relative;
            var joints = new Dictionary<string, int>();
            for (int i = 0; i < skeleton.GetBoneCount(); i++)
            {
                var name = skeleton.GetBoneName(i).ToString().Replace("mixamorig_", "");
                if (!name.Contains("Hand") || name.EndsWith("Hand")) joints.Add(name, i);
            }
            var clips = new Dictionary<string, Dictionary<string,List<float[]>>>();
            var player = actor.Player!;
            foreach (var clip in new[] { "zombie_idle","zombie_walk","zombie_attack","hero_cast","hit_react","belfry_fall" })
            {
                Check(actor.Play(clip, blend:0), "отсутствует клип " + clip);
                var frames = joints.Keys.ToDictionary(n=>n, _=>new List<float[]>());
                clips.Add(clip,frames);
                var duration = actor.ClipLength(clip)!.Value;
                int steps = Mathf.RoundToInt((float)duration*40);
                for (int frame = 0; frame <= steps; frame++)
                {
                    player.Seek(duration*frame/steps,true);
                    foreach (var (name,i) in joints)
                    {
                        var rest = axes * skeleton.GetBoneGlobalRest(i);
                        var pose = axes * skeleton.GetBoneGlobalPose(i) * rest.AffineInverse();
                        var q = pose.Basis.Orthonormalized().GetRotationQuaternion();
                        var p = pose.Origin;
                        frames[name].Add([p.X,p.Y,p.Z,q.W,q.X,q.Y,q.Z]);
                    }
                }
            }
            File.WriteAllText(path, System.Text.Json.JsonSerializer.Serialize(clips));
        }
        finally { actor.Free(); }
    }
}
