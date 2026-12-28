using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// The castle as this computer has placed it around whoever plays here. The room of its own player stands still; the others are joined to it, port to port.
// Everybody else and the hunter only know rooms and places in them (RoomSpot). After everybody has moved and before the Mixer.
[DefaultExecutionOrder(20)]
public class House : MonoBehaviour
{
    [Serializable]
    public struct RoomDoor
    {
        public int Room, Port;
        public Door Door;
        // Hangs in the open door of a room that is seen when what is behind it does not stand there.
        public GameObject Dark;
        // Before a door that leads nowhere tonight. The great hall has none.
        public GameObject Bricks;
    }

    // Walls and doorways stick out a little on the side of the room before them.
    const float Parked = 1000f, ParkedApart = 100f, Near = 90f, Aside = 500f, Threshold = 0.6f, Feet = 0.2f, Outside = 0.5f, DeepIn = 1.5f, Astride = 2.2f;
    // Around the stair of the witch room, where it comes up through the floor of the hall.
    const float StairWide = 1.1f, StairLong = 4.5f;
    // Metres that a sound would rather go around than through a shut door; through a locked one only when there is no other way, because whoever follows it cannot.
    const float ShutCost = 8f, LockedCost = 1000f, AtDoor = 1.8f, EarHigh = 1.5f;
    // Unpacked at the start, because each takes up to 20 ms.
    static readonly string[] Sounds = { "Creak", "Door shuts", "Door handle", "Door banging", "Great bang", "Seal opens", "Chain tightens", "Clock strike", "Key picked up", "Coins ring", "Rope creaks", "Strains", "Shoe pat", "Step stone", "Step wood", "Step tiles", "Step carpet" };
    static readonly int Sides = Shader.PropertyToID("_DoorwaySides"), Lights = Shader.PropertyToID("_DoorwayLights"), DoorwayAt = Shader.PropertyToID("_DoorwayAt"), DoorwayWay = Shader.PropertyToID("_DoorwayWay"), DoorwayHigh = Shader.PropertyToID("_DoorwayHigh"), DoorwayHere = Shader.PropertyToID("_DoorwayHere");

    public static House Now { get; private set; }

    // By number; null where there is none.
    public Room[] Rooms;
    public RoomDoor[] Doors;
    public HouseDoors Line;
    public Air Air;
    public Unease Unease;
    public ReflectionProbe Mirror;
    public DemonLook Him;

    // On every computer, when a door begins to open or to shut.
    public event Action<int, int, bool> DoorMoved;

    HousePlan plan;
    readonly bool[] isPassed = new bool[NightRing.Most];
    readonly Vector4[] planes = new Vector4[Doorway.Slots * Sightlines.PerRoom];
    readonly float[] lights = new float[Doorway.Slots], doorwayHigh = new float[Doorway.Slots];
    readonly Vector4[] doorwayAt = new Vector4[Doorway.Slots], doorwayWay = new Vector4[Doorway.Slots];
    Transform[][] ports;
    RoomSpot[][] spots;
    RoomDoor[][] doors;
    NpcRoomGround[] grounds;

    Vector3 mirrorSize, mirrorMiddle;
    readonly int[] marked = new int[Crew.Most];
    int hunterMarked;
    (int here, bool isOut, int[] order) placed = (-1, false, null);
    // By NightRing.DoorId: the doors that are ajar here, and how they were when the rooms were placed.
    readonly bool[] ajar = new bool[NightRing.Doors], placedAjar = new bool[NightRing.Doors], placedBlack = new bool[NightRing.Doors];
    // Locked doors that opened during the stare: nothing but black behind them until they are shut again.
    readonly bool[] black = new bool[NightRing.Doors];
    readonly bool[] shown = new bool[NightRing.Doors], showing = new bool[NightRing.Doors];
    // Open doors further on that look shut here, because the room behind them stands at another door or nowhere; and the doors one room away that were in view.
    readonly bool[] away = new bool[NightRing.Doors], inView = new bool[NightRing.Doors], wasInView = new bool[NightRing.Doors];
    readonly int[] winner = new int[NightRing.Most];
    readonly Vector4[] through = new Vector4[Sightlines.Sides];
    readonly Plane[] frustum = new Plane[6], sight = new Plane[Sightlines.Sides];
    bool isLonely;

    // The room of this computer's own player, or where the view is in a film that flies through the castle.
    public int Here { get; private set; } = NightRing.Bedroom;
    // The room of the view in such a film, -1 while there is none, and the doors that the film opens, only on this computer.
    public int Film { get; private set; } = -1;
    int[] flung = Array.Empty<int>();

    static int[] Order => Night.Now == null ? Array.Empty<int>() : Night.Now.State.Order;
    static bool[] Opened => Night.Now.State.Opened;

    void Awake()
    {
        Now = this;
        (ports, doors, grounds) = (new Transform[Rooms.Length][], new RoomDoor[Rooms.Length][], new NpcRoomGround[Rooms.Length]);
        (mirrorSize, mirrorMiddle) = (Mirror.size, Mirror.center);
        spots = Spots();
        plan = NewPlan(spots);
        for (int i = 0; i < Rooms.Length; i++)
        {
            if (Rooms[i] == null) continue;
            (ports[i], doors[i]) = (new Transform[spots[i].Length], new RoomDoor[spots[i].Length]);
            for (int port = 0; port < ports[i].Length; port++) ports[i][port] = Rooms[i].At(NightRing.PortName(i, port));
            Mark(Rooms[i], i);
            Rooms[i].GetComponent<RoomLight>().Number = i + 1;
            foreach (Light lamp in Rooms[i].GetComponentsInChildren<Light>(true)) MarkLamp(lamp, i);
        }
        foreach (RoomDoor door in Doors) doors[door.Room][door.Port] = door;
        Place();
    }

