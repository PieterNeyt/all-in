using System;
using System.Linq;
using UnityEngine;

// The head of the host in the four stages of DemonPart. First his painted face, then what was always under it. The mouth, the eyes and the horns are in DemonMouth, DemonEye and DemonHorns.
public static class DemonHead
{
    public static readonly float[] Sides = { -1f, 1f };

    static readonly Color Wood = Flesh.Of("#a89e85"), OldWood = Flesh.Of("#57492f"), Rouge = Flesh.Of("#6e2a24"), Own = Flesh.Of("#4d483c"), Hair = Flesh.Of("#141110"), Raw = Flesh.Of("#7a2a22"), Scar = Flesh.Of("#8a5a40"), Vein = Flesh.Of("#2b0a1b"), Sinew = Flesh.Of("#8a5546");
    public static readonly Color Meat = Flesh.Of("#5c1a15"), Bruise = Flesh.Of("#33121d"), Pit = Flesh.Of("#160405"), Blood = Flesh.Of("#2c0506"), Black = Flesh.Of("#050203");

    public static readonly Paint Skins = Paint.Of("#ffffff", 0.6f).With(Pattern.Leather, "#120406", 15f), Moist = Paint.Of("#ffffff", 0.45f), Dry = Paint.Of("#ffffff", 0.2f);
    // Below 0.9 the shader takes everything indoors for dull, above 0.95 it is a mirror.
    public static readonly Paint Wet = Paint.Of("#ffffff", 0.93f);

    const int Columns = 77, Above = 31, Under = 20;

    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

    static float Smooth(float v) => Mathf.SmoothStep(0f, 1f, v);

    // Strings under a skin that is too thin, from the cheekbones down to the jaw: how much there are any here, and from 0 between them to 1 on top of one.
    static (float much, float on) Strings(DemonSkull s, Vector3 p, float turn, float high, float far)
    {
        float u = Mathf.Abs(turn) / s.Wide, much = s.G * Flesh.Step(0.18f, 0.45f, u) * (1f - Flesh.Step(1.3f, 1.7f, u)) * Flesh.Step(0.012f, 0.035f, far) * (1f - Flesh.Step(0.2f, 0.25f, high));
        return (much, Mathf.Pow(Mathf.Abs(Mathf.Sin((turn + 13f * Flesh.Noise(p, 14f) + high * 70f) * Mathf.PI / 11f)), 0.6f));
    }

    // From one side of the back of the head to the other; most of them lie on the face.
    static float Column(float c)
    {
        const float share = 0.86f;
        float v = c * 2f - 1f, a = Mathf.Abs(v);
        return Mathf.Sign(v) * (a < share ? a / share * DemonSkull.Corner : Mathf.Lerp(DemonSkull.Corner, 1f, (a - share) / (1f - share)));
    }

    // Folds of too much skin, pushed together around the mouth, and the ones of rage above the nose.
    static float Folds(DemonSkull s, Vector3 p, float turn, float high, bool isUpper)
    {
        if (s.K == 0) return 0f;
        float g = s.G, far = s.FromLips(turn, high, isUpper), u = Mathf.Abs(turn) / s.Wide, uneven = 0.007f * (Flesh.Noise(p, 26f) - 0.5f);
        // The lips themselves, swollen and split.
        float lift = 0.0065f * g * Flesh.Bell(far - 0.007f, 0.006f) * (0.65f + 0.7f * Flesh.Noise(V(turn * 0.35f, 0f, isUpper ? 3f : 9f), 1f));
        float around = Flesh.Step(0.012f, 0.026f, far) * (1f - Flesh.Step(0.075f, 0.125f, far)) * Flesh.Step(isUpper ? 0.34f : 0.12f, isUpper ? 0.66f : 0.5f, u) * (1f - Flesh.Step(1.35f, 1.75f, u));
        float wave = Mathf.Sin((far + uneven) / (isUpper ? 0.0185f : 0.0215f) * 2f * Mathf.PI);
        // With the jaw down they are pulled flat.
        lift += around * g * 0.006f * (1f - 0.7f * s.Open) * (wave > 0f ? wave * 0.8f : -Mathf.Pow(-wave, 0.6f));
        (float much, float on) = Strings(s, p, turn, high, far);
        lift += much * 0.0045f * (on - 0.6f);
        // Shut they are pulled together like the neck of a sack.
        lift += 0.0042f * g * (1f - 0.75f * s.Open) * Flesh.Bell(far - 0.004f, 0.02f) * Flesh.Step(1.12f, 1f, u) * Mathf.Sin(turn * Mathf.Deg2Rad * 34f + 2.5f * Flesh.Noise(p, 30f));
        float x = Mathf.Abs(p.x), front = Flesh.Step(0.03f, 0.08f, p.z);
        // Between the brows, and up over the forehead.
        lift -= 0.012f * g * front * Flesh.Bell(x - 0.004f - 0.12f * Mathf.Max(0f, high - s.M(0.25f, 0.3f)), 0.0055f) * Flesh.Step(s.M(0.21f, 0.262f), s.M(0.23f, 0.28f), high) * (1f - Flesh.Step(0.33f, 0.38f, high));
        float brow = high - s.M(0.262f, 0.318f) - 0.42f * x, rows = Flesh.Step(0f, 0.012f, brow) * (1f - Flesh.Step(0.06f, 0.1f, brow));
        lift += 0.0045f * g * front * rows * Mathf.Sin((brow + uneven) / 0.021f * 2f * Mathf.PI);
        // The snout is wrinkled from pulling the lip up.
        lift += 0.003f * g * Flesh.Bell(x, 0.03f) * Flesh.Step(0.1f, 0.13f, p.z) * Flesh.Bell(high - s.M(0.19f, 0.236f), 0.022f) * Mathf.Sin((high + x * 0.5f) / 0.0125f * 2f * Mathf.PI);
        // Lumps, and strings that run back over the skull.
        lift += 0.011f * g * (Flesh.Noise(p, 17f) - 0.5f) * Flesh.Step(0.012f, 0.05f, far);
        lift += 0.006f * g * Flesh.Step(0.02f, -0.06f, p.z) * Mathf.Sin(Mathf.Atan2(p.x, p.y - 0.12f) * 15f + 3f * Flesh.Noise(p, 11f));
        return lift;
    }

