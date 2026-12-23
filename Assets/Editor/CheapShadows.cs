using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

// A lamp that shines all around draws everything six more times. Nobody sees in a shadow how many corners a thing has,
// so the simplest shape of every large part throws it, and cobwebs throw none.
public static class CheapShadows
{
    const string Name = "Shadow";

    public static string Give(Transform root)
    {
        // A part that several rooms share gets a new mesh whenever it is made again.
        foreach (MeshFilter shadow in root.GetComponentsInChildren<MeshFilter>(true).Where(f => f.name == Name && f.sharedMesh == null)) shadow.sharedMesh = shadow.transform.parent.GetComponent<MeshFilter>().sharedMesh;
        long before = 0, after = 0;
        foreach (MeshRenderer part in root.GetComponentsInChildren<MeshRenderer>(true).Where(p => p.name != Name && p.transform.Find(Name) == null && p.shadowCastingMode == ShadowCastingMode.On).ToArray())
        {
            Mesh mesh = part.GetComponent<MeshFilter>().sharedMesh;
            if (mesh == null) continue;
            before += mesh.GetIndexCount(0) / 3;
            bool isWeb = part.GetComponentsInParent<Transform>(true).Any(t => t.name.StartsWith("Cobweb"));
            if (isWeb) part.shadowCastingMode = ShadowCastingMode.Off;
            if (isWeb || mesh.lodCount < 2)
            {
                if (!isWeb) after += mesh.GetIndexCount(0) / 3;
                continue;
            }
            part.shadowCastingMode = ShadowCastingMode.Off;
            var shape = new GameObject(Name) { layer = part.gameObject.layer };
            shape.transform.SetParent(part.transform, false);
            shape.AddComponent<MeshFilter>().sharedMesh = mesh;
            var shadow = shape.AddComponent<MeshRenderer>();
            (shadow.sharedMaterials, shadow.shadowCastingMode) = (part.sharedMaterials, ShadowCastingMode.ShadowsOnly);
            shadow.forceMeshLod = (short)(mesh.lodCount - 1);
            after += mesh.GetIndexCount(0, mesh.lodCount - 1) / 3;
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
