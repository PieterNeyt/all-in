using System;
using System.Linq;
using UnityEngine;
using static DrugParts;
using static Joinery;
using static Stonework;

// The two tasks of the drug room: five vats with their taps and the bottles that go under them, and the table with four bottles to smell, their rack and the card.
public static class ChoreBrews
{
    public const string Bench = "Chore tap bench", Lever = "Chore tap lever", VatHand = "Chore vat hand", Table = "Chore mixing table", Smelled = "Chore smell bottle", SmellCard = "Chore smell card", Face = "Chore face in the foam", Stand = "Chore lectern", Cover = "Chore recipe cover", Apron = "Chore apron stand";
    public static string Bottle(int i) => $"Chore bottle {i}";
    public static string Fill(int i) => $"Chore bottle fill {i}";
    // Of two vats, see BrewTaps.Pair.
    public static string Mix(int pair) => $"Chore bottle mix {pair}";
    public static string Sample(int pair) => $"Chore brew sample {pair}";
    public const int Pairs = Vats * (Vats - 1) / 2;
    public static string Froth(int i) => $"Chore bottle froth {i}";
    public static string Jet(int i) => $"Chore tap jet {i}";

    // The bench: its top, how far it goes to both sides and to the front, where the taps are, and a bottle.
    public const int Vats = 5;
    public const float Top = 0.74f, Half = 1.42f, Depth = 0.7f, Apart = 0.44f, VatZ = 0.27f, VatWide = 0.17f, TapHigh = 1.22f, TapZ = 0.55f, SpoutLow = 1.075f, BottleHigh = 0.26f, BottleWide = 0.052f, PaneHigh = 1.42f;
    const float Shelf = 1.12f, VatTop = 1.72f, LineAt = 0.78f;
    public static float VatX(int i) => (i - (Vats - 1) / 2f) * Apart;

    // Clear enough to tell apart, near enough to look twice: moss, piss, blood, milk, ink.
    static readonly Paint[] Juices = { Paint.Of("#46591f", 0.75f, 0f, 0.05f), Paint.Of("#8a6a16", 0.75f, 0f, 0.05f), Paint.Of("#5c1412", 0.8f, 0f, 0.04f), Paint.Of("#9a937a", 0.6f), Paint.Of("#23303f", 0.8f, 0f, 0.04f) };

    // The table: four bottles before, and behind them a rack with a hole at every sign.
    public const float TableTop = 0.86f, RackHigh = 0.03f, SmelledHigh = 0.15f;
    public static Vector3 PlaceAt(int i) => V((i - 1.5f) * 0.2f, TableTop, 0.46f);
    public static Vector3 HoleAt(int i) => V((i - 2f) * 0.27f, TableTop + RackHigh, 0.14f);
    public static readonly Vector3 CardAt = V(-0.6f, TableTop + 0.003f, 0.48f);
    // The top of the lectern: y out of the page, z down to whoever reads.
    public static readonly Vector3 DeskAt = V(0f, 1.13f, 0f);
    public const float DeskTurn = 32f, BookWide = 0.27f, BookHalf = 0.19f, BookThick = 0.035f;

    public static GameObject[] All()
    {
        var all = new System.Collections.Generic.List<GameObject> { BenchModel(), LeverModel(), HandModel(), FaceModel(), TableModel(), SmelledModel(), CardModel(), StandModel(), CoverModel(), ApronModel() };
        for (int i = 0; i < Vats; i++) all.AddRange(new[] { BottleModel(i), FillModel(i), FrothModel(i), JetModel(i) });
        for (int a = 0; a < Vats; a++) for (int b = a + 1; b < Vats; b++) all.AddRange(new[] { MixModel(a, b), SampleModel(a, b) });
        return all.ToArray();
    }

    public static void Sign(Sculpt s, Paint paint, WallFace f, float u, float v, float d, float half, int which, float wide)
    {
        foreach (Vector2[] points in BrewSigns.All[which])
            for (int i = 1; i < points.Length; i++) Lean.Stroke(s, paint, f.At(u + points[i - 1].x * half, v + points[i - 1].y * half, d), f.At(u + points[i].x * half, v + points[i].y * half, d), f.Out, wide);
    }

    // ---- The taps

