using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// Chases somebody round a corner: out of sight for at least a second, then into a hiding place. How often does he open that one, and how often does he go straight to it?
// hide-sim.sh does it in made-up rooms, without Unity. In the castle itself: trial.sh Night TryHide TryHide.Castle "[]" 600
public static class TryHide
{
    const float D = 1f / 30f, Watches = 45f;
    // Straight: before he was where he last saw him, or without having looked anywhere else first.
    public struct Told { public bool Counts, Opened, Before, Straight; public float Off, Late; public string Say; }

    class Runs { public RoomSpot At; public float Speed; readonly List<Vector3> way = new List<Vector3>(); int exit;
        public bool Go(IHunterWorld w, RoomSpot to, float speed)
        {
            Speed = speed;
            if (way.Count == 0) { NpcGround g = w.Ground(At.Room); Vector3 end = to.At; exit = -1; if (to.Room != At.Room) { exit = w.Way(At.Room, to.Room)[0].port; end = g.Ports[exit] - g.PortsOut[exit] * 1.1f; } if (!g.Route(At.At, end, way)) return true; }
            float left = speed * D;
            while (way.Count > 0 && left > 0f) { Vector3 on = way[0] - At.At; float m = on.magnitude; if (m > left) { At.At += on / m * left; return false; } left -= m; At.At = way[0]; way.RemoveAt(0); }
            if (way.Count > 0) return false;
            if (exit < 0) return true;
            w.Open(At.Room, exit); int next = w.Behind(At.Room, exit, out int b); At = new RoomSpot(next, w.Ground(next).Ports[b] - w.Ground(next).PortsOut[b] * 1.1f); return false;
        } }

    public static Told Try(IHunterWorld w, Action<float> atTime, float began, int home, int homePort, int seed, float danger, float speed, float talks, int used, bool isSaid)
    {
        var told = new Told(); var chance = new System.Random(seed); var state = new HunterState(); var prey = new HunterPrey[4];
        int from = chance.Next(1, w.Rooms); if (from == NightRing.Ritual || from == home || w.Ground(from) == null || w.Way(home, from).Count == 0) return told;
        var man = new Runs(); NpcGround g = w.Ground(from); w.Size(from, out Vector3 low, out Vector3 high);
        Vector3 Any() { for (int i = 0; i < 200; i++) if (g.Stands(new Vector3((float)(low.x + chance.NextDouble() * (high.x - low.x)), 0, (float)(low.z + chance.NextDouble() * (high.z - low.z))), 0.35f, out Vector3 f)) return f; return man.At.At; }
        man.At = new RoomSpot(from, Any()); prey[0] = new HunterPrey { IsLoose = true, At = man.At, Eye = 1.7f };
        var rules = new HunterRules(w, state, home, homePort, seed); if (!rules.Begin(prey, -1)) return told;
        Vector3 his = Any(); float gap = (his - man.At.At).magnitude; if (gap < 3f || gap > 7f) return told;
        state.At = new RoomSpot(from, his, Mathf.Atan2(man.At.At.x - his.x, man.At.At.z - his.z) * Mathf.Rad2Deg);
        // Any place of this room or behind one of its doors.
        var rooms = new List<int> { from }; for (int p = 0; p < g.Ports.Length; p++) { int b = w.Behind(from, p, out _); if (b > 0 && b != home && b != NightRing.Ritual && w.Way(from, b).Count == 1) rooms.Add(b); }
        int room = rooms[chance.Next(rooms.Count)]; if (w.Places(room).Count == 0) return told; HunterPlace place = w.Places(room)[chance.Next(w.Places(room).Count)]; var goal = new RoomSpot(room, place.Front);
        for (int i = 0; i < used; i++) { rules.Hide(0, place.Code); rules.ComeOut(0); }
        bool isTaken = false; rules.Took = _ => { isTaken = true; return HunterRules.Lifts; };
        float unseen = 0f, hid = -1f; bool wasHunted = false, wasThere = false, sawOther = false, isTold = false; RoomSpot seen = man.At; HunterMood was = state.Mood;
        for (float t = 0f; t < 25f + Watches; t += D)
        {
            atTime(began + t);
            if (hid < 0f)
            {
                if (t > 25f) return told;
                wasHunted |= state.Mood == HunterMood.Hunts;
                if (wasHunted && man.Go(w, goal, speed))
                {
                    if (unseen < 1f && state.Mood == HunterMood.Hunts) goto Wait; if (unseen > 2f || state.Mood != HunterMood.Hunts || (man.At.At - goal.At).magnitude > 0.1f) return told;
                    told.Late = unseen;
                    if (!rules.Hide(0, place.Code)) return told;
                    hid = t; told.Counts = true; man.Speed = 0f; rules.Knows(0, out RoomSpot thinks, out _); told.Off = seen.Room == goal.Room && (seen.At - goal.At).magnitude < 2f ? 99f : thinks.Room == goal.Room ? (thinks.At - goal.At).magnitude : 99f;
                    if (isSaid) told.Say += $"seed {seed}: in place {place.Code} at {goal.At}, last seen {seen.Room} {seen.At}, he thinks {thinks.Room} {thinks.At}\n";
                }
                Wait:;
            }
            else if (t > hid + Watches || state.Mood == HunterMood.Wanders && t > hid + 25f) return told;
            prey[0] = new HunterPrey { IsLoose = true, At = man.At, Eye = 1.7f, Speed = man.Speed, Loudness = hid >= 0f && t < hid + talks ? 0.5f : 0f };
            rules.Step(D, danger, prey);
            if (hid < 0f) { rules.Knows(0, out _, out bool isSeen); if (isSeen) (unseen, seen) = (0f, man.At); else unseen += D; if (isTaken) return told; continue; }
            if (state.At.Room == seen.Room && (state.At.At - seen.At).magnitude < 2f) wasThere = true;
            if (isSaid && state.Mood != was) told.Say += $"  {t - hid:0.0} {state.Mood} in {state.At.Room} before {state.Before}{(state.IsOpening ? " opens" : "")}\n"; was = state.Mood;
            if (state.Before >= 0 && state.Before != place.Code) sawOther = true;
            if (state.Before == place.Code) { told.Before = true; if (!isTold && !wasThere && !sawOther) told.Straight = true; isTold = true; if (state.IsOpening) { told.Opened = true; return told; } }
        }
        return told;
    }

