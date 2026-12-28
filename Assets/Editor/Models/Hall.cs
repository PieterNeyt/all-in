using System.Linq;
using System.Collections.Generic;
using UnityEngine;

// The entrance hall of an old castle, kept just well enough to rent out.
// Origin on the floor in the front doorway, +z goes in.
public static class Hall
{
    // A flat place to build on: u to the side, v up, d out of the surface.
    readonly struct Face
    {
        public readonly Vector3 Origin, Right, Up, Out;

        public Face(Vector3 origin, Vector3 right, Vector3 up, Vector3 outward)
        {
            (Origin, Right, Up, Out) = (origin, right.normalized, up.normalized, outward.normalized);
        }

        public Vector3 At(float u, float v, float d = 0f) => Origin + Right * u + Up * v + Out * d;
    }

    // A pointed opening: straight up from low to the spring, then to the top. It leans a little to one side.
    readonly struct Arch
    {
        static readonly float[] Heights = Enumerable.Range(0, 19).Select(i => 1f - Mathf.Pow(1f - i / 18f, 1.35f)).ToArray();
        const float Bend = 1.9f;
        public readonly float U, Half, Low, Spring, Top, Lean;

        public Arch(float u, float half, float low, float spring, float top, float lean = 0f)
        {
            (U, Half, Low, Spring, Top, Lean) = (u, half, low, spring, top, lean);
        }

        float Shift => Lean * (Spring - Low);
        public Rect Around => Rect.MinMaxRect(U - Half + Mathf.Min(0f, Shift), Low, U + Half + Mathf.Max(0f, Shift), Top);

        public float MiddleAt(float v) => U + Lean * (v - Low);
        public float HalfAt(float v) => Half * (1f - Mathf.Pow(Mathf.Clamp01((v - Spring) / (Top - Spring)), Bend));

        // One side, from the foot to the top.
        public Vector2[] Side(float side)
        {
            var points = new Vector2[Heights.Length + 1];
            points[0] = new Vector2(U + side * Half, Low);
            for (int i = 0; i < Heights.Length; i++)
            {
                float v = Mathf.Lerp(Spring, Top, Heights[i]);
                points[i + 1] = new Vector2(MiddleAt(v) + side * HalfAt(v), v);
            }
            return points;
        }

        public Arch Wider(float by) => new Arch(U, Half + by, Low, Spring, Top + by * 1.5f, Lean);
    }

    static readonly Paint Smooth = Stonework.Weathered("#8f868d", "#6b616a", 0.14f), SmoothTrim = Stonework.Weathered("#968d95", "#70666d", 0.14f), SmoothDeep = Stonework.Weathered("#58525e", "#3f3a45"), Flag = Paint.Of("#625b5c", 0.25f).With(Pattern.Stone, "#433d3f", 0.55f), Slate = Paint.Of("#332f38", 0.4f).With(Pattern.Stone, "#211e25", 0.55f), Red = Paint.Of("#551019", 0.4f), Moon = Paint.Of("#6f8fc4", 0.3f, 0f, 0.8f), Brass = Paint.Of("#8d6e34", 0.5f, 0.75f);
    // The stones of outside, larger and with softer joints: here you stand close to them.
    static readonly Paint Ashlar = Paint.Of("#7d7580", 0.14f).With(Pattern.Masonry, "#554e5a", 0.72f), Trim = Paint.Of("#9a9196", 0.14f).With(Pattern.Masonry, "#6b636b", 0.6f), Deep = Paint.Of("#544e5a", 0.14f).With(Pattern.Masonry, "#35303b", 0.85f);
    static readonly Paint Runner = Paint.Of("#5c1620", 0.12f).With(Pattern.Cloth, "#38090f", 1.2f), Border = Paint.Of("#7d6634", 0.3f, 0.45f);
    static readonly Paint Plank = Paint.Of("#4a2c1a", 0.22f).With(Pattern.Wood, "#1e1009", 1f), Ironwork = Paint.Of("#26242a", 0.45f, 0.6f).With(Pattern.Metal, "#33241c", 2f);

    // The low door in the back of the stairs, down to the witch room. RitualStair goes on with the same stone behind it.
    public const string LowDoor = "Under door";
    public const float LowHalf = 1.15f, LowHigh = 2.5f;
    // Where the port in it lies, on the axis of the hall.
    public const float LowPort = StairEnd - RoomPlan.WallThick;
    public static readonly Paint LowStone = SmoothDeep.Times(1.25f), LowFlag = Flag.Times(0.8f);

    static readonly float[] Sides = { -1f, 1f }, ColumnPlaces = { 4f, 11.5f, 18.5f };
    const float Upstairs = 5.4f, Underside = 5f, CeilingHeight = 14f, SideX = 13f, RailX = 10.4f, RailCorner = 18.2545f, SideDoor = 8f, LandingDoor = 5.5f, FrontWay = 11.3f, GalleryWay = 11.6f, WindowPlace = 2.6f;
    const int Steps = 24;
    const float StairStart = 12.5f, StairEnd = 22f, StairTop = 2.6f, Rise = Upstairs / Steps, Going = (StairEnd - StairStart) / Steps;

    // The railing of gallery and landing on the right side, on the floor plan: from the front wall to the railing of the stairs.
    public static readonly Vector3[] GalleryRail = { new Vector3(RailX, 0f, 0f), OnSlant(RailCorner), OnSlant(StairEnd), new Vector3(StairTop, 0f, StairEnd) };

    // The square pillars below the landing, on the floor.
    public const float PillarHalf = 0.35f;
    public static readonly Vector3[] Pillars = { new Vector3(-7.6f, 0f, StairEnd), new Vector3(-3.1f, 0f, StairEnd), new Vector3(3.1f, 0f, StairEnd), new Vector3(7.6f, 0f, StairEnd) };

    static System.Random random;

    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
    static Vector2 H(float x, float y) => new Vector2(x, y);
    static float R(float a, float b) => Mathf.Lerp(a, b, (float)random.NextDouble());

    // From the middle of the stairs to the railing. Wide at the bottom, narrow at the top.
    public static float HalfWidth(float z) => StairTop + 1.6f * Mathf.Pow(1f - Mathf.Clamp01((z - StairStart) / (StairEnd - StairStart)), 2f);

    // The railing along the slanted corner.
    static Vector3 OnSlant(float z) => new Vector3(RailX - (z - RailCorner) * 5f / 8f, 0f, z);

    public static GameObject Build()
    {
        random = new System.Random(27);
        var model = new Model("Hall");
        model.Part("Floor", null, Vector3.zero, Floor());
        var (walls, arches) = Walls();
        // What hangs on the wall looks for this part.
        model.Part("Walls", null, Vector3.zero, walls);
        model.Part("Arches", null, Vector3.zero, arches);
        model.Part("Ceiling", null, Vector3.zero, Ceiling());
        model.Part("Stairs", null, Vector3.zero, Stairs());
        model.Part("Railings", null, Vector3.zero, Railings(StairRail()));
        model.Part("Railings upstairs", null, Vector3.zero, Railings(UpstairsRail()));
        model.Part("Gallery", null, Vector3.zero, Gallery());
        model.Part("Columns", null, Vector3.zero, Columns());
        model.Part("Windows", null, Vector3.zero, Windows());
        foreach (float side in Sides) model.Part(side < 0f ? "Door L" : "Door R", null, V(side * 2.2f, 0f, 0f), FrontDoor(side));
        model.Part("Room doors", null, Vector3.zero, RoomDoors());
        // The dining hall has doors of its own.
        foreach ((string name, string _, Vector3 at, float turn) in WaysOut) if (name != DiningDoors.Name && name != LowDoor) RoomDoor(model, name, at, turn);
        LowLeaves(model, model.Joint(LowDoor, null, V(0f, 0f, StairEnd), Quaternion.Euler(0f, 180f, 0f)), LeafFront);
        DiningPortal.All();
        return model.Save();
    }

    // ---- Tools

    static void Flat(Sculpt s, Paint paint, Vector3 outward, params Vector3[] corners)
    {
        Vector3 normal = Vector3.zero;
        for (int i = 1; i < corners.Length - 1; i++) normal += Vector3.Cross(corners[i] - corners[0], corners[i + 1] - corners[0]);
        if (normal.sqrMagnitude < 1e-12f) return;
        normal.Normalize();
        if (Vector3.Dot(normal, outward) < 0f) normal = -normal;
        int first = s.Count;
        foreach (Vector3 corner in corners) s.Add(corner, normal, paint);
        for (int i = 1; i < corners.Length - 1; i++) s.Triangle(first, first + i, first + i + 1);
    }

    static void Flat(Sculpt s, Paint paint, Face f, float u0, float u1, float v0, float v1, float d = 0f) =>
        Flat(s, paint, f.Out, f.At(u0, v0, d), f.At(u1, v0, d), f.At(u1, v1, d), f.At(u0, v1, d));

    // A block that sits against a surface, without the back nobody sees.
    static void Slab(Sculpt s, Paint paint, Face f, float u0, float u1, float v0, float v1, float d0, float d1, float bevel = 0.01f) =>
        Raised(s, paint, f, new[] { H(u0, v0), H(u1, v0), H(u1, v1), H(u0, v1) }, d0, d1, bevel);

    // Four corners, walked round from the lower left one. The edge towards you is round.
    static void Raised(Sculpt s, Paint paint, Face f, Vector2[] corners, float d0, float d1, float bevel)
    {
        const int steps = 2;
        Vector2[] inwards = { H(1f, 1f), H(-1f, 1f), H(-1f, -1f), H(1f, -1f) };
        Vector3 On(int corner, int step)
        {
            float angle = Mathf.Max(0, step) * Mathf.PI / 2f / steps, inset = bevel * (1f - Mathf.Cos(angle));
            Vector2 at = corners[corner % 4] + inwards[corner % 4] * inset;
            return f.At(at.x, at.y, step < 0 ? d0 : d1 - bevel * (1f - Mathf.Sin(angle)));
        }
        for (int k = 0; k < 4; k++)
        {
            Vector2 edge = corners[(k + 1) % 4] - corners[k];
            Vector3 away = (f.Right * edge.y - f.Up * edge.x).normalized;
            Vector3 Facing(int step)
            {
                float angle = Mathf.Max(0, step) * Mathf.PI / 2f / steps;
                return away * Mathf.Cos(angle) + f.Out * Mathf.Sin(angle);
            }
            for (int i = -1; i < steps; i++) Quad(s, paint, On(k, i), On(k + 1, i), On(k + 1, i + 1), On(k, i + 1), Facing(i), Facing(i), Facing(i + 1), Facing(i + 1));
        }
        Flat(s, paint, f.Out, On(0, steps), On(1, steps), On(2, steps), On(3, steps));
    }

    static void Quad(Sculpt s, Paint paint, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 na, Vector3 nb, Vector3 nc, Vector3 nd)
    {
        int first = s.Add(a, na, paint);
        s.Add(b, nb, paint);
        s.Add(c, nc, paint);
        s.Add(d, nd, paint);
        s.Triangle(first, first + 1, first + 2);
        s.Triangle(first, first + 2, first + 3);
    }

    // A soft surface over rows of points. With the rows going up and the columns to the right you look at its outside.
    static void Skin(Sculpt s, Vector3[,] points, System.Func<int, int, Paint> paint)
    {
        int rows = points.GetLength(0), columns = points.GetLength(1);
        Vector3 Step(int r, int c, int dr, int dc)
        {
            Vector3 sum = Vector3.zero;
            if (r + dr < rows && c + dc < columns) sum += (points[r + dr, c + dc] - points[r, c]).normalized;
            if (r - dr >= 0 && c - dc >= 0) sum += (points[r, c] - points[r - dr, c - dc]).normalized;
            return sum;
        }
        var normals = new Vector3[rows, columns];
        for (int r = 0; r < rows; r++)
            for (int c = 0; c < columns; c++)
            {
                normals[r, c] = Vector3.Cross(Step(r, c, 1, 0), Step(r, c, 0, 1)).normalized;
                // Where points come together there is no side of its own.
                if (normals[r, c] == Vector3.zero) normals[r, c] = r > 0 ? normals[r - 1, c] : c > 0 ? normals[r, c - 1] : Vector3.up;
            }
        for (int r = 0; r < rows - 1; r++)
        {
            int left = 0;
            Color last = default;
            for (int c = 0; c < columns - 1; c++)
            {
                Paint cell = paint(r, c);
                if (c == 0 || cell.Color != last)
                {
                    left = s.Add(points[r, c], normals[r, c], cell);
                    s.Add(points[r + 1, c], normals[r + 1, c], cell);
                }
                last = cell.Color;
                int right = s.Add(points[r, c + 1], normals[r, c + 1], cell);
                s.Add(points[r + 1, c + 1], normals[r + 1, c + 1], cell);
                s.Triangle(left, left + 1, right + 1);
                s.Triangle(left, right + 1, right);
                left = right;
            }
        }
    }

    // The other way round, for who looks at the back.
    static void Turn(Vector3[,] points)
    {
        int columns = points.GetLength(1);
        for (int r = 0; r < points.GetLength(0); r++)
            for (int c = 0; c < columns / 2; c++) (points[r, c], points[r, columns - 1 - c]) = (points[r, columns - 1 - c], points[r, c]);
    }

    // Which way both ends of every step in a profile look. Steps that nearly line up are one round surface.
    static (Vector2 from, Vector2 to)[] Slopes(Vector2[] profile)
    {
        Vector2 Slope(int i) => H(profile[i].y - profile[i + 1].y, profile[i + 1].x - profile[i].x).normalized;
        Vector2 Blend(int i, int beside) => beside >= 0 && beside < profile.Length - 1 && Vector2.Dot(Slope(i), Slope(beside)) > 0.6f ? (Slope(i) + Slope(beside)).normalized : Slope(i);
        return Enumerable.Range(0, profile.Length - 1).Select(i => (Blend(i, i - 1), Blend(i, i + 1))).ToArray();
    }

    // A profile pulled along rings. It is walked from the side of -x over y to the side of +x.
    static void Sweep(Sculpt s, List<(Vector3 at, Vector3 x, Vector3 y)> rings, Vector2[] profile, System.Func<int, Paint> paint)
    {
        (Vector2 from, Vector2 to)[] slopes = Slopes(profile);
        for (int j = 0; j < profile.Length - 1; j++)
        {
            int last = 0;
            for (int i = 0; i < rings.Count - 1; i++)
            {
                Paint stone = paint(i);
                int Edge(int ring)
                {
                    (Vector3 at, Vector3 x, Vector3 y) = rings[ring];
                    int first = s.Add(at + x * profile[j].x + y * profile[j].y, (x * slopes[j].from.x + y * slopes[j].from.y).normalized, stone);
                    s.Add(at + x * profile[j + 1].x + y * profile[j + 1].y, (x * slopes[j].to.x + y * slopes[j].to.y).normalized, stone);
                    return first;
                }
                if (i == 0 || paint(i - 1).Color != stone.Color) last = Edge(i);
                int next = Edge(i + 1);
                s.Triangle(last, last + 1, next + 1);
                s.Triangle(last, next + 1, next);
                last = next;
            }
        }
    }

    // The same along a row of cut stones, with a fine groove at every joint. A ring can be asked for anywhere from 0 to 1.
    static void StoneSweep(Sculpt s, Paint paint, System.Func<float, (Vector3 at, Vector3 x, Vector3 y)> ring, float length, float stone, int bends, Vector2[] profile)
    {
        int stones = Mathf.Max(1, Mathf.RoundToInt(length / stone));
        float joint = 0.012f / length;
        var rings = new List<(Vector3 at, Vector3 x, Vector3 y)>();
        for (int i = 0; i < stones; i++)
        {
            float from = i / (float)stones, to = (i + 1f) / stones;
            if (i > 0)
            {
                (Vector3 at, Vector3 x, Vector3 y) = ring(from);
                rings.Add((at - y.normalized * 0.012f, x * 0.94f, y));
            }
            for (int k = 0; k <= bends; k++) rings.Add(ring(Mathf.Lerp(i > 0 ? from + joint : from, i < stones - 1 ? to - joint : to, k / (float)bends)));
        }
        float[] shades = Enumerable.Range(0, stones).Select(_ => R(0.84f, 1.08f)).ToArray();
        Sweep(s, rings, profile, i => paint.Times(shades[Mathf.Min((i + 1) / (bends + 2), stones - 1)]));
    }

    // A square stone with round corners that changes width on its way up. Profile: x = half its width, y = height.
    static void Square(Sculpt s, Paint paint, Vector3 foot, Quaternion turn, Vector3 lean, float round, params Vector2[] profile)
    {
        // On small pieces nobody sees more.
        int arc = round < 0.02f ? 2 : 4;
        (Vector2 from, Vector2 to)[] slopes = Slopes(profile);
        float height = profile[profile.Length - 1].y;
        for (int j = 0; j < profile.Length - 1; j++)
        {
            int first = s.Count, count = 4 * (arc + 1) + 1;
            for (int end = 0; end < 2; end++)
                for (int i = 0; i < count; i++)
                {
                    int corner = i / (arc + 1) % 4;
                    float angle = (corner + i % (arc + 1) / (float)arc) * Mathf.PI / 2f, half = profile[j + end].x, edge = Mathf.Min(round, half * 0.9f);
                    Vector3 way = V(Mathf.Cos(angle), 0f, Mathf.Sin(angle)), middle = V(corner == 0 || corner == 3 ? 1f : -1f, 0f, corner < 2 ? 1f : -1f) * (half - edge);
                    Vector2 slope = end == 0 ? slopes[j].from : slopes[j].to;
                    float up = profile[j + end].y;
                    s.Add(foot + Vector3.up * up + lean * (up / height) + turn * (middle + way * edge), turn * (way * -slope.x + Vector3.up * -slope.y), paint);
                }
            for (int i = 0; i < count - 1; i++)
            {
                s.Triangle(first + i, first + i + 1, first + count + i + 1);
                s.Triangle(first + i, first + count + i + 1, first + count + i);
            }
        }
    }

