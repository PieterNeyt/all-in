using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

// Editor: lays the first rooms behind the hall and puts the story in it, up to where the two are tied together.
// Hall, entrance corridor, arched corridor; the friends sleep halfway, the players at the end.
public static class StorySetup
{
    const int IgnoreRaycast = 2;
    const float Upstairs = 5.4f;

    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

    public class Way
    {
        public Room Hall, Entrance, Arched, Friends, Bedroom;
        public Door HallDoor, ArchedDoor, FriendsDoor, BedroomDoor;
        public Fixed Castle;
        public Room[] Rooms => new[] { Hall, Entrance, Arched, Friends, Bedroom };
        public Door[] Doors => new[] { HallDoor, ArchedDoor, FriendsDoor, BedroomDoor };
    }

    // After the light of the hall is ready, because the rooms carry their own.
    public static Way AddWay(Room hall, Transform eye)
    {
        var way = new Way { Hall = hall, Entrance = Load("Entrance corridor"), Arched = Load("Arched corridor"), Friends = Load("Bedroom"), Bedroom = Load("Bedroom") };
        way.Friends.name = way.Friends.Name = "Bedroom of the friends";

        way.HallDoor = NewDoor("Door upstairs", new Vector2(1.8f, 2.9f), 6f);
        way.ArchedDoor = NewDoor("Door in the corridor", new Vector2(2.4f, 3f), 6f);
        way.FriendsDoor = NewDoor("Door of the friends", new Vector2(2.4f, 3f), 0f);
        way.BedroomDoor = NewDoor("Door of the bedroom", new Vector2(2.4f, 3f), 0f);

        way.Castle = new GameObject("Castle").AddComponent<Fixed>();
        (way.Castle.First, way.Castle.Eye) = (hall, eye);
        way.Castle.Links = new[]
        {
            Link(hall, "UpperRight", way.Entrance, "Previous", way.HallDoor),
            Link(way.Arched, "Previous", way.Entrance, "Next", way.ArchedDoor),
            Link(way.Friends, "Hall", way.Arched, "Hall", way.FriendsDoor),
            Link(way.Bedroom, "Hall", way.Arched, "Next", way.BedroomDoor),
        };
        way.Castle.Place();

        Transform upper = hall.GetComponentsInChildren<Transform>().First(t => t.name == "Upper door R");
        upper.SetParent(hall.At("UpperRight"), true);
        Hang(way.HallDoor, upper.GetComponentsInChildren<Transform>().Where(t => t.name.StartsWith("Leaf ")).ToArray());
        Hang(way.ArchedDoor, Leaf(way.Arched, "Previous"));
        Hang(way.FriendsDoor, Leaf(way.Friends, "Hall"));
        Hang(way.BedroomDoor, Leaf(way.Bedroom, "Hall"));
        // Where two doorways stand back to back, one leaf is enough.
        foreach ((Room room, string port) in new[] { (way.Entrance, "Previous"), (way.Entrance, "Next"), (way.Arched, "Hall"), (way.Arched, "Next") }) Leaf(room, port).gameObject.SetActive(false);
        foreach ((Room room, string port) in new[] { (way.Entrance, "Hall"), (way.Friends, "Previous"), (way.Friends, "Next"), (way.Bedroom, "Previous"), (way.Bedroom, "Next") }) Close(room, port);
        (way.HallDoor.Now.IsLocked, way.ArchedDoor.Now.IsLocked) = (true, true);
        return way;
    }

    public static Fixed.Link Link(Room a, string portA, Room b, string portB, Door door) => new Fixed.Link { A = a, PortA = portA, B = b, PortB = portB, Door = door };

    public static Room Load(string name)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Rooms/{name}.prefab");
        if (prefab == null) throw new FileNotFoundException($"There is no room {name}.");
        var room = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        // A leaf moves from the room to the door.
        PrefabUtility.UnpackPrefabInstance(room, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        return room.GetComponent<Room>();
    }

