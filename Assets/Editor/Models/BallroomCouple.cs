using System.Linq;
using UnityEngine;
using static Stonework;

// Who stayed when the music stopped: two of wax who still hold each other, and what the others left behind on the floor.
public static class BallroomCouple
{
    public const string Name = "Ballroom couple", ShoeName = "Ballroom shoe", FanName = "Ballroom fan", ChairName = "Ballroom fallen chair";

    static readonly Paint Tail = Paint.Of("#1d1b1f", 0.14f).With(Pattern.Cloth, "#0c0b0d", 1f), Gown = Paint.Of("#3d1c21", 0.2f).With(Pattern.Cloth, "#2b1216", 1f), Satin = Paint.Of("#7d5a52", 0.42f).With(Pattern.Cloth, "#3d2a26", 1f), Inside = Paint.Of("#2a2019", 0.08f),
        Bone = Paint.Of("#7a6c50", 0.4f), Paper = Paint.Of("#6b5a4a", 0.08f).With(Pattern.Cloth, "#372c23", 1f), Brass = Paint.Of("#6e5226", 0.5f, 0.6f);
    static readonly Color Dirt = Flesh.Of("#1a1310");

    public static GameObject[] All() => new[] { CoupleModel(), ShoeModel(), FanModel(), ChairModel() };

    // Origin on the floor between them. He looks along +z with his head bowed; she looks the other way, over his shoulder and past him.
    static GameObject CoupleModel()
    {
        const float apart = 0.215f;
        var model = new Model(Name);
        var s = new Sculpt();
        WeddingWax.Suited(s, Tail);
        model.Part("His body", null, V(0f, 0f, -apart), s);
        s = new Sculpt();
        WeddingWax.Standing(s, Gown);
        model.Part("Her body", null, V(0f, 0f, apart), s, Quaternion.Euler(0f, 180f, 0f));

        s = new Sculpt();
        WeddingWax.Head(s, WeddingWax.Look.Black);
        model.Part("His head", null, V(0f, 1.475f, -apart + 0.03f), s, Quaternion.Euler(17f, 16f, 6f));
        s = new Sculpt();
        WeddingWax.Head(s, WeddingWax.Look.Plum);
        model.Part("Her head", null, V(0f, 1.39f, apart), s, Quaternion.Euler(-4f, 152f, 9f));

        // One of his hands is on her back and one of hers on his shoulder. The other two ran together.
        s = new Sculpt();
        new Volume().Limb(V(0.165f, 1.405f, -apart), V(0.33f, 1.2f, 0.06f), 0.054f, 0.044f, 0.02f).Limb(V(0.33f, 1.2f, 0.06f), V(0.225f, 1.165f, 0.31f), 0.044f, 0.036f, 0.015f)
            .Limb(V(-0.165f, 1.405f, -apart), V(-0.4f, 1.27f, -0.15f), 0.054f, 0.044f, 0.02f).Limb(V(-0.4f, 1.27f, -0.15f), V(-0.56f, 1.41f, -0.04f), 0.044f, 0.036f, 0.015f)
            .Fold(p => 0.0035f * Mathf.Sin((p.x + p.z) * 70f + p.y * 24f)).Skin(s, Tail, 0.019f);
        s.Shade(0, (at, way, color) => Color.Lerp(color * Mathf.Lerp(0.6f, 1.3f, Flesh.Noise(at, 11f)), Dirt * 3f, 0.4f * Mathf.Clamp01(way.y * 1.6f - 0.6f)));
        model.Part("His sleeves", null, Vector3.zero, s);
        s = new Sculpt();
        var held = new Volume().Limb(V(-0.125f, 1.325f, apart), V(-0.37f, 1.2f, 0.19f), 0.037f, 0.029f).Limb(V(-0.37f, 1.2f, 0.19f), V(-0.575f, 1.42f, 0.055f), 0.029f, 0.0215f, 0.012f)
            .Limb(V(0.125f, 1.325f, apart), V(0.27f, 1.355f, 0.075f), 0.037f, 0.029f).Limb(V(0.27f, 1.355f, 0.075f), V(0.2f, 1.475f, -0.1f), 0.029f, 0.0215f, 0.012f);
        WeddingWax.Hand(held, 1f, V(0.205f, 1.165f, 0.33f), V(-1f, 0.05f, 0.06f), Vector3.up, 9f, 0.05f);
        WeddingWax.Hand(held, -1f, V(-0.57f, 1.42f, -0.03f), V(-0.4f, 0.75f, 0.45f), V(0.6f, 0.4f, 0f), 30f, 0.09f);
        WeddingWax.Hand(held, 1f, V(-0.575f, 1.42f, 0.055f), V(-0.4f, 0.75f, -0.45f), V(0.6f, 0.4f, 0f), 30f, 0.11f);
        WeddingWax.Hand(held, -1f, V(0.2f, 1.475f, -0.1f), V(-0.25f, -0.02f, -1f), V(-1f, 0.1f, 0f), 16f, 0.07f);
        WeddingWax.Hands(s, held);
        model.Part("Hands", null, Vector3.zero, s);
        return model.Save();
    }

