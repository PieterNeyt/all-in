using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

// Editor: makes the scene of the kitchen and the Guest Comfort Room from the finished rooms. No light is baked: the rooms carry their own.
public static class BelowSetup
{
    const string ScenePath = "Assets/Scenes/Below.unity", Look = "Assets/Settings/Below.asset";
    static readonly string[] Sounds =
    {
        "Cauldron", "Hook rail", "Bell", "Body dragged", "Chain tied", "Barrel knock", "Cage rattles", "Chain clink", "Rack wheel", "Bone cracks", "Wet slap", "Door lock", "Far steps", "Creak", "Door shuts", "Key picked up",
        "Cutlery", "Lever pulled", "Lever falls back", "Slab sinks", "Press turns", "Press lands", "Lid shuts", "Lid opens", "Cold door opens", "Cold door shuts", "Let loose", "Steps come down", "Host step", "Chalk writes", "Music caught", "Room kitchen", "Host close", "Blade swings", "Music host", "Blood drip",
    };

    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

    [MenuItem("Hotel/Below/Scene")]
    public static void Build()
    {
        if (EditorApplication.isPlaying) throw new InvalidOperationException("Not while the game runs.");
        // Before anything is thrown away.
        foreach (string group in new[] { "caught", "cooking", "coming", "now", "leaving" }) Lines.ByGroup("below." + group);
        Prefab("Blood pool");
        CellarDress.OfBelow();

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        HallScene.Darkness(Look);

        Room kitchen = StorySetup.Load("Kitchen"), comfort = StorySetup.Load("TortureRoom"), corridor = StorySetup.Load("Arched corridor");
        Door comfortDoor = StorySetup.NewDoor("Door to Guest Comfort", new Vector2(2.4f, 3f), 0f), outDoor = StorySetup.NewDoor("Door out", new Vector2(2.4f, 3f), 0f);
        var castle = new GameObject("Castle").AddComponent<Fixed>();
        castle.First = kitchen;
        castle.Links = new[] { StorySetup.Link(comfort, "Previous", kitchen, "Next", comfortDoor), StorySetup.Link(corridor, "Previous", comfort, "Next", outDoor) };
        castle.Place();
        if (Vector3.Distance(comfort.transform.position, BelowMap.Comfort) > 0.02f || comfort.transform.forward.z < 0.999f) throw new InvalidOperationException($"The comfort room lies at {comfort.transform.position}, the rules say {BelowMap.Comfort}.");
        StorySetup.Hang(comfortDoor, StorySetup.Leaf(comfort, "Previous"));
        StorySetup.Hang(outDoor, StorySetup.Leaf(corridor, "Previous"));
        StorySetup.Leaf(kitchen, "Next").gameObject.SetActive(false);
        StorySetup.Leaf(comfort, "Next").gameObject.SetActive(false);
        foreach ((Room room, string port) in new[] { (kitchen, "Previous"), (kitchen, "Hall"), (comfort, "Hall"), (corridor, "Hall"), (corridor, "Next") }) Box("Shut", room.At(port), V(0f, 1.9f, -0.25f), V(3f, 3.8f, 0.4f));
        (comfortDoor.Now.IsLocked, outDoor.Now.IsLocked) = (true, true);
        foreach (Light lamp in corridor.Lamps) lamp.shadows = LightShadows.None;

        Player player = HallScene.Me();
        if (player.Who != Speaker.Driver) throw new InvalidOperationException("The rules count on the big one as the first body.");
        (Canvas canvas, Image black) = HallScene.Words(player, out _);
        Partner partner = PlaySetup.AddPartner(player, BelowMap.Places[BelowMap.Entry] + Vector3.back * 1.1f, 90f);
        castle.Eye = partner.View.transform;
        Gait host = StorySetup.AddHost();
        foreach (OwnBody body in partner.Chain.Bodies) StorySetup.AddVoice(body.Gait, body.Player.Who);

        var root = new GameObject("Below").transform;
        var story = root.gameObject.AddComponent<Below>();
        var game = root.gameObject.AddComponent<BelowGame>();
        (story.Game, story.Players, story.Chain, story.HostBody) = (game, partner.Bodies.ToList(), partner.Chain, host.transform);
        (story.ComfortDoor, story.OutDoor, story.WayDoors) = (comfortDoor, outDoor, new[] { comfortDoor, outDoor });
        Transform At(string name, Vector3 place, float turn)
        {
            Transform point = new GameObject(name).transform;
            point.SetParent(root, false);
            point.SetPositionAndRotation(place, Quaternion.Euler(0f, turn, 0f));
            return point;
        }
        Vector3 C(float x, float y, float z) => BelowMap.Comfort + V(x, y, z);
        story.Starts = new[]
        {
            At("Start kitchen", BelowMap.Places[BelowMap.Entry], 90f), At("Start tool", BelowMap.Places[BelowMap.In], 90f), At("Start first", C(-4.4f, 0f, -3.3f), 0f), At("Start second", C(-4.4f, 0f, -3.3f), 0f),
            At("Start maiden", C(-3.3f, 0f, 3.4f), 0f), At("Start out", C(4.4f, 0f, -3.2f), 90f),
        };

        Hurt[] hurts = AddHurts(partner, game, At("Foot care", C(6.55f, 0f, -0.55f), 270f), comfort);
        (game.Story, game.Hurts, game.Own) = (story, hurts, partner.Chain.Bodies);
        game.Rail = Kitchen.RailPath.Select(kitchen.transform.TransformPoint).ToArray();
        // The hips, on the bed that is 0.81 m high.
        game.Bed = At("On the rack", C(-1f, 0.95f, -0.1f), 90f);

        var actor = new GameObject("Host actor").AddComponent<HostActor>();
        (actor.Story, actor.Gait, actor.Viewer) = (story, host, At("What the host looks at", V(0f, 1.7f, 3f), 0f));
        AddStage(canvas, story, partner.Chain);

        Bleeding blade = Pool("Blood below the blade", comfort, V(3.85f, 0f, 3.2f), 5f), press = Pool("Blood below the press", comfort, V(-6f, 0f, 5f), 5f);
        AddShow(root, game, story, actor, kitchen, comfort, outDoor, blade, press);
        Bleeding weeping = Decorate(kitchen, comfort);
        AddSteps(partner, host);

        NetStage stage = NetSetup.AddStage(partner, new[] { comfortDoor, outDoor }, new (Gait, Behaviour)[0], null);
        (stage.Story, stage.Hurts, stage.Blood) = (story, hurts, new[] { blade, press, weeping });
        // For a guest NetStage switches the thoughts of the friends off. Nobody is here, so it gets a head that never wakes up.
        var nobody = new GameObject("No friends");
        nobody.SetActive(false);
        stage.Cast = nobody.AddComponent<NpcCast>();

        var arrive = canvas.gameObject.AddComponent<BelowArrive>();
        (arrive.Player, arrive.Place, arrive.Black, arrive.Story, arrive.Game) = (player, story.Starts[0], black, story, game);
        black.transform.SetAsLastSibling();
        new GameObject("Pause").AddComponent<Pause>();
        Mixer mixer = MixerSetup.Add();
        foreach (string sound in Sounds)
            if (!mixer.Clips.Any(c => c.name.TrimEnd(' ', '1', '2', '3', '4') == sound)) throw new FileNotFoundException($"The mixer has no sound {sound}.");

        Check(story, partner);
        if (!EditorSceneManager.SaveScene(scene, ScenePath)) throw new IOException($"Could not save {ScenePath}.");
        if (!EditorBuildSettings.scenes.Any(s => s.path == ScenePath)) EditorBuildSettings.scenes = EditorBuildSettings.scenes.Append(new EditorBuildSettingsScene(ScenePath, true)).ToArray();
    }

