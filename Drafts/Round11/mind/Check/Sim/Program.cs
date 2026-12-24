using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

// One night with one hunter. Counts what the report needs.
public class Night
{
    public const float Length = 300f, Delta = 0.05f;
    public readonly World World;
    public HunterRules Hunter;
    public readonly List<Person> People = new List<Person>();
    public float Left = Length;
    public int Lost, Freed, Together;
    public bool IsDemon => Left <= 0f;
    public bool IsEverybodyIn => People.TrueForAll(p => p.IsTied || !p.IsOutside);

    // What happened, by minute; the last one is overtime.
    public readonly int[] CaughtAt = new int[6], HuntsAt = new int[6];
    public readonly List<float> Hunts = new List<float>(), DoorBlocked = new List<float>();
    public int HidesHunted, FoundHunted, HidesCalm, FoundCalm, Meetings, OutsideAtEnd, SavedAfterEnd, Doors;
    public float Overtime, Nearest = 1e9f, LongestStill, LongestTrapped, NearSeconds, FirstHunt = -1f;
    readonly Dictionary<Person, bool> hidden = new Dictionary<Person, bool>();
    readonly bool[] wasOutside = new bool[4];
    float hunt, blocked, still, trapped;
    bool wasNear;
    // For the table: seconds somebody loose is outside, by minute; and hunts that ended in a catch, by the minute they began.
    public readonly float[] OutsideFor = new float[6];
    public readonly int[] Taken = new int[6];
    public float FirstMeeting = -1f, LongestFrozen, LongestCamp;
    int huntBegan;
    float frozen, camp;
    string frozenAs = "";
    public string FrozenAs = "";
    public readonly Dictionary<string, int> How = new Dictionary<string, int>();
    Vector3 before;

    public Night(World world, int players, int unlocked, int seed, bool startsLate = false)
    {
        World = world;
        var chance = new System.Random(seed);
        World.Deal(chance, unlocked);
        Together = players;
        Hunter = new HunterRules(world, new HunterState(), World.Bedroom, World.HomePort, chance.Next());
        for (int i = 0; i < players; i++) People.Add(new Person(this, i, new System.Random(chance.Next())));
        World.Set(World.Bedroom, World.HomePort, true);
        if (startsLate) foreach (Person person in People) do person.PutOutside(Somewhere(chance)); while (person.At.Room == World.Hall);
        Hunter.Took = body =>
        {
            Person person = People[body];
            (person.IsTied, person.Caught) = (true, person.Caught + 1);
            CaughtAt[Minute]++;
            Taken[huntBegan]++;
            How[person.HowTaken] = How.GetValueOrDefault(person.HowTaken) + 1;
            person.PutHome();
        };
        Hunter.Grabbed = body =>
        {
            People[body].HowTaken = hidden.ContainsKey(People[body]) ? "in a hiding place" : $"{People[body].Now}";
            HideEnds(People[body], true);
        };
        Hunter.Begin(Prey());
        Nearest = People.Min(p => p.Far(Hunter.State.At));
        if (!startsLate) return;
        // His first quiet seconds are long over.
        for (float t = 0f; t < 46f; t += Delta) Hunter.Step(Delta, 0.95f, new HunterPrey[4]);
        foreach (Person person in People) while (person.At.Room == World.Hall || person.Far(Hunter.State.At) < 10f) person.PutOutside(Somewhere(chance));
        Nearest = People.Min(p => p.Far(Hunter.State.At));
        foreach (Person person in People) (person.StartsHome, person.StartsHim) = (person.Far(new RoomSpot(World.Hall, World.All[World.Hall].Ground.Ports[0])), person.Far(Hunter.State.At));
        Left = 0f;
    }

    RoomSpot Somewhere(System.Random chance)
    {
        while (true)
        {
            int room = World.Accessible[chance.Next(World.Accessible.Count)];
            SimRoom one = World.All[room];
            var at = new Vector3(one.Low.x + (one.High.x - one.Low.x) * (float)chance.NextDouble(), (float)chance.NextDouble() * one.High.y, one.Low.z + (one.High.z - one.Low.z) * (float)chance.NextDouble());
            if (one.Ground.Stands(at, 0.35f, out Vector3 floor)) return new RoomSpot(room, floor);
        }
    }

    int Minute => IsDemon ? 5 : Math.Min(4, (int)((Length - Left) / 60f));

    HunterPrey[] Prey()
    {
        var prey = new HunterPrey[4];
        foreach (Person person in People) prey[person.Body] = person.AsPrey;
        return prey;
    }

    public void HideBegins(Person who) => hidden[who] = who.IsHunted;

