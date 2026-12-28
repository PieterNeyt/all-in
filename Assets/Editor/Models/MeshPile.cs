using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

// Meshes on one pile: to make one of many, or to cut a hole in what is there.
public class MeshPile
{

    readonly List<Vector3> points = new List<Vector3>(), normals = new List<Vector3>();
    readonly List<Color> colors = new List<Color>();
    // What Sculpt writes in 0 and 2. The unwrapping in 1 is only for the baker, and a room that moves is not baked.
    static readonly int[] Channels = { 0, 2 };
    readonly List<Vector4>[] extras = { new List<Vector4>(), new List<Vector4>() };
    readonly List<int> triangles = new List<int>();

    public int Triangles => triangles.Count / 3;

    // A mesh as it looks with so many steps less detail, moved to its place.
    public MeshPile Add(Mesh mesh, int lod, Matrix4x4 to)
    {
        var place = new List<Vector3>();
        var normal = new List<Vector3>();
        var color = new List<Color>();
        var extra = new[] { new List<Vector4>(), new List<Vector4>() };
        var corners = new List<int>();
        mesh.GetVertices(place);
        mesh.GetNormals(normal);
        mesh.GetColors(color);
        for (int i = 0; i < extra.Length; i++) mesh.GetUVs(Channels[i], extra[i]);
        mesh.GetIndices(corners, 0, Mathf.Min(lod, mesh.lodCount - 1));
        // Only the points that this shape uses.
        var number = new int[place.Count];
        foreach (int corner in corners)
        {
            if (number[corner] == 0)
            {
                points.Add(to.MultiplyPoint3x4(place[corner]));
                normals.Add(to.MultiplyVector(normal[corner]).normalized);
                colors.Add(color[corner]);
                for (int i = 0; i < extra.Length; i++) extras[i].Add(extra[i][corner]);
                number[corner] = points.Count;
            }
            triangles.Add(number[corner] - 1);
        }
        return this;
    }

    // As high as the stones of a floor stick out.
    const float FloorHigh = 0.045f;

    // Takes away everything within a box, but not the floor that it stands on. False when there was nothing in it.
    public bool Cut(Bounds hole, Matrix4x4 toHole)
    {
        var there = points.ConvertAll(p => toHole.MultiplyPoint3x4(p));
        var kept = new List<int>();
        bool isCut = false;
        for (int t = 0; t < triangles.Count; t += 3)
        {
            var shape = new List<int> { triangles[t], triangles[t + 1], triangles[t + 2] };
            bool isBeside = Mathf.Max(there[shape[0]].y, Mathf.Max(there[shape[1]].y, there[shape[2]].y)) < FloorHigh;
            for (int axis = 0; axis < 3 && !isBeside; axis++)
            {
                float a = there[shape[0]][axis], b = there[shape[1]][axis], c = there[shape[2]][axis];
                isBeside = Mathf.Max(a, Mathf.Max(b, c)) <= hole.min[axis] || Mathf.Min(a, Mathf.Min(b, c)) >= hole.max[axis];
            }
            if (isBeside)
            {
                kept.AddRange(shape);
                continue;
            }
            // Side by side of the box: what lies outside stays, the rest goes on to the next side.
            var outside = new List<int>();
            for (int side = 0; side < 6 && shape.Count > 2; side++)
            {
                int axis = side / 2;
                float way = side % 2 == 0 ? -1f : 1f, edge = side % 2 == 0 ? -hole.min[axis] : hole.max[axis];
                var beyond = new List<int>();
                var rest = new List<int>();
                for (int i = 0; i < shape.Count; i++)
                {
                    int one = shape[i], next = shape[(i + 1) % shape.Count];
                    float here = there[one][axis] * way - edge, far = there[next][axis] * way - edge;
                    (here >= 0f ? beyond : rest).Add(one);
                    if (here >= 0f == far >= 0f) continue;
                    int between = Between(one, next, here / (here - far), there);
                    beyond.Add(between);
                    rest.Add(between);
                }
                Fan(beyond, outside);
                shape = rest;
            }
            isCut |= shape.Count > 2;
            // A triangle that only came close stays whole.
            if (shape.Count > 2) kept.AddRange(outside);
            else kept.AddRange(triangles.GetRange(t, 3));
        }
        if (!isCut) return false;
        triangles.Clear();
        triangles.AddRange(kept);
        return true;
    }

    static void Fan(List<int> shape, List<int> into)
    {
        for (int i = 2; i < shape.Count; i++) into.AddRange(new[] { shape[0], shape[i - 1], shape[i] });
    }

    int Between(int a, int b, float share, List<Vector3> there)
    {
        points.Add(Vector3.Lerp(points[a], points[b], share));
        there.Add(Vector3.Lerp(there[a], there[b], share));
        normals.Add(Vector3.Lerp(normals[a], normals[b], share).normalized);
        colors.Add(Color.Lerp(colors[a], colors[b], share));
        foreach (List<Vector4> extra in extras) extra.Add(Vector4.Lerp(extra[a], extra[b], share));
        return points.Count - 1;
    }

    public Mesh ToMesh(string name)
    {
        Mesh mesh = Raw(name);
        MeshUtility.Optimize(mesh);
        Slim.Levels(mesh);
        return mesh;
    }

    public Mesh Raw(string name)
    {
        var mesh = new Mesh { name = name, indexFormat = points.Count > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
        mesh.SetVertices(points);
        mesh.SetNormals(normals);
        mesh.SetColors(colors);
        for (int i = 0; i < extras.Length; i++) mesh.SetUVs(Channels[i], extras[i]);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateBounds();
        return mesh;
    }
}
