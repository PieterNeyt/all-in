using System;
using System.Collections.Generic;
using System.Linq;

// Plays the three rooms many times with people who hesitate, hear each other wrong and let go.
static class RoomsSim
{
    const float Tick = 1f / 30f;
    const int Games = 400;
    static int failed;

    static void Check(bool isRight, string what)
    {
        if (isRight) return;
        failed++;
        if (failed < 20) Console.WriteLine("WRONG: " + what);
    }

    static void Report(string room, List<float> times)
    {
        times.Sort();
        Console.WriteLine($"{room}: {times.Count}/{Games} done, half within {times[times.Count / 2]:0} s, quickest {times[0]:0} s, slowest {times[times.Count - 1]:0} s");
        Check(times.Count == Games, room + " can get stuck");
    }

    static void Main()
    {
        Library();
        Clock();
        Gallery();
        Console.WriteLine(failed == 0 ? "All right." : failed + " wrong.");
        Environment.Exit(failed);
    }

    static void Library()
    {
        var times = new List<float>();
        var below = new List<float>();
        int mistakes = 0;
        for (int game = 0; game < Games; game++)
        {
            var chance = new Random(game);
            var state = new LibraryState();
            var rules = new LibraryRules(state, game);
            Check(state.Walls.Distinct().Count() == LibraryRules.Above && state.Walls.All(w => w >= LibraryRules.FirstWall && w <= LibraryRules.LastWall), "a book on no wall");
            Check(state.Shelves.Contains(LibraryRules.Low) && state.Shelves.Contains(LibraryRules.High), "not both needed");
            Check(!rules.Take(0, state.Walls[0], state.Shelves[0], true, false), "upstairs before downstairs");
            float time = 0f, heard = 0f, untilHeard = 0f, busy = 0f;
            while (!rules.IsUpstairs && time < 1200f)
            {
                time += Tick;
                if (state.Rider < 0 && chance.NextDouble() < 0.005) rules.Climb(0, true);
                if (state.Pusher < 0 && chance.NextDouble() < 0.005) rules.Grab(1, true);
                if (chance.NextDouble() < 0.0005) rules.Leave(chance.Next(2));
                untilHeard -= Tick;
                if (untilHeard < 0f) (untilHeard, heard) = (0.8f + (float)chance.NextDouble(), rules.Target + (float)(chance.NextDouble() - 0.5) * 1.1f);
                if (state.Rider < 0 || state.Pusher < 0) continue;
                rules.Roll(heard, Tick);
                if (Math.Abs(heard - state.Ladder) < 0.1f && chance.NextDouble() < 0.01) rules.Pull(0, state.Ladder);
            }
            Check(state.Rider < 0 && state.Pusher < 0, "somebody stays on the ladder");
            below.Add(time);
            // The way up, and finding out what the star is.
            busy = 40f + (float)chance.NextDouble() * 40f;
            int wall = 1, watcher = 0;
            while (!rules.IsDone && time < 1800f)
            {
                time += Tick;
                busy -= Tick;
                bool isLooking = chance.NextDouble() > 0.02;
                rules.Watch(watcher == 0 && isLooking, watcher == 1 && isLooking, Tick);
                if (busy > 0f) continue;
                int next = state.Walls[state.Up], shelf = state.Shelves[state.Up], puller = 1 - watcher;
                if (!LibraryRules.Fits(shelf, puller == 0))
                {
                    (watcher, busy) = (puller, 4f + (float)chance.NextDouble() * 6f);
                    continue;
                }
                // Now and then the wrong wall or the wrong shelf.
                bool isWrong = chance.NextDouble() < 0.25;
                rules.Take(puller, isWrong ? 2 + chance.Next(6) : next, shelf, puller == 0, false);
                wall = next;
                busy = 8f + (float)chance.NextDouble() * 14f;
            }
            mistakes += state.Mistakes + state.Held;
            if (rules.IsDone) times.Add(time);

            // Alone: anybody takes everything.
            var one = new LibraryState { Out = LibraryRules.Books };
            var single = new LibraryRules(one, game);
            for (int i = 0; i < 400 && !single.IsDone; i++)
            {
                single.Watch(true, false, 1f);
                single.Take(1, one.Walls[one.Up], one.Shelves[one.Up], false, true);
            }
            Check(single.IsDone, "alone upstairs is stuck");
        }
        Report("Library below", below);
        Report("Library", times);
        Console.WriteLine($"  {mistakes / (float)Games:0.0} wrong books in a game");

        var both = new LibraryState { Out = LibraryRules.Books };
        var pair = new LibraryRules(both, 5);
        pair.Watch(true, false, Tick);
        pair.Take(0, both.Walls[0], both.Shelves[0], true, false);
        pair.Take(0, both.Walls[0], both.Shelves[0], false, false);
        Check(both.Up == 0, "one does both");
    }

