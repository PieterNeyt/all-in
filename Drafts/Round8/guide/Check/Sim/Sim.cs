using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text;
using UnityEngine;

// Everything the guide can say, in every room at every hour, and its drawings as a page to look at.
public static class Paper
{
    public static readonly Color Ink = new Color(0.165f, 0.133f, 0.149f), Red = new Color(0.5f, 0.11f, 0.15f), Edge = new Color(0.69f, 0.6f, 0.455f);
}
public class Door { public Transform[] Leaves; }

static class Sim
{
    const int Games = 1 << 2 | 1 << 3 | 1 << 4 | 1 << 5 | 1 << 6 | 1 << 7 | 1 << 8 | 1 << 9;
    static string N(float x) => x.ToString("0.##", CultureInfo.InvariantCulture);
    static string Hex(Color c, bool linear) { int B(float v) => (int)(255 * Math.Clamp(linear ? Math.Pow(v, 1 / 2.2) : v, 0, 1)); return $"#{B(c.r):x2}{B(c.g):x2}{B(c.b):x2}"; }

    static string Svg(List<Vector3> p, List<Color> c, IList<int> t, float scale, float x, float y, bool linear)
    {
        var s = new StringBuilder();
        for (int i = 0; i < t.Count; i += 3)
        {
            s.Append($"<path d='M");
            for (int k = 0; k < 3; k++) s.Append($"{N(x + p[t[i + k]].x * scale)} {N(y - p[t[i + k]].y * scale)} ");
            string color = Hex(c[t[i]], linear);
            s.Append($"Z' fill='{color}' stroke='{color}' stroke-width='.3'/>");
        }
        return s.ToString();
    }

    static string Plan(CastleState state, float x, float y)
    {
        Ink ink = GuideInk.Plan(state, Games)[0];
        var s = new StringBuilder(Svg(ink.Points, ink.Colors, ink.Triangles, 1f, x, y, false));
        for (int room = 1; room <= 12; room++)
        {
            Vector2 at = GuideInk.PlaceOf(room, state.Hour);
            s.Append($"<text x='{N(x + at.x)}' y='{N(y - at.y + (at.y > 20f ? -GuideInk.Spot - 9f : GuideInk.Spot + 17f))}' text-anchor='middle' font-size='13'>{GuideRules.OnPlan(room, GuideRules.LookOf(state, Games, room))}</text>");
        }
        return s.ToString();
    }

    static void Main(string[] args)
    {
        var said = new SortedSet<string>();
        int checks = 0;
        for (int hour = Ring.Evening; hour <= Ring.Midnight; hour++)
            for (int room = 0; room <= 12; room++)
            {
                if (room == CastleRules.Friends) continue;
                for (int solved = 0; solved < 1 << 13; solved += 4)
                {
                    if ((solved & ~Games) != 0) continue;
                    var state = new CastleState { IsBegun = true, Room = room, Hour = hour, Struck = hour, Solved = solved, Visited = solved | 1 << room | 2, Needed = 3, NooksMet = solved == 0 ? 0 : 1 };
                    for (int port = 0; port < CastleRules.Ports(room); port++)
                    {
                        string sign = GuideRules.SignOf(state, Games, room, port, false);
                        said.Add(sign);
                        // What it says has to be what the door does.
                        int behind = CastleRules.Behind(room, port, hour, out _);
                        bool saysShut = sign.Contains("opens at twelve") || sign.Contains("has the key");
                        if (behind != Ring.Stone && saysShut != CastleRules.IsLocked(state, room, port)) throw new Exception($"{sign} in {room} {port} at {hour}");
                        if (GuideRules.HasRibbon(state, room, port) != (behind > 0 && (solved >> behind & 1) == 1)) throw new Exception("ribbon");
                        checks++;
                    }
                    if (room > 0 && room < 12 && (solved >> room & 1) == 1) said.Add(GuideRules.Solved(state, room, CastleRules.Count(solved) > 3));
                    said.Add(GuideRules.Reminder(state, Games, "Z", "N"));
                    said.Add(GuideRules.Entered(Games, room));
                }
            }
        foreach (bool isFirst in new[] { true, false }) for (int h = 19; h < 25; h++) said.Add(GuideRules.Struck(h, isFirst, "N"));
        var open = new CastleState { Room = 3, Port = 1, Behind = 4, BehindPort = 0, Needed = 3 };
        foreach (bool apart in new[] { true, false }) { said.Add(GuideRules.SignOf(open, Games, 3, 1, apart)); said.Add(GuideRules.SignOf(open, Games, 3, 0, apart)); }
        Console.WriteLine($"{checks} doors agree with the rules");
        foreach (string line in said) Console.WriteLine($"{line.Length,3} {line}");
        Console.WriteLine(GuideRules.Letter(3));

        var page = new StringBuilder("<svg xmlns='http://www.w3.org/2000/svg' width='1200' height='420' style='background:#ece2cb;font-family:Georgia'>");
        page.Append(Plan(new CastleState { Room = 1, Needed = 3 }, 190f, 190f));
        page.Append(Plan(new CastleState { Room = 0, Hour = 21, Needed = 3, Visited = 0b1011_0011_1110, Solved = 1 << 3 | 1 << 5 }, 560f, 190f));
        Ink candles = GuideInk.Candles(2, 3)[0];
        page.Append(Svg(candles.Points, candles.Colors, candles.Triangles, 1.5f, 800f, 60f, false));
        var points = new List<Vector3>();
        var colors = new List<Color>();
        typeof(DoorRibbon).GetMethod("Shape", BindingFlags.NonPublic | BindingFlags.Static).Invoke(null, new object[] { points, colors });
        var order = new int[points.Count];
        for (int i = 0; i < order.Length; i++) order[i] = i;
        // The nearest last.
        var faces = new List<int>();
        for (int i = 0; i < order.Length; i += 3) faces.Add(i);
        float Deep(int i) => points[i].z + points[i + 1].z + points[i + 2].z;
        faces.Sort((a, b) => Deep(b).CompareTo(Deep(a)));
        var sorted = new List<int>();
        foreach (int f in faces) sorted.AddRange(new[] { f, f + 1, f + 2 });
        page.Append("<rect x='860' y='20' width='320' height='380' fill='#4a3324'/>" + Svg(points, colors, sorted, 620f, 1020f, 110f, true));
        File.WriteAllText(args[0], page + "</svg>");
        Console.WriteLine($"ribbon: {points.Count / 3} triangles");
    }
}

// Of Unity, only so that DoorRibbon fits here.
public enum RuntimeInitializeLoadType { SubsystemRegistration }
public class RuntimeInitializeOnLoadMethodAttribute : Attribute { public RuntimeInitializeOnLoadMethodAttribute(RuntimeInitializeLoadType when) { } }
