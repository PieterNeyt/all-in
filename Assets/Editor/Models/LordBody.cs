using System;
using System.Linq;
using UnityEngine;
using static LordHead;

// The body of the lord, in the space of his root while he stands up straight with his arms down: 3.3 m, as wide as a door, and still the two halves of Gerald.
// Everything he got back is where it belongs. Skins bend; every maker gives its mesh for the bones of the same name.
public static class LordBody
{
    public const float HipHigh = 1.62f, Thigh = 0.76f, Shin = 0.73f, HipApart = 0.19f, Upper = 0.76f, Lower = 0.74f, ShoulderHigh = 2.56f, ShoulderApart = 0.43f;
    public static readonly Vector3 Hips = V(0f, 1.66f, 0f), Belly = V(0f, 1.84f, -0.01f), Chest = V(0f, 2.1f, -0.02f), Neck = V(0f, 2.7f, 0.02f), Head = V(0f, 2.9f, 0.1f);

    static readonly Paint Trousers = Paint.Of("#2d2822", 0.08f).With(Pattern.Weave, "#0f0c0a", 0.5f), Rope = Paint.Of("#6a5a3c", 0.08f), Cloak = Paint.Of("#5a0f16", 0.08f).With(Pattern.Cloth, "#1f0407", 3f), Waistcoat = Paint.Of("#8a6a1e", 0.12f).With(Pattern.Cloth, "#3a2a0a", 2f), Rust = Paint.Of("#432617", 0.15f, 0.3f).With(Pattern.Metal, "#1d120c", 6f);
    static readonly Color Raw = Flesh.Of("#5c1210"), Deep = Flesh.Of("#100203");

    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
    static float Bell(float far, float wide) => Mathf.Exp(-far * far / (wide * wide));
    static float Step(float from, float to, float v) => Mathf.SmoothStep(0f, 1f, (v - from) / (to - from));
    static float Own(int i, float seed) => FilmTrack.Own(i, seed);

    // Two skins and one seam that was sewn by somebody in a hurry.
    static Color Half(Vector3 p, float seam) => p.x + 0.02f * (Flesh.Noise(p, 13f) - 0.5f) > seam ? Tan.Color : Green.Color;

    static void Shade(Sculpt s, Volume v, Func<Vector3, Color> skin, float deep = 0.05f) => s.Shade(0, (p, n, c) =>
    {
        float dark = Mathf.Lerp(0.28f, 1f, Mathf.Clamp01(v.At(p + n * deep) / (deep * 0.85f))), spots = Flesh.Noise(p, 7f), small = Flesh.Noise(p, 31f);
        Color own = skin(p) * (dark * (0.66f + 0.5f * spots) * (0.85f + 0.3f * small));
        // Bruises, and old dirt in the folds.
        return Color.Lerp(own, Flesh.Of("#23131c"), 0.55f * Step(0.62f, 0.85f, Flesh.Noise(p + Vector3.one * 7f, 5f)));
    });

    // ---- Trunk

