using System.Linq;
using UnityEngine;
using UnityEditor;

// The hall: Furniture makes everything that stands in it, once for the game and once for the film.
public static class Interior
{
    static string Make(bool isFilm, System.Func<GameObject[]> build)
    {
        (Model.ForFilm, Model.ForBake) = (isFilm, !isFilm);
        try { return string.Join("\n", build().Select(p => Model.Report(p, 200000) + ", " + Size(p))); }
        finally { Model.ForFilm = Model.ForBake = false; }
    }

    static string Size(GameObject prefab)
    {
        Bounds all = prefab.GetComponentsInChildren<Renderer>().Select(r => r.bounds).Aggregate((a, b) => { a.Encapsulate(b); return a; });
        return $"from {all.min:F2} to {all.max:F2}";
    }

    static GameObject[] Things() => HallFurniture.All().Concat(HallDecay.All()).Concat(Cloakroom.All()).Append(GreatClock.Build()).ToArray();

    public static string Extra() => Make(false, () => Tableware.All().Concat(Signs.All()).Concat(PuzzleThings.All()).Concat(Cloakroom.All()).ToArray());

    public static string Furniture() => Make(true, Things);

    public static string FurnitureGame() => Make(false, Things);

    public static string Shell() => Make(true, () => new[] { Hall.Build() }) + "\n" + Make(false, () => new[] { Hall.Build() });

    // A row of the pieces, and a picture of it.
    public static string Row(string names, string file)
    {
        var stage = new GameObject("Stage").transform;
        stage.position = new Vector3(0f, 500f, 0f);
        try
        {
            string[] list = names.Split(',');
            float x = 0f;
            foreach (string name in list)
            {
                Transform item = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Models/{name}.prefab"), stage).transform;
                Bounds b = item.GetComponentsInChildren<Renderer>().Select(r => r.bounds).Aggregate((p, q) => { p.Encapsulate(q); return p; });
                item.position += new Vector3(-(x + b.size.x / 2f), -(b.min.y - 500f), 0f);
                x += b.size.x + 0.35f;
            }
            foreach ((Vector3 at, float power) in new[] { (new Vector3(-x / 2f - 3f, 504f, 6f), 90f), (new Vector3(-x / 2f + 4f, 502f, 5f), 40f) })
            {
                var light = new GameObject("Light").AddComponent<Light>();
                light.transform.SetParent(stage, false);
                light.transform.position = at;
                (light.range, light.intensity, light.color) = (20f, power, new Color(1f, 0.85f, 0.7f));
            }
            var camera = new GameObject("Camera").AddComponent<Camera>();
            camera.transform.SetParent(stage, false);
            camera.transform.position = new Vector3(-x / 2f, 501.9f, x * 0.95f + 1f);
            camera.transform.LookAt(new Vector3(-x / 2f, 501f, 0f));
            (camera.fieldOfView, camera.clearFlags, camera.backgroundColor) = (34f, CameraClearFlags.SolidColor, new Color(0.2f, 0.2f, 0.22f));
            Picture(camera, file, 1920, 1080);
            return file;
        }
        finally { Object.DestroyImmediate(stage.gameObject); }
    }

    // From a place in the open scene.
    public static string Look(string file, float x, float y, float z, float toX, float toY, float toZ, float view)
    {
        var camera = new GameObject("Camera").AddComponent<Camera>();
        camera.transform.position = new Vector3(x, y, z);
        camera.transform.LookAt(new Vector3(toX, toY, toZ));
        (camera.fieldOfView, camera.nearClipPlane, camera.clearFlags, camera.backgroundColor) = (view, 0.05f, CameraClearFlags.SolidColor, Color.black);
        UnityEngine.Rendering.Universal.CameraExtensions.GetUniversalAdditionalCameraData(camera).renderPostProcessing = true;
        Picture(camera, file, 1600, 900);
        Object.DestroyImmediate(camera.gameObject);
        return file;
    }

    static void Picture(Camera camera, string file, int wide, int high)
    {
        var target = new RenderTexture(wide, high, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
        camera.targetTexture = target;
        camera.Render();
        RenderTexture.active = target;
        var picture = new Texture2D(wide, high, TextureFormat.RGB24, false);
        picture.ReadPixels(new Rect(0, 0, wide, high), 0, 0);
        System.IO.File.WriteAllBytes($"Temp/Shots/{file}.png", picture.EncodeToPNG());
        RenderTexture.active = null;
        camera.targetTexture = null;
        Object.DestroyImmediate(target);
        Object.DestroyImmediate(picture);
    }
}
