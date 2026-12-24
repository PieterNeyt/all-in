using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;

// Two imitated bodies play the evening by the real rules (NoteRules, NotePairs, NoteTimes, NoteCounter of the copy). How people move and what they
// do about a paper is a guess; whether a real body in Unity is seen the same way (NoteWatch) is not tried here.
static class Sim
{
    const float Tick = 0.05f;
    const int Gallery = 9;
    static int failed;
    static readonly int[,] ends = new int[64 * 2, 4];

    static void Is(bool isSo, string what)
    {
        if (isSo) return;
        if (System.Threading.Interlocked.Increment(ref failed) < 20) Console.WriteLine("WRONG: " + what);
    }

    static int Main(string[] args)
    {
        int games = int.Parse(args[0]);
        Texts(args[1]);
        Reachable();
        Counters();
        foreach (string who in new[] { "together", "alone" })
            foreach (string kind in new[] { "willing", "mixed", "asleep", "from the castle" }) Evenings(games, who, kind);
        Following();
        Console.WriteLine("\nwilling and mixed, together and alone: done / refused / shown");
        for (int i = 0; i < NotePair.All.Length; i++)
            Console.WriteLine($"{NotePair.All[i].Name,-12} {string.Join("   ", Enumerable.Range(0, 2).Select(s => $"{ends[i * 2 + s, 1],6} {ends[i * 2 + s, 2],6} {ends[i * 2 + s, 3],6}"))}");
        Console.WriteLine(failed == 0 ? "All right." : failed + " wrong.");
        return failed == 0 ? 0 : 1;
    }

    static void Texts(string path)
    {
        var ids = JsonDocument.Parse(File.ReadAllText(path)).RootElement.GetProperty("lines").EnumerateArray().Select(l => l.GetProperty("id").GetString()).ToHashSet();
        Is(NotePair.All.Length <= 64, "more pairs than bits");
        Is(NotePair.All.Select(p => p.Name).Distinct().Count() == NotePair.All.Length, "a name twice");
        foreach (NotePair pair in NotePair.All)
        {
            if (pair.Place == NotePlace.Castle) Is(ids.Contains(pair.Slip + ".1"), "no line for " + pair.Name);
            foreach (Note note in pair.Notes)
            {
                Is((note.While == null) != (note.Times == null), pair.Name + ": one of While and Times");
                Is(note.Words.Length <= 82, $"{pair.Name}: {note.Words.Length} signs");
                Is(note.Seconds > NoteRules.Reading + 10f, pair.Name + ": too short");
            }
        }
        foreach (NotePlace place in Enum.GetValues<NotePlace>())
            Console.WriteLine($"{place}: {NotePair.All.Count(p => p.Place == place)} pairs, {NotePair.All.Count(p => p.Place == place && p.IsForComputer)} of them alone, longest {NotePair.All.Where(p => p.Place == place).SelectMany(p => p.Notes).Max(n => n.Words.Length)} signs");
    }

    // ---- One moment of a body that really tries, and one that does the opposite

    static NoteMoment Moment(Random r, NotePlace place, int room)
    {
        bool isTable = place == NotePlace.Table;
        return new NoteMoment { Me = Body(r, isTable), Friend = Body(r, isTable), Apart = isTable ? 1.2f : 0.9f + 0.42f * (float)r.NextDouble(), BehindFriend = r.Next(180), AwayFromFriend = r.Next(85), Room = room, HavePlates = isTable, IsNearSmall = !isTable && r.Next(3) == 0 };
    }

    static NoteBody Body(Random r, bool isSeated) => new NoteBody { Speed = isSeated ? 0f : r.NextDouble() < 0.7 ? 2.2f : 0f, Up = -5f };

