using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;

// Two bodies play the dinner by its real rules (DinnerRules.cs of the copy): walking takes time, people think, get it wrong, go away.
// How people think is a guess, and the computer partner is imitated (DinnerMate needs Unity): one thing of the kind the player did last, every so often.
static class Sim
{
    const float Tick = 0.1f, Walks = 2.3f, Runs = 4.3f;
    static readonly float[] LidZ = { -3.3f, -0.5f, 2.5f, 5.3f };
    static readonly float[] Moving = { 0f, 0f };
    static int failed;

    static void Is(bool isSo, string what)
    {
        if (isSo) return;
        if (++failed < 20) Console.WriteLine("WRONG: " + what);
    }

    static int Main(string[] args)
    {
        int games = int.Parse(args[0]);
        Corners();
        Evenings(games);
        float talk = Talk(args[1]);
        Console.WriteLine($"from sitting down until the chandelier falls, by the lines and the waits: about {talk / 60f:0.0} min");
        foreach (string kind in new[] { "new", "quick", "clumsy", "asleep" })
            foreach (string who in new[] { "together", "alone", "one away", "away on a chair", "away with a card", "one leaves" })
            {
                var all = new List<(float puzzle, float fifth, int wrong)>();
                // Asleep: somebody who touches something once in one to four minutes.
                int count = kind == "asleep" ? games / 10 : games;
                all.AddRange(Enumerable.Range(0, count).AsParallel().AsOrdered().Select(i => Play(kind, who, i)));
                float At(float part, Func<(float puzzle, float fifth, int wrong), float> of) => all.Select(of).OrderBy(t => t).ElementAt((int)((count - 1) * part)) / 60f;
                Console.WriteLine($"{kind,-7} {who,-17} puzzle {At(0.5f, t => t.puzzle):0.0} (9 of 10 within {At(0.9f, t => t.puzzle):0.0}), fifth {At(0.5f, t => t.fifth):0.0}, from sitting down {At(0.5f, t => t.puzzle + t.fifth) + talk / 60f:0.0} min, longest {At(1f, t => t.puzzle + t.fifth) + talk / 60f:0.0}, wrong {all.Average(t => t.wrong):0.0}");
            }
        Console.WriteLine(failed == 0 ? "All right." : failed + " wrong.");
        return failed == 0 ? 0 : 1;
    }

    // As in Dinner.Eat, Toast, WantOut and StartGame.
    static float Talk(string file)
    {
        var lines = JsonDocument.Parse(File.ReadAllText(file)).RootElement.GetProperty("lines").EnumerateArray().ToLookup(l => l.GetProperty("id").GetString().Split('.')[1], l => l.GetProperty("text").GetString().Length);
        float Say(string group, float gap = 0.3f) => lines[group].Sum(n => MathF.Max(1.8f, n / 13f + 0.5f) + MathF.Max(0.25f, gap));
        float untie = 1.2f + Say("untie"), eat = MathF.Max(34f, Say("serve", 0.7f) + Say("taste", 0.8f) + Say("salt") + Say("spice", 0.9f) + 3.4f + Say("saving") + 4f + Say("armour") + 3f);
        float toast = 2f + Say("toast") + 5f + Say("thanks") + Say("outside", 0.8f), game = 4 * 1.15f + 2f + 32f / 2.6f + 1f + Say("game2") + 0.5f + 7.1f + 1.4f + Say("game3") + 2f + 3.4f;
        return untie + eat + toast + game + Say("rooms") + 0.4f;
    }

    static DinnerRules New(int seed, out DinnerState state)
    {
        state = new DinnerState { Step = DinnerStep.Puzzle };
        return new DinnerRules(state, seed);
    }

    static void Evenings(int games)
    {
        var seen = new HashSet<string>();
        for (int i = 0; i < games; i++)
        {
            New(i, out DinnerState state);
            int[] right = state.Right;
            Is(right.Distinct().Count() == 4 && right.All(c => c >= 0 && c < 16 && !DinnerRules.IsFriends(c)) && right.Count(c => c % 2 == 0) == 2, "chairs " + string.Join(" ", right));
            seen.Add(string.Join(" ", right));
        }
        Console.WriteLine($"{games} evenings, {seen.Count} different answers");
    }

    static void Run(DinnerRules rules, float seconds, int computer = -1, float[] still = null)
    {
        for (float t = 0f; t < seconds; t += Tick) rules.Step(Tick, computer, still ?? Moving);
    }

