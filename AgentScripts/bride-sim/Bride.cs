using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// The stone bride without Unity: the real BrideRules in the made-up rooms of nights-sim. First each promise by itself, then whole nights with people who look around as people do.
class Castle : IHunterWorld
{
    readonly World w; readonly HashSet<(int, int)> open = new HashSet<(int, int)>();
    public Castle(World w) => this.w = w;
    public int Rooms => w.Rooms; public NpcGround Ground(int room) => w.Ground(room); public void Size(int room, out Vector3 low, out Vector3 high) => w.Size(room, out low, out high);
    public int Behind(int room, int port, out int b) => w.Behind(room, port, out b); public bool IsDoorOpen(int room, int port) => open.Contains((room, port)); public void Open(int room, int port) => throw new Exception("she opened a door");
    public void Set(int room, int port, bool isOpen) { int o = Behind(room, port, out int b); if (o < 0) return; if (isOpen) { open.Add((room, port)); open.Add((o, b)); } else { open.Remove((room, port)); open.Remove((o, b)); } }
    public void All(bool isOpen) { for (int r = 0; r < Rooms; r++) for (int p = 0; p < NightRing.Ports(r); p++) Set(r, p, isOpen); }
    public List<(int room, int port)> Way(int from, int to) => w.Way(from, to); public bool IsClear(int room, Vector3 a, Vector3 b) => w.IsClear(room, a, b); public bool IsLit(int room, Vector3 at) => false; public IReadOnlyList<HunterPlace> Places(int room) => w.Places(room);
}

static class Sim
{
    const float Tick = 1f / 60f;
    static int wrong;
    static void Must(bool isSo, string what) { if (!isSo) wrong++; Console.WriteLine($"{(isSo ? "OK   " : "WRONG")} {what}"); }

    class Try
    {
        public readonly World W; public readonly Castle C; public readonly BrideRules R; public readonly BrideSight S; public readonly BrideGuest[] G = new BrideGuest[4]; public readonly BrideEye[] E = new BrideEye[4]; public int Handed = -1; public bool May = true; public float Danger = 0.3f, T, Blinked = -9f;
        public BrideState B => R.State;
        public Try(int seed)
        {
            W = new World((uint)seed); C = new Castle(W); S = new BrideSight(C);
            R = new BrideRules(C, S, Enumerable.Range(0, W.Rooms).Select(r => W.Places(r).Select(p => p.Middle).ToArray()).ToArray(), new BrideState(), seed) { HandsOver = body => Handed = body };
            R.Begin(5); for (int i = 0; i < 4; i++) E[i] = default;
            for (int i = 0; i < 120; i++) Step();
        }
        // Moved while somebody looked, other than in the dark.
        public int Cheats; public float FarOff;
        public void Step()
        {
            RoomSpot was = B.At; BridePose pose = B.Pose; int blinks = B.Blinks; BrideMood mood = B.Mood;
            bool isSeen = Array.Exists(E, e => S.IsSeen(was, e));
            R.Step(Tick, G, E, May, Danger); T += Tick;
            if (B.Blinks != blinks) Blinked = T;
            bool isDark = T - Blinked >= BrideRules.Warns && T - Blinked <= BrideRules.Warns + BrideRules.Dark;
            if (isSeen && !isDark && mood != BrideMood.Away && (was.Room != B.At.Room || (was.At - B.At.At).magnitude > 0.001f || was.Turn != B.At.Turn || pose != B.Pose && B.Mood != BrideMood.Holds)) Cheats++;
        }
        public void Put(int who, RoomSpot at, bool sees = true) { G[who] = new BrideGuest { IsLoose = true, At = at }; E[who] = new BrideEye { Sees = sees, At = at, High = 1.6f }; }
        public bool Until(Func<bool> isSo, float seconds) { for (float t = 0; t < seconds; t += Tick) { if (isSo()) return true; Step(); } return isSo(); }
    }

    static float Turn(Vector3 v) => Mathf.Atan2(v.x, v.z) * Mathf.Rad2Deg;

    // Somewhere in her room with a free line to her, so far away.
    static RoomSpot Before(Try t, float far, bool looks)
    {
        RoomSpot her = t.B.At;
        for (int i = 0; i < 360; i += 7)
            for (float f = far; f > 1.6f; f -= 0.4f)
                if (t.C.Ground(her.Room).Stands(her.At + Quaternion.Euler(0, i, 0) * Vector3.forward * f, 0.35f, out Vector3 floor) && t.C.IsClear(her.Room, floor + Vector3.up * 1.6f, her.At + Vector3.up * 1.2f)) return new RoomSpot(her.Room, floor, Turn(her.At - floor) + (looks ? 0f : 180f));
        throw new Exception("no place before her");
    }

