// The poses, the places and the rules of the host who watches, in the rooms as they are in Castle.unity. Sim <world.txt> <out.json>
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;

public enum Speaker { Driver, Nerd, Tourist, Bro, Host, Guest, Gerald }
// As in StoryLinks with the block of FIXES.md.
public enum Gesture : byte { Folded, Point, Tie, Sit, SitOwn, Lean, PeepLeft, PeepRight, Hands, Lie, Soak, Back }
public static class Plan { public static float Slope(float z) => 0f; public static Vector3 Tread(Vector3 p) => p; public static float Over(float z) => 0f; public static float OnStairs(float z) => 0f; }
public class Walk { public float Speed, Stride, TurnsAround; public float Gone(float t) => 0f; public Vector3 At(float t) => default; }

class Box
{
    public string Name;
    public Vector3 X, Y, Z, Origin, Middle, Half;
    Vector3 In(Vector3 p) { p -= Origin; return new Vector3(Vector3.Dot(p, X) / X.sqrMagnitude, Vector3.Dot(p, Y) / Y.sqrMagnitude, Vector3.Dot(p, Z) / Z.sqrMagnitude) - Middle; }
    public float Ray(Vector3 a, Vector3 b)
    {
        Vector3 p = In(a), d = In(b) - p;
        float t0 = 0f, t1 = 1f;
        for (int k = 0; k < 3; k++)
        {
            if (Mathf.Abs(d[k]) < 1e-7f) { if (Mathf.Abs(p[k]) > Half[k]) return 2f; continue; }
            float u = (-Half[k] - p[k]) / d[k], v = (Half[k] - p[k]) / d[k];
            (t0, t1) = (Mathf.Max(t0, Mathf.Min(u, v)), Mathf.Min(t1, Mathf.Max(u, v)));
            if (t0 > t1) return 2f;
        }
        return t0 > 0f ? t0 : 2f;
    }
    // How far a point is outside, in metres.
    public float Off(Vector3 p)
    {
        Vector3 q = In(p), far = new Vector3(Mathf.Max(0f, Mathf.Abs(q.x) - Half.x) * X.magnitude, Mathf.Max(0f, Mathf.Abs(q.y) - Half.y) * Y.magnitude, Mathf.Max(0f, Mathf.Abs(q.z) - Half.z) * Z.magnitude);
        return far.magnitude;
    }
}

class Space
{
    public string Name;
    public readonly List<Box> Boxes = new List<Box>();
    public readonly Dictionary<string, (Vector3 at, Vector3 outward)> Ports = new Dictionary<string, (Vector3, Vector3)>();
    public readonly List<Vector3> Floor = new List<Vector3>();
    public readonly List<int[]> Next = new List<int[]>();

    public float Hit(Vector3 a, Vector3 b) { float best = 2f; foreach (Box box in Boxes) best = Mathf.Min(best, box.Ray(a, b)); return best; }
    // As in Sight.SeesFace.
    public bool IsClear(Vector3 a, Vector3 b) => Hit(a, Vector3.MoveTowards(b, a, 0.4f)) > 1f;
    public float? Ground(Vector3 at, float up, float down) { float t = Hit(at + Vector3.up * up, at - Vector3.up * down); return t > 1f ? (float?)null : at.y + up - t * (up + down); }
    public bool IsFree(Vector3 at, float radius) { foreach (float high in new[] { 0.5f, 0.9f, 1.3f }) foreach (Box box in Boxes) if (box.Off(at + Vector3.up * high) < radius) return false; return true; }

