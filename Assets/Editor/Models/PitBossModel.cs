using System;
using System.Linq;
using UnityEngine;
using static Stonework;

// The pit boss: as wide as his table, in a dinner jacket that was never washed, with four arms that are far too thin for him. He has no eyes, only teeth.
// Origin on the floor, looks along +z. PitBossBody moves the parts.
public static class PitBossModel
{
    public const string Name = "Pit boss";
    public const float Hips = 0.86f, NeckHigh = 1.08f, NeckLong = 0.42f, Upper = 1f, Lower = 1.06f, Knuckles = 0.15f, Root = 0.115f, HeadBig = 1.22f;

    static readonly Paint Cloth = Paint.Of("#17151a", 0.07f).Worn(Pattern.Cloth, 0.5f, 4f), Satin = Paint.Of("#1d1a22", 0.55f).Worn(Pattern.Cloth, 0.5f, 2f), Shirt = Paint.Of("#9c937e", 0.08f).With(Pattern.Cloth, "#5c5342", 1.5f), Bow = Paint.Of("#3a070b", 0.4f).Worn(Pattern.Cloth, 0.5f, 3f), Stud = Paint.Of("#8f6b2c", 0.5f, 0.8f),
        Flesh = Paint.Of("#5f5848", 0.2f).Worn(Pattern.Leather, 0.55f, 5f), Face = Paint.Of("#4c4336", 0.28f).Worn(Pattern.Leather, 0.45f, 9f), Lips = Paint.Of("#3a1c16", 0.5f), Nail = Paint.Of("#2a1c14", 0.45f), Gum = Paint.Of("#2e0d0b", 0.6f), Throat = Paint.Of("#120304", 0.5f), Tongue = Paint.Of("#571a1a", 0.65f), Hair = Paint.Of("#070606", 0.6f), Tooth = Paint.Of("#d3c294", 0.55f);

    // The shoulders, in the space of the chest, for his own left and right: the long pair on top and the pair from under his jacket.
    static Vector3 Shoulder(int arm)
    {
        float side = arm % 2 == 0 ? -1f : 1f;
        return arm < 2 ? V(side * 0.86f, 0.83f, 0.02f) : V(side * 0.74f, 0.36f, 0.2f);
    }

    public static GameObject Build()
    {
        var model = new Model(Name);
        Transform Part(string name, Transform parent, Vector3 at, float worth, Sculpt sculpt)
        {
            Sculpt.Lighten(worth, sculpt);
            return model.Part(name, parent, at, sculpt);
        }
        Part("Skirts", null, Vector3.zero, 5f, Skirts());
        Transform chest = Part("Chest", null, V(0f, Hips, 0f), 4f, Chest());
        for (int arm = 0; arm < 4; arm++)
        {
            Transform upper = Part($"Upper arm {arm}", chest, Shoulder(arm), 4f, UpperArm());
            Transform lower = Part($"Lower arm {arm}", upper, V(0f, -Upper, 0f), 3f, LowerArm());
            float side = arm % 2 == 0 ? -1f : 1f;
            Transform hand = Part($"Hand {arm}", lower, V(0f, -Lower, 0f), 2f, Palm(side));
            // Two by two, so that they can drum.
            for (int pair = 0; pair < 2; pair++) Part("Tips", Part($"Fingers {pair}", hand, V(0f, -Knuckles, 0f), 2f, Roots(pair)), V(0f, -Root, 0f), 2f, Tips(pair, side));
        }
        Part("Neck", chest, V(0f, NeckHigh, 0.06f), 2f, Neck());
        Transform head = Part("Head", chest, V(0f, NeckHigh + NeckLong, 0.06f), 1.6f, Head());
        Part("Jaw", head, V(0f, 0.09f, 0.03f) * HeadBig, 1.4f, Jaw());
        return model.Save();
    }