    // ---- The players

    static Hurt[] AddHurts(Partner partner, BelowGame game, Transform seat, Room comfort)
    {
        var hurts = new Hurt[2];
        for (int i = 0; i < 2; i++)
        {
            GameObject body = partner.Bodies[i].gameObject;
            // Before Hurt: the first one on the object is the one that is touched.
            var friend = body.AddComponent<BelowFriend>();
            hurts[i] = body.AddComponent<Hurt>();
            (friend.Game, friend.Hurt, friend.Body) = (game, hurts[i], i);
            (hurts[i].Player, hurts[i].Body, hurts[i].Chain, hurts[i].Seat) = (partner.Bodies[i], partner.Chain.Bodies[i], partner.Chain, seat);
        }
        (hurts[0].Other, hurts[1].Other) = (hurts[1], hurts[0]);
        Solid(comfort, "Foot care").gameObject.AddComponent<BelowSeat>().Hurts = hurts;
        // Whoever gets up lands in front of the chair.
        Object.DestroyImmediate(Solid(comfort, "Foot bath").gameObject);
        return hurts;
    }

    static void AddStage(Canvas canvas, Below story, Chain chain)
    {
        var stage = canvas.gameObject.AddComponent<Stage>();
        (stage.Story, stage.Chain, stage.Room) = (story, chain, new AudioSource[0]);
        stage.Black = StorySetup.Dark(canvas.transform, "Blink");
        stage.Box = new GameObject("Box").AddComponent<Image>();
        Arrival.Lay(stage.Box.rectTransform, canvas.transform, Vector2.zero, Vector2.zero);
        stage.Box.color = new Color(0f, 0f, 0f, 0.62f);
        stage.Words = Arrival.Letters("Words", canvas.transform, 27, Vector2.zero, Vector2.zero);
        stage.Words.verticalOverflow = VerticalWrapMode.Overflow;
        (stage.Words.supportRichText, stage.Words.text) = (true, "");
        (stage.Box.enabled, stage.Words.enabled) = (false, false);
        // Nobody bangs here.
        stage.Bangs = StorySetup.Sound(new GameObject("Bangs"), 1f);
    }

