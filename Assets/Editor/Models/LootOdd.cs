using System.Linq;
using UnityEngine;

// The loot that does something, see Quirks.
public static partial class LootModels
{
    // Nobody knows of what. Something presses against the shell from inside. 16 x 19 x 16 cm, and it grows.
    public static GameObject WarmEgg()
    {
        var model = new Model(Goods.Of(Good.Egg).Name);
        Paint shell = Paint.Of("#77705a", 0.3f), vein = Paint.Of("#4a1712", 0.35f), wet = Paint.Of("#2c100c", 0.6f), white = Paint.Of("#8c835f", 0.4f);
        var s = new Sculpt();
        Vector3 middle = V(0f, 0.1f, 0f);
        Vector3 On(float up, float around, float lift = 0f)
        {
            // Narrow above, wide below.
            float wide = (0.066f + lift) * (1f - 0.17f * Mathf.Sin(up)) * Mathf.Cos(up);
            return middle + V(Mathf.Sin(around) * wide, Mathf.Sin(up) * (0.088f + lift), Mathf.Cos(around) * wide);
        }
        s.Sheet(shell, (r, c) =>
        {
            float up = (r - 0.5f) * Mathf.PI * 0.999f, around = c * 2f * Mathf.PI, bulge = 0.007f * Mathf.Exp(-(Mathf.Pow(up - 0.15f, 2f) + Mathf.Pow(around - 5.6f, 2f)) * 7f);
            Vector3 at = On(up, around, bulge);
            return (at, V(Mathf.Sin(around) * Mathf.Cos(up), Mathf.Sin(up) * 0.75f, Mathf.Cos(around) * Mathf.Cos(up)).normalized);
        }, 13, 19);
        // Spots, the most where it is widest.
        s.Shade(0, (p, n, c) =>
        {
            float spot = Mathf.SmoothStep(0f, 1f, (Patches(p, 88f) - 0.52f) * 9f) * 0.75f;
            Color mixed = Color.Lerp(c, new Color(0.03f, 0.018f, 0.012f), spot);
            return new Color(mixed.r, mixed.g, mixed.b, c.a);
        });
        // Veins that run up from below and divide.
        foreach ((float a, float high, float way) in new[] { (0.35f, 0.75f, 1f), (1.5f, 0.45f, -1f), (2.7f, 0.8f, 1f), (3.9f, 0.5f, 1f), (5.1f, 0.95f, -1f) })
        {
            Vector3 At(float t, float aside) => On(Mathf.Lerp(-0.95f, high, t), a + way * 0.22f * Mathf.Sin(t * 5f) + aside, 0.0004f);
            Rod(s, vein, Enumerable.Range(0, 7).Select(i => At(i / 6f, 0f)).ToArray(), t => 0.0026f - 0.0019f * t, 3);
            Rod(s, vein, Enumerable.Range(0, 4).Select(i => At(0.45f + i * 0.14f, way * i * 0.13f)).ToArray(), t => 0.0017f - 0.0012f * t, 3);
        }
        // A crack, with a hole in it, and an eye behind that.
        Vector3 hole = On(0.32f, 0.12f, 0.0008f), look = (hole - middle).normalized;
        float[] corners = { 0.1f, 0.9f, 1.9f, 2.6f, 3.7f, 4.6f, 5.5f };
        Vector3 x = Vector3.Cross(Vector3.up, look).normalized, y = Vector3.Cross(look, x);
        int m = s.Add(hole + look * 0.0012f, look, Hollow), first = s.Count;
        foreach (float a in corners) s.Add(hole + (x * Mathf.Cos(a) + y * Mathf.Sin(a)) * (0.012f + 0.005f * Mathf.Sin(a * 3f)) + look * 0.0006f, look, Hollow);
        for (int i = 0; i < corners.Length; i++) s.Triangle(m, first + i, first + (i + 1) % corners.Length);
        Egg(s, Paint.Of("#8a7f35", 0.55f), hole + look * 0.0012f, V(0.0078f, 0.0062f, 0.002f), Quaternion.LookRotation(look), 5, 8);
        Egg(s, Hollow, hole + look * 0.0026f, V(0.0014f, 0.0052f, 0.0014f), Quaternion.LookRotation(look), 4, 5);
        foreach ((float up, float around, float up2, float around2) in new[] { (0.42f, 0.2f, 0.72f, 0.42f), (0.72f, 0.42f, 0.68f, 0.72f), (0.25f, 0.0f, 0.05f, -0.32f), (0.05f, -0.32f, -0.16f, -0.24f), (0.4f, 0.02f, 0.62f, -0.22f) }) Stroke(s, Hollow, On(up, around, 0.0009f), On(up2, around2, 0.0009f), look, 0.0013f);
        // The nest is of twigs, hair and one small bone.
        for (int i = 0; i < 14; i++)
        {
            float a = i * 0.449f * 3.1f, high = 0.009f + 0.018f * (i % 4) / 3f, far = 0.05f + 0.012f * (i % 3);
            Vector3 Ring(float t) => V(Mathf.Sin(a + t) * far, high + 0.007f * Mathf.Sin(t * 4f + i), Mathf.Cos(a + t) * far);
            Rod(s, i == 5 ? Bone : i % 3 == 0 ? Black : Wood.Times(1.3f), new[] { Ring(0f) * 1.12f, Ring(0.7f), Ring(1.4f) + V(0f, 0.004f, 0f), Ring(2f) * 1.14f + V(0f, 0.008f, 0f) }, t => i == 5 ? 0.0042f : 0.0032f, 3);
        }
        Transform whole = model.Part("Whole", null, Vector3.zero, s);

        // What is left: shells, a dark pool, and what was in it.
        var broken = new Sculpt();
        broken.Sheet(wet, (r, c) =>
        {
            float a = c * 2f * Mathf.PI, far = r * (0.1f + 0.022f * Mathf.Sin(a * 3f + 1f) + 0.012f * Mathf.Sin(a * 7f));
            return (V(Mathf.Sin(a) * far, 0.0065f * (1f - r * r * r), Mathf.Cos(a) * far), V(Mathf.Sin(a) * r * 0.3f, 1f, Mathf.Cos(a) * r * 0.3f).normalized);
        }, 5, 20);
        foreach ((float px, float pz, float turn, float lean, float size) in new[] { (-0.045f, -0.02f, 10f, 150f, 1f), (0.05f, -0.035f, 130f, 25f, 0.8f), (0.065f, 0.045f, 220f, 160f, 0.55f), (-0.06f, 0.055f, 300f, 35f, 0.5f), (0.01f, 0.085f, 60f, 20f, 0.4f) })
            foreach (float side in Sides)
            {
                Quaternion way = Quaternion.Euler(0f, turn, 0f) * Quaternion.Euler(lean, 0f, 0f);
                broken.Sheet(side > 0f ? shell : white, (r, c) =>
                {
                    float up = Mathf.Lerp(0.35f + 0.22f * Mathf.Abs(Mathf.Sin(c * 11f)), Mathf.PI / 2f, r), a = c * 2f * Mathf.PI;
                    Vector3 n = V(Mathf.Cos(up) * Mathf.Sin(a), Mathf.Sin(up), Mathf.Cos(up) * Mathf.Cos(a));
                    return (V(px, 0.02f * size + 0.012f, pz) + way * ((n - V(0f, 0.65f, 0f)) * ((0.056f + side * 0.0006f) * size)), way * n * side);
                }, 4, 12);
            }
        // Curled up, all skin.
        Paint skin = Paint.Of("#5d3a30", 0.45f);
        Rod(broken, skin, new[] { V(-0.012f, 0.012f, 0.03f), V(0.014f, 0.02f, 0.022f), V(0.022f, 0.021f, -0.004f), V(0.004f, 0.016f, -0.022f), V(-0.02f, 0.009f, -0.018f) }, t => 0.0145f - 0.009f * t, 6);
        Egg(broken, skin, V(-0.022f, 0.019f, 0.036f), V(0.018f, 0.014f, 0.015f), Quaternion.Euler(0f, -30f, 12f), 6, 8);
        Egg(broken, Hollow, V(-0.03f, 0.023f, 0.047f), V(0.0042f, 0.0042f, 0.003f), null, 4, 6);
        for (int i = 0; i < 3; i++) Rod(broken, skin, 0.0024f, 3, V(0.004f + i * 0.004f, 0.015f, 0.03f - i * 0.004f), V(0.016f + i * 0.007f, 0.012f, 0.046f - i * 0.003f), V(0.012f + i * 0.01f, 0.006f, 0.058f - i * 0.004f));
        Transform pieces = model.Part("Pieces", null, Vector3.zero, broken);
        var egg = model.Root.AddComponent<EggLook>();
        (egg.Whole, egg.Pieces) = (whole.gameObject, pieces.gameObject);
        return model.Save();
    }

