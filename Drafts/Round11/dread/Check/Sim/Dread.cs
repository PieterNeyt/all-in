using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

// The director of dread next to the real rules of the hunter and the simulated players of `mind`. Five nights in a row for the same people.
// Whether a moment comes is measured where it can be (steps, hiding, doors, rooms) and otherwise a guess: see Moment.
static class Program
{
    class Watched
    {
        public DreadRules Rules;
        public float Walked, Still, Sinks, Hushed, Out, Quietest, SinceHush, Longest, HushNow, DeedAt = -99f, Before, Hid, LastAt = -99f;
        public int Hushes, HushThenSeen, Stops;
        public bool WasHushed, WasMoving;
        public readonly List<(int night, float at, Fright what)> Had = new();
        public readonly List<float> Hush = new();
    }

    static void Main(string[] args)
    {
        string[] lines = File.ReadAllLines(args[0]).Where(l => l != "").ToArray();
        int games = int.Parse(args[1]);
        foreach ((string name, int players, bool isTogether, bool isFewer) in new[] { ("1 player", 1, false, false), ("2 players", 2, false, false), ("4 players, each on their own way", 4, false, false), ("4 players, always side by side", 4, true, false), ("1 player, Fewer", 1, false, true) })
            Report(name, lines, games, players, isTogether, isFewer);
    }

    static void Report(string name, string[] lines, int games, int players, bool isTogether, bool isFewer)
    {
        games = Math.Max(1, games / players);
        var all = new List<Watched>();
        System.Threading.Tasks.Parallel.For(0, games, new System.Threading.Tasks.ParallelOptions { MaxDegreeOfParallelism = 3 }, game =>
        {
            var world = new World(lines);
            var chance = new System.Random(game * 7 + 1);
            Watched[] people = Enumerable.Range(0, players).Select(i => new Watched { Rules = new DreadRules(chance.Next()) }).ToArray();
            for (int number = 0; number < 5; number++)
            {
                var night = new Night(world, players, Math.Min(3, number), game * 31 + number);
                foreach (Watched w in people) { w.Rules.Begin(); (w.DeedAt, w.Before, w.WasHushed, w.HushNow) = (-99f, 0f, false, 0f); }
                float until = 0f;
                night.Tick = delta =>
                {
                    if ((until -= delta) > 0f) return;
                    until = 0.25f;
                    float at = Night.Length - night.Left;
                    for (int i = 0; i < players; i++) Look(night, night.People[i], people[i], 0.25f, at, number, isTogether, isFewer, chance);
                };
                night.Play();
                foreach (Watched w in people) if (w.HushNow > 0f) w.Hush.Add(w.HushNow);
            }
            lock (all) all.AddRange(people);
        });
        double nights = all.Count * 5.0;
        Console.WriteLine($"\n== {name}: {all.Count} people, 5 nights each");
        Console.WriteLine($"outside {all.Sum(w => w.Out) / nights:0} s a night; frights a night {all.Sum(w => w.Had.Count) / nights:0.0}; nights with none {Part(all.Sum(w => Enumerable.Range(0, 5).Count(n => !w.Had.Exists(h => h.night == n))), nights)}, with 1-2 {Part(all.Sum(w => Enumerable.Range(0, 5).Count(n => w.Had.Count(h => h.night == n) is 1 or 2)), nights)}, with 3 or more {Part(all.Sum(w => Enumerable.Range(0, 5).Count(n => w.Had.Count(h => h.night == n) > 2)), nights)}, most {all.Max(w => w.Had.GroupBy(h => h.night).Select(g => g.Count()).DefaultIfEmpty().Max())}");
        Console.WriteLine("  each a night: " + string.Join(", ", ((Fright[])Enum.GetValues(typeof(Fright))).Select(f => $"{f} {all.Sum(w => w.Had.Count(h => h.what == f)) / nights:0.00}")));
        List<float> apart = all.SelectMany(w => w.Had.Zip(w.Had.Skip(1), (a, b) => a.night == b.night ? b.at - a.at : -1f)).Where(x => x > 0f).OrderBy(x => x).ToList();
        Console.WriteLine($"  same one twice in a row {all.Sum(w => w.Had.Zip(w.Had.Skip(1), (a, b) => a.what == b.what ? 1 : 0).Sum())}; between two in a night at least {(apart.Count > 0 ? apart[0] : 0):0} s, half more than {(apart.Count > 0 ? apart[apart.Count / 2] : 0):0} s; first after {all.SelectMany(w => w.Had).Min(h => h.at):0} s");
        List<float> hush = all.SelectMany(w => w.Hush).OrderBy(x => x).ToList();
        Console.WriteLine($"  hush {hush.Count / nights:0.0} times a night, {Part(all.Sum(w => w.Hushed), all.Sum(w => w.Out))} of the time outside; half under {hush[hush.Count / 2]:0} s, 9 of 10 under {hush[(int)(hush.Count * 0.9)]:0} s, longest {hush[^1]:0} s");
    }

