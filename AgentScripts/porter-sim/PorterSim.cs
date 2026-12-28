using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// See porter-sim.sh. PorterSim <folder> [kind way]: with a kind and a way also a sheet of moments.
public static class PorterSim
{
    const float Step = 1f / 60f;

    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

    static readonly (string name, Vector3 low, Vector3 high)[] solids = { ("desk", V(-1.55f, 0f, -0.43f), V(1.55f, 1.05f, 0.43f)), ("book", V(0.12f, 1.05f, -0.03f), V(0.58f, 1.09f, 0.31f)), ("bell", V(0.74f, 1.05f, 0.14f), V(0.86f, 1.13f, 0.26f)) };

    // Half as wide and half as deep as a kind is so high up, without its handle.
    static (float x, float z, float top) Shape(int kind, float y)
    {
        Vector3 size = LuggageKinds.All[kind].Size;
        switch (kind)
        {
            case 0:
                (float at, float half)[] line = { (0f, 0.13f), (0.06f, 0.185f), (0.2f, 0.216f), (0.33f, 0.2f), (0.47f, 0.15f), (0.56f, 0.147f), (0.68f, 0.17f), (0.78f, 0.15f), (0.86f, 0.088f), (0.94f, 0.07f), (1.02f, 0.077f), (1.1f, 0.03f) };
                int i = Math.Max(0, Array.FindIndex(line, p => p.at >= y) - 1);
                return (Mathf.Lerp(line[i].half, line[i + 1].half, Mathf.InverseLerp(line[i].at, line[i + 1].at, y)), 0.126f, 1.1f);
            case 2: return (0.235f, Mathf.Lerp(0.126f, 0.03f, Mathf.InverseLerp(0.13f, 0.27f, y)), 0.28f);
            case 3: return (0.2f, 0.2f, 0.585f);
            case 4: return (0.345f, 0.2f, 0.345f);
            case 5: return (0.25f, 0.09f, 0.3f);
            case 6: return (0.15f, 0.137f, 1f);
            default: return (0.225f, 0.225f, 0.3f);
        }
    }

    static bool IsRound(int kind) => kind is 1 or 3;

    // How far inside the case a point of its own space is.
    static float Inside(int kind, Vector3 p)
    {
        (float x, float z, float top) = Shape(kind, p.y);
        float across = IsRound(kind) ? x - Mathf.Sqrt(p.x * p.x + p.z * p.z) : Mathf.Min(x - Mathf.Abs(p.x), z - Mathf.Abs(p.z));
        return Mathf.Min(across, Mathf.Min(p.y, top - p.y));
    }

    static IEnumerable<Vector3> Skin(int kind)
    {
        float top = Shape(kind, 0f).top;
        for (int k = 0; k <= 10; k++)
        {
            (float x, float z, _) = Shape(kind, top * k / 10f);
            for (int i = 0; i < 24; i++)
            {
                float a = i * Mathf.PI / 12f, c = Mathf.Cos(a), s = Mathf.Sin(a), far = IsRound(kind) ? 1f : 1f / Mathf.Max(Mathf.Abs(c), Mathf.Abs(s));
                yield return V(c * far * x, top * k / 10f, s * far * z);
            }
        }
    }