    public static Vector3 Skin(DemonSkull s, float turn, float high, bool isUpper)
    {
        Vector3 p = s.Touch(turn, high);
        return p + (p - V(0f, Mathf.Clamp(p.y, 0.02f - s.Falling, 0.27f), DemonSkull.Deep)).normalized * Folds(s, p, turn, high, isUpper);
    }

    // A point on the edge of a lip; inside is how far behind it, further how far into the opening.
    public static Vector3 Lip(DemonSkull s, float u, bool isUpper, float inside, float further = 0f)
    {
        float edge = isUpper ? s.Upper(u) : s.Lower(u);
        Vector3 p = Skin(s, u * s.Wide, edge, isUpper), back = V(p.x, 0f, p.z - DemonSkull.Deep).normalized;
        return V(p.x, edge + (isUpper ? -further : further), p.z) - back * inside;
    }

    static Color Tint(DemonSkull s, Vector3 p, Vector3 n, float turn, float high, bool isUpper)
    {
        if (s.K == 0) return Painted(s, p);
        float far = s.FromLips(turn, high, isUpper), folds = Folds(s, p, turn, high, isUpper), blotch = Flesh.Noise(p, 21f), fine = Flesh.Noise(p, 70f);
        Color skin = Color.Lerp(Raw, Meat, Mathf.Clamp01(s.G * 0.85f + 0.7f * (blotch - 0.45f)));
        skin = Color.Lerp(skin, Scar, 0.35f * Flesh.Step(0.6f, 0.78f, Flesh.Noise(p + Vector3.one, 34f)));
        skin = Color.Lerp(skin, Bruise, 0.75f * Flesh.Step(0.52f, 0.74f, Flesh.Noise(p + V(3f, 1f, 2f), 13f)));
        foreach (float side in Sides)
        {
            Vector3 eye = s.Eye(side, false).at;
            float around = new Vector2(p.x - eye.x, (p.y - eye.y) * 0.92f).magnitude / s.Socket(side);
            if (p.z > 0f) skin = Color.Lerp(skin, Color.Lerp(Bruise * 0.7f, Pit, s.G), 0.95f * (1f - Flesh.Step(1.15f, 2f, around + 0.4f * (blotch - 0.5f))));
        }
        (float much, float on) = Strings(s, p, turn, high, far);
        skin = Color.Lerp(skin, Color.Lerp(Pit, Sinew, on), much * Mathf.Abs(on - 0.55f) * 1.1f);
        // The holes of the snout.
        foreach (float side in Sides) skin = Color.Lerp(skin, DemonHead.Black, Flesh.Step(1.5f, 0.9f, new Vector2((p.x - side * s.M(0.008f, 0.012f)) / s.M(0.006f, 0.0085f), (p.y - s.M(0.13f, 0.174f)) / s.M(0.004f, 0.0105f)).magnitude) * Flesh.Step(0.1f, 0.14f, p.z));
        // Torn, dried and torn again.
        skin = Color.Lerp(skin, Blood, 0.85f * (1f - Flesh.Step(0.004f, 0.02f, far + 0.016f * (fine - 0.5f))));
        skin = Color.Lerp(skin, Pit, Mathf.Clamp01(-folds / 0.0055f) * 0.9f);
        skin = Color.Lerp(skin, Scar, Mathf.Clamp01(folds / 0.007f - 0.35f) * 0.3f);
        // Grime in everything that looks down, soot on top.
        skin = Color.Lerp(skin, Pit, 0.5f * Flesh.Step(0.1f, -0.7f, n.y) + 0.45f * Flesh.Step(0.3f, 0.42f, p.y));
        // What is left of the painted face comes off in flakes.
        float flake = Flesh.Noise(p + V(7f, 0f, 0f), 24f) * 0.7f + Flesh.Noise(p, 60f) * 0.3f - 0.06f * s.G - 0.35f * Mathf.Max(0f, 0.55f - 7f * Mathf.Max(0f, far - 0.03f));
        float left = s.K == 1 ? Flesh.Step(0.5f, 0.53f, flake) : s.K == 2 ? 0.8f * Flesh.Step(0.63f, 0.66f, flake) : 0f;
        if (p.z > 0.01f) skin = Color.Lerp(skin, Color.Lerp(Wood, OldWood, 0.25f + 0.6f * blotch) * 0.8f, left);
        // Strands of hair that are stuck to it.
        if (s.K == 1 && p.y > 0.2f) skin = Color.Lerp(skin, Hair, Flesh.Step(0.05f, 0.01f, p.z + 0.35f * (0.29f - p.y) + 0.05f * Mathf.Sin(p.x * 130f) * Flesh.Noise(p, 40f) + 0.03f * (blotch - 0.5f)));
        return skin * (0.78f + 0.4f * fine);
    }

