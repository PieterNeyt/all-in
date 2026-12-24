using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// Lets the friends think, on the machine that decides: tells them who and what is where, and gives them their voice.
// Before the bodies move, after the story and the rooms have.
[DefaultExecutionOrder(-10)]
public class NpcCast : MonoBehaviour
{
    // What the name of a model has to contain to be interesting. The first that fits counts.
    static readonly (string word, string kind)[] Kinds =
    {
        ("cobweb", null), ("lamp", null), ("weight", "weight"), ("luggage", "heavy"), ("desk bell", null), ("curtain", null), ("wood pile", null), ("place", null), ("shoe", null),
        ("portrait", "portrait"), ("supper", "portrait"), ("easel", "portrait"), ("frame", "portrait"), ("armour", "armour"), ("mirror", "mirror"), ("clock", "clock"),
        ("chair", "chair"), ("bench", "chair"), ("sofa", "chair"), ("lectern", "book"), ("book", "book"), ("pile", "book"), ("door", "door"),
        ("bed", "bed"), ("bath", "bath"), ("tub", "bath"), ("window", "window"), ("statue", "statue"), ("rug", "carpet"), ("runner", "carpet"), ("carpet", "carpet"),
        ("chest", "heavy"), ("barrel", "heavy"), ("wardrobe", "heavy"), ("cabinet", "heavy"), ("sideboard", "heavy"), ("crate", "heavy"), ("candle", "candle"), ("dish", "food"), ("dome", "food"), ("desk", "desk"), ("table", "table"),
    };

    const float HeadHigh = 1.4f;

    static NpcCast now;

    public Npc[] Friends;
    // Both bodies, whoever walks them.
    public List<Player> Players;
    public Transform Host;
    public Room[] Rooms;
    public Door[] Doors;
    public Chain Chain;
    public AudioSource Clock; // the voice of the great clock
    public int Seed;

    // A room and what is in it, with where it was.
    class Place
    {
        public Room Room;
        public NpcRoomGround Ground; // none for the hall, which stays
        public Vector3 At;
        public Quaternion Turn;
        public readonly List<(NpcThing thing, Vector3 place, Vector3 middle, Vector3 front)> Things = new List<(NpcThing, Vector3, Vector3, Vector3)>();
    }

    readonly List<Place> places = new List<Place>();
    readonly Dictionary<Transform, NpcPerson> known = new Dictionary<Transform, NpcPerson>();
    NpcWorld world;
    Collider[] bodies;
    Gait host;
    Door ownDoor; // of the room of the friends
    bool wasStriking;

    public NpcWorld World => world;

    // Between the eyes. The head itself turns in the neck.
    public static Vector3 EyesOf(Gait body) => (body.Face.Eyes[0].position + body.Face.Eyes[1].position) / 2f;

    // From anywhere: something is heard. The kinds are in npc-triggers.md, loudness 1 is a door that slams.
    public static void Hear(string kind, Vector3 place, float loudness)
    {
        if (now != null) now.world.Hear(kind, place, loudness);
    }

    // From anywhere on the machine that decides: a friend plays this now, for example NpcCast.Do(Speaker.Bro, NpcAct.Squats). One that takes two asks the other as well.
    // It ends by itself, or when they get another order; what is said does not break it off. False when it cannot be done where they are.
    public static bool Do(Speaker who, NpcAct bit)
    {
        Npc friend = now == null || !now.isActiveAndEnabled ? null : Array.Find(now.Friends, f => f.Who == who && f.enabled);
        return friend != null && friend.Mind.Do(bit);
    }

