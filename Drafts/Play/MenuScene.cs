using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
using Object = UnityEngine.Object;
using Random = System.Random;

// The main menu: the signpost at the gate, with the castle behind it at dusk.
public static class MenuScene
{
    const string ScenePath = "Assets/Scenes/Menu.unity", Look = "Assets/Settings/Menu.asset", SkyPath = "Assets/Settings/Menu sky.mat";
    const float Turned = -13f, Lifted = 9f, FieldOfView = 50f, SignAway = 7f, SignTurn = -32f, HighestBoard = 2.46f;

    static readonly Paint Wood = Paint.Of("#6b4a2c", 0.12f).With(Pattern.Wood, "#2e1c10", 1f), Post = Paint.Of("#4a3220", 0.1f).With(Pattern.Wood, "#20130b", 1f), Iron = Castle.Iron, White = Paint.Of("#efe6d0", 0.15f), Pale = Paint.Of("#a08b70", 0.1f), Red = Paint.Of("#a02430", 0.15f),
        TitleGold = Paint.Of("#d9a03a", 0.55f, 0.35f, 0.25f), Feather = Paint.Of("#15151b", 0.45f), Beak = Paint.Of("#3a3630", 0.5f), Bead = Paint.Of("#d8c48a", 0.9f, 0f, 0.6f);

    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
    static Vector2 H(float x, float z) => new Vector2(x, z);

    public static string Build()
    {
        string sounds = Sounds();
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        AssetDatabase.DeleteAsset(Look);
        AssetDatabase.DeleteAsset(SkyPath);
        var sky = new Material(Shader.Find("All In/Sky"));
        AssetDatabase.CreateAsset(sky, SkyPath);
        var profile = ScriptableObject.CreateInstance<VolumeProfile>();
        AssetDatabase.CreateAsset(profile, Look);
        string report = Compose(sky, profile);
        foreach (VolumeComponent effect in profile.components) AssetDatabase.AddObjectToAsset(effect, profile);
        AssetDatabase.SaveAssets();
        EditorSceneManager.SaveScene(scene, ScenePath);
        // First in the build, the others keep their order.
        EditorBuildSettings.scenes = EditorBuildSettings.scenes.Where(s => s.path != ScenePath).Prepend(new EditorBuildSettingsScene(ScenePath, true)).ToArray();
        return $"{ScenePath}\n{report}\n{sounds}";
    }

    // Everything, in the scene that is active now.
    public static string Compose(Material sky, VolumeProfile profile)
    {
        Dusk(sky, profile);
        Put("Land", Vector3.zero);
        Transform castle = Put("Castle", Vector3.up * Land.Top);
        // The banner above the gate hangs where the title comes.
        Limb(castle, "Banners").gameObject.SetActive(false);
        Camera eye = Eye();
        string windows = Windows(castle, eye.transform.position, out MenuWindows house);
        Yard(castle);
        Name(castle);
        string forest = Forest(eye.transform.position);

        var menu = new GameObject("Menu").AddComponent<Menu>();
        Vector3 at = eye.transform.position + Quaternion.Euler(0f, SignTurn, 0f) * Vector3.forward * SignAway;
        Transform sign = new GameObject("Signpost").transform;
        sign.SetPositionAndRotation(V(at.x, Land.Height(at.x, at.z), at.z), Quaternion.Euler(0f, SignTurn + 6f, 0f));
        Signpost(sign);
        (menu.Eye, menu.Windows, menu.Highest) = (eye, house, V(0f, HighestBoard, -0.1f));
        menu.Gates = new[] { Limb(castle, "Gate L"), Limb(castle, "Gate R") };
        menu.Planks = Boards(sign);
        menu.Crow = Crow(sign);
        menu.Shine = Glow("Chosen light", sign, menu.Highest, 1.5f, 1.6f).transform;
        // Between the leaves of the gate, and then up to the steps.
        menu.Way = new[] { V(0f, Land.Top + 2f, -58f), V(0f, Land.Top + 2.3f, -31f) };
        menu.Door = V(0f, Land.Top + 5.5f, -13f);
        menu.Air = Sound("Air", menu.transform, "Menu air", true);
        menu.Gate = Sound("Gate", menu.transform, "Menu gate", false);
        menu.Crow.Voice = Sound("Caw", menu.Crow.transform, "Crow", false);
        menu.Black = Dark(menu.transform);
        return windows + "\n" + forest;
    }