    // Lies on its side, its toe along +z.
    static GameObject ShoeModel()
    {
        var model = new Model(ShoeName);
        Sculpt s = new Sculpt();
        // From heel to toe: how high the foot stands, how wide it is, and how high its side comes.
        (float z, float foot, float half, float top)[] cuts = { (-0.118f, 0.052f, 0.004f, 0.045f), (-0.112f, 0.05f, 0.017f, 0.052f), (-0.095f, 0.047f, 0.025f, 0.052f), (-0.06f, 0.04f, 0.0265f, 0.043f), (-0.02f, 0.022f, 0.026f, 0.037f), (0.02f, 0.008f, 0.031f, 0.034f), (0.05f, 0.004f, 0.036f, 0.033f), (0.075f, 0.003f, 0.035f, 0.034f), (0.1f, 0.004f, 0.027f, 0.028f), (0.118f, 0.006f, 0.014f, 0.019f), (0.125f, 0.008f, 0.002f, 0.007f) };
        Vector3 On(float r, float c, float less)
        {
            float at = Mathf.Clamp01(r) * (cuts.Length - 1), way = c * 2f - 1f;
            int i = Mathf.Min((int)at, cuts.Length - 2);
            var (a, b) = (cuts[i], cuts[i + 1]);
            float t = at - i, z = Mathf.Lerp(a.z, b.z, t), foot = Mathf.Lerp(a.foot, b.foot, t), half = Mathf.Max(0.001f, Mathf.Lerp(a.half, b.half, t) - less), top = Mathf.Lerp(a.top, b.top, t);
            // Over the toes it is closed; behind them it only has sides.
            float over = Flesh.Step(0.045f, 0.07f, z), turn = way * Mathf.Lerp(82f, 180f, over) * Mathf.Deg2Rad;
            return V(half * Mathf.Sin(turn) * (Mathf.Abs(way) > 0.6f && over < 1f ? 0.94f : 1f), foot + less + (top - less) * (0.5f - 0.5f * Mathf.Cos(Mathf.Min(Mathf.Abs(turn), Mathf.PI))) * Mathf.Lerp(2f, 1f, over), z);
        }
        HallFurniture.Soft(s, Satin, 31, 23, (r, c) => On(r, 1f - c, 0f), (r, c) => 1f);
        HallFurniture.Soft(s, Inside, 31, 23, (r, c) => On(r, c, 0.0022f), (r, c) => 1f);
        // Her heel, a buckle, and what she walked through before she lost it.
        s.Lathe(Satin.Times(0.8f), V(0f, 0f, -0.097f), V(0f, 1f, 0.04f), 14, H(0f, 0f), H(0.0105f, 0.0005f), H(0.0095f, 0.006f), H(0.0085f, 0.02f), H(0.012f, 0.036f), H(0.021f, 0.05f), H(0f, 0.052f));
        Lean.Cord(s, Brass, Enumerable.Range(0, 17).Select(i => i * Mathf.PI / 8f).Select(a => V(0.013f * Mathf.Cos(a), 0.041f + 0.004f * Mathf.Sin(a), 0.069f + 0.009f * Mathf.Sin(a))).ToArray(), _ => 0.0018f, 6);
        s.Shade(0, (at, way, color) => Color.Lerp(color * Mathf.Lerp(0.6f, 1.2f, Flesh.Noise(at, 45f)), Flesh.Of("#2a0708"), 0.85f * Flesh.Step(0.022f, 0.008f, at.y + 0.014f * Flesh.Noise(at, 60f))));
        Quaternion lies = Quaternion.Euler(0f, 0f, -84f);
        s.Reshape(0, s.Count, (at, way) => (lies * at + Vector3.up * 0.036f, lies * way));
        model.Part("Shoe", null, Vector3.zero, s);
        return model.Save();
    }