    static Color Painted(DemonSkull s, Vector3 p)
    {
        if (s.IsHair(p) && !s.IsMask(p)) return Hair * (0.75f + 0.35f * Needle.Round(p.x * 210f + p.z * 25f));
        if (!s.IsMask(p)) return Own * (0.7f + 0.5f * Flesh.Noise(p, 60f));
        float back = Smooth((0.045f - p.z + 0.16f * (p.y - 0.15f)) / 0.02f), x = Mathf.Abs(p.x);
        Color wood = Color.Lerp(Wood, OldWood, Mathf.Clamp01(0.5f * Needle.Blotch(p, 34f) * Needle.Blotch(p, 90f) + 0.75f * back));
        float cheek = new Vector2((x - 0.062f) / 0.026f, (p.y - 0.142f) / 0.021f).magnitude, hole = new Vector2((x - 0.045f) / 0.034f, (p.y - 0.2f) / 0.028f).magnitude;
        wood = Color.Lerp(wood, Rouge, 0.42f * Smooth(1f - (cheek - 0.45f) / 0.65f));
        wood = Color.Lerp(wood, Pit, 0.85f * Smooth(1f - (hole - 0.6f) / 0.6f));
        // The slots of a jaw that can move.
        float slot = x - Mathf.Lerp(0.021f, 0.034f, (p.y + 0.012f) / 0.072f);
        return p.y < 0.062f && p.z > 0.04f ? Color.Lerp(wood, Pit, 0.9f * Flesh.Bell(slot, 0.0022f)) : wood;
    }

    // Everything of his face that is dry.
    public static Sculpt Face(int stage, bool isOpen, float grins = 0f)
    {
        var s = new DemonSkull(stage, isOpen, grins);
        var sculpt = new Sculpt();
        // Rows lie close together at the lips and further apart towards the crown.
        float High(float r, float turn, bool isUpper)
        {
            float u = Mathf.Clamp(turn / s.Wide, -1f, 1f), from = isUpper ? s.Upper(u) : s.Lower(u);
            return Mathf.Lerp(from, isUpper ? s.Crown : s.Throat, Mathf.Lerp(r, r * r, isUpper ? 0.4f : 0.35f));
        }
        foreach (bool isUpper in new[] { true, false })
        {
            sculpt.Hide(Skins, isUpper ? Above : Under, Columns, (r, c) => { float turn = s.Turn(Column(c)); return Skin(s, turn, High(r, turn, isUpper), isUpper); },
                (p, n, r, c) => { float turn = s.Turn(Column(c)); return Tint(s, p, n, turn, High(r, turn, isUpper), isUpper); }, isUpper);
            // The lip rolls in.
            sculpt.Hide(Wet, 4, 49, (r, c) =>
            {
                float u = c * 2f - 1f, open = Mathf.Max(0f, s.Upper(u) - s.Lower(u)), thick = Mathf.Min(0.011f * s.M(0.3f, 1f), open * 0.42f);
                return Lip(s, u, isUpper, Mathf.Lerp(0f, 0.016f * s.M(0.4f, 1f), r * r), Mathf.Sin(r * Mathf.PI * 0.6f) * thick);
            }, (p, n, r, c) => Color.Lerp(stage == 0 ? Flesh.Of("#35100f") : Blood, stage == 0 ? Black : Bruise * 0.8f, r) * (0.7f + 0.6f * Flesh.Noise(p, 90f)), !isUpper);
        }
        foreach (float side in Sides) Lids(sculpt, s, side);
        Veins(sculpt, s);
        Brows(sculpt, s);
        Tie(sculpt, s);
        return sculpt;
    }

