using System.Linq;
using UnityEngine;

// What makes a hotel of the hall: a fire to sit at, a trolley for the cases, a stand for the cloaks, and plants nobody waters.
public static partial class HallFurniture
{
    static readonly Paint Hearth = Paint.Of("#7d7580", 0.14f).With(Pattern.Stone, "#544c56", 0.55f), HearthDark = Paint.Of("#544e5a", 0.16f).With(Pattern.Stone, "#37323b", 0.55f), Soot = Paint.Of("#0d0a0a", 0.05f), Ember = Paint.Of("#ff5a14", 0.1f, 0f, 2.2f), Log = Paint.Of("#2a1c14", 0.1f).With(Pattern.Wood, "#120b08", 1f),
        RugRed = Paint.Of("#57171f", 0.06f).With(Pattern.Cloth, "#2a0a0f", 1.4f), RugDark = Paint.Of("#2a1a1e", 0.06f).With(Pattern.Cloth, "#120b0d", 1.4f), RugGold = Paint.Of("#8a6c37", 0.06f).With(Pattern.Cloth, "#4d3b1d", 1.4f),
        Tan = Paint.Of("#6e4527", 0.4f).With(Pattern.Leather, "#432814", 2f), Bottle = Paint.Of("#2d4a3a", 0.35f).With(Pattern.Leather, "#1b2f25", 2f), Navy = Paint.Of("#28384a", 0.35f).With(Pattern.Leather, "#19242f", 2f),
        CoatCloth = Paint.Of("#3a3129", 0.08f).With(Pattern.Cloth, "#241d18", 2.5f), Scarf = Paint.Of("#6a2029", 0.1f).With(Pattern.Cloth, "#43141a", 3f), Felt = Paint.Of("#26211f", 0.15f),
        Earth = Paint.Of("#1d1511", 0.05f), Clay = Paint.Of("#7c4a32", 0.15f), Leafy = Paint.Of("#4c5a2c", 0.25f), Withered = Paint.Of("#7a5a2a", 0.12f), Dead = Paint.Of("#51381f", 0.1f);