    // Before the story starts.
    void Awake()
    {
        now = this;
        var lines = new List<NpcLine>();
        for (int i = 0; i < Lines.All.Length; i++)
        {
            Lines.Entry entry = Lines.All[i];
            if (!entry.id.StartsWith("npc.")) continue;
            for (int k = 0; k < entry.Ways; k++) lines.Add(new NpcLine { Key = i, Variant = k, Who = entry.Who, Id = entry.id, Scene = entry.scene, Trigger = entry.trigger, Seconds = entry.Say(k).Shown });
        }
        world = new NpcWorld(new NpcTalk(lines, Seed));
        world.Talk.Said += Say;
        world.IsSeen = place => Sight.IsSeen(Players, place);
        world.IsSpokenTo = IsSpokenTo;
        world.Map.IsPassable = port => !(DoorAt(port) is Door door) || door.Now.IsOpen || !door.Now.IsLocked;
        foreach (Room room in Rooms) Take(room);
        foreach (Npc friend in Friends)
        {
            friend.Join(this, world);
            StoryLinks.Friends.Add(friend);
        }
        bodies = Friends.Select(f => f.GetComponent<Collider>()).Concat(Players.Select(p => p.GetComponent<Collider>())).ToArray();
        ownDoor = Array.Find(Doors, d => d.name == "Door of the friends");
        if (Host != null) host = Host.GetComponent<Gait>();
        if (Host != null) Of(Host);
        Look();
    }

    void Start()
    {
        foreach (Npc friend in Friends)
        {
            NpcMind mind = friend.Mind;
            NpcNature nature = mind.Nature;
            string tab = $"Friends/{friend.Who}/";
            Tune.Slider(tab + "Stays within (m)", () => nature.Leash, v => nature.Leash = v, 2f, 8f, this);
            Tune.Slider(tab + "Curious", () => nature.Curious, v => nature.Curious = v, 0f, 0.3f, this);
            Tune.Slider(tab + "Restless", () => nature.Restless, v => nature.Restless = v, 0f, 0.1f, this);
            Tune.Slider(tab + "Jumpy", () => nature.Jumpy, v => nature.Jumpy = v, 0f, 1f, this);
            Tune.Above("Friends/Show what they do", friend.View.Gait.Walker.Head, () => $"{mind.Doing}  {mind.Act}");
        }
    }

    void OnDestroy()
    {
        if (now == this) now = null;
        foreach (Npc friend in Friends) StoryLinks.Friends.Remove(friend);
    }

    void OnEnable()
    {
        StoryLinks.Spoke += Hush;
        if (Chain != null) Chain.Tugged += Tug;
    }

    void OnDisable()
    {
        StoryLinks.Spoke -= Hush;
        if (Chain != null) Chain.Tugged -= Tug;
    }

    void Hush(Speaker who)
    {
        StoryState told = NetStage.Now.Story.State;
        var line = Lines.All[told.Line].Say(told.Variant);
        world.Talk.Hush(line.Shown, who, line.Text.Contains("Pip") ? Speaker.Tourist : line.Text.Contains("Barnaby") ? Speaker.Bro : (Speaker?)null);
    }

    // Somebody at a microphone close by who looks at them.
    bool IsSpokenTo(NpcPerson friend) => Players.Exists(p => (friend.Eye - p.Eye.position).magnitude < 4f && Vector3.Angle(friend.Eye - p.Eye.position, p.Eye.forward) < 14f && global::Talk.Loudness(p.Who) > 0.35f);

    static bool IsScaring => Scares.Here != null && (Scares.Here.Show.IsSomebodyOut || Scares.Here.Show.IsFaceThere || Scares.Here.Show.IsHandOut);

    // Nobody hears a friend through a wall: one of the two has to have a clear line to the head.
    public static bool IsInTheOpen(List<Player> players, INpc friend) => players.Exists(p => Sight.SeesFace(p.Eye, friend.Body.position + Vector3.up * HeadHigh, 180f));

    // The other computer does the same with what NetWorld sends.
    void Say(NpcLine line)
    {
        if (!IsInTheOpen(Players, Array.Find(Friends, f => f.Who == line.Who))) return;
        Lines.Entry entry = Lines.All[line.Key];
        Voice.Of(entry.Who).Say(entry, line.Variant, 1f);
        StoryLinks.Chat(entry, line.Variant);
    }

    void Tug(Player who) => world.See("tug", who.transform.position);

