using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

// Editor: the one leaf of a room door as two, each on its own side of the hole. One leaf of 2.5 m always came through whoever opened it.
public static class HalfDoors
{
    const string Path = "Assets/Models/Night half doors.asset";

    static readonly Dictionary<Mesh, (Mesh left, Mesh right)> made = new Dictionary<Mesh, (Mesh, Mesh)>();

    public static void Begin()
    {
        made.Clear();
        AssetDatabase.DeleteAsset(Path);
    }

    public static void Halve(Door door)
    {
        Transform left = door.Leaves[0];
        Mesh whole = left.GetComponent<MeshFilter>().sharedMesh;
        if (!made.TryGetValue(whole, out var halves)) made[whole] = halves = (Make(whole, false), Make(whole, true));
        // CheapShadows gives both a new one.
        Object.DestroyImmediate(left.Find("Shadow").gameObject);
        left.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.On;
        Transform right = Object.Instantiate(left.gameObject, left.parent).transform;
        right.position = left.TransformPoint(Shared.LeafWide, 0f, 0f);
        (left.name, right.name) = ("Leaf L", "Leaf R");
        Fit(left, halves.left);
        Fit(right, halves.right);
        door.Leaves = new[] { left, right };
    }

    static void Fit(Transform leaf, Mesh mesh)
    {
        leaf.GetComponent<MeshFilter>().sharedMesh = mesh;
        var box = leaf.GetComponent<BoxCollider>();
        (box.center, box.size) = (mesh.bounds.center, Vector3.Max(mesh.bounds.size, Vector3.one * 0.12f));
    }

    static Mesh Make(Mesh whole, bool isRight)
    {
        var surfaces = new List<Vector4>();
        var seconds = new List<Vector4>();
        whole.GetUVs(0, surfaces);
        whole.GetUVs(2, seconds);
        Vector3[] points = whole.vertices, normals = whole.normals;
        Color[] colors = whole.colors;
        HalfLeaf half = HalfLeaf.Of(points.Select((p, i) => new HalfLeaf.Corner { At = p, Normal = normals[i], Color = colors[i], Surface = surfaces[i], Second = seconds[i] }).ToArray(), whole.GetTriangles(0, 0, true), Shared.LeafWide / 2f, isRight);
        var mesh = new Mesh { name = whole.name + (isRight ? " right" : " left") };
        mesh.SetVertices(half.Corners.ConvertAll(c => c.At));
        mesh.SetNormals(half.Corners.ConvertAll(c => c.Normal));
        mesh.SetColors(half.Corners.ConvertAll(c => (Color)c.Color));
        mesh.SetUVs(0, half.Corners.ConvertAll(c => c.Surface));
        mesh.SetUVs(2, half.Corners.ConvertAll(c => c.Second));
        mesh.SetTriangles(half.Triangles, 0);
        mesh.RecalculateBounds();
        Slim.Levels(mesh);
        if (AssetDatabase.LoadAssetAtPath<Mesh>(Path) == null) AssetDatabase.CreateAsset(mesh, Path);
        else AssetDatabase.AddObjectToAsset(mesh, Path);
        return mesh;
    }
}
