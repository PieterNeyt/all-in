using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

// One model: loose parts on their joints, saved as a prefab with its meshes in one file.
public class Model
{
    public const string Folder = "Assets/Models";
    const string MaterialPath = Folder + "/Clay.mat";
    const int WorthLods = 600, Lods = 3;
    const float SmallestShadow = 0.05f;

    // The opening is a recorded film: its models get their own files, twice as fine and never simplified.
    public static bool ForFilm;

    // Rooms and what stands in them throw light back, and that is worked out on an unwrapped mesh.
    public static bool ForBake;

    public readonly GameObject Root;
    readonly string meshPath;
    bool hasMeshFile;

    public Model(string name)
    {
        if (ForFilm) name += " film";
        Directory.CreateDirectory(Folder);
        AssetDatabase.Refresh();
        Root = new GameObject(name);
        meshPath = $"{Folder}/{name} meshes.asset";
        AssetDatabase.DeleteAsset(meshPath);
    }

    public static Material Clay()
    {
        var material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
        if (material != null) return material;
        Shader shader = Shader.Find("All In/Clay");
        if (shader == null) throw new InvalidOperationException("The clay shader is missing.");
        material = new Material(shader) { enableInstancing = true };
        AssetDatabase.CreateAsset(material, MaterialPath);
        return material;
    }

    public Transform Joint(string name, Transform parent, Vector3 place, Quaternion? turn = null)
    {
        Transform joint = new GameObject(name).transform;
        joint.SetParent(parent != null ? parent : Root.transform, false);
        joint.localPosition = place;
        joint.localRotation = turn ?? Quaternion.identity;
        return joint;
    }

    public Transform Part(string name, Transform parent, Vector3 place, Sculpt sculpt, Quaternion? turn = null)
    {
        Transform joint = Joint(name, parent, place, turn);
        Mesh mesh = sculpt.ToMesh(name);
        if (ForBake && !Unwrapping.GenerateSecondaryUVSet(mesh)) throw new InvalidOperationException("Could not unwrap " + name);
        MeshUtility.Optimize(mesh);
        if (!ForFilm && mesh.GetIndexCount(0) / 3 > WorthLods) MeshLodUtility.GenerateMeshLods(mesh, Lods);
        if (hasMeshFile) AssetDatabase.AddObjectToAsset(mesh, meshPath);
        else AssetDatabase.CreateAsset(mesh, meshPath);
        hasMeshFile = true;
        joint.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
        var renderer = joint.gameObject.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = Clay();
        Vector3 size = mesh.bounds.size;
        if (Mathf.Max(size.x, Mathf.Max(size.y, size.z)) < SmallestShadow) renderer.shadowCastingMode = ShadowCastingMode.Off;
        return joint;
    }

    // The same part once more, with the same mesh.
    public void Copy(Transform part, Vector3 place) => Object.Instantiate(part.gameObject, place, part.localRotation, part.parent).name = part.name;

    // A part that can change into other shapes. All shapes are made in the same order, so every point knows where it goes.
    public Transform Living(string name, Transform parent, Sculpt rest, Sculpt fullest, params (string name, Sculpt shape)[] shapes)
    {
        Transform joint = Joint(name, parent, Vector3.zero);
        // A closed mouth has no surface, so the triangles come from the widest one.
        Mesh mesh = fullest.ToMesh(name);
        mesh.SetVertices(rest.Points);
        foreach ((string shapeName, Sculpt shape) in shapes)
        {
            if (shape.Count != rest.Count) throw new InvalidOperationException($"{name}: {shapeName} has {shape.Count} points instead of {rest.Count}.");
            mesh.AddBlendShapeFrame(shapeName, 100f, shape.Points.Zip(rest.Points, (a, b) => a - b).ToArray(), null, null);
        }
        if (hasMeshFile) AssetDatabase.AddObjectToAsset(mesh, meshPath);
        else AssetDatabase.CreateAsset(mesh, meshPath);
        hasMeshFile = true;
        joint.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
        joint.gameObject.AddComponent<MeshRenderer>().sharedMaterial = Clay();
        return joint;
    }

    // The jaw drops: everything in front below the lip goes along, the neck does not.
    public static Func<Vector3, Vector3> Jaw(float lip) => p =>
        p + new Vector3(0f, -0.019f, -0.004f) * (Mathf.SmoothStep(0f, 1f, (lip - p.y) / 0.02f) * Mathf.SmoothStep(0f, 1f, (p.y + 0.03f) / 0.05f) * Mathf.SmoothStep(0f, 1f, p.z / 0.05f));

    // Both eyebrows go up.
    public static Func<Vector3, Vector3> Brows(float height) => p =>
        p + new Vector3(0f, 0.016f, 0f) * (Mathf.SmoothStep(0f, 1f, p.z / 0.07f) * Mathf.Exp(-Mathf.Pow((Mathf.Abs(p.x) - 0.045f) / 0.04f, 2f) - Mathf.Pow((p.y - height) / 0.022f, 2f)));

    public GameObject Save()
    {
        string path = $"{Folder}/{Root.name}.prefab";
        PrefabUtility.SaveAsPrefabAsset(Root, path);
        Object.DestroyImmediate(Root);
        // An unchanged prefab would hold on to the meshes that were just replaced.
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        return AssetDatabase.LoadAssetAtPath<GameObject>(path);
    }

    public static string Report(GameObject prefab, int budget)
    {
        Mesh[] meshes = prefab.GetComponentsInChildren<MeshFilter>(true).Select(f => f.sharedMesh).ToArray();
        long Count(Func<Mesh, int> lod) => meshes.Sum(m => (long)m.GetIndexCount(0, lod(m)) / 3);
        return $"{prefab.name}: {meshes.Length} parts, {Count(_ => 0):N0} triangles, {Count(m => m.lodCount - 1):N0} far away{(Count(_ => 0) > budget ? $" -- OVER THE BUDGET of {budget:N0}" : "")}";
    }
}
