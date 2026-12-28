using System.Linq;
using UnityEditor;
using UnityEngine;

// The behind that sits on the throne and runs away from it: with a crown around its waist, the shut box in that, and two bare legs that fold away below it. BehindLook moves all of it.
// It stands on its origin; its best side is +z and it runs to -z.
public static partial class PartsOuter
{
    const float Broad = 0.95f, Waist = 0.325f, CrownX = 0.166f, CrownZ = 0.131f;
    static readonly Paint Gold = Paint.Of("#b98a34", 0.68f, 0.85f).Worn(Pattern.Metal, 0.3f, 7f), Ruby = Paint.Of("#7a0f1c", 0.9f), Sapphire = Paint.Of("#1b2f78", 0.9f), Pearl = Paint.Of("#cfc4ae", 0.75f), Nail = Paint.Of("#8f7d4c", 0.5f);

    public static GameObject Behind()
    {
        dice = new System.Random(44);
        var model = new Model("Gerald behind");
        Transform rig = model.Joint("Rig", null, Vector3.zero), flesh = model.Joint("Flesh", rig, Vector3.zero);
        Transform meat = Whole(model, "Buttocks", flesh, Vector3.zero, Buttocks());
        Transform[] cheeks = Sides.Select(side => model.Joint(side < 0f ? "Cheek L" : "Cheek R", flesh, V(side * 0.095f, 0.13f, 0.05f) * Broad)).ToArray();
        Bend(meat, flesh, cheeks);

        Sculpt crown = RoyalCrown();
        crown.Move(0, Vector3.zero, Quaternion.identity, Broad);
        Sculpt.Lighten(1.2f, crown);
        Transform ring = Whole(model, "Crown", flesh, V(0f, Waist, -0.004f) * Broad, crown);
        Sculpt chest = Chest();
        chest.Move(0, Vector3.zero, Quaternion.identity, Broad);
        Sculpt.Lighten(1.7f, chest);
        Transform box = Whole(model, "Jewels", flesh, V(0f, Waist + 0.032f, -0.004f) * Broad, chest);

        var look = model.Root.AddComponent<BehindLook>();
        (look.Rig, look.Flesh, look.CheekL, look.CheekR, look.Crown, look.Box, look.Lap) = (rig, flesh, cheeks[0], cheeks[1], ring, box, V(0f, 0.006f, 0.272f));
        look.Legs = Sides.Select(side =>
        {
            string mark = side < 0f ? " L" : " R";
            Transform hip = Whole(model, "Thigh" + mark, rig, V(side * 0.083f, 0.035f, -0.004f), Upper(side)), knee = Whole(model, "Shin" + mark, hip, Vector3.down * BehindLook.Thigh, Lower(side)), foot = Whole(model, "Foot" + mark, knee, Vector3.down * BehindLook.Shin, Bare(side));
            // Folded away: on the throne nobody knows that it has them.
            hip.localScale = Vector3.one * 0.05f;
            return new BehindLook.Leg { Hip = hip, Knee = knee, Foot = foot };
        }).ToArray();
        return model.Save();
    }

    // The one it sits on. It stays on the throne when it goes.
    public static GameObject VelvetCushion()
    {
        dice = new System.Random(44);
        var model = new Model("Velvet cushion");
        Sculpt s = Cushion();
        // The dent is where it sits: in the middle.
        s.Move(0, V(-SeatX * 0.8f, 0f, 0f), Quaternion.identity, 0.8f);
        Sculpt.Lighten(1.1f, s);
        Whole(model, "Cushion", null, Vector3.zero, s);
        return model.Save();
    }

    // Both cheeks are loose of the rest: the more to the back and the lower, the more they go their own way.
    static void Bend(Transform meat, Transform whole, Transform[] cheeks)
    {
        Mesh mesh = meat.GetComponent<MeshFilter>().sharedMesh;
        mesh.boneWeights = mesh.vertices.Select(v =>
        {
            Vector3 p = v / Broad;
            float loose = 0.94f * S((p.z + 0.03f) / 0.1f) * S((0.29f - p.y) / 0.13f), right = S(0.5f + p.x / 0.045f);
            return new BoneWeight { boneIndex0 = 0, weight0 = 1f - loose, boneIndex1 = 1, weight1 = loose * (1f - right), boneIndex2 = 2, weight2 = loose * right };
        }).ToArray();
        Transform[] bones = cheeks.Prepend(whole).ToArray();
        mesh.bindposes = bones.Select(b => b.worldToLocalMatrix * meat.localToWorldMatrix).ToArray();
        EditorUtility.SetDirty(mesh);
        AssetDatabase.SaveAssetIfDirty(mesh);
        Object.DestroyImmediate(meat.GetComponent<MeshRenderer>());
        var skin = meat.gameObject.AddComponent<SkinnedMeshRenderer>();
        (skin.sharedMesh, skin.bones, skin.rootBone, skin.sharedMaterial, skin.quality) = (mesh, bones, meat, Model.Clay(), SkinQuality.Bone4);
        Bounds around = mesh.bounds;
        around.Expand(0.12f);
        skin.localBounds = around;
    }