    static Volume Trunk()
    {
        Volume v = new Volume().Ball(V(0f, 1.63f, -0.01f), V(0.25f, 0.17f, 0.17f)).Limb(V(0f, 1.7f, 0f), V(0f, 2.05f, -0.03f), 0.165f, 0.18f, 0.08f).Ball(V(0f, 2.31f, -0.03f), V(0.335f, 0.33f, 0.235f), 0.08f)
            .Limb(V(-0.36f, 2.55f, -0.06f), V(0.36f, 2.55f, -0.06f), 0.13f, 0.13f, 0.09f).Limb(V(0f, 2.5f, -0.13f), V(0f, 2.76f, -0.02f), 0.2f, 0.13f, 0.09f).Ball(V(0.13f, 2.56f, -0.2f), V(0.24f, 0.2f, 0.14f), 0.08f)
            .Limb(V(0f, 2.66f, 0f), V(0f, 2.96f, 0.085f), 0.115f, 0.088f, 0.05f);
        foreach (float side in DemonHead.Sides)
        {
            v.Ball(V(side * 0.165f, 2.44f, 0.14f), V(0.16f, 0.1f, 0.075f), 0.05f).Limb(V(side * 0.06f, 2.6f, 0.1f), V(side * 0.36f, 2.6f, 0.02f), 0.026f, 0.026f, 0.03f);
            // What he wore over his shoulder is where it belongs.
            v.Ball(V(side * 0.115f, 1.585f, -0.13f), V(0.135f, 0.145f, 0.12f), 0.03f);
            v.Limb(V(side * 0.15f, 2.62f, -0.1f), V(side * 0.075f, 2.88f, 0.03f), 0.06f, 0.035f, 0.05f).Limb(V(side * 0.035f, 2.58f, 0.09f), V(side * 0.07f, 2.92f, 0.1f), 0.02f, 0.018f, 0.02f);
            v.Ball(V(side * 0.21f, 2.36f, -0.2f), V(0.1f, 0.17f, 0.05f), 0.06f, Quaternion.Euler(0f, 0f, side * 14f));
            // Skin over ribs, with nothing in between.
            for (int i = 0; i < 6; i++) { float y = 2.04f + i * 0.066f; v.Crease(0.016f, 0.017f, V(side * 0.07f, y - 0.03f, 0.24f), V(side * 0.22f, y - 0.01f, 0.18f), V(side * 0.33f, y + 0.03f, 0f), V(side * 0.24f, y + 0.07f, -0.18f)); }
            for (int i = 0; i < 3; i++) v.Crease(0.012f, 0.01f, V(side * 0.02f, 1.86f + i * 0.07f, 0.2f), V(side * 0.15f, 1.875f + i * 0.07f, 0.12f));
        }
        // The spine: every knob of it.
        for (int i = 0; i < 12; i++) v.Ball(V(0.015f * Mathf.Sin(i * 1.3f), 1.74f + i * 0.088f, SpineAt(1.74f + i * 0.088f)), V(0.026f, 0.029f, 0.04f), 0.016f);
        return v;
    }

    static float SpineAt(float y) => y < 2.05f ? Mathf.Lerp(-0.165f, -0.215f, (y - 1.74f) / 0.31f) : y < 2.5f ? Mathf.Lerp(-0.215f, -0.345f, (y - 2.05f) / 0.45f) : Mathf.Lerp(-0.345f, -0.15f, (y - 2.5f) / 0.26f);

    // From the pit of his throat to his navel. Shut it is a slit; open it is a second mouth.
    static float Edge(Vector3 p) => 0.021f * Mathf.Sqrt(Mathf.Max(0f, 1f - Mathf.Pow((p.y - 2.27f) / 0.3f, 2f)));

    public static Vector3 Split(Vector3 p)
    {
        float along = (p.y - 2.27f) / 0.33f;
        if (Mathf.Abs(along) >= 1f || p.z < -0.06f) return p;
        float much = Mathf.Pow(1f - along * along, 1.2f) * Step(-0.06f, 0.14f, p.z) * Mathf.Exp(-Mathf.Abs(p.x) * 3.2f);
        return p + V(Mathf.Sign(p.x) * 0.125f * much, 0f, 0.035f * much * Bell(p.x, 0.12f));
    }

    // Bones: hips, belly, chest, neck, head.
    public static Mesh Torso(Matrix4x4[] binds)
    {
        Volume shut = Trunk(), v = Trunk().CarveBall(V(0f, 2.29f, 0.02f), V(0.135f, 0.25f, 0.125f), 0.02f);
        // The slit itself, as deep as the hollow behind it.
        for (int i = 0; i < 10; i++)
        {
            float a = 2.27f + 0.29f * (i / 5f - 1f), b = 2.27f + 0.29f * ((i + 1) / 5f - 1f);
            foreach (float z in new[] { 0.1f, 0.14f, 0.18f, 0.22f }) v.CarveLimb(V(0f, a, z), V(0f, b, z), 0.004f + Edge(V(0f, a, 0f)), 0.004f + Edge(V(0f, b, 0f)), 0.006f);
        }
        var skin = new Sculpt();
        v.Fine(skin, Green, 0.0095f);
        Shade(skin, shut, p =>
        {
            float inside = Mathf.Clamp01((-shut.At(p) - 0.006f) / 0.012f), lips = Mathf.Clamp01(1f - (Mathf.Abs(p.x) - Edge(p) - 0.004f) / 0.02f) * (p.z > 0f && Mathf.Abs(p.y - 2.27f) < 0.32f ? 1f : 0f);
            return Color.Lerp(Color.Lerp(Half(p, 0f), Raw, lips), Color.Lerp(Raw, Deep, 0.35f + 0.5f * Flesh.Noise(p, 18f)), inside);
        });
        return new GiantCast().Add(skin, 17000, null, Trunked, Split).Add(Seams(shut), int.MaxValue, null, Trunked, Split).Add(Belt(), 2600, p => 0.4f, p => GiantCast.Between(0, 0, 0f)).ToMesh("Torso", binds, ("Split", Split));
    }