    // Stands with its back against the wall. The flames are loose, so that they can flicker.
    public static GameObject Fireplace()
    {
        const float half = 1.3f, open = 0.72f, high = 1.02f, deep = 0.6f;
        var model = new Model("Fireplace");
        var s = new Sculpt();
        foreach (float side in Sides)
        {
            float middle = side * (open + half) / 2f, wide = (half - open) / 2f;
            s.Box(HearthDark, V(middle, 0.09f, deep / 2f), V(wide + 0.04f, 0.09f, deep / 2f + 0.03f), 0.02f);
            s.Box(Hearth, V(middle, 0.62f, deep / 2f), V(wide, 0.46f, deep / 2f), 0.02f);
            RaisedPanel(s, Hearth.Times(1.1f), V(middle, 0.62f, deep), H(wide - 0.07f, 0.32f));
            Rosette(s, Hearth.Times(1.2f), V(middle, 0.62f, deep + 0.028f), 0.09f, 8);
            s.Box(HearthDark, V(middle, 1.13f, deep / 2f), V(wide + 0.03f, 0.06f, deep / 2f + 0.03f), 0.02f);
        }
        // One long stone over the fire, with the hour it always is.
        s.Box(Hearth.Times(0.94f), V(0f, 1.29f, deep / 2f), V(half, 0.11f, deep / 2f), 0.02f);
        Rosette(s, OldBrass, V(0f, 1.29f, deep), 0.085f, 12);
        s.Box(HearthDark.Times(1.15f), V(0f, high + 0.05f, deep / 2f - 0.02f), V(open + 0.01f, 0.12f, deep / 2f - 0.03f), 0.02f);
        s.Box(HearthDark, V(0f, 1.44f, deep / 2f + 0.03f), V(half + 0.12f, 0.045f, deep / 2f + 0.06f), 0.025f, null, 3);
        // The hood goes up to below the gallery.
        s.Prism(Hearth.Times(0.85f), V(0f, 1.48f, 0.26f), H(half * 0.86f, 0.25f), V(0f, 3.5f, 0.15f), H(half * 0.5f, 0.14f));
        s.Box(HearthDark, V(0f, 3.52f, 0.16f), V(half * 0.5f + 0.06f, 0.05f, 0.18f), 0.02f);

        // Black inside, and a floor of stone that comes out into the room.
        s.Box(Soot, V(0f, high / 2f, 0.05f), V(open + 0.02f, high / 2f, 0.04f), 0.005f, null, 1);
        s.Box(HearthDark.Times(0.8f), V(0f, 0.02f, deep / 2f + 0.22f), V(half * 0.82f, 0.02f, deep / 2f + 0.18f), 0.012f);
        // Two iron dogs hold the logs.
        foreach (float side in Sides)
        {
            s.Tube(Castle.Iron, 0.016f, 8, V(side * 0.34f, 0.13f, 0.12f), V(side * 0.34f, 0.13f, 0.46f));
            s.Tube(Castle.Iron, 0.016f, 8, V(side * 0.34f, 0.04f, 0.46f), V(side * 0.34f, 0.36f, 0.48f));
            Round(s, OldBrass, V(side * 0.34f, 0.35f, 0.48f), Vector3.up, H(0.012f, 0f), H(0.03f, 0.025f), H(0f, 0.06f));
        }
        (Vector3 from, Vector3 to, float thick)[] logs = { (V(-0.5f, 0.19f, 0.2f), V(0.48f, 0.2f, 0.22f), 0.06f), (V(-0.46f, 0.19f, 0.36f), V(0.5f, 0.18f, 0.35f), 0.055f), (V(-0.36f, 0.3f, 0.3f), V(0.4f, 0.29f, 0.25f), 0.05f) };
        foreach ((Vector3 from, Vector3 to, float thick) in logs)
        {
            s.Tube(Log, new[] { from, Vector3.Lerp(from, to, 0.5f) + V(0f, 0.012f, 0.01f), to }, t => thick * (1f + 0.08f * Mathf.Sin(t * 17f)), 10);
            s.Tube(Ember, new[] { Vector3.Lerp(from, to, 0.3f) + V(0f, -thick * 0.4f, 0.01f), Vector3.Lerp(from, to, 0.7f) + V(0f, -thick * 0.4f, 0.01f) }, t => thick * 0.8f, 8);
        }
        for (int i = 0; i < 16; i++) s.Box(i % 3 == 0 ? Ember : Soot.Times(2f), V(-0.42f + i * 0.056f, 0.052f, 0.2f + 0.05f * Mathf.Sin(i * 2.4f)), V(0.032f, 0.02f, 0.03f), 0.01f, Quaternion.Euler(0f, i * 40f, i * 13f), 1);
        // What stands on the shelf.
        Candle(s, V(-1.12f, 1.485f, 0.34f), 0.2f, 0.035f, 3);
        Candle(s, V(-0.98f, 1.485f, 0.3f), 0.13f, 0.03f, 5);
        s.Box(Tan, V(1.02f, 1.505f, 0.34f), V(0.13f, 0.02f, 0.09f), 0.005f, Quaternion.Euler(0f, 12f, 0f));
        s.Box(Bottle, V(1.03f, 1.543f, 0.34f), V(0.12f, 0.018f, 0.085f), 0.005f, Quaternion.Euler(0f, -7f, 0f));
        // The poker, the shovel, and the hook of a third thing that is gone.
        for (int i = 0; i < 2; i++) s.Tube(Castle.Iron, 0.009f, 8, V(1.4f + i * 0.09f, 0.02f, 0.3f + i * 0.04f), V(1.36f + i * 0.09f, 0.78f, 0.06f));
        model.Part("Hearth", null, Vector3.zero, s);

        foreach ((float x, float z, float size) in new[] { (-0.24f, 0.28f, 2.1f), (0.02f, 0.3f, 3f), (0.25f, 0.27f, 2.3f), (-0.1f, 0.22f, 2.4f), (0.14f, 0.36f, 1.7f) })
        {
            var flame = new Sculpt();
            Turned(flame, Castle.Light.Times(0.9f), Vector3.zero, 11, 12, new[] { H(0f, -0.004f), H(0.019f, 0.012f), H(0.027f, 0.04f), H(0.018f, 0.08f), H(0.007f, 0.12f), H(0.0004f, 0.15f) }.Select(p => p * size).ToArray());
            model.Part("Candle", null, V(x, 0.27f, z), flame);
        }
        return model.Save();
    }

