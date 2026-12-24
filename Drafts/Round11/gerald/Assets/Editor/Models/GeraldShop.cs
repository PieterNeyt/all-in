using System;
using System.Linq;
using UnityEngine;
using static Stonework;

// Gerald as he is now: a thin prisoner outside the middle window of the bedroom, on a board that hangs on two ropes, and the plank with his trade.
// Origin on the floor below the middle of the window, on the face of the wall; +z goes into the room, so whoever buys stands there and looks to -z.
public static class GeraldShop
{
    // Metres. The arms hang straight down at rest and are aimed with Reaching.
    public const float Upper = 0.3f, Lower = 0.27f, PlankTop = 1.166f, RainHigh = 2.6f;
    public static readonly Vector3 Hips = new Vector3(0.02f, 0.96f, -0.47f), Neck = new Vector3(0f, 0.55f, 0.03f), Shoulder = new Vector3(0.17f, 0.44f, 0f), Lantern = new Vector3(-0.2f, PlankTop, -0.12f), BasketRest = new Vector3(1f, 0.55f, 0.7f), BasketHigh = new Vector3(0.98f, 1.75f, 0.62f), Pulley = new Vector3(0.97f, 2.95f, 0.6f),
        Scales = new Vector3(-0.265f, 2.08f, -0.05f), Tin = new Vector3(0.27f, PlankTop, -0.09f);
    // In the bedroom: the middle window of the bay.
    public static readonly Vector3 InBedroom = new Vector3(-5.3159f, 0f, 4.3159f);
    public const float TurnInBedroom = 135f;
    // Where everything lies on the plank and how it is turned, and where its tag stands.
    public static readonly (string name, Vector3 at, float turn, Vector3 tag)[] Wares =
    {
        ("Torch", new Vector3(0.62f, PlankTop, 0.36f), 40f, new Vector3(0.545f, PlankTop, 0.475f)), ("Horn", new Vector3(0.25f, PlankTop, 0.36f), -32f, new Vector3(0.4f, PlankTop, 0.45f)),
        ("Night goggles", new Vector3(-0.05f, PlankTop, 0.35f), 8f, new Vector3(-0.05f, PlankTop, 0.475f)), ("Spell", new Vector3(-0.34f, PlankTop, 0.33f), 190f, new Vector3(-0.34f, PlankTop, 0.475f)),
        ("Broom", new Vector3(0.02f, PlankTop, 0.055f), -90f, new Vector3(0.2f, PlankTop, 0.1f)), ("Welder", new Vector3(0.56f, PlankTop, 0.15f), 20f, new Vector3(0.55f, PlankTop, 0.235f)),
        ("Crowbar", new Vector3(0.1f, PlankTop, 0.185f), 84f, new Vector3(0.13f, PlankTop, 0.24f)), ("Dynamite", new Vector3(-0.45f, PlankTop, 0.15f), 62f, new Vector3(-0.2f, PlankTop, 0.25f)),
    };

    const float Fine = 0.0165f, Tiny = 0.0105f;
    static readonly Paint Green = Paint.Of("#4c543e", 0.08f), Tan = Paint.Of("#654b3b", 0.08f), Pale = Paint.Of("#6b665d", 0.05f), Dark = Paint.Of("#1f1f22", 0.05f), Trousers = Paint.Of("#2a2620", 0.05f).With(Pattern.Cloth, "#14110e", 5f), Thread = Paint.Of("#120c0a", 0.1f),
        Eye = Paint.Of("#a59a80", 0.55f), Pupil = Paint.Of("#070606", 0.6f), Iris = Paint.Of("#4d5a35", 0.5f), Beard = Paint.Of("#4c463c", 0.05f), Beard2 = Paint.Of("#2f2a23", 0.05f), Beard3 = Paint.Of("#686052", 0.05f),
        Iron = Paint.Of("#1d1b1b", 0.25f, 0.4f).With(Pattern.Metal, "#2e1a10", 5f), Rust = Paint.Of("#432617", 0.1f, 0.2f).With(Pattern.Metal, "#1d120c", 6f), Board = Paint.Of("#40301f", 0.08f).With(Pattern.Wood, "#1b130c", 2.4f), Rope = Paint.Of("#54462f", 0.05f), Card = Paint.Of("#7a6a4a", 0.05f).With(Pattern.Paper, "#55472d", 3f),
        Mark = Paint.Of("#120d0b", 0.1f), Sack = Paint.Of("#3d3526", 0.05f).With(Pattern.Cloth, "#1e1912", 1.4f), Wicker = Paint.Of("#4c3a24", 0.08f), Wicker2 = Paint.Of("#33261a", 0.08f), Coin = Paint.Of("#6f5a2a", 0.4f, 0.7f), Tinned = Paint.Of("#4a4a48", 0.25f, 0.5f).With(Pattern.Metal, "#3a2114", 5f),
        Flame = Paint.Of("#ffb45a", 0f, 0f, 3.2f), Drop = Paint.Of("#8fa0b0", 0.6f, 0f, 0.12f);

    static Vector3[] Bend(int pieces, Func<float, Vector3> at) => Enumerable.Range(0, pieces + 1).Select(i => at(i / (float)pieces)).ToArray();

    public static GameObject[] All(Func<string, int> priceOf) => new[] { Prisoner(), Stall(priceOf), Basket(), Behind() };

    // A hair or a thin rope: three sides and open ends that nobody sees.
    static void Strand(Sculpt s, Paint paint, Vector3[] path, Func<float, float> thick)
    {
        Vector3 aside = Vector3.Cross((path[path.Length - 1] - path[0]).normalized, V(0.31f, 0.2f, 0.93f)).normalized;
        s.Sheet(paint, (r, c) =>
        {
            int i = Mathf.RoundToInt(r * (path.Length - 1));
            Vector3 along = (path[Mathf.Min(i + 1, path.Length - 1)] - path[Mathf.Max(i - 1, 0)]).normalized, outward = Quaternion.AngleAxis(c * 360f, along) * (aside - along * Vector3.Dot(aside, along)).normalized;
            return (path[i] + outward * thick(r), outward);
        }, path.Length, 4);
    }

    // ---- He himself

