using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// Whole nights without Unity: the real HunterRules, NpcRoomGround and NightRing in rooms that are made up.
class World : IHunterWorld
{
    public readonly int[] Order; public readonly int Opened;
    readonly NpcGround[] grounds = new NpcGround[NightRing.Most]; readonly HunterSight[] sights = new HunterSight[NightRing.Most];
    readonly Vector3[] sizes = new Vector3[NightRing.Most]; readonly HunterPlace[][] places = new HunterPlace[NightRing.Most][];
    readonly Dictionary<(int, int), float> open = new Dictionary<(int, int), float>(); public float Time; public bool Shut;
    public World(uint seed)
    {
        var chance = new System.Random((int)seed + 7);
        Opened = 0; for (int i = 0; i < NightRing.Most; i++) if (i < 6 || i == NightRing.Ritual || chance.Next(2) == 0) Opened |= 1 << i;
        Order = NightRing.Deal(seed, Opened, (1 << NightRing.Most) - 1, _ => true);
        for (int r = 0; r < NightRing.Most; r++)
        {
            Vector3 half = sizes[r] = r == 0 ? new Vector3(12, 3, 16) : new Vector3(4 + chance.Next(3), 3, 4 + chance.Next(4));
            var boxes = new List<NpcBox> { NpcBox.Of(new Vector3(0, -0.1f, 0), new Vector3(half.x * 2 + 3, 0.2f, half.z * 2 + 3), Vector3.zero) };
            var ports = new List<Vector3>(); var outs = new List<Vector3>();
            void Port(Vector3 at, Vector3 way) { ports.Add(at); outs.Add(way); }
            if (r == 0) { Port(new Vector3(-12, 0, -12), Vector3.left); Port(new Vector3(12, 0, -12), Vector3.right); Port(new Vector3(-12, 0, 12), Vector3.left); Port(new Vector3(12, 0, 12), Vector3.right); Port(new Vector3(0, 0, 16), Vector3.forward); }
            else { Port(new Vector3(-half.x, 0, 0), Vector3.left); if (NightRing.Ports(r) > 1) Port(new Vector3(half.x, 0, 0), Vector3.right); if (NightRing.Ports(r) == 3) Port(new Vector3(0, 0, -half.z), Vector3.back); }
            void Wall(Vector3 middle, Vector3 along, float length)
            {
                var holes = ports.Where(p => Mathf.Abs(Vector3.Dot(p - middle, new Vector3(along.z, 0, along.x))) < 0.1f).Select(p => Vector3.Dot(p - middle, along)).OrderBy(d => d).ToList();
                float from = -length;
                foreach (float h in holes.Append(length + 0.6f)) { float to = h - 0.6f; if (to > from) { float l = to - from; boxes.Add(NpcBox.Of(middle + along * ((from + to) / 2) + Vector3.up * 1.5f, along.x != 0 ? new Vector3(l, 3, 0.3f) : new Vector3(0.3f, 3, l), Vector3.zero)); } from = h + 0.6f; }
            }
            Wall(new Vector3(0, 0, half.z), Vector3.right, half.x); Wall(new Vector3(0, 0, -half.z), Vector3.right, half.x); Wall(new Vector3(half.x, 0, 0), Vector3.forward, half.z); Wall(new Vector3(-half.x, 0, 0), Vector3.forward, half.z);
            for (int i = 0; i < (r == 0 ? 14 : 6); i++)
            {
                var at = new Vector3((float)(chance.NextDouble() * 2 - 1) * (half.x - 1), 0.5f, (float)(chance.NextDouble() * 2 - 1) * (half.z - 1));
                if (ports.Any(p => (p - at).magnitude < 2.6f)) continue;
                float high = chance.Next(2) == 0 ? 0.8f : 2.4f; at.y = high / 2;
                boxes.Add(NpcBox.Of(at, new Vector3(0.6f + (float)chance.NextDouble() * 1.4f, high, 0.6f + (float)chance.NextDouble()), new Vector3(0, chance.Next(90), 0)));
            }
            sights[r] = new HunterSight(boxes);
            grounds[r] = new NpcRoomGround($"room {r}", boxes, ports.ToArray(), outs.ToArray());
            var mine = new List<HunterPlace>();
            for (int i = 0; i < 400 && mine.Count < 4; i++)
            {
                var at = new Vector3((float)(chance.NextDouble() * 2 - 1) * (half.x - 1), 0, (float)(chance.NextDouble() * 2 - 1) * (half.z - 1));
                if (grounds[r].Stands(at, 0.35f, out Vector3 f) && mine.All(m => (m.Front - f).magnitude > 2)) mine.Add(new HunterPlace { Code = HunterPlace.CodeOf(r, mine.Count), OneIn = i % 3 == 0 ? 3 : 5, Front = f, Middle = f + Vector3.forward });
            }
            places[r] = mine.ToArray();
            if (r == NightRing.Hall || r == NightRing.Bedroom || r == NightRing.Ritual) continue;
            int before = Hooks.Count;
            for (int i = 0; i < 400 && Hooks.Count < before + 3; i++)
            {
                var at = new Vector3((float)(chance.NextDouble() * 2 - 1) * (half.x - 1), 0, (float)(chance.NextDouble() * 2 - 1) * (half.z - 1));
                if (grounds[r].Stands(at, 0.35f, out Vector3 f) && Hooks.Skip(before).All(h => (h.At - f).magnitude > 2)) Hooks.Add(new RoomSpot(r, f));
            }
        }
    }
    public readonly List<RoomSpot> Hooks = new List<RoomSpot>();
    public int Rooms => NightRing.Most;
    public NpcGround Ground(int room) => grounds[room];
    public void Size(int room, out Vector3 low, out Vector3 high) => (low, high) = (new Vector3(-sizes[room].x, -0.5f, -sizes[room].z), new Vector3(sizes[room].x, 0.5f, sizes[room].z));
    public int Behind(int room, int port, out int b) => NightRing.Behind(Order, room, port, out b);
    public bool IsDoorOpen(int room, int port) => open.TryGetValue((room, port), out float until) && until > Time;
    public void Open(int room, int port) { open[(room, port)] = Time + 5; int o = Behind(room, port, out int b); if (o >= 0) open[(o, b)] = Time + 5; }
    public List<(int room, int port)> Way(int from, int to) => Shut ? new List<(int room, int port)>() : NightRing.Way(Order, Opened, from, to);
    public int AddPlace(RoomSpot at) { var all = places[at.Room].ToList(); all.Add(new HunterPlace { Code = HunterPlace.CodeOf(at.Room, all.Count), OneIn = 5, Front = at.At, Middle = at.At + Vector3.forward }); places[at.Room] = all.ToArray(); return all[all.Count - 1].Code; }
    public bool IsClear(int room, Vector3 a, Vector3 b) => sights[room].IsClear(a, b);
    public bool IsLit(int room, Vector3 at) => false;
    public IReadOnlyList<HunterPlace> Places(int room) => places[room];
}

