using System.Linq;
using UnityEditor;
using UnityEngine;
using static LootModels;
using Real = ShopReal;

// The compass that Gerald sells: brass, with its lid open and a needle made out of a bone. Lies on its origin with its face up; the lid and the ring are at +z, which is ahead.
// CompassLook turns the needle.
public static class CompassModel
{
    // Metres. High enough for the needle to stand clear of the marks.
    const float Radius = 0.044f, Floor = 0.0125f, Pivot = 0.0172f;

    static readonly Paint
        Brass = Paint.Of("#a07c3a", 0.5f, 0.45f).With(Pattern.Metal, "#3c3118", 10f), Bright = Paint.Of("#c49a4c", 0.62f, 0.5f).With(Pattern.Metal, "#5c481f", 9f), Dark = Paint.Of("#2a2013", 0.3f, 0.3f),
        Enamel = Paint.Of("#0d1210", 0.55f), Mark = Paint.Of("#cdbb8c", 0.2f, 0f, 0.32f), Faint = Paint.Of("#6f6446", 0.2f, 0f, 0.12f), Star = Paint.Of("#5b0f10", 0.3f, 0f, 0.1f), StarDark = Paint.Of("#2c0809", 0.3f, 0f, 0.06f),
        Bone = Paint.Of("#e2d6b4", 0.35f, 0f, 0.42f), Marrow = Paint.Of("#8a7650", 0.2f, 0f, 0.12f), Blood = Paint.Of("#a80f10", 0.75f, 0f, 0.6f), Cord = Paint.Of("#4a1512", 0.2f);
    static readonly Color Verdigris = Paint.Of("#3f6a55").Color, Dirt = Paint.Of("#1a120a").Color;

    static Vector3 On(float degrees, float far, float high) => V(Mathf.Sin(degrees * Mathf.Deg2Rad) * far, high, Mathf.Cos(degrees * Mathf.Deg2Rad) * far);

    public static GameObject Make()
    {
        var model = new Model(Goods.Of(Good.Compass).Name);
        Part(model, "Case", Vector3.zero, Case());
        Transform needle = Part(model, "Needle", Vector3.up * Pivot, Needle());
        model.Root.AddComponent<CompassLook>().Needle = needle;
        return model.Save();
    }

    // As fine as ShopReal.One, for something held right before the eyes.
    static Transform Part(Model model, string name, Vector3 place, Sculpt s)
    {
        const float worth = 4f;
        Sculpt.Lighten(worth, s);
        Transform joint = model.Living(name, null, s, s);
        joint.localPosition = place;
        Mesh mesh = joint.GetComponent<MeshFilter>().sharedMesh;
        MeshUtility.Optimize(mesh);
        Slim.Levels(mesh, 2f);
        EditorUtility.SetDirty(mesh);
        return joint;
    }

    static Sculpt Case()
    {
        var s = new Sculpt();
        Real.Turn(s, Brass, Vector3.zero, Vector3.up, 60, new[] { P(0f, 0.0004f), P(0.031f, 0f), P(0.035f, 0.0012f), P(0.0405f, 0.0042f), P(Radius, 0.0085f), P(Radius, 0.0155f), P(0.0452f, 0.0168f), P(0.0452f, 0.0184f), P(0.0436f, 0.0196f), P(0.0412f, 0.0196f), P(0.0402f, 0.0186f), P(0.0398f, Floor) }, 0.0009f, 0.004f,
            // Milled around the edge, for the thumb.
            (y, a) => y > 0.0095f && y < 0.0148f ? 0.0005f * Mathf.Sin(a * 60f) : 0f);
        Grime(s, 0);
        Dial(s);
        Lid(s);
        // The crown with its ring, at the side of the thumb.
        int from = s.Count;
        Vector3 way = On(-128f, 1f, 0f);
        Real.Turn(s, Bright, way * (Radius - 0.001f) + Vector3.up * 0.0118f, way, 24, new[] { P(0f, 0f), P(0.0036f, 0f), P(0.0036f, 0.003f), P(0.0052f, 0.0036f), P(0.0052f, 0.0085f), P(0.0035f, 0.0104f), P(0f, 0.0107f) }, 0.0006f, 0.003f, (y, a) => y > 0.004f && y < 0.0082f ? 0.00035f * Mathf.Sin(a * 12f) : 0f);
        Vector3 ring = way * (Radius + 0.0175f) + Vector3.up * 0.0118f;
        Ironwork.Hoop(s, Brass, ring, Vector3.Cross(way, Vector3.up).normalized * 0.35f + Vector3.up, 0.0088f, 0.0012f, 30, 8);
        Grime(s, from);
        // What is left of the cord it was torn off by.
        Real.Rope(s, Cord, Real.Curve(26, ring + way * 0.0085f + V(0f, 0.0016f, 0f), ring + way * 0.012f + V(0.001f, -0.001f, 0f), ring + way * 0.02f + V(0.006f, -0.0085f, 0.002f), ring + way * 0.026f + V(0.014f, -0.0095f, 0.003f), ring + way * 0.027f + V(0.024f, -0.0093f, -0.003f)), 0.0011f, 12f, 8);
        return s;
    }

