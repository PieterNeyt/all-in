using UnityEngine;

// What comes down on Gerald on the way back and what he throws himself: whole, and what is left of it. All lie or stand with their origin on the floor, the ones that hang with it at their lowest edge.
public static class FinaleModels
{
    public static readonly string[] Kinds = { "Loose cabinet", "Loose ceiling", "Loose chandelier" }, Broken = { "Broken cabinet", "Fallen ceiling", "Fallen chandelier" };
    public const string Chair = "Thrown chair", Planks = "Broken chair", Money = "Thrown money";
    const float Half = 0.62f, High = 2.15f;

    static readonly Paint Oak = Paint.Of("#3a2415", 0.3f).With(Pattern.Wood, "#22140b", 4f), Pale = Paint.Of("#8a6a45", 0.1f).With(Pattern.Wood, "#6b4d2f", 7f), Iron = Paint.Of("#24221f", 0.35f, 0.7f).With(Pattern.Metal, "#15130f", 6f), Plaster = Paint.Of("#8d8678", 0.05f).With(Pattern.Plaster, "#6b6458", 3f), Rope = Paint.Of("#8f7a55", 0.05f).With(Pattern.Cloth, "#6a5637", 40f), Wax = Paint.Of("#cfc2a0", 0.4f), Gold = Paint.Of("#b98d2f", 0.7f, 0.9f);

    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

    public static string All()
    {
        string said = "";
        foreach (GameObject one in new[] { Cabinet(), CabinetBroken(), Ceiling(), CeilingFallen(), Chandelier(false), Chandelier(true), ChairWhole(), ChairBroken(), Coins() }) said += Model.Report(one, 2500) + "\n";
        return said;
    }

    // Tall and shallow, two doors, and a rope around its crown that hangs down in front: that is what it is pulled over by.
    static GameObject Cabinet()
    {
        var s = new Sculpt();
        float deep = PieceRope.Deep;
        s.Box(Oak, V(0f, 0.06f, 0f), V(Half, 0.06f, deep), 0.01f, null, 1);
        s.Box(Oak, V(0f, High / 2f, 0f), V(Half - 0.03f, High / 2f - 0.1f, deep - 0.03f), 0.012f, null, 1);
        s.Box(Oak, V(0f, High - 0.05f, 0f), V(Half + 0.04f, 0.05f, deep + 0.03f), 0.02f, null, 1);
        foreach (float side in new[] { -1f, 1f })
        {
            s.Box(Oak.Times(1.25f), V(side * 0.29f, High / 2f, deep - 0.02f), V(0.27f, High / 2f - 0.17f, 0.018f), 0.012f, null, 1);
            foreach (float up in new[] { 0.27f, 0.73f }) s.Box(Oak.Times(0.8f), V(side * 0.29f, High * up, deep + 0.002f), V(0.19f, 0.36f, 0.01f), 0.02f, null, 1);
            s.Lathe(Iron, V(side * 0.05f, High * 0.5f, deep), Vector3.forward, 8, new Vector2(0.018f, 0f), new Vector2(0.012f, 0.02f), new Vector2(0.02f, 0.035f), new Vector2(0f, 0.045f));
        }
        float around = deep + 0.045f, wide = Half + 0.055f, at = High - 0.13f;
        s.Tube(Rope, 0.016f, 6, V(-wide, at, -around), V(-wide, at, around), V(0f, at - 0.02f, around + 0.01f), V(wide, at, around), V(wide, at, -around));
        s.Tube(Rope, 0.016f, 6, V(0.02f, at - 0.02f, around + 0.015f), V(0.03f, at - 0.5f, around + 0.02f), V(0f, at - 0.95f, around + 0.015f));
        s.Lathe(Rope, V(0f, at - 1.04f, around + 0.015f), Vector3.up, 7, new Vector2(0f, 0f), new Vector2(0.032f, 0.02f), new Vector2(0.03f, 0.07f), new Vector2(0.012f, 0.1f));
        var model = new Model(Kinds[0]);
        model.Part("Cabinet", null, Vector3.zero, s);
        return model.Save();
    }

    // Seen from above always another side of it; nothing stands higher than a foot.
    static void Boards(Sculpt s, Paint paint, int many, float reach, float longest, int seed)
    {
        var chance = new System.Random(seed);
        float R(float a, float b) => Mathf.Lerp(a, b, (float)chance.NextDouble());
        for (int i = 0; i < many; i++)
        {
            Quaternion turn = Quaternion.Euler(R(-7f, 7f), R(0f, 180f), R(-14f, 14f));
            float half = longest * R(0.35f, 1f) / 2f;
            s.Box(paint.Times(R(0.75f, 1.2f)), V(R(-reach, reach), 0.03f + 0.012f * i, R(-reach, reach)), V(half, 0.013f, R(0.04f, 0.11f)), 0.004f, turn, 1);
            s.Prism(Pale, V(half, 0.03f + 0.012f * i, 0f) * 0.2f + V(R(-reach, reach), 0.01f, R(-reach, reach)), new Vector2(0.03f, 0.008f), V(R(-reach, reach) * 0.2f, 0.06f, R(-reach, reach) * 0.2f) + V(R(-reach, reach), 0f, R(-reach, reach)) * 0.8f, new Vector2(0.004f, 0.004f));
        }
    }

