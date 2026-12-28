using System;
using UnityEngine;

// The head of the giant: the face of Host.cs from so close by that the paint has cracks, the wood has a grain, and something alive looks out of the holes.
public static class GiantHead
{
    public static readonly float[] Sides = { -1f, 1f };
    // Everything about the mouth is the same as in the grin of Host: half its width, the lower lip, how far the corners rise, how far it stands open.
    const float Half = 0.076f, Bottom = 0.068f, Rise = 0.036f, Open = 0.023f, Around = 0.092f;
    const float Thick = 0.0065f, Gap = 0.0009f, EyeSize = 0.027f;
    const int Teeth = 17;

    static readonly Paint Wood = Paint.Of("#d0c9b8", 0.34f).With(Pattern.Painted, "#4a3018", 1f), Raw = Paint.Of("#3c2817", 0.2f).With(Pattern.Painted, "#3a2412", 1f), Ink = Paint.Of("#0d0a09", 0.45f).With(Pattern.Painted, "#4a3018", 1f),
        Own = Paint.Of("#5b5145", 0.3f).With(Pattern.Meat, "#2f1a20", 1f), Lid = Paint.Of("#86695c", 0.45f).With(Pattern.Meat, "#3d1a1f", 1f), Gum = Paint.Of("#5a1c1c", 0.9f).With(Pattern.Meat, "#2a070c", 1f), Throat = Paint.Of("#2c0a0c", 0.85f).With(Pattern.Meat, "#0c0203", 1f),
        Tooth = Paint.Of("#b3a27a", 0.8f).With(Pattern.Enamel, "#3a2410", 1f), Thread = Paint.Of("#17110d", 0.15f).With(Pattern.Weave, "#050403", 1.4f), Split = Paint.Of("#050302", 0.05f), Lash = Paint.Of("#0a0807", 0.4f),
        Hair = Paint.Of("#1a1512", 0.55f).With(Pattern.Strands, "#4a4238", 1f), Silk = Paint.Of("#4a1218", 0.4f).With(Pattern.Weave, "#16050a", 2f), Spit = Paint.Of("#8a8272", 0.95f).With(Pattern.Meat, "#4a4038", 1f);

    static readonly Volume shape = Face().Limb(V(0f, 0.212f, 0.11f), V(0f, 0.144f, 0.139f), 0.0078f, 0.0104f, 0.014f);

    // Host.Shape, drawn longer and smoother: from right below, his cheeks would be two potatoes.
    static Volume Face()
    {
        Volume face = new Volume().Ball(V(0f, 0.225f, 0f), V(0.108f, 0.128f, 0.122f)).Ball(V(0f, 0.1f, 0.025f), V(0.076f, 0.108f, 0.087f), 0.07f).Ball(V(0f, 0.004f, 0.064f), V(0.031f, 0.027f, 0.031f), 0.05f);
        foreach (float side in Sides) face.Ball(V(side * 0.064f, 0.146f, 0.066f), V(0.027f, 0.023f, 0.029f), 0.04f).CarveBall(V(side * 0.089f, 0.08f, 0.075f), V(0.02f, 0.038f, 0.03f), 0.045f);
        return face;
    }

    public static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