    static GameObject BenchModel()
    {
        Seed(1301);
        var model = new Model(Bench);
        var s = new Sculpt();
        Boards(s, Wood, -Half, Half, Top - 0.045f, Top, 0f, Depth, 6);
        foreach (float x in new[] { -Half + 0.06f, 0f, Half - 0.06f })
        {
            foreach (float z in new[] { 0.06f, Depth - 0.07f }) s.Prism(Wood, V(x, 0f, z), H(0.034f, 0.034f), V(x, Top - 0.045f, z), H(0.04f, 0.04f));
            Board(s, Wood, x - 0.02f, x + 0.02f, 0.16f, 0.21f, 0.06f, Depth - 0.07f);
        }
        Board(s, Wood, -Half + 0.05f, Half - 0.05f, Top - 0.13f, Top - 0.045f, Depth - 0.06f, Depth - 0.035f);
        Boards(s, Pale, -Half + 0.05f, Half - 0.05f, 0.21f, 0.235f, 0.08f, Depth - 0.1f, 5);
        // The shelf that carries the vats, on posts at the back.
        float reach = VatX(Vats - 1) + 0.26f;
        Boards(s, Wood, -reach, reach, Shelf - 0.04f, Shelf, 0.04f, 0.47f, 4);
        foreach (float x in new[] { -reach + 0.04f, -Apart / 2f, Apart / 2f, reach - 0.04f })
        {
            Board(s, Wood, x - 0.028f, x + 0.028f, Top, 1.86f, 0.02f, 0.075f);
            s.Beam(Wood, V(x, Top + 0.12f, 0.08f), V(x, Shelf - 0.05f, 0.38f), 0.045f, 0.035f);
        }
        Board(s, Wood, -reach, reach, 1.8f, 1.86f, 0.02f, 0.06f);
        model.Part("Bench", null, Vector3.zero, s);

        s = new Sculpt();
        for (int i = 0; i < Vats; i++) Vat(s, i);
        // One pipe along the back that feeds all of them.
        Hose(s, Copper, 0.022f, 24, 8, V(-reach + 0.1f, 1.95f, 0.1f), V(-0.4f, 1.97f, 0.09f), V(0.5f, 1.94f, 0.1f), V(reach + 0.03f, 1.96f, 0.1f), V(reach + 0.09f, 1.8f, 0.1f), V(reach + 0.09f, 0.4f, 0.1f), V(reach + 0.09f, 0.12f, 0.02f));
        // What ran over, long ago.
        for (int i = 0; i < Vats; i++) Puddle(s, Juices[i].Times(0.4f), V(VatX(i), Top + 0.002f, TapZ + 0.02f), 0.07f, 0.8f);
        // Two trays with holes for the bottles.
        foreach (float side in Sides)
        {
            Board(s, Pale, side * 1.27f - 0.13f, side * 1.27f + 0.13f, Top, Top + 0.012f, 0.24f, 0.62f);
            foreach (float z in new[] { 0.24f, 0.61f }) Board(s, Pale, side * 1.27f - 0.13f, side * 1.27f + 0.13f, Top, Top + 0.06f, z, z + 0.012f);
            foreach (float x in new[] { -0.13f, 0.12f }) Board(s, Pale, side * 1.27f + x, side * 1.27f + x + 0.01f, Top, Top + 0.06f, 0.24f, 0.62f);
        }
        model.Part("Vats", null, Vector3.zero, s);
        Filth.Over(model, (at, way, color) => Filth.Dull(color, 0.92f, (0.6f + 0.65f * Field(at, 0.28f, 1302)) * Mathf.Lerp(0.55f, 1f, at.y / 0.5f)));
        return model.Save();
    }

