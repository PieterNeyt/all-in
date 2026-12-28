using UnityEngine;
using static WoodsLandBark;

// The wall of trunks with a hole in the shape of every friend, and the passage behind it that gets narrower. Origins on the ground, z along the way in.
public static class WoodsLandWall
{
    public const string Side = "Woods wall side", SideFace = "Woods wall side face", Roof = "Woods wall roof", Outer = "Woods wall outer";
    public static string Hole(Speaker who) => "Woods hole " + who;
    // How far the wall itself goes along z; behind it are only the sides. The passage is this wide at the front and at its end.
    public const float Thick = 1f, WideFirst = 1.06f, WideLast = 0.82f, OuterWide = 11f;
    // As wide as the solid of it is everywhere: the big one is 0.68.
    public const float Passes = 0.8f;
    const float Wide = WoodsMap.HolesApart, High = 3.5f, Long = WoodsMap.HolesTo - WoodsMap.HolesFrom;

    static readonly Color Raw = Flesh.Of("#4a0c08"), Deepest = Flesh.Of("#0b0202");
    static readonly Paint Trunk = Paint.Of("#372a24", 0.55f).With(Pattern.Wood, "#0d0706", 0.5f);

    // Nobody has the same shape: as tall as Physique, as wide as People.
    static readonly (Speaker who, float tall, float wide)[] Bodies = { (Speaker.Driver, 1.62f, 1.4f), (Speaker.Nerd, 1.97f, 0.84f), (Speaker.Tourist, 1.47f, 0.9f), (Speaker.Bro, 1.77f, 1.5f) };

    public static void All()
    {
        foreach ((Speaker who, float tall, float wide) in Bodies) Front(Hole(who), (int)who + 1, Ovals(tall, wide));
        SideModel(Side, false);
        SideModel(SideFace, true);
        RoofModel();
        OuterModel();
    }

    // Somebody who stands with his arms a little off his body: middle, half sizes and lean in degrees of every oval.
    static (Vector2 at, Vector2 half, float lean)[] Ovals(float tall, float wide)
    {
        float across = Mathf.Lerp(1f, wide, 0.75f), thick = Mathf.Lerp(1f, wide, 0.6f), hip = tall * 0.5f, shoulder = tall - 0.34f;
        return new[]
        {
            (V2(0f, tall - 0.13f), V2(0.115f, 0.15f), 0f), (V2(0f, tall - 0.29f), V2(0.07f, 0.12f), 0f), (V2(0f, shoulder - 0.03f), V2(0.23f * across, 0.1f), 0f),
            (V2(0f, (shoulder + hip) / 2f), V2(0.19f * across, (shoulder - hip) * 0.62f), 0f), (V2(0f, hip), V2(0.17f * across, 0.15f), 0f), (V2(0f, hip * 0.45f), V2(0.08f * across, hip * 0.6f), 0f),
            (V2(-0.115f * across, hip * 0.5f), V2(0.088f * thick, hip * 0.6f), -4f), (V2(0.115f * across, hip * 0.5f), V2(0.088f * thick, hip * 0.6f), 4f),
            (V2(-0.13f * across - 0.06f, 0.05f), V2(0.13f, 0.075f), 0f), (V2(0.13f * across + 0.06f, 0.05f), V2(0.13f, 0.075f), 0f),
            (V2(-0.31f * across, (shoulder + hip) / 2f - 0.03f), V2(0.058f * thick, 0.34f), -13f), (V2(0.31f * across, (shoulder + hip) / 2f - 0.03f), V2(0.058f * thick, 0.34f), 13f),
            (V2(-0.38f * across, hip - 0.06f), V2(0.06f, 0.1f), -8f), (V2(0.38f * across, hip - 0.06f), V2(0.06f, 0.1f), 8f),
        };
    }

    static Vector2 V2(float x, float y) => new Vector2(x, y);

    // Below 1 is inside the shape.
    static float Inside((Vector2 at, Vector2 half, float lean)[] ovals, Vector3 p)
    {
        float least = 9f;
        foreach ((Vector2 at, Vector2 half, float lean) in ovals)
        {
            float turn = -lean * Mathf.Deg2Rad, x = p.x - at.x, y = p.y - at.y;
            least = Mathf.Min(least, V2((x * Mathf.Cos(turn) - y * Mathf.Sin(turn)) / half.x, (x * Mathf.Sin(turn) + y * Mathf.Cos(turn)) / half.y).magnitude);
        }
        return least;
    }

