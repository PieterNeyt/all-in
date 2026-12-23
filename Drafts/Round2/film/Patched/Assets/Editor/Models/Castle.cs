using System.Collections.Generic;
using UnityEngine;

// The bargain of the year. The front looks along -z. Thin necks, heavy hats, and little towers that hang in the air.
public static partial class Castle
{
    public static readonly Paint Stone = Paint.Of("#7d7580", 0.12f).With(Pattern.Masonry, "#3a3540", 1.05f), Pale = Paint.Of("#9a9196", 0.12f).With(Pattern.Masonry, "#4a444c", 0.8f), Dark = Paint.Of("#544e5a", 0.12f).With(Pattern.Masonry, "#26222b", 1.3f), Roof = Paint.Of("#2c4a4a", 0.35f).With(Pattern.Tiles, "#101d20", 1.7f), Wood = Paint.Of("#4a2c1a", 0.2f), Iron = Paint.Of("#1c1b20", 0.5f, 0.6f),
        Light = Paint.Of("#ff8a24", 0.4f, 0f, 3.4f), Unlit = Paint.Of("#1c222c", 0.8f), Gold = Paint.Of("#c08a2c", 0.7f, 0.9f);

    static readonly float[] Sides = { -1f, 1f };
    static System.Random random;

    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
    static Vector2 H(float x, float z) => new Vector2(x, z);
    static float R(float a, float b) => Mathf.Lerp(a, b, (float)random.NextDouble());

    public static GameObject Build()
    {
        random = new System.Random(12);
        var model = new Model("Castle");
        model.Part("Keep", null, Vector3.zero, Keep());
        model.Part("Entrance", null, Vector3.zero, Entrance());
        model.Part("Wings", null, Vector3.zero, Wings());

        // As in the drawing: one arm to the left, the great tower in the middle, two stacked to the right.
        var great = new Sculpt();
        Tower(great, V(-2.5f, 33f, 1f), V(-3.6f, 71f, 1f), 4.1f, 6.4f, 5f, 9.6f, 25f, 7);
        model.Part("Great tower", null, Vector3.zero, great);

        var left = new Sculpt();
        Arm(left, V(-12f, 34f, -2f), V(-24f, 34f, -2f), 9f);
        Tower(left, V(-24f, 31f, -2f), V(-24.8f, 49f, -2f), 2.8f, 4.3f, 3.6f, 6.8f, 14f, 4);
        Root(left, V(-24f, 31f, -2f), 3.2f, 7f);
        model.Part("Left tower", null, Vector3.zero, left);

        var right = new Sculpt();
        Arm(right, V(12f, 39f, -1f), V(20f, 39f, -1f), 7f);
        Tower(right, V(20f, 36f, -1f), V(21.2f, 56f, -1f), 2.4f, 3.7f, 3f, 5.6f, 12f, 4);
        Root(right, V(20f, 36f, -1f), 2.7f, 6f);
        Arm(right, V(21f, 52f, -1f), V(28f, 53f, -1f), 4f);
        Tower(right, V(28f, 50f, -1f), V(29.4f, 65f, -1f), 1.5f, 2.4f, 2.2f, 3.9f, 9f, 3);
        Root(right, V(28f, 50f, -1f), 1.7f, 4f);
        model.Part("Right towers", null, Vector3.zero, right);

        model.Part("Wall", null, Vector3.zero, Wall());
        foreach (float side in Sides)
        {
            model.Part(side < 0f ? "Door L" : "Door R", null, V(side * 2.02f, 3f, -13.66f), Door(side), Quaternion.Euler(0f, side < 0f ? -28f : 8f, 0f));
            model.Part(side < 0f ? "Gate L" : "Gate R", null, V(side * 3.3f, 0f, -44f), Gate(side), Quaternion.Euler(0f, side * -72f, 0f));
        }
        Dress(model);
        return model.Save();
    }

