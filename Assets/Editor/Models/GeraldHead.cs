using System;
using System.Linq;
using UnityEngine;
using static Stonework;

// The head of Gerald in his five bodies. Without his brain the top of his skull is an open bowl, with it there is a scar around it. See GeraldStages.
public static partial class GeraldShop
{
    // Hollow and broken at first; it fills up, gets a jaw, and at last the cheekbones of a lord.
    static Volume Skull(int k)
    {
        float hollow = Pick(k, 1.12f, 1f, 0.7f, 0.12f, 0.62f), jaw = Pick(k, 0.068f, 0.076f, 0.086f, 0.1f, 0.09f), brow = Pick(k, 0.012f, 0.013f, 0.016f, 0.014f, 0.016f), eye = Pick(k, 1.08f, 1f, 0.95f, 0.88f, 0.98f);
        Volume v = new Volume().Ball(V(0f, 0.19f, -0.005f), V(Pick(k, 0.113f, 0.118f, 0.12f, 0.125f, 0.12f), 0.138f, 0.13f)).Ball(V(0f, 0.075f - Pick(k, 0f, 0f, 0.003f, 0.004f, 0.01f), 0.03f), V(jaw, 0.075f + Pick(k, 0f, 0f, 0.003f, 0.006f, 0.006f), 0.085f), 0.05f).Ball(V(-0.066f, 0.142f, 0.078f), V(0.028f, 0.018f, 0.026f), 0.03f).Ball(V(0.066f, 0.139f, 0.078f), V(0.028f, 0.018f, 0.026f), 0.03f)
            .Limb(V(-0.08f, 0.222f, 0.094f), V(-0.02f, 0.21f, 0.126f), brow, brow, 0.02f).Limb(V(0.08f, 0.226f, 0.094f), V(0.02f, 0.208f, 0.126f), brow, brow, 0.02f);
        // Cheeks to pinch, and a chin that knows what it wants.
        if (k == 3) foreach (float side in Sides) v.Ball(V(side * 0.07f, 0.108f, 0.082f), V(0.036f, 0.03f, 0.03f), 0.03f);
        if (k == 4) v.Ball(V(0f, 0.022f, 0.088f), V(0.03f, 0.02f, 0.022f), 0.025f);
        return v.CarveBall(V(-0.049f, 0.176f, 0.128f), V(0.034f, 0.03f, 0.032f) * eye, 0.016f).CarveBall(V(0.049f, 0.174f, 0.128f), V(0.029f, 0.026f, 0.03f) * eye, 0.016f).CarveBall(V(-0.088f, 0.092f, 0.07f), V(0.026f, 0.042f, 0.045f) * hollow, 0.03f).CarveBall(V(0.088f, 0.092f, 0.07f), V(0.026f, 0.042f, 0.045f) * hollow, 0.03f)
            .Ball(V(-0.121f, 0.15f, 0f), V(0.012f, 0.042f, 0.027f), 0.012f).Ball(V(0.121f, 0.157f, 0f), V(0.01f, Pick(k, 0.02f, 0.024f, 0.028f, 0.036f, 0.042f), 0.02f), 0.012f);
    }

    static Volume Nose(Volume v) => v.Limb(V(0.003f, 0.185f, 0.12f), V(0.012f, 0.15f, 0.152f), 0.012f, 0.014f, 0.014f).Limb(V(0.012f, 0.15f, 0.152f), V(0.002f, 0.117f, 0.166f), 0.014f, 0.019f, 0.01f).Ball(V(-0.014f, 0.113f, 0.147f), V(0.011f, 0.009f, 0.013f), 0.008f).Ball(V(0.018f, 0.113f, 0.147f), V(0.011f, 0.009f, 0.013f), 0.008f);

    // Where the skull was sawn: lower in front, and nowhere straight.
    static float Sawn(Vector3 p)
    {
        float a = Mathf.Atan2(p.x, p.z);
        return 0.264f - 0.16f * p.z + 0.0045f * Mathf.Sin(a * 9f) + 0.003f * Mathf.Sin(a * 17f + 1f);
    }

