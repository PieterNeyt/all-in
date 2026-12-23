using UnityEngine;

// Cheap things the autumn forest is full of. One mesh each, drawn hundreds of times.
public static class Nature
{
    static readonly Paint Bark = Paint.Of("#3a2a20", 0.05f), Needles = Paint.Of("#2b3a26", 0.08f), Dead = Paint.Of("#4d443d", 0.05f), Stone = Paint.Of("#66625e", 0.12f), Blade = Paint.Of("#7d6d33", 0.05f);

    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

    static Paint Leaf(string hex) => Paint.Of(hex, 0.1f).With(Pattern.Leaf, hex, 1f);

    // A round tree in full colour. The leaves are lit as if the crown were one soft ball, and the sun shines through them.
    public static GameObject Autumn(string name, string light, string dark, float height, float spread, int leaves, int seed)
    {
        var random = new System.Random(seed);
        float R(float a, float b) => Mathf.Lerp(a, b, (float)random.NextDouble());
        var model = new Model(name);
        var tree = new Sculpt();
        Vector3 crown = V(0f, height * 0.66f, 0f), size = V(spread, height * 0.33f, spread);
        tree.Tube(Bark, new[] { V(0f, -0.5f, 0f), V(R(-0.2f, 0.2f), height * 0.25f, R(-0.2f, 0.2f)), V(R(-0.3f, 0.3f), height * 0.6f, 0f) }, t => height * Mathf.Lerp(0.028f, 0.012f, t), 5);
        for (int i = 0; i < 7; i++) tree.Lathe(Bark, V(0f, height * (0.28f + i * 0.06f), 0f), V(Mathf.Cos(i * 2.2f), 1.1f, Mathf.Sin(i * 2.2f)), 4, new Vector2(height * 0.011f, 0f), new Vector2(height * 0.004f, spread * 1.05f));
        Paint inside = Leaf(dark);
        for (int i = 0; i < 6; i++)
        {
            float angle = i * 1.25f, away = i == 0 ? 0f : 0.48f;
            Vector3 middle = crown + Vector3.Scale(size, V(Mathf.Cos(angle) * away, i == 0 ? 0.25f : R(-0.35f, 0.35f), Mathf.Sin(angle) * away));
            float ball = i == 0 ? 0.68f : R(0.4f, 0.54f);
            tree.Sheet(inside.Times(R(0.6f, 0.8f)), (r, c) =>
            {
                float up = (r - 0.5f) * Mathf.PI, around = c * 2f * Mathf.PI;
                Vector3 outward = V(Mathf.Cos(up) * Mathf.Cos(around), Mathf.Sin(up), Mathf.Cos(up) * Mathf.Sin(around)), point = middle + Vector3.Scale(outward, size) * ball;
                return (point, (point - crown).normalized);
            }, 7, 12);
        }
        float leaf = Mathf.Sqrt(210f / leaves) * 1.15f;
        for (int i = 0; i < leaves; i++)
        {
            float y = 1f - 1.75f * (i + 0.5f) / leaves, around = i * 2.39996f, flat = Mathf.Sqrt(1f - y * y);
            Vector3 outward = V(Mathf.Cos(around) * flat, y, Mathf.Sin(around) * flat);
            float bumps = 0.86f + 0.16f * Mathf.Sin(around * 3f + y * 4f + seed);
            Vector3 at = crown + Vector3.Scale(outward, size) * bumps * R(0.86f, 1.1f);
            // Lighter towards the top, where the light comes from.
            Paint paint = Leaf(random.NextDouble() < 0.7 ? light : dark).Times(Mathf.Lerp(0.72f, 1.2f, (y + 1f) / 2f) * R(0.85f, 1.15f));
            Card(tree, paint, at, (outward + V(R(-0.7f, 0.7f), R(-0.7f, 0.7f), R(-0.7f, 0.7f))).normalized, (outward + Vector3.up * 0.3f).normalized, spread * leaf * R(0.1f, 0.17f), R(0f, 6f));
        }
        model.Part("Tree", null, Vector3.zero, tree);
        return model.Save();
    }