    public void HideEnds(Person who, bool isFound)
    {
        if (!hidden.Remove(who, out bool wasHunted)) return;
        if (wasHunted) { HidesHunted++; if (isFound) FoundHunted++; }
        else { HidesCalm++; if (isFound) FoundCalm++; }
    }

    public void Play()
    {
        for (float late = 0f; late < 240f;)
        {
            bool wasDemon = IsDemon;
            Left = Math.Max(0f, Left - Delta);
            if (IsDemon)
            {
                late += Delta;
                if (!wasDemon) foreach (Person p in People) if (!p.IsTied && p.IsOutside) { OutsideAtEnd++; wasOutside[p.Body] = true; }
            }
            World.AreCandlesOut = Left < 60f;
            foreach (Person person in People)
            {
                if (person.IsCrossing(Delta)) continue;
                person.Step(Delta);
                // A friend at the bed: three seconds.
                if (!person.IsTied && !person.IsOutside) foreach (Person tied in People) if (tied.IsTied && !untying.ContainsKey(tied)) untying[tied] = 6f;
            }
            foreach (Person tied in untying.Keys.ToArray())
                if ((untying[tied] -= Delta) <= 0f) { tied.IsTied = false; untying.Remove(tied); }
            Hunter.Step(Delta, 1f - Left / Length, Prey());
            World.Tick(Delta, People.Where(p => !p.IsTied).Select(p => p.At).Append(Hunter.State.At).ToList());
            Watch();
            if (People.TrueForAll(p => p.IsTied)) break;
            if (IsEverybodyIn && !World.IsDoorOpen(World.Bedroom, World.HomePort)) break;
            if (IsEverybodyIn && IsDemon) World.Set(World.Bedroom, World.HomePort, false);
        }
        Overtime = OutsideAtEnd > 0 ? 1f : 0f;
        foreach (Person p in People) if (wasOutside[p.Body] && !p.IsTied && !p.IsOutside) SavedAfterEnd++;
        Doors = World.DoorsByHim;
        EndHunt();
        EndBlock();
    }

    readonly Dictionary<Person, float> untying = new Dictionary<Person, float>();

    void Watch()
    {
        HunterState him = Hunter.State;
        if (him.Mood == HunterMood.Hunts)
        {
            if (hunt == 0f) { huntBegan = Minute; HuntsAt[Minute]++; if (FirstHunt < 0f) FirstHunt = Length - Left; }
            hunt += Delta;
        }
        else if (him.Mood != HunterMood.Searches && him.Mood != HunterMood.Waits) EndHunt();
        bool isNear = People.Exists(p => !p.IsTied && p.IsOutside && p.Far(him.At) < 12f);
        if (isNear) NearSeconds += Delta;
        foreach (Person p in People) if (!p.IsTied && p.IsOutside) OutsideFor[Minute] += Delta;
        if (FirstMeeting < 0f && People.Exists(p => !p.IsTied && p.IsOutside && p.CanSeeHim)) FirstMeeting = Length - Left;
        // Not a step while he has no reason to stand: not before a hiding place, not dragging, not staring.
        bool mayStand = him.Mood is HunterMood.Drags or HunterMood.Stares or HunterMood.Waits;
        frozen = mayStand || (him.At.At - before).magnitude >= 0.001f ? 0f : frozen + Delta;
        if (frozen == 0f) frozenAs = "";
        else if (!frozenAs.EndsWith($"{him.Mood} ")) frozenAs += $"{him.Mood} ";
        if (frozen > LongestFrozen) (LongestFrozen, FrozenAs) = (frozen, $"{frozenAs}in {World.All[him.At.Room].Name} at {him.At.At}");
        // Within 4 m of somebody who hides, without a break.
        camp = him.Mood != HunterMood.Drags && People.Exists(p => p.IsHidden && p.Far(him.At) < 4f) ? camp + Delta : 0f;
        LongestCamp = Math.Max(LongestCamp, camp);
        if (isNear && !wasNear) Meetings++;
        wasNear = isNear;
        // Standing before the door they have to go home through, while somebody is still out there and is not the one he hunts.
        bool isAtHome = him.At.Room == World.Hall && (him.At.At - World.All[World.Hall].Ground.Ports[0]).magnitude < 5f && People.Exists(p => !p.IsTied && p.IsOutside && !p.IsHunted);
        if (isAtHome) blocked += Delta;
        else EndBlock();
        // Not moving at all, whatever the reason.
        still = (him.At.At - before).magnitude < 0.001f ? still + Delta : 0f;
        before = him.At.At;
        LongestStill = Math.Max(LongestStill, still);
        // Somebody in a room with one door, and he in there too or right before it.
        bool isTrapped = People.Exists(p => !p.IsTied && p.At.Room == World.Dining && (him.At.Room == World.Dining || him.At.Room == World.Hall && (him.At.At - World.All[World.Hall].Ground.Ports[1]).magnitude < 4f));
        trapped = isTrapped ? trapped + Delta : 0f;
        LongestTrapped = Math.Max(LongestTrapped, trapped);
    }

