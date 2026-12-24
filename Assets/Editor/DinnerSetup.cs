using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

// Editor: makes the scene of the dinner: the hall with its table, the way back, both bedrooms, and everybody in it.
// What stands on the table is laid by DinnerLay.
public static class DinnerSetup
{
    const string ScenePath = "Assets/Scenes/Dinner.unity";
    static readonly string[] Groups =
    {
        "ontime", "count", "countagain", "late", "drag", "entrance", "untie", "serve", "taste", "salt", "spice", "saving", "noteating", "eatenall", "anychair", "toast", "thanks", "outside", "rooms", "shower",
        "fallen", "seat", "runsback", "lids", "take", "lift", "notthatone", "foot", "drawings", "same", "wrong1", "wrong2", "wrong3", "wrong4", "permanent", "idle", "pee", "hostplace",
        "game", "game2", "game3", "sit", "armour", "tipped", "wiped", "tworight", "laid", "closer1", "closer2", "pushed", "fifth", "tried", "falls", "onthree", "photo", "tomorrow", "welldone", "smiled", "sleepy", "nojoke", "hundred", "noskipping", "guard", "nottired", "sleepwell", "wakeup", "behindme", "cameback", "steps", "counting",
    };
    static readonly string[] Sounds =
    {
        "Host laughs", "Host behind the door once", "Host behind the door twice", "Host behind the door again", "Hall door slams", "Throne scrapes", "Armours rattle", "Pip shrieks", "Bell", "Clock strike", "Dome lifted", "Cutlery", "Plate", "Door lock", "Dust trickle", "Creak", "Blink", "Castle moves", "Chandelier drops", "Lid shuts", "Sideboard pushed", "Bell cord", "Key picked up", "Helmet turns", "Breath", "Body dragged", "Camera flash", "Wood knock",
    };

    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

