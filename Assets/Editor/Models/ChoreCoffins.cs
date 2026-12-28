using System.Linq;
using UnityEngine;
using static DrugParts;
using static Joinery;
using static Stonework;

// The coffin of the crypt that has to be nailed shut, with the hammer, the nails and what comes out from under the lid. Its box is also the bed of ChoreTooth.
public static class ChoreCoffins
{
    public const string LyingBox = "Chore coffin lying", LyingLid = "Chore coffin lying lid", Hammer = "Chore hammer", Nail = "Chore coffin nail", Fingers = "Chore fingers", Mourner = "Chore mourner", NailBox = "Chore nail box";

    // The one that lies: on trestles, its middle above its origin, the head end at -z. Rim is where the lid lies.
    public const float Rim = 0.84f, Edge = 0.33f, LidThick = 0.032f;
    const float Under = 0.42f, Long = 2f;
    static readonly Vector2[] Bed = { H(-0.24f, 0f), H(0.24f, 0f), H(0.37f, 0.55f), H(0.29f, Long), H(-0.29f, Long), H(-0.37f, 0.55f) };
    // From the middle of the lid: two on one side, and then around it for the last one.
    public static readonly Vector2[] LyingNails = { H(0.31f, -0.62f), H(0.285f, 0.72f), H(-0.325f, 0.1f) };

    static readonly Paint Elm = Paint.Of("#4a3322", 0.14f).With(Pattern.Wood, "#1a100a", 1f), Fresh = Paint.Of("#6b4c31", 0.12f).With(Pattern.Wood, "#2a1a10", 1.4f), Lining = Paint.Of("#4b2526", 0.03f).With(Pattern.Cloth, "#241011", 0.8f), Bright = Paint.Of("#8d8a84", 0.45f, 0.6f), Dead = Paint.Of("#8c8674", 0.22f).With(Pattern.Skin, "#4a4636", 1f), Claw = Paint.Of("#2d271c", 0.4f), Shroud = Paint.Of("#8f8876", 0.03f).With(Pattern.Cloth, "#4d4738", 1f);

    public static GameObject[] All() => new[] { Lying(), LyingTop(), HammerModel(), NailModel(), FingersModel(), MournerModel(), Nails() };

    static void Boarded(Sculpt s, WallFace f, float d, Vector2[] shape, Paint paint)
    {
        // The seams between its planks, and a cross that was cut off with a chisel.
        Vector2 low = shape[0], top = shape[3];
        foreach (float u in new[] { -0.13f, 0.12f }) Lean.Stroke(s, Dark, f.At(u, low.y + 0.02f, d + 0.0006f), f.At(u * 1.1f, top.y - 0.02f, d + 0.0006f), f.Out, 0.0022f);
        foreach (float v in new[] { 0.32f, 1.62f }) Slat(s, f, v, d, paint);
    }

    static void Slat(Sculpt s, WallFace f, float v, float d, Paint paint) => Block(s, paint.Times(0.85f), f, -0.23f, 0.23f, v - 0.045f, v + 0.045f, d, d + 0.018f, 0.006f);

    static GameObject Lying()
    {
        Seed(1201);
        var model = new Model(LyingBox);
        var s = new Sculpt();
        foreach (float z in new[] { -0.66f, 0.66f })
        {
            Board(s, Wood, -0.36f, 0.36f, Under - 0.07f, Under, z - 0.05f, z + 0.05f);
            Board(s, Wood, -0.3f, 0.3f, 0.12f, 0.17f, z - 0.02f, z + 0.02f);
            foreach (float side in Sides) s.Prism(Wood, V(side * 0.32f, 0f, z), H(0.035f, 0.05f), V(side * 0.26f, Under - 0.07f, z), H(0.03f, 0.045f));
        }
        CryptThings.Shell(s, new WallFace(V(0f, Under, -Long / 2f), Vector3.right, Vector3.forward, Vector3.up), Bed, Rim - Under, Elm, Lining);
        foreach (float side in Sides)
            foreach (float z in new[] { -0.35f, 0.45f })
                Ironwork.Hoop(s, Iron, V(side * (z < 0f ? 0.375f : 0.35f), Under + 0.2f, z), V(side, 0f, 0.1f), 0.062f, 0.008f, 14, 5);
        model.Part("Box", null, Vector3.zero, s);
        Filth.Over(model, (at, way, color) => Filth.Dull(color, 0.9f, (0.55f + 0.7f * Field(at, 0.3f, 1202)) * Mathf.Lerp(0.6f, 1f, at.y / 0.5f)));
        return model.Save();
    }