    static GameObject CabinetBroken()
    {
        var s = new Sculpt();
        Boards(s, Oak, 13, 0.75f, 1.7f, 5);
        s.Box(Oak.Times(1.2f), V(-0.2f, 0.05f, 0.35f), V(0.27f, 0.018f, 0.8f), 0.01f, Quaternion.Euler(3f, 24f, 4f), 1);
        s.Tube(Rope, 0.016f, 6, V(-0.7f, 0.02f, -0.4f), V(-0.2f, 0.03f, -0.7f), V(0.3f, 0.02f, -0.5f), V(0.7f, 0.02f, -0.75f));
        return Flat(Broken[0], s);
    }

    static GameObject Flat(string name, Sculpt s)
    {
        var model = new Model(name);
        model.Part("Rest", null, Vector3.zero, s);
        return model.Save();
    }

    // A piece of plaster with its laths, on a beam that came along.
    static GameObject Ceiling()
    {
        var s = new Sculpt();
        var chance = new System.Random(3);
        float R(float a, float b) => Mathf.Lerp(a, b, (float)chance.NextDouble());
        const int corners = 9;
        for (int i = 0; i < corners; i++)
        {
            float turn = i * 360f / corners, far = R(0.36f, 0.5f);
            s.Box(Plaster.Times(R(0.85f, 1.1f)), Quaternion.Euler(0f, turn, 0f) * V(0f, 0.05f, far), V(R(0.22f, 0.32f), R(0.035f, 0.05f), R(0.24f, 0.36f)), 0.012f, Quaternion.Euler(R(-5f, 5f), turn + R(-20f, 20f), R(-4f, 4f)), 1);
        }
        s.Box(Plaster, V(0f, 0.05f, 0f), V(0.4f, 0.045f, 0.4f), 0.012f, Quaternion.Euler(0f, 20f, 0f), 1);
        for (int i = -3; i <= 3; i++) s.Beam(Pale, V(-R(0.6f, 0.95f), 0.11f, i * 0.17f), V(R(0.6f, 0.95f), 0.11f, i * 0.17f), 0.05f, 0.014f);
        s.Box(Oak, V(0.05f, 0.2f, 0.1f), V(0.09f, 0.08f, 1.05f), 0.015f, Quaternion.Euler(4f, 12f, 0f), 1);
        return Flat(Kinds[1], s);
    }

    static GameObject CeilingFallen()
    {
        var s = new Sculpt();
        var chance = new System.Random(8);
        float R(float a, float b) => Mathf.Lerp(a, b, (float)chance.NextDouble());
        for (int i = 0; i < 26; i++)
        {
            float far = Mathf.Sqrt(R(0f, 1f)) * 1.1f, size = R(0.05f, 0.2f) * (1.25f - far * 0.6f);
            s.Box(Plaster.Times(R(0.7f, 1.1f)), Quaternion.Euler(0f, R(0f, 360f), 0f) * V(0f, size * 0.3f, far), V(size, size * R(0.25f, 0.5f), size * R(0.6f, 1f)), 0.01f, Quaternion.Euler(R(-25f, 25f), R(0f, 360f), R(-20f, 20f)), 1);
        }
        for (int i = 0; i < 7; i++)
        {
            Vector3 at = V(R(-0.7f, 0.7f), 0.03f, R(-0.7f, 0.7f)), way = Quaternion.Euler(0f, R(0f, 360f), 0f) * V(R(0.2f, 0.55f), R(-0.01f, 0.05f), 0f);
            s.Beam(Pale, at - way, at + way, 0.05f, 0.014f);
        }
        s.Box(Oak, V(0.1f, 0.08f, 0f), V(0.09f, 0.08f, 1f), 0.015f, Quaternion.Euler(0f, 58f, 5f), 1);
        return Flat(Broken[1], s);
    }

