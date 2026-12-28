using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// Without playing: the compass and the body chart on their own, and the chart at its place beside the shop in the scene Night. Pictures Temp/Shots/counter_*.png
public static class SeeCounter
{
    static Texture2D Take(Vector3 from, Vector3 to, float fov, int wide, int high)
    {
        var camera = new GameObject("Shot") { hideFlags = HideFlags.HideAndDontSave }.AddComponent<Camera>();
        (camera.fieldOfView, camera.nearClipPlane, camera.clearFlags, camera.backgroundColor) = (fov, 0.01f, CameraClearFlags.SolidColor, new Color(0.05f, 0.05f, 0.06f));
        camera.GetUniversalAdditionalCameraData().renderPostProcessing = true;
        camera.transform.SetPositionAndRotation(from, Quaternion.LookRotation(to - from));
        var target = new RenderTexture(wide, high, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
        camera.targetTexture = target;
        camera.Render();
        camera.Render();
        RenderTexture.active = target;
        var image = new Texture2D(wide, high, TextureFormat.RGB24, false);
        image.ReadPixels(new Rect(0, 0, wide, high), 0, 0);
        RenderTexture.active = null;
        Object.DestroyImmediate(camera.gameObject);
        target.Release();
        return image;
    }

    static void Sheet(string name, List<Texture2D> all, int across)
    {
        int wide = all[0].width, high = all[0].height, up = (all.Count + across - 1) / across;
        var sheet = new Texture2D(wide * across, high * up, TextureFormat.RGB24, false);
        for (int i = 0; i < all.Count; i++) sheet.SetPixels(i % across * wide, (up - 1 - i / across) * high, wide, high, all[i].GetPixels());
        Directory.CreateDirectory("Temp/Shots");
        File.WriteAllBytes($"Temp/Shots/counter_{name}.png", sheet.EncodeToPNG());
    }

    static Light Lamp(Vector3 at, float range, float power)
    {
        var lamp = new GameObject("Lamp") { hideFlags = HideFlags.HideAndDontSave }.AddComponent<Light>();
        (lamp.type, lamp.range, lamp.intensity, lamp.color) = (LightType.Point, range, power, new Color(1f, 0.85f, 0.66f));
        lamp.transform.position = at;
        return lamp;
    }

    static GameObject Load(string name) => AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Models/{name}.prefab");
    static string Count(GameObject model) => string.Join(", ", model.GetComponentsInChildren<MeshFilter>(true).Select(m => $"{m.name} {m.sharedMesh.GetIndexCount(0) / 3}"));

    public static string Compass()
    {
        Vector3 at = new Vector3(0f, 3000f, 0f);
        GameObject one = Object.Instantiate(Load("Compass"), at, Quaternion.identity);
        one.transform.Find("Needle").localRotation = Quaternion.Euler(0f, 35f, 0f);
        Light warm = Lamp(at + new Vector3(0.35f, 0.5f, -0.25f), 3f, 1.1f);
        var all = new List<Texture2D>();
        foreach (Vector3 from in new[] { new Vector3(0f, 0.2f, -0.16f), new Vector3(0.17f, 0.11f, -0.13f), new Vector3(-0.2f, 0.07f, -0.02f), new Vector3(0.05f, 0.09f, 0.22f) }) all.Add(Take(at + from, at + Vector3.up * 0.02f, 34f, 800, 600));
        Sheet("compass", all, 2);
        Object.DestroyImmediate(one);
        Object.DestroyImmediate(warm.gameObject);
        return Count(Load("Compass"));
    }

    // Empty, two parts, half way through the third, and all of it.
    public static string Chart()
    {
        Vector3 at = new Vector3(0f, 3000f, 0f);
        GameObject one = Object.Instantiate(Load(BodyChartModel.Name), at, Quaternion.identity);
        Light warm = Lamp(at + new Vector3(0.6f, 0.7f, 1.2f), 5f, 2.2f);
        MeshFilter[] inks = Enumerable.Range(0, 4).Select(i => one.transform.Find(BodyChartModel.InkName + (Good.Brain + (byte)i)).GetComponent<MeshFilter>()).ToArray();
        var all = new List<Texture2D>();
        foreach (float[] much in new[] { new[] { 0f, 0f, 0f, 0f }, new[] { 1f, 0f, 0.45f, 0f }, new[] { 1f, 0.5f, 1f, 0.3f }, new[] { 1f, 1f, 1f, 1f } })
        {
            for (int i = 0; i < 4; i++)
            {
                inks[i].gameObject.SetActive(much[i] > 0f);
                Mesh mesh = Object.Instantiate(AssetDatabase.LoadAllAssetsAtPath($"Assets/Models/{BodyChartModel.Name} meshes.asset").OfType<Mesh>().First(m => m.name == inks[i].name));
                mesh.SetSubMesh(0, new SubMeshDescriptor(0, (int)(mesh.GetIndexCount(0) / 3 * much[i]) * 3), MeshUpdateFlags.DontRecalculateBounds);
                inks[i].sharedMesh = mesh;
            }
            all.Add(Take(at + new Vector3(0f, 0.04f, 1.35f), at + Vector3.up * 0.04f, 46f, 700, 1000));
        }
        Sheet("chart", all, 4);
        Object.DestroyImmediate(one);
        Object.DestroyImmediate(warm.gameObject);
        return Count(Load(BodyChartModel.Name));
    }

    // In the space of the shop: where one stands, and what one looks at.
    public static string Shop(string name, float fx, float fy, float fz, float tx, float ty, float tz, float fov, float lamp)
    {
        Transform shop = Object.FindAnyObjectByType<Shop>().transform, room = shop.parent;
        Vector3 stood = room.position;
        room.position = new Vector3(300f, 0f, 0f);
        Vector3 from = shop.TransformPoint(fx, fy, fz), to = shop.TransformPoint(tx, ty, tz);
        Light own = Lamp(from + Vector3.up * 0.4f, 12f, lamp);
        Sheet(name, new List<Texture2D> { Take(from, to, fov, 1400, 900) }, 1);
        Object.DestroyImmediate(own.gameObject);
        room.position = stood;
        return name;
    }
}
