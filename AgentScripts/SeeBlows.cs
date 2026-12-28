using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using UnityEngine;
using Object = UnityEngine.Object;

// Measures the ways to be killed (Blow*.cs) for clipping: every act, every body, free and against a wall. Centimetres in Temp/Shots/blows.txt, pictures in Temp/Shots/blow_*.png.
// bash AgentScripts/trial.sh Night SeeBlows SeeBlows.Run "[280]" 320
public static class SeeBlows
{
    const string Log = "Temp/Shots/blows.txt";
    const BindingFlags Any = BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
    const float Step = 0.1f, Told = 0.02f;
    const int Wide = 480, High = 300;

    static readonly string[] Names = { "Fist", "Throat", "Floor", "Bite", "Throw", "Dark", "Hook" };
    static readonly string[] Parts = { "hand L", "hand R", "fore L", "fore R", "upper", "head", "body", "legs" };
    static readonly Speaker[] Victims = { Speaker.Nerd, Speaker.Driver, Speaker.Bro, Speaker.Tourist };
    static readonly string[] Places = { "free", "wall", "door" };

    // Of the bodies, see Girth: the head, how high it is above the neck, and the arm at the shoulder and the wrist.
    static readonly Dictionary<Speaker, float[]> sizes = new Dictionary<Speaker, float[]>
    {
        [Speaker.Nerd] = new[] { 0.16f, 0.2f, 0.045f, 0.035f, 0.09f, 0.055f }, [Speaker.Driver] = new[] { 0.16f, 0.17f, 0.065f, 0.042f, 0.14f, 0.09f },
        [Speaker.Bro] = new[] { 0.13f, 0.16f, 0.085f, 0.045f, 0.12f, 0.05f }, [Speaker.Tourist] = new[] { 0.16f, 0.16f, 0.05f, 0.036f, 0.12f, 0.055f },
    };

    static readonly RaycastHit[] hits = new RaycastHit[32];
    static StreamWriter log;

    class Worst
    {
        public float Much, When;
        public void Add(float much, float t) { if (much > Much) (Much, When) = (much, t); }
        public override string ToString() => Much < Told ? "    -    " : $"{Much * 100f,4:0}@{When:0.00}";
    }

    class Case
    {
        public int How;
        public Speaker Who;
        public string Place;
        // Stood and Him: where they were before it began.
        public RoomSpot At, Stood, Him;
        public Hook Hook;
        public bool HasRoom;
        public readonly Worst[] Into = Parts.Select(_ => new Worst()).ToArray();
        public readonly Worst Self = new Worst(), Below = new Worst(), HisBelow = new Worst(), Wall = new Worst(), HisWall = new Worst(), Floats = new Worst();
        public float Wrist, WristAt, HisWrist, HisWristAt, Neck, NeckAt, Slides, HisSlides, Lies;
        public Worst Most => Into.Append(Self).Append(Below).Append(Wall).Append(HisWall).OrderByDescending(w => w.Much).First();
    }

    static T Of<T>(object from, string name) => (T)(from.GetType().GetField(name, Any) ?? throw new Exception($"no {name} in {from.GetType().Name}")).GetValue(from);

    public static async Task<string> Run(float seconds)
    {
        Directory.CreateDirectory("Temp/Shots");
        foreach (string old in Directory.GetFiles("Temp/Shots", "blow_*.png")) File.Delete(old);
        float end = Time.realtimeSinceStartup + seconds, loud = AudioListener.volume;
        AudioListener.volume = 0f;
        using (log = new StreamWriter(Log))
        {
            try
            {
                while (!NightHands.IsPlaying || LastBlow.Now == null) { await Task.Yield(); if (Time.realtimeSinceStartup > end) throw new TimeoutException("the game does not begin"); }
                Application.runInBackground = true;
                Hunter.Now.enabled = false;
                await Task.Yield();
                await Measure(end);
            }
            catch (Exception e) { log.WriteLine("STOPPED " + e); }
        }
        AudioListener.volume = loud;
        return "\n" + File.ReadAllText(Log);
    }

