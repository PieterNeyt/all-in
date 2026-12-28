using System.Linq;
using UnityEngine;
using static Stonework;
using static DrugParts;

// The bath that nobody drained. Whoever lies in it was the best guest of all: he stayed. What the host picks grows out of him.
// Origin on the floor below the middle, 1.8 m along x, his head at +x, +z is the side of the room.
public static class DrugTub
{
    public const string Name = "Drug tub";
    const float Rim = 0.6f, HalfX = 0.86f, HalfZ = 0.4f, Slime = 0.45f;

    static readonly Paint Enamel = Paint.Of("#6e6a5c", 0.5f), Cast = Paint.Of("#25211e", 0.2f, 0.35f), Scum = Paint.Of("#26281a", 0.72f), Hair = Paint.Of("#0d0a08", 0.4f);

    // Where a mushroom can be picked: in his open hand, at his collar, on his knee and on the rim.
    public static readonly (Vector3 at, float turn)[] Picks = { (V(-0.03f, 0.445f, 0.545f), 0f), (V(0.4f, 0.605f, 0.15f), 40f), (V(-0.41f, 0.665f, 0.12f), 80f), (V(0.08f, 0.622f, -0.4f), 120f) };

    static Vector3 Oval(float a, float part, float y)
    {
        float cos = Mathf.Cos(a), sin = Mathf.Sin(a), round = Mathf.Pow(Mathf.Pow(Mathf.Abs(cos), 2.6f) + Mathf.Pow(Mathf.Abs(sin), 2.6f), -1f / 2.6f);
        return V(cos * round * HalfX * part, y, sin * round * HalfZ * part);
    }

    static float Narrow(float high) => Mathf.Lerp(0.68f, 1f, Mathf.Pow(Mathf.Clamp01(high), 0.45f));

    public static GameObject Build()
    {
        Seed(31);
        var model = new Model(Name);
        var tub = new Sculpt();
        HallFurniture.Soft(tub, Cast, 9, 37, (r, c) => Oval((1f - c) * 2f * Mathf.PI, Narrow(1f - r), Mathf.Lerp(Rim, 0.13f, r)), (r, c) => 1f);
        HallFurniture.Soft(tub, Enamel, 4, 37, (r, c) => Oval(c * 2f * Mathf.PI, Narrow(1f - r * 0.4f) - 0.035f, Mathf.Lerp(Rim, Slime - 0.03f, r)), (r, c) => Mathf.Lerp(1f, 0.35f, r));
        Lean.Cord(tub, Enamel, Enumerable.Range(0, 37).Select(i => Oval(i * Mathf.PI / 18f, 1f, Rim)).ToArray(), _ => 0.026f, 8);
        foreach (float x in Sides)
            foreach (float z in Sides)
            {
                // Claws that hold on to the floor.
                Vector3 foot = V(x * 0.55f, 0f, z * 0.24f), away = V(x * 0.5f, 0f, z).normalized;
                Lean.Cord(tub, Cast, new[] { foot + V(0f, 0.2f, 0f), foot + away * 0.05f + V(0f, 0.12f, 0f), foot + away * 0.02f + V(0f, 0.05f, 0f), foot + away * 0.05f + V(0f, 0.025f, 0f) }, t => Mathf.Lerp(0.05f, 0.026f, t), 7);
                for (int i = -1; i <= 1; i++) Lean.Cord(tub, Cast, new[] { foot + away * 0.04f + V(0f, 0.03f, 0f), foot + Quaternion.Euler(0f, i * 34f, 0f) * away * 0.085f + V(0f, 0.03f, 0f), foot + Quaternion.Euler(0f, i * 34f, 0f) * away * 0.11f }, t => Mathf.Lerp(0.016f, 0.003f, t), 5);
            }
        // Two taps at his feet that gave up.
        foreach (float z in Sides)
        {
            Vector3 tap = V(-HalfX - 0.02f, Rim + 0.02f, z * 0.09f);
            tub.Lathe(Brass, tap, Vector3.up, 8, H(0.022f, 0f), H(0.018f, 0.05f), H(0.03f, 0.055f), H(0.012f, 0.075f), H(0f, 0.08f));
            foreach (Vector3 way in new[] { Vector3.right, Vector3.forward }) Lean.Cord(tub, Brass, 0.008f, 5, tap + V(0f, 0.065f, 0f) - way * 0.035f, tap + V(0f, 0.065f, 0f) + way * 0.035f);
        }
        Hose(tub, Brass, 0.016f, 7, 7, V(-HalfX - 0.03f, 0.55f, 0f), V(-HalfX - 0.03f, 0.72f, 0f), V(-HalfX + 0.05f, 0.75f, 0f), V(-HalfX + 0.1f, 0.69f, 0f));
        model.Part("Tub", null, Vector3.zero, tub);

        // Thick, with a skin on it.
        var slime = new Sculpt();
        HallFurniture.Soft(slime, Scum, 9, 37, (r, c) =>
        {
            Vector3 p = Oval((1f - c) * 2f * Mathf.PI, r * (Narrow(0.75f) - 0.03f), Slime);
            return p + Vector3.up * (0.02f * Field(p, 0.09f, 211) + 0.014f * Field(p, 0.035f, 212));
        }, (r, c) => 0.7f + 0.8f * Field(V(r * 3f, c * 12f, 0f), 0.5f, 213));
        model.Part("Slime", null, Vector3.zero, slime);

        Body(model);
        Filth.Over(model, (at, way, color) =>
        {
            float run = Field(V(at.x * 6f, at.y * 0.7f, at.z * 6f), 0.5f, 214), low = Mathf.Clamp01(1f - at.y / 0.25f);
            Color dirt = Color.Lerp(color, new Color(0.03f, 0.016f, 0.007f), Mathf.SmoothStep(0f, 1f, (run - 0.45f) / 0.3f) * 0.75f);
            return Filth.Dull(dirt, 0.85f, (0.55f + 0.7f * Field(at, 0.11f, 215)) * (1f - 0.5f * low));
        });
        Growth(model);
        return model.Save();
    }