    public static Transform Leaf(Room room, string port) => room.At(port).GetComponentsInChildren<Transform>(true).First(t => t.name == "Leaf");

    public static Door NewDoor(string name, Vector2 opening, float shutsAfter)
    {
        var door = new GameObject(name).AddComponent<Door>();
        (door.Opening, door.ShutsAfter, door.IsOneWay) = (opening, shutsAfter, true);
        door.Voice = Sound(door.gameObject, 2f);
        door.Creaks = Enumerable.Range(1, 3).Select(i => Clip($"Creak {i}")).ToArray();
        (door.Thud, door.Rattle) = (Clip("Door shuts"), Clip("Door handle"));
        return door;
    }

    public static void Hang(Door door, params Transform[] leaves)
    {
        foreach (Transform leaf in leaves)
        {
            if (PrefabUtility.IsPartOfPrefabInstance(leaf)) PrefabUtility.UnpackPrefabInstance(PrefabUtility.GetOutermostPrefabInstanceRoot(leaf), PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            leaf.SetParent(door.transform, true);
            foreach (Transform part in leaf.GetComponentsInChildren<Transform>()) part.gameObject.isStatic = false;
            Bounds bounds = leaf.GetComponent<MeshFilter>().sharedMesh.bounds;
            var box = leaf.gameObject.AddComponent<BoxCollider>();
            (box.center, box.size) = (bounds.center, V(bounds.size.x, bounds.size.y, Mathf.Max(0.12f, bounds.size.z)));
        }
        door.Leaves = leaves;
    }

    public static void Close(Room room, string port)
    {
        Transform at = room.At(port);
        var box = new GameObject("Shut door").AddComponent<BoxCollider>();
        box.transform.SetParent(at, false);
        (box.center, box.size) = (V(0f, 1.9f, -0.25f), V(3f, 3.8f, 0.4f));
        var shut = box.gameObject.AddComponent<ShutDoor>();
        shut.Answer = "Locked.";
        shut.Sound = Sound(box.gameObject, 1.5f);
        shut.Sound.clip = Clip("Door handle");
    }

    public static AudioClip Clip(string name)
    {
        var clip = AssetDatabase.LoadAssetAtPath<AudioClip>($"Assets/Sounds/{name}.wav");
        if (clip == null) throw new FileNotFoundException($"There is no sound {name}.");
        return clip;
    }

    public static AudioSource Sound(GameObject on, float near)
    {
        var source = on.AddComponent<AudioSource>();
        (source.playOnAwake, source.spatialBlend, source.dopplerLevel, source.minDistance, source.maxDistance) = (false, 1f, 0f, near, 25f);
        return source;
    }

    // The body of the host. Without a collider, and nobody's rays are meant for him.
    public static Gait AddHost()
    {
        var root = new GameObject("Host") { layer = IgnoreRaycast };
        root.transform.position = V(0f, 0f, 11f);
        var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>($"{Model.Folder}/The Host.prefab"));
        foreach (Collider old in model.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(old);
        Gait gait = FriendSetup.AddGait(root, model, Speaker.Host, 5);
        gait.Face = model.AddComponent<Face>();
        gait.Face.Find();
        AddVoice(gait, Speaker.Host);
        return gait;
    }

    public static void AddVoice(Gait gait, Speaker who)
    {
        var mouth = new GameObject("Voice");
        mouth.transform.SetParent(gait.Walker.Head, false);
        var voice = mouth.AddComponent<Voice>();
        (voice.Who, voice.Face, voice.Source) = (who, gait.Face, Sound(mouth, 1.5f));
    }

    public static Story AddStory(Way way, Partner partner, Gait host, Transform canvas, AudioSource[] room)
    {
        var story = new GameObject("Story").AddComponent<Story>();
        Transform At(string name, Vector3 place, float turn)
        {
            Transform point = new GameObject(name).transform;
            point.SetParent(story.transform, false);
            point.SetPositionAndRotation(place, Quaternion.Euler(0f, turn, 0f));
            return point;
        }
        Transform In(Room where, string name, Vector3 place, float turn) => At(name, where.transform.TransformPoint(place), where.transform.eulerAngles.y + turn);

        story.Players = partner.Bodies.ToList();
        story.Chain = partner.Chain;
        story.HostBody = host.transform;
        story.Foot = At("Foot", V(0f, 0f, 11.4f), 180f);
        story.ToClock = new[] { At("Stairs", V(0f, 0f, 12.5f), 0f), At("Below the clock", V(0f, Upstairs, 23f), 180f) };
        story.ToFriends = new[] { At("Before the door", V(5.5f, Upstairs, 25f), 0f), At("Through the door", V(5.5f, Upstairs, 28.6f), 0f), In(way.Arched, "Past the friends", V(0.3f, 0f, 2.2f), 180f) };
        story.ToBedroom = new[] { In(way.Arched, "End of the corridor", V(0f, 0f, 8.6f), 0f), In(way.Bedroom, "In the bedroom", V(0.5f, 0f, -1.6f), 180f) };
        story.Flight = new[] { In(way.Bedroom, "Out of the bedroom", V(0.5f, 0f, -4.2f), 0f), In(way.Arched, "Back through the corridor", V(0f, 0f, -8.2f), 0f), In(way.Entrance, "Gone in the dark", V(0f, 0f, 0f), 0f) };
        (story.Bound, story.Binder) = (In(way.Bedroom, "Bound", V(0.5f, 0f, 0.3f), 180f), In(way.Bedroom, "Binder", V(0.5f, 0f, -1f), 0f));
        story.UnderBed = In(way.Bedroom, "Under the bed", V(0f, 0.2f, 2.9f), 0f);
        story.FriendPlaces = new[] { In(way.Friends, "Tourist", V(-1.7f, 0f, 0f), 180f), In(way.Friends, "Bro", V(0.5f, 0f, -2.4f), 180f) };
        story.AtSofa = new[] { At("Tourist at the sofa", V(7f, 0f, 6.9f), 120f), At("Bro at the sofa", V(7.9f, 0f, 5.6f), 90f) };
        story.AtCases = new[] { At("Tourist at the cases", V(-6.9f, 0f, 2.9f), -95f), At("Bro at the cases", V(-6.6f, 0f, 4.5f), 180f) };
        story.AtWelcome = new[] { At("Tourist at the welcome", V(-2f, 0f, 8.8f), 38f), At("Bro at the welcome", V(2.1f, 0f, 8.8f), -39f) };
        // The one in the corner, not the old one by the wall.
        Transform chair = way.Bedroom.GetComponentsInChildren<Transform>().FirstOrDefault(t => t.name.ToLowerInvariant().Contains("night chair"));
        if (chair == null) throw new InvalidOperationException("There is no armchair in the bedroom for the host to point at.");
        story.HisChair = At("His chair", chair.position + Vector3.up * 0.7f, 0f);
        story.Bedroom = Inside(way.Bedroom);
        KeepOut(way.FriendsDoor);
        story.WayDoors = new[] { way.HallDoor, way.ArchedDoor, way.BedroomDoor };
        (story.FriendsDoor, story.BedroomDoor) = (way.FriendsDoor, way.BedroomDoor);
        story.FlightDoors = new[] { way.BedroomDoor, way.ArchedDoor };
        story.Starts = new[]
        {
            At("Start arrival", V(0f, 0f, 1.6f), 0f), At("Start welcome", V(0f, 0f, 6f), 0f), At("Start upstairs", V(0f, 0f, 8f), 0f),
            At("Start friends", V(-1.2f, Upstairs, 24f), 130f), In(way.Arched, "Start bedroom", V(-0.4f, 0f, -1.6f), 0f),
            In(way.Bedroom, "Start tied", V(-1.8f, 0f, 0.4f), 150f), In(way.Bedroom, "Start end", V(-1.8f, 0f, 0.4f), 150f),
        };
        foreach (Transform point in story.Starts.Concat(story.ToClock).Concat(story.ToFriends).Concat(story.ToBedroom).Concat(story.FriendPlaces).Concat(story.AtSofa).Concat(story.AtCases).Concat(story.AtWelcome).Append(story.Bound).Append(story.Binder)) Check(point);
        // He runs through doors that fly open first, so their leaves are not in the way.
        foreach (Transform point in story.Flight) Check(point.name, point.position, c => c.GetComponentInParent<Door>() == null);
        foreach (float side in new[] { -0.5f, 0.5f }) Check("Bound, beside the other", story.Bound.TransformPoint(V(side, 0f, 0f)));

        var actor = new GameObject("Host actor").AddComponent<HostActor>();
        (actor.Story, actor.Gait, actor.Viewer) = (story, host, partner.View.transform);

        var stage = canvas.gameObject.AddComponent<Stage>();
        (stage.Story, stage.Chain, stage.Room) = (story, partner.Chain, room);
        stage.Black = Dark(canvas, "Blink");
        stage.Box = new GameObject("Box").AddComponent<Image>();
        Arrival.Lay(stage.Box.rectTransform, canvas, Vector2.zero, Vector2.zero);
        stage.Box.color = new Color(0f, 0f, 0f, 0.62f);
        stage.Words = Arrival.Letters("Words", canvas, 27, Vector2.zero, Vector2.zero);
        stage.Words.verticalOverflow = VerticalWrapMode.Overflow;
        (stage.Words.supportRichText, stage.Words.text) = (true, "");
        (stage.Box.enabled, stage.Words.enabled) = (false, false);
        stage.Flung = way.BedroomDoor;
        stage.Bangs = Sound(new GameObject("Bangs"), 2.5f);
        stage.Bangs.transform.position = way.FriendsDoor.transform.position + Vector3.up * 1.4f;
        (stage.Bangs.clip, stage.Bangs.loop) = (Clip("Door bangs"), true);
        return story;
    }

    public static Image Dark(Transform canvas, string name)
    {
        Image black = Arrival.Stretch(new GameObject(name).AddComponent<Image>(), canvas);
        (black.color, black.enabled, black.raycastTarget) = (Color.black, false, false);
        return black;
    }

    public static BoxCollider Inside(Room room)
    {
        var box = new GameObject("Inside " + room.Name) { layer = IgnoreRaycast }.AddComponent<BoxCollider>();
        box.transform.SetParent(room.transform, false);
        (box.isTrigger, box.center, box.size) = (true, V(0f, 2f, 0f), V(12f, 5f, 10f));
        return box;
    }

    // Only the friends go through this door. In front of the leaf, so that whoever stands against it does not keep the door open.
    static void KeepOut(Door door)
    {
        var wall = new GameObject("Only for the friends") { layer = IgnoreRaycast }.AddComponent<BoxCollider>();
        wall.transform.SetParent(door.transform, false);
        (wall.center, wall.size) = (V(0f, 1.5f, 0.31f), V(door.Opening.x + 0.6f, 3f, 0.12f));
        wall.gameObject.AddComponent<FriendsOnly>().Wall = wall;
    }

    public static void Check(Transform point) => Check(point.name, point.position);

    // Better now than halfway through the game: a person has to fit here, on a floor.
    static void Check(string name, Vector3 place, Func<Collider, bool> counts = null)
    {
        Physics.SyncTransforms();
        if (!Physics.Raycast(place + Vector3.up * 0.6f, Vector3.down, 1.1f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) throw new InvalidOperationException($"No floor under {name} at {place}.");
        Collider[] inside = Physics.OverlapCapsule(place + Vector3.up * 0.75f, place + Vector3.up * 1.5f, 0.28f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore).Where(c => !(c is CharacterController) && (counts == null || counts(c))).ToArray();
        if (inside.Length > 0) throw new InvalidOperationException($"{name} at {place} stands in {string.Join(", ", inside.Select(c => c.name))}.");
    }
}