    static void Vat(Sculpt s, int i)
    {
        Vector3 foot = V(VatX(i), Shelf, VatZ);
        float w = VatWide, high = VatTop - Shelf;
        s.Lathe(Copper, foot, Vector3.up, 24, H(0f, 0f), H(w * 1.05f, 0f), H(w * 1.06f, 0.16f), H(w * 1.02f, 0.17f));
        Vessel(s, Juices[i].Times(0.62f), high * 0.86f, foot, Vector3.up, 24, H(w, 0.16f), H(w, high * 0.92f));
        s.Lathe(Copper, foot, Vector3.up, 24, H(w * 1.03f, high * 0.9f), H(w * 1.06f, high * 0.91f), H(w * 1.05f, high), H(w * 0.8f, high * 1.1f), H(w * 0.3f, high * 1.16f), H(w * 0.2f, high * 1.16f));
        for (int k = 0; k < 14; k++) foreach (float y in new[] { 0.02f, 0.145f }) { float a = k * Mathf.PI / 7f + 0.2f; Lean.Head(s, OldCopper, foot + V(Mathf.Sin(a) * w * 1.055f, y, Mathf.Cos(a) * w * 1.055f), V(Mathf.Sin(a), 0f, Mathf.Cos(a)), 0.008f, 0.006f, 6); }
        // What settled, and light along the wall of the glass.
        for (int k = 0; k < 5; k++) { float a = (k - 2) * 0.42f + 0.1f, y = 0.2f + 0.3f * Own(V(i, k, 0f), 1303); Lean.Stroke(s, Juices[i].Times(0.95f), foot + V(Mathf.Sin(a) * w * 1.004f, y, Mathf.Cos(a) * w * 1.004f), foot + V(Mathf.Sin(a + 0.1f) * w * 1.004f, y + 0.05f, Mathf.Cos(a + 0.1f) * w * 1.004f), V(Mathf.Sin(a), 0f, Mathf.Cos(a)), 0.006f); }
        foreach (float a in new[] { -0.75f, 0.85f }) Lean.Stroke(s, Milk.Times(0.6f), foot + V(Mathf.Sin(a) * w * 1.006f, 0.18f, Mathf.Cos(a) * w * 1.006f), foot + V(Mathf.Sin(a) * w * 1.006f, high * 0.86f, Mathf.Cos(a) * w * 1.006f), V(Mathf.Sin(a), 0f, Mathf.Cos(a)), 0.0045f);
        // Its tap: a pipe out of the band, a plug, and the spout down.
        Vector3 tap = V(VatX(i), TapHigh, TapZ);
        s.Lathe(Brass, V(tap.x, TapHigh, VatZ + w), Vector3.forward, 14, H(0.034f, 0f), H(0.034f, 0.012f), H(0.018f, 0.016f), H(0.016f, TapZ - VatZ - w), H(0f, TapZ - VatZ - w + 0.004f));
        s.Lathe(Brass, tap + V(0f, 0.024f, 0f), Vector3.down, 14, H(0f, 0f), H(0.022f, 0f), H(0.022f, 0.05f), H(0.0155f, 0.066f), H(0.013f, TapHigh - SpoutLow + 0.02f), H(0.0165f, TapHigh - SpoutLow + 0.024f), H(0.0165f, TapHigh - SpoutLow + 0.028f), H(0f, TapHigh - SpoutLow + 0.028f));
        // Its sign, on a plate that hangs on the lid.
        var plate = new WallFace(foot + V(0f, high * 0.905f, w * 1.075f), Vector3.right, V(0f, 0.12f, 1f).normalized);
        Block(s, Card, plate, -0.062f, 0.062f, -0.052f, 0.072f, -0.004f, 0.005f, 0.002f);
        Sign(s, Dark, plate, 0f, 0.01f, 0.0058f, 0.046f, i, 0.0048f);
        foreach (float side in Sides) Lean.Cord(s, Iron, 0.002f, 4, plate.At(side * 0.05f, 0.066f, 0.004f), plate.At(side * 0.03f, 0.115f, -0.03f));
    }

    // Across the plug: it turns around z.
    static GameObject LeverModel()
    {
        var model = new Model(Lever);
        var s = new Sculpt();
        s.Lathe(Brass, V(0f, 0f, -0.006f), Vector3.forward, 14, H(0.019f, 0f), H(0.019f, 0.016f), H(0.012f, 0.022f), H(0f, 0.024f));
        Lean.Cord(s, Brass, Enumerable.Range(0, 9).Select(i => V((i - 4f) * 0.0155f, 0f, 0.012f + 0.004f * Mathf.Abs(i - 4f) / 4f)).ToArray(), t => new[] { 0.002f, 0.0098f, 0.0086f, 0.0068f, 0.0078f, 0.0068f, 0.0086f, 0.0098f, 0.002f }[Mathf.RoundToInt(t * 8f)], 8);
        model.Part("Lever", null, Vector3.zero, s);
        return model.Save();
    }

