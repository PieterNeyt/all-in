using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// The evening with the place of the room both are in. Everything else is joined to that.
[Serializable]
public class MovingState : CastleState
{
    public Vector3 At;
    public float Turn;
}

[Serializable]
public struct MovingAsk
{
    // Wants it open or up. Not "the other way", because both can reach for it at once.
    public bool IsRug, IsOpen;
    // The number of a rug is in Port.
    public int Room, Port;
}

// What is there again after Continue: the evening, and the games that are done.
[Serializable]
public class MovingSave
{
    [Serializable]
    public struct Game
    {
        // The place of the game among those in its room.
        public int Room, Place;
        public string State;
    }

    public MovingState Evening;
    public List<Game> Games = new List<Game>();
}

// The castle that moves, on both computers. Only the room everybody is in stands, and the one behind the door that is open; the great hall is a room like
// the others. The players never move along, so chain, bodies and computer know nothing of it.
[DefaultExecutionOrder(-10)]
public class Moving : Post<MovingState, MovingAsk>
{
    [Serializable]
    public struct RoomDoor
    {
        public int Room, Port;
        public Door Door;
        public CandleShelf Shelf;
    }

    const float WideOpen = 84f, Crack = 8f, Near = 2.5f, Parked = 1000f, ParkedApart = 100f, Trembling = 2.6f, Deepest = 5f;
    public const float Stroke = 0.55f, LastStrokes = 1.6f, Silence = 4f, UntilTwelfth = 10f * LastStrokes + Silence;
    // In hours. Nobody comes back a moment before midnight.
    const float LeastLeft = 0.6f;
    // From the middle of the big doors, on the floor of the great hall.
    const float WaitsWithin = 4.5f;
    static readonly string[] PortNames = { "Previous", "Next", "Hall" }, HallPorts = { "Left", "Right", "UpperLeft", "UpperRight" };
    static float Shaking = 0.012f;

    // By number: the great hall first. The friends have none.
    public Room[] Rooms;
    public RoomDoor[] Doors;
    public NookRoom Nook;
    public LiftRug[] Rugs;
    public Midnight Clock;
    public Unease Unease;
    public Air Air;
    public ReflectionProbe Mirror;
    public DiningDoors Dinner;

    // Only where it is decided.
    public event Action<Nook> Opened;
    public event Action<LiftRug> Lifted;

    CastleRules rules;
    IRoomPuzzle[][] puzzles;
    Transform[][] ports;
    Door[][] doors;
    bool[] locked;
    (int, int, int, int, Nook) arranged = (-1, -1, -1, -1, global::Nook.None);
    (int, int, int, int, int) told = (-1, -1, -1, -1, -1);
    int hour, struck, sent, kept;
    bool isOver, isJudge, isContinued;
    float trembles;
    Vector3 mirrorSize, mirrorMiddle;
    AudioSource friends;

    protected override string Line => "castle";

    public Room Here => Rooms[State.Room];
    public bool IsHallShown => Rooms[Ring.Hall].IsShown;
    public bool IsAtTable => State.Room == Ring.Dining && State.Port < 0;

    // Standing still can be a part of the game of a room.
    public bool IsPuzzling => puzzles[State.Room].Length > 0 && (State.Solved >> State.Room & 1) == 0;

    public static string PortName(int room, int port) => room == Ring.Hall ? HallPorts[port] : PortNames[port];
    public Transform PortOf(int room, int port) => ports[room][port];

    void Awake()
    {
        // A guest whose host is gone keeps nothing.
        isJudge = Decides;
        puzzles = Array.ConvertAll(Rooms, r => r == null ? new IRoomPuzzle[0] : r.GetComponentsInChildren<IRoomPuzzle>(true));
        if (isJudge && Chapters.Kept != "") Continue(JsonUtility.FromJson<MovingSave>(Chapters.Kept));
        rules = new CastleRules(State);
        locked = new bool[Doors.Length];
        ports = new Transform[Rooms.Length][];
        doors = new Door[Rooms.Length][];
        for (int i = 0; i < Rooms.Length; i++)
        {
            if (Rooms[i] == null) continue;
            (ports[i], doors[i]) = (new Transform[CastleRules.Ports(i)], new Door[CastleRules.Ports(i)]);
            for (int port = 0; port < ports[i].Length; port++) ports[i][port] = Rooms[i].At(PortName(i, port));
        }
        foreach (RoomDoor door in Doors) doors[door.Room][door.Port] = door.Door;
        (hour, struck) = (State.Hour, State.Struck);
        (mirrorSize, mirrorMiddle) = (Mirror.size, Mirror.center);
    }