    // The friends know somebody by their body.
    public NpcPerson Of(Transform body)
    {
        if (known.TryGetValue(body, out NpcPerson person)) return person;
        Player player = Players.Find(p => p.transform == body);
        if (player == null && body != Host) throw new ArgumentException($"The friends do not know {body.name}.");
        person = new NpcPerson { Who = player != null ? player.Who : Speaker.Host, IsPlayer = player != null };
        (person.Place, person.View) = (body.position, body.forward);
        known[body] = person;
        world.People.Add(person);
        return person;
    }

    void Take(Room room)
    {
        var place = new Place { Room = room, At = room.transform.position, Turn = room.transform.rotation };
        Transform inside = room.transform, solid = inside.Find("Solid");
        Vector3[] ports = Array.ConvertAll(room.Ports, p => inside.InverseTransformPoint(p.At.position)), outs = Array.ConvertAll(room.Ports, p => inside.InverseTransformDirection(p.At.forward));
        if (solid == null) world.Map.Rooms.Add(new NpcHall(room.Name, Array.ConvertAll(room.Ports, p => p.At.position), Array.ConvertAll(room.Ports, p => p.At.forward)));
        else
        {
            place.Ground = new NpcRoomGround(room.Name, Array.ConvertAll(solid.GetComponentsInChildren<BoxCollider>(), box => new NpcBox
            {
                Middle = inside.InverseTransformPoint(box.transform.TransformPoint(box.center)), Half = Vector3.Scale(box.size, box.transform.lossyScale) / 2f,
                X = inside.InverseTransformDirection(box.transform.right), Y = inside.InverseTransformDirection(box.transform.up), Z = inside.InverseTransformDirection(box.transform.forward),
            }), ports, outs);
            place.Ground.Move(place.At, place.Turn.eulerAngles.y);
            world.Map.Rooms.Add(place.Ground);
        }
        NpcGround ground = world.Map.Rooms[world.Map.Rooms.Count - 1];
        foreach (Transform item in room.Things != null ? room.Things : inside) Notice(item, place, ground);
        places.Add(place);
    }

    // Only things that somebody can stand in front of.
    void Notice(Transform item, Place place, NpcGround ground)
    {
        // Many are called after their room.
        string name = item.name.Replace(place.Room.Name, "").ToLowerInvariant();
        string kind = Array.Find(Kinds, k => name.Contains(k.word)).kind;
        Renderer[] parts = item.GetComponentsInChildren<Renderer>();
        if (kind == null || parts.Length == 0) return;
        Bounds all = parts[0].bounds;
        foreach (Renderer part in parts) all.Encapsulate(part.bounds);
        // Models look along their z. What stands free can also be seen from the other sides.
        foreach (float turn in kind == "chair" || kind == "portrait" || kind == "mirror" ? new[] { 0f } : new[] { 0f, 90f, -90f, 180f })
        {
            Vector3 front = Quaternion.Euler(0f, item.eulerAngles.y + turn, 0f) * Vector3.forward;
            float half = Mathf.Abs(front.x) * all.extents.x + Mathf.Abs(front.z) * all.extents.z;
            Vector3 foot = kind == "chair" ? item.position : new Vector3(all.center.x, 0f, all.center.z) + front * Mathf.Max(0f, half - 0.3f);
            for (float down = 0f; down < 5f; down += 0.7f)
            {
                foot.y = all.min.y - down;
                if (!ground.Stands(foot + front * 1.2f, 0.3f, out Vector3 floor)) continue;
                foot.y = floor.y;
                // Of a whole shelf full, one is enough.
                if (place.Things.Exists(t => t.thing.Kind == kind && (t.thing.Place - foot).magnitude < 2f)) return;
                var thing = new NpcThing { Kind = kind, Place = foot, Middle = all.center, Front = front, Room = ground };
                world.Things.Add(thing);
                place.Things.Add((thing, place.Room.transform.InverseTransformPoint(foot), place.Room.transform.InverseTransformPoint(all.center), place.Room.transform.InverseTransformDirection(front)));
                return;
            }
        }
    }

    Door DoorAt(Vector3 port) => Array.Find(Doors, d => (d.transform.position - port).magnitude < 0.8f);