    // A pointed tuft of leaves, visible from both sides.
    static void Card(Sculpt sculpt, Paint paint, Vector3 at, Vector3 facing, Vector3 normal, float size, float turn)
    {
        Vector3 x = Vector3.Cross(facing, Mathf.Abs(facing.y) > 0.9f ? Vector3.right : Vector3.up).normalized, y = Vector3.Cross(facing, x);
        (x, y) = (x * Mathf.Cos(turn) + y * Mathf.Sin(turn), y * Mathf.Cos(turn) - x * Mathf.Sin(turn));
        int first = sculpt.Add(at + x * size, normal, paint);
        sculpt.Add(at + y * size * 0.62f, normal, paint);
        sculpt.Add(at - x * size, normal, paint);
        sculpt.Add(at - y * size * 0.62f, normal, paint);
        sculpt.BothSides(first, first + 1, first + 2);
        sculpt.BothSides(first, first + 2, first + 3);
    }

    public static GameObject Pine(string name, float height, float width, int layers, int seed)
    {
        var random = new System.Random(seed);
        float R(float a, float b) => Mathf.Lerp(a, b, (float)random.NextDouble());
        var model = new Model(name);
        var tree = new Sculpt();
        tree.Lathe(Bark, V(0f, -0.6f, 0f), V(R(-0.03f, 0.03f), 1f, R(-0.03f, 0.03f)), 5, new Vector2(height * 0.024f, 0f), new Vector2(height * 0.012f, height * 0.6f));
        const int points = 7;
        for (int i = 0; i < layers; i++)
        {
            // Every layer is a star that hangs down.
            float t = i / (float)layers, low = height * Mathf.Lerp(0.17f, 0.84f, Mathf.Pow(t, 0.9f)), top = low + height * Mathf.Lerp(0.3f, 0.17f, t), radius = width * Mathf.Lerp(1f, 0.26f, t) * R(0.86f, 1.1f), start = R(0f, 6f);
            Paint paint = Needles.Times(Mathf.Lerp(0.7f, 1.45f, t) * R(0.92f, 1.08f));
            Vector3 middle = V(R(-0.1f, 0.1f), 0f, R(-0.1f, 0.1f)), tip = middle + Vector3.up * top;
            Vector3 Edge(int k)
            {
                float angle = start + k * Mathf.PI / points;
                return middle + V(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * radius * (k % 2 == 0 ? 1f : 0.6f) + Vector3.up * (low + (k % 2 == 0 ? -0.05f * height * (1f - t) : 0.03f * height));
            }
            for (int k = 0; k < points * 2; k++)
            {
                Vector3 a = Edge(k), b = Edge((k + 1) % (points * 2)), normal = Vector3.Cross(b - a, tip - a).normalized;
                if (normal.y < 0f) normal = -normal;
                int first = tree.Add(a, normal, paint.Times(0.8f));
                tree.Add(b, normal, paint.Times(0.8f));
                tree.Add(tip, normal, paint);
                tree.Triangle(first, first + 1, first + 2);
                if (layers < 4) continue;
                first = tree.Add(a, Vector3.down, paint.Times(0.4f));
                tree.Add(b, Vector3.down, paint.Times(0.4f));
                tree.Add(middle + Vector3.up * (low + 0.1f * height), Vector3.down, paint.Times(0.3f));
                tree.Triangle(first, first + 1, first + 2);
            }
        }
        model.Part("Tree", null, Vector3.zero, tree);
        return model.Save();
    }

    // Bare and crooked, with branches like fingers.
    public static GameObject DeadTree()
    {
        var random = new System.Random(5);
        float R(float a, float b) => Mathf.Lerp(a, b, (float)random.NextDouble());
        var model = new Model("Dead tree");
        var tree = new Sculpt();
        void Branch(Vector3 from, Vector3 way, float length, float thick, int depth)
        {
            Vector3 middle = from + way * length * 0.5f + V(R(-0.12f, 0.12f), R(-0.05f, 0.1f), R(-0.12f, 0.12f)) * length, end = middle + (way + V(R(-0.4f, 0.4f), R(-0.1f, 0.4f), R(-0.4f, 0.4f))).normalized * length * 0.5f;
            foreach ((Vector3 a, Vector3 b, float w) in new[] { (from, middle, 1f), (middle, end, 0.72f) })
                tree.Lathe(Dead, a, b - a, 5, new Vector2(thick * w, 0f), new Vector2(thick * w * 0.7f, (b - a).magnitude * 1.03f));
            if (depth == 0) return;
            for (int i = 0; i < 3; i++) Branch(i == 0 ? middle : end, (way * 0.55f + V(R(-1f, 1f), R(0f, 0.7f), R(-1f, 1f))).normalized, length * R(0.5f, 0.68f), thick * 0.5f, depth - 1);
        }
        Branch(V(0f, -0.4f, 0f), V(0.1f, 1f, 0.05f).normalized, 4.6f, 0.3f, 2);
        model.Part("Tree", null, Vector3.zero, tree);
        return model.Save();
    }

    public static GameObject Rock()
    {
        var model = new Model("Rock");
        var rock = new Sculpt();
        new Volume().Ball(V(0f, 0.25f, 0f), V(0.8f, 0.55f, 0.6f)).Ball(V(0.5f, 0.1f, 0.25f), V(0.5f, 0.35f, 0.45f), 0.1f).Cut(V(0.2f, 0.62f, 0f), V(0.3f, 1f, 0.2f)).Cut(V(-0.5f, 0.3f, 0f), V(-1f, 0.5f, 0.3f)).Skin(rock, Stone, 0.27f);
        model.Part("Rock", null, Vector3.zero, rock);
        return model.Save();
    }

    public static GameObject Grass()
    {
        var random = new System.Random(8);
        float R(float a, float b) => Mathf.Lerp(a, b, (float)random.NextDouble());
        var model = new Model("Grass");
        var grass = new Sculpt();
        for (int i = 0; i < 34; i++)
        {
            float angle = R(0f, 6.28f), away = Mathf.Sqrt(R(0f, 1f)) * 0.9f, turn = R(0f, 6.28f), high = R(0.25f, 0.62f);
            Vector3 root = V(Mathf.Cos(angle) * away, -0.08f, Mathf.Sin(angle) * away), across = V(Mathf.Cos(turn), 0f, Mathf.Sin(turn)) * 0.035f, tip = root + V(R(-0.18f, 0.18f), high, R(-0.18f, 0.18f));
            Paint paint = Blade.Times(R(0.75f, 1.2f));
            int first = grass.Add(root - across, Vector3.up, paint.Times(0.55f));
            grass.Add(root + across, Vector3.up, paint.Times(0.55f));
            grass.Add(tip, Vector3.up, paint);
            grass.BothSides(first, first + 1, first + 2);
        }
        model.Part("Grass", null, Vector3.zero, grass);
        return model.Save();
    }

    // Leaves that already fell.
    public static GameObject Litter()
    {
        var random = new System.Random(15);
        float R(float a, float b) => Mathf.Lerp(a, b, (float)random.NextDouble());
        string[] colors = { "#c9641d", "#a93c18", "#d99a2b", "#7d4a20" };
        var model = new Model("Fallen leaves");
        var litter = new Sculpt();
        for (int i = 0; i < 36; i++)
        {
            float angle = R(0f, 6.28f), away = Mathf.Sqrt(R(0f, 1f)) * 1.3f, size = R(0.045f, 0.085f), turn = R(0f, 6.28f);
            Vector3 at = V(Mathf.Cos(angle) * away, R(0.03f, 0.07f), Mathf.Sin(angle) * away), x = V(Mathf.Cos(turn), R(-0.3f, 0.3f), Mathf.Sin(turn)) * size, z = V(-Mathf.Sin(turn), R(-0.2f, 0.2f), Mathf.Cos(turn)) * size * 0.6f;
            Paint paint = Paint.Of(colors[random.Next(colors.Length)], 0.15f).Times(R(0.8f, 1.15f));
            int first = litter.Add(at + x, Vector3.up, paint);
            litter.Add(at + z, Vector3.up, paint);
            litter.Add(at - x, Vector3.up, paint);
            litter.Add(at - z, Vector3.up, paint);
            litter.Triangle(first, first + 1, first + 2);
            litter.Triangle(first, first + 2, first + 3);
        }
        model.Part("Leaves", null, Vector3.zero, litter);
        return model.Save();
    }

    public static GameObject Bird()
    {
        var model = new Model("Crow");
        var bird = new Sculpt();
        Paint black = Paint.Of("#101014", 0.3f);
        bird.Lathe(black, V(0f, 0f, -0.3f), Vector3.forward, 5, new Vector2(0.09f, 0f), new Vector2(0.09f, 0.35f), new Vector2(0f, 0.62f));
        foreach (float side in new[] { -1f, 1f })
        {
            int first = bird.Add(V(0f, 0.03f, -0.18f), Vector3.up, black);
            bird.Add(V(0f, 0.03f, 0.16f), Vector3.up, black);
            bird.Add(V(side * 0.42f, 0.24f, 0.1f), Vector3.up, black);
            bird.Add(V(side * 0.95f, 0.1f, -0.16f), Vector3.up, black);
            bird.BothSides(first, first + 1, first + 2);
            bird.BothSides(first, first + 2, first + 3);
        }
        model.Part("Bird", null, Vector3.zero, bird);
        return model.Save();
    }
}