    // The edge of it, at an angle from the front.
    static Vector3 Edge(Volume head, float a)
    {
        Vector3 way = V(Mathf.Sin(a), 0f, Mathf.Cos(a)), p = way * 0.12f;
        for (int i = 0; i < 3; i++) p = head.Touch(V(0f, Sawn(p), 0f) + way * 0.3f, -way);
        return p;
    }

    static Sculpt FaceOf(int k, bool isWhole, out int jawed, out int browed)
    {
        Seed(1901);
        Volume bare = Skull(k), nose = Nose(new Volume()), head = Nose(Skull(k));
        var skin = new Sculpt();
        // Two halves that never met before.
        foreach (float side in Sides)
        {
            Paint paint = side > 0f ? Tans[k] : Greens[k];
            Half(skin, bare, head, paint, side);
            Vector3[] middles = { V(0.01f, 0.189f, 0.118f), V(0.012f, 0.176f, 0.127f), V(0.012f, 0.16f, 0.143f), V(0.012f, 0.143f, 0.154f), V(0.012f, 0.13f, 0.16f), V(0.012f, 0.117f, 0.163f), V(0.01f, 0.107f, 0.16f), V(0.006f, 0.1f, 0.163f) };
            skin.Sheet(paint, (r, c) =>
            {
                float a = c * 0.8f * Mathf.PI;
                Vector3 way = V(side * Mathf.Sin(a), 0f, Mathf.Cos(a)), point = nose.Touch(middles[Mathf.RoundToInt(r * (middles.Length - 1))] + way * 0.2f, -way);
                return (point, head.Normal(point));
            }, middles.Length, 7);
        }
        // Grime in the sockets and the cheeks. Shadow, at last: that does not wash off.
        float grime = Pick(k, 1.15f, 1f, 0.85f, 0.5f, 0.95f);
        skin.Shade(0, (p, n, c) =>
        {
            float socket = Bell(V(Mathf.Abs(p.x) - 0.049f, p.y - 0.17f, (p.z - 0.11f) * 0.5f).magnitude, 0.03f), cheek = Bell(V(Mathf.Abs(p.x) - 0.075f, p.y - 0.09f, (p.z - 0.07f) * 0.5f).magnitude, 0.037f);
            return c * (Mathf.Max(0.08f, 1f - (0.62f * socket + 0.4f * cheek * Pick(k, 1f, 1f, 0.8f, 0f, 1f)) * grime) * Mathf.Lerp(1f, 0.8f + 0.35f * Mathf.PerlinNoise(p.x * 40f + 9f, p.y * 40f + p.z * 30f), k == 4 ? 0.4f : 1f));
        });
        int skinned = skin.Count;
        // The seam between them grows shut.
        Seam(skin, head, V(0.012f, 0.325f, 0.5f), V(0.012f, 0.205f, 0.5f), 8, Pick(k, 1f, 1f, 0.8f, 0.55f, 0.18f));
        Seam(skin, head, V(-0.1f, 0.13f, 0.5f), V(-0.05f, 0.1f, 0.5f), 6, Pick(k, 1f, 1f, 0.8f, 0.4f, 0.12f));
        int sewn = skin.Count;
        // The edge where it was sawn open: raw bone, and once his brain is in it no more than a scar with staples.
        float seen = k == 4 ? 0.35f : 1f;
        Lean.Cord(skin, isWhole ? Raw.Times(k == 4 ? 1.3f : 0.8f) : Rib, Bend(40, t => Edge(head, t * 2f * Mathf.PI)), t => isWhole ? 0.0026f * seen : 0.0062f + 0.0016f * Mathf.Sin(t * 90f), 5);
        for (int i = 0; i < 15; i++)
        {
            Vector3 at = Edge(head, Mathf.Lerp(-1.75f, 1.75f, i / 14f)), n = head.Normal(at);
            Lean.Stroke(skin, Steel.Times(1.5f), at + V(0f, 0.013f, 0f) + n * 0.0025f, at - V(0f, 0.013f, 0f) + n * 0.004f, n, (isWhole ? 0.0022f : 0.0006f) * seen);
        }
        if (!isWhole) Hollowed(skin, skinned, sewn);
        jawed = skin.Count;
        // Bushy brows, higher in the middle: he begs, always. Until he does not have to: then they go down in the middle.
        float begs = Pick(k, 0.026f, 0.018f, 0.006f, 0.012f, -0.012f), full = Pick(k, 0.8f, 1f, 1.15f, 1f, 0.9f);
        foreach (float side in Sides)
            for (int i = 0; i < 9; i++)
            {
                float t = i / 8f;
                Vector3 root = head.Touch(V(side * Mathf.Lerp(0.018f, 0.082f, t), 0.215f + begs / 2f - t * begs + 0.005f * Mathf.Sin(t * Mathf.PI), 0.5f), Vector3.back);
                Strand(skin, i % 2 == 0 ? Hairs[k] : Hairs[k].Times(1.3f), new[] { root - V(0f, 0f, 0.003f), root + V(side * 0.007f, 0.007f * full, 0.008f), root + V(side * (0.016f + 0.006f * (i % 3)), (0.004f + 0.006f * (i % 2)) * (k > 2 ? 0.4f : 1f), 0.012f) }, q => 0.0047f * full * (1f - q));
            }
        browed = skin.Count;
        // Long thin hair at the sides and the back, the rest is under the hat. Later it is cut, and at last it lies flat.
        float longer = Pick(k, 1.05f, 1f, 0.95f, 0.3f, 0.36f), wild = Pick(k, 1.4f, 1f, 0.9f, 0.3f, 0.1f), hug = k == 4 ? 0.35f : 1f, thick = Pick(k, 0.0046f, 0.0064f, 0.0072f, 0.0085f, 0.0095f);
        for (int i = 0; i < 64; i++)
        {
            float a = Mathf.Lerp(-198f, 18f, (i + R(0.1f, 0.9f)) / 64f) * Mathf.Deg2Rad, high = R(0.17f, 0.25f) - (Mathf.Sin(a) > -0.3f ? 0.02f : 0f), length = R(0.2f, 0.42f) * longer;
            Vector3 way = V(Mathf.Cos(a), 0f, Mathf.Sin(a)), root = head.Touch(V(0f, high, 0f) + way * 0.5f, -way), down = root + V(way.x * 0.022f * hug, -0.09f * Mathf.Min(1f, longer + 0.35f), way.z * 0.018f * hug);
            Vector3 middle = down + V(R(-0.015f, 0.015f) * wild + way.x * 0.02f * hug, -length * 0.5f, way.z * 0.012f), tip = down + V(R(-0.03f, 0.03f) * wild + way.x * 0.02f * hug, -length, R(-0.02f, 0.02f) * wild);
            Strand(skin, Hairs[k].Times(i % 3 == 0 ? 1.35f : i % 3 == 1 ? 1f : 0.7f), new[] { root - way * 0.012f + V(0f, 0.01f, 0f), down, middle, tip }, q => q < 0.01f ? thick * 0.62f : thick * (1f - q * q));
        }
        return skin;
    }