    static async Task Measure(float end)
    {
        log.WriteLine($"cm deep @ second. Not counted: what goes in on purpose after the hit. 'below': under the floor. 'wrist', 'neck': most degrees. 'slides': cm a foot moves over the floor. 'lies': lowest point above the floor at the end.");
        log.WriteLine($"{"",-26}{string.Join(" ", Parts.Select(p => $"{p,-9}"))} {"himself",-9} {"below",-9} {"he below",-9} {"wall",-9} {"he wall",-9} {"he floats",-9} wrist     his wrist neck      slides his lies");
        for (int how = 0; how < Names.Length; how++)
        {
            var cases = new List<Case>();
            foreach (string place in Places)
                foreach (Speaker who in Victims)
                {
                    if (Time.realtimeSinceStartup > end) throw new TimeoutException("out of time");
                    Case one = Make(how, who, place);
                    using (var play = new Play(one)) for (float t = 0f; t <= play.Act.Length; t += Step) play.Measure(t);
                    cases.Add(one);
                    log.WriteLine(Line(one));
                    await Task.Yield();
                }
            // The three worst: from the side of the demon's right hand, from the eyes, and as the camera of the blow has it.
            var pictures = new List<Texture2D>();
            foreach (Case one in cases.OrderByDescending(c => c.Most.Much).Take(3))
            {
                log.WriteLine($"  picture: {one.Who} {one.Place} at {one.Most.When:0.00}");
                using (var play = new Play(one)) pictures.AddRange(play.See(one.Most.When));
                await Task.Yield();
            }
            Sheet(pictures, 3, $"blow_{how}_{Names[how]}_worst");
            // The whole blow as whoever dies sees it, with a thin and a wide one.
            foreach (Speaker who in new[] { Speaker.Nerd, Speaker.Driver })
            {
                Case one = cases.First(c => c.Who == who);
                using (var play = new Play(one)) pictures.AddRange(play.Film(16));
                Sheet(pictures, 4, $"blow_{how}_{Names[how]}_{who}");
                using (var play = new Play(one)) pictures.AddRange(play.Side(16));
                Sheet(pictures, 4, $"blow_{how}_{Names[how]}_{who}_side");
                await Task.Yield();
            }
            log.Flush();
        }
    }

    static string Line(Case c)
    {
        string Deg(float much, float t) => $"{much,3:0}@{t:0.00}";
        return $"{Names[c.How],-7}{c.Who,-8}{c.Place,-5}{(c.HasRoom ? "  " : "! ")}{(c.At.At - c.Stood.At).magnitude,3:0.0} {string.Join(" ", c.Into.Select(w => $"{w,-9}"))} {c.Self,-9} {c.Below,-9} {c.HisBelow,-9} {c.Wall,-9} {c.HisWall,-9} {c.Floats,-9} {Deg(c.Wrist, c.WristAt),-9} {Deg(c.HisWrist, c.HisWristAt),-9} {Deg(c.Neck, c.NeckAt),-9} {c.Slides * 100f,4:0}  {c.HisSlides * 100f,4:0} {c.Lies * 100f,4:0}";
    }

    // ---- Where

    static Case Make(int how, Speaker who, string place)
    {
        var one = new Case { How = how, Who = who, Place = place };
        if (how == BlowAct.Hook)
        {
            Hook[] hooks = NightTied.Now.Hooks.Where(h => !h.IsCross).ToArray();
            one.Hook = hooks[Array.IndexOf(Places, place) * (hooks.Length - 1) / 2];
            Transform room = House.Now.Rooms[one.Hook.Room].transform;
            one.At = new RoomSpot(one.Hook.Room, room.InverseTransformPoint(one.Hook.transform.position), Mathf.DeltaAngle(room.eulerAngles.y, one.Hook.transform.eulerAngles.y));
            (one.HasRoom, one.Stood, one.Him) = (true, one.At, one.At);
            return one;
        }
        RoomSpot body = Spot(place), him = new RoomSpot(body.Room, body.At + Quaternion.Euler(0f, body.Turn, 0f) * Vector3.forward * 1.1f, body.Turn + 180f);
        MethodInfo find = typeof(LastBlow).GetMethod("FindStage", Any) ?? throw new Exception("no FindStage");
        object[] with = { Sized(how, who), body, him, false };
        one.At = (RoomSpot)find.Invoke(null, with);
        (one.Stood, one.Him) = (body, him);
        one.HasRoom = (bool)with[3];
        return one;
    }