    // Open on the floor, its pin in the origin, spread around +z. Somebody stood on it.
    static GameObject FanModel()
    {
        var model = new Model(FanName);
        var s = new Sculpt();
        const int sticks = 15;
        const float half = 78f, inner = 0.12f, outer = 0.25f;
        float Turn(float i) => Mathf.Lerp(-half, half, i / (sticks - 1f));
        Vector3 At(float turn, float far, float high) => V(Mathf.Sin(turn * Mathf.Deg2Rad) * far, high, Mathf.Cos(turn * Mathf.Deg2Rad) * far);
        for (int i = 0; i < sticks; i++)
        {
            bool isOuter = i == 0 || i == sticks - 1;
            float turn = Turn(i), wide = isOuter ? 0.0085f : 0.0055f;
            // Two of them broke, and lie beside their place.
            if (i is 9 or 10) turn += 7f * (i - 8);
            Vector3 aside = At(turn + 90f, 1f, 0f);
            HallFurniture.Soft(s, Bone.Times(isOuter ? 0.9f : 0.75f), 9, 3, (r, c) => At(turn, Mathf.Lerp(-0.018f, isOuter ? outer : inner + 0.02f, r), 0.004f + 0.0005f * i + 0.0014f * Mathf.Sin(c * Mathf.PI)) + aside * ((c - 0.5f) * 2f * wide * (0.6f + 0.4f * Mathf.Sin(r * 9f))), (r, c) => 1f);
        }
        // Pleated paper, torn where the sticks broke.
        int first = s.Count;
        foreach ((int from, int to) in new[] { (0, 9), (11, sticks - 1) })
            HallFurniture.Soft(s, Paper, 7, (to - from) * 4 + 1, (r, c) =>
            {
                float i = Mathf.Lerp(from, to, c), torn = (to == 9 ? Flesh.Step(0.85f, 1f, c) : Flesh.Step(0.2f, 0f, c)) * 0.05f * (1f + Mathf.Sin(i * 11f));
                return At(Turn(i), Mathf.Lerp(inner, outer - torn, r), 0.008f + 0.013f * r * Mathf.Abs(Mathf.Sin(i * Mathf.PI)) + 0.02f * r * r * Flesh.Bell(c - 0.7f, 0.15f));
            }, (r, c) => Mathf.Lerp(0.55f, 1.1f, Mathf.Abs(Mathf.Sin(Mathf.Lerp(from, to, c) * Mathf.PI))));
        s.Shade(first, (at, way, color) =>
        {
            float far = V(at.x, 0f, at.z).magnitude, turn = Mathf.Atan2(at.x, at.z) * Mathf.Rad2Deg;
            // Painted roses that turned brown, a gold edge, and the sole of a shoe.
            color = Color.Lerp(color, Flesh.Of("#4a1518"), 0.8f * Flesh.Step(0.02f, 0.012f, Mathf.Abs(far - 0.19f) + 0.0016f * Mathf.Abs(Mathf.DeltaAngle(turn * 3f, 60f)) / 3f));
            color = Color.Lerp(color, Flesh.Of("#6e5226"), 0.8f * Flesh.Step(outer - 0.012f, outer - 0.006f, far));
            return Color.Lerp(color * Mathf.Lerp(0.65f, 1.1f, Flesh.Noise(at, 24f)), Dirt, 0.75f * Flesh.Step(0.055f, 0.03f, V((at.x + 0.09f) * 1.3f, 0f, (at.z - 0.16f) * 0.6f).magnitude));
        });
        s.Lathe(Brass, V(0f, 0.004f, 0f), Vector3.up, 10, H(0.006f, 0f), H(0.0055f, 0.011f), H(0f, 0.013f));
        model.Part("Fan", null, Vector3.zero, s);
        return model.Save();
    }

    // On its back and one side, as it fell; its legs point along +z. Origin on the floor below its middle.
    static GameObject ChairModel()
    {
        var model = new Model(ChairName);
        var s = new Sculpt();
        ChairRoom.Medal(s);
        Quaternion fell = Quaternion.Euler(-94f, 0f, 0f) * Quaternion.Euler(0f, 14f, 0f);
        s.Reshape(0, s.Count, (at, way) => (fell * at, fell * way));
        float low = 9f;
        s.Reshape(0, s.Count, (at, way) => { low = Mathf.Min(low, at.y); return (at, way); });
        s.Reshape(0, s.Count, (at, way) => (at + V(0f, -low, 0.45f), way));
        model.Part("Chair", null, Vector3.zero, s);
        return model.Save();
    }
}
