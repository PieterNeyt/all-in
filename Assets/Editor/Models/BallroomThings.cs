using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static Stonework;

// What hangs in the ballroom: a chandelier that is falling to pieces, somebody who holds on to it, and the ropes that lift it. Nothing here has a face.
public static class BallroomThings
{
    public const string ChandelierName = "Ballroom chandelier", GuestName = "Ballroom guest", SallyName = "Ballroom bell wool", PolishName = "Ballroom polish";
    // Below the hoop: the small ring that somebody can hold on to.
    public const float RingLow = 0.3f;

    static readonly Paint Brass = Paint.Of("#7a5a2a", 0.55f, 0.7f).With(Pattern.Metal, "#33230f", 2.5f), Crystal = Paint.Of("#56636d", 0.95f, 0.1f), Sheet = Paint.Of("#4c463c", 0.03f).With(Pattern.Cloth, "#28241d", 1f), Dead = Paint.Of("#4d4f45", 0.08f).With(Pattern.Skin, "#23251f", 1f),
        Wool = Paint.Of("#5a1418", 0.04f).With(Pattern.Cloth, "#2a080b", 1.5f), Tallow = Paint.Of("#6e624a", 0.35f), Strand = Paint.Of("#120d0a", 0.3f), Nail = Paint.Of("#2c2519", 0.4f), Rope = Paint.Of("#4d3f2a", 0.05f).With(Pattern.Cloth, "#241c11", 4f), Worn = Paint.Of("#8a7658", 0.05f).With(Pattern.Cloth, "#4d402c", 1.5f);
    static readonly Color Damp = new Color(0.012f, 0.011f, 0.01f);

    public static GameObject[] All() => new[] { ChandelierModel(), GuestModel(), SallyModel(), PolishModel() };

