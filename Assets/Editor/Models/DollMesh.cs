using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

// What was made for close by, once more with far fewer triangles.
public static class DollMesh
{
    // As Sculpt writes them: 0 is gloss, metal, glow and scale; 2 is the second colour and the pattern.
    public static List<Vector4> Channel(Mesh mesh, int channel)
    {
        var values = new List<Vector4>();
        mesh.GetUVs(channel, values);
        return values;
    }

    static int[] Corners(Mesh mesh)
    {
        var corners = new List<int>();
        mesh.GetIndices(corners, 0, 0);
        return corners.ToArray();
    }

    // At most so many triangles. Loose pieces below smallest go, and if it has to be, those below largest. Others are the same points in another shape, and lose the same ones.
    public static Mesh Slimmed(Mesh raw, int most, float smallest, float largest, params Vector3[][] others)
    {
        Vector3[] points = raw.vertices, normals = raw.normals;
        Color[] colors = raw.colors;
        List<Vector4> surfaces = Channel(raw, 0), seconds = Channel(raw, 2);
        var slim = new Slim(others.Append(points).ToArray(), normals, new[] { Array.ConvertAll(colors, c => (Vector4)c), surfaces.ToArray(), seconds.ToArray() }, Corners(raw));
        slim.Sweep(smallest);
        slim.To(0.03f, most);
        // Books and candles go before the furniture is hurt.
        for (float size = smallest; slim.Count > most && size < Mathf.Min(0.4f, largest); size *= 1.2f)
        {
            slim.Sweep(size);
            slim.To(0.03f, most);
        }
        slim.To(1f, most);
        // What is left are loose boards that cannot become simpler.
        for (float size = 0.4f; slim.Count > most * 1.2f && size < largest; size *= 1.2f) slim.Sweep(size);
        int[] left = slim.Triangles(), place = new int[points.Length];
        var kept = new List<int>();
        for (int i = 0; i < left.Length; i++)
        {
            int old = left[i];
            if (place[old] == 0) { kept.Add(old); place[old] = kept.Count; }
            left[i] = place[old] - 1;
        }
        Mesh mesh = Of(raw.name, kept.ConvertAll(i => points[i]), kept.ConvertAll(i => normals[i]), kept.ConvertAll(i => colors[i]), kept.ConvertAll(i => surfaces[i]), kept.ConvertAll(i => seconds[i]), left);
        for (int k = 0; k < others.Length; k++)
        {
            Vector3[] other = others[k];
            others[k] = kept.ConvertAll(i => other[i]).ToArray();
        }
        // The other shapes would no longer have the same order.
        if (others.Length == 0) MeshUtility.Optimize(mesh);
        Slim.Levels(mesh, 1f, others);
        return mesh;
    }