    // Low and round, with cups that are still warm.
    public static GameObject LowTable()
    {
        var model = new Model("Low table");
        var s = new Sculpt();
        Turned(s, Lying, V(0f, 0.4f, 0f), 18, 64, H(0f, 0f), H(0.44f, 0.002f), H(0.48f, 0.02f), H(0.47f, 0.038f), H(0.45f, 0.044f));
        Round(s, LyingLight, V(0f, 0.4f, 0f), Vector3.up, H(0.455f, 0.042f), H(0f, 0.043f));
        Round(s, Wood, V(0f, 0.34f, 0f), Vector3.up, H(0.36f, 0f), H(0.38f, 0.01f), H(0.38f, 0.06f));
        for (int i = 0; i < 4; i++) Turned(s, WoodDark, Quaternion.Euler(0f, 45f + i * 90f, 0f) * V(0f, 0f, 0.32f), 22, 16, H(0.02f, 0f), H(0.034f, 0.03f), H(0.02f, 0.07f), H(0.036f, 0.2f), H(0.022f, 0.28f), H(0.034f, 0.36f));
        const float top = 0.4435f;
        void Cup(Vector3 at)
        {
            Round(s, Ivory, at, Vector3.up, H(0.03f, 0f), H(0.068f, 0.01f), H(0.066f, 0.014f), H(0f, 0.006f));
            Round(s, Ivory, at + Vector3.up * 0.008f, Vector3.up, H(0.02f, 0f), H(0.034f, 0.02f), H(0.04f, 0.055f), H(0.036f, 0.055f), H(0.03f, 0.04f), H(0f, 0.04f));
        }
        Cup(V(-0.24f, top, 0.12f));
        Cup(V(0.2f, top, 0.22f));
        Round(s, OldBrass, V(0.05f, top, -0.12f), Vector3.up, H(0.05f, 0f), H(0.09f, 0.03f), H(0.1f, 0.08f), H(0.07f, 0.13f), H(0.035f, 0.15f), H(0.04f, 0.165f), H(0.012f, 0.18f), H(0.016f, 0.2f), H(0f, 0.21f));
        Cord(s, OldBrass, new[] { V(0.14f, top + 0.05f, -0.12f), V(0.19f, top + 0.07f, -0.12f), V(0.21f, top + 0.13f, -0.12f) }, t => 0.017f - 0.008f * t, 9);
        Cord(s, OldBrass, new[] { V(-0.03f, top + 0.12f, -0.12f), V(-0.11f, top + 0.12f, -0.12f), V(-0.1f, top + 0.04f, -0.12f), V(-0.045f, top + 0.03f, -0.12f) }, t => 0.007f, 8);
        model.Part("Table", null, Vector3.zero, s);
        return model.Save();
    }