    // From a ball where nobody took them off again. The face turns on its stick. 19 x 38 x 10 cm.
    public static GameObject Mask()
    {
        var model = new Model(Goods.Of(Good.Mask).Name);
        var stand = new Sculpt();
        stand.Lathe(Wood, Vector3.zero, Vector3.up, 14, P(0f, 0f), P(0.048f, 0f), P(0.05f, 0.008f), P(0.03f, 0.018f), P(0.0115f, 0.028f), P(0.0095f, 0.05f), P(0.0125f, 0.1f), P(0.0095f, 0.15f), P(0.0165f, 0.17f), P(0.009f, 0.182f), P(0.0075f, 0.235f), P(0f, 0.236f));
        Rod(stand, Brass, Circle(V(0f, 0.052f, 0f), V(0.0105f, 0f, 0f), V(0f, 0f, 0.0105f), 8), _ => 0.0025f, 4);
        Soil(stand, 0, 0.5f);
        model.Part("Stick", null, Vector3.zero, stand);

        var s = new Sculpt();
        Paint face = Paint.Of("#8f866d", 0.28f), rouge = Paint.Of("#5a1512", 0.2f), glow = Paint.Of("#9c8f3a", 0.5f), ribbon = Paint.Of("#360f10", 0.08f);
        const float Wide = 0.078f, High = 0.112f, Deep = 0.058f;
        Vector3 Face(float x, float y, float lift = 0.0008f)
        {
            float w = Wide * (y < 0f ? 1f - 0.42f * Mathf.Pow(-y / High, 1.8f) : 1f - 0.1f * Mathf.Pow(y / High, 2f)), left = Mathf.Max(0f, 1f - x * x / (w * w)) * Mathf.Max(0f, 1f - Mathf.Pow(Mathf.Abs(y) / High, 3.4f) * 0.75f);
            // Cheeks pushed up by the smile, and hollows for the eyes.
            float cheek = 0.009f * Mathf.Exp(-(Mathf.Pow(Mathf.Abs(x) - 0.041f, 2f) + Mathf.Pow(y + 0.012f, 2f)) / 0.0004f), socket = -0.01f * Mathf.Exp(-(Mathf.Pow(Mathf.Abs(x) - 0.03f, 2f) * 0.8f + Mathf.Pow(y - 0.026f, 2f) * 1.5f) / 0.0003f), chin = 0.008f * Mathf.Exp(-(x * x + Mathf.Pow(y + 0.092f, 2f)) / 0.0005f);
            return V(x, y, Deep * Mathf.Sqrt(left) + cheek + socket + chin + lift);
        }
        // The front, and the dark inside that nobody should look into.
        foreach (float side in Sides)
            s.Sheet(side > 0f ? face : Paint.Of("#17110d", 0.1f), (r, c) =>
            {
                float y = Mathf.Lerp(-High, High, r), w = Wide * (y < 0f ? 1f - 0.42f * Mathf.Pow(-y / High, 1.8f) : 1f - 0.1f * Mathf.Pow(y / High, 2f)), top = Mathf.Sqrt(Mathf.Max(0.12f, 1f - Mathf.Pow(Mathf.Abs(y) / High, 5f))), x = Mathf.Sin((c * 2f - 1f) * Mathf.PI / 2f) * w * top;
                Vector3 dx = Face(x + 0.003f, y) - Face(x - 0.003f, y), dy = Face(x, y + 0.003f) - Face(x, y - 0.003f), n = Vector3.Cross(dx, dy).normalized;
                if (n.z < 0f) n = -n;
                return (Face(x, y, side > 0f ? 0f : -0.003f), n * side);
            }, 15, 17);
        s.Prism(face, Face(0f, -0.024f, -0.004f), P(0.0105f, 0.011f), Face(0f, -0.024f, -0.004f) + V(0f, 0.05f, 0f), P(0.0045f, 0.004f), Quaternion.Euler(-10f, 0f, 0f));
        foreach (float side in Sides)
        {
            // Slits that go up at the ends. Far back in them something is a little lighter.
            Egg(s, Hollow, Face(side * 0.031f, 0.026f, 0.001f), V(0.0205f, 0.0088f, 0.004f), Quaternion.Euler(0f, side * 24f, side * 16f), 5, 10);
            Egg(s, glow, Face(side * 0.029f, 0.0255f, 0.0044f), V(0.0036f, 0.0036f, 0.0015f), null, 4, 6);
            Rod(s, Black, new[] { Face(side * 0.012f, 0.045f), Face(side * 0.031f, 0.058f), Face(side * 0.055f, 0.053f) }, t => 0.0028f - 0.0016f * t, 4);
            Egg(s, rouge, Face(side * 0.045f, -0.012f, -0.0012f), V(0.0125f, 0.0125f, 0.0025f), Quaternion.Euler(0f, side * 38f, 0f), 4, 9);
            Rod(s, ribbon, new[] { Face(side * 0.073f, 0.022f, 0f), V(side * 0.092f, 0f, -0.004f), V(side * 0.086f, -0.05f, 0.004f), V(side * 0.096f, -0.1f, -0.002f) }, t => 0.0032f, 3);
        }
        // The smile goes on where the face stops, and is stitched there.
        float Low(float u) => -0.066f + 0.043f * u * u;
        float Up(float u) => Low(u) + 0.021f * Mathf.Pow(Mathf.Max(0f, 1f - u * u), 0.6f);
        s.Sheet(Hollow, (r, c) => (Face((c * 2f - 1f) * 0.057f, Mathf.Lerp(Low(c * 2f - 1f), Up(c * 2f - 1f), r), 0.0016f), Vector3.forward), 3, 15);
        for (int i = 0; i < 13; i++)
        {
            float u = (i + 0.5f) / 6.5f - 1f, half = (Up(u) - Low(u)) * 0.23f;
            if (i != 8) Block(s, Bone.Times(0.72f), Face(u * 0.057f, Up(u) - half * 1.05f, 0.0014f), V(0.0036f, half, 0.0018f), Quaternion.Euler(0f, u * 42f, 0f));
        }
        Stroke(s, Hollow, Face(0.012f, 0.108f), Face(0.024f, 0.062f), Vector3.forward, 0.0013f);
        Stroke(s, Hollow, Face(0.024f, 0.062f), Face(0.017f, 0.04f), Vector3.forward, 0.001f);
        Stroke(s, Hollow, Face(0.022f, 0.07f), Face(0.046f, 0.08f), Vector3.forward, 0.0009f);
        Flake(s, 0, "#2b2218", 0.34f, 22f);
        Soil(s, 0, 0.35f);
        // Its pivot is the top of the stick, just behind the nose.
        model.Root.AddComponent<MaskLook>().Face = model.Part("Face", null, V(0f, 0.262f, 0f), s);
        return model.Save();
    }

