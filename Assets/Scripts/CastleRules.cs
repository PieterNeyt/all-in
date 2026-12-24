using System;

// What stands behind a door that leads to stone. The order of a part of them is the order in which they are met.
public enum Nook { None, Wall, Table, Pyjamas, Pillows, Eye }

// The whole truth about the evening, as far as it needs no places. Rooms are those of Ring, and 0 for the great hall.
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
    public int Visited = 1 << 1;
    public int Rugs;
    public int LampsOut;
    public bool FeltTug, IsOver, WereLate;
    // One bit for every place where the host was seen, see HostSpots.
    public ulong Watched;
}

// The doors and the clock, without anything of Unity. One door is open at a time, so there are never more than two rooms.
public class CastleRules
{
    public const int Previous = 0, Next = 1, ToHall = 2;
    // In seconds. A door shuts Rest after everybody left it alone, and Through after both went past it.
    public static float HourLength = 25f, Rest = 2f, Through = 0.4f, Remembers = 5f;
    static readonly Nook[] Order = { Nook.Table, Nook.Wall, Nook.Pyjamas, Nook.Pillows, Nook.Eye };

    public readonly CastleState State;
    int wantedRoom = -1, wantedPort;
    float wantedFor, alone;

    public CastleRules(CastleState state) => State = state;

    public static int Count(int bits)
    {
        int count = 0;
        for (; bits != 0; bits &= bits - 1) count++;
        return count;
    }

    // From the first stroke of midnight.
    public static bool IsServed(CastleState state) => state.Struck >= Ring.Midnight;
    public static int Ports(int room) => room == Ring.Hall ? 4 : 3;


    // The room of the friends has no floor to walk on, and the dining hall never moves: the ring goes past both.
    public static int Behind(int room, int port, int hour, out int behindPort)
    {

        if (room == Ring.Hall)
        {
            behindPort = ToHall;
            return Ring.Behind((Ring.HallDoor)port, hour);
        }
        if (port == ToHall)
        {
            bool isHall = Ring.LeadsToHall(room, hour, out Ring.HallDoor door);
            // At midnight the house wants everybody at the table: then every room opens to the great hall, right across from the big doors.
            if (hour >= Ring.Midnight && room != Ring.Dining) (isHall, door) = (true, Ring.HallDoor.Left);
            behindPort = isHall ? (int)door : 0;
            return isHall ? Ring.Hall : Ring.Stone;
        }
        behindPort = port == Next ? Previous : Next;
        if (room == Ring.Dining) return Ring.Stone;
        int behind = port == Next ? Ring.Next(room) : Ring.Previous(room);
        return behind != Ring.Friends ? behind : port == Next ? Ring.Next(behind) : Ring.Previous(behind);
    }

    public static bool IsLocked(CastleState state, int room, int port)
    {
        int behind = Behind(room, port, state.Hour, out _);
        return behind == Ring.Friends || behind == Ring.Dining && !IsServed(state) || room == Ring.Dining && behind == Ring.Stone;
    }

    // The door of this room that is the first one on the shortest way to the table. -1 at the table itself.
    public static int WayToTable(int room, int hour)
    {
        if (room == Ring.Dining) return -1;
        var from = new int[Ring.Dining + 1];
        for (int i = 0; i < from.Length; i++) from[i] = -1;
        var line = new int[Ring.Dining + 1];
        int first = 0, last = 0;
        line[last++] = room;
        from[room] = 99;
        while (first < last)
        {
            int now = line[first++];
            for (int port = 0; port < Ports(now); port++)
            {
                int behind = Behind(now, port, hour, out _);
                if (behind == Ring.Stone || behind == Ring.Friends || from[behind] >= 0) continue;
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

    public bool IsAtTable(bool isBeyond) => (isBeyond ? State.Behind : State.Room) == Ring.Dining;

    // Beyond: past the open door, for each of the two. In: on a threshold, or where the leaves come past.
    public void Tick(float delta, bool isShut, bool isNear, bool isIn, bool isFirstBeyond, bool isSecondBeyond)
    {
        if (State.IsOver) return;
        State.Clock = Math.Min(Ring.Midnight, State.Clock + delta / HourLength);
        State.Struck = Math.Max(State.Struck, (int)State.Clock);

        wantedFor -= delta;
        if (wantedFor <= 0f) wantedRoom = -1;
        bool isAtDinner = State.Room == Ring.Hall && State.Port == (int)Ring.HallDoor.Right;
        // At midnight the big doors open by themselves for whoever comes into the great hall.
        if (IsServed(State) && !isAtDinner && isFirstBeyond == isSecondBeyond && (State.Port >= 0 && isFirstBeyond ? State.Behind : State.Room) == Ring.Hall)
            (wantedRoom, wantedPort, wantedFor) = (Ring.Hall, (int)Ring.HallDoor.Right, Remembers);

        if (State.Port < 0)
        {
            // With every door shut the castle moves at once, and nobody waits for it.
            State.Hour = State.Struck;
            if (wantedRoom >= 0) Open();
            return;
        }
        bool isTogether = isFirstBeyond == isSecondBeyond;
        if (State.IsOpen)
        {
            bool isThrough = isTogether && isFirstBeyond;
            alone = isIn || isNear && !isThrough ? 0f : alone + delta;
            // They stay open until both are at the table.
            bool mayShut = !isAtDinner || isFirstBeyond;
            if (mayShut && (alone > (isThrough ? Through : Rest) || wantedRoom >= 0) && isTogether && !isIn) (State.IsOpen, State.IsSlammed) = (false, wantedRoom >= 0);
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
        (State.Port, State.Nook) = (-1, Nook.None);
    }

    void Open()
    {
        (int room, int port) = (wantedRoom, wantedPort);
        wantedRoom = -1;
        if (room != State.Room || IsLocked(State, room, port)) return;
        State.Behind = Behind(room, port, State.Hour, out State.BehindPort);
        State.Nook = State.Behind != Ring.Stone ? Nook.None : State.NooksMet < Order.Length ? Order[State.NooksMet] : Nook.Wall;
        if (State.Behind == Ring.Stone) State.NooksMet++;
        (State.Port, State.IsOpen, alone) = (port, true, 0f);
    }

}
