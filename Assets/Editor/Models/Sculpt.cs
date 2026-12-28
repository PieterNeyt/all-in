using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// Collects the geometry of one part. Metres, y up, z forward, around the joint it turns on.
public partial class Sculpt
{
    List<Vector3> points = new List<Vector3>(), normals = new List<Vector3>();
    List<Color> colors = new List<Color>();
    List<Vector4> surfaces = new List<Vector4>(), seconds = new List<Vector4>();
    List<int> triangles = new List<int>();

    public int Add(Vector3 point, Vector3 normal, Paint paint)
    {
        points.Add(point);
        normals.Add(normal);
        colors.Add(paint.Color);
        surfaces.Add(new Vector4(paint.Gloss, paint.Metal, paint.Glow, paint.Scale));
        seconds.Add(new Vector4(paint.Second.r, paint.Second.g, paint.Second.b, (float)paint.Pattern));
        return points.Count - 1;
    }

    // Turns the triangle so that it faces the way its corners look.
    public void Triangle(int a, int b, int c)
    {
        Vector3 facing = Vector3.Cross(points[b] - points[a], points[c] - points[a]);
        if (facing.sqrMagnitude < 1e-18f) return;
        if (Vector3.Dot(facing, normals[a] + normals[b] + normals[c]) < 0f) (b, c) = (c, b);
        triangles.Add(a);
        triangles.Add(b);
        triangles.Add(c);
    }

    // As it is told, also when there is nothing of it to see yet.
    public void Exactly(int a, int b, int c) => triangles.AddRange(new[] { a, b, c });

    // For leaves and grass, which are thinner than anything.
    public void BothSides(int a, int b, int c) => triangles.AddRange(new[] { a, b, c, a, c, b });

    void Grid(int first, int rows, int columns)
    {
        for (int r = 0; r < rows - 1; r++)
            for (int c = 0; c < columns - 1; c++)
            {
                int a = first + r * columns + c, b = a + columns;
                Triangle(a, b, b + 1);
                Triangle(a, b + 1, a + 1);
            }
    }

    public void Sheet(Paint paint, Func<float, float, (Vector3 point, Vector3 normal)> at, int rows, int columns)
    {
        int first = points.Count;
        for (int r = 0; r < rows; r++)
            for (int c = 0; c < columns; c++)
            {
                (Vector3 point, Vector3 normal) = at(r / (rows - 1f), c / (columns - 1f));
                Add(point, normal, paint);
            }
        Grid(first, rows, columns);
    }

    public void Box(Paint paint, Vector3 center, Vector3 half, float round = 0.01f, Quaternion? turn = null, int steps = 2)
    {
        Quaternion rotation = turn ?? Quaternion.identity;
        round = Mathf.Min(round, Mathf.Min(half.x, Mathf.Min(half.y, half.z)));
        Vector3 inner = half - Vector3.one * round;
        int count = 2 * (steps + 1);
        // From the edge of a face to its flat middle and on to the other edge.
        float Step(int i) => i <= steps ? (float)i / steps - 1f : (float)(i - steps - 1) / steps;
        for (int axis = 0; axis < 3; axis++)
            foreach (float side in new[] { -1f, 1f })
            {
                int first = points.Count;
                for (int r = 0; r < count; r++)
                    for (int c = 0; c < count; c++)
                    {
                        var direction = new Vector3();
                        direction[axis] = side;
                        direction[(axis + 1) % 3] = Mathf.Tan(Step(r) * Mathf.PI / 4f);
                        direction[(axis + 2) % 3] = Mathf.Tan(Step(c) * Mathf.PI / 4f);
                        direction.Normalize();
                        var corner = new Vector3();
                        corner[axis] = side * inner[axis];
                        corner[(axis + 1) % 3] = (r <= steps ? -1f : 1f) * inner[(axis + 1) % 3];
                        corner[(axis + 2) % 3] = (c <= steps ? -1f : 1f) * inner[(axis + 2) % 3];
                        Add(center + rotation * (corner + direction * round), rotation * direction, paint);
                    }
                Grid(first, count, count);
            }
    }

