using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;

// Makes the Glutton and puts him before the rooms of the Overview, where the scene view looks at him.
public static class ShowGlutton
{
    static readonly Vector3 Place = new Vector3(0f, 0f, 40f);

    public static string Go()
    {
        GameObject prefab = Glutton.Build();
        if (GameObject.Find("Glutton stand") is GameObject old) Object.DestroyImmediate(old);
        var stand = new GameObject("Glutton stand");
        stand.transform.position = Place;
        var made = (GameObject)PrefabUtility.InstantiatePrefab(prefab, stand.transform);
        var back = GameObject.CreatePrimitive(PrimitiveType.Cube);
        back.transform.SetParent(stand.transform, false);
        (back.transform.localPosition, back.transform.localScale) = (new Vector3(0f, 3f, -2f), new Vector3(20f, 14f, 0.1f));
        back.GetComponent<MeshRenderer>().sharedMaterial = new Material(Shader.Find("Universal Render Pipeline/Unlit")) { color = new Color(0.012f, 0.011f, 0.014f) };
        Lamp(stand.transform, new Vector3(1.6f, 2.4f, 2.2f), new Color(1f, 0.72f, 0.45f), 9f);
        Lamp(stand.transform, new Vector3(-1.9f, 0.7f, 1.6f), new Color(0.45f, 0.6f, 0.9f), 3.5f);
        mouth = made.GetComponent<GluttonMouth>();
        EditorApplication.update += Move;
        Selection.activeGameObject = null;
        foreach (SceneView view in SceneView.sceneViews)
        {
            view.cameraMode = SceneView.GetBuiltinCameraMode(DrawCameraMode.Textured);
            view.sceneLighting = true;
            view.LookAt(Place + new Vector3(0f, 1.5f, 0.2f) * Glutton.Big, Quaternion.Euler(4f, 200f, 0f), 1.7f * Glutton.Big, false, true);
            view.Repaint();
        }
        return Model.Report(prefab, 90000);
    }

    static GluttonMouth mouth;
    static double shownAt;

    // Alive in the scene view, without Play.
    static void Move()
    {
        if (mouth == null)
        {
            EditorApplication.update -= Move;
            return;
        }
        if (Application.isPlaying) return;
        double at = EditorApplication.timeSinceStartup;
        mouth.Show((float)(at % GluttonMouth.Round), Mathf.Min(0.05f, (float)(at - shownAt)));
        shownAt = at;
        SceneView.RepaintAll();
    }

    // One round of his mouth as pictures, for a film.
    public static string Film(int count)
    {
        var shown = Object.FindFirstObjectByType<GluttonMouth>();
        // The names of the Overview shine through everything.
        var others = EditorSceneManager.GetActiveScene().GetRootGameObjects().Where(o => o.activeSelf && !shown.transform.IsChildOf(o.transform)).ToArray();
        foreach (GameObject other in others) other.SetActive(false);
        Directory.CreateDirectory("Temp/Shots/glutton");
        var camera = new GameObject("Film") { hideFlags = HideFlags.HideAndDontSave }.AddComponent<Camera>();
        (camera.fieldOfView, camera.nearClipPlane, camera.clearFlags, camera.backgroundColor) = (40f, 0.02f, CameraClearFlags.SolidColor, Color.black);
        camera.GetUniversalAdditionalCameraData().renderPostProcessing = true;
        var target = new RenderTexture(720, 720, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
        camera.targetTexture = target;
        var image = new Texture2D(720, 720, TextureFormat.RGB24, false);
        // Unity bends a skin once for every frame of the editor, and this is all in one.
        var skin = new Mesh();
        var still = new GameObject("Still") { hideFlags = HideFlags.HideAndDontSave };
        still.transform.SetParent(shown.transform, false);
        still.AddComponent<MeshFilter>().sharedMesh = skin;
        var stillLook = still.AddComponent<MeshRenderer>();
        (stillLook.sharedMaterial, stillLook.forceMeshLod) = (shown.Face.sharedMaterial, 0);
        shown.Face.enabled = false;
        for (int i = 0; i < count; i++)
        {
            float t = i / (float)count, aside = Mathf.Sin(t * 2f * Mathf.PI);
            // In small steps: the slime has weight.
            for (int k = 0; k < 4; k++) shown.Show((i + k / 4f) / count * GluttonMouth.Round, GluttonMouth.Round / count / 4f);
            shown.Face.BakeMesh(skin, true);
            Vector3 from = Place + new Vector3(1.1f * aside, 1.3f + 0.15f * Mathf.Cos(t * 2f * Mathf.PI), 4.1f) * Glutton.Big;
            camera.transform.SetPositionAndRotation(from, Quaternion.LookRotation(Place + new Vector3(0f, 1.3f, 0.2f) * Glutton.Big - from));
            camera.Render();
            RenderTexture.active = target;
            image.ReadPixels(new Rect(0, 0, 720, 720), 0, 0);
            File.WriteAllBytes($"Temp/Shots/glutton/{i:000}.png", image.EncodeToPNG());
        }
        shown.Face.enabled = true;
        Object.DestroyImmediate(still);
        Object.DestroyImmediate(skin);
        foreach (GameObject other in others) other.SetActive(true);
        RenderTexture.active = null;
        Object.DestroyImmediate(camera.gameObject);
        Object.DestroyImmediate(image);
        target.Release();
        return $"{count} pictures";
    }

    static void Lamp(Transform parent, Vector3 at, Color color, float power)
    {
        var light = new GameObject("Lamp").AddComponent<Light>();
        light.transform.SetParent(parent, false);
        light.transform.localPosition = at * Glutton.Big;
        (light.type, light.color, light.intensity, light.range, light.shadows) = (LightType.Point, color, power * Glutton.Big * Glutton.Big, 7f * Glutton.Big, LightShadows.Soft);
    }
}