    // A castle for this seed out of the rooms there are. Night asks for it before anything here is awake.
    // On the first night the dining hall is behind the red doors, where he comes out of.
    public (int[] order, bool[] cast) Deal(NightState night, int number)
    {
        bool isFirst = number == 1 && Has[NightRing.Dining];
        bool[] stays = isFirst ? NightRing.With(night.Stays, NightRing.Dining) : night.Stays;
        // Only what they left with him brings him back.
        bool[] has = night.HasGluttonHad && !stays[NightRing.Glutton] ? NightRing.Without(Has, NightRing.Glutton) : Has;
        bool[] cast = NightCast.Deal(night.Seed, number, has, night.Known, stays, night.Since);
        int[] begins = isFirst ? new[] { NightRing.Join(NightRing.DoorId(NightRing.Dining, NightRing.ToHall), NightRing.DoorId(NightRing.Hall, NightRing.Right)) } : Array.Empty<int>();
        return (NightWeb.Deal(night.Seed, night.Known, cast, NightRing.HallDoors, begins, number, night.Met, NewPlan(Spots()).FitsAround), cast);
    }

    // For trials: another castle out of as many rooms as on a night with that number.
    public int[] Deal(uint seed, bool[] opened, int number = 5) => Deal(new NightState { Seed = seed, Opened = opened, HasEnteredThrone = true, Since = new int[NightRing.Most], Stays = new bool[NightRing.Most] }, number).order;

    bool[] Has => Array.ConvertAll(Rooms, r => r != null);

    // The rooms of the last day.
    public int[] DealRoad(uint seed, bool[] known) => NightRoad.Deal(seed, Has, known, NewPlan(Spots()).FitsFar);

    HousePlan NewPlan(RoomSpot[][] spots) => new HousePlan(spots, Array.ConvertAll(Rooms, r => r == null ? default : r.Bounds));

    // On the floor in every doorway, seen from its own room.
    RoomSpot[][] Spots()
    {
        var all = new RoomSpot[Rooms.Length][];
        for (int i = 0; i < Rooms.Length; i++)
        {
            if (Rooms[i] == null) continue;
            all[i] = new RoomSpot[NightRing.Ports(i)];
            for (int port = 0; port < all[i].Length; port++)
            {
                Transform at = Rooms[i].At(NightRing.PortName(i, port));
                all[i][port] = SpotIn(i, at.position, at.eulerAngles.y);
            }
        }
        return all;
    }

    void Start()
    {
        foreach (RoomDoor door in Doors) door.Door.Asked += (_, player) => Line.Want(door.Room, door.Port, !door.Door.Now.IsOpen);
        // The hunter walks on them, and making them takes a moment: now, behind the cover.
        if (Session.Decides) for (int i = 0; i < Rooms.Length; i++) if (Rooms[i] != null) Ground(i);
        Mixer.Here.Prepare(DemonLook.Sounds);
        Mixer.Here.Prepare(Sounds);
        for (int i = 0; i < Rooms.Length; i++)
        {
            int room = i;
            if (Rooms[i] != null) Tune.Button($"Night/Go to/{Rooms[i].Name}", () => Bring(Inside(room)), this);
        }
        Tune.Text("Night/House", () => $"here {Here}, order {string.Join(" ", Order)}, stands {string.Join(" ", plan.Places.Select(p => p.IsShown ? $"{p.Room}" : $"({p.Room})"))}", this);
    }

    // A step inside a door, with the way out behind you.
    RoomSpot Inside(int room)
    {
        RoomSpot port = PortOf(room, NightRing.Front(room));
        return new RoomSpot(room, port.At - Quaternion.Euler(0f, port.Turn, 0f) * Vector3.forward * 1.6f, port.Turn + 180f);
    }

    void OnEnable() => RenderPipelineManager.beginCameraRendering += Cut;
    void OnDisable() => RenderPipelineManager.beginCameraRendering -= Cut;

    void OnDestroy()
    {
        if (Now == this) Now = null;
    }

    void LateUpdate()
    {
        FindMe();
        inView.CopyTo(wasInView, 0);
        ChooseDoors();
        ShowDoors();
        // Before as well: a room only comes to the other door when it is no longer held by this one.
        ShutFarDoors();
        Place();
        Ducts.Now.Stand();
        ShutFarDoors();
        MarkPeople();
        LightDoorways();
    }

    // ---- Places

    public Vector3 World(RoomSpot spot) => Rooms[spot.Room].transform.TransformPoint(spot.At);

    // Of a place in the world of this computer. In a doorway, where two rooms meet, it is the one that is seen there.
    public RoomSpot SpotOf(Vector3 place, float turn = 0f) => SpotIn(RoomAt(place), place, turn);

    RoomSpot SpotIn(int room, Vector3 place, float turn) => new RoomSpot(room, Rooms[room].transform.InverseTransformPoint(place), Mathf.Repeat(turn - Rooms[room].transform.eulerAngles.y, 360f));

