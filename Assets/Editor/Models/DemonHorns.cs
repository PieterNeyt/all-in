using UnityEngine;

// The eyes and the horns of the demon.
public static class DemonHorns
{
    static readonly Paint White = Paint.Of("#ffffff", 0.95f, 0f, 0.05f), Core = Paint.Of("#ffffff", 0.95f), Bone = Paint.Of("#ffffff", 0.22f).With(Pattern.Leather, "#0c0705", 9f);

    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

    // Around its own middle, z the way it looks.
    public static Sculpt Eye(int stage, bool isOpen, float side)
    {
        var s = new DemonSkull(stage, isOpen);
        var sculpt = new Sculpt();
        float size = s.Eye(side, isOpen).size, iris = new[] { 24f, 19f, 14f, 13f }[stage], pupil = new[] { 8.5f, 5.4f, 5f, 5f }[stage] * (isOpen ? 1f - 0.2f * s.G : 1f), gone = Flesh.Step(0.5f, 0.8f, s.G);
        Vector3 On(float degrees, float around, float lift) => V(Mathf.Sin(degrees * Mathf.Deg2Rad) * Mathf.Sin(around), Mathf.Sin(degrees * Mathf.Deg2Rad) * Mathf.Cos(around), Mathf.Cos(degrees * Mathf.Deg2Rad)) * (size + lift);
        Color white = Color.Lerp(Flesh.Of("#a59c80"), Flesh.Of(isOpen ? "#525c42" : "#7d8768"), s.G), sick = Color.Lerp(Flesh.Of("#3a1d16"), Flesh.Of("#6b1208"), s.G), ring = Flesh.Of("#6f7a72");
        // Under the brow it is always dark.
        float Shade(Vector3 on) => Mathf.Lerp(1f, 0.06f, s.G * Flesh.Step(-0.12f, 0.4f, on.y / size + 0.35f * Mathf.Abs(on.x / size)));
        // Where vessels burst the white is full of blood: one large pool in the left eye, two in the right.
        float Pool(Vector3 on, Vector3 middle, float wide) => Flesh.Step(wide, wide * 0.7f, (on.normalized - middle.normalized).magnitude + 0.3f * (Flesh.Noise(on, 75f) - 0.5f));
        void Dish(Paint paint, int rows, int sides, float from, float to, float lift, System.Func<float, float, Color> tint) =>
            sculpt.Hide(paint, rows, sides + 1, (r, c) => On(Mathf.Lerp(from, to, r), c * 2f * Mathf.PI, lift), (p, n, r, c) => tint(r, c), true);
        Dish(White, 9, 24, iris * 0.98f, 112f, 0f, (r, c) =>
        {
            float at = Mathf.Lerp(iris, 112f, r), cloud = Flesh.Noise(On(at, c * 2f * Mathf.PI, 0f) + V(side, 0f, 0f), 60f);
            Color sallow = Color.Lerp(white, Flesh.Of("#7a6a34"), s.G * Flesh.Step(iris + 6f, 50f, at + 22f * (cloud - 0.5f)));
            Vector3 on = On(at, c * 2f * Mathf.PI, 0f);
            float blood = side < 0f ? Pool(on, V(-0.75f, -0.3f, 0.75f), 0.5f) : Mathf.Max(Pool(on, V(0.6f, 0.62f, 0.8f), 0.42f), Pool(on, V(-0.55f, -0.75f, 0.7f), 0.34f));
            sallow = Color.Lerp(sallow, Color.Lerp(Flesh.Of("#5e0705"), Flesh.Of("#2c0304"), cloud), 0.93f * blood * Flesh.Step(0.2f, 0.8f, s.G));
            return Color.Lerp(sallow * (0.75f + 0.35f * cloud), sick, 0.92f * Flesh.Step(s.M(18f, 24f), s.M(66f, 46f), at + 30f * (cloud - 0.5f))) * Shade(on);
        });
        Dish(Core, 4, 20, pupil, iris * 1.03f, 0.0007f, (r, c) =>
        {
            Color seen = r > 0.99f ? ring * 0.15f : ring * ((0.55f + 0.6f * Mathf.Abs(Mathf.Sin(c * 2f * Mathf.PI * 11f + 2f * r))) * (r < 0.1f ? 0.3f : 1f));
            // What is left of it is a stain in the white.
            Vector3 on = On(Mathf.Lerp(pupil, iris, r), c * 2f * Mathf.PI, 0f);
            return Color.Lerp(seen, white * (Mathf.Lerp(0.45f, 0.93f, r) * Shade(on)), gone);
        });
        Dish(Core, 2, 14, 0.02f, pupil * 1.06f, 0.0012f, (r, c) => DemonHead.Black);
        // Burst veins, from the edge towards the middle.
        var random = new System.Random(side < 0f ? 5 : 8);
        for (int i = 0; i < 20; i++)
        {
            float around = (i + (float)random.NextDouble() * 0.7f) / 20f * 2f * Mathf.PI, reach = Mathf.Max(iris + 4f, Mathf.Lerp(17f, 40f, (float)random.NextDouble())), own = (float)random.NextDouble() * 6f, wide = s.M(0.0003f, 0.0019f) * (i % 3 == 0 ? 1.35f : 0.8f);
            sculpt.Hide(White, 7, 2, (r, c) =>
            {
                float at = Mathf.Lerp(86f, reach, r);
                return On(at, around + 0.16f * Mathf.Sin(r * 9f + own) + 0.09f * Mathf.Sin(r * 23f + own * 2f) + (c - 0.5f) * wide * (1f - 0.8f * r) / (size * Mathf.Sin(at * Mathf.Deg2Rad)), 0.0005f);
            }, (p, n, r, c) => Color.Lerp(Flesh.Of("#4a0805"), Flesh.Of("#8a1a0c"), r) * Shade(p));
        }
        return sculpt;
    }

