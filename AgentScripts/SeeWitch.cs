using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering.Universal;

// The witch room, its stair and the low door in the open scene Night, with their own lamps. Pictures Temp/Shots/witch_*.png
public static class SeeWitch
{
    public static string Run()
    {
        Transform room = Object.FindObjectsByType<Room>(FindObjectsInactive.Include).First(r => r.name == "Witch room").transform, hall = Object.FindObjectsByType<Room>(FindObjectsInactive.Include).First(r => r.name == "Hall").transform;
        Vector3 middle = new Vector3(0f, 0f, -5.03f), eye = Vector3.up * 1.6f;
        Take("witch_in", room, middle + eye + new Vector3(0.4f, 0f, 4.6f), middle + Vector3.up * 1.2f);
        for (int i = 0; i < 6; i++) Take($"witch_wall_{i * 60}", room, middle + Vector3.up * 2f - Way(i) * 1.5f, middle + Way(i) * 5f + Vector3.up * 1.6f);
        Take("witch_vault", room, middle + eye + Way(3) * 3f, middle + Vector3.up * 6f);
        Take("witch_circle", room, middle + new Vector3(0f, 3.4f, 2.6f), middle);
        Take("witch_stair_up", room, new Vector3(0f, 1.7f, 0.5f), new Vector3(0f, 5f, 6f));
        Take("witch_stair_down", room, new Vector3(0f, 8.6f, 10.4f), new Vector3(0f, 3f, 3f));
        Take("witch_low_door", hall, hall.InverseTransformPoint(room.TransformPoint(new Vector3(0f, 8.6f, 14.5f))), hall.InverseTransformPoint(room.TransformPoint(new Vector3(0f, 8.1f, 10.8f))));
        return $"witch at {room.position}, hall at {hall.position}";
    }

    static Vector3 Way(int wall) => Quaternion.Euler(0f, wall * 60f, 0f) * Vector3.forward;

    static void Take(string name, Transform room, Vector3 from, Vector3 to)
    {
        var camera = new GameObject("Shot").AddComponent<Camera>();
        (camera.fieldOfView, camera.nearClipPlane, camera.backgroundColor, camera.clearFlags) = (80f, 0.02f, Color.black, CameraClearFlags.SolidColor);
        camera.GetUniversalAdditionalCameraData().renderPostProcessing = true;
        Vector3 at = room.TransformPoint(from);
        camera.transform.SetPositionAndRotation(at, Quaternion.LookRotation(room.TransformPoint(to) - at));
        var target = new RenderTexture(960, 540, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        camera.targetTexture = target;
        camera.Render();
        RenderTexture.active = target;
        var picture = new Texture2D(960, 540, TextureFormat.RGB24, false);
        picture.ReadPixels(new Rect(0, 0, 960, 540), 0, 0);
        File.WriteAllBytes($"Temp/Shots/{name}.png", picture.EncodeToPNG());
        RenderTexture.active = null;
        camera.targetTexture = null;
        foreach (Object made in new Object[] { camera.gameObject, target, picture }) Object.DestroyImmediate(made);
    }
}
