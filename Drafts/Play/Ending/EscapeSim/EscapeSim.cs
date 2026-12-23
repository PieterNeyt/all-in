using System;
using System.Linq;

// Two that do not know what to do, one of them sometimes the computer, and people who come and go. Everybody has to get out.
static class EscapeSim
{
    const float Tick = 0.1f, Longest = 60f * 30f;

    static int failed;

    static void Check(bool isRight, string what)
    {
        if (isRight) return;
        failed++;
        Console.WriteLine("WRONG: " + what);
    }

    static void Main()
    {
        Single();
        foreach (string way in new[] { "together", "alone thin", "alone strong", "coming and going" })
            foreach (bool isBreakfast in new[] { false, true })
            {
                double[] times = Enumerable.Range(0, 2000).Select(seed => (double)Play(seed, way, isBreakfast)).OrderBy(t => t).ToArray();
                Console.WriteLine($"{way,-18} {(isBreakfast ? "breakfast" : "home     ")}  half within {times[times.Length / 2]:0} s, slowest {times[times.Length - 1]:0} s");
                Check(times[times.Length - 1] < Longest, way + " got stuck");
            }
        Console.WriteLine(failed == 0 ? "All good." : failed + " wrong.");
        Environment.ExitCode = failed == 0 ? 0 : 1;
    }

    static bool Do(EscapeRules rules, int body, EscapeWish what, int which = 0) => rules.Judge(new EscapeAsk { What = what, Which = which }, body);

    static void Run(EscapeRules rules, float seconds)
    {
        for (float t = 0f; t < seconds; t += Tick) rules.Tick(Tick);
    }

    // The rules one by one. Body 1 is the strong one.
    static void Single()
    {
        var rules = new EscapeRules(new EscapeState(), 1);
        EscapeState s = rules.State;
        Check(rules.FlashAlone(), "on the floor the camera flashes");
        Check(Do(rules, 0, EscapeWish.TakeCamera) && !rules.FlashAlone(), "in a hand it does not flash by itself");
        Check(!Do(rules, 1, EscapeWish.Browse, 1), "only who holds it can browse");
        for (int i = 0; i < 20; i++) Do(rules, 0, EscapeWish.Browse, 1);
        Check(s.Photo == EscapeRules.Photos - 1 && s.HasSeenLast, "the last one is the last one");
        Check(Do(rules, 0, EscapeWish.Shoot) && s.Photo == EscapeRules.Photos, "one more after the painting");
        Check(!Do(rules, 1, EscapeWish.Slide, EscapeRules.HighBolt) && !Do(rules, 0, EscapeWish.Slide, EscapeRules.LowBolt), "everybody has a bolt of their own");
        Check(!Do(rules, 0, EscapeWish.Pass), "nobody goes past him before the door is open");
        Do(rules, 0, EscapeWish.Slide, EscapeRules.HighBolt);
        Do(rules, 1, EscapeWish.Slide, EscapeRules.LowBolt);
        Check(s.Step == EscapeStep.LastDoor, "both bolts open the door");
        Check(Do(rules, 0, EscapeWish.Pass) && !Do(rules, 1, EscapeWish.Pass), "one by one");
        Run(rules, EscapeRules.PassTime + 0.2f);
        Check(s.IsOut[0] && s.Step == EscapeStep.LastDoor, "the other one is still inside");
        Check(!Do(rules, 1, EscapeWish.Sandwich) && Do(rules, 0, EscapeWish.Sandwich), "the case belongs to the thin one");
        Do(rules, 1, EscapeWish.Pass);
        Run(rules, EscapeRules.PassTime + 0.2f);
        Check(s.Step == EscapeStep.Yard, "both are out");
        Do(rules, 0, EscapeWish.Hold, (int)EscapeGrip.WheelLeft);
        Run(rules, 10f);
        Check(s.Wheel == 0f, "the wrong way does nothing");
        Do(rules, 0, EscapeWish.LetGo);
        Do(rules, 0, EscapeWish.Hold, (int)EscapeGrip.WheelRight);
        Check(!Do(rules, 1, EscapeWish.Hold, (int)EscapeGrip.WheelLeft), "one at the wheel");
        Run(rules, 10f);
        Check(s.Wheel == 1f && s.Gate == 0f && !Do(rules, 0, EscapeWish.Sit, 0), "the wheel alone does not open the gate");
        Do(rules, 1, EscapeWish.Hold, (int)EscapeGrip.Gate);
        Run(rules, EscapeRules.GateStrong / 2f);
        Do(rules, 0, EscapeWish.LetGo);
        Run(rules, 20f);
        Check(s.Gate == 0f, "without the wheel it falls shut");
        Do(rules, 0, EscapeWish.Hold, (int)EscapeGrip.WheelRight);
        Run(rules, 20f);
        Check(s.IsGateOpen && s.Grips.All(g => g == EscapeGrip.None), "open");
        Run(rules, 30f);
        Check(s.IsGateOpen, "it stays open");
        Check(!Do(rules, 0, EscapeWish.Sit, 1) && Do(rules, 0, EscapeWish.Sit, 0) && !rules.GoBackIn(), "a place in the van");
        Check(Do(rules, 0, EscapeWish.Stand) && rules.GoBackIn(), "back in after all");
        Check(Do(rules, 0, EscapeWish.Sit, 1) && !Do(rules, 1, EscapeWish.Sit, 1) && Do(rules, 1, EscapeWish.Sit, 0) && s.Step == EscapeStep.Morning, "breakfast");
        Check(!Do(rules, 0, EscapeWish.Stand), "nobody leaves the table");
    }

