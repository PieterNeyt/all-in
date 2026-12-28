using System.Linq;
using UnityEngine;
using static Stonework;
using static Ironwork;

// The bath, the sauna, the prices and the guest who has waited longest.
public static partial class ComfortRoom
{
    // ---- The bath

    // Of oak with hoops, long along x, two steps on its +z side. The guest in it asked not to be disturbed.
    static GameObject BathModel()
    {
        Seed(2104);
        var model = new Model(Bath);
        var s = new Sculpt();
        const float halfX = 0.82f, halfZ = 0.47f, water = 0.585f;
        const int staves = 34;
        Vector3 Oval(float a, float y, float less) { float wide = 1f - 0.09f * (1f - y / BathHigh); return V(Mathf.Cos(a) * (halfX * wide - less), y, Mathf.Sin(a) * (halfZ * wide - less)); }
        Vector3 Way(float a) => V(Mathf.Cos(a) / halfX, 0f, Mathf.Sin(a) / halfZ).normalized;
        for (int i = 0; i < staves; i++)
        {
            float a0 = i * 2f * Mathf.PI / staves, a1 = (i + 1f) * 2f * Mathf.PI / staves, rim = BathHigh - R(0f, 0.006f);
            Paint paint = Stave.Times(R(0.75f, 1.2f));
            s.Sheet(paint, (r, c) => { float a = Mathf.Lerp(a0, a1, c); return (Oval(a, Mathf.Lerp(0f, rim, r), c == 0f || c == 1f ? 0.007f : 0f), Way(a)); }, 2, 5);
            s.Sheet(paint.Times(0.55f), (r, c) => { float a = Mathf.Lerp(a0, a1, c); return (Oval(a, Mathf.Lerp(water - 0.02f, rim, r), 0.045f), -Way(a)); }, 2, 4);
            s.Sheet(paint.Times(1.15f), (r, c) => { float a = Mathf.Lerp(a0, a1, c); return (Oval(a, rim, r * 0.045f), Vector3.up); }, 2, 4);
        }
        foreach (float y in new[] { 0.12f, 0.6f })
        {
            const int points = 60;
            s.Sheet(Iron, (r, c) => { float a = r * 2f * Mathf.PI; return (Oval(a, y + (c - 0.5f) * 0.045f, -0.006f), Way(a)); }, points, 2);
            foreach (float side in Sides) s.Sheet(Iron, (r, c) => { float a = r * 2f * Mathf.PI; return (Oval(a, y + side * 0.0225f, -0.006f * c), Vector3.up * side); }, points, 2);
            for (int i = 0; i < 3; i++) { float a = 1.2f + i * 0.06f; Rivet(s, Bright, Oval(a, y, -0.006f), Way(a), 0.01f); }
        }
        s.Sheet(Wet, (r, c) => { float a = c * 2f * Mathf.PI; Vector3 edge = Oval(a, water, 0.04f); return (V(edge.x * r, water, edge.z * r), V(0.03f * Mathf.Sin(a * 5f + r * 9f), 1f, 0.03f * Mathf.Cos(a * 4f - r * 11f)).normalized); }, 9, 33);
        // Foam that has long since become a skin.
        for (int i = 0; i < 16; i++)
        {
            float a = R(-0.8f, 1.2f), far = R(0.45f, 0.86f);
            DrugParts.Egg(s, Foam.Times(R(0.3f, 0.45f)), V(Mathf.Cos(a) * halfX * far, water, Mathf.Sin(a) * halfZ * far), V(R(0.03f, 0.075f), R(0.006f, 0.018f), R(0.025f, 0.05f)), Quaternion.Euler(0f, R(0f, 180f), 0f), 5, 10);
        }
        Bather(s);

        // A board across, with everything for a long evening.
        const float shelf = BathHigh + 0.016f;
        s.Box(Oak.Times(1.15f), V(0.46f, shelf, 0f), V(0.1f, 0.013f, 0.52f), 0.01f, Quaternion.Euler(0f, 3f, 0f), 2);
        HallFurniture.Candle(s, V(0.45f, shelf + 0.012f, -0.3f), 0.085f, 0.032f, 3);
        Vector3 cup = V(0.47f, shelf + 0.013f, 0.24f), dish = V(0.45f, shelf + 0.013f, 0f);
        s.Lathe(Glass, cup, Vector3.up, 22, H(0f, 0f), H(0.034f, 0f), H(0.034f, 0.004f), H(0.006f, 0.01f), H(0.005f, 0.075f), H(0.012f, 0.08f), H(0.036f, 0.11f), H(0.04f, 0.14f), H(0.034f, 0.175f), H(0.032f, 0.175f), H(0.037f, 0.135f));
        s.Lathe(Dried, cup, Vector3.up, 22, H(0.0375f, 0.135f), H(0f, 0.135f));
        s.Lathe(Plate, dish, Vector3.up, 28, H(0f, 0f), H(0.045f, 0f), H(0.085f, 0.014f), H(0.082f, 0.017f), H(0.045f, 0.006f), H(0f, 0.005f));
        for (int i = 0; i < 4; i++) Cucumber(s, dish + V(-0.045f + i * 0.02f, 0.014f + i * 0.005f, 0.01f * Mathf.Sin(i * 2f)), V(-0.35f, 1f, 0f));

        for (int i = 0; i < 2; i++)
            for (int k = 0; k < 2; k++) s.Box(Stave.Times(R(0.95f, 1.25f)), V(0f, 0.3f - i * 0.15f, 0.555f + i * 0.21f + k * 0.095f), V(0.27f, 0.013f, 0.045f), 0.008f, null, 1);
        foreach (float side in Sides)
        {
            s.Beam(Stave.Times(0.8f), V(side * 0.24f, 0.29f, 0.52f), V(side * 0.24f, 0.02f, 0.93f), 0.018f, 0.045f);
            s.Beam(Stave.Times(0.8f), V(side * 0.24f, 0f, 0.55f), V(side * 0.24f, 0.28f, 0.55f), 0.018f, 0.02f);
        }
        Puddle(s, Wet.Times(0.8f), V(0.1f, 0.005f, 1.02f), 0.34f, 0.55f);
        Puddle(s, Wet.Times(0.8f), V(-0.75f, 0.005f, 0.5f), 0.2f, 0.8f);
        // Its card hangs on the rim.
        Quaternion turned = Quaternion.Euler(0f, 18f, 0f);
        var card = new WallFace(Oval(Mathf.Acos(0.62f), 0.42f, 0f) + V(0.01f, 0f, 0.03f), turned * Vector3.left, turned * Vector3.forward);
        Block(s, Paper, card, -0.13f, 0.13f, -0.08f, 0.08f, 0f, 0.006f, 0.002f);
        foreach (float side in Sides) Lean.Cord(s, Rope, 0.003f, 5, card.At(side * 0.1f, 0.075f, 0.004f), card.At(0f, 0.3f, 0.002f));
        Write(s, Rose, "DO NOT", card.At(0f, 0.032f, 0.008f), card.Out, Vector3.up, 0.042f, 0.0036f);
        Write(s, Rose, "DISTURB", card.At(0f, -0.032f, 0.008f), card.Out, Vector3.up, 0.042f, 0.0036f);
        model.Part("Bath", null, Vector3.zero, s);
        return model.Save();
    }

