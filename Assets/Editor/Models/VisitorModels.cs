using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static Stonework;

// Who knocks between two nights, and what they leave behind: the fortune teller, the photographer on the legs of his camera, the one too many in his picture, the frame and the wet shoes.
// Origin on the floor, looking along +z. TellerBody and PhotographerBody move the parts.
public static class VisitorModels
{
    public const string Teller = "Fortune teller", Photographer = "Photographer", Stranger = "Picture stranger", Frame = "Picture frame", Shoes = "Wet shoes";
    public static readonly Vector2 Picture = new Vector2(0.62f, 0.465f);

    static readonly Paint Plum = Paint.Of("#3a1226", 0.06f).With(Pattern.Cloth, "#16060f", 3f), Moss = Paint.Of("#222a1b", 0.05f).With(Pattern.Flowers, "#7a5a22", 5f), Rust = Paint.Of("#431a0f", 0.05f).With(Pattern.Weave, "#231008", 4f), Night = Paint.Of("#15131f", 0.05f).With(Pattern.Cloth, "#07060c", 3f),
        Coin = Paint.Of("#a67c2e", 0.6f, 0.85f), OldCoin = Paint.Of("#6e5a36", 0.45f, 0.8f), Void = Paint.Of("#020202", 0f), Skin = Paint.Of("#7f6a55", 0.18f).With(Pattern.Skin, "#4a382c", 1f), Nail = Paint.Of("#2b1716", 0.6f),
        Wood = Paint.Of("#3a1f10", 0.35f).With(Pattern.Wood, "#160a05", 1f), Brass = Paint.Of("#8c6a2c", 0.6f, 0.85f), Felt = Paint.Of("#23313a", 0.03f).With(Pattern.Cloth, "#101820", 2f), Paper = Paint.Of("#b7a67e", 0.12f).With(Pattern.Paper, "#7d6a48", 1f), Back = Paint.Of("#4d1116", 0.3f), Ink = Paint.Of("#120d0b", 0.1f), Red = Paint.Of("#8a1b14", 0.2f),
        Coat = Paint.Of("#121214", 0.08f).Worn(Pattern.Cloth, 0.5f, 4f), Velvet = Paint.Of("#08080a", 0.02f).Worn(Pattern.Cloth, 0.5f, 5f), Leather = Paint.Of("#1b0f0c", 0.35f).Worn(Pattern.Leather, 0.5f, 3f), Glove = Paint.Of("#77736a", 0.1f).With(Pattern.Cloth, "#4a463f", 1.5f), Glass = Paint.Of("#0a1218", 0.98f), Rubber = Paint.Of("#2c100c", 0.3f), Ash = Paint.Of("#8d8a84", 0.05f),
        Suit = Paint.Of("#1d1c1b", 0.05f).Worn(Pattern.Cloth, 0.5f, 4f), Pale = Paint.Of("#a39c8c", 0.12f).With(Pattern.Skin, "#77705f", 1f), Shoe = Paint.Of("#1c120c", 0.75f).Worn(Pattern.Leather, 0.5f, 2f), Lace = Paint.Of("#0d0a08", 0.3f), Water = Paint.Of("#0b0f0d", 0.97f), Mud = Paint.Of("#2a2114", 0.6f), Gilt = Paint.Of("#6b4e22", 0.4f, 0.5f).Worn(Pattern.Metal, 0.5f, 1f);

    public static GameObject[] All() => new[] { TellerModel(), PhotographerModel(), StrangerModel(), FrameModel(), ShoesModel() };

    // Hangs along -y from the wrist, the thumb to +z and the palm to the side of the body. Curl of the thumb and four fingers: 0 is straight, 1 is a fist.
    static void Hand(Sculpt s, Paint skin, Paint? nail, float side, float longer, params float[] curl)
    {
        Vector3 palm = V(-side, 0f, 0f);
        DrugParts.Egg(s, skin, V(0f, -0.046f, 0f), V(0.017f, 0.056f, 0.043f), null, 5, 7);
        for (int i = 0; i < 5; i++)
        {
            bool isThumb = i == 0;
            Vector3 at = isThumb ? V(-side * 0.006f, -0.022f, 0.034f) : V(0f, -0.088f + 0.004f * Mathf.Abs(i - 2), 0.031f - (i - 1) * 0.0205f), way = isThumb ? V(-side * 0.25f, -0.75f, 0.65f).normalized : V(0f, -1f, 0.05f * (2.5f - i)).normalized;
            float length = new[] { 0.062f, 0.08f, 0.09f, 0.083f, 0.064f }[i] * longer;
            var path = new List<Vector3> { at };
            for (int k = 0; k < 3; k++)
            {
                way = (Quaternion.AngleAxis(Mathf.Clamp01(curl[i]) * (isThumb ? 35f : k == 0 ? 60f : 80f), Vector3.Cross(way, palm).normalized) * way).normalized;
                path.Add(path[k] + way * length * new[] { 0.45f, 0.32f, 0.23f }[k]);
            }
            Lean.Cord(s, skin, path, t => new[] { 0.0105f, 0.0098f, 0.0085f, 0.004f }[Mathf.RoundToInt(t * 3f)] * (isThumb ? 1.15f : 1f), 5);
            if (nail.HasValue) s.Tube(nail.Value, new[] { path[3] - way * 0.012f, path[3] + way * 0.02f }, t => Mathf.Lerp(0.005f, 0.0008f, t), 4);
        }
    }

    static void Medal(Sculpt s, Vector3 at, Vector3 way, float size, bool isOld) => s.Lathe(isOld ? OldCoin : Coin, at, way, 6, H(size, 0f), H(size * 0.86f, 0.002f), H(0f, 0.0012f));

