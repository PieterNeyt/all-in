using System.Linq;
using UnityEditor;
using UnityEngine;

public static class NoMesh
{
    public static string Find() => string.Join("\n", AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Rooms", "Assets/Models" }).Select(AssetDatabase.GUIDToAssetPath).SelectMany(p => AssetDatabase.LoadAssetAtPath<GameObject>(p).GetComponentsInChildren<MeshFilter>(true).Where(f => f.sharedMesh == null).Select(f => p + ": " + f.transform.parent?.name + "/" + f.name)).Take(40));
}
