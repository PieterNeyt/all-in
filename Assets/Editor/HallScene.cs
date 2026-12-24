using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.Video;
using Object = UnityEngine.Object;

// The hall behind the front door. The opening shows the same hall through the open doors.
public static partial class HallScene
{
    const string ScenePath = "Assets/Scenes/Hall.unity", StartPath = "Assets/Scenes/Start.unity", Look = "Assets/Settings/Hall.asset", Mirror = "Assets/Settings/Hall mirror.exr", BouncePath = "Assets/Settings/Hall bounce.asset", FilmPath = "Assets/Film/Opening.mp4";
    static AudioClip Clip(string name) => AssetDatabase.LoadAssetAtPath<AudioClip>($"Assets/Sounds/{name}.wav");

    static AudioSource Sound(string name, Transform parent, Vector3 place, string clip, float volume, bool isEverywhere = false)
    {
        var source = new GameObject(name).AddComponent<AudioSource>();
        source.transform.SetParent(parent, false);
        source.transform.localPosition = place;
        source.clip = clip == null ? null : Clip(clip);
        source.volume = volume;
        source.playOnAwake = false;
        source.spatialBlend = isEverywhere ? 0f : 1f;
        source.dopplerLevel = 0f;
        source.minDistance = 2f;
        source.maxDistance = 40f;
        return source;
    }

    public static async Task<string> Build()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var root = new GameObject("Hall").transform;
        Transform shell = Furnish(root, false);
        foreach (Renderer part in root.GetComponentsInChildren<Renderer>()) part.gameObject.isStatic = !IsLoose(part.transform);
        Collide(root, shell);
        Darkness(Look);

        var probe = new GameObject("Mirror").AddComponent<ReflectionProbe>();
        probe.transform.position = V(0f, 2.4f, 7f);
        (probe.size, probe.center) = (V(26f, 14f, 27f), V(0f, 4.6f, 6.5f));
        (probe.boxProjection, probe.resolution, probe.hdr) = (true, 256, true);
        (probe.clearFlags, probe.backgroundColor) = (ReflectionProbeClearFlags.SolidColor, Color.black);

        var hallRoom = root.gameObject.AddComponent<Room>();
        (hallRoom.Name, hallRoom.Ports, hallRoom.Things, hallRoom.Lamps) = ("Hall", Hall.Plan.Ports.Select(p => new Room.Port { Name = p.Name, At = Port(root, p) }).ToArray(), root, root.GetComponentsInChildren<Light>());
        hallRoom.Bounds = new Bounds(V(0f, 7f, 13.5f), V(27f, 14.4f, 28f));

        Player player = Me();
        Camera view = player.Eye.GetComponent<Camera>();
        Transform guests = new GameObject("Friends").transform;
        var company = new[]
        {
            NpcSetup.Add(Friend(guests, "3 The tiny tourist", V(-1f, 0f, 5.6f), -14f), Speaker.Tourist, 2),
            NpcSetup.Add(Friend(guests, "4 The gym bro", V(2.2f, 0f, 4.7f), -38f), Speaker.Bro, 3),
        };
        GameObject figure = Still(Friend(guests, "The Host", V(-6.9f, Upstairs, 23.3f), 163f), Speaker.Host);
        figure.name = "Figure";

        Light[] lamps = root.GetComponentsInChildren<Light>();
        foreach (Transform candles in All(root, n => n == "Candle cluster" || n == "Chandelier" || n == "Fireplace"))
        {
            Transform[] flames = All(candles, n => n == "Candle");
            if (flames.Length == 0) continue;
            var flicker = candles.gameObject.AddComponent<Flicker>();
            (flicker.Flames, flicker.Lamp) = (flames, lamps.OrderBy(l => (l.transform.position - candles.position).sqrMagnitude).First());
        }

        foreach (Transform tube in All(root, n => n == "Tube"))
            tube.gameObject.AddComponent<Glass>().Lamp = lamps.OrderBy(l => (l.transform.position - tube.position).sqrMagnitude).First();

