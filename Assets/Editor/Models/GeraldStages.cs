using System;
using System.Linq;
using UnityEngine;
using static Stonework;

// Gerald himself, in five bodies: a wreck, patched up, on his feet, everybody's friend, and nearly the man of the portrait. Every body has the same points, so he can grow from the one into the other while everybody looks (Face.Shape.Become).
// The sizes are those of GeraldShape. With and without his behind he has another belly. His head is in GeraldHead.
public static partial class GeraldShop
{
    const int Bodies = GeraldShape.Stages;
    // What his skin counts for against an ordinary part: everybody looks at it from close by.
    const float Worth = 3f, Sleeves = 12f;
    public const string Himself = "Gerald at the window";

    // By body, from the wreck to the last. The two halves of him that never met before become one.
    static readonly Paint Velvet = Paint.Of("#5c0f1b", 0.08f).With(Pattern.Cloth, "#22040a", 2f), Ermine = Paint.Of("#b9b09b", 0.05f), Linen = Paint.Of("#b3a88c", 0.05f).With(Pattern.Cloth, "#7a6c50", 3f), Shirt = Paint.Of("#b8b2a2", 0.08f), Bow = Paint.Of("#8c1420", 0.3f), Leather = Paint.Of("#3a2415", 0.25f).With(Pattern.Leather, "#170d07", 5f),
        Dried = Paint.Of("#3d0b08", 0.25f), Raw = Paint.Of("#5a1614", 0.45f), Rib = Paint.Of("#8b7d60", 0.15f), Vein = Paint.Of("#6a0f1e", 0.5f, 0f, 0.1f), Heart = Paint.Of("#9c1016", 0.6f, 0f, 0.5f), Blush = Paint.Of("#b04a3c", 0.15f), Metal = Paint.Of("#c99a2e", 0.7f, 0.85f, 0.12f);
    static readonly Paint[] Greens = { Paint.Of("#454b45", 0.05f), Paint.Of("#4c543e", 0.08f), Paint.Of("#59653f", 0.12f), Paint.Of("#74804f", 0.2f), Paint.Of("#8d8271", 0.24f) }, Tans = { Paint.Of("#504945", 0.05f), Paint.Of("#654b3b", 0.08f), Paint.Of("#80573f", 0.12f), Paint.Of("#a86c4c", 0.2f), Paint.Of("#94826f", 0.24f) },
        Coats = { Paint.Of("#23302e", 0.03f).With(Pattern.Flowers, "#3c3626", 14f), Holiday, Paint.Of("#28605a", 0.06f).With(Pattern.Flowers, "#8a6f34", 13f), Paint.Of("#86601a", 0.2f).With(Pattern.Cloth, "#513709", 3f), Velvet },
        Hairs = { Paint.Of("#5e5a50", 0.03f), Beard, Paint.Of("#42382b", 0.08f), Paint.Of("#35231a", 0.3f), Paint.Of("#15100f", 0.5f) };

    static GeraldShape Of(int k) => GeraldShape.OfStage(k);
    static float Pick(int k, params float[] of) => of[k];
    static float Bell(float x, float wide) => Mathf.Exp(-x * x / (wide * wide));

    static GameObject Prisoner()
    {
        var model = new Model(Himself);
        Transform body = model.Joint("Body", null, Hips);
        // Without and with his behind.
        model.Grown("Shirt", body, Vector3.zero, Worth, Enumerable.Range(0, 8).Select(i =>
        {
            int k = i < 4 ? i : i - 3;
            float tall = Of(k).Tall;
            Sculpt torso = Torso(k, i > 3);
            return (torso, new[] { ("Breath", torso.Bent(torso.Count, p => p + GeraldSpine.Breath(p, tall))), ("Slump", torso.Bent(torso.Count, p => p + GeraldSpine.Slump(p, tall))) });
        }).ToArray());
        Transform chest = model.Joint("Chest", body, V(0f, GeraldBody.ChestAt, 0f));
        Transform head = Head(model, body);
        for (int k = 0; k < Bodies; k++)
        {
            DressChest(model, chest, k);
            DressHead(model, head, k);
        }
        foreach (float side in Sides) Arm(model, body, side, side < 0f ? " L" : " R");
        // The board he sits on, with its two ropes.
        var seat = new Sculpt();
        Lean.Slab(seat, Board, Hips + V(0f, -0.1f, 0f), V(0.27f, 0.1f, 0.014f), 0.005f, Quaternion.Euler(0f, 0f, 2f) * Quaternion.Euler(-90f, 0f, 0f));
        foreach (float side in Sides) Lean.Cord(seat, Rope, 0.011f, 5, Hips + V(side * 0.245f, -0.13f, 0f), Hips + V(side * 0.245f, 0.6f, -0.03f), Hips + V(side * 0.2f, 2.6f, -0.08f));
        model.Part("Seat", null, Vector3.zero, seat);
        return model.Save();
    }

