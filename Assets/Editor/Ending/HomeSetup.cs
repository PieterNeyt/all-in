using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using static EndingScene;
using static Stonework;

// Editor: makes the scene of the way home, down the same road as in the film.
public static class HomeSetup
{
    const float RoadSide = 3.6f;

    static readonly Color Candle = new Color(1f, 0.66f, 0.34f);

    [MenuItem("Hotel/Ending/Home")]
    public static void Make() => Debug.Log(Build());

    public static string Build()
    {
        foreach (string id in new[] { "home.eating.1", "home.no.1", "home.there.1" }) NeedsLine(id);
        var scene = new EndingScene("Home");
        Transform land = Put("Land film", null), castle = Put("Castle film", null, Vector3.up * Land.Top);
        Fix(land);
        Fix(castle);
        foreach ((string gate, float turn) in new[] { ("Gate L", 72f), ("Gate R", -72f) })
        {
            Limb(castle, gate).gameObject.isStatic = false;
            Limb(castle, gate).localRotation = Quaternion.Euler(0f, turn, 0f);
        }
        foreach (float side in Sides)
        {
            Lamp("Door lantern", castle, V(side * 3.9f, 6.6f, -15.4f), Candle, 16f, 26f);
            Lamp("Torch light", castle, V(side * 4.6f, 2.5f, -47.4f), Candle, 10f, 14f);
            Put("Torch film", castle, V(side * 4.6f, 0f, -47.4f));
        }

        var game = new GameObject("Home").AddComponent<HomeGame>();
        var story = game.gameObject.AddComponent<Home>();
        var show = game.gameObject.AddComponent<HomeShow>();
        var hands = game.gameObject.AddComponent<HostHands>();
        (story.Game, show.Game, show.Story, show.Hands, hands.Gait) = (game, game, story, hands, scene.Host);
        (show.Air, show.Sun, show.Actor, show.Black) = (scene.Air, scene.Sun, scene.Actor, scene.Black);
        hands.Meal = Put("Ending sandwich", null);
        hands.Meal.gameObject.SetActive(false);
        Transform van = VanOf(scene, game, show);

        // Where he waves.
        Vector3[] road = game.Van.Road;
        int at = (int)(HomeGame.RoadSpot / 2f);
        Vector3 ahead = (road[at + 2] - road[at - 2]).normalized, aside = Vector3.Cross(Vector3.up, ahead).normalized, place = road[at] + aside * RoadSide;
        Transform roadside = Point("At the roadside", null, V(place.x, Land.Height(place.x, place.z), place.z), Mathf.Atan2(ahead.x, ahead.z) * Mathf.Rad2Deg);
        story.Spots = new[]
        {
            Point("On the stairs", castle, V(1.5f, 3f, -15.2f), 180f), Point("At the gate", castle, V(2.4f, 0f, -46.2f), 180f), roadside, roadside, Point("On the back seat", van, V(-0.43f, 0f, -0.64f), 0f),
        };
        int stands = (int)(HomeShow.StandsAt / 2f);
        Vector3 back = road[stands - 6] - road[stands];
        // A little aside, so that for whoever sits on the right his face comes between the mirror and the dice.
        show.InTheRoad = Point("In the road", null, road[stands] + Vector3.Cross(Vector3.up, back).normalized * 0.15f, Mathf.Atan2(back.x, back.z) * Mathf.Rad2Deg);
        story.Starts = new[] { Point("Start", null, road[(int)(HomeGame.From / 2f)], 180f) };

        Weather(show);
        string forest = Forest(road, place);
        scene.Partner.View.clearFlags = CameraClearFlags.Skybox;
        scene.Partner.View.farClipPlane = 600f;

        scene.Tell(story, new AudioSource[0]);
        var screen = scene.Screen.gameObject.AddComponent<HomeScreen>();
        (screen.Black, screen.Story, screen.Game) = (scene.Black, story, game);
        screen.Credits = Arrival.Letters("Credits", scene.Screen, 27, Vector2.zero, H(900f, 100f));
        (screen.Credits.verticalOverflow, screen.Credits.lineSpacing, screen.Credits.supportRichText, screen.Credits.enabled) = (VerticalWrapMode.Overflow, 1.5f, true, false);
        screen.Skip = Arrival.Letters("Skip", scene.Screen, 15, H(540f, -335f), H(160f, 24f));
        (screen.Skip.text, screen.Skip.color, screen.Skip.enabled) = ("SPACE  skip", new Color(0.93f, 0.91f, 0.86f, 0.45f), false);
        scene.Save();
        return $"{scene.Path}: {forest}";
    }