    static Sculpt Skirts()
    {
        var s = new Sculpt();
        // Down to the floor, so that nobody knows what he stands on.
        Shrouded.Cover(s, Cloth, new[] { (V(0f, Hips + 0.06f, 0f), 0.8f, 0.5f, 0.45f), (V(0f, 0.6f, 0f), 0.84f, 0.5f, 0.47f), (V(0f, 0.3f, -0.02f), 0.82f, 0.46f, 0.45f), (V(0f, 0.01f, -0.04f), 0.9f, 0.5f, 0.5f) }, 26, 3f, 0.05f);
        return s;
    }

    static Volume Jacket()
    {
        var jacket = new Volume()
            .Ball(V(0f, 0.18f, 0.06f), V(0.86f, 0.5f, 0.54f))
            .Ball(V(0f, 0.66f, 0f), V(0.88f, 0.44f, 0.42f), 0.16f)
            .Limb(V(-0.8f, 0.82f, 0f), V(0.8f, 0.82f, 0f), 0.19f, 0.19f, 0.14f)
            .Limb(V(0f, 0.95f, 0.02f), V(0f, NeckHigh, 0.05f), 0.24f, 0.15f, 0.08f);
        // Far too tight around the only button, and torn where the second pair came through.
        foreach (float side in Sides)
        {
            foreach (float y in new[] { -0.05f, 0.1f, 0.26f }) jacket.Crease(0.03f, 0.022f, V(side * 0.06f, 0.1f, 0.6f), V(side * 0.6f, y * 1.9f, 0.4f));
            jacket.CarveBall(V(side * 0.76f, 0.36f, 0.24f), V(0.13f, 0.12f, 0.14f), 0.05f);
        }
        return jacket;
    }

    static Sculpt Chest()
    {
        var s = new Sculpt();
        Volume jacket = Jacket();
        jacket.Dress(s, Cloth, 0.085f);
        (Vector3 point, Vector3 normal) On(float x, float y, float lift)
        {
            Vector3 at = jacket.Touch(V(x, y, 1.5f), Vector3.back), way = jacket.Normal(at);
            return (at + way * lift, way);
        }
        // Between two edges that depend on the height.
        void Panel(Paint paint, float y0, float y1, Func<float, float> left, Func<float, float> right, float lift, int rows, int columns) => s.Sheet(paint, (r, c) =>
        {
            float y = Mathf.Lerp(y0, y1, r);
            return On(Mathf.Lerp(left(y), right(y), c), y, lift);
        }, rows, columns);
        const float button = 0.12f, top = 1.0f;
        float Open(float y) => 0.02f + 0.3f * Mathf.Pow(Mathf.Clamp01((y - button) / (top - button)), 0.8f);
        int shirt = s.Count;
        Panel(Shirt, button, top, y => -Open(y), Open, 0.012f, 13, 9);
        // What ran down his chin.
        s.Shade(shirt, (at, way, color) => Color.Lerp(color, new Color(0.07f, 0.012f, 0.01f), Mathf.SmoothStep(0f, 1f, (0.75f - Mathf.Abs(at.x) * 3.2f - (top - at.y) * 0.55f + 0.7f * (Field(V(at.x * 3f, at.y * 0.6f, 0f), 0.2f, 361) - 0.5f)) / 0.3f)));
        foreach (float side in Sides)
        {
            float Wide(float y) => 0.02f + 0.17f * Mathf.Sin(Mathf.PI * Mathf.Clamp01((y - button) / (top - button) * 0.86f + 0.06f));
            Panel(Satin, button, top, y => side > 0f ? Open(y) - 0.012f : -Open(y) - Wide(y), y => side > 0f ? Open(y) + Wide(y) : -Open(y) + 0.012f, 0.024f, 11, 4);
            (Vector3 knot, Vector3 ahead) = On(0f, 0.99f, 0.03f);
            DrugParts.Egg(s, Bow, knot + V(side * 0.085f, 0f, 0f), V(0.09f, 0.055f, 0.026f), Quaternion.Euler(0f, 0f, side * 8f), 5, 9);
        }
        DrugParts.Egg(s, Bow.Times(0.8f), On(0f, 0.99f, 0.04f).point, V(0.028f, 0.034f, 0.028f), null, 4, 8);
        foreach (float y in new[] { 0.36f, 0.56f, 0.76f }) Lean.Head(s, Stud, On(0f, y, 0.012f).point, On(0f, y, 0f).normal, 0.014f, 0.012f, 8);
        Lean.Head(s, Stud, On(0f, button - 0.02f, 0.012f).point, Vector3.forward, 0.026f, 0.018f, 10);
        return s;
    }