    public int RoomAt(Vector3 place)
    {
        if (IsIn(Here, place, 0f) || IsOnPorch(place) || Ducts.Now.HasMe && Ducts.Now.Has(place)) return Here;
        foreach (HousePlan.Place room in plan.Places) if (room.IsShown && IsIn(room.Room, place, 0f) && Sightlines.Shows(planes, Of(room.Room), place)) return room.Room;
        foreach (HousePlan.Place room in plan.Places) if (IsIn(room.Room, place, 0f)) return room.Room;
        for (int i = 0; i < Rooms.Length; i++) if (Rooms[i] != null && IsIn(i, place, 0f)) return i;
        return Here;
    }

    bool IsIn(int room, Vector3 place, float around)
    {
        Bounds bounds = Rooms[room].Bounds;
        bounds.Expand(around * 2f);
        Vector3 at = Rooms[room].transform.InverseTransformPoint(place + Vector3.up * Feet);
        return bounds.Contains(at) && (room != NightRing.Ritual || !IsAboveStair(at));
    }

    // The witch room goes as high as its doorway, and all around the head of its stair that is the great hall.
    bool IsAboveStair(Vector3 at)
    {
        Vector3 door = spots[NightRing.Ritual][NightRing.Previous].At;
        return at.y > door.y && (Mathf.Abs(at.x - door.x) > StairWide || at.z < door.z - StairLong);
    }

    // Whether what is in that room can be drawn and heard straight on this computer now. Behind a shut door it stands there too, but nobody sees it.
    public bool IsPlaced(int room) => plan.IndexOf(room) >= 0;
    // Two rooms that stand against each other here, or one and the same.
    public bool IsJoined(int a, int b) => a == b || plan.Places.Exists(p => p.Room == a && p.From == b || p.Room == b && p.From == a);

    // The rooms stand around the view of a film, wherever the own body is. Open: its doors, by NightRing.DoorId.
    public void Fly(int room, params int[] open) => (Film, Here, flung) = (room, room, open);
    // For the end: this room comes to stand there, with its doors shut.
    public void Stand(int room, Vector3 at, Quaternion turn)
    {
        Fly(room);
        Rooms[room].transform.SetPositionAndRotation(at, turn);
        placed.here = -1;
        Place();
    }
    // Nobody hears about the doors of a film.
    public void Land()
    {
        Film = -1;
        Fill(shown, Line.State.Open);
    }
    bool Opens(int room, int port) => Array.IndexOf(Film < 0 ? Line.State.Open : flung, NightRing.DoorId(room, port)) >= 0;

    static void Fill(bool[] doors, int[] open)
    {
        Array.Clear(doors, 0, doors.Length);
        foreach (int door in open) doors[door] = true;
    }

    // Puts the body of this computer in any room, also one that did not stand here.
    public void Bring(RoomSpot spot)
    {
        if (Film < 0) Here = spot.Room;
        Place();
        Crew.Now.Mine.Place(World(spot) + Vector3.up * 0.05f, spot.Turn + Rooms[spot.Room].transform.eulerAngles.y, 0f);
    }

    // ---- What leads where: the same on every computer

    public static int Ports(int room) => NightRing.Ports(room);
    // -1 when that door leads nowhere.
    public int Behind(int room, int port, out int behindPort) => NightRing.Behind(Order, room, port, out behindPort);
    public bool IsDoorOpen(int room, int port) => Line.IsOpen(room, port);
    // Also for a door that leads nowhere, and for that of the bedroom as long as nobody has the key.
    public bool IsLocked(int room, int port) => NightRing.IsLocked(Order, Opened, room, port) || Night.Now.IsShutIn && (room == NightRing.Bedroom || room == NightRing.Hall && port == NightRing.Left) || LastDay.Now.IsBarred(room, port);
    // The doors one after the other; empty when there is no way. Locked ones do not count.
    public List<(int room, int port)> Way(int from, int to) => NightRing.Way(Order, Opened, from, to);
    // On the floor in the doorway, seen from this room.
    public RoomSpot PortOf(int room, int port) => spots[room][port];
    // For what hangs on a door: seals, planks, plates.
    public Door DoorOf(int room, int port) => doors[room][port].Door;
    public GameObject DarkOf(int room, int port) => doors[room][port].Dark;
    // Only where it is decided. The hunter uses it as well. A door that somebody stands in shuts as soon as he is gone.
    public void Open(int room, int port, bool isOpen) => Line.Open(room, port, isOpen);

    // Where one can walk inside a room, in places of the room itself.
    public NpcGround Ground(int room) => grounds[room] ??= MakeGround(room);
    public bool HasGround(int room) => grounds[room] != null;

    NpcRoomGround MakeGround(int room)
    {
        Transform inside = Rooms[room].transform, solid = room == NightRing.Hall ? inside : inside.Find("Solid");
        BoxCollider[] boxes = Array.FindAll(solid.GetComponentsInChildren<BoxCollider>(), b => !b.isTrigger && b.GetComponentInParent<Door>() == null);
        return new NpcRoomGround(Rooms[room].Name, Array.ConvertAll(boxes, box => new NpcBox
        {
            Middle = inside.InverseTransformPoint(box.transform.TransformPoint(box.center)), Half = AtLeastACell(box),
            X = inside.InverseTransformDirection(box.transform.right), Y = inside.InverseTransformDirection(box.transform.up), Z = inside.InverseTransformDirection(box.transform.forward),
        }), Array.ConvertAll(spots[room], s => s.At), Array.ConvertAll(spots[room], s => Quaternion.Euler(0f, s.Turn, 0f) * Vector3.forward));
    }