    [MenuItem("Hotel/Dinner/Scene")]
    public static void Build()
    {
        CheckLines();
        DinnerLay.MakeModels();
        DinnerNightSetup.MakeModels();
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        DinnerLook.Darkness();

        Player player = HallScene.Me();
        player.transform.position = V(-0.5f, 0f, -9.6f);
        (Canvas canvas, Image black) = HallScene.Words(player, out Text keys);
        Partner partner = PlaySetup.AddPartner(player, V(0.6f, 0f, -9.6f), 0f);
        new GameObject("Pause").AddComponent<Pause>();

        Room dining = StorySetup.Load("Dining hall");
        StorySetup.Way way = LayRooms(dining, partner.View.transform);
        Gait host = StorySetup.AddHost();
        foreach (OwnBody body in partner.Chain.Bodies) StorySetup.AddVoice(body.Gait, body.Player.Who);
        Transform guests = new GameObject("Friends").transform;
        Npc tourist = NpcSetup.Add(HallScene.Friend(guests, "3 The tiny tourist", V(-1.72f, 0f, 4.225f), 90f), Speaker.Tourist, 2);
        Npc bro = NpcSetup.Add(HallScene.Friend(guests, "4 The gym bro", V(1.72f, 0f, 8.525f), -90f), Speaker.Bro, 3);
        NpcSetup.AddFlash(tourist, StorySetup.Clip("Camera flash"));

        var root = new GameObject("Dinner");
        var table = root.AddComponent<DinnerTable>();
        var show = root.AddComponent<DinnerShow>();
        var bodies = root.AddComponent<DinnerBodies>();
        var screen = root.AddComponent<DinnerScreen>();
        var poses = root.AddComponent<DinnerPoses>();
        var dinner = root.AddComponent<Dinner>();
        (show.Table, bodies.Table, screen.Table, poses.Table, dinner.Table) = (table, table, table, table, table);
        DinnerLay.Lay(dining.Things, table, show);
        DinnerNightSetup.Add(root, dining, table, show, host, way.HallDoor);

        Transform At(Room room, string name, Vector3 place, float turn)
        {
            Transform point = new GameObject(name).transform;
            point.SetParent(root.transform, false);
            point.SetPositionAndRotation(room.transform.TransformPoint(place), Quaternion.Euler(0f, room.transform.eulerAngles.y + turn, 0f));
            return point;
        }

        // ---- The way back and the bedrooms
        // The corridor sees the same name above the same door.
        DinnerLay.Put("Dining doors sign", way.Entrance.transform, V(0f, 3.9f, -5.34f), 180f);
        Transform aunt = HangPortraits(way.Entrance);
        show.FriendsDoor = way.FriendsDoor;
        // Outside the door, so that nobody can get past the crack.
        show.CrackSlab = DinnerLay.Box("Crack", way.FriendsDoor.transform, V(0f, 1.5f, 0.25f), V(2.4f, 3f, 0.12f));
        DinnerLay.Usable(show.CrackSlab.gameObject, table, DinnerUse.Crack, 0);
        show.CrackSlab.enabled = false;
        Transform[] pillows = { At(way.Bedroom, "Pillow left", V(-0.68f, 0.87f, 3.7f), 180f), At(way.Bedroom, "Pillow right", V(0.68f, 0.87f, 3.7f), 180f) };
        foreach (int side in new[] { -1, 1 }) DinnerLay.Usable(DinnerLay.Box("Bed", way.Bedroom.transform, V(side * 0.68f, 0.92f, 2.9f), V(1.3f, 0.1f, 2.6f)).gameObject, table, side < 0 ? DinnerUse.BedLeft : DinnerUse.BedRight, 0);
        DinnerLay.Put("Bedroom chair", way.Friends.transform, V(0.5f, 0f, -2.4f), 180f);
        poses.Case = DinnerLay.Put("Suitcase", way.Bedroom.transform, V(-1.85f, 0f, 1.1f), 25f);

        (bodies.Screen, bodies.Chairs, bodies.HostChair, bodies.Pillows) = (screen, table.Chairs, table.HostChair, pillows);
        (poses.Bodies, poses.Screen, poses.Host, poses.Tourist, poses.Bro) = (bodies, screen, host, tourist.View.Gait, bro.View.Gait);
        poses.TouristPillow = At(way.Friends, "Pillow of the tourist", V(-0.68f, 0.87f, 3.7f), 180f);

        // ---- The story
        (dinner.Players, dinner.Chain, dinner.HostBody) = (partner.Bodies.ToList(), partner.Chain, host.transform);
        (dinner.Show, dinner.Bodies, dinner.Tourist, dinner.Bro) = (show, bodies, tourist, bro);
        (dinner.HallDoor, dinner.FriendsDoor) = (way.HallDoor, way.FriendsDoor);
        dinner.WayDoors = way.Doors;
        (dinner.FriendsRoom, dinner.Bedroom) = (StorySetup.Inside(way.Friends), StorySetup.Inside(way.Bedroom));
        (dinner.Entrance, dinner.Arched) = (Within(way.Entrance, V(5.6f, 5f, 11.4f)), Within(way.Arched, V(4.6f, 5f, 19.4f)));
        dinner.Aunt = aunt;
        dinner.BroAtDoor = At(way.Arched, "Bro at the door", V(-1.1f, 0f, 1.5f), 90f);
        dinner.TouristInside = At(way.Friends, "Tourist inside", V(-1.9f, 0f, 0f), 0f);
        dinner.BroOnGuard = At(way.Friends, "Bro on guard", V(0.5f, 0f, -2.4f), 180f);
        dinner.BroInFront = At(way.Bedroom, "Bro in front", V(0.3f, 0f, 0.9f), 180f);
        dinner.HostInFront = At(way.Bedroom, "Host in front", V(0.3f, 0f, 0.36f), 0f);
        dinner.HostAtWardrobe = At(way.Bedroom, "Host at the wardrobe", V(3.1f, 0f, -2.8f), -40f);
        Transform inHall = At(dining, "Start in the hall", V(-0.5f, 0f, -9.6f), 0f), byWall = At(dining, "Start at the sideboard", V(-6.6f, 0f, -1.2f), -30f);
        Transform atDoor = At(dining, "Start at the door", V(0.5f, 0f, -13.4f), 180f), atFriends = At(way.Arched, "Start at the friends", V(-0.4f, 0f, -4f), 0f), inBedroom = At(way.Bedroom, "Start in the bedroom", V(-0.4f, 0f, -1.4f), 0f);
        // One for every DinnerStep.
        dinner.Starts = new[] { inHall, inHall, inHall, inHall, inHall, inHall, byWall, inHall, atDoor, atFriends, inBedroom, inBedroom };
        foreach (Transform point in dinner.Starts.Distinct().Concat(new[] { dinner.BroAtDoor, dinner.TouristInside, dinner.BroInFront })) StorySetup.Check(point);

        AddStage(dinner, partner, host, way, canvas.transform);
        (screen.Player, screen.Story, screen.Black, screen.Keys, screen.Pillows) = (player, dinner, black, keys, pillows);
        (screen.DragFrom, screen.DragTo) = (At(way.Entrance, "Drag from", V(0f, 0f, -0.5f), 0f), At(dining, "Drag to", V(0f, 0f, -11.5f), 0f));
        (screen.StairsFrom, screen.StairsTo) = (At(way.Arched, "Stairs from", V(0f, 0f, 8f), 0f), At(way.Arched, "Stairs to", V(0f, 0f, -7f), 0f));
        screen.Drowsy = DinnerLook.Drowsy();
        DinnerLook.Curtain(canvas.transform, screen);

        CheckSounds(MixerSetup.Add());
        black.transform.SetAsLastSibling();
        NetStage net = NetSetup.AddStage(partner, way.Doors, new[] { (tourist.View.Gait, (Behaviour)tourist), (bro.View.Gait, (Behaviour)bro) }, null);
        net.Story = dinner;
        net.Cast = NpcSetup.AddCast(new[] { tourist, bro }, partner, host.transform, way.Rooms, way.Doors, null, 19);
        CheapShadows.Scene(scene);
        var shadows = way.Castle.gameObject.AddComponent<LampShadows>();
        (shadows.Rooms, shadows.Viewer) = (way.Rooms, partner.View.transform);
        EditorSceneManager.SaveScene(scene, ScenePath);
        if (!EditorBuildSettings.scenes.Any(s => s.path == ScenePath)) EditorBuildSettings.scenes = EditorBuildSettings.scenes.Append(new EditorBuildSettingsScene(ScenePath, true)).ToArray();
        Debug.Log($"{ScenePath}: {Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include).Length} parts.");
    }