    static GameObject Prisoner()
    {
        Seed(1901);
        var model = new Model("Gerald at the window");
        var torso = new Sculpt();
        // A shirt with stripes, as wide as he once was.
        float Wide(float y) => y > 0.43f ? Mathf.Lerp(0.175f, 0.062f, Mathf.Sin((y - 0.43f) / 0.09f * Mathf.PI / 2f)) : Mathf.Lerp(0.15f, 0.175f, y / 0.43f);
        Striped(torso, 15, 29, (t, a) =>
        {
            float y = Mathf.Lerp(-0.06f, 0.52f, t), x = Mathf.Cos(a), z = Mathf.Sin(a), wide = Wide(y), deep = Mathf.Lerp(0.105f, 0.09f, t) * (y > 0.46f ? wide / Wide(0.46f) : 1f);
            // Hollow chest, round back, and folds that hang from the shoulders.
            float fold = 0.007f * Mathf.Sin(a * 7f + 2f * Mathf.Sin(y * 9f)) * (1f - t) + 0.004f * Mathf.Sin(a * 13f + y * 20f);
            return V(x * (wide + fold), y + (t < 0.01f ? 0.02f * Mathf.Sin(a * 5f) + 0.012f * Mathf.Sin(a * 11f) : 0f), z * (deep + fold) - 0.035f * t * t + (z < 0f ? -0.02f * Mathf.Sin(t * Mathf.PI) : 0f));
        });
        new Volume().Limb(V(0f, 0.47f, -0.03f), V(0f, 0.6f, 0.02f), 0.05f, 0.043f).Limb(V(-0.03f, 0.48f, 0.01f), V(-0.018f, 0.58f, 0.045f), 0.012f, 0.01f).Limb(V(0.03f, 0.48f, 0.01f), V(0.018f, 0.58f, 0.045f), 0.012f, 0.01f).Skin(torso, Green.Times(0.8f), Fine);
        // His number, half torn off.
        torso.Box(Pale.Times(1.2f), V(0.085f, 0.33f, 0.092f), V(0.042f, 0.021f, 0.002f), 0.001f, Quaternion.Euler(-4f, 12f, -9f), 1);
        Marks(torso, Mark, "13", V(0.085f, 0.33f, 0.096f), V(-1f, 0.12f, 0f), Vector3.up, 0.024f, 0.0022f);
        foreach (float side in Sides) new Volume().Limb(V(side * 0.07f, -0.02f, 0.01f), V(side * 0.09f, -0.03f, 0.27f), 0.066f, 0.05f).Limb(V(side * 0.09f, -0.03f, 0.27f), V(side * 0.09f, -0.36f, 0.24f), 0.048f, 0.03f).Skin(torso, Trousers, 0.034f);
        Transform body = model.Part("Body", null, Hips, torso);
        Head(model, body);
        foreach (float side in Sides) Arm(model, body, side, side < 0f ? " L" : " R");
        // The board he sits on, with its two ropes.
        var seat = new Sculpt();
        seat.Box(Board, Hips + V(0f, -0.1f, 0f), V(0.27f, 0.014f, 0.1f), 0.005f, Quaternion.Euler(0f, 0f, 2f), 1);
        foreach (float side in Sides) seat.Tube(Rope, 0.011f, 5, Hips + V(side * 0.245f, -0.13f, 0f), Hips + V(side * 0.245f, 0.6f, -0.03f), Hips + V(side * 0.2f, 2.6f, -0.08f));
        model.Part("Seat", null, Vector3.zero, seat);
        return model.Save();
    }

    // Every stripe is a ring of its own, so the edges between them are sharp. At: from 0 below to 1 above, and around.
    static void Striped(Sculpt s, int stripes, int columns, Func<float, float, Vector3> at)
    {
        for (int i = 0; i < stripes; i++)
        {
            float from = i / (float)stripes, to = (i + 1f) / stripes;
            int first = s.Count;
            s.Sheet(i % 2 == 0 ? Pale : Dark, (r, c) =>
            {
                float t = Mathf.Lerp(from, to, r), a = c * 2f * Mathf.PI;
                Vector3 up = at(Mathf.Min(1f, t + 0.01f), a) - at(Mathf.Max(0f, t - 0.01f), a), round = at(t, a + 0.02f) - at(t, a - 0.02f), normal = Vector3.Cross(up, round).normalized, middle = (at(t, 0f) + at(t, Mathf.PI)) / 2f;
                return (at(t, a), Vector3.Dot(normal, at(t, a) - middle) < 0f ? -normal : normal);
            }, 2, columns);
            // Sweat, soot and old soup.
            s.Shade(first, (p, n, c) => c * (0.72f + 0.4f * Mathf.PerlinNoise(p.x * 14f + 5f, p.y * 11f + p.z * 9f)));
        }
    }

    static void Arm(Model model, Transform body, float side, string which)
    {
        var sleeve = new Sculpt();
        // The left sleeve is gone below the elbow, the right one above it.
        float length = side < 0f ? Upper : 0.17f;
        Striped(sleeve, side < 0f ? 8 : 5, 17, (t, a) =>
        {
            float y = Mathf.Lerp(-length, 0.035f, t), wide = Mathf.Lerp(0.05f, 0.056f, t) * (t > 0.85f ? Mathf.Lerp(1f, 0.35f, (t - 0.85f) / 0.15f) : 1f) + 0.004f * Mathf.Sin(a * 5f + y * 40f);
            return V(Mathf.Cos(a) * wide, y + (t < 0.01f ? 0.022f * Mathf.Sin(a * 4f) + 0.012f * Mathf.Sin(a * 9f) : 0f), Mathf.Sin(a) * wide);
        });
        Paint skin = side < 0f ? Tan : Green;
        new Volume().Limb(V(0f, -length + 0.06f, 0f), V(0f, -Upper, 0f), 0.031f, 0.027f).Ball(V(0f, -Upper, -0.004f), V(0.03f, 0.032f, 0.031f), 0.012f).Skin(sleeve, skin, Fine);
        Transform upper = model.Part("Upper arm" + which, body, Vector3.Scale(Shoulder, V(side, 1f, 1f)), sleeve);
        var lower = new Sculpt();
        new Volume().Limb(Vector3.zero, V(0f, -Lower * 0.35f, 0f), 0.026f, 0.031f).Limb(V(0f, -Lower * 0.35f, 0f), V(0f, -Lower, 0f), 0.031f, 0.02f).Skin(lower, side < 0f ? Green : Tan, Fine);
        for (int i = 0; i < 9; i++)
        {
            Vector3 outward = Quaternion.Euler(0f, i * 40f, 0f) * Vector3.forward;
            lower.Beam(Thread, outward * 0.031f + V(0f, -0.055f, 0f), outward * 0.033f + V(0f, -0.026f, 0f), 0.0018f, 0.0018f);
        }
        // What is left of a shackle.
        if (side > 0f)
        {
            Ironwork.Hoop(lower, Rust, V(0f, -Lower + 0.028f, 0f), Vector3.up, 0.032f, 0.0075f, 12, 5);
            Ironwork.Chain(lower, Rust, V(0f, -Lower + 0.02f, -0.034f), V(0.004f, -Lower - 0.12f, -0.055f), 0.036f, 0.0042f);
        }
        Transform elbow = model.Part("Lower arm" + which, upper, V(0f, -Upper, 0f), lower);
        model.Part("Hand" + which, elbow, V(0f, -Lower, 0f), Grip(side < 0f ? Tan : Green, side));
    }

