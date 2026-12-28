using System;
using UnityEngine;

// The man who grew into the tree, without his head and the arm that comes loose. He and the wood around him are one skin, so there is no seam between them.
// In metres of a man: his hips at the origin, the sawn wood at z = 0. WoodsTrunkWood.Large makes him larger.
public static class WoodsTrunkShape
{
    // Where his heart is, which is also the middle of the tree.
    public static readonly Vector3 Heart = V(0f, 0.345f, 0.1f);
    // Where the arm that comes loose begins, and how it lies in the wood until then: elbow, wrist, tips.
    public static readonly Vector3 Shoulder = V(-0.2f, 0.462f, 0.045f), Elbow = V(-0.415f, 0.3f, 0.03f), Wrist = V(-0.52f, 0.075f, 0.035f);
    const float Cell = 0.0125f, Scale = 0.0165f;
    static readonly float[] Sides = { -1f, 1f };

    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

    // 1 on the edge of the piece of wood that belongs to him, less inside.
    public static float Out(Vector3 p) => new Vector2(p.x / 1.02f, (p.y - 0.3f) / 0.98f).magnitude;

    // ---- His body

    static Volume Body()
    {
        var v = new Volume()
            .Ball(V(0f, 0.335f, 0.035f), V(0.142f, 0.2f, 0.098f))
            .Ball(V(0f, 0.435f, 0.045f), V(0.155f, 0.095f, 0.085f), 0.05f)
            .Ball(V(0f, 0.14f, 0.012f), V(0.108f, 0.16f, 0.062f), 0.06f)
            .Ball(V(0f, 0.0f, -0.01f), V(0.15f, 0.1f, 0.085f), 0.06f);
        // Neck: the two strings to the breastbone, and what he swallows with.
        v.Limb(V(0f, 0.49f, 0.055f), V(0f, 0.625f, 0.078f), 0.045f, 0.043f, 0.04f);
        v.Limb(V(0f, 0.505f, 0.105f), V(0f, 0.6f, 0.112f), 0.014f, 0.016f, 0.014f).Ball(V(0f, 0.562f, 0.122f), V(0.012f, 0.014f, 0.013f), 0.01f);
        foreach (float side in Sides)
        {
            v.Limb(V(side * 0.014f, 0.492f, 0.108f), V(side * 0.05f, 0.63f, 0.062f), 0.0085f, 0.014f, 0.012f);
            v.Limb(V(side * 0.03f, 0.57f, 0.05f), V(side * 0.165f, 0.482f, 0.02f), 0.036f, 0.026f, 0.04f);
            // Chest muscles that have wasted, and what is left of a shoulder.
            v.Ball(V(side * 0.082f, 0.408f, 0.108f), V(0.068f, 0.044f, 0.022f), 0.03f, Quaternion.Euler(0f, side * 22f, side * 14f));
            v.Limb(V(side * 0.09f, 0.42f, 0.108f), V(side * 0.18f, 0.45f, 0.06f), 0.022f, 0.022f, 0.03f);
            v.Ball(V(side * 0.198f, 0.455f, 0.035f), V(0.046f, 0.06f, 0.046f), 0.03f);
            // Collarbones, with deep hollows above and below.
            v.CarveBall(V(side * 0.082f, 0.528f, 0.098f), V(0.045f, 0.018f, 0.024f), 0.02f);
            v.CarveBall(V(side * 0.1f, 0.468f, 0.128f), V(0.05f, 0.012f, 0.016f), 0.018f);
            v.Limb(V(side * 0.016f, 0.492f, 0.114f), V(side * 0.095f, 0.503f, 0.102f), 0.0105f, 0.0085f, 0.016f).Limb(V(side * 0.095f, 0.503f, 0.102f), V(side * 0.18f, 0.49f, 0.045f), 0.0085f, 0.012f, 0.018f);
            // The edge of his ribs, the hollow below it, and the bones of his hips.
            v.CarveBall(V(side * 0.045f, 0.135f, 0.102f), V(0.055f, 0.07f, 0.03f), 0.035f);
            v.Limb(V(side * 0.014f, 0.258f, 0.13f), V(side * 0.062f, 0.2f, 0.122f), 0.009f, 0.0095f, 0.014f).Limb(V(side * 0.062f, 0.2f, 0.122f), V(side * 0.118f, 0.138f, 0.068f), 0.0095f, 0.009f, 0.014f);
            v.Limb(V(side * 0.08f, 0.045f, 0.082f), V(side * 0.142f, 0.085f, 0.03f), 0.014f, 0.018f, 0.018f);
            v.Limb(V(side * 0.085f, -0.02f, -0.005f), V(side * 0.12f, -0.36f, -0.045f), 0.074f, 0.05f, 0.04f);
        }
        v.CarveBall(V(0f, 0.503f, 0.128f), V(0.013f, 0.013f, 0.012f), 0.012f);
        // The arm that is lost: up along the tree, thinner and thinner, and the hand is already a branch.
        v.Limb(V(0.2f, 0.462f, 0.035f), V(0.43f, 0.585f, 0.035f), 0.038f, 0.03f, 0.03f).Ball(V(0.31f, 0.535f, 0.046f), V(0.07f, 0.03f, 0.032f), 0.02f, Quaternion.Euler(0f, 0f, 28f));
        v.Ball(V(0.436f, 0.588f, 0.03f), V(0.032f, 0.03f, 0.036f), 0.014f);
        v.Limb(V(0.43f, 0.585f, 0.035f), V(0.575f, 0.815f, 0.02f), 0.031f, 0.019f, 0.02f).Ball(V(0.475f, 0.665f, 0.042f), V(0.028f, 0.06f, 0.026f), 0.02f, Quaternion.Euler(0f, 0f, -32f));
        v.Limb(V(0.42f, 0.6f, 0.055f), V(0.568f, 0.812f, 0.038f), 0.006f, 0.005f, 0.008f);
        // Ribs lie slanting, and the skin has sunk in between them.
        v.Fold(p =>
        {
            float aside = Mathf.Abs(p.x), on = Flesh.Step(0.15f, 0.2f, p.y) * Flesh.Step(0.475f, 0.4f, p.y) * Flesh.Step(0.012f, 0.05f, aside) * Flesh.Step(0.19f, 0.16f, aside) * Flesh.Step(-0.03f, 0.02f, p.z);
            if (on == 0f) return 0f;
            float line = (p.y - 0.75f * aside + 5.5f * aside * aside + 0.25f * (0.12f - p.z)) / 0.0315f, wave = 0.5f + 0.5f * Mathf.Cos(line * 2f * Mathf.PI), under = 1f - 0.62f * Flesh.Step(0.35f, 0.41f, p.y) * Flesh.Step(0.15f, 0.11f, aside);
            return on * under * (0.0075f - 0.0125f * Mathf.Pow(wave, 0.8f));
        });
        return v;
    }