    // Lies flat and alone: knot by knot in one layer. Long along x.
    public static GameObject HallRug()
    {
        const int across = 60, along = 48;
        const float knot = 0.06f, high = 0.03f;
        var model = new Model("Hall rug");
        var s = new Sculpt();
        float X(int i) => (i - across / 2f) * knot;
        float Z(int k) => (k - along / 2f) * knot;
        Paint Woven(int i, int k)
        {
            int a = Mathf.Min(i, across - 1 - i), b = Mathf.Min(k, along - 1 - k), edge = Mathf.Min(a, b);
            if (edge == 0 || edge == 6) return RugDark;
            if (edge == 1 || edge == 5) return RugGold;
            if (edge < 5) return (i + k) % 4 == edge % 4 ? RugGold.Times(0.85f) : RugRed.Times(0.75f);
            float x = Mathf.Abs(i - (across - 1) / 2f), z = Mathf.Abs(k - (along - 1) / 2f), far = x * 0.72f + z;
            return far < 3f ? RugGold : far < 7f ? RugDark : far < 8.4f ? RugGold : far < 13f ? RugRed.Times(1.15f) : far < 14f ? RugDark : RugRed;
        }
        for (int i = 0; i < across; i++)
            for (int k = 0; k < along; k++)
            {
                // Paler where the chairs do not stand.
                Paint paint = Woven(i, k).Times(0.94f + 0.12f * Mathf.Sin(i * 0.31f + k * 0.17f) * Mathf.Sin(k * 0.23f));
                int first = s.Add(V(X(i), high, Z(k)), Vector3.up, paint);
                s.Add(V(X(i + 1), high, Z(k)), Vector3.up, paint);
                s.Add(V(X(i + 1), high, Z(k + 1)), Vector3.up, paint);
                s.Add(V(X(i), high, Z(k + 1)), Vector3.up, paint);
                s.Triangle(first, first + 1, first + 2);
                s.Triangle(first, first + 2, first + 3);
            }
        // The sides go down to the floor, and at both short ends hangs a fringe.
        foreach (float side in Sides)
        {
            s.Sheet(RugDark.Times(0.8f), (r, c) => (V(Mathf.Lerp(X(0), X(across), r), high * (1f - c), side * Z(along)), V(0f, 0f, side)), 2, 2);
            s.Sheet(RugDark.Times(0.8f), (r, c) => (V(side * X(across), high * (1f - c), Mathf.Lerp(Z(0), Z(along), r)), V(side, 0f, 0f)), 2, 2);
            for (int k = 0; k < along * 2; k++)
            {
                float z = Z(0) + (k + 0.5f) * knot / 2f;
                s.Tube(Paper.Times(0.7f), 0.005f, 4, V(side * (X(across) - 0.004f), 0.016f, z), V(side * (X(across) + 0.07f + 0.012f * Mathf.Sin(k * 2.7f)), 0.013f, z + 0.01f * Mathf.Sin(k * 1.9f)));
            }
        }
        model.Part("Rug", null, Vector3.zero, s);
        return model.Save();
    }

    static void Case(Sculpt s, Paint leather, Vector3 foot, Vector3 half, float turn, bool isStanding)
    {
        Quaternion own = Quaternion.Euler(0f, turn, 0f);
        Vector3 middle = foot + Vector3.up * half.y;
        s.Box(leather, middle, half, 0.03f, own, 2);
        foreach (float side in Sides)
        {
            s.Box(Tan.Times(0.6f), middle + own * V(side * half.x * 0.55f, 0f, 0f), V(0.022f, half.y + 0.006f, half.z + 0.006f), 0.004f, own, 1);
            Round(s, Brass, middle + own * V(side * half.x * 0.55f, half.y * 0.35f, half.z + 0.005f), own * Vector3.forward, H(0.018f, 0f), H(0.014f, 0.008f), H(0f, 0.01f));
        }
        // The handle is on top, or in front of what lies flat.
        Vector3 up = isStanding ? Vector3.up : own * Vector3.forward, at = middle + up * ((isStanding ? half.y : half.z) + 0.002f), right = own * Vector3.right;
        Cord(s, Tan.Times(0.7f), new[] { at - right * 0.08f, at - right * 0.075f + up * 0.03f, at + right * 0.075f + up * 0.03f, at + right * 0.08f }, t => 0.011f, 8);
    }