    // Origin where the palm lies against the glass; the fingers up. Only the side that is pressed flat is seen.
    static GameObject HandModel()
    {
        Seed(1304);
        var model = new Model(VatHand);
        var s = new Sculpt();
        Paint drowned = Paint.Of("#8f9478", 0.5f).With(Pattern.Skin, "#4b523c", 1f);
        Hand(s, drowned, V(0f, -0.09f, -0.012f), V(0.05f, 1f, 0f), Vector3.back, -0.06f, 1f);
        Lean.Cord(s, drowned.Times(0.7f), new[] { V(0f, -0.075f, -0.014f), V(-0.004f, -0.12f, -0.035f), V(-0.006f, -0.18f, -0.08f) }, t => Mathf.Lerp(0.03f, 0.026f, t), 9);
        model.Part("Hand", null, Vector3.zero, s);
        Filth.Over(model, (at, way, color) => Filth.Dull(color, 0.9f, 0.7f + 0.5f * Field(at, 0.04f, 1305)));
        return model.Save();
    }

    // Open at the top. What is in it is another model, just before the glass.
    static GameObject BottleModel(int i)
    {
        Seed(1310 + i);
        var model = new Model(Bottle(i));
        var s = new Sculpt();
        float w = BottleWide, h = BottleHigh;
        s.Lathe(Blown.Times(1.5f), Vector3.zero, Vector3.up, 18, H(0f, 0f), H(w, 0.002f), H(w, h * LineAt), H(w * 0.86f, h * 0.84f), H(w * 0.56f, h * 0.89f), H(w * 0.54f, h * 0.97f), H(w * 0.64f, h * 0.98f), H(w * 0.64f, h));
        s.Lathe(Dark, Vector3.zero, Vector3.up, 14, H(w * 0.62f, h - 0.001f), H(0f, h - 0.004f));
        // The line: a brass wire around it.
        Ironwork.Hoop(s, Brass.Times(1.5f), V(0f, h * LineAt, 0f), Vector3.up, w * 1.02f, 0.0022f, 20, 4);
        // A big label on a string, so that it can be read from where he stands.
        var f = new WallFace(V(0f, h * 0.5f, w * 1.1f + 0.004f), Vector3.right, V(0f, 0.08f, 1f).normalized);
        Block(s, Card.Times(1.15f), f, -0.036f, 0.036f, -0.038f, 0.04f, -0.001f, 0.0012f, 0.0006f);
        Sign(s, Dark, f, 0f, 0f, 0.0018f, 0.028f, i, 0.0032f);
        foreach (float side in Sides) Lean.Cord(s, Linen, 0.0012f, 3, f.At(side * 0.028f, 0.037f, 0.001f), V(side * w * 0.6f, h * 0.9f, w * 0.35f));
        model.Part("Bottle", null, Vector3.zero, s);
        return model.Save();
    }

    // As high as a whole bottle: it is made as low as it has to be.
    static GameObject FillModel(int i) => Filled(Fill(i), Juices[i]);
    static GameObject MixModel(int a, int b) => Filled(Mix(BrewTaps.Pair(a, b)), Both(a, b));
    static Paint Both(int a, int b) => Juices[a].Stained("#" + ColorUtility.ToHtmlStringRGB(Juices[b].Color), 0.5f);

    // A square little flask with a cork, that shows what colour it has to be.
    static GameObject SampleModel(int a, int b)
    {
        var model = new Model(Sample(BrewTaps.Pair(a, b)));
        var s = new Sculpt();
        s.Lathe(Both(a, b).Times(1.25f), Vector3.zero, Vector3.up, 14, H(0f, 0f), H(0.034f, 0.002f), H(0.036f, 0.07f), H(0.016f, 0.098f), H(0.015f, 0.118f));
        s.Lathe(Wood, V(0f, 0.112f, 0f), Vector3.up, 10, H(0.018f, 0f), H(0.02f, 0.026f), H(0f, 0.028f));
        Ironwork.Hoop(s, Brass.Times(1.5f), V(0f, 0.1f, 0f), Vector3.up, 0.018f, 0.0022f, 14, 4);
        model.Part("Sample", null, Vector3.zero, s);
        return model.Save();
    }

    static GameObject Filled(string name, Paint juice)
    {
        var model = new Model(name);
        var s = new Sculpt();
        s.Lathe(juice.Times(1.25f), Vector3.zero, Vector3.up, 18, H(0f, 0.003f), H(BottleWide * 1.012f, 0.004f), H(BottleWide * 1.012f, BottleHigh), H(0f, BottleHigh));
        model.Part("Fill", null, Vector3.zero, s);
        return model.Save();
    }

