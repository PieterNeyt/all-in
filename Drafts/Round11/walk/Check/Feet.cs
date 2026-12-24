// Whether the steps are logical. feet <what ...>
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;

static partial class Look
{
    // Starts and stops at a walk, and the walk of the trailer with what was held there.
    static void Feet(string[] only)
    {
        Console.WriteLine($"{"",-14}{"",-5} both up %  same foot twice  of steps  apart in cycle: avg, least, most  arm against leg");
        foreach (var held in new[] { Good.None, Good.Bust })
            foreach (var test in Tests.Where(t => t.held == Good.None && t.name != "stands" && t.name != "waits afraid" && (only.Length == 0 || only.Contains(t.name))))
                for (int body = 0; body < 4; body++)
                {
                    var f = new Friend(body);
                    f.Take(held);
                    Floor(test.slope);
                    var feet = (Array)typeof(Gait).GetField("feet", Hidden).GetValue(f.Gait);
                    FieldInfo through = feet.GetValue(0).GetType().GetField("Through");
                    var was = new bool[2]; var lifts = new List<(int foot, int at)>(); int both = 0; double dot = 0, a2 = 0, l2 = 0;
                    for (int i = 0; i < 900; i++)
                    {
                        Fear(f, test.fear);
                        f.Step(Sent(test.way, i * Tick));
                        bool[] up = { (float)through.GetValue(feet.GetValue(0)) < 1f, (float)through.GetValue(feet.GetValue(1)) < 1f };
                        if (i >= 60)
                        {
                            if (up[0] && up[1]) both++;
                            for (int k = 0; k < 2; k++) if (up[k] && !was[k]) lifts.Add((k, i));
                            Vector3 z = f.Gait.transform.forward;
                            double arm = Vector3.Dot(f.Walker.Arms[1].End.position - f.Walker.Arms[0].End.position, z), leg = Vector3.Dot(f.Walker.Legs[0].End.position - f.Walker.Legs[1].End.position, z);
                            (dot, a2, l2) = (dot + arm * leg, a2 + arm * arm, l2 + leg * leg);
                        }
                        was = up;
                    }
                    int twice = 0; var apart = new List<float>();
                    for (int n = 1; n < lifts.Count; n++)
                    {
                        if (lifts[n].foot == lifts[n - 1].foot) { if (lifts[n].at - lifts[n - 1].at < 36) twice++; }
                        else if (n + 1 < lifts.Count && lifts[n + 1].foot == lifts[n - 1].foot) apart.Add((lifts[n].at - lifts[n - 1].at) / (float)(lifts[n + 1].at - lifts[n - 1].at));
                    }
                    Console.WriteLine($"{test.name + (held == Good.None ? "" : " +"),-14}{new[] { "Big", "Nerd", "Tiny", "Bro" }[body],-5} {both / 8.4f,8:0.0}  {twice,10} {lifts.Count,10}      {apart.DefaultIfEmpty().Average():0.00} {apart.DefaultIfEmpty().Min():0.00} {apart.DefaultIfEmpty().Max():0.00}   {dot / Math.Sqrt(a2 * l2 + 1e-9):0.00}");
                }
        Floor(0f);
    }
}
