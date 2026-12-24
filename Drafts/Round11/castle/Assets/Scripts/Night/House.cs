using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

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
        // Hangs in the open door of a room that is seen when what is behind it cannot stand there.
        public GameObject Dark;
    }

    // Walls and doorways stick out a little on the side of the room before them.
    const float Parked = 1000f, ParkedApart = 100f, Threshold = 0.6f, Feet = 0.2f, Outside = 0.5f, DeepIn = 1.5f;
    // Metres that a sound would rather go around than through a shut door.
    const float ShutCost = 8f, EarHigh = 1.5f;
    static readonly int Sides = Shader.PropertyToID("_DoorwaySides"), Lights = Shader.PropertyToID("_DoorwayLights");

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
    readonly Vector4[] planes = new Vector4[(NightRing.Most + 1) * Sightlines.PerRoom];
    readonly float[] lights = new float[NightRing.Most + 1];
    Transform[][] ports;
    RoomSpot[][] spots;
    RoomDoor[][] doors;
    NpcRoomGround[] grounds;
    // What is solid in a room, and of a room that stands in the way what was switched off.
    Collider[][] solids;
    Collider[][] off;
    Vector3 mirrorSize, mirrorMiddle;
    readonly int[] marked = new int[Crew.Most];
    int hunterMarked;
    (int here, ulong open, int[] order) placed = (-1, 0, null);
    ulong shown;

    // The room of this computer's own player.
    public int Here { get; private set; } = NightRing.Bedroom;

    static int[] Order => Night.Now == null ? Array.Empty<int>() : Night.Now.State.Order;
    static int Opened => Night.Now.State.Opened;

    void Awake()
    {
        Now = this;
        (ports, spots, doors, grounds) = (new Transform[Rooms.Length][], new RoomSpot[Rooms.Length][], new RoomDoor[Rooms.Length][], new NpcRoomGround[Rooms.Length]);
        (solids, off) = (new Collider[Rooms.Length][], new Collider[Rooms.Length][]);
        (mirrorSize, mirrorMiddle) = (Mirror.size, Mirror.center);
        for (int i = 0; i < Rooms.Length; i++)
        {
            if (Rooms[i] == null) continue;
            solids[i] = Rooms[i].GetComponentsInChildren<Collider>(true);
            int count = NightRing.Ports(i);
            (ports[i], spots[i], doors[i]) = (new Transform[count], new RoomSpot[count], new RoomDoor[count]);
            for (int port = 0; port < count; port++)
            {
                ports[i][port] = Rooms[i].At(NightRing.PortName(i, port));
                spots[i][port] = SpotIn(i, ports[i][port].position, ports[i][port].eulerAngles.y);
            }
            Mark(Rooms[i], i);
            Rooms[i].GetComponent<RoomLight>().Number = i + 1;
        }
        foreach (RoomDoor door in Doors) doors[door.Room][door.Port] = door;
        plan = new HousePlan(spots, Array.ConvertAll(Rooms, r => r == null ? default : r.Bounds));
        Place();
    }

    void Start()
    {
        foreach (RoomDoor door in Doors) door.Door.Asked += (_, player) => Line.Want(door.Room, door.Port, !door.Door.Now.IsOpen);
        // The hunter walks on them, and making them takes a moment: now, behind the cover.
        if (Session.Decides) for (int i = 0; i < Rooms.Length; i++) if (Rooms[i] != null) Ground(i);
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
        RoomSpot port = PortOf(room, room == NightRing.Hall ? NightRing.Left : NightRing.ToHall);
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
        ShowDoors();
        Place();
        MarkPeople();
    }

    // ---- Places

    public Vector3 World(RoomSpot spot) => Rooms[spot.Room].transform.TransformPoint(spot.At);

    // Of a place in the world of this computer. Where two rooms stand in the same place it is the one that is seen there.
    public RoomSpot SpotOf(Vector3 place, float turn = 0f) => SpotIn(RoomAt(place), place, turn);

    RoomSpot SpotIn(int room, Vector3 place, float turn) => new RoomSpot(room, Rooms[room].transform.InverseTransformPoint(place), Mathf.Repeat(turn - Rooms[room].transform.eulerAngles.y, 360f));

    public int RoomAt(Vector3 place)
    {
        if (IsIn(Here, place, 0f)) return Here;
        foreach (HousePlan.Place room in plan.Places) if (room.IsShown && IsIn(room.Room, place, 0f) && Sightlines.Shows(planes, (room.Room + 1) * Sightlines.PerRoom, place)) return room.Room;
        foreach (HousePlan.Place room in plan.Places) if (IsIn(room.Room, place, 0f)) return room.Room;
        for (int i = 0; i < Rooms.Length; i++) if (Rooms[i] != null && IsIn(i, place, 0f)) return i;
        return Here;
    }

    bool IsIn(int room, Vector3 place, float around)
    {
        Bounds bounds = Rooms[room].Bounds;
        bounds.Expand(around * 2f);
        return bounds.Contains(Rooms[room].transform.InverseTransformPoint(place + Vector3.up * Feet));
    }

    // Whether what is in that room can be drawn and heard straight on this computer now. Behind a shut door it stands there too, but nobody sees it.
    public bool IsPlaced(int room) => plan.IndexOf(room) >= 0;

    // Puts the body of this computer in any room, also one that did not stand here.
    public void Bring(RoomSpot spot)
    {
        Here = spot.Room;
        Place();
        Crew.Now.Mine.Place(World(spot) + Vector3.up * 0.05f, spot.Turn + Rooms[Here].transform.eulerAngles.y, 0f);
    }

    // ---- What leads where: the same on every computer

    public static int Ports(int room) => NightRing.Ports(room);
    // -1 when that door leads nowhere.
    public int Behind(int room, int port, out int behindPort) => NightRing.Behind(Order, room, port, out behindPort);
    public bool IsDoorOpen(int room, int port) => Line.IsOpen(room, port);
    // Also for a door that leads nowhere, and for that of the bedroom as long as nobody has the key.
    public bool IsLocked(int room, int port) => NightRing.IsLocked(Order, Opened, room, port) || Night.Now.IsShutIn && (room == NightRing.Bedroom || room == NightRing.Hall && port == NightRing.Left);
    // The doors one after the other; empty when there is no way. Locked ones do not count.
    public List<(int room, int port)> Way(int from, int to) => NightRing.Way(Order, Opened, from, to);
    // On the floor in the doorway, seen from this room.
    public RoomSpot PortOf(int room, int port) => spots[room][port];
    // For what hangs on a door: seals, planks, plates.
    public Door DoorOf(int room, int port) => doors[room][port].Door;
    // Only where it is decided. The hunter uses it as well. A door that somebody stands in shuts as soon as he is gone.
    public void Open(int room, int port, bool isOpen) => Line.Open(room, port, isOpen);

    // Where one can walk inside a room, in places of the room itself.
    public NpcGround Ground(int room) => grounds[room] ??= MakeGround(room);

    NpcRoomGround MakeGround(int room)
    {
        Transform inside = Rooms[room].transform, solid = room == NightRing.Hall ? inside : inside.Find("Solid");
        BoxCollider[] boxes = Array.FindAll(solid.GetComponentsInChildren<BoxCollider>(), b => !b.isTrigger && b.GetComponentInParent<Door>() == null);
        return new NpcRoomGround(Rooms[room].Name, Array.ConvertAll(boxes, box => new NpcBox
        {
            Middle = inside.InverseTransformPoint(box.transform.TransformPoint(box.center)), Half = Vector3.Scale(box.size, box.transform.lossyScale) / 2f,
            X = inside.InverseTransformDirection(box.transform.right), Y = inside.InverseTransformDirection(box.transform.up), Z = inside.InverseTransformDirection(box.transform.forward),
        }), Array.ConvertAll(spots[room], s => s.At), Array.ConvertAll(spots[room], s => Quaternion.Euler(0f, s.Turn, 0f) * Vector3.forward));
    }

    // How a sound from a room that does not stand here arrives: out of which doorway of this room, how far it came and through how many shut doors. False: not at all.
    public bool Hear(RoomSpot spot, out Vector3 from, out float length, out int shut)
    {
        var far = new float[Rooms.Length];
        var doorsShut = new int[Rooms.Length];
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
                int isShut = IsDoorOpen(room, port) ? 0 : 1;
                float longer = far[room] + Vector3.Distance(at[room], spots[room][port].At) + isShut * ShutCost;
                if (longer >= far[behind]) continue;
                (far[behind], doorsShut[behind], at[behind], last[behind]) = (longer, doorsShut[room] + isShut, spots[behind][own].At, own);
            }
        }
        shut = doorsShut[Here];
        (from, length) = (Vector3.zero, 0f);
        if (float.IsInfinity(far[Here])) return false;
        from = spot.Room == Here ? World(spot) : ports[Here][last[Here]].position + Vector3.up * EarHigh;
        length = far[Here] - shut * ShutCost;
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

    // Past the outer face of the wall you are in the next room. Somebody who was put in another room takes that one as it stands.
    void FindMe()
    {
        Vector3 me = Crew.Now.Mine.transform.position;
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

    void Place()
    {
        ulong open = 0;
        foreach (RoomDoor door in Doors) if (IsAjar(door.Room, door.Port)) open |= HouseDoors.Bit(door.Room, door.Port);
        var now = (Here, open, Order);
        if (now == placed) return;
        placed = now;
        plan.Make(Here, Order, (room, port) => (open & HouseDoors.Bit(room, port)) != 0);

        bool hasMoved = false;
        for (int i = 0; i < Rooms.Length; i++) if (Rooms[i] != null && plan.IndexOf(i) < 0) hasMoved |= Put(i, Vector3.down * (Parked + ParkedApart * i), Quaternion.identity);
        foreach (HousePlan.Place place in plan.Places) if (place.From >= 0) hasMoved |= Put(place.Room, World(new RoomSpot(Here, place.At)), Quaternion.Euler(0f, Mathf.Round(Rooms[Here].transform.eulerAngles.y + place.Turn), 0f));
        for (int i = 0; i < Rooms.Length; i++) if (Rooms[i] != null) Clear(i, plan.IndexOf(i) >= 0 && plan.Places[plan.IndexOf(i)].IsInTheWay);
        if (hasMoved) Physics.SyncTransforms();
        for (int i = 0; i < Rooms.Length; i++) if (Rooms[i] != null) Rooms[i].Show(plan.IndexOf(i) >= 0 && plan.Places[plan.IndexOf(i)].IsShown);
        foreach (RoomDoor door in Doors) door.Dark.SetActive(Rooms[door.Room].IsShown && (open & HouseDoors.Bit(door.Room, door.Port)) != 0 && !plan.IsJoined(door.Room, door.Port));
        ShareLight();

        Room hall = Rooms[NightRing.Hall];
        Unease.enabled = Mirror.enabled = hall.IsShown;
        // The box of a mirror does not turn along.
        bool isAcross = Mathf.Abs(hall.transform.forward.x) > 0.5f;
        Mirror.size = isAcross ? new Vector3(mirrorSize.z, mirrorSize.y, mirrorSize.x) : mirrorSize;
        Mirror.center = hall.transform.rotation * mirrorMiddle;
        Air.Floor = (hall.IsShown ? hall : Rooms[Here]).transform.position.y;
        Air.Set();
    }

    // Nobody walks against a room that he does not see.
    void Clear(int room, bool isInTheWay)
    {
        if (isInTheWay == (off[room] != null)) return;
        if (isInTheWay) off[room] = Array.FindAll(solids[room], s => s != null && s.enabled);
        foreach (Collider solid in off[room]) solid.enabled = !isInTheWay;
        if (!isInTheWay) off[room] = null;
    }

    bool Put(int room, Vector3 at, Quaternion turn)
    {
        Transform moved = Rooms[room].transform;
        if ((moved.position - at).sqrMagnitude < 1e-6f && Quaternion.Angle(moved.rotation, turn) < 0.01f) return false;
        moved.SetPositionAndRotation(at, turn);
        return true;
    }

    void ShowDoors()
    {
        ulong now = Line.State.Open;
        foreach (RoomDoor door in Doors)
        {
            bool isOpen = Line.IsOpen(door.Room, door.Port), isLocked = IsLocked(door.Room, door.Port);
            if (door.Door.Now.IsOpen != isOpen || door.Door.Now.IsLocked != isLocked) door.Door.Show(new Door.State { IsOpen = isOpen, IsLocked = isLocked });
            door.Door.Answer = Behind(door.Room, door.Port, out _) == NightRing.Stone ? "Nothing but stone behind it." : "Locked.";
            if (((now ^ shown) & HouseDoors.Bit(door.Room, door.Port)) != 0) DoorMoved?.Invoke(door.Room, door.Port, isOpen);
        }
        shown = now;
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
            int number = body == Crew.Now.Me ? 0 : Crew.Now.At(body).Room + 1;
            if (marked[body] == number) continue;
            marked[body] = number;
            Number(Crew.Now.Bodies[body], (uint)number);
        }
        // While he stares the hunter is not at work yet.
        int hunter = (Night.Now.State.Phase == NightPhase.Stare ? NightRing.Hall : Hunter.Now.State.At.Room) + 1;
        if (hunter == hunterMarked) return;
        hunterMarked = hunter;
        Number(Him, (uint)hunter);
    }

    // The bounced light of a room only reaches the rooms behind its open doors.
    void ShareLight()
    {
        for (int i = 0; i < Rooms.Length; i++) lights[i + 1] = 1 << i + 1;
        foreach (HousePlan.Place place in plan.Places)
        {
            if (place.From < 0 || !place.IsShown) continue;
            lights[place.Room + 1] += 1 << place.From + 1;
            lights[place.From + 1] += 1 << place.Room + 1;
        }
        Shader.SetGlobalFloatArray(Lights, lights);
    }

    void Cut(ScriptableRenderContext context, Camera camera)
    {
        Vector3 eye = camera.transform.position;
        Sightlines.All(planes, 0, planes.Length);
        if (camera.cameraType == CameraType.Game)
        {
            for (int i = 0; i < Rooms.Length; i++) if (Rooms[i] != null && !Rooms[i].IsShown) Sightlines.Nothing(planes, Of(i));
            // Whoever stands before another one comes first in the list.
            foreach (HousePlan.Place place in plan.Places)
            {
                if (place.From < 0 || !place.IsShown) continue;
                Transform port = ports[place.From][place.FromPort];
                int own = Of(place.Room);
                if (place.Deep == 1)
                {
                    Sightlines.Through(eye, port.position, port.right, port.forward, planes, own);
                    planes[own + Sightlines.Sides] = Sightlines.Past(port.position - port.forward * Threshold, port.forward);
                    continue;
                }
                for (int i = 0; i < Sightlines.Sides; i++) planes[own + i] = planes[Of(place.From) + i];
                Sightlines.Through(eye, port.position, port.right, port.forward, planes, own + Sightlines.Sides);
            }
        }
        Shader.SetGlobalVectorArray(Sides, planes);
    }

    static int Of(int room) => (room + 1) * Sightlines.PerRoom;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Clear() => Now = null;
}
