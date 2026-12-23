using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

// Editor: makes the scene of the walk through the castle from the finished hall and the rooms. The hall is a room like the others here, so it carries its own light.
// Again after every HallScene.Build, and after every RoomMaker.Make that moves a wall.
public static class CastleSetup
{
    const string HallPath = "Assets/Scenes/Hall.unity", ScenePath = "Assets/Scenes/Castle.unity", LinesPath = "Assets/Resources/Parts/castle.json", LightPath = "Assets/Rooms/Hall light.asset", ScratchesPath = "Assets/Rooms/Castle scratches.asset";
    const int IgnoreRaycast = 2;
    const float Upstairs = 5.4f, LeafIn = 0.605f, HallLeafIn = 0.38f;
    static readonly string[] Kept = { "Hall", "Night", "Dust", "Look", "Mirror", "Player", "Second player", "Chain", "Partner", "Pause", "Mixer", "Host", "Host actor", "Bangs", "Screen" };
    // In the order of the ring; the room of the friends is only a door.
    static readonly string[] RoomNames = { null, "Bedroom", "Arched corridor", "Library", "Shrinking corridor", "BathHouse", "Chair room", "Bent corridor", "Clock room", "Portrait gallery", null, "Entrance corridor", "Dining hall" };
    static readonly string[] HallDoors = { "Side door L", "Side door R", "Upper door L", "Upper door R" };

    static readonly List<string> report = new List<string>();

    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

