using UnityEngine;
using static WoodsLandBark;

// A face that is half shut in by bark. In metres, as large as it was when somebody still used it; the trees make it larger.
public static class WoodsLandFace
{
    // 0 screams, 1 sleeps and begs, 2 is nearly gone.
    public const int Kinds = 3;
    static readonly float[] Mouths = { 1f, 0.45f, 0.7f };
    static readonly Vector3 LeftEye = V(-0.033f, 0.0235f, 0.034f), RightEye = V(0.034f, 0.0255f, 0.034f);

    static readonly Color Dried = Flesh.Of("#160605"), Bruise = Flesh.Of("#24100f"), Raw = Flesh.Of("#3c0a07"), Wood = Flesh.Of("#32251f");
    static readonly Paint Skin = Paint.Of("#66564c", 0.62f).With(Pattern.Skin, "#4a2c26", 1.6f), Tooth = Paint.Of("#8a7a55", 0.5f), White = Paint.Of("#6b5a45", 0.96f), Iris = Paint.Of("#2a2013", 0.96f), Black = Paint.Of("#050303", 0.97f);

    // With a head behind it, or grown into a stem.
    static Volume Shape(int kind, bool isHead)
    {
        float open = Mouths[kind], lean = kind == 1 ? 0.012f : -0.006f;
        var face = new Volume();
        if (isHead) face.Ball(V(0f, 0.03f, -0.045f), V(0.082f, 0.108f, 0.1f)).Limb(V(0f, -0.2f, -0.06f), V(0f, -0.04f, -0.05f), 0.055f, 0.05f, 0.03f);
        else face.Limb(V(0f, -0.3f, -0.5f), V(0f, 0.3f, -0.5f), 0.475f, 0.475f);
        face.Ball(V(0f, 0.015f, -0.02f), V(0.078f, 0.115f, 0.075f), 0.045f)
            .Ball(V(lean, -0.105f - 0.02f * open, 0.012f), V(0.036f, 0.026f, 0.036f), 0.035f)
            .Limb(V(-0.052f, 0.056f, 0.044f), V(0.05f, 0.062f + lean, 0.046f), 0.014f, 0.015f, 0.022f)
            .Ball(V(-0.052f, -0.012f, 0.032f), V(0.022f, 0.015f, 0.02f), 0.025f).Ball(V(0.054f, -0.009f, 0.031f), V(0.021f, 0.016f, 0.02f), 0.025f)
            .Limb(V(0f, 0.045f, 0.056f), V(lean * 0.4f, 0f, 0.08f), 0.0075f, 0.0105f, 0.012f)
            .CarveBall(V(-0.033f, 0.024f, 0.068f), V(0.026f, 0.021f, 0.026f), 0.012f).CarveBall(V(0.034f, 0.026f, 0.068f), V(0.026f, 0.021f, 0.026f), 0.012f)
            .CarveBall(V(-0.062f, -0.058f, 0.03f), V(0.018f, 0.04f, 0.02f), 0.025f).CarveBall(V(0.062f, -0.058f, 0.03f), V(0.018f, 0.04f, 0.02f), 0.025f)
            .Ball(V(lean, -0.062f - 0.012f * open, 0.042f), V(0.036f, 0.03f + 0.014f * open, 0.022f), 0.012f)
            .CarveBall(V(lean, -0.064f - 0.014f * open, 0.062f), V(0.021f + 0.004f * open, 0.008f + 0.03f * open, 0.036f), 0.006f);
        foreach (float side in new[] { -1f, 1f }) face.CarveBall(V(side * 0.0062f + lean * 0.4f, -0.008f, 0.083f), V(0.0036f, 0.004f, 0.005f), 0.003f);
        face.Ball(LeftEye, V(0.0205f, 0.0165f, 0.0175f), 0.005f);
        if (kind == 2) face.Ball(RightEye, V(0.0205f, 0.0165f, 0.0175f), 0.005f);
        return face.Fold(p =>
        {
            float folds = 0f, shut = Mathf.Abs(p.y - 0.017f - 3f * (p.x - LeftEye.x) * (p.x - LeftEye.x));
            if (Mathf.Abs(p.x - LeftEye.x) < 0.021f && p.z > 0.02f) folds += 0.0022f * (1f - Mathf.Min(1f, shut / 0.0022f));
            // Pulled tight: lines from the nose to the jaw and on the forehead.
            float wide = Mathf.Abs(p.x - lean) - 0.032f - 0.12f * Mathf.Max(0f, -0.02f - p.y);
            if (p.y < 0f && p.y > -0.12f && p.z > 0f) folds += 0.0035f * Flesh.Bell(wide, 0.005f);
            if (p.y > 0.068f && p.y < 0.12f && p.z > 0f) folds += 0.0016f * Mathf.Pow(0.5f + 0.5f * Mathf.Sin(p.y * 520f + 26f * Mathf.Abs(p.x)), 3f);
            return folds + Deep(p, kind, isHead) * (isHead ? 0.6f : 1f);
        });
    }