    static Sculpt UpperArm()
    {
        var s = new Sculpt();
        Lean.Cord(s, Cloth, new[] { V(0f, 0.08f, 0f), V(0f, -0.06f, 0f), V(0.006f, -0.3f, 0.006f), V(-0.004f, -0.62f, 0f), V(0f, -Upper + 0.05f, 0f), V(0f, -Upper - 0.03f, 0f) }, t => new[] { 0.05f, 0.09f, 0.068f, 0.056f, 0.056f, 0.03f }[Mathf.RoundToInt(t * 5f)], 10);
        return s;
    }

    static Sculpt LowerArm()
    {
        var s = new Sculpt();
        Lean.Cord(s, Cloth, new[] { V(0f, 0.04f, 0f), V(0f, -0.06f, 0f), V(0.004f, -0.3f, 0f), V(0f, -0.52f, 0f), V(0f, -0.525f, 0f) }, t => new[] { 0.03f, 0.056f, 0.048f, 0.056f, 0.036f }[Mathf.RoundToInt(t * 4f)], 10);
        int cuff = s.Count;
        Lean.Cord(s, Shirt, new[] { V(0f, -0.5f, 0f), V(0f, -0.6f, 0f), V(0f, -0.605f, 0f) }, t => t > 0.9f ? 0.03f : 0.046f, 10);
        s.Shade(cuff, (at, way, color) => Color.Lerp(color, new Color(0.06f, 0.012f, 0.01f), Mathf.SmoothStep(0f, 1f, (Field(at, 0.06f, 362) - 0.35f - (at.y + 0.6f) * 3f) / 0.2f)));
        // The rest is bone with skin on it.
        Lean.Cord(s, Flesh, new[] { V(0f, -0.58f, 0f), V(0f, -0.72f, 0f), V(0.003f, -0.88f, 0f), V(0f, -Lower + 0.02f, 0f), V(0f, -Lower - 0.02f, 0f) }, t => new[] { 0.034f, 0.031f, 0.023f, 0.027f, 0.022f }[Mathf.RoundToInt(t * 4f)], 8);
        foreach (float side in Sides) DrugParts.Egg(s, Flesh, V(0f, -Lower + 0.03f, side * 0.022f), V(0.014f, 0.022f, 0.014f), null, 4, 6);
        return s;
    }

    // Hangs down from the wrist, the palm to -side x, as that of the porter; the thumb is in front.
    static Sculpt Palm(float side)
    {
        var s = new Sculpt();
        new Volume().Limb(V(0f, 0.01f, 0f), V(0f, -0.05f, 0f), 0.022f, 0.028f).Block(V(0f, -0.1f, 0f), V(0.017f, 0.06f, 0.05f), 0.015f, 0.025f).Dress(s, Flesh, 0.021f);
        Vector3 root = V(-side * 0.006f, -0.06f, 0.04f), a = root + V(-side * 0.02f, -0.055f, 0.045f), b = a + V(-side * 0.035f, -0.07f, 0.012f), c = b + V(-side * 0.035f, -0.04f, -0.012f);
        Finger(s, side, root, a, b, c);
        return s;
    }

