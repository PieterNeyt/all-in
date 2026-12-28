using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

// Editor: makes the scene of the nights from the finished hall and the rooms. Again after every HallScene.Build and every RoomMaker.Make.
public static class NightSetup
{
    const string HallPath = "Assets/Scenes/Hall.unity", ScenePath = "Assets/Scenes/Night.unity", LightPath = "Assets/Rooms/Night hall light.asset", DarkPath = "Assets/Rooms/Night dark.asset";
    const float DoorTime = 0.5f, HoleWide = 3f, HoleHigh = 3.8f;
    static readonly string[] Kept = { "Hall", "Night", "Dust", "Look", "Mirror", "Pause" };
    // By number, see NightRing.
    static readonly string[] RoomNames = { null, "Bedroom", "Arched corridor", "Library", "Shrinking corridor", "BathHouse", "Chair room", null, "Clock room", "Portrait gallery", "Crypt", "Drug room", "Dining hall", "Witch room" };
    // Bounced light of the rooms: how much stronger than worked out, and the least light. Tried out with Drafts/Round11/bright/Check.
    static readonly (int room, float gain, float least)[] Bounced = { (NightRing.Bedroom, 1f, 0.2f), (2, 7f, 0.6f), (3, 8f, 0.7f), (NightRing.Shrinking, 1.5f, 0.35f), (5, 8f, 0.85f), (6, 6f, 0.85f), (NightRing.Clock, 4f, 0.35f), (9, 8f, 0.6f), (NightRing.Crypt, 8f, 0.9f), (NightRing.Drug, 8f, 0.9f), (NightRing.Ritual, 7f, 0.75f), (NightRing.Dining, 8f, 1f) };
    static readonly Color Moonlight = new Color(1f, 1.1f, 1.3f);
    // Before the foot of the bed, with the eyes on the door.
    static readonly Vector3[] Starts = { new Vector3(-1.35f, 0f, 0.4f), new Vector3(-0.45f, 0f, 0.4f), new Vector3(0.45f, 0f, 0.4f), new Vector3(1.35f, 0f, 0.4f) };