    // Before the games themselves start.
    void Continue(MovingSave save)
    {
        isContinued = true;
        State = save.Evening;
        // The evening begins again in the room where it was left, and that room stands where the first one always does.
        (State.IsBegun, State.At, State.Turn, State.LampsOut, State.Mouth) = (false, Vector3.zero, 0f, 0, Mouth.Near);
        State.Clock = Mathf.Min(State.Clock, Ring.Midnight - LeastLeft);
        foreach (MovingSave.Game game in save.Games) puzzles[game.Room][game.Place].Kept = game.State;
    }

    // Every time when all doors are shut and something is different.
    void Keep()
    {
        int now = HashCode.Combine(State.Room, State.Hour, State.Struck, State.Solved, State.Rugs, State.Talks, State.Chatted);
        if (now == kept || State.Port >= 0 || State.IsOver || State.Struck >= Ring.Midnight) return;
        kept = now;
        var save = new MovingSave { Evening = State };
        for (int room = 0; room < puzzles.Length; room++)
            for (int i = 0; i < puzzles[room].Length; i++)
                if (puzzles[room][i].IsDone) save.Games.Add(new MovingSave.Game { Room = room, Place = i, State = puzzles[room][i].Kept });
        Chapters.Keep(JsonUtility.ToJson(save));
    }

    void Start()
    {
        foreach (RoomDoor door in Doors)
        {
            // Every door only shows what is in State.
            door.Door.Decides = false;
            door.Door.Asked += (_, player) => Ask(new MovingAsk { Room = door.Room, Port = door.Port, IsOpen = !door.Door.Now.IsOpen });
        }
        for (int i = 0; i < Rugs.Length; i++)
        {
            int which = i;
            Rugs[i].Asked += () => Ask(new MovingAsk { IsRug = true, Port = which, IsOpen = (State.Rugs >> which & 1) == 0 });
        }
        Tune.Slider("Castle/Hour lasts (s)", () => CastleRules.HourLength, v => CastleRules.HourLength = v, 5f, 200f);
        Tune.Slider("Castle/Clock at the table, times", () => CastleRules.Waiting, v => CastleRules.Waiting = v, 1f, 30f);
        Tune.Slider("Castle/Door shuts after (s)", () => CastleRules.Rest, v => CastleRules.Rest = v, 0.5f, 20f);
        Tune.Slider("Castle/Trembles (m)", () => Shaking, v => Shaking = v, 0f, 0.05f);
        Tune.Text("Castle/Now", () => $"{State.Clock:0.0} h, stands at {State.Hour}, {CastleRules.Lit(State)} of {State.Needed} candles, room {State.Room}, door {State.Port}, {State.Nook}", this);
        Tune.Button("Castle/Light a candle", () => rules.Solve(Array.FindIndex(Rooms, 1, r => (State.Solved >> Array.IndexOf(Rooms, r) & 1) == 0)), this);
        for (int i = 0; i < Rooms.Length; i++)
        {
            int room = i;
            if (Rooms[i] != null) Tune.Button($"Castle/Go to/{Rooms[i].Name}", () => GoTo(room), this);
        }
        Show();
        // In the first room everybody stands beside the bed already.
        if (isContinued && State.Room != 1) Put(State.Room);
    }

    // Only where it is decided, when everybody can walk.
    public void Begin()
    {
        int with = 0;
        for (int i = 0; i < Ring.Dining; i++) if (puzzles[i].Length > 0) with++;
        (State.Needed, State.IsBegun) = (Mathf.Min(with, CastleRules.Candles), true);
        Changed();
    }

    // For testing: the clock stands just before this hour.
    public void SetClock(int next) => State.Clock = Mathf.Max(State.Clock, next - 0.05f);

    // For testing.
    void GoTo(int room)
    {
        if (!Decides || State.Port >= 0) return;
        (State.Room, State.Visited) = (room, State.Visited | 1 << room);
        Show();
        Put(room);
    }

    // Both of them, with the door behind them.
    void Put(int room)
    {
        Transform port = PortOf(room, room == Ring.Hall ? 0 : CastleRules.Next);
        for (int i = 0; i < 2; i++) Stage.Bodies[i].Place(port.position - port.forward * 1.5f + port.right * (i - 0.5f), port.eulerAngles.y + 180f, 0f);
    }