    static BoneWeight Trunked(Vector3 p)
    {
        if (p.y < 1.95f) return GiantCast.Between(0, 1, Step(1.7f, 1.92f, p.y));
        if (p.y < 2.5f) return GiantCast.Between(1, 2, Step(1.95f, 2.2f, p.y));
        if (p.y < 2.84f) return GiantCast.Between(2, 3, Step(2.6f, 2.82f, p.y) * (1f - Step(0.13f, 0.24f, Mathf.Abs(p.x))));
        return GiantCast.Between(3, 4, Step(2.84f, 2.95f, p.y));
    }

    // Where he was sewn together, up his back.
    static Sculpt Seams(Volume v)
    {
        var s = new Sculpt();
        for (int i = 0; i < 13; i++)
        {
            float y = 1.78f + i * 0.072f;
            Vector3 On(float x) => v.Touch(V(x, y + x * 0.4f * Mathf.Sin(i * 2f), -0.8f), Vector3.forward);
            Lean.Cord(s, Thread, 0.0042f, 4, On(-0.05f) + V(0f, 0f, 0.008f), On(-0.04f) - V(0f, 0f, 0.004f), On(0f) - V(0f, 0f, 0.006f), On(0.04f) - V(0f, 0f, 0.004f), On(0.05f) + V(0f, 0f, 0.008f));
        }
        return s;
    }

    static Sculpt Belt()
    {
        // The trousers of the prison, burst at the seams.
        Volume v = new Volume().Ball(V(0f, 1.62f, -0.015f), V(0.268f, 0.17f, 0.19f)).Ball(V(-0.115f, 1.58f, -0.135f), V(0.15f, 0.158f, 0.132f), 0.03f).Ball(V(0.115f, 1.58f, -0.135f), V(0.15f, 0.158f, 0.132f), 0.03f);
        v.Fold(p => 0.013f * Mathf.Sin(Mathf.Atan2(p.x, p.z) * 9f + 6f * Flesh.Noise(p, 6f)) * Step(1.74f, 1.62f, p.y) + 0.008f * (Flesh.Noise(p, 22f) - 0.5f)).Fold(p => 4f * Mathf.Max(0f, p.y - 1.735f - 0.012f * Mathf.Sin(Mathf.Atan2(p.x, p.z) * 5f)));
        var s = new Sculpt();
        v.Fine(s, Trousers, 0.009f);
        s.Shade(0, (p, n, c) => c * (Mathf.Lerp(0.35f, 1.1f, Mathf.Clamp01(v.At(p + n * 0.03f) / 0.027f)) * (0.6f + 0.7f * Flesh.Noise(p, 9f))));
        Vector3 Around(float a, float up) => V(Mathf.Sin(a) * 0.262f, 1.715f + up + 0.012f * Mathf.Sin(a * 3f), -0.02f + Mathf.Cos(a) * (a > 1.6f && a < 4.7f ? 0.225f : 0.185f));
        Lean.Cord(s, Rope, Enumerable.Range(0, 33).Select(i => Around(i / 32f * 2f * Mathf.PI, 0f)).ToArray(), _ => 0.016f, 6);
        Lean.Cord(s, Rope, 0.014f, 5, Around(0.25f, 0f), Around(0.28f, -0.05f) + V(0f, 0f, 0.03f), Around(0.3f, -0.2f) + V(0.01f, 0f, 0.02f), Around(0.34f, -0.33f) + V(0.02f, 0f, 0.015f));
        Lean.Cord(s, Rope, 0.014f, 5, Around(0.2f, 0f), Around(0.12f, -0.05f) + V(0f, 0f, 0.035f), Around(0.1f, -0.16f) + V(0f, 0f, 0.03f));
        return s;
    }