    // They break out where the hat was.
    public static Sculpt Build(int stage)
    {
        var s = new DemonSkull(stage, false);
        var sculpt = new Sculpt();
        float grown = new[] { 0f, 0.05f, 0.5f, 1f }[stage], thick = new[] { 0f, 0.014f, 0.032f, 0.041f }[stage];
        Color dark = Flesh.Of("#120c09"), pale = Flesh.Of("#5f4d36"), crack = Flesh.Of("#040202");
        foreach (float side in DemonHead.Sides)
        {
            Vector3 foot = stage == 0 ? V(side * 0.07f, 0.29f, 0f) : s.Touch(side * 62f, s.M(0.29f, 0.385f)) - V(side * 0.012f, 0.014f, 0f);
            // The left one broke off long ago.
            float whole = side < 0f ? 0.6f : 1f;
            Vector3 At(float t)
            {
                float v = t * whole * Mathf.Lerp(0.55f, 1f, grown), bend = Mathf.Min(v * 2.5f, 1.9f);
                return foot + V(side * (0.15f * Mathf.Sin(bend) + 0.012f * v), 0.05f * v + 0.23f * v * v, 0.015f * v + 0.11f * v * v * v - 0.03f * Mathf.Sin(v * Mathf.PI)) * grown;
            }
            float Ridge(float r) => Mathf.Pow(Mathf.Abs(Mathf.Sin(r * whole * 15f + 0.35f)), 0.5f);
            float Split(float r, float c) => Flesh.Bell(Mathf.Repeat(c + 0.06f * Mathf.Sin(r * 19f) + 0.2f, 1f) - 0.5f, 0.04f) * Flesh.Step(0.1f, 0.3f, r);
            sculpt.Cord(Bone, 30, 10, At, (r, c) =>
            {
                float v = r * whole, slim = (1f - 0.93f * Mathf.Pow(v, 1.15f)) * (r > 0.985f ? 0.02f : 1f);
                return thick * slim * (0.8f + 0.25f * Ridge(r) * (1f - v)) * (1f - 0.22f * Split(r, c)) * (1f + 0.07f * Mathf.Sin(c * 6f * Mathf.PI)) + 1e-5f;
            }, V(0f, 0.2f, 1f), (p, n, r, c) =>
            {
                Color bone = side < 0f && r > 0.94f ? pale * 1.1f : Color.Lerp(pale, dark, Mathf.Clamp01(0.25f + 0.9f * r * whole + 0.6f * (Flesh.Noise(p, 45f) - 0.5f)));
                bone = Color.Lerp(crack, bone, (0.25f + 0.75f * Ridge(r)) * (1f - 0.95f * Split(r, c)));
                return Color.Lerp(bone, DemonHead.Blood, 1f - Flesh.Step(0.02f, 0.16f, r));
            });
            // The skin around it burst open and stands up in rags.
            Vector3 along = stage == 0 ? V(side, 0.4f, 0f).normalized : (At(0.12f) - At(0f)).normalized, x = Vector3.Cross(along, Vector3.forward).normalized, z = Vector3.Cross(x, along);
            sculpt.Hide(DemonHead.Skins, 4, 19, (r, c) =>
            {
                float angle = c * 2f * Mathf.PI, rag = Flesh.Noise(V(Mathf.Cos(angle) * 3.4f, Mathf.Sin(angle) * 3.4f, side * 5f), 1f);
                float far = thick * Mathf.Lerp(1.5f, 1.02f + 0.12f * rag * r, Mathf.Sqrt(r)), up = thick * (Mathf.Lerp(-0.35f, 0.1f + 0.4f * rag, r));
                return foot + (x * Mathf.Cos(angle) + z * Mathf.Sin(angle)) * far + along * (up + 0.006f * grown);
            }, (p, n, r, c) => Color.Lerp(DemonHead.Meat, DemonHead.Blood, r) * (0.6f + 0.7f * Flesh.Noise(p, 90f)));
        }
        return sculpt;
    }
}
