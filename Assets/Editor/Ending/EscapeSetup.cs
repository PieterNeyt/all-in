using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using static EndingScene;
using static Stonework;
using Object = UnityEngine.Object;

// Editor: makes the scene of the way out. The hall of frames is a wing in the yard of the castle, so walking outside is really walking outside.
public static class EscapeSetup
{
    const float ChairSeat = 0.54f, ChairX = 1.72f, PipAt = 9.6f;
    // The wing seen from the castle, and the dining hall far from everything.
    static readonly Vector3 Wing = V(22f, 0f, -21f), Table = V(0f, Land.Top, 400f);
    static readonly Color Candle = new Color(1f, 0.66f, 0.34f), Gold = new Color(1f, 0.74f, 0.4f), Cold = new Color(0.6f, 0.72f, 1f), Bulb = new Color(0.9f, 0.95f, 1f);

    [MenuItem("Hotel/Ending/Models")]
    public static void Models() => Debug.Log(EndingModels.MakeAll());

    [MenuItem("Hotel/Ending/Escape")]
    public static void Make() => Debug.Log(Build());

    public static string Build()
    {
        foreach (string id in new[] { "escape.last.1", "escape.bro.1", "escape.seat.1", "escape.liked.1", "escape.breakfast.1", "escape.included.1", "escape.morning.1" }) NeedsLine(id);
        var scene = new EndingScene("Escape");
        var game = new GameObject("Escape").AddComponent<EscapeGame>();
        var story = game.gameObject.AddComponent<Escape>();
        var show = game.gameObject.AddComponent<EscapeShow>();
        var hands = game.gameObject.AddComponent<HostHands>();
        var computer = game.gameObject.AddComponent<ComputerBody>();
        (story.Game, show.Game, show.Hands, computer.Game, hands.Gait) = (game, game, hands, game, scene.Host);
        show.Bodies = scene.Partner.Chain.Bodies.Select(b => b.Gait).ToArray();
        (show.View, show.Air, show.Dawn) = (scene.Partner.View, scene.Air, scene.Sun);
        (game.HostHead, computer.Bolts) = (scene.Host.Walker.Head, new Transform[2]);

        Transform castle = Group("Outside", null, Vector3.up * Land.Top), wing = Group("Wing", null, castle.position + Wing), dining = Group("Breakfast", null, Table);
        Frames(scene, wing, game, show, computer);
        LastCorridor(wing, game, story, show);
        Yard(scene, castle, game, story, show, computer);
        Breakfast(scene, dining, game, story, show);
        Weather(show);

        story.FarBehind = Point("Far behind", wing, V(16f, 0f, 10.5f), -90f);
        // The second one stands on the right of the first.
        story.Starts = new[]
        {
            Point("Start frames", wing, V(15.6f, 0f, 9.95f), -90f), Point("Start last door", wing, V(0.55f, 0f, 7.6f), 180f), Point("Start yard", wing, V(-1f, 0f, -3.4f), 180f), Point("Start breakfast", dining, V(-0.55f, 0f, -13.4f), 0f),
        };
        foreach (Transform start in story.Starts) StorySetup.Check(start);
        for (int i = 0; i < 2; i++) scene.Bodies[i].transform.SetPositionAndRotation(story.Starts[0].position + story.Starts[0].right * (i * 1.1f) + Vector3.up * 0.03f, story.Starts[0].rotation);

        scene.Tell(story, new AudioSource[0]);
        var screen = scene.Screen.gameObject.AddComponent<EscapeScreen>();
        (screen.Player, screen.Place, screen.Black, screen.Story, screen.Game) = (scene.Bodies[0], story.Starts[0], scene.Black, story, game);
        scene.Save();
        return $"{scene.Path}: {Object.FindObjectsByType<EscapeSpot>(FindObjectsInactive.Include).Length} things to touch";
    }

    static void Touch(EscapeGame game, Collider solid, EscapeWish what, int which = 0)
    {
        var spot = solid.gameObject.AddComponent<EscapeSpot>();
        (spot.Game, spot.What, spot.Which) = (game, what, which);
    }