    // What somebody has to do for this paper. False: it can not be done like this.
    static void Try(ref NoteMoment m, NotePair pair, int side, float age, bool isBeat, Random r)
    {
        switch (pair.Name + side)
        {
            case "first.tug0": case "first.tug1": case "tug0": m.Me.Tugs = isBeat ? 1 : 0; break;
            case "first.stare0": case "first.stare1": case "eyes0": case "chew0": m.Me.IsAtFriend = true; m.AwayFromFriend = 0f; break;
            case "first.nod0": case "first.nod1": case "agree0": case "taste0": m.Me.Nods = isBeat ? 1 : 0; break;
            case "agree1": case "taste1": m.Me.Shakes = isBeat ? 1 : 0; break;
            case "first.close0": case "first.close1": case "near1": m.Apart = 0.7f; break;
            case "room1": m.Moves = isBeat && r.Next(6) == 0 ? 1 : 0; break;
            case "wall0": case "painting0": m.Me.Speed = 0f; m.Me.IsAtFriend = false; break;
            case "sight1": m.BehindFriend = 20f; break;
            case "race0": m.Me.Firsts = isBeat && r.Next(6) == 0 ? 1 : 0; break;
            case "afteryou0": m.Friend.Firsts = isBeat && r.Next(6) == 0 ? 1 : 0; break;
            case "slack1": m.Apart = 1.45f; break;
            case "crouch0": m.Friend.IsLow = isBeat && r.Next(4) == 0 || age % 9f > 8f; break;
            case "jump0": m.Friend.Jumps = isBeat && r.Next(5) == 0 ? 1 : 0; break;
            case "pace1": m.Me.Speed = 4f; break;
            case "circle0": m.Circled = 60f * Tick; break;
            case "ceiling0": m.Me.Up = 40f; break;
            case "shoulder0": m.Me.Backs = isBeat ? 1 : 0; break;
            case "doors1": m.Friend.Opened = isBeat && r.Next(6) == 0 ? 1 : 0; break;
            case "small0": m.Me.IsInSmall = age > 10f; break;
            case "back0": m.AwayFromFriend = 160f; break;
            case "back1": m.Friend.IsAtFriend = r.Next(3) == 0; break;
            case "eat0": case "chew1": m.Me.Bites = isBeat ? 1 : 0; break;
            case "guest0": m.Me.IsAtHost = true; break;
            case "chair0": m.Me.Stood = isBeat ? 1 : 0; break;
        }
    }

    // The opposite of what a paper forbids.
    static void Break(ref NoteMoment m, NotePair pair, int side, bool isBeat)
    {
        switch (pair.Name + side)
        {
            case "room0": m.Moves = isBeat ? 1 : 0; break;
            case "wall1": case "painting1": m.Friend.Speed = 0f; break;
            case "sight0": case "circle1": m.AwayFromFriend = 150f; break;
            case "race1": m.Friend.Firsts = isBeat ? 1 : 0; break;
            case "afteryou1": m.Me.Firsts = isBeat ? 1 : 0; break;
            case "small1": m.Friend.IsInSmall = true; break;
            case "slack0": m.Apart = 1.45f; break;
            case "crouch1": m.Me.IsLow = true; break;
            case "jump1": m.Me.Jumps = isBeat ? 1 : 0; break;
            case "eyes1": m.Me.IsAtFriend = true; break;
            case "pace0": m.Me.Speed = 4f; break;
            case "near0": m.Apart = 0.6f; break;
            case "tug1": m.Me.Tugs = isBeat ? 1 : 0; break;
            case "ceiling1": m.Me.Up = 40f; break;
            case "shoulder1": m.Me.Backs = isBeat ? 1 : 0; break;
            case "doors0": m.Me.Opened = isBeat ? 1 : 0; break;
            case "host0": m.Me.LeftHost = isBeat ? 1 : 0; break;
            case "host1": case "guest1": m.Me.IsAtHost = true; break;
            case "eat1": m.Me.Bites = isBeat ? 1 : 0; break;
            case "chair1": m.Me.Stood = isBeat ? 1 : 0; break;
        }
    }

