using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using UnityEngine;
using Object = UnityEngine.Object;

// The welder and the crowbar at a real lock, for all four bodies, from their own eyes and from aside. trial.sh Night SeeTools SeeTools.Run "[]" 300. Pictures Temp/Shots/tool_*.png
public static class SeeTools
{
    const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;
    const float Every = 0.3f, Step = 1f / 30f;
    static readonly List<string> said = new List<string>();

    static T Of<T>(object from, string name) => (T)(from.GetType().GetField(name, Hidden) ?? throw new Exception($"no {name} in {from.GetType().Name}")).GetValue(from);

    public static async Task<string> Run()
    {
        Directory.CreateDirectory("Temp/Shots");
        said.Clear();
        var hands = new NightHands("Temp/Shots/tool_", 280f, said.Add);
        float loud = AudioListener.volume;
        AudioListener.volume = 0f;
        try
        {
            await hands.Until("the player to get up", () => NightHands.IsPlaying && NightHands.Mine.HasControl, 40f);
            Application.runInBackground = true;
            Hunter.Now.enabled = false;
            // Nobody behind these bodies has a name.
            Object.FindAnyObjectByType<NameTags>().enabled = false;
            Time.captureDeltaTime = Step;
            foreach (int which in new[] { 1, 2 })
                for (int body = 0; body < Crew.Most; body++) await Act(which, body);
        }
        catch (Exception e) { said.Add("STOPPED " + e); }
        finally { (Time.captureDeltaTime, AudioListener.volume) = (0f, loud); }
        return "\n" + string.Join("\n", said);
    }

    static (int room, int port) DoorTo(int behind)
    {
        for (int room = 0; room < NightRing.Most; room++)
        {
            if (House.Now.Rooms[room] == null || room == behind) continue;
            for (int port = 0; port < House.Ports(room); port++) if (House.Now.Behind(room, port, out _) == behind) return (room, port);
        }
        throw new Exception("no door to " + behind);
    }

    // The longest way out of his own trunk for an arm, and how far the furthest elbow and hand are behind its front.
    static (float deep, string what, float back) Depth(Walker walker)
    {
        (float deep, string what, float back) all = (0f, "", -9f);
        for (int i = 0; i < 2; i++)
        {
            Walker.Limb arm = walker.Arms[i];
            Vector3 elbow = arm.Lower.position, wrist = arm.End.position, palm = wrist + arm.End.rotation * walker.GripOf(i);
            for (int k = 0; k <= 12; k++)
            {
                // From where the sleeve is out of the shoulder on.
                Vector3 at = k < 4 ? Vector3.Lerp(arm.Upper.position, elbow, 0.55f + k * 0.15f) : k < 11 ? Vector3.Lerp(elbow, wrist, (k - 4) / 6f) : k == 11 ? palm : wrist;
                float deep = Girth.Out(walker, at).magnitude;
                if (deep > all.deep) (all.deep, all.what) = (deep, $"{(i == 0 ? "left" : "right")} {(k < 4 ? "upper arm" : k < 11 ? "lower arm" : "hand")}");
            }
            foreach (Vector3 at in new[] { elbow, palm }) all.back = Mathf.Max(all.back, -walker.Body.InverseTransformPoint(at).z);
        }
        return all;
    }

    // The lowest point of both shoes above the floor, the lowest knee, and the highest that a shoe floats.
    static (float sole, float knee, float floats) Low(Walker walker, float floor)
    {
        (float sole, float knee, float floats) all = (9f, 9f, 9f);
        foreach (Walker.Limb leg in walker.Legs)
        {
            float low = 9f;
            foreach (MeshFilter part in leg.End.GetComponentsInChildren<MeshFilter>())
                foreach (Vector3 point in part.sharedMesh.vertices) low = Mathf.Min(low, part.transform.TransformPoint(point).y - floor);
            (all.sole, all.knee, all.floats) = (Mathf.Min(all.sole, low), Mathf.Min(all.knee, leg.Lower.position.y - 0.05f - floor), Mathf.Min(all.floats, low));
        }
        return all;
    }