    static void Main(string[] args)
    {
        System.Globalization.CultureInfo.CurrentCulture = System.Globalization.CultureInfo.InvariantCulture;
        int moved = 0, caught = 0, saved = 0, stopped = 0, gaveUp = 0, hid = 0, elsewhere = 0; const int N = 60; var times = new List<float>();
        for (int n = 0; n < N; n++)
        {
            var t = new Try(n + 1); t.C.All(false);
            if (t.B.Mood != BrideMood.Stands) { Console.WriteLine($"WRONG {n}: she stands nowhere"); wrong++; continue; }
            // Watched: only in the dark.
            t.R.WakeNow(); t.Put(0, Before(t, 5f, false)); t.Step(); t.Put(0, Before(t, 5f, true));
            t.Until(() => false, 30f); moved += t.Cheats;
            // Not watched: she comes.
            t = new Try(n + 1); t.C.All(false); t.Put(0, Before(t, 5f, false)); t.R.WakeNow(); float from = t.T;
            if (t.Until(() => t.B.Mood == BrideMood.Holds, 30f)) { caught++; times.Add(t.T - from); } else Console.WriteLine($"   {n}: did not come: {t.B.Mood}, {t.R.Mind()}");
            // A friend looks.
            RoomSpot her = t.B.At; t.Put(1, Before(t, 4f, true)); if (t.Until(() => t.B.Mood == BrideMood.Leaves, 1f) && t.Handed < 0) saved++;
            t.E[1] = default; t.E[0] = default; RoomSpot old = t.B.At; if (t.Until(() => t.B.Mood == BrideMood.Stands, 5f) && t.B.At.Room != old.Room) elsewhere++;
            // Alone: six seconds and then the hook.
            // A shut door.
            t = new Try(n + 1); t.C.All(false); int port = Enumerable.Range(0, NightRing.Ports(t.B.At.Room)).First(p => t.C.Behind(t.B.At.Room, p, out _) is int o && o >= 0 && t.C.Way(t.B.At.Room, o).Count == 1 && t.C.Way(t.B.At.Room, o)[0].port == p && o != NightRooms.NumberOf("Gambling room") && (!NightRooms.All[o].Has(RoomIs.Strange | RoomIs.LowDoor | RoomIs.Fixed) || o == 0));
            int next = t.C.Behind(t.B.At.Room, port, out int own), room = t.B.At.Room; NpcGround g = t.C.Ground(next);
            t.C.Set(room, port, true); t.Put(0, new RoomSpot(next, g.Ports[own] - g.PortsOut[own] * 2f, Turn(-g.PortsOut[own]))); t.R.WakeNow(); t.Until(() => t.B.Mood == BrideMood.Hunts, 3f); t.C.Set(room, port, false);
            if (t.Until(() => t.B.Mood == BrideMood.Leaves, 25f) && t.B.At.Room == room) stopped++; else Console.WriteLine($"   {n}: door {t.B.Mood} in {t.B.At.Room}, {t.R.Mind()}");
            // In a cupboard.
            t = new Try(n + 1); t.C.All(false); t.Put(0, Before(t, 5f, false)); t.R.WakeNow(); t.Until(() => t.B.Prey == 0, 3f); t.G[0].IsHidden = true; t.E[0] = default; float at = t.T;
            if (t.Until(() => t.B.Mood == BrideMood.Leaves, 25f)) hid++; gaveUp += t.T - at > 15f && t.T - at < 22f ? 1 : 0;
        }
        Must(moved == 0, $"she never moves while somebody looks ({moved} times)");
        Must(caught == N, $"she comes and takes who does not look: {caught} of {N}, after {times.Average():0.0} s ({times.Min():0.0} to {times.Max():0.0}) from 5 m");
        Must(saved == N, $"a friend who looks frees him: {saved} of {N}");
        Must(elsewhere == N, $"after that she stands in another room: {elsewhere} of {N}");
        Must(stopped == N, $"a shut door stops her: {stopped} of {N}");
        Must(hid == N && gaveUp == N, $"gives up on who hides: {hid} of {N}, {gaveUp} after 20 s");
        for (int players = 1; players <= 4; players++) Nights(players);
        Console.WriteLine(wrong == 0 ? "BRIDE SIM OK" : $"BRIDE SIM NOT OK: {wrong} wrong");
    }

    class Walks { public RoomSpot At; public List<Vector3> Way = new List<Vector3>(); public int Exit = -1; public float Wait, Look, Aside, Held; public RoomSpot Goal; public bool Has; }