    // ---- The hall of frames

    static void Frames(EndingScene scene, Transform wing, EscapeGame game, EscapeShow show, ComputerBody computer)
    {
        Transform hall = Put("Ending hall", wing), solid = Group("Solid", wing);
        const float half = EndingModels.Half, thick = EndingModels.Thick, far = EndingModels.Far, front = EndingModels.HallFront, back = EndingModels.HallBack, end = EndingModels.HallEnd, door = EndingModels.SideDoorAt, side = EndingModels.SideHalf, wayOut = EndingModels.DoorHalf;
        void Wall(float x0, float x1, float z0, float z1, float low = 0f, float top = 4f) => Box("Wall", solid, V((x0 + x1) / 2f, (low + top) / 2f, (z0 + z1) / 2f), V(x1 - x0, top - low, z1 - z0));
        Wall(-half - thick, end + thick, 0f, far + thick, -0.4f, 0f);
        Wall(-half - thick, -half, 0f, far + thick);
        Wall(-half, half + thick, far, far + thick);
        Wall(half, half + thick, 0f, door - side);
        Wall(half, half + thick, door + side, far);
        Wall(half, half + thick, door - side, door + side, EndingModels.SideHigh);
        Wall(half + thick, end + thick, front - thick, front);
        Wall(half + thick, end + thick, back, back + thick);
        Wall(end, end + thick, front, back);
        Wall(-half, -wayOut, 0f, thick);
        Wall(wayOut, half, 0f, thick);
        Wall(-wayOut, wayOut, 0f, thick, EndingModels.DoorHigh);

        // Everybody who ever stayed, so close together that they almost touch.
        Transform frames = Group("Frames", wing);
        const string sitter = "Portrait gallery sitter ", painting = "Portrait gallery painting ";
        WallFace behind = new WallFace(V(0f, 0f, back), Vector3.right, Vector3.back), before = new WallFace(V(0f, 0f, front), Vector3.right, Vector3.forward), last = new WallFace(V(end, 0f, 0f), Vector3.forward, Vector3.left);
        void Hang(WallFace wall, string name, float u, float v)
        {
            RoomPlan.Spot spot = wall.Spot(name, u, v, 0.045f);
            Put(spot.Name, frames, spot.At, spot.Turn);
        }
        int next = 0;
        for (float u = 3.3f; u < end - 0.7f; u += 1.36f)
        {
            if (Mathf.Abs(u - PipAt) > 1.2f) Hang(behind, next % 4 == 3 ? painting + (1 + next % 5) : sitter + (1 + next * 3 % 10), u, 1.62f + next % 3 * 0.1f);
            Hang(before, next % 4 == 1 ? painting + (1 + (next + 2) % 5) : sitter + (1 + (next * 3 + 5) % 10), u + 0.3f, 1.65f + (next + 1) % 3 * 0.1f);
            next++;
        }
        Hang(last, sitter + 4, 10.5f, 1.7f);
        Fix(hall);
        Fix(frames);

        Transform painted = Painted(wing, behind.At(PipAt, 0f, 0.045f), 180f, 0f);
        var brass = new Sculpt();
        brass.Box(Paint.Of("#b0904c", 0.5f, 0.6f), V(0f, 0f, 0.006f), V(0.31f, 0.045f, 0.006f), 0.004f, null, 1);
        Transform plate = Part("Plate", wing, behind.At(PipAt, 0.265f, 0.15f), brass.ToMesh("Plate"));
        var words = new Ink(4);
        words.Write(new Pen { Color = new Color(0.03f, 0.02f, 0.01f), Lean = 0.05f, Shake = 0.05f }, "Pip. Held very still.", H(-0.3f, 0.03f), 0.0052f, 0.6f, true);
        Part("Words", plate, V(0f, 0f, -0.002f), words.ToMesh(null));

        // It lies on the floor and looks at him.
        Transform body = Group("Camera of Pip", wing, V(PipAt + 0.25f, 0.012f, front + 0.75f));
        body.localRotation = Quaternion.Euler(-17f, -5f, 0f);
        var camera = body.gameObject.AddComponent<PipCamera>();
        Put("Cellar camera", body);
        (camera.Game, game.Camera, camera.Pip) = (game, camera, Group("Middle of Pip", painted, V(0f, 1.1f, 0f)));
        var touched = body.gameObject.AddComponent<BoxCollider>();
        (touched.center, touched.size, camera.Solid) = (V(0f, 0.06f, 0f), V(0.32f, 0.2f, 0.28f), touched);
        Touch(game, touched, EscapeWish.TakeCamera, -1);
        camera.Flash = Lamp("Flash", body, V(0f, 0.1f, 0.07f), Bulb, 15f, 160f);
        (camera.Flash.type, camera.Flash.spotAngle, camera.Flash.innerSpotAngle, camera.Flash.shadows, camera.Flash.enabled) = (LightType.Spot, 112f, 60f, LightShadows.Soft, false);
        camera.Studio = PhotoSets.Build(body);
        // Whoever holds it can give it away.
        for (int i = 0; i < 2; i++) Touch(game, scene.Bodies[i].GetComponent<CharacterController>(), EscapeWish.TakeCamera, i);

        // The hinge is on the side of the way out, so that the open leaf lies against the wall of the corridor.
        Transform leaf = Group("Bolt door", wing, V(half - 0.03f, 0f, door - side + 0.01f));
        leaf.localRotation = Quaternion.Euler(0f, -90f, 0f);
        Put("Ending bolt door", leaf);
        (show.LastDoor, show.Bolts) = (leaf, new Transform[2]);
        var shut = new List<Collider> { Box("Shut", wing, V(half, 1.2f, door), V(0.12f, 2.4f, side * 2f)) };
        foreach ((int which, float y) in new[] { (EscapeRules.HighBolt, EndingModels.HighBolt), (EscapeRules.LowBolt, EndingModels.LowBolt) })
        {
            show.Bolts[which] = Group("Bolt", leaf, V(side * 2f - 0.14f, y, -EndingModels.LeafThick / 2f));
            Put("Ending bolt", show.Bolts[which]);
            BoxCollider reach = Box("Bolt to touch", leaf, V(side * 2f - 0.35f, y + 0.02f, -0.3f), V(0.7f, 0.16f, 0.5f));
            Touch(game, reach, EscapeWish.Slide, which);
            shut.Add(reach);
            computer.Bolts[which] = Point("At the bolt", wing, V(EndingModels.HallStart + 0.62f, 0f, door + (which == EscapeRules.HighBolt ? 0.45f : -0.2f)), -90f);
        }
        show.LastDoorShut = shut.ToArray();
        show.Halls = new[] { wing.gameObject };
    }

