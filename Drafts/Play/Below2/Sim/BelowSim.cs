using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static BelowLook;

// Bots play it from the first door to the last, many times over: together, alone in both bodies, and with somebody who leaves halfway.
static class BelowSim
{
    const float Delta = 1f / 30f, TooLong = 1500f;

    static int failed;

    static void Main()
    {
        CheckMap();
        CheckTraps();
        foreach (float clumsy in new[] { 0f, 0.5f, 1f })
            foreach (string who in new[] { "together", "alone big", "alone thin", "leaves" }) Play(who, clumsy);
        Lazy();
        CaughtBoth();
        CheckJumps();
        Console.WriteLine(failed == 0 ? "ALL GOOD" : $"{failed} FAILED");
        Environment.Exit(failed == 0 ? 0 : 1);
    }

    static void Check(bool isGood, string what)
    {
        if (isGood) return;
        failed++;
        Console.WriteLine("  WRONG: " + what);
    }

    // Every way of the map is wide enough for the broad one.
    static void CheckMap()
    {
        for (int i = 0; i < BelowMap.WayCount; i++)
        {
            (int a, int b) = BelowMap.Way(i);
            Vector3 from = BelowMap.Places[a], to = BelowMap.Places[b];
            string hit = "";
            for (float t = 0f; t <= 1f; t += 0.01f)
                foreach (Box box in World.Boxes)
                    if (box.IsNear(Vector3.Lerp(from, to, t), 0.36f)) hit = box.Name;
            Check(hit == "", $"the way from {a} to {b} runs into {hit}");
        }
        var way = new List<Vector3>();
        for (int i = 0; i < BelowMap.Places.Length; i++)
        {
            BelowMap.Find(BelowMap.Places[0], i, way);
            Check(way[way.Count - 1] == BelowMap.Places[i], $"no way to {i}");
        }
    }

    static void CheckTraps()
    {
        // Whoever walks through at the right moment gets past, whoever waits in the middle does not.
        int past = 0, all = 0;
        for (float start = 0f; start < BladePeriod; start += 0.05f)
        {
            bool isHit = false;
            for (float t = 0f; t < 1.2f; t += 0.02f) isHit |= IsStruck(start + t, BelowMap.Comfort + new Vector3(3.85f, 0f, 1.9f + t * 2.3f), 0.34f);
            all++;
            if (!isHit) past++;
        }
        Console.WriteLine($"blade: {100 * past / all}% of the moments are good ones for the big one");
        Check(past * 100 / all is > 30 and < 85, "the blade is too easy or too hard");
        var now = new BelowState { Step = BelowStep.Second, Press = 0.999f };
        Vector3 below = BelowMap.Places[BelowMap.LeverA];
        Check(!IsCrushed(now, below, 0.8f) && IsCrushed(now, below, 1.15f), "only the big one fits below the press");
    }

    static void Play(string who, float clumsy)
    {
        var times = new List<float>();
        var steps = new float[7];
        int caught = 0, harms = 0, timeUps = 0, runs = 60;
        for (int seed = 0; seed < runs; seed++)
        {
            var game = new Game(seed, clumsy, who == "alone big" ? Thin : who == "alone thin" ? Big : Nobody);
            float leaves = who == "leaves" ? 40f + seed * 7f : float.MaxValue;
            while (game.Rules.Now.Step != BelowStep.Gone && game.Time < TooLong)
            {
                if (game.Time > leaves) (game.Alone, leaves) = (seed % 2, float.MaxValue);
                game.Step();
                if ((int)game.Rules.Now.Step < 7) steps[(int)game.Rules.Now.Step] += Delta / runs;
            }
            Check(game.Rules.Now.Step == BelowStep.Gone, $"{who}, clumsy {clumsy}, seed {seed}: stuck at {game.Rules.Now.Step}, {game.Tell()}");
            times.Add(game.Time);
            (caught, harms, timeUps) = (caught + game.Caught, harms + game.Harms, timeUps + game.TimeUps);
        }
        times.Sort();
        Console.WriteLine($"{who,-11} clumsy {clumsy:0.0}: {times[0] / 60f:0.0} / {times[runs / 2] / 60f:0.0} / {times[runs - 1] / 60f:0.0} min, caught {caught / (float)runs:0.0}, not helped in time {timeUps / (float)runs:0.0}, hurt {harms / (float)runs:0.0}, seconds per step {string.Join(" ", steps.Take(6).Select(s => $"{s:0}"))}");
    }