    // A carved leaf that grows up from its root and bends outwards at the tip.
    static void CarvedLeaf(Sculpt s, Paint paint, Vector3 root, Vector3 outward, float wide, float height, float reach)
    {
        const int rows = 7, columns = 5;
        Vector3 right = Vector3.Cross(outward, Vector3.up).normalized;
        var points = new Vector3[rows, columns];
        for (int r = 0; r < rows; r++)
            for (int c = 0; c < columns; c++)
            {
                float t = r / (rows - 1f), q = c * 2f / (columns - 1f) - 1f, half = wide * Mathf.Sqrt(Mathf.Sin(Mathf.PI * (0.18f + 0.78f * t))) * (1f + 0.1f * Mathf.Cos(t * 19f));
                float up = height * (t < 0.8f ? t : 0.8f + (t - 0.8f) * 0.4f), away = reach * t * t + 0.018f * (1f - q * q) + 0.012f * Mathf.Exp(-q * q * 40f);
                points[r, c] = root + right * (q * half) + Vector3.up * up + outward * away;
            }
        Skin(s, points, (r, c) => paint);
    }

    // A round flower in stone.
    static void Rosette(Sculpt s, Paint paint, Face f, float u, float v, float d, float size)
    {
        const int rows = 5, columns = 33;
        var points = new Vector3[rows, columns];
        for (int r = 0; r < rows; r++)
            for (int c = 0; c < columns; c++)
            {
                float angle = c * 2f * Mathf.PI / (columns - 1f), petal = Mathf.Abs(Mathf.Cos(angle * 4f)), far = 1f - r / (rows - 1f), away = far * size * (0.8f + 0.2f * petal);
                float high = r == 0 ? 0f : size * (far < 0.35f ? 0.4f : 0.12f + 0.22f * petal * Mathf.Sin(far * Mathf.PI));
                points[r, c] = f.At(u + Mathf.Cos(angle) * away, v + Mathf.Sin(angle) * away, d + high);
            }
        if (Vector3.Dot(Vector3.Cross(f.Right, f.Up), f.Out) > 0f) Turn(points);
        Skin(s, points, (r, c) => paint);
    }

    // The path moved sideways, corners included. Seen along the path, positive is to the right.
    static List<Vector3> Beside(List<Vector3> path, float across, float up)
    {
        var moved = new List<Vector3>();
        for (int i = 0; i < path.Count; i++)
        {
            Vector3 before = Right(path, Mathf.Max(i - 1, 0)), after = Right(path, Mathf.Min(i, path.Count - 2)), middle = (before + after).normalized;
            moved.Add(path[i] + middle * (across / Vector3.Dot(middle, before)) + Vector3.up * up);
        }
        return moved;
    }

    static Vector3 Right(List<Vector3> path, int i)
    {
        Vector3 along = path[i + 1] - path[i];
        return V(along.z, 0f, -along.x).normalized;
    }

    // A moulding along a path. Profile: x = to the right, y = up, walked upwards along the right side.
    static void Extrude(Sculpt s, Paint paint, List<Vector3> path, params Vector2[] profile)
    {
        List<Vector3>[] lines = profile.Select(p => Beside(path, p.x, p.y)).ToArray();
        (Vector2 from, Vector2 to)[] slopes = Slopes(profile);
        // Round where the path bends a little, sharp where it turns a corner.
        Vector3 Side(int i, int beside)
        {
            Vector3 right = Right(path, i);
            return beside >= 0 && beside < path.Count - 1 && Vector3.Dot(right, Right(path, beside)) > 0.9f ? (right + Right(path, beside)).normalized : right;
        }
        for (int k = 0; k < profile.Length - 1; k++)
            for (int i = 0; i < path.Count - 1; i++)
            {
                Vector3 along = (path[i + 1] - path[i]).normalized, up = (Vector3.up - along * along.y).normalized, near = Side(i, i - 1), far = Side(i, i + 1);
                Vector3 Facing(Vector3 right, Vector2 slope) => (right * -slope.x - up * slope.y).normalized;
                Quad(s, paint, lines[k][i], lines[k][i + 1], lines[k + 1][i + 1], lines[k + 1][i], Facing(near, slopes[k].from), Facing(far, slopes[k].from), Facing(far, slopes[k].to), Facing(near, slopes[k].to));
            }
    }

    static List<Vector3> Mirror(List<Vector3> path)
    {
        var mirrored = new List<Vector3>();
        for (int i = path.Count - 1; i >= 0; i--) mirrored.Add(V(-path[i].x, path[i].y, path[i].z));
        return mirrored;
    }

    static List<(Vector3 place, Vector3 along)> Walk(List<Vector3> path, float distance)
    {
        float total = 0f;
        for (int i = 0; i < path.Count - 1; i++) total += (path[i + 1] - path[i]).magnitude;
        float step = total / Mathf.Round(total / distance), next = step / 2f, walked = 0f;
        var places = new List<(Vector3, Vector3)>();
        for (int i = 0; i < path.Count - 1; i++)
        {
            Vector3 along = path[i + 1] - path[i];
            for (; next < walked + along.magnitude; next += step) places.Add((path[i] + along.normalized * (next - walked), along.normalized));
            walked += along.magnitude;
        }
        return places;
    }

    // A dark zigzag, just off the surface.
    static void Crack(Sculpt s, Face f, System.Func<float, float, float> ground, float u, float v, float toU, float toV, float wide)
    {
        const int pieces = 26;
        Vector2 along = H(toU - u, toV - v), across = H(-along.y, along.x).normalized, last = H(u, v);
        float aside = 0f;
        for (int i = 1; i <= pieces; i++)
        {
            aside = i < pieces ? Mathf.Clamp(aside + R(-0.045f, 0.045f), -0.09f, 0.09f) : 0f;
            Vector2 next = H(u, v) + along * (i / (float)pieces) + across * (aside * along.magnitude);
            float from = wide * (1f - (i - 1f) / pieces), to = wide * (1f - i / (float)pieces);
            Vector3 On(Vector2 at) => f.At(at.x, at.y, ground(at.x, at.y) + 0.0115f);
            Flat(s, Castle.Shadow, f.Out, On(last - across * from), On(last + across * from), On(next + across * to), On(next - across * to));
            last = next;
        }
    }

    // A stone flag with worn edges, a little higher or lower than the next one.
    static void Stone(Sculpt s, Paint paint, float high, params Vector3[] corners)
    {
        float wide = (corners[1] - corners[0]).magnitude, deep = (corners[3] - corners[0]).magnitude;
        float[] Lines(float size) => new[] { 0f, 0.01f / size, 0.035f / size, 0.5f, 1f - 0.035f / size, 1f - 0.01f / size, 1f };
        float[] across = Lines(wide), along = Lines(deep);
        Vector3 lean = V(R(-0.004f, 0.004f), 0f, R(-0.004f, 0.004f));
        int broken = random.Next(9);
        float chip = R(0.05f, 0.13f), dent = R(0f, 0.004f);
        // Tight and clean in one part of the hall, open and dirty in another.
        Vector3 middle = (corners[0] + corners[2]) / 2f;
        float worn = Stonework.Wear(middle), soft = Mathf.Lerp(0.014f, 0.034f, worn);
        // Along the walls nobody walks it clean.
        float toWall = Mathf.Min(SideX - Mathf.Abs(middle.x), (SideX * 8f + 19f * 5f - Mathf.Abs(middle.x) * 8f - middle.z * 5f) / 9.434f);
        paint = paint.Times(Mathf.Lerp(0.84f, 1.12f, Stonework.Field(middle, 3.4f, 2)) * Mathf.Lerp(0.66f, 1f, toWall / (0.7f + 1.2f * Stonework.Field(middle, 1.9f, 6))));
        Paint joint = paint.Times(Mathf.Lerp(0.95f, 0.5f, worn));
        var points = new Vector3[along.Length, across.Length];
        for (int r = 0; r < along.Length; r++)
            for (int c = 0; c < across.Length; c++)
            {
                float u = across[c], v = along[r], left = u * wide, right = (1f - u) * wide, near = v * deep, far = (1f - v) * deep, edge = Mathf.Min(Mathf.Min(left, right), Mathf.Min(near, far));
                // Now and then a corner is gone.
                if (broken < 4) edge = Mathf.Min(edge, Mathf.Max(0f, ((broken % 2 == 0 ? left : right) + (broken < 2 ? near : far) - chip) * 0.7f));
                float round = 1f - Mathf.Pow(1f - Mathf.Clamp01(edge / soft), 2f), top = Mathf.Min(0.0075f, high + lean.x * (u - 0.5f) + lean.z * (v - 0.5f) - dent * Mathf.Sin(u * Mathf.PI) * Mathf.Sin(v * Mathf.PI));
                points[r, c] = Vector3.Lerp(Vector3.Lerp(corners[0], corners[1], u), Vector3.Lerp(corners[3], corners[2], u), v) + Vector3.up * Mathf.Lerp(-0.012f, top, round);
            }
        if (Vector3.Cross(corners[3] - corners[0], corners[1] - corners[0]).y < 0f) Turn(points);
        Skin(s, points, (r, c) => r == 0 || c == 0 || r == along.Length - 2 || c == across.Length - 2 ? joint : paint);
    }

    static void Leaf(Sculpt s, Vector3 at, Vector3 outward, float size)
    {
        Vector3 x = Vector3.Cross(outward, V(R(-1f, 1f), R(-1f, 1f), R(-1f, 1f))).normalized * size, y = Vector3.Cross(outward, x) * 0.7f;
        x += outward * R(-0.4f, 0.4f) * size;
        Flat(s, (random.NextDouble() < 0.65 ? Castle.Vine : Castle.VineTwo).Times(R(0.4f, 0.85f)), outward, at + x, at + y, at - x, at - y);
    }

    // ---- Floor

    static Sculpt Floor()
    {
        var s = new Sculpt();
        const int rows = 24;
        for (int r = 0; r < rows; r++)
        {
            float z0 = 27f * r / rows, z1 = 27f * (r + 1f) / rows;
            // Up to just behind the walls, for beyond the doors other rooms begin.
            const float end = SideX + 0.06f;
            for (float x = -end, next; x < end; x = next)
            {
                next = x + R(x == -end ? 0.6f : 1.05f, 1.8f);
                if (next > end - 0.6f) next = end;
                float middle = (x + next) / 2f;
                if (IsOutside(middle, (z0 + z1) / 2f, next - x, z1 - z0)) continue;
                bool isUnderWheel = H(Mathf.Max(0f, Mathf.Abs(middle) - 0.9f), Mathf.Max(0f, Mathf.Abs((z0 + z1) / 2f - 9f) - 0.57f)).magnitude < 7.05f;
                // Nobody sees the ones below the stairs and the dial.
                bool isUnderStairs = z0 > StairStart && z1 < StairEnd && Mathf.Abs(middle) + (next - x) / 2f < HalfWidth(z1);
                if (isUnderStairs || H(Mathf.Abs(middle) + 0.9f, Mathf.Abs((z0 + z1) / 2f - 9f) + 0.57f).magnitude < 6.9f) continue;
                Stone(s, Flag.Times(R(0.75f, 1.1f)), isUnderWheel ? -0.004f : R(0f, 0.006f), V(x, 0f, z0), V(next, 0f, z0), V(next, 0f, z1), V(x, 0f, z1));
            }
        }
        var flags = new Face(V(0f, 0.008f, 0f), Vector3.right, Vector3.forward, Vector3.up);
        Crack(s, flags, (_, _) => 0f, 8.3f, 5.2f, 9.4f, 6.1f, 0.012f);
        Crack(s, flags, (_, _) => 0f, -8.1f, 14.2f, -9.2f, 15.4f, 0.014f);
        Crack(s, flags, (_, _) => 0f, 6.2f, 19.6f, 7f, 18.7f, 0.012f);
        Crack(s, flags, (_, _) => 0f, -3.4f, 1.1f, -4.3f, 1.7f, 0.01f);
        Wheel(s);
        // What blew in with the last guests.
        for (int i = 0; i < 34; i++)
        {
            float far = Mathf.Pow(R(0f, 1f), 1.6f);
            Leaf(s, V(R(-2.2f, 2.2f) * (1f + far), R(0.066f, 0.09f), 0.25f + far * 3.5f), V(R(-0.3f, 0.3f), 1f, R(-0.3f, 0.3f)).normalized, R(0.04f, 0.085f));
        }
        return s;
    }

    // Completely behind one of the slanted corners.
    static bool IsOutside(float x, float z, float width, float depth) => (Mathf.Abs(x) - width / 2f) * 8f + (z - depth / 2f) * 5f > SideX * 8f + 19f * 5f;

    // ---- The dial in the floor: it always stands at midnight

    const int Fields = 12, Pieces = 10;
    const float WheelZ = 9f, WheelHeight = 0.0105f;

    static Vector3 OnWheel(float radius, float field, float height)
    {
        // On the straight edge between two corners, so that rings and fields close.
        const float edge = 2f * Mathf.PI / (Fields * Pieces);
        float angle = field * 2f * Mathf.PI / Fields;
        radius *= Mathf.Cos(edge / 2f) / Mathf.Cos(Mathf.Repeat(angle, edge) - edge / 2f);
        return V(Mathf.Sin(angle) * radius, height, WheelZ - Mathf.Cos(angle) * radius);
    }

    // The carpet runs over the middle of the dial. What lies wholly below it is not made, so nothing can come through.
    static void Wheel(Sculpt s)
    {
        void Band(System.Func<int, Paint> paint, float from, float to, float height)
        {
            for (int i = 0; i < Fields * Pieces; i++)
                Flat(s, paint(i), Vector3.up, OnWheel(from, i / (float)Pieces, height), OnWheel(from, (i + 1f) / Pieces, height), OnWheel(to, (i + 1f) / Pieces, height), OnWheel(to, i / (float)Pieces, height));
        }
        Band(i => Slate.Times(1f + 0.08f * (i / 2 % 3)), 1.2f, 2.1f, WheelHeight);
        Band(_ => Brass, 2.1f, 2.2f, WheelHeight);
        Band(_ => Brass, 5.8f, 5.92f, WheelHeight);
        // One stone for every minute.
        Band(i => i / 2 % 2 == 0 ? Flag.Times(1.25f) : Slate, 5.92f, 6.8f, WheelHeight);
        Band(_ => Brass, 6.8f, 6.98f, WheelHeight);
        for (int i = 0; i < Fields * Pieces; i++)
            Flat(s, Brass, Vector3.up, OnWheel(6.98f, i / (float)Pieces, WheelHeight), OnWheel(6.98f, (i + 1f) / Pieces, WheelHeight), OnWheel(7f, (i + 1f) / Pieces, 0f), OnWheel(7f, i / (float)Pieces, 0f));

        for (int k = 0; k < Fields; k++)
        {
            Paint field = (k == 0 ? Red : k % 2 == 0 ? Flag.Times(1.15f) : Slate).Times(R(0.93f, 1.07f));
            // The spokes lie between the fields, equally wide from hub to rim.
            Vector3 Edge(float radius, float middle, float place)
            {
                float half = 0.5f - 0.03f * Fields / (2f * Mathf.PI * radius);
                return OnWheel(radius, middle + Mathf.Lerp(-half, half, place / Pieces), WheelHeight);
            }
            for (int i = 0; i < Pieces; i++) Flat(s, field, Vector3.up, Edge(2.2f, k, i), Edge(2.2f, k, i + 1), Edge(5.8f, k, i + 1), Edge(5.8f, k, i));
            Flat(s, Brass, Vector3.up, Edge(2.2f, k, Pieces), Edge(2.2f, k + 1, 0), Edge(5.8f, k + 1, 0), Edge(5.8f, k, Pieces));
            Vector3 place = OnWheel(4.75f, k, 0f);
            // Under the stairs and the carpet nobody sees them.
            if (k != 0 && (place.z < 10.8f || Mathf.Abs(place.x) > 3.9f)) Numeral(s, (Fields - k) % Fields, place);
        }

        var ground = new Face(V(0f, WheelHeight, WheelZ), Vector3.right, Vector3.forward, Vector3.up);
        Crack(s, ground, (_, _) => 0f, 3.15f, -5.95f, 2.6f, -6.75f, 0.012f);
        Crack(s, ground, (_, _) => 0f, -5.75f, 1.9f, -6.55f, 1.6f, 0.012f);
    }

    // In brass, upright for who stands outside the dial.
    static void Numeral(Sculpt s, int hour, Vector3 place)
    {
        const float half = 0.52f, bold = 0.085f, fine = 0.045f;
        string signs = new[] { "XII", "I", "II", "III", "IIII", "V", "VI", "VII", "VIII", "IX", "X", "XI" }[hour];
        Vector3 up = (V(0f, 0f, WheelZ) - place).normalized, right = Vector3.Cross(Vector3.up, up);
        float Wide(char sign) => sign == 'I' ? 0.26f : 0.6f;
        float x = -signs.Sum(Wide) / 2f;
        float height = 0.0215f;
        void Stroke(float low, float high, float thick)
        {
            Vector3 At(float a, float b) => place + right * a + up * b + Vector3.up * height;
            Flat(s, Brass, Vector3.up, At(low - thick, -half), At(low + thick, -half), At(high + thick, half), At(high - thick, half));
            // The next one crosses it, so it lies a hair higher.
            height += 0.002f;
        }
        foreach (char sign in signs)
        {
            float middle = x + Wide(sign) / 2f;
            if (sign == 'I') Stroke(middle, middle, bold);
            else if (sign == 'V') { Stroke(middle, middle - 0.2f, bold); Stroke(middle, middle + 0.2f, fine); }
            else { Stroke(middle + 0.2f, middle - 0.2f, bold); Stroke(middle - 0.2f, middle + 0.2f, fine); }
            x += Wide(sign);
        }
    }

