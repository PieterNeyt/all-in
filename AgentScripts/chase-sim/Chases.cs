using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// Whole last chases without Unity: the real LordRules and LordWay on a road of rooms that are made up, with people who play as somebody does the first time.
// Room 0 is the great hall with the front door, the last one is the mirrored bedroom.
class Road : IHunterWorld
{
    public readonly int Length; public float Time;
    readonly NpcGround[] grounds; readonly Vector3[] sizes; readonly Dictionary<int, bool> shut = new Dictionary<int, bool>();
    public RoomSpot Home, Front;
    public Road(int seed, int length)
    {
        var chance = new System.Random(seed); Length = length; grounds = new NpcGround[length]; sizes = new Vector3[length];
        for (int r = 0; r < length; r++)
        {
            Vector3 half = sizes[r] = r == 0 ? new Vector3(12, 3, 16) : new Vector3(5 + chance.Next(4), 3, 6 + chance.Next(5));
            var boxes = new List<NpcBox> { NpcBox.Of(new Vector3(0, -0.1f, 0), new Vector3(half.x * 2 + 3, 0.2f, half.z * 2 + 3), Vector3.zero) };
            // Port 0 leads towards the hall, port 1 back to the mirrored bedroom.
            var ports = new List<Vector3>(); var outs = new List<Vector3>();
            if (r == 0) { ports.Add(new Vector3(0, 0, -16)); outs.Add(Vector3.back); ports.Add(new Vector3(-12, 0, 10)); outs.Add(Vector3.left); }
            else { ports.Add(new Vector3(-half.x, 0, 0)); outs.Add(Vector3.left); bool isStraight = chance.Next(2) == 0; ports.Add(isStraight ? new Vector3(half.x, 0, 0) : new Vector3(0, 0, -half.z)); outs.Add(isStraight ? Vector3.right : Vector3.back); }
            void Wall(Vector3 middle, Vector3 along, float length)
            {
                var holes = ports.Where(p => Mathf.Abs(Vector3.Dot(p - middle, new Vector3(along.z, 0, along.x))) < 0.1f).Select(p => Vector3.Dot(p - middle, along)).OrderBy(d => d).ToList(); float from = -length;
                foreach (float h in holes.Append(length + 0.6f)) { float to = h - 0.6f; if (to > from) { float l = to - from; boxes.Add(NpcBox.Of(middle + along * ((from + to) / 2) + Vector3.up * 1.5f, along.x != 0 ? new Vector3(l, 3, 0.3f) : new Vector3(0.3f, 3, l), Vector3.zero)); } from = h + 0.6f; }
            }
            Wall(new Vector3(0, 0, half.z), Vector3.right, half.x); Wall(new Vector3(0, 0, -half.z), Vector3.right, half.x); Wall(new Vector3(half.x, 0, 0), Vector3.forward, half.z); Wall(new Vector3(-half.x, 0, 0), Vector3.forward, half.z);
            for (int i = 0; i < (r == 0 ? 12 : 9); i++)
            {
                var at = new Vector3((float)(chance.NextDouble() * 2 - 1) * (half.x - 1), 0.5f, (float)(chance.NextDouble() * 2 - 1) * (half.z - 1));
                if (ports.Any(p => (p - at).magnitude < 2.6f)) continue;
                float high = chance.Next(2) == 0 ? 0.8f : 2.4f; at.y = high / 2;
                boxes.Add(NpcBox.Of(at, new Vector3(0.6f + (float)chance.NextDouble() * 1.4f, high, 0.6f + (float)chance.NextDouble()), new Vector3(0, chance.Next(90), 0)));
            }
            grounds[r] = new NpcRoomGround($"room {r}", boxes, ports.ToArray(), outs.ToArray());
        }
        Front = Free(0, new Vector3(0, 0, -14.5f)); Home = Free(length - 1, new Vector3(-sizes[length - 1].x + 2f, 0, sizes[length - 1].z - 2f));
    }
    public RoomSpot Free(int room, Vector3 near) { for (float far = 0; far < 9; far += 0.4f) for (int i = 0; i < 12; i++) if (grounds[room].Stands(near + Quaternion.Euler(0, i * 30, 0) * Vector3.forward * far, 0.35f, out Vector3 f)) return new RoomSpot(room, f); throw new Exception("no floor"); }
    public RoomSpot Any(int room, System.Random chance) => Free(room, new Vector3((float)(chance.NextDouble() * 2 - 1) * (sizes[room].x - 1), 0, (float)(chance.NextDouble() * 2 - 1) * (sizes[room].z - 1)));
    public int Rooms => Length;
    public NpcGround Ground(int room) => grounds[room];
    public void Size(int room, out Vector3 low, out Vector3 high) => (low, high) = (-sizes[room], sizes[room]);
    public int Behind(int room, int port, out int b) { b = 1 - port; int o = port == 0 ? room - 1 : room + 1; return o < 0 || o >= Length ? -1 : o; }
    static int Door(int room, int port) => port == 0 ? room : room + 1;
    // During the chase all doors stand open until somebody shuts one.
        public RoomSpot? Held; public bool IsHeld(int room, int port) => Held is RoomSpot h && h.Room == room && (h.At - grounds[room].Ports[port]).magnitude < 1.6f;
        public bool IsDoorOpen(int room, int port) => !shut.ContainsKey(Door(room, port));
    public void Open(int room, int port) => shut.Remove(Door(room, port));
    public void Shut(int room, int port) => shut[Door(room, port)] = true;
    public List<(int room, int port)> Way(int from, int to) { var way = new List<(int, int)>(); for (int r = from; r != to; r += to > from ? 1 : -1) way.Add((r, to > from ? 1 : 0)); return way; }
    public bool IsClear(int room, Vector3 a, Vector3 b) => true;
    public bool IsLit(int room, Vector3 at) => false;
    public IReadOnlyList<HunterPlace> Places(int room) => Array.Empty<HunterPlace>();
    public float Far(RoomSpot a, RoomSpot b) { if (a.Room == b.Room) return (a.At - b.At).magnitude; float l = 0; Vector3 at = a.At; foreach ((int r, int p) in Way(a.Room, b.Room)) { l += (grounds[r].Ports[p] - at).magnitude; at = grounds[Behind(r, p, out int o)].Ports[o]; } return l + (b.At - at).magnitude; }
}

