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

    const float Widest = 88f;

    static readonly Dictionary<Mesh, (Mesh left, Mesh right)> made = new Dictionary<Mesh, (Mesh, Mesh)>();
    static readonly Dictionary<Mesh, (Mesh inner, Mesh outer)> folded = new Dictionary<Mesh, (Mesh, Mesh)>();

    public static void Begin()
    {
        made.Clear();
        folded.Clear();
        AssetDatabase.DeleteAsset(Path);
    }

    public static void Halve(Door door)
    {
        Transform left = door.Leaves[0];
        Mesh whole = left.GetComponent<MeshFilter>().sharedMesh;
        if (!made.TryGetValue(whole, out var halves)) made[whole] = halves = (Make(whole, " left", (c, t) => HalfLeaf.Of(c, t, Shared.LeafWide / 2f, false)), Make(whole, " right", (c, t) => HalfLeaf.Of(c, t, Shared.LeafWide / 2f, true)));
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

    // Every leaf folds in its middle, so that it does not come at whoever opens it.
    public static void Fold(Door door)
    {
        door.Folds = System.Array.ConvertAll(door.Leaves, leaf =>
        {
            float side = Mathf.Sign(leaf.GetComponent<MeshFilter>().sharedMesh.bounds.center.x);
            if (Vector3.Dot(leaf.forward, door.transform.forward) < 0.99f || side * door.transform.InverseTransformPoint(leaf.position).x > 0f) throw new System.Exception($"{leaf.name} of {door.name} hangs another way than a leaf that folds");
            var box = leaf.GetComponent<BoxCollider>();
            Transform fold = new GameObject("Fold") { layer = leaf.gameObject.layer }.transform;
            fold.SetParent(leaf, false);
            fold.localPosition = new Vector3(side * (Mathf.Abs(box.center.x) + box.size.x / 2f) / 2f, 0f, LeafRules.Pins);
            Transform shadow = leaf.Find("Shadow");
            if (shadow != null) Object.DestroyImmediate(shadow.gameObject);
            Transform outer = Divide(leaf, fold);
            Fit(leaf, leaf.GetComponent<MeshFilter>().sharedMesh);
            fold.gameObject.AddComponent<BoxCollider>();
            Bounds size = outer.GetComponent<MeshFilter>().sharedMesh.bounds;
            var end = fold.GetComponent<BoxCollider>();
            (end.center, end.size) = (size.center, Vector3.Max(size.size, Vector3.one * 0.12f));
            return fold;
        });
        door.Widest = Widest;
    }

    // Something on a leaf: what is beyond the fold goes along with that half.
    public static Transform Divide(Transform part, Transform fold)
    {
        var filter = part.GetComponent<MeshFilter>();
        Mesh whole = filter.sharedMesh;
        Vector3 pins = part.InverseTransformPoint(fold.position);
        float side = Mathf.Sign(fold.localPosition.x);
        if (!folded.TryGetValue(whole, out var halves)) folded[whole] = halves = (Make(whole, " inner", (c, t) => HalfLeaf.Fold(c, t, pins.x * side, side, false, pins)), Make(whole, " outer", (c, t) => HalfLeaf.Fold(c, t, pins.x * side, side, true, pins)));
        var old = part.GetComponent<MeshRenderer>();
        old.shadowCastingMode = ShadowCastingMode.On;
        Transform outer = new GameObject(part.name == "Scratches" ? "Scratches" : "Half", typeof(MeshFilter), typeof(MeshRenderer)) { layer = part.gameObject.layer }.transform;
        outer.SetParent(fold, false);
        outer.GetComponent<MeshFilter>().sharedMesh = halves.outer;
        outer.GetComponent<MeshRenderer>().sharedMaterials = old.sharedMaterials;
        filter.sharedMesh = halves.inner;
        return outer;
    }

    static void Fit(Transform leaf, Mesh mesh)
    {
        leaf.GetComponent<MeshFilter>().sharedMesh = mesh;
        var box = leaf.GetComponent<BoxCollider>();
        (box.center, box.size) = (mesh.bounds.center, Vector3.Max(mesh.bounds.size, Vector3.one * 0.12f));
    }

    static Mesh Make(Mesh whole, string half, System.Func<HalfLeaf.Corner[], int[], HalfLeaf> cut)
    {
        var surfaces = new List<Vector4>();
        var seconds = new List<Vector4>();
        whole.GetUVs(0, surfaces);
        whole.GetUVs(2, seconds);
        Vector3[] points = whole.vertices, normals = whole.normals;
        Color[] colors = whole.colors;
        HalfLeaf cutOff = cut(points.Select((p, i) => new HalfLeaf.Corner { At = p, Normal = normals[i], Color = colors[i], Surface = surfaces[i], Second = seconds[i] }).ToArray(), whole.GetTriangles(0, 0, true));
        var mesh = new Mesh { name = whole.name + half };
        mesh.SetVertices(cutOff.Corners.ConvertAll(c => c.At));
        mesh.SetNormals(cutOff.Corners.ConvertAll(c => c.Normal));
        mesh.SetColors(cutOff.Corners.ConvertAll(c => (Color)c.Color));
        mesh.SetUVs(0, cutOff.Corners.ConvertAll(c => c.Surface));
        mesh.SetUVs(2, cutOff.Corners.ConvertAll(c => c.Second));
        mesh.SetTriangles(cutOff.Triangles, 0);
        mesh.RecalculateBounds();
        Slim.Levels(mesh);
        if (AssetDatabase.LoadAssetAtPath<Mesh>(Path) == null) AssetDatabase.CreateAsset(mesh, Path);
        else AssetDatabase.AddObjectToAsset(mesh, Path);
        return mesh;
    }
}