    // A brass cage on wheels. The cases on it have waited long for their guests.
    public static GameObject LuggageTrolley()
    {
        const float half = 0.62f, deep = 0.34f, deck = 0.24f;
        var model = new Model("Luggage trolley");
        var s = new Sculpt();
        s.Box(LyingDark, V(0f, deck - 0.03f, 0f), V(half, 0.03f, deep), 0.012f);
        s.Box(Ribbon, V(0f, deck + 0.006f, 0f), V(half - 0.04f, 0.006f, deep - 0.04f), 0.004f, null, 1);
        foreach (float x in Sides)
        {
            foreach (float z in Sides)
            {
                Vector3 wheel = V(x * (half - 0.1f), 0.085f, z * (deep - 0.06f));
                Round(s, Ink, wheel + V(0f, 0f, -0.018f), Vector3.forward, H(0f, 0f), H(0.085f, 0f), H(0.085f, 0.036f), H(0f, 0.036f));
                Round(s, Brass, wheel + V(0f, 0f, z * 0.018f), V(0f, 0f, z), H(0.035f, 0f), H(0.028f, 0.012f), H(0f, 0.016f));
                s.Tube(OldBrass, 0.014f, 8, wheel + V(0f, 0f, -z * 0.03f), V(wheel.x, deck - 0.05f, wheel.z - z * 0.03f));
                // Four bars that bow together to one ring.
                Cord(s, Brass, new[] { V(x * (half - 0.04f), deck, z * (deep - 0.04f)), V(x * (half - 0.04f), 1f, z * (deep - 0.04f)), V(x * (half - 0.05f), 1.5f, z * (deep - 0.05f)), V(x * 0.32f, 1.79f, z * 0.16f), V(0f, 1.86f, 0f) }, t => 0.017f, 12);
            }
            s.Tube(Brass, 0.014f, 10, V(x * (half - 0.04f), 1.02f, -deep + 0.04f), V(x * (half - 0.04f), 1.02f, deep - 0.04f));
        }
        Round(s, Brass, V(0f, 1.83f, 0f), Vector3.up, H(0.04f, 0f), H(0.055f, 0.03f), H(0.03f, 0.06f), H(0.04f, 0.09f), H(0f, 0.13f));
        s.Tube(Brass, 0.013f, 10, V(-half + 0.05f, 1.5f, 0f), V(half - 0.05f, 1.5f, 0f));
        float floor = deck + 0.012f;
        Case(s, Bottle, V(-0.12f, floor, 0f), V(0.4f, 0.12f, 0.25f), 2f, false);
        Case(s, Tan, V(-0.16f, floor + 0.241f, 0.01f), V(0.33f, 0.1f, 0.22f), -5f, false);
        Case(s, Navy, V(0.43f, floor, 0.01f), V(0.1f, 0.25f, 0.2f), 0f, true);
        // A hat box on top, tied with a ribbon.
        Round(s, Plum.Times(1.2f), V(-0.2f, floor + 0.442f, 0f), Vector3.up, H(0.15f, 0f), H(0.15f, 0.13f), H(0.158f, 0.132f), H(0.158f, 0.17f), H(0f, 0.172f));
        s.Tube(OldBrass, 0.007f, 6, V(-0.35f, floor + 0.619f, 0f), V(-0.05f, floor + 0.619f, 0f));
        model.Part("Trolley", null, Vector3.zero, s);
        return model.Save();
    }