    // The big frame, and he in it: true size and almost flat.
    public static Transform Painted(Transform parent, Vector3 place, float turn, float shut)
    {
        Transform frame = Put("Portrait gallery empty frame", parent, place, turn), pip = Put(EndingModels.Pip.Name, frame, V(0f, 0.6f, 0.07f));
        Shut(pip, shut);
        pip.localScale = V(1f, 1f, 0.12f);
        return frame;
    }

    // ---- He who holds the door

    static void LastCorridor(Transform wing, EscapeGame game, Escape story, EscapeShow show)
    {
        Transform corridor = Group("Last corridor", wing);
        // It wants to fall shut and leans against his shoulder.
        Transform door = Group("Last door", corridor, V(EndingModels.DoorHalf - 0.01f, 0f, 0.06f));
        door.localRotation = Quaternion.Euler(0f, 104f, 0f);
        Put("Ending last door", door);
        Box("Leaf", door, V(EndingModels.DoorHalf - 0.02f, 1.2f, 0f), V(EndingModels.DoorHalf * 2f - 0.05f, 2.4f, 0.1f));

        Transform sits = Point("Bro", corridor, V(0.4f, 0f, -0.28f), 180f);
        Put("Dining hall chair", sits);
        Transform hand = Limb(Bro(sits), "Hand R");
        (show.BroAtDoor, story.BroPlace) = (sits.gameObject, sits);
        show.Sandwich = Put("Ending sandwich", sits);
        show.Sandwich.position = hand.position + sits.forward * 0.07f + Vector3.down * 0.05f;

        Transform table = Put("Ending small table", corridor, V(0.13f, 0f, -1.12f), 180f);
        Put("Place setting", table, V(0f, 0.747f, -0.05f), 180f);
        Box("Table", table, V(0f, 0.38f, 0f), V(0.54f, 0.76f, 0.5f));

        // On the wall beside him, seen from the corridor.
        Transform marks = Part("A hundred marks", corridor, V(-EndingModels.Half + 0.022f, 0.62f, 0.85f), EndingModels.Marks().ToMesh(null));
        marks.localRotation = Quaternion.Euler(0f, -90f, 0f);

        // Nobody walks through him; whoever wants past uses this.
        Touch(game, Box("Past him", corridor, V(0f, 1.25f, 0f), V(EndingModels.DoorHalf * 2f, 2.5f, 1f)), EscapeWish.Pass);
        Touch(game, Box("Hand to touch", corridor, sits.localPosition + V(-0.1f, 0.72f, -0.46f), V(0.4f, 0.24f, 0.3f)), EscapeWish.Sandwich);
        game.Inside = Point("Inside", corridor, V(-0.35f, 0f, 1.7f), 180f);
        game.Beside = Point("Beside him", corridor, V(-0.72f, 0f, -0.35f), 100f);
        game.Outside = Point("Outside", corridor, V(-1.15f, 0f, -2.1f), 180f);
        show.Doorway = Point("Doorway", corridor, Vector3.zero, 0f);
        StorySetup.Check(game.Inside);

        // Only so much that the marks can be read; the rest of the light comes from outside.
        Lamp("Cold air", corridor, V(-0.7f, 2f, 1.5f), Cold, 5f, 1.3f);
    }