    // ---- How he moves

    static float Chest(Vector3 p) => Flesh.Step(0.03f, 0.09f, p.z) * Flesh.Step(0.21f, 0.14f, Mathf.Abs(p.x));

    // His ribs go up and apart, his belly sinks in.
    public static Vector3 Breath(Vector3 p) => p + Chest(p) * (Flesh.Bell(p.y - 0.34f, 0.12f) * V(0.075f * p.x, 0.009f, 0.013f) - Flesh.Bell(p.y - 0.12f, 0.05f) * V(0f, 0f, 0.011f));

    // The roots draw his chest out of him.
    public static Vector3 Strain(Vector3 p) => p + Chest(p) * (Flesh.Bell(new Vector2(p.x, p.y - Heart.y).magnitude, 0.1f) * V(0.12f * p.x, 0f, 0.034f) + Flesh.Bell(p.y - 0.45f, 0.08f) * V(0f, 0.008f, 0.008f));

    // ---- What holds him

    // Roots that crept over him, on the front of him: thick at the first place, thin at the last.
    static readonly (float thick, float thin, Vector2[] by)[] vines =
    {
        // A skirt of them hides his hips and legs.
        (0.034f, 0.05f, P(-0.13f, 0.1f, -0.16f, -0.08f, -0.24f, -0.3f, -0.4f, -0.62f)), (0.03f, 0.046f, P(-0.07f, 0.06f, -0.09f, -0.12f, -0.1f, -0.34f, -0.18f, -0.68f)),
        (0.03f, 0.042f, P(-0.02f, 0.045f, -0.03f, -0.14f, 0.0f, -0.36f, -0.04f, -0.7f)), (0.031f, 0.047f, P(0.045f, 0.055f, 0.055f, -0.12f, 0.09f, -0.34f, 0.12f, -0.7f)),
        (0.033f, 0.05f, P(0.1f, 0.08f, 0.14f, -0.1f, 0.2f, -0.32f, 0.3f, -0.66f)), (0.022f, 0.034f, P(-0.1f, 0.0f, 0.0f, -0.06f, 0.09f, -0.18f, 0.14f, -0.42f)),
        (0.021f, 0.032f, P(0.11f, 0.02f, 0.02f, -0.02f, -0.06f, -0.16f, -0.15f, -0.4f)), (0.028f, 0.044f, P(0.145f, 0.06f, 0.22f, -0.05f, 0.36f, -0.22f, 0.55f, -0.5f)),
        (0.028f, 0.042f, P(-0.145f, 0.05f, -0.22f, -0.06f, -0.34f, -0.24f, -0.6f, -0.46f)),
        // Up his sides, over his belly and across the shoulder.
        (0.021f, 0.007f, P(0.2f, 0.02f, 0.13f, 0.1f, 0.085f, 0.16f, 0.1f, 0.235f, 0.075f, 0.28f)), (0.02f, 0.006f, P(-0.2f, 0.0f, -0.135f, 0.12f, -0.12f, 0.2f, -0.135f, 0.29f, -0.11f, 0.36f)),
        (0.015f, 0.005f, P(-0.03f, 0.05f, -0.025f, 0.11f, 0.012f, 0.155f, 0.02f, 0.2f)), (0.024f, 0.008f, P(0.42f, 0.36f, 0.3f, 0.4f, 0.215f, 0.43f, 0.175f, 0.47f, 0.14f, 0.49f)),
        (0.02f, 0.007f, P(0.3f, 0.68f, 0.24f, 0.56f, 0.19f, 0.5f, 0.17f, 0.42f, 0.18f, 0.34f)), (0.024f, 0.008f, P(-0.4f, 0.58f, -0.28f, 0.54f, -0.2f, 0.52f, -0.145f, 0.45f, -0.13f, 0.39f)),
        (0.018f, 0.006f, P(-0.3f, 0.2f, -0.2f, 0.24f, -0.15f, 0.22f, -0.1f, 0.24f)), (0.018f, 0.006f, P(0.34f, 0.18f, 0.22f, 0.22f, 0.155f, 0.3f, 0.12f, 0.33f)),
        // Around the arm that is lost.
        (0.018f, 0.009f, P(0.36f, 0.46f, 0.38f, 0.56f, 0.45f, 0.62f, 0.44f, 0.72f, 0.54f, 0.77f, 0.53f, 0.9f)), (0.02f, 0.012f, P(0.56f, 0.52f, 0.49f, 0.6f, 0.5f, 0.7f, 0.58f, 0.78f, 0.6f, 0.92f)),
        // His fingers, and what they became.
        (0.0125f, 0.006f, P(0.575f, 0.82f, 0.56f, 0.88f, 0.52f, 0.95f, 0.49f, 1.06f)), (0.0125f, 0.006f, P(0.585f, 0.82f, 0.6f, 0.9f, 0.6f, 0.98f, 0.64f, 1.12f)),
        (0.012f, 0.006f, P(0.595f, 0.815f, 0.635f, 0.88f, 0.665f, 0.95f, 0.73f, 1.05f)), (0.0115f, 0.005f, P(0.6f, 0.805f, 0.665f, 0.85f, 0.71f, 0.89f, 0.8f, 0.93f)), (0.014f, 0.006f, P(0.565f, 0.79f, 0.52f, 0.82f, 0.475f, 0.83f, 0.41f, 0.87f)),
    };