    // A pointed window. Smaller the higher you go, so the towers look even taller.
    public static void Window(Sculpt s, Vector3 at, Vector3 outward, float width, float height, bool isLit)
    {
        Quaternion turn = Quaternion.LookRotation(outward);
        void Arch(Paint paint, float w, float h, float thick)
        {
            Vector3 foot = at - Vector3.up * (h - height) * 0.35f;
            s.Prism(paint, foot, H(w / 2f, thick), foot + Vector3.up * h * 0.72f, H(w / 2f, thick), turn);
            s.Prism(paint, foot + Vector3.up * h * 0.72f, H(w / 2f, thick), foot + Vector3.up * h, H(0.02f, thick), turn);
        }
        Arch(Dark, width * 1.45f, height * 1.2f, 0.1f);
        Arch(isLit ? Light.Times(R(0.55f, 1.15f)) : Unlit, width, height, 0.16f);
        s.Prism(Dark, at, H(width * 0.05f, 0.19f), at + Vector3.up * height * 0.95f, H(width * 0.05f, 0.19f), turn);
        s.Prism(Pale, at - Vector3.up * 0.18f, H(width * 0.8f, 0.3f), at, H(width * 0.75f, 0.26f), turn);
    }

    static void Tower(Sculpt s, Vector3 foot, Vector3 top, float radius, float crown, float crownHeight, float brim, float roofHeight, int floors)
    {
        Vector3 axis = (top - foot).normalized;
        float length = (top - foot).magnitude, rim = length + crownHeight;
        s.Lathe(Stone, foot, axis, 28, H(radius * 1.12f, 0f), H(radius, length * 0.12f), H(radius * 0.86f, length * 0.84f));
        s.Lathe(Pale, foot, axis, 28, H(radius * 0.86f, length * 0.84f), H(crown, length));
        s.Lathe(Stone, foot, axis, 28, H(crown, length), H(crown * 1.02f, rim));
        s.Lathe(Pale, foot, axis, 28, H(crown, length), H(crown * 1.08f, length + 0.15f), H(crown * 1.08f, length + 0.5f), H(crown, length + 0.6f));
        // A witch hat, far too large.
        s.Lathe(Dark, foot, axis, 28, H(crown * 0.9f, rim - 0.1f), H(brim, rim - 0.9f));
        var tiles = new List<Vector2>();
        const int rows = 9;
        float Hat(float t) => brim * Mathf.Lerp(1f - t, Mathf.Pow(1f - t, 2f), 0.55f);
        for (int i = 0; i < rows; i++)
        {
            float from = i / (float)rows, to = (i + 1f) / rows, up = rim - 0.9f, high = roofHeight + 0.9f;
            tiles.Add(H(Hat(from) + brim * 0.035f, up + from * high));
            tiles.Add(H(Hat(to) + (i < rows - 1 ? brim * 0.012f : 0.02f), up + to * high));
        }
        s.Lathe(Roof, foot, axis, 28, tiles.ToArray());
        s.Lathe(Gold, foot, axis, 6, H(0.1f, rim + roofHeight * 0.96f), H(0.06f, rim + roofHeight * 1.12f), H(0f, rim + roofHeight * 1.2f));

        Vector3 Out(float angle) => V(Mathf.Sin(angle), 0f, -Mathf.Cos(angle));
        // Stone brackets carry the head, loose blocks catch the light.
        for (int i = 0; i < 14; i++)
        {
            Vector3 outward = Out(i * 2f * Mathf.PI / 14f);
            s.Prism(Dark, foot + axis * length * 0.86f + outward * radius * 0.86f, H(crown * 0.06f, crown * 0.05f), foot + axis * length + outward * crown * 0.97f, H(crown * 0.06f, crown * 0.13f), Quaternion.LookRotation(outward));
        }
        for (int i = 0; i < Mathf.RoundToInt(length * radius * 0.2f); i++)
        {
            float t = R(0.05f, 0.8f);
            Vector3 outward = Out(R(-1.7f, 1.7f)), at = foot + axis * length * t + outward * (radius * Mathf.Lerp(1f, 0.87f, t) - 0.14f);
            s.Prism(random.NextDouble() < 0.5 ? Pale : Dark, at, H(R(0.25f, 0.55f), 0.22f), at + axis * R(0.25f, 0.5f), H(R(0.25f, 0.55f), 0.22f), Quaternion.LookRotation(outward));
        }
        int around = Mathf.RoundToInt(crown * 2f);
        for (int i = 0; i < around; i++)
        {
            Vector3 outward = Out(i * 2f * Mathf.PI / around + 0.2f);
            Window(s, foot + axis * (length + crownHeight * 0.28f) + outward * crown * 0.99f, outward, crown * 0.17f, crownHeight * 0.48f, random.NextDouble() < 0.75);
        }
        for (int i = 0; i < floors; i++)
        {
            // A winding stair behind the wall.
            float share = (i + 0.6f) / (floors + 0.3f) * 0.8f;
            Vector3 outward = Out(-1.1f + i * 0.62f);
            Window(s, foot + axis * length * share + outward * radius * Mathf.Lerp(1f, 0.87f, share), outward, Mathf.Lerp(0.95f, 0.5f, share) * radius / 4.1f + 0.15f, Mathf.Lerp(2.6f, 1.5f, share) * radius / 4.1f + 0.4f, random.NextDouble() < 0.6);
        }
    }

