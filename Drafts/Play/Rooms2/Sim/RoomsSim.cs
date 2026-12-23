using System;
using System.Collections.Generic;
using System.Linq;

// Plays every room many times with people who hesitate, make mistakes and walk away.
static class RoomsSim
{
    const float Tick = 1f / 30f;
    const int Games = 300;
    static int failed;

    static void Check(bool isRight, string what)
    {
        if (isRight) return;
        failed++;
        Console.WriteLine("WRONG: " + what);
    }

    static void Report(string room, List<float> times)
    {
        times.Sort();
        Console.WriteLine($"{room}: {times.Count}/{Games} done, half within {times[times.Count / 2]:0} s, slowest {times[times.Count - 1]:0} s");
        Check(times.Count == Games, room + " can get stuck");
    }

    static void Main()
    {
        Library();
        Bath();
        Chairs();
        Clock();
        Gallery();
        Console.WriteLine(failed == 0 ? "All right." : failed + " wrong.");
        Environment.Exit(failed);
    }

    // The one above calls half a second late, the one below pushes too far, and now and then somebody lets go or pulls a guess.
    static void Library()
    {
        var times = new List<float>();
        for (int game = 0; game < Games; game++)
        {
            var chance = new Random(game);
            var state = new LibraryState();
            var rules = new LibraryRules(state, game);
            Check(state.Places.All(p => Math.Abs(p) <= LibraryRules.Reach), "a book out of reach");
            Check(!rules.Climb(1, false) && !rules.Grab(0, false), "the wrong one helps");
            float time = 0f, heard = 0f, untilHeard = 0f;
            while (!rules.IsDone && time < 1200f)
            {
                time += Tick;
                if (state.Rider < 0 && chance.NextDouble() < 0.01) rules.Climb(0, true);
                if (state.Pusher < 0 && chance.NextDouble() < 0.01) rules.Grab(1, true);
                if (chance.NextDouble() < 0.0005) rules.Leave(chance.Next(2));
                untilHeard -= Tick;
                if (untilHeard < 0f) (untilHeard, heard) = (0.5f + (float)chance.NextDouble(), rules.Target + (float)(chance.NextDouble() - 0.5) * 0.9f);
                if (state.Rider < 0 || state.Pusher < 0) continue;
                rules.Roll(heard, Tick);
                if (Math.Abs(heard - state.Ladder) < 0.1f && chance.NextDouble() < 0.02) rules.Pull(0, state.Ladder);
            }
            if (rules.IsDone) times.Add(time);
            Check(state.Rider < 0 && state.Pusher < 0, "somebody stays on the ladder");
        }
        Report("Library", times);
    }

    static void Bath()
    {
        var times = new List<float>();
        for (int game = 0; game < Games; game++)
        {
            var chance = new Random(game);
            var state = new BathState();
            var rules = new BathRules(state);
            Check(!rules.Grab(0, false), "the thin one pulls the plug");
            float time = 0f, away = 0f;
            while (!rules.IsDone && time < 1200f)
            {
                time += Tick;
                away -= Tick;
                // Something is behind you.
                if (away < -1f && chance.NextDouble() < 0.006) away = 0.3f + (float)chance.NextDouble();
                if (state.Puller < 0 && chance.NextDouble() < 0.01) rules.Grab(1, true);
                rules.Step(Tick, away <= 0f);
                Check(state.Water >= 0f && state.Water <= BathRules.High && state.Flood >= 0f && state.Flood <= 1f, "water out of the bath");
            }
            if (rules.IsDone) times.Add(time);
            for (int i = 0; i < 900; i++) rules.Step(Tick, false);
            Check(state.Water == 0f && state.Flood == 0f, "the bath does not empty");
        }
        Report("Bath house", times);

        var alone = new BathState();
        var left = new BathRules(alone);
        for (int i = 0; i < 1800; i++) left.Step(Tick, false);
        Check(alone.Flood == 1f && alone.Taps > 2, "nobody taps on a shoe");
        Check(left.Grab(1, true), "too much water to begin");
        for (int i = 0; i < 160; i++) left.Step(Tick, true);
        Check(alone.Pulls == 1, "no way back from a flood");
    }