    // Straight block of 12 triangles that may narrow or shift towards the top. Half sizes: x across, y deep.
    public void Prism(Paint paint, Vector3 foot, Vector2 footHalf, Vector3 top, Vector2 topHalf, Quaternion? turn = null)
    {
        Quaternion rotation = turn ?? Quaternion.identity;
        Vector3 rise = top - foot, middle = foot + rotation * (rise / 2f);
        Vector3 Corner(int x, int y, int z)
        {
            Vector2 half = y == 0 ? footHalf : topHalf;
            return foot + rotation * ((y == 0 ? Vector3.zero : rise) + new Vector3((x * 2 - 1) * half.x, 0f, (z * 2 - 1) * half.y));
        }
        void Side(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            Vector3 normal = (Vector3.Cross(b - a, c - a) + Vector3.Cross(c - a, d - a)).normalized;
            if (Vector3.Dot(normal, (a + b + c + d) / 4f - middle) < 0f) normal = -normal;
            int first = Add(a, normal, paint);
            Add(b, normal, paint);
            Add(c, normal, paint);
            Add(d, normal, paint);
            Triangle(first, first + 1, first + 2);
            Triangle(first, first + 2, first + 3);
        }
        for (int s = 0; s < 2; s++)
        {
            Side(Corner(s, 0, 0), Corner(s, 1, 0), Corner(s, 1, 1), Corner(s, 0, 1));
            Side(Corner(0, 0, s), Corner(0, 1, s), Corner(1, 1, s), Corner(1, 0, s));
            Side(Corner(0, s, 0), Corner(1, s, 0), Corner(1, s, 1), Corner(0, s, 1));
        }
    }

    public void Beam(Paint paint, Vector3 from, Vector3 to, float across, float deep) =>
        Prism(paint, from, new Vector2(across, deep), from + Vector3.up * (to - from).magnitude, new Vector2(across, deep), Quaternion.FromToRotation(Vector3.up, to - from));

    // Turned around an axis. Profile: x = radius, y = height, walked from bottom to top along the outside.
    public void Lathe(Paint paint, Vector3 origin, Vector3 axis, int sides, params Vector2[] profile)
    {
        axis.Normalize();
        Vector3 x = Vector3.Cross(axis, Mathf.Abs(axis.y) > 0.9f ? Vector3.right : Vector3.up).normalized, y = Vector3.Cross(axis, x);
        Vector2 Slope(int i) => new Vector2(profile[i + 1].y - profile[i].y, profile[i].x - profile[i + 1].x).normalized;
        for (int i = 0; i < profile.Length - 1; i++)
        {
            int first = points.Count;
            for (int k = 0; k < 2; k++)
            {
                // Steps that nearly line up are one round surface, the others keep their edge.
                Vector2 slope = Slope(i);
                int beside = i + k * 2 - 1;
                if (beside >= 0 && beside < profile.Length - 1 && Vector2.Dot(slope, Slope(beside)) > 0.8f) slope = (slope + Slope(beside)).normalized;
                for (int s = 0; s <= sides; s++)
                {
                    float angle = 2f * Mathf.PI * s / sides;
                    Vector3 outward = x * Mathf.Cos(angle) + y * Mathf.Sin(angle);
                    Add(origin + axis * profile[i + k].y + outward * profile[i + k].x, outward * slope.x + axis * slope.y, paint);
                }
            }
            Grid(first, 2, sides + 1);
        }
    }

