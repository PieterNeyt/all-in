using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;
using Random = System.Random;

// The way up to the castle on an autumn evening. Always the same scene file.
public static class Arrival
{
    const string ScenePath = "Assets/Scenes/Arrival.unity", GamePath = "Assets/Scenes/Start.unity", Look = "Assets/Settings/Arrival.asset", GameLook = "Assets/Settings/Drive.asset";

    // The drive in the game, played while it runs, and not the scene that film.sh records: people of the game and fewer trees.
    static bool isGame;
    // Whoever is in the game himself comes along as he is there. The rest is that of the menu.
    static readonly HashSet<string> OfGame = new HashSet<string> { "1 The IT nerd", "2 The big one", "3 The tiny tourist", "4 The gym bro", "The Host" };

    static GameObject Load(string name)
    {
        string path = $"Assets/Models/{name}{(isGame && OfGame.Contains(name) ? "" : " film")}.prefab";
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        return prefab != null ? prefab : throw new InvalidOperationException("No model " + path);
    }

    static Transform Put(string name, Vector3 place, float turn = 0f, Transform parent = null)
    {
        var item = (GameObject)PrefabUtility.InstantiatePrefab(Load(name));
        item.transform.SetParent(parent, false);
        item.transform.localPosition = place;
        item.transform.localRotation = Quaternion.Euler(0f, turn, 0f);
        return item.transform;
    }

    static Material Looks(string name)
    {
        string path = $"Assets/Models/{name}.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null) AssetDatabase.CreateAsset(material = new Material(Shader.Find("All In/" + name)), path);
        return material;
    }

