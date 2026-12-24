using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEngine;

// The plan and the things in the slots as the real scripts draw them, the names of the keys, and the places of HudRules, as data for screens.html.
static class Draw
{
    static string N(float f) => f.ToString("0.##", CultureInfo.InvariantCulture);
    static string Hex(Color c) => $"#{(int)(c.r * 255):x2}{(int)(c.g * 255):x2}{(int)(c.b * 255):x2}";

    static string Svg(Ink ink)
    {
        var by = new Dictionary<string, List<string>>();
        for (int i = 0; i < ink.Triangles.Count; i += 3)
        {
            string hex = Hex(ink.Colors[ink.Triangles[i]]);
            if (!by.ContainsKey(hex)) by[hex] = new List<string>();
            by[hex].Add("M" + string.Join("L", Enumerable.Range(i, 3).Select(k => ink.Points[ink.Triangles[k]]).Select(p => $"{N(p.x)} {N(-p.y)}")) + "Z");
        }
        return string.Concat(by.Select(b => $"<path fill='{b.Key}' stroke='{b.Key}' stroke-width='.3' d='{string.Concat(b.Value)}'/>"));
    }

    static void Main(string[] to)
    {
        int all = Ring.Order.Aggregate(0, (sum, room) => sum | 1 << room);
        var states = new (string, CastleState)[]
        {
            ("start", new CastleState { Room = 1, Hour = 18, Visited = 1 << 1 }),
            ("nine", new CastleState { Room = 0, Hour = 21, Visited = 1 << 1 | 1 << 2 | 1 << 3 | 1 << 8 }),
            ("all", new CastleState { Room = 4, Hour = 22, Visited = all }),
            ("midnight", new CastleState { Room = 9, Hour = 24, Struck = 24, Visited = all }),
        };
        var lines = new List<string>();
        foreach (var (name, state) in states) lines.Add($"\"plan_{name}\":\"{Svg(GuideInk.Plan(state)[0])}\"");
        foreach (string name in to[1].Split(',')) lines.Add($"\"thing_{name}\":\"{Svg(HudThings.Draw(name)[0])}\"");
        foreach (var (screen, aspect) in new[] { ("wide", 1920f / 1080f), ("tall", 2560f / 1600f) })
            foreach (int font in new[] { 21, 27, 36 })
            {
                float lift = HudRules.Lift(aspect, font);
                Vector2 low = HudRules.PromptAt(new Vector2(0f, -400f), 260f, 35f, aspect, font), side = HudRules.PromptAt(new Vector2(900f, 100f), 260f, 35f, aspect, font);
                lines.Add($"\"hud_{screen}_{font}\":{{\"lift\":{N(lift)},\"rows\":{N(HudRules.RowsFrom(lift, font))},\"low\":[{N(low.x)},{N(low.y)}],\"side\":[{N(side.x)},{N(side.y)}]}}");
            }
        lines.Add($"\"card\":[{N(GuideRules.Card.x)},{N(GuideRules.Card.y)},{N(GuideRules.PlanAt.y)},{N(GuideRules.PlanSize)},{N(GuideRules.WordsAt)},{GuideRules.Letters},{N(GuideRules.KeyAt.x)},{N(GuideRules.KeyAt.y)}]");
        lines.Add($"\"letter\":\"{GuideRules.Letter.Replace("\n", "\\n")}\",\"served\":\"{GuideRules.Served}\"");
        lines.Add("\"keys\":{" + string.Join(",", new[] { "leftShift", "rightShift", "space", "leftCtrl", "leftArrow", "upArrow", "pageDown", "tab", "enter", "f1", "capsLock", "numpad1", "backspace", "leftAlt" }.Select(k => $"\"{k}\":\"{KeyNames.Of(k)}\"")) + "}");
        File.WriteAllText(to[0], "var data={" + string.Join(",\n", lines) + "}");
    }
}