    // From 0 on the face to 1 where it is only wood; never along a straight line.
    static float Wooden(Vector3 p, int kind)
    {
        float sideways = p.x / (kind == 2 ? 0.066f : 0.084f), up = (p.y - (kind == 1 ? -0.02f : -0.005f)) / (kind == 2 ? 0.105f : 0.13f);
        float edge = Mathf.Sqrt(sideways * sideways + up * up) - 1f + (kind == 1 ? 0.55f * Flesh.Step(0f, 0.05f, p.x) : 0f);
        return Flesh.Step(-0.12f, 0.12f, edge + 0.75f * (Flesh.Noise(p + Vector3.one * kind, 26f) - 0.5f) + 0.3f * (Flesh.Noise(p, 70f) - 0.5f));
    }

    // Lips of bark close over the skin, and further out it sinks into the stem.
    static float Deep(Vector3 p, int kind, bool isHead)
    {
        float far = new Vector2(p.x, p.y).magnitude, sunk = 0.2f * Flesh.Step(0.12f, 0.27f, far + 0.05f * (Flesh.Noise(p, 9f) - 0.5f));
        return Cracks(p, kind) + (isHead ? 0f : sunk - 0.017f * Wooden(p, kind) * (1f - Flesh.Step(0.13f, 0.22f, far)));
    }

    // They run away from the face, and the grain further out had to bend around it. Metres into the surface.
    static float Cracks(Vector3 p, int kind)
    {
        float wood = Wooden(p, kind);
        if (wood <= 0f) return 0f;
        float far = new Vector2(p.x, p.y).magnitude, straight = Flesh.Step(0.13f, 0.25f, far), x = p.x / Mathf.Max(far, 0.01f), y = p.y / Mathf.Max(far, 0.01f);
        float Line(float often, float seed) => Mathf.Lerp(1f - Mathf.Abs(2f * Flesh.Noise(V(x * often + kind * 5f, y * often, far * 4f + seed), 1f) - 1f), 1f - Mathf.Abs(2f * Flesh.Noise(V(p.x * 5f * often + kind * 5f, p.y * often, seed), 1f) - 1f), straight);
        return wood * (0.026f * Mathf.Pow(Line(2.6f, 0f), 5f) + 0.008f * Mathf.Pow(Line(6f, 7f), 4f) - 0.004f);
    }