    static GameObject LyingTop()
    {
        Seed(1203);
        var model = new Model(LyingLid);
        var s = new Sculpt();
        var f = new WallFace(V(0f, 0f, -Long / 2f), Vector3.right, Vector3.forward, Vector3.up);
        Vector2[] wider = Bed.Select(p => H(p.x * 1.05f, (p.y - 1f) * 1.012f + 1f)).ToArray();
        CryptThings.Plate(s, Elm.Times(1.15f), Lining.Times(0.6f), f, 0.002f, LidThick, wider);
        Boarded(s, f, LidThick, Bed, Elm);
        // Scratches of the last one who tried from outside.
        for (int i = 0; i < 5; i++) Lean.Stroke(s, Fresh, V(0.05f + i * 0.016f, LidThick + 0.0008f, -0.05f), V(0.09f + i * 0.017f, LidThick + 0.0008f, 0.16f + 0.02f * (i % 2)), Vector3.up, 0.002f);
        model.Part("Lid", null, Vector3.zero, s);
        Filth.Over(model, (at, way, color) => Filth.Dull(color, 0.9f, 0.6f + 0.6f * Field(at, 0.25f, 1204)));
        return model.Save();
    }

    // The hand is at the origin, the head further along z, and it strikes with -y.
    static GameObject HammerModel()
    {
        Seed(1209);
        var model = new Model(Hammer);
        var s = new Sculpt();
        Paint ash = Paint.Of("#7a5a38", 0.3f).With(Pattern.Wood, "#3a2614", 2f), steel = Paint.Of("#54524f", 0.45f, 0.6f).With(Pattern.Metal, "#2b211b", 4f);
        Lean.Cord(s, ash, new[] { V(0f, 0f, -0.1f), V(0f, 0f, -0.095f), V(0f, -0.002f, -0.03f), V(0f, 0f, 0.05f), V(0f, 0.002f, 0.14f), V(0f, 0f, 0.285f), V(0f, 0f, 0.29f) }, t => new[] { 0f, 0.0185f, 0.0165f, 0.0175f, 0.0135f, 0.0125f, 0f }[Mathf.RoundToInt(t * 6f)], 9);
        // Head: a face that has struck many nails, a neck, and a claw.
        s.Lathe(steel, V(0f, -0.052f, 0.27f), Vector3.up, 12, H(0f, 0f), H(0.0165f, 0f), H(0.019f, 0.004f), H(0.019f, 0.02f), H(0.0135f, 0.027f), H(0.0145f, 0.04f));
        s.Box(steel, V(0f, 0.004f, 0.27f), V(0.0165f, 0.021f, 0.02f), 0.005f);
        foreach (float side in Sides) Lean.Cord(s, steel, new[] { V(side * 0.007f, 0.018f, 0.27f), V(side * 0.009f, 0.042f, 0.266f), V(side * 0.012f, 0.062f, 0.252f), V(side * 0.014f, 0.074f, 0.23f) }, t => Mathf.Lerp(0.0095f, 0.003f, t), 6);
        model.Part("Hammer", null, Vector3.zero, s);
        Filth.Over(model, (at, way, color) => Filth.Dull(color, 0.9f, 0.7f + 0.5f * Field(at, 0.05f, 1210)));
        return model.Save();
    }

    // Its head lies on y 0 when it is all the way in.
    static GameObject NailModel()
    {
        var model = new Model(Nail);
        var s = new Sculpt();
        s.Prism(Bright, V(0f, -0.07f, 0f), H(0.001f, 0.001f), V(0f, 0.001f, 0f), H(0.0042f, 0.0042f));
        s.Lathe(Bright.Times(1.2f), Vector3.zero, Vector3.up, 8, H(0f, -0.001f), H(0.0115f, 0f), H(0.0115f, 0.003f), H(0f, 0.0055f));
        model.Part("Nail", null, Vector3.zero, s);
        return model.Save();
    }

    static GameObject Nails()
    {
        Seed(1211);
        var model = new Model(NailBox);
        var s = new Sculpt();
        Board(s, Pale, -0.09f, 0.09f, 0f, 0.008f, -0.055f, 0.055f);
        foreach (float side in Sides) { Board(s, Pale, side * 0.09f - 0.004f, side * 0.09f + 0.004f, 0f, 0.045f, -0.055f, 0.055f); Board(s, Pale, -0.09f, 0.09f, 0f, 0.045f, side * 0.055f - 0.004f, side * 0.055f + 0.004f); }
        for (int i = 0; i < 16; i++)
        {
            Vector3 at = V(R(-0.06f, 0.06f), 0.014f + 0.0013f * i, R(-0.03f, 0.03f)), way = Quaternion.Euler(R(-14f, 14f), R(0f, 360f), 0f) * Vector3.forward;
            Lean.Cord(s, Bright, 0.0032f, 4, at - way * 0.03f, at + way * 0.03f);
            Lean.Head(s, Bright.Times(1.2f), at + way * 0.03f, way, 0.009f, 0.003f, 7);
        }
        model.Part("Box", null, Vector3.zero, s);
        return model.Save();
    }

