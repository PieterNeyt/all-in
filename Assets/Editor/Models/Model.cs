using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

// One model: loose parts on their joints, saved as a prefab with its meshes in one file.
public class Model
{
    public const string Folder = "Assets/Models";
    const string MaterialPath = Folder + "/Clay.mat";
    const float SmallestShadow = 0.05f;

    // The opening is a recorded film: its models get their own files, twice as fine and never simplified.
    public static bool ForFilm;

    // Rooms and what stands in them throw light back, and that is worked out on an unwrapped mesh.
    public static bool ForBake;

    // How many times the usual number of triangles a face may have: everybody looks at it from close by.
    const float FaceWorth = 2f;

    // Whoever takes the model gets it finished.
    public GameObject Root { get { Finish(); return root; } }
    readonly GameObject root;
    // Parts of which the corners are being taken out on the other cores. Middle makes the mesh, and what it gives back ends it.
    readonly List<(Mesh mesh, bool isPart, Task lighter, Func<Action> middle)> waiting = new List<(Mesh, bool, Task, Func<Action>)>();
    readonly string meshPath;
    bool hasMeshFile;

    public Model(string name)
    {
        if (ForFilm) name += " film";
        Directory.CreateDirectory(Folder);
        AssetDatabase.Refresh();
        root = new GameObject(name);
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
        joint.SetParent(parent != null ? parent : root.transform, false);
        joint.localPosition = place;
        joint.localRotation = turn ?? Quaternion.identity;
        return joint;
    }

    public Transform Part(string name, Transform parent, Vector3 place, Sculpt sculpt, Quaternion? turn = null)
    {
        Transform joint = Joint(name, parent, place, turn);
        var mesh = new Mesh { name = name };
        joint.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
        joint.gameObject.AddComponent<MeshRenderer>().sharedMaterial = Clay();
        Sculpt own = sculpt.Taken();
        bool isLighter = !ForFilm, isForBake = ForBake;
        waiting.Add((mesh, true, isLighter ? Task.Run(() => Sculpt.Lighten(1f, own)) : Task.CompletedTask, () =>
        {
            own.Into(mesh);
            if (isForBake && !Unwrapping.GenerateSecondaryUVSet(mesh)) throw new InvalidOperationException("Could not unwrap " + name);
            MeshUtility.Optimize(mesh);
            return isLighter ? Slim.Begin(mesh) : () => { };
        }));
        return joint;
    }

    // Makes the meshes of all parts that were still waiting, in the order of the parts.
    void Finish()
    {
        if (waiting.Count == 0) return;
        var now = waiting.ToArray();
        waiting.Clear();
        Action[] ends = Array.ConvertAll(now, w => { w.lighter.GetAwaiter().GetResult(); return w.middle(); });
        var small = new HashSet<Mesh>();
        for (int i = 0; i < now.Length; i++)
        {
            ends[i]();
            Mesh mesh = now[i].mesh;
            Keep(mesh);
            Vector3 size = mesh.bounds.size;
            if (now[i].isPart && Mathf.Max(size.x, Mathf.Max(size.y, size.z)) < SmallestShadow) small.Add(mesh);
        }
        if (small.Count == 0) return;
        foreach (MeshFilter part in root.GetComponentsInChildren<MeshFilter>(true)) if (small.Contains(part.sharedMesh)) part.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
    }

    void Keep(Mesh mesh)
    {
        if (hasMeshFile) AssetDatabase.AddObjectToAsset(mesh, meshPath);
        else AssetDatabase.CreateAsset(mesh, meshPath);
        hasMeshFile = true;
    }

    // A large part in pieces of a few metres, all with its name: what stands behind you is not drawn, not even in every side of a shadow, and what is far away gets simple.
    public Transform Spread(string name, Transform parent, Vector3 place, Sculpt sculpt, Quaternion? turn = null)
    {
        if (ForFilm) return Part(name, parent, place, sculpt, turn);
        Sculpt.Lighten(1f, sculpt);
        Transform first = null;
        foreach (Sculpt piece in sculpt.Apart(8f)) first = first == null ? Part(name, parent, place, piece, turn) : Part(name, first, Vector3.zero, piece).parent;
        return first;
    }

    // The same part once more, with the same mesh.
    public void Copy(Transform part, Vector3 place) => Object.Instantiate(part.gameObject, place, part.localRotation, part.parent).name = part.name;

