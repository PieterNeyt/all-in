using System;
using System.Collections.Generic;
using System.Linq;

// Plays the rules of the castle and the dinner without Unity: first at random, wrong on purpose, then as somebody who wants to go on. Every evening has to end.
static class Program
{
    const float Dt = 0.1f;
    static int bad;
    static void Check(string what, int games, int failed, string more = "")
    {
        if (failed > 0) bad++;
        Console.WriteLine($"{(failed == 0 ? "ok  " : "FAIL")} {what}: {games - failed} of {games} {more}");
    }

    static int Main()
    {
        Try("castle, both roam and leave each other in doorways", 3000, Castle);
        Try("library", 3000, Library);
        Try("gallery", 3000, Gallery);
        Try("clock", 3000, Clock);
        Try("bath", 3000, Bath);
        Try("chairs", 3000, Chairs);
        Try("dinner, set the table", 3000, Table);
        Try("dinner, the fifth place", 3000, Fifth);
        Blocked();
        Leaving();
        Corner();
        return bad;
    }

    static void Try(string what, int games, Func<Random, bool> play)
    {
        int failed = 0; string first = "";
        for (int seed = 0; seed < games; seed++)
        {
            string why = "";
            bool isDone;
            try { isDone = play(new Random(seed)); }
            catch (Exception e) { (isDone, why) = (false, e.GetType().Name + " " + e.StackTrace.Split('\n')[0].Trim()); }
            if (!isDone && failed++ == 0) first = $"first with seed {seed} {why}";
        }
        Check(what, games, failed, first);
    }

    // Side: 0 in the room, 1 in the doorway, 2 behind it. Nobody gets past stone. The leaves take a second.
    static bool Castle(Random r)
    {
        var state = new CastleState { Needed = 3 };
        var rules = new CastleRules(state);
        int[] side = { 0, 0 };
        float swung = 0f, act = 0f;
        for (float t = 0f; t < 1500f; t += Dt)
        {
            bool isOpen = state.Port >= 0 && swung > 0.5f, isStone = state.Behind == Ring.Stone;
            if ((act -= Dt) <= 0f)
            {
                act = (float)r.NextDouble() * 4f;
                int who = r.Next(2);
                if (state.Port >= 0 && (isOpen || side[who] > 0)) side[who] = Math.Clamp(side[who] + r.Next(-1, 2), 0, isStone ? (state.Nook == Nook.Wall || state.Nook == Nook.Vent ? 1 : 0) : 2);
                int room = side[who] == 2 ? state.Behind : state.Room;
                if (r.Next(3) == 0) rules.Ask(room, r.Next(CastleRules.Ports(room)));
                if (r.Next(60) == 0) rules.Solve(r.Next(1, 12));
            }
            int before = state.Room;
            swung = Math.Clamp(swung + (state.Port >= 0 && state.IsOpen ? Dt : -Dt), 0f, 1f);
            bool isIn = !(state.Nook >= Nook.Table && state.Nook <= Nook.Eye) && side.Contains(1);
            rules.Tick(Dt, swung <= 0f, side.Contains(1), isIn, side[0] == 2, side[1] == 2, false);
            if (state.Port < 0) side = new[] { 0, 0 };
            if (state.Room < 0 || state.Room > 12 || state.Room == CastleRules.Friends) return false;
        }
        if (state.Struck != Ring.Midnight) return false;
        // Whoever still wants to: the way to the table from here.
        for (float t = 0f; t < 200f; t += Dt)
        {
            if (state.Room == Ring.Dining && state.Port < 0) return true;
            bool isStone = state.Port >= 0 && state.Behind == Ring.Stone, isWay = state.Port >= 0 && !isStone && (state.Port == CastleRules.WayToTable(state.Room, state.Hour) || side.Contains(2));
            if (state.Port < 0) rules.Ask(state.Room, CastleRules.WayToTable(state.Room, state.Hour));
            else if (swung > 0.5f) side = isWay ? new[] { 2, 2 } : new[] { 0, 0 };
            swung = Math.Clamp(swung + (state.Port >= 0 && state.IsOpen ? Dt : -Dt), 0f, 1f);
            rules.Tick(Dt, swung <= 0f, false, false, side[0] == 2, side[1] == 2, false);
            if (state.Port < 0) side = new[] { 0, 0 };
        }
        return false;
    }