    // Straight, so that the pose bends them. Joints that stand out, and one more than there should be.
    static void Finger(Sculpt s, float side, params Vector3[] joints)
    {
        var path = joints.SelectMany((p, i) => i == 0 ? new[] { p } : new[] { Vector3.Lerp(joints[i - 1], p, 0.5f), p }).ToArray();
        Lean.Cord(s, Flesh, path, t =>
        {
            int i = Mathf.RoundToInt(t * (path.Length - 1));
            return (i % 2 == 0 ? 0.0152f : 0.0103f) * (1f - 0.32f * t);
        }, 7);
        Vector3 end = joints[joints.Length - 1], way = (end - joints[joints.Length - 2]).normalized;
        Lean.Cord(s, Nail, new[] { end - way * 0.02f + V(side * 0.003f, 0f, 0f), end + way * 0.018f, end + way * 0.046f - V(side * 0.004f, 0f, 0f) }, t => t > 0.9f ? 0f : Mathf.Lerp(0.0085f, 0.006f, t), 5);
    }

    static readonly float[] Lengths = { 0.92f, 1.12f, 1.05f, 0.84f };
    static Vector3 RootOf(int finger) => V(0f, 0f, 0.039f - finger * 0.026f);
    static Vector3 KnuckleOf(int finger) => RootOf(finger) + V(0f, -Root, (1.5f - finger) * 0.02f);

    static Sculpt Roots(int pair)
    {
        var s = new Sculpt();
        foreach (int i in new[] { pair * 2, pair * 2 + 1 }) Lean.Cord(s, Flesh, new[] { RootOf(i) + V(0f, 0.012f, 0f), Vector3.Lerp(RootOf(i), KnuckleOf(i), 0.5f), KnuckleOf(i) }, t => t < 0.9f && t > 0.1f ? 0.0112f : 0.0155f, 7);
        return s;
    }

    static Sculpt Tips(int pair, float side)
    {
        var s = new Sculpt();
        foreach (int i in new[] { pair * 2, pair * 2 + 1 })
        {
            Vector3 from = KnuckleOf(i) + V(0f, Root + 0.004f, 0f), spread = V(0f, 0f, (1.5f - i) * 0.007f);
            Finger(s, side, from, from + (V(0f, -0.075f, 0f) + spread) * Lengths[i], from + (V(0f, -0.13f, 0f) + spread * 1.6f) * Lengths[i], from + (V(0f, -0.17f, 0f) + spread * 1.8f) * Lengths[i]);
        }
        return s;
    }

    // Becomes longer by its scale along y, so its rings lie across it.
    static Sculpt Neck()
    {
        var s = new Sculpt();
        const int rows = 15;
        HallFurniture.Soft(s, Face, rows, 15, (r, c) =>
        {
            float a = (1f - c) * 2f * Mathf.PI, y = Mathf.Lerp(-0.08f, NeckLong + 0.05f, r), wide = 0.105f - 0.022f * r + 0.009f * Mathf.Sin(r * 16f * Mathf.PI) + 0.012f * Mathf.Max(0f, Mathf.Cos(a * 3f));
            return V(Mathf.Cos(a) * wide, y, Mathf.Sin(a) * wide);
        }, (r, c) => 0.75f + 0.35f * Mathf.Sin(r * 16f * Mathf.PI));
        return s;
    }

    // Along the bow of the mouth, from -1 to 1: far around the sides of his head.
    static Vector3 Bite(float along, float y, float wide = 1f)
    {
        float a = along * 88f * Mathf.Deg2Rad;
        return V(Mathf.Sin(a) * 0.168f * wide, y, 0.06f + Mathf.Cos(a) * 0.19f * wide);
    }