    // What hangs under a tower that stands on nothing.
    static void Root(Sculpt s, Vector3 at, float radius, float depth) =>
        s.Lathe(Dark, at - Vector3.up * depth, Vector3.up, 12, H(0.05f, 0f), H(radius * 0.4f, depth * 0.35f), H(radius * 0.6f, depth * 0.4f), H(radius * 0.75f, depth * 0.75f), H(radius * 1.15f, depth * 0.85f), H(radius * 1.15f, depth));

    static void Arm(Sculpt s, Vector3 from, Vector3 to, float brace)
    {
        Vector3 across = (to - from).normalized, middle = (from + to) / 2f;
        float half = (to - from).magnitude / 2f;
        Quaternion turn = Quaternion.FromToRotation(Vector3.right, across);
        s.Prism(Stone, middle - Vector3.up * 1.2f, H(half, 1.3f), middle + Vector3.up * 1.5f, H(half, 1.3f), turn);
        s.Prism(Roof, middle + Vector3.up * 1.5f, H(half, 1.9f), middle + Vector3.up * 3.8f, H(half, 0.05f), turn);
        s.Beam(Dark, from - Vector3.up * brace, Vector3.Lerp(from, to, 0.8f) - Vector3.up, 0.5f, 0.7f);
        for (int i = 1; i < 4; i++) Window(s, Vector3.Lerp(from, to, i / 4.4f) - Vector3.up * 0.6f + Vector3.back * 1.3f, Vector3.back, 0.5f, 1.2f, true);
    }

    static void Teeth(Sculpt s, Vector3 from, Vector3 to, float size)
    {
        Vector3 along = to - from;
        int count = Mathf.Max(2, Mathf.RoundToInt(along.magnitude / (size * 1.9f)));
        Quaternion turn = Quaternion.LookRotation(Vector3.Cross(along, Vector3.up).normalized);
        for (int i = 0; i <= count; i++)
        {
            Vector3 at = Vector3.Lerp(from, to, i / (float)count);
            s.Prism(i % 3 == 0 ? Pale : Stone, at, H(size / 2f, size * 0.35f), at + Vector3.up * size * R(1f, 1.35f), H(size / 2f, size * 0.35f), turn);
        }
    }

    // Loose blocks that catch the light: without them nobody sees how large a wall is.
    static void Blocks(Sculpt s, int count, float halfWidth, float low, float high, float z, float lean)
    {
        for (int i = 0; i < count; i++)
        {
            float y = R(low, high), w = R(0.35f, 0.8f);
            Vector3 at = V(R(-halfWidth, halfWidth), y, z + lean * (y - low));
            s.Prism(random.NextDouble() < 0.5 ? Pale : Stone.Times(0.8f), at, H(w, 0.09f), at + Vector3.up * R(0.35f, 0.6f), H(w, 0.09f));
        }
    }

    // Only the outside, with a hole behind the front door: the hall stands inside.
    static void Shell(Sculpt s)
    {
        void Face(float left, float right, float low, float high, float side)
        {
            Vector3 At(float across, float y)
            {
                float up = (y - 3f) / 31f, wide = Mathf.Lerp(13f, 11.6f, up), deep = Mathf.Lerp(10f, 8.8f, up);
                return side == 0f ? V(Mathf.Abs(across) > 12.9f ? Mathf.Sign(across) * wide : across, y, -deep) : V(side * wide, y, across * deep);
            }
            Vector3 normal = side == 0f ? V(0f, 0.0387f, -1f).normalized : V(side, 0.045f, 0f).normalized;
            s.Sheet(Stone, (row, column) => (At(Mathf.Lerp(left, right, column), Mathf.Lerp(low, high, row)), normal), 2, 2);
        }
        Face(-13f, -2.25f, 3f, 7f, 0f);
        Face(2.25f, 13f, 3f, 7f, 0f);
        Face(-13f, 13f, 7f, 34f, 0f);
        foreach (float side in Sides) Face(-1f, 1f, 3f, 34f, side);
        s.Sheet(Stone, (row, column) => (V(Mathf.Lerp(-1f, 1f, column) * Mathf.Lerp(13f, 11.6f, row), Mathf.Lerp(3f, 34f, row), Mathf.Lerp(10f, 8.8f, row)), V(0f, 0.0387f, 1f).normalized), 2, 2);
    }

