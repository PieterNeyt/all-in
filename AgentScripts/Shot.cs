using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;

// One picture, always over the previous one in Temp.
public static class Shot
{
    public static string Take(string name, float fx, float fy, float fz, float tx, float ty, float tz, float fov)
    {
        var camera = new GameObject("Shot") { hideFlags = HideFlags.HideAndDontSave }.AddComponent<Camera>();
        camera.fieldOfView = fov;
        camera.nearClipPlane = 0.02f;
        camera.clearFlags = RenderSettings.skybox != null ? CameraClearFlags.Skybox : CameraClearFlags.SolidColor;
        camera.backgroundColor = Color.black;
        camera.GetUniversalAdditionalCameraData().renderPostProcessing = true;
        Vector3 from = new Vector3(fx, fy, fz);
        camera.transform.SetPositionAndRotation(from, Quaternion.LookRotation(new Vector3(tx, ty, tz) - from));
        var target = new RenderTexture(1600, 900, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
        camera.targetTexture = target;
        camera.Render();
        camera.Render();
        RenderTexture.active = target;
        var image = new Texture2D(1600, 900, TextureFormat.RGB24, false);
        image.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0);
        Directory.CreateDirectory("Temp/Shots");
        File.WriteAllBytes($"Temp/Shots/{name}.png", image.EncodeToPNG());
        RenderTexture.active = null;
        Object.DestroyImmediate(camera.gameObject);
        Object.DestroyImmediate(image);
        target.Release();
        Object.DestroyImmediate(target);
        return name;
    }
}