    // Four curled arms on a pole, a coat, a scarf, and a hat that fits nobody.
    public static GameObject CloakStand()
    {
        var model = new Model("Cloak stand");
        var s = new Sculpt();
        Turned(s, WoodDark, V(0f, 0.12f, 0f), 60, 16, H(0.03f, 0f), H(0.045f, 0.06f), H(0.028f, 0.16f), H(0.026f, 0.8f), H(0.04f, 0.95f), H(0.026f, 1.1f), H(0.024f, 1.6f), H(0.04f, 1.68f), H(0.02f, 1.74f), H(0.03f, 1.79f), H(0f, 1.84f));
        for (int i = 0; i < 4; i++)
        {
            Quaternion turn = Quaternion.Euler(0f, 45f + i * 90f, 0f);
            Cord(s, WoodDark, new[] { turn * V(0f, 0.3f, 0.02f), turn * V(0f, 0.24f, 0.13f), turn * V(0f, 0.08f, 0.24f), turn * V(0f, 0.02f, 0.33f) }, t => 0.022f, 10);
            Cord(s, WoodDark, new[] { turn * V(0f, 1.55f, 0.02f), turn * V(0f, 1.52f, 0.12f), turn * V(0f, 1.6f, 0.2f), turn * V(0f, 1.72f, 0.19f), turn * V(0f, 1.76f, 0.23f) }, t => 0.017f - 0.004f * t, 9);
        }
        // The coat hangs by its collar.
        Vector3 hook = Quaternion.Euler(0f, 45f, 0f) * V(0f, 1.58f, 0.2f);
        Soft(s, CoatCloth, 26, 33, (r, c) =>
        {
            float angle = c * 2f * Mathf.PI, down = 1f - Mathf.Clamp01(r), wide = Mathf.Lerp(0.035f, 0.2f, Mathf.Pow(down, 0.45f)) * (1f + 0.16f * down * Mathf.Sin(angle * 6f + 1f));
            return hook + V(Mathf.Cos(angle) * wide, -down * 1.05f, Mathf.Sin(angle) * wide * 0.62f);
        }, (r, c) => 0.75f + 0.3f * Mathf.Sin(c * 12f * Mathf.PI + 1f) * (1f - r));
        foreach (float side in Sides)
            Cord(s, CoatCloth.Times(0.9f), new[] { hook + V(side * 0.1f, -0.13f, 0.02f), hook + V(side * 0.21f, -0.3f, 0.05f), hook + V(side * 0.24f, -0.52f, 0.06f), hook + V(side * 0.23f, -0.7f, 0.08f) }, t => 0.055f - 0.012f * t, 12);
        Vector3 other = Quaternion.Euler(0f, 225f, 0f) * V(0f, 1.6f, 0.2f);
        foreach (float side in Sides) Cord(s, Scarf, new[] { other, other + V(side * 0.05f, -0.1f, 0f), other + V(side * 0.055f, -0.4f, 0.01f), other + V(side * 0.05f, -0.62f - side * 0.1f, 0f) }, t => 0.032f, 9);
        Vector3 hat = Quaternion.Euler(0f, 135f, 0f) * V(0f, 1.76f, 0.2f);
        Round(s, Felt, hat, V(0.1f, 1f, -0.12f), H(0f, 0f), H(0.17f, 0.004f), H(0.175f, 0.014f), H(0.105f, 0.02f), H(0.1f, 0.12f), H(0.085f, 0.145f), H(0f, 0.13f));
        model.Part("Stand", null, Vector3.zero, s);
        return model.Save();
    }