    // Fingers closed around something that lies along x. The hand hangs down and holds it in front of its palm.
    static Sculpt Grip(Paint skin, float side)
    {
        var s = new Sculpt();
        var hand = new Volume().Limb(V(0f, 0.012f, 0f), V(0f, -0.03f, 0f), 0.02f, 0.024f).Block(V(0f, -0.052f, 0f), V(0.037f, 0.034f, 0.013f), 0.012f, 0.02f);
        for (int i = 0; i < 4; i++)
        {
            float x = -0.03f + i * 0.02f, big = i == 0 || i == 3 ? 0.9f : 1f;
            Vector3 a = V(x, -0.08f, 0.003f), b = V(x * 1.04f, -0.112f * big - 0.008f, 0.02f), c = V(x * 1.02f, -0.103f * big, 0.05f), d = V(x, -0.078f, 0.056f);
            hand.Limb(a, b, 0.0105f, 0.0098f, 0.005f).Limb(b, c, 0.0102f, 0.009f, 0.003f).Limb(c, d, 0.009f, 0.0078f, 0.003f).Ball(b, Vector3.one * 0.0115f, 0.003f);
        }
        hand.Limb(V(side * -0.034f, -0.035f, 0.008f), V(side * -0.045f, -0.066f, 0.036f), 0.0125f, 0.0105f, 0.01f).Limb(V(side * -0.045f, -0.066f, 0.036f), V(side * -0.026f, -0.086f, 0.055f), 0.0105f, 0.0085f, 0.004f);
        hand.Skin(s, skin, 0.0135f);
        // Dirt in every fold, and black nails.
        s.Shade(0, (p, n, c) => c * Mathf.Lerp(0.45f, 1f, Mathf.Clamp01((hand.At(p + n * 0.007f) - 0.003f) / 0.004f)));
        for (int i = 0; i < 4; i++) s.Lathe(Mark, V(-0.03f + i * 0.02f, -0.08f, 0.0635f), Vector3.forward, 6, H(0.006f, -0.002f), H(0.0045f, 0.0015f), H(0f, 0.002f));
        return s;
    }