    // Two people who do nothing at all still end up somewhere fine.
    static void Lazy()
    {
        var game = new Game(5, 0f, Nobody) { IsLazy = true };
        while (game.Time < 600f) game.Step();
        Console.WriteLine($"doing nothing for ten minutes: caught {game.Caught}, hints {game.Rules.Now.Hint}, {game.Tell()}");
        Check(game.Rules.Now.Hint > 10, "nobody helps whoever does nothing");
    }

    static void CaughtBoth()
    {
        var game = new Game(9, 0f, Nobody) { IsLazy = true };
        game.Step();
        for (int i = 0; i < 2; i++) (game.Rules.Now.Bound[i].By, game.Rules.Now.Bound[i].Straps, game.Rules.Now.Bound[i].Left, game.Rules.Now.Bound[i].Hook) = (BelowHold.Rail, 3, 60f, 3 + i * 3);
        float start = game.Time;
        while (game.Rules.Now.Bound.Any(b => b.By != BelowHold.None) && game.Time < start + 60f) game.Step();
        Check(game.Time < start + 12f, "both hang for too long");
    }

    static void CheckJumps()
    {
        for (int i = 0; i < 6; i++)
        {
            var game = new Game(i, 0f, i % 2 == 0 ? Nobody : Big);
            game.Jump((BelowStep)i);
            while (game.Rules.Now.Step != BelowStep.Gone && game.Time < TooLong) game.Step();
            Check(game.Rules.Now.Step == BelowStep.Gone, $"from {(BelowStep)i} it does not end: {game.Tell()}");
        }
    }
}

class Box
{
    public string Name;
    public Vector3 Low, High;

    public bool IsNear(Vector3 p, float radius)
    {
        if (High.y < 0.31f || Low.y > 1.55f) return false;
        float x = Mathf.Max(0f, Mathf.Max(Low.x - p.x, p.x - High.x)), z = Mathf.Max(0f, Mathf.Max(Low.z - p.z, p.z - High.z));
        return x * x + z * z < radius * radius;
    }

    public bool Hits(Vector3 a, Vector3 b)
    {
        float from = 0f, to = 1f;
        for (int i = 0; i < 3; i++)
        {
            float way = b[i] - a[i];
            if (Mathf.Abs(way) < 1e-6f)
            {
                if (a[i] < Low[i] || a[i] > High[i]) return false;
                continue;
            }
            float s = (Low[i] - a[i]) / way, e = (High[i] - a[i]) / way;
            (from, to) = (Mathf.Max(from, Mathf.Min(s, e)), Mathf.Min(to, Mathf.Max(s, e)));
        }
        return from <= to;
    }
}

static class World
{
    public static readonly Box[] Boxes = Make();