    public static void Main(string[] args)
    {
        System.Globalization.CultureInfo.DefaultThreadCurrentCulture = System.Globalization.CultureInfo.CurrentCulture = System.Globalization.CultureInfo.InvariantCulture;
        LuggageModels.All();
        GameObject figure = PorterKeys.Build();
        var desk = new GameObject("Desk").transform;
        figure.transform.SetParent(desk, false);
        var body = new PorterBody(figure.transform);
        GameObject[] parts = figure.All().Where(g => g.Mesh != null).ToArray();
        // Below 0 he only waits.
        for (int kind = -1; kind < LuggageKinds.All.Length; kind++) for (int way = 0; way < PorterMoves.Takings; way++) Try(kind, way);
        Pile(args[0]);
        for (int i = 1; i + 1 < args.Length; i += 2) Picture(args[0], int.Parse(args[i]), int.Parse(args[i + 1]));

        PorterMoves Moves(int kind, int way) => new PorterMoves(body) { IsHere = true, Since = 60f, Paid = way, Case = LuggageKinds.All[Math.Max(kind, 0)], From = V(-0.4f, 1.15f, 1.15f), Eye = V(-0.4f, 1.65f, 1.5f), Gift = ChoreGift.Part, Wants = 1f, Nearer = 1f };

        void Try(int kind, int way)
        {
            PorterMoves moves = Moves(kind, way);
            var worst = new Dictionary<string, (float deep, float at)>();
            void Says(string what, float deep, float at) { if (deep > 0.012f && (!worst.TryGetValue(what, out var now) || now.deep < deep)) worst[what] = (deep, at); }
            Vector3 before = Vector3.zero;
            var hands = new Vector3[2];
            float fastCase = 0f, fastHand = 0f, caseAt = 0f, handAt = 0f, off = 0f;
            Vector3[] skin = kind < 0 ? null : Skin(kind).ToArray();
            for (float t = -0.5f; t < (kind < 0 ? 60f : PorterMoves.RestedAt(way) + 0.5f); t += Step)
            {
                (moves.SincePaid, moves.Now) = (t < 0f || kind < 0 ? 99f : t, 100f + t);
                moves.Wants = kind < 0 ? 0f : t < 0f ? 1f : Mathf.MoveTowards(moves.Wants, 0f, Step * 3f);
                moves.Pose(Step);
                bool has = kind >= 0 && t >= 0f && moves.HasCase;
                foreach (GameObject part in parts.Where(p => !p.name.StartsWith("Foot")))
                    foreach (Vector3 own in part.Mesh.vertices)
                    {
                        Vector3 p = part.transform.TransformPoint(own);
                        foreach (var solid in solids) Says(part.name + " in " + solid.name, Within(solid, p), t);
                        if (has) Says(part.name + " in case", Inside(kind, Quaternion.Inverse(moves.CaseTurn) * (p - moves.CaseAt)), t);
                    }
                for (int i = 0; i < 2; i++)
                {
                    Vector3 hand = body.Hand(i).position;
                    if (t > -0.4f && (hand - hands[i]).magnitude / Step > fastHand) (fastHand, handAt) = ((hand - hands[i]).magnitude / Step, t);
                    hands[i] = hand;
                    if (has) off = Mathf.Max(off, (hand - body.Wrists[i]).magnitude);
                }
                if (!has) continue;
                foreach (Vector3 own in skin) foreach (var solid in solids) Says("case in " + solid.name, Within(solid, moves.CaseAt + moves.CaseTurn * own), t);
                if (t > 0.02f && (moves.CaseAt - before).magnitude / Step > fastCase && t < PorterMoves.BelowAt(way) - 0.7f) (fastCase, caseAt) = ((moves.CaseAt - before).magnitude / Step, t);
                before = moves.CaseAt;
            }
            Console.WriteLine($"{(kind < 0 ? "waiting" : LuggageKinds.All[kind].Name)}, way {way}: case {fastCase:0.0} m/s at {caseAt:0.00}, hand {fastHand:0.0} m/s at {handAt:0.00}, out of reach {off:0.00}; {string.Join("; ", worst.OrderByDescending(w => w.Value.deep).Take(9).Select(w => $"{w.Key} {w.Value.deep * 100f:0.0} cm at {w.Value.at:0.00}"))}");
        }

        void Picture(string folder, int kind, int way)
        {
            PorterMoves moves = Moves(kind, way);
            const int across = 5, rows = 3, size = 380;
            var sheet = new Color[across * size, rows * size];
            var table = new Model("Table");
            var wood = new Sculpt();
            foreach (var solid in solids) wood.Box(Paint.Of(solid.name == "desk" ? "#4a2c18" : "#a08a62", 0.1f), (solid.low + solid.high) / 2f, (solid.high - solid.low) / 2f, 0.004f, null, 1);
            table.Part("Wood", null, Vector3.zero, wood);
            GameObject desks = table.Save(), thing = Model.Saved[moves.Case.Model];
            float end = PorterMoves.RestedAt(way), next = 0f;
            int n = 0;
            for (float t = 0f; n < across * rows; t += Step)
            {
                (moves.SincePaid, moves.Now) = (t, 100f + t);
                moves.Wants = Mathf.MoveTowards(moves.Wants, 0f, Step * 3f);
                moves.Pose(Step);
                if (t < next) continue;
                next = (n + 1) * end / (across * rows);
                var all = new List<(GameObject, Vector3, Quaternion)> { (figure, Vector3.zero, Quaternion.identity), (desks, Vector3.zero, Quaternion.identity) };
                if (moves.HasCase) all.Add((thing, moves.CaseAt, moves.CaseTurn));
                var lamps = new[] { new RoomPlan.Lamp("Key", "#fff0dc", V(1f, 3.2f, 2.4f), 12f, 26f), new RoomPlan.Lamp("Rim", "#c0d0ff", V(-2.5f, 2.6f, 0.5f), 12f, 14f) };
                Color[,] picture = Look.Draw(Look.SoupOf(all), lamps, V(-1.9f, 1.95f, 2.1f), V(-0.15f, 1.25f, -0.3f), 48f, 0f, size, size);
                for (int x = 0; x < size; x++) for (int y = 0; y < size; y++) sheet[n % across * size + x, n / across * size + y] = picture[x, y];
                n++;
            }
            Look.Write($"{folder}/porter-{kind}-{way}.png", sheet);
        }
    }