    // Long and brown at the root as those of somebody old, each in its own direction, and a few are gone.
    static void Teeth(Sculpt s, int count, float y, float way, float longest)
    {
        for (int i = 0; i < count; i++)
        {
            if (Own(V(i, way, 4f), 366) < 0.1f) continue;
            float along = (i + 0.5f) / count * 2f - 1f, own = Own(V(i, way, 0f), 363), length = longest * (0.6f + 0.55f * own) * (1f - 0.35f * along * along);
            float half = 0.0128f * (0.75f + 0.4f * Own(V(i, way, 1f), 364)), leans = 0.05f * (Own(V(i, way, 3f), 367) - 0.5f);
            Vector3 root = Bite(along, y - way * 0.014f), tip = Bite(along + leans, y + way * length, 1.03f), outward = (Bite(along, 0f) - V(0f, 0f, 0.06f)).normalized;
            Paint own_ = Tooth.Times(0.55f + 0.35f * Own(V(i, way, 2f), 365));
            int from = s.Count;
            // As an egg that is flat from front to back: round edges, and a neck where it goes into the gum.
            DrugParts.Egg(s, own_, Vector3.Lerp(root, tip, 0.56f), V(half, (tip - root).magnitude * 0.5f, 0.0085f), Quaternion.LookRotation(outward, tip - root), 7, 8);
            s.Shade(from, (at, normal, color) =>
            {
                float down = Mathf.Clamp01(Vector3.Dot(at - root, (tip - root).normalized) / (tip - root).magnitude), stain = Mathf.Clamp01(1.15f - down * 2.1f + 0.5f * (Field(at, 0.012f, 368) - 0.5f));
                return Color.Lerp(color, new Color(0.13f, 0.05f, 0.022f), 0.85f * stain);
            });
            // The gum has drawn back from it.
            DrugParts.Egg(s, Gum.Times(0.75f + 0.4f * own), root + V(0f, way * 0.004f, 0f), V(half * 1.25f, 0.017f, 0.0125f), Quaternion.LookRotation(outward, Vector3.up), 5, 7);
        }
    }

    // Skin that was drawn away from the teeth and dried there, in rags.
    static void Lip(Sculpt s, float y, float way, float reach)
    {
        const int along = 26;
        Lean.Cord(s, Lips, Enumerable.Range(0, along + 1).Select(i =>
        {
            float a = i / (float)along * 2f - 1f;
            return Bite(a * reach, y + way * (0.007f * Mathf.Sin(i * 2.3f) + 0.006f * Mathf.Sin(i * 0.9f + 1f)), 1.01f);
        }).ToArray(), t => (0.0078f + 0.0035f * Mathf.Sin(t * 71f)) * (t < 0.02f || t > 0.98f ? 0.3f : 1f), 6);
        for (int i = 0; i < 7; i++)
        {
            float a = (Own(V(i, way, 5f), 369) * 2f - 1f) * reach * 0.9f, hangs = 0.02f + 0.045f * Own(V(i, way, 6f), 370);
            Vector3 from = Bite(a, y, 1.03f);
            Lean.Cord(s, Lips.Times(0.7f), new[] { from, from + V(0.003f, -hangs * 0.5f, 0.004f), from + V(-0.002f, -hangs, 0f) }, t => Mathf.Lerp(0.005f, 0.001f, t), 4);
        }
    }

    // Old skin over bone: brown spots, veins, and darker the deeper it lies. Blood around the mouth.
    static void Age(Sculpt s, int from, Vector3 mouth) => s.Shade(from, (at, way, color) =>
    {
        color = Color.Lerp(color, new Color(0.17f, 0.1f, 0.065f), 0.55f * Mathf.SmoothStep(0f, 1f, (Field(at, 0.03f, 371) - 0.5f) / 0.12f));
        color = Color.Lerp(color, new Color(0.09f, 0.075f, 0.11f), 0.6f * Mathf.SmoothStep(0f, 1f, 1f - Mathf.Abs(Field(at, 0.06f, 372) - 0.5f) / 0.03f));
        foreach (float side in Sides)
        {
            float pit = ((at - V(side * 0.074f, 0.283f, 0.2f)).Scaled(1f, 1.15f, 0.8f)).magnitude;
            color = Color.Lerp(color, new Color(0.008f, 0.004f, 0.005f), Mathf.SmoothStep(0f, 1f, (0.09f - pit) / 0.035f));
        }
        Vector3 off = at - mouth;
        float blood = Mathf.Clamp01(1f - Mathf.Abs(off.y) / 0.075f) * Mathf.Clamp01((at.z - 0.02f) / 0.08f) + 0.7f * (Field(V(at.x, at.y * 0.35f, at.z), 0.022f, 373) - 0.5f);
        return Color.Lerp(color, new Color(0.11f, 0.012f, 0.012f), 0.85f * Mathf.SmoothStep(0f, 1f, (blood - 0.36f) / 0.35f));
    });
    static Vector3 Scaled(this Vector3 v, float x, float y, float z) => V(v.x * x, v.y * y, v.z * z);