    // Around every eye: a thick edge and the bags of somebody who has not slept for a hundred years.
    static void Lids(Sculpt sculpt, DemonSkull s, float side)
    {
        (Vector3 eye, float size) = s.Eye(side, s.Open > 0f);
        float Fold(float r, float angle) => Mathf.Sin(r * 2f * Mathf.PI * 2.6f + 0.9f + 0.5f * Mathf.Sin(angle * 3f + side));
        sculpt.Hide(Skins, 8, 29, (r, c) =>
        {
            float angle = c * 2f * Mathf.PI, x = Mathf.Sin(angle), y = Mathf.Cos(angle);
            if (s.K == 0)
            {
                // The hole in the mask, cut a little too large.
                float wide = Mathf.Lerp(0.0265f, 0.031f, r);
                return s.Front(side * 0.045f + x * wide, 0.2f + y * wide * 0.79f) + V(0f, 0f, 0.0008f - 0.012f * (1f - r) * (1f - r));
            }
            // Pulled open, and the lower one hangs.
            float hang = y < 0f ? 1f + 0.16f * s.G * r : 1f, far = Mathf.Lerp(0.88f * size, 1.34f * s.Socket(side), r) * hang;
            float shut = y > 0f ? 1f - s.Hood(side, -side * x) * y : 1f + s.Sag(side) * y, rimX = x * size * 0.95f, rimY = y * size * 0.95f * shut;
            Vector3 rim = eye + V(rimX, rimY, Mathf.Sqrt(Mathf.Max(0f, size * size * 1.2f - rimX * rimX - rimY * rimY)) + 0.002f), skin = s.Front(eye.x + x * far, eye.y + y * far);
            Vector3 p = Vector3.Lerp(rim, V(skin.x, skin.y, Mathf.Max(skin.z, eye.z - size)), Flesh.Step(0.02f, 0.75f, r));
            // Over the ball, never through it.
            if ((p - eye).magnitude < size * 1.08f) p = eye + (p - eye).normalized * (size * 1.08f);
            float thick = 0.0045f * s.G * Fold(r, angle) * (1f - Flesh.Step(0.7f, 1f, r)) * (y < 0.2f ? 1f : 0.5f);
            return p + V(x * thick * 0.4f, y * thick * 0.4f, thick - 0.004f * Flesh.Step(0.85f, 1f, r) + 0.001f);
        }, (p, n, r, c) =>
        {
            if (s.K == 0) return Color.Lerp(Pit, Wood * 0.5f, r * 0.8f);
            Color lid = Color.Lerp(Color.Lerp(Blood * 1.6f, Bruise * 0.85f, Flesh.Step(0f, 0.25f, r)), Bruise * 0.75f, Flesh.Step(0.5f, 1f, r));
            // A red edge, and then the shade of the socket.
            lid = Color.Lerp(lid, Black, s.G * s.G * Flesh.Step(0.05f, 0.2f, r) * (1f - 0.75f * Flesh.Step(0.55f, 1f, r)));
            return Color.Lerp(lid, Pit, Mathf.Clamp01(0.15f - Fold(r, c * 2f * Mathf.PI) * 0.8f)) * (0.75f + 0.5f * Flesh.Noise(p, 80f));
        }, true);
    }