    [MenuItem("Hotel/Castle/Scene")]
    public static string Build()
    {
        report.Clear();
        if (AssetDatabase.LoadAssetAtPath<TextAsset>(LinesPath) == null) throw new FileNotFoundException($"Put castle.json at {LinesPath} first.");
        CastleThings.MakeAll();
        RoomProps.Build();
        BathProps.Build();
        RoomThings.Build();

        // Over the old one, so that the scene keeps its number.
        var scene = EditorSceneManager.OpenScene(HallPath, OpenSceneMode.Single);
        if (!EditorSceneManager.SaveScene(scene, ScenePath)) throw new IOException($"Could not save {ScenePath}.");
        GameObject[] roots = scene.GetRootGameObjects();
        foreach (string name in Kept) if (!roots.Any(r => r.name == name)) throw new InvalidOperationException($"The hall has no {name} any more.");
        // Those leaves belong to the hall again.
        Transform[] upstairs = roots.First(r => r.name == "Door upstairs").GetComponent<Door>().Leaves;
        Transform hall = roots.First(r => r.name == "Hall").transform;
        foreach (Transform leaf in upstairs) leaf.SetParent(Named(hall, "Upper door R"), true);
        foreach (GameObject root in roots.Where(r => !Kept.Contains(r.name))) Object.DestroyImmediate(root);
        GameObject Root(string name) => roots.First(r => r != null && r.name == name);

        var partner = Root("Partner").GetComponent<Partner>();
        foreach (Player body in partner.Bodies) foreach (Friend part in body.GetComponents<Friend>()) Object.DestroyImmediate(part);
        Root("Mirror").transform.SetParent(hall, true);
        PrepareHall(hall);

        var rooms = new Room[RoomNames.Length];
        rooms[Ring.Hall] = hall.GetComponent<Room>();
        for (int i = 1; i < rooms.Length; i++) if (RoomNames[i] != null) rooms[i] = Load(RoomNames[i]);
        // First the games, so that no vent or carpet lands on their things.
        foreach (Room room in rooms.Skip(1)) if (room != null) RoomPuzzleSetup.Add(room);

        var moving = new GameObject("Castle").AddComponent<Moving>();
        // Only the bedroom stands in its place; the others would stand in it.
        for (int i = 0; i < rooms.Length; i++) if (rooms[i] != null && i != 1) rooms[i].transform.position = Vector3.down * (1000f + 100f * i);
        Physics.SyncTransforms();
        var vents = rooms.Select(r => new CastleVoices.RoomVents { Vents = r == null ? new Transform[0] : Vents(r) }).ToArray();
        moving.Rooms = rooms;
        moving.Doors = Enumerable.Range(0, rooms.Length).Where(i => rooms[i] != null).SelectMany(i => Enumerable.Range(0, CastleRules.Ports(i)).Select(port => NewDoor(rooms[i], i, port))).ToArray();
        moving.Rugs = Rugs(rooms);
        moving.Clock = Named(hall, "Great clock").GetComponent<Midnight>();
        moving.Unease = hall.GetComponent<Unease>();
        moving.Dinner = hall.GetComponentInChildren<DiningDoors>(true);
        moving.Air = Root("Dust").GetComponent<Air>();
        moving.Mirror = hall.GetComponentInChildren<ReflectionProbe>(true);
        Transform viewer = partner.View.transform;
        moving.Nook = NewNook(viewer);
        foreach (Room room in rooms) if (room != null) foreach (Transform part in room.GetComponentsInChildren<Transform>(true)) part.gameObject.isStatic = false;

        var lamps = moving.gameObject.AddComponent<CastleLamps>();
        (lamps.Castle, lamps.Viewer) = (moving, viewer);

        // Beside the bed, with the eyes on a door.
        for (int i = 0; i < 2; i++)
        {
            Transform start = Point($"Start {i + 1}", moving.transform, i == 0 ? V(-1.8f, 0f, 0.4f) : V(-2.75f, 0f, -0.15f), 270f);
            StorySetup.Check(start);
            partner.Bodies[i].transform.SetPositionAndRotation(start.position + Vector3.up * 0.03f, start.rotation);
        }

        var host = Root("Host").GetComponent<Gait>();
        foreach (Voice old in host.GetComponentsInChildren<Voice>(true)) Object.DestroyImmediate(old.gameObject);
        var evening = moving.gameObject.AddComponent<Evening>();
        evening.Castle = moving;
        (evening.Players, evening.HostBody, evening.WayDoors, evening.Chain) = (partner.Bodies.ToList(), host.transform, new Door[0], partner.Chain);
        evening.Starts = new[] { moving.transform.Find("Start 1") };
        Root("Host actor").GetComponent<HostActor>().Story = evening;
        AddVoices(moving, evening, host, vents, viewer);
        CatchSetup.Add(moving, Root("Host actor").GetComponent<HostActor>(), host);

        GameObject screen = Root("Screen");
        var arrive = screen.GetComponent<Arrive>();
        var wake = screen.AddComponent<WakeUp>();
        (wake.Player, wake.Black, wake.Story) = (arrive.Player, arrive.Black, evening);
        arrive.Keys.text = "";
        Object.DestroyImmediate(arrive);
        screen.GetComponent<Stage>().Story = evening;

        NetStage stage = NetSetup.AddStage(partner, new Door[0], new (Gait, Behaviour)[0], null);
        stage.Story = evening;
        // For a guest NetStage switches the thoughts of the friends off. Nobody is here, so it gets a head that never wakes up.
        var nobody = new GameObject("No friends");
        nobody.SetActive(false);
        stage.Cast = nobody.AddComponent<NpcCast>();

        EditorSceneManager.SaveScene(scene);
        if (!EditorBuildSettings.scenes.Any(s => s.path == ScenePath)) EditorBuildSettings.scenes = EditorBuildSettings.scenes.Append(new EditorBuildSettingsScene(ScenePath, true)).ToArray();
        int games = rooms.Count(r => r != null && r.GetComponentInChildren<IRoomPuzzle>(true) != null);
        report.Insert(0, $"{moving.Doors.Length} doors, {moving.Rugs.Length} carpets, {vents.Sum(v => v.Vents.Length)} vents, {games} rooms with a game");
        return string.Join("\n", report);
    }

    // ---- The hall

    static void PrepareHall(Transform hall)
    {
        foreach (Transform part in hall.GetComponentsInChildren<Transform>(true)) GameObjectUtility.SetStaticEditorFlags(part.gameObject, 0);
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
        Bounce(hall, room);
    }