    static void Chairs()
    {
        float[] mass = { 60f, 95f };
        var times = new List<float>();
        for (int game = 0; game < Games; game++)
        {
            var chance = new Random(game);
            var state = new ChairState();
            var rules = new ChairRules(state, new[] { 0, 2, 4 }, new[] { 1, 3, 5 }, new[] { -1, -1, -1, -1, -1, -1, 0, 0, 0, 1, 1 }, 2);
            float time = 0f;
            // Everybody sits down anywhere, and pulls when there is something to pull.
            while (!rules.IsDone && time < 600f)
            {
                time += Tick;
                for (int body = 0; body < 2; body++)
                {
                    if (state.Sits[body] < 0 ? chance.NextDouble() < 0.02 && rules.Sit(body, chance.Next(11)) : chance.NextDouble() < 0.006 && rules.Rise(body, mass)) continue;
                    if (chance.NextDouble() < 0.05) rules.Pull(body, chance.Next(3), mass);
                }
                Check(state.Sits[0] < 0 || state.Sits[0] != state.Sits[1], "two on one chair");
            }
            if (rules.IsDone) times.Add(time);
            // From wherever that ended, whoever understands it still gets there.
            for (int cord = 0; cord < ChairRules.Cords; cord++)
            {
                rules.Rise(0, mass);
                rules.Rise(1, mass);
                rules.Sit(0, rules.Below[cord]);
                rules.Sit(1, rules.Beside[cord]);
                rules.Pull(0, cord, mass);
            }
            Check(rules.IsDone, "the chair room can get stuck");
        }
        Console.WriteLine($"Chair room: {times.Count}/{Games} done without ever thinking");

        var both = new ChairState();
        var pair = new ChairRules(both, new[] { 0, 2, 4 }, new[] { 1, 3, 5 }, new[] { -1, -1, -1, -1, -1, -1 }, 0);
        pair.Sit(1, 0);
        pair.Sit(0, 1);
        Check(!pair.Pull(1, 0, mass), "the big one goes up");
        pair.Rise(0, mass);
        pair.Rise(1, mass);
        pair.Sit(0, 0);
        Check(!pair.Pull(0, 0, mass), "the cord hangs too low");
        pair.Sit(1, 1);
        Check(ChairRules.Lift(both, 0, 1, mass) == 1f && pair.Pull(0, 0, mass), "the thin one does not go up");
    }

    static void Clock()
    {
        var times = new List<float>();
        int late = 0;
        for (int game = 0; game < Games; game++)
        {
            var chance = new Random(game);
            var state = new ClockState();
            var rules = new ClockRules(state);
            Check(!rules.Grab(1, false), "the big one reaches the lever");
            float time = 0f, untilGo = 5f, pulls = 0f;
            var at = new[] { -1.5f, -1.5f };
            var to = new[] { -1.5f, -1.5f };
            var delay = new float[2];
            while (!rules.IsDone && time < 1800f)
            {
                time += Tick;
                rules.Step(Tick);
                if (!rules.IsDown)
                {
                    // To the stairs, up, and somebody pulls.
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
                    // "Now!" And one of them hears it a little later, sometimes much later.
                    float side = -Math.Sign(at[0]) * 1.5f;
                    (to[0], to[1], delay[0], delay[1]) = (side, side, 0f, (float)chance.NextDouble() * (chance.NextDouble() < 0.15 ? 5f : 1.2f));
                    untilGo = 2f + (float)chance.NextDouble() * 6f;
                }
                for (int i = 0; i < 2; i++)
                {
                    delay[i] -= Tick;
                    if (delay[i] > 0f) continue;
                    at[i] += Math.Clamp(to[i] - at[i], -2.3f * Tick, 2.3f * Tick);
                    // Now and then it hits somebody, who stands on some side afterwards.
                    if (Math.Abs(at[i]) < 0.1f && chance.NextDouble() < 0.04) rules.Hit(i);
                    rules.Stand(i, Math.Abs(at[i]) < 0.75f ? 0 : Math.Sign(at[i]));
                }
            }
            late += state.Late;
            if (rules.IsDone) times.Add(time);
        }
        Report("Clock room", times);
        Console.WriteLine($"  the lever went back {late / (float)Games:0.0} times in a game");

        var one = new ClockState { Left = 60f };
        var single = new ClockRules(one);
        foreach (int side in new[] { -1, 1, -1, 1 }) single.Stand(0, side);
        Check(one.Hour == 0, "alone under the pendulum counts");
    }

    static void Gallery()
    {
        var times = new List<float>();
        for (int game = 0; game < Games; game++)
        {
            var chance = new Random(game);
            var state = new GalleryState();
            var rules = new GalleryRules(state, game);
            Check(!rules.Lift(1, false), "the big one holds up the cloth");
            float time = 0f, far = 0f, reacts = 0f;
            bool wasWarned = false;
            while (!rules.IsDone && time < 1800f)
            {
                time += Tick;
                if (state.Carrier < 0)
                {
                    far = 0f;
                    if (chance.NextDouble() < 0.01) rules.Lift(0, true);
                    if (chance.NextDouble() < 0.01) rules.Take(1);
                    if (chance.NextDouble() < 0.002) rules.Drop(0);
                    rules.Step(Tick, 1f);
                    continue;
                }
                // Sees the lamps sink, and stops after a while. Sometimes too late.
                if (state.IsWarned && !wasWarned) reacts = 0.3f + (float)chance.NextDouble() * 1.25f;
                wasWarned = state.IsWarned;
                reacts -= Tick;
                bool isWalking = !(state.IsWarned || state.IsWatching) || reacts > 0f;
                if (isWalking) far += 1.6f * Tick;
                rules.Step(Tick, isWalking ? 1.6f : 0f);
                if (far > 10.5f) rules.Hang(true);
                Check(state.Caught < GalleryRules.Chances, "more chances than lamps");
            }
            if (rules.IsDone) times.Add(time);
        }
        Report("Portrait gallery", times);
    }
}