    // The repaired acts keep their distance by his belly; the ones before that do not have it.
    static BlowAct Sized(int how, Speaker who)
    {
        BlowAct act = BlowAct.Of(how);
        Walker body = Crew.Now.Bodies[(int)who].GetComponentInChildren<Walker>(true);
        typeof(BlowAct).GetField("Belly")?.SetValue(act, Enumerable.Range(-2, 14).Max(i => Girth.Front(body, i * 0.06f, 0f)));
        return act;
    }

    static readonly Dictionary<string, RoomSpot> spots = new Dictionary<string, RoomSpot>();

    // In the hall: in the open, as close to a wall as somebody can stand with his back to it, and just inside a door.
    static RoomSpot Spot(string place)
    {
        if (spots.TryGetValue(place, out RoomSpot known)) return known;
        NpcGround ground = House.Now.Ground(NightRing.Hall);
        Bounds room = House.Now.Rooms[NightRing.Hall].Bounds;
        RoomSpot best = default;
        float worth = float.NegativeInfinity;
        if (place == "door") best = new RoomSpot(NightRing.Hall, ground.Ports[0] - ground.PortsOut[0].normalized * 0.7f, Quaternion.LookRotation(-ground.PortsOut[0]).eulerAngles.y);
        else
            for (float x = room.min.x; x < room.max.x; x += 0.25f)
                for (float z = room.min.z; z < room.max.z; z += 0.25f)
                {
                    if (!ground.Stands(new Vector3(x, 0f, z), 0.3f, out Vector3 floor) || Mathf.Abs(floor.y) > 0.1f) continue;
                    float wide = ground.Room(floor), now = place == "free" ? wide : ground.Stands(floor, 0.42f, out _) ? -9f : wide;
                    if (now <= worth) continue;
                    float turn = 0f, nearest = float.PositiveInfinity;
                    Vector3 eye = House.Now.Rooms[NightRing.Hall].transform.TransformPoint(floor) + Vector3.up;
                    for (int i = 0; i < 24; i++) if (Free(eye, eye + Quaternion.Euler(0f, i * 15f, 0f) * Vector3.forward * 3f, out float far) && far < nearest) (nearest, turn) = (far, i * 15f);
                    if (place == "wall" && nearest > 0.6f) continue;
                    (worth, best) = (now, new RoomSpot(NightRing.Hall, floor, turn + 180f - House.Now.Rooms[NightRing.Hall].transform.eulerAngles.y));
                }
        return spots[place] = best;
    }

    // True when something solid is in between; far is how far it is.
    static bool Free(Vector3 from, Vector3 to, out float far)
    {
        float all = far = (to - from).magnitude;
        if (all < 0.01f) return false;
        int count = Physics.RaycastNonAlloc(from, (to - from) / all, hits, all, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < count; i++) if (!(hits[i].collider is CharacterController)) far = Mathf.Min(far, hits[i].distance);
        return far < all;
    }

    // ---- One blow

    class Play : IDisposable
    {
        public readonly BlowAct Act;
        readonly Case one;
        readonly GameObject own;
        readonly DemonLook look;
        readonly Walker him, demon;
        readonly GameObject body;
        readonly bool wasActive;
        readonly Room room;
        readonly bool wasShown;
        readonly MeshFilter[] skins;
        readonly Vector3[][] points;
        readonly int[] parts;
        readonly float[] size;
        readonly Vector3[] feet = new Vector3[2], hisFeet = new Vector3[2];
        float last = -1f;