    static void AddSteps(Partner partner, Gait host)
    {
        var steps = new GameObject("Bloody soles").AddComponent<BloodSteps>();
        GameObject sole = Prefab("Blood sole");
        steps.Gaits = partner.Chain.Bodies.Select(b => b.Gait).Append(host).ToArray();
        steps.SoleMesh = sole.GetComponentInChildren<MeshFilter>().sharedMesh;
        steps.Blood = sole.GetComponentInChildren<MeshRenderer>().sharedMaterial;
    }

    // ---- The machines

    static void AddShow(Transform root, BelowGame game, Below story, HostActor actor, Room kitchen, Room comfort, Door outDoor, Bleeding blade, Bleeding press)
    {
        void Touch(GameObject on, BelowUse use)
        {
            var thing = on.AddComponent<BelowThing>();
            (thing.What, thing.Game) = (use, game);
        }
        // Something to touch, a little larger than what is seen.
        void Hold(string name, Vector3 place, Vector3 size, BelowUse use) => Touch(Box(name, root, place, size).gameObject, use);
        Transform Spot(Room room, string name) => room.transform.Find("Spots/" + name);

        var show = root.gameObject.AddComponent<BelowShow>();
        (show.Game, show.Story, show.Actor, show.Gaze, show.Exit) = (game, story, actor, actor.Viewer, outDoor.transform);
        show.KitchenShadows = kitchen.Lamps.Where(l => l.shadows != LightShadows.None).ToArray();
        show.ComfortShadows = comfort.Lamps.Where(l => l.shadows != LightShadows.None).ToArray();
        if (show.KitchenShadows.Length != 2 || show.ComfortShadows.Length != 2) throw new InvalidOperationException("More than two lamps with a shadow in a room.");

        // The kitchen.
        Solid(kitchen, "Floor").gameObject.AddComponent<Ground>().Floor = Floor.Tiles;
        BoxCollider trolley = Solid(kitchen, "Trolley");
        // Only its top, so that one can sit below it.
        trolley.transform.localPosition = new Vector3(trolley.transform.localPosition.x, 0.9f, trolley.transform.localPosition.z);
        trolley.size = new Vector3(trolley.size.x, 0.2f, trolley.size.z);
        show.Hung = kitchen.Things.Cast<Transform>().Where(t => t.name.StartsWith("Kitchen shape") || t.name == "Kitchen hook").ToArray();
        if (show.Hung.Length != BelowLook.Hooks) throw new InvalidOperationException($"{show.Hung.Length} things hang on the rail instead of {BelowLook.Hooks}.");
        Transform[] curtains = Things(kitchen, "Kitchen strips");
        (show.StripsOut, show.StripsIn) = (Strips(curtains[0]), Strips(curtains[1]));
        (show.Range, show.Waiter) = (Things(kitchen, "Kitchen range")[0], Things(kitchen, "Kitchen dumb waiter")[0]);
        show.ColdDoor = Part(Things(kitchen, "Kitchen cold door")[0], "Door");
        show.ColdDoor.localRotation = Quaternion.identity;
        show.ColdSolid = Box("Leaf", show.ColdDoor, V(0.55f, 1.13f, 0.03f), V(1.2f, 2.2f, 0.14f));
        Touch(show.ColdSolid.gameObject, BelowUse.Cold);
        Hold("Bell for the host", show.Waiter.TransformPoint(V(0.7f, 1.2f, 0.05f)), V(0.3f, 0.45f, 0.12f), BelowUse.Bell);
        // On the wall above the ice, where only the tall one gets.
        show.Key = new GameObject("Key").transform;
        show.Key.SetParent(kitchen.transform, false);
        show.Key.localPosition = V(5.67f, 2.35f, 4.46f);
        Put("Puzzle key", show.Key, Vector3.zero, Quaternion.LookRotation(Vector3.down, Vector3.back));
        Hold("Around the key", show.Key.position, V(0.35f, 0.45f, 0.14f), BelowUse.Key);
        show.Cleaver = Part(Things(kitchen, "Kitchen block")[0], "Cleaver");
        Hold("Around the cleaver", Spot(kitchen, "Cleaver").position, V(0.5f, 0.3f, 0.5f), BelowUse.Cleaver);
        Touch(comfortLeaf(story.ComfortDoor), BelowUse.Door);

        // The comfort room.
        (show.Blade, show.BladeBlood) = (Part(Things(comfort, "TortureRoom blade")[0], "Blade"), blade);
        (show.Press, show.PressBlood) = (Part(Things(comfort, "TortureRoom press")[0], "Press"), press);
        // From the points of the spikes, that are 0.86 m high when it is down: the big one fits below it on all fours.
        Box("Spikes", show.Press, V(0f, -0.3f, 0f), V(2.7f, 0.48f, 2.7f));
        show.Lid = Part(Things(comfort, "TortureRoom maiden")[0], "Lid");
        Touch(Box("Leaf", show.Lid, V(0.59f, 1.16f, 0.06f), V(1.18f, 2.1f, 0.2f)).gameObject, BelowUse.Lid);
        Transform[] levers = Things(comfort, "TortureRoom lever");
        (show.ArmA, show.ArmB) = (Part(levers[0], "Lever"), Part(levers[1], "Lever"));
        if (Vector3.Distance(levers[0].position, Spot(comfort, "Lever A").position) > 0.1f) throw new InvalidOperationException("The levers changed places.");
        // Down to where somebody looks who crawls below the press.
        Hold("Around lever A", Spot(comfort, "Lever A").position + V(0f, -0.25f, 0f), V(0.4f, 1.3f, 0.5f), BelowUse.LeverA);
        Hold("Around lever B", Spot(comfort, "Lever B").position, V(0.5f, 0.8f, 0.4f), BelowUse.LeverB);
        show.Plate = Part(Things(comfort, "TortureRoom foot plate")[0], "Plate");
        Transform rack = Things(comfort, "TortureRoom rack")[0], desk = Things(comfort, "TortureRoom desk")[0];
        (show.RackWheel, show.BedEnd) = (Part(rack, "Wheel"), Part(rack, "Bed end"));
        foreach (string part in new[] { "Rack", "Rack wheel" }) Touch(Solid(comfort, part).gameObject, BelowUse.Free);
        (show.BellButton, show.DeskBell) = (Part(desk, "Bell button"), Part(desk, "Bell button"));
        Hold("Around the bell", show.DeskBell.position, V(0.2f, 0.2f, 0.2f), BelowUse.Ring);
        // The handle up, the side against the board.
        show.CleaverHook = new GameObject("Place of the cleaver").transform;
        show.CleaverHook.SetParent(root, false);
        show.CleaverHook.SetPositionAndRotation(Spot(comfort, "Missing tool").position, Quaternion.LookRotation(Vector3.down, Vector3.forward));
        Hold("Around the empty place", show.CleaverHook.position, V(0.16f, 0.9f, 0.6f), BelowUse.Tool);

        GameObject comfortLeaf(Door door) => door.Leaves[0].gameObject;
    }