    [MenuItem("Hotel/Night/Scene")]
    public static string Build()
    {
        // Over the old one, so that the scene keeps its number.
        var scene = EditorSceneManager.OpenScene(HallPath, OpenSceneMode.Single);
        if (!EditorSceneManager.SaveScene(scene, ScenePath)) throw new IOException($"Could not save {ScenePath}.");
        GameObject[] roots = scene.GetRootGameObjects();
        foreach (string name in Kept) if (!roots.Any(r => r.name == name)) throw new InvalidOperationException($"The hall has no {name} any more.");
        GameObject Root(string name) => roots.First(r => r != null && r.name == name);
        Transform hall = Root("Hall").transform;
        // Those leaves belong to the hall again.
        foreach (Transform leaf in Root("Door upstairs").GetComponent<Door>().Leaves) leaf.SetParent(CastleSetup.Named(hall, "Upper door R"), true);
        foreach (GameObject root in roots.Where(r => !Kept.Contains(r.name))) Object.DestroyImmediate(root);
        Root("Mirror").transform.SetParent(hall, true);
        CastleSetup.PrepareHall(hall, LightPath);
        // Only here it leads somewhere.
        Object.DestroyImmediate(CastleSetup.Named(hall.Find("Blocks"), Hall.LowDoor).gameObject);
        // There is no dinner behind them.
        var dining = hall.GetComponentInChildren<DiningDoors>(true);
        dining.Murmur.mute = true;
        foreach (Transform foot in dining.Feet) foot.gameObject.SetActive(false);

        // With every sound there is now.
        MixerSetup.Add();

        Room[] rooms = Array.ConvertAll(RoomNames, name => name == null ? null : CastleSetup.Load(name));
        rooms[NightRing.Hall] = hall.GetComponent<Room>();
        foreach ((int room, float gain, float least) in Bounced)
        {
            var light = rooms[room].GetComponent<RoomLight>();
            (light.Gain, light.Least) = (gain, Moonlight * least);
        }

        var house = new GameObject("Castle").AddComponent<House>();
        (house.Rooms, house.Line) = (rooms, house.gameObject.AddComponent<HouseDoors>());
        Mesh dark = Dark();
        HalfDoors.Begin();
        house.Doors = Enumerable.Range(0, rooms.Length).Where(i => rooms[i] != null).SelectMany(i => Enumerable.Range(0, NightRing.Ports(i)).Select(port => NewDoor(rooms[i], i, port, dark))).ToArray();

        house.Air = Root("Dust").GetComponent<Air>();
        house.Unease = hall.GetComponent<Unease>();
        house.Mirror = hall.GetComponentInChildren<ReflectionProbe>(true);
        // Only the bedroom stands in its place; the others would stand in it.
        for (int i = 0; i < rooms.Length; i++) if (rooms[i] != null && i != NightRing.Bedroom) rooms[i].transform.position = Vector3.down * (1000f + 100f * i);
        Physics.SyncTransforms();

        Crew crew = AddCrew(rooms[NightRing.Bedroom]);
        Transform viewer = crew.View.transform;
        house.Unease.Viewers = new List<Camera> { crew.View };
        CastleSetup.Named(hall, "Great clock").GetComponent<Midnight>().Viewers = new List<Camera> { crew.View };
        RoomScenery.Build(rooms.Where(r => r != null), viewer);
        RoomScenery.Pendulum(rooms[NightRing.Clock]);
        ChairSetup.Add(rooms[6], 6);
        LibrarySetup.Add(rooms[3]);
        CryptSetup.Add(rooms[NightRing.Crypt], NightRing.Crypt);
        RitualSetup.Add(rooms[NightRing.Ritual]);
        KettleSetup.Add(rooms[NightRing.Ritual]);
        var shadows = house.gameObject.AddComponent<LampShadows>();
        (shadows.Rooms, shadows.Viewer) = (rooms, viewer);

        var night = new GameObject("The night").AddComponent<Night>();
        night.Castle = house;
        (night.Bedroom, night.DoorOut, night.Free) = (NightRing.Bedroom, NightRing.ToHall, 1 << 2 | 1 << NightRing.Shrinking | 1 << 6 | 1 << NightRing.Clock | 1 << 9 | 1 << NightRing.Crypt | 1 << NightRing.Drug);
        LootSetup.Add(house, crew);
        house.Him = CastleSetup.Put("The Demon", null).GetComponent<DemonLook>();
        HunterSetup.Add(house, crew);
        GeraldSetup.Add(house, crew);
        NightBegin.Add(house, crew);
        EventSetup.Add(house);
        TripSetup.Add(house, crew);
        DiningNightSetup.Add(house, crew);
        LodgeSetup.Add(house, crew);
        string hooks = HookSetup.Add(house);
        var scares = new GameObject("Scares").AddComponent<NightScares>();
        scares.Doors = new[] { 2, 3, NightRing.Shrinking, 5, 6, NightRing.Clock, 9, NightRing.Crypt, NightRing.Drug }.SelectMany(i => new[] { NightRing.Previous, NightRing.Next }.Select(port =>
        {
            Transform door = new GameObject("Behind the door").transform;
            door.SetParent(rooms[i].At(NightRing.PortName(i, port)), false);
            door.localPosition = new Vector3(0f, 1.3f, -0.4f);
            return door;
        })).ToArray();

        foreach (Room room in rooms) if (room != null) foreach (Transform part in room.GetComponentsInChildren<Transform>(true)) part.gameObject.isStatic = false;
        house.gameObject.AddComponent<StashMap>().House = house;
        FeelSetup.Add(house);
        LifeSetup.Add(house);
        CheapShadows.Scene(scene);
        EditorSceneManager.SaveScene(scene);
        if (!EditorBuildSettings.scenes.Any(s => s.path == ScenePath)) EditorBuildSettings.scenes = EditorBuildSettings.scenes.Append(new EditorBuildSettingsScene(ScenePath, true)).ToArray();
        return $"{house.Doors.Length} doors, {rooms.Sum(r => r == null ? 0 : r.GetComponentsInChildren<Stash>(true).Length)} places for loot, {rooms.Sum(r => r == null ? 0 : r.GetComponentsInChildren<HidePlace>(true).Length)} places to hide, {hooks}";
    }