    // ---- Walls

    static Face SideWall(float side) => new Face(V(side * SideX, 0f, 0f), Vector3.forward, Vector3.up, Vector3.left * side);
    static Face CornerWall(float side) => new Face(V(side * SideX, 0f, 19f), V(-side * 5f, 0f, 8f), Vector3.up, V(-side * 8f, 0f, -5f));
    static readonly Face BackWall = new Face(new Vector3(0f, 0f, 27f), Vector3.right, Vector3.up, Vector3.back), FrontWall = new Face(Vector3.zero, Vector3.right, Vector3.up, Vector3.forward);
    static readonly float CornerLength = new Vector2(5f, 8f).magnitude;
    static readonly Arch FrontArch = new Arch(0f, 2.2f, 0f, 4.2f, 7.7f), GreatArch = new Arch(0f, 3.4f, Upstairs, 11f, 13.95f);

    static Arch RoomArch(float u, float floor) => new Arch(u, 0.95f, floor, floor + 2.75f, floor + 4.1f);
    // On the right a hole that DiningPortal fills, on the left an arch like upstairs.
    static Arch SideArch(float side) => side < 0f ? RoomArch(SideDoor, 0f) : new Arch(SideDoor, 1.46f, 0f, DiningPortal.High + 0.1f, DiningPortal.High + 0.4f);
    // One window hangs lower than the other, and both lean away from the middle.
    // On the left at the end of the gallery, far from the room of the players that is below it; on the right on the ground.
    static Arch FrontWayArch(float side) => side < 0f ? RoomArch(-GalleryWay, Upstairs) : RoomArch(FrontWay, 0f);
    static Arch WindowArch(float side) => side < 0f ? new Arch(-WindowPlace, 0.45f, 7f, 10.4f, 12f, -0.012f) : new Arch(WindowPlace, 0.45f, 6.6f, 10f, 11.6f, 0.02f);
    static Arch FrontNiche(float u) => new Arch(u, 1.1f, 6.4f, 8.4f, Mathf.Abs(u) > 7f ? 10.4f : 11.2f, u * 0.006f);
    static Arch LowNiche(float u) => new Arch(u, 1.45f, 0.5f, 2.3f, 4.1f);

    // The same sum as in the shader, to find the stones that it draws.
    static float Hash(float x, float y, float z)
    {
        float Part(float p) => 17f * Mathf.Repeat(p * 0.3183099f + 0.1f, 1f);
        (x, y, z) = (Part(x), Part(y), Part(z));
        return Mathf.Repeat(x * y * z * (x + y + z), 1f);
    }

    // Every stone lies where the shader draws one. With relief it is also really there: round edges, chipped corners, its own depth.
    // Gives back how far the wall sticks out at a place.
    static System.Func<float, float, float> Masonry(Sculpt s, Face f, float u0, float u1, System.Func<float, float> top, System.Func<float, float, float> relief, int loose, params Arch[] openings)
    {
        float scale = Ashlar.Scale, high = 0.5f / scale;
        float eighths = Mathf.Atan2(f.Out.x, f.Out.z) * 1.2732395f, turn = Mathf.Round(eighths) * 0.7853982f;
        // Tilted further, the shader takes it for another side of the stone.
        float steepest = Mathf.Min(0.36f, Mathf.Tan((0.47f - Mathf.Abs(eighths - Mathf.Round(eighths))) * 0.7853982f));
        float Along(Vector3 p) => (p.x * Mathf.Cos(turn) - p.z * Mathf.Sin(turn)) * scale;
        float origin = Along(f.Origin), step = Along(f.Right);
        // Counted in stones, as the shader does it.
        float Shift(float row) => 0.5f * (Mathf.Abs(row) % 2f) + 0.3f * Hash(row, 2f, 7f);
        float Start(float row, float column) => column + 0.34f * (Hash(column, row, 9f) - 0.5f);
        float Edge(float row, float column) => (Start(row, column) - Shift(row) - origin) / step;
        float Course(float row) => (row + 0.28f * (Hash(row, 3f, 1f) - 0.5f)) * high;
        float RowAt(float v)
        {
            float row = Mathf.Floor(v / high);
            return v < Course(row) ? row - 1f : v >= Course(row + 1f) ? row + 1f : row;
        }
        float ColumnAt(float row, float u)
        {
            float place = origin + step * u + Shift(row), column = Mathf.Floor(place);
            return place < Start(row, column) ? column - 1f : place >= Start(row, column + 1f) ? column + 1f : column;
        }

        var moved = new Dictionary<(float row, float column), float>();
        float Height(float u, float v)
        {
            float row = RowAt(v), column = ColumnAt(row, u), start = Edge(row, column), wide = Mathf.Abs(Edge(row, column + 1f) - start), tall = Course(row + 1f) - Course(row), across = Mathf.Abs(u - start) / wide, up = (v - Course(row)) / tall;
            float own = Hash(column, row, 5f), other = Mathf.Repeat(own * 7.3f, 1f), third = Mathf.Repeat(own * 31.7f, 1f);
            float left = across * wide, right = (1f - across) * wide, low = up * tall, far = (1f - up) * tall, edge = Mathf.Min(Mathf.Min(left, right), Mathf.Min(low, far));
            float Chip(float a, float b, float corner) => (a + b - 0.02f - 0.13f * Mathf.Pow(Mathf.Repeat(own * corner, 1f), 4f)) * 0.7f;
            float bitten = Mathf.Min(Mathf.Min(Chip(left, low, 11.3f), Chip(right, low, 17.9f)), Mathf.Min(Chip(left, far, 23.1f), Chip(right, far, 41.7f)));
            float worn = 0.006f * Mathf.Sin(u * 19f + own * 9f) * Mathf.Sin(v * 23f + own * 5f) * Mathf.Clamp01(edge / 0.03f);
            float round = 1f - Mathf.Pow(1f - Mathf.Clamp01((Mathf.Min(edge, Mathf.Max(0f, bitten)) + worn) / 0.05f), 2f);
            float face = 0.012f * own + 0.028f * ((across - 0.5f) * (other - 0.5f) + (up - 0.5f) * (third - 0.5f)) + 0.004f * Mathf.Sin(u * 5.1f + own * 20f) * Mathf.Sin(v * 7.3f + own * 9f);
            // Mortar that was kept nearly fills the joints.
            float open = Mathf.Lerp(0.01f, 0.034f, Stonework.Wear(f.At(u, v))), height = relief(u, v) * (-open + round * (open + face));
            return moved.TryGetValue((row, column), out float by) ? height + by * Mathf.Clamp01(edge / 0.014f) : height;
        }

        // A few have come loose, and every fourth of those is gone.
        for (int tries = 0; tries < 4000 && loose > 0; tries++)
        {
            float row = RowAt(R(3.5f, 11.5f)), column = ColumnAt(row, R(u0, u1)), a = Edge(row, column), b = Edge(row, column + 1f);
            var stone = Rect.MinMaxRect(Mathf.Min(a, b) - 0.35f, Course(row) - 0.35f, Mathf.Max(a, b) + 0.35f, Course(row + 1f) + 0.35f);
            bool isAtGallery = stone.yMax > 5f && stone.yMin < 5.6f, isAtClock = f.Out.z < -0.9f && Mathf.Min(Mathf.Abs(stone.xMin), Mathf.Abs(stone.xMax)) < 4f;
            if (stone.xMin < u0 || stone.xMax > u1 || isAtGallery || isAtClock || moved.ContainsKey((row, column)) || openings.Any(o => o.Around.Overlaps(stone))) continue;
            loose--;
            moved[(row, column)] = loose % 4 == 2 ? -0.24f : R(0.05f, 0.13f);
        }

        float[] cuts = { 0f, 0.014f, 0.06f };
        IEnumerable<float> Over(float from, float size) => cuts.Concat(cuts.Select(c => size - c)).Select(c => from + c);

        // Next to an opening the lines follow its curve, elsewhere they do not need to.
        var panels = new List<(float from, float to, List<Arch> arches)>();
        float reached = u0;
        foreach (Arch arch in openings.OrderBy(o => o.Around.xMin))
        {
            float from = Mathf.Max(u0, arch.Around.xMin - 0.06f), to = Mathf.Min(u1, arch.Around.xMax + 0.06f);
            if (from < reached)
            {
                (float start, float end, List<Arch> arches) = panels[panels.Count - 1];
                arches.Add(arch);
                panels[panels.Count - 1] = (start, Mathf.Max(end, to), arches);
            }
            else
            {
                if (from > reached) panels.Add((reached, from, new List<Arch>()));
                panels.Add((from, to, new List<Arch> { arch }));
            }
            reached = Mathf.Max(reached, to);
        }
        if (reached < u1) panels.Add((reached, u1, new List<Arch>()));

        int Put(float u, float v, bool isFine)
        {
            const float small = 0.006f;
            v = Mathf.Min(v, top(u));
            Vector3 at = f.At(u, v, isFine ? Height(u, v) : 0f), facing = f.Out;
            if (isFine)
            {
                float slopeU = Mathf.Clamp((Height(u + small, v) - Height(u - small, v)) / (2f * small), -steepest, steepest), slopeV = Mathf.Clamp((Height(u, v + small) - Height(u, v - small)) / (2f * small), -1f, 1f);
                facing = (f.Out - f.Right * slopeU - f.Up * slopeV).normalized;
            }
            return s.Add(at, facing, Ashlar.Times(Damp(at)));
        }
        foreach ((float from, float to, List<Arch> arches) in panels)
            for (float row = RowAt(0f); Course(row) < Mathf.Max(top(from), top(to)); row++)
            {
                float ground = Course(row), tall = Course(row + 1f) - ground, foot = Mathf.Max(0f, ground), a = ColumnAt(row, from), b = ColumnAt(row, to);
                var across = new List<float>();
                for (float column = Mathf.Min(a, b); column <= Mathf.Max(a, b); column++)
                {
                    float left = Mathf.Min(Edge(row, column), Edge(row, column + 1f)), wide = Mathf.Abs(Edge(row, column + 1f) - Edge(row, column));
                    bool isRough = moved.ContainsKey((row, column));
                    for (int i = 0; i < 9 && !isRough; i++) isRough = relief(Mathf.Clamp(left + wide * (i % 3) / 2f, from, to), Mathf.Max(foot, ground + tall * (0.05f + 0.45f * (i / 3)))) > 0f;
                    if (isRough) across.AddRange(Over(left, wide).Append(left + wide / 2f));
                }
                bool isFine = across.Count > 0;
                IEnumerable<float> all = new[] { foot, ground + tall }.Concat(arches.SelectMany(o => o.Side(1f)).Select(p => p.y));
                if (isFine) all = all.Concat(Over(ground, tall));
                float[] heights = all.Where(v => v > foot - 1e-4f && v < ground + tall + 1e-4f).OrderBy(v => v).ToArray();
                across.Sort();
                for (int i = 0; i < heights.Length - 1; i++)
                {
                    float v0 = heights[i], v1 = heights[i + 1], middle = (v0 + v1) / 2f;
                    if (v1 - v0 < 1e-4f) continue;
                    // From edge to edge, past the openings at this height.
                    var edges = new List<(float at0, float at1)> { (from, from) };
                    foreach (Arch arch in arches.Where(o => o.Low < middle && o.Top > middle).OrderBy(o => o.U))
                        foreach (float side in Sides) edges.Add((arch.MiddleAt(v0) + side * arch.HalfAt(v0), arch.MiddleAt(v1) + side * arch.HalfAt(v1)));
                    edges.Add((to, to));
                    for (int k = 0; k < edges.Count; k += 2)
                    {
                        var (start, end) = (edges[k], edges[k + 1]);
                        float leftmost = Mathf.Min(start.at0, start.at1), rightmost = Mathf.Max(end.at0, end.at1);
                        int last = -1;
                        foreach (float line in across.Where(u => u > leftmost && u < rightmost).Prepend(leftmost).Append(rightmost))
                        {
                            int next = Put(Mathf.Clamp(line, start.at0, end.at0), v0, isFine);
                            Put(Mathf.Clamp(line, start.at1, end.at1), v1, isFine);
                            if (last >= 0)
                            {
                                s.Triangle(last, last + 1, next + 1);
                                s.Triangle(last, next + 1, next);
                            }
                            last = next;
                        }
                    }
                }
            }
        return Height;
    }

    // Dark behind a wall, open where rooms begin. The doors stand on the given floor.
    static void Behind(Sculpt s, Face f, float u0, float u1, float floor, params float[] doors)
    {
        const float deep = -0.45f, half = RoomPlan.HoleWide / 2f;
        float left = u0;
        foreach (float door in doors)
        {
            Flat(s, Castle.Shadow, f, left, door - half, 0f, CeilingHeight, deep);
            if (floor > 0f) Flat(s, Castle.Shadow, f, door - half, door + half, 0f, floor, deep);
            Flat(s, Castle.Shadow, f, door - half, door + half, floor + RoomPlan.HoleHigh, CeilingHeight, deep);
            left = door + half;
        }
        Flat(s, Castle.Shadow, f, left, u1, 0f, CeilingHeight, deep);
    }

    // Water that has been rising in the walls for years: dark at the floor, gone higher up.
    static float Damp(Vector3 at)
    {
        float reach = 1.5f + 0.7f * Mathf.Sin(at.x * 1.3f + at.z * 0.9f) + 0.4f * Mathf.Sin(at.x * 2.9f - at.z * 2.3f);
        return Mathf.Lerp(0.5f, 1f, Mathf.Clamp01(at.y / reach));
    }

    // 1 between two heights, going out towards both.
    static float Band(float v, float low, float high, float fade) => Mathf.Clamp01(Mathf.Min(v - low, high - v) / fade);

    // Gives an opening its depth.
    static void Opening(Sculpt s, Paint inside, Face f, Arch arch, float deep)
    {
        const float before = 0.02f;
        foreach (float side in Sides)
        {
            Vector2[] curve = arch.Side(side);
            Vector3 Facing(int i)
            {
                Vector2 along = curve[Mathf.Min(i + 1, curve.Length - 1)] - curve[Mathf.Max(i - 1, 0)];
                return (f.Right * (-along.y * side) + f.Up * (along.x * side)).normalized;
            }
            for (int i = 0; i < curve.Length - 1; i++)
            {
                Vector2 a = curve[i], b = curve[i + 1];
                Quad(s, inside, f.At(a.x, a.y, before), f.At(b.x, b.y, before), f.At(b.x, b.y, -deep), f.At(a.x, a.y, -deep), Facing(i), Facing(i + 1), Facing(i + 1), Facing(i));
            }
        }
        // Higher than the floor that runs on below it.
        float sill = arch.Low + 0.018f, left = arch.U - arch.Half, right = arch.U + arch.Half;
        Flat(s, inside, f.Up, f.At(left, sill, before), f.At(right, sill, before), f.At(right, sill, -deep), f.At(left, sill, -deep));
        Flat(s, inside, f, left, right, arch.Low, sill, before);
    }

    // Cut stones around an arch, as heavy as at the front of the castle.
    static void Frame(Sculpt s, Paint paint, Face f, Arch arch, float radius, float grow)
    {
        // Two rolls with a hollow between them. x = away from the opening, y = out of the wall.
        float w = 2f * radius, h = radius * 1.35f, x = grow - radius;
        var shape = new[] { H(0f, -0.3f), H(0f, 0.36f), H(0.08f, 0.48f), H(0.1f, 0.62f), H(0.18f, 0.72f), H(0.28f, 0.66f), H(0.37f, 0.44f), H(0.47f, 0.38f), H(0.54f, 0.46f), H(0.57f, 0.82f), H(0.67f, 0.98f), H(0.81f, 0.97f), H(0.92f, 0.76f), H(0.93f, 0.32f), H(1f, 0.28f), H(1f, -0.3f) };
        Vector2[] profile = shape.Select(p => H(x + p.x * w, p.y * h)).ToArray();
        foreach (float side in Sides)
        {
            Vector2[] curve = arch.Side(side);
            float length = 0f;
            for (int i = 1; i < curve.Length; i++) length += (curve[i] - curve[i - 1]).magnitude;
            Vector2 Along(int i) => (curve[Mathf.Min(i + 1, curve.Length - 1)] - curve[Mathf.Max(i - 1, 0)]).normalized;
            (Vector3, Vector3, Vector3) Ring(float t)
            {
                float left = t * length;
                int i = 0;
                for (; i < curve.Length - 2 && left > (curve[i + 1] - curve[i]).magnitude; i++) left -= (curve[i + 1] - curve[i]).magnitude;
                float part = Mathf.Clamp01(left / (curve[i + 1] - curve[i]).magnitude);
                Vector2 at = Vector2.Lerp(curve[i], curve[i + 1], part), along = Vector2.Lerp(Along(i), Along(i + 1), part).normalized;
                // At the top both halves meet on the middle line.
                Vector3 away = t > 0.999f ? f.Up / Mathf.Max(0.3f, Mathf.Abs(along.x)) : (f.Right * along.y - f.Up * along.x) * side;
                return (f.At(at.x, at.y), away, f.Out);
            }
            StoneSweep(s, paint, Ring, length, 0.6f, 2, profile);
        }
    }

