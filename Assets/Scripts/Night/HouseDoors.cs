using System;
using UnityEngine;

[Serializable]
public class DoorsState
{
    // A bit for every door that is open, see HouseDoors.Bit. A door between two rooms has one on both sides.
    public ulong Open;
}

[Serializable]
public struct DoorAsk
{
    // Wants it open or shut. Not "the other way", because two can reach for it at once.
    public int Room, Port;
    public bool IsOpen;
}

// Which doors of the castle are open. Any number at once, and nobody waits for anybody. The deciding computer only looks at places in rooms,
// so it does not matter which rooms stand there.
public class HouseDoors : Post<DoorsState, DoorAsk>
{
    // Half the hole and half as deep as whoever stands in it. A door upstairs falls shut when nobody was near for a while: whoever looks around never has the whole castle open.
    const float Wide = 1.3f, Deep = 0.95f, Near = 2.5f, High = 2f, Slips = 1.5f;
    static float Rest = 6f;

    protected override string Line => "house";

    readonly float[] alone = new float[64];
    ulong shutting;
    uint seed;

    public static ulong Bit(int room, int port) => 1ul << room * 4 + port;
    public bool IsOpen(int room, int port) => (State.Open & Bit(room, port)) != 0;

    void Start() => Tune.Slider("Night/Door left alone shuts after (s)", () => Rest, v => Rest = v, 1f, 60f);

    // From any computer.
    public void Want(int room, int port, bool isOpen) => Ask(new DoorAsk { Room = room, Port = port, IsOpen = isOpen });

    // For players a lock is a lock; he himself goes through it.
    protected override void Judge(DoorAsk ask, int body)
    {
        if (!House.Now.IsLocked(ask.Room, ask.Port)) Open(ask.Room, ask.Port, ask.IsOpen);
    }

    public void Open(int room, int port, bool isOpen)
    {
        int behind = House.Now.Behind(room, port, out int own);
        if (behind == NightRing.Stone) return;
        ulong both = Bit(room, port) | Bit(behind, own);
        if (isOpen) shutting &= ~both;
        else if (IsOpen(room, port) && Closest(room, port, behind, own, true) < 1f)
        {
            shutting |= both;
            return;
        }
        ulong next = isOpen ? State.Open | both : State.Open & ~both;
        if (next == State.Open) return;
        (State.Open, alone[room * 4 + port], alone[behind * 4 + own]) = (next, 0f, 0f);
        shutting &= next;
        Changed();
    }

    protected override void Update()
    {
        base.Update();
        if (!Decides) return;
        // A new order: everybody is in the bedroom, and what is behind the other doors is something else now.
        if (Night.Now.State.Seed != seed)
        {
            (seed, shutting) = (Night.Now.State.Seed, 0);
            if (State.Open != 0) Changed();
            State.Open = 0;
        }
        // During the stare he is still between the planks.
        if (State.Open == 0 || Night.Now.State.Phase == NightPhase.Stare) return;
        for (int room = 0; room < NightRing.Most; room++)
        {
            if ((State.Open >> room * 4 & 15) == 0) continue;
            for (int port = 0; port < NightRing.Ports(room); port++) if (IsOpen(room, port)) Watch(room, port);
        }
    }

    void Watch(int room, int port)
    {
        int behind = House.Now.Behind(room, port, out int own), which = room * 4 + port;
        if ((shutting & Bit(room, port)) != 0)
        {
            Open(room, port, false);
            return;
        }
        // Behind him the lock falls shut at once, so that nobody gets in with him.
        if (House.Now.IsLocked(room, port))
        {
            if ((alone[which] += Time.deltaTime) > Slips) Open(room, port, false);
            return;
        }
        // The night ends when the door of the bedroom is shut, so that is for the players to do.
        if (room == NightRing.Bedroom || behind == NightRing.Bedroom) return;
        alone[which] = Closest(room, port, behind, own, false) < Near ? 0f : alone[which] + Time.deltaTime;
        if (alone[which] > Rest) Open(room, port, false);
    }

    // How far the nearest one is, him too. With isIn: 0 for whoever stands in the hole or where the leaves come past, or else far away.
    float Closest(int room, int port, int behind, int own, bool isIn)
    {
        float least = float.PositiveInfinity;
        foreach (int body in Crew.Now.Playing) Look(Crew.Now.At(body));
        if (Hunter.Now.State.Mood != HunterMood.Away) Look(Hunter.Now.State.At);
        return least;

        void Look(RoomSpot spot)
        {
            if (spot.Room != room && spot.Room != behind) return;
            RoomSpot door = spot.Room == room ? House.Now.PortOf(room, port) : House.Now.PortOf(behind, own);
            Vector3 to = Quaternion.Euler(0f, -door.Turn, 0f) * (spot.At - door.At);
            if (Mathf.Abs(to.y) > High) return;
            if (!isIn) least = Mathf.Min(least, new Vector2(to.x, to.z).magnitude);
            else if (Mathf.Abs(to.x) < Wide && Mathf.Abs(to.z) < Deep) least = 0f;
        }
    }
}