    // Every paper can be done, can be left, and can be shown; a Never can be broken. Nothing stays open longer than its time.
    static void Reachable()
    {
        for (int i = 0; i < NotePair.All.Length; i++)
            for (int side = 0; side < 2; side++)
                foreach (string how in new[] { "does", "nothing", "breaks", "shows" })
                {
                    NotePair pair = NotePair.All[i];
                    Note note = pair.Notes[side];
                    var state = new NoteState();
                    state.Piles[0].Slips.Add(new NoteSlip { Pair = i, Side = side });
                    state.Piles[1].Slips.Add(new NoteSlip { Pair = i, Side = 1 - side });
                    var rules = new NoteRules(state, 1);
                    var r = new Random(i);
                    float t = 0f;
                    for (; state.Piles[0].Open != null && t < 200f; t += Tick)
                    {
                        // Quiet: walks, looks where it goes, at an ordinary distance.
                        bool isTable = pair.Place == NotePlace.Table;
                        var m = new NoteMoment { Me = new NoteBody { Speed = isTable ? 0f : 2f }, Friend = new NoteBody { Speed = isTable ? 0f : 2f }, Apart = 1.1f, BehindFriend = 90f, AwayFromFriend = 40f, Room = Gallery, HavePlates = true };
                        bool isBeat = (int)(t / 1.2f) != (int)((t - Tick) / 1.2f);
                        if (how == "does") Try(ref m, pair, side, t, isBeat, r);
                        if (how == "breaks") Break(ref m, pair, side, isBeat);
                        if (how == "shows" && t > 5f) rules.Show(0);
                        rules.Step(m, m, Tick);
                    }
                    NoteEnd end = state.Piles[0].Slips[0].End, right = how == "shows" ? NoteEnd.Shown : note.IsNever ? how == "breaks" ? NoteEnd.Refused : NoteEnd.Done : how == "does" ? NoteEnd.Done : NoteEnd.Refused;
                    Is(end == right, $"{pair.Name} {side} {how}: {end} after {t:0} s, not {right}");
                    Is(t <= note.Seconds + 1f, $"{pair.Name} {side}: open for {t:0} s");
                }
    }

    // Head and feet through the real counter, at slow and at fast pictures.
    static void Counters()
    {
        foreach (int fps in new[] { 30, 60, 144 })
        {
            NoteBody All(Func<float, (float turn, float up, bool air)> at, float seconds)
            {
                var counter = new NoteCounter();
                var sum = new NoteBody();
                for (int i = 0; i < seconds * fps; i++)
                {
                    (float turn, float up, bool air) = at(i / (float)fps);
                    var now = new NoteBody { Up = up };
                    counter.Go(ref now, turn, air, 1f / fps);
                    (sum.Nods, sum.Shakes, sum.Jumps, sum.Backs) = (sum.Nods + now.Nods, sum.Shakes + now.Shakes, sum.Jumps + now.Jumps, sum.Backs + now.Backs);
                }
                return sum;
            }
            float Wave(float t, float wide, float each) => wide * MathF.Sin(t * MathF.Tau / each);
            NoteBody nods = All(t => (0f, t < 2.4f ? Wave(t, 15f, 0.8f) : 0f, false), 5f), shakes = All(t => (t < 2.4f ? Wave(t, 25f, 0.8f) : 0f, 0f, false), 5f);
            NoteBody walks = All(t => (Wave(t, 60f, 9f), Wave(t, 8f, 5f), false), 40f), corner = All(t => (Math.Min(t * 60f, 90f), 0f, false), 6f);
            NoteBody behind = All(t => (t % 5f < 0.5f ? t % 5f * 320f : t % 5f < 2f ? 160f : t % 5f < 2.5f ? 160f - (t % 5f - 2f) * 320f : 0f, 0f, false), 10f), jumps = All(t => (0f, 0f, t % 2f > 1.4f), 6f);
            Console.WriteLine($"{fps,3} pictures: 3 nods {nods.Nods}, 3 shakes {shakes.Shakes}, 2 looks behind and back {behind.Backs}, 3 jumps {jumps.Jumps}, looking around 40 s {walks.Nods}/{walks.Shakes}/{walks.Backs}, a corner {corner.Shakes}/{corner.Backs}");
            Is(nods.Nods >= 3 && nods.Nods <= 4 && nods.Shakes == 0, "nods");
            Is(shakes.Shakes >= 3 && shakes.Shakes <= 4 && shakes.Nods == 0, "shakes");
            Is(jumps.Jumps == 3 && behind.Backs == 4, "jumps or looks behind");
            Is(walks.Nods + walks.Shakes + walks.Backs + corner.Shakes + corner.Backs == 0, "sees things in quiet walking");
        }
    }

