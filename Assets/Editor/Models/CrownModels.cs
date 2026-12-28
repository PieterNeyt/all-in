using System.Linq;
using UnityEngine;

// The crown that has to be polished, its stand and its cloth, and the stand for a trumpet.
public static class CrownModels
{
    public const string Crown = "Dull crown", Stand = "Crown stand", Cloth = "Polish cloth", Behind = "Crown reflection", TrumpetStand = "Trumpet stand";
    // Where the crown stands and where the trumpet lies, above the floor.
    public const float SeatHigh = 1.06f, ForkHigh = 1.2f;

    const float Radius = CrownChore.Radius, Piece = 360f / CrownChore.Pieces;

    static readonly Paint Gold = Paint.Of("#e0ac48", 0.8f, 0.9f), Edge = Paint.Of("#c08a34", 0.7f, 0.85f), Soot = Paint.Of("#16110d", 0.14f).With(Pattern.Metal, "#2c2118", 0.4f), Iron = Paint.Of("#26262a", 0.4f, 0.6f).With(Pattern.Metal, "#121216", 0.5f), Linen = Paint.Of("#a89c84", 0.08f).With(Pattern.Cloth, "#7a6c54", 0.25f), Pearl = Paint.Of("#e8e2d4", 0.85f);
    static readonly Paint[] Jewels = { Paint.Of("#9c1626", 0.95f, 0.2f), Paint.Of("#1c3f9c", 0.95f, 0.2f), Paint.Of("#1b7a48", 0.95f, 0.2f), Paint.Of("#7a3a9c", 0.95f, 0.2f) };

    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
    static Vector2 H(float x, float y) => new Vector2(x, y);
    static Quaternion Around(float degrees) => Quaternion.Euler(0f, degrees, 0f);
    static void Orb(Sculpt s, Paint paint, Vector3 at, float r, int sides) => ThroneThings.Orb(s, paint, at, r, sides);

    public static GameObject[] All() => new[] { CrownModel(), StandModel(), ClothModel(), BehindModel(), TrumpetStandModel() };

    // Origin in the middle of its underside. The first piece looks along z, and seen from above they go around with the clock.
    static GameObject CrownModel()
    {
        var model = new Model(Crown);
        var s = new Sculpt();
        s.Lathe(Gold, Vector3.zero, Vector3.up, 56, H(Radius - 0.008f, 0f), H(Radius + 0.004f, 0f), H(Radius + 0.007f, 0.006f), H(Radius + 0.004f, 0.013f), H(Radius, 0.016f), H(Radius, 0.052f), H(Radius + 0.004f, 0.055f), H(Radius + 0.006f, 0.061f), H(Radius + 0.003f, 0.067f), H(Radius - 0.006f, 0.067f), H(Radius - 0.008f, 0f));
        // The cap that shows inside it.
        s.Lathe(ThroneThings.Velvet, Vector3.zero, Vector3.up, 32, H(Radius - 0.009f, 0.03f), H(Radius - 0.012f, 0.062f), H(Radius * 0.8f, 0.092f), H(Radius * 0.45f, 0.107f), H(0.0005f, 0.11f));
        for (int i = 0; i < 40; i++) Orb(s, Pearl, Around(i * 9f) * V(0f, 0.0095f, Radius + 0.006f), 0.0042f, 6);
        for (int i = 0; i < CrownChore.Pieces; i++)
        {
            Quaternion turn = Around(i * Piece), half = Around((i + 0.5f) * Piece);
            Stone(s, Jewels[i % Jewels.Length], turn, 0.034f, i % 2 == 0 ? 0.0125f : 0.0095f);
            Lily(s, Gold, turn, 0f, 1f);
            // Between two lilies a point with a pearl.
            s.Prism(Gold, half * V(0f, 0.062f, Radius - 0.001f), H(0.011f, 0.0032f), half * V(0f, 0.087f, Radius + 0.003f), H(0.003f, 0.002f), half);
            Orb(s, Pearl, half * V(0f, 0.093f, Radius + 0.003f), 0.0072f, 10);
        }
        model.Part("Gold", null, Vector3.zero, s);
        for (int i = 0; i < CrownChore.Pieces; i++) model.Part("Grime " + (i + 1), null, Around(i * Piece) * V(0f, 0.034f, Radius), Grime(i), Around(i * Piece));
        return model.Save();
    }

