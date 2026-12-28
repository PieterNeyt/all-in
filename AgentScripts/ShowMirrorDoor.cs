using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;

// Makes the door of the last night, puts it next to the Glutton in the Overview, and takes pictures of it.
public static class ShowMirrorDoor
{
    static readonly Vector3 Place = new Vector3(-7f, 0f, 40f);
    const float Round = 14f, OpensAt = 4f;
    static MirrorDoor door;
    static double shownAt;

    public static string Go()
    {
        GameObject prefab = MirrorDoorModel.Build();
        if (GameObject.Find("Mirror door stand") is GameObject old) Object.DestroyImmediate(old);
        var stand = new GameObject("Mirror door stand");
        stand.transform.position = Place;
        door = ((GameObject)PrefabUtility.InstantiatePrefab(prefab, stand.transform)).GetComponent<MirrorDoor>();
        var dark = new Material(Shader.Find("Universal Render Pipeline/Unlit")) { color = new Color(0.02f, 0.004f, 0.006f) };
        var floor = new Material(Shader.Find("Universal Render Pipeline/Lit")) { color = new Color(0.06f, 0.055f, 0.06f) };
        Cube(stand.transform, new Vector3(0f, 1.8f, -2.2f), new Vector3(4.3f, 3.7f, 0.1f), dark);
        Cube(stand.transform, new Vector3(0f, -0.05f, 0.4f), new Vector3(4.3f, 0.1f, 5f), floor);
        Lamp(stand.transform, new Vector3(1.7f, 2.6f, 2.3f), new Color(1f, 0.7f, 0.45f), 9f);
        Lamp(stand.transform, new Vector3(-2f, 0.8f, 1.9f), new Color(0.45f, 0.6f, 0.95f), 4f);
        Lamp(stand.transform, new Vector3(0f, 1.6f, -1.4f), new Color(1f, 0.1f, 0.06f), 5f);
        EditorApplication.update += Move;
        foreach (SceneView view in SceneView.sceneViews)
        {
            view.sceneLighting = true;
            view.LookAt(Place + new Vector3(0f, 1.6f, 0f), Quaternion.Euler(4f, 192f, 0f), 2f, false, true);
        }
        return Model.Report(prefab, 50000);
    }

    // Alive in the scene view, without Play: it looks at whoever looks, and opens every round.
    static void Move()
    {
        if (door == null)
        {
            EditorApplication.update -= Move;
            return;
        }
        if (Application.isPlaying || SceneView.lastActiveSceneView == null) return;
        double at = EditorApplication.timeSinceStartup;
        float time = (float)(at % 1000.0);
        door.Show(time, Mathf.Min(0.05f, (float)(at - shownAt)), SceneView.lastActiveSceneView.camera.transform.position, Mathf.Max(0f, time % Round - OpensAt));
        shownAt = at;
        SceneView.RepaintAll();
    }

    public static string Film(int count)
    {
        var shown = Object.FindFirstObjectByType<MirrorDoor>();
        var others = EditorSceneManager.GetActiveScene().GetRootGameObjects().Where(o => o.activeSelf && !shown.transform.IsChildOf(o.transform)).ToArray();
        foreach (GameObject other in others) other.SetActive(false);
        Directory.CreateDirectory("Temp/Shots/mirrordoor");
        var camera = new GameObject("Film") { hideFlags = HideFlags.HideAndDontSave }.AddComponent<Camera>();
        (camera.fieldOfView, camera.nearClipPlane, camera.clearFlags, camera.backgroundColor) = (42f, 0.02f, CameraClearFlags.SolidColor, Color.black);
        camera.GetUniversalAdditionalCameraData().renderPostProcessing = true;
        var target = new RenderTexture(720, 720, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
        camera.targetTexture = target;
        var image = new Texture2D(720, 720, TextureFormat.RGB24, false);
        // Unity bends a skin once for every frame of the editor, and this is all in one.
        var skin = new Mesh();
        var still = new GameObject("Still") { hideFlags = HideFlags.HideAndDontSave };
        still.transform.SetParent(shown.Living.transform, false);
        still.AddComponent<MeshFilter>().sharedMesh = skin;
        still.AddComponent<MeshRenderer>().sharedMaterial = shown.Living.sharedMaterial;
        shown.Living.enabled = false;
        const float length = 11f;
        for (int i = 0; i < count; i++)
        {
            float t = i / (float)count;
            Vector3 from = Place + new Vector3(1.5f * Mathf.Sin(t * 5f), 1.6f, 4.9f - 1.2f * t);
            for (int k = 0; k < 4; k++) shown.Show((i + k / 4f) / count * length, length / count / 4f, from, Mathf.Max(0f, t * length - OpensAt));
            shown.Living.BakeMesh(skin);
            camera.transform.SetPositionAndRotation(from, Quaternion.LookRotation(Place + new Vector3(0f, 1.6f, 0f) - from));
            camera.Render();
            RenderTexture.active = target;
            image.ReadPixels(new Rect(0, 0, 720, 720), 0, 0);
            File.WriteAllBytes($"Temp/Shots/mirrordoor/{i:000}.png", image.EncodeToPNG());
        }
        shown.Living.enabled = true;
        RenderTexture.active = null;
        Object.DestroyImmediate(still);
        Object.DestroyImmediate(skin);
        Object.DestroyImmediate(camera.gameObject);
        Object.DestroyImmediate(image);
        target.Release();
        foreach (GameObject other in others) other.SetActive(true);
        return $"{count} pictures";
    }

    static void Cube(Transform parent, Vector3 at, Vector3 size, Material look)
    {
        var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
        cube.transform.SetParent(parent, false);
        (cube.transform.localPosition, cube.transform.localScale) = (at, size);
        cube.GetComponent<MeshRenderer>().sharedMaterial = look;
    }

    static void Lamp(Transform parent, Vector3 at, Color color, float power)
    {
        var light = new GameObject("Lamp").AddComponent<Light>();
        light.transform.SetParent(parent, false);
        light.transform.localPosition = at;
        (light.type, light.color, light.intensity, light.range, light.shadows) = (LightType.Point, color, power, 7f, LightShadows.Soft);
    }
}