    static void Clock()
    {
        var times = new List<float>();
        var small = new List<float>();
        for (int game = 0; game < Games; game++)
        {
            var chance = new Random(game);
            var state = new ClockState();
            var rules = new ClockRules(state, game, 14);
            Check(!rules.Grab(0, true), "the lever is loose at once");
            float time = 20f;
            while (!rules.IsLoose && time < 1800f)
            {
                time += 12f + (float)chance.NextDouble() * 22f;
                int[] first = Enumerable.Range(0, 14).Where(i => state.Runs(i, 0)).ToArray(), second = Enumerable.Range(0, 14).Where(i => state.Runs(i, 1)).ToArray();
                Check(first.Intersect(second).Count() == 1 && first.Length > 1 && second.Length > 1, "not one clock for both");
                Check(!first.Concat(second).Any(state.Stopped.Contains), "a stopped clock runs");
                rules.Stop(chance.NextDouble() < 0.3 ? first[chance.Next(first.Length)] : state.Right);
            }
            small.Add(time);
            float untilGo = 5f, pulls = 0f;
            var at = new[] { -1.5f, -1.5f };
            var to = new[] { -1.5f, -1.5f };
            var delay = new float[2];
            while (!rules.IsDone && time < 2400f)
            {
                time += Tick;
                rules.Step(Tick);
                if (!rules.IsDown)
                {
                    pulls += Tick;
                    if (pulls > 12f && rules.Grab(0, true)) rules.Tug(1);
                    untilGo = 8f;
                    continue;
                }
                pulls = 0f;
                untilGo -= Tick;
                bool isTogether = Math.Sign(at[0]) == Math.Sign(at[1]) && at[0] == to[0] && at[1] == to[1];
                if (untilGo < 0f && isTogether)
                {
                    float side = -Math.Sign(at[0]) * 1.5f;
                    (to[0], to[1], delay[0], delay[1]) = (side, side, 0f, (float)chance.NextDouble() * (chance.NextDouble() < 0.15 ? 5f : 1.2f));
                    untilGo = 2f + (float)chance.NextDouble() * 6f;
                }
                for (int i = 0; i < 2; i++)
                {
                    delay[i] -= Tick;
                    if (delay[i] > 0f) continue;
                    at[i] += Math.Clamp(to[i] - at[i], -2.3f * Tick, 2.3f * Tick);
                    if (Math.Abs(at[i]) < 0.1f && chance.NextDouble() < 0.04) rules.Hit(i);
                    rules.Stand(i, Math.Abs(at[i]) < 0.75f ? 0 : Math.Sign(at[i]));
                }
            }
            if (rules.IsDone) times.Add(time);
        }
        Report("Small clocks", small);
        Report("Clock room", times);
        var old = new ClockState { Hour = ClockRules.Breakfast };
        Check(new ClockRules(old, 1, 14).IsDone && old.Right < 0, "an old save winds the clocks");
    }

    static void Gallery()
    {
        var times = new List<float>();
        int[] low = { 3, 5, 8, 9, 12, 14, 17, 20, 22, 25 };
        for (int game = 0; game < Games; game++)
        {
            var chance = new Random(game);
            var state = new GalleryState();
            var rules = new GalleryRules(state, game, low);
            Check(low.Contains(state.Target), "no portrait hides it");
            Check(!rules.Lift(1, false) && !rules.Rip(0, 1), "out of order");
            float time = 0f, far = 0f, reacts = 0f, finds = 30f;
            bool wasWarned = false;
            while (!rules.IsDone && time < 1800f)
            {
                time += Tick;
                finds -= Tick;
                if (state.Hung == GalleryRules.Photos)
                {
                    rules.Pose(finds < 0f && chance.NextDouble() > 0.004, Tick);
                    continue;
                }
                if (state.Carrier < 0)
                {
                    far = 0f;
                    rules.Step(Tick, 1f);
                    if (finds > 0f) continue;
                    if (state.Hung == GalleryRules.Carpet)
                    {
                        if (chance.NextDouble() < 0.01) rules.Rip(chance.Next(2), 1);
                        continue;
                    }
                    bool isPortrait = state.Hung == GalleryRules.Portrait;
                    if (state.Lifter < 0 && chance.NextDouble() < 0.004)
                    {
                        if (isPortrait) rules.Lift(1, false, chance.NextDouble() < 0.4 ? state.Target : low[chance.Next(low.Length)]);
                        else rules.Lift(0, true);
                    }
                    if (chance.NextDouble() < 0.01) rules.Take(isPortrait ? 0 : 1);
                    if (chance.NextDouble() < 0.002) rules.Drop(isPortrait ? 1 : 0);
                    continue;
                }
                if (state.IsWarned && !wasWarned) reacts = 0.3f + (float)chance.NextDouble() * 1.25f;
                wasWarned = state.IsWarned;
                reacts -= Tick;
                bool isWalking = !(state.IsWarned || state.IsWatching) || reacts > 0f;
                if (isWalking) far += 1.6f * Tick;
                rules.Step(Tick, isWalking ? 1.6f : 0f);
                if (far > 10.5f && rules.Hang(true)) finds = 20f + (float)chance.NextDouble() * 20f;
                Check(state.Caught < GalleryRules.Chances, "more chances than lamps");
            }
            if (rules.IsDone) times.Add(time);
        }
        Report("Portrait gallery", times);
    }
}