    // ---- Whole evenings

    static void Evenings(int games, string who, string kind)
    {
        var counts = new int[8];
        for (int i = 0; i < games; i++) counts[Evening(new Random(i * 7 + kind.Length), who == "alone", kind, new NoteState())]++;
        Console.WriteLine($"{who,-9} {kind,-16} papers each: " + string.Join(", ", counts.Select((n, c) => (n, c)).Where(p => p.n > 0).Select(p => $"{p.c} in {p.n}")));
    }

    static int Evening(Random r, bool isAlone, string kind, NoteState state)
    {
        var rules = new NoteRules(state, r.Next());
        int computer = isAlone ? r.Next(2) : -1, room = 1;
        // Does it, leaves it, breaks it, shows it: for each of the two and each paper.
        int[] ways = new int[2];
        int known = 0;
        float open = 0f;
        void Step(NotePlace place)
        {
            if (state.Piles[0].Slips.Count != known)
            {
                known = state.Piles[0].Slips.Count;
                Check(state, computer, room, place);
                for (int b = 0; b < 2; b++) ways[b] = kind == "willing" ? 0 : kind == "asleep" ? 1 : r.Next(4);
                // Whoever would show it does so somewhere in the first half minute.
            }
            NoteMoment first = Moment(r, place, room), second = first;
            (second.Me, second.Friend) = (first.Friend, first.Me);
            bool isBeat = r.Next((int)(1.5f / Tick)) == 0;
            for (int b = 0; b < 2; b++)
            {
                if (state.Piles[b].Open is not NoteSlip slip) continue;
                if (b == 0) Way(ref first, slip); else Way(ref second, slip);
                if (ways[b] == 3 && r.NextDouble() < Tick / 8f) rules.Show(b);

                void Way(ref NoteMoment m, NoteSlip s)
                {
                    if (ways[b] == 0 && !s.Note.IsNever) Try(ref m, s.Of, s.Side, s.Age, isBeat, r);
                    if (ways[b] == 2 && s.Note.IsNever && s.Age > 12f) Break(ref m, s.Of, s.Side, isBeat);
                }
            }
            rules.Step(first, second, Tick);
            open = rules.IsAnyOpen ? open + Tick : 0f;
            Is(open < 50f, "a paper stays open");
            for (int b = 0; b < 2; b++) Private(state, b);
        }
        void Bring(NotePlace place) => rules.Give(place, Moment(r, place, room), Moment(r, place, room), computer);

        if (kind != "from the castle")
        {
            Bring(NotePlace.Chained);
            for (float t = 0f; t < 8f; t += Tick) Step(NotePlace.Chained);
        }
        // Six hours of 25 s. He stands somewhere now and then, speaks at the strokes, and doors are open.
        float clock = 18f, busy = 0f, stays = 8f;
        while (clock < 24f)
        {
            float before = clock;
            clock += Tick / 25f;
            if ((int)clock != (int)before) busy = 4f + 5f * (float)r.NextDouble();
            else if (busy <= 0f && r.NextDouble() < Tick / 14f) busy = 2f + 8f * (float)r.NextDouble();
            busy -= Tick;
            stays -= Tick;
            if (stays <= 0f) (room, stays) = (r.Next(12), 5f + 25f * (float)r.NextDouble());
            if (!rules.IsAnyOpen && busy <= 0f && NoteTimes.IsTime(clock, state.Count(NotePlace.Castle))) Bring(NotePlace.Castle);
            Step(NotePlace.Castle);
        }
        rules.CloseAll();
        Is(!rules.IsAnyOpen, "open at midnight");
        Is(state.Count(NotePlace.Castle) >= 1, "no paper in the castle");
        // From the walk to the table until the plates.
        room = 12;
        Bring(NotePlace.Table);
        for (float t = 0f; t < 90f; t += Tick) Step(NotePlace.Table);
        rules.CloseAll();
        Is(rules.Slip(0) != "", "nothing to let slip");
        for (int b = 0; b < 2; b++)
            foreach (NoteSlip slip in state.Piles[b].Slips)
            {
                Is(slip.End != NoteEnd.Open, "open at the end");
                if (kind == "willing" || kind == "mixed") ends[slip.Pair * 2 + slip.Side, (int)slip.End]++;
            }
        state.IsTold = true;
        Is(state.For(0) == state && state.For(1) == state, "not told at the end");
        Is(NoteRules.Verdict(state) != "", "no verdict");
        int each = state.Piles[0].Slips.Count;
        Is(each == state.Piles[1].Slips.Count && each >= 3 && each <= 5, $"{each} papers");
        return each;
    }