    static Sculpt Head()
    {
        var s = new Sculpt();
        // A long skull with the skin dried on it. No eyes, only the pits, and no nose any more.
        var head = new Volume()
            .Ball(V(0f, 0.345f, 0f), V(0.168f, 0.185f, 0.21f))
            .Ball(V(0f, 0.2f, 0.05f), V(0.15f, 0.1f, 0.185f), 0.05f)
            .Ball(V(0f, 0.155f, 0.06f), V(0.172f, 0.05f, 0.196f), 0.035f)
            .Limb(V(0f, 0.262f, 0.225f), V(0f, 0.226f, 0.243f), 0.014f, 0.017f, 0.025f);
        foreach (float side in Sides)
        {
            // Bone over the pit, and the cheekbone below it that runs on to the ear.
            head.Limb(V(side * 0.022f, 0.322f, 0.212f), V(side * 0.128f, 0.335f, 0.15f), 0.02f, 0.017f, 0.022f);
            head.Limb(V(side * 0.075f, 0.222f, 0.205f), V(side * 0.152f, 0.235f, 0.105f), 0.022f, 0.017f, 0.022f).Limb(V(side * 0.152f, 0.235f, 0.105f), V(side * 0.158f, 0.255f, -0.01f), 0.017f, 0.012f, 0.02f);
            head.CarveBall(V(side * 0.074f, 0.28f, 0.222f), V(0.045f, 0.036f, 0.062f), 0.018f, Quaternion.Euler(0f, 0f, side * 14f));
            // The temple, and the cheek that fell in.
            head.CarveBall(V(side * 0.2f, 0.335f, 0.1f), V(0.05f, 0.06f, 0.07f), 0.03f);
            head.CarveBall(V(side * 0.185f, 0.168f, 0.13f), V(0.04f, 0.034f, 0.08f), 0.025f);
            // Two slits where it was.
            head.CarveLimb(V(side * 0.011f, 0.212f, 0.275f), V(side * 0.008f, 0.248f, 0.25f), 0.0085f, 0.005f, 0.004f);
            // What is left of an ear.
            head.Ball(V(side * 0.166f, 0.27f, -0.02f), V(0.012f, 0.042f, 0.026f), 0.012f, Quaternion.Euler(0f, side * 25f, side * 8f));
            // Drawn tight from the mouth to the cheekbone.
            foreach (float x in new[] { 0.06f, 0.095f, 0.125f }) head.Crease(0.008f, 0.007f, V(side * x, 0.135f, 0.27f - x * 0.8f), V(side * (x + 0.014f), 0.205f, 0.245f - x * 0.8f));
        }
        foreach (float y in new[] { 0.375f, 0.4f, 0.424f }) head.Crease(0.007f, 0.007f, V(-0.09f, y, 0.19f), V(0f, y - 0.008f, 0.23f), V(0.09f, y + 0.003f, 0.19f));
        int skin = s.Count;
        head.CarveBall(V(0f, 0.075f, 0.1f), V(0.14f, 0.06f, 0.15f), 0.02f).Dress(s, Face, 0.0185f);
        Age(s, skin, V(0f, 0.115f, 0f));
        s.Sheet(Throat, (r, c) => (V((c - 0.5f) * 0.3f, 0.115f, Mathf.Lerp(-0.04f, 0.225f, r)), Vector3.down), 2, 2);
        Lean.Cord(s, Gum, Enumerable.Range(0, 15).Select(i => Bite(i / 7f - 1f, 0.124f, 0.96f)).ToArray(), _ => 0.018f, 6);
        Teeth(s, 19, 0.115f, -1f, 0.085f);
        Lip(s, 0.137f, 1f, 1f);
        // Thin and wet, stuck to his skull and before his face.
        for (int i = 0; i < 24; i++)
        {
            float x = Mathf.Lerp(-0.17f, 0.17f, i / 23f), front = 0.09f * Mathf.Sin(i * 2.4f), sways = 0.05f * Mathf.Sin(i * 1.7f);
            Vector3 On(float y, float z, float aside = 0f) { Vector3 from = V(x * 1.3f + aside, 0.33f + y, z); Vector3 at = head.Touch(from, (V(0f, 0.33f, 0f) - from).normalized); return at + head.Normal(at) * 0.002f; }
            Lean.Cord(s, Hair, new[] { On(0.33f + front, 0.32f, sways), On(0.5f, 0.12f, sways * 0.4f), On(0.5f, -0.15f), On(0.15f, -0.5f, -sways), On(-0.15f + front, -0.5f, -sways) }, t => t < 0.1f ? 0.001f : Mathf.Lerp(0.0055f, 0.002f, t), 4);
        }
        s.Move(0, Vector3.zero, Quaternion.identity, HeadBig);
        return s;
    }