        public Play(Case one)
        {
            this.one = one;
            size = sizes[one.Who];
            body = Crew.Now.Bodies[(int)one.Who].gameObject;
            wasActive = body.activeSelf;
            body.SetActive(true);
            him = body.GetComponentInChildren<Walker>(true);
            room = House.Now.Rooms[one.At.Room];
            wasShown = room.IsShown;
            room.Show(true);
            own = new GameObject("See blows");
            Act = Sized(one.How, one.Who);
            Act.Stage = new BlowStage();
            Act.Stage.Put(one.At);
            Vector3 floor = Act.Stage.Origin;
            if (Act is BlowHook hook)
            {
                hook.Hangs = one.Hook;
                var hangs = new Stance();
                TiedBody.Hang(hangs, him, new TiedBody.Effort { Ankle = one.Hook.Ring.position, Floor = floor.y, Faces = Quaternion.Euler(0f, one.Hook.Top.eulerAngles.y, 0f), Sways = Quaternion.identity });
                hangs.Put(him);
            }
            else
            {
                Vector3 stood = House.Now.World(one.Stood);
                Quaternion looked = room.transform.rotation * Quaternion.Euler(0f, one.Stood.Turn, 0f);
                him.Stand(stood, looked, stood + looked * new Vector3(him.Apart(0), 0f, 0f), stood + looked * new Vector3(him.Apart(1), 0f, 0f), Quaternion.identity);
                for (int i = 0; i < 2; i++) him.Hand(i, him.Hanging(i));
            }
            Act.Him = new BlowBody(him, body.GetComponentInChildren<Face>(true));
            look = Object.Instantiate(Of<DemonLook>(LastBlow.Now, "mould"), own.transform);
            demon = look.Walker;
            Act.Demon = new BlowDemon(look);
            (Act.On, Act.IsFromBelow, Act.Starts) = (own.transform, one.How >= BlowAct.Dark, one.How == BlowAct.Hook || Act.Him.IsFar(floor) ? Act.Stands : Act.Stage.In(House.Now.World(one.Him)));
            House.Mark(him, -1);
            foreach (Renderer part in body.GetComponentsInChildren<Renderer>(true)) part.forceRenderingOff = false;
            foreach (Renderer part in him.Head.GetComponentsInChildren<Renderer>(true)) if (part.name != "Shadow") (part.enabled, part.shadowCastingMode) = (true, UnityEngine.Rendering.ShadowCastingMode.On);
            skins = him.GetComponentsInChildren<MeshFilter>(true).Where(f => f.name != "Shadow" && f.name != "Fist" && f.sharedMesh != null && f.sharedMesh.isReadable && !IsUnder(f.transform, "Fist")).ToArray();
            points = skins.Select(f => Few(f.sharedMesh.vertices, 120)).ToArray();
            parts = look.Parts.Select(p => PartOf(p.Filter.transform)).ToArray();
        }

        static bool IsUnder(Transform thing, string name)
        {
            for (; thing != null; thing = thing.parent) if (thing.name == name) return true;
            return false;
        }

        static Vector3[] Few(Vector3[] all, int most)
        {
            int step = Mathf.Max(1, all.Length / most);
            return all.Where((_, i) => i % step == 0).ToArray();
        }

        int PartOf(Transform thing)
        {
            for (int i = 0; i < 2; i++)
            {
                if (thing.IsChildOf(demon.Arms[i].End)) return i;
                if (thing.IsChildOf(demon.Arms[i].Lower)) return 2 + i;
                if (thing.IsChildOf(demon.Arms[i].Upper)) return 4;
                if (thing.IsChildOf(demon.Legs[i].Upper)) return 7;
            }
            return thing.IsChildOf(demon.Head) ? 5 : 6;
        }

        // From the last moment on in small steps, because some of it goes by the frame before.
        void Pose(float t)
        {
            (Act.Demon.Danger, Act.Demon.Delta, Act.Demon.Blood) = (Mathf.Lerp(0.5f, 1f, t / 0.4f), last < 0f ? 0f : t - last, 1f);
            Act.Pose(t);
            Act.Him.Put(t);
            last = t;
        }