    // A round cord with closed ends; radius from 0 to 1 along the path.
    public void Tube(Paint paint, IReadOnlyList<Vector3> path, Func<float, float> radius, int sides = 8)
    {
        if (path.Count < 2) throw new ArgumentException("A tube needs two points.");
        Vector3 Along(int i) => (path[Mathf.Min(i + 1, path.Count - 1)] - path[Mathf.Max(i - 1, 0)]).normalized;
        Vector3 start = Along(0), end = Along(path.Count - 1), side = Vector3.Cross(start, Mathf.Abs(start.y) > 0.9f ? Vector3.right : Vector3.up).normalized;
        int first = points.Count, rows = 0;
        void Ring(Vector3 middle, Vector3 along, float size, float lean)
        {
            side = (side - along * Vector3.Dot(side, along)).normalized;
            Vector3 up = Vector3.Cross(along, side);
            for (int s = 0; s <= sides; s++)
            {
                float angle = 2f * Mathf.PI * s / sides;
                Vector3 outward = side * Mathf.Cos(angle) + up * Mathf.Sin(angle);
                Add(middle + outward * size, (outward * Mathf.Sqrt(1f - lean * lean) + along * lean).normalized, paint);
            }
            rows++;
        }
        void Cap(Vector3 middle, Vector3 along, float size, float degrees, float way)
        {
            float angle = degrees * Mathf.Deg2Rad;
            Ring(middle + along * (way * size * Mathf.Sin(angle)), along, size * Mathf.Cos(angle) + 1e-5f, way * Mathf.Sin(angle));
        }
        foreach (float degrees in new[] { 90f, 60f, 30f }) Cap(path[0], start, radius(0f), degrees, -1f);
        for (int i = 0; i < path.Count; i++) Ring(path[i], Along(i), radius(i / (path.Count - 1f)), 0f);
        foreach (float degrees in new[] { 30f, 60f, 90f }) Cap(path[path.Count - 1], end, radius(1f), degrees, 1f);
        Grid(first, rows, sides + 1);
    }

    public void Tube(Paint paint, float radius, int sides, params Vector3[] path) => Tube(paint, path, _ => radius, sides);

    // Paints over what is there from this point on.
    public void Shade(int from, Func<Vector3, Vector3, Color, Color> how)
    {
        for (int i = from; i < points.Count; i++) colors[i] = how(points[i], normals[i], colors[i]);
    }

    // The same for both colours of a pattern, so that a stain also covers what is printed on it.
    public void Stain(int from, Func<Vector3, Vector3, Color, Color> how)
    {
        Shade(from, how);
        for (int i = from; i < points.Count; i++)
        {
            Color second = how(points[i], normals[i], new Color(seconds[i].x, seconds[i].y, seconds[i].z));
            seconds[i] = new Vector4(second.r, second.g, second.b, seconds[i].w);
        }
    }

    // Everything from this point on goes to another place.
    public void Move(int from, Vector3 place, Quaternion turn, float size)
    {
        for (int i = from; i < points.Count; i++) (points[i], normals[i]) = (place + turn * (points[i] * size), turn * normals[i]);
    }

    // Points and normals from this one on go where they are told.
    public void Reshape(int from, int to, Func<Vector3, Vector3, (Vector3 point, Vector3 normal)> how)
    {
        for (int i = from; i < to; i++) (points[i], normals[i]) = how(points[i], normals[i]);
    }

    // Another shape of the same thing: its points hang together in the same way.
    public void TrianglesOf(Sculpt other) => triangles = new List<int>(other.triangles);

    public int Count => points.Count;

    public List<Vector3> Points => points;

    public List<Vector3> Normals => normals;

    // By squares of the floor of about this size. What hangs together stays together, so no slit can open.
    public IEnumerable<Sculpt> Apart(float square)
    {
        Vector3 low = points[0], high = low;
        foreach (Vector3 point in points) (low, high) = (Vector3.Min(low, point), Vector3.Max(high, point));
        int wide = Mathf.Max(1, Mathf.RoundToInt((high.x - low.x) / square)), deep = Mathf.Max(1, Mathf.RoundToInt((high.z - low.z) / square));
        var root = new int[points.Count];
        var spots = new Dictionary<Vector3Int, int>();
        int Root(int p) { while (root[p] != p) p = root[p] = root[root[p]]; return p; }
        for (int i = 0; i < root.Length; i++)
        {
            Vector3Int spot = Vector3Int.RoundToInt(points[i] * 5000f);
            if (!spots.TryGetValue(spot, out root[i])) spots[spot] = root[i] = i;
        }
        for (int t = 0; t < triangles.Count; t += 3) root[Root(triangles[t])] = root[Root(triangles[t + 1])] = Root(triangles[t + 2]);
        var boxes = new Dictionary<int, (Vector3 low, Vector3 high)>();
        for (int i = 0; i < root.Length; i++) boxes[Root(i)] = boxes.TryGetValue(Root(i), out var box) ? (Vector3.Min(box.low, points[i]), Vector3.Max(box.high, points[i])) : (points[i], points[i]);
        var pieces = new SortedDictionary<int, Sculpt>();
        var place = new Dictionary<int, int>();
        foreach (int corner in triangles)
        {
            var box = boxes[Root(corner)];
            Vector3 middle = (box.low + box.high) / 2f - low;
            int own = Mathf.Min((int)(middle.x / (high.x - low.x) * wide), wide - 1) * deep + Mathf.Min((int)(middle.z / (high.z - low.z) * deep), deep - 1);
            if (!pieces.TryGetValue(own, out Sculpt piece)) pieces[own] = piece = new Sculpt();
            if (!place.TryGetValue(corner, out int at))
            {
                place[corner] = at = piece.Count;
                piece.points.Add(points[corner]);
                piece.normals.Add(normals[corner]);
                piece.colors.Add(colors[corner]);
                piece.surfaces.Add(surfaces[corner]);
                piece.seconds.Add(seconds[corner]);
            }
            piece.triangles.Add(at);
        }
        return pieces.Values;
    }