    protected override void Judge(MovingAsk ask, int body)
    {
        if (!State.IsBegun || State.IsOver) return;
        if (!ask.IsRug)
        {
            bool isThis = State.Port >= 0 && (ask.Room == State.Room && ask.Port == State.Port || ask.Room == State.Behind && ask.Port == State.BehindPort);
            if ((isThis && State.IsOpen) != ask.IsOpen) rules.Ask(ask.Room, ask.Port);
            return;
        }
        if ((State.Rugs >> ask.Port & 1) == 1 == ask.IsOpen) return;
        State.Rugs ^= 1 << ask.Port;
        if ((State.Rugs >> ask.Port & 1) == 1) Lifted?.Invoke(Rugs[ask.Port]);
    }

    protected override void Heard(MovingState before)
    {
        if (before != null) return;
        // Whoever comes in later finds everything as it is, without the noise of how it came to be.
        (hour, struck, isOver) = (State.Hour, State.Struck, State.IsOver);
        Show();
        Moved start = NetPlayer.Mine.StoodAt;
        if (start.Scene == Stage.Scene) Stage.Me.Place(start.Body.Place, start.Body.Turn, start.Body.Up);
        // Continued together: nobody stood here yet, and the bed is in the first room.
        else if (State.Room != 1) Put(State.Room);
    }

    protected override void Update()
    {
        base.Update();
        if (isJudge && State.IsBegun) Decide();
        Show();
        if (trembles > 0f) Tremble();
        Catch(Stage.Me);
        if (IsAlone) Catch(Stage.Other);
    }

    void Decide()
    {
        for (int i = 1; i < Ring.Dining; i++)
            if ((State.Solved >> i & 1) == 0 && puzzles[i].Length > 0 && Array.TrueForAll(puzzles[i], p => p.IsDone)) rules.Solve(i);

        (int room, int port) = (State.Room, State.Port);
        bool isShut = true, isNear = false, isIn = false, isFirst = false, isSecond = false;
        if (port >= 0)
        {
            Door front = doors[room][port], back = State.Behind == Ring.Stone ? null : doors[State.Behind][State.BehindPort];
            isShut = front.IsShut && (back == null || back.IsShut);
            // Through a crack nobody comes.
            isIn = !NookRoom.IsPeep(State.Nook) && (front.IsSomebodyIn() || back != null && back.IsSomebodyIn());
            Transform at = PortOf(room, port);
            (isFirst, isSecond) = (IsBeyond(at, 0), IsBeyond(at, 1));
            foreach (Player body in Stage.Bodies) isNear |= Vector3.Distance(body.transform.position, at.position) < Near;
        }
        rules.Tick(Time.deltaTime, isShut, isNear, isIn, isFirst, isSecond, AreAtDoors);
        if (State.Room != room) (State.At, State.Turn) = (Here.transform.position, Here.transform.eulerAngles.y);
        if (port < 0 && State.Port >= 0) Opened?.Invoke(State.Nook);
        Keep();

        int now = HashCode.Combine(HashCode.Combine(State.Room, State.Port, (State.IsOpen, State.IsSlammed), State.Nook, State.Hour, State.Struck, State.Solved, State.Rugs), State.LampsOut, State.Mouth, State.FeltTug, State.IsOver, (int)(State.Clock * 60f));
        if (now == sent) return;
        sent = now;
        Changed();
    }

    bool IsBeyond(Transform port, int body) => port.InverseTransformPoint(Stage.Bodies[body].transform.position).z > 0f;

    bool AreAtDoors => State.Room == Ring.Hall && Array.TrueForAll(Stage.Bodies, b => Vector3.Distance(b.transform.position, Dinner.transform.position) < WaitsWithin);

    // Both in the dining hall, the threshold included.
    public bool AreBothAtTable()
    {
        if (State.Port < 0) return State.Room == Ring.Dining;
        Transform at = PortOf(State.Room, State.Port);
        return rules.IsAtTable(IsBeyond(at, 0)) && rules.IsAtTable(IsBeyond(at, 1));
    }

    // ---- What everybody sees and hears

    void Show()
    {
        var now = (State.Room, State.Port, State.Behind, State.BehindPort, State.Nook);
        if (now != arranged)
        {
            // The leaves of the guest can run behind: what is behind them only goes when they are shut.
            if (arranged.Item1 >= 0 && !AreShut())
            {
                foreach (RoomDoor door in Doors)
                {
                    if (door.Door.IsShut) continue;
                    // The next door is open already on the other computer.
                    if (State.IsOpen) door.Door.Hurry();
                    if (door.Door.Now.IsOpen) door.Door.Show(new Door.State { IsLocked = door.Door.Now.IsLocked });
                }
                return;
            }
            Arrange();
            arranged = now;
        }
        if (State.Hour != hour) Shift();
        if (State.Struck != struck)
        {
            struck = State.Struck;
            StartCoroutine(Strike(struck));
        }
        Mark();
        ShowDoors();
        for (int i = 0; i < Rugs.Length; i++) Rugs[i].Show((State.Rugs >> i & 1) == 1);
        if (IsHallShown) Clock.Show(Mathf.Min(-1f, (State.Clock - Ring.Midnight) * 3600f));
        if (State.IsOver && !isOver) End();
        isOver = State.IsOver;
        (Carried.WereLate, Carried.FeltTug) = (State.WereLate, State.FeltTug);
    }

