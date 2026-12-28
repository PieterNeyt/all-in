using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Random = System.Random;

// Editor: the bomb that is carried to the front door, and the morning that is behind it. After BombSetup and GeraldSetup.
public static class BombRunSetup
{
    const string SkyPath = "Assets/Settings/Morning sky.mat", LookPath = "Assets/Settings/Morning.asset", MorningPath = "Assets/Resources/" + WalkOut.Path + ".prefab";

    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

    public static void Add(House house)
    {
        var run = new GameObject("Bomb run").AddComponent<BombRun>();
        // The one of the bedroom once more, whole and without its sign.
        BombLook bedroom = house.Rooms[NightRing.Bedroom].GetComponentInChildren<BombLook>(true);
        run.Look = Object.Instantiate(bedroom.gameObject, run.transform).GetComponent<BombLook>();
        run.Look.name = "Bomb on its way";
        run.Look.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
        run.Look.Swing.GetComponentsInParent<Transform>(true).First(t => t.parent == run.Look.transform).gameObject.SetActive(false);
        // Its wheels under it, and the bomb on the deck.
        run.Bomb = CastleSetup.Put(TrolleyModel.Name, run.Look.Bomb.parent);
        run.Bomb.SetLocalPositionAndRotation(run.Look.Bomb.localPosition, run.Look.Bomb.localRotation);
        run.Look.Bomb.SetParent(run.Bomb, false);
        run.Look.Bomb.SetLocalPositionAndRotation(Vector3.up * TrolleyModel.Deck, Quaternion.identity);
        run.Wheels = run.Bomb.GetComponentsInChildren<Transform>(true).Where(t => t.name == TrolleyModel.Wheel).ToArray();
        run.Solid = run.Look.Solid;
        run.Solid.transform.SetParent(run.Bomb, false);
        run.Glow = new GameObject("Glow").AddComponent<Light>();
        run.Glow.transform.SetParent(run.Bomb, false);
        run.Glow.transform.localPosition = V(0f, 1.1f, 0.75f);
        (run.Glow.type, run.Glow.color, run.Glow.range, run.Glow.intensity, run.Glow.shadows, run.Glow.enabled) = (LightType.Point, new Color(1f, 0.52f, 0.25f), 5f, 1.2f, LightShadows.None, false);
    }

    // ---- The morning

    [MenuItem("Hotel/Night/Morning")]
    static void Again() => Debug.Log(Morning());

    public static string Morning()
    {
        AssetDatabase.DeleteAsset(SkyPath);
        AssetDatabase.DeleteAsset(LookPath);
        var root = new GameObject(WalkOut.Path);
        var scene = root.AddComponent<WalkOut>();
        Transform Put(string name, Vector3 at, float turn = 0f)
        {
            Transform one = ((GameObject)PrefabUtility.InstantiatePrefab(Load(name))).transform;
            one.SetParent(root.transform, false);
            one.SetLocalPositionAndRotation(at, Quaternion.Euler(0f, turn, 0f));
            return one;
        }
        Transform castle = Put("Castle film", Vector3.zero);
        Put("Land film", Vector3.down * Land.Top);
        // The great door of the game stands behind them.
        foreach (string name in new[] { "Door L", "Door R" }) castle.GetComponentsInChildren<Transform>(true).First(t => t.name == name).gameObject.SetActive(false);
        string trees = Trees(root.transform);

        scene.Sun = Far(root.transform, "Sun", Quaternion.Euler(9f, -13f, 0f), new Color(1f, 0.66f, 0.38f), 2.6f);
        (scene.Sun.shadows, scene.Sun.shadowStrength) = (LightShadows.Soft, 0.9f);
        scene.Sky = Far(root.transform, "Sky light", Quaternion.Euler(50f, 150f, 0f), new Color(0.55f, 0.66f, 1f), 0.45f);
        scene.Key = new GameObject("Key").AddComponent<Light>();
        scene.Key.transform.SetParent(root.transform, false);
        (scene.Key.type, scene.Key.color, scene.Key.range, scene.Key.intensity, scene.Key.shadows) = (LightType.Point, new Color(1f, 0.74f, 0.5f), 11f, 16f, LightShadows.None);
        scene.Air = new GameObject("Mist").AddComponent<Air>();
        scene.Air.transform.SetParent(root.transform, false);
        (scene.Air.Sun, scene.Air.Mist, scene.Air.Glow) = (scene.Sun, new Color(0.42f, 0.38f, 0.42f), new Color(1.7f, 0.9f, 0.45f));
        (scene.Air.Density, scene.Air.Floor, scene.Air.Height) = (0.0065f, -5f, 20f);

        var sky = new Material(Shader.Find("All In/Sky"));
        AssetDatabase.CreateAsset(sky, SkyPath);
        sky.SetColor("_Zenith", new Color(0.16f, 0.27f, 0.52f));
        sky.SetColor("_CloudLight", new Color(1.5f, 0.82f, 0.52f));
        sky.SetColor("_CloudDark", new Color(0.36f, 0.32f, 0.42f));
        sky.SetFloat("_Clouds", 0.5f);
        scene.Heaven = sky;
        (scene.SkyLight, scene.SideLight, scene.GroundLight) = (new Color(0.42f, 0.46f, 0.62f), new Color(0.42f, 0.34f, 0.32f), new Color(0.16f, 0.12f, 0.1f));

        var look = ScriptableObject.CreateInstance<VolumeProfile>();
        AssetDatabase.CreateAsset(look, LookPath);
        look.Add<Tonemapping>().mode.Override(TonemappingMode.ACES);
        var bloom = look.Add<Bloom>();
        bloom.threshold.Override(1f);
        bloom.intensity.Override(0.6f);
        bloom.scatter.Override(0.72f);
        var color = look.Add<ColorAdjustments>();
        color.postExposure.Override(0.35f);
        color.contrast.Override(6f);
        color.saturation.Override(6f);
        color.colorFilter.Override(Color.white);
        look.Add<Vignette>().intensity.Override(0.24f);
        look.Add<FilmGrain>().intensity.Override(0f);
        look.Add<ChromaticAberration>().intensity.Override(0f);
        look.Add<LensDistortion>().intensity.Override(0f);
        foreach (VolumeComponent effect in look.components) AssetDatabase.AddObjectToAsset(effect, look);
        var volume = new GameObject("Look").AddComponent<UnityEngine.Rendering.Volume>();
        volume.transform.SetParent(root.transform, false);
        (volume.sharedProfile, volume.priority, scene.Look) = (look, 100f, volume);

        PrefabUtility.SaveAsPrefabAsset(root, MorningPath);
        Object.DestroyImmediate(root);
        AssetDatabase.SaveAssets();
        return $"{MorningPath}: {trees}";
    }

