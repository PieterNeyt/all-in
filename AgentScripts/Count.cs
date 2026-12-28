using System.Linq;
using UnityEditor;
using UnityEngine;

// The triangles of one model, near and far, and of each of its parts.
public static class Count
{
    public static string Of(string name)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{Model.Folder}/{name}.prefab");
        var parts = prefab.GetComponentsInChildren<Renderer>(true).Select(r => (r.name, mesh: r is SkinnedMeshRenderer skin ? skin.sharedMesh : r.GetComponent<MeshFilter>().sharedMesh));
        return Model.Report(prefab, 90000) + "\n" + string.Join("\n", parts.Select(p => $"{p.name}: {p.mesh.GetIndexCount(0, 0) / 3}"));
    }
}