    // Cut with a flat face, in a golden seat.
    static void Stone(Sculpt s, Paint paint, Quaternion turn, float high, float r)
    {
        Vector3 at = turn * V(0f, high, Radius - 0.001f), way = turn * Vector3.forward;
        s.Lathe(Edge, at, way, 12, H(r + 0.004f, 0f), H(r + 0.004f, 0.003f), H(r, 0.0045f));
        s.Lathe(paint, at, way, 8, H(r, 0.003f), H(r * 0.92f, 0.0055f), H(r * 0.6f, 0.0085f), H(0.0004f, 0.0086f));
    }

    // A lily on the band, bent outwards a little: three leaves and the ring that holds them.
    static void Lily(Sculpt s, Paint paint, Quaternion turn, float off, float size)
    {
        Vector3 P(float x, float y, float d) => turn * V(x * size, 0.062f + y * size, Radius + 0.001f + d + off + y * 0.12f);
        void Leaf(params Vector3[] line) => s.Tube(paint, line, t => (0.0016f + 0.0074f * Mathf.Sin(Mathf.Pow(t, 0.75f) * Mathf.PI)) * size, 8);
        Leaf(P(0f, 0f, 0f), P(0f, 0.022f, 0f), P(0f, 0.042f, 0.001f), P(0f, 0.062f, 0.003f));
        foreach (float x in new[] { -1f, 1f }) Leaf(P(x * 0.004f, 0.002f, 0f), P(x * 0.014f, 0.02f, 0f), P(x * 0.024f, 0.036f, 0.002f), P(x * 0.031f, 0.03f, 0.004f), P(x * 0.029f, 0.021f, 0.004f));
        s.Tube(paint, 0.0034f * size, 6, P(-0.011f, 0.013f, 0.003f), P(0f, 0.0145f, 0.006f), P(0.011f, 0.013f, 0.003f));
    }

    // Years of candles: an uneven crust over the band and over the lily. Origin in the middle of its piece of the band.
    static Sculpt Grime(int number)
    {
        var s = new Sculpt();
        Vector3 origin = V(0f, 0.034f, Radius);
        var chance = new System.Random(40 + number);
        float R(float a, float b) => Mathf.Lerp(a, b, (float)chance.NextDouble());
        const int columns = 23, rows = 9;
        float[] low = Enumerable.Range(0, columns).Select(_ => R(-0.004f, 0.006f)).ToArray(), high = Enumerable.Range(0, columns).Select(_ => R(0.056f, 0.07f)).ToArray();
        s.Sheet(Soot, (r, c) =>
        {
            int k = Mathf.RoundToInt(c * (columns - 1));
            Vector3 way = Around(Mathf.Lerp(-Piece / 2f - 0.5f, Piece / 2f + 0.5f, c)) * Vector3.forward;
            float y = Mathf.Lerp(low[k], high[k], r), bulge = 0.0065f * Mathf.Clamp01(2f - V(way.x * Radius, y - 0.034f, 0f).magnitude / 0.013f);
            return (way * (Radius + 0.0078f + bulge + 0.0008f * Mathf.Sin(k * 3.1f + r * 9f)) + Vector3.up * y, way);
        }, rows, columns);
        Lily(s, Soot, Quaternion.identity, 0.0012f, 1.12f);
        s.Move(0, -origin, Quaternion.identity, 1f);
        return s;
    }