    // The boxes of Kitchen.Boxes and TortureRoom.Boxes.
    static Box[] Make()
    {
        var all = new List<Box>();
        Vector3 at = Vector3.zero;
        void Add(string name, float x0, float x1, float y0, float y1, float z0, float z1) => all.Add(new Box { Name = name, Low = at + new Vector3(x0, y0, z0), High = at + new Vector3(x1, y1, z1) });
        Add("south", -8, 8, 0, 6, -5, -4.5f); Add("north", -8, 8, 0, 6, 4.5f, 5);
        Add("west", -8, -7.5f, 0, 6, -5, 0.2f); Add("west", -8, -7.5f, 0, 6, 2.6f, 5); Add("east", 7.5f, 8, 0, 6, -5, -3.2f); Add("east", 7.5f, 8, 0, 6, -0.8f, 5);
        Add("cold", 3.6f, 4, 0, 3.9f, 1, 1.5f); Add("cold", 3.6f, 4, 0, 3.9f, 2.6f, 4.5f); Add("cold", 3.6f, 4, 2.2f, 3.9f, 1.5f, 2.6f); Add("cold", 4, 7.5f, 0, 3.9f, 1, 1.4f);
        Add("range", -4, 1.2f, 0, 0.95f, 3.3f, 4.5f); Add("cauldrons", -3.95f, 1.15f, 0.95f, 1.7f, 3.4f, 4.5f);
        Add("shaft", -7.5f, -5.7f, 0, 0.28f, 3.4f, 4.5f); Add("shaft", -7.5f, -7.1f, 0, 3, 3.4f, 4.5f); Add("shaft", -6.1f, -5.7f, 0, 3, 3.4f, 4.5f); Add("shaft", -7.1f, -6.1f, 1.5f, 3, 3.4f, 4.5f);
        Add("block", -1.6f, -0.4f, 0, 0.95f, -1.02f, -0.18f); Add("pantry", -7.5f, -7.08f, 0, 2.25f, -4.35f, -0.65f); Add("washing", -6.85f, -4.95f, 0, 0.95f, -4.5f, -3.88f);
        Add("grinder", 3.55f, 4.85f, 0, 1.6f, -4.15f, -3.35f); Add("trolley", -5.62f, -4.78f, 0.8f, 1, -2.9f, -1.3f); Add("ice", 5, 6.35f, 0, 0.9f, 3.75f, 4.5f);
        at = BelowMap.Comfort;
        Add("south", -8, 8, 0, 8, -7, -6.5f); Add("north", -8, 8, 0, 8, 6.5f, 7);
        Add("west", -8, -7.5f, 0, 8, -7, -4.6f); Add("west", -8, -7.5f, 0, 8, -2.2f, 7); Add("east", 7.5f, 8, 0, 8, -7, -4.6f); Add("east", 7.5f, 8, 0, 8, -2.2f, 7);
        Add("alcove", -4.5f, -4.1f, 0, 4.4f, 3.5f, 6.5f); Add("corner", 0, 0.4f, 0, 2.6f, 2.6f, 6.5f);
        foreach (float z in new[] { 2.6f, 3.4f }) { Add("low", 0.4f, 3.25f, 0, 1.5f, z, z + 0.4f); Add("low", 4.45f, 7.5f, 0, 1.5f, z, z + 0.4f); }
        Add("rack", -2.5f, 0.5f, 0, 0.85f, -0.6f, 0.4f); Add("wheel", -0.65f, 1.05f, 0, 1.9f, -0.9f, -0.65f);
        Add("maiden", -2.69f, -2.61f, 0, 2.5f, 5.17f, 6.32f); Add("maiden", -1.59f, -1.51f, 0, 2.5f, 5.17f, 6.32f); Add("maiden", -2.68f, -1.52f, 0, 2.5f, 6.24f, 6.32f);
        Add("chair", 6.1f, 7, 0, 1.6f, -1, -0.1f); Add("bath", 5.45f, 6.05f, 0, 0.3f, -0.85f, -0.25f); Add("desk", 1.75f, 3.65f, 0, 1.08f, -5.2f, -4.55f); Add("lounger", 5, 7, 0, 0.8f, 4.95f, 5.75f);
        Add("cage", -5.3f, -4.3f, 0.55f, 2.7f, -1, 0); Add("trolley", -3.25f, -2.55f, 0, 0.95f, -1.95f, -1.5f); Add("slippers", -6.95f, -4.55f, 0, 1.35f, -6.5f, -6.1f);
        return all.ToArray();
    }
}

class Game : IBelowWorld
{
    public BelowRules Rules;
    public int Alone, Caught, Harms, TimeUps;
    public float Time;
    public bool IsLazy;