    // The ground looks once every 25 cm, so what stands there and is thinner would be missed.
    static Vector3 AtLeastACell(BoxCollider box)
    {
        Vector3 half = Vector3.Scale(box.size, box.transform.lossyScale) / 2f;
        for (int i = 0; i < 3; i++)
        {
            Vector3 axis = Vector3.zero;
            axis[i] = 1f;
            if (Mathf.Abs(box.transform.TransformDirection(axis).y) < 0.5f) half[i] = Mathf.Max(Mathf.Abs(half[i]), 0.125f);
        }
        return half;
    }

    // How a sound from a room that does not stand here arrives: out of which doorway of this room, how far it came and through how many shut doors. False: not at all.
    public bool Hear(RoomSpot spot, out Vector3 from, out float length, out int shut)
    {
        var far = new float[Rooms.Length];
        var doorsShut = new int[Rooms.Length];
        var doorsLocked = new int[Rooms.Length];
        var at = new Vector3[Rooms.Length];
        var last = new int[Rooms.Length];
        var isDone = new bool[Rooms.Length];
        for (int i = 0; i < far.Length; i++) far[i] = float.PositiveInfinity;
        (far[spot.Room], at[spot.Room]) = (0f, spot.At);
        while (true)
        {
            int room = -1;
            for (int i = 0; i < far.Length; i++) if (!isDone[i] && !float.IsInfinity(far[i]) && (room < 0 || far[i] < far[room])) room = i;
            if (room < 0 || room == Here) break;
            isDone[room] = true;
            for (int port = 0; port < Ports(room); port++)
            {
                int behind = Behind(room, port, out int own);
                if (behind == NightRing.Stone || isDone[behind]) continue;
                int isShut = IsDoorOpen(room, port) ? 0 : 1, isLocked = IsLocked(room, port) ? 1 : 0;
                float longer = far[room] + Vector3.Distance(at[room], spots[room][port].At) + isShut * ShutCost + isLocked * LockedCost;
                if (longer >= far[behind]) continue;
                (far[behind], doorsShut[behind], doorsLocked[behind], at[behind], last[behind]) = (longer, doorsShut[room] + isShut, doorsLocked[room] + isLocked, spots[behind][own].At, own);
            }
        }
        shut = doorsShut[Here];
        (from, length) = (Vector3.zero, 0f);
        if (float.IsInfinity(far[Here])) return false;
        from = spot.Room == Here ? World(spot) : ports[Here][last[Here]].position + Vector3.up * EarHigh;
        length = far[Here] - shut * ShutCost - doorsLocked[Here] * LockedCost;
        return true;
    }

    // The ways between the rooms that stand here, for the Mixer. Its rooms have an order of their own.
    public Ways.Gap[] Gaps(Room[] rooms) => plan.Places.Where(p => p.From >= 0).Select(p =>
    {
        Transform port = ports[p.From][p.FromPort];
        Door door = doors[p.From][p.FromPort].Door;
        // A crack lets through a lot already.
        return new Ways.Gap { A = Array.IndexOf(rooms, Rooms[p.From]), B = Array.IndexOf(rooms, Rooms[p.Room]), Middle = port.position, Right = port.right, Wide = door.Opening.x, High = door.Opening.y, Shut = Mathf.Pow(1f - door.Swung, 3f) };
    }).ToArray();

    // ---- Around whoever plays here

    // Out of the great door you are still in the hall, also where a room beside it stands on the same ground.
    bool IsOnPorch(Vector3 place) => Here == NightRing.Hall && GreatDoor.Now != null && GreatDoor.Now.HasOnPorch(place);

    // Past the outer face of the wall you are in the next room. Somebody who was put in another room takes that one as it stands.
    void FindMe()
    {
        if (Film >= 0) return;
        Vector3 me = Crew.Now.Mine.transform.position;
        if (IsOnPorch(me)) return;
        if (Ducts.Now.HasMe)
        {
            // Nothing of a room is in view here, so the other one can come. He stays where he is.
            if (!Ducts.Now.Passes(out int other, out Pose at)) return;
            Here = other;
            if (Put(other, at.position, at.rotation)) Physics.SyncTransforms();
            return;
        }
        foreach (HousePlan.Place place in plan.Places)
        {
            if (place.From != Here || !IsInHole(ports[Here][place.FromPort], me, out float past) || past <= 0f) continue;
            Here = place.Room;
            return;
        }
        if (!IsIn(Here, me, Outside)) Here = RoomAt(me);
    }

    static bool IsInHole(Transform port, Vector3 place, out float past)
    {
        Vector3 to = port.InverseTransformPoint(place);
        past = to.z;
        return Mathf.Abs(to.x) < Sightlines.HalfWide && Mathf.Abs(to.z) < DeepIn && to.y > -1f && to.y < Sightlines.High;
    }

    // As it looks here: the leaves of this computer can run behind. Whoever stands in the hole always has a room on both sides.
    bool IsAjar(int room, int port)
    {
        int behind = Behind(room, port, out int own);
        if (behind == NightRing.Stone) return false;
        if (!doors[room][port].Door.IsShut || !doors[behind][own].Door.IsShut) return true;
        return room == Here && IsInHole(ports[room][port], Crew.Now.Mine.transform.position, out float past) && past > -Threshold;
    }