    // Gerald as a crown shows him that hangs before you: his shoulders, his head and two eyes, bent around the band. Origin in the middle of the crown.
    static GameObject BehindModel()
    {
        var model = new Model(Behind);
        var s = new Sculpt();
        Paint dark = Paint.Of("#120c08", 0.1f), eye = Paint.Of("#d8c48a", 0.6f, 0f, 0.8f);
        Vector3 On(float x, float y, float d) => Around(x / Radius * Mathf.Rad2Deg) * V(0f, y, Radius + 0.0072f + d);
        (float half, float high)[] rows = { (0.024f, 0.004f), (0.025f, 0.02f), (0.019f, 0.029f), (0.007f, 0.032f), (0.0065f, 0.035f), (0.0115f, 0.04f), (0.0115f, 0.05f), (0.006f, 0.057f) };
        s.Sheet(dark, (r, c) =>
        {
            (float half, float high) = rows[Mathf.RoundToInt(r * (rows.Length - 1))];
            float x = (c * 2f - 1f) * half;
            return (On(x, high, 0f), Around(x / Radius * Mathf.Rad2Deg) * Vector3.forward);
        }, rows.Length, 3);
        foreach (float x in new[] { -0.0045f, 0.0045f }) s.Lathe(eye, On(x, 0.0455f, 0.0002f), Vector3.forward, 5, H(0.0013f, 0f), H(0f, 0.0003f));
        model.Part("Shadow", null, Vector3.zero, s);
        return model.Save();
    }

    // Turned walnut on three feet, with a cushion that is pressed in.
    static GameObject StandModel()
    {
        var model = new Model(Stand);
        var s = new Sculpt();
        Paint wood = ThroneThings.Wood;
        s.Lathe(wood, V(0f, 0.09f, 0f), Vector3.up, 28, H(0.0005f, 0f), H(0.07f, 0.002f), H(0.085f, 0.03f), H(0.06f, 0.06f), H(0.035f, 0.1f), H(0.045f, 0.16f), H(0.06f, 0.26f), H(0.052f, 0.36f), H(0.03f, 0.44f), H(0.036f, 0.47f), H(0.026f, 0.5f), H(0.03f, 0.68f), H(0.05f, 0.74f), H(0.11f, 0.785f), H(0.18f, 0.8f), H(0.19f, 0.815f), H(0.18f, 0.835f), H(0.0005f, 0.836f));
        for (int i = 0; i < 3; i++)
        {
            Quaternion turn = Around(60f + i * 120f);
            s.Tube(wood, new[] { turn * V(0f, 0.17f, 0.05f), turn * V(0f, 0.2f, 0.12f), turn * V(0f, 0.13f, 0.2f), turn * V(0f, 0.045f, 0.23f), turn * V(0f, 0.03f, 0.28f) }, t => Mathf.Lerp(0.03f, 0.022f, t), 10);
            Orb(s, Edge, turn * V(0f, 0.028f, 0.285f), 0.028f, 12);
        }
        foreach ((float high, float r) in new[] { (0.35f, 0.06f), (0.55f, 0.034f), (0.765f, 0.03f) }) s.Lathe(Edge, V(0f, high, 0f), Vector3.up, 24, H(r - 0.004f, 0f), H(r + 0.005f, 0.006f), H(r - 0.004f, 0.012f));
        model.Part("Foot", null, Vector3.zero, s);
        var cushion = new Sculpt();
        const float half = 0.165f, thick = 0.058f, middle = SeatHigh - 0.05f;
        foreach (float side in new[] { 1f, -1f })
            cushion.Sheet(ThroneThings.Velvet, (r, c) =>
            {
                float x = (c * 2f - 1f) * side, z = r * 2f - 1f, full = Mathf.Pow(Mathf.Max(0f, (1f - x * x * x * x) * (1f - z * z * z * z)), 0.45f);
                float pressed = side > 0f ? 0.008f * Mathf.Exp(-(x * x + z * z) * 2.2f) : 0f, pull = 1f - 0.06f * (1f - Mathf.Abs(x)) * Mathf.Abs(z) - 0.06f * (1f - Mathf.Abs(z)) * Mathf.Abs(x);
                return (V(x * half * pull, middle + side * thick * full - pressed, z * half * pull), V(x * 0.7f, side, z * 0.7f).normalized);
            }, 13, 13);
        foreach (float x in new[] { -1f, 1f })
            foreach (float z in new[] { -1f, 1f })
            {
                Vector3 at = V(x * half * 0.98f, middle, z * half * 0.98f), way = V(x, 0f, z).normalized;
                Orb(cushion, Edge, at + way * 0.008f, 0.011f, 10);
                cushion.Lathe(Edge, at + way * 0.014f + Vector3.down * 0.006f, Vector3.down + way * 0.25f, 10, H(0.004f, 0f), H(0.009f, 0.012f), H(0.0125f, 0.06f), H(0.0005f, 0.058f));
            }
        model.Part("Cushion", null, Vector3.zero, cushion);
        return model.Save();
    }