    // All fourteen where they stand, with the lids shut and as wide open as LuggagePile lets them, and what goes through what.
    static void Pile(string folder)
    {
        float[] wide = { 24f, 65f, 28f, 0f, 10f, 0f, 60f };
        LuggageKind[] all = LuggageKinds.All;
        Vector3 trolley = V(2.75f, 0f, 0f);
        for (int open = 0; open < 2; open++)
        {
            var things = new List<(GameObject thing, Vector3 at, Quaternion turn)> { (Model.Saved[LuggageModels.Trolley], trolley, Quaternion.identity) };
            for (int i = 0; i < LuggageKinds.Most; i++)
            {
                LuggageKind kind = all[i % all.Length];
                GameObject thing = Model.Saved[kind.Model];
                if (open == 1 && i < all.Length && thing.transform.Find("Lid") is Transform lid) lid.localRotation = lid.localRotation * Quaternion.Euler(-wide[i], 0f, 0f);
                things.Add((thing, i < all.Length ? trolley + kind.Place : kind.Second, Quaternion.Euler(0f, i < all.Length ? kind.Turn : 0f, 0f)));
            }
            for (int i = 1; i < things.Count; i++)
                for (int k = 1; k < things.Count; k++)
                {
                    if (i == k) continue;
                    float deep = things[k].thing.All().Where(g => g.Mesh != null).SelectMany(g => g.Mesh.vertices.Select(v => g.transform.TransformPoint(v))).Max(v => Inside((i - 1) % all.Length, Quaternion.Inverse(things[i].turn) * (things[k].at + things[k].turn * v - things[i].at)));
                    if (deep > 0.003f) Console.WriteLine($"pile {(open == 1 ? "open" : "shut")}: {things[k].thing.name} {deep * 100f:0.0} cm in {things[i].thing.name}");
                }
            for (int i = 1; i <= all.Length; i++)
            {
                float deep = things[0].thing.All().Where(g => g.Mesh != null).SelectMany(g => g.Mesh.vertices).Max(v => Inside(i - 1, Quaternion.Inverse(things[i].turn) * (things[0].at + v - things[i].at)));
                if (deep > 0.003f) Console.WriteLine($"pile: trolley {deep * 100f:0.0} cm in {things[i].thing.name}");
            }
            var lamps = new[] { new RoomPlan.Lamp("Key", "#fff0dc", V(1f, 3.2f, 2.8f), 14f, 30f), new RoomPlan.Lamp("Back", "#fff0dc", V(0f, 2.8f, -1.5f), 12f, 20f) };
            Look.Write($"{folder}/porter-pile-{open}.png", Look.Draw(Look.SoupOf(things), lamps, V(2.2f, 1.7f, 2.9f), V(2.75f, 1f, 0f), 50f, 0f, 700, 700));
            if (open == 0) Look.Write($"{folder}/porter-wall.png", Look.Draw(Look.SoupOf(things), lamps, V(0f, 1.7f, -1f), V(-0.1f, 0.4f, -4.2f), 60f, 0f, 900, 600));
        }
    }

    static float Within((string name, Vector3 low, Vector3 high) solid, Vector3 p) => Mathf.Min(Mathf.Min(Mathf.Min(p.x - solid.low.x, solid.high.x - p.x), Mathf.Min(p.z - solid.low.z, solid.high.z - p.z)), Mathf.Min(p.y - solid.low.y, solid.high.y - p.y));
}

public enum ChoreGift { Part, Coins, Thing, Door, Calm }
