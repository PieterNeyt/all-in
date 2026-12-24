// The angles of a walk, against those of people. joints <what ...>
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;

static partial class Look
{
    static float Range(List<float> all) => all.Max() - all.Min();

    static void Joints(string[] only)
    {
        Console.WriteLine($"{"",-10}{"",-5} step m, per min | hips aside cm, over the foot %, up cm | drops, yaw, bend, bend range deg | knee: least, carrying most, swing most | foot: strike, toe-off deg, toe high cm | head: aside cm, up cm, turns deg | hand off loot cm | loot in belly cm");
        foreach (string name in only)
            for (int body = 0; body < 4; body++)
            {
                var test = Tests.First(t => t.name == name.Replace('-', ' '));
                var f = new Friend(body);
                f.Take(test.held);
                Floor(test.slope);
                var feet = (Array)typeof(Gait).GetField("feet", Hidden).GetValue(f.Gait);
                FieldInfo through = feet.GetValue(0).GetType().GetField("Through"), roll = feet.GetValue(0).GetType().GetField("Roll");
                List<float> aside = new(), up = new(), rolls = new(), yaws = new(), bends = new(), stand = new(), swing = new(), strike = new(), off = new(), high = new(), headAside = new(), headUp = new(), headTurn = new(), apart = new(), over = new(), hands = new(), deep = new();
                bool[] was = { false, false };
                int steps = 0;
                for (int i = 0; i < 1080; i++)
                {
                    BodyState now = Sent(test.way, i * Tick);
                    Fear(f, test.fear);
                    f.Step(now);
                    if (i < 240) { for (int k = 0; k < 2; k++) was[k] = (float)through.GetValue(feet.GetValue(k)) < 1f; continue; }
                    Transform b = f.Walker.Body, h = f.Walker.Head;
                    Quaternion back = Quaternion.Inverse(f.Gait.transform.rotation);
                    Vector3 at = back * (b.position - f.Gait.transform.position), head = back * (h.position - f.Gait.transform.position);
                    aside.Add(at.x * 100f); up.Add(at.y * 100f); headAside.Add(head.x * 100f); headUp.Add(head.y * 100f);
                    Vector3 ahead = back * b.rotation * Vector3.forward, side = back * b.rotation * Vector3.right; Vector3 e = V(MathF.Asin(-ahead.y), MathF.Atan2(ahead.x, ahead.z), MathF.Asin(side.y)) * Mathf.Rad2Deg;
                    float Small(float a) => Mathf.DeltaAngle(0f, a);
                    bends.Add(Small(e.x)); yaws.Add(Small(e.y)); rolls.Add(Small(e.z));
                    headTurn.Add(Quaternion.Angle(back * h.rotation, Quaternion.identity));
                    for (int k = 0; k < 2; k++)
                    {
                        var leg = f.Walker.Legs[k];
                        float knee = Vector3.Angle(leg.Lower.position - leg.Upper.position, leg.End.position - leg.Lower.position);
                        bool isUp = (float)through.GetValue(feet.GetValue(k)) < 1f;
                        (isUp ? swing : stand).Add(knee);
                        float r = (float)roll.GetValue(feet.GetValue(k));
                        if (isUp && !was[k]) { off.Add(r); steps++; }
                        if (!isUp && was[k]) strike.Add(-r);
                        if (isUp) high.Add((leg.End.position + leg.End.rotation * V(0f, -0.085f, 0.1f)).y * 100f);
                        was[k] = isUp;
                        Vector3 foot = back * (leg.End.position - f.Gait.transform.position);
                        if (!isUp && (float)through.GetValue(feet.GetValue(1 - k)) < 1f) over.Add(at.x / foot.x * 100f);
                    }
                    if (f.IsLarge)
                    {
                        if (i % 24 == 0) for (int k = 0; k < 2; k++) hands.Add(HandOff(f, k) * 100f);
                        if (i % 48 == 0) deep.Add(Depth(SolidOf(f.Thing.GetComponentsInChildren<Transform>(), 0.04f), SolidOf(new[] { b }, 0.04f)) * 100f);
                    }
                }
                float seconds = 840f * Tick, pace = (test.way(1f).Place - test.way(0f).Place).magnitude;
                Console.WriteLine($"{name,-10}{new[] { "Big", "Nerd", "Tiny", "Bro" }[body],-5} {pace * seconds / Math.Max(1, steps):0.00} {steps / seconds * 60f,4:0} | {Range(aside),4:0.0} {over.DefaultIfEmpty().Average(),4:0} {Range(up),4:0.0} | {Range(rolls),4:0.0} {Range(yaws),4:0.0} {bends.Average(),5:0.0} {Range(bends),4:0.0} | {stand.Concat(swing).Min(),3:0} {stand.OrderBy(x => x).ElementAt(stand.Count * 95 / 100),3:0} {swing.DefaultIfEmpty().Max(),3:0} | {strike.DefaultIfEmpty().Average(),3:0} {off.DefaultIfEmpty().Average(),3:0} {high.DefaultIfEmpty().Max(),4:0.0} | {Range(headAside),4:0.0} {Range(headUp),4:0.0} {Range(headTurn),4:0.0} | {(hands.Count > 0 ? $"{hands.Average():0.0} {hands.Max():0.0} | {deep.Average():0.0} {deep.Max():0.0}" : "")}");
            }
        Floor(0f);
    }

    // How far the palm is from the nearest point of the loot.
    static float HandOff(Friend f, int i)
    {
        Vector3 palm = f.Walker.Arms[i].End.TransformPoint(V(0f, -0.07f, 0f));
        float best = 9f;
        foreach (MeshFilter part in f.Thing.GetComponentsInChildren<MeshFilter>())
            foreach (Vector3 p in part.sharedMesh.points.Where((_, n) => n % 3 == 0)) best = MathF.Min(best, (part.transform.TransformPoint(p) - palm).magnitude);
        return best;
    }
}
