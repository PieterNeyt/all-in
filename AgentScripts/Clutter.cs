using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

// The rooms as they stand in the finished Night scene, with a white light in them: what lies around, and pictures from every door and from above. Not playing.
//   unity command --project-path . script run --file AgentScripts/Clutter.cs --entry Clutter.Of --args "[\"Library\", \"after\"]"
public static class Clutter
{
    public static string Of(string name, string to)
    {
        if (!EditorSceneManager.GetActiveScene().path.EndsWith("Night.unity")) EditorSceneManager.OpenScene("Assets/Scenes/Night.unity");
        House house = Object.FindAnyObjectByType<House>();
        Room room = house.Rooms.First(r => r != null && r.Name == name);
        string folder = $"Temp/{to}";
        Directory.CreateDirectory(folder);
        int number = Array.IndexOf(house.Rooms, room);
        Transform root = room.transform;
        Shader.SetGlobalVectorArray("_DoorwaySides", Enumerable.Repeat(new Vector4(0f, 0f, 0f, 1f), Doorway.Slots * Sightlines.PerRoom).ToArray());
        var stage = new GameObject("Stage") { hideFlags = HideFlags.DontSave };
        // Deep below the ground there is only mist.
        Vector3 parked = root.position;
        root.position = new Vector3(0f, 0f, 500f);
        Room[] others = house.Rooms.Where(r => r != null && r != room && r.gameObject.activeSelf).ToArray();
        foreach (Room other in others) other.gameObject.SetActive(false);
        try
        {
            stage.transform.SetParent(root, false);
            foreach (Vector3 at in new[] { new Vector3(0f, 0f, 0f), new Vector3(0.6f, 0f, 0.6f), new Vector3(-0.6f, 0f, 0.6f), new Vector3(0.6f, 0f, -0.6f), new Vector3(-0.6f, 0f, -0.6f) })
            {
                Light lamp = new GameObject("White").AddComponent<Light>();
                lamp.transform.SetParent(stage.transform, false);
                lamp.transform.localPosition = new Vector3(room.Bounds.center.x + at.x * room.Bounds.extents.x, 2.8f, room.Bounds.center.z + at.z * room.Bounds.extents.z);
                (lamp.range, lamp.intensity) = (16f, 22f);
                lamp.GetUniversalAdditionalLightData().renderingLayers = ~0u;
            }
            var camera = new GameObject("Camera").AddComponent<Camera>();
            camera.transform.SetParent(stage.transform, false);
            (camera.nearClipPlane, camera.farClipPlane, camera.fieldOfView, camera.clearFlags, camera.backgroundColor) = (0.05f, 60f, 74f, CameraClearFlags.SolidColor, Color.black);
            var files = new List<string>();
            for (int port = 0; port < NightRing.Ports(number); port++)
            {
                Transform door = room.At(NightRing.PortName(number, port));
                camera.transform.SetPositionAndRotation(door.TransformPoint(0f, 1.6f, -1.1f), door.rotation * Quaternion.Euler(12f, 180f, 0f));
                files.Add(Take(camera, $"{folder}/{name} {port}.png"));
            }
            Bounds all = room.Bounds;
            camera.orthographic = true;
            camera.orthographicSize = Mathf.Max(all.extents.z, all.extents.x / 1.7778f);
            float high = number == NightRing.Hall ? 4.9f : Mathf.Min(3.4f, all.size.y * 0.7f);
            camera.transform.SetLocalPositionAndRotation(new Vector3(all.center.x, high, all.center.z), Quaternion.Euler(90f, 0f, 0f));
            (camera.nearClipPlane, camera.farClipPlane) = (0.01f, high + 3f);
            files.Add(Take(camera, $"{folder}/{name} above.png"));
            return string.Join("\n", files);
        }
        finally
        {
            Object.DestroyImmediate(stage);
            foreach (Room other in others) other.gameObject.SetActive(true);
            root.position = parked;
        }
    }

    // Everything of a room by its parts: where, how large, triangles, and what hangs on it.
    public static string List(string name)
    {
        if (!EditorSceneManager.GetActiveScene().path.EndsWith("Night.unity")) EditorSceneManager.OpenScene("Assets/Scenes/Night.unity");
        Room room = Object.FindAnyObjectByType<House>().Rooms.First(r => r != null && r.Name == name);
        var lines = new List<string>();
        IEnumerable<Transform> parts = room.transform.Cast<Transform>().SelectMany(t => t.name is "Things" or "Shell" or "Blocks" ? t.Cast<Transform>() : new[] { t });
        foreach (Transform part in parts)
        {
            MeshFilter[] seen = part.GetComponentsInChildren<MeshFilter>(true).Where(f => f.sharedMesh != null && f.GetComponent<MeshRenderer>() != null).ToArray();
            if (seen.Length == 0) continue;
            Bounds b = new Bounds();
            bool first = true;
            foreach (MeshFilter f in seen)
                for (int i = 0; i < 8; i++)
                {
                    Bounds own = f.sharedMesh.bounds;
                    Vector3 p = room.transform.InverseTransformPoint(f.transform.TransformPoint(own.center + Vector3.Scale(own.extents, new Vector3((i & 1) * 2 - 1, (i >> 1 & 1) * 2 - 1, (i >> 2) * 2 - 1))));
                    if (first) b = new Bounds(p, Vector3.zero);
                    first = false;
                    b.Encapsulate(p);
                }
            string scripts = string.Join(",", part.GetComponentsInChildren<MonoBehaviour>(true).Where(m => m != null).Select(m => m.GetType().Name).Distinct());
            lines.Add($"{part.name}|{b.min.x:F1} {b.min.y:F1} {b.min.z:F1}|{b.max.x:F1} {b.max.y:F1} {b.max.z:F1}|{seen.Sum(f => f.sharedMesh.GetIndexCount(0) / 3)}|{scripts}");
        }
        return string.Join("\n", lines);
    }

    static string Take(Camera camera, string path)
    {
        const int wide = 1280, high = 720;
        var target = new RenderTexture(wide, high, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
        var picture = new Texture2D(wide, high, TextureFormat.RGB24, false);
        camera.targetTexture = target;
        camera.Render();
        RenderTexture.active = target;
        picture.ReadPixels(new Rect(0, 0, wide, high), 0, 0);
        File.WriteAllBytes(path, picture.EncodeToPNG());
        RenderTexture.active = null;
        camera.targetTexture = null;
        Object.DestroyImmediate(target);
        Object.DestroyImmediate(picture);
        return path;
    }
}