    // ---- His body

    // Where his shirt is: up from 0 to 1, and around. In the space of his hips.
    static Vector3 Cloth(int k, bool isWhole, float t, float a, float over)
    {
        GeraldShape build = Of(k);
        float chest = build.Wide * 1.03f, more = isWhole ? 1f : 0f, waist = Pick(k, 0.105f, 0.148f, 0.165f, 0.215f, 0.2f) + 0.04f * more, neck = Pick(k, 0.05f, 0.062f, 0.085f, 0.1f, 0.094f);
        float Wide(float h) => h > 0.43f ? Mathf.Lerp(chest, neck, Mathf.Sin((h - 0.43f) / 0.09f * Mathf.PI / 2f)) : Mathf.Lerp(waist, chest, Mathf.Pow(Mathf.Clamp01(h / 0.43f), Pick(k, 0.7f, 1f, 1.35f, 1f, 1.2f)));
        float high = Mathf.Lerp(-0.06f, 0.52f, t), x = Mathf.Cos(a), z = Mathf.Sin(a), wide = Wide(high) + over;
        float deep = Mathf.Lerp(Pick(k, 0.075f, 0.105f, 0.112f, 0.135f, 0.13f) + 0.03f * more, Pick(k, 0.07f, 0.09f, 0.125f, 0.128f, 0.135f), t) * (high > 0.46f ? Wide(high) / Wide(0.46f) : 1f) + over;
        float fold = Pick(k, 1.35f, 1f, 0.7f, 0.12f, 0.35f) * (0.007f * Mathf.Sin(a * 7f + 2f * Mathf.Sin(high * 9f)) * (1f - t) + 0.004f * Mathf.Sin(a * 13f + high * 20f));
        // A belly, more of it below than above, and a chest that comes out where it used to fall in.
        float belly = (Pick(k, -0.022f, 0f, 0.004f, 0.082f, 0.012f) + 0.045f * more) * Bell(high - 0.13f, 0.15f), breast = Pick(k, -0.03f, 0f, 0.026f, 0.012f, 0.03f) * Bell(high - 0.36f, 0.1f);
        float ahead = Mathf.Max(0f, z);
        return V(x * (wide + fold + 0.4f * Mathf.Max(0f, belly)), high * build.Tall + (t < 0.01f ? 0.02f * Mathf.Sin(a * 5f) + 0.012f * Mathf.Sin(a * 11f) : 0f), z * (deep + fold) + ahead * (belly + breast) - Pick(k, 0.05f, 0.035f, 0.012f, 0.008f, 0f) * t * t + (z < 0f ? -0.02f * Mathf.Sin(t * Mathf.PI) : 0f));
    }

    // Whose front his clothes are cut for now: with his behind his belly is larger.
    static bool isCutWhole;

    // A place on the front of it: x in metres, up for a length of 1.
    static Vector3 Front(int k, float x, float high, float over)
    {
        float t = Mathf.InverseLerp(-0.06f, 0.52f, high), low = 0.02f, up = Mathf.PI - 0.02f;
        for (int i = 0; i < 18; i++) { float a = (low + up) / 2f; if (Cloth(k, isCutWhole, t, a, over).x > x) low = a; else up = a; }
        return Cloth(k, isCutWhole, t, (low + up) / 2f, over);
    }

    static Vector3 FrontNormal(int k, float x, float high)
    {
        Vector3 n = Vector3.Cross(Front(k, x + 0.004f, high, 0f) - Front(k, x - 0.004f, high, 0f), Front(k, x, high + 0.006f, 0f) - Front(k, x, high - 0.006f, 0f)).normalized;
        return n.z < 0f ? -n : n;
    }

