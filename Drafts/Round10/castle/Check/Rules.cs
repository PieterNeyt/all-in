using System;
using System.Collections.Generic;
using System.Linq;

// Two people (or one and the partner of the computer) walk through the castle in straight lines, with the real CastleRules and a door that moves like Door.cs.
// Not in here: furniture, stairs, looking around for a handle, frames that take long, and the pace of a sticking hinge (its average, 1).
static class Rules
{
    const float Delta = 1f / 60f, Run = 4.3f, Walk = 2.3f, Behind = 1.3f, Touch = 1.6f, Near = 2.5f, Fits = 0.02f;
#if BEFORE
    const float SwingTime = 2.4f, Strokes = 10 * 1.6f + 4f;
    static readonly int[] gone = { };
    static void Tick(CastleRules rules, bool isShut, bool isNear, bool isIn, bool first, bool second) => rules.Tick(Delta, isShut, isNear, isIn, first, second, false);
#else
    const float SwingTime = 0.7f, Strokes = 10 * 2.3f + 4f;
    static readonly int[] gone = { 6, 7 };
    static void Tick(CastleRules rules, bool isShut, bool isNear, bool isIn, bool first, bool second) => rules.Tick(Delta, isShut, isNear, isIn, first, second);
#endif
    const int Friends = 10;
    static readonly int[] rooms = Enumerable.Range(1, 11).Where(r => r != Friends && !gone.Contains(r)).ToArray();

    // How far from one door of a room to another, along the floor. Generous: the great hall with its stairs is the longest.
    static float Across(int room, int from, int to)
    {
        if (room != Ring.Hall) return from == to ? 2f : room is 2 or 4 or 7 or 11 ? 17f : 12f;
        bool IsUp(int p) => p >= 2;
        return from == to ? 2f : IsUp(from) != IsUp(to) ? 38f : IsUp(from) ? 14f : 26f;
    }

    class Evening
    {
        public readonly CastleState State = new CastleState { Room = 1, IsBegun = true };
        public readonly CastleRules Rules;
        public float Now, Swung, Round;
        // Along the way: metres to go to the door, below zero past it. Walkers[1] is chained and follows.
        public readonly float[] To = { 6f, 6f + Behind };
        public float Pace = Run;
        bool isSlammed;

        public Evening() => Rules = new CastleRules(State);

        public void Step(bool isMoving, bool mayPass)
        {
            Now += Delta;
            if (Now > 3000f) throw new Exception($"stuck: room {State.Room}, door {State.Port}, open {State.IsOpen}, hour {State.Hour}, {To[0]:0.0} and {To[1]:0.0} m");
            for (int i = 0; i < 2; i++)
            {
                float goes = To[i] - (isMoving ? Pace * Delta : 0f);
                // The leaf stops nobody as soon as it is not shut any more; before that everybody stands before it.
                if (To[i] > 0f && goes <= 0.5f && !(mayPass && Swung > Fits)) goes = Math.Max(goes, Math.Min(To[i], 0.5f));
                To[i] = goes;
            }
            bool isOpen = State.Port >= 0 && State.IsOpen;
            if (State.Port >= 0)
            {
                if (isOpen) isSlammed = false;
                else if (State.IsSlammed) isSlammed = true;
                Swung = Math.Clamp(Swung + (isOpen ? Delta / SwingTime : -Delta / (isSlammed ? 0.2f : SwingTime)), 0f, 1f);
            }
            else Swung = 0f;
            bool In(float t) => t > -1f && t < 0.35f;
            bool isIn = State.Port >= 0 && (In(To[0]) || In(To[1])), isNear = Math.Abs(To[0]) < Near || Math.Abs(To[1]) < Near;
            int before = State.Port;
            Tick(Rules, Swung <= 0f, isNear, isIn, State.Port >= 0 && To[0] < 0f, State.Port >= 0 && To[1] < 0f);
            // Another door now: they are still far on this side of it, until whoever plays them says where they stand.
            if (before < 0 && State.Port >= 0) (To[0], To[1]) = (99f, 99f + Behind);
        }
    }

