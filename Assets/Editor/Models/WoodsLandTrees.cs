using System;
using UnityEngine;
using static WoodsLandBark;

// The trees that only stand there. Origin on the ground in the middle of the stem.
public static class WoodsLandTrees
{
    public static readonly string[] Great = { "Woods great tree 1", "Woods great tree 2", "Woods great tree 3" }, Thin = { "Woods thin tree 1", "Woods thin tree 2" }, Thickets = { "Woods thicket 1", "Woods thicket 2" };
    // The light version of a tree, for where the mist already took the bark.
    public static string Far(string name) => name + " far";
    // Of the stem at the height of a player, for its collider.
    public static readonly float[] GreatWide = { 0.62f, 0.85f, 0.5f };
    // The tallest of them.
    public const float GreatTall = 17f;
    public const float ThinWide = 0.24f, ThicketWide = 4f;

    public static void All()
    {
        for (int i = 0; i < Great.Length; i++) Tree(Great[i], Shapes[i], 7 + i);
        Slender(Thin[0], 31, V(0.7f, 0f, 0.3f));
        Slender(Thin[1], 32, V(-1.1f, 0f, 0.5f));
        Thicket(Thickets[0], 41);
        Thicket(Thickets[1], 42);
    }

    const float Low = -0.35f, Cut = 3.4f;

    // One great tree: how it leans, and how wide it is at every height.
    readonly struct Shape
    {
        public readonly int Seed;
        public readonly float Wide, Tall;
        readonly Vector3 lean;
        public Shape(int seed, float wide, float tall, Vector3 lean) => (Seed, Wide, Tall, this.lean) = (seed, wide, tall, lean);

        // It grew crooked, like a back.
        public Vector3 At(float h) => lean * Mathf.Pow(Mathf.Max(0f, h) / Tall, 1.6f) + V(0.16f * Mathf.Sin(h * 0.7f + Seed), 0f, 0.13f * Mathf.Sin(h * 0.55f + Seed * 2f)) * Mathf.Min(1f, h * 0.4f) + Vector3.up * h;
        public float Round(float h) => Wide * (Mathf.Lerp(1f, 0.16f, Mathf.Pow(Mathf.Clamp01(h / Tall), 0.85f)) + 0.75f * Mathf.Exp(-Mathf.Max(0f, h + 0.25f) * 1.9f)) * (1f + 0.13f * Flesh.Bell(h - 2.5f, 0.5f) + 0.17f * Flesh.Bell(h - 4.9f, 0.6f) + 0.2f * Flesh.Bell(h - 8.6f, 0.6f));
    }

    static readonly Shape[] Shapes = { new Shape(21, GreatWide[0], 15.5f, V(1.2f, 0f, 0.4f)), new Shape(22, GreatWide[1], GreatTall, V(-1.6f, 0f, 0.9f)), new Shape(23, GreatWide[2], 14f, V(2.3f, 0f, -0.7f)) };

    // Where the bark of a great tree is at this height, seen in this direction. For faces and arms.
    public static Vector3 Surface(int tree, float high, Vector3 way)
    {
        Shape s = Shapes[tree];
        // As Flesh.Cord goes around a stem that stands.
        return s.At(high) + way.normalized * (s.Round(high) * (1f + Sinew(Mathf.Atan2(way.z, -way.x), high - Low, s.Seed)));
    }

    static void Tree(string name, Shape shape, int branches)
    {
        var random = new System.Random(shape.Seed);
        float R(float a, float b) => Mathf.Lerp(a, b, (float)random.NextDouble());
        var model = new Model(name);
        var foot = new Sculpt();
        Stem(foot, Bark, t => shape.At(Mathf.Lerp(Low, Cut, t)), t => shape.Round(Mathf.Lerp(Low, Cut, t)), 46, 84, shape.Seed, 0.055f, 0f);
        model.Part("Stem", null, Vector3.zero, foot);
        var roots = new Sculpt();
        Roots(roots, random, shape.Wide, 7);
        model.Part("Roots", null, Vector3.zero, roots);
        const float Goes = Cut - 0.12f;
        var high = new Sculpt();
        Stem(high, Bark, t => shape.At(Mathf.Lerp(Goes, shape.Tall, t)), t => shape.Round(Mathf.Lerp(Goes, shape.Tall, t)), 40, 36, shape.Seed, 0.055f, Goes - Low);
        model.Part("High", null, Vector3.zero, high);
        var crown = new Sculpt();
        for (int i = 0; i < branches; i++)
        {
            float t = i / (branches - 1f), h = Mathf.Lerp(Mathf.Max(4.2f, shape.Tall * 0.33f), shape.Tall * 0.97f, t), turn = i * 2.4f + R(-0.4f, 0.4f), reach = Mathf.Lerp(4.6f, 1.8f, t) * R(0.8f, 1.15f);
            // High up only the line is seen.
            if (i < 3) Arm(crown, random, shape.At(h), V(Mathf.Cos(turn), 0f, Mathf.Sin(turn)), reach, shape.Round(h) * 0.42f);
            else FarArm(crown, random, shape.At(h), V(Mathf.Cos(turn), 0f, Mathf.Sin(turn)), reach, shape.Round(h) * 0.42f);
        }
        model.Part("Branches", null, Vector3.zero, crown);
        model.Save();

        var far = new Model(Far(name));
        var s = new Sculpt();
        Stem(s, Bark, t => shape.At(shape.Tall * t), t => shape.Round(shape.Tall * t), 14, 8, shape.Seed, 0f, -Low);
        for (int i = 0; i < branches; i++)
        {
            float t = i / (branches - 1f), h = Mathf.Lerp(Mathf.Max(4.2f, shape.Tall * 0.33f), shape.Tall * 0.97f, t), turn = i * 2.4f;
            FarArm(s, random, shape.At(h), V(Mathf.Cos(turn), 0f, Mathf.Sin(turn)), Mathf.Lerp(4.6f, 1.8f, t), shape.Round(h) * 0.42f);
        }
        far.Part("Tree", null, Vector3.zero, s);
        far.Save();
    }