    bool CanBeOpen(int room, int port) => Opens(room, port) || IsAjar(room, port);

    // A room there is only one of can lie behind two doors further on: it stands at the one in view, and the other one looks shut.
    void ChooseDoors()
    {
        Array.Clear(away, 0, away.Length);
        Array.Clear(inView, 0, inView.Length);
        Array.Fill(winner, -1);
        GeometryUtility.CalculateFrustumPlanes(Crew.Now.View, frustum);
        foreach (HousePlan.Place near in plan.Places)
        {
            if (near.Deep != 1 || !near.IsShown) continue;
            Transform hole = ports[near.From][near.FromPort];
            LookThrough(Crew.Now.View.transform.position, hole, hole, through, 0);
            for (int i = 0; i < through.Length; i++) sight[i] = new Plane { normal = through[i], distance = through[i].w };
            for (int port = 0; port < Ports(near.Room); port++)
            {
                int behind = Behind(near.Room, port, out int other);
                if (port == near.Port || behind == NightRing.Stone) continue;
                int door = NightRing.DoorId(near.Room, port);
                Transform far = ports[near.Room][port];
                Vector3 middle = far.position + Vector3.up * (Sightlines.High / 2f), size = new Vector3(2f * Sightlines.HalfWide, Sightlines.High, 2f * Sightlines.HalfWide);
                if (GeometryUtility.TestPlanesAABB(sight, new Bounds(middle, size)) && GeometryUtility.TestPlanesAABB(frustum, new Bounds(StrangeHall.Seen(middle), size))) inView[door] = true;
                if (!CanBeOpen(near.Room, port)) continue;
                if (winner[behind] < 0 || IsBetter(door, winner[behind], behind)) winner[behind] = door;
                // Both leaves: the one on the far side would keep it ajar.
                away[door] = away[NightRing.DoorId(behind, other)] = true;
            }
        }
        for (int room = 0; room < winner.Length; room++)
        {
            if (winner[room] < 0) continue;
            Behind(NightRing.RoomOf(winner[room]), NightRing.PortOf(winner[room]), out int other);
            away[winner[room]] = away[NightRing.DoorId(room, other)] = false;
        }
        // A corridor back to this room is behind two of its doors: the second one only opens here when the first one is shut.
        for (int port = 0; port < Ports(Here); port++)
        {
            int twin = NightRing.Twin(Order, Here, port);
            if (twin < port || !CanBeOpen(Here, port) || !CanBeOpen(Here, twin)) continue;
            int behind = Behind(Here, port, out int own), at = plan.IndexOf(behind);
            Behind(Here, twin, out int other);
            bool isTwin = at >= 0 && plan.Places[at].FromPort == twin && IsAjar(Here, twin) || !IsAjar(Here, port);
            away[NightRing.DoorId(Here, port)] = away[NightRing.DoorId(behind, own)] = isTwin;
            away[NightRing.DoorId(Here, twin)] = away[NightRing.DoorId(behind, other)] = !isTwin;
        }
    }

    // In view goes first, and then where it stands already.
    bool IsBetter(int door, int than, int behind)
    {
        if (inView[door] != inView[than]) return inView[door];
        int at = plan.IndexOf(behind);
        return at >= 0 && plan.Places[at].From == NightRing.RoomOf(door) && plan.Places[at].FromPort == NightRing.PortOf(door);
    }

    bool LooksShut(int room, int port)
    {
        if (away[NightRing.DoorId(room, port)] || MirrorDoorway.Holds(room, port)) return true;
        int at = plan.IndexOf(room);
        return at >= 0 && plan.Places[at].IsShown && plan.Places[at].Deep == HousePlan.Deepest && plan.Places[at].Port != port;
    }

    void ShutFarDoors()
    {
        foreach (RoomDoor door in Doors)
        {
            if (door.Door.IsShut || !LooksShut(door.Room, door.Port)) continue;
            Door.State shut = door.Door.Now;
            shut.IsOpen = false;
            door.Door.Show(shut, true);
        }
    }

    void Place()
    {
        foreach (RoomDoor door in Doors)
        {
            int id = NightRing.DoorId(door.Room, door.Port);
            ajar[id] = IsAjar(door.Room, door.Port);
            black[id] &= ajar[id];
        }
        bool isOut = IsOnPorch(Crew.Now.Mine.transform.position);
        var now = (Here, isOut, Order);
        if (now == placed && ajar.AsSpan().SequenceEqual(placedAjar) && black.AsSpan().SequenceEqual(placedBlack)) return;
        placed = now;
        ajar.CopyTo(placedAjar, 0);
        black.CopyTo(placedBlack, 0);
        Arrange(isOut);
    }

    // Only the room where you are, for the finale of the trip: the dollhouse stands where the others were.
    public void ShowOnlyHere(bool isLonely)
    {
        this.isLonely = isLonely;
        placed.here = -1;
        Place();
    }