    // The last stone of an arch, with a flower on it.
    static void Keystone(Sculpt s, Paint paint, Face f, Arch arch, float half, float high, float d)
    {
        float middle = arch.MiddleAt(arch.Top), low = arch.Top - 0.06f;
        Raised(s, paint, f, new[] { H(middle - half * 0.7f, low), H(middle + half * 0.7f, low), H(middle + half, low + high), H(middle - half, low + high) }, -0.02f, d, 0.02f);
        Rosette(s, paint.Times(1.08f), f, middle, low + high * 0.52f, d - 0.004f, half * 0.55f);
    }

    static void Niche(Sculpt s, Face f, Arch arch)
    {
        const float deep = 0.4f;
        Rect hole = arch.Around;
        Flat(s, Deep.Times(0.8f), f, hole.xMin, hole.xMax, hole.yMin, hole.yMax, -deep);
        Surround(s, f, arch, deep);
    }

    static void Surround(Sculpt s, Face f, Arch arch, float deep)
    {
        Opening(s, Deep, f, arch, deep);
        Frame(s, SmoothTrim, f, arch, 0.13f, 0.12f);
        Sill(s, f, arch.U - arch.Half - 0.28f, arch.U + arch.Half + 0.28f, arch.Low, 0.2f);
    }

    static void Sill(Sculpt s, Face f, float left, float right, float top, float d)
    {
        Slab(s, SmoothTrim, f, left, right, top - 0.12f, top, -0.03f, d, 0.025f);
        Slab(s, SmoothTrim.Times(0.85f), f, left + 0.05f, right - 0.05f, top - 0.18f, top - 0.121f, -0.03f, d * 0.7f, 0.02f);
        Slab(s, SmoothTrim.Times(0.75f), f, left + 0.09f, right - 0.09f, top - 0.24f, top - 0.181f, -0.03f, d * 0.4f, 0.02f);
    }

    // Old glass in lead, with the moon behind it: small diamonds between a stone post and iron bars.
    static void Window(Sculpt s, Face f, Arch arch)
    {
        const float glassAt = 0.3f, lead = 0.012f, wide = 0.3f, high = 0.42f;
        Surround(s, f, arch, glassAt + 0.02f);
        const int rows = 12, columns = 4;
        Vector3 At(float across, float v, float d) => f.At(arch.MiddleAt(v) + across * arch.HalfAt(v), v, d);
        float Level(float r) => Mathf.Lerp(arch.Low, arch.Top, r / rows);
        for (int r = 0; r < rows; r++)
            for (int c = 0; c < columns; c++)
            {
                // Paler towards the moon, and one pane in many was mended with darker glass.
                float light = Mathf.Lerp(0.42f, 0.85f, r / (float)rows) * R(0.85f, 1.1f) * (random.Next(17) == 0 ? 0.35f : 1f), left = c * 2f / columns - 1f, right = (c + 1f) * 2f / columns - 1f;
                Flat(s, Moon.Times(light), f.Out, At(left, Level(r), -glassAt), At(right, Level(r), -glassAt), At(right, Level(r + 1), -glassAt), At(left, Level(r + 1), -glassAt));
            }

        // The lead runs slanting both ways and stops at the stone.
        bool IsInside(Vector2 p) => p.y > arch.Low && p.y < arch.Top && Mathf.Abs(p.x - arch.MiddleAt(p.y)) < arch.HalfAt(p.y);
        float height = arch.Top - arch.Low, reach = arch.Half + height * wide / high;
        foreach (float way in Sides)
            for (float from = -Mathf.Ceil(reach / wide) * wide; from < reach; from += wide)
            {
                Vector2 On(float t) => H(arch.U + from + way * t * height * wide / high, arch.Low + t * height);
                const int steps = 60;
                int first = -1, last = -1;
                for (int i = 0; i <= steps; i++)
                    if (IsInside(On(i / (float)steps))) (first, last) = (first < 0 ? i : first, i);
                if (last <= first) continue;
                Vector2 a = On(first / (float)steps), b = On(last / (float)steps), aside = H(b.y - a.y, a.x - b.x).normalized * lead;
                float d = -glassAt + (way < 0f ? 0.006f : 0.009f);
                Flat(s, Castle.Iron, f.Out, f.At(a.x - aside.x, a.y - aside.y, d), f.At(a.x + aside.x, a.y + aside.y, d), f.At(b.x + aside.x, b.y + aside.y, d), f.At(b.x - aside.x, b.y - aside.y, d));
            }
        foreach (int r in new[] { 3, 6, 9 }) s.Beam(Castle.Iron, At(-1f, Level(r), -glassAt + 0.03f), At(1f, Level(r), -glassAt + 0.03f), 0.014f, 0.02f);
        s.Beam(SmoothTrim.Times(0.8f), At(0f, arch.Low, -glassAt + 0.05f), At(0f, Level(rows - 0.35f), -glassAt + 0.05f), 0.05f, 0.05f);
    }

    static (Sculpt walls, Sculpt arches) Walls()
    {
        var (s, trim) = (new Sculpt(), new Sculpt());
        float High(float u) => CeilingHeight + 0.4f;
        float Ends(float u, float from, float to) => Mathf.Clamp01(Mathf.Min(u - from, to - u) / 0.12f);
        // Real stones where people stand in front of them: along the floor and along the gallery.
        float Lived(float v) => Mathf.Max(Band(v, -1f, 4.1f, 0.6f), Band(v, 4.9f, 8f, 0.7f));
        foreach (float side in Sides)
        {
            Face f = SideWall(side), corner = CornerWall(side);
            var niches = new[] { new Arch(1.75f, 0.85f, 6.3f, 7.5f, 8.8f, 0.02f), new Arch(7.75f, 1.15f, 6.3f, 7.4f, 8.85f, side * 0.03f), new Arch(15f, 1.15f, 6.3f, 7.4f, 8.85f, -0.025f) };
            var ground = Masonry(s, f, 0f, 19f, High, (u, v) => Lived(v) * Ends(u, 0f, 19f), 7, SideArch(side), niches[0], niches[1], niches[2]);
            if (side > 0f) Crack(s, f, ground, 5.5f, 4.6f, 5.1f, 2.9f, 0.018f);
            else Crack(s, f, ground, 10.6f, 9.4f, 10.2f, 6.4f, 0.02f);
            foreach (Arch niche in niches) Window(trim, f, niche);
            Opening(s, Deep, f, SideArch(side), PassageStart);
            // None at the first column: a portrait hangs there.
            foreach (float place in new[] { ColumnPlaces[1], ColumnPlaces[2] }) Pilaster(s, f, place);

            var corners = new[] { new Arch(2.7f, 1.05f, 6.3f, 8f, 9.8f, 0.025f), new Arch(6.7f, 1.05f, 6.3f, 8f, 9.8f, -0.02f) };
            Masonry(s, corner, 0f, CornerLength, High, (u, v) => Lived(v) * Ends(u, 0f, CornerLength), 4, corners[0], corners[1]);
            foreach (Arch niche in corners) Window(trim, corner, niche);

            Opening(s, Deep, BackWall, RoomArch(side * LandingDoor, Upstairs), PassageStart);
            Opening(s, Deep, BackWall, WindowArch(side), 0.4f);
            Opening(s, Deep, FrontWall, FrontWayArch(side), PassageStart);
            // On the left the door of the gallery is where the outer window was.
            foreach (float place in side < 0f ? new[] { 5.8f } : new[] { 5.8f, 9.6f }) Window(trim, FrontWall, FrontNiche(side * place));

            // Seen through the finest cracks between the faces.
            Behind(s, f, 0f, 19f, 0f, SideDoor);
            Behind(s, corner, 0f, CornerLength, 0f);
        }
        foreach (float place in new[] { -5.35f, 0f, 5.35f }) Niche(s, BackWall, LowNiche(place));
        // Behind the great clock the wall stays flat.
        float Clock(float u, float v) => v < 6.6f ? 1f : Mathf.Clamp01((Mathf.Abs(u) - 2.4f) / 0.6f);
        Masonry(s, BackWall, -8f, 8f, High, (u, v) => Lived(v) * Clock(u, v) * Ends(u, -8f, 8f), 3, RoomArch(-LandingDoor, Upstairs), RoomArch(LandingDoor, Upstairs), WindowArch(-1f), WindowArch(1f), LowNiche(-5.35f), LowNiche(0f), LowNiche(5.35f));
        Behind(s, BackWall, -8f, 8f, Upstairs, -LandingDoor, LandingDoor);
        // The great clock hangs below this arch.
        Frame(trim, SmoothTrim, BackWall, GreatArch, 0.2f, 0.05f);

        float AtDoor(float u, float v) => Band(v, -1f, 9f, 0.8f) * Mathf.Clamp01((4.4f - Mathf.Abs(u)) / 0.8f);
        var front = Masonry(s, FrontWall, -SideX, SideX, High, (u, v) => Mathf.Max(Band(v, -1f, 4.1f, 0.6f), AtDoor(u, v)) * Ends(u, -SideX, SideX), 8, FrontArch, FrontNiche(-5.8f), FrontNiche(5.8f), FrontNiche(9.6f), FrontWayArch(-1f), FrontWayArch(1f));
        Crack(s, FrontWall, front, 3.5f, 9.8f, 3.9f, 6.9f, 0.02f);
        Opening(s, Ashlar, FrontWall, FrontArch, 0.3f);
        FrontCase(trim);
        Plinth(s);

        // A little ivy has found the way in at one window.
        var stem = new[] { H(3.05f, 10.9f), H(3.2f, 10.2f), H(3.12f, 9.4f), H(3.24f, 8.7f), H(3.15f, 8.1f) };
        trim.Tube(Castle.Wood, new List<Vector2>(stem).ConvertAll(p => BackWall.At(p.x, p.y, 0.05f)), t => Mathf.Lerp(0.02f, 0.006f, t), 8);
        for (int i = 0; i < 260; i++)
        {
            float along = Mathf.Pow(R(0f, 1f), 1.3f) * (stem.Length - 1.001f);
            Vector2 at = Vector2.Lerp(stem[(int)along], stem[(int)along + 1], along % 1f);
            Leaf(trim, BackWall.At(at.x + R(-0.16f, 0.16f), at.y + R(-0.15f, 0.15f), R(0.06f, 0.2f)), (BackWall.Out + Vector3.up * R(0f, 0.8f) + Vector3.right * R(-0.5f, 0.5f)).normalized, R(0.04f, 0.09f));
        }
        return (s, trim);
    }

    // A flat pillar that grows out of the wall, thinner towards the ceiling.
    static void Pilaster(Sculpt s, Face f, float place)
    {
        void Part(float half0, float half1, float v0, float v1, float d, float bevel) => Raised(s, SmoothTrim.Times(R(0.78f, 0.92f)), f, new[] { H(place - half0, v0), H(place + half0, v0), H(place + half1, v1), H(place - half1, v1) }, -0.04f, d, bevel);
        Part(0.44f, 0.42f, 0f, 0.5f, 0.2f, 0.03f);
        const int stones = 12;
        for (int i = 0; i < stones; i++)
        {
            float from = i / (float)stones, to = (i + 1f) / stones;
            Part(Mathf.Lerp(0.37f, 0.26f, from), Mathf.Lerp(0.37f, 0.26f, to), Mathf.Lerp(0.505f, 10.7f, from), Mathf.Lerp(0.505f, 10.7f, to) - 0.005f, Mathf.Lerp(0.17f, 0.08f, from), 0.016f);
        }
    }

    // The front door from inside: the fan of light from outside.
    static void FrontCase(Sculpt s)
    {
        Frame(s, SmoothTrim, FrontWall, FrontArch, 0.24f, 0.22f);
        Frame(s, SmoothDeep, FrontWall, FrontArch.Wider(0.44f), 0.2f, 0.18f);
        Keystone(s, SmoothTrim, FrontWall, FrontArch, 0.3f, 1.1f, 0.42f);
        foreach (float side in Sides)
        {
            float place = side * 2.62f;
            Slab(s, SmoothDeep, FrontWall, place - 0.46f, place + 0.46f, 0f, 0.42f, -0.03f, 0.4f, 0.035f);
            Slab(s, SmoothDeep.Times(1.1f), FrontWall, place - 0.41f, place + 0.41f, 0.421f, 0.5f, -0.03f, 0.37f, 0.03f);
        }
        Slab(s, SmoothDeep, FrontWall, -2.3f, 2.3f, 4f, 4.32f, -0.2f, 0.28f, 0.03f);
        Slab(s, SmoothDeep.Times(1.15f), FrontWall, -2.3f, 2.3f, 4.321f, 4.42f, -0.2f, 0.33f, 0.03f);
        for (int i = -3; i <= 3; i++) Rosette(s, SmoothTrim.Times(0.9f), FrontWall, i * 0.62f, 4.16f, 0.279f, 0.1f);
        Vector3 hub = FrontWall.At(0f, 4.3f, -0.2f), before = FrontWall.Out * 0.02f;
        foreach (float side in Sides)
        {
            Vector2[] curve = FrontArch.Side(side);
            Paint glass = Castle.Light.Times(0.4f);
            for (int i = 1; i < curve.Length - 1; i++)
            {
                Vector3 a = FrontWall.At(curve[i].x, curve[i].y, -0.2f), b = FrontWall.At(curve[i + 1].x, curve[i + 1].y, -0.2f);
                if (i == 6 || i == 12)
                {
                    s.Tube(Castle.Iron, 0.03f, 8, hub + before, a + before);
                    glass = Castle.Light.Times(R(0.36f, 0.46f));
                }
                // Panes in rings: a last ember just above the door, then night, and some that somebody has painted black.
                const int rings = 4;
                for (int r = 0; r < rings; r++)
                {
                    Vector3 In(Vector3 p, int ring) => Vector3.Lerp(hub, p, ring / (float)rings);
                    float own = Hash(i, r, side);
                    Paint pane = own > 0.86f ? Castle.Unlit.Times(0.3f) : r == 0 ? glass.Times(0.3f) : Moon.Times(Mathf.Lerp(0.16f, 0.42f, (i + r * 4f) / 30f) * (0.7f + 0.5f * own));
                    if (r == 0) Flat(s, pane, FrontWall.Out, hub, In(a, 1), In(b, 1));
                    else Flat(s, pane, FrontWall.Out, In(a, r), In(b, r), In(b, r + 1), In(a, r + 1));
                    if (r > 0) s.Beam(Castle.Iron, In(a, r) + before, In(b, r) + before, 0.014f, 0.02f);
                }
            }
        }
        s.Tube(Castle.Iron, 0.03f, 8, hub + before, FrontWall.At(0f, FrontArch.Top, -0.18f));
    }

    // A foot of dark stone along all walls, open at the doors.
    static void Plinth(Sculpt s)
    {
        const float doorEdge = 1.36f;
        var front = new List<Vector3> { V(SideX, 0f, SideDoor - doorEdge), V(SideX, 0f, 0f), V(FrontWay + doorEdge, 0f, 0f) };
        var beside = new List<Vector3> { V(FrontWay - doorEdge, 0f, 0f), V(3.08f, 0f, 0f) };
        var left = new List<Vector3> { V(-3.08f, 0f, 0f), V(-SideX, 0f, 0f), V(-SideX, 0f, SideDoor - doorEdge) };
        var back = new List<Vector3> { V(-SideX, 0f, SideDoor + doorEdge), V(-SideX, 0f, 19f), V(-8f, 0f, 27f), V(8f, 0f, 27f), V(SideX, 0f, 19f), V(SideX, 0f, SideDoor + doorEdge) };
        foreach (List<Vector3> path in new[] { front, beside, left, back })
            Extrude(s, Deep, path, H(0.14f, -0.01f), H(0.14f, 0.13f), H(0.138f, 0.142f), H(0.13f, 0.15f), H(0.118f, 0.153f), H(0.108f, 0.16f), H(0.106f, 0.172f), H(0.112f, 0.184f), H(0.112f, 0.2f), H(0.1f, 0.214f), H(0.078f, 0.222f), H(0.058f, 0.236f), H(0.045f, 0.256f), H(0.03f, 0.268f), H(-0.04f, 0.272f));
        // What the broom never reaches.
        foreach (List<Vector3> path in new[] { front, beside, left, back })
            for (int i = 0; i < path.Count - 1; i++)
            {
                Vector3 along = path[i + 1] - path[i];
                Stonework.Drift(s, SmoothDeep, new Stonework.WallFace(path[i], along, V(along.z, 0f, -along.x)), 0.15f, along.magnitude - 0.15f, 0.139f);
            }
    }

    // ---- Ceiling

    static float Vault(float x)
    {
        float t = Mathf.Abs(x) / SideX;
        return CeilingHeight + 0.3f - 3.6f * (0.25f * t + 0.75f * Mathf.Pow(t, 2.2f));
    }

