// Where the hips lose their height, in % of the leg, and the knee in the middle of a stance. low <what ...>
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;

static partial class Look
{
    static void Low(string[] only)
    {
        foreach (string name in only) for (int body = 0; body < 4; body++)
        {
            var test = Tests.First(t => t.name == name.Replace('-', ' ')); var f = new Friend(body); f.Take(test.held);
            float Get(string n) => (float)typeof(Gait).GetField(n, Hidden).GetValue(f.Gait);
            var feet = (Array)typeof(Gait).GetField("feet", Hidden).GetValue(f.Gait); FieldInfo through = feet.GetValue(0).GetType().GetField("Through");
            var sums = new float[4]; var mid = new List<float>();
            for (int i = 0; i < 700; i++)
            {
                f.Step(Sent(test.way, i * Tick));
                if (i < 200) continue;
                float leg = Get("leg"); int n = 0;
                foreach (string s in new[] { "sag", "bob", "stretch" }) sums[n++] += Get(s) / leg / 5f;
                sums[3] += (f.Walker.Body.position.y - 0.095f) / leg / 5f;
                for (int k = 0; k < 2; k++) { float t = (float)through.GetValue(feet.GetValue(1 - k)); if (t > 0.35f && t < 0.65f && (float)through.GetValue(feet.GetValue(k)) >= 1f) { var l = f.Walker.Legs[k]; mid.Add(Vector3.Angle(l.Lower.position - l.Upper.position, l.End.position - l.Lower.position)); } }
            }
            Console.WriteLine($"{name,-9} {body} sag {sums[0]:0.0} bob {sums[1]:0.0} stretch {sums[2]:0.0} hips at {sums[3]:0.0} knee in the middle {mid.DefaultIfEmpty().Average():0} leg {Get("leg"):0.00}");
        }
    }
}