    // They walk from room to room, stand at things for a while with their eyes on them, look round now and then, and turn to her when they see her near. Doors fall shut after 6 s.
    static void Nights(int players)
    {
        const int N = 60; int through = 0, hunts = 0, holds = 0, frees = 0, hooks = 0, cheats = 0, quiet = 0, atDoor = 0;
        for (int n = 0; n < N; n++)
        {
            var t = new Try(1000 + n); t.R.Begin(5); t.C.All(false); var chance = new System.Random(n); var shuts = new Dictionary<(int, int), float>();
            Walks[] all = Enumerable.Range(0, players).Select(_ => new Walks { At = new RoomSpot(0, Vector3.zero) }).ToArray(); BrideMood was = t.B.Mood; int own = 0;
            float Next(float a, float b) => a + (b - a) * (float)chance.NextDouble();
            for (float s = 0f; s < 480f; s += Tick)
            {
                for (int i = 0; i < players; i++)
                {
                    Walks m = all[i]; bool isHeld = t.B.Mood == BrideMood.Holds && t.B.Prey == i;
                    if (t.Handed == i) { t.Handed = -1; hooks++; m.Held = 40f; m.Has = false; m.Way.Clear(); m.Exit = -1; }
                    if ((m.Held -= Tick) > 0f) { t.G[i] = default; t.E[i] = default; continue; }
                    if (!isHeld) Walk(t, m, Next, chance, shuts, s);
                    // Every few seconds he looks somewhere else, and at her when he sees her come.
                    if ((m.Look -= Tick) <= 0f) (m.Look, m.Aside) = (Next(1f, 4f), Next(-1f, 1f) * (chance.Next(4) == 0 ? 180f : 40f));
                    t.G[i] = new BrideGuest { IsLoose = true, At = m.At }; t.E[i] = new BrideEye { Sees = true, High = 1.6f, At = new RoomSpot(m.At.Room, m.At.At, m.At.Turn + m.Aside) };
                }
                foreach (var one in shuts.Where(d => d.Value < s).ToArray()) { t.C.Set(one.Key.Item1, one.Key.Item2, false); shuts.Remove(one.Key); }
                t.May = 480f - s > 30f; t.Danger = s / 480f; t.Step();
                foreach (Walks m in all) if (m.Held <= 0f && t.B.Mood == BrideMood.Stands && was == BrideMood.Stands && m.At.Room == t.B.At.Room && (m.At.At - t.B.At.At).magnitude < 0.45f) through++;
                if (t.B.Mood == was) continue;
                if (t.B.Mood == BrideMood.Hunts) { hunts++; own++; }
                if (t.B.Mood == BrideMood.Holds) holds++;
                if (was == BrideMood.Holds && t.Handed < 0) frees++;
                if (t.B.Mood == BrideMood.Stands && t.C.Ground(t.B.At.Room).Ports.Any(p => (p - t.B.At.At).magnitude < 2.3f)) atDoor++;
                was = t.B.Mood;
            }
            cheats += t.Cheats; if (own == 0) quiet++;
        }
        Must(through == 0, $"nobody walks through her while she stands ({through} times)");
        Must(cheats == 0 && atDoor == 0, $"{players} players, {N} nights: {hunts / (float)N:0.0} hunts, {holds / (float)N:0.0} times she has somebody, {frees} freed, {hooks} to a hook; {quiet} nights without a hunt; moved in sight {cheats}, stands at a door {atDoor}");
    }

    static void Walk(Try t, Walks m, Func<float, float, float> next, System.Random chance, Dictionary<(int, int), float> shuts, float now)
    {
        if ((m.Wait -= Tick) > 0f) return;
        NpcGround g = t.C.Ground(m.At.Room);
        if (m.Way.Count == 0)
        {
            for (int i = 0; i < 40 && !m.Has; i++) { int r = chance.Next(2, t.C.Rooms); if (r != m.At.Room && t.C.Way(m.At.Room, r).Count > 0 && t.C.Places(r).Count > 0) (m.Goal, m.Has) = (new RoomSpot(r, t.C.Places(r)[chance.Next(t.C.Places(r).Count)].Front), true); }
            Vector3 to = m.Goal.At; m.Exit = -1;
            if (m.Goal.Room != m.At.Room) { m.Exit = t.C.Way(m.At.Room, m.Goal.Room)[0].port; to = g.Ports[m.Exit] - g.PortsOut[m.Exit] * 1.1f; }
            if (!g.Route(m.At.At, to, m.Way)) { m.Has = false; m.Wait = 0.5f; m.Way.Clear(); return; }
        }
        float left = 3.3f * Tick;
        while (m.Way.Count > 0 && left > 0f) { Vector3 to = m.Way[0] - m.At.At; float far = to.magnitude; if (far > 0.01f) m.At.Turn = Turn(to); if (far > left) { m.At.At += to / far * left; return; } left -= far; m.At.At = m.Way[0]; m.Way.RemoveAt(0); }
        if (m.Exit >= 0) { t.C.Set(m.At.Room, m.Exit, true); shuts[(m.At.Room, m.Exit)] = now + 6f; int r = t.C.Behind(m.At.Room, m.Exit, out int b); NpcGround o = t.C.Ground(r); m.At = new RoomSpot(r, o.Ports[b] - o.PortsOut[b] * 1.1f, Turn(-o.PortsOut[b])); m.Exit = -1; return; }
        if (m.Way.Count == 0) (m.Has, m.Wait) = (false, next(3f, 14f));
    }
}