    static bool Library(Random r)
    {
        var state = new LibraryState();
        var rules = new LibraryRules(state, r.Next());
        bool isAlone = r.Next(2) == 0;
        for (int i = 0; i < 300; i++)
        {
            int who = r.Next(2);
            switch (r.Next(7))
            {
                case 0: rules.Climb(who, who == 0); break;
                case 1: rules.Grab(who, who == 1); break;
                case 2: rules.Leave(who); break;
                case 3: rules.Pull(who, (float)r.NextDouble() * 6f - 3f); break;
                case 4: rules.Take(who, r.Next(2, 8), r.Next(1, 4), who == 0, isAlone); break;
                case 5: rules.Roll((float)r.NextDouble() * 6f - 3f, 1f); break;
            }
            rules.Watch(r.Next(2) == 0, r.Next(2) == 0, 0.5f);
        }
        for (int i = 0; i < 5000 && !rules.IsDone; i++)
        {
            if (!rules.IsUpstairs)
            {
                if (state.Rider < 0) rules.Climb(0, true);
                if (state.Pusher < 0) rules.Grab(1, true);
                if (Math.Abs(rules.Target - state.Ladder) > 0.1f) rules.Roll(rules.Target, Dt); else rules.Pull(0, rules.Target);
                continue;
            }
            int taker = LibraryRules.Fits(state.Shelves[state.Up], true) ? 0 : 1;
            rules.Watch(taker == 1, taker == 0, Dt);
            if (state.IsLit) rules.Take(taker, state.Walls[state.Up], state.Shelves[state.Up], taker == 0, isAlone);
        }
        return rules.IsDone;
    }

    static bool Gallery(Random r)
    {
        var state = new GalleryState();
        int[] low = { 3, 4, 8, 10, 11, 15, 17, 20, 23, 24, 27 };
        var rules = new GalleryRules(state, r.Next(), low);
        for (int i = 0; i < 400; i++)
        {
            int who = r.Next(2);
            switch (r.Next(7))
            {
                case 0: rules.Lift(who, who == 0); break;
                case 1: rules.Lift(who, who == 0, low[r.Next(low.Length)]); break;
                case 2: rules.Drop(who); break;
                case 3: rules.Take(who); break;
                case 4: rules.Rip(who, 1); break;
                case 5: rules.Hang(who == 0); break;
            }
            rules.Step(0.3f, (float)r.NextDouble() * 2f);
            rules.Pose(r.Next(2) == 0, 0.3f);
        }
        for (int i = 0; i < 5000 && !rules.IsDone; i++)
        {
            if (state.Carrier >= 0) rules.Hang(true);
            else if (state.Hung == GalleryRules.Cloth) { if (state.Lifter < 0) rules.Lift(0, true); rules.Take(1); }
            else if (state.Hung == GalleryRules.Carpet) { rules.Rip(0, 1); rules.Rip(1, 1); }
            else if (state.Hung == GalleryRules.Portrait) { if (state.Lifter < 0) rules.Lift(1, false, state.Target); rules.Take(0); }
            rules.Step(Dt, 0f);
            rules.Pose(true, Dt);
        }
        return rules.IsDone;
    }

    static bool Clock(Random r)
    {
        var state = new ClockState();
        var rules = new ClockRules(state, r.Next(), 14);
        for (int i = 0; i < 400; i++)
        {
            int who = r.Next(2);
            switch (r.Next(6))
            {
                case 0: rules.Stop(r.Next(14)); break;
                case 1: rules.Grab(who, who == 0); break;
                case 2: rules.Leave(who); break;
                case 3: rules.Tug(who); break;
                case 4: rules.Stand(who, r.Next(-1, 2)); break;
                case 5: rules.Hit(who); break;
            }
            rules.Step(0.4f);
        }
        int side = 1;
        for (int i = 0; i < 40000 && !rules.IsDone; i++)
        {
            if (!rules.IsLoose) rules.Stop(state.Right);
            else if (!rules.IsDown) { if (state.Holder < 0) rules.Grab(0, true); rules.Tug(1); }
            else if (i % 40 == 0) { side = -side; rules.Stand(0, side); rules.Stand(1, side); }
            rules.Step(Dt);
        }
        return rules.IsDone;
    }

