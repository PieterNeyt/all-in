using System.Linq;
using UnityEngine;
using static ChoreParts;
using static Stonework;

// For the tasks of the dining hall: clean plates, a candle for every guest, and the cauldron.
public static class ChoreDining
{
    public const string Plate = "Chore plate", Candle = "Chore place candle", Kettle = "Chore soup kettle", Card = "Chore name card";
    // Of a name card: how it leans, and how high its middle is.
    public const float CardLeans = 18f, CardMiddle = 0.037f;

    static readonly Paint China = Paint.Of("#d8d2c2", 0.75f).With(Pattern.Enamel, "#b3ab96", 0.8f), Rim = Paint.Of("#7e2027", 0.7f), Silver = Paint.Of("#a9a69c", 0.75f, 0.85f), Linen = Paint.Of("#c9c1ad", 0.05f).With(Pattern.Weave, "#8e8672", 1f), Brass = Paint.Of("#8a6a34", 0.5f, 0.75f).With(Pattern.Metal, "#4c3818", 0.6f),
        Black = Paint.Of("#1a1918", 0.35f, 0.45f).With(Pattern.Metal, "#0b0a0a", 0.7f), Broth = Paint.Of("#3a2415", 0.93f), Fat = Paint.Of("#7a5a2a", 0.9f), Bone = Paint.Of("#a99c80", 0.35f), Meat = Paint.Of("#5a2a20", 0.7f);

    public static GameObject[] All() => new[] { PlateModel(), CandleModel(), KettleModel(), CardModel() };

    // A deep plate full of soup on a flat one, a napkin and a spoon on it. Origin below, the guest is at +z.
    static GameObject PlateModel()
    {
        var model = new Model(Plate);
        var s = new Sculpt();
        s.Lathe(China, Vector3.zero, Vector3.up, 48, H(0.06f, 0f), H(0.075f, 0.002f), H(0.128f, 0.016f), H(0.134f, 0.019f), H(0.13f, 0.021f), H(0.086f, 0.0095f), H(0f, 0.0095f));
        s.Lathe(China, V(0f, 0.01f, 0f), Vector3.up, 48, H(0.046f, 0f), H(0.05f, 0.002f), H(0.088f, 0.03f), H(0.106f, 0.036f), H(0.105f, 0.039f), H(0.084f, 0.034f), H(0.05f, 0.009f), H(0f, 0.0075f));
        foreach ((float r, float y) in new[] { (0.1305f, 0.0208f), (0.1025f, 0.0494f) })
            s.Tube(Rim, Enumerable.Range(0, 49).Select(i => i / 48f * 2f * Mathf.PI).Select(a => V(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r)).ToArray(), _ => 0.0016f, 5);
        s.Lathe(Silver, V(0.098f, 0.054f, 0.075f), V(-0.62f, -0.17f, -0.55f), 8, H(0f, 0f), H(0.005f, 0.003f), H(0.0035f, 0.05f), H(0.0025f, 0.11f), H(0f, 0.115f));
        s.Box(Silver, V(0.007f, 0.027f, -0.006f), V(0.014f, 0.0022f, 0.021f), 0.0022f, Quaternion.Euler(0f, 48f, 9f));
        // Nearly to the rim, with what was in the kettle.
        s.Lathe(Broth, V(0f, 0.01f, 0f), Vector3.up, 20, H(0.083f, 0.029f), H(0f, 0.0295f));
        s.Box(Meat, V(-0.03f, 0.039f, 0.03f), V(0.014f, 0.006f, 0.01f), 0f, Quaternion.Euler(8f, 30f, 0f));
        for (int i = 0; i < 3; i++) s.Box(Linen, V(-0.118f, 0.0215f + i * 0.004f, 0.02f), V(0.021f - i * 0.002f, 0.0019f, 0.055f - i * 0.004f), 0.0018f, Quaternion.Euler(0f, 12f + i * 2f, 0f));
        model.Part("Plate", null, Vector3.zero, s);
        return model.Save();
    }