    // ---- The fortune teller

    const float Waist = 0.95f;

    static Vector3 ShoulderOf(int arm)
    {
        float side = arm % 2 == 0 ? 1f : -1f;
        return new[] { V(side * 0.235f, 1.68f, 0.03f), V(side * 0.27f, 1.46f, 0.07f), V(side * 0.25f, 1.28f, 0.12f), V(side * 0.25f, 1.1f, 0.12f) }[arm / 2] - V(0f, Waist, 0f);
    }

    static GameObject TellerModel()
    {
        var model = new Model(Teller);
        var random = new System.Random(11);
        float R(float a, float b) => Mathf.Lerp(a, b, (float)random.NextDouble());

        var skirt = new Sculpt();
        Shrouded.Cover(skirt, Night, new[] { (V(0f, 1.12f, 0f), 0.26f, 0.2f, 0.2f), (V(0f, 0.8f, -0.01f), 0.34f, 0.29f, 0.28f), (V(0f, 0.4f, -0.02f), 0.41f, 0.35f, 0.36f), (V(0f, 0.006f, -0.04f), 0.52f, 0.44f, 0.5f) }, 26, 2f, 0.05f);
        Shrouded.Cover(skirt, Plum, new[] { (V(0f, 1.14f, 0f), 0.28f, 0.22f, 0.22f), (V(0.02f, 0.84f, 0f), 0.375f, 0.325f, 0.31f), (V(0.03f, 0.47f, 0f), 0.455f, 0.4f, 0.4f) }, 21, 5f, 0.045f);
        model.Part("Skirt", null, Vector3.zero, skirt);

        Transform chest = model.Joint("Chest", null, V(0f, Waist, 0f));
        var shawl = new Sculpt();
        // Three of them over each other, each from another year.
        Shrouded.Cover(shawl, Rust, new[] { (V(0f, 0.86f, 0.05f), 0.1f, 0.1f, 0.12f), (V(0f, 0.72f, 0.02f), 0.25f, 0.17f, 0.21f), (V(0f, 0.42f, 0.01f), 0.32f, 0.24f, 0.26f), (V(0f, 0.1f, 0f), 0.35f, 0.28f, 0.28f), (V(0f, -0.13f, 0f), 0.385f, 0.32f, 0.31f) }, 24, 1f, 0.035f);
        Shrouded.Cover(shawl, Moss, new[] { (V(0f, 0.93f, 0.05f), 0.085f, 0.085f, 0.1f), (V(0f, 0.82f, 0.035f), 0.18f, 0.15f, 0.18f), (V(0f, 0.66f, 0.01f), 0.32f, 0.23f, 0.25f), (V(0f, 0.38f, 0f), 0.36f, 0.27f, 0.3f) }, 24, 4f, 0.04f);
        // The fringe, with a coin on every third thread.
        for (int i = 0; i < 30; i++)
        {
            float a = i * 2f * Mathf.PI / 30f, wide = Mathf.Sin(a) > 0f ? 0.27f : 0.3f;
            Vector3 from = V(Mathf.Cos(a) * 0.358f, 0.4f, Mathf.Sin(a) * wide), to = from * 1.03f + V(R(-0.012f, 0.012f), -0.44f * 0.03f - R(0.09f, 0.13f), R(-0.012f, 0.012f));
            shawl.Tube(Plum, new[] { from, to }, t => Mathf.Lerp(0.0055f, 0.003f, t), 3);
            if (i % 3 == 0) Medal(shawl, to, V(from.x, 0f, from.z).normalized, 0.016f, i % 2 == 0);
        }
        // Around the neck, tied where a chin would be.
        for (int i = 0; i < 3; i++) RoomKeys.Hoop(shawl, i == 1 ? Plum : Night, V(0f, 0.88f + i * 0.026f, 0.05f), V(1f, 0f, 0f), V(0f, -0.12f * i, 1f).normalized, 0.1f - i * 0.008f, 0.021f, 12, 4);
        model.Part("Shawls", chest, Vector3.zero, shawl);

        for (int arm = 0; arm < 8; arm++)
        {
            float side = arm % 2 == 0 ? 1f : -1f, first = arm < 2 ? 0.52f : 0.42f, second = arm < 2 ? 0.5f : 0.42f;
            Paint sleeve = new[] { Moss, Rust, Plum, Night }[arm / 2];
            var upper = new Sculpt();
            Lean.Cord(upper, sleeve, new[] { V(0f, 0.03f, 0f), V(0f, -0.03f, 0f), V(0.004f, -first * 0.5f, 0f), V(0f, -first + 0.02f, 0f), V(0f, -first - 0.02f, 0f) }, t => new[] { 0.03f, 0.062f, 0.052f, 0.047f, 0.02f }[Mathf.RoundToInt(t * 4f)], 8);
            var lower = new Sculpt();
            // The sleeve hangs open halfway, and out of it comes too little arm.
            Lean.Cord(lower, sleeve, new[] { V(0f, 0.025f, 0f), V(0f, -0.03f, 0f), V(0f, -second * 0.35f, 0f), V(0f, -second * 0.58f, 0f), V(0f, -second * 0.5f, 0f) }, t => new[] { 0.02f, 0.047f, 0.05f, 0.063f, 0.03f }[Mathf.RoundToInt(t * 4f)], 9);
            Lean.Cord(lower, Skin, new[] { V(0f, -second * 0.48f, 0f), V(0.002f, -second * 0.75f, 0f), V(0f, -second - 0.012f, 0f) }, t => new[] { 0.026f, 0.021f, 0.017f }[Mathf.RoundToInt(t * 2f)], 7);
            for (int i = 0; i < 2 + arm % 2; i++) RoomKeys.Hoop(lower, i % 2 == 0 ? Coin : OldCoin, V(0f, -second * (0.8f + 0.055f * i), 0f), V(1f, 0.12f * (i - 1), 0f).normalized, Vector3.forward, 0.026f, 0.0032f, 8, 3);
            var hand = new Sculpt();
            float[] curl = arm switch { 0 => new[] { 0.9f, 0f, 0.95f, 1f, 1f }, 2 or 3 => new[] { 0.3f, 0.12f, 0.1f, 0.12f, 0.15f }, 4 or 5 => new[] { 0.2f, 0.3f, 0.22f, 0.26f, 0.36f }, _ => new[] { 0.35f, 0.4f, 0.5f, 0.5f, 0.55f } };
            Hand(hand, Skin, Nail, side, 1.22f, curl);
            RoomKeys.Hoop(hand, Coin, V(0f, -0.105f, 0.011f), V(1f, 0f, 0f), V(0f, 0f, 1f), 0.0115f, 0.0025f, 7, 3);
            Transform one = model.Part($"Upper arm {arm}", chest, ShoulderOf(arm), upper), two = model.Part($"Lower arm {arm}", one, V(0f, -first, 0f), lower);
            model.Part($"Hand {arm}", two, V(0f, -second, 0f), hand);
        }

        var hood = new Sculpt();
        Volume cloth = new Volume().Ball(V(0f, 0.15f, 0f), V(0.145f, 0.18f, 0.165f)).Limb(V(0f, 0.12f, -0.03f), V(0f, -0.05f, -0.03f), 0.13f, 0.12f, 0.06f).Limb(V(0f, 0.29f, -0.03f), V(0.02f, 0.4f, -0.08f), 0.075f, 0.045f, 0.05f)
            .CarveBall(V(0f, 0.1f, 0.15f), V(0.1f, 0.165f, 0.13f), 0.02f);
        cloth.Crease(0.022f, 0.012f, V(-0.16f, 0.2f, 0.06f), V(0f, 0.3f, 0.12f), V(0.16f, 0.22f, 0.05f)).Crease(0.02f, 0.01f, V(-0.16f, 0.13f, 0f), V(-0.06f, 0.32f, -0.02f)).Crease(0.02f, 0.01f, V(0.17f, 0.12f, -0.02f), V(0.08f, 0.31f, -0.04f));
        cloth.Dress(hood, Plum, 0.048f);
        // What should be behind the veil.
        DrugParts.Egg(hood, Void, V(0f, 0.1f, 0.045f), V(0.096f, 0.155f, 0.06f), null, 6, 10);
        for (int i = 0; i < 9; i++)
        {
            Vector3 at = V(Mathf.Sin((i - 4) * 0.27f) * 0.15f, 0.262f - 0.0022f * (i - 4) * (i - 4), Mathf.Cos((i - 4) * 0.27f) * 0.155f - 0.008f), way = V(at.x, 0.03f, at.z).normalized;
            Medal(hood, at + way * 0.007f, way, i == 4 ? 0.03f : 0.021f, i % 3 == 1);
        }
        Transform head = model.Part("Head", chest, V(0f, 0.93f, 0.06f), hood);

        var veil = new Sculpt();
        for (int i = 0; i < 8; i++)
        {
            float a = (i - 3.5f) * 0.27f, x = Mathf.Sin(a) * 0.125f, z = Mathf.Cos(a) * 0.06f - 0.055f, low = -0.33f - 0.035f * Mathf.Cos(a * 2.4f) + R(-0.015f, 0.015f);
            veil.Tube(Ink, new[] { V(x * 0.95f, 0.01f, z), V(x, low, z + 0.005f) }, _ => 0.0016f, 3);
            for (float y = -0.018f - 0.016f * (i % 2); y > low; y -= R(0.036f, 0.046f)) Medal(veil, V(x + R(-0.003f, 0.003f), y, z + 0.004f), V(a * 0.6f + R(-0.3f, 0.3f), R(-0.25f, 0.25f), 1f).normalized, R(0.0125f, 0.0165f), R(0f, 1f) < 0.35f);
        }
        model.Part("Veil", head, V(0f, 0.245f, 0.155f), veil);

        var board = new Sculpt();
        board.Box(Wood, V(0f, -0.014f, 0f), V(0.33f, 0.009f, 0.15f), 0.006f, null, 1);
        board.Box(Felt, V(0f, -0.004f, 0f), V(0.305f, 0.003f, 0.125f), 0.002f, null, 1);
        foreach (float side in Sides)
        {
            board.Beam(Wood, V(-0.33f, -0.004f, side * 0.146f), V(0.33f, -0.004f, side * 0.146f), 0.012f, 0.022f);
            board.Beam(Wood, V(side * 0.326f, -0.004f, -0.146f), V(side * 0.326f, -0.004f, 0.146f), 0.012f, 0.022f);
            Medal(board, V(side * 0.22f, -0.004f, 0.153f), Vector3.forward, 0.014f, false);
        }
        Medal(board, V(0f, -0.004f, 0.153f), Vector3.forward, 0.02f, true);
        Transform tray = model.Part("Tray", null, V(0f, 1.03f, 0.56f), board);
        for (int i = 0; i < 3; i++) model.Part("Card " + i, tray, Vector3.zero, CardBack());
        for (int i = 0; i < VisitorRules.Count; i++) model.Part("Face " + i, tray, Vector3.zero, CardFace(i));
        return model.Save();
    }

