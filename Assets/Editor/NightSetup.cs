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
    // The hall is in the scene already, and the mirrored bedroom comes with LastDaySetup.
    static string[] RoomNames => Array.ConvertAll(NightRooms.All, r => r.Name == "Hall" || r.Name == "Mirrored bedroom" ? null : r.Name);
    // Bounced light of the rooms: how much stronger than worked out, and the least light. Tried out with Drafts/Round11/bright/Check.
    static readonly (int room, float gain, float least)[] Bounced = { (NightRing.Bedroom, 1.5f, 0.4f), (2, 10f, 0.9f), (3, 9.5f, 0.85f), (NightRing.Shrinking, 2f, 0.6f), (5, 10.5f, 1.1f), (6, 8f, 1.1f), (NightRing.Clock, 4f, 0.35f), (9, 12f, 0.95f), (NightRing.Crypt, 9.5f, 1.05f), (NightRing.Drug, 10f, 1.1f), (NightRing.Ritual, 7f, 0.75f), (NightRing.Dining, 8f, 1f), (NightRing.Throne, 6f, 0.6f), (NightRing.Glutton, 4f, 0.45f), (NightRing.Torture, 6f, 0.45f), (NightRing.Cellar, 7.5f, 0.6f), (NightRing.Kitchen, 6f, 0.45f), (NightRooms.NumberOf(Orangery.Name), 7f, 0.75f), (NightRooms.NumberOf(JesterTheatre.Name), 7f, 0.7f), (NightRooms.NumberOf(Ballroom.Name), 9f, 0.7f), (NightRooms.NumberOf(WeddingHall.Name), 9f, 0.8f),
        (NightRooms.NumberOf("Gullet"), 7f, 0.7f), (NightRooms.NumberOf("Corkscrew"), 6f, 0.7f), (NightRooms.NumberOf("Cliff"), 6f, 0.7f), (NightRooms.NumberOf("Split stairs"), 7f, 0.7f),
        (NightRooms.NumberOf("Laundry corridor"), 7f, 0.7f), (NightRooms.NumberOf("Boot corridor"), 7f, 0.7f), (NightRooms.NumberOf("Dungeon corridor"), 7f, 0.5f), (NightRooms.NumberOf("Breathing corridor"), 10f, 0.9f), (NightRooms.NumberOf("Mirror corridor"), 7f, 0.7f),
        (NightRooms.NumberOf("Bent corridor"), 7f, 0.5f), (NightRooms.NumberOf("Entrance corridor"), 7f, 0.5f), (NightRooms.NumberOf(Armoury.Name), 7f, 0.6f), (NightRooms.NumberOf(UpsideRoom.Name), 7f, 0.6f), (NightRooms.NumberOf(GambleRoom.Name), 7f, 0.6f) };
    static readonly Color Moonlight = new Color(1f, 1.1f, 1.3f);
    // Before the foot of the bed, with the eyes on the door.
    static readonly Vector3[] Starts = { new Vector3(-1.35f, 0f, 0.4f), new Vector3(-0.45f, 0f, 0.4f), new Vector3(0.45f, 0f, 0.4f), new Vector3(1.35f, 0f, 0.4f) };

    [MenuItem("Hotel/Night/Scene")]
    public static string Build()
    {
        steps = new List<string>();
        watch = System.Diagnostics.Stopwatch.StartNew();
        LampLayers.Make();
        // Over the old one, so that the scene keeps its number.
        var scene = EditorSceneManager.OpenScene(HallPath, OpenSceneMode.Single);
        if (!EditorSceneManager.SaveScene(scene, ScenePath)) throw new IOException($"Could not save {ScenePath}.");
        GameObject[] roots = scene.GetRootGameObjects();
        foreach (string name in Kept) if (!roots.Any(r => r.name == name)) throw new InvalidOperationException($"The hall has no {name} any more.");
        GameObject Root(string name) => roots.First(r => r != null && r.name == name);
        Transform hall = Root("Hall").transform;
        foreach (GameObject root in roots.Where(r => !Kept.Contains(r.name))) Object.DestroyImmediate(root);
        Root("Mirror").transform.SetParent(hall, true);
        CastleSetup.PrepareHall(hall, LightPath);
        foreach (int port in new[] { NightRing.FrontLeft, NightRing.FrontRight }) CastleSetup.OpenWall(hall.Find("Blocks"), hall.GetComponent<Room>().At(NightRing.PortName(NightRing.Hall, port)));
        // Only here it leads somewhere.
        Object.DestroyImmediate(CastleSetup.Named(hall.Find("Blocks"), Hall.LowDoor).gameObject);
        // There is no dinner behind them, and mostly not even the dining hall.
        var dining = hall.GetComponentInChildren<DiningDoors>(true);
        dining.Murmur.mute = true;
        foreach (Transform foot in dining.Feet) foot.gameObject.SetActive(false);
        Object.DestroyImmediate(CastleSetup.Named(dining.transform, "Name").gameObject);
        Step("Hall");

        // With every sound there is now.
        MixerSetup.Add();
        Step("MixerSetup");

        Room[] rooms = Array.ConvertAll(RoomNames, name => name == null ? null : CastleSetup.Load(name));
        rooms[NightRing.Hall] = hall.GetComponent<Room>();
        foreach ((int room, float gain, float least) in Bounced)
        {
            var light = rooms[room].GetComponent<RoomLight>();
            (light.Gain, light.Least) = (gain, Moonlight * least);
        }

        Step("Rooms loaded");
        var house = new GameObject("Castle").AddComponent<House>();
        (house.Rooms, house.Line) = (rooms, house.gameObject.AddComponent<HouseDoors>());
        Mesh dark = Dark();
        HalfDoors.Begin();
        house.Doors = Enumerable.Range(0, rooms.Length).Where(i => rooms[i] != null).SelectMany(i => Enumerable.Range(0, NightRing.Ports(i)).Select(port => NewDoor(rooms[i], i, port, dark))).ToArray();
        ChoresSetup.TakeDoor(house);
        Step("Doors");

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
        Step("Crew");
        RoomScenery.Build(rooms.Where(r => r != null), viewer);
        RoomScenery.Pendulum(rooms[NightRing.Clock]);
        Step("RoomScenery");
        ChairSetup.Add(rooms[6], 6);
        Step("ChairSetup");
        LibrarySetup.Add(rooms[3]);
        Step("LibrarySetup");
        CryptSetup.Add(rooms[NightRing.Crypt], NightRing.Crypt);
        Step("CryptSetup");
        RitualSetup.Add(rooms[NightRing.Ritual]);
        Step("RitualSetup");
        KettleSetup.Add(rooms[NightRing.Ritual]);
        Step("KettleSetup");
        ThroneSetup.Add(rooms[NightRing.Throne]);
        Step("ThroneSetup");
        GluttonSetup.Add(rooms[NightRing.Glutton]);
        Step("GluttonSetup");
        WaysSetup.Add(rooms);
        Step("WaysSetup");
        NewRoomsSetup.Add(rooms);
        Step("NewRoomsSetup");
        ArmourySetup.Row(rooms);
        Step("ArmourySetup Row");
        ChairLibraryBathSetup.Add(house);
        Step("ChairLibraryBathSetup");
        var shadows = house.gameObject.AddComponent<LampShadows>();
        (shadows.Rooms, shadows.Viewer) = (rooms, viewer);

        var night = new GameObject("The night").AddComponent<Night>();
        night.Castle = house;
        (night.Bedroom, night.DoorOut) = (NightRing.Bedroom, NightRing.ToHall);
        LootSetup.Add(house, crew);
        Step("LootSetup");
        house.Him = CastleSetup.Put("The Demon", null).GetComponent<DemonLook>();
        HunterSetup.Add(house, crew);
        Step("HunterSetup");
        MaidSetup.Add();
        Step("MaidSetup");
        GeraldSetup.Add(house, crew);
        Step("GeraldSetup");
        BehindSetup.Add(house);
        Step("BehindSetup");
        NightBegin.Add(house, crew);
        Step("NightBegin");
        EventSetup.Add(house);
        Step("EventSetup");
        TripSetup.Add(house, crew);
        Step("TripSetup");
        DiningNightSetup.Add(house, crew);
        Step("DiningNightSetup");
        LodgeSetup.Add(house, crew);
        Step("LodgeSetup");
        BombSetup.Add(house);
        Step("BombSetup");
        BombRunSetup.Add(house);
        Step("BombRunSetup");
        ChoresSetup.Add(house);
        Step("ChoresSetup");
        PorterSetup.Add(house);
        Step("PorterSetup");
        ChoreSetup.Add(house);
        Step("ChoreSetup");
        ChoresBSetup.Add(house);
        Step("ChoresBSetup");
        ChoresDeepSetup.Add(house);
        Step("ChoresDeepSetup");
        RoomScaresSetup.Add(house);
        Step("RoomScaresSetup");
        ChoreCSetup.Add(house);
        Step("ChoreCSetup");
        ChoresDSetup.Add(house);
        Step("ChoresDSetup");
        ArmourySetup.Helmets(house);
        Step("ArmourySetup Helmets");
        ArmourySetup.Heave(house);
        Step("ArmourySetup Heave");
        GambleSetup.Add(house);
        Step("GambleSetup");
        CrownSetup.Add(house);
        Step("CrownSetup");
        string hooks = HookSetup.Add(house);
        Step("HookSetup");
        var scares = new GameObject("Scares").AddComponent<NightScares>();
        scares.Doors = new[] { 2, 3, NightRing.Shrinking, 5, 6, NightRing.Clock, 9, NightRing.Crypt, NightRing.Drug, NightRing.Dining, NightRing.Throne, NightRing.Torture, NightRing.Cellar, NightRing.Kitchen, NightRooms.NumberOf(Orangery.Name), NightRooms.NumberOf(JesterTheatre.Name), NightRooms.NumberOf(Ballroom.Name), NightRooms.NumberOf(WeddingHall.Name), NightRooms.NumberOf(Armoury.Name), NightRooms.NumberOf(UpsideRoom.Name), NightRooms.NumberOf(GambleRoom.Name) }.SelectMany(i => new[] { NightRing.Previous, NightRing.Next }.Where(port => port < NightRing.Ports(i)).Select(port =>
        {
            Transform door = new GameObject("Behind the door").transform;
            door.SetParent(rooms[i].At(NightRing.PortName(i, port)), false);
            door.localPosition = new Vector3(0f, 1.3f, -0.4f);
            return door;
        })).ToArray();

        foreach (Room room in rooms) if (room != null) foreach (Transform part in room.GetComponentsInChildren<Transform>(true)) part.gameObject.isStatic = false;
        house.gameObject.AddComponent<StashMap>().House = house;
        Step("Scares and StashMap");
        LordSetup.Add(crew);
        Step("LordSetup");
        FinaleSetup.Add();
        Step("FinaleSetup");
        FeelSetup.Add(house);
        Step("FeelSetup");
        LifeSetup.Add(house);
        Step("LifeSetup");
        LastDaySetup.Add(house, dark);
        Step("LastDaySetup");
        SoulSetup.Add(house);
        Step("SoulSetup");
        Debug.Log("Woods\n" + WoodsSetup.Add());
        Step("WoodsSetup");
        // It looks for walls and floors where nothing stands, so after everything.
        Debug.Log("Secret ducts\n" + DuctSetup.Add(house));
        Step("DuctSetup");
        Debug.Log(CartThingsMake.Look(Object.FindAnyObjectByType<Maid>(), house));
        Step("CartThingsMake");
        // Her lamps are those that no task made dim already.
        BrideSetup.Add(house);
        Step("BrideSetup");
        VisitorSetup.Add(house);
        Step("VisitorSetup");
        CheapShadows.Scene(scene);
        Step("CheapShadows Scene");
        EditorSceneManager.SaveScene(scene);
        Step("Saved");
        if (!EditorBuildSettings.scenes.Any(s => s.path == ScenePath)) EditorBuildSettings.scenes = EditorBuildSettings.scenes.Append(new EditorBuildSettingsScene(ScenePath, true)).ToArray();
        return $"{house.Doors.Length} doors, {rooms.Sum(r => r == null ? 0 : r.GetComponentsInChildren<Stash>(true).Length)} places for loot, {rooms.Sum(r => r == null ? 0 : r.GetComponentsInChildren<HidePlace>(true).Length)} places to hide, {hooks}\n{string.Join("\n", steps)}";
    }

    static List<string> steps;
    static System.Diagnostics.Stopwatch watch;

    // How long everything since the step before took. In the file at once, for when a later one fails.
    static void Step(string name)
    {
        steps.Add($"{watch.Elapsed.TotalSeconds,7:0.0} s  {name}");
        File.WriteAllLines("Temp/night_steps.txt", steps);
        watch.Restart();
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

    public static House.RoomDoor NewDoor(Room room, int number, int port, Mesh dark)
    {
        (Door door, CandleShelf shelf) = CastleSetup.NewDoor(room, number, port);
        if (number == NightRing.Hall && Array.IndexOf(NightRing.HallDoors, port) >= 0) LightWay(room, room.At(NightRing.PortName(number, port)));
        else Object.DestroyImmediate(shelf.gameObject);
        door.SwingTime = DoorTime;
        door.Creaks = Enumerable.Range(1, 3).Select(i => StorySetup.Clip($"Real/Door turns {i}")).ToArray();
        door.Thud = StorySetup.Clip("Door falls shut");
        if (door.Leaves.Length == 1) HalfDoors.Halve(door);
        HalfDoors.Fold(door);
        var curtain = new GameObject("Dark", typeof(MeshFilter), typeof(MeshRenderer));
        curtain.transform.SetParent(room.At(NightRing.PortName(number, port)), false);
        curtain.GetComponent<MeshFilter>().sharedMesh = dark;
        curtain.GetComponent<MeshRenderer>().sharedMaterial = Model.Clay();
        // Nobody walks into nothing.
        curtain.AddComponent<BoxCollider>().size = new Vector3(HoleWide, 2f * HoleHigh, 0.1f);
        curtain.SetActive(false);
        GameObject bricks = number == NightRing.Hall ? null : CastleSetup.Put(Bedroom.BricksName, room.At(NightRing.PortName(number, port))).gameObject;
        return new House.RoomDoor { Room = number, Port = port, Door = door, Dark = curtain, Bricks = bricks };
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
