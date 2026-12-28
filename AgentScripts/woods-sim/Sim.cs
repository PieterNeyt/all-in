using System;
using UnityEngine;

// A few ways through the woods with the real rules, without Unity. See ../woods-sim.sh.
class Sim
{
    const float Delta = 0.05f;
    static int wrong;

    static void Must(bool isRight, string what)
    {
        if (!isRight) wrong++;
        Console.WriteLine((isRight ? "OK    " : "WRONG ") + what);
    }

    static void Main()
    {
        foreach (int players in new[] { 1, 2, 4 }) Walk($"{players} players", players);
        Walk("one lets go", 4, letsGo: true);
        Walk("one drops out at the roots", 4, dropsOut: true);
        Walk("one is too late", 2, late: 0b10);
        Walk("everybody is too late", 4, late: 0b1111);
        Walk("nobody moves", 2, still: true);
        Walk("nobody takes the heart", 2, takes: false);
        Walk("one lets go again and again", 4, letsGo: true, isForever: true);
        float before = float.NegativeInfinity;
        bool isBack = false;
        for (float t = 0f; t <= WoodsTimes.Throat; t += 0.01f) (isBack, before) = (isBack | WoodsRules.SwallowedTo(t) < before, WoodsRules.SwallowedTo(t));
        Must(!isBack && Math.Abs(WoodsRules.SwallowedTo(0f) + WoodsMap.ThroatLong) < 0.01f && Math.Abs(WoodsRules.SwallowedTo(WoodsTimes.Throat)) < 0.01f, "the throat never goes back and ends in time");
        TheWay();
        foreach (int players in new[] { 1, 2, 4 }) Flee(players);
        Environment.Exit(wrong == 0 ? 0 : 1);
    }

    static void Walk(string name, int players, bool letsGo = false, bool dropsOut = false, int late = 0, bool still = false, bool takes = true, bool isForever = false)
    {
        var state = new WoodsState();
        var rules = new WoodsRules(state);
        int living = (1 << players) - 1;
        rules.Enter(living);
        var at = new Vector3[4];
        float all = 0f;
        bool isLetting = false, hasLetGo = false, isAlone = true;
        string way = "";
        WoodsStage shown = WoodsStage.Over;
        while (state.IsOn && all < 1200f)
        {
            if (state.Stage != shown) way += $" {shown = state.Stage}@{all:0}";
            for (int i = 0; i < 4 && !still; i++)
            {
                float pace = 2.4f + 0.2f * i;
                if (state.Stage == WoodsStage.Chase) at[i] = (late >> i & 1) != 0 ? at[i] : WoodsMap.WayOut;
                else if (state.Stage is > WoodsStage.Silence and < WoodsStage.Tree) at[i].z = Mathf.Min(at[i].z + pace * Delta, state.Stage == WoodsStage.Rings ? WoodsMap.HolesFrom - 1f : WoodsMap.Trunk.z - 8f);
            }
            if (state.Stage == WoodsStage.Tree && !still)
            {
                if (letsGo && !hasLetGo && state.Pulled > 0.5f) isLetting = rules.LetGo(2) || isLetting;
                if (isLetting && state.Pulled < 0.1f) (isLetting, hasLetGo) = (false, !isForever);
                for (int i = 0; i < players; i++) if ((living >> i & 1) != 0 && !(isLetting && i == 2)) rules.Pull(i, WoodsRules.PlaceOf(state.In, i));
                if (dropsOut && state.Pulled > 0.5f) living &= ~0b10;
                isAlone &= !rules.Pull(0, 1) || players == 1;
                if (takes && rules.IsHeartBare) rules.TakeHeart(0);
            }
            rules.Step(Delta, living, i => at[i]);
            all += Delta;
        }
        Must(!state.IsOn, $"{name}: {all:0} s,{way}");
        Must((state.Caught & state.Safe) == 0 && (state.Caught & ~state.Lost) == 0, $"{name}: whoever he caught is lost");
        Must(state.Lost == (still ? 0b11 : late), $"{name}: too late are {Convert.ToString(state.Lost, 2)}");
        if (!still) Must(state.Heart == (takes && !isForever ? 0 : -1) && isAlone, $"{name}: the heart is where it should be, one hand to a root");
        if (letsGo && !isForever) Must(hasLetGo, $"{name}: all of it crept back");
        if (dropsOut) Must(WoodsRules.Count(state.In) == players - 1, $"{name}: one root less");
    }