    static Sculpt Torso(int k, bool isWhole)
    {
        Seed(1901);
        isCutWhole = isWhole;
        float tall = Of(k).Tall;
        var s = new Sculpt();
        // The shirt of his holiday, and over one shoulder what is left of the one he was given here. Later it lies under the other one.
        Worn(s, Coats[k], 0f, 1f, 12, 21, (t, a) => Cloth(k, isWhole, t, a, 0f), Pick(k, 1f, 1f, 0.7f, 0.25f, 0.2f));
        float over = k < 3 ? 0.012f : -0.034f;
        Striped(s, 15, 14, Pale, Dark, (t, a) =>
        {
            float torn = 0.09f * Mathf.Sin(t * 23f) + 0.06f * Mathf.Sin(t * 51f);
            // It gets shorter as he gets larger.
            float from = k == 2 ? 0.45f + 0.55f * t : t;
            return Cloth(k, isWhole, from, Mathf.Lerp(1.95f + torn - 0.35f * t, 6.1f + torn * 2f, a / (2f * Mathf.PI)), over);
        });
        float shown = k < 3 ? 1f : 0.05f;
        Vector3 number = Front(k, 0.085f * Of(k).Wide / 0.17f, 0.19f, k < 3 ? 0.016f : -0.04f);
        Lean.Slab(s, Pale.Times(1.2f), number, V(0.042f, 0.021f, 0.002f) * shown, 0.001f * shown, Quaternion.Euler(-4f, 12f, -9f));
        Marks(s, Mark, "13", number + V(0f, 0f, 0.004f) * shown, V(-1f, 0.12f, 0f), Vector3.up, 0.024f * shown, 0.0022f * shown);
        float thick = Pick(k, 0.041f, 0.05f, 0.066f, 0.078f, 0.072f);
        Volume neck = new Volume().Limb(V(0f, 0.47f * tall, -0.03f), V(0f, 0.55f * tall + 0.05f, 0.02f), thick, thick * 0.88f);
        foreach (float side in Sides) neck.Limb(V(side * thick * 0.6f, 0.48f * tall, 0.01f), V(side * thick * 0.36f, 0.55f * tall + 0.03f, 0.045f), thick * Pick(k, 0.3f, 0.24f, 0.26f, 0.2f, 0.2f), thick * 0.2f);
        Around(s, neck, Greens[k].Times(0.8f), 12, V(0f, 0.55f * tall + 0.05f, 0.02f), V(0f, 0.55f * tall, 0f), V(0f, 0.51f * tall, -0.02f), V(0f, 0.46f * tall, -0.03f));
        // Behind the plank, so hardly anybody sees them.
        foreach (float side in Sides) Lean.Cord(s, Trousers, new[] { V(side * 0.07f, -0.02f, 0f), V(side * 0.09f, -0.03f, 0.2f), V(side * 0.09f, -0.36f, 0.18f) }, t => Mathf.Lerp(0.07f, 0.04f, t), 6);
        return s;
    }

    // The skin of a volume along a line of middles: rings of points where rays from outside meet it.
    static void Around(Sculpt s, Volume shape, Paint paint, int sides, params Vector3[] middles) => s.Sheet(paint, (r, c) =>
    {
        float a = c * 2f * Mathf.PI;
        Vector3 way = V(Mathf.Cos(a), 0f, Mathf.Sin(a)), point = shape.Touch(middles[Mathf.RoundToInt(r * (middles.Length - 1))] + way * 0.3f, -way);
        return (point, shape.Normal(point));
    }, middles.Length, sides + 1);

    // Every stripe is a ring of its own, so the edges between them are sharp. At: from 0 below to 1 above, and around.
    static void Striped(Sculpt s, int stripes, int columns, Paint one, Paint two, Func<float, float, Vector3> at)
    {
        for (int i = 0; i < stripes; i++) Worn(s, i % 2 == 0 ? one : two, i / (float)stripes, (i + 1f) / stripes, 2, columns, at);
    }

    // A piece of cloth with its sweat, soot and old soup.
    static void Worn(Sculpt s, Paint paint, float from, float to, int rows, int columns, Func<float, float, Vector3> at, float dirty = 1f)
    {
        int first = s.Count;
        s.Sheet(paint, (r, c) =>
        {
            float t = Mathf.Lerp(from, to, r), a = c * 2f * Mathf.PI;
            Vector3 up = at(Mathf.Min(1f, t + 0.02f), a) - at(Mathf.Max(0.011f, t - 0.01f), a), round = at(t, a + 0.02f) - at(t, a - 0.02f);
            return (at(t, a), Vector3.Cross(up, round).normalized);
        }, rows, columns);
        s.Shade(first, (p, n, c) => c * Mathf.Lerp(1f, (0.72f + 0.4f * Mathf.PerlinNoise(p.x * 14f + 5f, p.y * 11f + p.z * 9f)) * Mathf.Lerp(0.4f, 1f, Mathf.SmoothStep(0f, 1f, (Mathf.PerlinNoise(p.x * 19f + 31f, p.y * 17f + 3f) - 0.28f) / 0.25f)), dirty));
    }

