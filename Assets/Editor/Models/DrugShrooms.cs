using UnityEngine;
using static Stonework;
using static DrugParts;

// The ones that can be eaten, a model of its own for every TripKind, and the block that the giant grows on.
public static class DrugShrooms
{
    const string BlockName = "Drug chopping block";
    // Higher than anybody steps, and wider than the giant: whoever has eaten it sees it gone and still cannot stand in its place.
    const float BlockWide = 0.27f, BlockHigh = 0.36f;

    // In metres. Neck: the thickness below the cap. Round and Steep: how the cap falls, far = 1 at its edge: (1 - far^Round)^Steep.
    struct Shape
    {
        public Paint Cap, Gills, Stem, Wart;
        public float High, Neck, Wide, Tall, Round, Steep;
        public Vector3 Aim;
        public int Leaves, Warts, Rows, Columns;
        public bool HasCollar, IsRainbow;
    }

    static readonly Paint White = Paint.Of("#ffffff", 0.45f, 0f, 0.3f), WhiteGills = Paint.Of("#ffffff", 0.1f, 0f, 0.8f), Flake = Paint.Of("#b9ae90", 0.12f, 0f, 0.05f);

    // By TripKind: a warty bell, thin blue pointed hats in a tuft, a wide flat red one with flakes, and the giant.
    static readonly Shape[] Shapes =
    {
        new Shape { Cap = Cap, Gills = Gills, Stem = Stem, Wart = Cap.Times(1.5f), High = 0.088f, Neck = 0.0062f, Wide = 0.041f, Tall = 0.031f, Round = 2.2f, Steep = 0.5f, Aim = V(0.16f, 1f, 0.1f), Leaves = 26, Warts = 9, Rows = 9, Columns = 23, HasCollar = true },
        new Shape { Cap = Paint.Of("#2f4c94", 0.5f, 0f, 0.14f), Gills = Paint.Of("#6b90e0", 0.1f, 0f, 0.7f), Stem = Paint.Of("#6f7890", 0.2f, 0f, 0.08f), High = 0.105f, Neck = 0.0034f, Wide = 0.021f, Tall = 0.04f, Round = 1.5f, Steep = 0.8f, Aim = V(-0.08f, 1f, 0.12f), Leaves = 14, Rows = 8, Columns = 17 },
        new Shape { Cap = Paint.Of("#941d13", 0.5f, 0f, 0.1f), Gills = Paint.Of("#c99a7c", 0.1f, 0f, 0.35f), Stem = Paint.Of("#a59b80", 0.15f, 0f, 0.05f), Wart = Flake, High = 0.075f, Neck = 0.0085f, Wide = 0.054f, Tall = 0.02f, Round = 3f, Steep = 0.5f, Aim = V(-0.1f, 1f, -0.06f), Leaves = 30, Warts = 17, Rows = 9, Columns = 25, HasCollar = true },
        new Shape { Cap = White, Gills = WhiteGills, Stem = Paint.Of("#a59f92", 0.2f, 0f, 0.1f), Wart = Flake.Times(1.2f), High = 0.31f, Neck = 0.036f, Wide = 0.225f, Tall = 0.15f, Round = 2.2f, Steep = 0.55f, Aim = V(0.07f, 1f, 0.05f), Leaves = 54, Warts = 24, Rows = 17, Columns = 41, HasCollar = true, IsRainbow = true },
    };

    public static string NameOf(TripKind kind) => "Shroom " + kind;

    public static GameObject One(TripKind kind)
    {
        Shape shape = Shapes[(int)kind];
        var model = new Model(NameOf(kind));
        Sculpt stem = new Sculpt(), cap = new Sculpt(), roots = new Sculpt();
        Grow(stem, cap, shape, Vector3.zero, 1f, 0f);
        if (kind == TripKind.Blue)
        {
            Grow(stem, cap, shape, V(0.017f, 0f, 0.006f), 0.72f, 130f);
            Grow(stem, cap, shape, V(-0.012f, 0f, 0.015f), 0.55f, 250f);
        }
        float wide = shape.Neck * 4f;
        for (int i = 0; i < 6; i++) Lean.Cord(roots, Thread, new[] { V(0f, wide * 0.16f, 0f), Quaternion.Euler(0f, i * 61f, 0f) * V(wide * 0.52f, wide * 0.08f, wide * 0.08f), Quaternion.Euler(0f, i * 61f, 0f) * V(wide * 0.97f, -wide * 0.04f, wide * 0.24f * (i % 2)) }, t => wide * 0.065f * (1f - 0.8f * t), 3);
        model.Part("Stem", null, Vector3.zero, stem);
        model.Part("Cap", null, Vector3.zero, cap);
        model.Part("Roots", null, Vector3.zero, roots);
        return model.Save();
    }