    static Vector2[] P(params float[] xy)
    {
        var path = new Vector2[xy.Length / 2];
        for (int i = 0; i < path.Length; i++) path[i] = new Vector2(xy[2 * i], xy[2 * i + 1]);
        return path;
    }

    static Volume Slab(Volume v) => v.Block(V(0f, 0.3f, -0.3f), V(1.3f, 1.25f, 0.3f), 0.02f, 0.075f);

    // The bare man in the wood; the roots are laid on this.
    static readonly Lazy<Volume> bare = new Lazy<Volume>(() => Slab(Body()));
    static readonly Lazy<Volume> whole = new Lazy<Volume>(Whole);
    public static Volume All => whole.Value;

    static Volume Whole()
    {
        Volume v = Slab(Body());
        for (int n = 0; n < vines.Length; n++)
        {
            (float thick, float thin, Vector2[] by) = vines[n];
            const int pieces = 9;
            float Size(int k) => Mathf.Lerp(thick, thin, k / (float)pieces) * (0.8f + 0.4f * Flesh.Noise(V(k * 1.7f, n * 3.1f, 4f), 1f));
            var path = new Vector3[pieces + 1];
            Vector3[] through = Array.ConvertAll(by, p => (Vector3)p);
            for (int i = 0; i <= pieces; i++)
            {
                float t = i / (float)pieces;
                Vector3 at = Flesh.Bent(through, t) + V(0.012f * (Flesh.Noise(V(t * 5f, n, 0f), 1f) - 0.5f), 0f, 0f);
                path[i] = bare.Value.Touch(V(at.x, at.y, 0.6f), Vector3.back) + V(0f, 0f, 0.35f * Size(i) - 1.1f * thick * Flesh.Step(0.2f, 0f, t));
            }
            for (int i = 0; i < pieces; i++) v.Limb(path[i], path[i + 1], Size(i), Size(i + 1), 0.018f);
        }
        // A mould in the wood of the arm that will come loose.
        v.CarveLimb(Elbow, Wrist, 0.043f, 0.034f, 0.02f).CarveBall(Vector3.Lerp(Elbow, Wrist, 1.25f), V(0.055f, 0.075f, 0.04f), 0.02f).CarveLimb(Shoulder + V(-0.05f, -0.03f, 0.01f), Elbow, 0.03f, 0.042f, 0.02f);
        // Wood that swelled up around it, as bark does around a fence.
        v.Limb(V(-0.36f, 0.4f, 0.0f), V(-0.49f, 0.3f, 0.0f), 0.03f, 0.03f, 0.03f).Limb(V(-0.49f, 0.3f, 0.0f), V(-0.62f, 0.03f, 0.005f), 0.034f, 0.03f, 0.03f).Limb(V(-0.35f, 0.24f, 0.0f), V(-0.42f, 0.06f, 0.005f), 0.028f, 0.034f, 0.03f);
        Open(v);
        v.Fold(Rough);
        return v;
    }