    void Arrange(bool isOut)
    {
        plan.Make(Here, Order, (room, port) => ajar[NightRing.DoorId(room, port)] && !black[NightRing.DoorId(room, port)]);
        // The rooms beside the great door stand on the ground outside: nobody bumps into them there or touches what is in them.
        if (isOut) plan.Clear(GreatDoor.Now.Porch);
        GiveSlots();

        bool hasMoved = false;
        for (int i = 0; i < Rooms.Length; i++) if (Rooms[i] != null && plan.IndexOf(i) < 0) hasMoved |= Put(i, ParkedAt(i), Quaternion.identity);
        foreach (HousePlan.Place place in plan.Places) if (place.From >= 0) hasMoved |= Put(place.Room, World(new RoomSpot(Here, place.At)), Quaternion.Euler(0f, Mathf.Round(Rooms[Here].transform.eulerAngles.y + place.Turn), 0f));
        if (hasMoved) Physics.SyncTransforms();
        foreach (RoomDoor door in Doors) if (door.Bricks != null) door.Bricks.SetActive(Behind(door.Room, door.Port, out _) == NightRing.Stone);
        for (int i = 0; i < Rooms.Length; i++) if (Rooms[i] != null) Rooms[i].Show(plan.IndexOf(i) >= 0 && plan.Places[plan.IndexOf(i)].IsShown && (!isLonely || i == Here));
        foreach (RoomDoor door in Doors) door.Dark.SetActive(Rooms[door.Room].IsShown && ajar[NightRing.DoorId(door.Room, door.Port)] && (black[NightRing.DoorId(door.Room, door.Port)] || isLonely || !plan.IsJoined(door.Room, door.Port)));
        for (int i = 0; i < Rooms.Length; i++) if (Rooms[i] != null) LetPass(i, plan.IsInTheWay(i));
        ShareLight();

        Room hall = Rooms[NightRing.Hall];
        Unease.enabled = Mirror.enabled = hall.IsShown;
        // The box of a mirror does not turn along.
        bool isAcross = Mathf.Abs(hall.transform.forward.x) > 0.5f;
        Mirror.size = isAcross ? new Vector3(mirrorSize.z, mirrorSize.y, mirrorSize.x) : mirrorSize;
        Mirror.center = hall.transform.rotation * mirrorMiddle;
        // The mist would jump for whoever changes rooms in a duct.
        if (Ducts.Now != null && Ducts.Now.HasMe) return;
        Air.Floor = (hall.IsShown ? hall : Rooms[Here]).transform.position.y;
        Air.Set();
    }

    // A room keeps its slot as long as it stands here, so nothing of it changes when somebody walks on.
    void GiveSlots()
    {
        var were = plan.Places.ConvertAll(p => Doorway.SlotOf(p.Room));
        Doorway.Clear();
        for (int i = 0; i < were.Count; i++) if (were[i] >= Doorway.First) Doorway.Give(plan.Places[i].Room, were[i]);
        int next = Doorway.First;
        for (int i = 0; i < were.Count; i++)
        {
            if (were[i] >= Doorway.First) continue;
            while (were.Contains(next)) next++;
            if (next >= Doorway.Saw) throw new InvalidOperationException($"{plan.Places.Count} rooms stand here at once, more than Doorway has slots.");
            Doorway.Give(plan.Places[i].Room, next++);
        }
        Doorway.Send();
    }

    // The walls of a room two doors away can stand right behind another door: nobody bumps into those.
    void LetPass(int room, bool isLoose)
    {
        // Again every time: Unity forgets it of whatever was off for a moment, as the black of a doorway.
        if (!isLoose && !isPassed[room]) return;
        isPassed[room] = isLoose;
        var me = Crew.Now.Mine.GetComponent<CharacterController>();
        foreach (Collider solid in Rooms[room].GetComponentsInChildren<Collider>()) if (solid.enabled && solid != me && solid.GetComponentInParent<Door>() == null) Physics.IgnoreCollision(me, solid, isLoose);
    }

    // Out of sight. The rooms around the player can have come to stand where another one is parked: then further aside.
    Vector3 ParkedAt(int room)
    {
        Vector3 at = Vector3.down * (Parked + ParkedApart * room);
        return (at - Rooms[Here].transform.position).sqrMagnitude < Near * Near ? at + Vector3.right * Aside : at;
    }


    bool Put(int room, Vector3 at, Quaternion turn)
    {
        Transform moved = Rooms[room].transform;
        if ((moved.position - at).sqrMagnitude < 1e-6f && Quaternion.Angle(moved.rotation, turn) < 0.01f) return false;
        moved.SetPositionAndRotation(at, turn);
        return true;
    }

    // One room away, open for a while and just coming into view: open from the first look.
    bool IsUnseen(int room, int port)
    {
        int at = plan.IndexOf(room);
        return at >= 0 && plan.Places[at].Deep == 1 && plan.Places[at].IsShown && plan.Places[at].Port != port && shown[NightRing.DoorId(room, port)] && !wasInView[NightRing.DoorId(room, port)];
    }

    // Of the two leaves in one doorway only the nearest, and none of a room that does not stand here.
    bool IsHeard(int room, int port)
    {
        int at = plan.IndexOf(room);
        return at >= 0 && plan.Places[at].Port != port;
    }

    bool IsHeAt(int room, int port)
    {
        RoomSpot him = Hunter.Now.Where;
        return him.Room == room && (PortOf(room, port).At - him.At).sqrMagnitude < AtDoor * AtDoor;
    }

