using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

// Pictures of the guest of the crypt without playing: unity command script run --file AgentScripts/SeeVampire.cs --entry SeeVampire.Model, or SeeVampire.Poses with a name
public static class SeeVampire
{
    static readonly Vector3 Far = new Vector3(300f, 0f, 300f);

    static Texture2D Take(Camera camera, Vector3 from, Vector3 to, float fov, int wide, int high)
    {
        camera.transform.position = Far + from;
        camera.transform.LookAt(Far + to);
        camera.fieldOfView = fov;
        var screen = new RenderTexture(wide, high, 24);
        camera.targetTexture = screen;
        camera.Render();
        RenderTexture was = RenderTexture.active;
        RenderTexture.active = screen;
        var picture = new Texture2D(wide, high, TextureFormat.RGB24, false);
        picture.ReadPixels(new Rect(0, 0, wide, high), 0, 0);
        picture.Apply();
        RenderTexture.active = was;
        camera.targetTexture = null;
        Object.DestroyImmediate(screen);
        return picture;
    }

    static void Sheet(Texture2D[] all, int across, string name)
    {
        int w = all[0].width, h = all[0].height, rows = (all.Length + across - 1) / across;
        var sheet = new Texture2D(w * across, h * rows, TextureFormat.RGB24, false);
        for (int i = 0; i < all.Length; i++) sheet.SetPixels(i % across * w, (rows - 1 - i / across) * h, w, h, all[i].GetPixels());
        Directory.CreateDirectory("Temp/Shots");
        File.WriteAllBytes($"Temp/Shots/{name}.png", sheet.EncodeToPNG());
        foreach (Texture2D t in all) Object.DestroyImmediate(t);
        Object.DestroyImmediate(sheet);
    }

    static string With(Func<Camera, Transform, string> what)
    {
        var stage = new GameObject("See vampire");
        try
        {
            Camera camera = new GameObject("Eye").AddComponent<Camera>();
            camera.transform.SetParent(stage.transform);
            (camera.clearFlags, camera.backgroundColor, camera.nearClipPlane, camera.farClipPlane) = (CameraClearFlags.SolidColor, new Color(0.09f, 0.09f, 0.11f), 0.02f, 30f);
            foreach ((Vector3 at, float strong, Color colour) in new[] { (new Vector3(1.6f, 2.6f, 2.2f), 9f, new Color(1f, 0.8f, 0.6f)), (new Vector3(-2.2f, 1.8f, 1f), 3f, new Color(0.6f, 0.75f, 1f)), (new Vector3(0f, 2.4f, -2.4f), 4f, Color.white) })
            {
                Light lamp = new GameObject("Lamp").AddComponent<Light>();
                lamp.transform.SetParent(stage.transform);
                lamp.transform.position = Far + at;
                (lamp.type, lamp.range, lamp.intensity, lamp.color) = (LightType.Point, 8f, strong, colour);
            }
            var body = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Models/Crypt vampire.prefab"), stage.transform);
            body.transform.position = Far;
            return what(camera, body.transform);
        }
        finally { Object.DestroyImmediate(stage); }
    }

    static Transform Find(Transform root, string name)
    {
        foreach (Transform t in root.GetComponentsInChildren<Transform>(true)) if (t.name == name) return t;
        throw new Exception("no " + name);
    }