    static Transform[] Strips(Transform curtain) => Enumerable.Range(1, 6).Select(i => Part(curtain, "Strip " + i)).ToArray();

    // ---- What is left of the guests before

    static Bleeding Decorate(Room kitchen, Room comfort)
    {
        Quaternion Turn(float y) => Quaternion.Euler(0f, y, 0f);
        Put("Blood hands sliding", kitchen.transform, V(7.49f, 1.45f, -0.35f), Turn(270f));
        Put("Kitchen dress", kitchen.transform, Vector3.zero, Quaternion.identity);
        Put("Comfort dress", comfort.transform, Vector3.zero, Quaternion.identity);
        Put("Leaking sack", kitchen.transform, V(5.7f, 0f, -4.05f), Turn(20f));
        Put("Tooth collection", comfort.transform, V(0.9f, 1.7f, -6.48f), Quaternion.identity);
        Put("Bone pile", comfort.transform, V(6.9f, 0f, -5.9f), Turn(30f));
        // Somebody got up from the rack and nearly made it.
        Put("Blood bare feet", comfort.transform, V(1.2f, 0f, -3.3f), Turn(90f));
        Transform wall = Put("Blood wall weeping", comfort.transform, V(7.49f, 3.1f, -1.35f), Turn(270f));
        var weeping = wall.gameObject.AddComponent<Bleeding>();
        (weeping.What, weeping.Films, weeping.Seconds, weeping.IsOnAtStart) = (Bleeding.Kind.Weep, wall.GetComponentsInChildren<Renderer>(), 240f, true);
        return weeping;
    }