    void EndHunt()
    {
        if (hunt > 0f) Hunts.Add(hunt);
        hunt = 0f;
    }

    void EndBlock()
    {
        if (blocked > 0f) DoorBlocked.Add(blocked);
        blocked = 0f;
    }
}

static class Program
{
    static string Part(double a, double b) => b == 0 ? "-" : $"{100.0 * a / b:0}%";

    static float At(List<float> all, double part) { if (all.Count == 0) return 0f; all.Sort(); return all[(int)((all.Count - 1) * part)]; }

    static void Main(string[] args)
    {
        string[] lines = File.ReadAllLines(args[0]);
        int count = args.Length > 1 ? int.Parse(args[1]) : 1000;
        _ = new World(lines);
        if (args.Length > 2 && args[2] == "tries") { Tries.Run(lines); return; }
        foreach ((string name, int players, bool late) in (args.Length > 2 ? new[] { ("1", 1, false), ("2", 2, false), ("3", 3, false), ("4", 4, false) } : new[] { ("solo", 1, false), ("two", 2, false), ("four", 4, false), ("solo, outside when time is up", 1, true), ("two, outside when time is up", 2, true), ("four, outside when time is up", 4, true) }))
        {
            var nights = new List<Night>();
            var worlds = new System.Collections.Concurrent.ConcurrentBag<World>();
            System.Threading.Tasks.Parallel.For(0, count, new System.Threading.Tasks.ParallelOptions { MaxDegreeOfParallelism = 4 }, i =>
            {
                if (!worlds.TryTake(out World world)) world = new World(File.ReadAllLines(args[0]).Where(l => l != "").ToArray());
                var night = new Night(world, players, i % 4, i + 1, late);
                night.Play();
                worlds.Add(world);
                lock (nights) nights.Add(night);
            });
            if (args.Length > 2) Table(name, nights, players); else Report(name, nights, players, late);
        }
    }

    static void Table(string name, List<Night> nights, int players)
    {
        double n = nights.Count;
        double Sum(Func<Night, double> of) => nights.Sum(of);
        List<float> first = nights.Where(x => x.FirstMeeting >= 0f).Select(x => x.FirstMeeting / 60f).ToList();
        Console.WriteLine($"\n{name} players: caught a player a night {Sum(x => x.CaughtAt.Sum()) / n / players:0.00}, nights with a catch {Part(nights.Count(x => x.CaughtAt.Sum() > 0), n)}; first sees him after {At(first, 0.1):0.0} / {At(first, 0.5):0.0} / {At(first, 0.9):0.0} min, never {Part(n - first.Count, n)}");
        Console.WriteLine($"  hunts a night {Sum(x => x.HuntsAt.Sum()) / n:0.0}, survived {Part(Sum(x => x.HuntsAt.Sum() - x.Taken.Sum()), Sum(x => x.HuntsAt.Sum()))}; by minute {string.Join(" ", Enumerable.Range(0, 6).Select(m => Part(Sum(x => x.HuntsAt[m] - x.Taken[m]), Sum(x => x.HuntsAt[m]))))}");
        Console.WriteLine($"  per minute outside, by minute: hunts {string.Join(" ", Enumerable.Range(0, 5).Select(m => $"{60 * Sum(x => x.HuntsAt[m]) / Sum(x => x.OutsideFor[m]):0.00}"))}; catches {string.Join(" ", Enumerable.Range(0, 5).Select(m => $"{60 * Sum(x => x.CaughtAt[m]) / Sum(x => x.OutsideFor[m]):0.000}"))}");
        double hunted = Sum(x => x.HidesHunted), calm = Sum(x => x.HidesCalm);
        Console.WriteLine($"  hiding works: hunted {Part(hunted - Sum(x => x.FoundHunted), hunted)}, in time {Part(calm - Sum(x => x.FoundCalm), calm)}; longest at a hiding place {nights.Max(x => x.LongestCamp):0} s, at the bedroom {nights.Max(x => x.DoorBlocked.DefaultIfEmpty().Max()):0} s; no step without reason {nights.Max(x => x.LongestFrozen):0.0} s; gave up {Sum(x => x.Hunter.Stuck):0} times");
        foreach (Night night in nights.OrderByDescending(x => x.LongestFrozen).Take(3)) Console.WriteLine($"    {night.LongestFrozen:0.0} s {night.FrozenAs}");
    }

