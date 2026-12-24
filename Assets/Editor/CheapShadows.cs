using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

// A lamp that shines all around draws everything six more times. Nobody sees in a shadow how many corners a thing has,
// so the simplest shape of every large part throws it. What is small, thin as air or flat against wall and floor throws none.
public static class CheapShadows
{
    const string Name = "Shadow";
    // In metres. Hands and feet of a body are smaller than what counts on a table.
    const float Smallest = 0.3f, SmallestOfBody = 0.1f;
    static readonly string[] Flat = { "Painting", "Banner", "Rug", "Floor", "Ceiling", "Threshold", "Place" }, Thin = { "Cobweb", "Dinner dust" };

    static bool Throws(MeshRenderer part, Mesh mesh)
    {
        if (Flat.Contains(part.name) || part.GetComponentsInParent<Transform>(true).Any(t => Thin.Any(t.name.StartsWith))) return false;
        Vector3 size = Vector3.Scale(mesh.bounds.size, part.transform.lossyScale);
        return Mathf.Max(Mathf.Abs(size.x), Mathf.Abs(size.y), Mathf.Abs(size.z)) >= (part.GetComponentInParent<Walker>(true) != null ? SmallestOfBody : Smallest);
    }

    // Everything in a scene, people too.
    public static string Scene(UnityEngine.SceneManagement.Scene scene) => string.Join("\n", scene.GetRootGameObjects().Select(o => Give(o.transform)));

    public static string Give(Transform root)
    {
        // A part that several rooms share gets a new mesh whenever it is made again.
        foreach (MeshFilter shadow in root.GetComponentsInChildren<MeshFilter>(true).Where(f => f.name == Name && f.sharedMesh == null)) shadow.sharedMesh = shadow.transform.parent.GetComponent<MeshFilter>().sharedMesh;
        long before = 0, after = 0;
        foreach (MeshRenderer part in root.GetComponentsInChildren<MeshRenderer>(true).Where(p => p.name != Name && p.transform.Find(Name) == null && p.shadowCastingMode != ShadowCastingMode.Off).ToArray())
        {
            Mesh mesh = part.GetComponent<MeshFilter>().sharedMesh;
            if (mesh == null) continue;
            before += mesh.GetIndexCount(0) / 3;
            bool isThrown = Throws(part, mesh);
            if (isThrown && mesh.lodCount < 2)
            {
                after += mesh.GetIndexCount(0) / 3;
                continue;
            }
            // Your own head was only a shadow: OwnBody switches it on when it can be seen.
            if (part.shadowCastingMode == ShadowCastingMode.ShadowsOnly) part.enabled = false;
            part.shadowCastingMode = ShadowCastingMode.Off;
            if (!isThrown) continue;
            var shape = new GameObject(Name) { layer = part.gameObject.layer };
            shape.transform.SetParent(part.transform, false);
            shape.AddComponent<MeshFilter>().sharedMesh = mesh;
            var shadow = shape.AddComponent<MeshRenderer>();
            (shadow.sharedMaterials, shadow.shadowCastingMode) = (part.sharedMaterials, ShadowCastingMode.ShadowsOnly);
            shadow.forceMeshLod = (short)Slim.ShadowLevel(mesh);
            after += mesh.GetIndexCount(0, Slim.ShadowLevel(mesh)) / 3;
        }
        return $"{root.name}: shadows of {before / 1000}k triangles now {after / 1000}k";
    }

    public static string Rooms() => string.Join("\n", AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Rooms" }).Select(AssetDatabase.GUIDToAssetPath).Select(path =>
    {
        GameObject room = PrefabUtility.LoadPrefabContents(path);
        string told = Give(room.transform);
        PrefabUtility.SaveAsPrefabAsset(room, path);
        PrefabUtility.UnloadPrefabContents(room);
        return told;
    }));
}