    public static readonly (string how, float speed, float talks, int used)[] Ways = { ("runs, silent", 4.7f, 0f, 0), ("creeps along", 2.7f, 0f, 0), ("runs, then talks", 4.7f, 3f, 0), ("runs, place used", 4.7f, 0f, 1), ("runs, used 3 x", 4.7f, 0f, 3) };
    public const string Head = "hour  how              | tries | stood before it | opened | straight to it | he believed him within 1 m of it, though he last saw him 2 m or more away";
    public static string Say(float danger, string how, List<Told> all)
    {
        float P(Func<Told, bool> f) => 100f * all.Count(f) / Math.Max(1, all.Count);
        return $"{danger:0.0}   {how,-16} | {all.Count,5} | {P(t => t.Before),5:0.0}% | {P(t => t.Opened),5:0.0}% | {P(t => t.Straight),5:0.0}% | {P(t => t.Off < 1f),5:0.0}%";
    }

#if UNITY_EDITOR
    // The castle as he knows it, with doors of its own, so that nothing in the scene moves.
    class Real : IHunterWorld
    {
        public readonly HunterCastle Castle = new HunterCastle(House.Now); public float Time; readonly Dictionary<(int, int), float> open = new Dictionary<(int, int), float>();
        public int Rooms => Castle.Rooms; public NpcGround Ground(int room) => Castle.Ground(room); public void Size(int room, out Vector3 low, out Vector3 high) => Castle.Size(room, out low, out high);
        public int Behind(int room, int port, out int b) => Castle.Behind(room, port, out b); public List<(int room, int port)> Way(int from, int to) => Castle.Way(from, to);
        public bool IsClear(int room, Vector3 a, Vector3 b) => Castle.IsClear(room, a, b); public bool IsLit(int room, Vector3 at) => Castle.IsLit(room, at); public IReadOnlyList<HunterPlace> Places(int room) => Castle.Places(room);
        public bool IsDoorOpen(int room, int port) => open.TryGetValue((room, port), out float until) && until > Time;
        public void Open(int room, int port) { open[(room, port)] = Time + 6f; int o = Behind(room, port, out int b); if (o >= 0) open[(o, b)] = Time + 6f; }
    }

    public static async System.Threading.Tasks.Task<string> Castle(int tries)
    {
        while (House.Now == null || Night.Now == null || Hunter.Now == null) await System.Threading.Tasks.Task.Yield();
        await System.Threading.Tasks.Task.Delay(3000);
        var w = new Real(); int home = Night.Now.Bedroom, port = Night.Now.DoorOut; float began = 0f; var said = new List<string> { Head };
        said.Add("places in the rooms: " + string.Join(", ", Enumerable.Range(0, w.Rooms).Where(r => w.Ground(r) != null && r != home && w.Way(home, r).Count > 0).Select(r => $"{House.Now.Rooms[r].Name} {w.Places(r).Count}")));
        foreach (float danger in new[] { 0.1f, 0.5f, 0.9f }) foreach (var way in Ways)
        {
            var all = new List<Told>(); var clock = System.Diagnostics.Stopwatch.StartNew();
            for (int s = 0; all.Count < tries && clock.Elapsed.TotalSeconds < 30; s++) { if (s % 200 == 0) await System.Threading.Tasks.Task.Yield(); Told t = Try(w, x => w.Time = x, began += 100f, home, port, s, danger, way.speed, way.talks, way.used, false); if (t.Counts) all.Add(t); }
            said.Add(Say(danger, way.how, all)); System.IO.File.WriteAllLines("Temp/hide.txt", said);
        }
        return string.Join("\n", said);
    }
#endif
}