    // The scene that Intro plays.
    public static string BuildGame()
    {
        isGame = true;
        try
        {
            string report = Build();
            var opening = Object.FindAnyObjectByType<Opening>();
            opening.gameObject.AddComponent<Intro>().Film = opening;
            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), GamePath);
            return report;
        }
        finally
        {
            isGame = false;
        }
    }

    public static string Build()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        Atmosphere();
        Transform land = Put("Land", Vector3.zero), castle = Put("Castle", Vector3.up * Land.Top);
        foreach (Transform still in new[] { land, castle })
            foreach (Transform part in still.GetComponentsInChildren<Transform>()) part.gameObject.isStatic = !part.name.StartsWith("Gate") && !part.name.StartsWith("Door") && part.name != "Candle";
        Light[] lamps = new[] { -1f, 1f }.Select(side => Glow("Door lantern", castle, new Vector3(side * 3.9f, 6.6f, -15.4f), 16f, 30f)).ToArray();
        Courtyard(castle);
        Birds(castle);
        string forest = Forest();
        Lanterns();
        Vector3 sign = Land.Road[46] + new Vector3(5.6f, 0f, 0f);
        Transform board = Put("Sign", new Vector3(sign.x, Land.Height(sign.x, sign.z), sign.z), 14f);
        board.localScale = Vector3.one * 1.35f;
        Glow("Light", board, new Vector3(0f, 2.9f, -1.3f), 5f, 9f);
        Transform host = Put("The Host", new Vector3(0f, Land.Top + 1f, -18.75f), 180f);
        Travel(castle, host, lamps);
        EditorSceneManager.SaveScene(scene, isGame ? GamePath : ScenePath);
        return $"{scene.path}, road {(Land.Road.Length - 1) * 2} m, {forest}";
    }

    static void Atmosphere()
    {
        var sun = new GameObject("Sun").AddComponent<Light>();
        sun.type = LightType.Directional;
        // Low behind the castle and to the left: long shadows towards you and a bright edge on every tower.
        sun.transform.rotation = Quaternion.Euler(13f, 152f, 0f);
        sun.color = new Color(1f, 0.66f, 0.38f);
        sun.intensity = 2.6f;
        sun.shadows = LightShadows.Soft;
        var fill = new GameObject("Sky light").AddComponent<Light>();
        fill.type = LightType.Directional;
        fill.transform.rotation = Quaternion.Euler(42f, 24f, 0f);
        fill.color = new Color(0.5f, 0.62f, 0.95f);
        fill.intensity = 0.55f;

        var air = new GameObject("Air").AddComponent<Air>();
        air.Sun = sun;
        air.Mist = new Color(0.42f, 0.36f, 0.44f);
        air.Glow = new Color(1.5f, 0.78f, 0.36f);
        air.Density = 0.0056f;
        air.Floor = 4f;
        air.Height = 26f;
        air.Set();
        var leaves = new GameObject("Falling leaves").AddComponent<Leaves>();
        leaves.Material = Looks("Leaves");

        Material sky = Looks("Sky");
        sky.SetColor("_Zenith", new Color(0.07f, 0.12f, 0.27f));
        sky.SetColor("_CloudLight", new Color(1.25f, 0.62f, 0.42f));
        sky.SetColor("_CloudDark", new Color(0.2f, 0.17f, 0.28f));
        sky.SetFloat("_Clouds", 0.62f);
        RenderSettings.skybox = sky;
        RenderSettings.sun = sun;
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.52f, 0.5f, 0.64f);
        RenderSettings.ambientEquatorColor = new Color(0.4f, 0.3f, 0.32f);
        RenderSettings.ambientGroundColor = new Color(0.12f, 0.1f, 0.1f);

        string look = isGame ? GameLook : Look;
        AssetDatabase.DeleteAsset(look);
        var profile = ScriptableObject.CreateInstance<VolumeProfile>();
        AssetDatabase.CreateAsset(profile, look);
        T Effect<T>() where T : VolumeComponent
        {
            var effect = profile.Add<T>();
            AssetDatabase.AddObjectToAsset(effect, profile);
            return effect;
        }
        Effect<Tonemapping>().mode.Override(TonemappingMode.ACES);
        var bloom = Effect<Bloom>();
        bloom.threshold.Override(1f);
        bloom.intensity.Override(0.7f);
        bloom.scatter.Override(0.72f);
        var color = Effect<ColorAdjustments>();
        color.postExposure.Override(0.45f);
        color.saturation.Override(8f);
        Effect<Vignette>().intensity.Override(0.26f);
        var blur = Effect<DepthOfField>();
        blur.mode.Override(DepthOfFieldMode.Bokeh);
        blur.focalLength.Override(50f);
        blur.aperture.Override(4.5f);
        blur.focusDistance.Override(3f);
        blur.highQualitySampling.Override(!isGame);
        new GameObject("Look").AddComponent<UnityEngine.Rendering.Volume>().sharedProfile = profile;
    }

    static Light Glow(string name, Transform parent, Vector3 place, float range, float intensity)
    {
        var light = new GameObject(name).AddComponent<Light>();
        light.transform.SetParent(parent, false);
        light.transform.localPosition = place;
        light.color = new Color(1f, 0.62f, 0.28f);
        light.range = range;
        light.intensity = intensity;
        return light;
    }

    // Guests come, their cars stay.
    static void Courtyard(Transform castle)
    {
        Transform yard = new GameObject("Courtyard").transform;
        yard.SetParent(castle, false);
        void Place(string name, float x, float z, float turn = 0f, float size = 1f, float up = 0f) => Put(name, new Vector3(x, up, z), turn, yard).localScale = Vector3.one * size;
        Place("Old car blue", -12.5f, -30f, 24f);
        Place("Old car cream", -17f, -28f, 31f);
        Place("Old car red", -21.5f, -25.5f, 38f);
        Place("Old car cream", -26f, -22f, 52f);
        Place("Left luggage", 11.5f, -18.5f, 0f, 1.15f);
        Place("Fountain", 14f, -29f);
        foreach (float side in new[] { -1f, 1f })
        {
            Place("Pedestal", side * 9.9f, -21.5f);
            Place("Gargoyle", side * 9.9f, -21.5f, 180f + side * 12f, 1.25f, 1.95f);
            Place("Gargoyle", side * 12.6f, -9.9f, 180f + side * -25f, 1.7f, 37.6f);
            Place("Gargoyle", side * 4.4f, -12.9f, 180f + side * -20f, 0.8f, 13.4f);
            foreach (float z in new[] { -40f, -32f })
            {
                Place("Torch", side * 4.6f, z);
                Glow("Torch light", yard, new Vector3(side * 4.6f, 2.5f, z), 9f, 10f);
            }
            for (int i = 0; i < 4; i++) Place("Pumpkin", side * (7.6f - i * 0.95f), -20.2f + i * 1.1f, 180f + side * -14f + i * 9f, 1.25f - i * 0.16f, i * 0.75f);
            Place("Pumpkin", side * 5.7f, -41f, 180f + side * -20f, 1.5f);
        }
        Glow("Pumpkin light", yard, new Vector3(-6.5f, 1.6f, -21f), 6f, 5f);
        Glow("Pumpkin light", yard, new Vector3(6.5f, 1.6f, -21f), 6f, 5f);
        for (int i = 0; i < 7; i++) Place("Grave", 22f + i % 4 * 2.3f, -29f + i / 4 * 3.6f + i % 3 * 0.3f, 180f + i * 7f % 20f, 0.9f + i % 3 * 0.12f);
        for (int i = 0; i < 5; i++) Place("Barrel", -13.6f + i * 0.85f, -8.6f - i % 2 * 0.7f, i * 40f);
        Place("Dead tree", 19f, -17f, 40f, 1.3f);
        Place("Dead tree", -30f, -28f, 100f, 1.2f);
        Place("Autumn red", 27f, -20f, 0f, 0.8f);
        foreach ((float x, float y, float z) in new[] { (9.9f, 4.4f, -21.5f), (14f, 4f, -29f), (-12.2f, 1.5f, -30.4f) }) Place("Crow", x, z, 150f, 0.55f, y);
    }

    static void Birds(Transform castle)
    {
        var random = new Random(3);
        for (int flock = 0; flock < 2; flock++)
        {
            Transform middle = new GameObject("Birds").transform;
            middle.SetParent(castle, false);
            middle.localPosition = new Vector3(-3f, 62f + flock * 18f, 0f);
            middle.gameObject.AddComponent<Turning>().DegreesPerSecond = flock == 0 ? 13f : -9f;
            for (int i = 0; i < 9; i++)
            {
                float angle = (float)random.NextDouble() * 360f, away = 13f + (float)random.NextDouble() * 14f;
                Vector3 place = Quaternion.Euler(0f, angle, 0f) * Vector3.forward * away + Vector3.up * (float)random.NextDouble() * 12f;
                Put("Crow", place, angle + (flock == 0 ? 90f : -90f), middle).localScale = Vector3.one * 1.5f;
            }
        }
    }

    static string Forest()
    {
        var random = new Random(21);
        float R(float a, float b) => Mathf.Lerp(a, b, (float)random.NextDouble());
        var kinds = new Dictionary<string, List<Vector4>>();
        void Plant(string kind, float x, float z, float size)
        {
            // An open field in front of the gate, so the van is seen arriving.
            if (z < -36f && z > -140f && x > Mathf.Lerp(-22f, -72f, Mathf.InverseLerp(-140f, -80f, z)) && x < 16f && kind != "Grass" && kind != "Fallen leaves" && kind != "Rock") return;
            if (!kinds.TryGetValue(kind, out List<Vector4> spots)) kinds[kind] = spots = new List<Vector4>();
            spots.Add(new Vector4(x, Land.Height(x, z), z, size));
        }

        void Fill(float step, float near, float far, Action<float, float> plant)
        {
            for (float x = -425f; x < 425f; x += step)
                for (float z = -530f; z < 318f; z += step)
                {
                    float px = x + R(-0.45f, 0.45f) * step, pz = z + R(-0.45f, 0.45f) * step, road = Land.ToRoad(px, pz, out _);
                    // Nothing grows close to the castle.
                    if (road >= near && road < far && px * px + pz * pz > 63f * 63f) plant(px, pz);
                }
        }
        // The finest trees stand close to the road.
        string[] full = { "Autumn orange", "Autumn orange", "Autumn yellow", "Autumn red", "Pine" };
        string[] far = { "Autumn orange far", "Autumn orange far", "Autumn yellow far", "Autumn red far", "Pine far", "Pine far" };
        float fine = isGame ? 16f : 42f;
        Fill(7f, 7.2f, fine, (x, z) =>
        {
            // The bare trees come closer to the castle.
            float dead = Mathf.InverseLerp(210f, 75f, new Vector2(x, z).magnitude) * 0.5f + 0.04f;
            if (random.NextDouble() < dead) Plant("Dead tree", x, z, R(0.8f, 1.4f));
            else Plant(full[random.Next(full.Length)], x, z, R(0.75f, 1.3f));
        });
        Fill(isGame ? 10.5f : 9.5f, fine, isGame ? 120f : 9999f, (x, z) => Plant(far[random.Next(far.Length)], x, z, R(0.8f, 1.45f)));
        Fill(7f, 4.6f, 13f, (x, z) => { if (random.NextDouble() < 0.35) Plant("Rock", x, z, R(0.3f, 1.2f)); });
        Fill(1.25f, 3.4f, 22f, (x, z) => { if (random.NextDouble() < 0.7) Plant("Grass", x, z, R(0.6f, 1.7f)); });
        Fill(1.9f, 0f, 16f, (x, z) => { if (random.NextDouble() < 0.6) Plant("Fallen leaves", x, z, R(0.8f, 1.5f)); });
        // And they blow into the courtyard, thickest along the walls.
        for (int i = 0; i < 1300; i++)
        {
            float angle = R(-1.4f, 1.4f), away = Mathf.Lerp(18f, 42f, Mathf.Sqrt(R(0f, 1f)));
            Plant("Fallen leaves", Mathf.Sin(angle) * away, -Mathf.Cos(angle) * away, R(0.8f, 1.7f));
            if (i % 2 == 0 && Mathf.Abs(Mathf.Sin(angle) * away) > 5f) Plant("Grass", Mathf.Sin(angle) * away + R(-1f, 1f), -Mathf.Cos(angle) * away + R(-1f, 1f), R(0.5f, 1.3f));
        }
        // On the road they lie on the road itself.
        List<Vector4> litter = kinds["Fallen leaves"];
        for (int i = 0; i < litter.Count; i++)
            if (Land.ToRoad(litter[i].x, litter[i].z, out float height) < 4f) litter[i] = new Vector4(litter[i].x, height, litter[i].z, litter[i].w);

        Transform forest = new GameObject("Forest").transform;
        foreach ((string kind, List<Vector4> spots) in kinds)
        {
            var scatter = new GameObject(kind).AddComponent<Scatter>();
            scatter.transform.SetParent(forest, false);
            scatter.Mesh = Load(kind).GetComponentInChildren<MeshFilter>().sharedMesh;
            scatter.Material = Model.Clay();
            scatter.Spots = spots.ToArray();
            scatter.Shadows = kind != "Grass" && kind != "Fallen leaves" && !(isGame && kind.EndsWith(" far"));
            scatter.Sort();
        }
        return string.Join(", ", kinds.Select(k => $"{k.Value.Count} x {k.Key}"));
    }

    static void Lanterns()
    {
        Transform all = new GameObject("Lanterns").transform;
        Vector3[] road = Land.Road;
        for (int i = 60, count = 0; i < road.Length - 14; i += 17, count++)
        {
            float side = count % 2 == 0 ? 1f : -1f;
            Vector3 right = Vector3.Cross(Vector3.up, road[i + 1] - road[i - 1]).normalized, at = road[i] + right * side * 4.1f;
            // The arm reaches over the road.
            Transform lantern = Put("Lantern", new Vector3(at.x, road[i].y - 0.25f, at.z), 0f, all);
            lantern.rotation = Quaternion.FromToRotation(Vector3.right, -right * side);
            Glow("Light", lantern, new Vector3(0.66f, 2.5f, 0f), 11f, 9f);
        }
    }

    static void Travel(Transform castle, Transform host, Light[] lamps)
    {
        Transform van = Put("Van", Vector3.zero);
        Transform big = Put("2 The big one", Vector3.zero, 0f, van), nerd = Put("1 The IT nerd", Vector3.zero, 0f, van), tourist = Put("3 The tiny tourist", Vector3.zero, 0f, van), bro = Put("4 The gym bro", Vector3.zero, 0f, van);
        // In the order of Speaker.
        Transform[] friends = { big, nerd, tourist, bro };
        for (int i = 0; i < friends.Length; i++) Sit(friends[i], Plan.Seats[i] + Vector3.up * Van.Seat, i == 0);
        foreach (float side in new[] { -1f, 1f })
        {
            Light beam = Glow("Headlight", van, new Vector3(side * 0.6f, 0.9f, 2.5f), 34f, 38f);
            beam.type = LightType.Spot;
            beam.spotAngle = 62f;
            beam.innerSpotAngle = 20f;
            beam.color = new Color(1f, 0.9f, 0.7f);
            beam.transform.localRotation = Quaternion.Euler(5f, 0f, 0f);
        }
        Glow("Inside light", van, new Vector3(0f, 1.95f, 1.5f), 4.5f, 1.6f).color = new Color(1f, 0.82f, 0.62f);
        var camera = new GameObject("Main Camera") { tag = "MainCamera" }.AddComponent<Camera>();
        camera.nearClipPlane = 0.1f;
        camera.farClipPlane = 1400f;
        camera.gameObject.AddComponent<AudioListener>();
        camera.GetUniversalAdditionalCameraData().renderPostProcessing = true;
        Transform sight = new GameObject("Castle sight").transform;
        sight.SetParent(castle, false);
        sight.localPosition = new Vector3(0f, 44f, 0f);

        var drive = van.gameObject.AddComponent<Drive>();
        // The wheels run in the worn tracks, not on the edge of the road.
        drive.Road = Land.Road.Select(point => point + Vector3.down * Worn).ToArray();
        Shade(van);
        drive.Sight = sight;
        drive.Wheels = van.GetComponentsInChildren<Transform>().Where(t => t.name.StartsWith("Wheel ")).ToArray();
        Direct(drive, camera, new[] { big, nerd, tourist, bro, host }, castle, lamps);
    }

    const float Worn = 0.06f;

    // The trees keep the sun away from the road, so the van has no shadow of its own. As hollow as the road between its tracks.
    static void Shade(Transform van)
    {
        var shade = new GameObject("Shade");
        shade.transform.SetParent(van, false);
        (float x, float y)[] profile = { (-1.7f, 0f), (-1f, -0.05f), (0f, 0.05f), (1f, -0.05f), (1.7f, 0f) };
        var points = new List<Vector3>();
        var places = new List<Vector2>();
        var corners = new List<int>();
        for (int i = 0; i < profile.Length; i++)
            foreach (float end in new[] { 0f, 1f })
            {
                points.Add(new Vector3(profile[i].x, profile[i].y + Worn + 0.05f, Mathf.Lerp(-3.1f, 3.1f, end)));
                places.Add(new Vector2(profile[i].x / 3.4f + 0.5f, end));
                if (i > 0 && end == 1f) corners.AddRange(new[] { i * 2 - 2, i * 2 - 1, i * 2, i * 2, i * 2 - 1, i * 2 + 1 });
            }
        var mesh = new Mesh { name = "Shade", vertices = points.ToArray(), uv = places.ToArray(), triangles = corners.ToArray() };
        shade.AddComponent<MeshFilter>().sharedMesh = mesh;
        shade.AddComponent<MeshRenderer>().sharedMaterial = Looks("Shade");
    }

    const uint World = 1, People = 2;

    // The low sun turns every skin orange and the Host blue-grey, and in the game they walk by pale lamplight. So people have a light of their own, that comes along with the camera.
    static void LightPeople(Opening opening)
    {
        foreach (Light light in Object.FindObjectsByType<Light>(FindObjectsInactive.Include))
        {
            var layers = light.GetUniversalAdditionalLightData();
            bool isWarm = light == RenderSettings.sun || light.transform.parent == opening.Van.transform && light.type == LightType.Point;
            layers.renderingLayers = isWarm ? World : World | People;
            (layers.customShadowLayers, layers.shadowRenderingLayers) = (true, World | People);
        }
        foreach (GameObject one in opening.Seated.Concat(opening.Walkers.Select(w => w.gameObject)).Append(opening.Host.gameObject))
            foreach (Renderer part in one.GetComponentsInChildren<Renderer>(true)) part.renderingLayerMask = People;
        opening.PeopleLight = Glow("People light", opening.Eye.transform, Vector3.zero, 1f, opening.PeopleBright);
        opening.PeopleLight.type = LightType.Directional;
        opening.PeopleLight.transform.localRotation = Quaternion.Euler(18f, 22f, 0f);
        opening.PeopleLight.color = new Color(1f, 0.89f, 0.79f);
        opening.PeopleLight.GetUniversalAdditionalLightData().renderingLayers = People;
    }

    static Transform Limb(Transform friend, string name) => friend.GetComponentsInChildren<Transform>().First(t => t.name == name);

    static void Direct(Drive drive, Camera camera, Transform[] cast, Transform castle, Light[] lamps)
    {
        var opening = new GameObject("Opening").AddComponent<Opening>();
        opening.Van = drive;
        opening.Eye = camera;
        opening.Heads = cast.Select(c => Limb(c, "Head")).ToArray();
        opening.HeadTurns = opening.Heads.Select(h => h.localEulerAngles).ToArray();
        opening.Faces = cast.Select(Talking).ToArray();
        opening.Seated = cast.Take(4).Select(c => c.gameObject).ToArray();
        opening.Host = cast[4];
        opening.HostPlace = cast[4].position;
        opening.HostAtDoor = new Vector3(1.8f, Land.Top + 2.75f, -15.85f);
        opening.Doors = new[] { Limb(castle, "Door L"), Limb(castle, "Door R") };
        opening.Tailgate = Limb(drive.transform, "Tailgate");
        opening.Walkers = new[]
        {
            Walking("2 The big one", Speaker.Driver, Walker.Hold.Side, ("Suitcase pink", 0.45f)), Walking("1 The IT nerd", Speaker.Nerd, Walker.Hold.Side, ("Suitcase black", 0.75f)),
            Walking("3 The tiny tourist", Speaker.Tourist, Walker.Hold.Side, ("Suitcase teal", 0.42f)), Walking("4 The gym bro", Speaker.Bro, Walker.Hold.Side, ("Suitcase brown", 0.65f), ("Suitcase green", 0.65f)),
        };
        opening.WalkingFaces = opening.Walkers.Select(w => Talking(w.transform)).ToArray();
        opening.HostWalker = cast[4].gameObject.AddComponent<Walker>();
        opening.HostWalker.Find(Speaker.Host, Walker.Hold.Side);
        opening.Manners = cast[4].gameObject.AddComponent<Manners>();
        opening.Manners.Hips = opening.HostWalker.Body;
        opening.Manners.Arms = opening.HostWalker.Arms;
        opening.Gates = new[] { Limb(castle, "Gate L"), Limb(castle, "Gate R") };
        opening.Lamps = lamps;
        opening.LampLight = lamps[0].intensity;
        opening.Fires = castle.GetComponentsInChildren<Light>().Where(l => l.name == "Torch light" || l.name == "Pumpkin light").ToArray();
        opening.Flames = castle.GetComponentsInChildren<Transform>().Where(t => t.name == "Flame").ToArray();
        opening.Candles = castle.GetComponentsInChildren<Transform>().Where(t => t.name == "Candle").ToArray();
        // The hall itself, seen through the open doors.
        opening.Hall = new GameObject("Hall");
        opening.Hall.transform.SetParent(castle, false);
        opening.Hall.transform.localPosition = new Vector3(0f, 3.02f, -10.45f);
        HallScene.Furnish(opening.Hall.transform, true, !isGame);
        LightPeople(opening);
        opening.Look = Object.FindAnyObjectByType<UnityEngine.Rendering.Volume>();
        opening.World = Play(opening.transform, OpeningSound.WorldPath);
        opening.Voices = Enumerable.Range(0, cast.Length).Select(i => Play(opening.transform, OpeningSound.VoicePath(i))).ToArray();
        opening.Speech = Play(opening.transform, "Speech");
        opening.Case = AssetDatabase.LoadAssetAtPath<AudioClip>(OpeningSound.CasePath);
        opening.Said = Enumerable.Range(0, DriveTalk.Lines.Length).Select(i => AssetDatabase.LoadAssetAtPath<AudioClip>(OpeningSound.LinePath(i))).ToArray();

        var canvas = new GameObject("Screen").AddComponent<Canvas>();
        canvas.transform.SetParent(opening.transform, false);
        canvas.renderMode = RenderMode.ScreenSpaceCamera;
        // Its own camera, so the words stay sharp and keep their colour.
        var screen = new GameObject("Screen camera").AddComponent<Camera>();
        screen.transform.SetParent(opening.transform, false);
        screen.cullingMask = 1 << 5;
        screen.nearClipPlane = 0.05f;
        screen.GetUniversalAdditionalCameraData().renderType = CameraRenderType.Overlay;
        camera.cullingMask = ~(1 << 5);
        camera.GetUniversalAdditionalCameraData().cameraStack.Add(screen);
        canvas.worldCamera = screen;
        canvas.planeDistance = 0.12f;
        var scaler = canvas.gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280f, 720f);
        scaler.matchWidthOrHeight = 1f;
        opening.Black = Stretch(new GameObject("Black").AddComponent<Image>(), canvas.transform);
        opening.Title = Letters("Title", canvas.transform, 92, new Vector2(0f, 150f), new Vector2(1000f, 130f));
        opening.Title.text = "ALL IN";
        opening.Title.fontStyle = FontStyle.Bold;
        opening.Box = new GameObject("Box").AddComponent<Image>();
        Lay(opening.Box.rectTransform, canvas.transform, new Vector2(0f, -286f), new Vector2(780f, 82f));
        opening.Box.color = new Color(0f, 0f, 0f, 0.62f);
        opening.Words = Letters("Words", canvas.transform, 27, new Vector2(0f, -286f), new Vector2(980f, 82f));
        opening.Review = Card(canvas.transform);
        opening.Black.transform.SetAsLastSibling();
        opening.Title.transform.SetAsLastSibling();
        foreach (Transform item in canvas.GetComponentsInChildren<Transform>(true)) item.gameObject.layer = 5;
        opening.Show(3f);
    }

    // The one review, with the face that belongs to it.
    static CanvasGroup Card(Transform canvas)
    {
        var card = new GameObject("Review").AddComponent<Image>();
        Lay(card.rectTransform, canvas, Vector2.zero, new Vector2(440f, 150f));
        card.color = new Color(0.98f, 0.96f, 0.92f);
        var photo = new GameObject("Photo").AddComponent<RawImage>();
        Lay(photo.rectTransform, card.transform, new Vector2(-147f, 0f), new Vector2(126f, 126f));
        photo.texture = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Models/Review photo.png");
        void Row(string text, int size, float y, string color, FontStyle style)
        {
            Text row = Letters("Row", card.transform, size, new Vector2(70f, y), new Vector2(278f, 36f));
            Object.DestroyImmediate(row.GetComponent<Shadow>());
            row.alignment = TextAnchor.MiddleLeft;
            row.fontStyle = style;
            row.text = text;
            ColorUtility.TryParseHtmlString(color, out Color ink);
            row.color = ink;
        }
        Row("Gerald", 22, 48f, "#2a2430", FontStyle.Bold);
        Row("\u2605\u2605\u2605\u2605\u2605", 24, 18f, "#e09a1a", FontStyle.Normal);
        Row("\"So fun! I never left!\"", 23, -14f, "#2a2430", FontStyle.Normal);
        Row("1 review", 16, -48f, "#857c88", FontStyle.Normal);
        return card.gameObject.AddComponent<CanvasGroup>();
    }

    static Face Talking(Transform who)
    {
        var face = who.gameObject.AddComponent<Face>();
        face.Find();
        return face;
    }

    static Walker Walking(string name, Speaker who, Walker.Hold how, params (string name, float size)[] cases)
    {
        var walker = Put(name, Vector3.zero).gameObject.AddComponent<Walker>();
        walker.Find(who, how, cases.Select(c =>
        {
            Transform item = Put(c.name, Vector3.zero);
            item.localScale = Vector3.one * c.size;
            return item;
        }).ToArray());
        return walker;
    }

    static AudioSource Play(Transform parent, string path)
    {
        var source = new GameObject(System.IO.Path.GetFileNameWithoutExtension(path)).AddComponent<AudioSource>();
        source.transform.SetParent(parent, false);
        source.clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
        source.playOnAwake = false;
        return source;
    }

    public static void Lay(RectTransform item, Transform parent, Vector2 place, Vector2 size)
    {
        item.SetParent(parent, false);
        item.anchoredPosition = place;
        item.sizeDelta = size;
    }

    public static Image Stretch(Image image, Transform parent)
    {
        image.rectTransform.SetParent(parent, false);
        image.rectTransform.anchorMin = -Vector2.one;
        image.rectTransform.anchorMax = Vector2.one * 2f;
        image.rectTransform.sizeDelta = Vector2.zero;
        return image;
    }

    public static Text Letters(string name, Transform parent, int size, Vector2 place, Vector2 room)
    {
        var text = new GameObject(name).AddComponent<Text>();
        Lay(text.rectTransform, parent, place, room);
        text.font = Fonts.Words;
        text.fontSize = size;
        text.alignment = TextAnchor.MiddleCenter;
        text.color = new Color(0.93f, 0.91f, 0.86f);
        text.gameObject.AddComponent<Shadow>().effectColor = new Color(0f, 0f, 0f, 0.7f);
        return text;
    }

    static void Sit(Transform friend, Vector3 seat, bool isDriving)
    {
        friend.localPosition = seat - Vector3.up * (Limb(friend, "Body").localPosition.y - 0.06f);
        foreach (string side in new[] { " L", " R" })
        {
            Limb(friend, "Upper leg" + side).localRotation = Quaternion.Euler(-84f, 0f, 0f);
            Limb(friend, "Lower leg" + side).localRotation = Quaternion.Euler(86f, 0f, 0f);
        }
        Opening.Rest(friend, isDriving);
    }

    // Looks at a moment of the opening, in seconds.
    public static void Preview(float at)
    {
        Object.FindAnyObjectByType<Opening>().Show(at);
        SceneView view = SceneView.lastActiveSceneView;
        if (view != null) view.AlignViewToObject(Camera.main.transform);
    }
}