    // Everywhere somebody can walk to from the doors.
    public void Walkable()
    {
        const float step = 0.3f;
        var found = new Dictionary<(int, int, int), int>();
        var line = new Queue<(Vector3, (int, int, int))>();
        void Add(Vector3 at)
        {
            var key = (Mathf.RoundToInt(at.x / step), Mathf.RoundToInt(at.y / 0.6f), Mathf.RoundToInt(at.z / step));
            if (found.ContainsKey(key)) return;
            found[key] = Floor.Count;
            Floor.Add(at);
            line.Enqueue((at, key));
        }
        foreach (var (at, outward) in Ports.Values)
        {
            Vector3 inside = at - outward * 1.4f;
            inside = new Vector3(Mathf.RoundToInt(inside.x / step) * step, inside.y, Mathf.RoundToInt(inside.z / step) * step);
            if (Ground(inside, 0.6f, 0.6f) is float y) Add(new Vector3(inside.x, y, inside.z));
        }
        while (line.Count > 0)
        {
            (Vector3 at, _) = line.Dequeue();
            foreach ((int dx, int dz) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
            {
                var to = new Vector3(at.x + dx * step, at.y, at.z + dz * step);
                if (!(Ground(to, 0.55f, 0.6f) is float y) || y - at.y > 0.45f) continue;
                to.y = y;
                if (IsFree(to, 0.22f)) Add(to);
            }
        }
        for (int i = 0; i < Floor.Count; i++)
        {
            Vector3 at = Floor[i];
            Next.Add(Enumerable.Range(0, Floor.Count).Where(k => k != i && (Floor[k] - at).magnitude < step * 1.6f && Mathf.Abs(Floor[k].y - at.y) < 0.5f).ToArray());
        }
    }

    public List<Vector3> Way(Vector3 from, Vector3 to)
    {
        int Close(Vector3 p) => Enumerable.Range(0, Floor.Count).OrderBy(i => (Floor[i] - p).sqrMagnitude).First();
        int a = Close(from), b = Close(to);
        var before = new int[Floor.Count];
        Array.Fill(before, -1);
        var line = new Queue<int>();
        line.Enqueue(b);
        before[b] = b;
        while (line.Count > 0 && before[a] < 0) { int now = line.Dequeue(); foreach (int k in Next[now]) if (before[k] < 0) { before[k] = now; line.Enqueue(k); } }
        var way = new List<Vector3>();
        if (before[a] < 0) return way;
        for (int i = a; i != b; i = before[i]) way.Add(Floor[i]);
        way.Add(Floor[b]);
        return way;
    }
}

static class Sim
{
    static readonly CultureInfo C = CultureInfo.InvariantCulture;
    static readonly Dictionary<string, Space> spaces = new Dictionary<string, Space>();
    static readonly List<Transform> bones = new List<Transform>();
    static Walker walker;
    static readonly Quaternion[] hands = new Quaternion[2];

