using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;

// Makes the new loot, puts it on a table in the Overview, and takes a picture of each in Temp/Shots/gore, from the front and from behind.
public static class ShowGore
{
    static readonly Vector3 Place = new Vector3(6f, 0f, 40f);
    const float Apart = 0.36f, High = 1f, Step = 0.22f, Gap = 0.07f;
    const int Row = 6;
    static BottleThing bottle;
    static readonly (string group, string[] names, System.Func<GameObject[]> make)[] groups =
    {
        ("Gore", LootGore.Names, LootGore.All), ("Curious", LootCurious.Names, LootCurious.All), ("Dead", LootDead.Names, LootDead.All), ("Stately", LootStately.Names, LootStately.All), ("Last", LootLast.Names, LootLast.All), ("Grown", LootGrown.Names, LootGrown.All),
    };
    static string[] Names => groups.SelectMany(g => g.names).ToArray();

    // Wanted: the names of the groups that are made again, or nothing for all of them.
    public static string Go(string wanted)
    {
        GameObject[] made = groups.SelectMany(g => wanted == "" || wanted.Split(' ').Contains(g.group) ? g.make() : g.names.Select(n => AssetDatabase.LoadAssetAtPath<GameObject>($"{Model.Folder}/{n}.prefab"))).ToArray();
        AssetDatabase.SaveAssets();
        if (GameObject.Find("Gore stand") is GameObject old) Object.DestroyImmediate(old);
        var stand = new GameObject("Gore stand");
        stand.transform.position = Place;
        var dark = new Material(Shader.Find("Universal Render Pipeline/Lit")) { color = new Color(0.05f, 0.042f, 0.04f) };
        dark.SetFloat("_Smoothness", 0.25f);
        for (int row = 0; row < (made.Length + Row - 1) / Row; row++) Cube(stand.transform, new Vector3(0f, High - 0.03f - Step * row, 0.45f * row), new Vector3(Row * Apart + 0.9f, 0.06f, 0.45f), dark);
        Cube(stand.transform, new Vector3(0f, 1.5f, -0.5f), new Vector3(Row * Apart + 2f, 3f, 0.05f), dark);
        Lamp(stand.transform, new Vector3(0.9f, 2.1f, 1.2f), new Color(1f, 0.78f, 0.54f), 5f);
        Lamp(stand.transform, new Vector3(-1.1f, 1.7f, 0.9f), new Color(0.6f, 0.72f, 1f), 2.2f);
        float next = 0f;
        for (int i = 0; i < made.Length; i++)
        {
            var one = (GameObject)PrefabUtility.InstantiatePrefab(made[i], stand.transform);
            Bounds size = one.GetComponentsInChildren<Renderer>().Select(r => r.bounds).Aggregate((a, b) => { a.Encapsulate(b); return a; });
            if (i % Row == 0) next = Row * Apart / 2f + 0.3f;
            // Side by side, however wide they are.
            one.transform.localPosition = new Vector3(next - (size.max.x - one.transform.position.x), High - Step * (i / Row), 0.45f * (i / Row));
            next -= size.size.x + Gap;
        }
        bottle = stand.GetComponentInChildren<BottleThing>();
        EditorApplication.update += Move;
        foreach (SceneView view in SceneView.sceneViews)
        {
            view.LookAt(Place + new Vector3(0f, High + 0.08f, 0f), Quaternion.Euler(22f, 180f, 0f), 0.75f, false, true);
            view.Repaint();
        }
        return string.Join("\n", made.Select(m => Model.Report(m, 20000))) + "\n" + Shots(stand);
    }

    // Alive in the scene view, without Play.
    static void Move()
    {
        if (bottle == null) EditorApplication.update -= Move;
        else if (!Application.isPlaying) bottle.Show((float)(EditorApplication.timeSinceStartup % 1000.0));
    }

    // Each alone on a small table: from the front, and turned around.
    static string Shots(GameObject stand)
    {
        var others = EditorSceneManager.GetActiveScene().GetRootGameObjects().Where(o => o.activeSelf).ToArray();
        foreach (GameObject other in others) other.SetActive(false);
        Directory.CreateDirectory("Temp/Shots/gore");
        var booth = new GameObject("Booth") { hideFlags = HideFlags.HideAndDontSave }.transform;
        var dark = new Material(Shader.Find("Universal Render Pipeline/Lit")) { color = new Color(0.05f, 0.042f, 0.04f) };
        dark.SetFloat("_Smoothness", 0.25f);
        Cube(booth, new Vector3(0f, -0.05f, 0f), new Vector3(6f, 0.1f, 6f), dark);
        Lamp(booth, new Vector3(0.55f, 0.75f, 0.8f), new Color(1f, 0.8f, 0.58f), 1.7f);
        Lamp(booth, new Vector3(-0.9f, 0.5f, 0.5f), new Color(0.7f, 0.76f, 1f), 0.4f);
        Lamp(booth, new Vector3(-0.4f, 0.8f, -0.8f), new Color(0.8f, 0.84f, 1f), 0.45f);
        var camera = new GameObject("Shot").AddComponent<Camera>();
        camera.transform.SetParent(booth);
        (camera.fieldOfView, camera.nearClipPlane, camera.clearFlags, camera.backgroundColor) = (28f, 0.01f, CameraClearFlags.SolidColor, Color.black);
        camera.GetUniversalAdditionalCameraData().renderPostProcessing = true;
        var target = new RenderTexture(640, 640, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
        camera.targetTexture = target;
        var image = new Texture2D(640, 640, TextureFormat.RGB24, false);
        foreach (string name in Names)
        {
            var one = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>($"{Model.Folder}/{name}.prefab"), booth);
            Vector3 whole = one.GetComponentsInChildren<Renderer>().Select(r => r.bounds).Aggregate((a, b) => { a.Encapsulate(b); return a; }).size;
            // What is long comes towards the camera with its head.
            bool isLong = whole.x > 3f * Mathf.Max(whole.y, whole.z) || name == "Headsman's axe";
            foreach (float side in new[] { 1f, -1f })
            {
                (one.transform.position, one.transform.rotation) = (Vector3.zero, Quaternion.Euler(0f, (side > 0f ? 0f : 180f) + (isLong ? -58f : 0f), 0f));
                Bounds room = one.GetComponentsInChildren<Renderer>().Select(r => r.bounds).Aggregate((a, b) => { a.Encapsulate(b); return a; });
                Vector3 middle = new Vector3(0f, room.center.y, 0f), from = middle + new Vector3(0.3f, 0.55f, 1f).normalized * (room.extents.magnitude * (isLong ? 2.7f : 3.7f));
                one.transform.position = new Vector3(-room.center.x, 0f, -room.center.z);
                camera.transform.SetPositionAndRotation(from, Quaternion.LookRotation(middle - from));
                camera.Render();
                RenderTexture.active = target;
                image.ReadPixels(new Rect(0, 0, 640, 640), 0, 0);
                File.WriteAllBytes($"Temp/Shots/gore/{(side > 0f ? "" : "back ")}{name}.png", image.EncodeToPNG());
            }
            Object.DestroyImmediate(one);
        }
        RenderTexture.active = null;
        foreach (GameObject other in others) other.SetActive(true);
        Object.DestroyImmediate(booth.gameObject);
        Object.DestroyImmediate(image);
        target.Release();
        return $"{Names.Length} pictures";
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
        (light.type, light.color, light.intensity, light.range, light.shadows) = (LightType.Point, color, power, 6f, LightShadows.Soft);
    }
}
