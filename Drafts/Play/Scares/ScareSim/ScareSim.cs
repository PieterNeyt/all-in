using System;
using System.Collections.Generic;
using System.Linq;

// Two pretend players for an hour: they walk, stand and run, the story speaks, and not everything is possible everywhere.
static class ScareSim
{
    const float Delta = 0.05f, Hour = 3600f;

    class Round
    {
        public readonly List<(float at, ScareRules.Order order)> Given = new List<(float, ScareRules.Order)>();
        public readonly List<string> Told = new List<string>();
        public readonly List<string> Wrong = new List<string>();
        public ScareRules Rules;
    }

    static int Main(string[] args)
    {
        int seed = args.Length > 0 ? int.Parse(args[0]) : 1;
        bool isFewer = args.Contains("fewer");
        Round one = Play(seed, isFewer);
        Console.WriteLine($"An hour, seed {seed}{(isFewer ? ", fewer" : "")}:");
        foreach (string line in one.Told) Console.WriteLine(line);
        int wrong = 0;
        foreach (bool few in new[] { false, true })
        {
            Round[] many = Enumerable.Range(0, 500).Select(s => Play(s, few)).ToArray();
            foreach (string line in many.SelectMany(r => r.Wrong).Take(5)) Console.WriteLine("WRONG " + line);
            wrong += many.Sum(r => r.Wrong.Count);
            double Mean(Func<Round, double> of) => many.Average(of);
            Console.WriteLine($"500 hours{(few ? ", fewer" : "")}: {Mean(r => r.Rules.BuildUps):0.0} build-ups, {Mean(r => r.Rules.Nothings / (double)r.Rules.BuildUps):P0} end in nothing, {Mean(r => r.Given.Count(g => ScareRules.IsBig(g.order.What))):0.0} big of which {Mean(r => r.Given.Count(g => ScareRules.IsJump(g.order.What))):0.0} jump, {Mean(r => r.Given.Count(g => !ScareRules.IsBig(g.order.What))):0.0} small; shortest between two big {many.Min(Shortest):0} s; {many.Sum(r => r.Wrong.Count)} rules broken");
        }
        return wrong == 0 ? 0 : 1;
    }

    static float Shortest(Round round)
    {
        float[] big = round.Given.Where(g => ScareRules.IsBig(g.order.What)).Select(g => g.at).ToArray();
        return big.Zip(big.Skip(1), (a, b) => b - a).DefaultIfEmpty(Hour).Min();
    }

    static Round Play(int seed, bool isFewer)
    {
        var chance = new Random(seed * 7919 + 3);
        var round = new Round();
        // What fits changes every few seconds, as people walk around.
        var possible = new Dictionary<(Scare, int), bool>();
        bool Fits(Scare what, int victim)
        {
            if (!possible.TryGetValue((what, victim), out bool can)) possible[(what, victim)] = can = chance.NextDouble() < (ScareRules.IsBig(what) ? 0.35 : 0.25);
            return can;
        }
        var rules = round.Rules = new ScareRules(seed, Fits);
        float untilMoved = 0f, speaking = 0f, untilSpeak = 20f, untilAsked = 40f;
        var running = new float[2];
        var phase = rules.Now;
        var moment = new ScareRules.Moment();
        void Tell(string words) => round.Told.Add($"{(int)rules.Clock / 60,3}:{(int)rules.Clock % 60:00}  {words}");

        void Take(ScareRules.Order? given)
        {
            if (!(given is ScareRules.Order order)) return;
            Scare what = order.What;
            bool isBig = ScareRules.IsBig(what);
            void Check(bool isRight, string rule) { if (!isRight) round.Wrong.Add($"seed {seed} at {rules.Clock:0}: {what}, {rule}"); }
            float before = round.Given.Where(g => ScareRules.IsBig(g.order.What)).Select(g => g.at).DefaultIfEmpty(-1000f).Last();
            Check(!isBig || rules.Clock - before >= ScareRules.LeastRest - 0.01f, "too soon after the last big one");
            Check(round.Given.Count == 0 || round.Given.Last().order.What != what, "the same twice in a row");
            Check(!isBig || round.Given.Where(g => ScareRules.IsBig(g.order.What)).Select(g => (Scare?)g.order.What).LastOrDefault() != what, "the same big one twice in a row");
            Check(!moment.IsBusy, "while the story speaks or holds them");
            Check(!isBig || moment.IsFirstCalm && moment.IsSecondCalm, "big while somebody is not calm");
            Check(isBig == (order.Victim == ScareRules.Both), "wrong victim");
            Check(!isFewer || !ScareRules.IsJump(what), "a jump although they asked for fewer");
            round.Given.Add((rules.Clock, order));
            Tell(isBig ? $"    {(ScareRules.IsJump(what) ? "JUMP" : "BIG ")} {what}" : $"        {what} for {(order.Victim == 0 ? "the nerd" : "the big one")}");
        }

        while (rules.Clock < Hour)
        {
            untilMoved -= Delta;
            untilSpeak -= Delta;
            speaking -= Delta;
            untilAsked -= Delta;
            if (untilMoved <= 0f)
            {
                possible.Clear();
                untilMoved = 6f;
                for (int i = 0; i < 2; i++) if (chance.NextDouble() < 0.12) running[i] = 8f;
            }
            if (untilSpeak <= 0f) (speaking, untilSpeak) = (2f + 14f * (float)chance.NextDouble(), 20f + 50f * (float)chance.NextDouble());
            for (int i = 0; i < 2; i++) running[i] -= Delta;
            moment = new ScareRules.Moment { IsBusy = speaking > 0f, IsFirstCalm = running[0] <= 0f, IsSecondCalm = running[1] <= 0f, IsFewer = isFewer };
            int nothings = rules.Nothings;
            Take(rules.Step(Delta, moment));
            if (rules.Nothings > nothings) Tell("    nothing");
            if (rules.Now != phase && rules.Now == ScareRules.Phase.Build) Tell($"build-up {rules.BuildUps}, up to {rules.Top:0.00}");
            phase = rules.Now;
            if (untilAsked > 0f) continue;
            untilAsked = 60f + 120f * (float)chance.NextDouble();
            var asked = new[] { Scare.FlashFigure, Scare.HandUnderBed, Scare.WardrobeAnswers }[chance.Next(3)];
            Take(rules.Ask(asked, asked == Scare.FlashFigure ? ScareRules.Both : chance.Next(2), moment));
        }
        return round;
    }
}
