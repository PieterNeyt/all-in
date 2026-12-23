using System;
using System.Collections.Generic;
using System.Linq;

// Two bodies walk through the castle on the plan only: a door, a threshold, a room. Whoever is on a side of a door is there or beyond it.
static class CastleSim
{
    enum Kind { Goal, Dawdling, Random, Alone, Leaves, Fighting }

    const float Step = 0.05f, Swing = 2.4f;

    class Evening
    {
        public readonly CastleState State = new CastleState { Needed = 3, IsBegun = true };
        public readonly HashSet<int> Rooms = new HashSet<int> { 1 };
        public readonly HashSet<Nook> Nooks = new HashSet<Nook>();
        public int Turns, Opened, Lit;
        public float TableAt = -1f;
        public bool IsOnTime;
    }

    static void Must(bool isRight, string what)
    {
        if (!isRight) throw new Exception(what);
    }

    static Evening Play(Kind kind, int seed)
    {
        var random = new Random(seed);
        var evening = new Evening();
        CastleState state = evening.State;
        var rules = new CastleRules(state);
        // Along the way through the open door: below 0 in the room, above 0 beyond it. From -4 they stand free.
        var at = new[] { -4f, -4f };
        var wanted = new[] { -4f, -4f };
        float swung = 0f, act = 0f, solving = 0f, asked = 0f;
        int hour = state.Hour;
        for (float t = 0f; state.Struck < Ring.Midnight; t += Step)
        {
            Must(t < 60 * 20, "The evening never ends");
            int others = kind == Kind.Alone || kind == Kind.Leaves && t > 100f ? 1 : 2;
            act -= Step;
            asked -= Step;
            solving = state.Port < 0 && state.Room != Ring.Hall && state.Room != Ring.Dining ? solving + Step : 0f;
            // A puzzle takes a minute with the way in and out.
            if (kind != Kind.Random && solving > 45f && (state.Solved >> state.Room & 1) == 0 && !CastleRules.IsTableSet(state)) rules.Solve(state.Room);
            if (kind == Kind.Random && random.NextDouble() < Step / 60f && state.Room % 12 != 0) rules.Solve(state.Room);

            bool isGoing = kind == Kind.Dawdling ? solving > 120f || state.Room == Ring.Hall : (state.Solved >> state.Room & 1) == 1 || CastleRules.IsTableSet(state) || state.Room == Ring.Hall || kind == Kind.Random;
            if (state.Port < 0 && isGoing && asked <= 0f)
            {
                int port = random.Next(CastleRules.Ports(state.Room));
                if (CastleRules.IsTableSet(state) && kind != Kind.Random) port = CastleRules.WayToTable(state.Room, state.Hour);
                if (port >= 0)
                {
                    rules.Ask(state.Room, port);
                    asked = 1.5f;
                }
            }
            if (state.Port >= 0 && state.IsOpen && swung > 0.5f)
            {
                if (kind == Kind.Fighting || kind == Kind.Random)
                {
                    if (act <= 0f)
                    {
                        act = 0.6f;
                        wanted[random.Next(2)] = random.Next(3) == 0 ? 0f : random.Next(2) == 0 ? 4f : -4f;
                        if (random.Next(6) == 0) rules.Ask(state.Room, state.Port);
                        if (random.Next(6) == 0) rules.Ask(state.Behind == Ring.Stone ? state.Room : state.Behind, random.Next(3));
                    }
                }
                else wanted[0] = wanted[1] = state.Behind == Ring.Stone ? -4f : 4f;
            }
            if (state.Behind == Ring.Stone && state.Port >= 0) for (int i = 0; i < 2; i++) wanted[i] = Math.Min(wanted[i], -0.5f);
            for (int i = 0; i < 2; i++)
            {
                // The computer walks behind, and through a shut door nobody comes.
                float to = i == 1 && others == 1 ? at[0] : wanted[i], next = at[i] + Math.Clamp(to - at[i], -2.3f * Step, 2.3f * Step);
                if (state.Port < 0 || swung < 0.3f && Math.Sign(next) != Math.Sign(at[i])) next = at[i];
                at[i] = next;
            }
            if (Math.Abs(at[0] - at[1]) > 2f) at[1] = at[0] + Math.Clamp(at[1] - at[0], -2f, 2f);

            (int room, int port2, int behind) before = (state.Room, state.Port, state.Behind);
            var beyond = new[] { at[0] > 0f, at[1] > 0f };
            bool isIn = at.Any(a => Math.Abs(a) < 1.6f) && (state.Behind != Ring.Stone || state.Nook == Nook.Wall);
            rules.Tick(Step, swung <= 0f, at.Any(a => Math.Abs(a) < 2.5f), isIn, beyond[0], beyond[1]);
            swung = Math.Clamp(swung + (state.Port >= 0 && state.IsOpen ? Step : -Step) / Swing, 0f, 1f);

            if (state.Port >= 0 && before.port2 < 0)
            {
                evening.Opened++;
                at[0] = at[1] = -1.8f;
                wanted[0] = wanted[1] = -4f;
                if (state.Nook != Nook.None) evening.Nooks.Add(state.Nook);
                Must(state.Behind != CastleRules.Friends, "Walked to the friends");
                Must(state.Behind != Ring.Dining || CastleRules.IsTableSet(state), "The dining hall opened too early");
                if (state.Behind != Ring.Stone) Must(CastleRules.Behind(state.Behind, state.BehindPort, state.Hour, out int back) == state.Room && back == state.Port, "The way back leads elsewhere");
            }
            if (state.Port < 0 && before.port2 >= 0)
            {
                Must(beyond[0] == beyond[1], "Shut between the two");
                Must(state.Room == (beyond[0] ? before.behind : before.room), "The wrong room stayed");
                Must(state.Room != Ring.Stone, "Inside the stone");
                at[0] = at[1] = -4f;
            }
            if (state.Hour != hour)
            {
                Must(state.Port < 0 && swung <= 0f, "Turned with a door open");
                Must(state.Hour == hour + 1, "Turned two places");
                evening.Turns++;
                hour = state.Hour;
            }
            evening.Rooms.Add(state.Room);
            if (state.Room == Ring.Dining && evening.TableAt < 0f) evening.TableAt = t;
        }
        evening.Lit = CastleRules.Lit(state);
        evening.IsOnTime = rules.IsAtTable(at[0] > 0f && state.Port >= 0) && rules.IsAtTable(at[1] > 0f && state.Port >= 0);
        return evening;
    }