    // From the touch to the moment the first one is past the door. Before: how long since they came through the last one, or -1 for a first door.
    static float Wait(bool isSecondDoor, bool isHourLate, float round, out float half)
    {
        var e = new Evening();
        e.State.Room = 3;
        e.State.Hour = e.State.Struck = 19;
        e.State.Clock = 19.1f;
        e.To[0] = Touch;
        e.To[1] = Touch + Behind;
        for (int i = 0; i < 60; i++) e.Step(false, false);
        int port = CastleRules.Next;
        if (isSecondDoor)
        {
            e.Rules.Ask(3, port);
            e.Step(false, false);
            (e.To[0], e.To[1]) = (Touch, Touch + Behind);
            while (e.To[1] > -1.1f || e.To[0] > -1.1f) e.Step(true, true);
            if (isHourLate) e.State.Clock = 20.01f;
        }
        float touched = e.Now;
        for (float t = 0f; t < round; t += Delta) e.Step(false, false);
        int from = isSecondDoor ? 4 : 3;
        e.Rules.Ask(from, port);
        half = -1f;
        while (e.Now - touched < 20f)
        {
            // Every room has its own door: both stand before the new one as soon as it is that one.
            bool isIt = e.State.Port == port && e.State.Room == from;
            if (isIt && e.To[0] > 50f) (e.To[0], e.To[1]) = (Touch, Touch + Behind);
            e.Step(false, false);
            if (half < 0f && isIt && e.Swung > Fits) return Finish(e, touched, ref half);
        }
        return -1f;
    }

    static float Finish(Evening e, float touched, ref float half)
    {
        float first = e.Now - touched;
        while (e.Swung < 0.5f) e.Step(false, false);
        half = e.Now - touched;
        return first;
    }

    static readonly Random random = new Random(24);

    // A whole evening. They pick a door at random, most often another one, and at midnight follow the way to the table. Returns seconds after midnight, and what went wrong.
    static (float late, string wrong, HashSet<int> seen, int doors, float stood) Play(float pace, bool isAlone, float stays)
    {
        var e = new Evening { Pace = pace };
        var seen = new HashSet<int> { 1 };
        int doors = 0, room = 1, came = -1;
        float midnight = -1f, stood = 0f;
        bool IsServed() => CastleRules.IsServed(e.State);
        (e.State.Hour, e.State.Struck, e.State.Clock) = (18, 18, 18f);
        while (true)
        {
            bool isServed = CastleRules.IsServed(e.State);
            if (isServed && midnight < 0f) midnight = e.Now;
            var open = new List<int>();
            for (int p = 0; p < CastleRules.Ports(room); p++)
                if (CastleRules.Behind(room, p, e.State.Hour, out _) != Ring.Stone && !CastleRules.IsLocked(e.State, room, p)) open.Add(p);
            if (open.Count == 0) return (0f, $"no door in room {room} at {e.State.Hour}", seen, doors, stood);
            int port = isServed ? CastleRules.WayToTable(room, e.State.Hour) : open[random.Next(open.Count)];
            if (port == came && open.Count > 1 && !isServed && random.NextDouble() < 0.8) port = open.First(p => p != came);
            // The way through the room; the other one hangs back now and then.
            float way = (came < 0 ? 6f : Across(room, came, port)) + (isServed ? 0f : (float)random.NextDouble() * stays * pace);
            float lag = isAlone ? Behind : (float)random.NextDouble() * 1.55f;
            for (float gone = 0f; gone < way - Touch; gone += pace * Delta) e.Step(true, true);
            // Back through the door they came by, while it still stands open: nobody touches it then, they only walk. Here they wait until it is shut.
            bool isBack = false;
            while (e.State.Port >= 0 && e.State.Behind == room && e.State.BehindPort == port)
            {
                isBack = true;
                e.Step(true, true);
            }
            float arrived = e.Now, asked = -9f;
            // Touched again every second while it stays shut, as somebody does.
            int from = room;
            while (!(e.State.Port >= 0 && e.State.IsOpen && e.State.Room == from && e.State.Port == port))
            {
                if (e.Now - asked > 1f)
                {
                    asked = e.Now;
                    e.Rules.Ask(from, port);
                }
                e.Step(true, true);
                if (e.Now - arrived > 30f) return (0f, $"door {port} of room {from} stays shut at {e.State.Hour}", seen, doors, stood);
                // The castle moved while they stood there, and this door has nothing behind it now: they choose again.
                if (e.State.Port < 0 && (CastleRules.Behind(from, port, e.State.Hour, out _) == Ring.Stone || CastleRules.IsLocked(e.State, from, port))) break;
                if (!isServed && e.State.Hour >= Ring.Midnight) break;
            }
            if (e.State.Port != port || e.State.Room != from || !e.State.IsOpen) continue;
            // It moved just before the door opened: a small room without a way on. They look, and turn around.
            if (e.State.Behind == Ring.Stone)
            {
                came = port;
                for (float t = 0f; t < 1f; t += Delta) e.Step(false, false);
                continue;
            }
            if (!isBack) stood = Math.Max(stood, e.Now - arrived);
            (e.To[0], e.To[1]) = (Touch, Touch + lag);
            int behind = e.State.Behind, behindPort = e.State.BehindPort;
            // Now and then somebody stops on the threshold.
            float still = random.NextDouble() < 0.1 && !isServed ? 4f : 0f;
            bool isTaken = false;
            while (!isTaken && (e.To[0] > 0f || e.To[1] > 0f))
            {
                bool isStill = still > 0f && e.To[1] < 0.2f;
                if (isStill) still -= Delta;
                e.Step(!isStill, true);
                // At midnight the big doors take the turn of a door in the hall that nobody went through yet.
                isTaken = IsServed() && e.To[0] > 0f && e.To[1] > 0f && !(e.State.Room == from && e.State.Port == port);
                if (!isTaken && !e.State.IsOpen && e.Swung <= 0f && e.To[0] > 0f != e.To[1] > 0f) return (0f, $"shut between the two in room {from}", seen, doors, stood);
            }
            if (isTaken) continue;
            (room, came, doors) = (behind, behindPort, doors + 1);
            seen.Add(room);
            if (room == Ring.Dining) return (e.Now - midnight, "", seen, doors, stood);
            if (e.Now > 2000f) return (0f, "never at the table", seen, doors, stood);
        }
    }