    // ---- His arms

    static void Arm(Model model, Transform body, float side, string which)
    {
        Transform upper = model.Grown("Upper arm" + which, body, Of(0).Shoulder(side), Sleeves, Enumerable.Range(0, Bodies).Select(k => (UpperArm(k, side), new (string, Sculpt)[0])).ToArray());
        Transform elbow = model.Grown("Lower arm" + which, upper, V(0f, -Of(0).Upper, 0f), Sleeves, Enumerable.Range(0, Bodies).Select(k => (LowerArm(k, side), new (string, Sculpt)[0])).ToArray());
        model.Grown("Fingers" + which, model.Joint("Hand" + which, elbow, V(0f, -Of(0).Lower, 0f)), Vector3.zero, Worth, Enumerable.Range(0, Bodies).Select(k => (Grip(k, side, Hold.Fist), new[] { ("Open", Grip(k, side, Hold.Open)), ("Pinch", Grip(k, side, Hold.Pinch)) })).ToArray());
    }

    static float Thick(int k) => Pick(k, 0.76f, 1f, 1.62f, 1.75f, 1.6f);

    static Sculpt UpperArm(int k, float side)
    {
        Seed(77);
        var s = new Sculpt();
        bool isLeft = side < 0f;
        float upper = Of(k).Upper, thick = Thick(k);
        // The left sleeve is gone below the elbow, the right one above it. Once he fills them they tear off, and after that he has better ones.
        float length = Pick(k, isLeft ? 0.95f : 0.6f, isLeft ? 1f : 0.57f, isLeft ? 0.42f : 0.3f, 1.02f, 1.02f) * upper, wide = Pick(k, 0.048f, 0.055f, 0.071f, 0.074f, 0.088f), rags = Pick(k, 1.3f, 1f, 1.5f, 0.05f, 0.1f);
        Vector3 Sleeve(float t, float a)
        {
            float y = Mathf.Lerp(-length, 0.035f * thick, t), now = Mathf.Lerp(wide * (k > 2 ? k == 3 ? 0.94f : 0.88f : isLeft ? 0.92f : 1.06f), wide, t) * (t > 0.85f ? Mathf.Lerp(1f, 0.35f, (t - 0.85f) / 0.15f) : 1f) + 0.004f * Mathf.Sin(a * 5f + y * 40f) * Mathf.Min(1f, rags + 0.4f);
            return V(Mathf.Cos(a) * now, y + (t < 0.01f ? rags * (0.022f * Mathf.Sin(a * 4f) + 0.012f * Mathf.Sin(a * 9f)) : 0f), Mathf.Sin(a) * now);
        }
        if (isLeft) Striped(s, 8, 12, k > 2 ? k == 3 ? Shirt : Velvet : Pale, k > 2 ? k == 3 ? Shirt.Times(0.96f) : Velvet : Dark, Sleeve);
        else Worn(s, k == 3 ? Shirt : Coats[k], 0f, 1f, 6, 13, Sleeve, k > 2 ? 0.2f : 1f);
        Paint skin = isLeft ? Tans[k] : Greens[k];
        // A muscle, where there was only a bone.
        float[] round = { 0.03f * thick, Pick(k, 0.018f, 0.031f, 0.056f, 0.058f, 0.05f), Pick(k, 0.0175f, 0.029f, 0.054f, 0.057f, 0.05f), 0.028f * thick, 0.029f * thick, 0.023f * thick, 0f };
        Lean.Cord(s, skin, new[] { V(0f, -0.02f, 0f), V(0f, -upper * 0.3f, 0.004f), V(0f, -upper * 0.55f, 0.006f * thick), V(0f, -upper * 0.8f, 0f), V(0f, -upper - 0.004f, -0.002f), V(0f, -upper - 0.024f, -0.004f), V(0f, -upper - 0.033f, -0.004f) }, t => round[Mathf.RoundToInt(t * 6f)], 9);
        s.Shade(0, (p, n, c) => c * (0.8f + 0.35f * Mathf.PerlinNoise(p.x * 40f + 3f, p.y * 22f + p.z * 30f)));
        return s;
    }