    readonly Vector3[] rail = { new Vector3(4.7f, 3.5f, 3f), new Vector3(4.7f, 3.5f, 0f), new Vector3(-4.8f, 3.5f, 0f), new Vector3(-4.8f, 3.5f, -1.2f), new Vector3(6.6f, 3.5f, -1.2f), new Vector3(6.6f, 3.5f, 3f) };
    readonly System.Random chance;
    readonly float clumsy;
    readonly BelowBody[] bodies = new BelowBody[2];
    readonly List<Vector3>[] ways = { new List<Vector3>(), new List<Vector3>() };
    readonly int[] goals = { -1, -1 }, frees = new int[2];
    readonly float[] down = new float[2], thinks = new float[2], struck = new float[2];
    readonly bool[] runs = new bool[2];

    public Game(int seed, float clumsy, int alone)
    {
        (chance, this.clumsy, Alone) = (new System.Random(seed * 7919 + 13), clumsy, alone);
        Rules = new BelowRules(this, rail, seed);
        for (int i = 0; i < 2; i++) bodies[i] = new BelowBody { Place = BelowMap.Places[BelowMap.Entry] + Vector3.forward * i * 0.6f, CanStand = true };
    }

    public void Jump(BelowStep step)
    {
        Rules = BelowRules.At(step, this, rail, 3, Rules.Now);
        if (step != BelowStep.Kitchen) for (int i = 0; i < 2; i++) bodies[i].Place = BelowMap.Places[BelowMap.In];
    }

    public bool IsClear(Vector3 from, Vector3 to) => !World.Boxes.Any(b => b.Hits(from, to)) && !(Rules.Now.Cold < 0.5f && new Box { Low = new Vector3(3.55f, 0f, 1.5f), High = new Vector3(3.65f, 2.2f, 2.6f) }.Hits(from, to));
    public void Say(string what)
    {
        if (what == "caught") Caught++;
        if (what is "unripe" or "taller") TimeUps++;
    }
    public void Blink() { }
    // Three stages and one lies down; the straps give way or the friend comes.
    readonly int[] stages = new int[2];
    public void Harm(int body)
    {
        Harms++;
        if (++stages[body] < 3) return;
        stages[body] = 1;
        down[body] = 25f;
        bodies[body].CanStand = false;
        bodies[body].Place = BelowMap.Comfort + new Vector3(5.6f, 0f, -0.55f);
    }

    public string Tell() => $"big at {BelowMap.Nearest(bodies[0].Place)} {Rules.Now.Bound[0].By}, thin at {BelowMap.Nearest(bodies[1].Place)} {Rules.Now.Bound[1].By}, cold {Rules.Now.ColdBy}, key {Rules.Now.HasKey}, cleaver {Rules.Now.CleaverBy}, host at {BelowMap.Nearest(Rules.HostAt)} {Rules.Now.Work}";

    public void Step()
    {
        Time += 1f / 30f;
        const float delta = 1f / 30f;
        BelowState now = Rules.Now;
        // Alone you are always the one who can still walk.
        if (Alone >= 0 && (now.Bound[1 - Alone].By != BelowHold.None || !bodies[1 - Alone].CanStand) && now.Bound[Alone].By == BelowHold.None && bodies[Alone].CanStand) Alone = 1 - Alone;
        for (int i = 0; i < 2; i++)
        {
            struck[i] -= delta;
            if (!bodies[i].CanStand && (down[i] -= delta) < 0f) bodies[i].CanStand = true;
            if (now.Bound[i].Frees != frees[i])
            {
                frees[i] = now.Bound[i].Frees;
                bodies[i].Place = now.Bound[i].FreeAt;
                ways[i].Clear();
                goals[i] = -1;
            }
            if (now.Bound[i].By != BelowHold.None || !bodies[i].CanStand)
            {
                bodies[i].Speed = 0f;
                ways[i].Clear();
                goals[i] = -1;
                continue;
            }
            if (i == Alone) Computer(i, delta);
            else if (!IsLazy) Human(i, delta);
            if (i == Alone || struck[i] > 0f) continue;
            float tall = i == Big ? bodies[i].IsLow ? 0.8f : 1.6f : bodies[i].IsLow ? 1.15f : 1.95f;
            bool isCrushed = IsCrushed(now, bodies[i].Place, tall);
            if (isCrushed || IsStruck(now.Clock, bodies[i].Place, i == Big ? 0.34f : 0.22f))
            {
                struck[i] = 2f;
                Rules.Use(isCrushed ? BelowUse.Crushed : BelowUse.Struck, i);
                if (isCrushed) (bodies[i].Place, goals[i]) = (BelowMap.Places[BelowMap.Alcove], -1);
            }
        }
        Rules.Step(bodies[0], bodies[1], Alone, delta);
        Vector3 host = Rules.HostAt;
        if (float.IsNaN(host.x) || float.IsNaN(Rules.HostFaces)) throw new Exception("the host is lost");
    }