    // Folded cardboard. Its written side looks to -z.
    static GameObject CardModel()
    {
        var model = new Model(Card);
        var s = new Sculpt();
        const float half = LayTable.CardWide / 2f, high = 0.075f, deep = 0.0245f;
        foreach (float side in Sides) s.Sheet(Linen.Times(1.2f), (r, c) => (V((c - 0.5f) * 2f * half * -side, r * high, side * deep * (1f - r)), V(0f, 0.3f, side)), 2, 2);
        model.Part("Card", null, Vector3.zero, s);
        return model.Save();
    }

    static GameObject CandleModel()
    {
        var model = new Model(Candle);
        var s = new Sculpt();
        s.Lathe(Brass, Vector3.zero, Vector3.up, 24, H(0.05f, 0f), H(0.052f, 0.004f), H(0.03f, 0.012f), H(0.009f, 0.02f), H(0.007f, 0.05f), H(0.013f, 0.056f), H(0.007f, 0.062f), H(0.008f, 0.09f), H(0.026f, 0.098f), H(0.027f, 0.102f), H(0f, 0.102f));
        HallFurniture.Candle(s, V(0f, 0.1f, 0f), 0.11f, 0.012f, 3);
        model.Part("Stick", null, Vector3.zero, s);
        var flame = new Sculpt();
        HallFurniture.Flame(flame, Vector3.zero);
        model.Part("Flame", null, V(0f, 0.214f, 0f), flame);
        return model.Save();
    }