    static Sculpt Ceiling()
    {
        var s = new Sculpt();
        const int columns = 78;
        Vector3 Facing(float x) => V(Vault(x + 0.05f) - Vault(x - 0.05f), -0.1f, 0f).normalized;
        for (int c = 0; c < columns; c++)
        {
            float x0 = Mathf.Lerp(-SideX, SideX, c / (float)columns), x1 = Mathf.Lerp(-SideX, SideX, (c + 1f) / columns), far = Mathf.Min(27f, 19f + (SideX - Mathf.Min(Mathf.Abs(x0), Mathf.Abs(x1))) * 8f / 5f);
            Quad(s, Deep, V(x0, Vault(x0), 0f), V(x1, Vault(x1), 0f), V(x1, Vault(x1), far), V(x0, Vault(x0), far), Facing(x0), Facing(x1), Facing(x1), Facing(x0));
        }

        // Seen from below: a roll between two hollows.
        Vector2[] Profile(float w, float h) => new[] { H(-1f, -0.6f), H(-1f, 0.3f), H(-0.72f, 0.36f), H(-0.52f, 0.62f), H(-0.38f, 0.68f), H(-0.24f, 0.93f), H(0f, 1f), H(0.24f, 0.93f), H(0.38f, 0.68f), H(0.52f, 0.62f), H(0.72f, 0.36f), H(1f, 0.3f), H(1f, -0.6f) }.Select(p => H(p.x * w, p.y * h)).ToArray();
        // No two ribs hang quite the same.
        void Rib(Vector3 from, Vector3 key, float thick)
        {
            float sag = R(-0.22f, 0.22f);
            Vector3 On(float t)
            {
                Vector3 at = Vector3.Lerp(from, key, t) + Vector3.forward * (sag * Mathf.Sin(t * Mathf.PI));
                at.y = Mathf.Lerp(from.y, Vault(at.x) - 0.1f, Mathf.Sin(Mathf.Clamp01(t * 2.4f) * Mathf.PI / 2f));
                return at;
            }
            (Vector3, Vector3, Vector3) Ring(float t)
            {
                Vector3 along = (On(Mathf.Min(1f, t + 0.01f)) - On(Mathf.Max(0f, t - 0.01f))).normalized, side = V(along.z, 0f, -along.x).normalized, down = Vector3.Cross(along, side).normalized;
                return (On(t), side, down.y > 0f ? -down : down);
            }
            StoneSweep(s, Smooth, Ring, (key - from).magnitude * 1.08f, 0.75f, 1, Profile(thick * 0.8f, thick));
        }
        void Boss(Vector3 key, float size)
        {
            s.Lathe(SmoothTrim, V(key.x, 13.98f, key.z), Vector3.up, 40, H(0f, 0.02f), H(size * 0.4f, 0.02f), H(size * 0.5f, 0.03f), H(size * 0.56f, 0.06f), H(size * 0.6f, 0.1f), H(size * 0.72f, 0.12f), H(size * 0.9f, 0.13f), H(size * 0.98f, 0.16f), H(size, 0.2f), H(size, 0.34f));
            Rosette(s, SmoothTrim.Times(1.1f), new Face(V(key.x, 14f, key.z), Vector3.right, Vector3.forward, Vector3.down), 0f, 0f, -0.012f, size * 0.42f);
        }
        void Corbel(Vector3 foot, Vector3 towards)
        {
            Square(s, SmoothDeep, foot + Vector3.down * 0.5f, Quaternion.identity, Vector3.zero, 0.05f, H(0.02f, 0f), H(0.09f, 0.03f), H(0.13f, 0.09f), H(0.14f, 0.15f), H(0.17f, 0.24f), H(0.23f, 0.33f), H(0.31f, 0.39f), H(0.33f, 0.4f), H(0.33f, 0.43f), H(0.36f, 0.45f), H(0.37f, 0.48f), H(0.37f, 0.56f), H(0.35f, 0.59f), H(0.1f, 0.6f));
            foreach (float degrees in new[] { -45f, 0f, 45f })
            {
                Vector3 way = Quaternion.Euler(0f, degrees, 0f) * towards;
                CarvedLeaf(s, SmoothTrim.Times(0.85f), foot + Vector3.down * 0.42f + way * 0.13f, way, 0.085f, 0.34f, 0.2f);
            }
        }

        Vector3[] bays = { V(0.1f, 14.1f, 1.9f), V(-0.12f, 14.1f, 7.6f), V(0.14f, 14.1f, 15.1f), V(-0.08f, 14.1f, 22.6f) };
        foreach (Vector3 bay in bays) Boss(bay, 0.42f);
        foreach (float side in Sides)
        {
            for (int i = 0; i < ColumnPlaces.Length; i++)
            {
                Vector3 top = V(side * RailX, 11.1f, ColumnPlaces[i]);
                Rib(top, V(0f, 14.1f, ColumnPlaces[i]), 0.27f);
                Rib(top, bays[i], 0.2f);
                Rib(top, bays[i + 1], 0.2f);
            }
            // From the walls, in between.
            foreach ((float x, float z, int bay) in new[] { (12.9f, 0.4f, 0), (12.95f, 7.6f, 1), (12.95f, 15.1f, 2), (10.6f, 22.7f, 3), (7.8f, 26.6f, 3) })
            {
                Vector3 foot = V(side * x, Vault(x) - 1f, z);
                Corbel(foot, V(-side, 0f, 0f));
                Rib(foot, bays[bay], 0.18f);
            }
        }
        foreach (float z in ColumnPlaces) Boss(V(0f, 14.1f, z), 0.34f);
        // Along the top, high enough to leave room for the chandelier.
        StoneSweep(s, Smooth, t => (V(0.03f * Mathf.Sin(t * 46f), 14.2f, t * 27f), Vector3.right, Vector3.down), 27f, 0.8f, 1, Profile(0.15f, 0.13f));
        return s;
    }

    // ---- Stairs

    // The line over the edges of the steps, without a kink at the ends.
    static float StepLine(float z)
    {
        float sum = 0f;
        for (int i = -2; i <= 2; i++) sum += Mathf.Clamp(Rise + (z + i * 0.15f - StairStart) * Rise / Going, Rise, Upstairs);
        return sum / 5f;
    }

    // The right railing of the stairs, from the post at the bottom up to the landing.
    static List<Vector3> StairRail()
    {
        var path = new List<Vector3>();
        Vector3 post = V(5f, Rise, 11.95f), bend = V(4.385f, Rise, 11.95f), start = V(HalfWidth(StairStart), Rise, StairStart);
        for (int i = 0; i < 12; i++) path.Add(Vector3.Lerp(Vector3.Lerp(post, bend, i / 12f), Vector3.Lerp(bend, start, i / 12f), i / 12f));
        for (int i = 0; i <= Steps; i++)
        {
            float z = StairStart + i * Going;
            path.Add(V(HalfWidth(z), StepLine(z), z));
        }
        return path;
    }

    // The side of a step: from its foot over the edge to the next one.
    static readonly (float z, float y)[] StepShape = { (0f, -0.035f), (0f, Rise - 0.085f), (-0.004f, Rise - 0.07f), (-0.014f, Rise - 0.059f), (-0.028f, Rise - 0.054f), (-0.037f, Rise - 0.046f), (-0.041f, Rise - 0.034f), (-0.04f, Rise - 0.02f), (-0.034f, Rise - 0.009f), (-0.024f, Rise - 0.002f), (-0.01f, Rise), (0.01f, Rise), (Going - 0.02f, Rise), (Going, Rise) };

    const float RunnerHalf = 1.6f, RunnerStart = 1f;

    static Sculpt Stairs()
    {
        var s = new Sculpt();
        const int across = 9;
        for (int i = 0; i < Steps; i++)
        {
            Paint stone = (i % 2 == 0 ? SmoothTrim : Smooth).Times(R(0.82f, 0.98f));
            float start = StairStart + i * Going, inner = RunnerHalf - 0.25f, outer = HalfWidth(start) + 0.02f;
            foreach (float side in Sides)
            {
                float chipAt = R(0.3f, 0.95f), chip = random.NextDouble() < 0.3 ? R(0.012f, 0.03f) : 0f, deep = R(0.008f, 0.018f);
                var points = new Vector3[StepShape.Length, across];
                for (int k = 0; k < StepShape.Length; k++)
                    for (int c = 0; c < across; c++)
                    {
                        float t = c / (across - 1f), x = Mathf.Lerp(inner, outer, t);
                        // Hollow where people walk beside the carpet, and here and there a piece off the edge.
                        float worn = k < 2 ? 0f : deep * Mathf.Exp(-Mathf.Pow((t - 0.45f) / 0.22f, 2f)), broken = k >= 5 && k <= 10 ? chip * Mathf.Exp(-Mathf.Pow((t - chipAt) / 0.06f, 2f)) : 0f;
                        points[k, side > 0f ? c : across - 1 - c] = V(side * x, i * Rise + StepShape[k].y - worn - broken * 0.6f, start + StepShape[k].z + broken);
                    }
                Skin(s, points, (r, c) => r < 1 ? stone.Times(0.8f) : stone);
            }
        }
        Carpet(s);

        List<Vector3> rail = StairRail();
        foreach (List<Vector3> path in new[] { rail, Mirror(rail) })
            Extrude(s, Deep, path, H(0.02f, -0.3f), H(0.1f, -0.3f), H(0.1f, -0.03f), H(0.103f, -0.01f), H(0.114f, 0.004f), H(0.13f, 0.014f), H(0.14f, 0.03f), H(0.143f, 0.05f), H(0.137f, 0.07f), H(0.122f, 0.082f), H(0.114f, 0.09f), H(0.112f, 0.105f), H(0.112f, 0.12f), H(0.104f, 0.134f), H(0.09f, 0.14f), H(-0.08f, 0.14f), H(-0.096f, 0.135f), H(-0.108f, 0.12f), H(-0.11f, 0.1f), H(-0.11f, 0.06f), H(-0.08f, 0.04f), H(-0.08f, -0.32f));
        foreach (float side in Sides) Below(s, side);
        Masonry(s, StairBack, -StairTop - 0.02f, StairTop + 0.02f, u => Underside, (u, v) => 1f, 0, LowArch);
        Low(s);

        foreach (float side in Sides)
        {
            Lantern(s, Newel(s, FootPost(side), 0.23f, 1.5f), 0.115f);
            Finial(s, Newel(s, V(side * StairTop, Upstairs - 0.5f, StairEnd), 0.17f, 1.72f), 0.17f);
        }
        return s;
    }

    static readonly Face StairBack = new Face(new Vector3(0f, 0f, StairEnd), Vector3.right, Vector3.up, Vector3.forward);
    static readonly Arch LowArch = new Arch(0f, LowHalf, 0f, LowHigh + 0.1f, LowHigh + 0.72f);

    // The way in to what lies under the hall: lower than all other doors, and somebody has scratched a sign over it.
    static void Low(Sculpt s)
    {
        Face f = StairBack;
        Opening(s, Deep, f, LowArch, PassageStart);
        Flat(s, Deep, f, -LowHalf, LowHalf, LowHigh, LowArch.Top, -0.18f);
        Slab(s, SmoothDeep, f, -LowHalf - 0.005f, LowHalf + 0.005f, LowHigh, LowHigh + 0.13f, -PassageStart, 0.03f, 0.02f);
        Frame(s, SmoothTrim, f, LowArch, 0.11f, 0.1f);
        Paint scratched = Paint.Of("#1d1a1f", 0.05f);
        foreach (Vector2[] line in ShopTools.Signs[3])
            for (int k = 1; k < line.Length; k++) Lean.Stroke(s, scratched, f.At(line[k - 1].x * 0.3f, LowHigh + 0.35f + line[k - 1].y * 0.3f, -0.177f), f.At(line[k].x * 0.3f, LowHigh + 0.35f + line[k].y * 0.3f, -0.177f), f.Out, 0.007f);
        // From behind the leaves to where the stair begins, as wide and as high as that is there.
        Vector3 Inner(float side, float v) => f.At(side * LowHalf, v, -PassageStart);
        Vector3 Outer(float side, float v) => f.At(side * RitualStair.Half, v, -RoomPlan.WallThick);
        foreach (float side in Sides) Splay(s, LowStone, Inner(side, 0f), Inner(side, LowHigh), Outer(side, 0f), Outer(side, RitualStair.Head), f.Right * -side, 5);
        Splay(s, LowStone, Inner(-1f, LowHigh), Inner(1f, LowHigh), Outer(-1f, RitualStair.Head), Outer(1f, RitualStair.Head), -f.Up, 4);
        // Not the floor of the hall: that ends a step before it.
        Flat(s, LowFlag, f.Up, f.At(-LowHalf, 0.007f, 0f), f.At(LowHalf, 0.007f, 0f), Inner(1f, 0.007f), Inner(-1f, 0.007f));
        Flat(s, LowFlag, f.Up, Inner(-1f, 0.007f), Inner(1f, 0.007f), Outer(1f, 0.007f), Outer(-1f, 0.007f));
    }

    // One carpet: from the front door over the dial, up the steps, and on to the great clock.
    static void Carpet(Sculpt s)
    {
        // Clear of the dial and of the most crooked flag.
        const float thin = 0.016f, lies = 0.0295f;
        const int floorRows = 118;
        // Fine at the border, where a pattern is woven in.
        float[] border = Enumerable.Range(0, 7).Select(i => 0.86f + i * 0.015f).Concat(new[] { 0.965f, 0.985f, 1f }).ToArray();
        float[] across = border.Select(q => -q).Reverse().Concat(Enumerable.Range(0, 11).Select(i => -0.75f + i * 0.15f)).Concat(border).ToArray();
        var rows = new List<Vector3[]>();
        // It never lies quite still: long soft folds, deeper away from the edges.
        float Fold(float x, float far) => (0.5f + 0.5f * Mathf.Sin(x * 2.1f + far * 1.7f) * Mathf.Sin(far * 3.1f - x * 1.3f)) * 0.009f * (1f - Mathf.Pow(x / RunnerHalf, 4f));
        void Row(float z, float y, Vector3 lift, float far) => rows.Add(across.Select(q =>
        {
            float x = q * RunnerHalf;
            return V(x, y - (Mathf.Abs(q) > 0.99f ? 0.007f : 0f), z) + lift * (1f + Fold(x, far) / thin);
        }).ToArray());

        for (int i = 0; i <= floorRows; i++)
        {
            float z = Mathf.Lerp(RunnerStart, StairStart - 0.075f, i / (float)floorRows);
            // One fold runs across, where everybody trips.
            float trip = 0.009f * Mathf.Exp(-Mathf.Pow((z - 11.7f) / 0.09f, 2f));
            Row(z, lies - thin + trip, Vector3.up * thin, z);
        }
        // Over the edge of every step, and hollow in the corner below it.
        (float z, float y, float outZ, float outY)[] drape = { (-0.075f, 0f, 0f, 1f), (-0.045f, 0.004f, -0.2f, 1f), (-0.024f, 0.016f, -0.7f, 0.7f), (-0.014f, 0.045f, -1f, 0.2f), (-0.036f, Rise - 0.055f, -1f, 0f), (-0.042f, Rise - 0.034f, -1f, 0f), (-0.041f, Rise - 0.016f, -1f, 0.3f), (-0.034f, Rise - 0.005f, -0.7f, 0.7f), (-0.018f, Rise, -0.3f, 1f), (0.01f, Rise, 0f, 1f), (0.15f, Rise, 0f, 1f) };
        for (int i = 0; i < Steps; i++)
            for (int k = i == 0 ? 1 : 0; k < drape.Length; k++)
            {
                float y = i * Rise + drape[k].y + (i == 0 && k < 3 ? 0.016f : 0f);
                Row(StairStart + i * Going + drape[k].z, y, V(0f, drape[k].outY, drape[k].outZ) * thin, i * 0.6f + k * 0.045f);
            }
        // On the landing it ends below the clock.
        for (int i = 1; i <= 12; i++) Row(StairEnd - 0.1f + i * 0.4f, Upstairs + 0.004f, Vector3.up * thin, i * 0.4f);

        var points = new Vector3[rows.Count, across.Length];
        for (int r = 0; r < rows.Count; r++)
            for (int c = 0; c < across.Length; c++) points[r, c] = rows[r][c];
        Paint[] shades = Enumerable.Range(0, 4).Select(i => Runner.Times(0.98f + 0.05f * i)).ToArray();
        Skin(s, points, (r, c) =>
        {
            float middle = Mathf.Abs(across[c] + across[c + 1]) / 2f;
            // Most feet go up the middle.
            if (middle < 0.86f || middle > 0.95f) return shades[middle < 0.35f ? 3 : middle < 0.55f ? 2 : middle < 0.75f ? 1 : 0];
            // A zigzag in the gold.
            int place = Mathf.Clamp((int)((middle - 0.86f) / 0.015f), 0, 5), wave = Mathf.Abs(r % 10 - 5);
            return place > 0 && place < 5 && place == wave ? Runner.Times(0.7f) : Border;
        });
        // The edges, down to what it lies on.
        for (int r = 0; r < rows.Count - 1; r++)
            foreach (int c in new[] { 0, across.Length - 1 })
            {
                Vector3 a = points[r, c], b = points[r + 1, c], down = Vector3.Cross(b - a, Vector3.right).normalized * -0.02f;
                Flat(s, Runner.Times(0.6f), c == 0 ? Vector3.left : Vector3.right + Vector3.back * 0.2f, a, b, b + down, a + down);
            }
        Flat(s, Runner.Times(0.6f), Vector3.back, V(-RunnerHalf, 0f, RunnerStart), V(RunnerHalf, 0f, RunnerStart), V(RunnerHalf, lies, RunnerStart), V(-RunnerHalf, lies, RunnerStart));

        // Loose threads at the end.
        for (float x = -RunnerHalf + 0.02f; x < RunnerHalf; x += R(0.012f, 0.035f))
        {
            float far = R(0.02f, 0.1f), aside = R(-0.03f, 0.03f);
            s.Tube(Runner.Times(R(0.8f, 1.4f)), new[] { V(x, lies - 0.006f, RunnerStart + 0.01f), V(x + aside * 0.3f, 0.018f, RunnerStart - far * 0.5f), V(x + aside, 0.012f, RunnerStart - far) }, _ => 0.0025f, 3);
        }
    }