    // Takes out every triangle that nobody would miss. The first one has the triangles, the others are the same thing in another shape.
    public static void Lighten(float worth, params Sculpt[] poses)
    {
        Sculpt first = poses[0];
        Vector3 low = first.points[0], high = low;
        foreach (Vector3 point in first.points) (low, high) = (Vector3.Min(low, point), Vector3.Max(high, point));
        float size = (high - low).magnitude, fine = Slim.Fine(size) / worth;
        int budget = Mathf.RoundToInt(Slim.Budget(size) * worth);
        // What changes shape brings its own soft normals.
        if (poses.Length == 1)
        {
            Vector3[] soft = Slim.Soften(first.points.ToArray(), first.normals.ToArray(), first.triangles);
            first.normals.Clear();
            first.normals.AddRange(soft);
        }
        var slim = new Slim(Array.ConvertAll(poses, p => p.points.ToArray()), first.normals.ToArray(), new[] { first.colors.ConvertAll(c => (Vector4)c).ToArray(), first.surfaces.ToArray(), first.seconds.ToArray() }, first.triangles);
        slim.To(fine);
        // Too much for its size: then the surface may move a little further, in a hall more than on a lamp.
        slim.To(Mathf.Clamp(0.0015f * size / worth, fine, fine * 4f), budget);

        int[] left = slim.Triangles(), place = new int[first.points.Count];
        var kept = new List<int>();
        foreach (int i in left) place[i] = 1;
        for (int i = 0; i < place.Length; i++)
        {
            if (place[i] == 0) continue;
            place[i] = kept.Count;
            kept.Add(i);
        }
        first.triangles.Clear();
        foreach (int i in left) first.triangles.Add(place[i]);
        void Keep<T>(List<T> all)
        {
            if (all.Count == 0) return;
            T[] some = kept.ConvertAll(i => all[i]).ToArray();
            all.Clear();
            all.AddRange(some);
        }
        foreach (Sculpt pose in poses)
        {
            Keep(pose.points);
            Keep(pose.normals);
            Keep(pose.colors);
            Keep(pose.surfaces);
            Keep(pose.seconds);
        }
    }

    // The same thing, but the first points have moved.
    public Sculpt Bent(int count, Func<Vector3, Vector3> bend)
    {
        var bent = new Sculpt();
        bent.points.AddRange(points);
        for (int i = 0; i < count; i++) bent.points[i] = bend(points[i]);
        return bent;
    }

    // Hands everything over to a new one, which another core works on. Who still uses the old one gets an error at once.
    public Sculpt Taken()
    {
        var own = (Sculpt)MemberwiseClone();
        (points, normals, colors, surfaces, seconds, triangles) = (null, null, null, null, null, null);
        return own;
    }

    public Mesh ToMesh(string name)
    {
        var mesh = new Mesh { name = name };
        Into(mesh);
        return mesh;
    }

    public void Into(Mesh mesh)
    {
        if (triangles.Count == 0) throw new InvalidOperationException("Nothing in " + mesh.name);
        mesh.indexFormat = points.Count > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16;
        mesh.SetVertices(points);
        mesh.SetNormals(normals);
        mesh.SetColors(colors);
        mesh.SetUVs(0, surfaces);
        // 1 is taken: the baker of bounced light reads its own unwrapping there.
        mesh.SetUVs(2, seconds);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateBounds();
    }
}