        Transform clock = All(root, n => n == "Great clock")[0];
        var midnight = clock.gameObject.AddComponent<Midnight>();
        Transform In(string name) => All(clock, n => n == name)[0];
        (midnight.Turn, midnight.HourHand, midnight.MinuteHand, midnight.Pupils, midnight.Jaw) = (In("Turn"), In("Hour hand"), In("Minute hand"), In("Pupils"), In("Jaw"));
        midnight.Lamps = lamps.Where(l => l.name != "Great clock light" && l.name != "Dining light" && l.name != "Stair light" && !l.name.StartsWith("Moon")).ToArray();
        midnight.FaceLight = lamps.First(l => l.name == "Great clock light");
        midnight.Viewers.Add(view);
        midnight.Voice = Sound("Great clock voice", clock, V(0f, 0f, 2f), null, 1f);
        midnight.Voice.spatialBlend = 0.6f;
        (midnight.Strike, midnight.Gears, midnight.Laugh) = (Clip("Clock strike"), Clip("Clock gears"), Clip("Clock laugh"));

        AudioSource tick = Sound("Tick", root, V(12.4f, 1.6f, 14.6f), "Hall clock", 0.8f);
        (tick.loop, tick.playOnAwake) = (true, true);

        Transform dining = All(root, n => n == DiningDoors.Name)[0];
        var doors = dining.gameObject.AddComponent<DiningDoors>();
        Transform Of(string name) => All(dining, n => n == name)[0];
        doors.Lamps = lamps.Where(l => l.name == "Dining light").ToArray();
        (doors.Waiting, doors.Served) = (Of("Light waiting").gameObject, Of("Light served").gameObject);
        (doors.Gap, doors.Seam, doors.Leaf) = (Of("Gap").gameObject, Of("Seam").gameObject, Of("Leaf L"));
        doors.Feet = All(dining, n => n == "Feet");
        doors.Murmur = Sound("Murmur", dining, V(0f, 1.2f, 0.1f), "Dinner murmur", 0.8f);
        (doors.Murmur.loop, doors.Murmur.playOnAwake) = (true, true);

        Transform bell = All(root, n => n == "Desk bell")[0];
        Solid(bell, 0.03f);
        var ring = bell.gameObject.AddComponent<Bell>();
        ring.Button = All(bell, n => n == "Button")[0];
        ring.Sound = Sound("Ring", bell, Vector3.zero, "Bell", 0.8f);

        var unease = root.gameObject.AddComponent<Unease>();
        unease.Viewers.Add(view);
        unease.Eyes = All(root, n => n == "Eyes");
        unease.Figure = figure;
        unease.Turners = All(root, n => n == "Armchair");
        unease.Clock = All(root, n => n == "Grandfather clock")[0];
        unease.HourHand = All(unease.Clock, n => n == "Hour hand")[0];
        unease.MinuteHand = All(unease.Clock, n => n == "Minute hand")[0];
        unease.Voice = Sound("Creak", root, Vector3.zero, null, 1f);
        unease.Creaks = Enumerable.Range(1, 3).Select(i => Clip($"Real/Old floor creaks {i}")).ToArray();

        (Canvas canvas, Image black) = Words(player, out Text keys);
        Partner partner = PlaySetup.AddPartner(player, V(-1.2f, 0f, 1.6f), 12f);
        var arrive = canvas.gameObject.AddComponent<Arrive>();
        (arrive.Player, arrive.Black, arrive.Keys) = (player, black, keys);
        new GameObject("Pause").AddComponent<Pause>();
        arrive.Door = Sound("Slam", root, V(0f, 1.6f, 0.2f), "Hall door", 1f);

        EditorSceneManager.SaveScene(scene, ScenePath);
        await Bounce(scene, root);
        probe.mode = ReflectionProbeMode.Custom;
        if (!Lightmapping.BakeReflectionProbe(probe, Mirror)) throw new InvalidOperationException("The mirror could not be made.");
        AssetDatabase.ImportAsset(Mirror);
        probe.customBakedTexture = AssetDatabase.LoadAssetAtPath<Texture>(Mirror);