    static readonly Vector3 CardHalf = new Vector3(0.074f, 0.0014f, 0.112f);

    static Sculpt CardBack()
    {
        var s = new Sculpt();
        s.Box(Back, V(0f, 0.0016f, 0f), CardHalf, 0.001f, null, 1);
        const float y = 0.0033f;
        foreach (float side in Sides)
        {
            s.Box(Coin, V(side * 0.063f, y, 0f), V(0.0016f, 0.0004f, 0.101f), 0.0002f, null, 1);
            s.Box(Coin, V(0f, y, side * 0.101f), V(0.063f, 0.0004f, 0.0016f), 0.0002f, null, 1);
            s.Tube(Coin, Enumerable.Range(0, 6).Select(i => (i / 5f - 0.5f) * 1.9f).Select(a => V(Mathf.Sin(a) * 0.045f, y, side * (Mathf.Cos(a) * 0.045f - 0.018f))).ToArray(), _ => 0.0017f, 3);
        }
        DrugParts.Egg(s, Coin, V(0f, y, 0f), V(0.011f, 0.0015f, 0.016f), null, 4, 8);
        return s;
    }

    // On the side that lies down: u to the right and v up for whoever sees it held up.
    static Sculpt CardFace(int card)
    {
        var s = new Sculpt();
        s.Box(Paper, V(0f, -0.0013f, 0f), CardHalf, 0.001f, null, 1);
        Vector3 P(float u, float v) => V(u, -0.0032f, -v);
        void Line(Paint paint, float thick, params float[] uv) => s.Tube(paint, Enumerable.Range(0, uv.Length / 2).Select(i => P(uv[i * 2], uv[i * 2 + 1])).ToArray(), _ => thick, 4);
        void Blot(Paint paint, float u, float v, float wide, float high, float turn = 0f, float thick = 0.0016f) => DrugParts.Egg(s, paint, P(u, v), V(wide, thick, high), Quaternion.Euler(0f, turn, 0f), 4, 10);
        foreach (float side in Sides)
        {
            Line(Ink, 0.0012f, side * 0.063f, -0.101f, side * 0.063f, 0.101f);
            Line(Ink, 0.0012f, -0.063f, side * 0.101f, 0.063f, side * 0.101f);
        }
        switch (card)
        {
            case 0:
                Line(Ink, 0.0022f, -0.03f, -0.08f, -0.005f, -0.03f, 0.008f, 0.02f, 0.03f, 0.078f);
                for (int i = 0; i < 9; i++)
                {
                    float t = i / 8f, u = Mathf.Lerp(-0.012f, 0.026f, t), v = Mathf.Lerp(-0.045f, 0.066f, t), wide = 0.034f * Mathf.Sin(Mathf.PI * (0.18f + 0.75f * t));
                    Line(Ink, 0.0017f, u, v, u - wide, v + 0.016f);
                    Line(Ink, 0.0017f, u, v, u + wide * 0.9f, v + 0.004f);
                }
                break;
            case 1:
                Blot(Ink, 0f, -0.042f, 0.033f, 0.044f);
                Blot(Ink, 0f, 0.022f, 0.029f, 0.026f);
                foreach (float side in Sides)
                {
                    Line(Ink, 0.005f, side * 0.018f, 0.034f, side * 0.022f, 0.056f);
                    Blot(Coin, side * 0.011f, 0.024f, 0.006f, 0.0085f);
                    Line(Ink, 0.0012f, side * 0.012f, 0.01f, side * 0.047f, 0.014f);
                }
                Line(Ink, 0.0045f, 0.026f, -0.075f, 0.048f, -0.06f, 0.05f, -0.03f, 0.041f, -0.012f);
                break;
            case 2:
                Blot(Coin, -0.006f, -0.03f, 0.045f, 0.027f, 8f);
                Blot(Coin, 0.022f, 0.022f, 0.021f, 0.021f);
                Line(Coin, 0.01f, 0.022f, 0.012f, 0.016f, -0.02f);
                Line(Red, 0.005f, 0.041f, 0.02f, 0.057f, 0.017f);
                Blot(Ink, 0.028f, 0.029f, 0.004f, 0.004f);
                Line(Ink, 0.0018f, -0.055f, -0.065f, -0.02f, -0.06f, 0.02f, -0.066f, 0.055f, -0.06f);
                break;
            case 3:
                Blot(Red, 0f, -0.05f, 0.03f, 0.027f);
                Blot(Red, 0f, -0.012f, 0.023f, 0.021f);
                Line(Ink, 0.0042f, 0f, -0.03f, 0f, 0.075f);
                Line(Ink, 0.0024f, -0.05f, -0.07f, 0.05f, 0.05f);
                foreach (float v in new[] { 0.06f, 0.072f }) Line(Ink, 0.002f, -0.011f, v, 0.011f, v);
                break;
            case 4:
                Line(Paper.Times(0.55f), 0.012f, 0f, -0.078f, 0f, 0.002f);
                Line(Ink, 0.0018f, 0f, 0.006f, 0.002f, 0.018f);
                Line(Ink, 0.0026f, 0.002f, 0.022f, -0.012f, 0.038f, 0.012f, 0.056f, -0.004f, 0.08f);
                Line(Ink, 0.005f, -0.028f, -0.082f, 0.028f, -0.082f);
                break;
            case 5:
                foreach (float side in Sides) s.Tube(Ink, Enumerable.Range(0, 11).Select(i => i / 5f - 1f).Select(x => P(x * 0.052f, side * 0.03f * (1f - x * x))).ToArray(), _ => 0.0024f, 4);
                Blot(Red, 0f, 0f, 0.02f, 0.022f);
                Blot(Ink, 0f, 0f, 0.0095f, 0.0115f, 0f, 0.0024f);
                for (int i = 0; i < 7; i++) Line(Ink, 0.0016f, (i - 3) * 0.013f, 0.038f - 0.001f * (i - 3) * (i - 3), (i - 3) * 0.02f, 0.066f - 0.002f * (i - 3) * (i - 3));
                Line(Red, 0.003f, 0.004f, -0.034f, 0.005f, -0.06f, 0.003f, -0.078f);
                break;
            case 6:
                // Seen from behind, and his hat is too small.
                Blot(Ink, 0f, -0.052f, 0.014f, 0.022f);
                foreach (float side in Sides)
                {
                    Line(Ink, 0.0042f, side * 0.007f, -0.066f, side * 0.01f, -0.09f, side * 0.018f, -0.091f);
                    Line(Ink, 0.0036f, side * 0.01f, -0.04f, side * 0.03f, -0.05f, side * 0.034f, -0.034f);
                    Blot(Paper.Times(0.6f), side * 0.043f, 0.008f, 0.009f, 0.013f);
                }
                Blot(Paper.Times(0.6f), 0f, 0.012f, 0.043f, 0.046f);
                for (int i = 0; i < 9; i++) Line(Ink, 0.0024f, (i - 4) * 0.0088f, 0.046f - 0.0012f * (i - 4) * (i - 4), (i - 4) * 0.0094f, 0.004f + 0.0012f * (i - 4) * (i - 4));
                Line(Red, 0.0045f, -0.022f, 0.057f, 0.022f, 0.057f);
                Line(Red, 0.011f, -0.006f, 0.068f, 0.006f, 0.068f);
                break;
            default:
                Blot(Red, 0f, 0.012f, 0.047f, 0.047f);
                for (int i = 0; i < 8; i++)
                {
                    float a = i * Mathf.PI / 4f, u = Mathf.Sin(a), v = Mathf.Cos(a);
                    Line(Paper, 0.0055f, u * 0.036f, 0.012f + v * 0.036f, u * 0.045f, 0.012f + v * 0.045f);
                }
                Blot(Coin, 0f, 0.012f, 0.024f, 0.024f, 0f, 0.0024f);
                Blot(Ink, 0f, 0.012f, 0.014f, 0.0075f, 0f, 0.0032f);
                Blot(Coin, 0f, 0.012f, 0.004f, 0.005f, 0f, 0.004f);
                // An open hand under it.
                Line(Ink, 0.005f, -0.045f, -0.052f, -0.028f, -0.066f, 0.02f, -0.068f, 0.05f, -0.056f);
                for (int i = 0; i < 4; i++) Line(Ink, 0.0032f, -0.04f + i * 0.006f, -0.058f - i * 0.002f, -0.052f + i * 0.007f, -0.043f - i * 0.003f);
                break;
        }
        return s;
    }

