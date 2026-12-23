using System;

// What stands behind a door that leads to stone. The order of a part of them is the order in which they are met.
public enum Nook { None, Wall, Table, Pyjamas, Pillows, Eye, Vent }

// Where the voices of the friends come from.
public enum Mouth { Near, Door, Far }

// The whole truth about the evening, as far as it needs no places. Rooms are those of Ring: 1 to 12, and 0 for the great hall.
[Serializable]
public class CastleState
{
    public bool IsBegun;
    // The room both are in, and the door of it that is open or still falling shut: -1 for none.
    public int Room = 1, Port = -1, Behind, BehindPort;
    // Slammed: it makes way for another door.
    public bool IsOpen, IsSlammed;
    public Nook Nook;
    public int NooksMet;
    // The hour the castle stands at, and the last one that struck. The first can be late.
    public int Hour = Ring.Evening, Struck = Ring.Evening;
    public float Clock = Ring.Evening;
    // A bit for every room.
    public int Solved, Visited = 1 << 1;
    public int Needed;
    public int Rugs;
    public int LampsOut;
    public Mouth Mouth;
    public bool HasCalled, FeltTug, IsOver, WereLate;
}

// The doors, the clock and the candles, without anything of Unity. One door is open at a time, so there are never more than two rooms.
public class CastleRules
{
    public const int Previous = 0, Next = 1, ToHall = 2, Candles = 3, Friends = 10;
    // In seconds, and how much faster the clock runs for whoever waits at the table.
    public static float HourLength = 50f, Rest = 2f, Settle = 0.5f, Remembers = 5f, Waiting = 6f;
    static readonly Nook[] Order = { Nook.Table, Nook.Wall, Nook.Pyjamas, Nook.Pillows, Nook.Eye };
    static readonly bool[] allHaveOne = { true, true, true, true, true, true, true, true, true, true, true, true };

    public readonly CastleState State;
    int wantedRoom = -1, wantedPort;
    float wantedFor, still, alone;

    public CastleRules(CastleState state) => State = state;

    public static int Count(int bits)
    {
        int count = 0;
        for (; bits != 0; bits &= bits - 1) count++;
        return count;
    }

    public static int Lit(CastleState state) => Math.Min(Count(state.Solved), Candles);
    public static bool IsTableSet(CastleState state) => Lit(state) >= state.Needed;
    public static int Ports(int room) => room == Ring.Hall ? 4 : 3;
    static bool IsCorridor(int room) => room == 2 || room == 4 || room == 7 || room == 11;

    // The room of the friends has no floor to walk on: the ring goes past it.
    public static int Behind(int room, int port, int hour, out int behindPort)
    {
        var ring = new Ring(allHaveOne, hour);
        if (room == Ring.Hall)
        {
            behindPort = ToHall;
            return ring.Behind((Ring.HallDoor)port);
        }
        if (port == ToHall)
        {
            bool isHall = ring.LeadsToHall(room, out Ring.HallDoor door);
            behindPort = isHall ? (int)door : 0;
            return isHall ? Ring.Hall : Ring.Stone;
        }
        behindPort = port == Next ? Previous : Next;
        int behind = port == Next ? Ring.Next(room) : Ring.Previous(room);
        return behind != Friends ? behind : port == Next ? Ring.Next(behind) : Ring.Previous(behind);
    }

    public static bool IsLocked(CastleState state, int room, int port)
    {
        int behind = Behind(room, port, state.Hour, out _);
        return behind == Friends || behind == Ring.Dining && !IsTableSet(state);
    }