    void ShowDoors()
    {
        Fill(showing, Film < 0 ? Line.State.Open : flung);
        int his = Hunter.Now.IsAbout ? Hunter.Now.Where.Room : -1;
        foreach (RoomDoor door in Doors)
        {
            door.Door.Hunter = door.Room == his ? LordHunt.IsOn ? Lord.Now.transform.position : Him.transform.position : null;
            int id = NightRing.DoorId(door.Room, door.Port);
            bool isOpen = showing[id] && !LooksShut(door.Room, door.Port), isLocked = IsLocked(door.Room, door.Port);
            // Not in the middle of a sound: whoever walks through it changes sides.
            if (door.Door.Now.IsOpen != isOpen || !door.Door.Voice.isPlaying) door.Door.Voice.mute = !IsHeard(door.Room, door.Port);
            if (!isOpen && isLocked && LastDay.Now.IsUnderway) door.Door.Hurry();
            if (door.Door.Now.IsOpen != isOpen || door.Door.Now.IsLocked != isLocked) door.Door.Show(new Door.State { IsOpen = isOpen, IsLocked = isLocked, IsToFront = Locks.IsInTheWay(door.Room, door.Port) }, isOpen && (IsUnseen(door.Room, door.Port) || IsUnseen(Behind(door.Room, door.Port, out int far), far)));
            // Both leaves of one doorway: he is seen from the other side as well. In the film of the great hall he throws them open.
            if (showing[id] != shown[id] && isOpen && (Film == NightRing.Hall || his >= 0 && (IsHeAt(door.Room, door.Port) || IsHeAt(Behind(door.Room, door.Port, out int own), own)))) door.Door.Throw();
            if (Night.Now.State.Phase == NightPhase.Stare && Locks.KindOn(door.Room, door.Port) >= 0) black[id] = true;
            int behind = Behind(door.Room, door.Port, out int against);
            bool isWayOut = door.Room == NightRing.Bedroom && door.Port == Night.Now.DoorOut || behind == NightRing.Bedroom && against == Night.Now.DoorOut;
            // Whoever knocks comes out of the black, and nobody goes in there. It stays until the leaves are shut.
            if (isWayOut && Visitors.HoldsDoor) black[id] = true;
            else if (isWayOut && isOpen && Night.Now.State.Phase != NightPhase.Stare) black[id] = false;
            door.Door.Answer = behind == NightRing.Stone ? "Nothing but stone behind it." : door.Room == NightRing.Bedroom && isLocked ? "Locked. The key must be somewhere in this room." : "Locked.";
            door.Door.Opens = isWayOut && Visitors.IsKnocking ? "Open for whoever knocks. The night does not begin yet" : Night.Now.State.Phase == NightPhase.Home && (door.Room == NightRing.Bedroom || behind == NightRing.Bedroom) ? LastDay.Now.IsOn ? LastDay.Now.HowToLeave : $"Open, and begin night {Night.Now.State.Number + 1}" : "Open";
            if (Film < 0 && showing[id] != shown[id]) DoorMoved?.Invoke(door.Room, door.Port, Line.IsOpen(door.Room, door.Port));
        }
        showing.CopyTo(shown, 0);
    }

    // ---- What is drawn

    // Everything of a room, and everybody in it, is only drawn where its doorway shows it.
    public static void Mark(Component thing, int room) => Number(thing, (uint)(room + 1));

    static void Number(Component thing, uint number)
    {
        foreach (MeshRenderer part in thing.GetComponentsInChildren<MeshRenderer>(true)) part.SetShaderUserValue(number);
        foreach (SkinnedMeshRenderer part in thing.GetComponentsInChildren<SkinnedMeshRenderer>(true)) part.SetShaderUserValue(number);
    }

    // The own body is never cut.
    void MarkPeople()
    {
        foreach (int body in Crew.Now.Playing)
        {
            int number = Ducts.Now.Draws(body, out int inDuct) ? inDuct : Marking(body == Crew.Now.Me ? 0 : DrawnIn(Crew.Now.At(body)) + 1);
            if (marked[body] == number) continue;
            marked[body] = number;
            MarkBody(Crew.Now.Bodies[body], number);
        }
        // While he stares the hunter is not at work yet.
        int hunter = Hunter.Now.HasMe || NightEyes.HasHim || Hunter.Now.IsFilmed ? 0 : (Night.Now.State.Phase == NightPhase.Stare ? NightRing.Hall : DrawnIn(LastDay.Now.Him ?? Hunter.Now.State.At)) + 1;
        hunter = Marking(hunter);
        if (hunter == hunterMarked) return;
        hunterMarked = hunter;
        MarkBody(Him, hunter);
        Him.Sheen.enabled = hunter >= 0;
    }

    // For what somebody holds: with the same number as he.
    public int DrawnIn(int body) => Ducts.Now.Draws(body, out int inDuct) && inDuct > 0 ? inDuct - 1 : DrawnIn(Crew.Now.At(body));

    // Whoever stands in a doorway belongs to the room on this side of it, which is cut less: otherwise an arm or a leg is gone before the door.
    public int DrawnIn(RoomSpot spot)
    {
        int at = plan.IndexOf(spot.Room);
        if (at < 0) return spot.Room;
        HousePlan.Place place = plan.Places[at];
        bool isInDoorway = place.From >= 0 && Rooms[place.Room].IsShown && (PortOf(place.Room, place.Port).At - spot.At).sqrMagnitude < Astride * Astride;
        return isInDoorway ? place.From : place.Room;
    }

    // Below 0 when that room is not seen.
    int Marking(int number) => number == 0 || Rooms[number - 1] != null && Rooms[number - 1].IsShown ? number : -number;

    static void MarkBody(Component body, int marking)
    {
        Number(body, (uint)Mathf.Abs(marking));
        foreach (Renderer part in body.GetComponentsInChildren<Renderer>(true)) part.forceRenderingOff = marking < 0;
    }