    bool AreShut()
    {
        foreach (RoomDoor door in Doors) if (!door.Door.IsShut) return false;
        return true;
    }

    void Arrange()
    {
        Room here = Here, behind = State.Port >= 0 && State.Behind != Ring.Stone ? Rooms[State.Behind] : null;
        for (int i = 0; i < Rooms.Length; i++)
        {
            if (Rooms[i] == null) continue;
            bool isShown = Rooms[i] == here || Rooms[i] == behind;
            if (!isShown) Rooms[i].transform.position = Vector3.down * (Parked + ParkedApart * i);
            Rooms[i].Show(isShown);
        }
        here.transform.SetPositionAndRotation(State.At, Quaternion.Euler(0f, State.Turn, 0f));
        Transform port = State.Port >= 0 ? PortOf(State.Room, State.Port) : null;
        if (behind != null) Join(behind, PortOf(State.Behind, State.BehindPort), port);
        Nook.Show(State.Port >= 0 ? State.Nook : global::Nook.None, port, State.Port >= 0 ? doors[State.Room][State.Port] : null, State.NooksMet);
        if (port != null)
        {
            bool isPeep = NookRoom.IsPeep(State.Nook);
            (doors[State.Room][State.Port].Widest, doors[State.Room][State.Port].Chained) = (isPeep ? Crack : WideOpen, isPeep ? ". It is on a chain, you can only look" : "");
        }
        if (behind != null) (doors[State.Behind][State.BehindPort].Widest, doors[State.Behind][State.BehindPort].Chained) = (WideOpen, "");

        Transform hall = Rooms[Ring.Hall].transform;
        Unease.enabled = Mirror.enabled = IsHallShown;
        // The box of a mirror does not turn along.
        bool isAcross = Mathf.Abs(hall.forward.x) > 0.5f;
        Mirror.size = isAcross ? new Vector3(mirrorSize.z, mirrorSize.y, mirrorSize.x) : mirrorSize;
        Mirror.center = hall.rotation * mirrorMiddle;
        Air.Floor = IsHallShown ? hall.position.y : here.transform.position.y;
        Air.Set();
        Physics.SyncTransforms();
        if (State.IsBegun) RoomLinks.Enter(here);
    }

    // Port against port, face to face.
    static void Join(Room room, Transform own, Transform to)
    {
        Quaternion turn = to.rotation * Quaternion.Euler(0f, 180f, 0f) * Quaternion.Inverse(Quaternion.Inverse(room.transform.rotation) * own.rotation);
        Vector3 inside = room.transform.InverseTransformPoint(own.position);
        room.transform.SetPositionAndRotation(to.position - turn * inside, turn);
    }

    // Locks and candles, only when something about them changed.
    void Mark()
    {
        int lit = CastleRules.Lit(State);
        var now = (State.Room, State.Hour, lit, State.Needed, State.Struck);
        if (now == told) return;
        if (told.Item3 >= 0 && lit > told.Item3) Mixer.Here.Play("Bell", Stage.View.transform.position + Vector3.up * 4f, 0.7f);
        told = now;
        bool isServed = CastleRules.IsServed(State), isSet = State.Needed > 0 && CastleRules.IsTableSet(State);
        for (int i = 0; i < Doors.Length; i++)
        {
            RoomDoor door = Doors[i];
            locked[i] = CastleRules.IsLocked(State, door.Room, door.Port);
            door.Door.Answer = CastleRules.Behind(door.Room, door.Port, State.Hour, out _) == CastleRules.Friends ? "Locked. The room of your friends." : "Locked.";
            // At midnight all candles burn, so that everybody sees where they lean.
            door.Shelf.Show(isServed ? CastleRules.Candles : lit, (isServed || isSet) && CastleRules.WayToTable(door.Room, State.Hour) == door.Port);
        }
        Dinner.Show(isServed);
        doors[Ring.Hall][(int)Ring.HallDoor.Right].Answer = isSet ? "The table is set. Wait here. The clock hurries." : $"Dinner is at midnight. It is only {State.Struck - 12}.";
        bool areNear = State.Room == Ring.Hall && CastleRules.Behind(Ring.Hall, 0, State.Hour, out _) == CastleRules.Friends;
        if (areNear && friends == null) friends = Mixer.Here.Loop("Breath", PortOf(Ring.Hall, 0), 0.5f);
        if (friends != null) friends.mute = !areNear;
    }

