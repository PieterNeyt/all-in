using System;
using System.Linq;
using UnityEngine;

public static class NoteSim
{
    static readonly System.Random chance = new System.Random(8);

    static float Between(float a, float b) => a + (b - a) * (float)chance.NextDouble();

    static bool Coin => chance.Next(2) == 0;

    static NoteBody Body() => new NoteBody { Speed = Coin ? 0f : Between(0f, 4.3f), Forward = Between(-2.3f, 4.3f), Turn = Between(0f, 360f), Up = Between(-85f, 85f), IsLow = Coin, InAir = Coin, IsAtFriend = Coin, IsAtHost = Coin };

    static NoteMoment Any() => new NoteMoment { Me = Body(), Friend = Body(), Apart = Between(0f, 12f), BehindFriend = Between(0f, 180f), AwayFromFriend = Between(0f, 180f), IsAlone = false, IsTied = Coin, IsHostHere = true, IsBellNear = true, IsDoorNear = true };

    public static void Run()
    {
        Sim.Is(NoteTask.All.Length >= 25, "enough to ask for");
        const float size = 0.00095f, wide = 0.092f;
        foreach (string words in NoteTask.All.Select(t => t.Words).Concat(NoteRules.Thanks).Concat(NoteRules.Pities))
            Sim.Is(Ink.Lines(words, wide / size).Count * Ink.LineHigh * size < 0.1f && words.Split(' ').All(w => Ink.Wide(w) * size < wide), $"fits on the paper: {words}");

        for (int which = 0; which < NoteTask.All.Length; which++)
        {
            NoteTask task = NoteTask.All[which];
            Sim.Is(new object[] { task.Hold, task.Count, task.Never }.Count(r => r != null) == 1, "one way to see it: " + task.Words);
            Sim.Is(Close(which, true) == NoteEnd.Obeyed, "can be done: " + task.Words);
            Sim.Is(Close(which, false) == NoteEnd.Refused, "can be left: " + task.Words);
        }

        // An evening of three hours.
        var rules = new NoteRules(new NoteState(), 3);
        int[] given = new int[2];
        int row = 0, before = -1, holder = -1;
        for (float t = 0f; t < 10800f; t += 0.1f)
        {
            NoteMoment now = Any();
            rules.Step(now, now, -1, false, 0.1f);
            if (rules.Holder >= 0 && holder < 0)
            {
                given[rules.Holder]++;
                row = rules.Holder == before ? row + 1 : 1;
                before = rules.Holder;
                Sim.Is(row <= 2, "never three times the same");
            }
            holder = rules.Holder;
        }
        Console.WriteLine($"Notes in three hours: {given[0]} and {given[1]}");
        Sim.Is(given[0] + given[1] > 30 && given[0] + given[1] < 80, "now and then");
        var alone = new NoteRules(new NoteState(), 3);
        for (float t = 0f; t < 10800f; t += 0.1f)
        {
            NoteMoment now = Any();
            now.IsAlone = true;
            alone.Step(now, now, 1, false, 0.1f);
            Sim.Is(alone.Holder != 0, "the computer gets no paper");
        }
        var quiet = new NoteRules(new NoteState(), 3);
        for (float t = 0f; t < 2000f; t += 0.1f) Sim.Is(!quiet.Step(Any(), Any(), -1, true, 0.1f), "not in the middle of the story");

        Sim.Is(Count(t => (0f, Mathf.Sin(t * 9f) * 15f), 3f).Nods >= 3, "nodding is seen");
        Sim.Is(Count(t => (Mathf.Sin(t * 9f) * 25f, 0f), 3f).Shakes >= 3, "shaking the head is seen");
        NoteBody calm = Count(t => (Mathf.Sin(t * 0.5f) * 60f, Mathf.Sin(t * 0.4f) * 20f), 60f);
        Sim.Is(calm.Nods == 0 && calm.Shakes == 0 && calm.Spins == 0, "looking around is nothing");
        Sim.Is(Count(t => (t * 200f, 0f), 6f).Spins == 3, "three times around");
    }

    static NoteBody Count(Func<float, (float turn, float up)> look, float seconds)
    {
        var counter = new NoteCounter();
        var body = new NoteBody();
        for (float t = 0f; t < seconds; t += 0.02f)
        {
            (body.Turn, body.Up) = look(t);
            counter.Go(ref body, 0, 0.02f);
        }
        return body;
    }

    // Gives this paper to somebody who does it, or who does not care.
    static NoteEnd Close(int which, bool isKind)
    {
        NoteTask task = NoteTask.All[which];
        for (int seed = 0; ; seed++)
        {
            NoteMoment now = Any();
            if (!task.Fits(now)) continue;
            var state = new NoteState();
            var rules = new NoteRules(state, seed);
            rules.Give(0, now);
            if (state.Slips[0].Task != which) continue;
            Func<NoteMoment, bool> wanted = m => task.Never != null ? task.Never(m) != isKind : task.Hold != null ? task.Hold(m) == isKind : true;
            for (float t = 0f; t < 200f; t += 0.05f)
            {
                NoteMoment next = now;
                for (int tries = 0; tries < 5000; tries++)
                {
                    next = Any();
                    if (task.Hold != null && next.Turned == 0f) next.Turned = Mathf.Abs(Mathf.DeltaAngle(now.Me.Turn, next.Me.Turn));
                    if (task.Never != null && !isKind) next.Me.Tugs = 1;
                    if (wanted(next)) break;
                }
                // The tug has to come after reading.
                if (task.Never != null && !isKind) next.Me.Tugs = t < NoteRules.Reading + 1f ? 0 : 1;
                if (task.Count != null && isKind) (next.Me.Rings, next.Me.Tugs, next.Me.Opened, next.Me.Shut, next.Me.Spins, next.Me.Nods, next.Me.Shakes, next.Me.Moves, next.Friend.Rings, next.Friend.Jumps, next.Friend.Tugs) = (3, 3, 3, 3, 3, 3, 3, 3, 3, 3, 3);
                rules.Step(next, next, -1, false, 0.05f);
                if (rules.Holder < 0) return state.Slips[0].End;
            }
            return NoteEnd.Open;
        }
    }
}