    static (Sculpt rest, Sculpt open) Make(int kind, bool isHead)
    {
        var skin = new Sculpt();
        Volume shape = Shape(kind, isHead);
        if (!isHead) shape.Cut(V(0f, 0f, -0.16f), Vector3.back);
        shape.Skin(skin, Skin, 0.0092f);
        float open = Mouths[kind];
        skin.Shade(0, (p, n, c) =>
        {
            float wood = Wooden(p, kind), deep = Cracks(p, kind);
            float socket = Mathf.Max(Flesh.Bell((LeftEye + V(0f, 0f, 0.011f) - p).magnitude, 0.026f), Flesh.Bell((RightEye + V(0f, 0f, 0.011f) - p).magnitude, 0.026f));
            float mouth = Flesh.Step(1.15f, 0.8f, new Vector2(p.x / (0.021f + 0.004f * open), (p.y + 0.064f + 0.014f * open) / (0.008f + 0.03f * open)).magnitude) * Flesh.Step(0.062f, 0.05f, p.z);
            Color flesh = Color.Lerp(c * (0.72f + 0.55f * Flesh.Noise(p, 32f)), Bruise, 0.85f * socket);
            flesh = Color.Lerp(flesh, Raw * 0.12f, mouth);
            // It wept something dark.
            float tears = Flesh.Bell(Mathf.Abs(Mathf.Abs(p.x) - 0.036f - 0.01f * Mathf.Sin(p.y * 60f)), 0.006f) * Flesh.Step(0.02f, 0f, p.y) * Flesh.Step(-0.13f, -0.05f, p.y);
            flesh = Color.Lerp(flesh, Dried, 0.7f * tears);
            Color bark = Color.Lerp(Wood * (0.7f + 0.9f * Flesh.Noise(V(p.x * 3f, p.y * 0.6f, p.z), 28f)), Raw * 0.7f, 0.8f * Flesh.Step(0.004f, 0.016f, deep));
            // Where it closes over him it is torn.
            return Color.Lerp(Color.Lerp(flesh, bark, wood), Raw, 3.4f * wood * (1f - wood) * Flesh.Step(0.35f, 0.6f, Flesh.Noise(p, 40f)));
        });
        if (isHead) Over(0.007f, -0.062f, 0.085f, -0.035f, 0.05f, -0.012f, 0.066f, 0.03f, 0.08f, 0.055f, 0.1f);
        else if (kind == 0) { Over(0.0085f, -0.1f, 0.13f, -0.055f, 0.092f, -0.012f, 0.072f, 0.03f, 0.082f, 0.085f, 0.055f); Over(0.007f, 0.09f, -0.12f, 0.07f, -0.07f, 0.058f, -0.03f, 0.064f, 0.005f); }
        else if (kind == 1) { Over(0.011f, 0.07f, 0.13f, 0.045f, 0.09f, 0.062f, 0.03f, 0.05f, -0.03f, 0.075f, -0.1f); Over(0.006f, -0.08f, -0.12f, -0.055f, -0.09f, -0.02f, -0.1f, 0.03f, -0.115f); }
        else { Over(0.012f, -0.09f, 0.14f, -0.05f, 0.06f, -0.015f, 0.02f, -0.03f, -0.03f, -0.06f, -0.12f); Over(0.008f, 0.09f, 0.1f, 0.06f, 0.04f, 0.02f, 0.03f, -0.02f, 0.05f, -0.07f, 0.045f); }
        int soft = skin.Count;
        // The upper teeth stay, the lower ones go down with the jaw.
        for (int i = 0; i < 7; i++) Fang(V(-0.0135f + i * 0.0045f, -0.05f + 0.004f * open, 0.046f - 0.0011f * (i - 3) * (i - 3)), -1f, i);
        int upper = skin.Count;
        for (int i = 0; i < 6; i++) Fang(V(-0.011f + i * 0.0044f, -0.076f - 0.036f * open, 0.044f - 0.0011f * (i - 2.5f) * (i - 2.5f)), 1f, i + 9);

        float lip = -0.06f - 0.012f * open;
        Sculpt all = skin.Bent(skin.Count, p =>
        {
            float down = Flesh.Step(lip + 0.004f, lip - 0.03f, p.y) * Flesh.Step(-0.22f, -0.12f, p.y) * Flesh.Bell(p.x, 0.07f) * Flesh.Step(-0.05f, 0f, p.z);
            return p + V(0f, -0.03f, -0.006f) * down + V(-0.18f * p.x, 0f, 0f) * (Flesh.Bell(p.y - lip, 0.03f) * Flesh.Bell(p.x, 0.04f) * Flesh.Step(0f, 0.03f, p.z));
        });
        for (int i = soft; i < skin.Count; i++) all.Points[i] = i < upper ? skin.Points[i] : skin.Points[i] + V(0f, -0.03f, -0.006f);
        return (skin, all);

        // A root that grows over him.
        void Over(float thick, params float[] xy)
        {
            Vector3[] on = shape.Front(xy);
            Stem(skin, Root.Times(1.2f), t => Flesh.Bent(on, t) + V(0f, 0f, thick * 0.35f), t => thick * Mathf.Lerp(1f, 0.35f, t), 18, 7, thick * 90f, 0.0015f, 0f, (0.4f, 0.2f));
        }

        void Fang(Vector3 at, float up, int own)
        {
            if (own == 2 || own == 12) return;
            float tall = 0.0058f + 0.002f * Mathf.Sin(own * 2.7f);
            skin.Lathe(Tooth.Times(0.55f + 0.2f * Mathf.Sin(own * 5f)), at, V(0.12f * Mathf.Sin(own * 3f), up, 0.1f), 6, new Vector2(0.0021f, -0.003f), new Vector2(0.0023f, tall * 0.5f), new Vector2(0.0014f, tall * 0.9f), new Vector2(0f, tall));
        }
    }

    // Looks along z of its joint, which lies on the bark between the eyes and the mouth. Two of the three have an eye that is open.
    public static Transform Put(Model model, Transform parent, Vector3 place, Quaternion turn, int kind, bool isHead, float large)
    {
        Transform joint = model.Joint("Guest face", parent, place, turn);
        joint.localScale = Vector3.one * large;
        (Sculpt rest, Sculpt open) = Make(kind, isHead);
        model.Living("Skin", joint, rest, rest, ("Open", open));
        if (kind == 2) return joint;
        Transform eye = model.Joint("Guest eye", joint, RightEye);
        model.Part("Ball", eye, Vector3.zero, PersonHead.Eye(0.0166f, White, Iris, Black, 32f, 13f, 1f));
        var lid = new Sculpt();
        new Volume().Ball(Vector3.zero, Vector3.one * 0.0205f).CarveBall(Vector3.zero, Vector3.one * 0.0176f, 0.001f).Cut(V(0f, 0.0035f, 0f), V(0.12f, -1f, 0.25f)).Skin(lid, Skin.Times(0.45f), 0.0045f);
        new Volume().Ball(Vector3.zero, Vector3.one * 0.02f).CarveBall(Vector3.zero, Vector3.one * 0.0176f, 0.001f).Cut(V(0f, -0.0075f, 0f), V(-0.1f, 1f, 0.1f)).Skin(lid, Paint.Of("#3a1713", 0.95f), 0.0045f);
        model.Part("Guest lid", joint, RightEye, lid);
        return joint;
    }
}