    static Sculpt LowerArm(int k, float side)
    {
        Seed(78);
        var s = new Sculpt();
        bool isLeft = side < 0f;
        float lower = Of(k).Lower, thick = Thick(k);
        float[] wide = { 0.024f, 0.031f, 0.029f, 0.021f, 0.0175f };
        Lean.Cord(s, isLeft ? Greens[k] : Tans[k], new[] { V(0f, 0.012f, 0f), V(0f, -lower * 0.32f, 0f), V(0f, -lower * 0.55f, 0f), V(0f, -lower * 0.8f, 0f), V(0f, -lower, 0f) }, t => { int i = Mathf.RoundToInt(t * 4f); return wide[i] * Mathf.Lerp(thick, Of(k).Hand * 1.05f, i / 4f); }, 9);
        // The seam goes, or lies under his sleeve.
        float seen = k < 3 ? 1f : 0.2f;
        for (int i = 0; i < 9; i++)
        {
            Vector3 outward = Quaternion.Euler(0f, i * 40f, 0f) * Vector3.forward;
            float at = 0.0315f * thick;
            Lean.Stroke(s, Thread, outward * (at * 0.98f) + V(0f, -0.075f, 0f) * seen, outward * (at * 0.93f) + V(0f, -0.045f, 0f) * seen, outward, 0.0019f * seen * Mathf.Sqrt(thick));
        }
        // An elbow in a sleeve, once he has whole ones.
        GeraldParts.Ball(s, k == 4 ? Velvet : Shirt, V(0f, 0.004f, 0f), Vector3.one * Pick(k, 0.01f, 0.01f, 0.01f, 0.0695f, 0.078f), null, 7, 10);
        // A bandage first, then a strap, then a rolled sleeve, then a cuff of fur.
        float from = Pick(k, 0.5f, 0.42f, 0.7f, -0.02f, -0.03f), to = Pick(k, 0.52f, 0.86f, 0.9f, 0.3f, 0.8f), stands = Pick(k, -0.012f, 0.004f, 0.003f, 0.011f, 0.017f);
        s.Sheet(k == 3 ? Shirt : k == 4 ? Velvet : k == 2 ? Leather : Linen, (r, c) =>
        {
            float a = c * 2f * Mathf.PI, t = Mathf.Lerp(from, to, r), skin = Mathf.Lerp(0.031f * thick, 0.0175f * Of(k).Hand, Mathf.Clamp01((t - 0.35f) / 0.65f)) + stands + (k == 1 ? 0.0025f * Mathf.Sin(r * 24f + a) : 0f);
            return (V(Mathf.Cos(a) * skin, -lower * t + (k == 1 ? 0.007f * Mathf.Sin(a) : 0f), Mathf.Sin(a) * skin), V(Mathf.Cos(a), k == 1 ? 0.35f * Mathf.Cos(r * 24f + a) : 0f, Mathf.Sin(a)).normalized);
        }, 8, 11);
        float fur = k == 4 ? 1f : 0.06f;
        s.Lathe(Ermine, V(0f, -lower * 0.8f, 0f), Vector3.down, 11, H(0.028f, -0.02f) * fur, H(0.05f, -0.012f) * fur, H(0.054f, 0.008f) * fur, H(0.046f, 0.026f) * fur, H(0.024f, 0.03f) * fur);
        // What is left of a shackle.
        if (!isLeft)
        {
            float iron = k < 3 ? 1f : 0.05f;
            Ironwork.Hoop(s, Rust, V(0f, -lower + 0.028f, 0f), Vector3.up, 0.032f * Mathf.Sqrt(thick) * iron, 0.0075f * iron, 9, 4);
            for (int i = 0; i < 3; i++) Ironwork.Ring(s, Rust, V(0f, -lower + 0.02f, -0.034f * iron) + V(0.004f, -0.14f, -0.021f) * ((i + 0.5f) / 3f * iron), i % 2 == 0 ? Vector3.right : Vector3.forward, Vector3.down, 0.036f * iron, 0.021f * iron, 0.0045f * iron, 7, 3);
        }
        s.Shade(0, (p, n, c) => c * (0.8f + 0.35f * Mathf.PerlinNoise(p.x * 40f + 9f, p.y * 22f + p.z * 30f)));
        return s;
    }

    enum Hold { Fist, Open, Pinch }