    // ---- The crown. Made for a head, and by now it is a belt. Its origin is the middle of its underside.

    static Sculpt RoyalCrown()
    {
        var s = new Sculpt();
        Vector3 On(float a, float out_, float y) => V(Mathf.Cos(a) * (CrownX + out_), y, Mathf.Sin(a) * (CrownZ + out_));
        Vector3 Way(float a) => V(Mathf.Cos(a) / CrownX, 0f, Mathf.Sin(a) / CrownZ).normalized;
        const float Tau = 2f * Mathf.PI, band = 0.04f;
        // Eight points, every second one lower, and a hollow line between them.
        float Top(float a)
        {
            float t = Mathf.Repeat(a / Tau * 8f + 0.5f, 1f) * 2f - 1f, tall = Mathf.FloorToInt(Mathf.Repeat(a / Tau * 8f + 0.5f, 8f)) % 2 == 0 ? 0.062f : 0.04f;
            return band + 0.004f + tall * Mathf.Pow(1f - Mathf.Abs(t), 1.7f);
        }
        foreach (bool isOut in new[] { true, false })
            s.Sheet(Gold, (r, c) =>
            {
                float a = c * Tau, y = Mathf.Lerp(0f, Top(a), r), flares = 0.16f * Mathf.Max(0f, y - band);
                Vector3 n = Way(a);
                return (On(a, (isOut ? 0.0022f : -0.0008f) + flares, y), isOut ? n : -n);
            }, 9, 193);
        // Two twisted wires around it, and small leaves along the band.
        foreach (float y in new[] { 0.004f, band })
            s.Sheet(Gold, (r, c) =>
            {
                float a = r * Tau, turn = c * Tau, twist = 2f * turn - r * Tau * 90f;
                Vector3 out_ = Way(a) * Mathf.Cos(turn) + Vector3.up * Mathf.Sin(turn);
                return (On(a, 0.004f, y) + out_ * (0.0043f + 0.0011f * Mathf.Cos(twist)), out_);
            }, 241, 7);
        Vector2[] bead = { H(0.0035f, 0f), H(0.0028f, 0.002f), H(0f, 0.0032f) };
        for (int i = 0; i < 48; i++) if (i % 6 != 0) { float a = i / 48f * Tau; s.Lathe(Gold, On(a, 0.002f, band / 2f + (i % 2 == 0 ? 0.007f : -0.007f)), Way(a), 7, bead); }
        for (int i = 0; i < 8; i++)
        {
            float a = i / 8f * Tau;
            Vector3 way = Way(a), at = On(a, 0.002f, band / 2f + 0.001f);
            bool isLarge = i % 2 == 0;
            float size = isLarge ? 0.0125f : 0.0095f;
            // One is gone: only the hole is left.
            Paint stone = i == 3 ? Black : i % 4 == 0 ? Ruby : isLarge ? Sapphire : i == 5 ? Pearl : Ruby;
            s.Lathe(Gold, at, way, 18, H(size * 1.45f, 0f), H(size * 1.4f, 0.003f), H(size * 1.1f, 0.0052f), H(size * 0.98f, 0.0045f), H(size * 0.98f, 0.002f));
            if (i == 3) s.Lathe(stone, at + way * 0.0021f, way, 14, H(size, 0f), H(0f, 0.0004f));
            else s.Lathe(stone, at + way * 0.002f, way, 14, H(size, 0f), H(size * 0.92f, 0.0045f), H(size * 0.55f, 0.0078f), H(0f, 0.0084f));
            Vector3 tip = On(a, 0.0007f + 0.16f * (Top(a) - band), Top(a) - 0.002f);
            float ball = isLarge ? 0.0082f : 0.0064f;
            s.Lathe(isLarge ? Pearl : Gold, tip, Vector3.up, 12, H(0f, -0.001f), H(ball * 0.7f, ball * 0.3f), H(ball, ball), H(ball * 0.7f, ball * 1.7f), H(0f, ball * 2f));
        }
        s.Shade(0, (p, n, c) =>
        {
            // Of the ground colour of a stone nothing goes.
            if (c.b > c.g) return c;
            c *= 0.72f + 0.5f * Rough(p, 120f);
            c = Color.Lerp(c, C("#2c1c0c"), 0.7f * S(Rough(p, 55f) * 3f - 1.25f));
            return Color.Lerp(c, Blood, 0.55f * S((0.012f + 0.014f * Noise(p * 60f) - p.y) / 0.008f));
        });
        return s;
    }

    // ---- The legs. Each hangs from its origin.

    static Color LegOf(Vector3 p, float side, float dirt)
    {
        Color own = Skin(p * 1.3f + Vector3.one * side, 0.3f) * (side < 0f ? new Color(0.86f, 1f, 0.84f) : new Color(1.16f, 0.98f, 0.86f));
        return Color.Lerp(own, Mud, dirt * (0.55f + 0.45f * Rough(p, 60f)));
    }

    static Sculpt Shaped(Volume shape, float cell, System.Func<Vector3, Color> colour)
    {
        var s = new Sculpt();
        shape.Skin(s, Dead, cell);
        s.Shade(0, (p, n, c) => { Color own = colour(p); return new Color(own.r, own.g, own.b, c.a); });
        Sculpt.Lighten(1.6f, s);
        return s;
    }