        // Going in on purpose.
        bool IsMeant(int part, float t)
        {
            // In the throw he falls onto the claw, and that takes longer than a blow.
            if (t < Act.Hits - (one.How == 4 ? 0.25f : 0.12f)) return false;
            if (one.How == 3) return part == 5;
            if (one.How == BlowAct.Hook) return part == 0 || part == 2;
            return one.How != 2 && (part == 1 || part == 3);
        }

        // How deep a point is in him, by his girth.
        float Depth(Vector3 at, bool hasTrunk, bool hasHead, bool hasLegs, bool hasArms)
        {
            float most = 0f;
            if (hasTrunk)
            {
                Vector3 p = him.Body.InverseTransformPoint(at);
                if (p.y > -0.1f && p.y < him.Head.localPosition.y - 0.05f)
                {
                    float wide = Girth.Side(him, p.y), deep = p.z > 0f ? Girth.Front(him, p.y, 0f) : Girth.Back(him), r = Mathf.Sqrt(p.x * p.x / (wide * wide) + p.z * p.z / (deep * deep));
                    if (r < 1f) most = (1f - r) * Mathf.Min(wide, deep);
                }
            }
            if (hasHead)
            {
                most = Mathf.Max(most, size[0] - (at - him.Head.position - him.Head.up * size[1]).magnitude);
                // His neck.
                most = Mathf.Max(most, Bone(at, him.Head.position - him.Head.up * 0.06f, him.Head.position + him.Head.up * 0.05f, 0.06f, 0.06f));
            }
            for (int i = 0; i < 2; i++)
            {
                if (hasLegs) most = Mathf.Max(most, Bone(at, him.Legs[i].Upper.position, him.Legs[i].Lower.position, size[4], size[5]), Bone(at, him.Legs[i].Lower.position, him.Legs[i].End.position, size[5], 0.05f));
                if (hasArms) most = Mathf.Max(most, Bone(at, him.Arms[i].Upper.position, him.Arms[i].Lower.position, size[2], size[2]), Bone(at, him.Arms[i].Lower.position, him.Arms[i].End.position, size[2] * 0.8f, size[3]));
            }
            return most;
        }

        static float Bone(Vector3 at, Vector3 from, Vector3 to, float thick, float thin)
        {
            float along = Mathf.Clamp01(Vector3.Dot(at - from, to - from) / (to - from).sqrMagnitude);
            return Mathf.Lerp(thick, thin, along) - (at - Vector3.Lerp(from, to, along)).magnitude;
        }