    // His chest, torn open: a hole behind the breastbone with the ends of ribs in it.
    static void Open(Volume v)
    {
        v.CarveBall(V(0.004f, 0.35f, 0.14f), V(0.05f, 0.088f, 0.06f), 0.012f, Quaternion.Euler(0f, 0f, -7f));
        v.CarveBall(V(0f, 0.345f, 0.075f), V(0.082f, 0.105f, 0.058f), 0.02f);
        foreach (float side in Sides)
            for (int i = 0; i < 4; i++)
            {
                float y = 0.412f - i * 0.0345f, own = Flesh.Noise(V(i, side, 3f), 1.7f);
                Vector3 root = V(side * 0.078f, y - 0.008f, 0.1f), bend = V(side * 0.062f, y - 0.002f, 0.142f), end = V(side * (0.016f + 0.03f * own), y + 0.004f + 0.012f * (own - 0.5f), 0.158f + 0.012f * own);
                v.Limb(root, bend, 0.0092f, 0.0085f, 0.008f).Limb(bend, end, 0.0085f, 0.0055f, 0.004f);
            }
    }

    // ---- Skin or bark

    // Far from the edges of cells as a crack is, near 0 in it. Drawn out along y, as bark is.
    public static float Crack(Vector3 p, float size, out float own)
    {
        Vector3 q = V(p.x / size, p.y / (5f * size), p.z / size), cell = V(Mathf.Floor(q.x), Mathf.Floor(q.y), Mathf.Floor(q.z));
        float nearest = 9f, next = 9f;
        own = 0f;
        for (int k = 0; k < 27; k++)
        {
            Vector3 at = cell + V(k % 3 - 1, k / 3 % 3 - 1, k / 9 - 1);
            float a = Flesh.Noise(at * 3.7f, 1f), b = Flesh.Noise(at * 3.7f + V(9f, 1f, 5f), 1f), c = Flesh.Noise(at * 3.7f + V(2f, 17f, 8f), 1f);
            float far = (at + V(a, b, c) - q).sqrMagnitude;
            if (far < nearest) (next, nearest, own) = (nearest, far, a);
            else if (far < next) next = far;
        }
        return Mathf.Sqrt(next) - Mathf.Sqrt(nearest);
    }