    // Everything above the edge falls in: a bowl with nothing in it.
    static void Hollowed(Sculpt skin, int skinned, int sewn)
    {
        var deep = new bool[skinned];
        for (int i = 0; i < skinned; i++) deep[i] = skin.Points[i].y - Sawn(skin.Points[i]) > 0.003f;
        skin.Reshape(0, sewn, (p, n) =>
        {
            float above = p.y - Sawn(p);
            if (above <= 0f) return (p, n);
            float narrows = Mathf.Lerp(1f, 0.86f, Mathf.Clamp01(above / 0.02f));
            return (V(p.x * narrows, p.y - above * 2.1f, p.z * narrows), V(-n.x, n.y, -n.z));
        });
        int at = 0;
        skin.Shade(0, (p, n, c) =>
        {
            int i = at++;
            if (i >= skinned || !deep[i]) return c;
            Color flesh = Color.Lerp(Raw.Color, Hollow.Color, Mathf.Clamp01(0.35f + (0.25f - p.y) * 9f));
            return new Color(flesh.r, flesh.g, flesh.b, c.a);
        });
    }

    static Transform Head(Model model, Transform body)
    {
        Transform joint = model.Joint("Head", body, Of(0).Neck);
        model.Grown("Face", joint, Vector3.zero, Worth, Enumerable.Range(0, 8).Select(i =>
        {
            Sculpt skin = FaceOf(i < 4 ? i : i - 3, i > 3, out int jawed, out int browed);
            return (skin, new[] { ("Open", skin.Bent(jawed, Model.Jaw(0.058f))), ("Brows", skin.Bent(browed, Model.Brows(0.215f))) });
        }).ToArray());
        model.Grown("Mouth", joint, Vector3.zero, Worth, Enumerable.Range(0, Bodies).Select(k => (Rotten(k, 0f), new[] { ("Open", Rotten(k, 0.026f)), ("Round", Rotten(k, 0.01f)) })).ToArray());
        Transform hat = model.Part("Hat", joint, V(0f, 0.272f, -0.012f), Hat(), Quaternion.FromToRotation(Vector3.up, V(0.13f, 1f, -0.15f)));
        model.Part("Hat flower", hat, V(0.075f, 0.045f, 0.1f), Flower());
        model.Grown("Beard", joint, V(0f, 0.045f, 0.03f), Worth, Enumerable.Range(0, Bodies).Select(k => (Hair(k), new (string, Sculpt)[0])).ToArray());

        foreach (float side in Sides)
        {
            string which = side < 0f ? " L" : " R";
            float size = side < 0f ? 0.034f : 0.031f;
            Vector3 at = V(side * 0.0485f, 0.176f, 0.091f);
            model.Part("Eye" + which, joint, at, Eyeball(size, 0), Quaternion.Euler(side < 0f ? -3f : 4f, side * -4f, 0f));
            var lid = new Sculpt();
            Paint shut = (side < 0f ? Green : Tan).Times(0.55f);
            float over = size + 0.003f;
            // Half a ball, and below it only the edge that lies on the eye.
            lid.Lathe(shut, Vector3.zero, Vector3.up, 12, Enumerable.Range(0, 5).Select(i => { float a = i * 22.5f * Mathf.Deg2Rad; return H(Mathf.Cos(a) * over, Mathf.Sin(a) * over); }).ToArray());
            lid.Lathe(shut, Vector3.zero, Vector3.up, 12, H(size * 0.9f, 0f), H(over, 0f));
            model.Part("Lid" + which, joint, at, lid, Quaternion.Euler(side < 0f ? -52f : -44f, 0f, 0f));
        }
        // Nobody sees these here: they are for the sockets when it is time.
        Transform looks = model.Joint("Eye looks", joint, Vector3.zero);
        for (int i = 0; i < 3; i++) model.Part("Look " + i, looks, Vector3.zero, Eyeball(0.0325f, i));
        return joint;
    }