        public void Measure(float t)
        {
            Pose(t);
            float floor = Act.Stage.Origin.y;
            bool isRisen = !Act.IsFromBelow || t > 0.75f, isSunk = one.How == 2 && t > 1.1f && t < Act.Falls;
            float lowest = float.PositiveInfinity;
            for (int k = 0; k < look.Parts.Length; k++)
            {
                Transform on = look.Parts[k].Filter.transform;
                bool isMeant = IsMeant(parts[k], t);
                int count = look.Parts[k].Shut[0].vertexCount, step = Mathf.Max(1, count / 160);
                for (int i = 0; i < count; i += step)
                {
                    Vector3 at = on.TransformPoint(look.Parts[k].At(i));
                    lowest = Mathf.Min(lowest, at.y - floor);
                    if (!isMeant && (at - him.Body.position).sqrMagnitude < 2.5f) one.Into[parts[k]].Add(Depth(at, true, true, true, true), t);
                }
            }
            if (isRisen && !(one.How == 2 && t > 3f)) one.HisBelow.Add(-lowest - 0.01f, t);
            if (isRisen) one.Floats.Add(lowest, t);

            float low = float.PositiveInfinity;
            for (int k = 0; k < skins.Length; k++) if (skins[k].gameObject.activeInHierarchy) foreach (Vector3 point in points[k]) low = Mathf.Min(low, skins[k].transform.TransformPoint(point).y - floor);
            if (!isSunk) one.Below.Add(-low - 0.01f, t);
            one.Lies = low;

            // Of his own arms: the elbow, the middle of the lower arm, the wrist and the middle of the hand.
            for (int i = 0; i < 2; i++)
            {
                Walker.Limb arm = him.Arms[i];
                Vector3 hand = arm.End.TransformPoint(0f, -0.08f, 0f);
                foreach ((Vector3 at, float thick) in new[] { (arm.Lower.position, size[2] * 0.6f), ((arm.Lower.position + arm.End.position) / 2f, size[3] * 0.8f), (arm.End.position, size[3] * 0.8f), (hand, 0.022f) })
                    if (Depth(at, true, true, true, false) is float deep && deep > 0f) one.Self.Add(deep + thick, t);
                float bent = Vector3.Angle(arm.End.position - arm.Lower.position, -arm.End.up), his = Vector3.Angle(demon.Arms[i].End.position - demon.Arms[i].Lower.position, -demon.Arms[i].End.up);
                if (bent > one.Wrist) (one.Wrist, one.WristAt) = (bent, t);
                if (his > one.HisWrist) (one.HisWrist, one.HisWristAt) = (his, t);
                // On the floor and still moving.
                Slide(feet, i, him.Legs[i].End.position, floor, !isSunk && t < Act.Hits, ref one.Slides);
                Slide(hisFeet, i, demon.Legs[i].End.position, floor, t > 0.65f, ref one.HisSlides);
            }
            float neck = Quaternion.Angle(him.Body.rotation, him.Head.rotation);
            if (neck > one.Neck) (one.Neck, one.NeckAt) = (neck, t);

            if (!isSunk) Walls(one.Wall, him, him.Body.TransformPoint(0f, 0.25f, 0f), 0.16f, t);
            if (isRisen) Walls(one.HisWall, demon, demon.transform.position + Vector3.up * 1.2f, 0.34f, t);
            // Of the two one can stand on the other side of a wall.
            if (isRisen && !isSunk && Free(Act.Stage.Origin + Vector3.up * 1.2f, demon.transform.position + Vector3.up * 1.2f, out float far)) one.HisWall.Add((demon.transform.position - Act.Stage.Origin).magnitude - far, t);
        }

        static void Slide(Vector3[] was, int i, Vector3 foot, float floor, bool counts, ref float all)
        {
            bool isDown = foot.y - floor < 0.13f;
            if (counts && isDown && was[i] != Vector3.zero) all += new Vector2(foot.x - was[i].x, foot.z - was[i].z).magnitude;
            was[i] = isDown ? foot : Vector3.zero;
        }

        static void Walls(Worst to, Walker who, Vector3 middle, float hand, float t)
        {
            var ends = new List<Vector3> { who.Head.TransformPoint(0f, 0.3f, 0f), who.Head.TransformPoint(0f, 0.15f, 0.14f), who.Head.TransformPoint(0f, 0.15f, -0.14f) };
            for (int i = 0; i < 2; i++) ends.AddRange(new[] { who.Arms[i].Lower.position, who.Arms[i].End.position, who.Arms[i].End.TransformPoint(0f, -hand, 0f), who.Legs[i].Lower.position, who.Legs[i].End.position + Vector3.up * 0.03f });
            foreach (Vector3 at in ends) if (Free(middle, at, out float far)) to.Add((at - middle).magnitude - far, t);
        }

        // ---- Pictures

        void Until(float t)
        {
            for (float s = Mathf.Max(0f, last); s < t; s += Step) Pose(s);
            Pose(t);
            Act.Demon.Light(Crew.Now.View.transform.position, Act.Him.FaceAt + Vector3.up * 0.4f, 1f);
        }