    // 0 where he is still himself, 1 where he is a tree. It eats its way in along cracks, so there is no straight border.
    public static float Bark(Vector3 p) => Bark(p, Crack(p, Scale, out float own), own);

    static float Bark(Vector3 p, float crack, float own)
    {
        float aside = Mathf.Abs(p.x + 0.012f), low = Flesh.Step(0.19f, 0.02f, p.y), deep = Flesh.Step(0.055f, 0.005f, p.z), arm = p.x > 0f ? Flesh.Step(0.19f, 0.5f, p.x) : Flesh.Step(0.17f, 0.24f, aside), high = Flesh.Step(0.52f, 0.62f, p.y) * 0.25f;
        float much = 1f - (1f - low) * (1f - deep) * (1f - arm) * (1f - high);
        much += 0.85f * (Flesh.Noise(p, 13f) - 0.5f) * Flesh.Step(0f, 0.25f, much) + 0.35f * (own - 0.5f) + 0.16f * Flesh.Step(0.16f, 0f, crack) * Flesh.Step(0.02f, 0.2f, much);
        // Bare spots with islands of bark on them.
        much = Mathf.Max(much, 0.9f * Flesh.Step(0.6f, 0.7f, Flesh.Noise(p + V(3f, 1f, 0f), 9f)) * Flesh.Step(0.07f, 0.13f, aside));
        return Flesh.Step(0.3f, 0.62f, much);
    }

    // Of the wound, 0 on its edge and more inside it.
    static float Wound(Vector3 p)
    {
        Vector3 q = p - V(0.004f, 0.35f, 0.14f);
        q = V(q.x * 0.993f - q.y * 0.122f, q.y * 0.993f + q.x * 0.122f, 0f);
        return 1f - new Vector2(q.x / 0.056f, q.y / 0.095f).magnitude;
    }

    static float Rough(Vector3 p)
    {
        if (p.z < -0.05f) return 0f;
        float crack = Crack(p, Scale, out float own), bark = Bark(p, crack, own), wood = Flesh.Step(0.03f, 0.0f, p.z), body = 1f - wood;
        float ridge = Flesh.Step(0f, 0.34f, crack), grain = Flesh.Noise(V(p.x * 3f, p.y * 0.35f, p.z * 3f), 34f);
        float pushed = body * bark * (0.0042f * (0.5f - ridge) - 0.003f * (own - 0.5f) - 0.004f * (grain - 0.5f));
        // The sawn wood lies in low waves around him, and cracks run out of him.
        // At its edge it goes down behind the rings of the tree.
        float rim = Flesh.Step(0.92f, 0.8f, Out(p));
        pushed += 0.03f * wood * Flesh.Step(0.95f, 1f, Out(p)) + rim * wood * (0.012f * (Flesh.Noise(p, 6f) - 0.5f) + 0.001f * Mathf.Sin(WoodsTrunkWood.Ring(WoodsTrunkWood.Large(p)) * 2f * Mathf.PI));
        // The edge of the hole is torn.
        pushed += Flesh.Bell(Wound(p), 0.22f) * Flesh.Step(0.1f, 0.13f, p.z) * 0.02f * (Flesh.Noise(p, 48f) - 0.5f);
        pushed += (1f - bark) * body * (0.0016f * (Flesh.Noise(p, 60f) - 0.5f) - 0.0014f * Vein(p));
        return pushed;
    }

    // Blood vessels under his skin: thickest near the wound.
    static float Vein(Vector3 p)
    {
        Vector3 q = p + 0.02f * V(Flesh.Noise(p, 24f), Flesh.Noise(p + Vector3.one, 24f), 0f);
        return Flesh.Bell(Flesh.Noise(q, 13f) - 0.5f, 0.03f + 0.03f * Flesh.Step(0.16f, 0.05f, (p - Heart).magnitude));
    }

    // ---- How it looks