    static void Grow(Sculpt stem, Sculpt cap, Shape shape, Vector3 foot, float size, float turn)
    {
        float high = shape.High * size, thick = shape.Neck * size, wide = shape.Wide * size, tall = shape.Tall * size;
        Vector3 aim = Quaternion.Euler(0f, turn, 0f) * shape.Aim.normalized, neck = foot + V(aim.x, 0f, aim.z) * high * 0.4f + V(0f, high, 0f), x = Vector3.Cross(aim, Vector3.forward).normalized, z = Vector3.Cross(x, aim);
        Vector3 On(float a, float far, float up) => neck + (x * Mathf.Cos(a) + z * Mathf.Sin(a)) * far + aim * up;
        float Top(float far) => tall * (0.05f + 0.95f * Mathf.Pow(Mathf.Max(0f, 1f - Mathf.Pow(Mathf.Max(0f, far), shape.Round)), shape.Steep));

        Lean.Cord(stem, shape.Stem, new[] { foot - V(0f, high * 0.045f, 0f), foot + V(-thick * 0.3f, high * 0.11f, 0f), foot + V(-thick * 0.6f, high * 0.4f, -thick * 0.15f), Vector3.Lerp(foot, neck, 0.74f), neck + aim * tall * 0.4f }, t => thick * new[] { 1.45f, 2f, 1.25f, 1.06f, 1f }[Mathf.RoundToInt(t * 4f)], shape.IsRainbow ? 20 : 10);
        // A torn collar.
        if (shape.HasCollar)
        {
            Vector3 at = Vector3.Lerp(foot, neck, 0.76f);
            HallFurniture.Soft(stem, shape.Stem.Times(1.15f), 3, 15, (r, c) => { float a = (1f - c) * 2f * Mathf.PI, far = thick * Mathf.Lerp(1.05f, 2.6f, r); return at + V(Mathf.Cos(a) * far, -r * r * high * (0.13f + 0.045f * Mathf.Sin(a * 5f)), Mathf.Sin(a) * far); }, (r, c) => 1f - 0.2f * r);
        }

        cap.Lathe(shape.Gills.Times(0.45f), neck, aim, shape.Columns - 1, H(thick, tall * 0.55f), H(wide * 0.97f, tall * 0.05f));
        int first = cap.Count;
        for (int i = 0; i < shape.Leaves; i++)
        {
            float a = i * 2f * Mathf.PI / shape.Leaves, half = 0.8f / shape.Leaves;
            Vector3 side = On(a + Mathf.PI / 2f, 1f, 0f) - neck;
            foreach (float way in Sides) Flat(cap, shape.Gills, side * way - aim * 0.4f, On(a + way * half, thick * 1.1f, tall * 0.53f), On(a, thick * 1.3f, tall * 0.2f), On(a, wide * 0.7f, 0f), On(a + way * half, wide * 0.95f, tall * 0.06f));
        }
        if (shape.IsRainbow) cap.Shade(first, (p, n, color) => Rainbow(Mathf.Atan2(Vector3.Dot(p - neck, z), Vector3.Dot(p - neck, x)) / (2f * Mathf.PI) + 1f, color.r));

        // It is not round: it wells up and hangs over on one side.
        first = cap.Count;
        HallFurniture.Soft(cap, shape.Cap, shape.Rows, shape.Columns, (r, c) =>
        {
            float a = c * 2f * Mathf.PI, far = 1f - r, wave = 1f + (0.05f * Mathf.Sin(a * 3f) + 0.03f * Mathf.Sin(a * 7f)) * far;
            return On(a, wide * (far * wave + 0.01f), Top(far));
        }, (r, c) => Mathf.Lerp(1.15f, 0.62f, Mathf.Exp(-(1f - r) * (1f - r) * 7f)));
        // Red at the edge and violet at the top, in bands that wander.
        if (shape.IsRainbow) cap.Shade(first, (p, n, color) => Rainbow(0.8f * (1f - Vector3.ProjectOnPlane(p - neck, aim).magnitude / (wide * 1.08f)) + 0.09f * (Field(p, 0.09f, 227) - 0.5f), color.r));
        for (int i = 0; i < shape.Warts; i++)
        {
            float a = i * 2.4f, far = 0.82f - 0.72f * Own(V(i, 0f, 0f), 226), big = wide * (0.7f + 0.6f * Own(V(i, 1f, 0f), 226));
            Egg(cap, shape.Wart, On(a, wide * far, Top(far)), V(0.085f, 0.046f, 0.078f) * big, Quaternion.FromToRotation(Vector3.up, aim), 3, 6);
        }
    }