class Man
{
    public RoomSpot At; public bool IsDead, Carries, IsGuard; public float Loud, Busy, Waits, UntilShout, Fails; RoomSpot goal; bool has; readonly List<Vector3> way = new List<Vector3>(); int exit = -1; float plan; public RoomSpot Flees; public float UntilFlee; public float Unseen = 1e9f; public float Notices;
    public void Stop() { way.Clear(); has = false; }
    // What he makes of the trick that is going on: the number of it, whether he knows the answer, and which way he steps.
    public int Trick = -1; public bool Knows; public Vector3 Steps; public Vector3 Was, Went; public float Speed, Shines, Late; public int Learnt, Rope = -1;
    // True when he is there.
    public bool Go(Road w, RoomSpot to, float speed, float d, float near)
    {
        if (At.Room == to.Room && (At.At - to.At).magnitude < near) { Stop(); return true; }
        plan -= d;
        if (!has || plan <= 0f && (goal.Room != to.Room || (goal.At - to.At).magnitude > 0.5f))
        {
            (goal, has, plan, exit) = (to, true, 0.3f, -1); way.Clear(); NpcGround g = w.Ground(At.Room); Vector3 end = to.At;
            if (to.Room != At.Room) { exit = w.Way(At.Room, to.Room)[0].port; end = g.Ports[exit] - g.PortsOut[exit] * 1.1f; }
            if (!g.Route(At.At, end, way)) { Stop(); return true; }
        }
        float left = speed * d;
        while (way.Count > 0 && left > 0f) { Vector3 on = way[0] - At.At; float m = on.magnitude; if (m > left) { At.At += on / m * left; return false; } left -= m; At.At = way[0]; way.RemoveAt(0); }
        if (exit < 0) { Stop(); return true; }
        int next = w.Behind(At.Room, exit, out int b); if (w.IsHeld(At.Room, exit)) { Stop(); return false; } if (!w.IsDoorOpen(At.Room, exit)) { w.Open(At.Room, exit); Busy = Mathf.Max(Busy, 0.5f); } At = new RoomSpot(next, w.Ground(next).Ports[b] - w.Ground(next).PortsOut[b] * 1.1f); Stop(); return false;
    }
}