    // ---- The photographer

    static GameObject PhotographerModel()
    {
        var model = new Model(Photographer);
        const float hinge = 1.42f;
        Vector3 waist = V(0f, 0.95f, -0.5f);

        var coat = new Sculpt();
        Shrouded.Cover(coat, Coat, new[] { (V(0f, 0.55f, 0.05f), 0.1f, 0.1f, 0.1f), (V(0f, 0.47f, 0.02f), 0.27f, 0.16f, 0.18f), (V(0f, 0.2f, 0.01f), 0.24f, 0.15f, 0.17f), (V(0f, 0f, 0f), 0.215f, 0.14f, 0.15f), (V(0f, -0.35f, -0.03f), 0.26f, 0.165f, 0.2f), (V(0f, -0.94f, -0.07f), 0.33f, 0.2f, 0.29f) }, 24, 2f, 0.04f);
        for (int i = 0; i < 5; i++) Lean.Head(coat, Brass, V(0.012f, 0.38f - i * 0.12f, 0.165f - 0.006f * i), Vector3.forward, 0.013f, 0.008f, 8);
        Transform body = model.Part("Coat", null, waist, coat);

        for (int arm = 0; arm < 2; arm++)
        {
            float side = arm == 0 ? 1f : -1f;
            var upper = new Sculpt();
            Lean.Cord(upper, Coat, new[] { V(0f, 0.045f, 0f), V(0f, -0.03f, 0f), V(0.004f, -0.24f, 0f), V(0f, -0.44f, 0f), V(0f, -0.485f, 0f) }, t => new[] { 0.035f, 0.072f, 0.054f, 0.048f, 0.022f }[Mathf.RoundToInt(t * 4f)], 9);
            var lower = new Sculpt();
            Lean.Cord(lower, Coat, new[] { V(0f, 0.025f, 0f), V(0f, -0.03f, 0f), V(0.003f, -0.22f, 0f), V(0f, -0.4f, 0f), V(0f, -0.402f, 0f) }, t => new[] { 0.022f, 0.048f, 0.044f, 0.047f, 0.03f }[Mathf.RoundToInt(t * 4f)], 9);
            Lean.Cord(lower, Paper, new[] { V(0f, -0.39f, 0f), V(0f, -0.445f, 0f), V(0f, -0.447f, 0f) }, t => t > 0.9f ? 0.02f : 0.036f, 9);
            Lean.Cord(lower, Glove, new[] { V(0f, -0.43f, 0f), V(0f, -0.475f, 0f) }, _ => 0.022f, 7);
            Transform one = model.Part($"Upper arm {arm}", body, V(side * 0.255f, 1.39f, -0.47f) - waist, upper), two = model.Part($"Lower arm {arm}", one, V(0f, -0.46f, 0f), lower);
            var hand = new Sculpt();
            if (arm == 0)
            {
                Hand(hand, Glove, null, side, 1.05f, 0.9f, 0.75f, 0.75f, 0.75f, 0.8f);
                // A stick with a trough of powder on top.
                Stick(hand);
            }
            else Hand(hand, Glove, null, side, 1.05f, 0.5f, 0.5f, 0.5f, 0.5f, 0.55f);
            Transform palm = model.Part($"Hand {arm}", two, V(0f, -0.46f, 0f), hand);
            if (arm == 0) model.Joint("Powder", palm, V(-0.034f, -0.3f, 0f));
        }

        var cloth = new Sculpt();
        Volume velvet = new Volume().Block(V(0f, 1.62f, -0.12f), V(0.195f, 0.185f, 0.13f), 0.05f).Limb(V(0f, 1.67f, -0.2f), V(0f, 1.5f, -0.5f), 0.17f, 0.2f, 0.09f).Limb(V(-0.17f, 1.4f, -0.5f), V(0.17f, 1.4f, -0.5f), 0.185f, 0.185f, 0.1f).Block(V(0f, 1.3f, -0.42f), V(0.25f, 0.1f, 0.24f), 0.06f, 0.1f);
        velvet.Drape(1.42f, 0.42f, 0.026f, 13, 3f);
        // Down along his cheeks, but nobody sees a cheek.
        foreach (float side in Sides) velvet.Crease(0.035f, 0.022f, V(side * 0.21f, 1.74f, -0.1f), V(side * 0.22f, 1.5f, -0.24f), V(side * 0.3f, 1.28f, -0.4f)).Crease(0.03f, 0.018f, V(side * 0.08f, 1.84f, -0.12f), V(side * 0.13f, 1.7f, -0.35f), V(side * 0.16f, 1.6f, -0.62f));
        velvet.Dress(cloth, Velvet, 0.062f);
        model.Part("Cloth", null, Vector3.zero, cloth);

        var camera = new Sculpt();
        camera.Lathe(Brass, V(0f, -0.03f, 0f), Vector3.up, 12, H(0.03f, -0.03f), H(0.062f, 0f), H(0.062f, 0.03f), H(0.03f, 0.034f));
        camera.Box(Wood, V(0f, 0.022f, 0.12f), V(0.085f, 0.014f, 0.25f), 0.005f, null, 1);
        foreach (float side in Sides) camera.Beam(Brass, V(side * 0.07f, 0.04f, -0.12f), V(side * 0.07f, 0.04f, 0.365f), 0.01f, 0.008f);
        camera.Box(Wood, V(0f, 0.2f, -0.05f), V(0.165f, 0.16f, 0.062f), 0.008f, null, 1);
        camera.Box(Wood, V(0f, 0.2f, 0.016f), V(0.15f, 0.145f, 0.01f), 0.004f, null, 1);
        foreach (float x in Sides) foreach (float y in Sides) Lean.Head(camera, Brass, V(x * 0.148f, 0.2f + y * 0.143f, 0.013f), Vector3.forward, 0.012f, 0.006f, 6);
        const int folds = 14;
        for (int i = 0; i < folds; i++)
        {
            Vector2 At(int k) => Vector2.one * (Mathf.Lerp(0.132f, 0.083f, k / (float)folds) + (k % 2 == 0 ? 0.009f : -0.007f));
            float Z(int k) => Mathf.Lerp(0.024f, 0.285f, k / (float)folds);
            camera.Prism(Leather, V(0f, 0.2f, Z(i)), At(i), V(0f, 0.2f, Z(i + 1)), At(i + 1), Quaternion.Euler(90f, 0f, 0f));
        }
        camera.Box(Wood, V(0f, 0.19f, 0.296f), V(0.108f, 0.135f, 0.011f), 0.004f, null, 1);
        // Screws like the corners of eyes, and one round eye.
        foreach (float side in Sides)
        {
            camera.Beam(Brass, V(side * 0.118f, 0.04f, 0.296f), V(side * 0.118f, 0.32f, 0.296f), 0.013f, 0.013f);
            camera.Lathe(Brass, V(side * 0.12f, 0.2f, 0.296f), V(side, 0f, 0f), 9, H(0.009f, 0f), H(0.009f, 0.018f), H(0.022f, 0.02f), H(0.022f, 0.03f), H(0f, 0.031f));
        }
        camera.Lathe(Brass, V(0f, 0.2f, 0.305f), Vector3.forward, 18, H(0.078f, 0f), H(0.078f, 0.01f), H(0.059f, 0.014f), H(0.057f, 0.055f), H(0.065f, 0.058f), H(0.067f, 0.09f), H(0.074f, 0.094f), H(0.074f, 0.104f), H(0.055f, 0.104f), H(0.051f, 0.086f));
        camera.Lathe(Glass, V(0f, 0.2f, 0.376f), Vector3.forward, 16, H(0.054f, 0f), H(0.045f, 0.01f), H(0.025f, 0.017f), H(0f, 0.02f));
        Transform box = model.Part("Camera", null, V(0f, hinge, 0f), camera);
        model.Joint("Lens", box, V(0f, 0.2f, 0.41f));

        var hose = new Sculpt();
        Vector3 ball = V(-0.36f, 1.165f, 0.245f);
        hose.Tube(Rubber, Enumerable.Range(0, 13).Select(i => i / 12f).Select(t => Vector3.Lerp(V(-0.075f, 1.5f, 0.3f), ball + V(0f, 0.02f, 0.03f), t) + V(0f, -0.16f * Mathf.Sin(t * Mathf.PI), 0.07f * Mathf.Sin(t * Mathf.PI))).ToArray(), _ => 0.0065f, 5);
        DrugParts.Egg(hose, Rubber, ball, V(0.031f, 0.031f, 0.039f), null, 7, 10);
        model.Part("Hose", null, Vector3.zero, hose);

        for (int i = 0; i < 3; i++)
        {
            float turn = i * 120f * Mathf.Deg2Rad;
            var leg = new Sculpt();
            leg.Box(Brass, V(0f, -0.02f, 0f), V(0.034f, 0.03f, 0.014f), 0.004f, null, 1);
            foreach (float side in Sides) leg.Beam(Wood, V(side * 0.024f, -0.01f, 0f), V(side * 0.019f, -0.84f, 0f), 0.017f, 0.022f);
            foreach (float y in new[] { -0.42f, -0.83f }) leg.Box(Brass, V(0f, y, 0f), V(0.032f, 0.016f, 0.015f), 0.004f, null, 1);
            leg.Lathe(Brass, V(0.03f, -0.83f, 0f), Vector3.right, 7, H(0.006f, 0f), H(0.006f, 0.014f), H(0.015f, 0.016f), H(0.015f, 0.023f), H(0f, 0.024f));
            var foot = new Sculpt();
            foot.Beam(Wood, V(0f, 0.09f, 0f), V(0f, 0.95f, 0f), 0.02f, 0.018f);
            // On its toes: three claws of brass.
            foot.Lathe(Brass, V(0f, 0.1f, 0f), Vector3.down, 7, H(0.012f, -0.05f), H(0.017f, -0.045f), H(0.015f, 0.01f), H(0.006f, 0.03f));
            for (int k = 0; k < 3; k++)
            {
                float a = k * 2f * Mathf.PI / 3f + 0.5f;
                Vector3 aside = V(Mathf.Cos(a), 0f, Mathf.Sin(a));
                foot.Tube(Brass, new[] { V(0f, 0.09f, 0f), aside * 0.035f + V(0f, 0.055f, 0f), aside * 0.05f + V(0f, 0.004f, 0f) }, t => Mathf.Lerp(0.009f, 0.003f, t), 5);
            }
            Transform joint = model.Part("Leg " + i, null, V(Mathf.Sin(turn) * 0.05f, hinge - 0.045f, Mathf.Cos(turn) * 0.05f), leg);
            model.Part("Foot " + i, joint, V(0f, -1.47f, 0f), foot);
        }
        return model.Save();
    }