    static Sculpt Keep()
    {
        var s = new Sculpt();
        const float lean = 0.0387f;
        s.Prism(Dark, V(0f, -4f, 0f), H(14.6f, 11.6f), V(0f, 3f, 0f), H(13.6f, 10.4f));
        Shell(s);
        Blocks(s, 120, 11f, 4f, 32f, -9.97f, lean);
        foreach (float side in Sides)
        {
            foreach (float x in new[] { 7.2f, 12.3f }) s.Prism(Pale, V(side * x, 0f, -10.4f), H(0.9f, 1.8f), V(side * x * 0.95f, 27f, -9f), H(0.5f, 0.4f));
            for (int floor = 0; floor < 3; floor++)
                foreach (float x in new[] { 4.9f, 9.7f }) Window(s, V(side * x, 9f + floor * 7.4f, -9.98f + (6f + floor * 7.4f) * lean), Vector3.back, 1.35f - floor * 0.25f, 4.2f - floor * 0.8f, random.NextDouble() < 0.7);
            for (int floor = 0; floor < 4; floor++)
                for (int k = 0; k < 3; k++) Window(s, V(side * (13f - (3f + floor * 7f) * 0.045f), 6f + floor * 7f, -6f + k * 6f), Vector3.right * side, 1.1f, 3f, random.NextDouble() < 0.5);
        }
        // Wider at the top than at the bottom.
        s.Prism(Pale, V(0f, 31.5f, 0f), H(11.8f, 9f), V(0f, 34f, 0f), H(13.6f, 10.6f));
        s.Prism(Stone, V(0f, 34f, 0f), H(13.6f, 10.6f), V(0f, 36.5f, 0f), H(13.6f, 10.6f));
        Teeth(s, V(-13.2f, 36.5f, -10.2f), V(13.2f, 36.5f, -10.2f), 1.2f);
        Teeth(s, V(-13.2f, 36.5f, 10.2f), V(13.2f, 36.5f, 10.2f), 1.2f);
        foreach (float side in Sides) Teeth(s, V(side * 13.2f, 36.5f, -8f), V(side * 13.2f, 36.5f, 8f), 1.2f);
        // The slanted spire next to the great tower.
        s.Prism(Stone, V(6.5f, 36f, 1f), H(5.2f, 5.5f), V(6.5f, 41f, 1f), H(5f, 5.3f));
        s.Prism(Roof, V(6.5f, 41f, 1f), H(6f, 6.3f), V(5f, 49f, 1f), H(2.7f, 2.9f));
        s.Prism(Roof, V(5f, 49f, 1f), H(2.7f, 2.9f), V(3.4f, 63f, 1f), H(0.05f, 0.05f));
        Window(s, V(6.4f, 37.4f, -4.4f), Vector3.back, 1.2f, 2.8f, true);
        return s;
    }