    // Four fingers that come from inside over an edge at the origin: out along z, and the tips on the front, which is y.
    static GameObject FingersModel()
    {
        Seed(1212);
        var model = new Model(Fingers);
        var s = new Sculpt();
        Paint skin = Dead.Times(0.95f);
        for (int i = 0; i < 4; i++)
        {
            float x = (i - 1.5f) * 0.0235f, size = new[] { 0.9f, 1.06f, 1f, 0.8f }[i], lean = (i - 1.5f) * 0.006f;
            Vector3 On(float y, float z) => V(x + lean * (0.04f - z) * 20f, y, z);
            Vector3[] path = { On(-0.03f, -0.11f), On(-0.022f, -0.05f), On(-0.012f, -0.004f), On(0.012f, 0.017f * size), On(0.036f, 0.014f * size), On(0.047f, -0.012f * size), On(0.044f, -0.036f * size), On(0.038f, -0.052f * size) };
            float[] thick = { 0.0115f, 0.0095f, 0.0088f, 0.0112f, 0.0086f, 0.0102f, 0.0076f, 0.002f };
            Lean.Cord(s, skin.Times(0.9f + 0.1f * (i % 2)), path, t => thick[Mathf.RoundToInt(t * 7f)] * (0.92f + 0.08f * size), 8);
            // Nails that went on growing.
            Lean.Cord(s, Claw, new[] { On(0.0505f, -0.031f * size), On(0.0475f, -0.05f * size), On(0.039f, -0.068f * size) }, t => Mathf.Lerp(0.0052f, 0.0008f, t), 5);
        }
        Egg(s, skin.Times(0.8f), V(0f, -0.034f, -0.1f), V(0.05f, 0.016f, 0.05f));
        model.Part("Hand", null, Vector3.zero, s);
        Filth.Over(model, (at, way, color) => Filth.Dull(color, 0.85f, 0.75f + 0.4f * Field(at, 0.03f, 1213)));
        return model.Save();
    }

    // Somebody, or a coat stand, under a sheet. There is nothing where a face would be.
    static GameObject MournerModel()
    {
        Seed(1214);
        var model = new Model(Mourner);
        var s = new Sculpt();
        float Around(float a, float t) => 1f + (0.05f + 0.16f * t) * Mathf.Sin(a * 7f + 2f * Mathf.Sin(a * 2f)) * Mathf.Clamp01(t * 2f) + 0.05f * Mathf.Sin(a * 3f + 1f);
        // From the top of the head down: how wide and deep, how far ahead, how high.
        (float wide, float deep, float ahead, float high)[] rows =
        {
            (0.01f, 0.01f, 0.05f, 1.66f), (0.06f, 0.07f, 0.055f, 1.65f), (0.1f, 0.115f, 0.06f, 1.59f), (0.108f, 0.125f, 0.065f, 1.51f), (0.1f, 0.11f, 0.06f, 1.42f), (0.105f, 0.1f, 0.035f, 1.35f),
            (0.17f, 0.12f, 0.01f, 1.31f), (0.235f, 0.14f, 0f, 1.24f), (0.25f, 0.155f, 0.005f, 1.1f), (0.255f, 0.17f, 0.02f, 0.9f), (0.27f, 0.19f, 0.02f, 0.65f), (0.3f, 0.225f, 0.02f, 0.35f), (0.335f, 0.27f, 0.02f, 0.1f), (0.36f, 0.3f, 0.02f, 0.004f),
        };
        HallFurniture.Soft(s, Shroud, 40, 61, (t, c) =>
        {
            float row = Mathf.Clamp(t, 0f, 1f) * (rows.Length - 1), a = -c * 2f * Mathf.PI;
            int i = Mathf.Min((int)row, rows.Length - 2);
            float k = Mathf.SmoothStep(0f, 1f, row - i), fold = Around(a, Mathf.InverseLerp(5f, 13f, row));
            (float w0, float d0, float z0, float y0) = rows[i];
            (float w1, float d1, float z1, float y1) = rows[i + 1];
            return V(Mathf.Cos(a) * Mathf.Lerp(w0, w1, k) * fold, Mathf.Lerp(y0, y1, row - i), Mathf.Sin(a) * Mathf.Lerp(d0, d1, k) * fold + Mathf.Lerp(z0, z1, k));
        }, (t, c) => 0.75f + 0.25f * Mathf.Sin(-c * 2f * Mathf.PI * 7f + 2f * Mathf.Sin(c * 4f * Mathf.PI)));
        model.Part("Sheet", null, Vector3.zero, s);
        Filth.Over(model, (at, way, color) => Filth.Dull(color, 0.8f, (0.5f + 0.7f * Field(at, 0.35f, 1215)) * Mathf.Lerp(0.45f, 1f, at.y / 0.5f)));
        return model.Save();
    }
}

