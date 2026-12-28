using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;

// Pictures of Gerald and of what belongs to him, in the scene Night without playing it.
public static class TryGerald
{
    static Texture2D Take(Vector3 from, Vector3 to, float fov, int wide, int high)
    {
        var camera = new GameObject("Shot") { hideFlags = HideFlags.HideAndDontSave }.AddComponent<Camera>();
        (camera.fieldOfView, camera.nearClipPlane, camera.clearFlags, camera.backgroundColor) = (fov, 0.02f, CameraClearFlags.SolidColor, Color.black);
        camera.GetUniversalAdditionalCameraData().renderPostProcessing = true;
        camera.transform.SetPositionAndRotation(from, Quaternion.LookRotation(to - from));
        var target = new RenderTexture(wide, high, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
        camera.targetTexture = target;
        camera.Render();
        camera.Render();
        RenderTexture.active = target;
        var image = new Texture2D(wide, high, TextureFormat.RGB24, false);
        image.ReadPixels(new Rect(0, 0, wide, high), 0, 0);
        image.Apply();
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
        File.WriteAllBytes($"Temp/Shots/{name}.png", sheet.EncodeToPNG());
    }

    // A room from a place in it to a place in it; a lamp of our own shows what is dark.
    public static string Look(string name, int room, float fx, float fy, float fz, float tx, float ty, float tz, float fov, float lamp)
    {
        Transform at = Object.FindAnyObjectByType<House>().Rooms[room].transform;
        // The mist gets thick far below the hall.
        Vector3 stood = at.position;
        at.position = new Vector3(300f, 0f, 0f);
        var light = new GameObject("Lamp") { hideFlags = HideFlags.HideAndDontSave }.AddComponent<Light>();
        (light.type, light.range, light.intensity) = (LightType.Point, 14f, lamp);
        Vector3 from = at.TransformPoint(new Vector3(fx, fy, fz)), to = at.TransformPoint(new Vector3(tx, ty, tz));
        light.transform.position = from + Vector3.up * 0.5f;
        var shown = new List<GameObject>();
        foreach (PartSpot spot in at.GetComponentsInChildren<PartSpot>())
        {
            GameObject part = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Models/{Goods.Of(spot.What).Name}.prefab"), spot.transform.position, spot.transform.rotation);
            shown.Add(part);
        }
        Sheet(name, new List<Texture2D> { Take(from, to, fov, 1400, 800) }, 1);
        foreach (GameObject one in shown) Object.DestroyImmediate(one);
        Object.DestroyImmediate(light.gameObject);
        at.position = stood;
        return name;
    }

    // Gerald with every number of parts, in his window, near and from where the buyer stands.
    public static string Stages()
    {
        var growth = Object.FindAnyObjectByType<GeraldGrowth>();
        Transform root = growth.transform.parent;
        var all = new List<Texture2D>();
        foreach (float far in new[] { 1f, 2f })
            foreach (int parts in new[] { 0, 1, 3, 7, 15 })
            {
                typeof(GeraldGrowth).GetMethod("Awake", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(growth, null);
                growth.Show(parts, true);
                Vector3 hat = growth.Moves.Body.Hat.localPosition;
                growth.Moves.Body.Hat.localPosition = growth.Moves.Body.HatRest;
                all.Add(far == 1f ? Take(root.TransformPoint(0f, 1.62f, 1.15f), root.TransformPoint(0f, 1.72f, 0f), 62f, 480, 640) : Take(root.TransformPoint(0.5f, 1.65f, 3.6f), root.TransformPoint(0f, 1.3f, 0f), 52f, 480, 640));
                growth.Moves.Body.Hat.localPosition = hat;
                growth.Show(0, true);
                growth.Shirt.localScale = Vector3.one;
            }
        Sheet("gerald_stages", all, 5);
        return "Temp/Shots/gerald_stages.png";
    }
}