    // Origin in the middle of the large hoop; the ropes are tied to its ends at x and -x.
    static GameObject ChandelierModel()
    {
        var model = new Model(ChandelierName);
        Sculpt s = new Sculpt(), wax = new Sculpt(), glass = new Sculpt();
        var wicks = new List<Vector3>();
        const float size = HoistChandelier.TiedAt, crown = 1.25f;
        Vector3 On(float turn, float far, float high) => Quaternion.Euler(0f, turn, 0f) * Vector3.right * far + Vector3.up * high;
        // Somewhere it came down before: there the hoop is bent.
        float Bent(float turn) => -0.17f * Mathf.Pow(Mathf.Max(0f, Mathf.Cos((turn - 70f) * Mathf.Deg2Rad)), 6f);
        // A band with a bead above and below.
        Vector2[] band = { H(0.011f, 0.032f), H(0.02f, 0.02f), H(0.007f, 0.01f), H(0.007f, -0.01f), H(0.02f, -0.02f), H(0.011f, -0.032f), H(-0.012f, -0.022f), H(-0.012f, 0.022f), H(0.011f, 0.032f) };
        s.Sheet(Brass, (r, c) =>
        {
            int i = Mathf.RoundToInt(c * (band.Length - 1));
            Vector3 way = On(r * 360f, 1f, 0f);
            return (way * (size + band[i].x) + Vector3.up * (Bent(r * 360f) + band[i].y), ((i is 6 or 7 ? -way : way) + Vector3.up * band[i].y * 30f).normalized);
        }, 49, band.Length);
        Lean.Cord(s, Brass, Enumerable.Range(0, 25).Select(i => On(i * 15f, 0.5f, 0.72f)).ToArray(), _ => 0.018f, 6);
        Lean.Cord(s, Brass, Enumerable.Range(0, 17).Select(i => On(i * 22.5f, 0.17f, -RingLow)).ToArray(), _ => 0.013f, 6);
        s.Lathe(Brass, V(0f, -RingLow + 0.03f, 0f), Vector3.up, 14, H(0f, 0f), H(0.018f, 0.004f), H(0.05f, 0.05f), H(0.046f, 0.075f), H(0.02f, 0.11f), H(0.024f, 0.16f), H(0.06f, 0.24f), H(0.078f, 0.33f), H(0.066f, 0.42f), H(0.03f, 0.5f), H(0.038f, 0.52f), H(0.022f, 0.55f), H(0.022f, 1.33f), H(0.05f, 1.37f), H(0.09f, 1.45f), H(0.07f, 1.47f), H(0f, 1.55f));
        foreach (float turn in new[] { 0f, 120f, 240f }) Lean.Cord(s, Brass, new[] { On(turn, 0.17f, -RingLow), On(turn, 0.13f, -RingLow + 0.09f), On(turn, 0.04f, -RingLow + 0.1f) }, _ => 0.008f, 5);
        for (int i = 0; i < 6; i++)
        {
            float turn = i * 60f;
            // Bowed bars, and a scroll at the foot of each.
            Lean.Cord(s, Brass, new[] { On(turn, size, Bent(turn)), On(turn, 0.98f, 0.22f), On(turn, 0.72f, 0.5f), On(turn, 0.5f, 0.72f), On(turn, 0.27f, 0.86f), On(turn, 0.1f, crown - 0.25f), On(turn, 0.05f, crown - 0.1f) }, _ => 0.0115f, 6);
            Lean.Cord(s, Brass, Enumerable.Range(0, 11).Select(k => (a: -1.4f + k * 0.62f, far: 0.12f * Mathf.Pow(0.83f, k))).Select(p => On(turn, size - 0.16f + p.far * Mathf.Cos(p.a), Bent(turn) + 0.13f + p.far * Mathf.Sin(p.a))).ToArray(), t => Mathf.Lerp(0.01f, 0.006f, t), 5);
        }
        for (int i = 0; i < 9; i++)
        {
            float turn = 20f + i * 40f;
            Vector3 cup = On(turn, size, Bent(turn) + 0.025f);
            // Two of them broke off.
            if (i is 1 or 5)
            {
                s.Lathe(Brass, cup, Vector3.up, 6, H(0.012f, 0f), H(0.009f, 0.018f), H(0f, 0.022f));
                continue;
            }
            s.Lathe(Brass, cup, Vector3.up, 12, H(0.014f, 0f), H(0.018f, 0.008f), H(0.05f, 0.015f), H(0.058f, 0.028f), H(0.052f, 0.027f), H(0.022f, 0.018f), H(0.024f, 0.045f), H(0f, 0.045f));
            float high = Mathf.Lerp(0.05f, 0.14f, Own(cup, 731));
            wicks.Add(TheatreThings.Candle(wax, cup + Vector3.up * 0.04f, high));
            // Years of wax over the edge.
            for (int k = 0; k < 6; k++)
            {
                float far = Own(cup + Vector3.up * k, 733);
                Vector3 way = Quaternion.Euler(0f, k * 61f + 25f * far, 0f) * Vector3.right;
                Lean.Cord(s, Tallow, new[] { cup + way * 0.016f + Vector3.up * (0.04f + high * 0.8f * far), cup + way * 0.024f + Vector3.up * 0.045f, cup + way * 0.056f + Vector3.up * 0.031f, cup + way * 0.061f + Vector3.up * 0.005f, cup + way * 0.06f - Vector3.up * (0.03f + 0.13f * far) }, t => 0.0065f * (1.05f - t), 4);
            }
            Drop(glass, cup + Vector3.down * 0.06f, 0.1f);
        }
        // Strings of glass from hoop to hoop. A few hang loose, and in one place nothing hangs any more.
        for (int i = 0; i < 18; i++)
        {
            float turn = i * 20f;
            bool isLoose = i is 4 or 5 or 12 or 15;
            if (i is 7 or 8) continue;
            Vector3 from = On(turn, 0.5f, 0.7f), to = isLoose ? On(turn + 4f, 0.56f, -0.2f + 0.05f * (i % 4)) : On(turn, size, Bent(turn) + 0.02f);
            Vector3 Along(float t) => Vector3.Lerp(from, to, t) + Vector3.down * ((isLoose ? 0f : 0.17f) * Mathf.Sin(t * Mathf.PI));
            const int beads = 16;
            for (int k = 0; k <= beads; k++) Bead(glass, Along(k / (float)beads), k % 4 == 2 ? 0.021f : 0.0135f);
            Lean.Cord(s, Ironwork.Iron, Enumerable.Range(0, 7).Select(k => Along(k / 6f)).ToArray(), _ => 0.0018f, 3);
            if (isLoose) Drop(glass, to, 0.13f);
        }
        for (int i = 0; i < 12; i++) if (i % 5 != 3) Drop(glass, On(i * 30f + 10f, 0.5f, 0.7f), 0.12f);
        // Green and black in the hollows; the glass is grey with dust and only shines from below.
        s.Shade(0, (at, way, color) => Color.Lerp(Color.Lerp(color, new Color(0.02f, 0.035f, 0.026f), 0.75f * Mathf.SmoothStep(0f, 1f, (Field(at, 0.16f, 734) - 0.5f) / 0.15f)), Damp, 0.55f * Mathf.Clamp01(-way.y) + 0.3f * Field(at, 0.4f, 735)));
        glass.Shade(0, (at, way, color) => Color.Lerp(color, new Color(0.05f, 0.044f, 0.036f), 0.8f * Mathf.Clamp01(0.35f + way.y + Field(at, 0.2f, 736) * 0.6f)));
        // Long hair is caught in the ring.
        for (int i = 0; i < 16; i++)
        {
            float turn = 200f + i * 4f, far = Mathf.Lerp(0.18f, 0.5f, Own(V(i, 0f, 0f), 737));
            Vector3 at = On(turn, 0.17f, -RingLow);
            Lean.Cord(s, Strand, new[] { at + Vector3.up * 0.014f, at + On(turn, 0.015f, -0.02f), at + On(230f + i * 9f, 0.02f, -far * 0.5f), at + On(190f + i * 6f, 0.03f, -far) }, t => 0.0022f * (1.05f - t), 3);
        }
        model.Part("Frame", null, Vector3.zero, s);
        model.Part("Glass", null, Vector3.zero, glass);
        model.Part("Wax", null, Vector3.zero, wax);
        HallFurniture.Burn(model, TheatreThings.Fire(), wicks);
        return model.Save();
    }

