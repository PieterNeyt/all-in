using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;
using UnityEngine;

public enum Speaker { Driver, Nerd, Tourist, Bro, Host }

// Two scripted players walk for a long time through a few rooms, and what the friends do is counted.
public static class NpcSim
{
    const float Delta = 1f / 60f;
    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
    static Vector3 Flat(Vector3 v) => V(v.x, 0f, v.z);

    class Plan
    {
        public string Name;
        public List<NpcBox> Boxes = new List<NpcBox>();
        public List<Vector3> Ports = new List<Vector3>(), Outs = new List<Vector3>();
        public List<(string kind, Vector3 at, Vector3 front)> Things = new List<(string, Vector3, Vector3)>();
        public void Box(float x, float y, float z, float wide, float high, float deep, float rx = 0f, float ry = 0f) => Boxes.Add(NpcBox.Of(V(x, y, z), V(wide, high, deep), V(rx, ry, 0f)));
        public void Port(Vector3 at, Vector3 to) { Ports.Add(at); Outs.Add(to); }
        public NpcRoomGround Make() => new NpcRoomGround(Name, Boxes, Ports.ToArray(), Outs.ToArray());
    }

    // An empty box of a room with a hole of 3 m at every port.
    static Plan Shell(string name, float wide, float deep, params (char side, float at)[] ports)
    {
        var plan = new Plan { Name = name };
        plan.Box(0f, -0.1f, 0f, wide, 0.2f, deep);
        foreach (char side in "NESW")
        {
            float length = side == 'N' || side == 'S' ? wide : deep, from = -length / 2f;
            void Wall(float a, float b)
            {
                if (b - a < 0.01f) return;
                float m = (a + b) / 2f, off = (side == 'N' || side == 'S' ? deep : wide) / 2f - 0.25f;
                if (side == 'N' || side == 'S') plan.Box(m, 2.5f, side == 'N' ? off : -off, b - a, 5f, 0.5f);
                else plan.Box(side == 'E' ? off : -off, 2.5f, m, 0.5f, 5f, b - a);
            }
            foreach ((char s, float at) in ports.Where(p => p.side == side).OrderBy(p => p.at))
            {
                Wall(from, at - 1.5f);
                from = at + 1.5f;
                plan.Port(side == 'N' ? V(at, 0f, deep / 2f) : side == 'S' ? V(at, 0f, -deep / 2f) : V(side == 'E' ? wide / 2f : -wide / 2f, 0f, at), side == 'N' ? Vector3.forward : side == 'S' ? Vector3.back : side == 'E' ? Vector3.right : Vector3.left);
            }
            Wall(from, length / 2f);
        }
        return plan;
    }

    // The real bedroom, read from its source, to see whether the grid copes with a room made by somebody else.
    static Plan Bedroom(string folder)
    {
        string text = File.ReadAllText(Path.Combine(folder, "../../../../Rooms/Bedroom.cs"));
        var known = Regex.Matches(text, @"(\w+) = (-?[\d.]+)f").GroupBy(m => m.Groups[1].Value).ToDictionary(g => g.Key, g => float.Parse(g.First().Groups[2].Value, System.Globalization.CultureInfo.InvariantCulture));
        float N(string s) => known.TryGetValue(s.Trim(), out float f) ? f : float.Parse(s.Trim().TrimEnd('f'), System.Globalization.CultureInfo.InvariantCulture);
        Vector3 P(string s) { string[] n = s.Split(','); return V(N(n[0]), N(n[1]), N(n[2])); }
        var plan = new Plan { Name = "Bedroom" };
        foreach (Match m in Regex.Matches(text, @"new Box\(""[^""]*"", new Vector3\(([^)]*)\), new Vector3\(([^)]*)\)(?:, new Vector3\(([^)]*)\))?\)")) plan.Boxes.Add(NpcBox.Of(P(m.Groups[1].Value), P(m.Groups[2].Value), m.Groups[3].Success ? P(m.Groups[3].Value) : Vector3.zero));
        foreach (Match m in Regex.Matches(text, @"new Port\(""\w+"", new Vector3\(([^)]*)\), (-?\d+)f\)"))
        {
            float turn = float.Parse(m.Groups[2].Value) * Mathf.Deg2Rad;
            plan.Port(P(m.Groups[1].Value), V(Mathf.Round(Mathf.Sin(turn)), 0f, Mathf.Round(Mathf.Cos(turn))));
        }
        return plan;
    }

    static readonly List<(NpcRoomGround ground, Plan plan, Vector3 at, float turn)> placed = new List<(NpcRoomGround, Plan, Vector3, float)>();

    static Vector3 Spin(Vector3 v, float degrees)
    {
        float s = Mathf.Sin(degrees * Mathf.Deg2Rad), c = Mathf.Cos(degrees * Mathf.Deg2Rad);
        return V(v.x * c + v.z * s, v.y, -v.x * s + v.z * c);
    }