class Result { public bool Won; public float Time, Carry; public int Alive, Hits, Steals, Lit, Dead, Stuck, Quick, Struck, ByItself, ByHand, Coins, Kinds, Same; public int[] Thrown = new int[4]; public float Longest, Met = 1500f; public Dictionary<LordMood, int> Did = new Dictionary<LordMood, int>(); }

static class Chases
{
    const float Tick = 1f / 20f;
    const float solo = 2.8f;
    static readonly float[] hangs = { 6f, 7f, 10f, 11f };
    static readonly float[] speeds = { 0f, 1.8f, 1.95f, 2.05f, 2.1f };
    // Skill 0 for somebody who has no idea, 1 for a group that knows it all.
    static Result Play(int seed, int count, int length, float skill, float startAway, bool trace)
    {
        var chance = new System.Random(seed * 7 + count); var w = new Road(seed, length); var state = new LordState(); var rules = new LordRules(w, state, seed); var pieces = new RoadPieces(new PiecesState()); var fall = Enumerable.Range(0, length).Reverse().ToList(); pieces.Lay(w, fall, w.Front, seed); int coins = 5; LordMood lastTrick = LordMood.Away; var r = new Result();
        var men = Enumerable.Range(0, count).Select(i => new Man { At = w.Any(length - 1, chance), Waits = 1f + (float)chance.NextDouble() * 3f }).ToArray();
        LordBomb bomb = LordBomb.Lies; RoomSpot bombAt = w.Home; float loose = 0f, lifts = 0f; float still = 0f, snag = 0f;
        rules.Dropped = () => { bomb = LordBomb.Lies; lifts = 0f; foreach (Man m in men) m.Carries = false; };
        rules.Stole = () => { bomb = LordBomb.Stolen; loose = 0f; r.Steals++; };
        rules.Killed = b => { men[b].IsDead = true; r.Dead++; };
        // Out of the red doors, at the side of the hall where the front door is.
        rules.Begin(w.Free(0, new Vector3(11, 0, -8)), w.Free(length - 1, new Vector3(1, 0, -1)), w.Front);
        var prey = new LordPrey[4]; var before = new int[4]; var lastHit = Enumerable.Repeat(-100f, 4).ToArray();
        int wanted = count == 1 ? 1 : count == 2 ? 2 : count == 3 ? 2 : 3;
        bool Rolls(float perSecond) => chance.NextDouble() < perSecond * Tick;
        // How often somebody gives the right answer in time: from what he is like, and a little more with every time that he has seen it. Careless also means that he hardly learns.
        float Right(Man m, float hard) => Mathf.Clamp01((0.3f + 0.6f * skill + 0.1f * skill * m.Learnt) * hard);
        // Straight away from him or aside, as far as there is floor.
        // As Player.Starting: from where he was going to, not at once.
        void Step(Man m, Vector3 way, float speed) { Vector3 to = way * speed - m.Went; float most = 9f * Tick; m.Went = to.magnitude <= most ? way * speed : m.Went + to.normalized * most; Vector3 next = m.At.At + m.Went * Tick; if (w.Ground(m.At.Room).Stands(next, 0.2f, out Vector3 floor)) m.At.At = floor; m.Stop(); }
        void LetGo(Man m) { m.Carries = false; if (!men.Any(o => o.Carries)) { bomb = LordBomb.Lies; lifts = 0f; } }
        for (float t = 0; t < 1500f; t += Tick)
        {
            w.Time = t; r.Time = t;
            if (men.All(m => m.IsDead)) return r;
            float lordFar = w.Far(state.At, bombAt); bool isAfter = state.Mood is LordMood.Hunts or LordMood.Grabs;
            int alive = men.Count(m => !m.IsDead), need = Math.Min(wanted, alive); int carriers = men.Count(m => m.Carries); int pulls = 0;
            for (int i = 0; i < count; i++)
            {
                Man m = men[i]; m.Loud -= Tick; m.Shines -= Tick; m.UntilShout -= Tick; if (m.IsDead) continue;
                if (rules.IsDown(i)) { m.Stop(); m.Carries = false; m.Waits = 0.4f; m.At = state.Lands[i]; continue; }
                if ((m.Waits -= Tick) > 0f || (m.Busy -= Tick) > 0f) continue;
                if (Rolls(0.12f * (1f - skill))) { m.Waits = 1f + (float)chance.NextDouble(); continue; }
                float he = w.Far(state.At, m.At); bool isWith = m.At.Room == state.At.Room; float seen = state.Since;
                if (state.Mood >= LordMood.Hurls && m.Trick != state.Tricks) { m.Late = (0.05f + 0.35f * (1f - skill)) * (float)chance.NextDouble(); (m.Trick, m.Knows) = (state.Tricks, chance.NextDouble() < Right(m, state.Mood == LordMood.Hushes ? 0.85f : 1f)); m.Learnt++; Vector3 to = m.At.At - state.At.At; to.y = 0; m.Steps = new Vector3(to.z, 0, -to.x).normalized * (chance.Next(2) == 0 ? 1 : -1); }
                bool isIn = m.At.Room == state.Aim.Room;
                // Furniture: aside as soon as he lets it go. With the bomb all of them go along.
                if (state.Mood == LordMood.Hurls && isIn && m.Knows && seen > LordRules.LetsGo + 0.25f + m.Late && seen < LordRules.Strikes && (m.At.At - state.Aim.At).magnitude < 2.2f) { Vector3 off = m.At.At - state.Aim.At; off.y = 0; // Back out of it or aside: not on into it.
                    Vector3 way = off.magnitude > 0.3f ? off.normalized : m.Steps; Step(m, way, m.Carries ? 2.1f : 2.7f); continue; }
                // The ceiling: not under it.
                if (state.Mood == LordMood.Brings && isIn && m.Knows && seen > 0.5f && seen < LordRules.Cracks + 0.1f && (m.At.At - state.Aim.At).magnitude < LordRules.BringWide + 1f) { Vector3 off = m.At.At - state.Aim.At; off.y = 0; Vector3 way = off.magnitude > 0.2f ? off.normalized : m.Steps; if (off.magnitude < LordRules.BringWide + 0.3f) Step(m, way, m.Carries ? 2.1f : 2.7f); continue; }
                // The dark: everybody still. Whoever has to laugh or call is heard.
                if (state.Mood == LordMood.Hushes && m.Knows && seen > 0.7f) { m.Stop(); m.Waits = 0f; if (Rolls(0.05f * (1f - skill))) m.Loud = 0.5f; continue; }
                if (state.Mood == LordMood.Hushes && !m.Knows && seen > 1f && Rolls(0.12f)) m.Loud = 0.7f;
                // In the doorway: they stop, and somebody calls, shines or throws.
                if (state.Mood is LordMood.Blocks or LordMood.Climbs && w.Far(state.Aim, m.At) < 7f && m.Knows) { if (state.Mood == LordMood.Blocks && seen > 0.6f && m.UntilShout <= 0f && Rolls(0.5f + 0.6f * skill)) { m.UntilShout = 5f; if (coins > 0 && chance.Next(3) == 0 && w.Far(state.At, m.At) > 3f) { if (rules.Coins(w.Any(state.At.Room, chance))) { coins--; r.Coins++; } } else if (count == 1 ? chance.Next(3) == 0 : chance.Next(2) == 0) rules.Noise(m.At, 12f); else if (count == 1) m.Shines = 1.2f; else m.Loud = 1.2f; } if (he < 3.5f && !m.Carries) { Vector3 off = m.At.At - state.At.At; off.y = 0; Step(m, off.normalized, 3f); } m.Stop(); continue; }
                // His arms are up: away, and whoever has the bomb lets go.
                if (state.Mood == LordMood.Grabs && (state.Prey == i || he < 2.8f) && isWith && seen > 0.3f && seen < 1.3f) { if (m.Trick != -2 - state.Throws.Sum() * 7 - (int)(t / 4f) * 100) { m.Trick = -2 - state.Throws.Sum() * 7 - (int)(t / 4f) * 100; m.Knows = chance.NextDouble() < Right(m, m.Carries ? 0.8f : 1f); m.Learnt++; m.Waits = m.Knows ? 0.1f + 0.35f * (float)chance.NextDouble() : 0f; } else if (m.Knows) { if (m.Carries) { LetGo(m); m.IsGuard = true; } Vector3 off = m.At.At - state.At.At; off.y = 0; Step(m, (off.normalized + m.Steps * 0.4f).normalized, 4.5f); continue; } }
                // A cabinet with a rope, and he comes past it.
                int rope = pieces.State.All.FindIndex(p => p.HasRope && !p.HasFallen && p.At.Room == m.At.Room);
                if (rope >= 0 && isAfter && isWith && !m.Carries && (alive == 1 || carriers > 0 || bomb == LordBomb.Lies) && (m.At.At - pieces.State.All[rope].At.At).magnitude < 5f && chance.NextDouble() < 0.02f + 0.05f * skill) m.Rope = rope;
                if (m.Rope >= 0)
                {
                    RoadPiece one = pieces.State.All[m.Rope];
                    if (one.HasFallen || one.At.Room != m.At.Room || he > 14f) m.Rope = -1;
                    else { if ((state.At.At - one.Down).magnitude < 1f + 2.4f * (float)chance.NextDouble() && isWith) pieces.Pull(m.Rope, m.At); else m.Go(w, new RoomSpot(one.At.Room, Vector3.Lerp(one.At.At, one.Down, 0.4f)), 4.5f, Tick, 1.2f); continue; }
                }
                // Money on the floor when he is close to the bomb.
                if (isAfter && coins > 0 && !m.Carries && isWith && he > 3f && he < 9f && Rolls(0.05f + 0.2f * skill)) { if (rules.Coins(new RoomSpot(m.At.Room, Vector3.Lerp(m.At.At, state.At.At, 0.5f)))) { coins--; r.Coins++; } } bool isHeFree = isAfter || state.Mood == LordMood.Looks;
                // Alone: he puts it down when he sees him come, and steps away.
                if (m.Carries)
                {
                    if (alive == 1 && isAfter && he < 4.5f && Rolls(2.5f * skill)) { bomb = LordBomb.Lies; m.Carries = false; m.IsGuard = true; m.Waits = 0f; continue; }
                    if (alive > 1 && isAfter && he < 9f && !men.Any(o => o.IsGuard && !o.IsDead) && Rolls(0.8f * skill)) { m.Carries = false; m.IsGuard = true; if (carriers == 1) bomb = LordBomb.Lies; }
                    continue;
                }
                if (bomb == LordBomb.Stolen) { m.IsGuard = false; if (m.Go(w, state.At, 4.5f, Tick, 1.8f)) pulls++; else if (he < 1.9f) pulls++; continue; }
                // Somebody lies there.
                int fallen = Array.FindIndex(men, o => o != m && !o.IsDead && rules.IsDown(Array.IndexOf(men, o)) && state.Down[Array.IndexOf(men, o)] is > LordRules.Rises + 1f and < LordRules.Rises + LordRules.Lies);
                if (fallen >= 0 && w.Far(m.At, men[fallen].At) < 14f && w.Far(state.At, men[fallen].At) > 3f && (skill > 0.2f)) { if (m.Go(w, men[fallen].At, 4.5f, Tick, 1.2f)) rules.PullUp(fallen, Tick); continue; }
                bool isHunted = isAfter && state.Prey == i;
                if (isHunted && he < 7f || m.UntilFlee > 0f && he < 9f && isAfter)
                {
                    if (!isHunted || (m.UntilFlee -= Tick) <= 0f)
                    {
                        m.UntilFlee = 1.2f; float best = -1e9f; bool isDrawing = bomb is LordBomb.Carried or LordBomb.Burns or LordBomb.Lies;
                        for (int k = 0; k < 8; k++) { int room = Mathf.Clamp(m.At.Room + chance.Next(-1, 2), 0, length - 1); RoomSpot to = w.Any(room, chance); float worth = w.Far(state.At, to) - 0.6f * w.Far(m.At, to) + (isDrawing ? 0.4f * w.Far(bombAt, to) * skill : 0f); if (worth > best) (best, m.Flees) = (worth, to); }
                    }
                    if (m.Go(w, m.Flees, 4.7f - 0.6f * (1f - skill), Tick, 0.4f)) m.UntilFlee = 0f; continue;
                }
                if (bomb == LordBomb.Burns)
                {
                    // Between him and the door: calls him, and runs.
                    if (isHeFree && state.Prey != i && lordFar < 22f && m.UntilShout <= 0f && he < 14f && Rolls(0.3f + skill)) { m.Loud = 1f; m.UntilShout = 9f; }
                    m.Go(w, he > 6f ? state.At : bombAt, 3f, Tick, 4f); continue;
                }
                bool isFull = men.Count(o => o.Carries) >= need;
                if (m.IsGuard && Rolls(0.12f)) m.IsGuard = false;
                if (!isFull && !(m.IsGuard && isAfter && lordFar < 10f)) { if (m.Go(w, bombAt, 4.5f, Tick, 1.1f) && (m.Fails += Tick) > 0.7f) { m.Fails = 0f; m.Carries = true; bomb = LordBomb.Carried; } continue; }
                // The guard: calls him away from the others, throws something, or shuts the door behind them.
                if (isAfter && lordFar < 12f && state.Prey != i && m.UntilShout <= 0f && Rolls(0.4f + 0.8f * skill)) { m.UntilShout = 10f; if (chance.Next(3) == 0) rules.Noise(w.Any(state.At.Room, chance), 12f); else m.Loud = 1f; }
                if (he > 4f && bombAt.Room < m.At.Room && Rolls(0.15f)) w.Shut(m.At.Room, 0);
                m.Go(w, bombAt, w.Far(m.At, bombAt) > 5f ? 4.5f : 2.7f, Tick, 2.5f);
            }
            // The bomb.
            var holders = men.Where(m => m.Carries).ToArray(); carriers = holders.Length;
            if (bomb == LordBomb.Carried && carriers == 0) bomb = LordBomb.Lies;
            if (bomb == LordBomb.Carried)
            {
                r.Carry += Tick; Man lead = holders[0];
                int from = lead.At.Room;
                // Through a doorway it has to be turned straight first, and now and then a wheel catches.
                if ((snag -= Tick) > 0f || state.Mood == LordMood.Hushes && lead.Knows && state.Since > 0.7f) { } else if (lead.Go(w, w.Front, speeds[carriers], Tick, 0.6f)) { lifts += Tick; if (lifts > (count == 1 ? solo : hangs[alive - 1])) { lifts = 0f; bomb = LordBomb.Burns; bombAt = w.Front; r.Lit++; foreach (Man m in men) { m.Carries = false; m.IsGuard = true; m.Waits = 0.3f; } } }
                if (lead.At.Room != from) snag = 1.2f; else if (Rolls(0.05f)) snag = 0.7f;
                if (bomb == LordBomb.Carried) { bombAt = lead.At; foreach (Man m in holders) if (m != lead) { m.At = lead.At; m.Stop(); } }
            }
            if (bomb == LordBomb.Stolen)
            {
                bombAt = state.At; loose = pulls > 0 ? loose + pulls * Tick / 4f : Mathf.Max(0f, loose - Tick / 4f);
                if (loose >= 1f) { var by = men.Select((m, i) => (m, i)).Where(x => !x.m.IsDead && !rules.IsDown(x.i) && w.Far(state.At, x.m.At) < 2.2f).ToArray(); bomb = LordBomb.Carried; foreach (var x in by.Take(need)) x.m.Carries = true; bombAt = by[0].m.At; }
            }
            if (bomb == LordBomb.Burns) { r.Won = true; r.Alive = men.Count(m => !m.IsDead); return r; }
            for (int i = 0; i < count; i++) prey[i] = new LordPrey { IsLoose = !men[i].IsDead, At = men[i].At, Carries = men[i].Carries, Loudness = men[i].Loud > 0f && count > 1 ? 0.7f : 0f, Dazzles = men[i].Shines > 0f, Speed = men[i].Speed = Mathf.Lerp(men[i].Speed, (men[i].At.At - men[i].Was).magnitude / Tick, 0.4f) };
            for (int i = 0; i < count; i++) { Vector3 went = (men[i].At.At - men[i].Was) / Tick; went.y = 0; men[i].Went = went.magnitude < 6f ? went : Vector3.zero; men[i].Was = men[i].At.At; }
            w.Held = state.Mood == LordMood.Blocks ? state.At : null; RoomSpot was = state.At; var mood = state.Mood;
            rules.Step(Tick, prey, bomb, bombAt, pulls > 0); pieces.Step(Tick, rules, prey, bombAt);
            if (state.Mood != mood) { r.Did[state.Mood] = r.Did.GetValueOrDefault(state.Mood) + 1; if (state.Mood is >= LordMood.Hurls and <= LordMood.Climbs && mood != LordMood.Blocks) { if (state.Mood == lastTrick) r.Same++; lastTrick = state.Mood; } }
            still = was.Room == state.At.Room && (was.At - state.At.At).magnitude < 1e-4f && state.Mood == LordMood.Hunts && !state.IsAtDoor ? still + Tick : 0f; r.Longest = Math.Max(r.Longest, still);
            for (int i = 0; i < count; i++) if (state.Throws[i] != before[i]) { before[i] = state.Throws[i]; r.Hits++; r.Thrown[i]++; if (t - lastHit[i] < 30f) r.Quick++; lastHit[i] = t; }
            if (trace && mood != state.Mood) Console.WriteLine($"{t,6:0.0} {mood}->{state.Mood} prey {state.Prey} he {state.At.Room} bomb {bomb} in {bombAt.Room} men {string.Join(" ", men.Select((m, i) => $"{m.At.Room}{(m.IsDead ? "x" : rules.IsDown(i) ? "_" : m.Carries ? "c" : m.IsGuard ? "g" : "")}"))}");
            if (r.Met > t && men.Any(m => !m.IsDead && w.Far(state.At, m.At) < 3f)) r.Met = t;
            r.Stuck = rules.Stuck; r.Struck = state.Hits.Sum(); (r.ByItself, r.ByHand) = (pieces.ByItself, pieces.ByHand); r.Kinds = r.Did.Keys.Count(k => k is LordMood.Grabs or LordMood.Carries or >= LordMood.Hurls and not LordMood.Blocks and not LordMood.Pinned) + (r.ByItself > 0 ? 1 : 0) + (r.ByHand > 0 ? 1 : 0);
        }
        return r;
    }