    static void Head(Model model, Transform body)
    {
        Transform joint = model.Joint("Head", body, Neck);
        // The skull of before, only much thinner: hollow cheeks, deep sockets, a nose that broke twice.
        Volume Skull() => new Volume().Ball(V(0f, 0.19f, -0.005f), V(0.118f, 0.138f, 0.13f)).Ball(V(0f, 0.075f, 0.03f), V(0.076f, 0.075f, 0.085f), 0.05f).Ball(V(-0.066f, 0.142f, 0.078f), V(0.028f, 0.018f, 0.026f), 0.03f).Ball(V(0.066f, 0.139f, 0.078f), V(0.028f, 0.018f, 0.026f), 0.03f)
            .Limb(V(0.003f, 0.185f, 0.12f), V(0.012f, 0.15f, 0.152f), 0.012f, 0.014f, 0.014f).Limb(V(0.012f, 0.15f, 0.152f), V(0.002f, 0.117f, 0.166f), 0.014f, 0.019f, 0.01f).Ball(V(-0.014f, 0.113f, 0.147f), V(0.011f, 0.009f, 0.013f), 0.008f).Ball(V(0.018f, 0.113f, 0.147f), V(0.011f, 0.009f, 0.013f), 0.008f)
            .Limb(V(-0.08f, 0.222f, 0.094f), V(-0.02f, 0.21f, 0.126f), 0.013f, 0.013f, 0.02f).Limb(V(0.08f, 0.226f, 0.094f), V(0.02f, 0.208f, 0.126f), 0.013f, 0.013f, 0.02f)
            .CarveBall(V(-0.049f, 0.176f, 0.128f), V(0.034f, 0.03f, 0.032f), 0.016f).CarveBall(V(0.049f, 0.174f, 0.128f), V(0.029f, 0.026f, 0.03f), 0.016f).CarveBall(V(-0.088f, 0.092f, 0.07f), V(0.026f, 0.042f, 0.045f), 0.03f).CarveBall(V(0.088f, 0.092f, 0.07f), V(0.026f, 0.042f, 0.045f), 0.03f)
            .Ball(V(-0.121f, 0.15f, 0f), V(0.012f, 0.042f, 0.027f), 0.012f).Ball(V(0.121f, 0.157f, 0f), V(0.01f, 0.024f, 0.02f), 0.012f);
        Volume head = Skull();
        var skin = new Sculpt();
        // Still two halves that never met before.
        Skull().Cut(V(0.012f, 0f, 0f), Vector3.right).Skin(skin, Green, Fine);
        Skull().Cut(V(0.012f, 0f, 0f), Vector3.left).Skin(skin, Tan, Fine);
        // Grime in the sockets and the cheeks.
        skin.Shade(0, (p, n, c) =>
        {
            float socket = Mathf.Exp(-V(Mathf.Abs(p.x) - 0.049f, p.y - 0.17f, (p.z - 0.11f) * 0.5f).sqrMagnitude / 0.0009f), cheek = Mathf.Exp(-V(Mathf.Abs(p.x) - 0.075f, p.y - 0.09f, (p.z - 0.07f) * 0.5f).sqrMagnitude / 0.0014f);
            return c * (1f - 0.62f * socket - 0.4f * cheek) * (0.8f + 0.35f * Mathf.PerlinNoise(p.x * 40f + 9f, p.y * 40f + p.z * 30f));
        });
        int jawed = skin.Count;
        Seam(skin, head, V(0.012f, 0.325f, 0.5f), V(0.012f, 0.205f, 0.5f), 8);
        Seam(skin, head, V(-0.1f, 0.13f, 0.5f), V(-0.05f, 0.1f, 0.5f), 6);
        // Bushy brows, higher in the middle: he begs, always.
        foreach (float side in Sides)
            for (int i = 0; i < 9; i++)
            {
                float t = i / 8f;
                Vector3 root = head.Touch(V(side * Mathf.Lerp(0.018f, 0.082f, t), 0.224f - t * 0.018f, 0.5f), Vector3.back);
                Strand(skin, i % 2 == 0 ? Beard : Beard3, new[] { root - V(0f, 0f, 0.003f), root + V(side * 0.007f, 0.007f, 0.008f), root + V(side * (0.016f + 0.006f * (i % 3)), 0.004f + 0.006f * (i % 2), 0.012f) }, q => Mathf.Lerp(0.0045f, 0.0008f, q));
            }
        int browed = skin.Count;
        // Long thin hair at the sides and the back, nothing on top.
        for (int i = 0; i < 64; i++)
        {
            float a = Mathf.Lerp(-198f, 18f, (i + R(0.1f, 0.9f)) / 64f) * Mathf.Deg2Rad, high = R(0.17f, 0.285f) - (Mathf.Sin(a) > -0.3f ? 0.02f : 0f), length = R(0.2f, 0.42f);
            Vector3 way = V(Mathf.Cos(a), 0f, Mathf.Sin(a)), root = head.Touch(V(0f, high, 0f) + way * 0.5f, -way), down = root + V(way.x * 0.022f, -0.09f, way.z * 0.018f);
            Strand(skin, i % 3 == 0 ? Beard3 : i % 3 == 1 ? Beard : Beard2, new[] { root - way * 0.006f, root + way * 0.007f + V(0f, -0.02f, 0f), down, down + V(R(-0.015f, 0.015f) + way.x * 0.02f, -length * 0.5f, way.z * 0.012f), down + V(R(-0.03f, 0.03f) + way.x * 0.02f, -length, R(-0.02f, 0.02f)) }, q => Mathf.Lerp(0.0062f, 0.0008f, q));
        }
        // A few on top that he is proud of.
        for (int i = 0; i < 6; i++)
        {
            Vector3 root = head.Touch(V(-0.05f + i * 0.02f, 0.6f, R(-0.04f, 0.03f)), Vector3.down);
            Strand(skin, Beard3, new[] { root, root + V(R(-0.02f, 0.02f), 0.014f, -0.03f), root + V(R(-0.03f, 0.03f), -0.012f, -0.1f) }, q => Mathf.Lerp(0.0022f, 0.0007f, q));
        }
        model.Living("Face", joint, skin, skin, ("Open", skin.Bent(jawed, Model.Jaw(0.052f))), ("Brows", skin.Bent(browed, Model.Brows(0.215f))));

        (Vector3, Vector3) Front(float x, float y)
        {
            float angle = x / 0.085f;
            Vector3 point = head.Touch(V(Mathf.Sin(angle) * 0.5f, y, 0.03f + Mathf.Cos(angle) * 0.5f), V(-Mathf.Sin(angle), 0f, -Mathf.Cos(angle)));
            return (point, head.Normal(point));
        }
        Sculpt Teeth(float drop)
        {
            var grin = new Sculpt();
            Grin.On(grin, Front, 0.062f, 0.048f, 0.012f, 0.021f, 7, "#7d6f45", 23, drop);
            return grin;
        }
        model.Living("Mouth", joint, Teeth(0f), Teeth(0f), ("Open", Teeth(0.026f)), ("Round", Teeth(0.01f)));
        model.Part("Beard", joint, V(0f, 0.045f, 0.03f), Hair(head));

        foreach (float side in Sides)
        {
            string which = side < 0f ? " L" : " R";
            float size = side < 0f ? 0.031f : 0.0245f;
            Vector3 at = V(side * 0.0485f, 0.176f, 0.091f);
            var eye = new Sculpt();
            eye.Lathe(Eye, Vector3.zero, Vector3.forward, 14, Enumerable.Range(0, 9).Select(i => { float a = Mathf.Lerp(-90f, 90f, i / 8f) * Mathf.Deg2Rad; return H(Mathf.Cos(a) * size, Mathf.Sin(a) * size); }).ToArray());
            eye.Lathe(Iris, V(0f, 0f, size * 0.93f), Vector3.forward, 12, H(size * 0.42f, -size * 0.03f), H(size * 0.3f, size * 0.07f), H(0f, size * 0.1f));
            eye.Lathe(Pupil, V(0f, 0f, size * 0.96f), Vector3.forward, 10, H(size * 0.2f, 0f), H(size * 0.13f, size * 0.09f), H(0f, size * 0.11f));
            // Red at the edges: he has not slept since.
            eye.Shade(0, (p, n, c) => Color.Lerp(c, Color.Lerp(c, new Color(0.12f, 0.012f, 0.008f), 0.65f), Mathf.SmoothStep(0f, 1f, (new Vector2(p.x, p.y).magnitude / size - 0.45f) / 0.55f) * 0.7f));
            model.Part("Eye" + which, joint, at, eye, Quaternion.Euler(side < 0f ? -3f : 4f, side * -4f, 0f));
            var lid = new Sculpt();
            new Volume().Ball(Vector3.zero, Vector3.one * (size + 0.003f)).Cut(Vector3.zero, Vector3.down).Skin(lid, (side < 0f ? Green : Tan).Times(0.55f), Tiny);
            model.Part("Lid" + which, joint, at, lid, Quaternion.Euler(side < 0f ? -34f : -22f, 0f, 0f));
        }
    }