    // Green where it stays wet and dark where no thumb comes.
    static void Grime(Sculpt s, int from) => s.Shade(from, (p, n, c) =>
        Real.Mix(Real.Mix(c, Verdigris, 0.55f * Real.Step(0.6f, 0.78f, Patches(p, 130f))), Dirt, 0.55f * Real.Step(0.55f, 0.8f, Patches(p + V(2f, 5f, 1f), 60f)) + 0.35f * Real.Step(0.2f, -0.6f, n.y)));

    static void Dial(Sculpt s)
    {
        int from = s.Count;
        s.Sheet(Enamel, (r, c) => (On(c * 360f, r * 0.0402f, Floor + 0.0005f * (1f - r * r)), Vector3.up), 8, 61);
        s.Shade(from, (p, n, c) => c * (0.7f + 0.8f * Patches(p, 80f)));
        float High(float far) => Floor + 0.0005f * (1f - far * far / 0.0016f) + 0.0002f;
        void Line(Paint paint, float turn, float near, float far, float wide) => Stroke(s, paint, On(turn, near, High(near)), On(turn, far, High(far)), Vector3.up, wide);
        void Band(Paint paint, float near, float far) => s.Sheet(paint, (r, c) => { float at = Mathf.Lerp(near, far, r); return (On(c * 360f, at, High(at)), Vector3.up); }, 2, 73);
        Band(Mark, 0.0378f, 0.0384f);
        Band(Faint, 0.0305f, 0.0308f);
        for (int i = 0; i < 72; i++) Line(i % 6 == 0 ? Mark : Faint, i * 5f, i % 6 == 0 ? 0.0318f : 0.0348f, 0.0374f, i % 18 == 0 ? 0.0011f : i % 6 == 0 ? 0.0007f : 0.0003f);
        // A star of eight points, every point half light and half dark.
        for (int i = 0; i < 8; i++)
        {
            int k = i < 4 ? i * 2 + 1 : (i - 4) * 2;
            float turn = k * 45f, far = k % 2 == 0 ? 0.0285f : 0.0195f, high = Floor + (k % 2 == 0 ? 0.0009f : 0.0007f);
            foreach (float side in new[] { -1f, 1f })
            {
                int a = s.Add(On(0f, 0f, high), Vector3.up, side < 0f ? Star : StarDark), b = s.Add(On(turn, far, high), Vector3.up, side < 0f ? Star : StarDark), c = s.Add(On(turn + side * 22.5f, 0.0072f, high), Vector3.up, side < 0f ? Star : StarDark);
                s.Triangle(a, b, c);
            }
        }
        // The pin it turns on.
        Real.Turn(s, Bright, V(0f, Floor, 0f), Vector3.up, 20, new[] { P(0.0042f, 0f), P(0.0036f, 0.0016f), P(0.0012f, 0.0024f), P(0.0008f, 0.0058f) }, 0.0004f, 0.002f);
        // How one of the last owners closed it: a crack in the enamel.
        Vector3[] crack = { On(63f, 0.037f, 0f), On(70f, 0.031f, 0f), On(66f, 0.026f, 0f), On(78f, 0.021f, 0f), On(74f, 0.015f, 0f) };
        for (int i = 1; i < crack.Length; i++) Stroke(s, Faint, crack[i - 1] + Vector3.up * (High(0.03f) + 0.0001f), crack[i] + Vector3.up * (High(0.02f) + 0.0001f), Vector3.up, 0.00022f);
    }