    // An iron hoop on four chains with dead candles. Fallen: flat, with its chains over it.
    static GameObject Chandelier(bool isFallen)
    {
        var s = new Sculpt();
        const float wide = 0.62f, low = 0.04f;
        const int sides = 16;
        for (int i = 0; i < sides; i++) s.Beam(Iron, On(i, sides, wide, low), On(i + 1, sides, wide, low), 0.022f, 0.07f);
        s.Beam(Iron, V(-wide, low, 0f), V(wide, low, 0f), 0.03f, 0.02f);
        s.Beam(Iron, V(0f, low, -wide), V(0f, low, wide), 0.03f, 0.02f);
        for (int i = 0; i < 8; i++)
        {
            if (isFallen && i % 3 == 1)
            {
                Vector3 lies = On(i, 8, wide + 0.3f, 0.02f);
                s.Tube(Wax, 0.02f, 7, lies, lies + V(0.11f, 0f, 0.05f));
                continue;
            }
            Vector3 foot = On(i, 8, wide, low + 0.03f);
            s.Lathe(Iron, foot, Vector3.up, 8, new Vector2(0f, 0f), new Vector2(0.05f, 0.01f), new Vector2(0.055f, 0.03f));
            s.Lathe(Wax, foot + Vector3.up * 0.01f, Vector3.up, 7, new Vector2(0.022f, 0f), new Vector2(0.02f, 0.09f + 0.02f * (i % 3)), new Vector2(0f, 0.095f + 0.02f * (i % 3)));
        }
        Vector3 ring = isFallen ? V(0.35f, 0.1f, -0.25f) : V(0f, 0.75f, 0f);
        for (int i = 0; i < 4; i++) s.Tube(Iron, 0.011f, 5, On(i, 4, wide, low + 0.03f), (On(i, 4, wide, low) + ring) / 2f - Vector3.up * (isFallen ? 0.03f : 0.05f), ring);
        // Up into the dark; when it falls that end comes along.
        if (!isFallen) s.Tube(Iron, 0.014f, 5, ring, ring + V(0f, 2.4f, 0f));
        else s.Tube(Iron, 0.014f, 5, ring, V(0.8f, 0.02f, 0.1f), V(0.5f, 0.02f, 0.75f), V(-0.2f, 0.02f, 0.95f));
        return Flat(isFallen ? Broken[2] : Kinds[2], s);
    }

    static Vector3 On(int i, int of, float far, float high) => Quaternion.Euler(0f, i * 360f / of, 0f) * V(0f, high, far);

    // A heavy one from the hall: straight back, thick legs.
    static GameObject ChairWhole()
    {
        var s = new Sculpt();
        Paint leather = Paint.Of("#4a1a16", 0.35f).With(Pattern.Leather, "#30100d", 12f);
        s.Box(Oak, V(0f, 0.44f, 0f), V(0.27f, 0.03f, 0.25f), 0.012f, null, 1);
        s.Box(leather, V(0f, 0.485f, 0.01f), V(0.24f, 0.03f, 0.22f), 0.025f, null, 2);
        foreach (float side in new[] { -1f, 1f })
        {
            s.Box(Oak, V(side * 0.24f, 0.21f, 0.22f), V(0.03f, 0.21f, 0.03f), 0.008f, null, 1);
            s.Box(Oak, V(side * 0.24f, 0.6f, -0.23f), V(0.03f, 0.6f, 0.03f), 0.008f, null, 1);
            s.Beam(Oak, V(side * 0.24f, 0.16f, -0.22f), V(side * 0.24f, 0.16f, 0.22f), 0.03f, 0.04f);
        }
        s.Box(leather, V(0f, 0.86f, -0.225f), V(0.2f, 0.24f, 0.022f), 0.02f, null, 2);
        s.Box(Oak, V(0f, 1.15f, -0.23f), V(0.26f, 0.05f, 0.03f), 0.012f, null, 1);
        s.Beam(Oak, V(-0.24f, 0.58f, -0.23f), V(0.24f, 0.58f, -0.23f), 0.03f, 0.05f);
        return Flat(Chair, s);
    }

    static GameObject ChairBroken()
    {
        var s = new Sculpt();
        Boards(s, Oak, 9, 0.5f, 0.75f, 12);
        return Flat(Planks, s);
    }

    static GameObject Coins()
    {
        var s = new Sculpt();
        var chance = new System.Random(4);
        float R(float a, float b) => Mathf.Lerp(a, b, (float)chance.NextDouble());
        for (int i = 0; i < 14; i++) s.Lathe(Gold.Times(R(0.8f, 1.1f)), V(R(-0.45f, 0.45f), 0.002f + 0.001f * i, R(-0.4f, 0.4f)), Quaternion.Euler(R(-9f, 9f), 0f, R(-9f, 9f)) * Vector3.up, 9, new Vector2(0f, 0f), new Vector2(0.021f, 0f), new Vector2(0.021f, 0.005f), new Vector2(0f, 0.005f));
        return Flat(Money, s);
    }
}