    // Somebody who presses whatever is in reach.
    static EscapeAsk Guess(Random random, EscapeState s, int body, bool isBreakfast)
    {
        EscapeAsk Ask(EscapeWish what, int which = 0) => new EscapeAsk { What = what, Which = which };
        int chance = random.Next(100);
        if (s.Grips[body] != EscapeGrip.None) return chance < 6 ? Ask(EscapeWish.LetGo) : Ask(EscapeWish.Wave);
        switch (s.Step)
        {
            case EscapeStep.Frames:
                return chance < 20 ? Ask(EscapeWish.TakeCamera) : chance < 50 ? Ask(EscapeWish.Browse, random.Next(3) - 1) : chance < 60 ? Ask(EscapeWish.Shoot) : Ask(EscapeWish.Slide, random.Next(2));
            case EscapeStep.LastDoor:
                return chance < 10 ? Ask(EscapeWish.Sandwich) : Ask(EscapeWish.Pass);
            case EscapeStep.Yard when !s.IsGateOpen:
                return chance < 5 ? Ask(EscapeWish.Pass) : chance < 10 ? Ask(EscapeWish.Wave) : chance < 15 ? Ask(EscapeWish.Sit, body) : Ask(EscapeWish.Hold, 1 + random.Next(3));
            case EscapeStep.Yard:
                if (!s.IsOut[body]) return Ask(EscapeWish.Pass);
                if (s.Seats[body] >= 0) return Ask(isBreakfast && chance < 50 || chance < 5 ? EscapeWish.Stand : EscapeWish.Wave);
                return isBreakfast ? Ask(EscapeWish.Wave) : Ask(EscapeWish.Sit, body);
            default:
                return chance < 3 ? Ask(EscapeWish.Stand) : Ask(EscapeWish.Sit, random.Next(2));
        }
    }

    static float Play(int seed, string way, bool isBreakfast)
    {
        var random = new Random(seed);
        var rules = new EscapeRules(new EscapeState(), seed % 2);
        EscapeState s = rules.State;
        int computer = way == "together" ? -1 : way == "alone thin" ? seed % 2 : way == "alone strong" ? 1 - seed % 2 : random.Next(-1, 2);
        float late = 0f;
        for (float t = 0f; t < Longest; t += Tick)
        {
            if (way == "coming and going" && random.NextDouble() < 0.002)
            {
                int before = computer;
                computer = computer < 0 ? random.Next(2) : -1;
                rules.Changes(computer < 0 ? before : computer);
            }
            for (int body = 0; body < 2; body++)
            {
                if (body == computer) continue;
                if (random.NextDouble() < 0.08) rules.Judge(Guess(random, s, body, isBreakfast), body);
            }
            // It needs a moment to walk there.
            if (computer >= 0)
            {
                EscapeErrand errand = rules.For(computer);
                late = errand == EscapeErrand.Follow ? 0f : late + Tick;
                if (late > 2f) Help(rules, computer, errand);
                if (errand == EscapeErrand.Follow || errand == EscapeErrand.Slide || errand == EscapeErrand.Pass) Do(rules, computer, EscapeWish.LetGo);
                if (s.Seats[1 - computer] < 0) Do(rules, computer, EscapeWish.Stand);
            }
            rules.Tick(Tick);
            if (isBreakfast) rules.GoBackIn();
            Check(s.Passing < 0 || s.Grips[s.Passing] == EscapeGrip.None, "nobody holds the wheel in the doorway");
            Check(s.Step <= EscapeStep.LastDoor || s.Step == EscapeStep.Yard || s.IsGateOpen, "nobody leaves through a shut gate");
            if (s.Step == (isBreakfast ? EscapeStep.Morning : EscapeStep.Away)) return t;
        }
        return Longest;
    }

    static void Help(EscapeRules rules, int body, EscapeErrand errand)
    {
        switch (errand)
        {
            case EscapeErrand.Slide:
                Do(rules, body, EscapeWish.Slide, 0);
                Do(rules, body, EscapeWish.Slide, 1);
                break;
            case EscapeErrand.Pass: Do(rules, body, EscapeWish.Pass); break;
            case EscapeErrand.Wheel: Do(rules, body, EscapeWish.Hold, (int)EscapeGrip.WheelRight); break;
            case EscapeErrand.Gate: Do(rules, body, EscapeWish.Hold, (int)EscapeGrip.Gate); break;
            case EscapeErrand.Sit:
                Do(rules, body, EscapeWish.Sit, 0);
                Do(rules, body, EscapeWish.Sit, 1);
                break;
        }
    }
}