    // Out, up to an elbow, and down again to a wrist with fingers, and smaller hands on the way.
    public static void Arm(Sculpt s, System.Random random, Vector3 from, Vector3 way, float reach, float thick)
    {
        float R(float a, float b) => Mathf.Lerp(a, b, (float)random.NextDouble());
        Vector3 across = Vector3.Cross(way, Vector3.up);
        Vector3 elbow = from + way * (reach * 0.45f) + Vector3.up * (reach * R(0.1f, 0.38f)) + across * (reach * R(-0.15f, 0.15f)), wrist = elbow + way * (reach * 0.5f) + Vector3.up * (reach * R(-0.32f, 0.1f)) + across * (reach * R(-0.3f, 0.3f));
        var path = new[] { from - way * thick, Vector3.Lerp(from, elbow, 0.5f) + Vector3.down * (0.05f * reach), elbow, Vector3.Lerp(elbow, wrist, 0.5f) + Vector3.up * (0.04f * reach), wrist };
        Stem(s, Bark, t => Flesh.Bent(path, t), t => thick * Mathf.Lerp(1f, 0.2f, t), 10, 5, reach, 0.012f, 0f, (0.5f, 0.45f));
        Claw(s, Twig, wrist, wrist - elbow, reach * 0.42f, thick * 0.17f, random, 5, 3);
        for (int i = 0; i < 4; i++)
        {
            float t = R(0.25f, 0.95f);
            Vector3 at = Flesh.Bent(path, t), heading = (way * R(0.1f, 0.8f) + across * (i % 2 == 0 ? 1f : -1f) * R(0.5f, 1f) + Vector3.up * R(-0.5f, 0.5f)).normalized, end = at + heading * reach * R(0.2f, 0.36f) + Vector3.down * 0.1f;
            Stick(s, Twig, new[] { at, Vector3.Lerp(at, end, 0.5f) + Vector3.up * 0.06f * reach, end }, thick * 0.16f, 3, 0.5f);
            Claw(s, Twig, end, end - at, reach * 0.24f, thick * 0.08f, random, 3, 3);
        }
    }

    // The same arm where nobody comes: only its line against the light.
    public static void FarArm(Sculpt s, System.Random random, Vector3 from, Vector3 way, float reach, float thick)
    {
        float R(float a, float b) => Mathf.Lerp(a, b, (float)random.NextDouble());
        Vector3 across = Vector3.Cross(way, Vector3.up), elbow = from + way * (reach * 0.45f) + Vector3.up * (reach * R(0.1f, 0.38f)), wrist = elbow + way * (reach * 0.5f) + Vector3.up * (reach * R(-0.32f, 0.1f)) + across * (reach * R(-0.3f, 0.3f));
        Stick(s, Twig, new[] { from, elbow, wrist }, thick, 3, 0.2f);
        for (int i = 0; i < 4; i++)
        {
            Vector3 at = i < 3 ? wrist : Vector3.Lerp(elbow, wrist, 0.3f), heading = ((wrist - elbow).normalized + across * (i % 3 - 1f) * 0.8f + Vector3.up * R(-0.4f, 0.3f)).normalized, middle = at + heading * reach * 0.2f;
            Stick(s, Twig, new[] { at, middle, middle + (heading + Vector3.down * 0.6f) * reach * 0.17f }, thick * 0.17f, 3, 0.3f);
        }
    }