    static Bleeding Pool(string name, Room room, Vector3 place, float seconds)
    {
        Transform pool = Put("Blood pool", room.transform, place, Quaternion.identity);
        pool.name = name;
        var bleeding = pool.gameObject.AddComponent<Bleeding>();
        (bleeding.What, bleeding.Films, bleeding.Seconds) = (Bleeding.Kind.Pool, pool.GetComponentsInChildren<Renderer>(), seconds);
        return bleeding;
    }

    // ---- Finding and putting

    static GameObject Prefab(string name)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{Model.Folder}/{name}.prefab");
        if (prefab == null) throw new FileNotFoundException($"There is no model {name}. Those of the blood come from Gore.All().");
        return prefab;
    }

    static Transform Put(string name, Transform parent, Vector3 place, Quaternion turn)
    {
        Transform item = ((GameObject)PrefabUtility.InstantiatePrefab(Prefab(name))).transform;
        item.SetParent(parent, false);
        item.SetLocalPositionAndRotation(place, turn);
        return item;
    }

    static BoxCollider Box(string name, Transform parent, Vector3 middle, Vector3 size)
    {
        var box = new GameObject(name).AddComponent<BoxCollider>();
        box.transform.SetParent(parent, false);
        (box.center, box.size) = (middle, size);
        return box;
    }

    static BoxCollider Solid(Room room, string name) => room.transform.Find("Solid/" + name).GetComponent<BoxCollider>();

    static Transform[] Things(Room room, string name) => room.Things.Cast<Transform>().Where(t => t.name == name).ToArray();

    static Transform Part(Transform thing, string name) => thing.GetComponentsInChildren<Transform>(true).First(t => t != thing && t.name == name);

    // Better now than halfway through the game: both have to fit where they are put, and the way of the host has to be free.
    static void Check(Below story, Partner partner)
    {
        foreach (Transform start in story.Starts)
        {
            StorySetup.Check(start);
            Vector3 place = start.position;
            start.position += start.right * 1.1f;
            StorySetup.Check(start);
            start.position = place;
        }
        Physics.SyncTransforms();
        for (int i = 0; i < BelowMap.WayCount; i++)
        {
            (int a, int b) = BelowMap.Way(i);
            // Through the maiden and the doors nobody walks yet.
            if (a == BelowMap.InMaiden || b == BelowMap.InMaiden || a == BelowMap.NextDoor && b == BelowMap.In || a == BelowMap.ColdDoor && b == BelowMap.InCold) continue;
            Vector3 from = BelowMap.Places[a] + Vector3.up, way = BelowMap.Places[b] - BelowMap.Places[a];
            RaycastHit hit = Physics.SphereCastAll(from, 0.2f, way.normalized, way.magnitude, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore).FirstOrDefault(h => !(h.collider is CharacterController));
            if (hit.collider != null) throw new InvalidOperationException($"Way {a}-{b} runs into {hit.collider.name}.");
        }
    }
}
