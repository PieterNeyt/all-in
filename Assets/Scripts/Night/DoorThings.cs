using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class DoorThing
{
    public int Id;
    public Good What;
    // The doorway as seen from the room where it was put.
    public int Room, Port;
    // Of a wedge: seconds that it still holds.
    public float Left;
}

[Serializable]
public class DoorThingsState
{
    public List<DoorThing> Set = new List<DoorThing>();
    // Only go up: the last number given, how often he fell over a rope, and how often he pounded on a wedged door.
    public int Last, Trips, Pounds;
    public int PoundRoom, PoundPort;
}

[Serializable]
public struct DoorThingAsk
{
    public int Room, Port;
}

// What somebody leaves in a doorway: a rope he falls over, and a wedge that holds the door shut. Used by keeping the key down at a door.
// After House, which shows the doors, and Bags, which puts the thing in the hand.
[DefaultExecutionOrder(28)]
public class DoorThings : Post<DoorThingsState, DoorThingAsk>
{
    public const float Holds = 15f, Lies = 5f;
    const float Reach = 3f, PoundHigh = 1.3f, PoundsEvery = 1.8f;

    public static DoorThings Now { get; private set; }

    // Prefabs: both lie as seen from the room, with z to the door.
    public GameObject Rope, Wedge;

    readonly Dictionary<int, GameObject> shown = new Dictionary<int, GameObject>();
    int trips, pounds;
    float mayPound;

    protected override string Line => "door things";

    void Awake() => Now = this;

    void Start()
    {
        foreach (House.RoomDoor door in House.Now.Doors)
        {
            (int room, int port) = (door.Room, door.Port);
            door.Door.AskedMore += _ => Use(room, port);
        }
    }

    protected override void OnDestroy()
    {
        base.OnDestroy();
        if (Now == this) Now = null;
    }

    // ---- For everybody

    public bool IsWedged(int room, int port) => Find(Good.Wedge, room, port) != null;

    // From both sides of the door.
    DoorThing Find(Good what, int room, int port)
    {
        if (State.Set.Count == 0) return null;
        int behind = House.Now.Behind(room, port, out int own);
        return State.Set.Find(t => t.What == what && (t.Room == room && t.Port == port || t.Room == behind && t.Port == own));
    }

    // Only where it is decided: whoever wants through here does not get through, and is heard.
    public bool Stops(int room, int port)
    {
        if (!IsWedged(room, port)) return false;
        if (Time.time < mayPound) return true;
        mayPound = Time.time + PoundsEvery;
        State.Pounds++;
        (State.PoundRoom, State.PoundPort) = (room, port);
        Changed();
        return true;
    }

    // ---- For a chase that begins again

    public string Keep() => JsonUtility.ToJson(State);
    public void GiveBack(string words)
    {
        DoorThingsState kept = JsonUtility.FromJson<DoorThingsState>(words);
        (State.Set, State.Last) = (kept.Set, Mathf.Max(State.Last, kept.Last));
        Changed();
    }

    // ---- Where it is decided

    protected override void Judge(DoorThingAsk ask, int body)
    {
        Good what = Bags.Now.Held(body);
        if (what is not (Good.Rope or Good.Wedge)) return;
        RoomSpot at = Crew.Now.At(body);
        if (!Tools.CanUse(body) || at.Room != ask.Room || (House.Now.PortOf(ask.Room, ask.Port).At - at.At).magnitude > Reach || !Fits(what, ask.Room, ask.Port)) return;
        Bags.Now.Spend(body);
        State.Set.Add(new DoorThing { Id = ++State.Last, What = what, Room = ask.Room, Port = ask.Port, Left = Holds });
        Changed();
    }

    bool Fits(Good what, int room, int port)
    {
        if (House.Now.IsLocked(room, port) || OneUse.IsHome || Find(what, room, port) != null) return false;
        return what == Good.Rope || what == Good.Wedge && !House.Now.IsDoorOpen(room, port);
    }

    void Decide()
    {
        if (State.Set.Count == 0) return;
        if (State.Set.RemoveAll(t => Night.Now.State.Phase == NightPhase.Home || t.What == Good.Wedge && t.Left <= 0f) > 0) Changed();
        if (!Hunter.Now.IsAbout || Hunter.Now.IsDazed || Hunter.Now.State.Mood == HunterMood.Stares) return;
        DoorThing rope = State.Set.Find(t => t.What == Good.Rope && SeenFrom(t.Room, t.Port, Hunter.Now.Where, out Vector3 him) && RopeRules.Trips(him));
        if (rope == null) return;
        Hunter.Now.Daze(Lies);
        State.Set.Remove(rope);
        State.Trips++;
        Changed();
    }