    void Update()
    {
        // On a machine that only follows, somebody else thinks.
        if (!Friends[0].enabled || Time.deltaTime <= 0f) return;
        Ride();
        Look();
        bool isStriking = Clock != null && Clock.isPlaying;
        if (isStriking && !wasStriking) world.Hear("clock", Clock.transform.position, 0.5f);
        wasStriking = isStriking;
        Teller story = NetStage.Now.Story;
        if (story != null && (!story.IsQuiet || story.State.IsHushed || story.State.IsHeld)) world.Talk.Wait();
        world.IsSerious = story != null && (!(story is Story) || story.State.IsHushed || story.State.IsHeld || story.State.AreFriendsBanging) || IsScaring;
        KeepOut();
        foreach (Npc friend in Friends) friend.Tell();
        world.Step(Time.deltaTime);
        foreach (Npc friend in Friends)
        {
            foreach (Collider other in bodies) friend.PassThrough(other);
            friend.Move(Time.deltaTime);
            OpenFor(friend);
        }
    }

    void Look()
    {
        foreach (Player player in Players)
        {
            NpcPerson person = Of(player.transform);
            (person.Place, person.Turn, person.Eye, person.View) = (player.transform.position, player.transform.eulerAngles.y, player.Eye.position, player.Eye.forward);
        }
        if (Host == null) return;
        NpcPerson him = Of(Host);
        (him.IsHere, him.Place, him.Turn, him.Eye, him.View) = (Host.gameObject.activeInHierarchy, Host.position, Host.eulerAngles.y, EyesOf(host), Host.forward);
    }

    // The bro stands in the way when a player comes to the door of their room.
    void KeepOut()
    {
        Npc bro = Array.Find(Friends, f => f.Who == Speaker.Bro);
        Transform door = ownDoor.transform;
        bool isWanted = ownDoor.Now.IsOpen && door.InverseTransformPoint(bro.transform.position).z < 0f && Players.Exists(p => IsAtDoor(door.InverseTransformPoint(p.transform.position)));
        if (isWanted && bro.Mind.Guard == null) world.Talk.Ask(Speaker.Bro, "guard", 2f, 0.3f);
        bro.Mind.Guard = isWanted ? door.TransformPoint(0f, 0f, -1.35f) : (Vector3?)null;
    }

    static bool IsAtDoor(Vector3 place) => place.z > 0f && place.z < 1.15f && Mathf.Abs(place.x) < 1.5f && Mathf.Abs(place.y) < 1f;

    // A room that moves takes its floor, its things and the friends in it along.
    void Ride()
    {
        bool hasMoved = false;
        foreach (Place place in places)
        {
            Transform room = place.Room.transform;
            if (place.Ground == null || room.position == place.At && room.rotation == place.Turn) continue;
            hasMoved = true;
            Quaternion turn = room.rotation * Quaternion.Inverse(place.Turn);
            foreach (Npc friend in Friends)
                if (place.Ground.Stands(friend.transform.position, 0.1f, out _)) friend.Put(room.position + turn * (friend.transform.position - place.At), friend.transform.eulerAngles.y + turn.eulerAngles.y);
            (place.At, place.Turn) = (room.position, room.rotation);
            place.Ground.Move(place.At, place.Turn.eulerAngles.y);
            foreach ((NpcThing thing, Vector3 foot, Vector3 middle, Vector3 front) in place.Things) (thing.Place, thing.Middle, thing.Front) = (room.TransformPoint(foot), room.TransformPoint(middle), room.TransformDirection(front));
        }
        if (hasMoved) world.Forget();
    }

    // Opens a door on the way. Whoever stands still in front of one leaves it shut.
    void OpenFor(Npc friend)
    {
        if (friend.Mind.Velocity.magnitude < 0.3f) return;
        foreach (Door door in Doors)
        {
            Vector3 to = door.transform.position - friend.transform.position;
            if (!door.Now.IsOpen && !door.Now.IsLocked && to.magnitude < 1.6f && Vector3.Angle(to, friend.Mind.Velocity) < 50f) door.Open(friend.transform.position);
        }
    }
}