    static void Cucumber(Sculpt s, Vector3 at, Vector3 way)
    {
        s.Lathe(Green, at, way, 18, H(0f, -0.002f), H(0.021f, -0.002f), H(0.0245f, 0.004f), H(0.021f, 0.0055f), H(0.012f, 0.002f), H(0f, 0.003f));
        Hoop(s, Rind, at + way.normalized * 0.002f, way, 0.0245f, 0.0027f, 18, 5);
    }

    // It lies back at the -x end: a skull in a towel, ribs that go under, and both arms on the rim.
    static void Bather(Sculpt s)
    {
        Paint old = Bone.Times(0.62f);
        Vector3 head = V(-0.62f, 0.875f, 0f);
        Quaternion back = Quaternion.Euler(0f, 90f, 0f) * Quaternion.Euler(-22f, 5f, 7f);
        Vector3 On(float x, float y, float z) => head + back * V(x, y, z);
        TortureRoom.Skull(s, head, back, 0.62f);
        for (int i = 0; i < 6; i++) DrugParts.Egg(s, old, Vector3.Lerp(On(0f, -0.07f, -0.04f), V(-0.56f, 0.56f, 0f), i / 5f), V(0.022f, 0.013f, 0.022f), Quaternion.Euler(0f, 0f, 20f), 5, 9);
        // The towel is twisted into a knot.
        for (int i = 0; i < 4; i++)
        {
            float up = 0.042f + i * 0.022f, size = 0.092f - i * 0.009f;
            s.Tube(Terry.Times(0.95f + 0.05f * i), Curve(22, t => { float a = t * 2f * Mathf.PI; return On(Mathf.Sin(a) * size * 0.93f, up + 0.012f * Mathf.Cos(a), Mathf.Cos(a) * size * 1.08f - 0.018f - 0.008f * i); }), t => 0.021f + 0.003f * Mathf.Sin(t * 4f * Mathf.PI + i), 9);
        }
        DrugParts.Egg(s, Terry, On(0f, 0.115f, -0.05f), V(0.068f, 0.05f, 0.075f), back, 9, 16);
        s.Tube(Terry.Times(0.9f), Line(12, On(0.01f, 0.13f, 0.01f), On(0.03f, 0.165f, -0.05f), On(0f, 0.15f, -0.11f), On(-0.03f, 0.08f, -0.13f), On(-0.03f, -0.02f, -0.135f)), t => 0.03f * (1f - 0.55f * t), 9);
        foreach (float side in Sides) Cucumber(s, On(side * 0.034f, 0.004f, 0.082f), back * V(side * 0.22f, 0.08f, 1f).normalized);
        foreach (float side in Sides)
        {
            Vector3 shoulder = V(-0.56f, 0.665f, side * 0.175f), elbow = V(-0.2f, 0.745f, side * 0.45f), wrist = V(0.06f, 0.75f, side * 0.435f);
            TortureRoom.LongBone(s, V(-0.565f, 0.665f, side * 0.088f), Vector3.forward, 0.17f, 0.45f, 0.62f);
            TortureRoom.LongBone(s, (shoulder + elbow) / 2f, (elbow - shoulder).normalized, (elbow - shoulder).magnitude, 0.85f, 0.62f);
            foreach (float k in Sides) TortureRoom.LongBone(s, (elbow + wrist) / 2f + V(0f, 0.012f * k, 0.009f * k), (wrist - elbow).normalized, 0.25f, 0.5f, 0.62f);
            for (int i = 0; i < 5; i++)
            {
                Vector3 root = wrist + V(i == 0 ? 0.01f : 0.02f, 0.004f, (i - 2f) * 0.012f), knuckle = root + V(0.055f, 0.012f, (i - 2f) * 0.005f), joint = knuckle + V(0.036f, -0.004f, (i - 2f) * 0.003f), tip = joint + V(0.02f, -0.022f, 0f);
                foreach ((Vector3 a, Vector3 b) in new[] { (root, knuckle), (knuckle, joint), (joint, tip) })
                {
                    float far = (b - a).magnitude;
                    s.Lathe(old, a, (b - a).normalized, 7, H(0f, 0f), H(0.0062f, 0.003f), H(0.0036f, 0.012f), H(0.0036f, far - 0.01f), H(0.006f, far - 0.002f), H(0f, far));
                }
            }
            for (int i = 0; i < 4; i++)
            {
                float x = -0.52f + i * 0.055f, size = 0.115f + 0.012f * i, low = 0.66f - i * 0.018f;
                s.Tube(old, Curve(10, t => V(x + 0.03f * Mathf.Sin(t * 1.6f), low - 0.13f * (1f - Mathf.Cos(t * Mathf.PI / 2f)) + 0.018f * Mathf.Sin(t * Mathf.PI), side * size * Mathf.Sin(t * Mathf.PI / 2f))), t => 0.0085f - 0.002f * t, 7);
            }
            // Two knees come out of the water further on.
            Vector3 knee = V(0.17f, 0.68f, side * 0.13f);
            TortureRoom.LongBone(s, knee + V(-0.075f, -0.07f, 0f), V(0.72f, 0.69f, 0f).normalized, 0.2f, 1f, 0.62f);
            TortureRoom.LongBone(s, knee + V(0.08f, -0.075f, 0f), V(0.7f, -0.71f, 0f).normalized, 0.22f, 0.95f, 0.62f);
        }
        s.Tube(old, Line(6, V(-0.55f, 0.665f, 0f), V(-0.45f, 0.658f, 0f), V(-0.33f, 0.6f, 0f)), t => 0.016f - 0.006f * t, 8);
    }