    // Puts a room with its port against a port that is there already.
    static void Attach(Plan plan, int port, int to, int toPort)
    {
        NpcRoomGround ground = plan.Make();
        if (to < 0) { placed.Add((ground, plan, Vector3.zero, 0f)); return; }
        NpcRoomGround other = placed[to].ground;
        Vector3 want = -other.PortsOut[toPort], have = plan.Outs[port];
        float turn = (Mathf.Atan2(want.x, want.z) - Mathf.Atan2(have.x, have.z)) * Mathf.Rad2Deg;
        Vector3 at = other.Ports[toPort] - Spin(plan.Ports[port], turn);
        ground.Move(at, turn);
        placed.Add((ground, plan, at, turn));
    }

    static readonly string[] Triggers = "scared.armour scared.mirror scared.portrait play.squats play.lift play.pictures idle room.enter corridor.enter sound.knock sound.bang sound.scream sound.clock sound.stone host.near host.gone player.bump player.stare follow.lost mistake.back sit.down wall.after look".Split(' ');

    class LineFile { public List<Dictionary<string, JsonElement>> lines { get; set; } }

    static List<NpcLine> Lines(string folder, out string from)
    {
        var all = new List<NpcLine>();
        string path = Path.Combine(folder, "lines.json");
        from = File.Exists(path) ? "lines.json" : "made-up lines";
        if (File.Exists(path))
        {
            int key = 0;
            foreach (var entry in JsonSerializer.Deserialize<LineFile>(File.ReadAllText(path)).lines)
            {
                string S(string n) => entry.TryGetValue(n, out JsonElement e) ? e.GetString() ?? "" : "";
                var texts = new List<string> { S("text") };
                if (entry.TryGetValue("variants", out JsonElement v)) texts.AddRange(v.EnumerateArray().Select(x => x.GetString()));
                if (S("id").StartsWith("npc.")) for (int i = 0; i < texts.Count; i++) all.Add(new NpcLine { Key = key, Variant = i, Who = Enum.Parse<Speaker>(S("speaker")), Id = S("id"), Scene = S("scene"), Trigger = S("trigger"), Seconds = texts[i].Length / 19.5f });
                key++;
            }
            return all;
        }
        foreach (Speaker who in new[] { Speaker.Bro, Speaker.Tourist })
        {
            foreach (string t in Triggers) for (int i = 0; i < 3; i++) Add(t);
            for (int i = 0; i < 5; i++) Add("reply");
            foreach (string k in new[] { "portrait", "armour", "mirror", "clock", "heavy", "door" }) { Add("look." + k); Add("look." + k); Add("ahead." + k); }
            void Add(string t) => all.Add(new NpcLine { Key = all.Count, Who = who, Id = "npc." + t + "." + all.Count, Trigger = t, Seconds = 1.8f });
        }
        return all;
    }

    static NpcMap map;
    static int bad;

    static void Check(bool isGood, string what)
    {
        if (!isGood) bad++;
        Console.WriteLine((isGood ? "  ok   " : "  BAD  ") + what);
    }

    static void Settle(NpcPerson p, Vector3 step)
    {
        // Slides along walls like a CharacterController.
        foreach (Vector3 part in new[] { step, V(step.x, 0f, 0f), V(0f, 0f, step.z) })
            if (map.Stands(p.Place + part, 0.1f, out Vector3 floor)) { p.Place = floor; return; }
    }

    // A player who does not care about anybody: straight to random places, with stops, sudden turns and running.
    class Walker
    {
        public NpcPerson P;
        public System.Random R;
        public Walker Chained;
        readonly List<Vector3> way = new List<Vector3>();
        float rest, pace = 2.3f, view, thinks;
        Vector3 Somewhere()
        {
            while (true)
            {
                var room = placed[R.Next(placed.Count)];
                float x = (float)R.NextDouble() * 36f - 18f, z = (float)R.NextDouble() * 36f - 18f;
                if (room.ground.Stands(room.at + V(x, R.Next(2) * 1.5f, z), 0.5f, out Vector3 f)) return f;
            }
        }
        public void Send(Vector3 to) { map.Route(P.Place, to, way); rest = 0f; }
        public void Step()
        {
            Vector3 want = Vector3.zero;
            if (Chained != null)
            {
                if ((thinks -= Delta) < 0f) { thinks = 0.2f; if (!Chained.P.Behind(1.7f, out Vector3 t)) t = P.Place; way.Clear(); if (Flat(Chained.P.Place - P.Place).magnitude > 2f) map.Route(P.Place, t, way); }
                pace = 2.3f + Mathf.Max(0f, Flat(Chained.P.Place - P.Place).magnitude - 2f);
            }
            else if (way.Count == 0 && (rest -= Delta) < 0f)
            {
                map.Route(P.Place, Somewhere(), way);
                pace = R.NextDouble() < 0.25 ? 4.3f : 2.3f;
                rest = 4f + 26f * (float)R.NextDouble();
            }
            else if (way.Count > 0 && R.NextDouble() < 0.0012) way.Clear(); // changes their mind
            while (way.Count > 0 && Flat(way[0] - P.Place).magnitude < 0.2f) way.RemoveAt(0);
            if (way.Count > 0) want = Flat(way[0] - P.Place).normalized * pace;
            Settle(P, Vector3.ClampMagnitude(want, 5f) * Delta);
            if (want.magnitude > 0.1f) view = Mathf.MoveTowardsAngle(view, Mathf.Atan2(want.x, want.z) * Mathf.Rad2Deg, 300f * Delta);
            else if (R.NextDouble() < 0.004) view += (float)R.NextDouble() * 200f - 100f;
            (P.Turn, P.View) = (view, Spin(Vector3.forward, view));
            P.Eye = P.Place + Vector3.up * 1.6f;
        }
    }