// Runs: straight from room to room. Same: walks, and always hides in one cupboard of the room when he is near. Listens: creeps when he is near, hides in another one, waits until he is gone.
enum Kind { Runs, Same, Listens }

class Man
{
    public Kind Kind; public RoomSpot At; public int Hidden = -1, Fixed = -1; public bool WasHid; public float Speed, Wait, HideFor; public bool Low, Free = true; public int Caught;
    readonly System.Random chance; readonly List<Vector3> way = new List<Vector3>(); RoomSpot goal; bool has; int seek = -1, exit = -1;
    // The hook he is on or on his way to, how long the ride still lasts, and whom he goes to help. Since: how long he is loose again or up from the witch room.
    public int Hook = -1; public float Ride, Since = 1e9f; public bool Hung, Helps; public int Saved; public Man Mate;
    public bool IsDead => Caught >= 3;
    public void Take(World w, int hook) { (Free, Hidden, Wait, Helps, Mate, Hook, Ride) = (false, -1, 0f, false, null, hook, 8f); Stop(); }
    public void Hang(World w) { (Hung, At) = (true, w.Hooks[Hook]); }
    public void Loose() { (Hung, Free, Hook, Since) = (false, true, -1, 0f); Saved++; Stop(); }
    public void Help(Man mate) { Mate = mate; Stop(); }
    void Stop() { has = false; seek = exit = -1; way.Clear(); }
    public Man(Kind kind, int seed) { Kind = kind; chance = new System.Random(seed); }
    public void Step(float d, World w, HunterRules rules, int me)
    {
        Speed = 0f; Since += d;
        if (Hidden >= 0)
        {
            HideFor -= d; bool isNear = rules.State.At.Room == At.Room;
            if (HideFor > 0f || Kind == Kind.Listens && isNear && HideFor > -25f) return;
            rules.ComeOut(me); Hidden = -1; Wait = 0f; return;
        }
        float far = Far(w, rules.State.At, At);
        if (Kind != Kind.Runs && seek < 0 && far < (Kind == Kind.Listens ? 14f : 9f) && At.Room > 1 && chance.NextDouble() < d * 3)
        {
            var all = w.Places(At.Room);
            if (all.Count > 0) { seek = Kind == Kind.Same ? all[0].Code : all[chance.Next(all.Count)].Code; goal = new RoomSpot(At.Room, w.Places(At.Room)[seek % 64].Front); has = true; way.Clear(); exit = -1; }
        }
        if (Wait > 0f) { Wait -= d; if (Wait <= 0f && Helps) { Helps = false; if (Mate.Hung) Mate.Loose(); Mate = null; } return; }
        if (!has)
        {
            if (Mate != null) { goal = Mate.At; has = true; }
            for (int i = 0; i < 40 && !has; i++) { int r = Kind == Kind.Same ? new[] { 2, 3, 4 }[chance.Next(3)] : chance.Next(2, NightRing.Most); if (r != At.Room && w.Way(At.Room, r).Count > 0 && w.Places(r).Count > 0) { goal = new RoomSpot(r, w.Places(r)[chance.Next(w.Places(r).Count)].Front); has = true; } }
            if (!has) { Wait = 1f; return; }
            way.Clear();
        }
        if (way.Count == 0)
        {
            NpcGround g = w.Ground(At.Room); var to = goal.At; exit = -1;
            if (goal.Room != At.Room) { exit = w.Way(At.Room, goal.Room)[0].port; to = g.Ports[exit] - g.PortsOut[exit] * 1.1f; }
            if (!g.Route(At.At, to, way)) { has = false; seek = -1; way.Clear(); Wait = 0.5f; return; }
        }
        Low = Kind == Kind.Listens && far < 16f; Speed = Kind == Kind.Runs ? 4.7f : Low ? 1.3f : 2.7f;
        float left = Speed * d;
        while (way.Count > 0 && left > 0f) { Vector3 to = way[0] - At.At; float m = to.magnitude; if (m > left) { At.At += to / m * left; return; } left -= m; At.At = way[0]; way.RemoveAt(0); }
        if (way.Count > 0) return;
        if (exit >= 0) { w.Open(At.Room, exit); int next = w.Behind(At.Room, exit, out int b); if (At.Room == NightRing.Ritual) Since = 0f; At = new RoomSpot(next, w.Ground(next).Ports[b] - w.Ground(next).PortsOut[b] * 1.1f); exit = -1; return; }
        has = false;
        if (seek >= 0) { if (rules.Hide(me, seek)) { Hidden = seek; HideFor = 8f; } seek = -1; }
        else if (Mate != null) (Wait, Helps) = (3f, true);
        else Wait = Kind == Kind.Runs ? 0.5f : 3f;
    }
    public static float Far(World w, RoomSpot a, RoomSpot b) { if (a.Room == b.Room) return (a.At - b.At).magnitude; float l = 0; Vector3 at = a.At; foreach ((int r, int p) in w.Way(a.Room, b.Room)) { l += (w.Ground(r).Ports[p] - at).magnitude; at = w.Ground(w.Behind(r, p, out int o)).Ports[o]; } return l + (b.At - at).magnitude; }
}