    static void Main(string[] args)
    {
        CultureInfo.CurrentCulture = C;
        Load(args[0]);
        foreach (Space space in spaces.Values) space.Walkable();
        var json = new StringBuilder("{\"spots\":[");
        int number = 0;
        foreach (HostSpot spot in HostSpots.All)
        {
            Space space = spaces[spot.Room];
            Vector3 face = spot.At + Quaternion.Euler(0f, spot.Turn, 0f) * HostPoses.FaceOf(spot.Pose);
            List<Vector3> far = space.Floor.Where(f => Flat(f - spot.At).magnitude > spot.Near && Mathf.Abs(f.y - spot.At.y) < 20f).ToList();
            // From where he is seen, by the boxes the game looks with.
            List<Vector3> sees = far.Where(f => space.IsClear(f + Vector3.up * 1.65f, face)).ToList();
            Vector3 eye = sees.Count > 0 ? sees.OrderBy(f => Mathf.Abs(Flat(f - spot.At).magnitude - spot.Near - 2.5f) + Vector3.Angle(Quaternion.Euler(0f, spot.Turn, 0f) * Vector3.forward, Flat(f - spot.At)) * 0.02f).First() + Vector3.up * 1.65f : face + Quaternion.Euler(0f, spot.Turn, 0f) * Vector3.forward * 4f;
            Pose(spot, eye);
            Vector3 real = (walker.Head.position + walker.Head.rotation * new Vector3(0f, 0.15f, 0.05f)) - face;
            string inside = string.Join(", ", space.Boxes.Where(b => b.Off(walker.Head.position + Vector3.up * 0.15f) < 0.1f || b.Off(walker.Body.position) < 0.1f).Select(b => b.Name).Distinct());
            float? floor = space.Ground(spot.At, 0.4f, 6f);
            Console.WriteLine($"{number,2} {spot.Room,-19}{spot.Pose,-10} walk {far.Count,4}, seen from {100f * sees.Count / Math.Max(1, far.Count),3:0}%  face off {real.magnitude:0.00}  floor {(floor == null ? "none" : (floor.Value - spot.At.y).ToString("0.00"))}  {(inside == "" ? "" : "TOUCHES " + inside)}");
            json.Append(number++ > 0 ? "," : "").Append($"{{\"room\":\"{spot.Room}\",\"pose\":\"{spot.Pose}\",\"at\":{J(spot.At)},\"turn\":{spot.Turn},\"eye\":{J(eye)},\"face\":{J(face)},\"near\":{spot.Near},\"sees\":[{string.Join(",", sees.Where((_, i) => i % Math.Max(1, sees.Count / 60) == 0).Select(J))}],\"bones\":[");
            json.Append(string.Join(",", bones.Select(b => $"[{J(b.position)},[{b.rotation.x},{b.rotation.y},{b.rotation.z},{b.rotation.w}],{J(b.lossyScale)}]"))).Append("]}");
        }
        File.WriteAllText(args[1], json.Append("]}").ToString());
        if (args.Length > 2 && args[2] != "0") Evenings(int.Parse(args[2]));
    }

    static string J(Vector3 v) => $"[{v.x},{v.y},{v.z}]";
    static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);

    static void Pose(HostSpot spot, Vector3 eye)
    {
        Quaternion heading = Quaternion.Euler(0f, spot.Turn, 0f);
        for (int i = 0; i < 2; i++) walker.Arms[i].End.localRotation = hands[i];
        walker.Stand(spot.At, heading, spot.At + heading * new Vector3(walker.Apart(0), 0f, 0f), spot.At + heading * new Vector3(walker.Apart(1), 0f, 0f), Quaternion.identity);
        // As in HostActor.
        for (int turn = 0; turn < 2; turn++)
        {
            Vector3 to = eye - walker.Head.position;
            float across = Mathf.Clamp(Mathf.DeltaAngle(spot.Turn, Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg), -62f, 62f);
            Vector3 ahead = Quaternion.Euler(0f, spot.Turn + across, 0f) * Vector3.forward * Flat(to).magnitude;
            Quaternion head = Quaternion.LookRotation(ahead + Vector3.up * to.y) * Quaternion.Euler(0f, 0f, 11f);
            if (HostPoses.IsOne(spot.Pose)) { HostPoses.Show(walker, spot.Pose, spot.At, spot.Turn, head); continue; }
            walker.Head.rotation = head;
            for (int i = 0; i < 2; i++) walker.Hand(i, walker.Body.TransformPoint(new Vector3((i == 0 ? -1f : 1f) * 0.034f, 0.25f, 0.25f)), 0.5f);
        }
    }