    // Asleep, one would think.
    static Transform Bro(Transform chair)
    {
        Transform bro = Put("4 The gym bro", chair);
        Sit(bro, V(0f, ChairSeat, 0.02f), false);
        Shut(bro, 1f);
        Transform head = Limb(bro, "Head"), napkin = Put("Ending napkin", chair);
        head.localRotation *= Quaternion.Euler(9f, 0f, 0f);
        napkin.position = head.position + chair.forward * 0.2f + Vector3.down * 0.02f;
        return bro;
    }

    // ---- The yard

    static void Yard(EndingScene scene, Transform root, EscapeGame game, Escape story, EscapeShow show, ComputerBody computer)
    {
        Transform castle = Put("Castle film", root), land = Put("Land film", root, Vector3.down * Land.Top);
        Fix(castle);
        Fix(land);
        show.Gates = new[] { Limb(castle, "Gate L"), Limb(castle, "Gate R") };
        show.CastleDoors = new[] { Limb(castle, "Door L"), Limb(castle, "Door R") };
        foreach (Transform moving in show.Gates.Concat(show.CastleDoors))
        {
            foreach (Transform part in moving.GetComponentsInChildren<Transform>(true)) part.gameObject.isStatic = false;
            moving.localRotation = Quaternion.identity;
        }

        Transform solid = Group("Solid", root);
        Box("Ground", solid, V(0f, -0.5f, -28f), V(110f, 1f, 74f));
        Box("Front", solid, V(0f, 8f, -5f), V(26f, 16f, 10f));
        foreach (float side in Sides)
        {
            Box("Wing", solid, V(side * 23f, 8f, 1f), V(22f, 16f, 12f));
            Box("Corner tower", solid, V(side * 31.5f, 5f, -3f), V(5.4f, 10f, 5.4f));
            Box("Stair tower", solid, V(side * 6.7f, 5f, -12.6f), V(3f, 10f, 3f));
            Box("Pillar", solid, V(side * 3.5f, 5f, -12f), V(0.9f, 8f, 0.9f));
            // As far as the first piece of the yard wall.
            Box("Gate tower", solid, V(side * 5.9f, 5f, -44f), V(4.7f, 10f, 3.7f));
            // Behind the corner towers the ground ends.
            Box("Behind the castle", solid, V(side * 39f, 5f, -3f), V(10f, 10f, 1f));
            // The wall around the yard, in straight pieces.
            for (float angle = 11f; angle < 100f; angle += 9f)
            {
                float turn = 180f - side * (angle + 4.5f);
                Box("Yard wall", solid, Quaternion.Euler(0f, turn, 0f) * V(0f, 3f, 44f), V(7.4f, 6f, 1.6f), turn);
            }
        }
        for (int i = 0; i < 12; i++) Box("Step", solid, V(0f, 0.125f * (i + 1), -13f), V(2f * (8.4f - i * 0.38f), 0.25f * (i + 1), 2f * (7.2f - i * 0.42f)));
        Box("Castle door", solid, V(0f, 5f, -12.4f), V(5f, 4.4f, 0.8f));

        BoxCollider gate = Box("Gate to push", solid, V(1f, 1.6f, -44f), V(4.4f, 3.2f, 0.5f)), rest = Box("Gate", solid, V(-2.2f, 1.6f, -44f), V(2.2f, 3.2f, 0.5f));
        Touch(game, gate, EscapeWish.Hold, (int)EscapeGrip.Gate);
        show.GateShut = new Collider[] { gate, rest };
        // Nobody walks home.
        Box("Road", solid, V(0f, 2f, -47f), V(14f, 4f, 0.5f));

        Transform post = Put("Ending wheel post", root, V(-4.6f, 0f, -41f), 180f);
        Box("Post", post, V(0f, 1f, 0.33f), V(0.7f, 2f, 0.5f));
        show.Wheel = Put("Ending wheel", post, V(0f, EndingModels.WheelHigh, 0f));
        // From the side where you read it, its right is +x.
        foreach (float side in Sides)
            Touch(game, Box("Wheel to turn", post, V(side * 0.3f, EndingModels.WheelHigh, 0f), V(0.6f, 1.2f, 0.18f)), EscapeWish.Hold, (int)(side > 0f ? EscapeGrip.WheelRight : EscapeGrip.WheelLeft));
        computer.Wheel = Point("At the wheel", root, V(-4.75f, 0f, -40.15f), 180f);
        computer.Gate = Point("At the gate", root, V(1.3f, 0f, -43.1f), 180f);

        Transform van = Put("Van", root, V(4.4f, 0f, -33f), 186f);
        Box("Van solid", van, V(0f, 1.1f, 0f), V(1.95f, 2.2f, 4.8f));
        game.VanSeats = new Sitting[2];
        for (int i = 0; i < 2; i++)
        {
            float side = scene.Bodies[i].Who == Speaker.Driver ? -1f : 1f;
            game.VanSeats[i] = scene.Seat(i, van, V(side * 0.43f, Van.Seat, 0.66f), 0f, V(side * 1.55f, 0.02f, 0.66f), side < 0f);
            Touch(game, Box("Door of the van", van, V(side * 1.02f, 1.1f, 0.55f), V(0.16f, 1.7f, 1.3f)), EscapeWish.Sit, i);
        }

        foreach (float side in Sides)
        {
            Lamp("Torch light", root, V(side * 6.6f, 2.5f, -40f), Candle, 9f, 7f);
            foreach (float z in new[] { -40f, -32f }) Put("Torch film", root, V(side * 6.6f, 0f, z));
            Lamp("Door lantern", root, V(side * 3.9f, 6.6f, -15.4f), Candle, 15f, 18f);
        }
        foreach ((string car, float x, float z, float turn) in new[] { ("blue", -12.5f, -30f, 24f), ("cream", -17f, -28f, 31f), ("red", -21.5f, -25.5f, 38f) })
        {
            Put($"Old car {car} film", root, V(x, 0f, z), turn);
            Box("Car", solid, V(x, 0.8f, z), V(1.9f, 1.6f, 4.3f), turn);
        }
        Put("Dead tree film", root, V(-27f, 0f, -26f), 100f, 1.2f);
        Put("Fountain film", root, V(13f, 0f, -33f));
        Box("Fountain", solid, V(13f, 0.6f, -33f), V(4f, 1.2f, 4f));

        (story.OnStairs, game.Landing) = (Point("On the stairs", root, V(2.4f, 3f, -14.9f), 180f), Point("Before the door", root, V(0f, 3f, -14.4f), 0f));
        foreach (Transform point in new[] { game.Outside, story.OnStairs, game.Landing, computer.Gate, computer.Wheel, game.VanSeats[0].transform, game.VanSeats[1].transform }) StorySetup.Check(point);
        show.Yard = new[] { root.gameObject };
    }