    // ---- Better now than halfway through the dinner

    static void CheckLines()
    {
        var known = new HashSet<string>(Lines.All.Select(l => l.Group));
        string[] missing = Groups.Select(g => "dinner." + g).Where(g => !known.Contains(g)).ToArray();
        if (missing.Length > 0) throw new InvalidOperationException($"Put dinner.json into lines.json first: no {string.Join(", ", missing)}.");
    }

    static void CheckSounds(Mixer mixer)
    {
        foreach (string sound in Sounds)
            if (!mixer.Clips.Any(c => c.name.TrimEnd(' ', '1', '2', '3', '4') == sound)) throw new FileNotFoundException($"The mixer has no sound {sound}.");
    }

    // ---- Rooms

    // The same way as in StorySetup, but it begins in the dining hall.
    static StorySetup.Way LayRooms(Room dining, Transform eye)
    {
        var way = new StorySetup.Way { Hall = dining, Entrance = StorySetup.Load("Entrance corridor"), Arched = StorySetup.Load("Arched corridor"), Friends = StorySetup.Load("Bedroom"), Bedroom = StorySetup.Load("Bedroom") };
        way.Friends.name = way.Friends.Name = "Bedroom of the friends";
        var wide = new Vector2(2.4f, 3f);
        way.HallDoor = StorySetup.NewDoor("Door of the dining hall", wide, 6f);
        way.ArchedDoor = StorySetup.NewDoor("Door in the corridor", wide, 6f);
        way.FriendsDoor = StorySetup.NewDoor("Door of the friends", wide, 0f);
        way.BedroomDoor = StorySetup.NewDoor("Door of the bedroom", wide, 0f);
        way.Castle = new GameObject("Castle").AddComponent<Fixed>();
        (way.Castle.First, way.Castle.Eye) = (dining, eye);
        way.Castle.Links = new[]
        {
            StorySetup.Link(dining, "Hall", way.Entrance, "Previous", way.HallDoor),
            StorySetup.Link(way.Arched, "Previous", way.Entrance, "Next", way.ArchedDoor),
            StorySetup.Link(way.Friends, "Hall", way.Arched, "Hall", way.FriendsDoor),
            StorySetup.Link(way.Bedroom, "Hall", way.Arched, "Next", way.BedroomDoor),
        };
        way.Castle.Place();
        StorySetup.Hang(way.HallDoor, StorySetup.Leaf(dining, "Hall"));
        StorySetup.Hang(way.ArchedDoor, StorySetup.Leaf(way.Arched, "Previous"));
        StorySetup.Hang(way.FriendsDoor, StorySetup.Leaf(way.Friends, "Hall"));
        StorySetup.Hang(way.BedroomDoor, StorySetup.Leaf(way.Bedroom, "Hall"));
        // Where two doorways stand back to back, one leaf is enough.
        foreach ((Room room, string port) in new[] { (way.Entrance, "Previous"), (way.Entrance, "Next"), (way.Arched, "Hall"), (way.Arched, "Next") }) StorySetup.Leaf(room, port).gameObject.SetActive(false);
        foreach ((Room room, string port) in new[] { (dining, "Previous"), (dining, "Next"), (way.Entrance, "Hall"), (way.Friends, "Previous"), (way.Friends, "Next"), (way.Bedroom, "Previous"), (way.Bedroom, "Next") }) StorySetup.Close(room, port);
        return way;
    }