    static Transform VanOf(EndingScene scene, HomeGame game, HomeShow show)
    {
        Transform van = Put("Van film", null);
        game.Van = van.gameObject.AddComponent<Drive>();
        game.Van.Road = Land.Road.Reverse().ToArray();
        game.Van.Wheels = van.GetComponentsInChildren<Transform>().Where(t => t.name.StartsWith("Wheel ")).ToArray();
        game.Seats = new Sitting[2];
        for (int i = 0; i < 2; i++)
        {
            float side = scene.Bodies[i].Who == Speaker.Driver ? -1f : 1f;
            game.Seats[i] = scene.Seat(i, van, V(side * 0.43f, Van.Seat, 0.66f), 0f, V(side * 1.55f, 0f, 0.66f), side < 0f);
        }
        show.Lamps = new Light[3];
        for (int i = 0; i < 2; i++)
        {
            float side = Sides[i];
            Light beam = Lamp("Headlight", van, V(side * 0.6f, 0.9f, 2.5f), new Color(1f, 0.9f, 0.7f), 34f, 38f);
            (beam.type, beam.spotAngle, beam.innerSpotAngle) = (LightType.Spot, 62f, 20f);
            beam.transform.localRotation = Quaternion.Euler(5f, 0f, 0f);
            show.Lamps[i] = beam;
        }
        show.Lamps[2] = Lamp("Inside light", van, V(0f, 1.95f, 1.5f), new Color(1f, 0.82f, 0.62f), 4.5f, 0.7f);

        // What is left of the sandwich of Pip, on the seat beside his.
        show.Papers = Put("Ending papers", van, V(0.43f, 0.89f, -0.5f), 20f);
        show.BackSeat = Point("Hips of the last guest", van, V(-0.43f, 1.04f, -0.64f), 0f);
        show.InsideEye = Group("Eye inside", van, V(-0.1f, 1.72f, 0.42f));

        Transform mirror = Put("Ending mirror", van, V(0f, 1.8f, 1.72f));
        // Turned a little to whoever drives.
        mirror.localRotation = Quaternion.Euler(0f, 12f, 0f);
        show.Mirror = Glass("Glass", mirror, V(0f, 0f, -0.002f), H(EndingModels.MirrorHalfWide, EndingModels.MirrorHalfHigh) * 2f, true).GetComponent<Renderer>();
        show.MirrorEye = Group("Eye of the mirror", van, V(0f, 1.75f, -2.6f)).gameObject.AddComponent<Camera>();
        (show.MirrorEye.nearClipPlane, show.MirrorEye.farClipPlane, show.MirrorEye.clearFlags, show.MirrorEye.fieldOfView, show.MirrorEye.enabled) = (0.1f, 260f, CameraClearFlags.Skybox, 26f, false);
        return van;
    }