    // Down to his belt, clotted, with things in it that he keeps for later. In the space of the chin.
    static Sculpt Hair(Volume head)
    {
        var s = new Sculpt();
        Vector3 chin = V(0f, 0.045f, 0.03f);
        // A clotted mass with thinner hair over it.
        new Volume().Ball(V(0f, 0f, 0.028f), V(0.068f, 0.034f, 0.05f)).Limb(V(0f, -0.02f, 0.045f), V(0.004f, -0.22f, 0.07f), 0.05f, 0.022f, 0.05f).Limb(V(0.004f, -0.2f, 0.07f), V(-0.012f, -0.32f, 0.066f), 0.022f, 0.006f, 0.02f).Limb(V(0.03f, -0.1f, 0.058f), V(0.045f, -0.25f, 0.06f), 0.02f, 0.004f, 0.03f).Limb(V(-0.03f, -0.08f, 0.058f), V(-0.05f, -0.21f, 0.058f), 0.02f, 0.004f, 0.03f)
            .CarveBall(V(0f, 0.034f, 0.1f), V(0.05f, 0.022f, 0.04f), 0.012f).Fold(p => 0.0045f * Mathf.Sin(Mathf.Atan2(p.x, p.z + 0.01f) * 13f + p.y * 26f)).Skin(s, Beard2, 0.017f);
        for (int layer = 0; layer < 5; layer++)
            for (int i = 0; i < 26; i++)
            {
                // The last layer is the moustache, that hangs down on both sides of the mouth.
                bool isLip = layer == 4;
                float across = (i + R(0.2f, 0.8f)) / 26f * 2f - 1f, a = across * (isLip ? 0.75f : 1.45f), y = isLip ? 0.094f - 0.03f * Mathf.Abs(across) : 0.038f - layer * 0.009f + 0.05f * across * across;
                Vector3 way = V(Mathf.Sin(a), 0f, Mathf.Cos(a)), root = head.Touch(V(0f, y, 0.03f) + way * 0.5f, -way) - chin, aside = V(isLip ? Mathf.Sign(across) * 0.03f : -across * 0.042f, 0f, 0f);
                float length = isLip ? R(0.05f, 0.08f) + 0.05f * Mathf.Abs(across) : (0.35f - 0.05f * layer) * (1f - 0.5f * across * across) * R(0.7f, 1.12f), swing = isLip ? 0f : R(-0.02f, 0.02f);
                Strand(s, i % 5 == 0 ? Beard3 : (i + layer) % 3 == 0 ? Beard2 : Beard, new[]
                {
                    root - way * 0.008f, root + way * 0.012f + V(0f, -0.012f, 0f) + aside * 0.5f, root + way * 0.022f + V(swing, -length * 0.3f, 0.008f) + aside, root + way * 0.02f + V(-swing * 0.6f, -length * 0.55f, 0.008f) + aside * 1.1f, root + way * 0.014f + V(swing, -length * 0.8f, 0.012f) + aside * 1.2f, root + V(-swing, -length, 0.004f) + aside * 1.3f,
                }, q => (isLip ? 0.0052f : 0.0062f) * (1f - 0.88f * q * q));
            }
        // Tied with a bit of string, a bone, a coin and a crust.
        s.Lathe(Rope, V(0.004f, -0.235f, 0.075f), Vector3.up, 10, H(0.03f, -0.006f), H(0.036f, 0f), H(0.03f, 0.006f));
        s.Tube(Eye.Times(0.7f), 0.0045f, 5, V(-0.05f, -0.13f, 0.1f), V(-0.012f, -0.155f, 0.112f));
        s.Box(Card.Times(0.6f), V(0.035f, -0.1f, 0.107f), V(0.011f, 0.007f, 0.007f), 0.004f, Quaternion.Euler(20f, 30f, 40f), 1);
        s.Lathe(Coin, V(0.022f, -0.19f, 0.103f), V(0.2f, 0.3f, 1f), 9, H(0f, 0f), H(0.011f, 0f), H(0.011f, 0.0025f), H(0f, 0.0025f));
        s.Shade(0, (p, n, c) => c * Mathf.Lerp(0.55f, 1.1f, Mathf.PerlinNoise(p.x * 30f + 4f, p.y * 16f)));
        return s;
    }

    static void Seam(Sculpt sculpt, Volume under, Vector3 from, Vector3 to, int count)
    {
        Vector3[] line = Enumerable.Range(0, count).Select(i => under.Touch(Vector3.Lerp(from, to, i / (count - 1f)), Vector3.back)).ToArray();
        sculpt.Tube(Thread, line, _ => 0.0022f, 4);
        Vector3 across = Vector3.Cross((to - from).normalized, Vector3.forward) * 0.011f;
        for (int i = 1; i < count - 1; i++) sculpt.Beam(Thread, line[i] - across + Vector3.forward * 0.002f, line[i] + across + Vector3.forward * 0.002f, 0.0018f, 0.0018f);
    }

    // ---- What he sells on

    // Digits as somebody draws them who was never paid by the hour. Right is right for whoever reads it.
    static readonly string[] Digits =
    {
        ".5 1,.1 .8,0 .4,.3 0,.8 .1,1 .5,.8 .9,.5 1", ".2 .75,.55 1,.5 0", "0 .8,.4 1,.9 .8,.8 .5,0 0,1 .05", ".05 .95,.9 1,.4 .55,.9 .35,.6 0,0 .1", ".7 0,.75 1,0 .35,1 .4", ".9 1,.15 .95,.1 .55,.7 .6,.9 .25,.5 0,0 .1",
        ".8 1,.2 .6,.05 .2,.5 0,.9 .25,.6 .5,.1 .35", "0 .95,1 1,.35 0", ".5 .5,.1 .8,.5 1,.9 .8,.1 .25,.5 0,.95 .2,.5 .5", ".9 .7,.5 .5,.1 .75,.5 1,.9 .8,.7 0",
    };

    static void Marks(Sculpt s, Paint paint, string number, Vector3 middle, Vector3 right, Vector3 up, float high, float thick)
    {
        float wide = high * 0.6f, step = high * 0.86f;
        for (int i = 0; i < number.Length; i++)
        {
            Vector3 corner = middle + right * ((i - number.Length / 2f + 0.5f) * step - wide / 2f) - up * (high / 2f);
            Vector3[] line = Digits[number[i] - '0'].Split(',').Select(p => p.Split(' ').Select(x => float.Parse(x, System.Globalization.CultureInfo.InvariantCulture)).ToArray()).Select(p => corner + right * (p[0] * wide) + up * (p[1] * high)).ToArray();
            for (int k = 1; k < line.Length; k++) s.Beam(paint, line[k - 1], line[k], thick, 0.0008f);
        }
    }