    // Behind the slit: ends of ribs that close over his heart like teeth.
    public const int Ribs = 7;
    public static Vector3 RibAt(int i, float side) => V(side * 0.055f, 2.07f + i * 0.068f, 0.165f + 0.03f * Mathf.Sin(i / 6f * Mathf.PI));

    public static Sculpt Rib(int i, float side)
    {
        float length = Mathf.Lerp(0.07f, 0.115f, Mathf.Sin(i / 6f * Mathf.PI)) * Mathf.Lerp(0.85f, 1.15f, Own(i, side + 2f));
        var s = new Sculpt();
        s.Cord(Bone, 12, 8, t => V(-side * length * t, 0.02f * Mathf.Sin(t * 2.4f) * (i % 2 == 0 ? 1f : -1f), 0.05f * Mathf.Sin(t * Mathf.PI * 0.75f)), (t, c) => 0.0145f * Mathf.Pow(Mathf.Max(0.001f, 1f - t), 0.6f) * (1f + 0.15f * Mathf.Sin(t * 9f + i)), Vector3.forward, (p, n, t, c) => Color.Lerp(Raw, Bone.Color, Step(0.1f, 0.4f, t + 0.2f * (Flesh.Noise(p, 60f) - 0.5f))));
        return s;
    }

    // What is left of the cloak and the waistcoat that he had behind his window. Stiff, on his chest.
    public static Sculpt Rags()
    {
        Volume v = Trunk();
        v.Fold(_ => -0.016f);
        var s = new Sculpt();
        // Over his right shoulder and down his back the cloak, over the left the waistcoat.
        Rag(s, v, Cloak, 0.62f, 2.75f, 2.12f, 2.6f, 3);
        Rag(s, v, Waistcoat, 3.35f, 5.75f, 2.2f, 2.58f, 8);
        s.Move(0, -Chest, Quaternion.identity, 1f);
        return s;
    }

    static void Rag(Sculpt s, Volume v, Paint paint, float a0, float a1, float y0, float y1, int seed)
    {
        const int rows = 22, columns = 26;
        var points = new Vector3[rows, columns];
        for (int r = 0; r < rows; r++)
            for (int c = 0; c < columns; c++)
            {
                float u = c / (columns - 1f), t = r / (rows - 1f), torn = 0.13f * (Flesh.Noise(V(u * 7f, seed, 0f), 1f) + 0.6f * Flesh.Noise(V(u * 19f, seed, 4f), 1f)), a = Mathf.Lerp(a0, a1, u) + (u < 0.1f || u > 0.9f ? 0.12f * (Flesh.Noise(V(t * 9f, seed, 9f), 1f) - 0.5f) : 0f), y = Mathf.Lerp(y0 + torn, y1, t);
                Vector3 way = V(Mathf.Sin(a), 0f, Mathf.Cos(a)), on = v.Touch(V(0f, y, -0.04f) + way * 0.9f, -way);
                // Loose where it ends.
                points[r, c] = on + way * (0.012f * Mathf.Sin(u * 26f + y * 9f) + 0.045f * Mathf.Pow(1f - t, 2f)) - V(0f, 0.05f * Mathf.Pow(1f - t, 3f), 0f);
            }
        foreach (bool isBack in new[] { false, true })
        {
            int first = s.Count;
            for (int r = 0; r < rows; r++)
                for (int c = 0; c < columns; c++)
                {
                    Vector3 up = points[Mathf.Min(r + 1, rows - 1), c] - points[Mathf.Max(r - 1, 0), c], along = points[r, Mathf.Min(c + 1, columns - 1)] - points[r, Mathf.Max(c - 1, 0)], n = Vector3.Cross(up * 100f, along * 100f).normalized;
                    if (Vector3.Dot(n, V(points[r, c].x, 0f, points[r, c].z + 0.04f)) < 0f) n = -n;
                    s.Add(points[r, c] - (isBack ? n * 0.003f : Vector3.zero), isBack ? -n : n, paint.Times((isBack ? 0.35f : 1f) * (0.45f + 0.7f * Flesh.Noise(points[r, c], 8f))));
                }
            for (int r = 0; r < rows - 1; r++)
                for (int c = 0; c < columns - 1; c++)
                {
                    // Holes.
                    if (Flesh.Noise(V(r, c, seed * 3f), 0.31f) > 0.74f) continue;
                    int a = first + r * columns + c, b = a + columns;
                    s.Triangle(a, b, b + 1);
                    s.Triangle(a, b + 1, a + 1);
                }
        }
    }