    static GameObject FrothModel(int i)
    {
        Seed(1320 + i);
        var model = new Model(Froth(i));
        var s = new Sculpt();
        Paint foam = Paint.Of("#a59f86", 0.35f);
        for (int k = 0; k < 34; k++)
        {
            float a = k * 2.4f, up = k / 34f, far = BottleWide * (0.82f - 0.25f * up);
            Egg(s, foam.Times(0.75f + 0.4f * Own(V(k, i, 0f), 1306)), V(Mathf.Cos(a) * far, up * 0.105f, Mathf.Sin(a) * far), Vector3.one * R(0.011f, 0.019f), null, 4, 7);
        }
        model.Part("Froth", null, Vector3.zero, s);
        Filth.Over(model, (at, way, color) => Color.Lerp(color, Juices[i].Color * 1.4f, 0.35f));
        return model.Save();
    }

    static GameObject JetModel(int i)
    {
        var model = new Model(Jet(i));
        var s = new Sculpt();
        Lean.Cord(s, Juices[i].Times(1.5f), new[] { V(0f, 0.01f, 0f), V(0f, -0.02f, 0f), V(0.0008f, -0.06f, 0f), V(0f, -0.12f, 0.0006f) }, t => Mathf.Lerp(0.0085f, 0.005f, t), 7);
        model.Part("Jet", null, Vector3.zero, s);
        return model.Save();
    }

    // ---- What has to be smelled

    static GameObject TableModel()
    {
        Seed(1330);
        var model = new Model(Table);
        var s = new Sculpt();
        const float half = 0.8f, deep = 0.68f;
        Boards(s, Wood, -half, half, TableTop - 0.05f, TableTop, 0f, deep, 4);
        foreach (float x in Sides) foreach (float z in new[] { 0.06f, deep - 0.06f }) s.Prism(Wood, V(x * (half - 0.06f), 0f, z), H(0.036f, 0.036f), V(x * (half - 0.06f), TableTop - 0.05f, z), H(0.042f, 0.042f));
        foreach (float x in Sides) Board(s, Wood, x * (half - 0.06f) - 0.02f, x * (half - 0.06f) + 0.02f, 0.2f, 0.25f, 0.06f, deep - 0.06f);
        Board(s, Wood, -half + 0.06f, half - 0.06f, 0.2f, 0.25f, deep * 0.48f, deep * 0.52f);
        // The rack: a board with a dark hole for every sign, and the signs on a board behind it.
        Board(s, Pale, -0.7f, 0.7f, TableTop, TableTop + RackHigh, 0.06f, 0.22f);
        Board(s, Pale, -0.7f, 0.7f, TableTop, TableTop + 0.32f, 0.035f, 0.055f);
        for (int i = 0; i < SmellChore.Signs; i++)
        {
            s.Lathe(Dark, HoleAt(i), Vector3.up, 12, H(0.043f, 0.0012f), H(0f, 0.0012f));
            Sign(s, Paint.Of("#c9b98a", 0.1f), Front(0.055f), HoleAt(i).x, TableTop + 0.24f, 0.001f, 0.048f, i, 0.007f);
        }
        // Cut, burnt and spilt on.
        for (int i = 0; i < 9; i++) { Vector3 at = V(R(-0.6f, 0.6f), TableTop + 0.001f, R(0.34f, 0.62f)); Lean.Stroke(s, Dark, at, at + V(R(-0.1f, 0.1f), 0f, R(-0.05f, 0.05f)), Vector3.up, 0.0018f); }
        Puddle(s, Murks[2].Times(0.5f), V(-0.36f, TableTop + 0.002f, 0.5f), 0.11f, 0.7f);
        Mushroom(s, V(0.68f, TableTop, 0.6f), V(0.2f, 1f, 0.2f), 0.06f, 0.024f, 5);
        Mushroom(s, V(0.72f, TableTop, 0.56f), V(0.4f, 1f, 0f), 0.045f, 0.018f, 6);
        // A knife that is not clean.
        s.Prism(Steel.Times(1.3f), V(0.38f, TableTop + 0.004f, 0.52f), H(0.012f, 0.002f), V(0.52f, TableTop + 0.004f, 0.57f), H(0.004f, 0.001f));
        Lean.Cord(s, Wood.Times(0.7f), 0.0095f, 7, V(0.28f, TableTop + 0.01f, 0.485f), V(0.38f, TableTop + 0.01f, 0.52f));
        model.Part("Table", null, Vector3.zero, s);
        Filth.Over(model, (at, way, color) => Filth.Dull(color, 0.92f, (0.6f + 0.65f * Field(at, 0.25f, 1331)) * Mathf.Lerp(0.55f, 1f, at.y / 0.5f)));
        return model.Save();
    }