    static readonly Color Pale = Flesh.Of("#a5937c"), Sick = Flesh.Of("#7f7a58"), Bruise = Flesh.Of("#4a2f3d"), Deep = Flesh.Of("#3a0c10"), Raw = Flesh.Of("#7c1512"), Black = Flesh.Of("#0b0304"), Bone = Flesh.Of("#b5a380"), Blood = Flesh.Of("#4a0506"),
        BarkHigh = Flesh.Of("#5b4a3b"), BarkLow = Flesh.Of("#120c09"), Moss = Flesh.Of("#3a3b22");

    // How wet and red it is where blood ran down from his chest.
    public static float Bled(Vector3 p)
    {
        if (p.y > 0.36f) return 0f;
        float drawn = Flesh.Noise(V(p.x, p.y * 0.12f, 1f), 42f), wide = 0.035f + 0.1f * (0.3f - p.y);
        return Flesh.Bell(p.x + 0.02f * Mathf.Sin(p.y * 9f), wide) * Flesh.Step(0.3f, 0.62f, drawn) * Flesh.Step(0.36f, 0.28f, p.y);
    }

    public static (Color color, float gloss, float glow) Look(Vector3 p, Vector3 n)
    {
        float crack = Crack(p, Scale, out float own), bark = Bark(p, crack, own), wood = Flesh.Step(0.022f, 0.004f, p.z) * Flesh.Step(0.7f, 0.95f, n.z), shade = 1f, wet = 0.28f;
        // Dark in what is deep, as Needle.Wear does.
        foreach (float far in new[] { 0.008f, 0.024f, 0.06f }) shade -= 0.27f * Mathf.Clamp01(1f - All.At(p + n * far) / far);
        float spots = Flesh.Noise(p, 19f), fine = Flesh.Noise(p, 75f);

        Color skin = Color.Lerp(Pale, Sick, 0.7f * Flesh.Step(0.35f, 0.7f, Flesh.Noise(p + V(5f, 0f, 2f), 11f)));
        skin = Color.Lerp(skin, Bruise, 0.75f * Flesh.Step(0.52f, 0.78f, spots) + 0.45f * Vein(p));
        // It is sore along the bark and around the hole.
        float near = Flesh.Step(0.85f, 0f, (p - V(0f, 0.35f, p.z)).magnitude / 0.17f);
        skin = Color.Lerp(skin, Deep, 0.55f * Flesh.Step(0f, 0.5f, bark) + 0.75f * near * near);
        Color high = Color.Lerp(BarkHigh, Moss, 0.5f * Flesh.Step(0.5f, 0.75f, Flesh.Noise(p + V(1f, 8f, 3f), 8f))), tree = Color.Lerp(BarkLow, high * (0.6f + 0.7f * own), Flesh.Step(0.02f, 0.3f, crack)) * (0.65f + 0.7f * fine);
        Color now = Color.Lerp(skin * (0.85f + 0.3f * fine), tree, bark);
        now = Color.Lerp(now, WoodsTrunkWood.Look(WoodsTrunkWood.Large(p)), wood);
        float bled = Bled(p), hole = Wound(p), inside = Flesh.Step(-0.04f, 0.1f, hole + 0.12f * (spots - 0.5f)) * Flesh.Step(0.05f, 0.08f, p.y);
        now = Color.Lerp(now, Blood, 0.85f * bled);
        wet = Mathf.Lerp(Mathf.Lerp(0.5f, 0.24f, Mathf.Max(bark, wood)), 0.9f, bled);
        if (inside > 0f)
        {
            Color meat = Color.Lerp(Raw, Deep, Flesh.Step(0.3f, 0.7f, Flesh.Noise(V(p.x, p.y, p.z * 2f), 45f)));
            meat = Color.Lerp(meat, Black, Flesh.Step(0.115f, 0.07f, p.z));
            // The ends of his ribs stand up in it.
            float rib = Flesh.Step(0.138f, 0.15f, p.z) * Flesh.Step(0.1f, 0.35f, hole);
            now = Color.Lerp(now, Color.Lerp(meat, Bone, 0.85f * rib), inside);
            wet = Mathf.Lerp(wet, 0.92f - 0.25f * rib, inside);
        }
        now *= Mathf.Clamp(shade * 1.12f, 0.12f, 1f);
        return (now, wet, 0f);
    }

    public static Sculpt Build()
    {
        var s = new Sculpt();
        All.Skin(s, Sculpt.Living, Cell);
        s.Keep(p => Out(p) < 1f && p.z > -0.045f);
        return s;
    }
}