    // ---- Arms. Bones: upper, lower, hand, and two for each finger, the thumb first.

    public static Vector3 Shoulder(float side) => V(side * ShoulderApart, ShoulderHigh, -0.05f);
    public static Vector3 Elbow(float side) => Shoulder(side) - V(0f, Upper, 0f);
    public static Vector3 Wrist(float side) => Elbow(side) - V(0f, Lower, 0f);
    static readonly float[] Lengths = { 0.86f, 0.95f, 1.06f, 1f, 0.84f };

    public static Vector3 FingerWay(int i, float side) => (i == 0 ? V(side * 0.62f, -0.72f, 0.3f) : V(side * (2.4f - i) * 0.05f, -1f, 0f)).normalized;
    public static Vector3 Knuckle(int i, float side) => Wrist(side) + (i == 0 ? V(side * 0.062f, -0.055f, 0.018f) : V(side * (2.5f - i) * 0.047f, i is 1 or 4 ? -0.195f : -0.21f, 0f));
    public static float Link(int i) => (i == 0 ? 0.11f : 0.135f) * Lengths[i];
    static float Tip(int i) => (i == 0 ? 0.1f : 0.15f) * Lengths[i];
    public static Vector3 Middle(int i, float side) => Knuckle(i, side) + FingerWay(i, side) * Link(i);

    static Volume Limb(float side)
    {
        // The right one is the heaviest.
        float f = side > 0f ? 1.12f : 0.94f;
        Vector3 s = Shoulder(side), e = Elbow(side), w = Wrist(side);
        Volume v = new Volume().Ball(s + V(side * 0.01f, 0f, 0f), V(0.158f, 0.165f, 0.152f) * f).Limb(s, s - V(0f, 0.34f, 0f), 0.12f * f, 0.1f * f, 0.04f).Limb(s - V(0f, 0.34f, 0f), e, 0.095f * f, 0.062f * f, 0.05f)
            .Ball(s + V(0f, -0.34f, 0.055f), V(0.075f, 0.17f, 0.065f) * f, 0.03f).Ball(s + V(0f, -0.3f, -0.065f), V(0.07f, 0.2f, 0.06f) * f, 0.03f).Ball(e + V(0f, 0.005f, -0.036f), V(0.05f, 0.06f, 0.05f), 0.025f)
            .Limb(e, e - V(0f, 0.2f, 0f), 0.066f * f, 0.09f * f, 0.04f).Limb(e - V(0f, 0.2f, 0f), w, 0.09f * f, 0.05f * f, 0.05f).Ball(w + V(side * -0.04f, 0.03f, -0.012f), V(0.026f, 0.03f, 0.026f), 0.02f);
        // The hand: long, thin and far too strong.
        v.Limb(w, w - V(0f, 0.05f, 0f), 0.05f * f, 0.055f, 0.03f).Block(w - V(0f, 0.125f, 0f), V(0.093f, 0.082f, 0.03f), 0.028f, 0.03f).Ball(w + V(side * 0.055f, -0.07f, 0.024f), V(0.036f, 0.055f, 0.032f), 0.025f).CarveBall(w + V(0f, -0.13f, 0.05f), V(0.05f, 0.06f, 0.022f), 0.02f);
        for (int i = 0; i < 5; i++)
        {
            Vector3 a = Knuckle(i, side), b = Middle(i, side), c = b + FingerWay(i, side) * Tip(i);
            v.Limb(a, b, 0.024f, 0.019f, 0.012f).Limb(b, c, 0.019f, 0.0125f, 0.006f).Ball(a - V(0f, 0f, 0.012f), V(0.024f, 0.026f, 0.024f), 0.012f).Ball(b - V(0f, 0f, 0.004f), V(0.0225f, 0.024f, 0.022f), 0.01f);
            // Strings on the back of the hand.
            if (i > 0) v.Crease(0.007f, -0.008f, a - V(0f, 0f, 0.03f), w + V(side * (2.5f - i) * 0.018f, -0.01f, -0.045f));
        }
        // Veins as thick as fingers.
        v.Crease(0.009f, -0.009f, s + V(side * 0.05f, -0.12f, 0.13f), s + V(side * -0.03f, -0.36f, 0.12f), e + V(side * 0.03f, 0.05f, 0.07f), e + V(side * 0.05f, -0.2f, 0.07f), w + V(side * 0.02f, 0.1f, 0.05f));
        v.Crease(0.008f, -0.008f, e + V(side * -0.05f, 0.1f, 0.05f), e + V(side * -0.06f, -0.12f, 0.06f), e + V(side * -0.01f, -0.4f, 0.075f), w + V(0f, 0.04f, 0.04f));
        for (int i = 0; i < 4; i++) v.Crease(0.012f, 0.007f, e + V(-0.08f, -0.1f - i * 0.01f, -0.05f + i * 0.03f), e + V(-0.03f + i * 0.02f, -0.5f, -0.02f + i * 0.03f));
        return v.Fold(p => 0.01f * (Flesh.Noise(p, 11f) - 0.5f));
    }