    static bool Sees(NpcPerson p, Vector3 place) => Vector3.Angle(p.View, Flat(place - p.Place)) < 70f && (map.On(p.Place) == map.On(place) || Vector3.Distance(p.Place, place) < 14f);

    public static void Main(string[] args)
    {
        string folder = args[0];
        float minutes = args.Length > 1 ? float.Parse(args[1]) : 60f;

        // Bedroom - corridor - big hall with a slope to a platform - bent corridor - a small room. All turned by the ports.
        var watch = System.Diagnostics.Stopwatch.StartNew();
        Plan bed = Bedroom(folder);
        int nextPort = bed.Outs.FindIndex(o => o.x > 0.5f);
        Attach(bed, 0, -1, 0);
        Plan corridor = Shell("Corridor", 3.4f, 20f, ('N', 0f), ('S', 0f));
        Attach(corridor, 0, 0, nextPort);
        Plan hall = Shell("Hall", 32f, 18f, ('W', 0f), ('E', 5f), ('S', 4f));
        hall.Box(0f, 0.4f, 0f, 16f, 0.8f, 1.6f);
        for (int i = 0; i < 8; i++) hall.Box(-7f + i * 2f, 0.6f, 1.35f, 0.5f, 1.2f, 0.5f);
        hall.Box(-11f, 0.75f, 7f, 6f, 1.5f, 3f);
        hall.Box(-5.5f, 0.68f, 7f, 5.35f, 0.2f, 3f);
        hall.Boxes[hall.Boxes.Count - 1] = NpcBox.Of(V(-5.55f, 0.66f, 7f), V(5.2f, 0.2f, 3f), V(0f, 0f, -16.5f));
        hall.Things.AddRange(new[] { ("armour", V(-10f, 0f, -8.3f), Vector3.forward), ("armour", V(10f, 0f, -8.3f), Vector3.forward), ("portrait", V(0f, 0f, 8.45f), Vector3.back), ("mirror", V(6f, 0f, 8.45f), Vector3.back), ("clock", V(12f, 0f, 8.4f), Vector3.back), ("heavy", V(14.5f, 0f, -6f), Vector3.left), ("chair", V(-3f, 0f, -2.6f), Vector3.back), ("door", V(4f, 0f, -8.9f), Vector3.forward), ("desk", V(-14.4f, 0f, -4.6f), Vector3.right), ("desk", V(3f, 0f, 5.5f), Vector3.back), ("weight", V(8f, 0f, -4f), Vector3.back), ("table", V(0f, 0f, -1f), Vector3.back) });
        hall.Box(-14.9f, 0.5f, -4.6f, 1f, 1f, 2f);
        hall.Box(3f, 0.5f, 5.9f, 2f, 1f, 0.8f);
        hall.Box(14.9f, 0.5f, -6f, 0.8f, 1f, 1.2f);
        Attach(hall, 0, 1, 1);
        Plan bent = Shell("Bent", 14f, 14f, ('W', 5.2f), ('S', 5.2f));
        bent.Box(-2.3f, 2.5f, -2.1f, 11.4f, 5f, 9.8f);
        bent.Things.Add(("portrait", V(6.4f, 0f, 2f), Vector3.left));
        Attach(bent, 0, 2, 1);
        Plan small = Shell("Small", 9f, 8f, ('N', 0f));
        small.Things.Add(("mirror", V(-3.9f, 0f, 0f), Vector3.right));
        Attach(small, 0, 3, 1);
        Console.WriteLine($"Rooms made in {watch.ElapsedMilliseconds} ms");
        for (int i = 0; i < placed.Count; i++)
        {
            var here = placed[i].ground;
            Console.WriteLine($"{here.Name} at {placed[i].at} turn {placed[i].turn:F0}: " + string.Join(" | ", here.Ports.Select((p, k) => $"{p} out {here.PortsOut[k]}")));
        }

        {
            var probe = new NpcMap();
            foreach (var room in placed) probe.Rooms.Add(room.ground);
            for (int i = 0; i < placed.Count; i++) for (int j = 0; j < placed.Count; j++)
            {
                var w = new List<Vector3>();
                Vector3 p = placed[i].ground.Ports[0] - placed[i].ground.PortsOut[0] * 1.5f, q = placed[j].ground.Ports[0] - placed[j].ground.PortsOut[0] * 1.5f;
                Check(probe.On(p) == placed[i].ground && probe.Route(p, q, w), $"way from {placed[i].plan.Name} to {placed[j].plan.Name}: {w.Count} corners");
            }
        }
        // Floor, platform and the middle of the slope of the hall.
        foreach ((Vector3 at, float high) in new[] { (V(3f, 0f, -5f), 0f), (V(-11f, 1.5f, 7f), 1.5f), (V(-5.5f, 0.7f, 7f), 0.75f) })
        {
            Vector3 p = placed[2].at + Spin(at, placed[2].turn);
            Check(placed[2].ground.Stands(p, 0.3f, out Vector3 floor) && Mathf.Abs(floor.y - high) < 0.12f, $"floor at {floor.y:F2} where {high} is meant");
        }
        Check(!placed[2].ground.Stands(placed[2].at + V(0f, 0.8f, 0f), 0.1f, out _), "nobody stands on the table");
        var lines = Lines(folder, out string from);
        Console.WriteLine($"{lines.Count} ways to say something, from {from}\n");

        for (int seed = 1; seed <= 3; seed++) Play(seed, minutes, lines);
        Orders(lines);
        Asked(lines);
        Console.WriteLine(bad == 0 ? "\nAll good" : $"\n{bad} BAD");
    }