    // Too big for a chest, and held together with iron. 15 x 19 x 13 cm.
    public static GameObject Heart()
    {
        var s = new Sculpt();
        Paint flesh = Paint.Of("#3f100e", 0.42f), pipe = Paint.Of("#55211a", 0.38f), fat = Paint.Of("#6b5836", 0.35f), dark = Paint.Of("#1a0707", 0.4f);
        Quaternion lies = Quaternion.Euler(0f, 0f, 17f);
        Vector3 On(float up, float a, float lift = 0f)
        {
            // Wide above with a dent for the two halves, and a blunt point below.
            float y = Mathf.Sin(up), wide = Mathf.Cos(up) * (y > 0f ? 1f : 1f - 0.34f * y * y), lump = 1f + 0.06f * Mathf.Sin(a * 2f + 0.6f) + 0.045f * Mathf.Sin(up * 6f + a * 3f);
            Vector3 p = V(Mathf.Sin(a) * wide * (0.066f + lift) * lump, y * (0.074f + lift), Mathf.Cos(a) * wide * (0.052f + lift) * lump);
            p.y -= 0.013f * Mathf.Clamp01(y) * Mathf.Exp(-p.x * p.x / 0.0004f);
            return V(0f, 0.073f, 0f) + lies * p;
        }
        s.Sheet(flesh, (r, c) =>
        {
            float up = (r - 0.5f) * Mathf.PI * 0.998f, a = c * 2f * Mathf.PI;
            Vector3 at = On(up, a), n = Vector3.Cross(On(up, a + 0.05f) - On(up, a - 0.05f), On(Mathf.Min(1.56f, up + 0.05f), a) - On(Mathf.Max(-1.56f, up - 0.05f), a)).normalized, away = at - V(0f, 0.073f, 0f);
            return (at, Vector3.Dot(n, away) < 0f ? -n : n);
        }, 13, 19);
        s.Shade(0, (p, n, c) => { Color d = Color.Lerp(c, new Color(0.02f, 0.005f, 0.006f), Mathf.Clamp01(Patches(p, 34f) * 1.5f - 0.5f)); return new Color(d.r, d.g, d.b, c.a); });
        // Vessels over it, each beside a line of old fat.
        foreach ((float a, float turn) in new[] { (0.25f, 0.5f), (1.6f, -0.6f), (2.9f, 0.7f), (4.4f, -0.5f), (5.5f, 0.4f) })
        {
            Rod(s, fat, Enumerable.Range(0, 6).Select(i => On(0.9f - i * 0.36f, a + turn * i * 0.16f, 0.0008f)).ToArray(), t => 0.0048f - 0.0036f * t, 4);
            Rod(s, dark, Enumerable.Range(0, 6).Select(i => On(0.85f - i * 0.36f, a + 0.07f + turn * i * 0.19f, 0.0032f)).ToArray(), t => 0.0028f - 0.002f * t, 3);
        }
        // Cut off, not neatly. The holes are still dark.
        void Pipe(float thick, params Vector3[] path)
        {
            Vector3[] at = path.Select(p => V(0f, 0.073f, 0f) + lies * p).ToArray();
            Vector3 end = at[at.Length - 1], way = (end - at[at.Length - 2]).normalized;
            Lean.Cord(s, pipe, at, t => thick * (1f + 0.12f * Mathf.Sin(t * 9f)), 8);
            s.Lathe(pipe.Times(0.7f), end, way, 8, P(thick * 1.12f, -0.002f), P(thick * 1.16f, 0.003f), P(thick * 0.72f, 0.002f));
            s.Lathe(Hollow, end, way, 8, P(thick * 0.78f, 0.0022f), P(0f, 0.001f));
        }
        Pipe(0.0155f, V(0.012f, 0.05f, 0.004f), V(0.014f, 0.085f, 0.004f), V(-0.006f, 0.108f, 0f), V(-0.034f, 0.104f, -0.004f));
        Pipe(0.0125f, V(-0.022f, 0.045f, 0.012f), V(-0.026f, 0.072f, 0.016f), V(-0.018f, 0.09f, 0.03f));
        Pipe(0.0105f, V(0.04f, 0.04f, -0.004f), V(0.05f, 0.07f, -0.008f), V(0.055f, 0.086f, -0.006f));
        Pipe(0.007f, V(0.014f, 0.088f, 0.002f), V(0.022f, 0.108f, 0f), V(0.024f, 0.122f, 0f));
        // The band has a lock of its own, and has grown in.
        Rod(s, Iron, Enumerable.Range(0, 17).Select(i => On(0.12f + 0.12f * Mathf.Sin(i / 16f * 2f * Mathf.PI), i / 16f * 2f * Mathf.PI, 0.0022f)).ToArray(), _ => 0.0042f, 4);
        Rod(s, Iron, Enumerable.Range(0, 9).Select(i => On(1.1f - i * 0.29f, 0.95f, 0.0022f)).ToArray(), _ => 0.0036f, 4);
        Vector3 plate = On(0.2f, 0.95f, 0.007f), out_ = (plate - V(0f, 0.073f, 0f)).normalized;
        Quaternion front = Quaternion.LookRotation(out_);
        Block(s, Iron, plate, V(0.013f, 0.0165f, 0.005f), front);
        Stroke(s, Hollow, plate + front * V(0f, 0.006f, 0.0056f), plate + front * V(0f, -0.009f, 0.0056f), out_, 0.0028f);
        for (int i = 0; i < 6; i++)
        {
            Vector3 root = On(0.12f + 0.12f * Mathf.Sin(i * 1.05f + 0.4f), i * 1.05f + 0.4f, 0.004f), away = (root - V(0f, 0.073f, 0f)).normalized;
            s.Lathe(Iron, root, away, 4, P(0.0042f, 0f), P(0f, 0.014f));
        }
        // It lies on what ran out of it.
        float low = s.Points.Min(p => p.y);
        for (int i = 0; i < s.Count; i++) s.Points[i] -= V(0f, low, 0f);
        return Save(Good.Heart, s, 0.22f);
    }