    static void Ways()
    {
        for (int hour = Ring.Evening; hour <= Ring.Midnight; hour++)
            for (int room = 0; room < 12; room++)
            {
                if (room == CastleRules.Friends) continue;
                int now = room, steps = 0;
                for (; now != Ring.Dining; steps++)
                {
                    Must(steps < 8, $"No way from {room} at {hour}");
                    now = CastleRules.Behind(now, CastleRules.WayToTable(now, hour), hour, out _);
                }
            }
        // Without a candle there is always a door that goes on.
        var state = new CastleState { Needed = 3 };
        for (state.Hour = 18; state.Hour <= 24; state.Hour++)
            for (int room = 0; room < 12; room++)
                if (room != CastleRules.Friends) Must(Enumerable.Range(0, CastleRules.Ports(room)).Any(p => !CastleRules.IsLocked(state, room, p) && CastleRules.Behind(room, p, state.Hour, out _) != Ring.Stone), $"Shut in at {room}, {state.Hour}");
    }

    static void Main(string[] args)
    {
        int count = args.Length > 0 ? int.Parse(args[0]) : 1000;
        Ways();
        foreach (Kind kind in Enum.GetValues(typeof(Kind)))
        {
            Evening[] all = Enumerable.Range(0, count).Select(i => Play(kind, i)).ToArray();
            Console.WriteLine($"{kind,-9} on time {all.Count(e => e.IsOnTime) * 100 / count,3}%  candles {all.Average(e => e.Lit):F1}  rooms {all.Average(e => e.Rooms.Count):F1}  doors {all.Average(e => e.Opened):F0}  turns {all.Average(e => e.Turns):F1} (least {all.Min(e => e.Turns)})  nooks {all.Average(e => e.Nooks.Count):F1}  at the table after {(all.Any(e => e.TableAt >= 0f) ? all.Where(e => e.TableAt >= 0f).Average(e => e.TableAt) : 0f):F0} s");
        }
    }
}