    static NpcWorld Make(int seed, List<NpcLine> lines, out Walker a, out Walker b)
    {
        var world = new NpcWorld(new NpcTalk(lines, seed));
        map = world.Map;
        foreach (var room in placed)
        {
            map.Rooms.Add(room.ground);
            foreach ((string kind, Vector3 at, Vector3 front) in room.plan.Things) world.Things.Add(new NpcThing { Kind = kind, Place = room.at + Spin(at, room.turn), Middle = room.at + Spin(at, room.turn) + Vector3.up * 1.6f, Front = Spin(front, room.turn), Room = room.ground });
        }
        Vector3 start = placed[2].at;
        a = new Walker { P = new NpcPerson { Who = Speaker.Nerd, IsPlayer = true, Place = start + V(0f, 0f, 0f) }, R = new System.Random(seed * 7) };
        b = new Walker { P = new NpcPerson { Who = Speaker.Driver, IsPlayer = true }, R = new System.Random(seed * 13), Chained = a };
        map.Stands(start + Spin(V(-3f, 0f, -5f), placed[2].turn), 0.4f, out a.P.Place);
        map.Stands(start + Spin(V(-1f, 0f, -5f), placed[2].turn), 0.4f, out b.P.Place);
        world.People.Add(a.P);
        world.People.Add(b.P);
        int k = 0;
        foreach (Speaker who in new[] { Speaker.Bro, Speaker.Tourist })
        {
            var person = new NpcPerson { Who = who };
            map.Stands(start + Spin(V(1f + k * 1.5f, 0f, -6f), placed[2].turn), 0.4f, out person.Place);
            person.Eye = person.Place + Vector3.up * 1.4f;
            world.People.Add(person);
            world.Friends.Add(new NpcMind(world, person, who == Speaker.Bro ? NpcNature.Bro : NpcNature.Tourist, seed * 100 + k++));
        }
        (Walker one, Walker two) = (a, b);
        world.IsSeen = place => Sees(one.P, place) || Sees(two.P, place);
        return world;
    }

    static void Move(NpcMind friend)
    {
        NpcPerson me = friend.Me;
        if (friend.PutAt is Vector3 there) { me.Place = there; friend.PutAt = null; }
        else if (friend.Glides) me.Place += friend.Velocity * Delta;
        else Settle(me, friend.Velocity * Delta);
        me.Turn = friend.Turn;
        me.Eye = me.Place + Vector3.up * 1.4f;
        me.View = Spin(Vector3.forward, me.Turn);
    }