    // ---- Beside the maiden

    // Origin on the floor against the wall, front along +z: a stool with towels, a glass that measured an hour, a bucket with its ladle, and a dial that says when one is done.
    static GameObject SaunaModel()
    {
        Seed(2105);
        var model = new Model(Sauna);
        var s = new Sculpt();
        const float seat = 0.44f;
        s.Lathe(Stave, V(0f, seat - 0.035f, 0.26f), Vector3.up, 30, H(0f, 0f), H(0.19f, 0f), H(0.2f, 0.012f), H(0.19f, 0.035f), H(0f, 0.035f));
        for (int i = 0; i < 3; i++)
        {
            Vector3 way = Quaternion.Euler(0f, i * 120f + 30f, 0f) * Vector3.forward;
            s.Lathe(Stave.Times(0.85f), V(0f, seat - 0.03f, 0.26f) + way * 0.1f, (way * 0.17f + Vector3.down).normalized, 10, H(0.017f, 0f), H(0.022f, 0.12f), H(0.015f, 0.2f), H(0.02f, 0.3f), H(0.014f, 0.415f), H(0f, 0.415f));
        }
        Towels(s, V(-0.03f, seat, 0.25f), 12f, 3, Terry, 0.15f, 0.12f);
        Vector3 glass = V(-0.02f, seat + 0.208f, 0.25f);
        foreach (float y in new[] { 0f, 0.15f }) s.Lathe(Oak, glass + Vector3.up * y, Vector3.up, 20, H(0f, 0f), H(0.045f, 0f), H(0.045f, 0.012f), H(0f, 0.012f));
        for (int i = 0; i < 3; i++) s.Tube(Oak, 0.004f, 6, glass + Quaternion.Euler(0f, i * 120f, 0f) * V(0.037f, 0.01f, 0f), glass + Quaternion.Euler(0f, i * 120f, 0f) * V(0.037f, 0.152f, 0f));
        s.Lathe(Glass, glass, Vector3.up, 18, H(0.02f, 0.012f), H(0.028f, 0.03f), H(0.024f, 0.055f), H(0.004f, 0.08f), H(0.024f, 0.105f), H(0.028f, 0.13f), H(0.02f, 0.15f));
        s.Lathe(Dried, glass, Vector3.up, 18, H(0.0205f, 0.012f), H(0.0285f, 0.03f), H(0.0265f, 0.042f));

        Vector3 pail = V(-0.42f, 0f, 0.24f);
        Vector3 At(float a, float size, float y) => pail + V(Mathf.Cos(a) * size, y, Mathf.Sin(a) * size);
        for (int i = 0; i < 16; i++)
        {
            float a0 = i * Mathf.PI / 8f, a1 = (i + 1) * Mathf.PI / 8f;
            Paint paint = Stave.Times(R(0.8f, 1.2f));
            s.Sheet(paint, (r, c) => { float a = Mathf.Lerp(a0, a1, c); return (At(a, Mathf.Lerp(0.115f, 0.145f, r) - (c == 0f || c == 1f ? 0.004f : 0f), r * 0.27f), V(Mathf.Cos(a), -0.1f, Mathf.Sin(a)).normalized); }, 2, 4);
            s.Sheet(paint.Times(0.6f), (r, c) => { float a = Mathf.Lerp(a0, a1, c); return (At(a, Mathf.Lerp(0.115f, 0.13f, r), 0.1f + r * 0.17f), V(-Mathf.Cos(a), 0f, -Mathf.Sin(a))); }, 2, 3);
            Flat(s, paint, Vector3.up, At(a0, 0.145f, 0.27f), At(a1, 0.145f, 0.27f), At(a1, 0.13f, 0.27f), At(a0, 0.13f, 0.27f));
        }
        foreach (float y in new[] { 0.05f, 0.21f }) Hoop(s, Iron, pail + Vector3.up * y, Vector3.up, 0.119f + y * 0.11f, 0.006f, 30, 6);
        // What one pours over the stones here is not water.
        s.Lathe(Blood.Times(0.45f), pail, Vector3.up, 24, H(0.126f, 0.2f), H(0f, 0.2f));
        s.Tube(Iron, Curve(18, t => pail + V(Mathf.Cos(t * Mathf.PI) * 0.147f, 0.25f + Mathf.Sin(t * Mathf.PI) * 0.05f, Mathf.Sin(t * Mathf.PI) * 0.14f)), _ => 0.005f, 6);
        s.Tube(Oak, 0.011f, 9, pail + V(0.02f, 0.2f, -0.03f), pail + V(0.1f, 0.5f, -0.12f));
        s.Lathe(Bright, pail + V(0.018f, 0.19f, -0.028f), V(0.3f, 0.9f, -0.3f), 16, H(0f, -0.045f), H(0.03f, -0.03f), H(0.042f, 0f), H(0.04f, 0f), H(0f, -0.03f));

        var wall = new WallFace(V(0.02f, 1.62f, 0f), Vector3.left, Vector3.forward);
        Block(s, Stave.Times(0.9f), wall, -0.17f, 0.17f, -0.17f, 0.17f, 0f, 0.022f, 0.01f);
        s.Lathe(Bright, wall.At(0f, 0f, 0.02f), Vector3.forward, 36, H(0.15f, 0f), H(0.15f, 0.018f), H(0.138f, 0.026f), H(0.132f, 0.016f));
        s.Lathe(Plate, wall.At(0f, 0f, 0.02f), Vector3.forward, 36, H(0.136f, 0.014f), H(0f, 0.015f));
        void Word(string word, float u, float v, Paint paint) => Write(s, paint, word, wall.At(u, v, 0.036f), Vector3.forward, Vector3.up, 0.026f, 0.0023f);
        Word("WARM", -0.068f, -0.05f, Ink);
        Word("COSY", 0f, 0.085f, Ink);
        Word("DONE", 0.07f, -0.05f, Rose);
        Lean.Slab(s, Rose, wall.At(0.03f, -0.012f, 0.04f), V(0.0035f, 0.055f, 0.002f), 0.001f, Quaternion.Euler(0f, 0f, 68f));
        Rivet(s, Bright, wall.At(0f, 0f, 0.036f), Vector3.forward, 0.012f);
        model.Part("Sauna things", null, Vector3.zero, s);
        return model.Save();
    }