    static Sculpt Entrance()
    {
        var s = new Sculpt();
        for (int i = 0; i < 12; i++)
        {
            Vector2 half = H(8.4f - i * 0.38f, 7.2f - i * 0.42f);
            s.Prism(i % 2 == 0 ? Pale : Stone, V(0f, -0.4f, -13f), half, V(0f, 0.25f * (i + 1), -13f), half);
        }
        // The way through the wall into the hall.
        foreach (float side in Sides) s.Prism(Stone, V(side * 3.5f, 0f, -11.95f), H(1.28f, 1.45f), V(side * 3.3f, 13f, -11.75f), H(1.08f, 1.25f));
        s.Prism(Stone, V(0f, 7f, -11.87f), H(2.24f, 1.37f), V(0f, 13f, -11.8f), H(2.24f, 1.28f));
        s.Prism(Roof, V(0f, 13f, -11f), H(5.3f, 2.9f), V(0f, 19.5f, -10.6f), H(0.05f, 2.3f));
        // Pointed arches, one inside the other, around a dark doorway.
        for (int ring = 0; ring < 3; ring++)
        {
            float half = 3.1f - ring * 0.42f, z = -13.5f + ring * 0.1f;
            var path = new List<Vector3> { V(-half, 3f, z), V(-half, 6.6f, z) };
            for (int i = 1; i < 6; i++) path.Add(V(-half * Mathf.Cos(i / 6f * Mathf.PI / 2f), 6.6f + Mathf.Pow(Mathf.Sin(i / 6f * Mathf.PI / 2f), 1.15f) * (4.4f - ring * 0.5f), z));
            path.Add(V(0f, 11.1f - ring * 0.5f, z));
            for (int i = path.Count - 2; i >= 0; i--) path.Add(V(-path[i].x, path[i].y, z));
            s.Tube(ring == 1 ? Dark : Pale, path, _ => 0.27f, 6);
        }
        s.Prism(Light.Times(0.7f), V(0f, 7.3f, -13.35f), H(2f, 0.1f), V(0f, 10f, -13.35f), H(0.3f, 0.1f));
        for (int i = -1; i <= 1; i++) s.Prism(Dark, V(i * 0.8f, 7f, -13.5f), H(0.07f, 0.07f), V(i * 0.35f, 10f, -13.5f), H(0.07f, 0.07f));
        s.Prism(Wood, V(0f, 6.9f, -13.5f), H(2.2f, 0.2f), V(0f, 7.3f, -13.5f), H(2.2f, 0.2f));

        // The eye above the door.
        Vector3 rose = V(0f, 24.5f, -9.05f);
        s.Lathe(Dark, rose, Vector3.back, 20, H(3.2f, 0f), H(3.2f, 0.5f), H(2.6f, 0.6f), H(2.6f, 0.2f));
        s.Lathe(Light, rose, Vector3.back, 20, H(2.6f, 0.3f), H(0f, 0.35f));
        for (int i = 0; i < 6; i++)
        {
            Vector3 spoke = Quaternion.Euler(0f, 0f, i * 30f) * V(2.6f, 0f, 0f), front = rose + Vector3.back * 0.42f;
            s.Beam(Dark, front - spoke, front + spoke, 0.08f, 0.08f);
        }
        s.Lathe(Iron, rose, Vector3.back, 28, H(0.75f, 0.3f), H(0.6f, 0.65f), H(0f, 0.8f));

        foreach (float side in Sides)
        {
            Tower(s, V(side * 6.6f, 0f, -12.6f), V(side * 6.8f, 21f, -12.6f), 1.7f, 2.5f, 2.4f, 3.9f, 10f, 3);
            // Lanterns the size of a person.
            Vector3 lantern = V(side * 3.9f, 6.4f, -14.4f);
            s.Beam(Iron, V(side * 3.9f, 7.9f, -13.2f), lantern + Vector3.up * 1.2f, 0.07f, 0.07f);
            s.Prism(Light, lantern, H(0.22f, 0.22f), lantern + Vector3.up * 0.8f, H(0.32f, 0.32f));
            s.Prism(Iron, lantern + Vector3.up * 0.8f, H(0.42f, 0.42f), lantern + Vector3.up * 1.2f, H(0.05f, 0.05f));
            s.Prism(Iron, lantern - Vector3.up * 0.12f, H(0.26f, 0.26f), lantern, H(0.26f, 0.26f));
        }
        return s;
    }

    static Sculpt Wings()
    {
        var s = new Sculpt();
        foreach (float side in Sides)
        {
            float x = side * 21f, high = side < 0f ? 15f : 19f;
            s.Prism(Stone, V(x, -4f, 2f), H(9f, 7f), V(x, high, 2f), H(8.5f, 6.6f));
            s.Prism(Pale, V(x, high - 0.8f, 2f), H(8.6f, 6.7f), V(x, high, 2f), H(9.2f, 7.2f));
            s.Prism(Roof, V(x, high, 2f), H(9.8f, 7.9f), V(x, high + 10f, 2f), H(7.4f, 0.05f));
            for (int floor = 0; floor < (side < 0f ? 2 : 3); floor++)
                for (int k = -2; k <= 2; k++) Window(s, V(x + k * 3.1f, 3.2f + floor * 5.6f, -4.9f + floor * 0.12f), Vector3.back, 1.05f, 2.9f, random.NextDouble() < 0.55);
            foreach (float dormer in new[] { -4f, 0f, 4f })
            {
                Vector3 at = V(x + dormer, high + 1.5f, -3.6f);
                s.Prism(Stone, at, H(0.95f, 1.6f), at + Vector3.up * 2f, H(0.95f, 1.6f));
                s.Prism(Roof, at + Vector3.up * 2f, H(1.3f, 1.9f), at + Vector3.up * 3.9f, H(0.03f, 1.9f));
                Window(s, at + V(0f, 0.3f, -1.6f), Vector3.back, 0.7f, 1.4f, random.NextDouble() < 0.6);
            }
            foreach (float chimney in new[] { -5.5f, 5.5f }) s.Prism(Dark, V(x + chimney, high + 3f, 4f), H(0.7f, 0.7f), V(x + chimney + 0.4f, high + 14f, 4f), H(0.6f, 0.6f));
            Tower(s, V(side * 31.5f, -2f, -3f), V(side * 32f, 24f, -3f), 2.9f, 4.1f, 3.4f, 6.2f, 14f, 4);
        }
        return s;
    }