    // Half of it has given up. The other half has not been told.
    public static GameObject TiredPlant()
    {
        var model = new Model("Tired plant");
        var s = new Sculpt();
        Round(s, Clay, Vector3.zero, Vector3.up, H(0.15f, 0f), H(0.17f, 0.02f), H(0.14f, 0.05f), H(0.2f, 0.26f), H(0.23f, 0.36f), H(0.25f, 0.37f), H(0.25f, 0.42f), H(0.215f, 0.42f), H(0.21f, 0.38f));
        Round(s, Earth, V(0f, 0.36f, 0f), Vector3.up, H(0.215f, 0f), H(0f, 0.03f));
        void Blade(Paint paint, Vector3[] line, float wide)
        {
            Vector3[] path = Curve(line, 4);
            Vector3 aside = Vector3.Cross(path[path.Length - 1] - path[0], Vector3.up).normalized;
            int first = s.Count;
            for (int i = 0; i < path.Length; i++)
            {
                float t = i / (path.Length - 1f), half = wide * Mathf.Sin(Mathf.PI * Mathf.Clamp(t * 0.94f + 0.05f, 0f, 1f));
                Vector3 along = (path[Mathf.Min(i + 1, path.Length - 1)] - path[Mathf.Max(i - 1, 0)]).normalized, up = Vector3.Cross(aside, along).normalized;
                Paint own = paint.Times(0.8f + 0.35f * t);
                s.Add(path[i] - aside * half + up * half * 0.35f, up, own);
                s.Add(path[i], up, own.Times(0.8f));
                s.Add(path[i] + aside * half + up * half * 0.35f, up, own);
            }
            for (int i = 0; i < path.Length - 1; i++)
                for (int k = 0; k < 2; k++)
                {
                    int a = first + i * 3 + k;
                    s.BothSides(a, a + 3, a + 4);
                    s.BothSides(a, a + 4, a + 1);
                }
        }
        for (int i = 0; i < 13; i++)
        {
            Quaternion turn = Quaternion.Euler(0f, i * 137.5f, 0f);
            // The green ones still stand, the brown ones hang over the edge.
            bool isAlive = i % 5 < 2;
            float reach = 0.2f + 0.035f * (i * 3 % 5), high = isAlive ? 0.75f + 0.06f * (i % 4) : 0.42f + 0.05f * (i % 4), end = isAlive ? high * 0.86f : -0.14f - 0.04f * (i % 3);
            Blade(isAlive ? Leafy : i % 2 == 0 ? Withered : Dead, new[] { turn * V(0f, 0f, 0.03f) + V(0f, 0.38f, 0f), turn * V(0f, high * 0.65f, reach * 0.35f) + V(0f, 0.38f, 0f), turn * V(0f, high, reach * 0.75f) + V(0f, 0.38f, 0f), turn * V(0f, end, reach * 1.15f) + V(0f, 0.38f, 0f) }, 0.036f);
        }
        // And some already lie on the floor.
        for (int i = 0; i < 6; i++)
        {
            Vector3 at = Quaternion.Euler(0f, i * 71f, 0f) * V(0f, 0.014f, 0.26f + 0.02f * (i % 3)), on = Quaternion.Euler(0f, i * 71f + 60f, 0f) * V(0f, 0f, 0.11f);
            Blade(Dead, new[] { at, at + on * 0.5f + V(0f, 0.012f, 0f), at + on }, 0.022f);
        }
        model.Part("Plant", null, Vector3.zero, s);
        return model.Save();
    }

    // The little sister of the floor lamp.
    public static GameObject TableLamp()
    {
        var model = new Model("Table lamp");
        var s = new Sculpt();
        Turned(s, Brass, Vector3.zero, 26, 26, H(0.085f, 0f), H(0.088f, 0.012f), H(0.05f, 0.03f), H(0.02f, 0.06f), H(0.045f, 0.13f), H(0.05f, 0.18f), H(0.016f, 0.24f), H(0.012f, 0.34f));
        Vector3 Cloth(float t, float c, float inset)
        {
            float angle = c * 2f * Mathf.PI, radius = Mathf.Lerp(0.155f, 0.09f, t) + 0.004f * Mathf.Cos(angle * 16f) - inset;
            return V(0f, 0.46f, 0f) + Quaternion.Euler(-4f, 0f, 3f) * V(Mathf.Cos(angle) * radius, (t - 1f) * 0.2f, Mathf.Sin(angle) * radius);
        }
        Soft(s, Shade, 7, 97, (r, c) => Cloth(r, c, 0f), (r, c) => Mathf.Lerp(1f, 0.6f, r) * (0.9f + 0.1f * Mathf.Cos(c * 32f * Mathf.PI)));
        Soft(s, Shade, 4, 49, (r, c) => Cloth(1f - r, c, 0.012f), (r, c) => 1.1f);
        Round(s, Bulb, V(0f, 0.32f, 0f), Vector3.up, H(0.012f, 0f), H(0.03f, 0.03f), H(0.028f, 0.06f), H(0f, 0.08f));
        model.Part("Lamp", null, Vector3.zero, s);
        return model.Save();
    }
}