    static void Weather(HomeShow show)
    {
        show.Night = new HomeShow.Weather
        {
            Mist = new Color(0.13f, 0.14f, 0.21f), Glow = new Color(0.34f, 0.26f, 0.27f), Sun = new Color(0.68f, 0.68f, 0.9f),
            Sky = new Color(0.22f, 0.25f, 0.38f), Equator = new Color(0.16f, 0.16f, 0.22f), Ground = new Color(0.06f, 0.055f, 0.065f),
            Density = 0.0065f, Light = 0.45f,
        };
        show.Morning = new HomeShow.Weather
        {
            Mist = new Color(0.5f, 0.42f, 0.42f), Glow = new Color(1.35f, 0.82f, 0.5f), Sun = new Color(1f, 0.74f, 0.5f),
            Sky = new Color(0.55f, 0.54f, 0.62f), Equator = new Color(0.45f, 0.36f, 0.34f), Ground = new Color(0.14f, 0.12f, 0.11f),
            Density = 0.0085f, Light = 1.7f,
        };
        // It comes up in front of them, at the end of the road.
        show.Sun.transform.rotation = Quaternion.Euler(9f, 12f, 0f);
        show.Sun.shadows = LightShadows.None;
        show.Air.Height = 24f;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
        Sky("Home", new Color(0.07f, 0.1f, 0.22f), new Color(0.95f, 0.55f, 0.42f), new Color(0.16f, 0.14f, 0.22f));
    }

    // Fine trees beside the road, simple ones behind them, and nothing further away than the mist lets through.
    static string Forest(Vector3[] road, Vector3 host)
    {
        var random = new System.Random(31);
        float R(float a, float b) => Mathf.Lerp(a, b, (float)random.NextDouble());
        var kinds = new Dictionary<string, List<Vector4>>();
        void Plant(string kind, float x, float z, float size)
        {
            // From the gate to the first bends the view stays open, as in the film.
            bool isField = z < -36f && z > -140f && x > Mathf.Lerp(-22f, -72f, Mathf.InverseLerp(-140f, -80f, z)) && x < 16f;
            if (isField && kind != "Grass" && kind != "Fallen leaves" || H(x - host.x, z - host.z).magnitude < 2.5f) return;
            if (!kinds.TryGetValue(kind, out List<Vector4> spots)) kinds[kind] = spots = new List<Vector4>();
            spots.Add(new Vector4(x, Land.Height(x, z), z, size));
        }
        void Fill(float step, float near, float far, Action<float, float> plant)
        {
            for (float x = -150f; x < 130f; x += step)
                for (float z = -530f; z < 10f; z += step)
                {
                    float px = x + R(-0.45f, 0.45f) * step, pz = z + R(-0.45f, 0.45f) * step, away = Land.ToRoad(px, pz, out _);
                    if (away >= near && away < far && px * px + pz * pz > 60f * 60f) plant(px, pz);
                }
        }
        string[] full = { "Autumn orange", "Autumn yellow", "Autumn red", "Pine", "Dead tree" }, simple = { "Autumn orange far", "Autumn yellow far", "Autumn red far", "Pine far", "Pine far" };
        Fill(8f, 7.2f, 15f, (x, z) => Plant(full[random.Next(full.Length)], x, z, R(0.75f, 1.25f)));
        Fill(9f, 15f, 62f, (x, z) => Plant(simple[random.Next(simple.Length)], x, z, R(0.8f, 1.4f)));
        Fill(1.7f, 3.4f, 9f, (x, z) => { if (random.NextDouble() < 0.7) Plant("Grass", x, z, R(0.7f, 1.7f)); });
        Fill(2.6f, 3f, 11f, (x, z) => { if (random.NextDouble() < 0.6) Plant("Fallen leaves", x, z, R(0.8f, 1.5f)); });

        Transform forest = Group("Forest", null);
        long triangles = 0;
        foreach ((string kind, List<Vector4> spots) in kinds)
        {
            var scatter = Group(kind, forest).gameObject.AddComponent<Scatter>();
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{Model.Folder}/{kind} film.prefab");
            (scatter.Mesh, scatter.Material, scatter.Spots, scatter.Shadows) = (prefab.GetComponentInChildren<MeshFilter>().sharedMesh, Model.Clay(), spots.ToArray(), false);
            scatter.Sort();
            triangles += scatter.Mesh.GetIndexCount(0) / 3 * spots.Count;
        }
        return string.Join(", ", kinds.Select(k => $"{k.Value.Count} x {k.Key}")) + $", together {triangles:N0} triangles";
    }
}