    // Closed stone below the steps, with a small pointed niche at z 18.5.
    static void Below(Sculpt s, float side)
    {
        const int nicheFrom = 13, nicheTo = 17;
        List<Vector3> rail = StairRail(), line = Beside(rail, 0.02f, -0.2f);
        int first = line.Count - Steps - 1;
        for (int i = 0; i < line.Count - 1; i++)
        {
            bool isNiche = i == first + nicheFrom;
            if (i > first + nicheFrom && i < first + nicheTo) continue;
            Vector3 from = line[i], to = line[isNiche ? first + nicheTo : i + 1];
            from.x *= side;
            to.x *= side;
            Vector3 along = V(to.x - from.x, 0f, to.z - from.z), away = V(along.z, 0f, -along.x) * side;
            var f = new Face(V(from.x, 0f, from.z), along, Vector3.up, away);
            float length = along.magnitude;
            float TopAt(float u) => from.y + (to.y - from.y) * u / length;
            // Seen through the finest cracks between two pieces.
            if (!isNiche) Flat(s, Ashlar.Times(0.7f), f.Out, f.At(0f, 0f, -0.045f), f.At(length, 0f, -0.045f), f.At(length, to.y, -0.045f), f.At(0f, from.y, -0.045f));
            if (!isNiche)
            {
                Masonry(s, f, 0f, length, TopAt, (u, v) => 1f, 0);
                continue;
            }
            var niche = new Arch((18.5f - from.z) / along.z * length, 0.42f, 0.55f, 1.35f, 2.15f);
            float left = niche.U - niche.Half, right = niche.U + niche.Half;
            Masonry(s, f, 0f, length, TopAt, (u, v) => 1f, 0, niche);
            Opening(s, Deep, f, niche, 0.5f);
            Shrine(s, f, niche);
            Frame(s, SmoothTrim, f, niche, 0.1f, 0.09f);
            Slab(s, SmoothTrim, f, left - 0.22f, right + 0.22f, niche.Low - 0.14f, niche.Low, -0.03f, 0.16f, 0.02f);
        }
    }

    // For everybody who did not come back down: a few candles, and their light on the stone behind them.
    static void Shrine(Sculpt s, Face f, Arch niche)
    {
        const int up = 9, across = 7;
        const float back = 0.46f;
        float sill = niche.Low + 0.018f;
        int first = s.Count;
        for (int r = 0; r < up; r++)
            for (int c = 0; c < across; c++)
            {
                float u = Mathf.Lerp(-niche.Half, niche.Half, c / (across - 1f)), v = Mathf.Lerp(niche.Low, niche.Top, r / (up - 1f)), light = Mathf.Exp(-H(u / 0.36f, (v - niche.Low - 0.3f) / 0.5f).sqrMagnitude);
                s.Add(f.At(niche.U + u, v, -back), f.Out, Paint.Of("#a35a24", 0.1f, 0f, 1.3f * light).Times(Mathf.Lerp(0.12f, 1f, light)));
            }
        for (int r = 0; r < up - 1; r++)
            for (int c = 0; c < across - 1; c++)
            {
                int a = first + r * across + c;
                s.Triangle(a, a + 1, a + across + 1);
                s.Triangle(a, a + across + 1, a + across);
            }
        foreach ((float u, float d, float high, float thick) in new[] { (-0.26f, -0.3f, 0.2f, 0.034f), (-0.13f, -0.2f, 0.09f, 0.04f), (0.02f, -0.34f, 0.32f, 0.036f), (0.15f, -0.18f, 0.13f, 0.032f), (0.28f, -0.3f, 0.24f, 0.034f) })
            StairCandles.Candle(s, f.At(niche.U + u, sill, d), high, thick);
    }

    // Where the lowest posts of the stairs stand, and how high their lanterns burn.
    public static Vector3 FootPost(float side) => V(side * 5.12f, 0f, 11.95f);
    public const float LanternHeight = 1.72f;

    // A carved stone post: a foot, a shaft with a sunk panel and a flower on every side, and a moulded head. Gives back the middle of its top.
    static Vector3 Newel(Sculpt s, Vector3 foot, float half, float height)
    {
        Vector2[] Up(params Vector2[] shape) => shape.Select(p => H(p.x * half, p.y)).ToArray();
        float low = height * 0.17f, neck = height * 0.86f, shaft = half * 0.82f;
        Square(s, SmoothDeep, foot, Quaternion.identity, Vector3.zero, 0.02f, Up(H(1.24f, 0f), H(1.24f, low - 0.08f), H(1.2f, low - 0.06f), H(1.1f, low - 0.05f), H(1.06f, low - 0.03f), H(1.08f, low - 0.015f), H(1f, low), H(0.8f, low + 0.005f)));
        Square(s, SmoothTrim.Times(0.92f), foot, Quaternion.identity, Vector3.zero, 0.015f, new[] { H(shaft, low * 0.9f), H(shaft, neck + 0.02f) });
        Square(s, SmoothDeep, foot, Quaternion.identity, Vector3.zero, 0.02f, Up(H(0.8f, neck), H(0.92f, neck + 0.004f), H(0.96f, neck + 0.02f), H(0.92f, neck + 0.036f), H(0.88f, neck + 0.045f), H(0.92f, neck + 0.07f), H(1.05f, neck + 0.1f), H(1.18f, neck + 0.12f), H(1.22f, neck + 0.13f), H(1.22f, height - 0.02f), H(1.18f, height - 0.005f), H(0.4f, height)));
        for (int i = 0; i < 4; i++)
        {
            Vector3 outward = Quaternion.Euler(0f, i * 90f, 0f) * Vector3.forward;
            var f = new Face(foot + outward * shaft, Vector3.Cross(Vector3.up, outward), Vector3.up, outward);
            // A raised border around the panel.
            float edge = shaft * 0.8f, inner = shaft * 0.62f, bottom = low + 0.06f, top = neck - 0.05f, border = edge - inner;
            Slab(s, SmoothTrim, f, -edge, -inner, bottom, top, -0.01f, 0.016f, 0.006f);
            Slab(s, SmoothTrim, f, inner, edge, bottom, top, -0.01f, 0.016f, 0.006f);
            Slab(s, SmoothTrim, f, -inner, inner, bottom, bottom + border, -0.01f, 0.015f, 0.006f);
            Slab(s, SmoothTrim, f, -inner, inner, top - border, top, -0.01f, 0.015f, 0.006f);
            Rosette(s, SmoothTrim.Times(1.08f), f, 0f, Mathf.Lerp(bottom, top, 0.72f), 0.001f, inner * 0.8f);
        }
        return foot + Vector3.up * height;
    }

    // A turned ball on a neck.
    static void Finial(Sculpt s, Vector3 foot, float size) =>
        s.Lathe(SmoothTrim, foot + Vector3.down * 0.004f, Vector3.up, 28, new[] { H(0.75f, 0f), H(0.75f, 0.12f), H(0.6f, 0.2f), H(0.42f, 0.26f), H(0.4f, 0.36f), H(0.56f, 0.44f), H(0.78f, 0.62f), H(0.86f, 0.86f), H(0.8f, 1.1f), H(0.62f, 1.3f), H(0.36f, 1.42f), H(0.16f, 1.46f), H(0.18f, 1.54f), H(0.1f, 1.64f), H(0f, 1.67f) }.Select(p => p * size).ToArray());

    // An iron lantern that burns day and night: four panes, a small roof and a ring.
    static void Lantern(Sculpt s, Vector3 foot, float half)
    {
        const float low = 0.05f, high = 0.33f;
        Paint iron = Castle.Iron.Times(1.2f), glass = Castle.Light.Times(0.42f);
        Square(s, iron, foot + Vector3.down * 0.004f, Quaternion.identity, Vector3.zero, 0.008f, H(half * 1.15f, 0f), H(half * 1.15f, 0.02f), H(half * 0.9f, 0.035f), H(half * 1.05f, low), H(half * 0.5f, low + 0.004f));
        for (int i = 0; i < 4; i++)
        {
            Vector3 outward = Quaternion.Euler(0f, i * 90f, 0f) * Vector3.forward, right = Vector3.Cross(Vector3.up, outward);
            var f = new Face(foot + outward * (half * 0.86f), right, Vector3.up, outward);
            Flat(s, glass, f, -half * 0.86f, half * 0.86f, low, high);
            s.Prism(iron, foot + (outward + right) * (half * 0.88f) + Vector3.up * (low - 0.005f), H(0.011f, 0.011f), foot + (outward + right) * (half * 0.88f) + Vector3.up * high, H(0.011f, 0.011f));
            Slab(s, iron, f, -half * 0.8f, half * 0.8f, (low + high) / 2f - 0.006f, (low + high) / 2f + 0.006f, -0.004f, 0.008f, 0.003f);
            Slab(s, iron, f, -0.006f, 0.006f, low, high, -0.004f, 0.01f, 0.003f);
        }
        Square(s, iron, foot + Vector3.up * (high - 0.006f), Quaternion.identity, Vector3.zero, 0.008f, H(half * 0.7f, 0f), H(half * 1.22f, 0.002f), H(half * 1.25f, 0.014f), H(half * 0.95f, 0.05f), H(half * 0.55f, 0.1f), H(half * 0.28f, 0.13f), H(half * 0.28f, 0.15f), H(half * 0.1f, 0.16f));
        s.Tube(iron, Enumerable.Range(0, 17).Select(i => foot + Vector3.up * (high + 0.185f) + V(Mathf.Cos(i * Mathf.PI / 8f), Mathf.Sin(i * Mathf.PI / 8f), 0f) * 0.034f).ToArray(), _ => 0.006f, 7);
    }

    // ---- Railings and gallery

    // The same railing upstairs, from the stairs to the front: that way the hall is on the right of the path.
    static List<Vector3> UpstairsRail()
    {
        var path = new List<Vector3>();
        for (int i = GalleryRail.Length - 1; i >= 0; i--) path.Add(GalleryRail[i] + Vector3.up * Upstairs);
        return path;
    }

    static Sculpt Railings(List<Vector3> path)
    {
        var s = new Sculpt();
        foreach (List<Vector3> side in new[] { path, Mirror(path) }) Railing(s, side);
        return s;
    }

    // Slim iron bars between small stone posts. A few have had a hard life.
    static void Railing(Sculpt s, List<Vector3> path)
    {
        const float foot = 0.13f, rail = 0.9f, hand = 1.02f, tall = rail - foot;
        // Flat below, round in the palm.
        Vector2[] half = { H(0.026f, -0.03f), H(0.032f, -0.024f), H(0.032f, -0.012f), H(0.027f, -0.004f), H(0.034f, 0.002f), H(0.045f, 0.01f), H(0.05f, 0.022f), H(0.046f, 0.035f), H(0.034f, 0.045f), H(0.017f, 0.05f) };
        Vector2[] grip = half.Append(H(0f, 0.051f)).Concat(half.Reverse().Select(p => H(-p.x, p.y))).Append(half[0]).Select(p => p + H(0f, hand)).ToArray();
        Extrude(s, Castle.Iron.Times(1.3f), path, grip);
        Extrude(s, Castle.Iron, path, H(-0.026f, rail - 0.015f), H(0.026f, rail - 0.015f), H(0.03f, rail - 0.01f), H(0.03f, rail + 0.01f), H(0.026f, rail + 0.015f), H(-0.026f, rail + 0.015f), H(-0.03f, rail + 0.01f), H(-0.03f, rail - 0.01f), H(-0.026f, rail - 0.015f));
        Vector2[] turnedBar = { H(0.022f, 0f), H(0.012f, 0.04f), H(0.011f, 0.2f), H(0.023f, 0.235f), H(0.013f, 0.27f), H(0.027f, 0.38f), H(0.013f, 0.49f), H(0.022f, 0.52f), H(0.011f, 0.56f), H(0.013f, tall) };
        int number = random.Next(40);
        foreach ((Vector3 place, Vector3 along) in Walk(path, 0.19f))
        {
            number++;
            if (IsCovered(place)) continue;
            Vector3 forward = V(along.x, 0f, along.z).normalized, side = V(forward.z, 0f, -forward.x);
            Vector3 low = place + Vector3.up * foot, high = place + Vector3.up * rail + forward * R(-0.012f, 0.012f);
            if (number % 12 == 0)
            {
                Square(s, Smooth.Times(0.85f), low - Vector3.up * 0.06f, Quaternion.LookRotation(side), Vector3.zero, 0.012f, H(0.066f, 0f), H(0.066f, 0.12f), H(0.062f, 0.135f), H(0.052f, 0.14f), H(0.05f, 0.155f), H(0.044f, 0.165f), H(0.038f, 0.78f), H(0.044f, 0.8f), H(0.05f, 0.815f), H(0.05f, 0.835f), H(0.036f, 0.845f), H(0.036f, 0.93f));
                continue;
            }
            // One is gone, another has been leaned on.
            if (number % 61 == 0) continue;
            Paint iron = Castle.Iron.Times(R(1f, 1.5f));
            if (number % 47 == 0)
            {
                Vector3 push = side * 0.1f + forward * 0.05f;
                s.Tube(iron, Enumerable.Range(0, 11).Select(i => Vector3.Lerp(low, high, i / 10f) + push * Mathf.Sin(i / 10f * Mathf.PI)).ToArray(), _ => 0.012f, 10);
            }
            else s.Lathe(iron, low, high - low, 8, turnedBar);
        }
    }

    // Inside a post, a column or the wall.
    static bool IsCovered(Vector3 place)
    {
        if (Mathf.Abs(place.x) > SideX - 0.15f) return true;
        if (H(Mathf.Abs(place.x) - 5.12f, place.z - 11.95f).magnitude < 0.36f || H(Mathf.Abs(place.x) - StairTop, place.z - StairEnd).magnitude < 0.28f) return true;
        foreach (float z in ColumnPlaces)
            if (H(Mathf.Abs(place.x) - RailX, place.z - z).magnitude < 0.5f) return true;
        return false;
    }

    static Sculpt Gallery()
    {
        var s = new Sculpt();
        foreach (float side in Sides)
        {
            Vector3 On(Vector3 p, float y) => V(p.x * side, y, p.z);
            void Deck(Vector3 wall0, Vector3 wall1, Vector3 edge0, Vector3 edge1, int bays)
            {
                Vector3 At(float along, float across) => Vector3.Lerp(Vector3.Lerp(wall0, wall1, along), Vector3.Lerp(edge0, edge1, along), across);
                Flat(s, Deep, Vector3.down, On(wall0, Underside), On(wall1, Underside), On(edge1, Underside), On(edge0, Underside));
                for (int i = 0; i < bays; i++)
                {
                    float from = i / (float)bays, to = (i + 1f) / bays;
                    for (int k = 0; k < 2; k++) Stone(s, Flag.Times(R(0.75f, 1.05f)), R(0f, 0.006f), On(At(from, k / 2f), Upstairs), On(At(to, k / 2f), Upstairs), On(At(to, (k + 1f) / 2f), Upstairs), On(At(from, (k + 1f) / 2f), Upstairs));
                    if (i % 2 != 0) continue;
                    // A moulded beam under the floor.
                    Vector3 wall = On(At((from + to) / 2f, 0f), Underside), edge = On(At((from + to) / 2f, 0.97f), Underside), aside = Vector3.Cross((edge - wall).normalized, Vector3.up);
                    Sweep(s, new List<(Vector3, Vector3, Vector3)> { (wall, aside, Vector3.down), (edge, aside, Vector3.down) }, new[] { H(-0.12f, -0.02f), H(-0.12f, 0.08f), H(-0.112f, 0.092f), H(-0.095f, 0.096f), H(-0.088f, 0.11f), H(-0.08f, 0.135f), H(-0.06f, 0.15f), H(0.06f, 0.15f), H(0.08f, 0.135f), H(0.088f, 0.11f), H(0.095f, 0.096f), H(0.112f, 0.092f), H(0.12f, 0.08f), H(0.12f, -0.02f) }, _ => SmoothTrim.Times(0.8f));
                }
            }
            Vector3 corner = V(SideX, 0f, 19f);
            Deck(V(SideX, 0f, 0f), corner, GalleryRail[0], GalleryRail[1], 14);
            Deck(corner, V(8f, 0f, 27f), GalleryRail[1], GalleryRail[2], 6);
            foreach (float z in ColumnPlaces) Bracket(s, V(side * SideX, 0f, z), V(-side, 0f, 0f));
        }
        float frontHalf = GalleryRail[2].x;
        Vector3 Landing(float u, float v, float y) => Vector3.Lerp(V(Mathf.Lerp(-frontHalf, frontHalf, u), y, StairEnd), V(Mathf.Lerp(-8f, 8f, u), y, 27f), v);
        Flat(s, Deep, Vector3.down, Landing(0f, 0f, Underside), Landing(1f, 0f, Underside), Landing(1f, 1f, Underside), Landing(0f, 1f, Underside));
        for (int c = 0; c < 12; c++)
            for (int r = 0; r < 5; r++)
            {
                // The flags below the carpet lie low.
                float high = c >= 4 && c < 8 ? 0f : R(0f, 0.006f);
                Stone(s, Flag.Times(R(0.75f, 1.05f)), high, Landing(c / 12f, r / 5f, Upstairs), Landing((c + 1f) / 12f, r / 5f, Upstairs), Landing((c + 1f) / 12f, (r + 1f) / 5f, Upstairs), Landing(c / 12f, (r + 1f) / 5f, Upstairs));
            }

        List<Vector3> rail = UpstairsRail();
        foreach (List<Vector3> path in new[] { rail, Mirror(rail) })
        {
            Extrude(s, Ashlar, path, H(-0.1f, -0.42f), H(-0.08f, -0.46f), H(0.07f, -0.46f), H(0.095f, -0.455f), H(0.112f, -0.443f), H(0.118f, -0.425f), H(0.112f, -0.407f), H(0.1f, -0.396f), H(0.09f, -0.39f), H(0.09f, -0.02f));
            Extrude(s, SmoothTrim, path, H(0.08f, -0.03f), H(0.096f, -0.026f), H(0.104f, -0.014f), H(0.108f, 0f), H(0.122f, 0.01f), H(0.14f, 0.018f), H(0.15f, 0.032f), H(0.152f, 0.05f), H(0.146f, 0.066f), H(0.132f, 0.076f), H(0.126f, 0.088f), H(0.125f, 0.11f), H(0.12f, 0.126f), H(0.108f, 0.137f), H(0.09f, 0.14f), H(-0.08f, 0.14f), H(-0.094f, 0.135f), H(-0.1f, 0.12f), H(-0.1f, 0f));
            // Small blocks carry the edge.
            foreach ((Vector3 place, Vector3 along) in Walk(path, 0.55f))
            {
                var f = new Face(place, along, Vector3.up, V(along.z, 0f, -along.x));
                Slab(s, SmoothTrim.Times(R(0.8f, 0.92f)), f, -0.07f, 0.07f, -0.15f, -0.035f, 0.08f, 0.145f, 0.014f);
                Slab(s, SmoothTrim.Times(R(0.74f, 0.86f)), f, -0.055f, 0.055f, -0.22f, -0.151f, 0.08f, 0.118f, 0.014f);
            }
        }
        Cellar(s);
        return s;
    }