    // ---- The guest

    static readonly Vector3 HeadAt = V(0.655f, 0.69f, 0.03f);
    // He lies back over the rim and still looks at the door.
    static readonly Quaternion HeadTurn = Quaternion.Euler(0f, -66f, 0f) * Quaternion.Euler(-34f, 0f, 9f);

    static void Body(Model model)
    {
        var torso = new Volume().Ball(V(0.27f, 0.465f, 0f), V(0.2f, 0.1f, 0.16f), 0.03f).Ball(V(0.42f, 0.53f, 0f), V(0.075f, 0.06f, 0.19f), 0.04f).Ball(V(0.03f, 0.385f, 0f), V(0.18f, 0.085f, 0.13f), 0.05f)
            .Limb(V(0.45f, 0.55f, 0.01f), V(0.6f, 0.645f, 0.02f), 0.05f, 0.042f, 0.03f)
            .Limb(V(0.44f, 0.592f, 0.03f), V(0.42f, 0.592f, 0.18f), 0.011f, 0.015f, 0.012f).Limb(V(0.44f, 0.592f, -0.03f), V(0.42f, 0.592f, -0.18f), 0.011f, 0.015f, 0.012f)
            // Cords in the neck.
            .Limb(V(0.45f, 0.6f, 0.02f), V(0.6f, 0.68f, 0.06f), 0.007f, 0.01f, 0.01f).Limb(V(0.45f, 0.6f, -0.02f), V(0.6f, 0.68f, -0.04f), 0.007f, 0.01f, 0.01f)
            // Where they came out of him he has opened.
            .CarveBall(V(0.23f, 0.585f, 0.01f), V(0.1f, 0.05f, 0.075f), 0.02f)
            // Ribs.
            .Fold(p => p.x < 0.08f || p.x > 0.4f ? 0f : 0.0075f * Mathf.Clamp01((p.x - 0.08f) * 14f) * Mathf.Clamp01((0.4f - p.x) * 20f) * (0.5f + 0.5f * Mathf.Sin((p.x + 0.35f * Mathf.Abs(p.z)) * 2f * Mathf.PI / 0.045f)) * Mathf.Clamp01(Mathf.Abs(p.z) * 18f));
        var s = new Sculpt();
        torso.Dress(s, Skin, 0.013f, 1f);
        s.Shade(0, (p, n, color) => Color.Lerp(color, new Color(0.03f, 0.006f, 0.005f), 0.9f * Mathf.SmoothStep(1f, 0f, ((p - V(0.23f, 0.56f, 0.01f)).magnitude - 0.065f) / 0.06f)));
        model.Part("Torso", null, Vector3.zero, s);

        var limbs = new Volume().Limb(V(0.42f, 0.53f, 0.18f), V(0.2f, 0.665f, 0.4f), 0.046f, 0.032f, 0.015f).Ball(V(0.2f, 0.665f, 0.4f), V(0.036f, 0.036f, 0.036f), 0.015f).Limb(V(0.2f, 0.665f, 0.4f), V(0.05f, 0.47f, 0.485f), 0.034f, 0.02f, 0.012f)
            .Limb(V(0.42f, 0.53f, -0.18f), V(0.33f, 0.6f, -0.34f), 0.044f, 0.031f, 0.015f).Limb(V(0.33f, 0.6f, -0.34f), V(0.12f, 0.652f, -0.385f), 0.033f, 0.02f, 0.012f)
            // Knees that no longer fit under.
            .Limb(V(-0.12f, 0.36f, 0.1f), V(-0.41f, 0.61f, 0.12f), 0.066f, 0.045f, 0.02f).Ball(V(-0.41f, 0.615f, 0.12f), V(0.048f, 0.045f, 0.044f), 0.015f).Limb(V(-0.41f, 0.6f, 0.12f), V(-0.62f, 0.3f, 0.1f), 0.044f, 0.034f, 0.02f)
            .Limb(V(-0.12f, 0.36f, -0.1f), V(-0.37f, 0.54f, -0.15f), 0.066f, 0.045f, 0.02f).Ball(V(-0.37f, 0.545f, -0.15f), V(0.048f, 0.045f, 0.044f), 0.015f).Limb(V(-0.37f, 0.54f, -0.15f), V(-0.6f, 0.3f, -0.1f), 0.044f, 0.034f, 0.02f);
        var arms = new Sculpt();
        limbs.Dress(arms, Skin, 0.013f, 0.8f);
        model.Part("Limbs", null, Vector3.zero, arms);
        var hands = new Sculpt();
        // One hangs out over the edge and offers what grew in it.
        Hand(hands, Skin, V(0.055f, 0.478f, 0.482f), V(-0.75f, -0.32f, 0.35f), V(-0.1f, 1f, 0.35f), 0.38f, 1f);
        model.Part("Hand", null, Vector3.zero, hands);
        hands = new Sculpt();
        Hand(hands, Skin, V(0.13f, 0.65f, -0.383f), V(-1f, -0.05f, 0.05f), V(0f, -1f, -0.25f), 0.55f, -1f);
        model.Part("Hand", null, Vector3.zero, hands);
        hands = new Sculpt();
        // Toes that came up at the other end.
        for (int i = 0; i < 5; i++) Egg(hands, Skin, V(-0.72f, 0.485f - 0.004f * i, 0.03f + 0.022f * i), V(0.017f - 0.0016f * i, 0.024f - 0.002f * i, 0.0115f - 0.001f * i), null, 5, 7);
        model.Part("Toes", null, Vector3.zero, hands);
        model.Part("Head", null, HeadAt, Head(), HeadTurn);
    }