    static float Far(Vector3 p, Vector3 a, Vector3 b) => (p - Vector3.Lerp(a, b, Mathf.Clamp01(Vector3.Dot(p - a, b - a) / (b - a).sqrMagnitude))).magnitude;

    public static Mesh Arm(float side, Matrix4x4[] binds)
    {
        Volume v = Limb(side);
        Vector3 e = Elbow(side), w = Wrist(side);
        BoneWeight Bent(Vector3 p)
        {
            if (p.y > e.y - 0.3f) return GiantCast.Between(0, 1, Step(e.y + 0.09f, e.y - 0.07f, p.y));
            if (p.y > w.y - 0.05f) return GiantCast.Between(1, 2, Step(w.y + 0.07f, w.y - 0.045f, p.y));
            int best = 0;
            float least = 9f;
            for (int i = 0; i < 5; i++)
            {
                float far = Far(p, Knuckle(i, side), Middle(i, side) + FingerWay(i, side) * Tip(i));
                if (far < least) (least, best) = (far, i);
            }
            Vector3 way = FingerWay(best, side);
            float along = Vector3.Dot(p - Knuckle(best, side), way), link = Link(best);
            if (along > link * 0.55f) return GiantCast.Between(3 + best * 2, 4 + best * 2, Step(link - 0.022f, link + 0.022f, along));
            return GiantCast.Between(2, 3 + best * 2, Step(-0.028f, 0.03f, along) * Step(0.05f, 0.032f, least));
        }
        var skin = new Sculpt();
        v.Fine(skin, Green, 0.0068f);
        // At the forearm somebody else begins.
        float cut = e.y - 0.17f;
        float Cut(Vector3 p) => cut + 0.02f * Mathf.Sin(Mathf.Atan2(p.x - e.x, p.z - e.z) * 2f);
        Shade(skin, v, p =>
        {
            float hand = Step(w.y, w.y - 0.3f, p.y), seam = Bell(p.y - Cut(p), 0.012f);
            Color own = p.y < Cut(p) == side < 0f ? Green.Color : Tan.Color;
            return Color.Lerp(Color.Lerp(own, Flesh.Of("#17110e"), 0.55f * hand), Raw * 0.7f, 0.8f * seam);
        }, 0.03f);
        var more = new Sculpt();
        for (int i = 0; i < 14; i++)
        {
            float a = i / 14f * 2f * Mathf.PI;
            Vector3 way = V(Mathf.Sin(a), 0f, Mathf.Cos(a));
            Vector3 On(float up) => v.Touch(V(e.x, cut + 0.02f * Mathf.Sin(a * 2f) + up, e.z) + way * 0.3f, -way);
            Lean.Cord(more, Thread, 0.0042f, 4, On(0.034f) - way * 0.006f, On(0.028f) + way * 0.003f, On(0f) + way * 0.006f, On(-0.028f) + way * 0.003f, On(-0.034f) - way * 0.006f);
        }
        for (int i = 0; i < 5; i++)
        {
            Vector3 way = FingerWay(i, side), c = Middle(i, side) + way * (Tip(i) - 0.02f);
            more.Cord(Nail, 9, 9, t => c - V(0f, 0f, 0.0035f) + way * 0.075f * t + V(0f, 0f, 0.028f * t * t), (t, q) => 0.0125f * Mathf.Pow(Mathf.Max(0.0005f, 1f - t), 0.65f) * (0.65f + 0.35f * Mathf.Abs(Mathf.Cos(q * 2f * Mathf.PI))), Vector3.forward, (p, n, t, q) => Nail.Color * Mathf.Lerp(1f, 0.35f, t));
        }
        if (side > 0f) Ironwork.Hoop(more, Rust, w + V(0f, 0.09f, 0f), Vector3.up, 0.076f, 0.017f, 18, 7);
        return new GiantCast().Add(skin, 15000, null, Bent).Add(more, int.MaxValue, p => 0.4f, Bent).ToMesh("Arm" + (side < 0f ? " L" : " R"), binds);
    }