    // A curved stone that carries the gallery from the wall.
    static void Bracket(Sculpt s, Vector3 wall, Vector3 outward)
    {
        Vector3 across = Vector3.Cross(outward, Vector3.up).normalized;
        var rings = new List<(Vector3 at, Vector3 x, Vector3 y)>();
        const int pieces = 16;
        for (int i = 0; i <= pieces; i++)
        {
            float angle = i / (float)pieces * Mathf.PI / 2f;
            Vector3 at = wall + outward * (0.12f + 1.25f * (1f - Mathf.Cos(angle))) + Vector3.up * (3.7f + 1.24f * Mathf.Sin(angle));
            rings.Add((at, across, outward * Mathf.Cos(angle) - Vector3.up * Mathf.Sin(angle)));
        }
        Sweep(s, rings, new[] { H(-0.2f, -0.02f), H(-0.2f, 0.02f), H(-0.19f, 0.045f), H(-0.16f, 0.055f), H(-0.14f, 0.04f), H(-0.1f, 0.05f), H(-0.06f, 0.085f), H(0f, 0.1f), H(0.06f, 0.085f), H(0.1f, 0.05f), H(0.14f, 0.04f), H(0.16f, 0.055f), H(0.19f, 0.045f), H(0.2f, 0.02f), H(0.2f, -0.02f) }, _ => SmoothDeep);
        // Closed up to the wall and the floor of the gallery.
        foreach (float way in Sides)
            for (int i = 0; i < pieces; i++) Flat(s, SmoothDeep.Times(0.9f), across * way, wall + Vector3.up * 5.02f + across * (way * 0.18f), rings[i].at + across * (way * 0.18f), rings[i + 1].at + across * (way * 0.18f));
        Square(s, SmoothTrim.Times(0.85f), wall + Vector3.up * 3.42f, Quaternion.identity, Vector3.zero, 0.03f, H(0.02f, 0f), H(0.09f, 0.03f), H(0.12f, 0.1f), H(0.16f, 0.18f), H(0.23f, 0.24f), H(0.25f, 0.26f), H(0.25f, 0.32f), H(0.22f, 0.34f), H(0.1f, 0.345f));
    }

    // ---- Below the landing: low, dark, and somebody has put a table there

    static void Cellar(Sculpt s)
    {
        const float spring = 2.5f, top = 4.45f, wallTop = 4.93f;
        foreach (Vector3 foot in Pillars)
        {
            Vector2[] Up(params Vector2[] shape) => shape.Select(p => H(p.x * PillarHalf, p.y)).ToArray();
            Quaternion straight = Quaternion.identity;
            Square(s, SmoothDeep, foot, straight, Vector3.zero, 0.035f, Up(H(1.2f, 0f), H(1.2f, 0.28f), H(1.17f, 0.31f), H(1.1f, 0.325f), H(1.07f, 0.345f), H(1.08f, 0.37f), H(1.05f, 0.395f), H(0.95f, 0.4f)));
            for (int i = 0; i < 3; i++) Square(s, SmoothTrim.Times(R(0.84f, 1f)), foot + Vector3.up * (0.39f + i * 0.65f), straight, Vector3.zero, 0.05f, Up(H(0.92f, 0f), H(0.98f - i * 0.02f, 0.006f), H(1f - i * 0.02f, 0.025f), H(0.985f - i * 0.02f, 0.625f), H(0.965f - i * 0.02f, 0.644f), H(0.9f, 0.65f)));
            Square(s, SmoothDeep, foot + Vector3.up * 2.32f, straight, Vector3.zero, 0.035f, Up(H(0.9f, 0f), H(1f, 0.008f), H(1.03f, 0.03f), H(1f, 0.055f), H(0.96f, 0.07f), H(1f, 0.12f), H(1.08f, 0.17f), H(1.18f, 0.2f), H(1.25f, 0.215f), H(1.25f, 0.29f), H(1.2f, 0.3f), H(0.9f, 0.302f)));
            Square(s, Trim, foot + Vector3.up * 2.62f, straight, Vector3.zero, 0.04f, Up(H(0.95f, 0f), H(0.95f, wallTop - 2.62f)));
        }
        // A wall on an arch, seen from both sides.
        void Bridge(Vector3 from, Vector3 to, float half)
        {
            Vector3 along = to - from, across = V(along.z, 0f, -along.x).normalized;
            var arch = new Arch(along.magnitude / 2f, along.magnitude / 2f, spring - 0.01f, spring, top);
            foreach (float way in Sides)
            {
                var f = new Face(from + across * way * half, along, Vector3.up, across * way);
                foreach (float side in Sides)
                {
                    Vector2[] curve = arch.Side(side);
                    for (int i = 1; i < curve.Length - 1; i++)
                    {
                        Vector2 a = curve[i], b = curve[i + 1];
                        Flat(s, Ashlar, f.Out, f.At(a.x, a.y), f.At(b.x, b.y), f.At(b.x, wallTop), f.At(a.x, wallTop));
                        if (way > 0f) Flat(s, Deep, Vector3.down - f.Right * side, f.At(a.x, a.y), f.At(b.x, b.y), f.At(b.x, b.y, -2f * half), f.At(a.x, a.y, -2f * half));
                    }
                }
                Frame(s, SmoothTrim, f, arch, 0.11f, 0.08f);
            }
        }
        const float edge = PillarHalf * 0.9f;
        foreach (float side in Sides)
        {
            Bridge(V(side * (3.1f + edge), 0f, StairEnd), V(side * (7.6f - edge), 0f, StairEnd), 0.24f);
            Bridge(V(side * 7.6f, 0f, StairEnd + edge), V(side * 7.6f, 0f, 27f), 0.2f);
        }

        // Three crossing vaults: at every point the higher of two pointed tunnels.
        const float low = 2.75f, high = 4.88f;
        foreach ((float x0, float x1) in new[] { (-7.6f, -3.1f), (-3.1f, 3.1f), (3.1f, 7.6f) })
        {
            float Tunnel(float t) => Mathf.Pow(1f - Mathf.Abs(2f * t - 1f), 1f / 1.9f);
            Vector3 At(float u, float v, float drop) => V(Mathf.Lerp(x0, x1, u), Mathf.Lerp(low, high, Mathf.Max(Tunnel(u), Tunnel(v))) - drop, Mathf.Lerp(StairEnd + 0.05f, 27f, v));
            const int cells = 16;
            for (int c = 0; c < cells; c++)
                for (int r = 0; r < cells; r++)
                {
                    Vector3 a = At(c / (float)cells, r / (float)cells, 0f), b = At((c + 1f) / cells, r / (float)cells, 0f), d = At(c / (float)cells, (r + 1f) / cells, 0f), e = At((c + 1f) / cells, (r + 1f) / cells, 0f);
                    // Cut along the fold.
                    bool isRising = (c < cells / 2) == (r < cells / 2);
                    Flat(s, Deep, Vector3.down, a, b, isRising ? e : d);
                    if (isRising) Flat(s, Deep, Vector3.down, a, e, d);
                    else Flat(s, Deep, Vector3.down, b, e, d);
                }
            foreach (bool isBack in new[] { false, true })
            {
                var rib = new List<Vector3>();
                for (int i = 0; i <= 32; i++) rib.Add(At(isBack ? 1f - i / 32f : i / 32f, i / 32f, 0.02f));
                s.Tube(Smooth, rib, _ => 0.1f, 10);
            }
            Vector3 middle = At(0.5f, 0.5f, 0.2f);
            s.Lathe(SmoothTrim, middle, Vector3.up, 28, H(0f, 0f), H(0.08f, 0.004f), H(0.13f, 0.02f), H(0.15f, 0.05f), H(0.18f, 0.07f), H(0.2f, 0.1f), H(0.2f, 0.2f));
        }
        foreach (float x in Sides)
        {
            var rib = new List<Vector3>();
            for (int i = 0; i <= 32; i++) rib.Add(V(x * 3.1f, Mathf.Lerp(low, high, Mathf.Pow(1f - Mathf.Abs(i / 16f - 1f), 1f / 1.9f)), Mathf.Lerp(StairEnd + 0.05f, 27f, i / 32f)));
            s.Tube(Smooth, rib, _ => 0.13f, 12);
        }
        // Where the ribs come down on the back wall.
        foreach (float x in new[] { -7.6f, -3.1f, 3.1f, 7.6f }) Square(s, SmoothDeep, V(x, 2.2f, 26.92f), Quaternion.identity, V(0f, 0f, -0.08f), 0.03f, H(0.03f, 0f), H(0.1f, 0.03f), H(0.12f, 0.12f), H(0.15f, 0.28f), H(0.21f, 0.42f), H(0.25f, 0.48f), H(0.26f, 0.5f), H(0.26f, 0.63f), H(0.24f, 0.65f), H(0.1f, 0.652f));
    }

    // ---- Columns

    // Round drums on a heavy foot, not quite straight above each other.
    static Sculpt Columns()
    {
        var s = new Sculpt();
        const int sides = 48;
        foreach (float side in Sides)
            foreach (float z in ColumnPlaces)
            {
                Vector3 foot = V(side * RailX, 0f, z), lean = V(R(-0.05f, 0.05f), 0f, R(-0.05f, 0.05f));
                void Stack(float from, float to, int count, float r0, float r1)
                {
                    float step = (to - from) / count;
                    for (int i = 0; i < count; i++)
                    {
                        float low = Mathf.Lerp(r0, r1, i / (float)count), high = Mathf.Lerp(r0, r1, (i + 1f) / count);
                        Vector3 at = foot + Vector3.up * (from + i * step) + lean * (i / (float)count) + V(R(-0.01f, 0.01f), 0f, R(-0.01f, 0.01f));
                        // One drum sits tight on the next, another has lost its edge.
                        float under = Mathf.Lerp(0.008f, 0.045f, Stonework.Own(foot, i)), above = Mathf.Lerp(0.008f, 0.045f, Stonework.Own(foot, i + 9));
                        s.Lathe(Smooth.Times(R(0.84f, 1.02f)), at, Vector3.up, sides, H(low - 0.03f, 0f), H(low, under), H(high, step - above), H(high - 0.03f, step));
                    }
                }
                void Leaves(float from, float radius, float high, float reach)
                {
                    for (int i = 0; i < 16; i++)
                    {
                        // A low row, and a higher one that looks out between it.
                        bool isBehind = i % 2 == 1;
                        Vector3 outward = Quaternion.Euler(0f, i * 22.5f, 0f) * Vector3.forward;
                        CarvedLeaf(s, Smooth.Times(isBehind ? 0.9f : 1.04f), foot + lean + Vector3.up * from + outward * (radius - (isBehind ? 0.012f : 0f)), outward, isBehind ? 0.06f : 0.078f, isBehind ? high : high * 0.72f, isBehind ? reach : reach * 0.75f);
                    }
                }
                Quaternion straight = Quaternion.identity;
                Square(s, SmoothDeep, foot, straight, Vector3.zero, 0.03f, H(0.6f, 0f), H(0.6f, 0.2f), H(0.592f, 0.215f), H(0.575f, 0.222f), H(0.565f, 0.235f), H(0.562f, 0.25f), H(0.562f, 0.315f), H(0.55f, 0.335f), H(0.5f, 0.34f));
                s.Lathe(Smooth.Times(0.78f), foot + Vector3.up * 0.335f, Vector3.up, sides, H(0.52f, 0f), H(0.545f, 0.015f), H(0.555f, 0.045f), H(0.545f, 0.08f), H(0.515f, 0.1f), H(0.48f, 0.106f), H(0.455f, 0.12f), H(0.445f, 0.145f), H(0.452f, 0.165f), H(0.47f, 0.175f), H(0.475f, 0.195f), H(0.462f, 0.215f), H(0.435f, 0.226f), H(0.36f, 0.23f));
                Stack(0.55f, 4.3f, 3, 0.4f, 0.36f);
                s.Lathe(Smooth.Times(0.88f), foot + lean + Vector3.up * 4.26f, Vector3.up, sides, H(0.34f, 0f), H(0.39f, 0.008f), H(0.408f, 0.03f), H(0.4f, 0.055f), H(0.375f, 0.068f), H(0.365f, 0.09f), H(0.37f, 0.2f), H(0.4f, 0.33f), H(0.46f, 0.43f), H(0.54f, 0.49f), H(0.555f, 0.5f), H(0.555f, 0.54f));
                Leaves(4.33f, 0.37f, 0.42f, 0.17f);
                Square(s, SmoothDeep, foot + Vector3.up * 4.76f, straight, Vector3.zero, 0.03f, H(0.53f, 0f), H(0.555f, 0.005f), H(0.565f, 0.02f), H(0.565f, 0.09f), H(0.572f, 0.105f), H(0.59f, 0.115f), H(0.6f, 0.13f), H(0.6f, 0.26f));
                // Past the edge of the gallery.
                Square(s, SmoothTrim, foot + Vector3.up * 5f, straight, Vector3.zero, 0.03f, H(0.47f, 0f), H(0.47f, 0.4f));
                Square(s, SmoothDeep, foot + Vector3.up * 5.38f, straight, Vector3.zero, 0.03f, H(0.5f, 0f), H(0.5f, 0.18f), H(0.492f, 0.195f), H(0.47f, 0.202f), H(0.455f, 0.215f), H(0.45f, 0.24f), H(0.44f, 0.255f), H(0.4f, 0.26f));
                s.Lathe(Smooth.Times(0.78f), foot + Vector3.up * 5.635f, Vector3.up, sides, H(0.4f, 0f), H(0.425f, 0.012f), H(0.43f, 0.035f), H(0.42f, 0.058f), H(0.395f, 0.07f), H(0.38f, 0.085f), H(0.32f, 0.095f));
                Stack(5.7f, 10.5f, 4, 0.35f, 0.31f);
                s.Lathe(Smooth.Times(0.88f), foot + lean + Vector3.up * 10.46f, Vector3.up, sides, H(0.29f, 0f), H(0.34f, 0.008f), H(0.355f, 0.03f), H(0.345f, 0.055f), H(0.322f, 0.068f), H(0.315f, 0.09f), H(0.325f, 0.24f), H(0.37f, 0.4f), H(0.46f, 0.55f), H(0.54f, 0.62f), H(0.57f, 0.64f), H(0.575f, 0.68f), H(0.565f, 0.72f), H(0.57f, 0.74f), H(0.58f, 0.78f), H(0.58f, 1.6f));
                Leaves(10.54f, 0.318f, 0.52f, 0.2f);
            }
        return s;
    }

    // ---- Windows and doors