    // Black glass: what is in it nobody sees.
    static GameObject SmelledModel()
    {
        var model = new Model(Smelled);
        var s = new Sculpt();
        s.Lathe(Paint.Of("#171c14", 0.85f), Vector3.zero, Vector3.up, 12, H(0f, 0f), H(0.034f, 0f), H(0.038f, 0.02f), H(0.036f, 0.07f), H(0.014f, 0.1f), H(0.013f, 0.138f), H(0.018f, 0.141f), H(0.018f, SmelledHigh), H(0.01f, SmelledHigh - 0.002f));
        Lean.Cord(s, Linen, 0.0026f, 4, Enumerable.Range(0, 9).Select(i => V(Mathf.Sin(i * Mathf.PI / 4f) * 0.016f, 0.112f, Mathf.Cos(i * Mathf.PI / 4f) * 0.016f)).ToArray());
        model.Part("Bottle", null, Vector3.zero, s);
        return model.Save();
    }

    // Lies on the table, its top away from whoever reads.
    static GameObject CardModel()
    {
        var model = new Model(SmellCard);
        var s = new Sculpt();
        Board(s, Paint.Of("#a4946c", 0.04f).With(Pattern.Paper, "#6a5a3a", 2f), -0.14f, 0.14f, -0.002f, 0.001f, -0.18f, 0.18f);
        model.Part("Card", null, Vector3.zero, s);
        return model.Save();
    }

    // Pale and drowned, as it comes through foam: only the front of a face. Looks along z.
    static GameObject FaceModel()
    {
        var model = new Model(Face);
        var s = new Sculpt();
        Paint skin = Paint.Of("#8f947c", 0.6f).With(Pattern.Skin, "#4b523c", 1f);
        float Hill(float x, float y, float wide, float high) => Mathf.Exp(-(x * x / (wide * wide) + y * y / (high * high)));
        s.Sheet(skin, (r, c) =>
        {
            float x = c * 2f - 1f, y = r * 2f - 1f, round = Mathf.Sqrt(Mathf.Max(0f, 1f - 0.75f * x * x - 0.7f * y * y));
            float deep = 0.02f * round + 0.011f * Hill(x, y + 0.05f, 0.16f, 0.3f) - 0.008f * (Hill(Mathf.Abs(x) - 0.4f, y - 0.25f, 0.2f, 0.16f) + 0.8f * Hill(x, y + 0.55f, 0.26f, 0.13f));
            return (V(-x * 0.027f * (1f - 0.12f * y * y), y * 0.036f, deep), V(-x * 0.7f, y * 0.5f, 1f).normalized);
        }, 13, 11);
        s.Shade(0, (at, way, color) =>
        {
            float x = Mathf.Abs(at.x) / 0.027f, y = at.y / 0.036f;
            return color * Mathf.Lerp(1f, 0.05f, Mathf.Clamp01(1.3f * (Hill(x - 0.4f, y - 0.25f, 0.17f, 0.13f) + Hill(x, y + 0.55f, 0.24f, 0.12f))));
        });
        model.Part("Face", null, Vector3.zero, s);
        return model.Save();
    }