    static void Main(string[] args)
    {
        if (args.Length > 1) { Play(int.Parse(args[0]), int.Parse(args[1]), 10, 0.5f, 1, true); return; }
        int Games = args.Length > 0 ? int.Parse(args[0]) : 200;
        Console.WriteLine("players skill rooms | wins | somebody dies | nobody left | alive at the end | minutes | thrown a player: mean, 0, 1, 2, more % | hit by things | taken | different things, least | grabs hurls ceilings darks doors | fell on him, pulled on him, coins | within 30 s, stuck, longest still, over 25 min, twice in a row, first after");
        bool isQuick = args.Length > 0 && Games < 150;
        foreach (float skill in new[] { 0.5f, 0.1f, 1f }) foreach (int length in skill == 0.5f && !isQuick ? new[] { 6, 7, 8 } : new[] { 7 }) for (int count = 1; count <= 4; count++)
        {
            var all = new Result[Games]; int c = count, l = length; float s = skill; System.Threading.Tasks.Parallel.For(0, Games, new System.Threading.Tasks.ParallelOptions { MaxDegreeOfParallelism = 6 }, n => all[n] = Play(n, c, l, s, 0, false));
            double A(Func<Result, double> x) => all.Average(x); double P(Func<Result, bool> x) => 100.0 * all.Count(x) / Games; double Did(LordMood m) => A(a => a.Did.GetValueOrDefault(m));
            double T(Func<int, bool> x) => 100.0 * all.Sum(a => a.Thrown.Take(c).Count(x)) / (Games * c);
            Console.WriteLine($"{count} {skill:0.0} {length} | {P(a => a.Won):0}% | {P(a => a.Dead > 0):0}% | {P(a => !a.Won):0}% | {all.Where(a => a.Won).Select(a => (double)a.Alive).DefaultIfEmpty().Average():0.0} | {A(a => a.Time / 60):0.0} | {A(a => (double)a.Hits / c):0.0}: {T(x => x == 0):0} {T(x => x == 1):0} {T(x => x == 2):0} {T(x => x > 2):0} | {A(a => a.Struck):0.0} | {A(a => a.Steals):0.0} | {A(a => a.Kinds):0.0}, {all.Min(a => a.Kinds)} | {Did(LordMood.Grabs):0.0} {Did(LordMood.Hurls):0.0} {Did(LordMood.Brings):0.0} {Did(LordMood.Hushes):0.0} {Did(LordMood.Blocks):0.0} | {A(a => a.ByItself):0.0} {A(a => a.ByHand):0.0} {A(a => a.Coins):0.0} | {all.Sum(a => a.Quick)}, {all.Sum(a => a.Stuck)}, {all.Max(a => a.Longest):0.0}, {all.Count(a => a.Time > 1490)}, {all.Sum(a => a.Same)}, {A(a => a.Met):0}");
        }
    }
}