    static void Load(string file)
    {
        foreach (string line in File.ReadLines(file))
        {
            string[] p = line.Split('|');
            float F(int i) => float.Parse(p[i], C);
            Vector3 V(int i) => new Vector3(F(i), F(i + 1), F(i + 2));
            if (p[0] == "bone")
            {
                Transform bone = new GameObject(p[3]).transform;
                (bone.localPosition, bone.localRotation, bone.localScale) = (V(4), new Quaternion(F(7), F(8), F(9), F(10)), V(11));
                int up = int.Parse(p[2]);
                if (up >= 0) bone.SetParent(bones[up], false);
                bones.Add(bone);
                continue;
            }
            if (!spaces.TryGetValue(p[1], out Space space)) spaces[p[1]] = space = new Space { Name = p[1] };
            if (p[0] == "port") space.Ports[p[2].Replace("Door ", "")] = (V(3), V(6));
            else space.Boxes.Add(new Box { Name = p[2], X = V(3), Y = V(6), Z = V(9), Origin = V(12), Middle = V(15), Half = V(18) });
        }
        walker = bones[0].gameObject.AddComponent<Walker>();
        walker.Find(Speaker.Host, Walker.Hold.Side);
        for (int i = 0; i < 2; i++) hands[i] = walker.Arms[i].End.localRotation;
    }

    // ---- Whole evenings, with two who walk from door to door as people do: ahead, a look around now and then, and a stop.