    static float Smooth(float from, float to, float v) => Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((v - from) / (to - from)));

    static float Melt(float a, float b, float k) { float h = Mathf.Clamp01(0.5f + 0.5f * (b - a) / k); return Mathf.Lerp(b, a, h) - k * h * (1f - h); }

    // What both have.
    static float Both(float a, float b, float k) => -Melt(-a, -b, k);

    // A volume of any rule, inside a box.
    public static Volume Of(Vector3 low, Vector3 high, Func<Vector3, float> rule)
    {
        Vector3 along = high - low;
        return new Volume().Limb(low, high, 0.001f, 0.001f).Fold(p => rule(p) - ((p - low - along * Mathf.Clamp01(Vector3.Dot(p - low, along) / along.sqrMagnitude)).magnitude - 0.001f));
    }

    // Skin makes its cells smaller than it is asked.
    public static void Fine(this Volume volume, Sculpt sculpt, Paint paint, float cell) => volume.Skin(sculpt, paint, cell / 0.65f);

    // A sheet that looks away from a place, whichever way it was drawn.
    public static void Away(this Sculpt sculpt, Vector3 from, Paint paint, int rows, int columns, Func<float, float, Vector3> at, Func<Vector3, Vector3, float, float, Color> tint)
    {
        Vector3 middle = at(0.47f, 0.31f), down = at(0.48f, 0.31f) - middle, across = at(0.47f, 0.32f) - middle;
        sculpt.Hide(paint, rows, columns, at, tint, Vector3.Dot(Vector3.Cross(down * 1000f, across * 1000f), middle - from) < 0f);
    }

    // ---- The mask

    // From -1 to 1 between the corners of the mouth.
    static float Along(Vector3 p) => Mathf.Atan2(p.x, p.z - 0.02f) * Around / Half;

    static float Rest(float u) => Bottom + Rise * Mathf.Min(u * u, 1.3f);

    static float Opening(float u) => Open * Mathf.Pow(Mathf.Max(0f, 1f - u * u), 0.6f);

    // Below zero inside the mouth.
    static float Mouth(Vector3 p)
    {
        if (p.z < 0.02f) return 1f;
        float u = Along(p), half = Opening(u) / 2f;
        return (Mathf.Abs(p.y - Rest(u) - half) - half) * 0.8f + 0.05f * Mathf.Max(0f, Mathf.Abs(u) - 0.98f);
    }

    static float Slot(float y) => Mathf.LerpUnclamped(0.031f, 0.0595f, (y + 0.02f) / 0.11f);

    // Below zero in the piece of wood that is the chin, which hangs on two pins and comes down.
    static float Chin(Vector3 p) => Mathf.Max(Mathf.Abs(p.x) - Slot(p.y), p.y - Rest(Along(p)) - 0.001f);

    static float Eye(Vector3 p)
    {
        if (p.z < 0.03f) return 1f;
        float side = p.x < 0f ? -1f : 1f;
        Vector3 q = Quaternion.Euler(0f, 0f, side * -9f) * (p - V(side * 0.045f, 0.2f, p.z));
        // A little pointed at the ends, as if it was once meant to be kind.
        float lift = q.y - 0.003f * Mathf.Pow(q.x / 0.029f, 2f);
        return (new Vector2(q.x / 0.0295f, lift / 0.024f).magnitude - 1f) * 0.024f;
    }

    static float Outside(Vector3 p)
    {
        float x = Mathf.Abs(p.x), d = shape.At(p) - 0.0045f;
        if (p.z < 0.02f || d > 0.03f) return d;
        // Wings of the nose, and two holes a player looks straight into.
        d = Melt(d, (p - V(p.x < 0f ? -0.0115f : 0.0115f, 0.1405f, 0.1335f)).magnitude - 0.0058f, 0.008f);
        d = Both(d, 0.003f - (V(x, p.y, p.z) - V(0.0062f, Mathf.Clamp(p.y, 0.12f, 0.1385f), 0.1385f)).magnitude, 0.002f);
        // The groove from the nose to the corner of the mouth, as if the smile was pressed into it.
        float line = Mathf.Min(Beside(x, p.y, 0.0195f, 0.151f, 0.047f, 0.1335f), Beside(x, p.y, 0.047f, 0.1335f, 0.071f, 0.1125f));
        d += 0.0024f * Mathf.Exp(-line * line / 3.2e-5f);
        // The groove under the nose, a brow that was carved, a dimple in the chin.
        d += 0.0016f * Mathf.Exp(-p.x * p.x / 1.6e-5f) * Smooth(0.098f, 0.106f, p.y) * Smooth(0.128f, 0.12f, p.y);
        d -= 0.003f * Mathf.Exp(-Mathf.Pow((p.y - 0.238f - 0.012f * Mathf.Sin(Mathf.Clamp01(x / 0.09f) * Mathf.PI)) / 0.0075f, 2f)) * Smooth(0.006f, 0.02f, x) * Smooth(0.088f, 0.07f, x);
        d += 0.0016f * Mathf.Exp(-(p.x * p.x + Mathf.Pow(p.y - 0.018f, 2f)) / 2.6e-5f);
        // Lips of wood around the mouth, and a rim around the eyes.
        float lip = Mouth(p), eye = Eye(p);
        d -= 0.0015f * Mathf.Exp(-Mathf.Pow((lip - 0.0026f) / 0.0024f, 2f));
        d += 0.0009f * Mathf.Exp(-Mathf.Pow((lip - 0.0085f) / 0.0016f, 2f));
        return d - 0.0016f * Mathf.Exp(-Mathf.Pow((eye - 0.0025f) / 0.0028f, 2f)) + 0.0012f * Mathf.Exp(-Mathf.Pow((eye - 0.0078f) / 0.0018f, 2f));
    }

    static float Beside(float x, float y, float ax, float ay, float bx, float by)
    {
        Vector2 p = new Vector2(x - ax, y - ay), along = new Vector2(bx - ax, by - ay);
        return (p - along * Mathf.Clamp01(Vector2.Dot(p, along) / along.sqrMagnitude)).magnitude;
    }

    static float Behind(Vector3 p) => Vector3.Dot(p - V(0f, 0.15f, 0.022f), V(0f, 0.158f, -0.987f));

    static float Upper(Vector3 p)
    {
        float outside = Outside(p), d = Both(outside, -(outside + Thick), 0.001f);
        d = Both(d, -Eye(p), 0.0022f);
        d = Both(d, -Mouth(p), 0.002f);
        return Both(Both(d, Gap - Chin(p), 0.001f), Behind(p), 0.002f);
    }

    static float Lower(Vector3 p)
    {
        float outside = Outside(p);
        return Both(Both(Both(outside, -(outside + 0.012f), 0.001f), Chin(p) + Gap, 0.0016f), Behind(p), 0.002f);
    }

    // It has been dropped once, and somebody sewed it.
    static readonly float[] crack = { 0.03f, 0.323f, 0.036f, 0.302f, 0.031f, 0.284f, 0.041f, 0.266f, 0.039f, 0.25f, 0.047f, 0.236f, 0.0455f, 0.2235f }, twig = { 0.031f, 0.284f, 0.02f, 0.276f, 0.016f, 0.266f, 0.007f, 0.262f };

    // How much paint has come off: around holes, on what sticks out, where it broke, and where a hand always held it.
    static float Worn(Vector3 p)
    {
        float front = Smooth(0.02f, 0.05f, p.z), worn = 0.02f;
        worn += 0.34f * Smooth(0.0045f, -0.001f, Eye(p)) + 0.4f * Smooth(0.003f, -0.002f, Mouth(p)) + 0.3f * Smooth(0.0035f, 0f, Mathf.Abs(Chin(p)));
        worn += 0.34f * Mathf.Exp(-(p - V(0f, 0.146f, 0.153f)).sqrMagnitude / 6e-5f) + 0.3f * Mathf.Exp(-(p - V(0f, 0.004f, 0.1f)).sqrMagnitude / 5e-4f);
        float broken = 1f;
        for (int i = 0; i + 3 < crack.Length; i += 2) broken = Mathf.Min(broken, Beside(p.x, p.y, crack[i], crack[i + 1], crack[i + 2], crack[i + 3]));
        worn += 0.36f * Smooth(0.011f, 0f, broken) * front;
        // One tear has run from his left eye every night, and took the paint along.
        worn += 0.36f * Mathf.Exp(-Mathf.Pow((p.x + 0.047f + 0.004f * Mathf.Sin(p.y * 90f)) / 0.0036f, 2f)) * Smooth(0.108f, 0.13f, p.y) * Smooth(0.19f, 0.18f, p.y) * front;
        return Mathf.Lerp(0.75f, worn, front) + 0.12f * (Flesh.Noise(p, 38f) - 0.5f);
    }

    static Color Painting(Vector3 p, Vector3 n, Color color)
    {
        float x = Mathf.Abs(p.x);
        // Nobody painted the inside.
        if ((V(x, p.y, p.z) - V(0.0062f, Mathf.Clamp(p.y, 0.12f, 0.1385f), 0.1385f)).magnitude < 0.0042f) return Flesh.Of("#0a0504");
        if (Outside(p) < -0.0022f) return Raw.Color * (0.5f + 0.3f * Flesh.Noise(p, 60f));
        color = Color.Lerp(color, Flesh.Of("#a03a30"), 0.55f * Smooth(1.05f, 0.35f, new Vector2((x - 0.064f) / 0.027f, (p.y - 0.144f) / 0.022f).magnitude + 0.25f * (Flesh.Noise(p, 55f) - 0.5f)));
        // Red lips, painted wider than they are.
        color = Color.Lerp(color, Flesh.Of("#6e1814"), 0.94f * Smooth(0.0056f, 0.0044f, Mouth(p) + 0.0012f * (Flesh.Noise(p, 140f) - 0.5f)));
        // Black around the eyes has been running.
        float run = Mathf.Exp(-Mathf.Pow((x - 0.047f + 0.004f * Mathf.Sin(p.y * 90f)) / 0.0042f, 2f)) * Smooth(0.125f, 0.175f, p.y) * Smooth(0.2f, 0.185f, p.y);
        color = Color.Lerp(color, Flesh.Of("#120d0b"), Mathf.Max(0.85f * Smooth(0.0052f, 0.0022f, Eye(p)), p.x < 0f ? 0.6f * run : 0.3f * run));
        // Grease and soot in everything that is carved.
        float deep = Mathf.Clamp01((shape.At(p) - 0.0045f) / -0.004f) * 0.25f + 0.5f * Smooth(0.0036f, 0f, Mathf.Abs(Chin(p)));
        return Color.Lerp(color, Flesh.Of("#1c130b"), deep) * (0.93f + 0.12f * Flesh.Noise(p, 30f));
    }

    // The wood itself gives way. It should not be able to.
    public static Vector3 Grinned(Vector3 p)
    {
        if (p.z < 0.01f) return p;
        float u = Along(p), side = Mathf.Sign(p.x), far = Mathf.Abs(u) - 0.98f, high = p.y - Rest(u);
        float corner = Mathf.Exp(-far * far / 0.16f - high * high / 0.0009f), upper = Smooth(-0.004f, 0.012f, high - Opening(u) * 0.5f) * Mathf.Exp(-high * high / 0.0012f) * Smooth(1.2f, 0.7f, Mathf.Abs(u));
        float cheek = Mathf.Exp(-(Mathf.Pow(Mathf.Abs(p.x) - 0.064f, 2f) + Mathf.Pow(p.y - 0.15f, 2f)) / 7e-4f);
        return p + V(side * 0.0075f, 0.0115f, 0.0035f) * corner + V(0f, 0.006f, 0.001f) * upper + V(side * 0.0015f, 0.0045f, 0.0035f) * cheek;
    }

    public static Vector3 Afraid(Vector3 p)
    {
        if (p.z < 0f) return p;
        float x = Mathf.Abs(p.x), front = Smooth(0f, 0.06f, p.z);
        float brow = Mathf.Exp(-Mathf.Pow((x - 0.022f) / 0.03f, 2f) - Mathf.Pow((p.y - 0.25f) / 0.026f, 2f)), outer = Mathf.Exp(-Mathf.Pow((x - 0.075f) / 0.024f, 2f) - Mathf.Pow((p.y - 0.246f) / 0.024f, 2f));
        float hole = Mathf.Exp(-Mathf.Pow((x - 0.042f) / 0.03f, 2f) - Mathf.Pow((p.y - 0.222f) / 0.014f, 2f)), corner = Mathf.Exp(-Mathf.Pow((x - 0.07f) / 0.022f, 2f) - Mathf.Pow((p.y - 0.1f) / 0.024f, 2f));
        return p + V(0f, 0.0165f * brow - 0.0055f * outer + 0.0045f * hole - 0.011f * corner, 0.003f * brow) * front;
    }

    public static GiantCast Mask()
    {
        Volume upper = Of(V(-0.13f, -0.035f, -0.005f), V(0.13f, 0.36f, 0.17f), Upper).Crease(0.0011f, 0.0045f, OnFront(crack)).Crease(0.0009f, 0.003f, OnFront(twig));
        var wood = new Sculpt();
        upper.Fine(wood, Wood, 0.00145f);
        wood.Shade(0, Painting);
        var cast = new GiantCast().Add(wood, 23500, Worn, null, Grinned, Afraid);

        var on = new Sculpt();
        Volume whole = Of(V(-0.13f, -0.03f, -0.005f), V(0.13f, 0.36f, 0.17f), Outside);
        on.Line(whole, Split, 0.0011f, OnFront(crack));
        on.Line(whole, Split, 0.0008f, OnFront(twig));
        Sewn(on, whole, 0.0125f, 0.0062f, 5, OnFront(crack));
        // The corners of the grin were sewn shut, and it did not help.
        foreach (float side in Sides)
            for (int i = 0; i < 4; i++)
            {
                float u = side * (0.83f + i * 0.062f), angle = u * Half / Around, mid = Rest(u) + Opening(u) / 2f, far = Opening(u) / 2f + 0.0062f, slant = 0.02f * Mathf.Sin(i * 2.6f + side);
                Vector3 a = OnFace(angle + slant, mid + far), b = OnFace(angle - slant, mid - far), out_ = V(Mathf.Sin(angle), 0f, Mathf.Cos(angle));
                Rope(on, Needle.Bow(a - out_ * 0.0018f, (a + b) / 2f + out_ * 0.0034f, b - out_ * 0.0018f), 0.00095f);
            }
        cast.Add(on);

        // Eyebrows that never come down: strokes of a brush that lost hairs.
        var brows = new Sculpt();
        foreach (float side in Sides)
            for (int k = 0; k < 7; k++)
            {
                float from = 0.02f + 0.0035f * Mathf.Abs(Mathf.Sin(k * 5.1f)), to = 0.074f - 0.012f * Mathf.Abs(Mathf.Sin(k * 3.7f + side)), off = (k - 3f) * 0.00125f;
                var path = new float[26];
                for (int i = 0; i < 13; i++)
                {
                    float x = Mathf.Lerp(from, to, i / 12f), high = (x - 0.02f) / 0.054f;
                    (path[i * 2], path[i * 2 + 1]) = (side * x, 0.2485f + Mathf.Sin(high * Mathf.PI) * 0.015f + (side > 0f ? 0.009f : 0f) + off * Mathf.Lerp(1.25f, 0.35f, high));
                }
                brows.Line(whole, Ink, Mathf.Lerp(0.0021f, 0.0012f, Mathf.Abs(k - 3f) / 3f), OnFront(path));
            }
        return cast.Add(brows, int.MaxValue, p => 0.16f + 0.14f * Flesh.Noise(p, 60f));
    }

    static Vector3 March(Vector3 from, Vector3 way)
    {
        for (int i = 0; i < 600; i++)
        {
            float d = Outside(from);
            if (d < 0.0001f) return from;
            from += way * Mathf.Max(d * 0.6f, 0.0001f);
        }
        throw new InvalidOperationException("The face has no place here: " + from);
    }

    static Vector3 OnFace(float angle, float y) { Vector3 away = V(Mathf.Sin(angle), 0f, Mathf.Cos(angle)); return March(V(0f, y, 0.02f) + away * 0.2f, -away); }

    static Vector3[] OnFront(float[] xy)
    {
        var path = new Vector3[xy.Length / 2];
        for (int i = 0; i < path.Length; i++) path[i] = March(V(xy[i * 2], xy[i * 2 + 1], 0.25f), Vector3.back);
        return path;
    }

    // Two strands around each other.
    static void Rope(Sculpt sculpt, Vector3[] path, float thick)
    {
        const int Steps = 9;
        for (int strand = 0; strand < 2; strand++)
        {
            var own = new Vector3[Steps];
            for (int i = 0; i < Steps; i++)
            {
                float t = i / (Steps - 1f), turn = t * 11f + strand * Mathf.PI;
                Vector3 along = (Flesh.On(path, Mathf.Min(1f, t + 0.05f)) - Flesh.On(path, Mathf.Max(0f, t - 0.05f))).normalized, x = Vector3.Cross(along, V(0.3f, 0.2f, 0.93f)).normalized, y = Vector3.Cross(along, x);
                own[i] = Flesh.Bent(path, t) + (x * Mathf.Cos(turn) + y * Mathf.Sin(turn)) * thick * 0.55f;
            }
            sculpt.Tube(Thread, own, _ => thick * 0.72f, 4);
        }
    }

    // Holes drilled on both sides of a crack, with cord through them.
    static void Sewn(Sculpt sculpt, Volume face, float apart, float wide, int seed, Vector3[] path)
    {
        var random = new System.Random(seed);
        float Odd(float size) => ((float)random.NextDouble() * 2f - 1f) * size;
        for (float t = 0.07f; t < 0.95f; t += apart / 0.105f)
        {
            Vector3 at = Flesh.On(path, t), up = face.Normal(at), along = (Flesh.On(path, t + 0.03f) - Flesh.On(path, t - 0.03f)).normalized, side = Vector3.Cross(up, along).normalized;
            Vector3 half = (side + along * Odd(0.35f)) * (wide * (1f + Odd(0.2f))), a = at + half, b = at - half;
            a -= face.Normal(a) * face.At(a);
            b -= face.Normal(b) * face.At(b);
            foreach (Vector3 end in new[] { a, b }) sculpt.Lathe(Split, end - up * 0.0006f, up, 9, new Vector2(0.0017f, 0f), new Vector2(0.0015f, 0.0009f), new Vector2(0f, 0.0009f));
            Rope(sculpt, Needle.Bow(a - up * 0.0012f, (a + b) / 2f + up * 0.0042f, b - up * 0.0012f), 0.0009f);
        }
    }

    public static readonly Vector3 Hinge = V(0f, 0.108f, 0f);

    // The chin, around its hinge.
    public static GiantCast Chin()
    {
        Volume lower = Of(V(-0.075f, -0.04f, 0f), V(0.075f, 0.115f, 0.15f), Lower);
        var wood = new Sculpt();
        lower.Fine(wood, Wood, 0.00145f);
        wood.Shade(0, Painting);
        // The sides, which only show when it comes down, are bare.
        wood.Shade(0, (p, n, c) => Color.Lerp(c, Raw.Color * 0.8f, Smooth(-0.0022f, -0.0012f, Chin(p)) * Smooth(-0.0007f, -0.002f, Outside(p))));
        wood.Move(0, -Hinge, Quaternion.identity, 1f);
        return new GiantCast().Add(wood, 6500, p => Worn(p + Hinge));
    }

    // ---- What is behind it

    // A place in the real mouth: along it, up and down, and how far behind the wood.
    static Vector3 In(float u, float y, float deep) { float angle = u * Half / Around; return OnFace(angle, y) - V(Mathf.Sin(angle), 0f, Mathf.Cos(angle)) * deep; }

    static float Bite(float u) => Rest(u) + Opening(Mathf.Min(1f, Mathf.Abs(u) * 0.93f)) * 0.47f;

    // Bones: 0 is the head, 1 the jaw.
    public static GiantCast Mouth()
    {
        var cast = new GiantCast();
        var random = new System.Random(5);
        float Odd(float size) => ((float)random.NextDouble() * 2f - 1f) * size;
        foreach (bool isUpper in new[] { true, false })
        {
            float way = isUpper ? -1f : 1f, back = isUpper ? 0.0092f : 0.0112f;
            BoneWeight bone = GiantCast.Between(isUpper ? 0 : 1, 0, 0f);
            var white = new Sculpt();
            for (int i = 0; i < Teeth; i++)
            {
                float u = ((i + 0.5f) / Teeth * 2f - 1f) * 1.02f, length = 0.0158f + Odd(0.0014f) - 0.0035f * u * u, wide = 0.0056f + Odd(0.0004f), yaw = Odd(8f), lean = Odd(0.07f), own = (float)random.NextDouble();
                // One is dead, one is short, one is gold.
                bool isGold = isUpper && i == 4, isEye = i == 5 || i == 11;
                Color color = isGold ? Flesh.Of("#a07a2c") : isUpper && i == 12 ? Flesh.Of("#4b3a26") : Color.Lerp(Flesh.Of("#cbbd98"), Flesh.Of("#a88d52"), own);
                Vector3 tip = In(u, Bite(u) - way * (isUpper && i == 9 ? 0.0042f : 0.0004f + 0.0011f * own), back), root = In(u, Bite(u) - way * length, back + 0.0018f + Odd(0.0007f));
                Vector3 outward = Quaternion.Euler(0f, yaw, 0f) * V(root.x, 0f, root.z - 0.02f).normalized, along = tip - root, across = Vector3.Cross(outward, along).normalized + along.normalized * lean;
                white.Away((root + tip) / 2f, isGold ? Paint.Of("#a07a2c", 0.62f, 0.9f) : Tooth, 8, 13, (r, c) =>
                {
                    // Rows lie close together at the tip, where it is worn round.
                    r = 1f - Mathf.Pow(1f - r, 2.6f);
                    float angle = c * 2f * Mathf.PI, x = Mathf.Cos(angle), z = Mathf.Sin(angle);
                    // Narrow at the gum, broad below, worn round at the tip; the eye teeth come to a point.
                    float end = Mathf.Sqrt(Mathf.Max(0f, 1f - Mathf.Pow(r, isEye ? 4f : 20f))), body = Mathf.Lerp(isUpper ? 1f : 0.92f, 1f, Mathf.SmoothStep(0f, 1f, r * 1.7f)) * end;
                    x = Mathf.Sign(x) * Mathf.Pow(Mathf.Abs(x), 0.48f);
                    float notch = 0.0007f * Mathf.Max(0f, Mathf.Sin(x * 5f + own * 9f)) * Smooth(0.7f, 1f, r);
                    return root + along * (r + (isEye ? 0.14f * r * r : 0f)) - along.normalized * notch + across * (x * wide * body) + outward * (z * 0.0036f * Mathf.Lerp(1f, 0.6f, r) * end);
                }, (p, n, r, c) => Color.Lerp(Flesh.Of("#2a170c"), color, Smooth(0.12f, 0.55f, r + 0.2f * (Flesh.Noise(p, 240f) - 0.5f))) * (0.8f + 0.3f * own));
            }
            // Gold keeps its shine: only what has the pattern of a tooth can be worn.
            cast.Add(white, int.MaxValue, p => 0.14f + 0.45f * Smooth(0.006f, 0.012f, Mathf.Abs(p.y - Bite(Along(p)))), _ => bone);

            var gums = new Sculpt();
            gums.Away(V(0f, 0.09f, 0f), Gum, 7, 86, (r, c) =>
            {
                float u = (c * 2f - 1f) * 1.03f, tooth = Mathf.Abs(Mathf.Sin((u / 1.02f + 1f) * 0.5f * Teeth * Mathf.PI)), edge = Bite(u) - way * ((isUpper ? 0.0072f : 0.0084f) - 0.002f * u * u + 0.0026f * tooth);
                float swell = Mathf.Sin(Mathf.Clamp01(r * 1.25f) * Mathf.PI * 0.62f);
                return In(u, edge - way * r * 0.021f, back - 0.0052f * swell * (0.75f + 0.25f * tooth) + 0.0014f + 0.006f * Smooth(0.75f, 1f, Mathf.Abs(u)));
            }, (p, n, r, c) => Color.Lerp(Flesh.Of("#6b2320"), Flesh.Of("#3b0e12"), Smooth(0.1f, 0.8f, r) * 0.8f + 0.25f * Flesh.Noise(p, 90f)) * Mathf.Lerp(0.55f, 1f, Smooth(0f, 0.12f, r)));
            cast.Add(gums, int.MaxValue, null, _ => bone);
        }

        // The dark behind the teeth: a bag that goes from one jaw to the other and swallows.
        var bag = new Sculpt();
        bag.Away(V(0f, 0.09f, -0.3f), Throat, 15, 27, (r, c) =>
        {
            float u = (c * 2f - 1f) * 1.06f, deep = Mathf.Sin(r * Mathf.PI), y = Mathf.Lerp(Bite(u) + 0.021f, Bite(u) - 0.021f, r);
            Vector3 p = In(u, y, 0.013f);
            return Vector3.Lerp(p, V(p.x * 0.25f, Mathf.Lerp(0.1f, 0.075f, r), -0.012f), deep * 0.9f);
        }, (p, n, r, c) => Color.Lerp(Throat.Color, Flesh.Of("#040102"), Smooth(0.09f, 0.045f, p.z)) * (1f - 0.3f * Mathf.Sin(r * 40f)));
        cast.Add(bag, int.MaxValue, null, p => GiantCast.Between(0, 1, Smooth(0.105f, 0.065f, p.y)));

        // The tongue has not finished yet.
        Vector3[] lies = { V(0f, 0.052f, 0.01f), V(0f, 0.071f, 0.032f), V(0.001f, 0.078f, 0.056f), V(0.002f, 0.0755f, 0.08f), V(0.003f, 0.071f, 0.0965f) };
        var tongue = new Sculpt();
        tongue.Cord(Gum, 19, 16, t => Flesh.Bent(lies, t), (r, c) =>
        {
            float x = Mathf.Cos(c * 2f * Mathf.PI), y = Mathf.Sin(c * 2f * Mathf.PI), slim = Mathf.Sqrt(Mathf.Max(0f, 1f - Mathf.Pow(r, 6f)));
            return 0.0235f * slim * (0.34f + 0.66f * Mathf.Abs(x) - 0.1f * Flesh.Bell(x, 0.25f) + 0.02f * Mathf.Sin(r * 70f) * Mathf.Abs(y)) + 1e-5f;
        }, V(0f, 1f, 0.1f), (p, n, r, c) => Color.Lerp(Flesh.Of("#4a171c"), Flesh.Of("#7a3a36"), r) * (0.7f + 0.5f * Flesh.Noise(p, 160f)));
        cast.Add(tongue, int.MaxValue, null, _ => GiantCast.Between(1, 0, 0f));

        // Threads of spit that hold on to both rows.
        var spit = new Sculpt();
        foreach (float u in new[] { -0.71f, -0.44f, -0.37f, -0.08f, 0.21f, 0.52f, 0.6f, 0.79f })
        {
            Vector3 a = In(u, Bite(u) + 0.0035f, 0.0075f), b = In(u + 0.03f * Mathf.Sin(u * 40f), Bite(u) - 0.0035f, 0.0075f);
            spit.Cord(Spit, 9, 5, t => Vector3.Lerp(a, b, t), (r, c) => 0.00016f + 0.0011f * Mathf.Pow(Mathf.Abs(r * 2f - 1f), 3f), V(0f, 0.1f, 1f), (p, n, r, c) => Spit.Color);
        }
        return cast.Add(spit, int.MaxValue, null, p => GiantCast.Between(0, 1, Smooth(0.0035f, -0.0035f, p.y - Bite(Along(p)))));
    }

    // His own face, only where a hole shows it, and everything the mask leaves free: ears, hair, the hat, the ribbon.
    public static GiantCast Rest()
    {
        var cast = new GiantCast();
        Volume own = Face();
        foreach (float side in Sides)
        {
            own.CarveBall(V(side * 0.044f, 0.2f, 0.1f), V(0.036f, 0.03f, 0.045f), 0.008f);
            Quaternion turn = Quaternion.Euler(0f, side * 28f, side * -8f);
            own.Ball(V(side * 0.116f, 0.175f, -0.012f), V(0.0115f, 0.04f, 0.026f), 0.01f, turn).CarveBall(V(side * 0.127f, 0.179f, -0.003f), V(0.0065f, 0.027f, 0.0155f), 0.005f, turn).CarveBall(V(side * 0.119f, 0.168f, 0.004f), V(0.011f, 0.007f, 0.006f), 0.004f, turn);
        }
        // No chin of his own: the wooden one swings back through that place when his mouth opens.
        own.CarveBall(V(0f, 0.015f, 0.115f), V(0.09f, 0.065f, 0.065f), 0.01f).CarveBall(V(0f, 0.085f, 0.1f), V(0.085f, 0.045f, 0.055f), 0.01f).Cut(V(0f, 0.3f, 0f), Vector3.up);
        own.Fold(p => 0.008f * Smooth(0.01f, 0.05f, p.z));
        var skin = new Sculpt();
        own.Fine(skin, Own, 0.0024f);
        skin.Shade(0, (p, n, c) => Color.Lerp(Color.Lerp(c, Flesh.Of("#30161a"), 0.8f * Smooth(0.035f, 0.015f, new Vector2(Mathf.Abs(p.x) - 0.044f, p.y - 0.2f).magnitude) * Smooth(0.02f, 0.05f, p.z)), Flesh.Of("#120a08"), 0.6f * Smooth(0.03f, 0.09f, p.z) * Smooth(0.16f, 0.13f, p.y)) * (0.8f + 0.4f * Flesh.Noise(p, 45f)));
        cast.Add(skin, 2800);

        var hair = new Sculpt();
        Host.HairShape().Fine(hair, Hair, 0.0026f);
        cast.Add(hair, 1900);

        // A few came loose.
        var loose = new Sculpt();
        foreach ((float angle, float y, float seed) in new[] { (96f, 0.27f, 1f), (-99f, 0.262f, 2f), (-92f, 0.246f, 3f), (104f, 0.23f, 4f), (-110f, 0.222f, 5f), (118f, 0.214f, 6f) })
        {
            Vector3 away = Quaternion.Euler(0f, angle, 0f) * Vector3.forward, from = V(0f, y, -0.012f) + away * 0.108f;
            loose.Tube(Lash, Needle.Bow(from, from + away * 0.016f + V(0f, -0.004f, 0.01f), from + away * 0.012f + V(0f, -0.036f, 0.004f + 0.004f * Mathf.Sin(seed))), t => Mathf.Lerp(0.0005f, 0.0002f, t), 4);
        }
        cast.Add(loose);
        Hat(cast);
        Ribbon(cast);
        return cast;
    }

    static void Hat(GiantCast cast)
    {
        Quaternion turn = Quaternion.Euler(6f, 0f, -8f);
        Vector3 foot = V(0.012f, 0.312f, 0.01f), up = turn * Vector3.up;
        var cloth = new Sculpt();
        cloth.Lathe(GiantBody.Uniform, foot, up, 56, new Vector2(0.09f, 0.012f), new Vector2(0.0945f, 0.001f), new Vector2(0.0975f, 0.0045f), new Vector2(0.098f, 0.05f), new Vector2(0.1f, 0.086f), new Vector2(0.099f, 0.095f), new Vector2(0.094f, 0.101f), new Vector2(0.07f, 0.1035f), new Vector2(0f, 0.1035f));
        // The seam around the lid, with a stitch every few millimetres.
        for (int i = 0; i < 40; i++)
        {
            float a = i * Mathf.PI / 20f, b = a + 0.09f;
            Vector3 At(float angle, float lift) => foot + turn * (V(Mathf.Sin(angle), 0f, Mathf.Cos(angle)) * (0.1003f + lift) + V(0f, 0.09f, 0f));
            cloth.Tube(GiantBody.Thread, 0.0006f, 3, At(a, -0.0002f), At((a + b) / 2f, 0.0006f), At(b, -0.0002f));
        }
        cast.Add(cloth, int.MaxValue, p => 0.35f + 0.5f * Flesh.Noise(p, 24f));
        var gold = new Sculpt();
        foreach (float high in new[] { 0.0065f, 0.0285f }) GiantBody.Braid(gold, 58, 0.0017f, t => foot + turn * (V(Mathf.Sin(t * 2f * Mathf.PI), 0f, Mathf.Cos(t * 2f * Mathf.PI)) * 0.1008f + V(0f, high, 0f)));
        gold.Lathe(GiantBody.Gold, foot, up, 56, new Vector2(0.0975f, 0.0075f), new Vector2(0.1005f, 0.0085f), new Vector2(0.1009f, 0.0175f), new Vector2(0.1006f, 0.0265f), new Vector2(0.098f, 0.0275f));
        gold.Lathe(GiantBody.Gold, foot + up * 0.102f, up, 22, new Vector2(0.0125f, 0f), new Vector2(0.0135f, 0.003f), new Vector2(0.0118f, 0.0085f), new Vector2(0.0075f, 0.0125f), new Vector2(0f, 0.0142f));
        cast.Add(gold);
    }

    // From the edge of the mask around the head, tied by somebody who takes his time.
    static void Ribbon(GiantCast cast)
    {
        var silk = new Sculpt();
        Vector3 knot = V(0f, 0.205f, -0.1405f);
        foreach (float side in Sides)
        {
            Vector3 On(float t)
            {
                float angle = Mathf.Lerp(64f, 180f, t) * Mathf.Deg2Rad;
                return V(side * Mathf.Sin(angle) * 0.1215f, Mathf.Lerp(0.222f, 0.205f, t), -0.012f + Mathf.Cos(angle) * 0.1265f);
            }
            silk.Away(V(0f, 0.2f, 0f), Silk, 20, 5, (r, c) => On(r) + V(0f, (c - 0.5f) * 0.017f, 0f) + (On(r) - V(0f, 0.2f, -0.01f)).normalized * (0.0012f * Mathf.Sin(c * Mathf.PI)), (p, n, r, c) => Silk.Color * (0.7f + 0.5f * Mathf.Sin(c * Mathf.PI)));
            Vector3[] loop = { knot, knot + V(side * 0.022f, 0.02f, -0.012f), knot + V(side * 0.045f, 0.018f, -0.01f), knot + V(side * 0.05f, 0.004f, -0.004f), knot + V(side * 0.03f, -0.006f, -0.006f), knot, knot + V(side * 0.021f, -0.052f, -0.002f), knot + V(side * 0.024f, -0.082f, 0.004f) };
            silk.Cord(Silk, 22, 6, t => Flesh.Bent(loop, t), (r, c) => 0.0035f * (0.35f + 0.65f * Mathf.Abs(Mathf.Cos(c * 2f * Mathf.PI))), Vector3.forward, (p, n, r, c) => Silk.Color);
        }
        silk.Box(Silk, knot + V(0f, 0f, -0.004f), V(0.0085f, 0.0085f, 0.006f), 0.004f, null, 2);
        cast.Add(silk);
    }

    // ---- Eyes

    public static Vector3 EyeAt(float side) => V(side * 0.044f, 0.2f, 0.081f);

    // White and cornea in one skin: the shader looks through it. Rows lie close together in front.
    public static GiantCast Ball()
    {
        Paint paint = Paint.Of("#b0a484", 0.95f).With(Pattern.Eyeball, "#7f8f86", EyeSize);
        var ball = new Sculpt();
        ball.Away(Vector3.zero, paint, 26, 45, (r, c) =>
        {
            float angle = Mathf.Lerp(0.0005f, 112f, Mathf.Pow(r, 1.25f)) * Mathf.Deg2Rad, around = c * 2f * Mathf.PI, z = Mathf.Cos(angle), wide = Mathf.Sin(angle);
            // The cornea is a smaller ball that comes out of the large one.
            float bulge = z > 0f ? 0.092f * Mathf.Pow(Mathf.Max(0f, 1f - Mathf.Pow(wide / 0.47f, 2f)), 1.35f) : 0f;
            return V(Mathf.Cos(around) * wide, Mathf.Sin(around) * wide, z + bulge) * EyeSize;
        }, (p, n, r, c) => paint.Color);
        return new GiantCast().Add(ball);
    }

    // A piece of a hollow ball around the eye, from its wet edge up and back. Turned around x by Giant.
    public static GiantCast LidOf(float side, bool isUpper)
    {
        float up = isUpper ? 1f : -1f;
        var lid = new Sculpt();
        lid.Away(Vector3.zero, Lid, 17, 37, (r, c) =>
        {
            float across = Mathf.Lerp(-76f, 76f, c) * Mathf.Deg2Rad;
            // First the inside, then around the edge, then out over the skin.
            float edge = Mathf.Clamp01((r - 0.1f) / 0.2f), high = r < 0.1f ? Mathf.Lerp(7f, 0f, r / 0.1f) : r < 0.3f ? 0f : Mathf.Pow((r - 0.3f) / 0.7f, 1.5f) * 95f;
            float lift = Mathf.Lerp(1.018f, 1.088f, edge), round = Mathf.Sin(edge * Mathf.PI) * 2.6f;
            // A fold where it goes in, bags below, and small wrinkles that run along.
            lift += 0.02f * Smooth(6f, 13f, high) - (isUpper ? 0.036f : 0.022f) * Mathf.Exp(-Mathf.Pow((high - (isUpper ? 23f : 15f)) / 3.6f, 2f)) + (isUpper ? 0.012f : 0.03f) * Mathf.Exp(-Mathf.Pow((high - 32f) / 10f, 2f));
            lift += 0.0042f * Mathf.Sin(high * 1.35f + 2.2f * Mathf.Sin(across * 3f + side)) * Smooth(3f, 9f, high) + 0.004f * Mathf.Sin(across * 23f + high * 0.2f) * Smooth(12f, 0f, high) * edge;
            float turn = (high - round + 1.5f * Mathf.Sin(across * 2f + side) * Smooth(10f, 0f, high)) * up * Mathf.Deg2Rad;
            return V(Mathf.Sin(across), Mathf.Cos(across) * Mathf.Sin(turn), Mathf.Cos(across) * Mathf.Cos(turn)) * (EyeSize * lift);
        }, (p, n, r, c) =>
        {
            // The wet red edge, then thin skin that is nearly blue, then somebody who never slept.
            Color skin = Color.Lerp(Flesh.Of("#7d2620"), Flesh.Of("#6a4d47"), Smooth(0.24f, 0.4f, r));
            return Color.Lerp(skin, Flesh.Of("#3a2028"), 0.75f * Smooth(0.38f, 0.75f, r)) * (0.75f + 0.5f * Flesh.Noise(p, 190f));
        });
        var cast = new GiantCast().Add(lid);

        // The line of tears between the edge and the ball.
        var tears = new Sculpt();
        var wet = new Vector3[17];
        for (int i = 0; i < wet.Length; i++)
        {
            float a = Mathf.Lerp(-62f, 62f, i / 16f) * Mathf.Deg2Rad, turn = -0.2f * up * Mathf.Deg2Rad;
            wet[i] = V(Mathf.Sin(a), Mathf.Cos(a) * Mathf.Sin(turn), Mathf.Cos(a) * Mathf.Cos(turn)) * (EyeSize * 1.014f);
        }
        tears.Tube(Spit, wet, _ => isUpper ? 0.0006f : 0.001f, 5);
        cast.Add(tears);

        // Lashes, stuck together, and some are gone.
        var lashes = new Sculpt();
        int count = isUpper ? 23 : 15;
        for (int i = 0; i < count; i++)
        {
            float own = Flesh.Noise(V(i * 3.7f, side * 5f, up), 1f);
            if (own < 0.24f) continue;
            float a = (Mathf.Lerp(-60f, 60f, (i + 0.5f) / count) + 5f * (own - 0.5f)) * Mathf.Deg2Rad, length = (isUpper ? 0.0125f : 0.0062f) * (0.65f + 0.7f * own);
            Vector3 root = V(Mathf.Sin(a), 0f, Mathf.Cos(a)) * (EyeSize * 1.07f), away = V(Mathf.Sin(a * 1.35f), 0f, Mathf.Cos(a * 1.35f));
            lashes.Tube(Lash, Needle.Bow(root, root + away * length * 0.62f + V(0f, -0.12f * up * length, 0f), root + away * length * 0.72f + V(0.12f * Mathf.Sin(i * 5f) * length, up * length * 0.5f, 0f)), t => Mathf.Lerp(0.00052f, 0.00008f, t), 3);
        }
        return cast.Add(lashes);
    }
}