    // A part that can change into other shapes. All shapes are made in the same order, so every point knows where it goes.
    public Transform Living(string name, Transform parent, Sculpt rest, Sculpt fullest, params (string name, Sculpt shape)[] shapes)
    {
        Transform joint = Joint(name, parent, Vector3.zero);
        foreach ((string shapeName, Sculpt shape) in shapes)
            if (shape.Count != rest.Count) throw new InvalidOperationException($"{name}: {shapeName} has {shape.Count} points instead of {rest.Count}.");
        var filter = joint.gameObject.AddComponent<MeshFilter>();
        joint.gameObject.AddComponent<MeshRenderer>().sharedMaterial = Clay();
        // Without shapes the maker has stages of its own (the demon), which would no longer have the same points. He goes on with the mesh at once.
        if (shapes.Length == 0)
        {
            Finish();
            Mesh whole = filter.sharedMesh = fullest.ToMesh(name);
            whole.SetVertices(rest.Points);
            Keep(whole);
            return joint;
        }
        Sculpt[] given = shapes.Select(s => s.shape).Prepend(rest).Prepend(fullest).Distinct().ToArray(), own = Array.ConvertAll(given, s => s.Taken());
        Sculpt Own(Sculpt s) => own[Array.IndexOf(given, s)];
        (Sculpt full, Sculpt first) = (Own(fullest), Own(rest));
        (string name, Sculpt shape)[] others = Array.ConvertAll(shapes, s => (s.name, Own(s.shape)));
        var mesh = filter.sharedMesh = new Mesh { name = name };
        bool isLighter = !ForFilm;
        waiting.Add((mesh, false, isLighter ? Task.Run(() => Sculpt.Lighten(FaceWorth, own)) : Task.CompletedTask, () =>
        {
            // A closed mouth has no surface, so the triangles come from the widest one.
            full.Into(mesh);
            Action levels = isLighter ? Slim.Begin(mesh, FaceWorth, others.Select(s => s.shape.Points.ToArray()).Prepend(first.Points.ToArray()).ToArray()) : () => { };
            return () =>
            {
                levels();
                mesh.SetVertices(first.Points);
                foreach ((string shapeName, Sculpt shape) in others) mesh.AddBlendShapeFrame(shapeName, 100f, shape.Points.Zip(first.Points, (a, b) => a - b).ToArray(), null, null);
            };
        }));
        return joint;
    }

    // The same part in several bodies, for whoever grows: every body is a mesh of its own with the same points, and the first is the one that hangs there. All shapes are made in the same order. See Face.Shape.Become.
    public Transform Grown(string name, Transform parent, Vector3 place, float worth, params (Sculpt rest, (string name, Sculpt shape)[] shapes)[] bodies)
    {
        Finish();
        Transform joint = Joint(name, parent, place);
        Sculpt[] all = bodies.SelectMany(b => b.shapes.Select(s => s.shape).Prepend(b.rest)).ToArray();
        foreach (Sculpt one in all) if (one.Count != all[0].Count) throw new InvalidOperationException($"{name}: a body has {one.Count} points instead of {all[0].Count}.");
        Sculpt.Lighten(worth, all);
        Mesh first = null;
        for (int i = 0; i < bodies.Length; i++)
        {
            (Sculpt rest, (string name, Sculpt shape)[] shapes) = bodies[i];
            if (i > 0) rest.TrianglesOf(bodies[0].rest);
            Mesh mesh = rest.ToMesh($"{name} {i}");
            if (i == 0) Slim.Begin(mesh, worth, all.Skip(1).Select(s => s.Points.ToArray()).ToArray())();
            foreach ((string shapeName, Sculpt shape) in shapes) mesh.AddBlendShapeFrame(shapeName, 100f, shape.Points.Zip(rest.Points, (a, b) => a - b).ToArray(), null, null);
            Keep(mesh);
            first ??= mesh;
        }
        joint.gameObject.AddComponent<MeshFilter>().sharedMesh = first;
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
        Finish();
        string path = $"{Folder}/{root.name}.prefab";
        PrefabUtility.SaveAsPrefabAsset(root, path);
        Object.DestroyImmediate(root);
        // An unchanged prefab would hold on to the meshes that were just replaced.
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        return AssetDatabase.LoadAssetAtPath<GameObject>(path);
    }

    public static string Report(GameObject prefab, int budget)
    {
        Mesh[] meshes = prefab.GetComponentsInChildren<MeshFilter>(true).Select(f => f.sharedMesh).Concat(prefab.GetComponentsInChildren<SkinnedMeshRenderer>(true).Select(r => r.sharedMesh)).ToArray();
        long Count(Func<Mesh, int> lod) => meshes.Sum(m => (long)m.GetIndexCount(0, lod(m)) / 3);
        return $"{prefab.name}: {meshes.Length} parts, {Count(_ => 0):N0} triangles, {Count(m => m.lodCount - 1):N0} far away{(Count(_ => 0) > budget ? $" -- OVER THE BUDGET of {budget:N0}" : "")}";
    }
}