    // On its hinge at the far side, open past upright. On the inside somebody kept count.
    static void Lid(Sculpt s)
    {
        int from = s.Count;
        Real.Turn(s, Brass, Vector3.zero, Vector3.up, 60, new[] { P(0f, 0.0048f), P(0.02f, 0.0043f), P(0.033f, 0.0028f), P(0.0415f, 0.0004f), P(0.0436f, -0.0008f), P(0.0448f, 0f), P(0.0432f, 0.0015f), P(0.034f, 0.004f), P(0.02f, 0.0055f), P(0f, 0.006f) }, 0.0006f, 0.004f);
        Grime(s, from);
        // Four strokes and a line through three of them.
        for (int i = 0; i < 4; i++)
        {
            float x = -0.0105f + i * 0.007f;
            Stroke(s, Dark, V(x - 0.0008f, 0.0041f, -0.0095f), V(x + 0.0011f, 0.0041f, 0.0095f), Vector3.down, 0.00055f);
        }
        Stroke(s, Dark, V(-0.0145f, 0.004f, -0.006f), V(0.0072f, 0.004f, 0.0065f), Vector3.down, 0.0005f);
        // The hinge is at its edge, not in its middle.
        Quaternion open = Quaternion.Euler(112f, 0f, 0f);
        s.Move(from, V(0f, 0.0198f, Radius + 0.001f) + open * Vector3.back * Radius, open, 1f);
        int hinge = s.Count;
        for (int i = -1; i <= 1; i++) Real.Turn(s, Bright, V(i * 0.0062f - 0.0028f, 0.0192f, Radius + 0.0022f), Vector3.right, 16, new[] { P(0f, 0f), P(0.0021f, 0f), P(0.0021f, 0.0056f), P(0f, 0.0056f) }, 0.0004f, 0.003f);
        Grime(s, hinge);
    }

    // A finger bone, cut thin and dipped in red at the end that counts.
    static Sculpt Needle()
    {
        var s = new Sculpt();
        // Half as wide at every place along it: a round tail, a thin waist, a head like a spear.
        (float z, float wide)[] shape = { (-0.0265f, 0.0008f), (-0.0252f, 0.003f), (-0.0225f, 0.0038f), (-0.0195f, 0.0028f), (-0.0165f, 0.0017f), (-0.006f, 0.0019f), (-0.0035f, 0.0042f), (0f, 0.0052f), (0.0035f, 0.0042f), (0.006f, 0.0019f), (0.0145f, 0.0017f), (0.0165f, 0.0024f), (0.0178f, 0.0068f), (0.0195f, 0.0064f), (0.0265f, 0.0032f), (0.0335f, 0.0003f) };
        int from = s.Count;
        float Wide(float z)
        {
            int i = System.Array.FindLastIndex(shape, shape.Length - 2, p => p.z <= z);
            i = Mathf.Max(0, i);
            return Mathf.Lerp(shape[i].wide, shape[i + 1].wide, Mathf.InverseLerp(shape[i].z, shape[i + 1].z, z));
        }
        float[] along = shape.SelectMany((p, i) => i == shape.Length - 1 ? new[] { p.z } : new[] { p.z, Mathf.Lerp(p.z, shape[i + 1].z, 0.5f) }).ToArray();
        // A ridge along the middle catches the light.
        s.Sheet(Bone, (r, c) =>
        {
            float z = along[Mathf.RoundToInt(r * (along.Length - 1))], a = c * 2f * Mathf.PI, x = Mathf.Cos(a), y = Mathf.Sin(a), wide = Wide(z);
            return (V(x * wide, (y > 0f ? 0.0011f : 0.0004f) * y, z), V(x * 0.55f, y, 0f).normalized);
        }, along.Length, 13);
        s.Shade(from, (p, n, c) => Real.Mix(c, Marrow.Color, 0.7f * Real.Step(0.55f, 0.8f, Patches(p, 260f)) + 0.6f * Real.Step(0.0165f, 0.012f, Mathf.Abs(p.z + 0.0225f) + 0.0125f)));
        int tip = s.Count;
        s.Sheet(Blood, (r, c) =>
        {
            float a = c * 2f * Mathf.PI, x = Mathf.Cos(a), y = Mathf.Sin(a);
            // The red ran back along the bone, not everywhere as far.
            float z = Mathf.Lerp(0.0125f + 0.0018f * Mathf.Sin(a * 2f + 1f), 0.0338f, r), wide = Wide(Mathf.Min(z, 0.0335f)) + 0.0002f;
            return (V(x * wide, (y > 0f ? 0.0014f : 0.0005f) * y, z), V(x * 0.55f, y, 0f).normalized);
        }, 30, 13);
        s.Shade(tip, (p, n, c) => c * (0.75f + 0.5f * Patches(p, 170f)));
        Real.Turn(s, Bright, V(0f, 0.0006f, 0f), Vector3.up, 20, new[] { P(0.0032f, 0f), P(0.003f, 0.0011f), P(0.0016f, 0.0021f), P(0f, 0.0024f) }, 0.0003f, 0.002f);
        return s;
    }
}