    void Computer(int i, float delta)
    {
        Vector3 other = bodies[1 - i].Place;
        if (Rules.Errand >= 0) Go(i, Rules.Errand, 2.3f, false, delta);
        else if (Vector3.Distance(other, bodies[i].Place) > 1.6f) Go(i, BelowMap.Nearest(other), 2.3f, false, delta);
        else bodies[i].Speed = 0f;
    }

    bool Go(int i, int goal, float speed, bool isLow, float delta)
    {
        ref BelowBody body = ref bodies[i];
        if (goals[i] != goal)
        {
            goals[i] = goal;
            BelowMap.Find(body.Place, goal, ways[i]);
        }
        (body.IsLow, body.Speed) = (isLow, 0f);
        if (ways[i].Count == 0) return true;
        Vector3 to = ways[i][0];
        bool isDoor(Vector3 a, Vector3 b) => IsInCold(a) != IsInCold(b);
        if (isDoor(body.Place, to) && Rules.Now.Cold < 0.7f) return false;
        // Looks for the blade first, or not.
        if (i != Alone && IsAtBlade(body.Place, to) && chance.NextDouble() > clumsy * 0.1f && !IsSafe(i, body.Place, to, speed)) return false;
        body.Speed = speed;
        body.Place = Vector3.MoveTowards(body.Place, to, speed * delta);
        if (Vector3.Distance(body.Place, to) < 0.02f) ways[i].RemoveAt(0);
        return false;
    }

    static bool IsAtBlade(Vector3 a, Vector3 b) => Flat(a, BelowMap.Places[BelowMap.BladeFrom]) < 0.05f && b.z > a.z + 1f || Flat(a, BelowMap.Places[BelowMap.BladeTo]) < 0.05f && b.z < a.z - 1f;

    bool IsSafe(int i, Vector3 a, Vector3 b, float speed)
    {
        for (float t = 0f; t < 1.4f; t += 0.03f) if (IsStruck(Rules.Now.Clock + t, Vector3.MoveTowards(a, b, t * speed), i == Big ? 0.34f : 0.22f)) return false;
        return true;
    }

    // Somebody who knows what to do, thinks a while before each thing, and is not always careful.
    void Human(int i, float delta)
    {
        BelowState now = Rules.Now;
        bodies[i].Speed = 0f;
        thinks[i] -= delta;
        if (thinks[i] > 0f) return;
        (int goal, BelowUse? use, bool isLow) = Plan(i);
        bool isNear = Rules.IsHostHere && Vector3.Distance(Rules.HostAt, bodies[i].Place) < 7f;
        // Stands still behind something while he looks.
        if (Rules.IsHostHere && Rules.Noticed[i] > 0.35f && chance.NextDouble() > clumsy && goal != BelowMap.InMaiden)
        {
            goal = Rules.Now.Step == BelowStep.Kitchen ? BelowMap.SouthWest : BelowMap.BehindDesk;
            use = null;
        }
        if (chance.NextDouble() < 0.02) runs[i] = chance.NextDouble() < clumsy * 0.4;
        float speed = isLow || isNear && !runs[i] && now.Step == BelowStep.Kitchen ? 1.1f : runs[i] ? 4.3f : 2.3f;
        if (goal >= 0 && !Go(i, goal, speed, speed < 2f, delta)) return;
        if (use == null) return;
        Rules.Use(use.Value, i);
        thinks[i] = 0.4f + (float)chance.NextDouble() * (2f + clumsy * 8f);
    }