    static void Corners()
    {
        DinnerRules rules = New(1, out DinnerState state);
        state.Step = DinnerStep.Table;
        Is(!rules.Sit(0, DinnerRules.SeatOfBro) && rules.Sit(0, 6) && !rules.Sit(1, 6) && rules.Sit(1, 7), "sitting");
        state.AreMealsOpen = true;
        for (int i = 0; i < DinnerRules.Bites; i++) Is(rules.Eat(0), "cannot eat");
        Is(!rules.Eat(0) && !rules.Lift(0) && !rules.Tip(3), "too much, or too early");
        state.Step = DinnerStep.Puzzle;
        Is(!rules.Wipe(0), "wipes a chandelier that hangs high");
        rules.Shake();
        int shown = state.Under[Array.IndexOf(state.Lids, true)];
        Is(state.IsKnown(shown) && state.IsSigned(state.Right[shown]) && state.CountRight() == 0, "the example is not whole");
        // Somebody who still sits falls off when the other one tips the chair.
        Is((state.IsSigned(6) || rules.Tip(6)) && state.Seats[0] == DinnerState.Standing, "a chair with somebody on it cannot be tipped");
        Is(!rules.Tip(6) && !rules.Sit(0, 6), "tips twice, or sits in the puzzle");
        for (int body = 0; body < 2; body++)
        {
            int chair = Enumerable.Range(0, 16).First(c => !DinnerRules.IsFriends(c) && !state.IsSigned(c)), board = Enumerable.Range(0, 8).First(b => (state.Wiped & 1 << b) == 0);
            Is(rules.Tip(chair) && rules.Wipe(board) && !rules.Wipe((board + 4) % 8), "body " + body + " cannot do everything");
        }
        for (int i = 0; i < 4; i++) rules.Lift(i);
        Is(rules.Take(0, 0) && !rules.Take(0, 1) && !rules.Take(1, 0) && rules.Take(1, 1), "one card in a hand");
        Is(!rules.Lay(0, DinnerState.HeadOfTable) && state.Mistakes == 0, "a card with the host is no mistake");
        Is(!rules.Lay(0, Enumerable.Range(0, 16).First(c => !state.IsSigned(c))), "lays at a sign nobody saw");
        // Away with a card: it goes home, the one who moves keeps theirs.
        Run(rules, 1f, -1, new[] { 100f, 0f });
        Is(state.CardOf(0) < 0 && state.CardOf(1) >= 0, "a card stays in the hand of somebody who is away");
        // The computer hands it over.
        int card = state.CardOf(1);
        Run(rules, 0.2f, 1);
        Is(state.CardOf(0) == card, "the computer keeps a card");
        for (int i = 1; i <= 4; i++)
        {
            if (state.CardOf(0) < 0) rules.Take(0, Enumerable.Range(0, 4).First(l => state.CardUnder(l) >= 0));
            int held = state.CardOf(0), wrong = Enumerable.Range(0, 16).First(c => state.IsSigned(c) && c != state.Right[held]);
            Is(rules.Lay(0, wrong) && state.Mistakes == i && rules.WrongCard == held, "a mistake");
        }
        rules.StartOver();
        Is(state.Mistakes == 0, "does not start over");

        // The fifth place.
        rules = New(2, out state);
        (state.Step, state.IsFifthOut) = (DinnerStep.Fifth, true);
        rules.Step(2f, -1, Moving);
        Is(rules.Try() && !rules.Try() && state.Rings == 1 && !rules.Pull(0) && !rules.TakeKey(), "the lid only rings");
        float One(params int[] bodies)
        {
            state.Board = 0f;
            float t = 0f;
            for (; state.Board < 1f; t += Tick) { foreach (int body in bodies) rules.Push(body); rules.Step(Tick, -1, Moving); }
            foreach (int body in bodies) rules.LetGo(body);
            return t;
        }
        float big = One(0), nerd = One(1), both = One(0, 1);
        Is(Math.Abs(big - nerd) < 0.15f && both < 0.6f * big, $"pushing takes {big:0.0}, {nerd:0.0} and together {both:0.0} s");
        for (int i = 0; i < 200; i++) { if (i % 4 == 0) rules.Pull(1); rules.Step(Tick, -1, Moving); }
        Is(state.IsFifthOpen && state.Pulls == 1, "falls although somebody holds it");
        var stays = new List<float>();
        for (int i = 0; i < 4; i++)
        {
            if (i > 0) rules.Pull(1);
            rules.LetGo(1);
            float t = 0f;
            for (; state.IsFifthOpen && t < 60f; t += Tick) rules.Step(Tick, -1, Moving);
            stays.Add(t);
            Is(!rules.TakeKey(), "takes the key through the lid");
        }
        Is(Math.Abs(stays[0] - 3f) < 0.3f && Math.Abs(stays[1] - 6f) < 0.3f && Math.Abs(stays[3] - 12f) < 0.3f, "stays up " + string.Join(" ", stays));
        Is(rules.Pull(0) && rules.TakeKey() && !rules.TakeKey(), "one key");
        Run(rules, 30f);
        Is(state.IsFifthOpen, "falls after the key");
        state.Step = DinnerStep.Sleep;
        state.Seats = new[] { -1, -1 };
        Is(rules.Lie(0, true) && rules.Lie(1, true) && state.Seats[0] != state.Seats[1], "both on the same half of the bed");
    }