    static BoxCollider Within(Room room, Vector3 size)
    {
        BoxCollider box = StorySetup.Inside(room);
        box.size = size;
        return box;
    }

    // The great-aunt looks straight ahead now, and has colour in her cheeks. The empty frame was dusted.
    static Transform HangPortraits(Room entrance)
    {
        Transform aunt = DinnerLay.Put("Portrait 1", entrance.transform, V(2.44f, 1.8f, 1.65f), -90f);
        DinnerLay.Put("Dinner red cheeks", aunt, Vector3.zero, 0f);
        DinnerLay.Put("Portrait gallery empty frame", entrance.transform, V(-2.44f, 0f, -1.15f), 90f);
        return aunt;
    }

    static void AddStage(Dinner dinner, Partner partner, Gait host, StorySetup.Way way, Transform canvas)
    {
        var actor = new GameObject("Host actor").AddComponent<HostActor>();
        (actor.Story, actor.Gait, actor.Viewer) = (dinner, host, partner.View.transform);
        var stage = canvas.gameObject.AddComponent<Stage>();
        (stage.Story, stage.Chain, stage.Room) = (dinner, partner.Chain, new AudioSource[0]);
        stage.Black = StorySetup.Dark(canvas, "Blink");
        stage.Box = new GameObject("Box").AddComponent<Image>();
        Arrival.Lay(stage.Box.rectTransform, canvas, Vector2.zero, Vector2.zero);
        stage.Box.color = new Color(0f, 0f, 0f, 0.62f);
        stage.Words = Arrival.Letters("Words", canvas, 27, Vector2.zero, Vector2.zero);
        stage.Words.verticalOverflow = VerticalWrapMode.Overflow;
        (stage.Words.supportRichText, stage.Words.text) = (true, "");
        (stage.Box.enabled, stage.Words.enabled) = (false, false);
        stage.Bangs = StorySetup.Sound(new GameObject("Bangs"), 2.5f);
        stage.Bangs.transform.position = way.FriendsDoor.transform.position + Vector3.up * 1.4f;
        stage.Bangs.clip = StorySetup.Clip("Door bangs");
    }
}
