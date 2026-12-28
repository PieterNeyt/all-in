using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

// Editor: the glass, its light and the trumpets of the throne room in the scene. Called by NightSetup.
public static class ThroneSetup
{
    const string GlassName = "Stained glass";
    const float GlassZ = ThroneRoom.HalfZ + ThroneGlass.Deep;
    // To the moon: high enough that the windows fall on the steps and the carpet, a little from aside.
    static readonly Vector3 ToMoon = new Vector3(0.1f, 0.7f, 0.8f).normalized;

    public static void Add(Room room)
    {
        Transform inside = room.transform;
        var windows = AssetDatabase.LoadAssetAtPath<Texture2D>(ThroneGlass.ColorsPath);
        var light = room.gameObject.AddComponent<ThroneLight>();
        (light.Room, light.Windows, light.Shadow) = (room, windows, ThroneGlass.Shadow(inside, ToMoon, GlassZ - 0.01f));
        (light.Shafts, light.Dust) = (Look("Glass shafts"), Look("Glass dust"));
        (light.ToMoon, light.Face, light.GlassZ) = (ToMoon, ThroneGlass.Face, GlassZ);
        light.Air = new Bounds(new Vector3(0f, 4.4f, 0f), new Vector3(2f * ThroneRoom.HalfX - 0.05f, 8.9f, 2f * ThroneRoom.HalfZ - 0.05f));

        var trumpets = room.gameObject.AddComponent<ThroneTrumpets>();
        // Those at the door first.
        (trumpets.Room, trumpets.Horns) = (room, inside.GetComponentsInChildren<Transform>(true).Where(t => t.name == ThroneThings.HornPart).OrderBy(t => inside.InverseTransformPoint(t.position).z).ToArray());
    }

    // Puts the glass in the room itself, so that every scene with this room has it. After RoomMaker.Make.
    public static string Glass()
    {
        string path = RoomMaker.PathOf(ThroneRoom.Plan);
        Material glass = Look("Stained glass");
        glass.SetTexture("_GlassColors", AssetDatabase.LoadAssetAtPath<Texture2D>(ThroneGlass.ColorsPath));
        EditorUtility.SetDirty(glass);
        GameObject room = PrefabUtility.LoadPrefabContents(path);
        Transform old = room.transform.Find(GlassName);
        if (old != null) Object.DestroyImmediate(old.gameObject);
        var pane = new GameObject(GlassName, typeof(MeshFilter), typeof(MeshRenderer));
        pane.transform.SetParent(room.transform, false);
        pane.GetComponent<MeshFilter>().sharedMesh = Panes(GlassZ);
        var look = pane.GetComponent<MeshRenderer>();
        (look.sharedMaterial, look.shadowCastingMode) = (glass, UnityEngine.Rendering.ShadowCastingMode.Off);
        PrefabUtility.SaveAsPrefabAsset(room, path);
        PrefabUtility.UnloadPrefabContents(room);
        return $"glass in {path}";
    }

    static Material Look(string name)
    {
        string path = $"Assets/Models/{name}.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material != null) return material;
        material = new Material(Shader.Find("All In/" + name));
        AssetDatabase.CreateAsset(material, path);
        return material;
    }

    static Mesh Panes(float z)
    {
        const string path = "Assets/Rooms/Throne panes.asset";
        Rect face = ThroneGlass.Face;
        var corners = new List<Vector3>();
        var places = new List<Vector4>();
        var order = new List<int>();
        foreach (Rect window in ThroneGlass.Windows.Select(w => w.Around))
        {
            int first = corners.Count;
            foreach ((float x, float y) in new[] { (window.xMin, window.yMin), (window.xMin, window.yMax), (window.xMax, window.yMax), (window.xMax, window.yMin) })
            {
                corners.Add(new Vector3(x, y, z));
                places.Add(new Vector4((x - face.xMin) / face.width, (y - face.yMin) / face.height, 0f, 0f));
            }
            order.AddRange(new[] { first, first + 1, first + 2, first, first + 2, first + 3 });
        }
        var mesh = new Mesh { name = "Throne panes", vertices = corners.ToArray(), normals = corners.Select(_ => Vector3.back).ToArray(), colors = corners.Select(_ => Color.white).ToArray(), triangles = order.ToArray() };
        mesh.SetUVs(0, places);
        mesh.RecalculateBounds();
        AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(mesh, path);
        return mesh;
    }
}