    // Folded over the fingers; z comes out of its back, to the hand.
    static GameObject ClothModel()
    {
        var model = new Model(Cloth);
        var s = new Sculpt();
        foreach (float side in new[] { 1f, -1f })
            s.Sheet(side > 0f ? Linen : Linen.Times(0.75f), (r, c) =>
            {
                // Turned over for its back, so that both sides look outwards.
                float x = (c * 2f - 1f) * -side, y = r * 2f - 1f, fold = 0.0028f * Mathf.Sin(x * 7f + y * 2f) + 0.002f * Mathf.Sin(y * 9f - x * 3f);
                return (V(x * (0.062f + 0.006f * Mathf.Sin(y * 5f)), y * (0.055f + 0.006f * Mathf.Sin(x * 4f)), fold + 0.004f + 0.0055f * (x * x + y * y) + side * 0.0012f), V(0.1f * Mathf.Cos(x * 7f), 0.1f * Mathf.Cos(y * 9f), side).normalized);
            }, 13, 13);
        model.Part("Cloth", null, Vector3.zero, s);
        return model.Save();
    }

    // Wrought iron with a fork; the trumpet looks along z.
    static GameObject TrumpetStandModel()
    {
        var model = new Model(TrumpetStand);
        var s = new Sculpt();
        s.Tube(Iron, 0.013f, 12, V(0f, 0.12f, 0f), V(0f, ForkHigh - 0.08f, 0f));
        for (int i = 0; i < 3; i++)
        {
            Quaternion turn = Around(i * 120f);
            s.Tube(Iron, new[] { turn * V(0f, 0.32f, 0.008f), turn * V(0f, 0.24f, 0.09f), turn * V(0f, 0.09f, 0.17f), turn * V(0f, 0.018f, 0.25f), turn * V(0f, 0.018f, 0.29f), turn * V(0f, 0.04f, 0.305f), turn * V(0f, 0.052f, 0.29f) }, t => Mathf.Lerp(0.012f, 0.008f, t), 8);
        }
        foreach ((float high, float r) in new[] { (0.3f, 0.03f), (0.72f, 0.024f) }) s.Lathe(Edge, V(0f, high, 0f), Vector3.up, 16, H(0.013f, 0f), H(r * 0.87f, 0.008f), H(r, 0.02f), H(r * 0.87f, 0.032f), H(0.013f, 0.04f));
        s.Tube(Iron, 0.0095f, 8, V(-0.05f, ForkHigh + 0.05f, 0f), V(-0.046f, ForkHigh - 0.02f, 0f), V(-0.03f, ForkHigh - 0.065f, 0f), V(0f, ForkHigh - 0.08f, 0f), V(0.03f, ForkHigh - 0.065f, 0f), V(0.046f, ForkHigh - 0.02f, 0f), V(0.05f, ForkHigh + 0.05f, 0f));
        foreach (float x in new[] { -1f, 1f }) Orb(s, Edge, V(x * 0.05f, ForkHigh + 0.055f, 0f), 0.013f, 10);
        model.Part("Stand", null, Vector3.zero, s);
        return model.Save();
    }
}