    // ---- Breakfast

    static void Breakfast(EndingScene scene, Transform root, EscapeGame game, Escape story, EscapeShow show)
    {
        var room = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Rooms/Dining hall.prefab"));
        PrefabUtility.UnpackPrefabInstance(room, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        room.transform.SetParent(root, false);
        // The ways out are shut now.
        foreach (string port in new[] { "Hall", "Previous", "Next" }) Box("Shut door", room.GetComponent<Room>().At(port), V(0f, 1.9f, -0.25f), V(3f, 3.8f, 0.4f));
        Transform[] parts = room.GetComponentsInChildren<Transform>(true);

        // Under the domes there was something after all.
        string[] dishes = { "Dish bird", "Dish fish pie", "Dish jelly castle", "Dish bird" };
        Transform[] domes = parts.Where(t => t.name == "Dome" && t.parent.name == "Things").ToArray();
        for (int i = 0; i < domes.Length; i++)
        {
            Put(dishes[i % dishes.Length], root, root.InverseTransformPoint(domes[i].position), 90f);
            Object.DestroyImmediate(domes[i].gameObject);
        }

        // Two in the middle are free.
        Transform guests = Group("Guests", root);
        var free = new[] { (at: V(-ChairX, 0f, -0.075f), turn: 90f), (at: V(ChairX, 0f, -0.075f), turn: -90f) };
        for (int i = 0; i < 16; i++)
        {
            float side = i % 2 == 0 ? -1f : 1f, z = 1f + (i / 2 - 3.5f) * 2.15f;
            if (Mathf.Abs(z - free[0].at.z) < 0.1f) continue;
            Transform guest = Put(EndingModels.Guests[(i * 2 + i / 3) % EndingModels.Guests.Length].Name, guests, Vector3.zero, side * -90f);
            Sit(guest, V(side * (ChairX - 0.02f), ChairSeat, z), false);
            Limb(guest, "Head").localRotation *= Quaternion.Euler(0f, side * (z < 0f ? 24f : -24f), 0f);
        }
        // The chair from the doorway is back at the table, and Pip has one too.
        Transform his = Group("Chair of the bro", guests, V(-0.62f, 0f, -8.75f)), pips = Group("Chair of Pip", guests, V(0.62f, 0f, -8.75f));
        foreach (Transform chair in new[] { his, pips })
        {
            Put("Dining hall chair", chair);
            Box("Chair", chair, V(0f, 0.6f, 0f), V(0.8f, 1.2f, 0.75f));
        }
        Bro(his);
        Transform frame = Put("Ending small frame", pips, V(0f, ChairSeat, -0.12f)), pip = Put(EndingModels.Pip.Name, frame, V(0f, 0.05f, 0.012f));
        frame.localRotation = Quaternion.Euler(-8f, 0f, 0f);
        pip.localScale = V(0.5f, 0.5f, 0.05f);

        game.TableSeats = new Sitting[4];
        for (int seat = 0; seat < 2; seat++)
        {
            (Vector3 at, float turn) = free[seat];
            float side = Mathf.Sign(at.x);
            for (int body = 0; body < 2; body++) game.TableSeats[body * 2 + seat] = scene.Seat(body, root, at + Vector3.up * ChairSeat, turn, at + V(side * 0.95f, 0.02f, 0f), false);
            Touch(game, Box("Free chair", root, at + V(side * 0.05f, 1f, 0f), V(0.92f, 2.02f, 0.84f)), EscapeWish.Sit, seat);
        }
        foreach (Sitting seat in game.TableSeats) StorySetup.Check(seat.transform);

        story.AtTable = Point("At his table", root, V(0f, 0f, 11.2f), 180f);
        show.HostSeat = Point("Seat of the host", root, V(0f, 0.72f, 11.15f), 180f);
        show.ClockAt = Point("Clock", root, V(0f, 4f, -15f), 0f);
        show.Windows = parts.Where(t => t != null && t.name == "Windows").Select(t => Panes(t.GetComponent<MeshFilter>())).ToArray();
        if (show.Windows.Length == 0) throw new InvalidOperationException("The dining hall has no windows.");
        show.SunLamps = new[] { V(-6.6f, 4.6f, 3f), V(6.6f, 4.6f, -3.4f), V(0f, 4.6f, 13.6f), V(0f, 7f, -13f) }.Select(at => Lamp("Sun", root, at, Gold, 15f, 60f)).ToArray();
        show.Dining = new[] { root.gameObject };
    }

    // The glass once more, just in front of itself, so that it can change its colour.
    static MeshFilter Panes(MeshFilter windows)
    {
        Mesh mesh = windows.sharedMesh;
        var surfaces = new List<Vector4>();
        mesh.GetUVs(0, surfaces);
        (Vector3[] points, Vector3[] normals, Color[] colors) = (mesh.vertices, mesh.normals, mesh.colors);
        int[] triangles = mesh.GetTriangles(0);
        // Only the glass shines.
        int[] lit = triangles.Where((_, i) => surfaces[triangles[i / 3 * 3]].z > 0.5f).ToArray();
        if (lit.Length == 0) throw new InvalidOperationException("No glass in the windows of the dining hall.");
        var glass = new Mesh { name = "Panes", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
        glass.SetVertices(lit.Select(i => points[i] + normals[i] * 0.004f).ToArray());
        glass.SetNormals(lit.Select(i => normals[i]).ToArray());
        glass.SetColors(lit.Select(i => colors[i]).ToArray());
        glass.SetUVs(0, lit.Select(i => surfaces[i]).ToArray());
        glass.SetUVs(2, new Vector4[lit.Length]);
        glass.SetTriangles(Enumerable.Range(0, lit.Length).ToArray(), 0);
        glass.RecalculateBounds();
        return Part("Sun in the windows", windows.transform, Vector3.zero, glass).GetComponent<MeshFilter>();
    }

    // ---- The light

    static void Weather(EscapeShow show)
    {
        show.In = new EscapeShow.Weather
        {
            Mist = new Color(0.012f, 0.01f, 0.012f), Glow = new Color(0.012f, 0.01f, 0.012f),
            Sky = new Color(0.022f, 0.022f, 0.032f), Equator = new Color(0.018f, 0.017f, 0.024f), Ground = new Color(0.012f, 0.01f, 0.012f),
            Density = 0.012f, Floor = Land.Top, Height = 14f, Light = 0.02f,
        };
        // Almost light, and everything wet.
        show.Out = new EscapeShow.Weather
        {
            Mist = new Color(0.17f, 0.18f, 0.24f), Glow = new Color(0.42f, 0.32f, 0.3f),
            Sky = new Color(0.26f, 0.29f, 0.42f), Equator = new Color(0.2f, 0.19f, 0.25f), Ground = new Color(0.07f, 0.065f, 0.075f),
            Density = 0.013f, Floor = Land.Top - 1f, Height = 8f, Light = 0.55f,
        };
        // The sun is not up yet, but behind the gate it is already less dark.
        show.Dawn.transform.rotation = Quaternion.Euler(16f, 18f, 0f);
        (show.Dawn.color, show.Dawn.shadows) = (new Color(0.72f, 0.7f, 0.9f), LightShadows.None);
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
        Sky("Escape", new Color(0.04f, 0.055f, 0.14f), new Color(0.52f, 0.36f, 0.38f), new Color(0.09f, 0.09f, 0.16f));
    }
}