    // 0 is dull and red, 1 clear, and 2 has the colour of the eyes on the portrait.
    static Sculpt Eyeball(float size, int look)
    {
        var eye = new Sculpt();
        eye.Lathe(look == 0 ? Eye : Paint.Of("#d2cbb4", 0.75f), Vector3.zero, Vector3.forward, 14, Enumerable.Range(0, 5).Select(i => { float a = Mathf.Lerp(-10f, 90f, i / 4f) * Mathf.Deg2Rad; return H(Mathf.Cos(a) * size, Mathf.Sin(a) * size); }).ToArray());
        // Red at the edges: he has not slept since.
        float red = look == 0 ? 0.7f : look == 1 ? 0.25f : 0.5f, black = look == 0 ? 0.3f : look == 1 ? 0.24f : 0.13f;
        eye.Shade(0, (p, n, c) => Color.Lerp(c, Color.Lerp(c, new Color(0.12f, 0.012f, 0.008f), 0.65f), Mathf.SmoothStep(0f, 1f, (H(p.x, p.y).magnitude / size - 0.6f) / 0.4f) * red));
        if (look > 0) eye.Lathe(look == 1 ? Paint.Of("#4f7072", 0.8f) : Paint.Of("#c8871a", 0.85f, 0f, 0.55f), V(0f, 0f, size * 0.9f), Vector3.forward, 12, H(size * 0.47f, 0f), H(size * 0.4f, size * 0.09f), H(0f, size * 0.12f));
        eye.Lathe(Pupil, V(0f, 0f, size * (look == 0 ? 0.94f : 0.985f)), Vector3.forward, 10, H(size * black, size * 0.01f), H(0f, size * 0.09f));
        return eye;
    }