    // From the middle of the skull, up through the crown, the face along +z.
    static Sculpt Head()
    {
        var skull = new Volume().Ball(V(0f, 0.02f, -0.012f), V(0.076f, 0.092f, 0.095f)).Ball(V(0f, -0.035f, 0.03f), V(0.056f, 0.07f, 0.058f), 0.03f)
            .Limb(V(-0.03f, 0.028f, 0.076f), V(0.03f, 0.028f, 0.076f), 0.012f, 0.012f, 0.018f).Ball(V(0.05f, -0.012f, 0.058f), V(0.021f, 0.013f, 0.02f), 0.014f).Ball(V(-0.05f, -0.012f, 0.058f), V(0.021f, 0.013f, 0.02f), 0.014f)
            .Limb(V(0f, 0.018f, 0.086f), V(0f, -0.022f, 0.105f), 0.0075f, 0.0125f, 0.01f)
            // The jaw has dropped as far as it goes.
            .Limb(V(-0.05f, -0.06f, 0f), V(-0.022f, -0.128f, 0.052f), 0.015f, 0.014f, 0.02f).Limb(V(0.05f, -0.06f, 0f), V(0.022f, -0.128f, 0.052f), 0.015f, 0.014f, 0.02f).Ball(V(0f, -0.128f, 0.056f), V(0.028f, 0.016f, 0.02f), 0.014f)
            .CarveBall(V(0.031f, 0.009f, 0.088f), V(0.019f, 0.015f, 0.021f), 0.009f).CarveBall(V(-0.031f, 0.009f, 0.088f), V(0.019f, 0.015f, 0.021f), 0.009f)
            .CarveBall(V(0.056f, -0.055f, 0.05f), V(0.018f, 0.03f, 0.028f), 0.02f).CarveBall(V(-0.056f, -0.055f, 0.05f), V(0.018f, 0.03f, 0.028f), 0.02f)
            .CarveBall(V(0f, -0.079f, 0.078f), V(0.027f, 0.036f, 0.045f), 0.008f).CarveBall(V(0f, 0.065f, 0.09f), V(0.05f, 0.012f, 0.012f), 0.02f);
        var s = new Sculpt();
        skull.Dress(s, Skin, 0.0062f, 1.1f);
        s.Shade(0, (p, n, color) =>
        {
            float mouth = V(p.x / 0.03f, (p.y + 0.079f) / 0.04f, (p.z - 0.05f) / 0.05f).magnitude, eye = V((Mathf.Abs(p.x) - 0.031f) / 0.02f, (p.y - 0.009f) / 0.016f, (p.z - 0.072f) / 0.02f).magnitude;
            return color * Mathf.Lerp(0.07f, 1f, Mathf.Clamp01((mouth - 0.75f) * 3f)) * Mathf.Lerp(0.22f, 1f, Mathf.Clamp01((eye - 0.7f) * 1.6f));
        });
        // One lid shut, the other never quite.
        Egg(s, Skin.Times(0.6f), V(0.031f, 0.008f, 0.07f), V(0.0165f, 0.0125f, 0.0135f), null, 6, 9);
        Egg(s, Paint.Of("#8a8468", 0.85f), V(-0.031f, 0.008f, 0.069f), V(0.0145f, 0.012f, 0.0135f), null, 6, 9);
        Egg(s, Dark, V(-0.032f, 0.0105f, 0.0805f), V(0.0038f, 0.0045f, 0.0025f), null, 4, 6);
        for (int i = 0; i < 7; i++)
        {
            float a = (i - 3) * 0.3f, x = Mathf.Sin(a) * 0.026f, z = 0.056f + Mathf.Cos(a) * 0.03f;
            if (i != 2) s.Prism(Bone, V(x, -0.043f, z), H(0.0038f, 0.003f), V(x, -0.0555f - 0.003f * Own(V(i, 0f, 0f), 216), z), H(0.0032f, 0.002f));
            if (i != 4 && i != 5) s.Prism(Bone.Times(0.8f), V(x * 0.85f, -0.117f, z - 0.012f), H(0.0034f, 0.0028f), V(x * 0.85f, -0.106f, z - 0.01f), H(0.0028f, 0.002f));
        }
        foreach (float side in Sides) Egg(s, Skin.Times(0.8f), V(side * 0.078f, -0.004f, -0.008f), V(0.009f, 0.029f, 0.018f), Quaternion.Euler(0f, side * 22f, side * -6f), 5, 7);
        // What hair he has left sticks to him.
        for (int i = 0; i < 26; i++)
        {
            float a = Mathf.Lerp(-2.5f, 2.5f, (i + 0.5f * Own(V(i, 0f, 0f), 217)) / 25.5f), wide = 0.0045f + 0.004f * Own(V(i, 0f, 0f), 218), length = 0.6f + 0.8f * Own(V(i, 0f, 0f), 219);
            Vector3 On(float t) => V(Mathf.Sin(a) * (0.03f + 0.052f * Mathf.Sin(t * 1.5f)), 0.02f + 0.097f * Mathf.Cos(t * 1.75f), -0.012f - Mathf.Cos(a) * (0.02f + 0.084f * Mathf.Sin(t * 1.5f)));
            Vector3 low = On(1f);
            Lean.Cord(s, Hair, new[] { On(0f), On(0.35f), On(0.7f), low, low + V(0.02f * Mathf.Sin(a), -0.045f, -0.02f * Mathf.Cos(a)) * length, low + V(0.015f * Mathf.Sin(a * 3f), -0.1f, -0.045f) * length }, t => wide * (1f - 0.75f * t), 4);
        }
        return s;
    }