    // Cast iron, 0.62 high on three feet. The ears are at x +-0.47, 0.47 high.
    static GameObject KettleModel()
    {
        var model = new Model(Kettle);
        Transform pot = model.Joint("Pot", null, Vector3.zero);
        var s = new Sculpt();
        s.Lathe(Black, V(0f, 0.09f, 0f), Vector3.up, 56, H(0f, 0f), H(0.16f, 0.012f), H(0.29f, 0.06f), H(0.385f, 0.16f), H(0.415f, 0.27f), H(0.4f, 0.38f), H(0.365f, 0.45f), H(0.36f, 0.47f), H(0.4f, 0.5f), H(0.41f, 0.515f), H(0.4f, 0.528f), H(0.375f, 0.525f), H(0.345f, 0.49f), H(0.335f, 0.46f), H(0.37f, 0.38f), H(0.385f, 0.27f), H(0.36f, 0.18f));
        foreach (float y in new[] { 0.33f, 0.47f }) s.Tube(Black, Enumerable.Range(0, 57).Select(i => i / 56f * 2f * Mathf.PI).Select(a => V(Mathf.Cos(a), 0f, Mathf.Sin(a)) * (y < 0.4f ? 0.413f : 0.402f) + Vector3.up * y).ToArray(), _ => 0.008f, 6);
        for (int i = 0; i < 3; i++)
        {
            Vector3 way = Quaternion.Euler(0f, 30f + i * 120f, 0f) * Vector3.forward;
            s.Tube(Black, new[] { way * 0.27f + Vector3.up * 0.17f, way * 0.34f + Vector3.up * 0.09f, way * 0.345f + Vector3.up * 0.045f, way * 0.36f + Vector3.up * 0.022f }, t => Mathf.Lerp(0.04f, 0.026f, t), 9);
        }
        foreach (float side in Sides)
        {
            foreach (float z in new[] { -0.085f, 0.085f }) s.Box(Black, V(side * 0.405f, 0.47f, z), V(0.026f, 0.03f, 0.022f), 0.01f);
            s.Tube(Iron, new[] { V(side * 0.41f, 0.47f, -0.09f), V(side * 0.45f, 0.47f, -0.1f), V(side * 0.47f, 0.47f, -0.075f), V(side * 0.47f, 0.47f, 0f), V(side * 0.47f, 0.47f, 0.075f), V(side * 0.45f, 0.47f, 0.1f), V(side * 0.41f, 0.47f, 0.09f) }, _ => 0.013f, 9);
        }
        // Black below from years of fire, and what boiled over.
        s.Shade(0, (at, way, color) => color * Mathf.Lerp(0.45f, 1.1f, Mathf.Clamp01((at.y - 0.1f) / 0.35f + 0.4f * (Field(at, 0.1f, 211) - 0.5f))));
        for (int i = 0; i < 9; i++)
        {
            float a = i * 0.71f + 0.3f * Own(V(i, 0f, 0f), 212), low = Mathf.Lerp(0.42f, 0.24f, Own(V(i, 1f, 0f), 213));
            Vector3 way = V(Mathf.Cos(a), 0f, Mathf.Sin(a));
            if (Mathf.Abs(way.z) < 0.35f) continue;
            s.Tube(Fat.Times(0.5f), new[] { way * 0.413f + Vector3.up * 0.605f, way * 0.411f + Vector3.up * 0.58f, way * 0.372f + Vector3.up * 0.545f, way * 0.408f + Vector3.up * 0.46f, way * 0.419f + Vector3.up * low }, t => 0.007f + 0.005f * t, 6);
        }
        model.Part("Iron", pot, Vector3.zero, s);

        var soup = new Sculpt();
        HallFurniture.Soft(soup, Broth, 12, 49, (r, c) =>
        {
            float a = -c * 2f * Mathf.PI, far = r * 0.362f;
            return V(Mathf.Cos(a) * far, 0.004f * Mathf.Sin(far * 40f - a * 2f) * r, Mathf.Sin(a) * far);
        }, (r, c) => 0.8f + 0.5f * Field(V(r * Mathf.Cos(c * 6.28f), 0f, r * Mathf.Sin(c * 6.28f)), 0.25f, 214));
        for (int i = 0; i < 17; i++)
        {
            float a = i * 2.4f, far = 0.07f + 0.25f * Own(V(i, 0f, 1f), 215), size = 0.008f + 0.02f * Own(V(i, 0f, 2f), 216);
            soup.Lathe(Fat, V(Mathf.Cos(a) * far, 0.0045f, Mathf.Sin(a) * far), Vector3.up, 14, H(size, 0f), H(size * 0.85f, 0.002f), H(0f, 0.0025f));
        }
        for (int i = 0; i < 6; i++)
        {
            float a = i * 1.1f + 0.5f, far = 0.1f + 0.035f * i;
            Quaternion turn = Quaternion.Euler(i * 37f, i * 71f, i * 23f);
            soup.Box(i % 2 == 0 ? Meat : Fat.Times(0.8f), V(Mathf.Cos(a) * far, 0.004f, Mathf.Sin(a) * far), V(0.03f, 0.017f, 0.023f), 0.011f, turn);
        }
        // Ribs, and the end of a long bone.
        for (int i = 0; i < 4; i++) soup.Tube(Bone, new[] { V(-0.23f + i * 0.035f, -0.02f, 0.02f), V(-0.22f + i * 0.036f, 0.03f + 0.006f * i, 0.07f), V(-0.2f + i * 0.037f, 0.035f, 0.13f), V(-0.18f + i * 0.037f, -0.015f, 0.18f) }, t => 0.0075f - 0.002f * t, 7);
        soup.Tube(Bone, new[] { V(0.08f, -0.03f, -0.2f), V(0.15f, 0.03f, -0.17f), V(0.19f, 0.065f, -0.155f) }, t => t > 0.7f ? 0.022f : 0.013f, 9);
        model.Part("Soup", pot, V(0f, 0.505f, 0f), soup);

        var ladle = new Sculpt();
        ladle.Tube(Steel, new[] { V(0f, -0.15f, 0f), V(0f, 0.1f, 0.05f), V(0f, 0.36f, 0.14f), V(0f, 0.41f, 0.175f), V(0f, 0.385f, 0.205f) }, t => 0.0085f, 8);
        model.Part("Ladle", pot, V(-0.1f, 0.5f, 0.19f), ladle, Quaternion.Euler(0f, -28f, 0f));
        return model.Save();
    }
}