    static Mesh Of(string name, List<Vector3> points, List<Vector3> normals, List<Color> colors, List<Vector4> surfaces, List<Vector4> seconds, int[] triangles)
    {
        var mesh = new Mesh { name = name, indexFormat = points.Count > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
        mesh.SetVertices(points);
        mesh.SetNormals(normals);
        mesh.SetColors(colors);
        mesh.SetUVs(0, surfaces);
        mesh.SetUVs(2, seconds);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateBounds();
        return mesh;
    }

    // Every long edge gets a corner in the middle, so that light has places to lie on.
    public static Mesh Fine(Mesh raw, float longest)
    {
        List<Vector3> points = raw.vertices.ToList(), normals = raw.normals.ToList();
        List<Color> colors = raw.colors.ToList();
        List<Vector4> surfaces = Channel(raw, 0), seconds = Channel(raw, 2);
        var middles = new Dictionary<(int, int), int>();
        int Middle(int a, int b)
        {
            var edge = a < b ? (a, b) : (b, a);
            if (middles.TryGetValue(edge, out int at)) return at;
            points.Add((points[a] + points[b]) / 2f);
            normals.Add((normals[a] + normals[b]).normalized);
            colors.Add((colors[a] + colors[b]) / 2f);
            surfaces.Add((surfaces[a] + surfaces[b]) / 2f);
            seconds.Add((seconds[a] + seconds[b]) / 2f);
            return middles[edge] = points.Count - 1;
        }
        int[] all = Corners(raw);
        var todo = new Stack<(int a, int b, int c)>();
        for (int t = 0; t < all.Length; t += 3) todo.Push((all[t], all[t + 1], all[t + 2]));
        var done = new List<int>();
        while (todo.Count > 0)
        {
            (int a, int b, int c) = todo.Pop();
            float ab = (points[a] - points[b]).sqrMagnitude, bc = (points[b] - points[c]).sqrMagnitude, ca = (points[c] - points[a]).sqrMagnitude, most = Mathf.Max(ab, Mathf.Max(bc, ca));
            if (most <= longest * longest)
            {
                done.Add(a);
                done.Add(b);
                done.Add(c);
                continue;
            }
            // The longest edge in front.
            if (most == bc) (a, b, c) = (b, c, a);
            else if (most == ca) (a, b, c) = (c, a, b);
            int middle = Middle(a, b);
            todo.Push((a, middle, c));
            todo.Push((middle, b, c));
        }
        return Of(raw.name, points, normals, colors, surfaces, seconds, done.ToArray());
    }

    // Without the triangles that look the wrong way.
    public static Mesh Without(Mesh raw, Func<Vector3, bool> isWrong)
    {
        Vector3[] points = raw.vertices;
        int[] all = Corners(raw);
        var left = new List<int>();
        for (int t = 0; t < all.Length; t += 3)
            if (!isWrong(Vector3.Cross((points[all[t + 1]] - points[all[t]]) * 100f, (points[all[t + 2]] - points[all[t]]) * 100f).normalized)) left.AddRange(new[] { all[t], all[t + 1], all[t + 2] });
        raw.SetTriangles(left, 0);
        return raw;
    }

    // Stones that differ a little from the ones beside them get one colour, and what is almost level is level. Otherwise a floor with few triangles becomes splinters.
    public static Mesh Evened(Mesh raw, float cell)
    {
        Vector3[] points = raw.vertices, normals = raw.normals;
        Color[] colors = raw.colors;
        List<Vector4> seconds = Channel(raw, 2);
        var sums = new Dictionary<(int, int, int, int), Vector4>();
        for (int i = 0; i < points.Length; i++)
        {
            Vector3 n = normals[i];
            if (Mathf.Abs(n.y) > 0.85f) normals[i] = Vector3.up * Mathf.Sign(n.y);
            var at = (Mathf.RoundToInt(points[i].x / cell), Mathf.RoundToInt(points[i].y / cell), Mathf.RoundToInt(points[i].z / cell), Mathf.RoundToInt(seconds[i].w));
            sums.TryGetValue(at, out Vector4 sum);
            sums[at] = sum + new Vector4(colors[i].r, colors[i].g, colors[i].b, 1f);
        }
        for (int i = 0; i < points.Length; i++)
        {
            Vector4 sum = sums[(Mathf.RoundToInt(points[i].x / cell), Mathf.RoundToInt(points[i].y / cell), Mathf.RoundToInt(points[i].z / cell), Mathf.RoundToInt(seconds[i].w))];
            Color even = new Color(sum.x / sum.w, sum.y / sum.w, sum.z / sum.w, colors[i].a), own = colors[i];
            float other = (Mathf.Abs(even.r - own.r) + Mathf.Abs(even.g - own.g) + Mathf.Abs(even.b - own.b)) / (0.02f + even.maxColorComponent);
            colors[i] = Color.Lerp(even, own, Mathf.SmoothStep(0.1f, 0.9f, (other - 0.6f) / 0.8f));
        }
        raw.SetNormals(normals);
        raw.SetColors(colors);
        return raw;
    }

    // One draw for things that never move apart.
    public static Mesh Joined(string name, params Mesh[] parts)
    {
        var pile = new MeshPile();
        foreach (Mesh part in parts) pile.Add(part, 0, Matrix4x4.identity);
        return pile.ToMesh(name);
    }

    public static Mesh Made(string name, Sculpt s) => Made(s.ToMesh(name));

    public static Mesh Made(Mesh mesh)
    {
        MeshUtility.Optimize(mesh);
        Slim.Levels(mesh);
        return mesh;
    }

    // Meshes in one file and the prefab that shows them.
    public static GameObject Save(GameObject root)
    {
        string path = $"{Model.Folder}/{root.name}";
        AssetDatabase.DeleteAsset($"{path} meshes.asset");
        bool hasFile = false;
        foreach (Mesh mesh in root.GetComponentsInChildren<MeshFilter>(true).Select(f => f.sharedMesh).Distinct())
        {
            if (hasFile) AssetDatabase.AddObjectToAsset(mesh, $"{path} meshes.asset");
            else AssetDatabase.CreateAsset(mesh, $"{path} meshes.asset");
            hasFile = true;
        }
        PrefabUtility.SaveAsPrefabAsset(root, $"{path}.prefab");
        UnityEngine.Object.DestroyImmediate(root);
        AssetDatabase.ImportAsset($"{path}.prefab", ImportAssetOptions.ForceUpdate);
        return AssetDatabase.LoadAssetAtPath<GameObject>($"{path}.prefab");
    }

    public static Transform Joint(string name, Transform parent, Vector3 place = default, float turn = 0f)
    {
        Transform joint = new GameObject(name).transform;
        joint.SetParent(parent, false);
        joint.SetLocalPositionAndRotation(place, Quaternion.Euler(0f, turn, 0f));
        return joint;
    }

    public static MeshRenderer Show(string name, Transform parent, Mesh mesh)
    {
        Transform part = Joint(name, parent);
        part.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
        var look = part.gameObject.AddComponent<MeshRenderer>();
        look.sharedMaterial = Model.Clay();
        return look;
    }
}