    // One side of the face, up to the seam. The lines lie close together where the eyes and the nose are, and far apart at the back.
    static void Half(Sculpt s, Volume bare, Volume whole, Paint paint, float side)
    {
        float[] around = { 0f, 7f, 13f, 19f, 25f, 31f, 38f, 46f, 54f, 63f, 74f, 84f, 94f, 106f, 128f, 153f, 180f }, high = { -90f, -72f, -60f, -51f, -43f, -36f, -29f, -23f, -18f, -14f, -10f, -5f, 0f, 5f, 10f, 15f, 20f, 25f, 30f, 36f, 40f, 44f, 48f, 53f, 62f, 72f, 81f, 90f };
        s.Sheet(paint, (r, c) =>
        {
            float a = around[Mathf.RoundToInt(c * (around.Length - 1))] * Mathf.Deg2Rad, up = high[Mathf.RoundToInt(r * (high.Length - 1))] * Mathf.Deg2Rad;
            Vector3 way = V(side * Mathf.Sin(a) * Mathf.Cos(up), Mathf.Sin(up), Mathf.Cos(a) * Mathf.Cos(up)), point = bare.Touch(V(0.012f, 0.15f, 0f) + way * 0.5f, -way);
            return (point, whole.Normal(point));
        }, high.Length, around.Length);
    }

    // The grin of the photo, with the teeth he has left. Drop lets the lower jaw fall.
    static Sculpt Rotten(int k, float drop)
    {
        var s = new Sculpt();
        Volume head = Nose(Skull(k));
        (Vector3 point, Vector3 normal) At(float x, float y)
        {
            float angle = x / 0.085f;
            Vector3 point = head.Touch(V(Mathf.Sin(angle) * 0.5f, y, 0.03f + Mathf.Cos(angle) * 0.5f), V(-Mathf.Sin(angle), 0f, -Mathf.Cos(angle)));
            return (point, head.Normal(point));
        }
        // How wide, how far the corners go up, and how far it is open. The wreck hangs, the friend has far too much of it, and the last one hardly shows his teeth.
        float half = Pick(k, 0.07f, 0.084f, 0.086f, 0.108f, 0.08f), bottom = Pick(k, 0.044f, 0.037f, 0.037f, 0.03f, 0.047f), rise = Pick(k, -0.012f, 0.03f, 0.03f, 0.052f, 0.022f), open = Pick(k, 0.03f, 0.038f, 0.04f, 0.058f, 0.013f);
        const int teeth = 11;
        int[] gone = k == 0 ? new[] { 1, 2, 4, 7, 8, 10, 12, 14, 15, 16, 18, 20 } : k == 1 ? new[] { 3, 7, 15, 16, 20 } : k == 2 ? new[] { 3, 15 } : new int[0];
        Paint dark = Paint.Of("#0b0203", 0.15f), gums = Paint.Of(k == 3 ? "#7a2422" : k == 4 ? "#4a2320" : "#35100f", 0.3f), enamel = Paint.Of(new[] { "#74683f", "#93855a", "#a69868", "#ded6ba", "#c9bf9d" }[k], Pick(k, 0.2f, 0.3f, 0.35f, 0.6f, 0.55f));
        float Bow(float u) => Mathf.Pow(Mathf.Max(0f, 1f - u * u), 0.6f);
        float Lower(float u) => bottom + rise * u * u - drop * Bow(u);
        float Upper(float u) => bottom + rise * u * u + open * Bow(u);
        Vector3 On(float u, float y, float lift) { (Vector3 point, Vector3 normal) = At(u * half, y); return point + normal * lift; }
        s.Sheet(dark, (r, c) => { float u = c * 2f - 1f; (Vector3 point, Vector3 normal) = At(u * half, Mathf.Lerp(Lower(u), Upper(u), r)); return (point + normal * 0.0008f, normal); }, 3, 19);
        var random = new System.Random(23);
        float messy = Pick(k, 1.3f, 1f, 0.9f, 0.25f, 0.1f);
        float Jitter(float size) => ((float)random.NextDouble() * 2f - 1f) * size * messy;
        for (int row = 0; row < 2; row++)
            for (int i = 0; i < teeth; i++)
            {
                // Gone is a stump under the gum: every body needs all of them.
                bool isGone = gone.Contains(row * teeth + i);
                float u = ((i + 0.5f) / teeth * 2f - 1f) * 0.95f, from = row == 0 ? Upper(u) : Lower(u), length = open * Bow(u) * (row == 0 && i == 5 && k < 3 ? 0.24f : 0.46f + Jitter(0.05f)), lean = Jitter(7f), bright = 0.82f + Jitter(0.16f) + (k > 2 ? 0.14f : 0f);
                Vector3 root = On(u, from, open * 0.03f), tip = On(u, from + (row == 0 ? -length : length), open * 0.05f + 0.0006f), along = tip - root;
                float wide = (On(u + 0.95f / teeth, from, 0f) - On(u - 0.95f / teeth, from, 0f)).magnitude * (k > 2 ? 0.5f : 0.47f), size = isGone ? 0.12f : 1f;
                // One of them is gold. It is in more mouths here.
                Lean.Slab(s, row == 0 && i == 6 ? Gold : enamel.Times(isGone ? 0.25f : bright), isGone ? root : (root + tip) / 2f, V(wide, along.magnitude / 2f, 0.0028f) * size, wide * 0.35f * size, Quaternion.LookRotation(At(u * half, from).normal, along) * Quaternion.Euler(0f, 0f, lean));
            }
        foreach (bool isUpper in new[] { true, false }) Lean.Cord(s, gums, Bend(16, t => On(t * 2f - 1f, isUpper ? Upper(t * 2f - 1f) : Lower(t * 2f - 1f), 0.0008f)), t => Pick(k, 0.03f, 0.04f, 0.045f, 0.05f, 0.05f) * Mathf.Lerp(0.03f, 0.1f, Mathf.Sin(t * Mathf.PI)), 4);
        return s;
    }

