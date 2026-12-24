// Runs the real TrailerActor and TrailerDemon for every shot, picture by picture as TrailerFilm does, and writes where every bone is.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using UnityEngine;

public class Bone { public string name; public int up; public float[] t, r, s, low, high; public bool isOn; }
public class In { public TrailerPlan plan; public Dictionary<string, List<Bone>> models; public Dictionary<string, Bone> reached; }

static class Poses
{
    // Every third of sixty pictures a second.
    const int Every = 3;
    static In data;

    static Vector3 V(float[] a) => new Vector3(a[0], a[1], a[2]);
    static Quaternion Q(float[] a) => new Quaternion(a[0], a[1], a[2], a[3]);

    static GameObject Made(string name, List<Bone> bones)
    {
        var made = new List<GameObject>();
        foreach (Bone bone in bones)
        {
            var one = new GameObject(bone.name);
            if (bone.up >= 0) one.transform.SetParent(made[bone.up].transform, false);
            (one.transform.localPosition, one.transform.localRotation, one.transform.localScale) = (V(bone.t), Q(bone.r), V(bone.s));
            if (bone.low != null)
            {
                one.AddComponent<MeshFilter>().sharedMesh = new Mesh { points = new[] { V(bone.low), V(bone.high) }, bounds = new Bounds((V(bone.low) + V(bone.high)) / 2f, V(bone.high) - V(bone.low)) };
                one.AddComponent<MeshRenderer>();
            }
            made.Add(one);
        }
        return made[0];
    }

    static void Main(string[] args)
    {
        data = JsonSerializer.Deserialize<In>(File.ReadAllText(args[0]), new JsonSerializerOptions { IncludeFields = true });
        UnityEngine.Object.Copied = Look;
        foreach ((string name, List<Bone> bones) in data.models) UnityEditor.AssetDatabase.Made[name] = Made(name, bones);
        var all = new Dictionary<string, object>();
        foreach (TrailerPlan.Shot shot in data.plan.shots.Where(s => !s.IsCard)) all[shot.name] = Run(shot);
        File.WriteAllText(args[1], JsonSerializer.Serialize(all));
    }

    // His script comes along with the prefab.
    static void Look(GameObject made)
    {
        if (made.name != "The Demon") return;
        Transform Named(string name) => made.GetComponentsInChildren<Transform>().First(t => t.name == name);
        var look = made.AddComponent<DemonLook>();
        look.Walker = made.AddComponent<Walker>();
        look.Walker.Find(Speaker.Host, Walker.Hold.Side);
        (look.Neck, look.Hat, look.Eyes, look.Lamp, look.Sheen) = (Named("Neck"), Named("Hat"), new[] { Named("Eye L ball"), Named("Eye R ball") }, new Light(), new Light { gameObject = new GameObject("Sheen") });
    }