    static void Stick(Sculpt s)
    {
        const float x = -0.034f;
        s.Tube(Wood, new[] { V(x, 0.05f, 0f), V(x, -0.24f, 0f) }, _ => 0.012f, 7);
        s.Box(Brass, V(x, -0.255f, 0f), V(0.034f, 0.005f, 0.12f), 0.003f, null, 1);
        foreach (float side in Sides)
        {
            s.Beam(Brass, V(x + side * 0.034f, -0.268f, -0.12f), V(x + side * 0.034f, -0.268f, 0.12f), 0.005f, 0.03f);
            s.Beam(Brass, V(x - 0.034f, -0.268f, side * 0.12f), V(x + 0.034f, -0.268f, side * 0.12f), 0.03f, 0.005f);
        }
        s.Box(Ash, V(x, -0.265f, 0f), V(0.029f, 0.006f, 0.114f), 0.004f, null, 1);
    }

    // ---- What stays

    // Nobody sees him but the camera: too tall, dressed for the picture, and with a hand that lies on a shoulder.
    static GameObject StrangerModel()
    {
        var model = new Model(Stranger);
        var s = new Sculpt();
        Volume suit = new Volume().Limb(V(0f, 0.95f, 0f), V(0f, 1.5f, -0.01f), 0.14f, 0.17f).Limb(V(-0.19f, 1.63f, -0.01f), V(0.19f, 1.63f, -0.01f), 0.07f, 0.07f, 0.09f)
            .Limb(V(-0.21f, 1.61f, 0f), V(-0.44f, 1.42f, 0.02f), 0.062f, 0.048f, 0.03f).Limb(V(-0.44f, 1.42f, 0.02f), V(-0.32f, 1.485f, 0.2f), 0.048f, 0.04f, 0.02f).Limb(V(0.21f, 1.6f, 0f), V(0.29f, 1.2f, 0f), 0.062f, 0.047f, 0.03f).Limb(V(0.29f, 1.2f, 0f), V(0.27f, 0.82f, 0.05f), 0.047f, 0.038f, 0.02f)
            .Limb(V(-0.08f, 0.95f, 0f), V(-0.1f, 0.05f, 0f), 0.095f, 0.06f, 0.05f).Limb(V(0.08f, 0.95f, 0f), V(0.1f, 0.05f, 0f), 0.095f, 0.06f, 0.05f);
        suit.Dress(s, Suit, 0.06f);
        s.Box(Paper, V(0f, 1.52f, 0.145f), V(0.036f, 0.09f, 0.016f), 0.014f);
        DrugParts.Egg(s, Ink, V(0f, 1.62f, 0.13f), V(0.05f, 0.018f, 0.016f), null, 4, 8);
        // No face: only where the eyes would press in, and a mouth that never opened.
        Volume head = new Volume().Limb(V(0f, 1.66f, 0f), V(0.015f, 1.84f, 0.015f), 0.052f, 0.048f).Ball(V(0.02f, 1.97f, 0.025f), V(0.088f, 0.14f, 0.102f), 0.03f).CarveBall(V(-0.02f, 1.985f, 0.135f), V(0.026f, 0.022f, 0.025f), 0.03f).CarveBall(V(0.06f, 1.985f, 0.135f), V(0.026f, 0.022f, 0.025f), 0.03f).CarveBall(V(0.02f, 1.895f, 0.13f), V(0.035f, 0.008f, 0.018f), 0.015f);
        head.Dress(s, Pale, 0.034f);
        DrugParts.Hand(s, Pale, V(-0.315f, 1.475f, 0.215f), V(0.1f, -0.3f, 1f), V(0f, -1f, -0.2f), 0.45f, 1f);
        DrugParts.Hand(s, Pale, V(0.27f, 0.81f, 0.05f), V(0f, -1f, 0.1f), V(-1f, 0f, 0f), 0.3f, 1f);
        model.Part("Body", null, Vector3.zero, s);
        return model.Save();
    }