    static GameObject Stall(Func<string, int> priceOf)
    {
        Seed(77);
        var model = new Model("Gerald stall");
        var s = new Sculpt();
        // Three crooked boards in the room and one that goes out through the bars.
        for (int i = 0; i < 3; i++)
        {
            float z = 0.1f + i * 0.155f, left = -0.56f + R(-0.03f, 0.02f), right = 0.73f + R(-0.03f, 0.04f);
            s.Box(Board.Times(0.85f + 0.13f * i), V((left + right) / 2f, PlankTop - 0.0135f + (i == 1 ? -0.003f : 0f), z), V((right - left) / 2f, 0.0125f, 0.0745f), 0.004f, Quaternion.Euler(R(-0.6f, 0.6f), R(-0.7f, 0.7f), R(-0.2f, 0.2f)), 1);
        }
        s.Box(Board.Times(0.7f), V(0.01f, PlankTop - 0.014f, -0.13f), V(0.37f, 0.012f, 0.155f), 0.004f, Quaternion.Euler(0f, 0.8f, 0f), 1);
        foreach (float x in new[] { -0.47f, 0.62f })
        {
            s.Box(Board.Times(0.6f), V(x, PlankTop - 0.045f, 0.24f), V(0.022f, 0.02f, 0.22f), 0.004f, null, 1);
            s.Beam(Board.Times(0.55f), V(x, PlankTop - 0.06f, 0.42f), V(x, 0.78f, 0.02f), 0.018f, 0.018f);
        }
        for (int i = 0; i < 12; i++) s.Lathe(Rust, V(i % 2 == 0 ? -0.47f : 0.62f, PlankTop - 0.001f, 0.06f + i / 2 * 0.075f), Vector3.up, 6, H(0.006f, 0f), H(0.004f, 0.003f), H(0f, 0.0035f));
        // What the rain and the wares left behind.
        s.Shade(0, (p, n, c) => c * (0.5f + 0.75f * Mathf.PerlinNoise(p.x * 9f + 3f, p.z * 14f + 8f)));
        model.Part("Plank", null, Vector3.zero, s);

        foreach ((string name, _, _, Vector3 at) in Wares)
        {
            // A folded piece of cardboard that leans back a little.
            var tag = new Sculpt();
            Quaternion lean = Quaternion.Euler(-24f, R(-14f, 14f), R(-4f, 4f));
            tag.Box(Card.Times(R(0.8f, 1.05f)), lean * V(0f, 0.026f, 0f), V(0.036f, 0.026f, 0.0014f), 0.001f, lean, 1);
            tag.Box(Card.Times(0.5f), V(0f, 0.018f, -0.024f), V(0.03f, 0.022f, 0.0012f), 0.001f, Quaternion.Euler(28f, 0f, 0f), 1);
            Marks(tag, Mark, priceOf(name).ToString(), lean * V(0f, 0.026f, 0.0022f), lean * Vector3.left, lean * Vector3.up, 0.031f, 0.0024f);
            model.Part("Tag " + name, null, at, tag);
        }

        // Bars as thick as a thumb. In the middle somebody has pulled at two of them for years.
        var bars = new Sculpt();
        const float deep = -0.1f, low = 1.1f;
        foreach (float side in Sides)
        {
            bars.Tube(Iron, 0.0165f, 7, V(side * 0.36f, low, deep), V(side * 0.36f, 2.92f, deep));
            bars.Tube(Iron, Bend(18, t => { float y = Mathf.Lerp(low, 3.32f, t); return V(side * (0.105f + 0.085f * Mathf.Exp(-Mathf.Pow((y - 1.7f) / 0.22f, 2f))), y, deep); }), _ => 0.0165f, 7);
        }
        foreach (float y in new[] { 1.24f, 2.12f, 2.75f })
        {
            bars.Box(Iron, V(0f, y, deep), V(0.44f, 0.017f, 0.007f), 0.003f, null, 1);
            foreach (float x in new[] { -0.36f, -0.105f, 0.105f, 0.36f }) bars.Lathe(Iron, V(x, y, deep), Vector3.up, 7, H(0.0165f, -0.026f), H(0.026f, -0.02f), H(0.026f, 0.02f), H(0.0165f, 0.026f));
        }
        model.Part("Bars", null, Vector3.zero, bars);

        Lamp(model);
        Weighing(model);
        Money(model);
        return model.Save();
    }

    static void Lamp(Model model)
    {
        var s = new Sculpt();
        s.Lathe(Tinned, Vector3.zero, Vector3.up, 12, H(0f, 0f), H(0.058f, 0f), H(0.06f, 0.012f), H(0.05f, 0.03f), H(0.036f, 0.036f), H(0.03f, 0.046f), H(0f, 0.046f));
        s.Lathe(Tinned, V(0f, 0.158f, 0f), Vector3.up, 12, H(0f, -0.004f), H(0.032f, 0f), H(0.05f, 0.004f), H(0.032f, 0.03f), H(0.02f, 0.034f), H(0.024f, 0.05f), H(0f, 0.058f));
        for (int i = 0; i < 4; i++)
        {
            Vector3 outward = Quaternion.Euler(0f, 45f + i * 90f, 0f) * Vector3.forward;
            s.Tube(Tinned, 0.0032f, 4, outward * 0.05f + V(0f, 0.03f, 0f), outward * 0.056f + V(0f, 0.095f, 0f), outward * 0.045f + V(0f, 0.162f, 0f));
        }
        Ironwork.Hoop(s, Tinned, V(0f, 0.098f, 0f), Vector3.up, 0.055f, 0.003f, 14, 4);
        s.Tube(Tinned, Bend(9, t => V(Mathf.Cos(t * Mathf.PI) * 0.062f, 0.1f + Mathf.Sin(t * Mathf.PI) * 0.155f, 0f)), _ => 0.0026f, 4);
        model.Part("Lantern", null, Lantern, s, Quaternion.Euler(0f, 20f, 0f));
        var flame = new Sculpt();
        flame.Lathe(Flame, Vector3.zero, Vector3.up, 7, H(0f, 0f), H(0.0095f, 0.012f), H(0.0105f, 0.022f), H(0.005f, 0.043f), H(0f, 0.058f));
        model.Part("Lantern flame", null, Lantern + V(0f, 0.05f, 0f), flame);
    }