static class Nights
{
    static void Case(string name, bool isDemon, Action<World, HunterRules, HunterState, HunterPrey[]> begin, Action<World, HunterRules, HunterState, float, HunterPrey[]> each, Func<HunterRules, HunterState, bool> isDone)
    {
        int done = 0; float slowest = 0;
        for (int n = 0; n < 20; n++)
        {
            var w = new World((uint)(n * 31 + 3)); var state = new HunterState(); var prey = new HunterPrey[4]; bool took = false;
            prey[0] = new HunterPrey { IsLoose = true, At = new RoomSpot(1, w.Ground(1).Ports[2] - w.Ground(1).PortsOut[2] * 1.2f), Eye = 1.7f };
            var rules = new HunterRules(w, state, 1, 2, n) { Took = _ => { took = true; return HunterRules.Lifts; } }; rules.Begin(prey, -1); begin(w, rules, state, prey);
            for (float t = 0; t < 180f; t += 1f / 30f)
            {
                w.Time = t; each(w, rules, state, t, prey); rules.Step(1f / 30f, isDemon ? 1f : 0.3f, prey);
                if (!took && !isDone(rules, state)) continue;
                done++; slowest = Math.Max(slowest, t); break;
            }
        }
        Console.WriteLine($"{name}: {done} of 20 within 3 minutes, slowest {slowest:0} s");
    }