    static void Play(int seed, float minutes, List<NpcLine> lines)
    {
        NpcWorld world = Make(seed, lines, out Walker a, out Walker b);
        var said = new List<(float at, NpcLine line)>();
        world.Talk.Said += line => said.Add((world.Time, line));
        var doings = new Dictionary<string, float>();
        var acts = new Dictionary<NpcAct, int>();
        var before = new NpcAct[2];
        var beforeDoing = new NpcDoing[2];
        float[] inDoor = new float[2];
        float far = 0f, near = 0f, pushed = 0f, worstDoor = 0f, spinning = 0f, total = 0f, off = 0f, longestFar = 0f, touching = 0f;
        float[] farSince = new float[2];
        var looks = new List<float>();
        var lookOf = new[] { Vector3.forward, Vector3.forward };
        var lookSince = new float[2];
        float beyond = 0f, away = 0f, still = 0f;
        var began = new List<(int who, NpcAct act, float at)>();
        var ended = new List<float>();
        float through = 0f, duringWords = 0f;
        int puts = 0, seenPuts = 0, mistakes = 0;

        var watch = System.Diagnostics.Stopwatch.StartNew();
        var noise = new System.Random(seed);
        var visited = new int[2];
        var lastRoom = new NpcGround[] { map.On(a.P.Place), map.On(a.P.Place) };
        for (int i = 0; i < minutes * 60f / Delta; i++)
        {
            a.Step();
            b.Step();
            if (noise.NextDouble() < Delta / 70f) world.Hear(new[] { "knock", "bang", "clock", "stone", "scream" }[noise.Next(5)], a.P.Place + V((float)noise.NextDouble() * 20f - 10f, 1f, (float)noise.NextDouble() * 20f - 10f), (float)noise.NextDouble());
            world.Step(Delta);
            for (int k = 0; k < 2; k++)
            {
                NpcMind friend = world.Friends[k];
                if (friend.PutAt is Vector3 there)
                {
                    puts++;
                    if (world.IsSeen(there) || world.IsSeen(friend.Me.Place) || Flat(there - a.P.Place).magnitude < 4f || Flat(there - b.P.Place).magnitude < 4f) seenPuts++;
                }
                Move(friend);
                total += Delta;
                string name = friend.Doing.ToString();
                doings[name] = doings.TryGetValue(name, out float t) ? t + Delta : Delta;
                if (friend.Act != before[k] && friend.Act != NpcAct.None) acts[friend.Act] = acts.TryGetValue(friend.Act, out int n) ? n + 1 : 1;
                if (friend.Act != before[k] && friend.Act != NpcAct.None && friend.Act != NpcAct.Startled && friend.Act != NpcAct.Sideways) began.Add((k, friend.Act, world.Time));
                if (friend.Act != before[k] && before[k] > NpcAct.Sit && before[k] != NpcAct.Sideways) ended.Add(world.Time - began.Last(x => x.who == k).at);
                if (friend.Act > NpcAct.Sit && friend.Act != NpcAct.Sideways && friend.Me.Speed.magnitude > 0.3f) through += Delta;
                if (friend.Act > NpcAct.Sit && friend.Act != NpcAct.Sideways && world.Talk.Speaking == friend.Me.Who) duringWords += Delta;
                if (friend.HasLook)
                {
                    Vector3 to = friend.LookAt - friend.Me.Eye;
                    float across = Mathf.Abs(Mathf.DeltaAngle(friend.Turn, Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg)), up = Mathf.Abs(Mathf.Atan2(to.y, Flat(to).magnitude) * Mathf.Rad2Deg);
                    if (across > 53f || up > 28f) beyond += Delta;
                }
                else away += Delta;
                if (friend.Doing == NpcDoing.Stand) still += Delta;
                Vector3 look = friend.HasLook ? Flat(friend.LookAt - friend.Me.Eye).normalized : Spin(Vector3.forward, friend.Turn);
                if (Vector3.Angle(look, lookOf[k]) > 12f) { looks.Add(world.Time - lookSince[k]); (lookOf[k], lookSince[k]) = (look, world.Time); }
                if (friend.Doing == NpcDoing.Mistake && beforeDoing[k] != NpcDoing.Mistake) mistakes++;
                (before[k], beforeDoing[k]) = (friend.Act, friend.Doing);
                Vector3 me = friend.Me.Place;
                NpcGround now = map.On(me);
                if (now != null && now != lastRoom[k]) (lastRoom[k], visited[k]) = (now, visited[k] + 1);
                inDoor[k] = map.IsDoorway(me) && friend.Me.Speed.magnitude < 0.2f ? inDoor[k] + Delta : 0f;
                worstDoor = Mathf.Max(worstDoor, inDoor[k]);
                float distance = Mathf.Min(Vector3.Distance(me, a.P.Place), Vector3.Distance(me, b.P.Place));
                farSince[k] = distance > 9f ? farSince[k] + Delta : 0f;
                longestFar = Mathf.Max(longestFar, farSince[k]);
                if (distance > 9f) far += Delta;
                foreach (NpcPerson player in new[] { a.P, b.P })
                {
                    Vector3 to = Flat(player.Place - me);
                    if (Mathf.Abs(player.Place.y - me.y) > 1f) continue;
                    if (to.magnitude < 0.5f) near += Delta;
                    if (to.magnitude < 0.6f && Vector3.Dot(friend.Velocity, to.normalized) - Mathf.Max(0f, Vector3.Dot(player.Speed, to.normalized)) > 0.05f) pushed += Delta;
                }
                if (!friend.Glides && !map.Stands(me, 0.1f, out _)) off += Delta;
                if (Mathf.Abs(Mathf.DeltaAngle(friend.Turn, friend.Me.Turn)) > 1f) spinning += Delta;
            }
            if (Flat(world.Friends[0].Me.Place - world.Friends[1].Me.Place).magnitude < 0.45f) touching += Delta;
        }
        Console.WriteLine($"--- seed {seed}, {minutes} minutes in {watch.ElapsedMilliseconds} ms = {watch.Elapsed.TotalMilliseconds / (minutes * 60f / Delta) * 1000f:F0} us per frame for both");
        Console.WriteLine("  time: " + string.Join(", ", doings.OrderByDescending(d => d.Value).Select(d => $"{d.Key} {d.Value / total:P0}")));
        Console.WriteLine("  acts: " + string.Join(", ", acts.Select(x => $"{x.Key} {x.Value}")) + $", walked on by mistake {mistakes}");
        Console.WriteLine($"  lines: {said.Count}, longest silence {said.Zip(said.Skip(1), (x, y) => y.at - x.at).DefaultIfEmpty().Max():F0} s; first ten minutes {said.Count(s => s.at < 600f)}, {string.Join(" ", said.Take(14).Select(s => $"{s.at:F0}:{s.line.Who.ToString()[0]}:{s.line.Trigger}"))}");
        for (int k = 0; k < 2; k++)
        {
            var mine = began.Where(x => x.who == k).ToList();
            Check(!mine.Zip(mine.Skip(1), (x, y) => x.act == y.act && x.act > NpcAct.Sit).Any(x => x), $"{(k == 0 ? "bro" : "tourist")}: {mine.Count} bits, {mine.Count / minutes:F1} a minute, none twice in a row");
            Check((k == 0 ? new[] { NpcAct.Mirror, NpcAct.Lift, NpcAct.Curl, NpcAct.TooClose, NpcAct.Pat, NpcAct.Stretch, NpcAct.Squats, NpcAct.Spot, NpcAct.HighFive, NpcAct.StandStill } : new[] { NpcAct.Photo, NpcAct.CloseUp, NpcAct.Copy, NpcAct.Knight, NpcAct.Stamp }).All(x => mine.Exists(m => m.act == x)), "every bit is seen in an hour");
        }
        Check(ended.Max() < 10f, $"bits last {ended.Average():F1} s, at most {ended.Max():F1} s, {ended.Count(e => e < 3f)} of {ended.Count} broken off within 3 s");
        Check(through < 3f, $"moving while a bit goes on {through:F1} s");
        Check(duringWords < 0.5f, $"speaking during a bit {duringWords:F1} s");
        looks.Sort();
        Check(beyond < 0.5f, $"the neck further than it goes {beyond:F1} s");
        Check(looks[looks.Count * 99 / 100] < 14f, $"looks somewhere: one in twenty for {looks[looks.Count * 95 / 100]:F1} s, one in a hundred {looks[looks.Count * 99 / 100]:F1} s; straight ahead {away / total:P0}");
        Check(said.Count < minutes * 2f, $"{said.Count / minutes:F1} lines a minute");
        Check(visited.Min() > minutes / 2f, $"through doors {visited[0]} and {visited[1]} times");
        Check(said.Select(s => (s.line.Key, s.line.Variant)).Distinct().Count() == said.Count, "nothing said twice");
        Check(worstDoor < 2f, $"longest stop in a doorway {worstDoor:F1} s");
        Check(pushed < 0.5f, $"pushing a player {pushed:F2} s");
        Check(near / total < 0.01f, $"closer than 0.5 m to a player {near / total:P2} of the time");
        Check(touching / total < 0.005f, $"inside each other {touching:F1} s");
        Check(far / total < 0.05f && longestFar < 25f, $"further than 9 m {far / total:P1}, at most {longestFar:F0} s on end");
        Check(seenPuts == 0, $"put somewhere {puts} times, seen {seenPuts}");
        Check(off < 0.5f, $"off the floor {off:F2} s");
    }