    static object Run(TrailerPlan.Shot shot)
    {
        Transform room = new GameObject(shot.room).transform;
        var cast = new List<TrailerBody>();
        foreach (TrailerPlan.Role role in shot.cast.Where(r => r.reel.speed == 0f))
        {
            if (role.who == "Demon") { UnityEditor.AssetDatabase.Made["The Demon"] = UnityEditor.AssetDatabase.Made[FormattableString.Invariant($"The Demon {role.danger}")]; cast.Add(new TrailerDemon(role, room)); continue; }
            Transform reached = role.reaches == "" ? null : Made(role.reaches, new List<Bone> { data.reached[shot.name] }).transform;
            cast.Add(new TrailerActor(role, room, reached, shot.faces));
        }
        const float delta = 1f / TrailerPlan.Rate;
        Physics.Floor = p => (shot.grounds.Where(g => p.x > g.low.x && p.x < g.high.x && p.z > g.low.z && p.z < g.high.z).Select(g => g.high.y).DefaultIfEmpty(0f).Max(), Vector3.up);
        var bones = cast.Select(a => a.Bones()).ToArray();
        var frames = new List<float[][]>();
        TrailerBody Of(string who) => cast.Find(a => a.Role.who == who);
        // As TrailerFilm: some time before the first picture.
        for (int i = -Mathf.RoundToInt(0.7f * TrailerPlan.Rate); i < shot.Frames; i++)
        {
            float t = i * delta, share = Mathf.Clamp01(t / (shot.end - shot.start));
            Time.time += delta;
            foreach (TrailerBody actor in cast) actor.Move(t, delta);
            foreach (TrailerBody one in cast) if (one.Role.pose == "Dragged") ((TrailerActor)one).DragBy((TrailerDemon)Of("Demon"));
            Vector3 eye = Vector3.Lerp(shot.camera.from, shot.camera.fromEnd, shot.camera.isEven ? share : Mathf.SmoothStep(0f, 1f, share));
            Vector3? LookOf(TrailerBody actor)
            {
                Vector3 At(float right, float up, float ahead) => actor.Head + actor.Root.rotation * new Vector3(right, up, ahead);
                TrailerPlan.Gaze now = actor.Role.looks.FindLast(l => l.t <= t) ?? actor.Role.looks[0];
                return now.to switch { "" => (Vector3?)null, "camera" => eye, "door" => new Vector3(0f, 1.2f, 0.4f), "up" => At(0.6f, 2.2f, 3f), "far" => At(t - now.t < 0.35f ? -4f : 4f, 0f, 1f), "chair" => shot.props.Find(p => p.model == "Golden chair").at + Vector3.up * 0.6f, string who => Of(who).Head };
            }
            foreach (TrailerBody actor in cast.OrderBy(a => a is TrailerDemon ? 0 : 1)) actor.Act(t, delta, LookOf(actor), null);
            if (i >= 0 && i % Every == 0) frames.Add(bones.Select(b => b.SelectMany(Of7).ToArray()).ToArray());
        }
        return new { bones = bones.Select(b => b.Select(x => x.name)), frames };
    }

    static IEnumerable<float> Of7(Transform b) => new[] { b.localPosition.x, b.localPosition.y, b.localPosition.z, b.localRotation.x, b.localRotation.y, b.localRotation.z, b.localRotation.w, b.gameObject.isOff ? 0f : 1f }.Select(x => MathF.Round(x, 5));

    // Himself, and then what he has in his arms.
    static Transform[] Bones(this TrailerBody body) => (body.Thing == null ? new[] { body.Root } : new[] { body.Root, body.Thing }).SelectMany(r => r.GetComponentsInChildren<Transform>()).ToArray();
}

// What these only need the name of.
public enum Speaker { Driver, Nerd, Tourist, Bro, Host, Guest, Gerald }
public enum HunterMood : byte { Away, Stares, Wanders, Listens, Hunts, Searches, Waits, Drags }
public class Face : MonoBehaviour
{
    public class Shape { public void Show(float one, float two) { } }
    public Shape Skin = new Shape(), Mouth = new Shape();
    public void Find() { }
    public void Show(float open, float round, float brows, Vector2 look, float blink) { }
}
public class Line { public float Start; public Speaker Who; public string Text; }
public static class Plan { public static float Over(float z) => 0f; public static float Slope(float z) => 0f; public static float OnStairs(float z) => 0f; public static Vector3 Tread(Vector3 p) => p; }
public class Walk { public float Speed, Stride, TurnsAround; public float Gone(float t) => t; public Vector3 At(float t) => default; }
public static class NightTied { public const float EyesHigh = 0.3f; }
public class DemonPart { public void Show(float danger, float open) { } }
public class DemonJoint { public void Show(float danger) { } }
public class DemonLook : MonoBehaviour
{
    public Walker Walker; public DemonPart[] Parts = new DemonPart[0]; public DemonJoint[] Joints = new DemonJoint[0]; public Transform Neck, Hat; public Transform[] Eyes; public Light Lamp, Sheen;
}
public static class FriendSetup
{
    public static Gait AddGait(GameObject root, GameObject model, Speaker who, int seed)
    {
        model.transform.SetParent(root.transform, false);
        model.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
        var walker = model.AddComponent<Walker>();
        walker.Find(who, Walker.Hold.Side);
        var gait = root.AddComponent<Gait>();
        (gait.Walker, gait.Seed) = (walker, seed);
        return gait;
    }
}
public static class Tune { public static void Slider(string name, Func<float> get, Action<float> set, float least, float most) { } }