    // Every gap can be jumped by who runs, and none by accident; one jump carries 0.6 s.
    static void TheWay()
    {
        const float Carries = 4.7f * 0.6f;
        Vector3 from = WoodsChase.TongueEnd;
        float wide = 0f, most = 0f, least = 9f;
        for (int i = 0; i < WoodsChase.Slabs.Length; i++)
        {
            WoodsChase.Slab to = WoodsChase.Slabs[i];
            float gap = new Vector2(to.At.x - from.x, to.At.z - from.z).magnitude - wide - to.Wide;
            (most, least, from, wide) = (Mathf.Max(most, gap), Mathf.Min(least, gap), to.At, to.Wide);
            if (gap is < 0.9f or > 1.9f) Console.WriteLine($"      gap {i}: {gap:0.00}");
        }
        Must(least > 0.9f && most < Carries * 0.7f, $"gaps from {least:0.0} to {most:0.0} m, a jump carries {Carries:0.0}");
        Must((WoodsMap.WayOut - from).magnitude < wide, "the mouth stands on the last one");
        float arrives = 0f;
        while (WoodsChase.ManAt(arrives) < WoodsChase.Long) arrives += 0.05f;
        Must(arrives < WoodsTimes.Chase + 2f, $"the way is {WoodsChase.Long:0} m, he is through it after {arrives:0.0} s of {WoodsTimes.Chase:0}");
    }

    // Players as people are, by guess: seconds before they go, how much of their speed they keep, how often they miss a jump, and whether they see the glow. The rest is the real rules.
    static void Flee(int players)
    {
        const int Runs = 4000;
        var random = new System.Random(5);
        float R(float a, float b) => a + (b - a) * (float)random.NextDouble();
        int dead = 0, runs = 0, all = 0;
        float left = 0f;
        for (int run = 0; run < Runs; run++)
        {
            var state = new WoodsState();
            var rules = new WoodsRules(state);
            rules.Enter((1 << players) - 1);
            (state.Stage, state.Since, state.Idle) = (WoodsStage.Chase, 0f, 0f);
            float[] along = new float[4], waits = new float[4], pace = new float[4], misses = new float[4], sees = new float[4];
            var jumped = new int[4];
            for (int i = 0; i < players; i++) (along[i], waits[i], pace[i], misses[i], sees[i], jumped[i]) = (R(0f, 2f), R(1f, 6f), 4.7f * R(0.82f, 0.96f), R(0.03f, 0.16f), R(0.5f, 0.95f), -1);
            float before = 0f;
            while (state.IsOn && state.Stage == WoodsStage.Chase)
            {
                for (int i = 0; i < players; i++)
                {
                    if ((rules.Out >> i & 1) == 0 || (waits[i] -= Delta) > 0f) continue;
                    Vector3 at = WoodsChase.At(along[i], out _), next = WoodsChase.At(along[i] + 2.4f, out _);
                    for (int k = 0; k < WoodsChase.Strikes.Length; k++)
                    {
                        if (WoodsChase.Hits(k, before, state.Since, at)) waits[i] = WoodsChase.Down;
                        float far = (next - WoodsChase.Strikes[k].at).magnitude, glow = WoodsChase.Glow(k, state.Since);
                        // Whoever sees it stops at its edge, unless he is through before it lands.
                        if (glow > 0.35f && far < WoodsChase.HitWide && (at - WoodsChase.Strikes[k].at).magnitude > WoodsChase.HitWide && random.NextDouble() < sees[i] * 0.3f) waits[i] = (1f - glow) * WoodsChase.Glows + 0.3f;
                    }
                    if (waits[i] > 0f) continue;
                    along[i] += pace[i] * Delta;
                    int slab = jumped[i] + 1;
                    if (slab < WoodsChase.Slabs.Length && along[i] > WoodsChase.AlongSlab(slab) - WoodsChase.Slabs[slab].Wide)
                    {
                        // Back on the one before, and a moment to stand up and take a run.
                        if (random.NextDouble() < misses[i]) (along[i], waits[i]) = (WoodsChase.AlongSlab(slab) - WoodsChase.Slabs[slab].Wide - 3f, 0.6f + WoodsChase.Dark + WoodsChase.Lies + R(0.1f, 0.6f));
                        else jumped[i] = slab;
                    }
                }
                before = state.Since;
                rules.Step(Delta, (1 << players) - 1, i => WoodsChase.At(along[i], out _));
                if (rules.Out == 0 && state.Caught == 0) left += WoodsTimes.Chase - state.Since;
            }
            int lost = WoodsRules.Count(state.Lost);
            (dead, runs, all) = (dead + lost, runs + (lost > 0 ? 1 : 0), all + players);
        }
        float each = 100f * dead / all;
        Must(each is > 8f and < 16f, $"{players} players: {each:0.0}% of them do not make it, somebody stays behind in {100f * runs / Runs:0.0}% of the runs");
    }
}