    static void Run(NpcWorld world, float seconds, Action each = null)
    {
        for (float t = 0f; t < seconds; t += Delta)
        {
            world.Step(Delta);
            foreach (NpcMind friend in world.Friends) Move(friend);
            each?.Invoke();
        }
    }

    // Bits that the story asks for, and when they stop.
    static void Asked(List<NpcLine> lines)
    {
        Console.WriteLine("--- asked bits");
        NpcWorld world = Make(5, lines, out Walker a, out Walker b);
        NpcMind bro = world.Friends[0], pip = world.Friends[1];
        a.P.Eye = a.P.Place + Vector3.up * 1.6f;
        b.P.Eye = b.P.Place + Vector3.up * 1.6f;
        a.P.View = b.P.View = Vector3.forward;
        Run(world, 3f);
        foreach (NpcAct act in new[] { NpcAct.Squats, NpcAct.Stretch, NpcAct.Mirror, NpcAct.Lift, NpcAct.TooClose, NpcAct.Spot, NpcAct.HighFive, NpcAct.StandStill })
        {
            float asked = world.Time, starts = -1f, lasts = 0f, both = 0f, apart = 0f;
            bool isDone = bro.Do(act);
            Run(world, 17f, () =>
            {
                // Words all the time.
                if ((int)(world.Time * 60f) % 120 == 0) world.Talk.Hush(1.5f, Speaker.Tourist, Speaker.Bro);
                if (bro.Act != act) return;
                if (starts < 0f) starts = world.Time - asked;
                lasts += Delta;
                if (pip.Act == act) both += Delta;
                apart = Flat(bro.Me.Place - pip.Me.Place).magnitude;
            });
            bool isPair = act == NpcAct.Spot || act == NpcAct.HighFive || act == NpcAct.StandStill;
            Check(isDone && starts >= 0f && starts < 7f && lasts > 4f && (!isPair || Mathf.Abs(both - lasts) < 0.1f), $"{act}: {isDone}, starts after {starts:F1} s, lasts {lasts:F1} s" + (isPair ? $", together {both:F1} s, {apart:F2} m apart" : ""));
        }
        void Breaks(string what, Action how)
        {
            bro.Do(NpcAct.Stretch);
            Run(world, 2f);
            bool wasOn = bro.Act == NpcAct.Stretch;
            how();
            Run(world, 0.1f);
            Check(wasOn && bro.Act != NpcAct.Stretch, $"stretch stops at {what}");
        }
        map.Stands(bro.Me.Place + V(1.5f, 0f, 0f), 0.3f, out Vector3 place);
        Breaks("another order", () => bro.GoInto(place));
        bro.Follow(null);
        world.IsSerious = true;
        int began = 0;
        NpcAct last = NpcAct.None;
        Run(world, 120f, () => { if (bro.Act != last && bro.Act > NpcAct.Sit) began++; last = bro.Act; });
        Check(began == 0, $"{began} bits while it is serious");
    }