    // Trunks that grew into each other, one place wide.
    static void Front(string name, int seed, (Vector2 at, Vector2 half, float lean)[] ovals)
    {
        var random = new System.Random(seed * 13);
        float R(float a, float b) => Mathf.Lerp(a, b, (float)random.NextDouble());
        var model = new Model(name);
        var wall = new Volume();
        for (int i = 0; i < 4; i++)
        {
            float x = Mathf.Lerp(-0.6f, 0.6f, i / 3f), low = R(0.26f, 0.34f);
            wall.Limb(V(x + R(-0.05f, 0.05f), -0.1f, Thick / 2f + R(-0.12f, 0.12f)), V(x + R(-0.06f, 0.06f), High, Thick / 2f + R(-0.12f, 0.12f)), low, low * 0.86f, 0.07f);
        }
        wall.Block(V(0f, High / 2f, Thick / 2f + 0.05f), V(Wide / 2f, High / 2f, 0.22f), 0.05f, 0.08f);
        // So deep that every oval is a tunnel.
        foreach ((Vector2 at, Vector2 half, float lean) in ovals) wall.CarveBall(V(at.x, at.y, Thick / 2f), V(half.x, half.y, 9f), 0.03f, Quaternion.Euler(0f, 0f, lean));
        float seam = seed * 3.7f;
        // The bark goes around the hole, as it does around a branch that was sawn off.
        float Crack(Vector3 p) => Mathf.Pow(1f - Mathf.Abs(2f * Flesh.Noise(V(p.x * 8f + 1.4f * Flesh.Bell(Inside(ovals, p) - 1f, 0.8f) * Mathf.Sign(p.x) + seam, p.y * 1.1f, p.z * 7f), 1f) - 1f), 4f);
        wall.Fold(p =>
        {
            float swollen = Flesh.Bell(Inside(ovals, p) - 1.12f, 0.2f) * Flesh.Step(0.42f, 0.2f, p.z);
            return 0.05f * Crack(p) + 0.012f * Flesh.Noise(p, 11f) - 0.055f * swollen;
        });
        wall.Cut(V(Wide / 2f + 0.03f, 0f, 0f), Vector3.right).Cut(V(-Wide / 2f - 0.03f, 0f, 0f), Vector3.left).Cut(V(0f, -0.05f, 0f), Vector3.down);
        var s = new Sculpt();
        wall.Skin(s, Trunk, 0.042f);
        s.Shade(0, (p, n, c) =>
        {
            Color bark = c * Mathf.Lerp(1.2f, 0.25f, Crack(p)) * (0.7f + 0.6f * Flesh.Noise(p, 1.6f));
            // The edge is flesh, and it gets dark on the way in.
            float edge = Inside(ovals, p) + 0.35f * (Flesh.Noise(p, 13f) - 0.5f), wet = Mathf.Max(Flesh.Step(1.35f, 1.06f, edge), Flesh.Step(0.25f, 0.4f, p.z) * Flesh.Step(1.6f, 1.3f, edge));
            return Color.Lerp(bark, Color.Lerp(Raw * (0.55f + 0.9f * Flesh.Noise(p, 31f)), Deepest, Flesh.Step(0.3f, 0.85f, p.z)), wet);
        });
        model.Part("Wall", null, Vector3.zero, s);
        Tops(model, random);
        model.Save();
    }

    // What stands above the wall: the same trunks, on to the sky.
    static void Tops(Model model, System.Random random)
    {
        float R(float a, float b) => Mathf.Lerp(a, b, (float)random.NextDouble());
        var tops = new Sculpt();
        for (int i = 0; i < 3; i++)
        {
            float x = Wide * ((i + 0.5f) / 3f - 0.5f), tall = R(9f, 13f), leanX = R(-0.8f, 0.8f), leanZ = R(-0.9f, 0.5f), thick = R(0.3f, 0.42f), own = R(0f, 9f);
            Vector3 At(float t) => V(x + leanX * t * t, Mathf.Lerp(High - 0.6f, tall, t), Thick / 2f + leanZ * t);
            Stem(tops, Bark, At, t => thick * Mathf.Lerp(1f, 0.2f, t), 16, 12, own, 0.04f, 0f, (0.25f, 0.2f), (0.6f, 0.25f));
            for (int k = 0; k < 3; k++) WoodsLandTrees.FarArm(tops, random, At(0.4f + 0.22f * k), V(R(-1f, 1f), 0f, R(-1f, 1f)).normalized, R(1.2f, 2.2f), 0.07f);
        }
        model.Part("Tops", null, Vector3.zero, tops);
    }

    // Half of what stands between two passages, in metres, at this distance behind the front.
    public static float HalfAt(float z) => (Wide - Mathf.Lerp(WideFirst, WideLast, z / Long)) / 2f;