    // Around its hinge; turned forward it falls open.
    static Sculpt Jaw()
    {
        var s = new Sculpt();
        Vector3 hinge = V(0f, 0.09f, 0.03f);
        var jaw = new Volume();
        foreach (float side in Sides) jaw.Limb(V(side * 0.158f, 0.1f, 0.015f), V(side * 0.145f, 0f, 0.07f), 0.024f, 0.03f, 0.02f).Limb(V(side * 0.145f, 0f, 0.07f), V(side * 0.06f, -0.03f, 0.215f), 0.032f, 0.036f, 0.03f);
        jaw.Limb(V(-0.06f, -0.03f, 0.215f), V(0.06f, -0.03f, 0.215f), 0.038f, 0.038f, 0.03f).CarveBall(V(0f, -0.045f, 0.268f), V(0.008f, 0.03f, 0.02f), 0.014f).Dress(s, Face, 0.0185f);
        Age(s, 0, V(0f, 0.012f, 0f));
        // What still holds it on his head: strings of flesh along the open cheek.
        foreach (float side in Sides)
            for (int i = 0; i < 4; i++)
            {
                float z = 0.05f + i * 0.022f;
                Lean.Cord(s, Lips.Times(1.2f), new[] { V(side * (0.15f - i * 0.004f), 0.105f - i * 0.004f, z), V(side * (0.156f - i * 0.004f), 0.055f, z + 0.006f), V(side * (0.146f - i * 0.006f), 0.005f, z + 0.018f) }, t => 0.006f - 0.0028f * Mathf.Sin(t * Mathf.PI), 5);
            }
        Lean.Cord(s, Gum, Enumerable.Range(0, 13).Select(i => Bite(i / 6f * 0.92f - 0.92f, 0.01f, 0.94f)).ToArray(), _ => 0.019f, 6);
        Teeth(s, 17, 0.02f, 1f, 0.07f);
        Lip(s, 0.004f, -1f, 0.8f);
        s.Sheet(Throat, (r, c) => (V((c - 0.5f) * 0.28f, -0.01f, Mathf.Lerp(-0.02f, 0.22f, r)), Vector3.up), 2, 2);
        DrugParts.Egg(s, Tongue, V(0f, 0.008f, 0.12f), V(0.055f, 0.02f, 0.11f), Quaternion.Euler(-6f, 0f, 0f), 6, 10);
        s.Move(0, -hinge * HeadBig, Quaternion.identity, HeadBig);
        return s;
    }

    public static GameObject[] All() => new[] { Build() };
}