    static Sculpt Windows()
    {
        var s = new Sculpt();
        const int rows = 10;
        const float deep = 0.24f;
        foreach (float side in Sides)
        {
            Arch arch = WindowArch(side);
            Rect hole = arch.Around;
            Vector3 At(float across, float v, float d) => BackWall.At(arch.MiddleAt(v) + across * arch.HalfAt(v), v, d);
            Flat(s, Castle.Shadow, BackWall, hole.xMin, hole.xMax, hole.yMin, hole.yMax, -0.4f);
            for (int r = 0; r < rows; r++)
            {
                float v0 = Mathf.Lerp(arch.Low, arch.Top, r / (float)rows), v1 = Mathf.Lerp(arch.Low, arch.Top, (r + 1f) / rows);
                for (int c = 0; c < 2; c++)
                {
                    Vector3 a = At(c - 1f, v0, -deep), b = At(c, v0, -deep), d = At(c, v1, -deep), e = At(c - 1f, v1, -deep);
                    bool isBroken = side > 0f && r == 6 && c == 1, isDark = (r * 5 + c * 3 + (side < 0f ? 0 : 4)) % 9 == 0;
                    Paint glass = isDark ? Castle.Unlit : Castle.Light.Times(R(0.45f, 0.65f));
                    // Of one pane only two corners are left.
                    if (isBroken)
                    {
                        Flat(s, glass, BackWall.Out, a, Vector3.Lerp(a, b, 0.6f), Vector3.Lerp(a, e, 0.45f));
                        Flat(s, glass, BackWall.Out, d, Vector3.Lerp(d, b, 0.3f), Vector3.Lerp(d, e, 0.5f));
                    }
                    else Flat(s, glass, BackWall.Out, a, b, d, e);
                }
                if (r > 0) s.Beam(Castle.Iron, At(-1f, v0, -deep), At(1f, v0, -deep), 0.017f, 0.03f);
            }
            s.Beam(Deep, At(0f, arch.Low, -deep), At(0f, arch.Top - 0.04f, -deep), 0.035f, 0.06f);
            // Inside the opening, so that the wall next to the clock stays plain.
            Frame(s, SmoothTrim, BackWall, arch, 0.07f, -0.06f);
            Sill(s, BackWall, side < 0f ? hole.xMin - 0.12f : hole.xMin, side < 0f ? hole.xMax : hole.xMax + 0.12f, arch.Low, 0.24f);
        }
        return s;
    }

    // The planks, bars and knob of the castle door, from the hinge at u0 to the middle at u1.
    static void DoorLeaf(Sculpt s, Face f, float u0, float u1, float height, int planks, float half, float[] bars, float knob, bool isTwoSided)
    {
        float low = Mathf.Min(u0, u1), high = Mathf.Max(u0, u1), length = high - low, wide = length / planks, inwards = Mathf.Sign(u1 - u0);
        // The edges of the leaf. The planks lie on it.
        s.Prism(Plank.Times(0.6f), f.At((low + high) / 2f, 0.046f), H(length / 2f - 0.002f, half - 0.014f), f.At((low + high) / 2f, height - 0.014f), H(length / 2f - 0.002f, half - 0.014f), Quaternion.LookRotation(f.Out));
        foreach (float way in isTwoSided ? Sides : new[] { 1f })
        {
            var skin = new Face(f.At(0f, 0f, way * half), f.Right, f.Up, f.Out * way);
            float[] across = { 0f, 0.006f / wide, 0.14f, 0.23f, 0.32f, 0.41f, 0.5f, 0.59f, 0.68f, 0.77f, 0.86f, 1f - 0.006f / wide, 1f };
            const int rows = 11;
            for (int i = 0; i < planks; i++)
            {
                float left = low + i * wide, foot = R(0.03f, 0.045f), top = height - R(0f, 0.012f), own = R(0f, 30f), sunk = R(0f, 0.004f);
                var points = new Vector3[rows, across.Length];
                for (int r = 0; r < rows; r++)
                    for (int c = 0; c < across.Length; c++)
                    {
                        bool isEnd = r == 0 || r == rows - 1;
                        float q = across[c], v = Mathf.Lerp(foot, top, isEnd ? r / (rows - 1f) : 0.004f + 0.992f * (r - 1f) / (rows - 3f)), edge = isEnd ? 0f : Mathf.Min(q, 1f - q) * wide;
                        // Grooves that wander along the grain.
                        float grain = 0.0022f * Mathf.Sin(q * 34f + 1.6f * Mathf.Sin(v * 1.9f + own) + own) * Mathf.Clamp01(edge / 0.02f);
                        points[r, c] = skin.At(left + q * wide, v, -0.015f + Mathf.Sqrt(Mathf.Clamp01(edge / 0.012f)) * (0.015f - sunk) + grain);
                    }
                if (Vector3.Dot(Vector3.Cross(skin.Up, skin.Right), skin.Out) < 0f) Turn(points);
                Paint wood = Plank.Times(R(0.78f, 1.05f));
                Skin(s, points, (r, c) => wood);
            }

            foreach (float v in bars) Hinge(s, skin, u0, inwards, length, v + 0.02f * height, 0.02f * height);
            // Between the straps the planks are nailed.
            for (int i = 0; i < planks; i++)
                foreach (float v in new[] { 0.045f, 0.35f, 0.965f }) Nail(s, skin, low + (i + 0.5f) * wide, height * v, -0.003f, 0.013f);
            Lock(s, skin, Mathf.Lerp(u0, u1, 0.84f), height * 0.41f, knob);
        }
    }

    // A strap from the wall side that ends in a point, with a ring and two curls.
    static void Hinge(Sculpt s, Face f, float u0, float inwards, float length, float middle, float thick)
    {
        float start = u0 + inwards * length * 0.02f, end = u0 + inwards * length * 0.74f, ring = thick * 0.9f, eye = end + inwards * ring * 0.8f;
        bool isRight = inwards > 0f;
        float left = Mathf.Min(start, end), right = Mathf.Max(start, end), atLeft = thick * (isRight ? 1f : 0.55f), atRight = thick * (isRight ? 0.55f : 1f);
        Raised(s, Ironwork, f, new[] { H(left, middle - atLeft), H(right, middle - atRight), H(right, middle + atRight), H(left, middle + atLeft) }, -0.012f, 0.022f, 0.007f);
        Vector3[] Curve(int pieces, System.Func<float, Vector2> at) => Enumerable.Range(0, pieces + 1).Select(i => at(i / (float)pieces)).Select(p => f.At(p.x, p.y, 0.006f)).ToArray();
        s.Tube(Ironwork, Curve(14, t => H(eye + Mathf.Cos(t * 2f * Mathf.PI) * ring, middle + Mathf.Sin(t * 2f * Mathf.PI) * ring)), _ => 0.012f, 5);
        s.Lathe(Ironwork, f.At(eye + inwards * ring, middle, 0.008f), f.Right * inwards, 12, H(0.012f, 0f), H(0.022f, 0.025f), H(0.014f, 0.06f), H(0f, 0.1f));
        foreach (float turn in Sides) s.Tube(Ironwork, Curve(7, t => H(end - inwards * (0.02f + 0.075f * Mathf.Sin(t * 3.6f)), middle + turn * (thick * 0.5f + 0.055f * (1f - Mathf.Cos(t * 3.6f))))), t => Mathf.Lerp(0.012f, 0.006f, t), 4);
        for (int i = 0; i < 4; i++) Nail(s, f, u0 + inwards * length * (0.09f + i * 0.19f), middle, 0.0215f, 0.021f);
        // The pin it turns on.
        s.Lathe(Ironwork, f.At(start, middle - thick * 1.25f, 0.008f), Vector3.up, 12, H(0f, 0f), H(0.022f, 0.01f), H(0.022f, thick * 2.5f - 0.01f), H(0f, thick * 2.5f));
    }

    // Beaten iron, never quite the same.
    static void Nail(Sculpt s, Face f, float u, float v, float d, float size) =>
        s.Lathe(Ironwork.Times(R(1.1f, 1.6f)), f.At(u, v, d), f.Out, 7, H(size, 0f), H(size * 0.7f, size * 0.5f), H(0f, size * 0.68f));

    // A knob above a keyhole, on one iron plate.
    static void Lock(Sculpt s, Face f, float u, float v, float knob)
    {
        float plate = knob * 0.95f, key = v - knob * 1.75f;
        Slab(s, Ironwork, f, u - plate, u + plate, v - knob * 2.9f, v + knob * 1.45f, -0.012f, 0.016f, 0.006f);
        foreach (float x in Sides)
            foreach (float y in new[] { -2.6f, 1.15f }) Nail(s, f, u + x * plate * 0.75f, v + knob * y, 0.0155f, 0.008f);
        s.Lathe(Castle.Gold.Times(0.6f), f.At(u, key, 0.0155f), f.Out, 24, H(knob * 0.5f, 0f), H(knob * 0.48f, 0.005f), H(knob * 0.4f, 0.0105f), H(0f, 0.0105f));
        s.Lathe(Castle.Shadow, f.At(u, key + knob * 0.1f, 0.026f), f.Out, 16, H(knob * 0.15f, 0f), H(knob * 0.14f, 0.0105f), H(0f, 0.0105f));
        Slab(s, Castle.Shadow, f, u - knob * 0.06f, u + knob * 0.06f, key - knob * 0.32f, key + knob * 0.02f, 0.026f, 0.0365f, 0.001f);
        s.Lathe(Castle.Gold.Times(0.8f), f.At(u, v, 0.012f), f.Out, 24, H(knob * 0.93f, 0f), H(knob * 0.92f, knob * 0.12f), H(knob * 0.7f, knob * 0.26f), H(knob * 0.4f, knob * 0.45f), H(knob * 0.4f, knob * 0.66f), H(knob * 0.62f, knob * 0.84f), H(knob * 0.7f, knob * 1.05f), H(knob * 0.6f, knob * 1.26f), H(knob * 0.33f, knob * 1.38f), H(0f, knob * 1.4f));
    }

    // Hinge at x = 0, the leaf reaches to the middle.
    static Sculpt FrontDoor(float side)
    {
        var s = new Sculpt();
        DoorLeaf(s, new Face(Vector3.zero, Vector3.right, Vector3.up, Vector3.forward), -side * 0.006f, -side * 2.196f, 3.985f, 5, 0.06f, new[] { 0.6f, 2f, 3.3f }, 0.14f, true);
        return s;
    }

    // The seven ways out of the hall. Seen from the hall: where it stands on the floor against the wall.
    static readonly (string name, string port, Vector3 at, float turn)[] WaysOut =
    {
        ("Side door L", "Left", new Vector3(-SideX, 0f, SideDoor), -90f),
        ("Side door R", "Right", new Vector3(SideX, 0f, SideDoor), 90f),
        ("Upper door L", "UpperLeft", new Vector3(-LandingDoor, Upstairs, 27f), 0f),
        ("Upper door R", "UpperRight", new Vector3(LandingDoor, Upstairs, 27f), 0f),
        (LowDoor, "Under", new Vector3(0f, 0f, StairEnd), 180f),
        // Beside the front door, one on the gallery and one below it: only in the scene of the nights they lead somewhere.
        ("Front way L", "FrontLeft", new Vector3(-GalleryWay, Upstairs, 0f), 180f),
        ("Front way R", "FrontRight", new Vector3(FrontWay, 0f, 0f), 180f)
    };

    // In the space of the hall itself, so from the front doorway.
    public static readonly RoomPlan Plan = new RoomPlan
    {
        Name = "Hall",
        Size = new Vector3(2f * SideX, CeilingHeight, 27f),
        Ports = WaysOut.Select(way => new RoomPlan.Port(way.port, way.at + Quaternion.Euler(0f, way.turn, 0f) * Vector3.forward * RoomPlan.WallThick, way.turn)).ToArray()
    };

    const float LeafHinge = 0.94f, LeafHalf = 0.05f, LeafFront = 0.12f, LintelLow = 2.87f, PassageStart = 0.22f;

    // Both leaves, seen from the hall. They turn on their front edge, so that they can open into the hall.
    static void RoomDoor(Model model, string name, Vector3 at, float turn)
    {
        Transform door = model.Joint(name, null, at, Quaternion.Euler(0f, turn, 0f));
        foreach (float side in Sides)
        {
            var s = new Sculpt();
            DoorLeaf(s, new Face(V(0f, 0f, LeafHalf), Vector3.right, Vector3.up, Vector3.back), side * -0.003f, side * -(LeafHinge - 0.0015f), LintelLow - 0.012f, 3, LeafHalf, new[] { 0.42f, 1.5f, 2.4f }, 0.075f, true);
            model.Part(side < 0f ? "Leaf L" : "Leaf R", door, V(side * LeafHinge, 0f, LeafFront), s);
        }
    }

    // Both leaves of the low door, at either end of the way through the wall. The other side of it hangs in RitualStair.
    public static void LowLeaves(Model model, Transform parent, float z)
    {
        random ??= new System.Random(28);
        const float hinge = LowHalf - 0.008f;
        foreach (float side in Sides)
        {
            var s = new Sculpt();
            DoorLeaf(s, new Face(V(0f, 0f, LeafHalf), Vector3.right, Vector3.up, Vector3.back), side * -0.003f, side * -(hinge - 0.0015f), LowHigh - 0.012f, 3, LeafHalf, new[] { 0.36f, 1.22f, 2.08f }, 0.07f, true);
            model.Part(side < 0f ? "Leaf L" : "Leaf R", parent, V(side * hinge, 0f, z), s);
        }
    }

    // What stays where it is: the stone around the doors and the way through the wall.
    static Sculpt RoomDoors()
    {
        var s = new Sculpt();
        foreach (float side in Sides)
        {
            if (side < 0f) Doorway(s, SideWall(side), SideArch(side));
            Doorway(s, BackWall, RoomArch(side * LandingDoor, Upstairs));
            Doorway(s, FrontWall, FrontWayArch(side));
        }
        return s;
    }

    static void Doorway(Sculpt s, Face f, Arch arch)
    {
        float left = arch.U - arch.Half, right = arch.U + arch.Half, top = arch.Low + LintelLow;
        Flat(s, Deep, f, left, right, top, arch.Top, -0.18f);
        Slab(s, SmoothDeep, f, left - 0.005f, right + 0.005f, top, top + 0.15f, -PassageStart, 0.03f, 0.02f);
        Slab(s, SmoothDeep.Times(1.15f), f, left - 0.005f, right + 0.005f, top + 0.151f, top + 0.22f, -PassageStart, 0.06f, 0.02f);
        Rosette(s, SmoothTrim, f, arch.U, top + 0.58f, -0.185f, 0.24f);
        Frame(s, SmoothTrim, f, arch, 0.17f, 0.158f);
        Keystone(s, SmoothTrim, f, arch, 0.16f, 0.52f, 0.29f);
        foreach (float side in Sides)
        {
            float place = arch.U + side * 1.17f;
            Slab(s, SmoothDeep, f, place - 0.21f, place + 0.21f, arch.Low, arch.Low + 0.36f, -0.03f, 0.3f, 0.025f);
            Slab(s, SmoothDeep.Times(1.1f), f, place - 0.19f, place + 0.19f, arch.Low + 0.361f, arch.Low + 0.43f, -0.03f, 0.27f, 0.025f);
        }
        // The leaves shut against a narrow edge.
        foreach (float side in Sides) Slab(s, SmoothDeep, new Face(f.At(arch.U + side * arch.Half, arch.Low, 0f), f.Out, f.Up, f.Right * -side), -PassageStart - 0.03f, -PassageStart - 0.003f, 0f, LintelLow, -0.03f, 0.022f, 0.005f);
        Slab(s, SmoothDeep, new Face(f.At(arch.U, top, 0f), f.Right, f.Out, -f.Up), -arch.Half, arch.Half, -PassageStart - 0.03f, -PassageStart - 0.003f, -0.03f, 0.022f, 0.005f);
        Passage(s, f, arch);
    }

    // Behind the door the way gets wider, to the size at which every room begins.
    static void Passage(Sculpt s, Face f, Arch arch)
    {
        const float wide = RoomPlan.HoleWide / 2f;
        float ground = arch.Low, near = arch.Low + LintelLow, far = arch.Low + RoomPlan.HoleHigh;
        Vector3 Inner(float side, float v) => f.At(arch.U + side * arch.Half, v, -PassageStart);
        Vector3 Outer(float side, float v) => f.At(arch.U + side * wide, v, -RoomPlan.WallThick);
        foreach (float side in Sides) Splay(s, SmoothDeep.Times(1.25f), Inner(side, ground), Inner(side, near), Outer(side, ground), Outer(side, far), f.Right * -side, 7);
        Splay(s, SmoothDeep.Times(1.1f), Inner(-1f, near), Inner(1f, near), Outer(-1f, far), Outer(1f, far), -f.Up, 7);
        // One worn flag, from the threshold to the floor of the room.
        Flat(s, SmoothDeep, -f.Out, Inner(-1f, ground), Inner(1f, ground), Inner(1f, ground + 0.018f), Inner(-1f, ground + 0.018f));
        Flat(s, Flag.Times(0.8f), f.Up, Inner(-1f, ground), Inner(1f, ground), Outer(1f, ground), Outer(-1f, ground));
    }

    // A slanting side of the way through, in cut stones that all run from the door to the edge of the hole.
    static void Splay(Sculpt s, Paint paint, Vector3 inner0, Vector3 inner1, Vector3 outer0, Vector3 outer1, Vector3 towards, int stones)
    {
        Vector3 along = (inner1 - inner0).normalized, across = outer0 - inner0;
        across = (across - along * Vector3.Dot(across, along)).normalized;
        Vector3 away = Vector3.Cross(along, across);
        var f = new Face(inner0, along, across, Vector3.Dot(away, towards) > 0f ? away : -away);
        // The stones keep back from the edge: nothing may come through into the room.
        Flat(s, paint.Times(0.6f), f.Out, inner0, inner1, outer1, outer0);
        Vector2 Place(float along01, float across01)
        {
            Vector3 at = Vector3.Lerp(Vector3.Lerp(inner0, inner1, along01), Vector3.Lerp(outer0, outer1, along01), across01) - f.Origin;
            return H(Vector3.Dot(at, f.Right), Vector3.Dot(at, f.Up));
        }
        for (int i = 0; i < stones; i++)
        {
            float from = i / (float)stones + 0.004f, to = (i + 1f) / stones - 0.004f;
            Raised(s, paint.Times(R(0.82f, 1.08f)), f, new[] { Place(from, 0.01f), Place(to, 0.01f), Place(to, 0.94f), Place(from, 0.94f) }, -0.01f, R(0.011f, 0.015f), 0.01f);
        }
    }
}