    // What the story asks.
    static void Orders(List<NpcLine> lines)
    {
        Console.WriteLine("--- orders");
        NpcWorld world = Make(9, lines, out Walker a, out Walker b);
        NpcMind bro = world.Friends[0], tourist = world.Friends[1];
        var host = new NpcPerson { Who = Speaker.Host, Place = a.P.Place + Spin(V(3f, 0f, 0f), placed[2].turn) };
        world.People.Add(host);
        var way = new List<Vector3>();
        Vector3 bedroom = placed[0].at;
        map.Stands(bedroom + V(0f, 0f, 0.3f), 0.4f, out Vector3 inside);
        map.Route(host.Place, inside, way);
        bro.Follow(host);
        tourist.Follow(host);
        float worst = 0f, close = 99f;
        Run(world, 60f, () =>
        {
            while (way.Count > 0 && Flat(way[0] - host.Place).magnitude < 0.2f) way.RemoveAt(0);
            if (way.Count > 0) Settle(host, Flat(way[0] - host.Place).normalized * 1.3f * Delta);
            host.Eye = host.Place + Vector3.up * 1.9f;
            if (way.Count > 0) host.View = Flat(way[0] - host.Place).normalized;
            if (world.Time < 5f) return;
            worst = Mathf.Max(worst, Mathf.Max(Vector3.Distance(bro.Me.Place, host.Place), Vector3.Distance(tourist.Me.Place, host.Place)));
            close = Mathf.Min(close, Mathf.Min(Vector3.Distance(bro.Me.Place, host.Place), Vector3.Distance(tourist.Me.Place, host.Place)));
        });
        Check(worst < 7f && close > 0.6f, $"in a row behind the host, between {close:F1} and {worst:F1} m");
        Check(bro.Scene == "Bedroom" && tourist.Scene == "Bedroom", $"arrived with him in {bro.Scene} and {tourist.Scene}");

        map.Stands(placed[4].at, 0.4f, out Vector3 one);
        map.Stands(placed[4].at + Spin(V(2f, 0f, -1f), placed[4].turn), 0.4f, out Vector3 two);
        bro.GoInto(one);
        tourist.GoInto(two);
        float took = 0f;
        Run(world, 90f, () => { if (Flat(bro.Me.Place - one).magnitude > 0.5f || Flat(tourist.Me.Place - two).magnitude > 0.5f) took = world.Time - 60f; });
        Check(took < 80f, $"through the whole castle to a place in {took:F0} s, {Flat(bro.Me.Place - one).magnitude:F2} and {Flat(tourist.Me.Place - two).magnitude:F2} m off, and stay there");

        // No way there: the door is locked behind them.
        map.IsPassable = _ => false;
        map.Stands(placed[2].at + Spin(V(12f, 0f, 3f), placed[2].turn), 0.4f, out Vector3 behind);
        a.P.View = b.P.View = Vector3.forward;
        bro.GoInto(behind);
        Run(world, 12f);
        Check(Flat(bro.Me.Place - behind).magnitude < 0.6f || world.IsSeen(behind) || world.IsSeen(one), $"locked out, still arrives when nobody looks: {Flat(bro.Me.Place - behind).magnitude:F2} m");
        map.IsPassable = _ => true;

        NpcThing chair = world.Things.Find(t => t.Kind == "chair");
        tourist.SitOn(chair.Place, 180f + placed[2].turn, 0.46f);
        Run(world, 90f);
        Check(tourist.Act == NpcAct.Sit && Flat(tourist.Me.Place - chair.Place).magnitude < 0.1f, $"sits on the chair: {tourist.Act}, {Flat(tourist.Me.Place - chair.Place).magnitude:F2} m");
        tourist.Follow(null);
        Run(world, 20f);
        Check(!tourist.Glides && Flat(tourist.Me.Place - tourist.Leader.Place).magnitude < 5f, $"gets up and comes along: {tourist.Doing}, {Flat(tourist.Me.Place - tourist.Leader.Place).magnitude:F1} m");

        // How late somebody looks at a bang.
        float heard = world.Time, looked = -1f;
        Vector3 bang = tourist.Me.Place + V(5f, 0f, 1f);
        world.Hear("bang", bang, 0.9f);
        Run(world, 4f, () => { if (looked < 0f && tourist.HasLook && Vector3.Angle(Flat(tourist.LookAt - tourist.Me.Eye), Flat(bang - tourist.Me.Eye)) < 3f) looked = world.Time - heard; });
        Check(looked > 0.2f && looked < 3f, $"looks at a bang after {looked:F2} s");

        // The host speaks and walks on: they look at him, are silent and go at once.
        a.P.Eye = a.P.Place + Vector3.up * 1.6f;
        host.Place = tourist.Me.Place + V(2.5f, 0f, 0f);
        host.Eye = host.Place + Vector3.up * 1.9f;
        Run(world, 5f);
        int said = 0;
        world.Talk.Said += _ => said++;
        float seen = 0f, until = 0f;
        Run(world, 12f, () =>
        {
            if ((until -= Delta) < 0f) { until = 3f; world.Talk.Hush(2.6f, Speaker.Host); }
            foreach (NpcMind friend in world.Friends) if (friend.HasLook && Vector3.Angle(friend.LookAt - friend.Me.Eye, host.Eye - friend.Me.Eye) < 12f) seen += Delta / 2f;
        });
        Check(said == 0, $"{said} lines through the host");
        Check(seen > 4f && seen < 11f, $"look at the host {seen:F1} of the 12 s that he speaks");
        bro.Follow(host);
        tourist.Follow(host);
        way.Clear();
        map.Route(host.Place, inside, way);
        float left = world.Time, broLeft = -1f, touristLeft = -1f;
        Run(world, 6f, () =>
        {
            while (way.Count > 0 && Flat(way[0] - host.Place).magnitude < 0.2f) way.RemoveAt(0);
            if (way.Count > 0) Settle(host, Flat(way[0] - host.Place).normalized * 1.45f * Delta);
            host.Eye = host.Place + Vector3.up * 1.9f;
            if (broLeft < 0f && bro.Me.Speed.magnitude > 0.6f) broLeft = world.Time - left;
            if (touristLeft < 0f && tourist.Me.Speed.magnitude > 0.6f) touristLeft = world.Time - left;
        });
        Check(broLeft >= 0f && touristLeft >= 0f && broLeft < 3f && touristLeft < 3f, $"walk on with the host after {broLeft:F1} and {touristLeft:F1} s");

        // A player at the door of their room: the bro steps in the way, and back again after a moment.
        map.Stands(bedroom + V(0.5f, 0f, -2.4f), 0.3f, out Vector3 own);
        bro.GoInto(own);
        Run(world, 40f);
        float sent = Flat(bro.Me.Place - own).magnitude, closest = 9f;
        Vector3 guard = own + V(0f, 0f, -1.2f);
        bro.Guard = guard;
        Run(world, 8f, () => closest = Mathf.Min(closest, Flat(bro.Me.Place - guard).magnitude));
        bro.Guard = null;
        Check(sent < 0.5f && closest < 0.5f && Flat(bro.Me.Place - own).magnitude < 0.5f, $"in the doorway ({closest:F2} m), and back at his place ({Flat(bro.Me.Place - own).magnitude:F2} m)");
    }
}