    // Thin and clotted, below the grin, with things in it that he keeps for later; at last combed and cut. In the space of the chin.
    static Sculpt Hair(int k)
    {
        Seed(66);
        Volume head = Nose(Skull(k));
        var s = new Sculpt();
        Vector3 chin = V(0f, 0.045f, 0.03f);
        float longer = Pick(k, 0.86f, 1f, 1.12f, 0.92f, 0.62f), wide = Pick(k, 0.8f, 1f, 1.16f, 1.14f, 1.02f), wild = Pick(k, 1.7f, 1f, 0.8f, 0.12f, 0.08f), thick = Pick(k, 0.0054f, 0.0066f, 0.0074f, 0.0078f, 0.0076f), neat = k > 2 ? 1f : 0f;
        Paint one = Hairs[k], two = Hairs[k].Times(0.62f), three = Hairs[k].Times(k == 4 ? 1.8f : 1.4f);
        // A clotted mass with thinner hair over it.
        (float y, float z, float wide, float deep)[] rings = { (0.026f, 0.02f, 0.074f, 0.066f), (-0.034f, 0.034f, 0.062f, 0.05f), (-0.075f, 0.046f, 0.044f, 0.032f), (-0.115f, 0.052f, 0.026f, 0.02f), (-0.16f, 0.052f, 0f, 0f) };
        s.Sheet(two, (r, c) =>
        {
            (float y, float z, float across, float deep) = rings[Mathf.RoundToInt(r * 4f)];
            float a = c * 2f * Mathf.PI, fold = 1f + 0.08f * Mathf.Cos(a * 7f);
            // Lower in front, where the mouth is.
            return (V(Mathf.Sin(a) * across * wide * fold, (r > 0f ? y * longer : y) - (r == 0f && Mathf.Cos(a) > 0f ? 0.05f * Mathf.Cos(a) * Mathf.Cos(a) : 0f), z + Mathf.Cos(a) * deep * Mathf.Sqrt(wide) * fold), V(Mathf.Sin(a), -0.15f, Mathf.Cos(a)).normalized);
        }, 5, 15);
        for (int layer = 0; layer < 3; layer++)
            for (int i = 0; i < 26; i++)
            {
                float across = (i + Mathf.Lerp(R(0.2f, 0.8f), 0.5f, neat)) / 26f * 2f - 1f, a = across * 1.45f, y = 0.021f - layer * 0.007f + 0.05f * across * across;
                Vector3 way = V(Mathf.Sin(a), 0f, Mathf.Cos(a)), root = head.Touch(V(0f, y, 0.03f) + way * 0.5f, -way) - chin, aside = V(-across * 0.042f * Mathf.Lerp(1f, 0.8f, neat), 0f, 0f);
                float length = (0.17f - 0.025f * layer) * (1f - Mathf.Lerp(0.4f, 0.62f, neat) * across * across) * Mathf.Lerp(R(0.65f, 1.15f), 1f, neat) * longer, swing = R(-0.02f, 0.02f) * wild;
                Lock(s, i % 5 == 0 ? three : (i + layer) % 3 == 0 ? two : one, new[]
                {
                    root + way * 0.004f + aside * 0.4f, root + way * 0.02f * wide + V(swing, -length * 0.3f, 0.008f) + aside, root + way * 0.018f * wide + V(-swing * 0.6f, -length * 0.65f, 0.01f) + aside * 1.15f, root + V(-swing, -length, 0.004f) + aside * 1.3f,
                }, way, thick);
            }
        // The moustache parts under his nose and goes around the grin.
        float lies = Pick(k, 0.086f, 0.094f, 0.095f, 0.102f, 0.082f);
        foreach (float side in Sides)
            for (int i = 0; i < 11; i++)
            {
                float from = 0.12f + i * 0.075f, reach = R(0.3f, 0.5f), lift = R(0f, 0.006f);
                Vector3 way = V(side * Mathf.Sin(from + reach / 2f), 0f, Mathf.Cos(from + reach / 2f));
                Lock(s, i % 4 == 0 ? three : i % 2 == 0 ? two : one, Bend(3, t =>
                {
                    float a = from + reach * t;
                    Vector3 to = V(side * Mathf.Sin(a), 0f, Mathf.Cos(a));
                    return head.Touch(V(0f, lies + lift - 0.06f * Mathf.SmoothStep(0f, 1f, (a - 0.72f) / 0.6f), 0.03f) + to * 0.5f, -to) + to * (0.004f + 0.012f * t) - V(0f, lift * t * 2f, 0f) - chin;
                }), way, 0.005f * Mathf.Lerp(1f, 0.8f, neat));
            }
        // Tied with a bit of string, a bone, a coin and a crust. Somebody has taken them out since.
        float kept = k < 3 ? 1f : 0.04f;
        Vector3 At(float x, float y, float z) => k < 3 ? V(x, y * longer, z) : V(x * 0.1f, -0.02f, 0.03f);
        s.Lathe(Rope, At(0.002f, -0.118f, 0.06f), Vector3.up, 9, H(0.026f, -0.007f) * kept, H(0.03f, 0f) * kept, H(0.026f, 0.007f) * kept);
        Lean.Cord(s, Eye.Times(0.7f), 0.0045f * kept, 5, At(-0.046f, -0.062f, 0.088f), At(-0.01f, -0.08f, 0.1f));
        Lean.Slab(s, Card.Times(0.6f), At(0.03f, -0.058f, 0.088f), V(0.011f, 0.007f, 0.007f) * kept, 0.003f * kept, Quaternion.Euler(20f, 30f, 40f));
        s.Lathe(Coin, At(0.016f, -0.098f, 0.088f), V(0.2f, 0.3f, 1f), 8, H(0.011f, 0f) * kept, H(0.011f, 0.0025f) * kept, H(0f, 0.0025f) * kept);
        s.Shade(0, (p, n, c) => c * Mathf.Lerp(k > 2 ? 0.8f : 0.55f, 1.1f, Mathf.PerlinNoise(p.x * 30f + 4f, p.y * 16f)));
        return s;
    }
}