    static string Part(double a, double b) => $"{100 * a / b:0}%";

    static void Look(Night night, Person me, Watched w, float delta, float at, int number, bool isTogether, bool isFewer, System.Random chance)
    {
        HunterState him = night.Hunter.State;
        bool isOut = me.IsOutside && !me.IsTied && !me.IsHeld && !night.IsDemon;
        if (chance.NextDouble() < 0.05 * delta && isOut) w.DeedAt = at;
        var sense = new DreadSense
        {
            IsOut = isOut, Far = me.Far(him.At), IsHunted = me.IsHunted, IsBusy = him.Mood is HunterMood.Hunts or HunterMood.Drags or HunterMood.Away, IsHidden = me.IsHidden, Late = at / Night.Length,
            HasDeed = at - w.DeedAt > 6f && at - w.DeedAt < 30f, IsAlone = !isTogether && !night.People.Exists(p => p != me && p.At.Room == me.At.Room && (p.At.At - me.At.At).magnitude < 8f),
        };
        w.Rules.Step(delta, sense, isFewer);
        if (isOut) w.Out += delta;
        if (w.Rules.IsHushed) { w.Hushed += delta; w.HushNow += delta; }
        else if (w.HushNow > 0f) { w.Hush.Add(w.HushNow); w.HushNow = 0f; }
        bool isMoving = me.Speed > 1.2f && (me.At.At - default(Vector3)).magnitude != w.Before;
        w.Before = (me.At.At - default(Vector3)).magnitude;
        bool hasStopped = !isMoving && w.Walked > 4f;
        w.Walked = isMoving ? w.Walked + delta : 0f;
        w.Hid = me.IsHidden ? w.Hid + delta : 0f;
        if (w.Rules.Ready is not Fright what || !Moment(what, night, me, w, hasStopped, isMoving, chance, delta)) return;
        w.Rules.Happened(what);
        w.Had.Add((number, at, what));
    }

    // True when what waits can happen now.
    static bool Moment(Fright what, Night night, Person me, Watched w, bool hasStopped, bool isMoving, System.Random chance, float delta)
    {
        bool In(double perSecond) => chance.NextDouble() < perSecond * delta;
        int room = me.At.Room;
        return what switch
        {
            Fright.LateStep => hasStopped,
            Fright.Breath => w.Hid > 5f,
            Fright.Knock => Enumerable.Range(0, night.World.All[room].Ground.Ports.Length).Any(p => night.World.Behind(room, p, out _) < 0 && (night.World.All[room].Ground.Ports[p] - me.At.At).magnitude is > 1.5f and < 6f),
            // From here on guesses: how often somebody looks away and looks again.
            Fright.Portraits => room == 9 && In(0.15),
            Fright.Shape => In(0.06),
            Fright.Whisper => In(0.4),
            Fright.Lamp => room != 0 && isMoving && In(0.2),
            _ => room != 0 && In(0.08),
        };
    }
}