    static void Report(string name, List<Night> nights, int players, bool late)
    {
        double n = nights.Count;
        Console.WriteLine($"\n== {name}: {n} nights");
        int caught = nights.Sum(x => x.CaughtAt.Sum());
        Console.WriteLine($"nights with somebody caught {Part(nights.Count(x => x.CaughtAt.Sum() > 0), n)}, in the first two minutes {Part(nights.Count(x => x.CaughtAt[0] + x.CaughtAt[1] > 0), n)}; catches a night {caught / n:0.00}, freed by a horn {nights.Sum(x => x.Freed) / n:0.00}; everybody caught {Part(nights.Count(x => x.People.TrueForAll(p => p.IsTied)), n)}");
        Console.WriteLine($"catches a night by minute (last is overtime)  {string.Join("  ", Enumerable.Range(0, 6).Select(m => $"{nights.Sum(x => x.CaughtAt[m]) / n:0.000}"))}");
        Console.WriteLine($"hunts a night by minute                       {string.Join("  ", Enumerable.Range(0, 6).Select(m => $"{nights.Sum(x => x.HuntsAt[m]) / n:0.00} "))}");
        Console.WriteLine($"taken while: {string.Join(", ", nights.SelectMany(x => x.How).GroupBy(x => x.Key).OrderByDescending(g => g.Sum(x => x.Value)).Select(g => $"{g.Key} {Part(g.Sum(x => x.Value), caught)}"))}");
        List<float> hunts = nights.SelectMany(x => x.Hunts).ToList(), blocked = nights.SelectMany(x => x.DoorBlocked).ToList(), first = nights.Where(x => x.FirstHunt >= 0f).Select(x => x.FirstHunt).ToList();
        Console.WriteLine($"a hunt with its search lasts: half under {At(hunts, 0.5):0} s, 9 of 10 under {At(hunts, 0.9):0} s, longest {At(hunts, 1):0} s; first hunt at {At(first, 0.1):0} / {At(first, 0.5):0} / {At(first, 0.9):0} s");
        Console.WriteLine($"he comes within 12 m {nights.Sum(x => x.Meetings) / n:0.0} times a night, {nights.Sum(x => x.NearSeconds) / n:0} s in all; opens {nights.Sum(x => x.Doors) / n:0} doors");
        int hunted = nights.Sum(x => x.HidesHunted), calm = nights.Sum(x => x.HidesCalm);
        Console.WriteLine($"hiding while hunted {hunted / n:0.00} a night, works {Part(hunted - nights.Sum(x => x.FoundHunted), hunted)}; hiding from what one hears {calm / n:0.00}, works {Part(calm - nights.Sum(x => x.FoundCalm), calm)}");
        int end = nights.Sum(x => x.OutsideAtEnd);
        if (late) Console.WriteLine($"gets home after all: {Part(nights.Sum(x => x.People.Count(p => !p.IsTied && !p.IsOutside && p.Caught == 0)), n * players)} of the players without a catch");
        if (late) foreach ((string what, Func<Person, float> of) in new (string, Func<Person, float>)[] { ("from the door", p => p.StartsHome), ("from him", p => p.StartsHim) })
            Console.WriteLine($"  by metres {what}: {string.Join(", ", nights.SelectMany(x => x.People).GroupBy(p => Math.Min(3, (int)(of(p) / 20f))).OrderBy(g => g.Key).Select(g => $"{g.Key * 20}+ {Part(g.Count(p => !p.IsTied && !p.IsOutside && p.Caught == 0), g.Count())} of {g.Count()}"))}");
        else Console.WriteLine($"outside when time is up {end / n:0.00} a night, of those home {Part(nights.Sum(x => x.SavedAfterEnd), end)}");
        Console.WriteLine($"nearest at the start {nights.Min(x => x.Nearest):0.0} m; before the door of the bedroom: 9 of 10 under {At(blocked, 0.9):0.0} s, longest {At(blocked, 1):0.0} s; with somebody in the dining hall longest {nights.Max(x => x.LongestTrapped):0} s");
        Console.WriteLine($"he could not go where he wanted {nights.Sum(x => x.Hunter.Stuck) / n:0.000} a night, longest without a step {nights.Max(x => x.LongestStill):0.0} s; nights that did not end {nights.Count(x => !x.IsEverybodyIn && !x.People.TrueForAll(p => p.IsTied))}; players lost {nights.Sum(x => x.Lost) / n:0.00}");
    }
}
