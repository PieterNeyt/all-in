using System.IO;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// What goes in the kettle, from close by, on a shelf of its own far above the scene. Pictures Temp/Shots/good_*.png
public static class SeeIngredients
{
    static readonly Vector3 Place = new Vector3(0f, 400f, 0f);

    public static string Run()
    {
        Directory.CreateDirectory("Temp/Shots");
        var stage = new GameObject("Stage");
        stage.transform.position = Place;
        AmbientMode mode = RenderSettings.ambientMode;
        Color ambient = RenderSettings.ambientLight;
        (RenderSettings.ambientMode, RenderSettings.ambientLight) = (AmbientMode.Flat, new Color(0.05f, 0.05f, 0.06f));
        string report = "";
        try
        {
            Lamp(stage.transform, new Vector3(0.6f, 0.7f, 0.9f), new Color(1f, 0.66f, 0.36f), 0.7f);
            Lamp(stage.transform, new Vector3(-0.9f, 0.4f, 0.2f), new Color(0.5f, 0.7f, 0.8f), 0.2f);
            GameObject board = GameObject.CreatePrimitive(PrimitiveType.Cube);
            board.transform.SetParent(stage.transform, false);
            (board.transform.localPosition, board.transform.localScale) = (new Vector3(0f, -0.02f, 0f), new Vector3(3f, 0.04f, 0.5f));
            board.GetComponent<MeshRenderer>().sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/Models/Clay.mat");
            int i = 0;
            for (Good good = Good.Salt; good <= Good.Tail; good++, i++)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Models/{Goods.Of(good).Name}.prefab");
                var made = Object.Instantiate(prefab, stage.transform);
                made.transform.localPosition = new Vector3(0.17f * (i - 3.5f), 0f, 0f);
                long triangles = 0;
                foreach (MeshFilter part in made.GetComponentsInChildren<MeshFilter>()) triangles += part.sharedMesh.GetIndexCount(0) / 3;
                report += $"{good} {triangles}, ";
                Vector3 at = made.transform.position + Vector3.up * 0.1f;
                Take("good_" + good, at + new Vector3(0.1f, 0.14f, 0.55f), at + Vector3.up * 0.03f, 36f, 700, 700);
            }
            Take("good_all", Place + new Vector3(0f, 0.25f, 1.5f), Place + Vector3.up * 0.1f, 52f, 1600, 500);
        }
        finally
        {
            (RenderSettings.ambientMode, RenderSettings.ambientLight) = (mode, ambient);
            Object.DestroyImmediate(stage);
        }
        return report;
    }

    // While Night plays, cold and burning: only then the room has its light.
    public static async Task<string> InGame()
    {
        var hands = new NightHands("Temp/Shots/see_", 60f, _ => { });
        try
        {
            await hands.Until("up", () => NightHands.IsPlaying && NightHands.Mine.HasControl, 40f);
            await hands.Wait(1.5f);
            Hunter.Now.enabled = false;
            House.Now.Bring(NightHands.Inside(NightRing.Ritual));
            await hands.Wait(1f);
            Bags.Now.Give(NightHands.Me, Good.SoulWick);
            await hands.Until("the wick", () => Bags.Now.Held(NightHands.Me) == Good.SoulWick, 2f);
            await hands.Click(Kettle.Now);
            await hands.Wait(5f);
            return States() + InRoom();
        }
        finally { hands.LetGo(); }
    }

    static string States()
    {
        string all = "";
        foreach (Good good in new[] { Good.ToadSweat, Good.Tail }) foreach (Renderer part in Kettle.Now.ShelfOf(good).GetChild(0).GetComponentsInChildren<Renderer>(true))
        {
            Mesh mesh = part.GetComponent<MeshFilter>().sharedMesh;
            all += $"{part.name} on {part.enabled} off {part.forceRenderingOff} seen {part.isVisible} at {part.bounds.center} size {part.bounds.size.magnitude:0.000} scale {part.transform.lossyScale.x} mesh {mesh.name} {mesh.GetIndexCount(0) / 3} lods {mesh.lodCount} static {part.isPartOfStaticBatch} | ";
        }
        return all;
    }

    // In the open scene Night, with the lamps of the room itself.
    public static string InRoom()
    {
        Transform room = null;
        foreach (Room one in Object.FindObjectsByType<Room>(FindObjectsInactive.Include)) if (one.name == "Witch room") room = one.transform;
        Transform Of(string name) { foreach (Transform t in room.GetComponentsInChildren<Transform>(true)) if (t.name == name) return t; throw new System.Exception("no " + name); }
        void Look(string name, string at, Vector3 from, Vector3 up, float view) { Transform t = Of(at); Take(name, t.TransformPoint(from), t.TransformPoint(up), view, 1280, 720); }
        Look("room_pantry", "Place of ColdMoon", new Vector3(0f, 0.15f, 1.5f), new Vector3(0f, -0.1f, 0f), 60f);
        Look("room_potions", "Place of ColdMoon", new Vector3(0.1f, 0.12f, 0.75f), new Vector3(0f, 0.04f, 0f), 60f);
        Look("room_shelf", "Place of Knuckles", new Vector3(0.1f, 0.3f, 0.75f), new Vector3(0f, 0.04f, 0f), 60f);
        Look("room_plants", "Place of Nightshade", new Vector3(0.25f, 0.45f, 1.1f), new Vector3(0.2f, 0.02f, 0f), 55f);
        Look("room_kettle", "Witch kettle", new Vector3(0.5f, 1.65f, 1.7f), new Vector3(0f, 0.6f, 0f), 60f);
        Look("room_book", "Witch pages", new Vector3(0f, -0.15f, -0.9f), Vector3.zero, 50f);
        return "pictures of the room";
    }

    static void Lamp(Transform stage, Vector3 at, Color color, float power)
    {
        var lamp = new GameObject("Lamp").AddComponent<Light>();
        lamp.transform.SetParent(stage, false);
        lamp.transform.localPosition = at;
        (lamp.type, lamp.color, lamp.intensity, lamp.range, lamp.shadows) = (LightType.Point, color, power, 4f, LightShadows.Soft);
    }

    public static void Take(string name, Vector3 from, Vector3 to, float view, int wide, int high)
    {
        var camera = new GameObject("Shot").AddComponent<Camera>();
        (camera.fieldOfView, camera.nearClipPlane, camera.backgroundColor, camera.clearFlags) = (view, 0.02f, Color.black, CameraClearFlags.SolidColor);
        camera.GetUniversalAdditionalCameraData().renderPostProcessing = true;
        camera.transform.SetPositionAndRotation(from, Quaternion.LookRotation(to - from));
        var target = new RenderTexture(wide, high, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
        camera.targetTexture = target;
        camera.Render();
        RenderTexture.active = target;
        var picture = new Texture2D(wide, high, TextureFormat.RGB24, false);
        picture.ReadPixels(new Rect(0, 0, wide, high), 0, 0);
        File.WriteAllBytes($"Temp/Shots/{name}.png", picture.EncodeToPNG());
        RenderTexture.active = null;
        camera.targetTexture = null;
        foreach (Object made in new Object[] { camera.gameObject, target, picture }) Object.DestroyImmediate(made);
    }
}