    static void Main()
    {
        foreach ((string name, bool isSecond, bool isLate) in new[] { ("first door", false, false), ("next door, right after the last one", true, false), ("the same, and the castle has to move", true, true) })
            foreach (float round in new[] { 0f, 0.1f })
            {
                float first = Wait(isSecond, isLate, round, out float half);
                Console.WriteLine($"{name}{(round > 0f ? ", guest with 0.1 s round trip" : "")}: walk through after {first:0.00} s, half open after {half:0.00} s");
            }
        Console.WriteLine($"an evening until midnight: {(Ring.Midnight - Ring.Evening) * CastleRules.HourLength:0} s");

        for (int hour = Ring.Evening; hour <= Ring.Midnight; hour++)
        {
            string Name(int r) => r == Ring.Stone ? "stone" : r == Friends ? "friends" : r.ToString();
            var hall = Enumerable.Range(0, 4).Select(p => Name(CastleRules.Behind(0, p, hour, out _)));
            int toHall = rooms.Count(r => CastleRules.Behind(r, CastleRules.ToHall, hour, out _) == 0);
            // Everything that can be reached from every room, over doors that open.
            var state = new CastleState { Hour = hour, Struck = hour };
            int least = rooms.Append(0).Min(r => Reached(state, r));
            int dead = rooms.Count(r => Enumerable.Range(0, 3).Select(p => CastleRules.Behind(r, p, hour, out _)).Where(b => b != Ring.Stone && b != Friends).Distinct().Count() < 2);
            int longest = rooms.Append(0).Max(r => Steps(r, hour));
            Console.WriteLine($"{hour}: hall doors {string.Join(", ", hall)}; {toHall} of {rooms.Length} rooms open to the hall; from every room {least} of {rooms.Length + 1} places; dead ends {dead}; most doors to the table {longest}");
        }

        foreach ((string name, float pace, bool isAlone, float stays) in new[] { ("two running", Run, false, 0f), ("two walking", Walk, false, 6f), ("alone, running", Run, true, 0f), ("alone, walking", Walk, true, 6f) })
        {
            var all = Enumerable.Range(0, 1000).Select(_ => Play(pace, isAlone, stays)).ToArray();
            var good = all.Where(a => a.wrong == "").OrderBy(a => a.late).ToArray();
            foreach (var bad in all.Where(a => a.wrong != "").GroupBy(a => a.wrong).Take(5)) Console.WriteLine($"  WRONG {bad.Count()}x {bad.Key}");
            if (good.Length == 0) continue;
            Console.WriteLine($"{name}: {good.Length} of {all.Length} at the table; after midnight {good[good.Length / 2].late:0.0} s, 95% {good[good.Length * 95 / 100].late:0.0} s, worst {good[^1].late:0.0} s, too late (> {Strokes:0} s) {good.Count(g => g.late > Strokes)}; rooms seen {good.Average(g => g.seen.Count(r => r != 0 && r != 12)):0.0}, doors {good.Average(g => g.doors):0}, longest before a door {good.Max(g => g.stood):0.0} s");
        }
    }

    static int Reached(CastleState state, int from)
    {
        var seen = new HashSet<int> { from };
        var line = new Queue<int>(seen);
        while (line.Count > 0)
        {
            int now = line.Dequeue();
            for (int p = 0; p < CastleRules.Ports(now); p++)
            {
                int behind = CastleRules.Behind(now, p, state.Hour, out _);
                if (behind != Ring.Stone && behind != Ring.Dining && !CastleRules.IsLocked(state, now, p) && seen.Add(behind)) line.Enqueue(behind);
            }
        }
        return seen.Count;
    }

    static int Steps(int room, int hour)
    {
        int steps = 0;
        for (; room != Ring.Dining && steps < 20; steps++) room = CastleRules.Behind(room, CastleRules.WayToTable(room, hour), hour, out _);
        return steps;
    }
}