    // ---- What it costs

    // Origin on the wall in its middle, front along +z.
    static GameObject PricesModel()
    {
        Seed(2106);
        var model = new Model(Prices);
        var s = new Sculpt();
        var f = new WallFace(Vector3.zero, Vector3.left, Vector3.forward);
        Board(s, f, 0.78f, -0.56f, 0.56f, Plate, Rose);
        void Say(string text, float u, float v, float high, Paint paint, float thick) => Write(s, paint, text, f.At(u, v, 0.023f), Vector3.forward, Vector3.up, high, thick);
        Say("TREATMENTS", 0f, 0.42f, 0.12f, Rose, 0.009f);
        (string what, string price)[] lines = { ("THE STRETCH", "12"), ("THE CHAIR", "30"), ("LONG BATH", "45"), ("SAUNA", "50"), ("SECOND OPINION", "80") };
        for (int i = 0; i < lines.Length; i++)
        {
            float v = 0.245f - i * 0.115f;
            Say(lines[i].what, -0.28f, v, 0.058f, Ink, 0.0045f);
            for (int k = 0; k < 9; k++) Lean.Stroke(s, Ink, f.At(0.16f + k * 0.035f, v - 0.025f, 0.0235f), f.At(0.168f + k * 0.035f, v - 0.025f, 0.0235f), Vector3.forward, 0.003f);
            Say(lines[i].price, 0.6f, v, 0.058f, Ink, 0.0045f);
        }
        // Somebody has made an end to this one.
        Say("GOING HOME", -0.28f, -0.33f, 0.058f, Ink, 0.0045f);
        Lean.Stroke(s, Dried, f.At(-0.62f, -0.315f, 0.029f), f.At(0.07f, -0.345f, 0.029f), Vector3.forward, 0.008f);
        Lean.Stroke(s, Dried, f.At(-0.6f, -0.345f, 0.0295f), f.At(0.05f, -0.31f, 0.0295f), Vector3.forward, 0.006f);
        Say("NO REFUNDS", 0f, -0.47f, 0.05f, Rose, 0.004f);
        foreach (float x in Sides) foreach (float y in Sides) Rivet(s, Bright, f.At(x * 0.72f, y * 0.5f, 0.022f), Vector3.forward, 0.013f);
        Filth.Hand(s, f, 0.62f, -0.4f, 0.0236f, 14f, 0.12f, true);
        model.Part("Prices", null, Vector3.zero, s);
        return model.Save();
    }