    static async Task Act(int which, int body)
    {
        Locks.Kind kind = Locks.All[which];
        (int room, int port) = DoorTo(kind.Room);
        RoomSpot door = House.Now.PortOf(room, port), stands = new RoomSpot(room, door.At - Quaternion.Euler(0f, door.Turn, 0f) * Vector3.forward * 1.1f, door.Turn);
        bool[] before = Night.Now.State.Opened;
        if (body == Crew.Now.Me) House.Now.Bring(stands);
        else House.Now.Bring(new RoomSpot(room, door.At - Quaternion.Euler(0f, door.Turn, 0f) * Vector3.forward * 3f, door.Turn));
        for (float t = 0f; t < 0.6f; t += Step) await Next(body, stands, false);
        BagThing tool = null;
        if (Bags.Now.Held(body) != kind.Tool)
        {
            Bags.Now.State.Things.RemoveAll(t => t.Body == body);
            Bags.Now.Lay(kind.Tool, stands);
            tool = Bags.Now.State.Things.Last(t => t.What == kind.Tool);
            (tool.Body, tool.Slot) = (body, Bags.Now.State.Chosen[body]);
        }
        for (float t = 0f; t < 0.5f; t += Step) await Next(body, stands, false);

        RoomLock hung = Object.FindObjectsByType<RoomLock>().First(l => l.Room == room && l.Port == port);
        Walker walker = LockActs.Now.WalkerOf(body);
        float from = hung.transform.InverseTransformPoint(Crew.Now.Bodies[body].transform.position).z;
        var judge = typeof(Locks).GetMethod("Judge", Hidden);
        float worst = 0f, off = 0f, nearest = 9f, clips = 0f, shot = 0f, until = kind.Seconds + 1.6f;
        string when = "", where = "", sunk = "", heights = "";
        float sole = 9f, knee = 9f, floats = -9f;
        float deepest = 0f, back = -9f, eyeNear = 9f;
        for (float t = 0f; t < until; t += Step)
        {
            if (!Night.Now.IsOpened(kind.Room)) judge.Invoke(Locks.Now, new object[] { new LockAsk { Room = room, Port = port }, body });
            await Next(body, stands, t < kind.Seconds);
            LockAct act = LockActs.Now.Of(which);
            // His own computer walks him there; the rooms have a measure of their own.
            stands.At = Vector3.MoveTowards(stands.At, door.At - Quaternion.Euler(0f, door.Turn, 0f) * Vector3.forward * (hung.transform.InverseTransformPoint(act.Place(walker)).z + 1.1f - from), 2.4f * Step);
            float done = Locks.Now.State.Works[which].Done;
            Transform thing = Bags.Now.InHand(body);
            (float deep, string what, float behind) = Depth(walker);
            if (t > 0.5f && t < until - 0.8f)
            {
                if (deep > deepest) (deepest, where) = (deep, $"{what} at {t:0.0}");
                back = Mathf.Max(back, behind);
            }
            Pose sight = body == Crew.Now.Me ? new Pose(Crew.Now.Mine.Eye.position, Crew.Now.Mine.Eye.rotation) : act.Sight(walker);
            eyeNear = Mathf.Min(eyeNear, hung.transform.InverseTransformPoint(sight.position).z);
            for (int i = 0; i < 2; i++)
            {
                Walker.Limb arm = walker.Arms[i];
                float angle = Wrist.Bend(arm.End.rotation, (arm.End.position - arm.Lower.position).normalized).magnitude;
                if (angle > worst) (worst, when) = (angle, $"{(i == 0 ? "left" : "right")} at {done:0.0}");
                nearest = Mathf.Min(nearest, (arm.End.position + arm.End.rotation * walker.GripOf(i) - sight.position).magnitude);
            }
            if (thing != null && t > 1f && t < kind.Seconds)
            {
                // The hands and the bar, and what of the tool is behind the front of the door.
                if (which == 2)
                    foreach ((int i, float z) in new[] { (0, -0.16f), (1, -0.305f) })
                        off = Mathf.Max(off, (walker.Arms[i].End.position + walker.Arms[i].End.rotation * walker.GripOf(i) - thing.TransformPoint(0f, 0.0118f, z)).magnitude);
                else off = Mathf.Max(off, Mathf.Abs(hung.transform.InverseTransformPoint(thing.TransformPoint(0f, 0.264f, 0.2275f)).x));
                foreach (MeshFilter part in thing.GetComponentsInChildren<MeshFilter>())
                    foreach (Vector3 point in part.sharedMesh.vertices) clips = Mathf.Max(clips, -hung.transform.InverseTransformPoint(part.transform.TransformPoint(point)).z);
            }
            Vector3 him = Crew.Now.Bodies[body].transform.position;
            float floor = Physics.Raycast(him + Vector3.up * 0.6f, Vector3.down, out RaycastHit hit, 5f, ~0, QueryTriggerInteraction.Ignore) && hit.collider.gameObject != Crew.Now.Bodies[body].gameObject ? hit.point.y : door.At.y;
            var low = Low(walker, floor);
            if (low.sole < sole) (sole, sunk) = (low.sole, $"{t:0.0}");
            (knee, floats) = (Mathf.Min(knee, low.knee), Mathf.Max(floats, low.floats));
            if (t >= shot) heights += $" {(him.y - floor) * 100f:0}/{low.sole * 100f:0.0}/{walker.Body.position.y - floor:0.00}";
            if (t < shot) continue;
            shot += Every;
            Picture(walker, hung, sight, $"{kind.Tool}_{walker.Who}_{t:00.0}");
        }
        said.Add($"{kind.Tool,-8} {walker.Who,-8} arm {deepest * 100f:0.0} cm in the trunk ({where}), elbow or hand {back * 100f:0} cm behind the spine, eye {eyeNear * 100f:0} cm from the door, wrist {worst:0} ({when}), hand or mouth off {off * 100f:0.0} cm, a hand {nearest * 100f:0} cm from the eye, tool {clips * 100f:0.0} cm into the door, opened {Night.Now.IsOpened(kind.Room)}");
        said.Add($"    soles {sole * 100f:0.0} cm above the floor at the lowest ({sunk}), at most {floats * 100f:0.0} with both, knees {knee * 100f:0}; player/sole/hips{heights}");
        // Until the pieces lie no more.
        for (float t = 0f; t < 2.4f; t += Step) await Next(body, stands, false);
        Night.Now.State.Opened = before;
        if (body == Crew.Now.Me) return;
        Of<List<int>>(Crew.Now, "playing").Remove(body);
        Crew.Now.Bodies[body].gameObject.SetActive(false);
    }

