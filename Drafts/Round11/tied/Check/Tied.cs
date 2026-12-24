using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

static class Tied
{
    static void Main(string[] args)
    {
        Knots();
        string[] lines = File.ReadAllLines(args[0]).Where(l => l != "").ToArray();
        foreach (int players in new[] { 1, 2, 4 }) foreach (bool shows in new[] { false, true }) Nights(lines, int.Parse(args[1]), players, shows);
    }

    // Somebody who lets go this long after the creak, with some spread, and now and then lies still because he is near.
    static void Knots()
    {
        foreach ((string who, float reacts, float spread, float near) in new[] { ("perfect", 0.05f, 0f, 0f), ("good", 0.3f, 0.12f, 0f), ("tired", 0.42f, 0.18f, 0f), ("clumsy", 0.5f, 0.25f, 0f), ("good, he comes by 1 s in 5", 0.3f, 0.12f, 0.2f), ("always holds too long", 9f, 0f, 0f), ("only taps", -9f, 0f, 0f) })
        {
            var times = new List<float>();
            float slips = 0;
            for (int night = 0; night < 2000; night++)
            {
                var chance = new System.Random(night);
                var state = new KnotState();
                var rules = new KnotRules(state);
                var pull = new KnotPull();
                float after = 0f, letGo = 0f, t = 10f;
                bool isFree = false;
                for (; t < 310f && !isFree; t += 0.02f)
                {
                    bool isNear = chance.NextDouble() < 1 && (int)(t / 6f) * 7919 % 100 < near * 100f;
                    if (!pull.IsPulling && !pull.IsResting && !isNear)
                    {
                        pull.Begin((float)chance.NextDouble());
                        (after, letGo) = (0f, reacts + spread * (float)(chance.NextDouble() * 2 - 1));
                    }
                    if (pull.IsNow) after += 0.02f;
                    KnotWhat what = pull.Step(0.02f, reacts > 0f && after < letGo + 0.001f);
                    if (what == KnotWhat.Pulled) isFree = rules.Loosen(0, t);
                    if (what == KnotWhat.Slipped) { rules.Tighten(0, isNear); slips++; }
                }
                times.Add(isFree ? t - 10f : 999f);
            }
            times.Sort();
            Console.WriteLine($"{who,-28} free after {times[200]:0} / {times[1000]:0} / {times[1800]:0} s, within 300 s {times.Count(x => x < 999f) / 20f:0}%, slips {slips / 2000f:0.0}");
        }
    }

    static void Nights(string[] lines, int count, int players, bool shows)
    {
        Night.Shows = shows;
        int shown = 0, caught = 0, met = 0, closer = 0, blind = 0, soon = 0;
        float nearest = 1e9f, stuck = 0f;
        var when = new List<float>();
        var lasts = new List<float>(); var first = new List<float>();
        for (int i = 0; i < count; i++)
        {
            var night = new Night(new World(lines), players, 0, i + 1);
            bool may = night.Hunter.MayShow, isShown = false;
            float since = -1f, stays = 0f;
            int huntsBefore = 0;
            night.Watched = () =>
            {
                HunterState him = night.Hunter.State;
                if (may && !night.Hunter.MayShow && !isShown && since < 0f && !(him.Mood == HunterMood.Hunts) && him.At.Room != World.Hall && night.People.Exists(p => p.At.Room == World.Hall && !p.IsTied) && night.Hunter.ShownTo >= 0)
                { (isShown, since, huntsBefore) = (true, 0f, night.HuntsAt.Sum()); when.Add(Night.Length - night.Left); }
                if (since < 0f || since > 14f) return;
                since += Night.Delta;
                if (since < 14f && night.HuntsAt.Sum() > huntsBefore) { soon++; since = 99f; return; }
                if (him.At.Room != World.Hall) return;
                stays += Night.Delta;
                foreach (Person p in night.People) if (p.At.Room == World.Hall && !p.IsTied) nearest = Math.Min(nearest, (p.At.At - him.At.At).magnitude);
            };
            night.Play();
            if (isShown) { shown++; lasts.Add(stays); }
            if (night.FirstMeeting >= 0f) { met++; first.Add(night.FirstMeeting); }
            if (night.CaughtAt.Sum() > 0) caught++;
            stuck += night.Hunter.Stuck;
        }
        when.Sort(); lasts.Sort(); first.Sort();
        string Mid(List<float> all) => all.Count == 0 ? "-" : $"{all[all.Count / 10]:0} / {all[all.Count / 2]:0} / {all[all.Count * 9 / 10]:0}";
        Console.WriteLine($"{players} players, {(shows ? "with   " : "without")}: somebody could see him in {100f * met / count:0.0}% of nights, first at {Mid(first)} s; stepped out in {100f * shown / count:0}%, at {Mid(when)} s, in the hall for {Mid(lasts)} s, nearest {nearest:0.0} m, hunts within 14 s {soon}; nights with a catch {100f * caught / count:0}%, stuck {stuck / count:0.00}");
    }
}