    // What is left of his chain, link by link; each hangs from the one before.
    public const float LinkLong = 0.105f;

    public static Sculpt ChainLink(int i)
    {
        var s = new Sculpt();
        Ironwork.Ring(s, Rust, V(0f, -LinkLong * 0.5f, 0f), i % 2 == 0 ? Vector3.right : Vector3.forward, Vector3.down, 0.066f, 0.038f, 0.011f, 14, 6);
        return s;
    }

    // ---- Legs. Bones: upper, lower, foot.

    public static Vector3 Hip(float side) => V(side * HipApart, HipHigh, 0f);
    public static Vector3 Knee(float side) => Hip(side) - V(0f, Thigh, 0f);
    public static Vector3 Ankle(float side) => Knee(side) - V(0f, Shin, 0f);

    public static Mesh Leg(float side, Matrix4x4[] binds)
    {
        // The left one was brought to him in two arms.
        float f = side > 0f ? 1f : 1.13f, x = side * HipApart;
        Vector3 h = Hip(side), k = Knee(side), a = Ankle(side);
        Volume v = new Volume().Limb(h, h - V(0f, 0.4f, 0f), 0.155f * f, 0.125f * f).Limb(h - V(0f, 0.4f, 0f), k, 0.12f * f, 0.078f * f, 0.05f).Ball(h + V(0f, -0.36f, 0.05f), V(0.1f, 0.26f, 0.09f) * f, 0.04f).Ball(k + V(0f, 0f, 0.035f), V(0.062f, 0.07f, 0.055f) * f, 0.03f)
            .Limb(k, k - V(0f, 0.2f, 0.01f), 0.075f * f, 0.085f * f, 0.04f).Ball(k + V(0f, -0.2f, -0.05f), V(0.075f, 0.17f, 0.075f) * f, 0.04f).Limb(k - V(0f, 0.2f, 0f), a + V(0f, 0.03f, 0f), 0.08f * f, 0.05f, 0.05f)
            .Ball(a, V(0.056f, 0.06f, 0.065f), 0.03f).Ball(V(x, 0.055f, -0.07f), V(0.06f, 0.055f, 0.07f), 0.03f).Limb(V(x, 0.07f, 0f), V(x + side * 0.01f, 0.05f, 0.17f), 0.062f, 0.045f, 0.04f).Limb(V(x - 0.045f, 0.04f, 0.17f), V(x + 0.05f, 0.036f, 0.15f), 0.036f, 0.034f, 0.03f);
        Vector3 Toe(int i) => V(x + side * (i * 0.031f - 0.06f), 0.03f - i * 0.002f, 0.19f - 0.0042f * i * i);
        for (int i = 0; i < 5; i++) v.Limb(Toe(i), Toe(i) + V(side * 0.006f * (i - 1f), -0.004f, 0.085f - i * 0.007f), i == 0 ? 0.03f : 0.0215f, i == 0 ? 0.025f : 0.017f, 0.01f).Ball(Toe(i) + V(0f, 0.012f, 0.036f), V(0.018f, 0.018f, 0.02f), 0.012f);
        v.Cut(Vector3.zero, Vector3.down, 0.008f).Crease(0.009f, -0.009f, k + V(side * 0.05f, -0.05f, 0.05f), k + V(side * 0.03f, -0.3f, 0.08f), a + V(0f, 0.12f, 0.055f), V(x, 0.09f, 0.1f)).Fold(p => 0.01f * (Flesh.Noise(p, 12f) - 0.5f));
        BoneWeight Bent(Vector3 p) => p.y > a.y + 0.2f ? GiantCast.Between(0, 1, Step(k.y + 0.09f, k.y - 0.08f, p.y)) : GiantCast.Between(1, 2, Step(a.y + 0.09f, a.y - 0.03f, p.y));
        var skin = new Sculpt();
        v.Fine(skin, Green, 0.0085f);
        float cut = k.y + (side < 0f ? 0.14f : -0.27f);
        Shade(skin, v, p =>
        {
            float seam = p.y - cut - 0.015f * Mathf.Sin(Mathf.Atan2(p.x - x, p.z) * 3f);
            Color own = seam < 0f == side < 0f ? Tan.Color : Green.Color;
            return Color.Lerp(Color.Lerp(own, Flesh.Of("#1a130e"), 0.65f * Step(0.22f, 0f, p.y)), Raw * 0.7f, 0.85f * Bell(seam, 0.012f));
        }, 0.035f);
        // The trousers end where they burst.
        Volume cloth = new Volume().Limb(h, h - V(0f, 0.4f, 0f), 0.178f * f, 0.155f * f).Limb(h - V(0f, 0.4f, 0f), k - V(0f, 0.12f, 0f), 0.15f * f, 0.14f * f, 0.05f);
        float Hem(Vector3 p) { float round = Mathf.Atan2(p.x - x, p.z); return k.y + (side < 0f ? 0.16f : -0.02f) + 0.075f * Flesh.Noise(V(round * 2.2f, side, 0f), 1.7f) + 0.05f * Mathf.Abs(Mathf.Sin(round * 5.5f)); }
        cloth.Fold(p => 0.014f * Mathf.Sin(Mathf.Atan2(p.x - x, p.z) * 7f + 5f * Flesh.Noise(p, 5f)) + 0.01f * (Flesh.Noise(p, 17f) - 0.5f)).Fold(p => 3f * Mathf.Max(0f, Hem(p) - p.y));
        var trousers = new Sculpt();
        cloth.Fine(trousers, Trousers, 0.0095f);
        trousers.Shade(0, (p, n, c) => c * (Mathf.Lerp(0.35f, 1.1f, Mathf.Clamp01(cloth.At(p + n * 0.03f) / 0.027f)) * (0.55f + 0.8f * Flesh.Noise(p, 9f)) * (n.y < -0.8f ? 0.2f : 1f)));
        var more = new Sculpt();
        for (int i = 0; i < 13; i++)
        {
            float round = i / 13f * 2f * Mathf.PI, y = cut + 0.015f * Mathf.Sin(round * 3f);
            Vector3 way = V(Mathf.Sin(round), 0f, Mathf.Cos(round));
            Vector3 On(float up) => v.Touch(V(x, y + up, 0f) + way * 0.35f, -way);
            Lean.Cord(more, Thread, 0.0046f, 4, On(0.036f) - way * 0.006f, On(0.03f) + way * 0.003f, On(0f) + way * 0.007f, On(-0.03f) + way * 0.003f, On(-0.036f) - way * 0.006f);
        }
        for (int i = 0; i < 5; i++)
        {
            Vector3 tip = Toe(i) + V(side * 0.006f * (i - 1f), 0.008f, 0.092f - i * 0.007f);
            float wide = i == 0 ? 0.016f : 0.011f;
            more.Cord(Nail, 7, 8, t => tip + V(0f, -0.012f * t * t, 0.034f * t), (t, q) => wide * Mathf.Pow(Mathf.Max(0.001f, 1f - t), 0.5f) * (0.5f + 0.5f * Mathf.Abs(Mathf.Cos(q * 2f * Mathf.PI))), Vector3.up, (p, n, t, q) => Nail.Color);
        }
        return new GiantCast().Add(skin, 9000, null, Bent).Add(trousers, 3200, p => 0.45f, p => GiantCast.Between(0, 1, 0.6f * Step(k.y + 0.09f, k.y - 0.1f, p.y))).Add(more, int.MaxValue, p => 0.4f, Bent).ToMesh("Leg" + (side < 0f ? " L" : " R"), binds);
    }
}