    static void Veins(Sculpt sculpt, DemonSkull s)
    {
        // Turn and height where they start and end, on the whole demon.
        foreach ((float turn, float high, float toTurn, float toHigh, float seed) in new[] { (38f, 0.345f, 74f, 0.47f, 1f), (44f, 0.4f, 20f, 0.49f, 2f), (-42f, 0.35f, -88f, 0.44f, 3f), (-36f, 0.4f, -8f, 0.47f, 4f), (72f, 0.2f, 100f, 0.33f, 5f), (-75f, 0.19f, -112f, 0.31f, 6f), (62f, 0.36f, 98f, 0.4f, 7f), (-14f, 0.4f, -30f, 0.5f, 8f) })
        {
            float thick = 0.0042f * Flesh.Step(0.3f, 1f, s.G);
            var places = Enumerable.Range(0, 31).Select(i =>
            {
                float t = i / 30f, up = Mathf.Lerp(high, toHigh, t) + 0.008f * Mathf.Sin(t * 9f + seed);
                Vector3 p = Skin(s, Mathf.Lerp(turn, toTurn, t) + 7f * Mathf.Sin(t * 11f + seed * 2f) * t, s.K == 0 ? up * 0.7f : up, true);
                return p + (p - V(0f, 0.2f, 0f)).normalized * (thick * 0.25f - (s.K == 0 ? 0.01f : 0f));
            }).ToArray();
            sculpt.Cord(Skins, 10, 4, t => Flesh.On(places, t), (r, c) => thick * (1f - 0.75f * r) * Mathf.Min(1f, r * 8f + 0.2f) * (0.8f + 0.4f * Mathf.Sin(r * 23f + seed)), V(0.1f, 0.2f, 1f), (p, n, r, c) => Color.Lerp(Vein, Meat, 0.25f));
        }
    }

    // One stroke of the brush each, until the paint goes.
    static void Brows(Sculpt sculpt, DemonSkull s)
    {
        float brush = new[] { 1f, 0.8f, 0f, 0f }[s.K], split = new[] { 0.0011f, 0.0034f, 0f, 0f }[s.K];
        foreach (float side in Sides)
            sculpt.Cord(Dry, 7, 4, t =>
            {
                float x = side * (0.02f + t * 0.054f), y = 0.248f + Mathf.Sin(t * Mathf.PI) * 0.015f + (side > 0f ? 0.009f : 0f);
                return s.K == 0 ? s.Front(x, y) : s.Front(x * 1.25f, y + s.M(0.004f, 0.075f));
            }, (r, c) => brush * Mathf.Lerp(0.0045f, 0.0012f, Mathf.Abs(r * 1.6f - 0.6f)), Vector3.forward, (p, n, r, c) => Hair);
        // The mask has been dropped once, and there it breaks first.
        foreach (Vector3[] path in new[] { new[] { V(0.03f, 0.323f, 0f), V(0.036f, 0.302f, 0f), V(0.031f, 0.284f, 0f), V(0.041f, 0.266f, 0f), V(0.039f, 0.25f, 0f), V(0.047f, 0.236f, 0f) }, new[] { V(0.031f, 0.284f, 0f), V(0.02f, 0.276f, 0f), V(0.016f, 0.266f, 0f) } })
            sculpt.Cord(Dry, 6, 3, t => { Vector3 at = Flesh.On(path, t); return s.Front(at.x, at.y); }, (r, c) => split * (1f - 0.5f * r), Vector3.forward, (p, n, r, c) => s.K == 0 ? Flesh.Of("#2a2016") : Blood);
    }

    // The ribbon that holds his face, until it snaps.
    static void Tie(Sculpt sculpt, DemonSkull s)
    {
        float thick = new[] { 0.005f, 0.0045f, 0f, 0f }[s.K], much = 1f + 0.1f * s.G;
        Color silk = Flesh.Of("#2a0d10");
        Vector3 knot = V(0f, 0.205f, -0.139f - 0.012f * s.G);
        foreach (float side in Sides)
        {
            sculpt.Cord(Dry, 10, 4, t =>
            {
                float angle = Mathf.Lerp(64f, 180f, t) * Mathf.Deg2Rad;
                return V(side * Mathf.Sin(angle) * 0.1205f * much, Mathf.Lerp(0.222f, 0.205f, t), -0.012f + Mathf.Cos(angle) * 0.1255f * much);
            }, (r, c) => thick * (0.55f + 0.45f * Mathf.Abs(Mathf.Cos(c * 2f * Mathf.PI))), Vector3.up, (p, n, r, c) => silk);
            Vector3[] loop = { knot, knot + V(side * 0.022f, 0.02f, -0.012f), knot + V(side * 0.045f, 0.018f, -0.01f), knot + V(side * 0.05f, 0.004f, -0.004f), knot + V(side * 0.03f, -0.006f, -0.006f), knot, knot + V(side * 0.021f, -0.052f, -0.002f), knot + V(side * 0.024f, -0.082f, 0.004f) };
            sculpt.Cord(Dry, 9, 4, t => Flesh.On(loop, t), (r, c) => thick * 0.6f, Vector3.forward, (p, n, r, c) => silk);
        }
    }
}