        public IEnumerable<Texture2D> See(float t)
        {
            Until(t);
            Vector3 middle = (Act.Him.ChestAt + demon.Head.position) / 2f;
            yield return Shot(middle + Act.Stage.Way(1.5f, 0.35f, 0.1f), middle, 58f, 0f, false);
            yield return Shot(Act.Him.Eye, Act.Film(t) is { IsOwn: true } own ? own.At : demon.Head.position, 68f, Act is BlowHook ? 180f : 0f, true);
            yield return FilmOf(t);
        }

        public IEnumerable<Texture2D> Film(int count)
        {
            for (int i = 0; i < count; i++)
            {
                float t = (i + 0.5f) * (Act.Length - 0.6f) / count;
                Until(t);
                yield return FilmOf(t);
            }
        }

        public IEnumerable<Texture2D> Side(int count)
        {
            for (int i = 0; i < count; i++)
            {
                Until((i + 0.5f) * (Act.Length - 0.6f) / count);
                yield return Shot(Act.Stage.At(2.7f, 1.35f, 0.25f), Act.Stage.At(0f, 1.15f, 0.25f), 60f, 0f, false);
            }
        }

        Texture2D FilmOf(float t)
        {
            BlowShot shot = Act.Film(t);
            return Shot(shot.IsOwn ? Act.Him.Eye : shot.Eye, shot.At, shot.View > 0f ? shot.View : 68f, shot.Tilt, shot.IsOwn);
        }

        Texture2D Shot(Vector3 from, Vector3 to, float zoom, float tilt, bool isOwn)
        {
            Renderer[] head = him.Head.GetComponentsInChildren<Renderer>(true);
            if (isOwn) foreach (Renderer part in head) part.forceRenderingOff = true;
            Texture2D picture = SeeBlows.Shot(from, Quaternion.LookRotation(to - from) * Quaternion.Euler(0f, 0f, tilt), zoom);
            if (isOwn) foreach (Renderer part in head) part.forceRenderingOff = false;
            return picture;
        }

        public void Dispose()
        {
            Object.DestroyImmediate(own);
            room.Show(wasShown);
            body.SetActive(wasActive);
        }
    }

    static Camera eye;

    static Texture2D Shot(Vector3 from, Quaternion turn, float zoom)
    {
        if (eye == null)
        {
            eye = new GameObject("Eye of the trial").AddComponent<Camera>();
            eye.CopyFrom(Crew.Now.View);
            (eye.enabled, eye.nearClipPlane) = (false, 0.03f);
            var made = new GameObject("Lamp of the trial").AddComponent<Light>();
            made.transform.SetParent(eye.transform, false);
            made.transform.localPosition = new Vector3(0.3f, 0.4f, 0f);
            (made.type, made.range, made.intensity, made.enabled) = (LightType.Point, 7f, 2.5f, false);
        }
        Light lamp = eye.GetComponentInChildren<Light>();
        (lamp.enabled, eye.fieldOfView) = (true, zoom);
        eye.transform.SetPositionAndRotation(from, turn);
        RenderTexture target = RenderTexture.GetTemporary(Wide, High, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        eye.targetTexture = target;
        eye.Render();
        (eye.targetTexture, RenderTexture.active, lamp.enabled) = (null, target, false);
        var copy = new Texture2D(Wide, High, TextureFormat.RGB24, false);
        copy.ReadPixels(new Rect(0, 0, Wide, High), 0, 0);
        RenderTexture.active = null;
        RenderTexture.ReleaseTemporary(target);
        return copy;
    }

    static void Sheet(List<Texture2D> pictures, int across, string name)
    {
        if (pictures.Count == 0) return;
        int rows = (pictures.Count + across - 1) / across;
        var all = new Texture2D(Wide * across, High * rows, TextureFormat.RGB24, false);
        for (int i = 0; i < pictures.Count; i++) all.SetPixels32(i % across * Wide, (rows - 1 - i / across) * High, Wide, High, pictures[i].GetPixels32());
        File.WriteAllBytes($"Temp/Shots/{name}.png", all.EncodeToPNG());
        foreach (Texture2D one in pictures) Object.Destroy(one);
        Object.Destroy(all);
        pictures.Clear();
    }
}