    static void Main()
    {
        RoomSpot AtDoor(World w) { NpcGround g = w.Ground(0); for (float far = 3f; ; far += 0.5f) if (g.Stands(g.Ports[0] - g.PortsOut[0] * far, 0.35f, out Vector3 f)) return new RoomSpot(0, f); }
        bool wasSearching = false;
        // Somebody talks in a cupboard of another room while he searches, and is gone when he comes: he has to end that search.
        Case("voice in a cupboard elsewhere", false, (w, r, s, p) => { wasSearching = false; int room = w.Way(0, 2).Count > 0 ? 2 : 3; p[0].At = new RoomSpot(room, w.Places(room)[0].Front); r.Hide(0, w.Places(room)[0].Code); p[0].Loudness = 1f; s.At = new RoomSpot(0, w.Ground(0).Ports[2] - w.Ground(0).PortsOut[2] * 1.1f); foreach ((int a, int b) in w.Way(0, room)) { w.Open(a, b); } },
            (w, r, s, t, p) => { if (wasSearching || s.Mood != HunterMood.Searches) return; wasSearching = true; r.ComeOut(0); p[0].Loudness = 0f; p[0].At = new RoomSpot(1, w.Ground(1).Ports[2] - w.Ground(1).PortsOut[2] * 1.2f); w.Shut = true; },
            (r, s) => wasSearching && s.Mood is not (HunterMood.Searches or HunterMood.Waits));
        Case("after midnight still near their door", true, (w, r, s, p) => p[0].At = AtDoor(w), (w, r, s, t, p) => { }, (r, s) => false);
        Case("after midnight in a cupboard near their door", true, (w, r, s, p) => { p[0].At = AtDoor(w); int code = w.AddPlace(p[0].At); r.Hide(0, code); }, (w, r, s, t, p) => { }, (r, s) => false);

        var when = new Dictionary<(Kind, int), int>(); var how = new Dictionary<(Kind, bool), int>();
        int total = 0, worst = 0; var times = new Dictionary<string, float>(); var caught = new Dictionary<Kind, (int caught, int nights)>(); float longest = 0; int stands = 0, camps = 0, lures = 0; float hangs = 0, byHook = 0, stillByHook = 0, longestByHook = 0; int below = 0, saved = 0, again = 0;
        for (int n = 0; n < 240; n++)
        {
            var w = new World((uint)(n / 3 * 977 + 5)); var kind = (Kind)(n % 3); int count = 1 + n / 3 % 4;
            var state = new HunterState(); var men = Enumerable.Range(0, count).Select(i => new Man(kind, n * 10 + i) { At = new RoomSpot(1, w.Ground(1).Ports[2] - w.Ground(1).PortsOut[2] * 1.2f), Wait = i }).ToArray();
            var rules = new HunterRules(w, state, 1, 2, n) { Players = count };
            rules.Took = b => { when[(kind, Math.Min(5, (int)(w.Time / 60)))] = when.GetValueOrDefault((kind, Math.Min(5, (int)(w.Time / 60)))) + 1; how[(kind, men[b].WasHid)] = how.GetValueOrDefault((kind, men[b].WasHid)) + 1; men[b].Caught++; if (men[b].Since < 5f) again++;
                bool IsTaken(int hook) => men.Any(m => m.Hook == hook);
                men[b].Take(w, HookRules.Pick(w.Order, w.Opened, men[b].At.Room, w.Hooks.Select(h => h.Room).ToArray(), w.Hooks.Select((_, i) => i % 3 == 0).ToArray(), men[b].Caught % 3 == 0, IsTaken, n * 100 + men[b].Caught)); return HunterRules.Lifts; };
            HunterPrey[] Look() { var p = new HunterPrey[4]; for (int i = 0; i < count; i++) p[i] = new HunterPrey { IsLoose = men[i].Free || state.Mood == HunterMood.Drags && state.Prey == i, IsHung = men[i].Hung, At = men[i].At, Eye = men[i].Low ? 1f : 1.7f, Speed = men[i].Speed, IsLow = men[i].Low }; return p; }
            if (!rules.Begin(Look(), -1)) { Console.WriteLine($"night {n}: no begin"); continue; }
            float still = 0, home = 0, near = 0; RoomSpot last = state.At; const float d = 1f / 30f; string say = "";
            for (float t = 0; t < 360f; t += d)
            {
                w.Time = t; float danger = Math.Min(1f, t / 300f);
                foreach (Man m in men)
                {
                    if (!m.Free && !m.Hung && !m.IsDead && (m.Ride -= d) <= 0f) m.Hang(w);
                    // About as long as it takes to get loose alone.
                    if (m.Hung && (m.Ride -= d) < -16f) m.Loose();
                    if (!m.Free || m.Mate != null) continue;
                    Man mate = men.FirstOrDefault(o => o.Hung && men.All(x => x.Mate != o));
                    if (mate != null && m.Hidden < 0) m.Help(mate);
                }
                foreach (Man m in men.Select((m, i) => (m, i)).Where(x => x.m.Free && !(state.Mood == HunterMood.Drags && state.Prey == x.i)).Select(x => x.m)) m.Step(d, w, rules, Array.IndexOf(men, m));
                if (n % 5 == 0 && Math.Abs(t - 100f) < d / 2) { w.Time = t; if (rules.Lure(new RoomSpot(0, new Vector3(0, 0, -14)), 15f)) lures++; }
                if (n % 4 == 0 && Math.Abs(t - 150f) < d / 2) rules.Scare(6f);
                if (n % 4 == 1 && Math.Abs(t - 150f) < d / 2) rules.Daze(5f);
                foreach (Man m in men) if (state.Mood != HunterMood.Drags) m.WasHid = m.Hidden >= 0;
                rules.Step(d, danger, Look());
                if (float.IsNaN(state.At.At.x)) throw new Exception("NaN");
                string mind = rules.Mind(); string plan = mind.Substring(mind.LastIndexOf('\n') + 1); foreach (string key in new[] { "cuts", "pretends", "guesses", "searches", "after", "goes to a noise", "listens", "opens", "gives", "follows", "car", "looks at" }) if (plan.Contains(key)) times[key] = times.GetValueOrDefault(key) + d;
                still = state.At.Room == last.Room && (state.At.At - last.At).magnitude < 1e-4f ? still + d : 0; last = state.At; longest = Math.Max(longest, still);
                if (still > 8f && say == "") { say = $"  STOOD {still:0.0} s in {state.At.Room} at {t:0} ({state.Mood}, {mind.Replace('\n', '|')})"; stands++; Console.WriteLine($"night {n}{say}"); }
                // Before their door without hunting.
                bool isCamping = state.At.Room == 0 && (state.At.At - w.Ground(0).Ports[0]).magnitude < 11.5f && state.Mood is not (HunterMood.Hunts or HunterMood.Drags); home = isCamping ? home + d : 0; if (home > 8f && home - d <= 8f) { camps++; Console.WriteLine($"night {n} near their door for 8 s at {t:0}: {state.Mood} {mind.Replace('\n', '|')}"); }
                // Near somebody who hangs, without hunting anybody.
                if (state.At.Room == NightRing.Ritual) below++;
                if (men.Any(m => m.Hung)) hangs += d;
                bool isBy = state.Mood is not (HunterMood.Hunts or HunterMood.Drags) && men.Any(m => m.Hung && Man.Far(w, state.At, m.At) < HunterRules.KeepsClear);
                near = isBy ? near + d : 0; if (isBy) { byHook += d; if (still > 0f) stillByHook += d; }
                longestByHook = Math.Max(longestByHook, near); if (near > 8f && near - d <= 8f) Console.WriteLine($"night {n} near a hook for 8 s at {t:0}: {state.Mood} {mind.Replace('\n', '|')}");
            }
            saved += men.Sum(m => m.Saved); total += rules.Stuck; worst = Math.Max(worst, rules.Stuck); (int c, int k) = caught.GetValueOrDefault(kind); caught[kind] = (c + men.Count(m => m.Caught > 0), k + count);
        }
        Console.WriteLine($"240 nights: gave up a goal {total} times, worst night {worst}, longest stand {longest:0.0} s, stood {stands}, camped {camps}, lured {lures}");
        Console.WriteLine($"somebody hung for {hangs:0} s; he was within {HunterRules.KeepsClear:0} m of that without hunting for {byHook:0} s ({100f * byHook / Math.Max(1f, hangs):0.0}%), stood still there {stillByHook:0} s, longest {longestByHook:0.0} s; {saved} saved, {again} caught within 5 s after that or after the witch room; steps in the witch room {below}");
        foreach (Kind k in Enum.GetValues<Kind>()) Console.WriteLine($"{k} per hour of the night: {string.Join(" ", Enumerable.Range(0, 6).Select(h => when.GetValueOrDefault((k, h))))}, out of a hiding place {how.GetValueOrDefault((k, true))}");
        foreach (var k in caught) Console.WriteLine($"{k.Key}: {k.Value.caught} of {k.Value.nights} caught");
        Console.WriteLine(string.Join(", ", times.OrderByDescending(t => t.Value).Select(t => $"{t.Key} {t.Value:0} s")));
    }
}