    static GameObject StandModel()
    {
        Seed(1380);
        var model = new Model(Stand);
        var s = new Sculpt();
        s.Lathe(Iron, Vector3.zero, Vector3.up, 16, H(0f, 0f), H(0.21f, 0f), H(0.21f, 0.02f), H(0.12f, 0.05f), H(0.035f, 0.08f), H(0f, 0.08f));
        s.Lathe(Wood, Vector3.zero, Vector3.up, 12, H(0.032f, 0.07f), H(0.05f, 0.12f), H(0.03f, 0.2f), H(0.027f, 0.6f), H(0.046f, 0.68f), H(0.027f, 0.76f), H(0.03f, 1f), H(0.05f, 1.06f), H(0f, 1.1f));
        model.Part("Foot", null, Vector3.zero, s);
        s = new Sculpt();
        // The desk, a rim that stops the book, and the half of the book that lies still.
        s.Box(Wood, V(0f, -0.02f, 0f), V(0.33f, 0.018f, 0.24f), 0.006f);
        s.Box(Wood, V(0f, 0.006f, 0.235f), V(0.33f, 0.02f, 0.012f), 0.005f);
        Leaf(s, -1f, 0f, BookThick);
        Board(s, Leather, -BookWide - 0.01f, 0f, -0.001f, 0.004f, -BookHalf - 0.008f, BookHalf + 0.008f);
        // The cover on the other side lies there already: it is what the open half falls on.
        s.Lathe(Leather, V(0f, 0.016f, -BookHalf - 0.008f), Vector3.forward, 10, H(0f, 0f), H(0.018f, 0f), H(0.018f, BookHalf * 2f + 0.016f), H(0f, BookHalf * 2f + 0.016f));
        // A candle of its own.
        s.Lathe(Iron, V(0.28f, -0.002f, -0.19f), Vector3.up, 12, H(0f, 0f), H(0.036f, 0f), H(0.038f, 0.01f), H(0.016f, 0.012f), H(0.016f, 0.03f));
        s.Lathe(Wax.Times(1.5f), V(0.28f, 0.01f, -0.19f), Vector3.up, 9, H(0.014f, 0f), H(0.0135f, 0.07f), H(0f, 0.074f));
        s.Lathe(Paint.Of("#ffb24a", 0f, 0f, 3f), V(0.28f, 0.086f, -0.19f), Vector3.up, 7, H(0f, 0f), H(0.0055f, 0.008f), H(0f, 0.034f));
        model.Part("Desk", null, DeskAt, s, Quaternion.Euler(DeskTurn, 0f, 0f));
        Filth.Over(model, (at, way, color) => color.r > 0.8f ? color : Filth.Dull(color, 0.92f, 0.65f + 0.6f * Field(at, 0.2f, 1381)));
        return model.Save();
    }

    // Many pages with a worn edge, to one side of the spine.
    static void Leaf(Sculpt s, float side, float low, float high)
    {
        Paint paper = Paint.Of("#8c7f60", 0.04f).With(Pattern.Paper, "#5c4d33", 2f);
        s.Sheet(paper, (r, c) => { float u = side > 0f ? c : 1f - c, bulge = Mathf.Sin(Mathf.Min(1f, u * 2.4f) * Mathf.PI * 0.5f); return (V(side * u * BookWide, low + (high - low) * (0.35f + 0.65f * bulge) - 0.004f * u, Mathf.Lerp(-BookHalf, BookHalf, 1f - r)), Vector3.up); }, 2, 9);
        foreach (float z in Sides) Flat(s, paper.Times(0.6f), V(0f, 0f, z), V(0f, low, z * BookHalf), V(side * BookWide, low, z * BookHalf), V(side * BookWide, high - 0.004f, z * BookHalf), V(side * BookWide * 0.4f, high - 0.002f, z * BookHalf), V(0f, low + (high - low) * 0.4f, z * BookHalf));
        Flat(s, paper.Times(0.6f), V(side, 0f, 0f), V(side * BookWide, low, -BookHalf), V(side * BookWide, low, BookHalf), V(side * BookWide, high - 0.004f, BookHalf), V(side * BookWide, high - 0.004f, -BookHalf));
    }

    // Shut it lies on the pages, to the same side; its spine is the origin and it turns around z.
    static GameObject CoverModel()
    {
        Seed(1382);
        var model = new Model(Cover);
        var s = new Sculpt();
        s.Box(Leather, V(-BookWide / 2f - 0.004f, 0.005f, 0f), V(BookWide / 2f + 0.008f, 0.0035f, BookHalf + 0.008f), 0.003f);
        var f = new WallFace(V(-BookWide / 2f, 0.0086f, 0f), Vector3.left, Vector3.back, Vector3.up);
        Sign(s, Brass, f, 0f, 0.02f, 0.0006f, 0.06f, 1, 0.004f);
        foreach (float x in Sides) foreach (float z in Sides) Block(s, Brass, f, x * 0.115f - 0.018f, x * 0.115f + 0.018f, z * 0.17f - 0.018f, z * 0.17f + 0.018f, 0f, 0.003f, 0.001f);
        // Its inside: an empty page with one stain.
        Flat(s, Paint.Of("#7a6e53", 0.04f).With(Pattern.Paper, "#4c402a", 2f), Vector3.down, V(-BookWide, 0.0008f, -BookHalf), V(0f, 0.0008f, -BookHalf), V(0f, 0.0008f, BookHalf), V(-BookWide, 0.0008f, BookHalf));
        model.Part("Cover", null, Vector3.zero, s);
        return model.Save();
    }