    // Eight facets.
    static void Bead(Sculpt s, Vector3 at, float size) => s.Lathe(Crystal, at - Vector3.up * size, Vector3.up, 4, H(0f, 0f), H(size * 0.75f, size), H(0f, size * 2f));

    static void Drop(Sculpt s, Vector3 top, float high) => s.Lathe(Crystal, top + Vector3.down * high, Vector3.up, 6, H(0f, 0f), H(high * 0.19f, high * 0.26f), H(high * 0.12f, high * 0.55f), H(0f, high));

    // In a sheet that is too long for him, with both hands above his head around the ring, which is the origin.
    static GameObject GuestModel()
    {
        var model = new Model(GuestName);
        var s = new Sculpt();
        (Vector3 at, float wide, float front, float back)[] rings =
        {
            (V(0f, -0.33f, 0f), 0.002f, 0.002f, 0.002f), (V(0f, -0.336f, 0f), 0.034f, 0.04f, 0.04f), (V(0f, -0.35f, 0f), 0.058f, 0.068f, 0.07f), (V(0f, -0.38f, 0.004f), 0.079f, 0.09f, 0.092f), (V(0f, -0.43f, 0.008f), 0.088f, 0.103f, 0.101f), (V(0f, -0.49f, 0.01f), 0.083f, 0.101f, 0.092f), (V(0f, -0.57f, 0.005f), 0.075f, 0.085f, 0.085f), (V(0f, -0.66f, -0.01f), 0.17f, 0.09f, 0.1f),
            (V(0f, -0.78f, -0.01f), 0.165f, 0.105f, 0.105f), (V(0f, -0.95f, 0f), 0.145f, 0.1f, 0.1f), (V(0f, -1.1f, 0f), 0.155f, 0.105f, 0.11f), (V(0f, -1.25f, 0f), 0.16f, 0.105f, 0.115f), (V(0f, -1.45f, 0.01f), 0.145f, 0.11f, 0.1f), (V(0f, -1.65f, 0.01f), 0.14f, 0.11f, 0.1f), (V(0.01f, -1.84f, 0.02f), 0.16f, 0.12f, 0.11f),
        };
        // Rounded between the measures, for he comes close.
        var fine = Enumerable.Range(0, 2 * rings.Length - 1).Select(i =>
        {
            var (a, b) = (rings[i / 2], rings[(i + 1) / 2]);
            if (i % 2 == 0) return a;
            var (before, after) = (rings[Mathf.Max(i / 2 - 1, 0)], rings[Mathf.Min(i / 2 + 2, rings.Length - 1)]);
            float Bow(float p, float q, float r, float w) => (9f * (q + r) - p - w) / 16f;
            return (at: (a.at + b.at) / 2f, wide: Bow(before.wide, a.wide, b.wide, after.wide), front: Bow(before.front, a.front, b.front, after.front), back: Bow(before.back, a.back, b.back, after.back));
        }).ToArray();
        Shrouded.Cover(s, Sheet, fine, 73, 2f, 0.13f);
        // The hem is torn, higher in one place than in the other.
        s.Reshape(0, s.Count, (at, way) => (at + Vector3.up * (Mathf.Clamp01((-1.6f - at.y) / 0.24f) * 0.17f * Own(V(Mathf.Round(Mathf.Atan2(at.z, at.x) * 6f), 0f, 0f), 738)), way));
        // Wet at the hem, and where he breathed.
        s.Shade(0, (at, way, color) => Color.Lerp(color, Damp, 0.8f * Mathf.SmoothStep(0f, 1f, (-1.35f - at.y + 0.3f * (Field(at, 0.2f, 732) - 0.5f)) / 0.45f) + (way.z > 0.3f ? 0.7f * Mathf.Clamp01(1f - (at - V(0f, -0.5f, 0.1f)).magnitude / 0.07f) : 0f)));
        // A rope around the neck, over the sheet. Its end was cut.
        for (int k = 0; k < 2; k++) Lean.Cord(s, Rope, Enumerable.Range(0, 17).Select(i => i * Mathf.PI / 8f).Select(a => V(0.084f * Mathf.Cos(a), -0.575f - 0.018f * k + 0.008f * Mathf.Sin(a + k), 0.005f + 0.092f * Mathf.Sin(a))).ToArray(), _ => 0.0095f, 9);
        Limb(s, Rope, new[] { V(0.05f, -0.585f, 0.085f), V(0.06f, -0.66f, 0.115f), V(0.055f, -0.8f, 0.125f), V(0.06f, -0.9f, 0.12f) }, t => 0.0095f + 0.004f * t * t, 9);
        int skin = s.Count;
        float[] arm = { 0.045f, 0.036f, 0.027f, 0.031f, 0.029f, 0.019f, 0.021f, 0.03f }, leg = { 0.036f, 0.024f, 0.031f, 0.031f, 0.034f };
        foreach (float side in Sides)
        {
            // Thin arms with elbows, and hands that are too long.
            Limb(s, Dead, new[] { V(side * 0.14f, -0.7f, 0f), V(side * 0.175f, -0.58f, 0.01f), V(side * 0.198f, -0.41f, 0.02f), V(side * 0.205f, -0.37f, 0.02f), V(side * 0.2f, -0.31f, 0.015f), V(side * 0.18f, -0.14f, 0.005f), V(side * 0.172f, -0.09f, 0f), V(side * 0.17f, -0.04f, 0f) }, t => Between(arm, t), 14);
            for (int k = 0; k < 5; k++)
            {
                float z = -0.036f + k * 0.018f, wide = 0.0098f - 0.0008f * Mathf.Abs(k - 2);
                Vector3[] finger = k == 4 ? new[] { V(side * 0.165f, -0.06f, 0.02f), V(side * 0.15f, -0.035f, 0.045f), V(side * 0.146f, -0.012f, 0.05f), V(side * 0.158f, 0.012f, 0.046f) }
                    : new[] { V(side * 0.172f, -0.045f, z * 0.8f), V(side * 0.198f, -0.005f, z), V(side * 0.2f, 0.012f, z), V(side * 0.178f, 0.032f, z), V(side * 0.165f, 0.03f, z), V(side * 0.142f, 0f, z), V(side * 0.142f, -0.035f, z) };
                Limb(s, Dead, finger, t => wide * (1f - 0.15f * Mathf.Cos(t * (finger.Length - 1) * Mathf.PI)) * (1f - 0.35f * t), 9);
                Vector3 tip = finger[finger.Length - 1], before = finger[finger.Length - 2];
                Lean.Cord(s, Nail, new[] { tip, tip + (tip - before).normalized * 0.02f }, t => 0.0045f * (1.05f - t), 6);
            }
            // His feet, which hang down.
            Limb(s, Dead, new[] { V(side * 0.06f, -1.62f, 0f), V(side * 0.06f, -1.8f, 0f), V(side * 0.06f, -1.845f, -0.004f), V(side * 0.06f, -1.88f, 0.028f), V(side * 0.063f, -1.915f, 0.062f) }, t => Between(leg, t), 14);
            for (int k = 0; k < 5; k++) Limb(s, Dead, new[] { V(side * (0.036f + 0.0135f * k), -1.905f, 0.06f), V(side * (0.034f + 0.0145f * k), -1.932f + 0.003f * k, 0.082f - 0.004f * k), V(side * (0.034f + 0.0145f * k), -1.949f + 0.005f * k, 0.09f - 0.005f * k) }, t => (k == 0 ? 0.0105f : 0.0078f) * (1f - 0.45f * t), 8);
        }
        // Black at the ends, as if they froze.
        s.Shade(skin, (at, way, color) => Color.Lerp(color, Damp, Mathf.Max(Mathf.Clamp01((at.y + 0.05f) / 0.07f), Mathf.Clamp01((-1.86f - at.y) / 0.08f)) * 0.85f + 0.4f * Mathf.SmoothStep(0f, 1f, (Field(at, 0.09f, 739) - 0.5f) / 0.2f)));
        model.Part("Sheet", null, Vector3.zero, s);
        return model.Save();
    }