    // Two dishes that are never level, on a hook in the bars.
    static void Weighing(Model model)
    {
        var s = new Sculpt();
        s.Tube(Rust, 0.004f, 5, V(0f, 0.045f, -0.045f), V(0f, 0.05f, 0f), V(0f, 0.01f, 0f));
        Ironwork.Hoop(s, Rust, Vector3.zero, Vector3.forward, 0.012f, 0.0035f, 10, 4);
        model.Part("Scales hook", null, Scales, s);
        var beam = new Sculpt();
        beam.Tube(Rust, Bend(6, t => V(Mathf.Lerp(-0.12f, 0.12f, t), -0.012f - 0.012f * Mathf.Cos(t * 6.28f), 0f)), t => 0.0048f, 5);
        beam.Prism(Rust, V(0f, -0.015f, 0f), H(0.006f, 0.002f), V(0f, -0.085f, 0f), H(0.0015f, 0.001f));
        model.Part("Scales beam", null, Scales, beam);
        foreach (float side in Sides)
        {
            var dish = new Sculpt();
            for (int i = 0; i < 3; i++) dish.Tube(Rust, 0.0013f, 3, Vector3.zero, Quaternion.Euler(0f, i * 120f, 0f) * V(0f, -0.17f, 0.052f));
            dish.Lathe(Rust, V(0f, -0.188f, 0f), Vector3.up, 13, H(0f, 0f), H(0.03f, 0.003f), H(0.054f, 0.018f), H(0.052f, 0.0185f), H(0.028f, 0.006f), H(0f, 0.004f));
            if (side < 0f) dish.Lathe(Tinned, V(0.006f, -0.184f, 0.004f), Vector3.up, 9, H(0f, 0f), H(0.017f, 0f), H(0.019f, 0.02f), H(0.009f, 0.027f), H(0.012f, 0.035f), H(0f, 0.038f));
            model.Part(side < 0f ? "Scales dish L" : "Scales dish R", null, Scales + V(side * 0.12f, -0.026f, 0f), dish);
        }
    }

    // An old tin for biscuits. The coins are one heap that comes up as there is more.
    static void Money(Model model)
    {
        var s = new Sculpt();
        s.Lathe(Tinned, Vector3.zero, Vector3.up, 14, H(0f, 0f), H(0.062f, 0f), H(0.064f, 0.004f), H(0.061f, 0.05f), H(0.064f, 0.092f), H(0.067f, 0.095f), H(0.063f, 0.097f), H(0.058f, 0.05f), H(0.06f, 0.004f), H(0f, 0.003f));
        s.Box(Card, V(0f, 0.05f, 0.066f), V(0.042f, 0.03f, 0.0012f), 0.001f, Quaternion.Euler(-3f, 0f, 4f), 1);
        model.Part("Money tin", null, Tin, s);
        var coins = new Sculpt();
        coins.Lathe(Coin.Times(0.5f), V(0f, -0.06f, 0f), Vector3.up, 12, H(0.056f, 0f), H(0.055f, 0.058f), H(0.03f, 0.066f), H(0f, 0.07f));
        for (int i = 0; i < 34; i++)
        {
            float a = i * 2.4f, r = 0.05f * Mathf.Sqrt((i + 0.5f) / 34f);
            coins.Lathe(Coin.Times(R(0.6f, 1.2f)), V(Mathf.Cos(a) * r, 0.0085f - r * 0.17f + (i % 3) * 0.002f, Mathf.Sin(a) * r), V(R(-0.7f, 0.7f), 1f, R(-0.7f, 0.7f)), 8, H(0f, -0.001f), H(0.0115f, -0.001f), H(0.0115f, 0.0012f), H(0f, 0.0012f));
        }
        model.Part("Money coins", null, Tin + V(0f, 0.012f, 0f), coins);
    }

    // The basket on its rope. Origin on its bottom; the rope to the pulley is stretched while the game runs.
    static GameObject Basket()
    {
        Seed(5);
        var model = new Model("Gerald basket");
        var s = new Sculpt();
        const int posts = 18, rows = 11;
        float Wide(float y) => 0.165f + 0.055f * Mathf.Sin(Mathf.Clamp01(y / 0.24f) * 1.9f);
        for (int r = 0; r < rows; r++)
        {
            float y = 0.012f + r * 0.022f;
            int row = r;
            s.Tube(r % 3 == 0 ? Wicker2 : Wicker, Bend(posts, t => { float a = t * 2f * Mathf.PI, w = Wide(y) + 0.0075f * Mathf.Cos(a * posts / 2f + row * Mathf.PI); return V(Mathf.Cos(a) * w, y + 0.004f * Mathf.Sin(a * 3f + row), Mathf.Sin(a) * w); }), _ => 0.0105f, 4);
        }
        for (int i = 0; i < posts; i++)
        {
            Vector3 way = Quaternion.Euler(0f, i * 360f / posts, 0f) * Vector3.forward;
            s.Tube(Wicker2, 0.006f, 4, way * Wide(0f), way * Wide(0.13f) + V(0f, 0.13f, 0f), way * Wide(0.25f) + V(0f, i % 5 == 0 ? 0.285f : 0.25f, 0f));
        }
        s.Tube(Wicker, Bend(26, t => { float a = t * 2f * Mathf.PI; return V(Mathf.Cos(a) * Wide(0.25f), 0.252f + 0.005f * Mathf.Sin(a * 9f), Mathf.Sin(a) * Wide(0.25f)); }), _ => 0.0145f, 5);
        s.Lathe(Wicker2, V(0f, 0.004f, 0f), Vector3.up, 16, H(0.165f, 0f), H(0f, 0.004f));
        // Three ropes that meet above it.
        for (int i = 0; i < 3; i++)
        {
            Vector3 way = Quaternion.Euler(0f, 30f + i * 120f, 0f) * Vector3.forward;
            s.Tube(Rope, 0.0062f, 5, way * 0.21f + V(0f, 0.235f, 0f), way * 0.13f + V(0f, 0.43f, 0f), V(0f, 0.6f, 0f));
        }
        s.Lathe(Rope, V(0f, 0.6f, 0f), Vector3.up, 8, H(0f, -0.02f), H(0.014f, -0.01f), H(0.016f, 0.008f), H(0.007f, 0.022f));
        model.Part("Basket", null, Vector3.zero, s);
        // One metre, along -y from its top.
        var rope = new Sculpt();
        rope.Tube(Rope, 0.0062f, 5, Vector3.zero, V(0f, -0.5f, 0f), V(0f, -1f, 0f));
        model.Part("Rope", null, V(0f, 0.6f, 0f), rope);
        return model.Save();
    }