    // An apron and two gloves on a stand. From far away it is somebody.
    static GameObject ApronModel()
    {
        Seed(1390);
        var model = new Model(Apron);
        var s = new Sculpt();
        s.Lathe(Iron, Vector3.zero, Vector3.up, 12, H(0f, 0f), H(0.19f, 0f), H(0.19f, 0.015f), H(0.03f, 0.04f), H(0.014f, 0.06f), H(0.013f, 1.62f), H(0.022f, 1.64f), H(0f, 1.67f));
        Lean.Cord(s, Iron, 0.011f, 7, V(-0.24f, 1.36f, 0f), V(-0.1f, 1.42f, 0f), V(0f, 1.44f, 0f), V(0.1f, 1.42f, 0f), V(0.24f, 1.36f, 0f));
        Paint rubber = Paint.Of("#4a4030", 0.35f).With(Pattern.Leather, "#1f1a12", 3f);
        HallFurniture.Soft(s, rubber, 26, 33, (t, c) =>
        {
            float x = c * 2f - 1f, wide = Mathf.Lerp(0.13f, 0.3f, Mathf.SmoothStep(0f, 1f, (t - 0.18f) / 0.16f)), y = Mathf.Lerp(1.38f, 0.34f, t);
            return V(-x * wide * (1f + 0.05f * t), y + 0.02f * Mathf.Abs(x), 0.05f + 0.1f * (1f - x * x) * Mathf.Lerp(0.5f, 1f, t) + 0.022f * Mathf.Sin(x * 9f + 1f) * t);
        }, (t, c) => 0.8f + 0.25f * Mathf.Sin(c * 18f + 1f) * t);
        HallFurniture.Soft(s, rubber.Times(0.5f), 26, 33, (t, c) =>
        {
            float x = 1f - c * 2f, wide = Mathf.Lerp(0.13f, 0.3f, Mathf.SmoothStep(0f, 1f, (t - 0.18f) / 0.16f)), y = Mathf.Lerp(1.38f, 0.34f, t);
            return V(-x * wide * (1f + 0.05f * t), y + 0.02f * Mathf.Abs(x), 0.046f + 0.1f * (1f - x * x) * Mathf.Lerp(0.5f, 1f, t) + 0.022f * Mathf.Sin(x * 9f + 1f) * t);
        }, (t, c) => 1f);
        foreach (float side in Sides)
        {
            Lean.Cord(s, Linen, 0.007f, 5, V(side * 0.12f, 1.375f, 0.07f), V(side * 0.09f, 1.45f, 0.02f), V(0f, 1.5f, -0.03f));
            Hand(s, Rubber.Times(1.4f), V(side * 0.25f, 1.12f, 0.02f), V(side * 0.05f, -1f, 0.08f), V(-side, 0f, 0.1f), 0.25f, side);
            Lean.Cord(s, Rubber.Times(1.4f), new[] { V(side * 0.24f, 1.35f, 0f), V(side * 0.247f, 1.25f, 0.005f), V(side * 0.25f, 1.1f, 0.02f) }, t => Mathf.Lerp(0.042f, 0.033f, t), 9);
        }
        // What it was used for.
        for (int i = 0; i < 6; i++) Lean.Stroke(s, Paint.Of("#2a0808", 0.3f), V(-0.12f + i * 0.045f, 0.95f - 0.06f * (i % 3), 0.165f), V(-0.12f + i * 0.045f, 0.72f - 0.09f * (i % 2), 0.18f), Vector3.forward, 0.007f);
        model.Part("Stand", null, Vector3.zero, s);
        Filth.Over(model, (at, way, color) => Filth.Dull(color, 0.9f, 0.55f + 0.7f * Field(at, 0.2f, 1391)));
        return model.Save();
    }
}