    static Sculpt Wall()
    {
        var s = new Sculpt();
        const float radius = 44f, high = 6f;
        Vector3 On(float degrees) => V(Mathf.Sin(degrees * Mathf.Deg2Rad), 0f, -Mathf.Cos(degrees * Mathf.Deg2Rad)) * radius;
        foreach (float side in Sides)
        {
            for (int i = 0; i < 9; i++)
            {
                Vector3 a = On(side * (6f + i * 14f)), b = On(side * (6f + (i + 1) * 14f)), middle = (a + b) / 2f;
                float half = (b - a).magnitude / 2f + 0.3f;
                Quaternion turn = Quaternion.LookRotation(middle.normalized);
                s.Prism(Stone.Times(0.92f), middle - Vector3.up * 4f, H(half, 1.2f), middle + Vector3.up * high, H(half, 0.8f), turn);
                s.Prism(Pale, middle + Vector3.up * high, H(half, 1f), middle + Vector3.up * (high + 0.4f), H(half, 1f), turn);
                Teeth(s, a + Vector3.up * (high + 0.4f), b + Vector3.up * (high + 0.4f), 1f);
                if (i % 3 == 2) Tower(s, b - Vector3.up * 4f, b + Vector3.up * 9f, 2f, 2.8f, 2.4f, 4.2f, 8f, 1);
            }
            // The gate.
            Tower(s, V(side * 5.4f, -3f, -44f), V(side * 5.7f, 11.5f, -44f), 1.9f, 2.8f, 2.6f, 4.4f, 9.5f, 2);
            s.Beam(Pale, V(side * 3.7f, 5f, -44f), V(side * 1.2f, 7.8f, -44f), 0.35f, 0.85f);
        }
        s.Prism(Stone, V(0f, 7.6f, -44f), H(4.4f, 0.9f), V(0f, 10.2f, -44f), H(4.4f, 0.9f));
        Teeth(s, V(-3.4f, 10.2f, -44f), V(3.4f, 10.2f, -44f), 0.9f);
        return s;
    }

    static Sculpt Door(float side)
    {
        // Hinge at x = 0, the leaf reaches to the middle.
        var s = new Sculpt();
        // The planks overlap, each second one a little back: gaps of half a pixel flicker while the door moves.
        for (int i = 0; i < 5; i++) s.Prism(Wood.Times(i % 2 == 0 ? 1f : 0.8f), V(-side * (0.201f + i * 0.402f), 0.05f, i % 2 * 0.012f), H(0.205f, 0.08f), V(-side * (0.201f + i * 0.402f), 3.9f, i % 2 * 0.012f), H(0.205f, 0.08f));
        foreach (float y in new[] { 0.6f, 2f, 3.3f }) s.Prism(Iron, V(-side * 1f, y, -0.1f), H(0.92f, 0.04f), V(-side * 1f, y + 0.16f, -0.1f), H(0.92f, 0.04f));
        s.Lathe(Gold, V(-side * 1.72f, 1.6f, -0.08f), Vector3.back, 12, H(0.16f, 0f), H(0.16f, 0.06f), H(0f, 0.14f));
        return s;
    }

    static Sculpt Gate(float side)
    {
        var s = new Sculpt();
        for (int i = 0; i < 8; i++)
        {
            float x = -side * (0.15f + i * 0.42f), high = 3.6f + i * 0.2f;
            s.Prism(Iron, V(x, 0.15f, 0f), H(0.045f, 0.045f), V(x, high, 0f), H(0.045f, 0.045f));
            s.Prism(Gold, V(x, high, 0f), H(0.1f, 0.05f), V(x, high + 0.4f, 0f), H(0.005f, 0.005f));
        }
        foreach (float y in new[] { 0.5f, 2f, 3.3f }) s.Prism(Iron, V(-side * 1.6f, y, 0f), H(1.6f, 0.05f), V(-side * 1.6f, y + 0.1f, 0f), H(1.6f, 0.05f));
        return s;
    }
}
