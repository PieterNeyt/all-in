using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering.Universal;

// Every hook in the open scene, from where a friend stands. Pictures Temp/Shots/hook_*.png
public static class SeeHooks
{
    public static string Run()
    {
        Hook[] hooks = Object.FindObjectsByType<Hook>(FindObjectsInactive.Include).OrderBy(h => h.Room).ToArray();
        for (int i = 0; i < hooks.Length; i++)
        {
            Transform below = hooks[i].transform;
            Take($"hook_{i:00}_{below.GetComponentInParent<Room>(true).name.Replace(' ', '_')}", below.TransformPoint(0.4f, 1.6f, 1.6f), below.position + Vector3.up * hooks[i].High * 0.6f, 85f);
        }
        return string.Join("\n", hooks.Select((h, i) => $"{i} {h.GetComponentInParent<Room>(true).name} at {h.transform.position:0.00}, {h.High:0.00} m high"));
    }

    static void Take(string name, Vector3 from, Vector3 to, float zoom)
    {
        var camera = new GameObject("Shot").AddComponent<Camera>();
        (camera.fieldOfView, camera.nearClipPlane) = (zoom, 0.02f);
        camera.GetUniversalAdditionalCameraData().renderPostProcessing = false;
        camera.transform.SetPositionAndRotation(from, Quaternion.LookRotation(to - from));
        var lamp = new GameObject("Lamp").AddComponent<Light>();
        lamp.transform.position = from;
        (lamp.type, lamp.range, lamp.intensity) = (LightType.Point, 12f, 6f);
        var target = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        camera.targetTexture = target;
        camera.Render();
        camera.Render();
        RenderTexture.active = target;
        var image = new Texture2D(1280, 720, TextureFormat.RGB24, false);
        image.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
        Directory.CreateDirectory("Temp/Shots");
        File.WriteAllBytes($"Temp/Shots/{name}.png", image.EncodeToPNG());
        RenderTexture.active = null;
        Object.DestroyImmediate(camera.gameObject);
        Object.DestroyImmediate(lamp.gameObject);
        Object.DestroyImmediate(image);
        Object.DestroyImmediate(target);
    }
}