    // The bounced light of a room only reaches the rooms behind its open doors.
    void ShareLight()
    {
        for (int i = 0; i < lights.Length; i++) lights[i] = 1 << i;
        foreach (HousePlan.Place place in plan.Places)
        {
            if (place.From < 0 || !place.IsShown) continue;
            lights[Doorway.SlotOf(place.Room)] += 1 << Doorway.SlotOf(place.From);
            lights[Doorway.SlotOf(place.From)] += 1 << Doorway.SlotOf(place.Room);
        }
        lights[Doorway.Duct] = 1 << Doorway.SlotOf(Here);
        Shader.SetGlobalFloatArray(Lights, lights);
    }

    // For ThroughDoorway in Doorway.hlsl: a lamp with the number of its room only shines into another one through the open door.
    public static void MarkLamp(Light lamp, int room) => Doorway.Mark(lamp, room);

    void LightDoorways()
    {
        Array.Clear(doorwayAt, 0, doorwayAt.Length);
        Array.Clear(doorwayWay, 0, doorwayWay.Length);
        foreach (HousePlan.Place place in plan.Places)
        {
            if (place.From < 0 || !place.IsShown) continue;
            Transform port = ports[place.From][place.FromPort];
            Door door = doors[place.From][place.FromPort].Door;
            Vector3 at = port.position, way = port.forward;
            int slot = Doorway.SlotOf(place.Room);
            doorwayAt[slot] = new Vector4(at.x, at.y, at.z, Doorway.SlotOf(place.From));
            doorwayWay[slot] = new Vector4(way.x, way.y, way.z, door.Opening.x / 2f * door.Swung);
            doorwayHigh[slot] = door.Opening.y;
        }
        if (Ducts.Now.LetsLight(out doorwayAt[Doorway.Duct], out doorwayWay[Doorway.Duct])) doorwayHigh[Doorway.Duct] = Ducts.Now.Shape.GapHigh;
        Shader.SetGlobalVectorArray(DoorwayAt, doorwayAt);
        Shader.SetGlobalVectorArray(DoorwayWay, doorwayWay);
        Shader.SetGlobalFloatArray(DoorwayHigh, doorwayHigh);
        Shader.SetGlobalFloat(DoorwayHere, Doorway.SlotOf(Here));
    }

    void Cut(ScriptableRenderContext context, Camera camera)
    {
        Vector3 eye = camera.transform.position;
        Sightlines.All(planes, 0, planes.Length);
        if (camera.cameraType == CameraType.Game && camera != Warmup.Eye)
        {
            Sightlines.Nothing(planes, Doorway.Nowhere * Sightlines.PerRoom);
            foreach (HousePlan.Place place in plan.Places) if (!Rooms[place.Room].IsShown) Sightlines.Nothing(planes, Of(place.Room));
            // Whoever stands before another one comes first in the list.
            foreach (HousePlan.Place place in plan.Places)
            {
                if (place.From < 0 || !place.IsShown) continue;
                Transform port = ports[place.From][place.FromPort];
                int own = Of(place.Room);
                if (place.Deep == 1)
                {
                    LookThrough(eye, port, port, planes, own);
                    planes[own + Sightlines.Sides] = Sightlines.Past(port.position - port.forward * Threshold, port.forward);
                    continue;
                }
                for (int i = 0; i < Sightlines.Sides; i++) planes[own + i] = planes[Of(place.From) + i];
                LookThrough(eye, ports[Here][plan.Places[plan.IndexOf(place.From)].FromPort], port, planes, own + Sightlines.Sides);
            }
            if (Ducts.Now.HasMe && Ducts.Now.Has(eye)) CutFromDuct(eye);
            else Ducts.Now.Cut(eye, planes, Of(NightRing.Duct));
        }
        Shader.SetGlobalVectorArray(Sides, planes);
    }

    // Near is the door of this room on the way there. In a strange corridor one does not look straight at it.
    static void LookThrough(Vector3 eye, Transform near, Transform port, Vector4[] into, int first)
    {
        Sightlines.Through(ScrewHall.EyeFor(eye, near.position), port.position, port.right, port.forward, into, first);
        // The two to the sides still hold there; the wall hides what is above and below the hole.
        if (CliffHall.IsBent(eye)) Sightlines.All(into, first + 2, 2);
    }

    // From in there the other rooms are only seen through the mouth, and nothing of them stands on this side of it.
    void CutFromDuct(Vector3 eye)
    {
        planes[Of(Here)] = Ducts.Now.RoomSide(Ducts.Now.LeafDeep);
        foreach (HousePlan.Place place in plan.Places)
        {
            if (place.From < 0 || !place.IsShown) continue;
            Transform port = ports[place.From][place.FromPort];
            Sightlines.Through(eye, port.position, port.right, port.forward, planes, Of(place.Room));
            planes[Of(place.Room) + Sightlines.Sides] = Sightlines.Past(port.position - port.forward * Threshold, port.forward);
            planes[Of(place.Room) + Sightlines.Sides + 1] = Ducts.Now.RoomSide(0f);
            for (int i = Sightlines.Sides + 2; i < Sightlines.PerRoom; i++) planes[Of(place.Room) + i] = planes[Of(place.Room) + Sightlines.Sides];
        }
    }

    static int Of(int room) => Doorway.SlotOf(room) * Sightlines.PerRoom;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Clear() => Now = null;
}