    // Where somebody is as seen from a doorway, also when he is in the room behind it.
    static bool SeenFrom(int room, int port, RoomSpot who, out Vector3 at)
    {
        at = default;
        int behind = House.Now.Behind(room, port, out int own);
        if (who.Room != room && who.Room != behind) return false;
        RoomSpot door = who.Room == room ? House.Now.PortOf(room, port) : House.Now.PortOf(behind, own);
        at = Quaternion.Euler(0f, -door.Turn, 0f) * (who.At - door.At);
        if (who.Room != room) at = new Vector3(-at.x, at.y, -at.z);
        return true;
    }

    // ---- On every computer

    protected override void Update()
    {
        base.Update();
        foreach (DoorThing thing in State.Set) thing.Left -= Time.deltaTime;
        if (Decides) Decide();
        Offer();
        Hear();
        Show();
    }

    void Offer()
    {
        Good what = Tools.CanUse(Me) ? Bags.Now.Held(Me) : Good.None;
        foreach (House.RoomDoor door in House.Now.Doors)
        {
            door.Door.Waits = IsWedged(door.Room, door.Port) ? "A wedge holds it shut" : "";
            door.Door.More = door.Room != House.Now.Here || !Fits(what, door.Room, door.Port) ? "" : what == Good.Rope ? "Tie the rope across" : "Wedge it shut";
        }
        Player mine = Crew.Now.Mine;
        if (mine.HasControl && mine.About == "" && (what is Good.Rope or Good.Wedge)) mine.Tell(OneUse.IsHome ? "Keep it for the night" : what == Good.Rope ? "For a doorway. He falls over it" : "For a door that is shut");
    }

    void Use(int room, int port) => Ask(new DoorThingAsk { Room = room, Port = port });

    // Whoever comes in later does not hear what is over.
    protected override void Heard(DoorThingsState before)
    {
        if (before == null) (trips, pounds) = (State.Trips, State.Pounds);
    }

    void Hear()
    {
        if (trips != State.Trips) FarSound.Play("Rope snaps", Hunter.Now.Where, 1f);
        trips = State.Trips;
        if (pounds == State.Pounds) return;
        pounds = State.Pounds;
        RoomSpot door = House.Now.PortOf(State.PoundRoom, State.PoundPort);
        AudioSource pounding = FarSound.Play("Wedge pounds", new RoomSpot(State.PoundRoom, door.At + Vector3.up * PoundHigh), 1f);
        if (pounding != null) pounding.minDistance = 4f;
        int behind = House.Now.Behind(State.PoundRoom, State.PoundPort, out int own);
        House.Now.DoorOf(State.PoundRoom, State.PoundPort).Try();
        House.Now.DoorOf(behind, own).Try();
    }

    void Show()
    {
        foreach (DoorThing thing in State.Set) if (!shown.ContainsKey(thing.Id)) shown[thing.Id] = Put(thing);
        if (shown.Count == State.Set.Count) return;
        foreach (int id in new List<int>(shown.Keys))
        {
            if (State.Set.Exists(t => t.Id == id)) continue;
            if (shown[id].name == "Wedge") Mixer.Here.Play("Wedge slips", shown[id].transform.position, 0.7f);
            Destroy(shown[id]);
            shown.Remove(id);
        }
    }

    // In its room, because rooms are put elsewhere.
    GameObject Put(DoorThing thing)
    {
        Room room = House.Now.Rooms[thing.Room];
        RoomSpot door = House.Now.PortOf(thing.Room, thing.Port);
        Quaternion turn = Quaternion.Euler(0f, door.Turn, 0f);
        bool isRope = thing.What == Good.Rope;
        GameObject made = Instantiate(isRope ? Rope : Wedge, room.transform);
        made.name = isRope ? "Rope" : "Wedge";
        made.transform.SetLocalPositionAndRotation(door.At + turn * (isRope ? new Vector3(0f, 0f, -RopeRules.Inside) : new Vector3(0.3f, 0f, -0.1f)), turn);
        House.Mark(made.transform, thing.Room);
        foreach (Renderer part in made.GetComponentsInChildren<Renderer>()) part.forceRenderingOff = !room.IsShown;
        if (House.Now.IsPlaced(thing.Room)) Mixer.Here.Play(isRope ? "Rope creaks" : "Wedge kicked", made.transform.position, 0.7f);
        return made;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Clear() => Now = null;
}