    // A hand that hangs down with its palm to +z and its thumb outward. A fist is closed around something that lies along x.
    static Sculpt Grip(int k, float side, Hold how)
    {
        Seed(79);
        var s = new Sculpt();
        Paint skin = side < 0f ? Tans[k] : Greens[k];
        float flesh = Pick(k, 0.8f, 1f, 1.1f, 1.14f, 0.96f), nail = Pick(k, 1.5f, 1f, 1f, 0.8f, 2.3f);
        Volume palm = new Volume().Limb(V(0f, 0.012f, 0f), V(0f, -0.03f, 0f), 0.02f, 0.024f).Block(V(0f, -0.052f, 0f), V(0.037f, 0.034f, 0.013f * flesh), 0.01f, 0.02f);
        Around(s, palm, skin, 9, V(0f, 0.004f, 0f), V(0f, -0.018f, 0f), V(0f, -0.034f, 0f), V(0f, -0.062f, 0f), V(0f, -0.08f, 0f));
        for (int i = 0; i < 4; i++)
        {
            float x = -0.03f + i * 0.02f, big = i == 0 || i == 3 ? 0.9f : 1f;
            Vector3 a = V(x, -0.074f, 0.001f), b = V(x * 1.04f, -0.112f * big - 0.008f, 0.02f), c = V(x * 1.02f, -0.103f * big, 0.05f), d = V(x, -0.078f, 0.056f), tip = V(0f, 0.007f, 0f);
            if (how == Hold.Open) (b, c, d, tip) = (V(x * 1.12f, -0.074f - 0.04f * big, 0.005f), V(x * 1.2f, -0.074f - 0.068f * big, 0.011f), V(x * 1.24f, -0.074f - 0.092f * big, 0.02f), V(0f, -0.007f, 0.003f));
            // The first finger is the one next to the thumb.
            if (how == Hold.Pinch && i == (side > 0f ? 3 : 0)) (b, c, d, tip) = (V(x, -0.112f, 0.012f), V(x * 0.95f, -0.124f, 0.042f), V(x * 0.88f, -0.111f, 0.063f), V(0f, 0.005f, 0.005f));
            float[] thick = { 0.0115f, 0.0125f, 0.0105f, 0.0085f, 0f };
            Lean.Cord(s, skin, new[] { a, b, c, d, d + tip }, t => thick[Mathf.RoundToInt(t * 4f)] * flesh, 6);
            // Dirt between them, and black nails: on the outside of the last joint, whichever way that points. In the end they are long, and very clean.
            float over = how == Hold.Open ? -1f : 1f, tapers = Mathf.Max(1f, nail * 0.8f), grown = 0.002f * nail * nail;
            Vector3 Nail(float across, float up, float out_) => d + V(across, over * up, over * out_);
            Flat(s, k == 4 ? Rib.Times(1.2f) : k == 3 ? Rib : Mark, Vector3.forward * over, Nail(-0.005f, -0.01f, 0.0075f), Nail(0.005f, -0.01f, 0.0075f), Nail(0.004f / tapers, grown, 0.0085f), Nail(-0.004f / tapers, grown, 0.0085f));
        }
        float[] thumb = { 0.011f, 0.0125f, 0.0105f, 0f };
        Vector3[] bends = how == Hold.Fist ? new[] { V(0.022f, -0.032f, 0f), V(0.045f, -0.066f, 0.036f), V(0.028f, -0.084f, 0.053f), V(0.022f, -0.09f, 0.059f) }
            : how == Hold.Open ? new[] { V(0.022f, -0.032f, 0f), V(0.052f, -0.055f, 0.012f), V(0.069f, -0.08f, 0.021f), V(0.074f, -0.091f, 0.024f) } : new[] { V(0.022f, -0.032f, 0f), V(0.05f, -0.062f, 0.03f), V(0.037f, -0.086f, 0.055f), V(0.029f, -0.096f, 0.064f) };
        Lean.Cord(s, skin, bends.Select(p => V(p.x * side, p.y, p.z)).ToArray(), t => thumb[Mathf.RoundToInt(t * 3f)] * flesh, 6);
        s.Shade(0, (p, n, c) => c * (0.6f + 0.4f * Mathf.Clamp01(0.7f + n.z * 0.6f - n.y * 0.4f) * (0.75f + 0.5f * Mathf.PerlinNoise(p.x * 60f + 5f, p.y * 50f + p.z * 40f))));
        return s;
    }
}