        // The rooms carry their own light, so they come after that of the hall.
        StorySetup.Way way = StorySetup.AddWay(hallRoom, partner.View.transform);
        Gait host = StorySetup.AddHost();
        foreach (OwnBody body in partner.Chain.Bodies) StorySetup.AddVoice(body.Gait, body.Player.Who);
        Story story = StorySetup.AddStory(way, partner, host, canvas.transform, new[] { tick });
        arrive.Story = story;
        BookSetup.Add();
        MixerSetup.Add();
        CarrySetup.Add();
        // Above everything else: the dark of the beginning.
        black.transform.SetAsLastSibling();
        NetStage net = NetSetup.AddStage(partner, way.Doors, company.Select(f => (f.View.Gait, (Behaviour)f)).ToArray(), story);
        net.Cast = NpcSetup.AddCast(company, partner, host.transform, way.Rooms, way.Doors, midnight.Voice, 11);
        BitsSetup.Add();
        ScareSetup.Add(way, net, company, unease);
        CheapShadows.Scene(scene);
        var shadows = way.Castle.gameObject.AddComponent<LampShadows>();
        (shadows.Rooms, shadows.Viewer) = (way.Rooms, partner.View.transform);
        AlbumSetup.Add();
        EditorSceneManager.SaveScene(scene, ScenePath);
        return $"{root.GetComponentsInChildren<Renderer>().Length} parts, {root.GetComponentsInChildren<Light>().Length} lights, {root.GetComponentsInChildren<Collider>().Length} colliders, {unease.Eyes.Length} portraits";
    }

    // Light that comes back from walls and floor. Without it every lamp stops at the first thing it hits.
    static async Task Bounce(Scene scene, Transform root)
    {
        foreach (Light light in root.GetComponentsInChildren<Light>()) light.lightmapBakeType = LightmapBakeType.Mixed;
        foreach (MeshRenderer part in root.GetComponentsInChildren<MeshRenderer>())
        {
            if (!part.gameObject.isStatic) continue;
            // Things of the rooms were not made for the bake, which stops at them ("AddGeometry failed").
            bool isOfRoom = part.GetComponent<MeshFilter>().sharedMesh.uv2.Length == 0;
            GameObjectUtility.SetStaticEditorFlags(part.gameObject, isOfRoom ? (StaticEditorFlags)~0 & ~StaticEditorFlags.ContributeGI : (StaticEditorFlags)~0);
            if (isOfRoom) continue;
            part.receiveGI = ReceiveGI.LightProbes;
        }
        var volume = new GameObject("Bounced light").AddComponent<ProbeVolume>();
        volume.mode = ProbeVolume.Mode.Local;
        volume.transform.position = V(0f, 7f, 13.5f);
        volume.size = V(28f, 16f, 30f);
        volume.fillEmptySpaces = true;

#pragma warning disable 618
        // On the processor, however slow: on the graphics chip this froze the whole computer.
        const LightingSettings.Lightmapper processor = LightingSettings.Lightmapper.ProgressiveCPU;
#pragma warning restore 618
        Lightmapping.lightingSettings = new LightingSettings
        {
            name = "Hall", lightmapper = processor, directSampleCount = 16, indirectSampleCount = 128, environmentSampleCount = 16, lightProbeSampleCountMultiplier = 1f, bakedGI = true, realtimeGI = false, mixedBakeMode = MixedLightingMode.IndirectOnly, maxBounces = 4, indirectScale = 1.3f, ao = false,
        };
        AssetDatabase.DeleteAsset(BouncePath);
        var set = ScriptableObject.CreateInstance<ProbeVolumeBakingSet>();
        AssetDatabase.CreateAsset(set, BouncePath);
        (set.minDistanceBetweenProbes, set.simplificationLevels) = (1.2f, 2);
        if (!set.TryAddScene(AssetDatabase.AssetPathToGUID(ScenePath))) throw new InvalidOperationException("The hall is already in another set.");
        ProbeReferenceVolume.instance.SetActiveBakingSet(set);
        EditorSceneManager.SaveScene(scene, ScenePath);
        if (!AdaptiveProbeVolumes.BakeAsync()) throw new InvalidOperationException("The bounced light did not start.");
        while (AdaptiveProbeVolumes.isRunning) await Task.Yield();
        if (!set.HasBakedData()) throw new InvalidOperationException("No bounced light came out.");
    }

    static bool IsLoose(Transform part)
    {
        for (Transform t = part; t != null; t = t.parent)
            if (t.name == "Armchair" || t.name == "Chandelier" || t.name == "Candle" || t.name == "Turn" || t.name == "Spider" || t.name == "Eyes" || t.name == "Hour hand" || t.name == "Minute hand" || t.name == "Pendulum" || t.name.StartsWith("Leaf ") || t.name == "Button") return true;
        return false;
    }

    static Transform Port(Transform root, RoomPlan.Port port)
    {
        Transform at = new GameObject(port.Name).transform;
        at.SetParent(root, false);
        at.SetLocalPositionAndRotation(port.At, Quaternion.Euler(0f, port.Turn, 0f));
        return at;
    }

    static void Shut(BoxCollider door, string answer)
    {
        var shut = door.gameObject.AddComponent<ShutDoor>();
        shut.Answer = answer;
        shut.Sound = Sound("Rattle", door.transform, Vector3.zero, "Creak 2", 0.7f);
    }

    public static void Darkness(string look)
    {
        // Almost nothing: it only keeps the corners from being pure black.
        var night = new GameObject("Night").AddComponent<Light>();
        night.type = LightType.Directional;
        night.transform.rotation = Quaternion.Euler(60f, 200f, 0f);
        (night.color, night.intensity) = (new Color(0.4f, 0.5f, 0.8f), 0.02f);
        var air = new GameObject("Dust").AddComponent<Air>();
        (air.Sun, air.Mist, air.Glow) = (night, new Color(0.012f, 0.01f, 0.012f), new Color(0.012f, 0.01f, 0.012f));
        (air.Density, air.Floor, air.Height, air.Indoors) = (0.012f, 0f, 14f, true);
        air.Set();
        RenderSettings.skybox = null;
        RenderSettings.sun = night;
        // Without this the sky of the last scene is still mirrored in the floor.
        RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
        RenderSettings.customReflectionTexture = null;
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.05f, 0.054f, 0.07f);
        RenderSettings.ambientEquatorColor = new Color(0.055f, 0.057f, 0.068f);
        RenderSettings.ambientGroundColor = new Color(0.045f, 0.042f, 0.045f);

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
        bloom.intensity.Override(0.35f);
        bloom.scatter.Override(0.7f);
        var color = Effect<ColorAdjustments>();
        color.postExposure.Override(0.7f);
        color.saturation.Override(-18f);
        Effect<Vignette>().intensity.Override(0.4f);
        new GameObject("Look").AddComponent<UnityEngine.Rendering.Volume>().sharedProfile = profile;
    }

    public static Player Me()
    {
        var player = new GameObject("Player").AddComponent<Player>();
        Camera eye = Eye(player.transform);
        eye.transform.localPosition = Vector3.up * player.EyeHeight;
        player.transform.position = V(0f, 0f, 1.1f);
        player.Eye = eye.transform;
        return player;
    }

    static Camera Eye(Transform parent)
    {
        var eye = new GameObject("Eye") { tag = "MainCamera" }.AddComponent<Camera>();
        eye.transform.SetParent(parent, false);
        (eye.nearClipPlane, eye.farClipPlane, eye.fieldOfView) = (0.05f, 60f, 68f);
        (eye.clearFlags, eye.backgroundColor) = (CameraClearFlags.SolidColor, Color.black);
        eye.gameObject.AddComponent<AudioListener>();
        var data = eye.GetUniversalAdditionalCameraData();
        data.renderPostProcessing = true;
        // Thin things like webs and railings shimmer without it.
        (data.antialiasing, data.antialiasingQuality) = (AntialiasingMode.TemporalAntiAliasing, AntialiasingQuality.High);
        // As strong as FSR does it, for when that is off (AutoQuality).
        data.taaSettings.contrastAdaptiveSharpening = 0.92f;
        return eye;
    }

    public static GameObject Friend(Transform parent, string name, Vector3 place, float turn)
    {
        var friend = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>($"{Model.Folder}/{name}.prefab"));
        friend.transform.SetParent(parent, false);
        friend.transform.SetLocalPositionAndRotation(place, Quaternion.Euler(0f, turn, 0f));
        return friend;
    }

    // Stands there and does nothing.
    static GameObject Still(GameObject friend, Speaker who)
    {
        (Vector3 place, Quaternion heading) = (friend.transform.position, friend.transform.rotation);
        var walker = friend.AddComponent<Walker>();
        walker.Find(who, Walker.Hold.Side);
        walker.Stand(place, heading, place + heading * V(walker.Apart(0), 0f, 0.03f), place + heading * V(walker.Apart(1), 0f, -0.03f), Quaternion.identity);
        for (int i = 0; i < 2; i++) walker.Hand(i, walker.Hanging(i));
        Object.DestroyImmediate(walker);
        var body = friend.AddComponent<CapsuleCollider>();
        (body.center, body.height, body.radius) = (Vector3.up * 0.85f, 1.7f, 0.28f);
        return friend;
    }

    static Canvas Paper(string name)
    {
        var canvas = new GameObject(name).AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvas.gameObject.AddComponent<CanvasScaler>();
        (scaler.uiScaleMode, scaler.referenceResolution, scaler.matchWidthOrHeight) = (CanvasScaler.ScaleMode.ScaleWithScreenSize, new Vector2(1280f, 720f), 1f);
        return canvas;
    }

    public static (Canvas, Image) Words(Player player, out Text keys)
    {
        Canvas canvas = Paper("Screen");
        var dot = new GameObject("Dot").AddComponent<Image>();
        Arrival.Lay(dot.rectTransform, canvas.transform, Vector2.zero, new Vector2(3f, 3f));
        dot.color = new Color(1f, 1f, 1f, 0.35f);
        player.Hint = Arrival.Letters("Hint", canvas.transform, 24, new Vector2(0f, -70f), new Vector2(600f, 40f));
        player.Hint.text = "";
        keys = Arrival.Letters("Keys", canvas.transform, 22, new Vector2(0f, 318f), new Vector2(900f, 40f));
        keys.text = "";
        Image black = Arrival.Stretch(new GameObject("Black").AddComponent<Image>(), canvas.transform);
        black.color = Color.black;
        // Otherwise the hall cannot be seen in the editor.
        black.enabled = false;
        return (canvas, black);
    }

    // The film first, then the hall.
    public static string Start()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        Eye(null);
        Canvas canvas = Paper("Screen");
        var film = canvas.gameObject.AddComponent<VideoPlayer>();
        film.clip = AssetDatabase.LoadAssetAtPath<VideoClip>(FilmPath);
        if (film.clip == null) throw new InvalidOperationException("No film at " + FilmPath);
        film.playOnAwake = false;
        var screen = new GameObject("Film").AddComponent<RawImage>();
        screen.transform.SetParent(canvas.transform, false);
        var fit = screen.gameObject.AddComponent<AspectRatioFitter>();
        (fit.aspectMode, fit.aspectRatio) = (AspectRatioFitter.AspectMode.FitInParent, film.clip.width / (float)film.clip.height);
        Text hint = Arrival.Letters("Skip", canvas.transform, 20, new Vector2(500f, -320f), new Vector2(240f, 30f));
        hint.text = "Hold SPACE to skip";
        var bar = new GameObject("Skip bar").AddComponent<Image>();
        Arrival.Lay(bar.rectTransform, canvas.transform, new Vector2(500f, -340f), new Vector2(170f, 3f));
        bar.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
        (bar.type, bar.fillMethod, bar.fillAmount) = (Image.Type.Filled, Image.FillMethod.Horizontal, 0f);
        var intro = canvas.gameObject.AddComponent<Intro>();
        (intro.Film, intro.Screen, intro.SkipHint, intro.SkipBar) = (film, screen, hint, bar);
        EditorSceneManager.SaveScene(scene, StartPath);
        EditorBuildSettings.scenes = new[] { "Assets/Scenes/Menu.unity", StartPath, ScenePath }.Select(p => new EditorBuildSettingsScene(p, true)).Concat(EditorBuildSettings.scenes.Where(s => s.path == "Assets/Scenes/Night.unity")).ToArray();
        return "ready";
    }
}