    // ---- In the cage

    // Sits on the floor of a cage with its back to the bars, the legs out over the edge and one arm hanging down. Foot: the floor, whose bars stand at 11.25 degrees and then every 22.5.
    public static void Caged(Sculpt s, Vector3 foot)
    {
        int first = s.Count;
        Shrouded.Cover(s, Robe, Bent(22, (V(0.05f, 0.66f, -0.1f), 0.05f, 0.05f, 0.05f), (V(0.05f, 0.61f, -0.11f), 0.08f, 0.06f, 0.06f), (V(0.045f, 0.55f, -0.13f), 0.19f, 0.09f, 0.08f), (V(0.03f, 0.4f, -0.17f), 0.19f, 0.12f, 0.1f), (V(0.01f, 0.2f, -0.19f), 0.17f, 0.12f, 0.1f), (V(0f, 0.1f, -0.16f), 0.2f, 0.18f, 0.12f), (V(0f, 0.03f, -0.13f), 0.22f, 0.25f, 0.14f)), 30, 3f, 0.09f);
        Color Skinned(Vector3 at) => Dead.Color * Mathf.Lerp(0.6f, 1.1f, Field(at, 0.07f, 331));
        foreach (float side in Sides)
        {
            Vector3 hip = V(side * 0.09f, 0.1f, -0.1f), knee = Quaternion.Euler(0f, side * 22.5f, 0f) * V(0f, 0.085f, 0.47f), ankle = knee + V(side * 0.01f, -0.42f, -0.01f + 0.05f * side);
            Vector3[] leg = { Vector3.Lerp(hip, knee, 0.78f), knee, knee + V(0f, -0.2f, 0.015f), ankle };
            Flesh.Cord(s, Robe, 12, 14, t => Vector3.Lerp(hip, knee, 0.82f * t), (t, c) => Mathf.Lerp(0.1f, 0.072f, t) * (1f + 0.07f * Mathf.Sin(c * 6f * Mathf.PI + 7f * t)), Vector3.up, (at, n, t, c) => Robe.Color * (0.85f + 0.2f * Mathf.Sin(c * 6f * Mathf.PI + 7f * t)));
            // So thin that knee and shin are all there is.
            Flesh.Cord(s, Dead, 22, 14, t => Flesh.Bent(leg, t), (t, c) => Mathf.Lerp(0.045f, 0.024f, t) + 0.016f * Flesh.Bell(t - 0.33f, 0.09f) + 0.009f * Flesh.Bell(t - 0.55f, 0.13f), Vector3.right, (at, n, t, c) => Skinned(at));
            Quaternion hang = Quaternion.Euler(48f, side * 14f, 0f);
            DrugParts.Egg(s, Dead, ankle + hang * V(0f, -0.022f, 0.055f), V(0.031f, 0.024f, 0.085f), hang, 9, 14);
            DrugParts.Egg(s, Dead, ankle + hang * V(0f, -0.022f, -0.02f), V(0.026f, 0.028f, 0.03f), hang, 7, 12);
            for (int i = 0; i < 5; i++) DrugParts.Egg(s, Dead, ankle + hang * V((i - 2f) * 0.0125f, -0.027f, 0.137f - 0.006f * Mathf.Abs(i - 2f + side)), V(0.0068f, 0.0072f, 0.017f), hang, 5, 8);
        }
        // One arm in its lap, the other through the bars.
        Vector3[] rests = { V(-0.13f, 0.52f, -0.12f), V(-0.25f, 0.33f, -0.06f), V(-0.12f, 0.18f, 0.1f) }, hangs = { V(0.22f, 0.52f, -0.11f), V(0.36f, 0.36f, -0.05f), V(0.5f, 0.16f, 0f), V(0.52f, -0.13f, 0.01f) };
        foreach (Vector3[] arm in new[] { rests, hangs })
        {
            Flesh.Cord(s, Robe, 14, 14, t => Flesh.Bent(arm, t * 0.72f), (t, c) => Mathf.Lerp(0.062f, 0.068f, t) * (1f + 0.08f * Mathf.Sin(c * 6f * Mathf.PI + 8f * t)), Vector3.forward, (at, n, t, c) => Robe.Color * (0.8f + 0.22f * Mathf.Sin(c * 6f * Mathf.PI + 8f * t)));
            Flesh.Cord(s, Dead, 12, 12, t => Flesh.Bent(arm, Mathf.Lerp(0.62f, 1f, t)), (t, c) => Mathf.Lerp(0.031f, 0.021f, t), Vector3.forward, (at, n, t, c) => Skinned(at));
        }
        DrugParts.Hand(s, Dead, rests[2], V(0.8f, -0.35f, 0.4f), Vector3.down, 0.5f, 1f);
        DrugParts.Hand(s, Dead, hangs[3], V(0.06f, -1f, 0.03f), V(-0.3f, 0f, 1f), 0.3f, 1f);
        // Its number is tied to the wrist. It is 1.
        Hoop(s, Rope, hangs[3] + V(0f, 0.02f, 0f), Vector3.up, 0.025f, 0.003f, 12, 5);
        Lean.Cord(s, Rope, 0.002f, 4, hangs[3] + V(0.025f, 0.02f, 0f), hangs[3] + V(0.06f, -0.07f, 0f));
        var ticket = new WallFace(hangs[3] + V(0.06f, -0.11f, 0f), V(0.2f, 0f, 1f).normalized, V(0.98f, 0f, -0.2f).normalized);
        Block(s, Paper, ticket, -0.026f, 0.026f, -0.042f, 0.042f, 0f, 0.002f, 0.0008f);
        Flat(s, Paper, -ticket.Out, ticket.At(-0.026f, -0.042f), ticket.At(0.026f, -0.042f), ticket.At(0.026f, 0.042f), ticket.At(-0.026f, 0.042f));
        Write(s, Ink, "1", ticket.At(0f, 0f, 0.003f), ticket.Out, Vector3.up, 0.055f, 0.004f);
        // The head fell to its shoulder; only a chin and a cheek below the hair.
        Quaternion nod = Quaternion.Euler(38f, 14f, -24f);
        Vector3 skull = V(0.09f, 0.75f, -0.03f);
        new Volume().Ball(V(0f, 0.03f, -0.012f), V(0.077f, 0.092f, 0.095f)).Ball(V(0f, -0.045f, 0.04f), V(0.05f, 0.058f, 0.048f), 0.035f).Ball(V(0f, -0.09f, 0.055f), V(0.025f, 0.02f, 0.022f), 0.02f).Ball(V(0f, -0.012f, 0.092f), V(0.011f, 0.024f, 0.018f), 0.014f).CarveBall(V(0.032f, 0.01f, 0.09f), V(0.021f, 0.016f, 0.02f), 0.016f).CarveBall(V(-0.032f, 0.01f, 0.09f), V(0.021f, 0.016f, 0.02f), 0.016f).CarveBall(V(0f, -0.056f, 0.09f), V(0.02f, 0.008f, 0.014f), 0.006f).CarveBall(V(0.05f, -0.04f, 0.055f), V(0.018f, 0.026f, 0.02f), 0.02f).CarveBall(V(-0.05f, -0.04f, 0.055f), V(0.018f, 0.026f, 0.02f), 0.02f)
            .Skin(s, Dead, 0.016f, skull, nod);
        Flesh.Cord(s, Dead, 8, 12, t => Vector3.Lerp(V(0.05f, 0.6f, -0.1f), skull + nod * V(0f, -0.04f, -0.03f), t), (t, c) => 0.042f, Vector3.forward, (at, n, t, c) => Dead.Color * 0.8f);
        for (int i = 0; i < 46; i++)
        {
            float a = Mathf.Lerp(-165f, 165f, i / 45f) * Mathf.Deg2Rad, x = Mathf.Sin(a), z = Mathf.Cos(a), length = R(0.16f, 0.32f) * (z > 0.75f ? 0.55f : 1f);
            Vector3 low = skull + nod * V(x * 0.095f, 0f, z * 0.112f - 0.012f);
            Lean.Cord(s, Hair, Line(7, skull + nod * V(x * 0.02f, 0.125f, -0.02f + z * 0.02f), skull + nod * V(x * 0.066f, 0.1f, z * 0.08f - 0.015f), skull + nod * V(x * 0.083f, 0.05f, z * 0.1f - 0.012f), low, low + V(R(-0.015f, 0.015f), -length, R(-0.01f, 0.015f))), t => 0.0095f * (1f - 0.75f * t * t), 5);
        }
        s.Shade(first, (at, n, color) => Dirty(at, color, V(0.06f, 0.5f, 0f), 0.13f, 0.8f));
        s.Move(first, foot, Quaternion.identity, 1f);
    }
}