    void ShowDoors()
    {
        for (int i = 0; i < Doors.Length; i++)
        {
            RoomDoor door = Doors[i];
            bool isBetween = State.Port >= 0 && (door.Room == State.Room && door.Port == State.Port || door.Room == State.Behind && door.Port == State.BehindPort && State.Behind != Ring.Stone);
            bool isOpen = isBetween && State.IsOpen;
            Door.State was = door.Door.Now;
            if (was.IsOpen == isOpen && was.IsLocked == locked[i]) continue;
            if (was.IsOpen && !isOpen && State.IsSlammed) Slam(door.Door, isBetween && door.Room == State.Room);
            door.Door.Show(new Door.State { IsOpen = isOpen, IsLocked = locked[i] });
        }
    }

    // Two leaves back to back are one sound.
    static void Slam(Door door, bool isLoud)
    {
        door.Hurry();
        if (isLoud) Mixer.Here.Play("Door slams", door.transform.position + Vector3.up * 1.5f, 0.8f);
    }

    // Whoever slipped back through a door that was already shut on the other computer falls out of the castle.
    void Catch(Player body)
    {
        float floor = Here.transform.position.y;
        if (State.Port >= 0 && State.Behind != Ring.Stone) floor = Mathf.Min(floor, Rooms[State.Behind].transform.position.y);
        if (!State.IsBegun || body.transform.position.y > floor - Deepest) return;
        Transform nearest = ports[State.Room][0];
        foreach (Transform port in ports[State.Room]) if (Flat(port.position - body.transform.position) < Flat(nearest.position - body.transform.position)) nearest = port;
        body.Place(nearest.TransformPoint(0f, 0.05f, -1.5f), nearest.eulerAngles.y + 180f, 0f);
    }

    static float Flat(Vector3 way) => new Vector2(way.x, way.z).sqrMagnitude;

    // Stone drags along behind the walls.
    void Shift()
    {
        hour = State.Hour;
        trembles = Trembling;
        TornSeam.Shake(Trembling);
        Vector3 ears = Stage.View.transform.position;
        Mixer.Here.Play("Castle moves", ears + Vector3.down, 1f);
        Mixer.Here.Play("Dust trickle", ears + Vector3.up * 2.5f, 0.6f);
    }

    void Tremble()
    {
        trembles = Mathf.Max(0f, trembles - Time.deltaTime);
        float most = Settings.CalmCamera.IsOn ? 0f : Shaking * Mathf.Sin(trembles / Trembling * Mathf.PI);
        Stage.View.transform.localPosition = new Vector3(Mathf.PerlinNoise(Time.time * 17f, 0f) - 0.5f, Mathf.PerlinNoise(0f, Time.time * 21f) - 0.5f, 0f) * (most * 2f);
    }

    // Before the last stroke of midnight it waits too long.
    IEnumerator Strike(int which)
    {
        int strokes = which - 12;
        for (int i = 0; i < strokes; i++)
        {
            Mixer.Here.Play("Clock strike", IsHallShown ? Clock.transform.position : Stage.View.transform.position + Vector3.up * 5f, IsHallShown ? 1f : 0.55f);
            yield return new WaitForSeconds(which < Ring.Midnight ? Stroke : i == strokes - 2 ? Silence : LastStrokes);
        }
    }

    void End()
    {
        if (!State.WereLate) return;
        Mixer.Here.Hold(3f);
        Transform eye = Stage.View.transform;
        Mixer.Here.Play("Far steps", eye.position - eye.forward * 6f, 1f);
    }

    // For the host, when the evening is over: this door flies open, locked or not.
    public void Burst(int port)
    {
        State.Behind = CastleRules.Behind(State.Room, port, State.Hour, out State.BehindPort);
        (State.Port, State.IsOpen, State.IsSlammed, State.Nook) = (port, true, false, global::Nook.None);
    }

    // The doors that are open now go as fast as they can.
    public void Hurry()
    {
        if (State.Port < 0) return;
        doors[State.Room][State.Port].Hurry();
        if (State.Behind != Ring.Stone) doors[State.Behind][State.BehindPort].Hurry();
    }

    protected override void OnDestroy()
    {
        base.OnDestroy();
        RoomLinks.Enter(null);
    }
}