    static Color Rainbow(float hue, float light) => Color.HSVToRGB(Mathf.Repeat(hue, 1f), 0.82f, 0.62f).linear * light;

    // ---- What the giant grows on

    public static readonly Vector3 OnBlock = V(0f, BlockHigh, 0f);
    public static RoomPlan.Piece Block(Vector3 at, float turn) => Piece(BlockName, at, turn, new[] { Solid("Chopping block", -0.25f, 0.25f, 0f, BlockHigh, -0.25f, 0.25f) });

    // A slice of a trunk that he split wood on, in a ring of small ones that nobody planted.
    public static GameObject BlockModel()
    {
        Seed(52);
        var model = new Model(BlockName);
        var s = new Sculpt();
        Paint bark = Paint.Of("#1f1812", 0.06f).With(Pattern.Wood, "#0a0705", 2.5f), wet = Wood.Times(1.25f);
        HallFurniture.Soft(s, bark, 6, 33, (r, c) =>
        {
            float a = c * 2f * Mathf.PI, far = BlockWide * (1f + 0.16f * Mathf.Pow(1f - r, 3f) + 0.035f * Mathf.Sin(a * 5f) + 0.02f * Mathf.Sin(a * 11f));
            return V(Mathf.Cos(a) * far, r * BlockHigh, Mathf.Sin(a) * far);
        }, (r, c) => Mathf.Lerp(0.55f, 1f, r));
        HallFurniture.Soft(s, wet, 7, 33, (r, c) =>
        {
            float a = c * 2f * Mathf.PI, far = (1f - r) * BlockWide * (1f + 0.035f * Mathf.Sin(a * 5f) + 0.02f * Mathf.Sin(a * 11f)) + 0.001f;
            return V(Mathf.Cos(a) * far, BlockHigh, Mathf.Sin(a) * far);
        }, (r, c) => Mathf.RoundToInt(r * 6f) % 2 == 0 ? 0.7f : 1f);
        // Where the axe went in.
        for (int i = 0; i < 5; i++)
        {
            float a = i * 1.3f + 0.4f;
            Vector3 at = V(Mathf.Cos(a) * 0.19f, BlockHigh + 0.0015f, Mathf.Sin(a) * 0.19f), way = V(Mathf.Cos(a * 2.1f), 0f, Mathf.Sin(a * 2.1f)) * 0.045f;
            Lean.Stroke(s, Dark, at - way, at + way, Vector3.up, 0.0025f);
        }
        model.Part("Block", null, Vector3.zero, s);

        var growth = new Sculpt();
        var ground = new WallFace(Vector3.zero, Vector3.right, Vector3.forward, Vector3.up);
        Threads(growth, ground, 0f, 0f, 0.0125f, 13, 0.95f, 0f, 360f, 7);
        Threads(growth, ground, 0f, 0f, BlockHigh + 0.001f, 9, 0.25f, 0f, 360f, 8);
        for (int i = 0; i < 15; i++)
        {
            float a = i * 2f * Mathf.PI / 15f, far = 0.5f + 0.07f * Own(V(i, 0f, 0f), 228), size = 0.6f + 0.6f * Own(V(i, 1f, 0f), 228);
            Mushroom(growth, V(Mathf.Cos(a) * far, 0f, Mathf.Sin(a) * far), V(0.3f * Mathf.Cos(a), 1f, 0.3f * Mathf.Sin(a)), 0.07f * size, 0.022f * size, 660 + i, 8);
        }
        model.Part("Growth", null, Vector3.zero, growth);
        return model.Save();
    }
}