    static float Between(float[] all, float t)
    {
        float at = Mathf.Clamp01(t) * (all.Length - 1);
        int i = Mathf.Min((int)at, all.Length - 2);
        return Mathf.Lerp(all[i], all[i + 1], Mathf.SmoothStep(0f, 1f, at - i));
    }

    // As a cord, but it bends without corners.
    static void Limb(Sculpt s, Paint paint, Vector3[] path, System.Func<float, float> thick, int sides) => Lean.Cord(s, paint, Bent(path), thick, sides);

    public static Vector3[] Bent(Vector3[] path) => Enumerable.Range(0, 3 * path.Length - 2).Select(k =>
    {
        int i = Mathf.Min(k / 3, path.Length - 2);
        float t = k / 3f - i;
        Vector3 a = path[Mathf.Max(i - 1, 0)], b = path[i], c = path[i + 1], d = path[Mathf.Min(i + 2, path.Length - 1)];
        return b + (c - a) * (0.5f * t) + (a * 2f - b * 5f + c * 4f - d) * (0.5f * t * t) + (b * 3f - a - c * 3f + d) * (0.5f * t * t * t);
    }).ToArray();

    // The woollen grip on the rope of a bell. Origin in its middle.
    static GameObject SallyModel()
    {
        var model = new Model(SallyName);
        var s = new Sculpt();
        // Tufts around the rope, worn thin where hands were.
        const int rows = 15;
        for (int part = 0; part < 3; part++)
        {
            int own = part;
            s.Sheet(part == 1 ? Worn : Wool, (r, c) =>
            {
                float t = (own * rows / 3f + r * rows / 3f) / rows, a = -c * 2f * Mathf.PI, thick = 0.031f * Mathf.Pow(Mathf.Sin(Mathf.Lerp(0.12f, Mathf.PI - 0.12f, t)), 0.35f) - 0.006f * Mathf.Exp(-60f * (t - 0.5f) * (t - 0.5f));
                Vector3 way = V(Mathf.Cos(a), 0f, Mathf.Sin(a));
                return (way * (thick + 0.0022f * Mathf.Sin(a * 5f + t * 46f)) + Vector3.up * (0.6f * t - 0.3f), way);
            }, 6, 13);
        }
        s.Shade(0, (at, way, color) => Color.Lerp(color, Damp, 0.75f * Mathf.SmoothStep(0f, 1f, (Field(at, 0.06f, 740) - 0.45f) / 0.25f)));
        model.Part("Wool", null, Vector3.zero, s);
        return model.Save();
    }

    // What makes a mirror of the floor. In metres, because Polish.shader counts the tiles.
    static GameObject PolishModel()
    {
        var model = new Model(PolishName);
        var s = new Sculpt();
        Flat(s, Crystal, Vector3.up, V(-Ballroom.HalfX, 0f, -Ballroom.HalfZ), V(Ballroom.HalfX, 0f, -Ballroom.HalfZ), V(Ballroom.HalfX, 0f, Ballroom.StageZ - Ballroom.StepDeep), V(-Ballroom.HalfX, 0f, Ballroom.StageZ - Ballroom.StepDeep));
        model.Part("Film", null, Vector3.zero, s);
        return model.Save();
    }
}
