using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

// Editor: what every setup of the castle uses: the hall as a room like the others, the doors, and putting things in their place.
public static class CastleSetup
{
    const string LightPath = "Assets/Rooms/Hall light.asset";
    const float LeafIn = 0.605f, HallLeafIn = 0.38f, DoorTime = 0.7f;
    static readonly string[] HallDoors = { "Side door L", "Side door R", "Upper door L", "Upper door R", Hall.LowDoor, "Front way L", "Front way R" };

    static readonly List<string> report = new List<string>();

    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

    // ---- The hall

    public static void PrepareHall(Transform hall, string lightPath = LightPath)
    {
        foreach (Transform part in hall.GetComponentsInChildren<Transform>(true)) GameObjectUtility.SetStaticEditorFlags(part.gameObject, 0);
        // The leaves of a prefab cannot move to their Door.
        PrefabUtility.UnpackPrefabInstance(hall.Find("Hall").gameObject, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        PrefabUtility.UnpackPrefabInstance(Named(hall, DiningDoors.Name).gameObject, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        // On the gallery he would be a second host, but Unease wants one.
        var nobody = new GameObject("No figure", typeof(MeshFilter), typeof(MeshRenderer));
        nobody.transform.SetParent(hall, false);
        nobody.SetActive(false);
        hall.GetComponent<Unease>().Figure = nobody;
        // Bell and front door stay as they are; the ways into the castle open.
        Transform blocks = hall.Find("Blocks");
        foreach (BoxCollider shut in blocks.GetComponentsInChildren<BoxCollider>().Where(b => b.name == "Side door" || b.name == "Upper door").ToArray()) Object.DestroyImmediate(shut.gameObject);
        Room room = hall.GetComponent<Room>();
        foreach (string port in new[] { "Left", "Right", "UpperLeft" }) OpenWall(blocks, room.At(port));
        // Mixer knows its floor by the place in the world, and the hall has none any more.
        blocks.gameObject.AddComponent<Ground>().Floor = Floor.Wood;
        Bounce(hall, room, lightPath);
    }

    // A hole in the wall of boxes behind a port, with sides and a threshold. As wide and high as the one upstairs that was already open.
    public static void OpenWall(Transform blocks, Transform port)
    {
        bool isDining = port.name == "Right";
        float half = isDining ? DiningPortal.Half : 0.95f, high = isDining ? DiningPortal.High : 2.9f;
        BoxCollider wall = blocks.GetComponentsInChildren<BoxCollider>().Where(b => b.name == "Wall").First(b =>
        {
            Vector3 at = b.transform.InverseTransformPoint(port.position);
            return Mathf.Abs(at.x) < 0.8f && Mathf.Abs(at.z) < b.size.z / 2f;
        });
        Vector3 floor = wall.transform.InverseTransformPoint(port.position), size = wall.size;
        void Piece(string name, float z0, float z1, float y0, float y1)
        {
            if (z1 - z0 < 0.01f || y1 - y0 < 0.01f) return;
            var box = new GameObject(name).AddComponent<BoxCollider>();
            box.transform.SetParent(blocks, false);
            box.transform.SetPositionAndRotation(wall.transform.TransformPoint(0f, (y0 + y1) / 2f, (z0 + z1) / 2f), wall.transform.rotation);
            box.size = V(size.x, y1 - y0, z1 - z0);
        }
        float end = size.z / 2f, top = size.y / 2f;
        Piece("Wall", -end, floor.z - half, -top, top);
        Piece("Wall", floor.z + half, end, -top, top);
        Piece("Above the way", floor.z - half, floor.z + half, floor.y + high, top);
        Piece("Below the way", floor.z - half, floor.z + half, -top, floor.y);
        void Side(string name, Vector3 middle, Vector3 whole)
        {
            var box = new GameObject(name).AddComponent<BoxCollider>();
            box.transform.SetParent(blocks, false);
            box.transform.SetPositionAndRotation(port.TransformPoint(middle), port.rotation);
            box.size = whole;
        }
        foreach (float side in new[] { -1f, 1f }) Side("Jamb", V(side * (half + 0.05f), 1.9f, -0.25f), V(0.1f, 3.8f, 0.5f));
        Side("Sill", V(0f, -0.1f, -0.25f), V(half * 2f, 0.2f, 0.6f));
        Object.DestroyImmediate(wall.gameObject);
    }

    // The light of the hall is baked for where it stands. This one goes along, like that of the rooms.
    static void Bounce(Transform hall, Room room, string lightPath)
    {
        RoomRays rays = RoomRays.Of(hall);
        var light = hall.gameObject.AddComponent<RoomLight>();
        (light.Middle, light.Size) = (room.Bounds.center, room.Bounds.size);
        var bounce = new RoomBounce(rays, light.Middle, light.Size, room.Lamps.Select(l =>
        {
            // A spot only fills a part of the ball.
            float share = l.type == LightType.Spot ? (1f - Mathf.Cos(l.spotAngle * Mathf.Deg2Rad / 2f)) / 2f : 1f;
            Color color = l.color.linear * (l.intensity * share);
            Vector3 at = hall.InverseTransformPoint(l.transform.position + (l.type == LightType.Spot ? l.transform.forward * 3f : Vector3.zero));
            return (at, new Vector3(color.r, color.g, color.b), l.range);
        }).ToArray());
        bounce.Solve();
        var grid = new Texture3D(bounce.Count.x * 4, bounce.Count.y, bounce.Count.z, TextureFormat.RGBAHalf, false) { name = "Hall light" };
        grid.SetPixels(bounce.Pixels());
        grid.Apply(false);
        AssetDatabase.DeleteAsset(lightPath);
        AssetDatabase.CreateAsset(grid, lightPath);
        (light.Grid, light.Cell) = (grid, bounce.Cell);
        report.Add($"Light of the hall: {bounce.Good} of {bounce.Count.x} x {bounce.Count.y} x {bounce.Count.z} points of {bounce.Cell:F2} m");
    }

    // ---- Rooms and doors

    public static Room Load(string name)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Rooms/{name}.prefab");
        if (prefab == null) throw new FileNotFoundException($"There is no room {name}.");
        var room = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        // The leaves move to their doors.
        PrefabUtility.UnpackPrefabInstance(room, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        return room.GetComponent<Room>();
    }

    public static (Door door, CandleShelf shelf) NewDoor(Room room, int number, int port)
    {
        bool isHall = number == Ring.Hall, isDining = isHall && port == (int)Ring.HallDoor.Right, isLow = isHall ? port == NightRing.Under : number == NightRing.Ritual;
        Transform at = room.At(NightRing.PortName(number, port));
        var door = new GameObject($"Door {NightRing.PortName(number, port)}").AddComponent<Door>();
        door.transform.SetParent(room.transform, false);
        door.transform.SetPositionAndRotation(at.TransformPoint(0f, 0f, isHall ? -HallLeafIn : -LeafIn), at.rotation);
        (door.Opening, door.ShutsAfter, door.IsOneWay, door.Decides) = (isDining ? new Vector2(2f * DiningPortal.Half - 0.1f, DiningPortal.High) : isLow ? new Vector2(2f * Hall.LowHalf, Hall.LowHigh) : isHall ? new Vector2(1.8f, 2.9f) : new Vector2(2.4f, 3f), 0f, true, false);
        // Nobody waits for a door. Only the big ones of the dining hall take their time: they open by themselves.
        if (!isDining) door.SwingTime = DoorTime;
        door.Voice = Sound(door.gameObject, 4f);
        door.Creaks = Enumerable.Range(1, 3).Select(i => Clip($"Real/Old door creaks {i}")).ToArray();
        (door.Thud, door.Rattle) = (Clip("Door shuts"), Clip("Door handle"));
        door.Leaves = isHall || isLow ? (isHall ? Named(room.transform, HallDoors[port]) : at).GetComponentsInChildren<Transform>().Where(t => t.name.StartsWith("Leaf ")).ToArray() : new[] { Named(at, "Leaf") };
        foreach (Transform leaf in door.Leaves)
        {
            leaf.SetParent(door.transform, true);
            if (leaf.parent != door.transform) throw new InvalidOperationException($"{leaf.name} does not come off {room.name} for {door.name}.");
            Solid(leaf.gameObject, 0.12f);
        }

        Transform shelf = Put("Castle candle shelf", room.transform);
        shelf.SetPositionAndRotation(at.TransformPoint(isDining ? V(0f, DiningPortal.ShelfHigh, -RoomPlan.WallThick - DiningPortal.ShelfOut) : isHall ? V(0f, 3.25f, -0.62f) : V(0f, 3.62f, -0.8f)), at.rotation * Quaternion.Euler(0f, 180f, 0f));
        // Over the low door is no place on the side of the stair: there it hangs on the wall beside it.
        if (isLow && !isHall) shelf.SetPositionAndRotation(at.TransformPoint(V(-RitualStair.Half, 1.55f, -0.9f)), at.rotation * Quaternion.Euler(0f, 90f, 0f));
        var candles = shelf.gameObject.AddComponent<CandleShelf>();
        candles.Flames = Enumerable.Range(1, 3).Select(i => Named(shelf, $"Flame {i}")).ToArray();
        return (door, candles);
    }

    // ---- Small things

    public static Transform Named(Component root, string name) => root.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == name) ?? throw new InvalidOperationException($"{root.name} has no {name}.");

    public static Transform Put(string model, Transform parent)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{Model.Folder}/{model}.prefab");
        if (prefab == null) throw new FileNotFoundException($"There is no model {model}.");
        Transform item = ((GameObject)PrefabUtility.InstantiatePrefab(prefab)).transform;
        PrefabUtility.UnpackPrefabInstance(item.gameObject, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        item.SetParent(parent, false);
        return item;
    }

    static void Solid(GameObject part, float least)
    {
        Bounds bounds = part.GetComponent<MeshFilter>().sharedMesh.bounds;
        var box = part.AddComponent<BoxCollider>();
        (box.center, box.size) = (bounds.center, Vector3.Max(bounds.size, Vector3.one * least));
    }

    static AudioClip Clip(string name)
    {
        var clip = AssetDatabase.LoadAssetAtPath<AudioClip>($"Assets/Sounds/{name}.wav");
        if (clip == null) throw new FileNotFoundException($"There is no sound {name}.");
        return clip;
    }

    static AudioSource Sound(GameObject on, float near)
    {
        var source = on.AddComponent<AudioSource>();
        (source.playOnAwake, source.spatialBlend, source.dopplerLevel, source.minDistance, source.maxDistance) = (false, 1f, 0f, near, 25f);
        return source;
    }
}