    static void Evenings(int many)
    {
        var order = new[] { "Bedroom", "Arched corridor", "Hall", "Library", "Shrinking corridor", "BathHouse", "Clock room", "Portrait gallery", "Entrance corridor" };
        int all = 0, seen = 0, blinks = 0, twice = 0, near = 0;
        var gaps = new List<float>();
        List<int> counts = new List<int>(), clears = new List<int>();
        var firsts = new List<float>();
        var used = new int[HostSpots.All.Length];
        for (int seed = 0; seed < many; seed++)
        {
            var chance = new System.Random(seed);
            float R(float a, float b) => a + (b - a) * (float)chance.NextDouble();
            var heads = new (Vector3 at, float turn, float up)[2];
            string here = "Bedroom", next = null, wayIn = null;
            Vector3 eyeOf(int i) => heads[i].at + Vector3.up * 1.65f;
            bool Sees(int i, Space space, Vector3 place, float within)
            {
                Vector3 to = place - eyeOf(i);
                Vector3 ahead = Quaternion.Euler(0f, heads[i].turn, 0f) * Vector3.forward;
                return Vector3.Angle(ahead, to) < within && space.IsClear(eyeOf(i), place);
            }
            var watching = new Watching(seed, 0, spot => spot.Room == here || spot.Room == next ? new Watching.Place { At = spot.At, Turn = spot.Turn } : (Watching.Place?)null, (spot, place) =>
            {
                if (spot.Room == next) return new Watching.Look { IsHidden = true, Far = 30f, IsNextRoom = true };
                Space space = spaces[spot.Room];
                Vector3 face = place.At + Quaternion.Euler(0f, place.Turn, 0f) * HostPoses.FaceOf(spot.Pose);
                var sight = new Watching.Look { IsHidden = true, Far = 99f, Aside = 180f };
                for (int i = 0; i < 2; i++)
                {
                    sight.IsSeen |= Sees(i, space, face, 40f);
                    sight.IsHidden &= !Sees(i, space, face, 70f);
                    sight.Far = Mathf.Min(sight.Far, (place.At - heads[i].at).magnitude);
                    sight.Aside = Mathf.Min(sight.Aside, Vector3.Angle(Quaternion.Euler(0f, heads[i].turn, 0f) * Vector3.forward, Flat(face - heads[i].at)));
                }
                return sight;
            });
            float lastAt = 0f, t = 0f;
            int clear = 0;
            const float delta = 1f / 30f;
            int before = 0, at = 0;
            while (t < 150f)
            {
                Space space = spaces[here];
                var ports = space.Ports.Keys.Where(k => k != "Right").ToList();
                if (wayIn == null || !space.Ports.ContainsKey(wayIn)) wayIn = ports[chance.Next(ports.Count)];
                string wayOut = ports.Where(p => p != wayIn).ElementAt(chance.Next(ports.Count - 1));
                Vector3 from = here == "Bedroom" && t == 0f ? new Vector3(-1.8f, 0f, 0.4f) : space.Ports[wayIn].at - space.Ports[wayIn].outward * 1.4f, to = space.Ports[wayOut].at - space.Ports[wayOut].outward * 1.4f;
                // Not straight to the door: past something in the room first.
                List<Vector3> way = space.Way(from, space.Floor[chance.Next(space.Floor.Count)]);
                way.AddRange(space.Way(way.Count > 0 ? way[way.Count - 1] : from, to));
                if (way.Count == 0) { Console.WriteLine($"no way in {here} from {wayIn} to {wayOut}"); return; }
                float stop = 0f, lookUntil = 0f, aside = 0f, turn = heads[0].turn;
                for (int i = 0; i < way.Count && t < 150f; t += delta)
                {
                    if (stop > 0f) stop -= delta;
                    else if (R(0f, 1f) < delta / 9f) stop = R(0.8f, 3f);
                    if ((lookUntil -= delta) < 0f) (lookUntil, aside) = (R(0.6f, 2.5f), R(0f, 1f) < 0.45f ? 0f : R(-75f, 75f));
                    Vector3 step = Flat(way[Math.Min(way.Count - 1, i + 3)] - heads[0].at);
                    if (step.magnitude > 0.1f) turn = Mathf.Atan2(step.x, step.z) * Mathf.Rad2Deg;
                    Vector3 place = heads[0].at;
                    if (stop <= 0f)
                    {
                        place = (way[i] - place).magnitude > 3f ? way[i] : Vector3.MoveTowards(place, way[i], 2.7f * delta);
                        if ((place - way[i]).magnitude < 0.05f) i++;
                    }
                    heads[0] = (place, turn + Mathf.Clamp(Mathf.DeltaAngle(turn, heads[0].turn + Mathf.Clamp(Mathf.DeltaAngle(heads[0].turn, turn + aside), -200f * delta, 200f * delta)), -90f, 90f), 0f);
                    heads[1] = (way[Math.Max(0, i - 5)], turn + aside * -0.6f, 0f);
                    // The next door opens for the last two metres.
                    next = i > way.Count - 7 ? order[(at + 1) % order.Length] : null;
                    ulong had = watching.Used;
                    if (watching.Step(delta, stop <= 0f, true)) blinks++;
                    if (watching.Used != had)
                    {
                        int which = System.Numerics.BitOperations.TrailingZeroCount(watching.Used ^ had);
                        used[which]++;
                        if (HostSpots.All[which].IsClear) clear++;
                        firsts.Add(t);
                    }
                    if (watching.Times > before)
                    {
                        gaps.Add(t - lastAt);
                        (before, lastAt) = (watching.Times, t);
                    }
                }
                at++;
                (here, next) = (order[at % order.Length], null);
                wayIn = here == "Hall" ? "Left" : "Previous";
                heads[0].at = spaces[here].Ports[wayIn].at - spaces[here].Ports[wayIn].outward * 1.4f;
            }
            all += watching.Times;
            seen += watching.TimesSeen;
            counts.Add(watching.TimesSeen);
            clears.Add(clear);
        }
        Console.WriteLine($"Clear ones: {clears.Average():0.0}, at most {clears.Max()}. Evenings without anything seen: {100f * counts.Count(c => c == 0) / many:0}%. Never seen before {firsts.Min():0} s");
        gaps.Sort();
        Console.WriteLine($"{many} evenings of 150 s: he is there {(float)all / many:0.0} times, seen {(float)seen / many:0.0} times (from {counts.Min()} to {counts.Max()}), candles out {(float)blinks / many:0.0} times");
        Console.WriteLine($"Between two times: {gaps[gaps.Count / 10]:0} s (10%), {gaps[gaps.Count / 2]:0} s (half), {gaps[gaps.Count * 9 / 10]:0} s (90%)");
        Console.WriteLine("Seen where: " + string.Join("  ", used.Select((n, i) => $"{i}:{n}")));
    }
}
