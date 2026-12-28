using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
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

    // ---- Him alone in his window, without the castle: quick to make again

    static GeraldMoves Studio()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        (RenderSettings.ambientMode, RenderSettings.ambientLight, RenderSettings.fog) = (UnityEngine.Rendering.AmbientMode.Flat, new Color(0.05f, 0.055f, 0.07f), false);
        Transform root = new GameObject("Gerald").transform, he = CastleSetup.Put("Gerald at the window", root), stall = CastleSetup.Put("Gerald stall", root);
        CastleSetup.Put("Gerald night", root);
        foreach (var ware in GeraldShop.Wares) CastleSetup.Put(ware.name, root).SetLocalPositionAndRotation(ware.at, Quaternion.Euler(0f, ware.turn, 0f));
        Light Lamp(string name, Vector3 at, float range, float bright, Color color)
        {
            var light = new GameObject(name).AddComponent<Light>();
            light.transform.SetParent(root, false);
            light.transform.localPosition = at;
            (light.type, light.range, light.intensity, light.color) = (LightType.Point, range, bright, color);
            return light;
        }
        // The lamp of the room behind the buyer.
        Lamp("Room", new Vector3(0.8f, 2.4f, 2.6f), 7f, 2.6f, new Color(1f, 0.78f, 0.55f));
        var face = he.gameObject.AddComponent<Face>();
        face.Find();
        GeraldMoves moves = GeraldBuild.Moves(he, face, Lamp("Lantern light", new Vector3(-0.05f, 1.36f, -0.02f), 3.2f, 1.6f, new Color(1f, 0.62f, 0.3f)));
        GrowthSetup.AddGrowth(root, he, stall, moves);
        moves.IsNear = moves.IsAttending = true;
        return moves;
    }

    static readonly Vector3 Buyer = new Vector3(0.1f, 1.62f, 1.4f);

    static void Stand(GeraldMoves moves, int parts, float seconds = 1.4f)
    {
        moves.Growth.Show(parts, parts, 1f, true);
        moves.Body.Cut();
        for (float t = 0f; t < seconds; t += 1f / 30f) moves.Step(1f / 30f, 98.5 + t, Buyer);
    }

    // The five bodies side by side: near, from where the buyer stands, and from the side. Parts as they usually come.
    public static string Stages(int a, int b, int c, int d, int e)
    {
        GeraldMoves moves = Studio();
        var all = new List<Texture2D>();
        foreach (int view in new[] { 0, 1, 2 })
            foreach (int parts in new[] { a, b, c, d, e })
            {
                Stand(moves, parts);
                all.Add(view == 0 ? Take(new Vector3(0f, 1.62f, 1.25f), new Vector3(0f, 1.62f, 0f), 58f, 480, 640) : view == 1 ? Take(new Vector3(0.4f, 1.65f, 2.9f), new Vector3(0f, 1.45f, 0f), 46f, 480, 640) : Take(new Vector3(1.1f, 1.75f, 0.75f), new Vector3(0f, 1.6f, -0.4f), 50f, 480, 640));
            }
        Sheet("gerald_stages", all, 5);
        return "Temp/Shots/gerald_stages.png";
    }

    // His head alone, five bodies, without and with his brain.
    public static string Heads()
    {
        GeraldMoves moves = Studio();
        var all = new List<Texture2D>();
        foreach (int parts in new[] { 0, 2, 6, 14, 15, 1, 3, 7, 11, 15 })
        {
            Stand(moves, parts);
            Vector3 head = moves.Head.TransformPoint(0f, 0.15f, 0f);
            all.Add(Take(head + new Vector3(0.16f, 0.12f, 0.75f), head, 36f, 480, 560));
        }
        Sheet("gerald_heads", all, 5);
        return "Temp/Shots/gerald_heads.png";
    }

    // All sixteen.
    public static string Sixteen()
    {
        GeraldMoves moves = Studio();
        var all = new List<Texture2D>();
        for (int parts = 0; parts < 16; parts++)
        {
            Stand(moves, parts);
            all.Add(Take(new Vector3(0f, 1.64f, 1.35f), new Vector3(0f, 1.62f, 0f), 58f, 360, 480));
        }
        Sheet("gerald_sixteen", all, 8);
        return "Temp/Shots/gerald_sixteen.png";
    }

    // The giving of one part, from the parts he had: sixteen moments.
    public static string Giving(int before, int what)
    {
        GeraldMoves moves = Studio();
        var part = (Good)((int)Good.Brain + what);
        var all = new List<Texture2D>();
        Stand(moves, before);
        int shots = 0;
        for (float t = 0f; t < GeraldGift.Lasts; t += 1f / 30f)
        {
            moves.Gift.Show(part, t);
            moves.Growth.Show(before, before | 1 << what, GeraldGift.GrownAt(t), moves.Gift.IsIn);
            moves.Step(1f / 30f, 98.5 + t, Buyer);
            if (t < shots * GeraldGift.Lasts / 16f + 0.15f) continue;
            shots++;
            all.Add(Take(new Vector3(0.1f, 1.58f, 1.2f), new Vector3(0f, 1.6f, -0.1f), 56f, 400, 480));
        }
        Sheet($"gerald_gives_{before}_{what}", all, 8);
        return $"Temp/Shots/gerald_gives_{before}_{what}.png";
    }
}
