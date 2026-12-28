using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Without playing: makes the key porter again and takes pictures of him behind his desk, dark as in the hall and bright. Leaves an empty, unsaved scene behind.
// unity command script run --file AgentScripts/SeePorters.cs --entry SeePorters.Run. Output: Temp/Shots/porters_*.png
public static class SeePorters
{
    const int Wide = 900, High = 700;

    static Transform own;
    static PorterBody body;
    static Camera view;
    static Light lamp, cold, front;

    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

    public static string Run()
    {
        string report = Model.Report(PorterKeys.Build(), 20000);
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        own = new GameObject("Own").transform;
        Put("Reception desk", Vector3.zero);
        Put("Desk bell", V(0.8f, 1.05f, 0.2f));
        body = new PorterBody(Put(PorterKeys.Name, V(0f, 0f, -0.85f)));
        view = new GameObject("View").AddComponent<Camera>();
        (view.clearFlags, view.backgroundColor, view.nearClipPlane) = (CameraClearFlags.SolidColor, Color.black, 0.05f);
        lamp = Shine(V(-2.2f, 2.5f, 0.7f), new Color(1f, 0.6f, 0.3f), LightShadows.Soft);
        cold = Shine(V(2.5f, 2.8f, -1.6f), new Color(0.45f, 0.65f, 1f), LightShadows.None);
        front = Shine(V(0.9f, 2.4f, 2.4f), new Color(1f, 0.95f, 0.88f), LightShadows.Soft);
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        Directory.CreateDirectory("Temp/Shots");
        foreach (string old in Directory.GetFiles("Temp/Shots", "porters_*.png")) File.Delete(old);
        foreach (bool isDark in new[] { true, false })
        {
            string how = isDark ? "dark" : "bright";
            Lights(isDark);
            Pose(99f);
            Shoot("rest_" + how, V(0.35f, 1.6f, 1.5f), V(0f, 1.72f, -0.6f), 46f);
            Shoot("close_" + how, V(0.25f, 1.8f, 0.45f), V(0f, 2f, -0.6f), 50f);
            Shoot("side_" + how, V(2.8f, 1.5f, -0.55f), V(0f, 1.4f, -0.6f), 50f);
            Pose(2f);
            Shoot("points_" + how, V(0.9f, 1.7f, 1.7f), V(-0.15f, 1.65f, -0.7f), 52f);
        }
        return report;
    }

    static void Pose(float sinceTold)
    {
        var moves = new PorterMoves(body) { IsHere = true, Since = 20f, SinceTold = sinceTold, Now = 1f, Eye = own.TransformPoint(V(0.35f, 1.6f, 1.5f)) };
        for (int i = 0; i < 60; i++)
        {
            moves.Pose(0.05f);
            body.Swing(0.05f);
        }
    }

    static Transform Put(string model, Vector3 at)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{Model.Folder}/{model}.prefab");
        Transform one = ((GameObject)PrefabUtility.InstantiatePrefab(prefab)).transform;
        one.SetParent(own, false);
        one.localPosition = at;
        return one;
    }

    static Light Shine(Vector3 at, Color color, LightShadows shadows)
    {
        var light = new GameObject("Light").AddComponent<Light>();
        (light.type, light.range, light.spotAngle, light.color, light.shadows) = (LightType.Spot, 9f, 95f, color, shadows);
        light.transform.SetPositionAndRotation(at, Quaternion.LookRotation(V(0f, 1.6f, -0.6f) - at));
        return light;
    }

    static void Lights(bool isDark)
    {
        (lamp.intensity, cold.intensity, front.intensity) = isDark ? (9f, 2.5f, 0.6f) : (12f, 8f, 22f);
        RenderSettings.ambientLight = isDark ? new Color(0.02f, 0.022f, 0.03f) : new Color(0.32f, 0.32f, 0.35f);
    }

    static void Shoot(string name, Vector3 from, Vector3 at, float wide)
    {
        view.transform.SetPositionAndRotation(from, Quaternion.LookRotation(at - from));
        view.fieldOfView = wide;
        var target = new RenderTexture(Wide, High, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
        view.targetTexture = target;
        view.Render();
        RenderTexture.active = target;
        var picture = new Texture2D(Wide, High, TextureFormat.RGB24, false);
        picture.ReadPixels(new Rect(0f, 0f, Wide, High), 0, 0);
        File.WriteAllBytes($"Temp/Shots/porters_{name}.png", picture.EncodeToPNG());
        (view.targetTexture, RenderTexture.active) = (null, null);
        Object.DestroyImmediate(target);
        Object.DestroyImmediate(picture);
    }
}