    // The picture itself comes in front of the board. Origin in its middle, on the wall.
    static GameObject FrameModel()
    {
        var model = new Model(Frame);
        var s = new Sculpt();
        float x = Picture.x / 2f + 0.03f, y = Picture.y / 2f + 0.03f;
        s.Box(Leather, V(0f, 0f, 0.008f), V(x, y, 0.006f), 0.002f, null, 1);
        foreach (float side in Sides)
        {
            s.Beam(Gilt, V(side * x, -y - 0.03f, 0.018f), V(side * x, y + 0.03f, 0.018f), 0.06f, 0.034f);
            s.Beam(Gilt, V(-x - 0.03f, side * y, 0.02f), V(x + 0.03f, side * y, 0.02f), 0.034f, 0.06f);
            s.Beam(Ink, V(side * (x - 0.035f), -y, 0.022f), V(side * (x - 0.035f), y, 0.022f), 0.01f, 0.02f);
            s.Beam(Ink, V(-x, side * (y - 0.035f), 0.022f), V(x, side * (y - 0.035f), 0.022f), 0.02f, 0.01f);
            foreach (float up in Sides) DrugParts.Egg(s, Gilt, V(side * x, up * y, 0.034f), V(0.034f, 0.034f, 0.016f), null, 5, 8);
            s.Tube(Lace, 0.003f, 4, V(side * x * 0.7f, y + 0.01f, 0.02f), V(0f, y + 0.17f, 0.012f));
        }
        Lean.Head(s, Brass, V(0f, y + 0.17f, 0f), Vector3.forward, 0.012f, 0.025f, 7);
        model.Part("Frame", null, Vector3.zero, s);
        return model.Save();
    }