    // The door of this room that is the first one on the shortest way to the table. -1 at the table itself.
    public static int WayToTable(int room, int hour)
    {
        if (room == Ring.Dining) return -1;
        var from = new int[Ring.Rooms + 1];
        for (int i = 0; i < from.Length; i++) from[i] = -1;
        var line = new int[Ring.Rooms + 1];
        int first = 0, last = 0;
        line[last++] = room;
        from[room] = 99;
        while (first < last)
        {
            int now = line[first++];
            for (int port = 0; port < Ports(now); port++)
            {
                int behind = Behind(now, port, hour, out _);
                if (behind == Ring.Stone || behind == Friends || from[behind] >= 0) continue;
                from[behind] = now == room ? port : from[now];
                if (behind == Ring.Dining) return from[behind];
                line[last++] = behind;
            }
        }
        return -1;
    }

    // Somebody touched a door.
    public void Ask(int room, int port)
    {
        bool isThisDoor = State.Port >= 0 && (room == State.Room && port == State.Port || room == State.Behind && port == State.BehindPort);
        if (isThisDoor)
        {
            (State.IsOpen, State.IsSlammed, alone, wantedRoom) = (!State.IsOpen, false, 0f, -1);
            return;
        }
        bool isHere = room == State.Room || State.Port >= 0 && room == State.Behind;
        if (isHere && !IsLocked(State, room, port)) (wantedRoom, wantedPort, wantedFor) = (room, port, Remembers);
    }

    public void Solve(int room) => State.Solved |= 1 << room;

    public bool IsAtTable(bool isBeyond) => (isBeyond ? State.Behind : State.Room) == Ring.Dining;

    // Beyond: past the open door, for each of the two. In: on a threshold, or where the leaves come past.
    public void Tick(float delta, bool isShut, bool isNear, bool isIn, bool isFirstBeyond, bool isSecondBeyond)
    {
        if (State.IsOver) return;
        bool isWaiting = State.Room == Ring.Dining && State.Port < 0;
        State.Clock = Math.Min(Ring.Midnight, State.Clock + delta / HourLength * (isWaiting ? Waiting : 1f));
        State.Struck = Math.Max(State.Struck, (int)State.Clock);
        still += delta;
        wantedFor -= delta;
        if (wantedFor <= 0f) wantedRoom = -1;

        if (State.Port < 0)
        {
            if (still < Settle) return;
            if (State.Hour < State.Struck) (State.Hour, still) = (State.Hour + 1, 0f);
            else if (wantedRoom >= 0) Open();
            return;
        }
        bool isTogether = isFirstBeyond == isSecondBeyond;
        if (State.IsOpen)
        {
            alone = isNear ? 0f : alone + delta;
            if ((alone > Rest || wantedRoom >= 0) && isTogether && !isIn) (State.IsOpen, State.IsSlammed) = (false, wantedRoom >= 0);
            return;
        }
        // It never shuts on somebody, and never between the two.
        if (isIn && !isShut || !isTogether)
        {
            (State.IsOpen, alone) = (true, 0f);
            return;
        }
        if (!isShut) return;
        if (isFirstBeyond) (State.Room, State.Visited) = (State.Behind, State.Visited | 1 << State.Behind);
        (State.Port, State.Nook, still) = (-1, Nook.None, 0f);
    }

    void Open()
    {
        (int room, int port) = (wantedRoom, wantedPort);
        wantedRoom = -1;
        if (room != State.Room || IsLocked(State, room, port)) return;
        State.Behind = Behind(room, port, State.Hour, out State.BehindPort);
        State.Nook = State.Behind != Ring.Stone ? Nook.None : State.Mouth == Mouth.Door ? Nook.Vent : State.NooksMet < Order.Length ? Order[State.NooksMet] : Nook.Wall;
        if (State.Behind == Ring.Stone && State.Nook != Nook.Vent) State.NooksMet++;
        (State.Port, State.IsOpen, alone) = (port, true, 0f);
    }

    // Late, in a quiet corridor, a friend calls from behind a door that leads nowhere. Once.
    public static bool IsPlaceForFalseVoice(CastleState state) => !state.HasCalled && state.Port < 0 && state.Hour >= 22 && IsCorridor(state.Room) && Behind(state.Room, ToHall, state.Hour, out _) == Ring.Stone;
}
