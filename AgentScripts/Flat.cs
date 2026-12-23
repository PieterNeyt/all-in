using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

// Finds surfaces of a model that lie in the same plane on top of each other and look the same way: those flicker.
public static class Flat
{
    class Side
    {
        public Vector3 A, B, C, Normal;
        public Color Color;
        public string Part;
    }

    const float Near = 0.003f, Cell = 1f;

    public static string Find(string prefab, string shut)
    {
        var item = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(prefab.Contains("/") ? prefab : $"Assets/Models/{prefab}.prefab"));
        try
        {
            foreach (string name in shut.Split(',').Where(n => n != "")) item.GetComponentsInChildren<Transform>().First(t => t.name == name).localRotation = Quaternion.identity;
            var cells = new Dictionary<(int, int, int, int), List<Side>>();
            var found = new Dictionary<string, (float area, Vector3 at, int count)>();
            foreach (MeshFilter filter in item.GetComponentsInChildren<MeshFilter>())
            {
                Mesh mesh = filter.sharedMesh;
                Vector3[] points = mesh.vertices.Select(filter.transform.TransformPoint).ToArray();
                Color[] colors = mesh.colors;
                int[] corners = mesh.GetTriangles(0, 0, true);
                for (int i = 0; i < corners.Length; i += 3)
                {
                    var side = new Side { A = points[corners[i]], B = points[corners[i + 1]], C = points[corners[i + 2]], Color = colors[corners[i]], Part = filter.name };
                    Vector3 cross = Vector3.Cross(side.B - side.A, side.C - side.A);
                    if (cross.magnitude < 0.002f) continue;
                    side.Normal = cross.normalized;
                    Vector3 low = Vector3.Min(side.A, Vector3.Min(side.B, side.C)), high = Vector3.Max(side.A, Vector3.Max(side.B, side.C));
                    int facing = Mathf.RoundToInt(side.Normal.x * 4f) * 100 + Mathf.RoundToInt(side.Normal.y * 4f) * 10 + Mathf.RoundToInt(side.Normal.z * 4f);
                    var tested = new HashSet<Side>();
                    for (int x = Mathf.FloorToInt(low.x / Cell); x <= Mathf.FloorToInt(high.x / Cell); x++)
                        for (int y = Mathf.FloorToInt((low.y - Near) / Cell); y <= Mathf.FloorToInt((high.y + Near) / Cell); y++)
                            for (int z = Mathf.FloorToInt(low.z / Cell); z <= Mathf.FloorToInt(high.z / Cell); z++)
                            {
                                if (!cells.TryGetValue((x, y, z, facing), out List<Side> others)) cells[(x, y, z, facing)] = others = new List<Side>();
                                foreach (Side other in others)
                                {
                                    if (!tested.Add(other) || Vector3.Dot(side.Normal, other.Normal) < 0.9999f || Mathf.Abs(Vector3.Dot(side.Normal, other.A - side.A)) > Near) continue;
                                    float area = Shared(side, other, out Vector3 at);
                                    if (area < 0.002f) continue;
                                    string key = $"{other.Part} #{ColorUtility.ToHtmlStringRGB(other.Color.gamma)} on {side.Part} #{ColorUtility.ToHtmlStringRGB(side.Color.gamma)}, height {at.y:F1}";
                                    found.TryGetValue(key, out var old);
                                    found[key] = (old.area + area, old.count == 0 ? at : old.at, old.count + 1);
                                }
                                others.Add(side);
                            }
                }
            }
            return $"{found.Count} places\n" + string.Join("\n", found.OrderByDescending(f => f.Value.area).Take(45).Select(f => $"{f.Value.area:F2} m2, {f.Value.count} x, first at {f.Value.at}: {f.Key}"));
        }
        finally
        {
            Object.DestroyImmediate(item);
        }
    }

    // The part of one triangle that lies on the other.
    static float Shared(Side one, Side two, out Vector3 at)
    {
        var shape = new List<Vector3> { two.A, two.B, two.C };
        Vector3[] edge = { one.A, one.B, one.C };
        at = one.A;
        for (int i = 0; i < 3 && shape.Count > 2; i++)
        {
            Vector3 inward = Vector3.Cross(one.Normal, edge[(i + 1) % 3] - edge[i]).normalized;
            float Depth(Vector3 p) => Vector3.Dot(p - edge[i], inward);
            var rest = new List<Vector3>();
            for (int k = 0; k < shape.Count; k++)
            {
                Vector3 a = shape[k], b = shape[(k + 1) % shape.Count];
                float da = Depth(a), db = Depth(b);
                if (da >= 0f) rest.Add(a);
                if (da >= 0f != db >= 0f) rest.Add(Vector3.Lerp(a, b, da / (da - db)));
            }
            shape = rest;
        }
        if (shape.Count < 3) return 0f;
        at = shape.Aggregate(Vector3.zero, (sum, p) => sum + p) / shape.Count;
        Vector3 total = Vector3.zero;
        for (int k = 1; k < shape.Count - 1; k++) total += Vector3.Cross(shape[k] - shape[0], shape[k + 1] - shape[0]);
        return total.magnitude / 2f;
    }
}