    static GameObject ShoesModel()
    {
        var model = new Model(Shoes);
        var s = new Sculpt();
        foreach (float side in Sides)
        {
            int first = s.Count;
            Volume leather = new Volume().Limb(V(0f, 0.05f, -0.07f), V(side * 0.008f, 0.04f, 0.1f), 0.042f, 0.036f).Ball(V(side * 0.01f, 0.035f, 0.115f), V(0.047f, 0.036f, 0.055f), 0.03f).Limb(V(0f, 0.06f, -0.075f), V(0f, 0.105f, -0.082f), 0.043f, 0.04f, 0.03f)
                .CarveLimb(V(0f, 0.075f, -0.065f), V(0f, 0.16f, -0.07f), 0.031f, 0.036f, 0.008f).Crease(0.012f, 0.006f, V(-0.05f, 0.05f, 0.05f), V(0f, 0.085f, 0.055f), V(0.05f, 0.05f, 0.05f));
            leather.Dress(s, Shoe, 0.018f);
            // The sole, and the mud that came along.
            s.Shade(first, (at, way, color) => at.y < 0.021f ? new Color(0.012f, 0.008f, 0.005f) : Color.Lerp(color, new Color(0.03f, 0.022f, 0.012f), 0.8f * Mathf.SmoothStep(0f, 1f, (0.055f - at.y + 0.05f * (Field(at, 0.03f, 51) - 0.5f)) / 0.03f)));
            s.Box(Lace, V(0f, 0.006f, -0.085f), V(0.034f, 0.008f, 0.032f), 0.004f, null, 1);
            for (int i = 0; i < 4; i++) s.Tube(Lace, 0.0025f, 4, V(-0.022f, 0.083f - i * 0.004f, i * 0.018f - 0.02f), V(0.004f * (i % 2 * 2 - 1), 0.093f - i * 0.004f, i * 0.018f - 0.014f), V(0.022f, 0.083f - i * 0.004f, i * 0.018f - 0.02f));
            // Untied.
            s.Tube(Lace, 0.0024f, 4, V(0.01f, 0.09f, -0.025f), V(side * 0.055f, 0.05f, -0.01f), V(side * 0.075f, 0.004f, 0.03f), V(side * 0.07f, 0.003f, 0.075f));
            s.Move(first, V(side * 0.075f, 0.004f, side * 0.012f), Quaternion.Euler(0f, side * 7f, 0f), 1.06f);
        }
        void Pool(float x, float z, float wide, int seed)
        {
            int middle = s.Add(V(x, 0.0035f, z), Vector3.up, Water);
            const int around = 18;
            for (int i = 0; i < around; i++)
            {
                float a = i * 2f * Mathf.PI / around, far = wide * (1f + 0.22f * Mathf.Sin(a * 3f + seed) + 0.12f * Mathf.Sin(a * 5f + seed * 2f));
                s.Add(V(x + Mathf.Sin(a) * far, 0.0015f, z + Mathf.Cos(a) * far), Vector3.up, Water);
            }
            for (int i = 0; i < around; i++) s.Triangle(middle, middle + 1 + i, middle + 1 + (i + 1) % around);
        }
        Pool(0.01f, -0.01f, 0.23f, 1);
        Pool(-0.25f, 0.14f, 0.045f, 2);
        Pool(0.24f, -0.21f, 0.06f, 4);
        Pool(0.05f, -0.36f, 0.075f, 6);
        model.Part("Shoes", null, Vector3.zero, s);
        return model.Save();
    }
}