    // A hole in the wall of boxes behind a port, with sides and a threshold. As wide and high as the one upstairs that was already open.
    static void OpenWall(Transform blocks, Transform port)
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
    static void Bounce(Transform hall, Room room)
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
        AssetDatabase.DeleteAsset(LightPath);
        AssetDatabase.CreateAsset(grid, LightPath);
        (light.Grid, light.Cell) = (grid, bounce.Cell);
        report.Add($"Light of the hall: {bounce.Good} of {bounce.Count.x} x {bounce.Count.y} x {bounce.Count.z} points of {bounce.Cell:F2} m");
    }

    // ---- Rooms and doors

    static Room Load(string name)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Rooms/{name}.prefab");
        if (prefab == null) throw new FileNotFoundException($"There is no room {name}.");
        var room = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        // The leaves move to their doors.
        PrefabUtility.UnpackPrefabInstance(room, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        return room.GetComponent<Room>();
    }

    static Moving.RoomDoor NewDoor(Room room, int number, int port)
    {
        bool isHall = number == Ring.Hall, isDining = isHall && port == (int)Ring.HallDoor.Right;
        Transform at = room.At(Moving.PortName(number, port));
        var door = new GameObject($"Door {Moving.PortName(number, port)}").AddComponent<Door>();
        door.transform.SetParent(room.transform, false);
        door.transform.SetPositionAndRotation(at.TransformPoint(0f, 0f, isHall ? -HallLeafIn : -LeafIn), at.rotation);
        (door.Opening, door.ShutsAfter, door.IsOneWay, door.Decides) = (isDining ? new Vector2(2f * DiningPortal.Half - 0.1f, DiningPortal.High) : isHall ? new Vector2(1.8f, 2.9f) : new Vector2(2.4f, 3f), 0f, true, false);
        door.Voice = Sound(door.gameObject, 2f);
        door.Creaks = Enumerable.Range(1, 3).Select(i => Clip($"Creak {i}")).ToArray();
        (door.Thud, door.Rattle) = (Clip("Door shuts"), Clip("Door handle"));
        door.Leaves = isHall ? Named(room.transform, HallDoors[port]).GetComponentsInChildren<Transform>().Where(t => t.name.StartsWith("Leaf ")).ToArray() : new[] { Named(at, "Leaf") };
        foreach (Transform leaf in door.Leaves)
        {
            leaf.SetParent(door.transform, true);
            Solid(leaf.gameObject, 0.12f);
        }

        Transform shelf = Put("Castle candle shelf", room.transform);
        shelf.SetPositionAndRotation(at.TransformPoint(isDining ? V(0f, DiningPortal.ShelfHigh, -RoomPlan.WallThick - DiningPortal.ShelfOut) : isHall ? V(0f, 3.25f, -0.62f) : V(0f, 3.62f, -0.8f)), at.rotation * Quaternion.Euler(0f, 180f, 0f));
        var candles = shelf.gameObject.AddComponent<CandleShelf>();
        candles.Flames = Enumerable.Range(1, 3).Select(i => Named(shelf, $"Flame {i}")).ToArray();
        return new Moving.RoomDoor { Room = number, Port = port, Door = door, Shelf = candles };
    }

    // The room has some already, or gets them on a free stretch of wall, low when that is possible. Rough walls get one too, set into the foremost stone.
    static Transform[] Vents(Room room)
    {
        Transform[] own = room.GetComponentsInChildren<Transform>().Where(t => t.name == "Vent" && t.GetComponent<MeshFilter>() == null).ToArray();
        if (own.Length > 0) return own;
        Transform root = room.transform, shell = root.Find("Shell");
        RoomRays all = RoomRays.Of(root), walls = shell == null ? all : RoomRays.Of(shell);
        const float apart = 5f, back = 1.7f;
        var found = new List<Transform>();
        foreach (float rough in new[] { 0.05f, 0.12f, 0.2f })
            foreach (float high in new[] { 0.72f, 1.3f, 2.3f, 3.2f })
            {
                foreach (Room.Port port in room.Ports)
                    foreach (float way in new[] { 1f, -1f })
                        for (float x = -7f; x <= 7f && found.Count < 3; x += 0.25f)
                        {
                            Vector3 from = root.InverseTransformPoint(port.At.TransformPoint(x, high, -LeafIn - back)), to = root.InverseTransformDirection(port.At.forward) * way, right = root.InverseTransformDirection(port.At.right);
                            if (!IsWall(all, walls, from, to, right, rough, out float far)) continue;
                            Vector3 place = root.TransformPoint(from + to * far);
                            bool isAtDoor = room.Ports.Any(p =>
                            {
                                Vector3 q = p.At.InverseTransformPoint(place);
                                return Mathf.Abs(q.x) < 2.3f && Mathf.Abs(q.z) < 2f && q.y > -1f && q.y < 4f;
                            });
                            if (isAtDoor || found.Any(v => Vector3.Distance(v.position, place) < apart)) continue;
                            Transform vent = Put("Vent", root);
                            vent.SetPositionAndRotation(place, Quaternion.LookRotation(port.At.forward * -way));
                            found.Add(vent);
                        }
                if (found.Count > 0) return found.ToArray();
            }
        report.Add($"{room.Name} has no wall for a vent: there the voices come through the first door");
        Transform door = Point("Voices", root, Vector3.zero, 0f);
        door.SetPositionAndRotation(room.Ports[0].At.TransformPoint(0f, 1.4f, -LeafIn - 0.1f), room.Ports[0].At.rotation * Quaternion.Euler(0f, 180f, 0f));
        return new[] { door };
    }

    // The wall itself over the whole vent, with nothing on it and nothing in front of it. Far is where the foremost stone is.
    static bool IsWall(RoomRays all, RoomRays walls, Vector3 from, Vector3 way, Vector3 right, float rough, out float far)
    {
        const float half = 0.62f, most = 16f;
        far = float.MaxValue;
        float furthest = 0f;
        for (int i = -2; i <= 2; i++)
            for (int k = -2; k <= 2; k++)
            {
                Vector3 at = from + right * (half * i / 2f) + Vector3.up * (half * k / 2f);
                if (!all.Shoot(at, way, most, out RoomRays.Hit hit) || hit.IsBack || !walls.Shoot(at, way, most, out RoomRays.Hit wall) || Mathf.Abs(wall.Far - hit.Far) > 0.01f) return false;
                (far, furthest) = (Mathf.Min(far, hit.Far), Mathf.Max(furthest, hit.Far));
                if (furthest - far > rough) return false;
            }
        return true;
    }

    // ---- Carpets

    static LiftRug[] Rugs(Room[] rooms)
    {
        var rugs = new List<LiftRug>();
        LiftRug Add(Transform corner, float angle, Under below)
        {
            var rug = corner.gameObject.AddComponent<LiftRug>();
            (rug.Angle, rug.Below) = (angle, below);
            Solid(corner.gameObject, 0.05f);
            rugs.Add(rug);
            return rug;
        }
        Add(Named(Named(rooms[1].transform, "Bedroom rug"), "Corner"), 150f, Under.Stain);
        Add(Named(rooms[9].transform, "Runner corner"), 150f, Under.Stain);

        Transform bent = Named(rooms[7].transform, "Runner corner");
        Add(bent, 150f, Under.Scratches);
        Transform spot = Named(rooms[7].transform, "Lift the carpet");
        Transform words = new GameObject("Scratches", typeof(MeshFilter), typeof(MeshRenderer)).transform;
        words.SetParent(rooms[7].transform, false);
        words.SetPositionAndRotation(spot.position + Vector3.up * 0.012f, spot.rotation * Quaternion.Euler(90f, 0f, 0f));
        words.GetComponent<MeshFilter>().sharedMesh = Scratches();
        words.GetComponent<MeshRenderer>().sharedMaterial = Model.Clay();

        (Room room, Vector3 place, float turn) = FreeFloor(new[] { rooms[3], rooms[6], rooms[9], rooms[8], rooms[5], rooms[11] }, V(1.6f, 0f, 1.1f));
        Transform whole = Put("Rug", room.transform);
        whole.SetPositionAndRotation(room.transform.TransformPoint(place), room.transform.rotation * Quaternion.Euler(0f, turn, 0f));
        Transform hatch = Put("Rug hatch", whole);
        hatch.SetLocalPositionAndRotation(Shared.UnderCorner, Quaternion.Euler(0f, Shared.UnderCornerTurn, 0f));
        LiftRug last = Add(Named(whole, "Corner"), -155f, Under.Hatch);
        (last.Lid, last.Rope) = (Named(hatch, "Lid"), Named(hatch, "Rope").gameObject);
        report.Add($"The carpet with the hatch lies in {room.Name} at {place}, turned {turn}");
        return rugs.ToArray();
    }

    static Mesh Scratches()
    {
        var ink = new Ink(23);
        const float size = 0.011f;
        ink.Write(Pen.Nobody, "NEVER", new Vector2(-0.17f, 0.17f), size, 1f);
        ink.Write(Pen.Nobody, "LEFT", new Vector2(-0.13f, 0.06f), size, 1f);
        // An arrow to where they are not, and two strokes through it.
        ink.Line(Pen.Nobody, new Vector2(-0.12f, -0.11f), new Vector2(0.13f, -0.1f), 0.007f, 0.004f);
        ink.Line(Pen.Nobody, new Vector2(0.07f, -0.07f), new Vector2(0.13f, -0.1f), 0.007f, 0.002f);
        ink.Line(Pen.Nobody, new Vector2(0.07f, -0.14f), new Vector2(0.13f, -0.1f), 0.007f, 0.002f);
        ink.Line(Pen.Nobody, new Vector2(-0.04f, -0.06f), new Vector2(0.03f, -0.15f), 0.008f, 0.003f);
        ink.Line(Pen.Nobody, new Vector2(-0.05f, -0.15f), new Vector2(0.04f, -0.06f), 0.008f, 0.003f);
        Mesh mesh = ink.ToMesh(null);
        AssetDatabase.DeleteAsset(ScratchesPath);
        AssetDatabase.CreateAsset(mesh, ScratchesPath);
        return mesh;
    }

    // The first place from the middle outwards where nothing stands and the floor is flat. The other rooms lie at the same place, so they are not asked.
    static (Room, Vector3, float) FreeFloor(Room[] rooms, Vector3 half)
    {
        foreach (Room room in rooms)
        {
            RoomRays rays = RoomRays.Of(room.transform);
            Vector3 size = room.Bounds.extents;
            var places = new List<Vector3>();
            for (float x = -size.x; x <= size.x; x += 0.4f)
                for (float z = -size.z; z <= size.z; z += 0.4f) places.Add(V(x, 0f, z));
            foreach (Vector3 place in places.OrderBy(p => p.sqrMagnitude))
                foreach (float turn in new[] { 0f, 90f })
                    if (IsFree(rays, place, Quaternion.Euler(0f, turn, 0f), half)) return (room, place, turn);
        }
        throw new InvalidOperationException("Nowhere is there room for the carpet with the hatch.");
    }

    static bool IsFree(RoomRays rays, Vector3 place, Quaternion turn, Vector3 half)
    {
        const int steps = 6;
        const float from = 2f;
        for (int i = -steps; i <= steps; i++)
            for (int k = -steps; k <= steps; k++)
                if (!rays.Shoot(place + turn * V(half.x * i / steps, from, half.z * k / steps), Vector3.down, from + 1f, out RoomRays.Hit hit) || hit.IsBack || Mathf.Abs(hit.Far - from) > 0.03f) return false;
        return true;
    }

    // ---- What is behind the stone

    static NookRoom NewNook(Transform viewer)
    {
        Transform root = new GameObject("Nook").transform;
        var nook = root.gameObject.AddComponent<NookRoom>();
        nook.Viewer = viewer;
        nook.Cell = Put("Castle cell", root).gameObject;
        nook.Mouth = Point("Mouth", root, V(-0.5f, 1.5f, -2.2f), 0f);

        // The leaf stops at the chain; whoever pushes on comes no further than this.
        var blocker = new GameObject("Blocker") { layer = IgnoreRaycast }.AddComponent<BoxCollider>();
        blocker.transform.SetParent(root, false);
        (blocker.center, blocker.size) = (V(0f, 1.9f, 0.6f), V(3f, 3.8f, 0.1f));
        nook.Blocker = blocker.gameObject;

        // It hangs on the door of whoever looks.
        Transform chain = Put("Door chain", root);
        chain.localRotation = Quaternion.Euler(0f, 180f, 0f);
        nook.Chain = chain.gameObject;
        (nook.LeafSide, nook.Slack, nook.Tight) = (Named(chain, "Leaf side"), Named(chain, "Chain slack").gameObject, Named(chain, "Chain tight").gameObject);

        Transform Group(string name)
        {
            Transform group = new GameObject(name).transform;
            group.SetParent(root, false);
            return group;
        }
        Light Lamp(Transform parent, Vector3 place, float power)
        {
            var lamp = new GameObject("Light").AddComponent<Light>();
            lamp.transform.SetParent(parent, false);
            lamp.transform.localPosition = place;
            (lamp.type, lamp.color, lamp.range, lamp.intensity, lamp.shadows) = (LightType.Point, new Color(1f, 0.62f, 0.32f), 5f, power, LightShadows.None);
            return lamp;
        }

        Transform wall = Group("Wall");
        Fill(Put("Castle bare wall", wall));
        nook.Notes = Array.ConvertAll(new[] { "Not here.", "Not here either.", "You tried this one.", "It was open a minute ago.", "Dinner is the other way." }, words =>
        {
            Transform note = Group("Note");
            note.SetParent(wall, false);
            note.SetLocalPositionAndRotation(V(0.12f, 1.55f, 0.04f), Quaternion.Euler(0f, 180f, 3f));
            Put(RoomProps.Paper, note).localScale = V(0.5f, 0.34f, 1f);
            var writing = new GameObject("Words").AddComponent<Written>();
            writing.transform.SetParent(note, false);
            writing.transform.localPosition = V(0f, 0f, -0.003f);
            (writing.What, writing.By, writing.Words, writing.Size, writing.Wide, writing.Clay) = (Drawing.Words, Written.Hand.Host, words, 0.0045f, 0.22f, Model.Clay());
            return note.gameObject;
        });

        Transform vented = Group("Wall with a vent");
        Fill(Put("Castle bare wall", vented));
        Put("Vent", vented).localPosition = V(0f, 1.45f, 0.03f);

        Transform table = Group("Table");
        Transform top = Put("Side table", table);
        top.localPosition = V(-0.75f, 0f, -2.7f);
        float high = Top(top);
        Transform plate = Put("Place setting", table), candle = Put("Puzzle candle", table);
        plate.SetLocalPositionAndRotation(V(-0.7f, high, -2.7f), Quaternion.Euler(0f, -90f, 0f));
        candle.localPosition = V(-0.85f, high, -2.95f);
        nook.Chair = Put("Dining hall chair", table);
        nook.Chair.SetLocalPositionAndRotation(V(-0.05f, 0f, -2.7f), Quaternion.Euler(0f, -90f, 0f));
        Lamp(table, V(-0.85f, high + 0.45f, -2.8f), 3f);

        Transform pyjamas = Group("Pyjamas");
        nook.Sleeper = Put("Castle sleeper", pyjamas);
        nook.Sleeper.SetLocalPositionAndRotation(V(-0.35f, 0f, -3.5f), Quaternion.Euler(0f, 180f, 0f));
        Lamp(pyjamas, V(0.6f, 2.4f, -2.2f), 2.2f);

        Transform pillows = Group("Pillows");
        nook.Pillow = Put("Castle pillow", pillows);
        nook.Pillow.SetLocalPositionAndRotation(V(-0.98f, 1.12f, -2.62f), Quaternion.Euler(0f, 100f, 0f));
        nook.Host = Host(pillows, V(-0.5f, 0f, -2.7f), -80f, nook.Pillow);
        Lamp(pillows, V(-0.6f, 2.5f, -1.9f), 3f);

        Transform eye = Group("Eye");
        // Behind the edge of the leaf, at the height of whoever looks.
        nook.Peeper = Put("Castle peeper", eye);
        nook.Peeper.localPosition = V(-1.08f, 1.52f, 0.3f);
        nook.Eye = Named(nook.Peeper, "Eye");

        nook.Things = new[] { (Nook.Wall, wall), (Nook.Vent, vented), (Nook.Table, table), (Nook.Pyjamas, pyjamas), (Nook.Pillows, pillows), (Nook.Eye, eye) }.Select(t => new NookRoom.Thing { What = t.Item1, Root = t.Item2.gameObject }).ToArray();
        return nook;
    }

    static void Fill(Transform wall)
    {
        var box = wall.gameObject.AddComponent<BoxCollider>();
        (box.center, box.size) = (V(0f, 1.9f, -0.2f), V(3f, 3.8f, 0.44f));
    }

    // Stands still with both hands on the pillow.
    static Transform Host(Transform parent, Vector3 place, float turn, Transform pillow)
    {
        Transform host = Put("The Host", parent);
        host.SetLocalPositionAndRotation(place, Quaternion.Euler(0f, turn, 0f));
        (Vector3 at, Quaternion heading) = (host.position, host.rotation);
        var walker = host.gameObject.AddComponent<Walker>();
        walker.Find(Speaker.Host, Walker.Hold.Side);
        walker.Stand(at, heading, at + heading * V(walker.Apart(0), 0f, 0.02f), at + heading * V(walker.Apart(1), 0f, -0.02f), Quaternion.identity);
        for (int i = 0; i < 2; i++) walker.Hand(i, pillow.position + heading * V(i == 0 ? -0.24f : 0.24f, 0f, -0.03f), 0.4f);
        Object.DestroyImmediate(walker);
        return host;
    }

    // ---- Voices

    static void AddVoices(Moving moving, Evening evening, Gait host, CastleVoices.RoomVents[] vents, Transform viewer)
    {
        // They are not here, but whoever speaks has a face.
        Transform faces = new GameObject("Faces").transform;
        Face FaceOf(string model)
        {
            var face = Put(model, faces).gameObject.AddComponent<Face>();
            face.Find();
            return face;
        }
        Transform Mouth(Speaker who, Face face)
        {
            var mouth = new GameObject($"Voice of {who}");
            mouth.transform.SetParent(moving.transform, false);
            var voice = mouth.AddComponent<Voice>();
            (voice.Who, voice.Face, voice.Source) = (who, face, Sound(mouth, 1.5f));
            return mouth.transform;
        }
        var voices = moving.gameObject.AddComponent<CastleVoices>();
        (voices.Castle, voices.Story, voices.Rooms, voices.Viewer, voices.HostHead) = (moving, evening, vents, viewer, host.Walker.Head);
        Face bro = FaceOf("4 The gym bro");
        voices.Host = Mouth(Speaker.Host, host.Face);
        voices.Bro = Mouth(Speaker.Bro, bro);
        voices.Tourist = Mouth(Speaker.Tourist, FaceOf("3 The tiny tourist"));
        voices.Guest = Mouth(Speaker.Guest, bro);
        faces.gameObject.SetActive(false);
    }

    // ---- Small things

    static Transform Named(Component root, string name) => root.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == name) ?? throw new InvalidOperationException($"{root.name} has no {name}.");

    static Transform Put(string model, Transform parent)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{Model.Folder}/{model}.prefab");
        if (prefab == null) throw new FileNotFoundException($"There is no model {model}.");
        Transform item = ((GameObject)PrefabUtility.InstantiatePrefab(prefab)).transform;
        PrefabUtility.UnpackPrefabInstance(item.gameObject, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        item.SetParent(parent, false);
        return item;
    }

    static Transform Point(string name, Transform parent, Vector3 place, float turn)
    {
        Transform point = new GameObject(name).transform;
        point.SetParent(parent, false);
        point.SetLocalPositionAndRotation(place, Quaternion.Euler(0f, turn, 0f));
        return point;
    }

    static float Top(Transform thing) => thing.GetComponentsInChildren<Renderer>().Max(r => r.bounds.max.y);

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