    static float ChairZ(int chair) => 1f + (chair / 2 - 3.5f) * 2.15f;

    sealed class Body
    {
        public float X = -2.6f, Z = -2f, Busy, Still;
        public Action Then;
    }

    static (float, float, int) Play(string kind, string who, int seed)
    {
        var chance = new Random(seed);
        DinnerRules rules = New(seed, out DinnerState state);
        var bodies = new[] { new Body(), new Body { X = 2.6f } };
        if (who == "away on a chair") state.Seats[1] = seed % 2 == 0 ? 7 : state.Right[seed / 2 % 4];
        rules.Shake();
        bool isAway = who.StartsWith("away") || who == "one away", hasTaken = false;
        float time = 0f, fifth = 0f, leaves = (float)chance.NextDouble() * 150f, startOver = 0f, untilMate = 4f, lastAt = -100f, held = 0f;
        int wrong = 0, holds = -1;
        string last = "";
        float R(float from, float to) => from + (to - from) * (float)chance.NextDouble();
        while (!state.HasKey)
        {
            time += Tick;
            if (time > 5400f)
            {
                Is(false, $"{kind}, {who}, {seed}: still busy after an hour and a half, {state.Step}, {state.PartFor(0)}, right {state.CountRight()}");
                break;
            }
            bool isAlone = who == "alone" || who == "one leaves" && time > leaves;
            if (who == "away with a card" && !hasTaken && chance.Next(100) == 0)
            {
                int lid = Enumerable.Range(0, 4).FirstOrDefault(l => state.CardUnder(l) >= 0, -1);
                if (lid >= 0) { rules.Lift(lid); hasTaken = rules.Take(1, lid); }
            }
            bodies[1].Still = isAway ? bodies[1].Still + Tick : 0f;
            rules.Step(Tick, isAlone ? 1 : -1, new[] { 0f, bodies[1].Still });
            while (rules.News.Count > 0)
            {
                DinnerNews news = rules.News.Dequeue();
                if (news == DinnerNews.Wrong) { wrong++; if (state.Mistakes == 4) startOver = 2.1f; }
                if (news == DinnerNews.Laid) (state.Step, fifth) = (DinnerStep.Fifth, time);
            }
            if (startOver > 0f && (startOver -= Tick) <= 0f) rules.StartOver();
            // The chairs click, it slides out, he sits down again.
            if (state.Step == DinnerStep.Fifth && !state.IsFifthOut && time > fifth + 7f) state.IsFifthOut = true;
            if (rules.Idle == 0f) Is(state.Cards.Where(c => c != -1).GroupBy(c => c).All(g => g.Count() == 1), "two cards in one place");
            if (rules.Idle == 0f) Is(Enumerable.Range(0, 4).All(c => state.Cards[c] < 0 || state.IsRight(c)), "a card lies wrong");
            for (int i = 0; i < 2; i++)
            {
                if (i == 1 && (isAway || isAlone)) continue;
                Body body = bodies[i];
                if ((body.Busy -= Tick) > 0f) continue;
                Action then = body.Then;
                body.Then = null;
                then?.Invoke();
                if (body.Then == null && !state.HasKey) Next(i, body);
            }
            if (holds == 1 && !isAlone && isAway) holds = -1;
            if (holds >= 0) { rules.Pull(holds); if ((held -= Tick) < 0f) { rules.LetGo(holds); holds = -1; } }
            if (isAlone && (untilMate -= Tick) <= 0f) { untilMate = R(3.5f, 6f); Mate(); }
        }
        return (fifth > 0f ? fifth : time, time - fifth, wrong);

        // Thinks, walks, and does it.
        void Go(Body body, float x, float z, float think, Action then, float speed = Walks)
        {
            bool isAround = x * body.X < 0f && Math.Abs(x) > 1.5f;
            float way = isAround ? Math.Min(body.Z + 9.3f + z + 9.3f, 22.6f - body.Z - z) + 5.4f : Math.Abs(body.Z - z) + Math.Abs(body.X - x);
            (body.X, body.Z, body.Busy, body.Then) = (x, z, think + way / speed, then);
        }

        void Did(string what, bool isDone) { if (isDone) (last, lastAt) = (what, time); }

        void Next(int i, Body body)
        {
            float side = body.X < 0f ? -2.6f : 2.6f, think = kind == "quick" ? R(0.4f, 1.5f) : kind == "asleep" ? R(60f, 240f) : R(1.2f, 4.5f);
            if (state.Step == DinnerStep.Fifth) { Finish(i, body, think); return; }
            // Somebody new often just looks around, less when the screen says it in plain words.
            if (kind != "quick" && chance.NextDouble() < (rules.Idle > 25f ? 0.1f : 0.35f)) { Go(body, side, Math.Clamp(body.Z + R(-5f, 5f), -8f, 8f), think, null); return; }
            int card = state.CardOf(i), what = chance.Next(5);
            bool isLost = kind == "clumsy" || kind == "new" && chance.NextDouble() < 0.25;
            int[] seen = Enumerable.Range(0, 16).Where(c => state.IsSigned(c) && state.CardAt(c) < 0).ToArray();
            if (isLost && card >= 0 && what == 0 && seen.Length > 0) { Lay(seen[chance.Next(seen.Length)]); return; }
            if (isLost && what <= 1) { Tip(); return; }
            if (isLost && what == 2) { Wipe(); return; }
            if (card < 0)
            {
                int lid = Enumerable.Range(0, 4).Where(l => state.CardUnder(l) >= 0).OrderBy(l => state.Lids[l] ? 0 : 1).ThenBy(l => Math.Abs(LidZ[l] - body.Z)).FirstOrDefault(-1);
                if (lid < 0) { if (chance.Next(2) == 0) Tip(); else Wipe(); return; }
                Go(body, body.X < 0f ? -1.75f : 1.75f, LidZ[lid], think, () => { Did("lid", rules.Lift(lid)); rules.Take(i, lid); });
            }
            else if (!state.IsKnown(card)) Wipe();
            else if (!state.IsSigned(state.Right[card])) Tip();
            else Lay(state.Right[card]);

            void Lay(int chair) => Go(body, DinnerRules.Side(chair) * 2.6f, ChairZ(chair), think, () => rules.Lay(i, chair));
            void Tip()
            {
                int chair = Enumerable.Range(0, 16).Where(c => !DinnerRules.IsFriends(c) && !state.IsSigned(c)).OrderBy(c => Math.Abs(ChairZ(c) - body.Z) + (DinnerRules.Side(c) * body.X < 0f ? 12f : 0f)).FirstOrDefault(-1);
                if (chair >= 0) Go(body, DinnerRules.Side(chair) * 2.6f, ChairZ(chair), think * 0.4f, () => Did("chair", rules.Tip(chair)));
                else (body.Busy, body.Then) = (think, () => { });
            }
            void Wipe()
            {
                int board = Enumerable.Range(0, 8).Where(b => (state.Wiped & 1 << b) == 0).OrderBy(_ => chance.Next()).FirstOrDefault(-1);
                if (board >= 0) Go(body, side, 1f + R(-2f, 2f), think, () => Did("board", rules.Wipe(board)));
                else body.Busy = think;
            }
        }

        void Finish(int i, Body body, float think)
        {
            if (!state.IsFifthOut) { body.Busy = 1f; return; }
            if (state.Board < 1f)
            {
                // First the lid itself; what answers is the way.
                if (state.Rings == 0 || kind == "new" && body.Z != 1f && chance.Next(3) == 0) { Go(body, -1.4f, -8.8f, think, () => rules.Try()); return; }
                if (body.X != -7.2f) { Go(body, -7.2f, 1f, think, () => { }); return; }
                rules.Push(i);
                Did("push", true);
                body.Busy = 0.4f;
                return;
            }
            rules.LetGo(i);
            // Somebody else is at the cord, or it is still up: get the key. Otherwise pull.
            if (holds >= 0 && holds != i || state.IsFifthOpen && holds < 0)
            {
                Go(body, -1.4f, -8.8f, Math.Min(think, 1.5f), () => rules.TakeKey(), Runs);
                return;
            }
            bool isOnMyOwn = who != "together";
            Go(body, -7.2f, 1f, Math.Min(think, 2f), () => { if (holds < 0) { (holds, held) = (i, isOnMyOwn ? 0.7f : 6f); Did("pull", true); (body.Busy, body.Then) = (held + 0.2f, () => { }); } });
        }

        void Mate()
        {
            if (time - lastAt > 25f) return;
            if (last == "lid" && Array.IndexOf(state.Lids, false) >= 0) rules.Lift(Array.IndexOf(state.Lids, false));
            if (last == "board") rules.Wipe(Enumerable.Range(0, 8).FirstOrDefault(b => (state.Wiped & 1 << b) == 0, 0));
            if (last == "chair") { int chair = Enumerable.Range(0, 16).Where(c => !DinnerRules.IsFriends(c) && !state.IsSigned(c)).OrderBy(_ => chance.Next()).FirstOrDefault(-1); if (chair >= 0) rules.Tip(chair); }
            if (state.Step == DinnerStep.Fifth && state.Pulls > 0 && holds < 0) (holds, held) = (1, 30f);
        }
    }
}