    static GameObject Load(string name)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{Model.Folder}/{name} film.prefab");
        return prefab != null ? prefab : throw new InvalidOperationException("No model " + name);
    }

    static Transform Put(string name, Vector3 place, float turn = 0f, Transform parent = null, float size = 1f)
    {
        Transform item = ((GameObject)PrefabUtility.InstantiatePrefab(Load(name))).transform;
        item.SetParent(parent, false);
        item.localPosition = place;
        item.localRotation = Quaternion.Euler(0f, turn, 0f);
        item.localScale = Vector3.one * size;
        return item;
    }

    static Transform Limb(Transform root, string name) => root.GetComponentsInChildren<Transform>(true).First(t => t.name == name);

    // A mesh of this scene only.
    static Transform Part(string name, Transform parent, Vector3 place, Sculpt sculpt)
    {
        var part = new GameObject(name);
        part.transform.SetParent(parent, false);
        part.transform.localPosition = place;
        part.AddComponent<MeshFilter>().sharedMesh = sculpt.ToMesh(name);
        part.AddComponent<MeshRenderer>().sharedMaterial = Model.Clay();
        return part.transform;
    }

    static Light Glow(string name, Transform parent, Vector3 place, float range, float intensity)
    {
        var light = new GameObject(name).AddComponent<Light>();
        light.transform.SetParent(parent, false);
        light.transform.localPosition = place;
        (light.color, light.range, light.intensity) = (new Color(1f, 0.62f, 0.28f), range, intensity);
        return light;
    }

    // Later than in the film: the sun is almost gone, the windows win.
    static void Dusk(Material sky, VolumeProfile profile)
    {
        Light Far(string name, Quaternion turn, Color color, float intensity)
        {
            var light = new GameObject(name).AddComponent<Light>();
            light.type = LightType.Directional;
            light.transform.rotation = turn;
            (light.color, light.intensity) = (color, intensity);
            return light;
        }
        Light sun = Far("Sun", Quaternion.Euler(6f, 158f, 0f), new Color(1f, 0.5f, 0.28f), 1.5f);
        sun.shadows = LightShadows.Soft;
        Far("Sky light", Quaternion.Euler(38f, 18f, 0f), new Color(0.42f, 0.5f, 0.95f), 0.5f);
        var air = new GameObject("Mist").AddComponent<Air>();
        (air.Sun, air.Mist, air.Glow) = (sun, new Color(0.2f, 0.17f, 0.27f), new Color(1.15f, 0.48f, 0.24f));
        (air.Density, air.Floor, air.Height) = (0.0062f, Land.Top - 6f, 22f);
        air.Set();
        new GameObject("Falling leaves").AddComponent<Leaves>().Material = AssetDatabase.LoadAssetAtPath<Material>($"{Model.Folder}/Leaves.mat");

        sky.SetColor("_Zenith", new Color(0.025f, 0.04f, 0.13f));
        sky.SetColor("_CloudLight", new Color(0.85f, 0.34f, 0.27f));
        sky.SetColor("_CloudDark", new Color(0.09f, 0.075f, 0.15f));
        sky.SetFloat("_Clouds", 0.6f);
        RenderSettings.skybox = sky;
        RenderSettings.sun = sun;
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.31f, 0.31f, 0.47f);
        RenderSettings.ambientEquatorColor = new Color(0.22f, 0.16f, 0.2f);
        RenderSettings.ambientGroundColor = new Color(0.06f, 0.05f, 0.06f);

        profile.Add<Tonemapping>().mode.Override(TonemappingMode.ACES);
        var bloom = profile.Add<Bloom>();
        bloom.threshold.Override(1f);
        bloom.intensity.Override(0.7f);
        bloom.scatter.Override(0.7f);
        var color = profile.Add<ColorAdjustments>();
        color.postExposure.Override(0.45f);
        color.saturation.Override(4f);
        profile.Add<Vignette>().intensity.Override(0.3f);
        new GameObject("Look").AddComponent<UnityEngine.Rendering.Volume>().sharedProfile = profile;
    }

    static Camera Eye()
    {
        var eye = new GameObject("Eye") { tag = "MainCamera" }.AddComponent<Camera>();
        eye.transform.SetPositionAndRotation(V(0f, Land.Height(0f, -70f) + 2.3f, -70f), Quaternion.Euler(-Lifted, Turned, 0f));
        (eye.nearClipPlane, eye.farClipPlane, eye.fieldOfView) = (0.1f, 1200f, FieldOfView);
        eye.gameObject.AddComponent<AudioListener>();
        var data = eye.GetUniversalAdditionalCameraData();
        data.renderPostProcessing = true;
        (data.antialiasing, data.antialiasingQuality) = (AntialiasingMode.SubpixelMorphologicalAntiAliasing, AntialiasingQuality.High);
        return eye;
    }

    static void Yard(Transform castle)
    {
        Transform yard = new GameObject("Yard").transform;
        yard.SetParent(castle, false);
        foreach (float side in new[] { -1f, 1f })
        {
            Glow("Door lantern", yard, V(side * 3.9f, 6.6f, -15.4f), 16f, 26f);
            foreach (float z in new[] { -40f, -32f })
            {
                Put("Torch", V(side * 4.6f, 0f, z), 0f, yard);
                Glow("Torch light", yard, V(side * 4.6f, 2.5f, z), 9f, 10f);
            }
            for (int i = 0; i < 4; i++) Put("Pumpkin", V(side * (7.6f - i * 0.95f), i * 0.75f, -20.2f + i * 1.1f), 180f + side * -14f + i * 9f, yard, 1.25f - i * 0.16f);
            Put("Pumpkin", V(side * 4.9f, 0f, -47f), 180f + side * -14f, yard, 1.3f);
            Glow("Pumpkin light", yard, V(side * 4.7f, 0.8f, -48f), 6f, 6f);
        }
        Put("Old car cream", V(-12.5f, 0f, -30f), 24f, yard);
        Put("Dead tree", V(13f, -0.4f, -53f), 40f, yard, 1.2f);
        Put("Pedestal", V(9.9f, 0f, -21.5f), 0f, yard);
        Put("Gargoyle", V(9.9f, 1.95f, -21.5f), 192f, yard, 1.25f);
    }

    // The name of the game in forged letters on the stone above the gate.
    static void Name(Transform castle)
    {
        const float room = 6.6f, highest = 1.5f;
        float high = Mathf.Min(highest, room / Width(Menu.Title));
        var letters = new Sculpt();
        Write(letters, TitleGold, Menu.Title, V(-Width(Menu.Title) * high / 2f, -high / 2f, 0f), high, high * 0.062f);
        Part("Title", castle, V(0f, 8.95f, -45.02f), letters);
        foreach (float side in new[] { -1f, 1f }) Glow("Title light", castle, V(side * 2f, 7.6f, -46.6f), 5f, 7f);
    }

    static void Signpost(Transform sign)
    {
        var posts = new Sculpt();
        foreach (float side in new[] { -1f, 1f }) posts.Prism(Post, V(side * 1.32f, -0.6f, 0.07f), H(0.105f, 0.1f), V(side * 1.3f, 4.12f + side * 0.1f, 0.07f), H(0.085f, 0.085f));
        // Stones that keep it upright.
        foreach (float side in new[] { -1f, 1f })
            for (int i = 0; i < 5; i++) posts.Box(Paint.Of("#5f5862", 0.1f).Times(0.8f + i % 3 * 0.12f), V(side * 1.32f + Mathf.Sin(i * 1.26f) * 0.2f, 0.05f, 0.07f - Mathf.Cos(i * 1.26f) * 0.2f), V(0.13f, 0.1f, 0.11f), 0.05f, Quaternion.Euler(i * 11f, i * 47f, i * 9f), 3);
        Part("Posts", sign, Vector3.zero, posts);
        // The sign of the film, higher up.
        Put("Sign", V(0f, 1.78f, 0f), 0f, sign);
        // Its lamp hangs over the boards from the left.
        Put("Lantern", V(-2.45f, 0f, -0.75f), 0f, sign, 1.18f);
        Glow("Lantern light", sign, V(-1.35f, 2.9f, -1.5f), 7f, 6.5f);
        Glow("Low light", sign, V(0.7f, 1.3f, -2.4f), 5f, 1.4f);
        Put("Pumpkin", V(1.9f, 0f, 1.5f), 205f, sign, 0.9f);
        Glow("Pumpkin light", sign, V(1.75f, 0.5f, 0.9f), 3f, 2.5f);
    }

    static MenuPlank[] Boards(Transform sign)
    {
        const float high = 0.19f, front = -0.033f;
        var planks = new List<MenuPlank>();
        void Board(string words, Choice what, int page = 0, int chapter = 0, bool isLocked = false)
        {
            int seed = planks.Count;
            float half = 1.45f + seed * 7 % 3 * 0.03f, lean = (seed * 5 % 3 - 1) * 0.6f;
            Quaternion turn = Quaternion.Euler(0f, 0f, lean);
            Paint wood = Wood.Times(0.82f + seed * 3 % 4 * 0.09f);
            var s = new Sculpt();
            s.Box(wood, Vector3.zero, V(half, 0.155f, 0.035f), 0.014f, turn, 3);
            // Its end is an arrow to the gate.
            Vector3 end = turn * V(half - 0.01f, 0f, 0f);
            s.Prism(wood, end, H(0.15f, 0.033f), end + Vector3.up * 0.14f, H(0.03f, 0.03f), Quaternion.Euler(0f, 0f, lean - 90f));
            foreach (float x in new[] { -1.34f, 1.34f })
                foreach (float y in new[] { -0.08f, 0.08f }) s.Lathe(Iron, turn * V(x, y, front), Vector3.back, 10, H(0.019f, 0f), H(0.015f, 0.008f), H(0f, 0.012f));
            Write(s, isLocked ? Pale.Times(0.75f) : White, words, turn * V(-1.22f, -high / 2f, front), high, 0.0125f, lean);
            if (isLocked)
            {
                // A paper note, not hung very straight.
                Quaternion hang = Quaternion.Euler(0f, 0f, -7f);
                Vector3 note = V(1.17f, -0.02f, front - 0.012f);
                s.Box(Paint.Of("#e6dabb", 0.1f), note, V(0.24f, 0.11f, 0.004f), 0.003f, hang, 1);
                Write(s, Red, "SOON", note + hang * V(-Width("SOON") * 0.055f, -0.055f, -0.004f), 0.11f, 0.0075f, -7f);
            }
            Transform board = Part("Board " + words, sign, V(0f, HighestBoard - (seed - page * 5) * 0.4f, -0.1f), s);
            var peg = new Sculpt();
            peg.Tube(Iron, 0.011f, 8, V(-0.2f, -0.01f, 0.02f), V(0.13f, 0f, 0f));
            Transform perch = Part("Peg", board, V(half + 0.17f, 0.03f, 0f), peg);
            var box = board.gameObject.AddComponent<BoxCollider>();
            (box.center, box.size) = (V(0.05f, 0f, 0f), V(half * 2f + 0.25f, 0.38f, 0.1f));
            var plank = board.gameObject.AddComponent<MenuPlank>();
            (plank.What, plank.Page, plank.Chapter, plank.IsLocked, plank.Peg) = (what, page, chapter, isLocked, new GameObject("Perch").transform);
            plank.Peg.SetParent(perch, false);
            plank.Peg.localPosition = V(0.05f, 0.01f, 0f);
            planks.Add(plank);
        }
        Board("PLAY", Choice.Play);
        Board("WITH A FRIEND", Choice.Friend, isLocked: true);
        Board("CHAPTERS", Choice.Chapters);
        Board("SETTINGS", Choice.Settings);
        Board("QUIT", Choice.Quit);
        for (int i = 0; i < Chapters.All.Length; i++) Board(Chapters.All[i].name, Choice.Chapter, 1, i);
        Board("BACK", Choice.Back, 1);
        foreach (MenuPlank plank in planks) plank.gameObject.SetActive(plank.Page == 0);
        return planks.ToArray();
    }

    // Looks along z, stands on its own zero.
    static MenuCrow Crow(Transform sign)
    {
        Transform crow = new GameObject("Crow").transform;
        crow.SetParent(sign, false);
        crow.localPosition = V(1.72f, HighestBoard + 0.04f, -0.1f);
        crow.localRotation = Quaternion.Euler(0f, 78f, 0f);
        crow.localScale = Vector3.one * 1.15f;
        Vector3 back = V(0f, 0.075f, -0.13f), chest = V(0f, 0.17f, 0.075f);
        var body = new Sculpt();
        body.Lathe(Feather, back, chest - back, 18, H(0f, -0.02f), H(0.03f, 0f), H(0.055f, 0.05f), H(0.07f, 0.11f), H(0.068f, 0.16f), H(0.05f, 0.21f), H(0.025f, 0.24f), H(0f, 0.25f));
        for (int i = -2; i <= 2; i++) body.Box(Feather.Times(0.8f), back + V(i * 0.011f, -0.028f - Mathf.Abs(i) * 0.003f, -0.075f), V(0.013f, 0.004f, 0.1f), 0.003f, Quaternion.Euler(-22f, i * 4f, 0f), 1);
        foreach (float side in new[] { -1f, 1f })
        {
            body.Tube(Beak, 0.006f, 8, V(side * 0.026f, 0.08f, 0f), V(side * 0.028f, 0.004f, 0.008f));
            foreach (float toe in new[] { -28f, 0f, 28f, 180f }) body.Tube(Beak, 0.0045f, 6, V(side * 0.028f, 0.005f, 0.008f), V(side * 0.028f, 0.003f, 0.008f) + Quaternion.Euler(0f, toe, 0f) * V(0f, 0f, 0.035f));
        }
        Part("Body", crow, Vector3.zero, body);
        var head = new Sculpt();
        head.Lathe(Feather, V(0f, -0.03f, -0.025f), V(0f, 1f, 0.35f), 18, H(0.042f, 0f), H(0.05f, 0.03f), H(0.046f, 0.06f), H(0.03f, 0.085f), H(0f, 0.097f));
        head.Lathe(Beak, V(0f, 0.018f, 0.03f), V(0f, -0.12f, 1f), 12, H(0.021f, 0f), H(0.017f, 0.035f), H(0.007f, 0.07f), H(0f, 0.082f));
        foreach (float side in new[] { -1f, 1f }) head.Lathe(Bead, V(side * 0.036f, 0.028f, 0.02f), V(side, 0.1f, 0.35f), 12, H(0.0065f, 0f), H(0.005f, 0.004f), H(0f, 0.006f));
        var bird = crow.gameObject.AddComponent<MenuCrow>();
        bird.Head = Part("Head", crow, V(0f, 0.215f, 0.075f), head);
        Transform Wing(string name, float side)
        {
            // Folded: hangs along the body, its tip crosses the tail.
            var wing = new Sculpt();
            for (int i = 0; i < 6; i++)
            {
                float t = i / 5f, size = 0.026f - t * 0.006f;
                wing.Tube(Feather.Times(1.2f - t * 0.35f), new[] { V(-side * 0.012f, 0.012f - t * 0.055f, 0.02f - t * 0.01f), V(side * 0.004f, -0.012f - t * 0.05f, -0.06f), V(-side * 0.012f, -0.062f - t * 0.03f, -0.15f), V(-side * (0.045f - t * 0.01f), -0.105f - t * 0.012f, -0.225f + t * 0.06f) }, k => size * Mathf.Sqrt(Mathf.Clamp01(1.06f - k * k)), 10);
            }
            return Part(name, crow, V(side * 0.066f, 0.17f, 0.03f), wing);
        }
        (bird.WingL, bird.WingR) = (Wing("Wing L", -1f), Wing("Wing R", 1f));
        return bird;
    }

    // One lit pane of glass in the meshes of the castle, in the space of the world.
    class Pane
    {
        public readonly List<(Vector3 point, Vector3 normal)> Corners = new List<(Vector3, Vector3)>();
        public Bounds Bounds;
        // The way its largest side looks, and the middle of that side.
        public Vector3 Outward, Front;

        public void Measure()
        {
            Bounds = new Bounds(Corners[0].point, Vector3.zero);
            foreach ((Vector3 point, _) in Corners) Bounds.Encapsulate(point);
            var sides = new Dictionary<Vector3Int, float>();
            for (int i = 0; i < Corners.Count; i += 3)
            {
                Vector3Int side = Vector3Int.RoundToInt(Corners[i].normal * 20f);
                sides.TryGetValue(side, out float area);
                sides[side] = area + Vector3.Cross(Corners[i + 1].point - Corners[i].point, Corners[i + 2].point - Corners[i].point).magnitude;
            }
            // Front and back are as large; the back is inside the wall, away from us.
            Vector3 widest = sides.OrderByDescending(s => s.Value).Take(2).OrderBy(s => s.Key.z).First().Key;
            Outward = V(widest.x, 0f, widest.z).normalized;
            Front = Bounds.center + Outward * Corners.Max(c => Vector3.Dot(c.point - Bounds.center, Outward));
        }
    }

    static List<Pane> Panes(Transform castle)
    {
        var panes = new List<Pane>();
        foreach (MeshFilter part in castle.GetComponentsInChildren<MeshFilter>())
        {
            if (part.name == "Candle") continue;
            Mesh mesh = part.sharedMesh;
            var surfaces = new List<Vector4>();
            mesh.GetUVs(0, surfaces);
            Vector3[] points = mesh.vertices, normals = mesh.normals;
            int[] triangles = mesh.GetTriangles(0);
            // Corners at the same place belong together, whatever way they face.
            var places = new Dictionary<Vector3Int, int>();
            var above = new List<int>();
            int Root(int i)
            {
                while (above[i] != i) i = above[i];
                return i;
            }
            int Place(int corner)
            {
                Vector3Int key = Vector3Int.RoundToInt(points[corner] * 500f);
                if (places.TryGetValue(key, out int known)) return known;
                above.Add(above.Count);
                return places[key] = above.Count - 1;
            }
            var lit = new List<int>();
            for (int i = 0; i < triangles.Length; i += 3)
            {
                if (surfaces[triangles[i]].z < 2f) continue;
                lit.Add(i);
                int root = Root(Place(triangles[i]));
                above[Root(Place(triangles[i + 1]))] = root;
                above[Root(Place(triangles[i + 2]))] = root;
            }
            foreach (var group in lit.GroupBy(i => Root(Place(triangles[i]))))
            {
                var pane = new Pane();
                foreach (int i in group)
                    for (int k = 0; k < 3; k++) pane.Corners.Add((part.transform.TransformPoint(points[triangles[i + k]]), part.transform.TransformDirection(normals[triangles[i + k]])));
                pane.Measure();
                // Not the lanterns, the round window and the one above the door.
                if (pane.Bounds.size.y > 0.9f && pane.Bounds.size.y < 4.6f && pane.Bounds.size.x < 1.9f) panes.Add(pane);
            }
        }
        return panes;
    }

    static string Windows(Transform castle, Vector3 eye, out MenuWindows house)
    {
        List<Pane> panes = Panes(castle);
        // Only windows that can be seen from the signpost.
        var walls = new List<Collider>();
        foreach (MeshFilter part in castle.GetComponentsInChildren<MeshFilter>())
        {
            if (part.name == "Candle" || part.name.StartsWith("Gate")) continue;
            var wall = part.gameObject.AddComponent<MeshCollider>();
            wall.sharedMesh = part.sharedMesh;
            walls.Add(wall);
        }
        Physics.SyncTransforms();
        // Which share of it.
        float Seen(Pane pane)
        {
            int free = 0;
            foreach (float across in new[] { -0.2f, 0f, 0.2f })
                foreach (float up in new[] { -0.4f, -0.15f, 0.1f })
                {
                    Vector3 way = pane.Front + Vector3.Cross(Vector3.up, pane.Outward) * across + V(0f, up * pane.Bounds.size.y, 0f) + pane.Outward * 0.3f - eye;
                    if (!walls.Any(w => w.Raycast(new Ray(eye, way), out _, way.magnitude))) free++;
                }
            return free / 9f;
        }
        // On a screen of 16 to 9, right of the signpost.
        bool IsInPicture(Pane pane)
        {
            Vector3 way = Quaternion.Inverse(Quaternion.Euler(-Lifted, Turned, 0f)) * (pane.Front - eye);
            return way.z > 0f && way.x / way.z > -0.02f && way.x / way.z < 0.78f && Mathf.Abs(way.y / way.z) < 0.44f;
        }
        List<Pane> visible = panes.Where(p => IsInPicture(p) && Seen(p) > 0.3f).ToList();
        // He gets the largest that is completely free, looks at you and is not high up: nearer than you thought.
        Pane his = visible.Where(p => Seen(p) == 1f && Vector3.Dot(p.Outward, (eye - p.Front).normalized) > 0.75f && (p.Front.y - eye.y) / (p.Front - eye).magnitude < 0.25f).OrderByDescending(p => p.Bounds.size.y / (p.Front - eye).magnitude).FirstOrDefault();
        foreach (Collider wall in walls) Object.DestroyImmediate(wall);
        if (his == null) throw new InvalidOperationException($"No window for the host, {visible.Count} of {panes.Count} in sight.");

        house = new GameObject("Windows").AddComponent<MenuWindows>();
        Transform parent = house.transform;
        Renderer Cover(Pane pane)
        {
            var dark = new Sculpt();
            for (int i = 0; i < pane.Corners.Count; i += 3)
            {
                int first = dark.Count;
                for (int k = 0; k < 3; k++) dark.Add(pane.Bounds.center + (pane.Corners[i + k].point - pane.Bounds.center) * 1.07f, pane.Corners[i + k].normal, Castle.Unlit);
                dark.Triangle(first, first + 1, first + 2);
            }
            var cover = Part("Dark window", parent, Vector3.zero, dark).GetComponent<Renderer>();
            (cover.shadowCastingMode, cover.enabled) = (ShadowCastingMode.Off, false);
            return cover;
        }
        house.Covers = visible.Where(p => p != his).Select(Cover).ToArray();
        house.HostCover = Cover(his);
        house.Host = Host(parent, his);
        return $"{house.Covers.Length + 1} of {panes.Count} windows in sight, the host at {his.Front:F1}, {his.Bounds.size.x:F1} x {his.Bounds.size.y:F1} m";
    }

    // Black against the light, in his real size: shoulders, a thin neck, his cap. What is below the window is not there.
    static Renderer Host(Transform parent, Pane window)
    {
        const float thin = 0.01f;
        float high = window.Bounds.size.y * 0.8f;
        Paint black = Castle.Shadow;
        var s = new Sculpt();
        s.Prism(black, Vector3.zero, H(0.17f, thin), V(0f, high - 0.52f, 0f), H(0.215f, thin));
        s.Prism(black, V(0f, high - 0.52f, 0f), H(0.215f, thin), V(0f, high - 0.45f, 0f), H(0.05f, thin));
        s.Prism(black, V(0f, high - 0.47f, 0f), H(0.036f, thin), V(0f, high - 0.3f, 0f), H(0.036f, thin));
        s.Prism(black, V(0f, high - 0.35f, 0f), H(0.055f, thin), V(0f, high - 0.24f, 0f), H(0.1f, thin));
        s.Lathe(black, V(0f, high - 0.22f, 0f), Vector3.back, 20, H(0.105f, 0f), H(0f, thin));
        // It leans a little: he has his head on one side.
        s.Prism(black, V(0.015f, high - 0.14f, 0f), H(0.085f, thin), V(0.035f, high, 0f), H(0.07f, thin));
        Transform host = Part("Host at the window", parent, V(window.Front.x, window.Bounds.min.y, window.Front.z) + window.Outward * 0.05f, s);
        // Next to the bar in the middle of the window.
        host.position += Vector3.Cross(Vector3.up, window.Outward) * 0.11f;
        host.rotation = Quaternion.LookRotation(-window.Outward);
        var shape = host.GetComponent<Renderer>();
        (shape.shadowCastingMode, shape.enabled) = (ShadowCastingMode.Off, false);
        return shape;
    }

    static string Forest(Vector3 eye)
    {
        var random = new Random(8);
        float R(float a, float b) => Mathf.Lerp(a, b, (float)random.NextDouble());
        var kinds = new Dictionary<string, List<Vector4>>();
        void Plant(string kind, float x, float z, float size)
        {
            if (!kinds.TryGetValue(kind, out List<Vector4> spots)) kinds[kind] = spots = new List<Vector4>();
            spots.Add(new Vector4(x, Land.Height(x, z), z, size));
        }
        // Side: how many degrees from the middle of the picture.
        void Fill(float step, float near, float far, Action<float, float, float> plant)
        {
            for (float x = eye.x - far; x < eye.x + far; x += step)
                for (float z = eye.z - 8f; z < eye.z + far; z += step)
                {
                    float px = x + R(-0.45f, 0.45f) * step, pz = z + R(-0.45f, 0.45f) * step, away = H(px - eye.x, pz - eye.z).magnitude;
                    if (away >= near && away < far) plant(px, pz, Mathf.DeltaAngle(Turned, Mathf.Atan2(px - eye.x, pz - eye.z) * Mathf.Rad2Deg));
                }
        }
        string[] full = { "Autumn orange", "Autumn orange", "Autumn yellow", "Autumn red", "Pine" }, far = { "Autumn orange far", "Autumn orange far", "Autumn yellow far", "Autumn red far", "Pine far", "Pine far" };
        bool IsAtCastle(float x, float z, float room) => x * x + z * z < room * room;
        // Trees frame the picture on both sides; the view of the castle stays open.
        Fill(6.5f, 19f, 48f, (x, z, side) =>
        {
            if (IsAtCastle(x, z, 50f) || Land.ToRoad(x, z, out _) < 6f || side > -30f && side < 31f) return;
            Plant(random.NextDouble() < 0.18 ? "Dead tree" : full[random.Next(full.Length)], x, z, R(0.8f, 1.25f));
        });
        Fill(9.5f, 46f, 190f, (x, z, side) =>
        {
            if (IsAtCastle(x, z, 60f) || Mathf.Abs(side) > 62f || Land.ToRoad(x, z, out _) < 6f) return;
            Plant(far[random.Next(far.Length)], x, z, R(0.8f, 1.4f));
        });
        Fill(0.8f, 1.6f, 24f, (x, z, side) =>
        {
            if (Land.ToRoad(x, z, out _) < 3.2f) return;
            if (random.NextDouble() < 0.7) Plant("Grass", x, z, R(0.6f, 1.5f));
            if (random.NextDouble() < 0.5) Plant("Fallen leaves", x, z, R(0.8f, 1.5f));
        });
        for (int i = 0; i < 260; i++) Plant("Fallen leaves", R(-9f, 9f), R(-42f, -21f), R(0.8f, 1.6f));

        Transform forest = new GameObject("Forest").transform;
        long triangles = 0;
        foreach ((string kind, List<Vector4> spots) in kinds)
        {
            var scatter = new GameObject(kind).AddComponent<Scatter>();
            scatter.transform.SetParent(forest, false);
            (scatter.Mesh, scatter.Material, scatter.Spots) = (Load(kind).GetComponentInChildren<MeshFilter>().sharedMesh, Model.Clay(), spots.ToArray());
            scatter.Shadows = kind != "Grass" && kind != "Fallen leaves";
            scatter.Sort();
            triangles += scatter.Mesh.GetIndexCount(0) / 3 * spots.Count;
        }
        return string.Join(", ", kinds.Select(k => $"{k.Value.Count} x {k.Key}")) + $", together {triangles:N0} triangles";
    }

    static AudioSource Sound(string name, Transform parent, string clip, bool isLoop)
    {
        var source = new GameObject(name).AddComponent<AudioSource>();
        source.transform.SetParent(parent, false);
        source.clip = AssetDatabase.LoadAssetAtPath<AudioClip>($"Assets/Sounds/{clip}.wav");
        (source.loop, source.playOnAwake) = (isLoop, isLoop);
        return source;
    }

    static Image Dark(Transform parent)
    {
        var canvas = new GameObject("Screen").AddComponent<Canvas>();
        canvas.transform.SetParent(parent, false);
        (canvas.renderMode, canvas.sortingOrder) = (RenderMode.ScreenSpaceOverlay, 30);
        Image black = Arrival.Stretch(new GameObject("Black").AddComponent<Image>(), canvas.transform);
        (black.color, black.raycastTarget, black.enabled) = (Color.black, false, false);
        return black;
    }

    // Letters as strokes of a brush. Points are two digits, across 0 to 4 and up 0 to 6; ~ is a round stroke.
    static readonly Dictionary<char, string> Letters = new Dictionary<char, string>
    {
        ['A'] = "00 26 40;12 32", ['B'] = "00 06;~06 26 35 34 23 03;~03 23 42 41 20 00", ['C'] = "~45 36 16 04 02 10 30 41", ['D'] = "00 06;~06 26 44 42 20 00", ['E'] = "46 06 00 40;03 33", ['F'] = "46 06 00;03 33", ['G'] = "~45 36 16 04 02 10 30 41;40 43 23",
        ['H'] = "00 06;40 46;03 43", ['I'] = "00 06", ['J'] = "~36 33 32 20 10 01", ['K'] = "00 06;46 02;13 40", ['L'] = "06 00 40", ['M'] = "00 06 23 46 40", ['N'] = "00 06 40 46", ['O'] = "~26 36 44 42 30 10 02 04 16 26", ['P'] = "00 06;~06 26 35 34 23 03",
        ['Q'] = "~26 36 44 42 30 10 02 04 16 26;22 40", ['R'] = "00 06;~06 26 35 34 23 03;23 40", ['S'] = "~45 36 16 05 04 13 33 42 41 30 10 01", ['T'] = "06 46;26 20", ['U'] = "~06 04 02 10 30 42 44 46", ['V'] = "06 20 46", ['W'] = "06 10 24 30 46", ['X'] = "00 46;06 40", ['Y'] = "06 23 46;23 20", ['Z'] = "06 46 00 40",
    };
    const float Gap = 1.5f, Space = 1.1f;

    static float Broad(char letter) => letter == ' ' ? Space : Letters[letter].Where(char.IsDigit).Where((_, i) => i % 2 == 0).Max(d => d - '0');

    // Of a text that is one metre high.
    static float Width(string text) => (text.Sum(c => Broad(c) + Gap) - Gap) / 6f;

    static void Write(Sculpt s, Paint paint, string text, Vector3 corner, float high, float thick, float lean = 0f)
    {
        float dot = high / 6f, at = 0f;
        Quaternion turn = Quaternion.Euler(0f, 0f, lean);
        foreach (char letter in text)
        {
            foreach (string stroke in letter == ' ' ? new string[0] : Letters[letter].Split(';'))
            {
                Vector3[] path = stroke.TrimStart('~').Split(' ').Select(p => corner + turn * V((at + p[0] - '0') * dot, (p[1] - '0') * dot, 0f)).ToArray();
                if (stroke[0] == '~') s.Tube(paint, Round(path), _ => thick, 8);
                else for (int i = 0; i < path.Length - 1; i++) s.Tube(paint, thick, 8, path[i], path[i + 1]);
            }
            at += Broad(letter) + Gap;
        }
    }

    static List<Vector3> Round(Vector3[] path)
    {
        var fine = new List<Vector3>();
        int last = path.Length - 1;
        bool isClosed = path[0] == path[last];
        Vector3 At(int i) => path[isClosed ? (i + last) % last : Mathf.Clamp(i, 0, last)];
        for (int i = 0; i < last; i++)
            for (int k = 0; k < 6; k++)
            {
                Vector3 a = At(i - 1), b = At(i), c = At(i + 1), d = At(i + 2);
                float t = k / 6f;
                fine.Add(0.5f * (2f * b + (c - a) * t + (2f * a - 5f * b + 4f * c - d) * t * t + (3f * b - a - 3f * c + d) * t * t * t));
            }
        fine.Add(path[last]);
        return fine;
    }

    // Wind, and a music box that has been wound up too often.
    static string Sounds()
    {
        const float length = 48f, seam = 3f;
        var air = new Track(length);
        // What runs past the end is heard again at the start, so the loop has no seam.
        void Add(float at, float[] sound, float volume, float side)
        {
            air.Add(at, sound, volume, side);
            air.Add(at - length, sound, volume, side);
        }
        foreach (float side in new[] { -0.7f, 0.7f })
        {
            var wind = new float[(int)((length + seam) * Track.Rate)];
            Filter deep = new Filter(), whistle = new Filter();
            for (int i = 0; i < wind.Length; i++)
            {
                float t = i / (float)Track.Rate, gust = Mathf.PerlinNoise(t * 0.17f, side * 9f + 20f), noise = Instruments.R(-1f, 1f);
                deep.Pass(noise, 130f + gust * 260f, 0.8f);
                whistle.Pass(noise, 520f + gust * 420f, 14f);
                wind[i] = (deep.Low * (0.3f + gust) + whistle.Band * 0.05f * gust * gust) * Mathf.Sqrt(Mathf.Clamp01(t / seam) * Mathf.Clamp01((length + seam - t) / seam));
            }
            Add(0f, wind, 0.8f, side);
        }
        (float beat, int note)[] tune = { (0f, 81), (1f, 84), (2f, 88), (3.5f, 87), (6f, 81), (7f, 84), (8f, 86), (9.6f, 80), (13f, 77), (14f, 81), (15f, 84), (16.7f, 83), (20f, 76), (21.3f, 80), (23f, 69) };
        foreach ((float beat, int note) in tune) Add(5f + beat * 0.92f, Instruments.Tooth(note, note == 87 || note == 80 ? 0.988f : 1f), 0.09f, (note % 5 - 2) * 0.15f);
        Add(37f, Instruments.Caw(), 0.05f, 0.7f);
        Add(37.6f, Instruments.Caw(), 0.04f, 0.75f);
        Level(air, 0.35f);
        Save("Menu air", air, AudioClipLoadType.Streaming);

        var gate = new Track(4.2f);
        gate.Add(0f, Instruments.GateSwing(3.4f), 1f);
        gate.Mix(gate.Echo(1.4f), _ => 0.25f);
        Level(gate, 0.5f);
        Save("Menu gate", gate, AudioClipLoadType.DecompressOnLoad);

        var crow = new Track(0.9f);
        crow.Add(0f, Instruments.Caw(), 1f);
        crow.Add(0.34f, Instruments.Caw(), 0.8f);
        Level(crow, 0.3f);
        Save("Crow", crow, AudioClipLoadType.DecompressOnLoad);
        return "Menu air, Menu gate, Crow";
    }

    static void Level(Track track, float peak)
    {
        float size = peak / Mathf.Max(track.Left.Max(Mathf.Abs), track.Right.Max(Mathf.Abs));
        for (int i = 0; i < track.Length; i++) (track.Left[i], track.Right[i]) = (track.Left[i] * size, track.Right[i] * size);
    }

    static void Save(string name, Track track, AudioClipLoadType loadType)
    {
        string path = $"Assets/Sounds/{name}.wav";
        track.Save(path);
        AssetDatabase.ImportAsset(path);
        var importer = (AudioImporter)AssetImporter.GetAtPath(path);
        AudioImporterSampleSettings sample = importer.defaultSampleSettings;
        (sample.loadType, sample.compressionFormat, sample.quality) = (loadType, AudioCompressionFormat.Vorbis, 0.7f);
        importer.defaultSampleSettings = sample;
        importer.SaveAndReimport();
    }
}