    static bool Bath(Random r)
    {
        var state = new BathState();
        var rules = new BathRules(state);
        for (int i = 0; i < 600; i++)
        {
            int who = r.Next(2); bool isStrong = who == 1;
            switch (r.Next(8))
            {
                case 0: rules.TakePin(isStrong); break;
                case 1: rules.Turn(who, isStrong); break;
                case 2: rules.LetGo(who); break;
                case 3: rules.Pin(isStrong); break;
                case 4: rules.Flush(isStrong); break;
                case 5: rules.Grab(who, isStrong); break;
                case 6: rules.Leave(who); break;
            }
            rules.Step(0.3f, r.Next(2) == 0);
        }
        for (int i = 0; i < 20000 && !rules.IsDone; i++)
        {
            if (!state.IsPinned) { rules.TakePin(false); if (state.Turner < 0) rules.Turn(1, true); rules.Pin(false); }
            else if (!rules.IsOut) { if (state.Puller < 0) rules.Grab(1, true); }
            else if (rules.IsSwelling) rules.Flush(false);
            rules.Step(Dt, true);
        }
        return rules.IsDone;
    }

    static bool Chairs(Random r)
    {
        int[] below = { 81, 138, 211 }, beside = { 93, 149, 223 }, odds = { 94, 82, 107, 168, 177, 159, 224, 200, 212, 230, 238, 233 }, rowOf = Enumerable.Range(0, 260).Select(i => i / 20).ToArray();
        float[] mass = { 60f, 95f };
        foreach (int i in below.Concat(beside)) rowOf[i] = -1;
        var state = new ChairState();
        var rules = new ChairRules(state, below, beside, rowOf, 13, odds);
        for (int i = 0; i < 400; i++)
        {
            int who = r.Next(2);
            switch (r.Next(5))
            {
                case 0: rules.Sit(who, r.Next(3) == 0 ? r.Next(260) : below.Concat(beside).ElementAt(r.Next(6))); break;
                case 1: rules.Rise(who, mass); break;
                case 2: rules.Pull(who, r.Next(3), mass); break;
                case 3: rules.SitGood(who); break;
                case 4: rules.RiseGood(who); break;
            }
        }
        for (int i = 0; i < 100 && !(state.Found >= ChairRules.Finds && state.HasSat); i++)
        {
            for (int k = 0; k < 2; k++) { rules.Rise(k, mass); rules.RiseGood(k); }
            int cord = Enumerable.Range(0, 3).FirstOrDefault(c => (state.Pulled & 1 << c) == 0, -1);
            if (cord >= 0) { rules.Sit(0, below[cord]); rules.Sit(1, beside[cord]); rules.Pull(0, cord, mass); }
            else if (state.Found < ChairRules.Finds) rules.Sit(1 - ChairRules.Seer(state), state.Odd);
            else rules.SitGood(1);
        }
        return state.Found >= ChairRules.Finds && state.HasSat;
    }

    static bool Table(Random r)
    {
        var state = new DinnerState { Step = DinnerStep.Puzzle };
        var rules = new DinnerRules(state, r.Next());
        bool isLaid = false;
        void Hear() { while (rules.News.Count > 0) isLaid |= rules.News.Dequeue() == DinnerNews.Laid; if (state.Mistakes >= 4) rules.StartOver(); }
        for (int i = 0; i < 1500 && !isLaid; i++)
        {
            int who = r.Next(2);
            switch (r.Next(8))
            {
                case 0: rules.Sit(who, r.Next(16)); break;
                case 1: rules.Stand(who); break;
                case 2: rules.Lift(r.Next(4)); break;
                case 3: rules.Take(who, r.Next(4)); break;
                case 4: rules.Lay(who, r.Next(17)); break;
                case 5: rules.Wipe(r.Next(8)); break;
                case 6: rules.Tip(r.Next(16), who == 1); break;
                case 7: rules.DropCap(); rules.GiveCap(); break;
            }
            rules.Step(0.4f, true, true, false);
            Hear();
        }
        for (int i = 0; i < 200 && !isLaid; i++)
        {
            for (int lid = 0; lid < 4; lid++) { rules.Lift(lid); rules.Take(i % 2, lid); }
            for (int who = 0; who < 2; who++) if (rules.CardOf(who) >= 0) rules.Lay(who, DinnerRules.RightChair[rules.CardOf(who)]);
            Hear();
        }
        return isLaid;
    }

