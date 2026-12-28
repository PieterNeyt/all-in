using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// All rooms and models next to each other with their names, in Assets/Scenes/Overview.unity, seen as polygons.
public static class Overview
{
    static readonly List<string> empty = new();
    static float z;

    public static string Make()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        empty.Clear();
        z = 0f;
        string[] rooms = Find("Assets/Rooms"), models = Find("Assets/Models");
        var hall = models.Where(p => p.EndsWith("/Hall.prefab") || p.EndsWith("/Split stairs.prefab"));
        int count = Rows("ROOMS", hall.Concat(rooms), 160f, 6f);
        Bounds roomsAt = All();
        float start = z;
        count += Rows("MODELS", models.Where(p => !p.EndsWith(" film.prefab")).Except(hall), 120f, 1f);
        count += Rows("MODELS OF THE FILM", models.Where(p => p.EndsWith(" film.prefab")), 120f, 1f);
        EditorSceneManager.SaveScene(scene, "Assets/Scenes/Overview.unity");

        SceneView first = SceneView.lastActiveSceneView, second = SceneView.sceneViews.Cast<SceneView>().FirstOrDefault(v => v != first);
        if (second == null) second = EditorWindow.CreateWindow<SceneView>(typeof(SceneView));
        Show(first, "Rooms", roomsAt.center, 60f);
        Show(second, "Models", new Vector3(20f, 0f, start - 12f), 18f);
        return $"{count} placed, depth {-z:0} m, nothing to see in: {string.Join(", ", empty)}";
    }

    static string[] Find(string folder) => AssetDatabase.FindAssets("t:Prefab", new[] { folder }).Select(AssetDatabase.GUIDToAssetPath).OrderBy(p => p).ToArray();

    static int Rows(string title, IEnumerable<string> paths, float width, float gap)
    {
        var parent = new GameObject(title).transform;
        var placed = new List<(GameObject thing, Bounds size)>();
        foreach (string path in paths)
        {
            var thing = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path), parent);
            var seen = thing.GetComponentsInChildren<Renderer>().Where(r => r is MeshRenderer or SkinnedMeshRenderer).ToArray();
            if (seen.Length == 0) { empty.Add(thing.name); Object.DestroyImmediate(thing); continue; }
            Bounds size = seen[0].bounds;
            foreach (Renderer r in seen) size.Encapsulate(r.bounds);
            placed.Add((thing, size));
        }
        Label(title, parent, new Vector3(0f, 0f, z - 4f), 3f);
        z -= 8f;
        // Large things first, so that small ones do not drown between them; a landscape comes last.
        foreach (var group in placed.GroupBy(p => Mathf.Max(p.size.size.x, p.size.size.y, p.size.size.z) switch { > 200f => 9, > 6f => 0, > 1.5f => 1, > 0.4f => 2, _ => 3 }).OrderBy(g => g.Key))
        {
            float x = 0f, deep = 0f, space = group.Key == 3 ? gap * 0.4f : gap;
            foreach (var (thing, size) in group)
            {
                float wide = Mathf.Max(size.size.x, 0.5f);
                if (x > 0f && x + wide > width / (1 + group.Key)) { x = 0f; z -= deep + space * 2f; deep = 0f; }
                thing.transform.position += new Vector3(x, 0f, z) - new Vector3(size.min.x, size.min.y, size.max.z);
                Label(thing.name, parent, new Vector3(x, 0f, z - size.size.z - space * 0.3f), Mathf.Clamp(wide * 0.12f, 0.06f, 1.2f));
                x += wide + space;
                deep = Mathf.Max(deep, size.size.z);
            }
            z -= deep + space * 3f;
        }
        return placed.Count;
    }

    static void Label(string text, Transform parent, Vector3 at, float height)
    {
        var label = new GameObject("Name of " + text).AddComponent<TextMesh>();
        label.transform.SetParent(parent);
        label.transform.SetPositionAndRotation(at, Quaternion.Euler(60f, 0f, 0f));
        label.text = text;
        label.fontSize = 48;
        label.characterSize = height * 0.2f;
    }

    static Bounds All()
    {
        var seen = Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude);
        Bounds all = seen[0].bounds;
        foreach (MeshRenderer r in seen) all.Encapsulate(r.bounds);
        return all;
    }

    static void Show(SceneView view, string name, Vector3 at, float size)
    {
        view.titleContent = new GUIContent(name);
        view.cameraMode = SceneView.GetBuiltinCameraMode(DrawCameraMode.TexturedWire);
        view.sceneLighting = false;
        view.drawGizmos = false;
        view.LookAt(at, Quaternion.Euler(40f, 0f, 0f), size, false, true);
        view.Show();
        view.Repaint();
    }
}
