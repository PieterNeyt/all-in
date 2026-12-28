using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

// Editor: one mesh of the giant, put together from sculpts that each lose their own number of triangles. It can bend, and the patterns of Giant.hlsl stay where they were on it.
public class GiantCast
{
    readonly List<Vector3> points = new List<Vector3>(), normals = new List<Vector3>();
    readonly List<Color> colors = new List<Color>();
    readonly List<Vector4> surfaces = new List<Vector4>(), seconds = new List<Vector4>();
    readonly List<BoneWeight> weights = new List<BoneWeight>();
    readonly List<int> triangles = new List<int>();

    public int Triangles => triangles.Count / 3;

    public static BoneWeight Between(int a, int b, float share) => new BoneWeight { boneIndex0 = a, boneIndex1 = b, weight0 = 1f - share, weight1 = share };

    // Budget: the most triangles that stay. Worn: from 0 to 1 how much paint, white or shine is gone. Shapes: where a point goes when it changes, so that enough corners stay there.
    public GiantCast Add(Sculpt sculpt, int budget = int.MaxValue, Func<Vector3, float> worn = null, Func<Vector3, BoneWeight> bones = null, params Func<Vector3, Vector3>[] shapes)
    {
        Mesh mesh = sculpt.ToMesh("raw");
        Vector3[] p = mesh.vertices, n = mesh.normals;
        Color[] c = mesh.colors;
        int[] t = mesh.triangles;
        var surface = new List<Vector4>();
        var second = new List<Vector4>();
        mesh.GetUVs(0, surface);
        mesh.GetUVs(2, second);
        UnityEngine.Object.DestroyImmediate(mesh);
        // Gold between the teeth stays gold: only a pattern of the giant can be worn.
        if (worn != null) for (int i = 0; i < p.Length; i++) if (second[i].w > 13.5f) surface[i] = new Vector4(surface[i].x, worn(p[i]), surface[i].z, surface[i].w);
        if (t.Length / 3 > budget)
        {
            var poses = new Vector3[shapes.Length + 1][];
            poses[0] = p;
            for (int s = 0; s < shapes.Length; s++) poses[s + 1] = Array.ConvertAll(p, v => shapes[s](v));
            var slim = new Slim(poses, n, new[] { Array.ConvertAll(c, v => (Vector4)v), surface.ToArray(), second.ToArray() }, t);
            slim.To(0.01f, budget);
            t = slim.Triangles();
        }
        var place = new int[p.Length];
        foreach (int i in t)
        {
            if (place[i] == 0)
            {
                points.Add(p[i]);
                normals.Add(n[i]);
                colors.Add(c[i]);
                surfaces.Add(surface[i]);
                seconds.Add(second[i]);
                weights.Add(bones == null ? Between(0, 0, 0f) : bones(p[i]));
                place[i] = points.Count;
            }
            triangles.Add(place[i] - 1);
        }
        return this;
    }

    public Mesh ToMesh(string name, Matrix4x4[] binds = null, params (string name, Func<Vector3, Vector3> shape)[] shapes)
    {
        var mesh = new Mesh { name = name, indexFormat = points.Count > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
        mesh.SetVertices(points);
        mesh.SetNormals(normals);
        mesh.SetColors(colors);
        mesh.SetUVs(0, surfaces);
        mesh.SetUVs(2, seconds);
        mesh.SetUVs(3, points);
        mesh.SetUVs(4, normals);
        mesh.SetTriangles(triangles, 0);
        if (binds != null)
        {
            mesh.boneWeights = weights.ToArray();
            mesh.bindposes = binds;
        }
        Vector3[] flat = Turned(points);
        foreach ((string shapeName, Func<Vector3, Vector3> shape) in shapes)
        {
            List<Vector3> bent = points.ConvertAll(p => shape(p));
            Vector3[] turned = Turned(bent), move = new Vector3[points.Count], turn = new Vector3[points.Count];
            for (int i = 0; i < move.Length; i++) (move[i], turn[i]) = (bent[i] - points[i], turned[i] - flat[i]);
            mesh.AddBlendShapeFrame(shapeName, 100f, move, turn, null);
        }
        mesh.RecalculateBounds();
        MeshUtility.Optimize(mesh);
        mesh.UploadMeshData(false);
        return mesh;
    }

    // The way every point looks, from the triangles around it.
    Vector3[] Turned(List<Vector3> now)
    {
        var sum = new Vector3[now.Count];
        for (int t = 0; t < triangles.Count; t += 3)
        {
            int a = triangles[t], b = triangles[t + 1], c = triangles[t + 2];
            Vector3 facing = Vector3.Cross((now[b] - now[a]) * 1000f, (now[c] - now[a]) * 1000f);
            sum[a] += facing;
            sum[b] += facing;
            sum[c] += facing;
        }
        for (int i = 0; i < sum.Length; i++) sum[i].Normalize();
        return sum;
    }
}