    (int, BelowUse?, bool) Plan(int i)
    {
        BelowState now = Rules.Now;
        int other = 1 - i;
        bool isBig = i == Big, isAlone = Alone >= 0;
        if (now.Bound[other].By == BelowHold.Rack) return (BelowMap.Wheel, BelowUse.Free, false);
        if (now.Bound[other].By == BelowHold.Rail)
        {
            Vector3 at = HookAt(rail, Length(rail), now.Bound[other].Hook, now.Clock, out _);
            return at.z > 0.6f ? (-1, null, false) : (BelowMap.Nearest(at), BelowUse.Free, true);
        }
        switch (now.Step)
        {
            case BelowStep.Kitchen:
                bool isIn = IsInCold(bodies[i].Place), isMateIn = IsInCold(bodies[other].Place);
                if (!now.HasKey || isIn || isMateIn)
                {
                    if (isBig) return (BelowMap.ColdDoor, now.ColdBy < 0 ? BelowUse.Cold : null, true);
                    if (now.HasKey) return isIn && now.ColdBy < 0 && now.Cold < 0.5f ? (-1, BelowUse.Cold, false) : (BelowMap.ColdDoor, null, true);
                    if (now.ColdBy < 0) return (BelowMap.ColdDoor, isAlone ? BelowUse.Cold : null, true);
                    return (BelowMap.InCold, BelowUse.Key, true);
                }
                if (now.CleaverBy < 0)
                {
                    bool isAway = Vector3.Distance(Rules.HostAt, BelowMap.Places[BelowMap.Block]) > 4f;
                    if (isBig && !isAlone) return (BelowMap.Waiter, isAway ? null : BelowUse.Bell, true);
                    return isAway ? (BelowMap.BlockSouth, BelowUse.Cleaver, true) : (BelowMap.SouthWest, null, true);
                }
                return (BelowMap.NextDoor, i == now.CleaverBy || isAlone ? BelowUse.Door : null, true);
            case BelowStep.Tool: return !now.IsShutIn ? (BelowMap.Corner, null, false) : (BelowMap.Tool, i == now.CleaverBy || isAlone ? BelowUse.Tool : null, false);
            case BelowStep.First when isBig: return (BelowMap.Plate, now.IsPulledA && now.A > 0.9f ? BelowUse.LeverB : null, false);
            case BelowStep.First: return now.IsPulledA || now.Press > 0.1f || !now.IsPlateDown ? (BelowMap.Alcove, null, false) : (BelowMap.LeverA, BelowUse.LeverA, false);
            case BelowStep.Second when isBig: return (BelowMap.LeverA, Flat(bodies[other].Place, BelowMap.Places[BelowMap.LeverB]) < 0.6f ? BelowUse.LeverA : null, true);
            case BelowStep.Second: return (BelowMap.LeverB, now.IsPulledA ? BelowUse.LeverB : null, false);
            case BelowStep.Maiden when isBig: return now.IsLidShut || Rules.IsHostHere ? (BelowMap.BehindDesk, null, true) : (BelowMap.Maiden, now.IsOccupied ? BelowUse.Lid : null, false);
            case BelowStep.Maiden: return (BelowMap.InMaiden, null, false);
            default:
                if (Flat(bodies[i].Place, BelowMap.Places[BelowMap.Out]) < 0.1f) bodies[i].Place += Vector3.right * 1.5f;
                return bodies[i].Place.x > BelowMap.Comfort.x + 7.6f ? (-1, null, false) : (BelowMap.Out, null, false);
        }
    }
}
