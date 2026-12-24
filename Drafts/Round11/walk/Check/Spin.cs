// The standing foot while he turns on the spot. spin
using System;
using System.Reflection;
using UnityEngine;

static partial class Look
{
    static void Spin()
    {
        var f = new Friend(3); Course way = Turns(); var feet = (Array)typeof(Gait).GetField("feet", Hidden).GetValue(f.Gait); Type kind = feet.GetValue(0).GetType();
        float Of(int k, string n) => (float)kind.GetField(n).GetValue(feet.GetValue(k)); float Get(string n) => (float)typeof(Gait).GetField(n, Hidden).GetValue(f.Gait);
        for (int i = 0; i < 420; i++)
        {
            f.Step(Sent(way, i * Tick));
            if (i < 285 || i > 345 || i % 2 != 0) continue;
            string s = $"{i} turn {f.Gait.transform.eulerAngles.y:0} speed {Get("turning"):0} gives {Get("gives"):0.00} missing {Get("missing"):0.000} hips {f.Walker.Body.position.y:0.00}";
            for (int k = 0; k < 2; k++) { var spot = (Vector3)kind.GetField("Spot").GetValue(feet.GetValue(k)); Transform shoe = f.Walker.Legs[k].End; Vector3 toe = shoe.position + shoe.rotation * V(0f, -0.085f, 0.1f); Vector3 off = toe - spot; float high = off.y; off.y = 0f; s += $" | {k} {Of(k, "Through"):0.00} turn {Of(k, "Turn"):0} roll {Of(k, "Roll"):0} spot {spot.x:0.00} {spot.z:0.00} toe off {off.magnitude * 100f:0.0} up {high * 100f:0.0}"; }
            Console.WriteLine(s);
        }
    }
}