    // Nailed shut by somebody in a hurry, from outside. Standing on its foot, 42 x 113 x 31 cm.
    public static GameObject SmallCoffin()
    {
        var s = new Sculpt();
        Paint plank = Paint.Of("#33231a", 0.12f).Worn(Pattern.Wood, 0.45f, 2.2f), lid = plank.Times(1.25f), raw = Paint.Of("#6a5136", 0.05f), rope = Paint.Of("#5d4d34", 0.05f), nail = Iron.Times(0.8f);
        // Half as wide as this at these heights.
        float[] y = { 0f, 0.66f, 0.95f }, x = { 0.118f, 0.2f, 0.122f };
        const float Back = -0.135f, Front = 0.105f;
        float WideAt(float high) => high < y[1] ? Mathf.Lerp(x[0], x[1], high / y[1]) : Mathf.Lerp(x[1], x[2], (high - y[1]) / (y[2] - y[1]));
        void Side(Paint paint, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 out_) => Stonework.Flat(s, paint, out_, a, b, c, d);
        void Box(Paint paint, float back, float front, float more)
        {
            for (int i = 0; i < 2; i++)
                foreach (float side in Sides)
                {
                    float w = side * (x[i] + more), w2 = side * (x[i + 1] + more), low = y[i] - (i == 0 ? more : 0f), high = y[i + 1] + (i == 1 ? more : 0f);
                    if (more > 0f && i == 0) low = 0f;
                    Side(paint.Times(i == 0 ? 0.92f : 0.8f), V(w, low, back), V(w2, high, back), V(w2, high, front), V(w, low, front), V(side, 0f, 0f));
                }
            foreach (float z in new[] { back, front })
                for (int i = 0; i < 2; i++)
                    Side(paint, V(-x[i] - more, i == 0 ? 0f : y[i], z), V(x[i] + more, i == 0 ? 0f : y[i], z), V(x[i + 1] + more, y[i + 1] + (i == 1 ? more : 0f), z), V(-x[i + 1] - more, y[i + 1] + (i == 1 ? more : 0f), z), V(0f, 0f, z == front ? 1f : -1f));
            Side(paint.Times(0.7f), V(-x[2] - more, y[2] + more, back), V(x[2] + more, y[2] + more, back), V(x[2] + more, y[2] + more, front), V(-x[2] - more, y[2] + more, front), Vector3.up);
            Side(paint.Times(0.5f), V(-x[0] - more, 0f, back), V(x[0] + more, 0f, back), V(x[0] + more, 0f, front), V(-x[0] - more, 0f, front), Vector3.down);
        }
        Box(plank, Back, Front, 0f);
        // The lid sticks out a little, and does not lie flat any more.
        Box(lid, Front + 0.004f, Front + 0.024f, 0.012f);
        const float Face = Front + 0.0245f;
        // Three boards make the lid.
        foreach (float at in new[] { -0.062f, 0.058f }) Stroke(s, Hollow, V(at * 1.05f, 0.005f, Face), V(at, 0.95f, Face), Vector3.forward, 0.0022f);
        // Rows of nails, half of them bent over.
        for (int i = 0; i < 13; i++)
            foreach (float side in Sides)
            {
                float high = 0.03f + i * 0.075f;
                Vector3 at = V(side * (WideAt(high) - 0.004f + 0.004f * Mathf.Sin(i * 5f)), high, Face);
                if (i % 3 == 1) Rod(s, nail, 0.0024f, 4, at, at + V(0f, 0f, 0.012f), at + V(-side * 0.014f, 0.006f * Mathf.Sin(i * 3f), 0.015f));
                else Lean.Head(s, nail, at, Vector3.forward, 0.0058f, 0.003f);
            }
        // Two boards across it, for what they were worth.
        foreach ((float high, float turn) in new[] { (0.29f, 5f), (0.74f, -8f) })
        {
            float half = WideAt(high) + 0.016f;
            Lean.Slab(s, raw.Times(0.6f).Worn(Pattern.Wood, 0.5f, 3f), V(0f, high, Face + 0.008f), V(half, 0.027f, 0.008f), 0.002f, Quaternion.Euler(0f, 0f, turn));
            foreach (float side in Sides) foreach (float up in Sides) Lean.Head(s, nail, V(0f, high, Face + 0.0162f) + Quaternion.Euler(0f, 0f, turn) * V(side * (half - 0.022f), up * 0.012f, 0f), Vector3.forward, 0.0062f, 0.0035f);
        }
        // It broke through between them, from inside. Four fingers did not fit any further.
        Vector3 hole = V(0.03f, 0.545f, Face + 0.0006f);
        int m = s.Add(hole, Vector3.forward, Hollow), first = s.Count;
        float[] far = { 0.052f, 0.026f, 0.041f, 0.024f, 0.047f, 0.03f, 0.056f, 0.022f, 0.036f, 0.027f };
        for (int i = 0; i < far.Length; i++) s.Add(hole + V(Mathf.Cos(i * 0.628f) * far[i] * 0.72f, Mathf.Sin(i * 0.628f) * far[i] * 1.25f, 0f), Vector3.forward, Hollow);
        for (int i = 0; i < far.Length; i++) s.Triangle(m, first + i, first + (i + 1) % far.Length);
        for (int i = 0; i < 7; i++)
        {
            Quaternion way = Quaternion.Euler(0f, 0f, i * 51f + 14f);
            Rod(s, raw, new[] { hole + way * V(0.034f, 0f, 0f), hole + way * V(0.026f, 0.002f, 0.012f), hole + way * V(0.014f + i % 3 * 0.004f, 0f, 0.022f) }, t => 0.0052f * (1.05f - t), 3);
        }
        for (int i = 0; i < 4; i++)
        {
            Vector3 root = hole + V(-0.021f + i * 0.0135f, -0.028f - 0.004f * Mathf.Sin(i * 1.1f + 0.3f), -0.004f);
            Rod(s, Bone, new[] { root, root + V(0f, 0.004f, 0.024f), root + V(0.001f, -0.016f, 0.036f), root + V(0.001f, -0.036f, 0.031f) }, t => 0.0062f - 0.0028f * t, 5);
        }
        // Scratches where it tried before.
        for (int i = 0; i < 9; i++) Stroke(s, raw, V(-0.085f + i % 5 * 0.012f, 0.42f + i / 5 * 0.2f, Face + 0.0006f), V(-0.075f + i % 5 * 0.013f, 0.36f + i / 5 * 0.2f + 0.01f * Mathf.Sin(i * 4f), Face + 0.0006f), Vector3.forward, 0.0016f);
        // And a rope around it all, twice.
        foreach (float high in new[] { 0.13f, 0.155f })
        {
            float w = WideAt(high) + 0.017f;
            Rod(s, rope, new[] { V(-w, high, Back - 0.006f), V(w, high + 0.004f, Back - 0.006f), V(w, high + 0.008f, Face + 0.005f), V(-w, high + 0.002f, Face + 0.005f), V(-w, high, Back - 0.006f) }, _ => 0.0068f, 5);
        }
        Rod(s, rope, 0.0062f, 5, V(0.05f, 0.145f, Face + 0.008f), V(0.062f, 0.158f, Face + 0.016f), V(0.075f, 0.12f, Face + 0.012f), V(0.07f, 0.07f, Face + 0.008f));
        Egg(s, rope, V(0.054f, 0.15f, Face + 0.011f), V(0.017f, 0.013f, 0.011f), null, 5, 7);
        // Its number, in chalk.
        foreach ((Vector2 a, Vector2 b) in new[] { (P(0.03f, 0.88f), P(0.03f, 0.83f)), (P(0.012f, 0.88f), P(-0.014f, 0.878f)), (P(-0.014f, 0.878f), P(0.002f, 0.858f)), (P(0.002f, 0.858f), P(-0.016f, 0.843f)), (P(-0.016f, 0.843f), P(0.012f, 0.83f)) }) Stroke(s, Paint.Of("#8d8672", 0.02f), V(a.x, a.y, Face + 0.0008f), V(b.x, b.y, Face + 0.0008f), Vector3.forward, 0.0026f);
        // Long enough for two people to walk behind each other.
        for (int i = 0; i < s.Count; i++) s.Points[i] = Vector3.Scale(s.Points[i], V(1f, 1.18f, 1f));
        return Save(Good.Coffin, s, 0.45f);
    }
}
