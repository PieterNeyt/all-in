using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;

// Only the colours, the real one makes canvases.
public static class Paper { public static readonly Color Ink = new Color(0.165f, 0.133f, 0.149f), Edge = new Color(0.69f, 0.604f, 0.455f), Red = new Color(0.502f, 0.11f, 0.149f); }

static class HandsSim
{
    static int bad;
    static void Is(string what, bool isRight) { if (!isRight) { bad++; Console.WriteLine("WRONG " + what); } }

    static CarryRules Fresh(int things)
    {
        var state = new CarryState();
        for (int i = 0; i < things; i++) state.Things.Add(new CarryThing());
        return new CarryRules(state);
    }

    static bool Whole(CarryState s)
    {
        for (int body = 0; body < 2; body++)
        {
            var own = s.Things.Where(t => t.Body == body).ToArray();
            var slotted = own.Where(t => t.Where == CarryWhere.Hand || t.Where == CarryWhere.Pocket).ToArray();
            if (slotted.Select(t => t.Slot).Distinct().Count() != slotted.Length || slotted.Any(t => t.Slot < 0 || t.Slot > 2)) return false;
            if (slotted.Any(t => (t.Where == CarryWhere.Hand) != (t.Slot == s.Held[body]))) return false;
            if (own.Count(t => t.Where == CarryWhere.Case) > (body == CarryRules.CaseBody ? 1 : 0)) return false;
        }
        return true;
    }

    static void Main(string[] args)
    {
        var r = Fresh(9);
        for (int i = 0; i < 3; i++) Is("take " + i, r.Take(0, i));
        Is("fourth is too much", !r.Take(0, 3));
        for (int i = 3; i < 7; i++) Is("nerd takes " + i, r.Take(1, i));
        Is("fifth is too much for the nerd", !r.Take(1, 7));
        Is("last one in the case", r.Now.Things[6].Where == CarryWhere.Case);
        Is("swap", r.Swap(1) && r.Now.Things[6].Where == CarryWhere.Hand && r.Now.Things[3].Where == CarryWhere.Case);
        Is("choose", r.Hold(0, 2) && r.Now.Things[2].Where == CarryWhere.Hand && r.Now.Things[0].Where == CarryWhere.Pocket);
        Is("same slot again is empty hands", r.Hold(0, 2) && r.In(0, CarryWhere.Hand) < 0);
        Is("cannot throw with empty hands", !r.Throw(0, null));
        Is("not into full pockets", !r.Give(1));
        Is("asking is not enough", !r.Agree(1) && !r.Agree(1));
        Is("the answer is", r.Agree(0) && r.Now.Asker == 0);

        var chance = new System.Random(3);
        for (int round = 0; round < 300; round++)
        {
            r = Fresh(9);
            for (int i = 0; i < 400; i++)
            {
                int body = chance.Next(2), thing = chance.Next(9), what = chance.Next(8);
                if (what < 3) r.Take(body, thing);
                else if (what == 3) r.Give(body);
                else if (what == 4) r.Swap(body);
                else if (what == 5) r.Hold(body, chance.Next(-2, 5));
                else if (what == 6) r.PutDown(body, 0, Vector3.zero, 0f);
                else if (r.Throw(body, null)) { int flying = r.Now.Things.FindIndex(t => t.Where == CarryWhere.Flies); if (!r.Catch(flying, 1 - body)) r.Lay(flying, 0, Vector3.zero, 0f); }
                if (Whole(r.Now)) continue;
                Is($"whole after {what} in round {round}", false);
                return;
            }
        }

        // Everything that can be on the screen at once, on a screen that is 720 high.
        foreach (float aspect in new[] { 4f / 3f, 16f / 10f, 16f / 9f, 21f / 9f, 32f / 9f })
            foreach (int font in new[] { 21, 27, 36 })
            {
                float half = 360f * aspect, lift = HudRules.Lift(aspect, font);
                var all = new (string, Rect)[]
                {
                    ("slots", Rect.MinMaxRect(half - HudRules.Margin - HudRules.Wide, -360f + lift, half - HudRules.Margin, -360f + lift + HudRules.Tall + 5f)),
                    ("subtitles", Rect.MinMaxRect(-454f, -346f, 454f, -346f + 3f * font * 1.2f + 18f * 1.2f + 12f)),
                    ("frames", Rect.MinMaxRect(half - 66f, 340f, half - 6f, 356f)),
                    ("hint", Rect.MinMaxRect(-300f, -90f, 300f, -50f)),
                    ("note", Rect.MinMaxRect(-260f, -45f, 260f, 235f)),
                    ("together", Rect.MinMaxRect(-380f, 253f, 380f, 287f)),
                    ("keys", Rect.MinMaxRect(-450f, 298f, 450f, 338f)),
                };
                for (int a = 0; a < all.Length; a++)
                    for (int b = 0; b < a; b++) Is($"{all[a].Item1} over {all[b].Item1} at {aspect:0.00}, {font}", !all[a].Item2.Overlaps(all[b].Item2));
                foreach (var one in all) Is($"{one.Item1} off the screen at {aspect:0.00}, {font}", one.Item2.xMin >= -half && one.Item2.xMax <= half && one.Item2.yMin >= -360f && one.Item2.yMax <= 360f);
            }
        Is("six", HudRules.Words(HudRules.Minutes(6f)) == "6:00");
        Is("midnight", HudRules.Words(HudRules.Minutes(12f)) == "12:00");
        Is("twenty to twelve", HudRules.Words(HudRules.Minutes(11f + 2f / 3f)) == "11:40");
        Console.WriteLine($"{bad} wrong; hall from {HudRules.Words(HudRules.Minutes(HudRules.Hour("Hall", 0f)))} to {HudRules.Words(HudRules.Minutes(HudRules.Hour("Hall", 1f)))}");
        if (args.Length > 0) Draw(args[0]);
    }

    static void Draw(string path)
    {
        var svg = new StringBuilder("<body style='margin:0;background:#33302e'><svg width='1100' height='170' viewBox='-30 -30 440 68'>");
        var all = new[] { "the library book", "the candle", "the other shoe", "a hat", "the bucket", "the last jam" }.Select(HudThings.Draw).Append(HudThings.Suitcase()).Append(HudThings.Watch(6 * 60 + 40)).ToArray();
        for (int i = 0; i < all.Length; i++)
        {
            svg.Append($"<g transform='translate({i * 54},0) scale(1,-1)'><rect x='-25' y='-25' width='50' height='50' fill='#b09a74'/><rect x='-23' y='-23' width='46' height='46' fill='#ece2cb'/>");
            Ink ink = all[i][0];
            for (int t = 0; t < ink.Triangles.Count; t += 3)
            {
                Color c = ink.Colors[ink.Triangles[t]];
                string P(int k) => FormattableString.Invariant($"{ink.Points[ink.Triangles[t + k]].x:0.00},{ink.Points[ink.Triangles[t + k]].y:0.00}");
                svg.Append($"<polygon points='{P(0)} {P(1)} {P(2)}' fill='rgb({(int)(c.r * 255)},{(int)(c.g * 255)},{(int)(c.b * 255)})'/>");
            }
            svg.Append("</g>");
        }
        File.WriteAllText(path, svg + "</svg></body>");
    }
}
