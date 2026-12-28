using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

// Pictures of a TripLook without Play Mode. Of a camera of your own: new TripPreview(camera).Shoot(...). Of a finished room: TripPreview.Room(...).
public class TripPreview : IDisposable
{
    const int Wide = 1280, High = 720;
    const float Frame = 1f / 14f;

    readonly Camera camera;
    readonly TripPass pass = new TripPass();
    readonly RenderTexture target;
    readonly Texture2D pixel = new Texture2D(1, 1, TextureFormat.RGB24, false);
    TripLook look;
    float seconds;

    public TripPreview(Camera camera, int wide = Wide, int high = High)
    {
        this.camera = camera;
        target = new RenderTexture(wide, high, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        RenderPipelineManager.beginCameraRendering += Before;
        Warm();
    }

    // Shaders that are not ready yet: draw small and stop. They only become ready while the editor itself goes on, so nobody may wait here.
    void Warm()
    {
        var small = RenderTexture.GetTemporary(320, 180, 24);
        camera.targetTexture = small;
        for (int i = 0; i < 3; i++)
        {
            look = i == 0 ? default : Of(1f);
            Draw();
        }
        camera.targetTexture = target;
        RenderTexture.ReleaseTemporary(small);
        if (!ShaderUtil.anythingCompiling) return;
        Dispose();
        throw new TimeoutException("Shaders are being made: again once ShaderUtil.anythingCompiling is false.");
    }

    public void Dispose()
    {
        RenderPipelineManager.beginCameraRendering -= Before;
        camera.targetTexture = null;
        pass.Dispose();
        Object.DestroyImmediate(target);
        Object.DestroyImmediate(pixel);
    }

    void Before(ScriptableRenderContext _, Camera drawn)
    {
        if (drawn == camera) pass.Prepare(camera, look, seconds, Frame);
        else TripPass.Sober();
    }

    // All five from one number, for whoever only wants to see it stronger or weaker.
    public static TripLook Of(float much) => new TripLook { Breath = 0.1f * much, Melt = 0.3f * much, Color = much, Trails = much, Split = much, Swirl = much };

    // The head turns so many degrees in half a second and ends where it is now. Sober is one render, everything else seven.
    public void Shoot(string path, TripLook now, float at, float turns = 0f)
    {
        Quaternion last = camera.transform.rotation;
        int frames = now.Trails > 0f ? 7 : 1;
        pass.Forget();
        look = now;
        for (int i = 1; i <= frames; i++)
        {
            seconds = at + (i - frames) * Frame;
            camera.transform.rotation = Quaternion.AngleAxis(turns * (i - frames) / 6f, Vector3.up) * last;
            Draw();
        }
        Save(path);
    }

    // Waits for the graphics chip: many frames that nobody waits for took the whole editor down.
    void Draw()
    {
        camera.Render();
        RenderTexture.active = camera.targetTexture;
        pixel.ReadPixels(new Rect(0, 0, 1, 1), 0, 0);
        RenderTexture.active = null;
    }

    void Save(string path)
    {
        RenderTexture.active = target;
        var picture = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
        picture.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
        RenderTexture.active = null;
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        File.WriteAllBytes(path, picture.EncodeToPNG());
        Object.DestroyImmediate(picture);
    }

    // Milliseconds for one frame, processor and graphics chip together. In turn, so that whatever else the computer does hits all of them, and then the best of each.
    float[] InTurn(int rounds, params Action[] each)
    {
        float[] least = each.Select(_ => float.MaxValue).ToArray();
        for (int round = 0; round < rounds; round++)
            for (int i = 0; i < each.Length; i++)
            {
                each[i]();
                seconds += Frame;
                var clock = Stopwatch.StartNew();
                Draw();
                least[i] = Mathf.Min(least[i], (float)clock.Elapsed.TotalMilliseconds);
            }
        return least;
    }

    static T InRoom<T>(string room, Vector3 from, Vector3 to, int wide, int high, Func<TripPreview, T> what)
    {
        var made = new List<GameObject>();
        var away = Object.FindObjectsByType<GameObject>(FindObjectsSortMode.None).Where(o => o.transform.parent == null && o.activeSelf).ToArray();
        const string look = "Assets/Settings/Trip preview.asset";
        try
        {
            foreach (GameObject other in away) other.SetActive(false);
            HallScene.Darkness(look);
            made.Add(GameObject.Find("Night"));
            made.Add(GameObject.Find("Dust"));
            made.Add(GameObject.Find("Look"));
            made.Add(Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Rooms/{room}.prefab")));
            var camera = new GameObject("Trip camera").AddComponent<Camera>();
            made.Add(camera.gameObject);
            (camera.nearClipPlane, camera.farClipPlane, camera.fieldOfView) = (0.05f, 60f, 68f);
            (camera.clearFlags, camera.backgroundColor) = (CameraClearFlags.SolidColor, Color.black);
            camera.GetUniversalAdditionalCameraData().renderPostProcessing = true;
            camera.transform.SetPositionAndRotation(from, Quaternion.LookRotation(to - from));
            using var preview = new TripPreview(camera, wide, high);
            return what(preview);
        }
        finally
        {
            foreach (GameObject one in made) Object.DestroyImmediate(one);
            foreach (GameObject other in away) other.SetActive(true);
            AssetDatabase.DeleteAsset(look);
        }
    }

    // Temp/Shots/<name>_<number>.png for every look.
    public static string Room(string name, string room, Vector3 from, Vector3 to, float at, float turns, params TripLook[] looks) => InRoom(room, from, to, Wide, High, preview =>
    {
        for (int i = 0; i < looks.Length; i++) preview.Shoot($"Temp/Shots/{name}_{i}.png", looks[i], at, turns);
        return name;
    });

    // The Clay of now against another shader: sober, and with the surfaces and the picture of a trip. Fifteen renders at 1080p.
    public static string Costs(string room, Vector3 from, Vector3 to, Shader before) => InRoom(room, from, to, 1920, 1080, preview =>
    {
        TripLook surfaces = Of(1f), screen = surfaces;
        (surfaces.Trails, surfaces.Split, surfaces.Swirl) = (0f, 0f, 0f);
        (screen.Breath, screen.Melt, screen.Color) = (0f, 0f, 0f);
        Renderer[] all = Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None);
        Material clay = all.Select(r => r.sharedMaterial).First(m => m != null && m.shader.name == "All In/Clay");
        Shader now = clay.shader;
        void Wear(Shader shader, TripLook look) => (clay.shader, preview.look) = (shader, look);
        try
        {
            clay.shader = before;
            preview.Warm();
            float[] cost = preview.InTurn(3, () => Wear(before, default), () => Wear(now, default), () => Wear(now, surfaces), () => Wear(now, screen), () => Wear(now, Of(1f)));
            return $"{room}: before {cost[0]:0.00} sober {cost[1]:0.00} surfaces {cost[2]:0.00} screen {cost[3]:0.00} all {cost[4]:0.00}";
        }
        finally { clay.shader = now; }
    });

    // Only the picture, on and off in turn, with nothing else to draw.
    public static string ScreenCost(string room, Vector3 from, Vector3 to) => InRoom(room, from, to, 1920, 1080, preview =>
    {
        preview.camera.cullingMask = 0;
        TripLook trails = new TripLook { Trails = 1f }, split = new TripLook { Split = 1f };
        float[] cost = preview.InTurn(3, () => preview.look = default, () => preview.look = split, () => preview.look = trails, () => preview.look = new TripLook { Trails = 1f, Split = 1f, Swirl = 1f });
        return $"off {cost[0]:0.00} split {cost[1]:0.00} trails {cost[2]:0.00} all {cost[3]:0.00}";
    });

    // Sober with the Clay of now and with another one: has to be the same picture.
    public static string Sobers(string room, Vector3 from, Vector3 to, Shader before) => InRoom(room, from, to, Wide, High, preview =>
    {
        preview.Shoot("Temp/Shots/look_sober now.png", default, 10f);
        Material clay = Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None).Select(r => r.sharedMaterial).First(m => m != null && m.shader.name == "All In/Clay");
        Shader now = clay.shader;
        try
        {
            clay.shader = before;
            preview.Warm();
            preview.Shoot("Temp/Shots/look_sober before.png", default, 10f);
            return room;
        }
        finally { clay.shader = now; }
    });
}