    // The others, as if each played on another computer; the own one as if the key is down.
    static async Task Next(int body, RoomSpot at, bool works)
    {
        if (body == Crew.Now.Me) typeof(Player).GetField("isWorking", Hidden).SetValue(Crew.Now.Mine, works);
        else
        {
            var playing = Of<List<int>>(Crew.Now, "playing");
            if (!playing.Contains(body)) playing.Add(body);
            Crew.Now.Bodies[body].gameObject.SetActive(true);
            Crew.Now.Hear((ulong)(990 + body), body, new Moved { At = Time.unscaledTime, Scene = Crew.Now.gameObject.scene.buildIndex, Room = at.Room, Body = new BodyState { Place = at.At, Turn = at.Turn, Up = -8f, Works = works }, Him = new RoomSpot(-1, Vector3.zero) });
        }
        Night.Now.State.Left = Mathf.Max(Night.Now.State.Left, 200f);
        await Awaitable.EndOfFrameAsync();
    }

    static void Picture(Walker walker, RoomLock hung, Pose eye, string name)
    {
        var camera = new GameObject("Shot").AddComponent<Camera>();
        camera.CopyFrom(Crew.Now.View);
        (camera.enabled, camera.nearClipPlane) = (false, 0.03f);
        Renderer[] head = walker.Head.GetComponentsInChildren<Renderer>().Where(r => r.enabled).ToArray();
        foreach (Renderer part in head) part.enabled = false;
        camera.transform.SetPositionAndRotation(eye.position, eye.rotation);
        Save(camera, name + "_own");
        foreach (Renderer part in head) part.enabled = true;
        Vector3 to = hung.transform.TransformPoint(0f, 0.9f, 0.6f), from = hung.transform.TransformPoint(-2.1f, 1.35f, 1.7f);
        camera.transform.SetPositionAndRotation(from, Quaternion.LookRotation(to - from));
        Save(camera, name + "_aside");
        Object.DestroyImmediate(camera.gameObject);
    }

    static void Save(Camera from, string name)
    {
        var target = RenderTexture.GetTemporary(960, 540, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        from.targetTexture = target;
        from.Render();
        RenderTexture.active = target;
        var image = new Texture2D(960, 540, TextureFormat.RGB24, false);
        image.ReadPixels(new Rect(0, 0, 960, 540), 0, 0);
        RenderTexture.active = null;
        from.targetTexture = null;
        RenderTexture.ReleaseTemporary(target);
        File.WriteAllBytes($"Temp/Shots/tool_{name}.png", image.EncodeToPNG());
        Object.DestroyImmediate(image);
    }
}