    static bool Fifth(Random r)
    {
        var state = new DinnerState { Step = DinnerStep.Fifth, IsFifthOut = true };
        var rules = new DinnerRules(state, 1);
        for (int i = 0; i < 1000 && !state.IsFifthOpen; i++)
        {
            int who = r.Next(2);
            if (r.Next(3) == 0) rules.Push(who == 1); else if (r.Next(3) == 0) rules.Pull(); else if (r.Next(5) == 0) rules.LetGo(who == 1);
            (rules.IsBlockedAhead, rules.IsBlockedBehind) = (r.Next(4) == 0, r.Next(4) == 0);
            rules.Step(0.2f, false, false, false);
        }
        (rules.IsBlockedAhead, rules.IsBlockedBehind) = (false, false);
        for (int i = 0; i < 1000 && !state.IsFifthOpen; i++) { rules.Push(true); rules.Step(Dt, false, false, false); if (state.Board >= 1f) rules.Pull(); }
        return state.IsFifthOpen && rules.TakeKey();
    }

    // Somebody stands where the sideboard has to go. Does whoever pushes get to know it?
    static void Blocked()
    {
        var state = new DinnerState { Step = DinnerStep.Fifth, IsFifthOut = true };
        var rules = new DinnerRules(state, 1) { IsBlockedAhead = true };
        for (float t = 0f; t < 60f; t += Dt) { rules.Push(true); rules.Step(Dt, false, false, false); }
        var field = typeof(DinnerState).GetField("IsBoardBlocked");
        Check("a minute of pushing against somebody says why", 1, field != null && (bool)field.GetValue(state) ? 0 : 1, $"the sideboard went {state.Board}");
        rules.IsBlockedAhead = false;
        for (float t = 0f; t < 5f; t += Dt) { rules.Push(true); rules.Step(Dt, false, false, false); }
        Check("and goes on when he is away", 1, state.Board >= 1f && !(field != null && (bool)field.GetValue(state)) ? 0 : 1);
    }

    // Door.IsSomebodyIn against who Teller.ShutAndLock brings away: 2.4 wide, 1.0 deep on the side of the leaf, 0.35 on the other.
    static void Corner()
    {
        string teller = System.IO.File.ReadAllText(Environment.GetEnvironmentVariable("TELLER"));
        float within = float.Parse(System.Text.RegularExpressions.Regex.Match(teller, @"door\.transform\.position\)\.magnitude < ([\d.]+)f").Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture);
        int places = 0, left = 0;
        for (float x = -2.5f; x <= 2.5f; x += 0.02f)
            for (float z = -2.5f; z <= 2.5f; z += 0.02f)
            {
                float offX = Math.Max(0f, Math.Abs(x) - 1.2f), offZ = Math.Max(0f, Math.Max(-1f - z, z - 0.35f));
                if (offX * offX + offZ * offZ > 0.34f * 0.34f) continue;
                places++;
                if (x * x + z * z >= within * within) left++;
            }
        Check($"places that keep the door open, and who is brought away within {within} m", places, left);
    }

    // Dinner.StartGame: one is at the door and is brought back, the other one runs there in that time. The numbers are those of Dinner, Teller, Player and DinnerNightSetup.
    static void Leaving()
    {
        const float GuardZ = -13f, GuardFrom = -13.3f + 0.15f, Dark = 0.45f + 0.35f, Run = 4.3f, Walk = 2.3f, Starting = 9f, Thin = 0.22f;
        foreach ((string how, float most) in new[] { ("runs", Run), ("walks", Walk) })
        {
            float nearest = float.NaN;
            for (float from = -4f; from > GuardZ; from -= 0.01f)
            {
                float z = from, speed = most;
                for (float t = 0f; t < Dark; t += 1f / 60f) z -= (speed = Math.Min(most, speed + Starting / 60f)) / 60f;
                if (z < GuardFrom - 0.3f - Thin) { nearest = from; break; }
            }
            Console.WriteLine($"info whoever {how} to the door from z {nearest:0.0} (not brought back: that is only from {GuardZ}) stands behind the guard when it comes");
        }
    }
}