    // ---- What grows out of him

    static void Growth(Model model)
    {
        var heart = new Sculpt();
        Cluster(heart, Top(0.535f), 0.23f, 0.01f, 0.075f, 0.31f, 0.075f, 17, 3);
        model.Part("Mushrooms heart", null, Vector3.zero, heart);
        var around = new Sculpt();
        Cluster(around, Top(0.55f), 0.24f, 0.01f, 0.125f, 0.13f, 0.033f, 26, 5);
        Cluster(around, Top(0.57f), 0.4f, -0.1f, 0.05f, 0.1f, 0.026f, 9, 7);
        Cluster(around, Top(0.46f), 0f, 0.04f, 0.09f, 0.13f, 0.032f, 11, 9);
        Cluster(around, Top(0.645f), -0.4f, 0.12f, 0.03f, 0.065f, 0.017f, 6, 11);
        Cluster(around, Top(0.46f), -0.2f, -0.2f, 0.08f, 0.09f, 0.026f, 8, 13);
        model.Part("Mushrooms chest", null, Vector3.zero, around);
        // In his mouth, and in the ear that he does not need.
        var face = new Sculpt();
        for (int i = 0; i < 7; i++) Mushroom(face, HeadAt + HeadTurn * V((i % 3 - 1) * 0.012f, -0.088f + 0.012f * (i / 3), 0.05f), HeadTurn * V((i % 3 - 1) * 0.5f, 0.1f * i - 0.3f, 1f), 0.055f + 0.012f * (i % 4), 0.011f + 0.003f * (i % 3), 400 + i, 8);
        for (int i = 0; i < 5; i++) Mushroom(face, HeadAt + HeadTurn * V(0.075f, 0.03f - 0.018f * i, -0.02f), HeadTurn * V(1f, 0.3f - 0.2f * i, 0.4f), 0.045f, 0.013f, 420 + i, 8);
        model.Part("Mushrooms face", null, Vector3.zero, face);

        // Over the edge and down to the floor.
        var low = new Sculpt();
        Vector3 Side(float a, float high) => Oval(a, Narrow((high - 0.13f) / (Rim - 0.13f)) + 0.008f, high);
        for (int i = 0; i < 30; i++)
        {
            float a = i * 0.2094f + 0.12f * Own(V(i, 0f, 0f), 221), shift = 0.25f * (Own(V(i, 0f, 0f), 222) - 0.5f), foot = Mathf.Lerp(0.14f, 0.42f, Own(V(i, 0f, 0f), 223));
            Lean.Cord(low, Thread.Times(0.45f + 0.5f * Own(V(i, 0f, 0f), 224)), Enumerable.Range(0, 6).Select(k => k == 0 ? Oval(a, 0.9f, Slime + 0.02f) : k == 1 ? Oval(a, 1f, Rim + 0.03f) : Side(a + shift * (k - 1) / 4f + 0.02f * Mathf.Sin(k * 2.1f + i), Mathf.Lerp(Rim - 0.01f, foot, (k - 2) / 3f))).ToArray(), t => Mathf.Lerp(0.007f, 0.0016f, t), 4);
        }
        foreach ((float a, float high, float size, int seed) in new[] { (1.15f, 0.36f, 0.06f, 2), (2.05f, 0.24f, 0.075f, 5), (0.5f, 0.2f, 0.05f, 8), (3.6f, 0.3f, 0.06f, 12), (5.2f, 0.26f, 0.06f, 15) })
        {
            Vector3 at = Side(a, high), way = V(at.x * 0.3f, 0f, at.z).normalized;
            Bracket(low, new WallFace(at - way * 0.012f - Vector3.up * high, Vector3.Cross(Vector3.up, way), way), 0f, high, size, seed);
        }
        model.Part("Threads", null, Vector3.zero, low);
    }
}