    static Sculpt Upper(float side)
    {
        const float down = BehindLook.Thigh;
        Volume shape = new Volume().Limb(V(0f, 0.012f, 0f), V(0f, -down, 0f), 0.058f, 0.041f).Ball(V(side * 0.012f, -0.02f, 0.016f), V(0.05f, 0.045f, 0.05f), 0.03f)
            // The knee is a face of folds.
            .Ball(V(0f, -down, -0.014f), V(0.031f, 0.029f, 0.03f), 0.012f);
        shape.Fold(p => 0.003f * (Noise(p * 55f) - 0.5f) + 0.0022f * Mathf.Sin(p.y * 420f) * Bell(p.y + down - 0.008f, 0.013f) * S(-p.z / 0.02f));
        Sculpt s = Shaped(shape, 0.0062f, p => Color.Lerp(Bruised(LegOf(p, side, 0.1f), p, V(side * 0.03f, -0.045f, -0.04f), 0.02f), C("#7d4038"), 0.35f * Bell((p - V(0f, -down, -0.04f)).magnitude, 0.022f)));
        Hairs(s, shape, 70, () => { Vector3 way = Quaternion.Euler(0f, R(0f, 360f), 0f) * Vector3.forward; return (V(0f, R(-down, -0.03f), 0f) - way * 0.3f, way); }, Vector3.down, 0.012f, 0.0004f, Vector3.zero);
        return s;
    }

    static Sculpt Lower(float side)
    {
        const float down = BehindLook.Shin;
        Volume shape = new Volume().Limb(Vector3.zero, V(0f, -down, 0f), 0.036f, 0.0235f).Ball(V(0f, -0.026f, 0.013f), V(0.031f, 0.031f, 0.027f), 0.02f)
            .Ball(V(0.022f, -down, 0f), V(0.008f, 0.009f, 0.009f), 0.008f).Ball(V(-0.022f, -down, 0f), V(0.008f, 0.009f, 0.009f), 0.008f);
        shape.Fold(p => 0.002f * (Noise(p * 70f) - 0.5f));
        Sculpt s = Shaped(shape, 0.0052f, p => LegOf(p, side, 0.15f + 0.4f * S((-p.y - 0.04f) / 0.04f)));
        Hairs(s, shape, 130, () => { Vector3 way = Quaternion.Euler(0f, R(0f, 360f), 0f) * Vector3.forward; return (V(0f, R(-down, -0.01f), 0f) - way * 0.3f, way); }, Vector3.down, 0.013f, 0.0004f, Vector3.zero);
        return s;
    }

    // Flat, and too large for the rest: that is what slaps.
    static Sculpt Bare(float side)
    {
        const float sole = -BehindLook.Sole;
        Volume shape = new Volume().Ball(V(0f, 0f, 0f), V(0.024f, 0.022f, 0.025f)).Ball(V(0f, sole + 0.017f, 0.014f), V(0.0235f, 0.019f, 0.022f), 0.014f)
            .Limb(V(0f, -0.006f, -0.006f), V(-side * 0.004f, sole + 0.012f, -0.046f), 0.021f, 0.0145f, 0.014f).Ball(V(side * 0.006f, sole + 0.011f, -0.036f), V(0.034f, 0.0135f, 0.022f), 0.014f);
        (float x, float z, float size)[] toes = { (-0.0255f, -0.07f, 0.0118f), (-0.0065f, -0.067f, 0.0088f), (0.0085f, -0.0625f, 0.0082f), (0.0225f, -0.056f, 0.0076f), (0.035f, -0.047f, 0.0072f) };
        foreach ((float x, float z, float size) in toes) shape.Limb(V(side * x * 0.85f, sole + 0.012f, z + 0.026f), V(side * x, sole + size, z), size * 0.9f, size, 0.006f);
        shape.Fold(p => 0.0012f * (Noise(p * 90f) - 0.5f)).Cut(V(0f, sole, 0f), Vector3.down);
        Sculpt s = Shaped(shape, 0.0042f, p =>
        {
            Color own = LegOf(p, side, 0.35f + 0.6f * S((sole + 0.014f - p.y) / 0.012f));
            return Color.Lerp(own, C("#7d4038"), 0.4f * S((-p.z - 0.055f) / 0.015f));
        });
        foreach ((float x, float z, float size) in toes)
        {
            Vector3 on = shape.Touch(V(side * x, 0.05f, z - size * 0.35f), Vector3.down), n = shape.Normal(on);
            s.Lathe(Nail, on - n * 0.0008f, n, 10, H(size * 0.62f, 0f), H(size * 0.55f, 0.0014f), H(0f, 0.0019f));
        }
        Hairs(s, shape, 26, () => (V(-side * 0.012f + R(-0.006f, 0.006f), 0.05f, R(-0.046f, -0.03f)), Vector3.down), V(0f, 0f, -1f), 0.008f, 0.0004f, Vector3.zero);
        return s;
    }
}