    static Crew AddCrew(Room bedroom)
    {
        Player player = HallScene.Me();
        HallScene.Words(player, out _);
        Transform[] starts = Array.ConvertAll(Starts, place =>
        {
            Transform start = new GameObject("Start").transform;
            start.SetParent(bedroom.transform, false);
            start.SetLocalPositionAndRotation(place + Vector3.up * 0.03f, Quaternion.Euler(0f, 180f, 0f));
            StorySetup.Check(start);
            return start;
        });
        return CrewSetup.Add(player, starts);
    }

    static House.RoomDoor NewDoor(Room room, int number, int port, Mesh dark)
    {
        Moving.RoomDoor made = CastleSetup.NewDoor(room, number, port);
        if (number == NightRing.Hall && port is NightRing.UpperLeft or NightRing.UpperRight) LightWay(room, room.At(NightRing.PortName(number, port)));
        else Object.DestroyImmediate(made.Shelf.gameObject);
        made.Door.SwingTime = DoorTime;
        made.Door.Creaks = Enumerable.Range(1, 3).Select(i => StorySetup.Clip($"Real/Door turns {i}")).ToArray();
        made.Door.Thud = StorySetup.Clip("Door falls shut");
        if (made.Door.Leaves.Length == 1) HalfDoors.Halve(made.Door);
        HalfDoors.Fold(made.Door);
        var curtain = new GameObject("Dark", typeof(MeshFilter), typeof(MeshRenderer));
        curtain.transform.SetParent(room.At(NightRing.PortName(number, port)), false);
        curtain.GetComponent<MeshFilter>().sharedMesh = dark;
        curtain.GetComponent<MeshRenderer>().sharedMaterial = Model.Clay();
        // Nobody walks into nothing.
        curtain.AddComponent<BoxCollider>().size = new Vector3(HoleWide, 2f * HoleHigh, 0.1f);
        curtain.SetActive(false);
        GameObject bricks = number == NightRing.Hall ? null : CastleSetup.Put(Bedroom.BricksName, room.At(NightRing.PortName(number, port))).gameObject;
        return new House.RoomDoor { Room = number, Port = port, Door = made.Door, Dark = curtain, Bricks = bricks };
    }

    // Midnight does not know this lamp, so it also burns when the others go out: the way into the castle, and back.
    static void LightWay(Room hall, Transform port)
    {
        var lamp = new GameObject("Way light").AddComponent<Light>();
        lamp.transform.SetParent(hall.transform, false);
        lamp.transform.position = port.TransformPoint(0f, 3f, -1.5f);
        (lamp.color, lamp.range, lamp.intensity) = (new Color(1f, 0.76f, 0.5f), 5f, 12f);
        hall.Lamps = hall.Lamps.Append(lamp).ToArray();
    }

    // Black over the whole hole, seen from the room.
    static Mesh Dark()
    {
        var mesh = new Mesh { name = "Night dark" };
        mesh.vertices = new[] { new Vector3(-HoleWide / 2f, 0f, 0f), new Vector3(-HoleWide / 2f, HoleHigh, 0f), new Vector3(HoleWide / 2f, HoleHigh, 0f), new Vector3(HoleWide / 2f, 0f, 0f) };
        mesh.normals = Enumerable.Repeat(Vector3.back, 4).ToArray();
        mesh.colors = Enumerable.Repeat(Color.clear, 4).ToArray();
        mesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
        AssetDatabase.DeleteAsset(DarkPath);
        AssetDatabase.CreateAsset(mesh, DarkPath);
        return mesh;
    }
}
