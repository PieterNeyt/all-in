using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// What refers to something that is gone: meshes of faces, flames of candles.
public static class Loose
{
    public static string In(string scene)
    {
        EditorSceneManager.OpenScene($"Assets/Scenes/{scene}.unity");
        string Way(Transform t) => t == null ? "" : Way(t.parent) + "/" + t.name;
        var told = Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include).Where(f => f.sharedMesh == null).Select(f => "no mesh " + Way(f.transform))
            .Concat(Object.FindObjectsByType<Flicker>(FindObjectsInactive.Include).Where(f => f.Flames == null || f.Flames.Length == 0 || f.Flames.Any(x => x == null)).Select(f => "no flames " + Way(f.transform))).ToArray();
        return scene + " " + told.Length + "\n" + string.Join("\n", told.Take(30));
    }
}