    // Everything outside behind him: the wet night, what hangs there, and the pulley above the window.
    static GameObject Behind()
    {
        Seed(12);
        var model = new Model("Gerald night");
        var night = new Sculpt();
        // The room wanders, so it has its own mist: thick below, with a pale spot where the moon should be.
        const float far = 2.02f, middle = 1.348f;
        night.Sheet(Paint.Of("#ffffff", 0f, 0f, 1f), (r, c) => { float a = Mathf.Lerp(-0.72f, 0.72f, c); return (V(Mathf.Sin(a) * far, Mathf.Lerp(0.7f, 4.1f, r), middle - Mathf.Cos(a) * far), V(-Mathf.Sin(a), 0f, Mathf.Cos(a))); }, 22, 25);
        night.Shade(0, (p, n, c) =>
        {
            float moon = Mathf.Exp(-V(p.x + 0.18f, (p.y - 2.75f) * 0.9f, 0f).sqrMagnitude / 0.1f), low = Mathf.Exp(-Mathf.Max(0f, p.y - 1f) * 1.5f), drift = Mathf.PerlinNoise(p.x * 2.6f + 7f, p.y * 1.7f) * Mathf.PerlinNoise(p.x * 5f, p.y * 4f + 2f);
            float light = 0.0025f + 0.011f * low * (0.5f + drift) + 0.035f * moon * (0.6f + 0.8f * drift);
            return new Color(light * 0.72f, light * 0.86f, light);
        });
        model.Part("Mist", null, Vector3.zero, night);

        var hung = new Sculpt();
        void Hang(float x, float from, float to, float z) => hung.Tube(Rope, 0.006f, 4, V(x * 0.9f, 3.6f, z), V(x, from, z), V(x, to, z));
        // Two sacks that are full, a coil and two hooks.
        foreach ((float x, float y, float size) in new[] { (0.33f, 2.02f, 1f), (-0.37f, 2.38f, 0.8f) })
        {
            Hang(x, y + 0.3f, y + 0.16f * size, -0.62f);
            new Volume().Ball(V(x, y - 0.04f * size, -0.62f), V(0.1f, 0.12f, 0.075f) * size).Limb(V(x, y + 0.06f * size, -0.62f), V(x, y + 0.18f * size, -0.62f), 0.045f * size, 0.022f * size, 0.05f).Ball(V(x + 0.04f * size, y + 0.2f * size, -0.62f), V(0.04f, 0.022f, 0.03f) * size, 0.02f).Fold(p => 0.006f * Mathf.Sin(p.x * 70f + p.y * 20f)).Skin(hung, Sack, 0.024f);
            hung.Lathe(Rope, V(x, y + 0.15f * size, -0.62f), Vector3.up, 8, H(0.026f * size, -0.008f), H(0.034f * size, 0f), H(0.026f * size, 0.008f));
        }
        for (int i = 0; i < 4; i++) Ironwork.Hoop(hung, Rope.Times(0.8f + 0.1f * i), V(-0.16f + 0.006f * i, 2.5f, -0.6f + 0.012f * i), V(0.3f, 0.05f * i, 1f), 0.085f + 0.004f * (i % 2), 0.0075f, 16, 4);
        Hang(-0.16f, 2.8f, 2.58f, -0.58f);
        foreach ((float x, float y) in new[] { (0.12f, 2.42f), (0.2f, 2.68f) })
        {
            Hang(x, y + 0.2f, y + 0.05f, -0.55f);
            hung.Tube(Rust, Bend(8, t => V(x + Mathf.Sin(t * 4.4f) * 0.03f, y + 0.05f - t * 0.05f - Mathf.Sin(t * 3.1f) * 0.045f, -0.55f)), t => Mathf.Lerp(0.007f, 0.002f, t), 5);
        }
        model.Part("Hung", null, Vector3.zero, hung);

        var wheel = new Sculpt();
        wheel.Box(Iron, V(Pulley.x, Pulley.y + 0.05f, 0.45f), V(0.012f, 0.012f, 0.17f), 0.003f, null, 1);
        foreach (float side in Sides) wheel.Box(Iron, Pulley + V(side * 0.016f, 0.015f, 0f), V(0.003f, 0.05f, 0.014f), 0.002f, null, 1);
        wheel.Lathe(Board, Pulley - V(0.012f, 0f, 0f), Vector3.right, 12, H(0f, 0f), H(0.036f, 0f), H(0.028f, 0.008f), H(0.028f, 0.016f), H(0.036f, 0.024f), H(0f, 0.024f));
        wheel.Tube(Rope, 0.0062f, 5, Pulley + V(0f, 0.034f, 0f), V(0.4f, 2.86f, -0.03f), V(0.12f, 2.6f, -0.2f), V(0.1f, 2.3f, -0.26f));
        model.Part("Pulley", null, Vector3.zero, wheel);

        // Twice as high as what one sees, so that it can fall for ever.
        var rain = new Sculpt();
        for (int i = 0; i < 80; i++)
        {
            Vector3 at = V(R(-0.55f, 0.55f), R(0f, RainHigh), R(-0.66f, -0.24f));
            float length = R(0.07f, 0.16f);
            foreach (float up in new[] { 0f, RainHigh }) rain.Prism(Drop, at + V(0f, up, 0f), H(0.0009f, 0.0009f), at + V(0.012f, up + length, 0f), H(0.0006f, 0.0006f));
        }
        model.Part("Rain", null, V(0f, 0.95f, 0f), rain);
        return model.Save();
    }
}