    // Like the toes of something that holds on to the ground.
    public static void Roots(Sculpt s, System.Random random, float wide, int count)
    {
        float R(float a, float b) => Mathf.Lerp(a, b, (float)random.NextDouble());
        for (int i = 0; i < count; i++)
        {
            float turn = (i + R(-0.25f, 0.25f)) / count * 2f * Mathf.PI, long1 = wide * R(2.4f, 4.4f), bend = R(-0.6f, 0.6f), thick = wide * R(0.17f, 0.32f);
            Vector3 way = V(Mathf.Cos(turn), 0f, Mathf.Sin(turn)), across = V(-way.z, 0f, way.x);
            Vector3 On(float t) => way * (wide * 0.5f + long1 * t) + across * (bend * long1 * t * t + 0.1f * wide * Mathf.Sin(t * 9f + i)) + Vector3.up * (0.6f * wide * Mathf.Exp(-t * 5f) + thick * (0.55f - 1.35f * t) + 0.05f * Mathf.Sin(t * 11f + i * 2f) * (1f - t));
            Stem(s, Root, On, t => thick * Mathf.Lerp(1f, 0.22f, t), 16, 11, i + wide, 0.016f, 0f, (0.38f, 0.3f), (0.68f, 0.28f));
        }
    }

    static void Slender(string name, int seed, Vector3 lean)
    {
        var random = new System.Random(seed);
        const float Tall = 12f;
        Vector3 At(float t) => lean * (t * t) + V(0.18f * Mathf.Sin(t * 8f + seed), Tall * t - 0.3f, 0.18f * Mathf.Sin(t * 6.4f + seed * 3f));
        float Wide(float t) => 0.21f * Mathf.Lerp(1f, 0.2f, t) + 0.16f * Mathf.Exp(-t * 26f);
        var model = new Model(name);
        var stem = new Sculpt();
        Stem(stem, Bark, At, Wide, 40, 16, seed, 0.024f, 0f, (0.13f, 0.3f), (0.31f, 0.35f), (0.55f, 0.35f));
        for (int i = 0; i < 2; i++) Arm(stem, random, At(0.3f + 0.1f * i), V(Mathf.Cos(i * 2.4f + seed), 0f, Mathf.Sin(i * 2.4f + seed)), 1.9f - 0.2f * i, 0.055f);
        for (int i = 2; i < 7; i++) FarArm(stem, random, At(0.3f + 0.1f * i), V(Mathf.Cos(i * 2.4f + seed), 0f, Mathf.Sin(i * 2.4f + seed)), 1.9f - 0.17f * i, 0.055f);
        Roots(stem, random, 0.22f, 5);
        model.Part("Tree", null, Vector3.zero, stem);
        model.Save();

        var far = new Model(Far(name));
        var s = new Sculpt();
        Stem(s, Bark, At, Wide, 10, 6, seed, 0f, 0f);
        for (int i = 0; i < 6; i++) FarArm(s, random, At(0.3f + 0.12f * i), V(Mathf.Cos(i * 2.4f + seed), 0f, Mathf.Sin(i * 2.4f + seed)), 1.9f - 0.2f * i, 0.055f);
        far.Part("Tree", null, Vector3.zero, s);
        far.Save();
    }

    // Stems so close together that nobody gets through, four metres wide along x.
    static void Thicket(string name, int seed)
    {
        var random = new System.Random(seed);
        float R(float a, float b) => Mathf.Lerp(a, b, (float)random.NextDouble());
        var model = new Model(name);
        Sculpt s = new Sculpt(), simple = new Sculpt();
        for (int i = 0; i < 10; i++)
        {
            float x = (i + R(-0.35f, 0.35f)) / 10f * ThicketWide - ThicketWide / 2f, tall = R(6f, 10.5f), thick = R(0.09f, 0.23f), z = R(-0.45f, 0.45f), leanX = R(-0.9f, 0.9f), leanZ = R(-0.7f, 0.7f), own = R(0f, 9f);
            Vector3 At(float t) => V(x + leanX * t * t + 0.1f * Mathf.Sin(t * 9f + own), tall * t - 0.25f, z + leanZ * t + 0.1f * Mathf.Sin(t * 7f + own * 2f));
            Stem(s, Bark.Times(0.8f), At, t => thick * (Mathf.Lerp(1f, 0.25f, t) + 0.6f * Mathf.Exp(-t * 22f)), 13, 7, own, 0.012f, 0f, (0.2f, 0.35f), (0.46f, 0.35f));
            Stick(simple, Bark.Times(0.6f), new[] { At(0f), At(0.35f), At(0.7f), At(1f) }, thick, 5, 0.3f);
            for (int k = 0; k < 2; k++)
            {
                float t = R(0.3f, 0.95f), turn = R(0f, 6.28f);
                Vector3 from = At(t), way = V(Mathf.Cos(turn), R(-0.2f, 0.6f), Mathf.Sin(turn));
                Stick(s, Twig, new[] { from, from + way * 0.5f, from + way * 0.95f + Vector3.down * 0.12f }, thick * 0.22f, 3, 0.5f);
                Stick(simple, Twig, new[] { from, from + way * 0.7f, from + way * 1.3f + Vector3.down * 0.25f }, thick * 0.2f, 3, 0.1f);
                Claw(s, Twig, from + way * 0.95f + Vector3.down * 0.12f, way, 0.5f, 0.012f, random, 3, 3);
            }
        }
        model.Part("Stems", null, Vector3.zero, s);
        model.Save();
        var far = new Model(Far(name));
        far.Part("Stems", null, Vector3.zero, simple);
        far.Save();
    }
}