    static void Check(NoteState state, int computer, int room, NotePlace place)
    {
        NoteSlip first = state.Piles[0].Last, second = state.Piles[1].Last;
        Is(first.Pair == second.Pair && first.Side == 1 - second.Side, "not a pair");
        Is(first.Of.Place == place, $"{first.Of.Name} in {place}");
        Is(first.Of.Name != "painting" || room == Gallery, "a painting outside the gallery");
        Is(state.Piles[0].Slips.Select(s => s.Pair).Distinct().Count() == state.Piles[0].Slips.Count, "the same pair twice");
        if (computer >= 0) Is(state.Piles[computer].Last.Note.Does != NoteDeed.None, first.Of.Name + ": the computer can not do this");
    }

    // What goes over the line never says what the other one has.
    static void Private(NoteState state, int body)
    {
        List<NoteSlip> mine = state.For(body).Piles[body].Slips, theirs = state.For(body).Piles[1 - body].Slips, real = state.Piles[1 - body].Slips;
        Is(mine == state.Piles[body].Slips && theirs.Count == real.Count, "papers missing");
        for (int i = 0; i < theirs.Count; i++) Is(real[i].End == NoteEnd.Shown ? theirs[i] == real[i] : theirs[i].Pair == -1 && theirs[i].End == NoteEnd.Open && theirs[i].Far == 0f, "a secret went over the line");
    }

    // The same two people, evening after evening.
    static void Following()
    {
        int same = 0, soonest = 99;
        for (int people = 0; people < 200; people++)
        {
            var r = new Random(people);
            var last = new Dictionary<int, int>();
            ulong met = 0;
            for (int evening = 0; evening < 10; evening++)
            {
                var state = new NoteState { Met = met };
                Evening(r, false, "mixed", state);
                met = state.Met;
                foreach (NoteSlip slip in state.Piles[0].Slips)
                {
                    if (slip.Of.Place == NotePlace.Castle && last.TryGetValue(slip.Pair, out int before))
                    {
                        if (evening - before == 1) same++;
                        soonest = Math.Min(soonest, evening - before);
                    }
                    last[slip.Pair] = evening;
                }
            }
        }
        Console.WriteLine($"200 couples, 10 evenings each: a castle pair came back after {soonest} evenings at the soonest, {same} times on the very next evening");
    }
}