    // Between two passages, the origin at the front: thin trunks with slits to see each other through.
    static void SideModel(string name, bool hasFace)
    {
        var random = new System.Random(hasFace ? 88 : 87);
        float R(float a, float b) => Mathf.Lerp(a, b, (float)random.NextDouble());
        var model = new Model(name);
        var s = new Sculpt();
        const int Count = 12;
        for (int i = 0; i < Count; i++)
        {
            // Two rows, each trunk before the slit of the other row.
            float side = i % 2 * 2f - 1f, z = Mathf.Lerp(Thick + 0.1f, Long - 0.1f, i / (Count - 1f)), half = HalfAt(z), thick = Mathf.Min(R(0.17f, 0.2f), half), own = R(0f, 9f), bend = R(0.01f, 0.03f), x = side * (half - thick);
            Vector3 At(float t) => V(x + bend * Mathf.Sin(t * 5f + own) - side * 0.04f * t, -0.15f + 3.1f * t, z + 0.05f * Mathf.Sin(t * 3f + own));
            Stem(s, Trunk, At, t => thick * (1f + 0.25f * Mathf.Exp(-t * 9f)), 34, 22, own, 0.022f, 0f, (R(0.3f, 0.7f), 0.12f));
        }
        model.Part("Trunks", null, Vector3.zero, s);
        if (hasFace)
        {
            // Nearer than anybody wants, at the height of a small one and of a tall one.
            WoodsLandFace.Put(model, null, V(HalfAt(4.1f) - 0.02f, 1.5f, 4.1f), Quaternion.Euler(0f, 78f, 5f), 1, false, 1.05f);
            WoodsLandFace.Put(model, null, V(0.02f - HalfAt(5.1f), 1.32f, 5.1f), Quaternion.Euler(0f, -82f, -8f), 2, false, 1.1f);
            model.Part("Hand", null, V(HalfAt(2.6f) - 0.12f, 1.12f, 2.66f), WoodsLandGuests.LongHand(77), Quaternion.Euler(8f, 62f, 70f));
        }
        model.Save();
    }

    // Roots over all the passages, wide enough for four.
    static void RoofModel()
    {
        var random = new System.Random(91);
        float R(float a, float b) => Mathf.Lerp(a, b, (float)random.NextDouble());
        var model = new Model(Roof);
        var s = new Sculpt();
        const float Half = 3.6f;
        for (int i = 0; i < 17; i++)
        {
            float z = Mathf.Lerp(Thick - 0.1f, Long - 0.2f, i / 16f), own = R(0f, 9f), thick = R(0.13f, 0.23f), high = R(2.3f, 2.6f);
            Stem(s, Root, t => V(Mathf.Lerp(-Half, Half, t), high + 0.12f * Mathf.Sin(t * 11f + own), z + 0.2f * Mathf.Sin(t * 7f + own * 2f)), t => thick * (1f + 0.2f * Mathf.Sin(t * 13f + own)), 24, 8, own, 0.02f, 0f);
        }
        // Loose ends hang down to the hair.
        for (int i = 0; i < 26; i++)
        {
            Vector3 from = V(R(-Half, Half), 2.4f, R(Thick, Long)), end = from + V(R(-0.15f, 0.15f), -R(0.1f, 0.35f), R(-0.15f, 0.15f));
            Stick(s, Twig, new[] { from, Vector3.Lerp(from, end, 0.5f) + V(R(-0.05f, 0.05f), 0f, R(-0.05f, 0.05f)), end }, 0.016f, 4);
        }
        model.Spread("Roots", null, Vector3.zero, s);
        model.Save();
    }

    // Beside the last passage on, along +x from 0: too close together for anybody.
    static void OuterModel()
    {
        var random = new System.Random(95);
        float R(float a, float b) => Mathf.Lerp(a, b, (float)random.NextDouble());
        var model = new Model(Outer);
        var s = new Sculpt();
        for (float x = 0.25f; x < OuterWide;)
        {
            float wide = R(0.36f, 0.62f), own = R(0f, 9f), tall = R(8f, 13f), leanX = R(-0.6f, 0.6f), leanZ = R(-0.8f, 0.6f), foot = x + wide * 0.4f, z = Thick / 2f + R(-0.2f, 0.25f);
            Stem(s, Bark, t => V(foot + leanX * t * t, -0.2f + tall * t, z + leanZ * t), t => wide * (Mathf.Lerp(1f, 0.22f, t) + 0.25f * Mathf.Exp(-t * 18f)), 24, 16, own, 0.05f, 0f, (0.3f, 0.15f), (0.6f, 0.2f));
            x += wide * 1.62f;
        }
        model.Spread("Trunks", null, Vector3.zero, s);
        var tops = new Sculpt();
        for (int i = 0; i < 9; i++) WoodsLandTrees.FarArm(tops, random, V(0.6f + i * 1.2f, R(4f, 8f), Thick / 2f), V(R(-1f, 1f), 0f, R(-1f, 0.4f)).normalized, R(1.6f, 2.8f), 0.08f);
        model.Part("Branches", null, Vector3.zero, tops);
        model.Save();
    }
}