    public static string Model() => With((camera, body) =>
    {
        var rig = new VampireRig(body);
        var shirt = new VampireShirt(rig, Find(body, "Skirt").GetComponent<MeshFilter>());
        shirt.Show(0.1f);
        Vector3 head = Find(body, "Head").position - Far + Vector3.up * 0.13f;
        Sheet(new[]
        {
            Take(camera, new Vector3(0.6f, 1.3f, 3.1f), Vector3.up * 0.95f, 40f, 640, 900), Take(camera, new Vector3(3.1f, 1.3f, 0.2f), Vector3.up * 0.95f, 40f, 640, 900), Take(camera, new Vector3(-1.2f, 1.5f, -2.9f), Vector3.up * 0.95f, 40f, 640, 900),
        }, 3, "vampire_body");
        Sheet(new[]
        {
            Take(camera, head + new Vector3(0f, 0f, 0.75f), head, 36f, 640, 640), Take(camera, head + new Vector3(0.5f, 0.05f, 0.55f), head, 36f, 640, 640), Take(camera, head + new Vector3(0.75f, 0.1f, 0f), head, 36f, 640, 640),
            Take(camera, head + new Vector3(0f, -0.25f, 0.6f), head, 30f, 640, 640), Take(camera, head + new Vector3(-0.4f, 0.3f, -0.6f), head, 40f, 640, 640), Take(camera, Find(body, "Hand R").position - Far + new Vector3(-0.45f, 0.1f, 0.3f), Find(body, "Hand R").position - Far + Vector3.down * 0.08f, 36f, 640, 640),
        }, 3, "vampire_head");

        return $"head at {head:F2}, hands at {Find(body, "Hand R").position - Far:F2}";
    });

    // Name: climb, sniff, hunt, go, seek, cower or bite.
    public static string Poses(string name) => With((camera, body) =>
    {
        var rig = new VampireRig(body);
        var shirt = new VampireShirt(rig, Find(body, "Skirt").GetComponent<MeshFilter>());
        var pose = new VampirePose();
        var feet = new VampireFeet();
        feet.Place(Vector3.zero, 0f);
        var bed = new VampireBed { At = new Vector3(0f, 0f, -0.9f), Turn = 0f, Aside = -1f };
        const float step = 0.02f;
        (float length, float speed) = name switch { "climb" => (3.3f, 0f), "sniff" => (5.5f, 0f), "hunt" => (1.3f, 3.4f), "go" => (2.6f, 1.35f), "seek" => (3.6f, 0f), "cower" => (1.6f, 0f), "bite" => (1.6f, 0f), _ => throw new ArgumentException(name) };
        const int count = 16;
        var all = new Texture2D[count];
        Vector3 at = Vector3.zero, eyes = new Vector3(0f, 1.6f, name == "bite" ? 0.5f : 3f);
        int taken = 0;
        for (float t = 0f; taken < count; t += step)
        {
            Vector3 moved = Vector3.forward * (speed * step);
            at += moved;
            if (speed > 0f) feet.Step(at, 0f, moved, name == "go" ? VampirePoses.SlowStride : VampirePoses.Stride, step);
            switch (name)
            {
                case "climb": VampirePoses.Climb(pose, bed, t, eyes + Vector3.left * 2f); break;
                case "sniff": VampirePoses.Sniff(pose, bed, t, eyes + Vector3.left * 2f); break;
                case "hunt": VampirePoses.Hunt(pose, feet, at, 0f, t, speed, at + eyes); break;
                case "go": VampirePoses.Go(pose, feet, at, 0f, t, speed, false); break;
                case "seek": VampirePoses.Seek(pose, feet, at, 0f, t, eyes); break;
                case "cower": VampirePoses.Cower(pose, feet, at, 0f, t, eyes); break;
                case "bite": VampirePoses.Bite(pose, feet, at, 0f, t, eyes + new Vector3(0.075f, -0.17f, -0.05f)); break;
            }
            rig.Put(pose);
            shirt.Show(step);
            if (t < length * taken / (count - 1f) - 0.001f) continue;
            bool isSide = name is "climb" or "sniff" ? false : taken % 4 < 2;
            all[taken++] = name is "climb" or "sniff" ? Take(camera, new Vector3(-2.7f, 1.5f, 1.4f), new Vector3(-0.3f, 0.95f, -0.1f), 46f, 480, 480) : Take(camera, at + (isSide ? new Vector3(-2.6f, 1.2f, 0.4f) : new Vector3(0.7f, 1.4f, 2.6f)), at + Vector3.up * 0.95f, 48f, 480, 480);
        }
        Sheet(all, 4, "vampire_" + name);

        return "ok";
    });
}