    static GameObject Load(string name) => AssetDatabase.LoadAssetAtPath<GameObject>($"{Model.Folder}/{name}.prefab");

    static Light Far(Transform root, string name, Quaternion turn, Color color, float bright)
    {
        var light = new GameObject(name).AddComponent<Light>();
        light.transform.SetParent(root, false);
        light.transform.localRotation = turn;
        (light.type, light.color, light.intensity, light.shadows) = (LightType.Directional, color, bright, LightShadows.None);
        return light;
    }

    // Around the yard and down the hill, where the last picture looks. Scatter draws in the world, so where the prefab will stand.
    static string Trees(Transform root)
    {
        var random = new Random(8);
        float R(float a, float b) => Mathf.Lerp(a, b, (float)random.NextDouble());
        var kinds = new Dictionary<string, List<Vector4>>();
        void Plant(string kind, float x, float z, float size)
        {
            if (!kinds.TryGetValue(kind, out List<Vector4> spots)) kinds[kind] = spots = new List<Vector4>();
            spots.Add(new Vector4(x + WalkOut.Away.x, Land.Height(x, z) - Land.Top, z, size));
        }
        string[] near = { "Autumn orange film", "Autumn yellow film", "Autumn red film" }, far = { "Autumn orange far film", "Autumn orange far film", "Autumn yellow far film", "Autumn red far film" };
        for (float x = -200f; x < 200f; x += 8.5f)
            for (float z = -260f; z < 20f; z += 8.5f)
            {
                float px = x + R(-4f, 4f), pz = z + R(-4f, 4f), away = new Vector2(px, pz).magnitude;
                if (away < 56f || Land.ToRoad(px, pz, out _) < 6f) continue;
                bool isNear = away < 78f;
                if (random.NextDouble() < 0.8) Plant(isNear ? near[random.Next(near.Length)] : far[random.Next(far.Length)], px, pz, R(0.8f, 1.35f));
            }
        long triangles = 0;
        foreach ((string kind, List<Vector4> spots) in kinds)
        {
            var scatter = new GameObject(kind).AddComponent<Scatter>();
            scatter.transform.SetParent(root, false);
            (scatter.Mesh, scatter.Material, scatter.Spots, scatter.Shadows) = (Load(kind).GetComponentInChildren<MeshFilter>().sharedMesh, Model.Clay(), spots.ToArray(), kind.Contains(" far") == false);
            scatter.Sort();
            triangles += scatter.Mesh.GetIndexCount(0) / 3 * spots.Count;
        }
        return $"{kinds.Sum(k => k.Value.Count)} trees, {triangles:N0} triangles";
    }
}
