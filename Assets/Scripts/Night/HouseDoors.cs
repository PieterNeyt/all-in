using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

[Serializable]
public class DoorsState
{
    // The number (NightRing.DoorId) of every door that is open. A door between two rooms has one on both sides.
    public int[] Open = Array.Empty<int>();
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
    static float Rest = 6f, Settles = 0.8f;

    protected override string Line => "house";

    readonly float[] alone = new float[NightRing.Doors], moved = new float[NightRing.Doors];
    readonly HashSet<int> shutting = new HashSet<int>();
    uint seed;

    public bool IsOpen(int room, int port) => Array.IndexOf(State.Open, NightRing.DoorId(room, port)) >= 0;

    void Start() => Tune.Slider("Night/Door left alone shuts after (s)", () => Rest, v => Rest = v, 1f, 60f);

    // From any computer.
    public void Want(int room, int port, bool isOpen) => Ask(new DoorAsk { Room = room, Port = port, IsOpen = isOpen });

    // For players a lock is a lock; he himself goes through it. A wedge stops both, and he pounds on it.
    protected override void Judge(DoorAsk ask, int body)
    {
        if (Visitors.Takes(ask.Room, ask.Port)) return;
        // Two who reach for it at once want the same: what comes right after it moved does not count.
        if (Time.time < moved[NightRing.DoorId(ask.Room, ask.Port)] + Settles) return;
        if (!House.Now.IsLocked(ask.Room, ask.Port) && !(ask.IsOpen && DoorThings.Now.IsWedged(ask.Room, ask.Port))) Open(ask.Room, ask.Port, ask.IsOpen);
    }

    public void Open(int room, int port, bool isOpen)
    {
        int behind = House.Now.Behind(room, port, out int own);
        if (behind == NightRing.Stone || isOpen && DoorThings.Now.Stops(room, port)) return;
        int[] both = { NightRing.DoorId(room, port), NightRing.DoorId(behind, own) };
        if (isOpen) shutting.ExceptWith(both);
        if (IsOpen(room, port) == isOpen) return;
        if (!isOpen && Closest(room, port, behind, own, true) < 1f)
        {
            shutting.UnionWith(both);
            return;
        }
        // A corridor back to the hall is one room behind two of its doors: only one of those is open at a time.
        int twin = isOpen ? NightRing.Twin(Night.Now.State.Order, room, port) : NightRing.Stone;
        if (twin != NightRing.Stone && IsOpen(room, twin))
        {
            Open(room, twin, false);
            if (IsOpen(room, twin)) return;
        }
        State.Open = (isOpen ? State.Open.Concat(both) : State.Open.Except(both)).ToArray();
        alone[both[0]] = alone[both[1]] = 0f;
        moved[both[0]] = moved[both[1]] = Time.time;
        shutting.ExceptWith(both);
        Changed();
    }

    protected override void Update()
    {
        base.Update();
        if (!Decides) return;
        // A new order: everybody is in the bedroom, and what is behind the other doors is something else now.
        if (Night.Now.State.Seed != seed)
        {
            seed = Night.Now.State.Seed;
            shutting.Clear();
            if (State.Open.Length > 0) Changed();
            State.Open = Array.Empty<int>();
        }
        // During the stare he is still between the planks.
        if (State.Open.Length == 0 || Night.Now.State.Phase == NightPhase.Stare) return;
        foreach (int door in State.Open) if (IsOpen(NightRing.RoomOf(door), NightRing.PortOf(door))) Watch(NightRing.RoomOf(door), NightRing.PortOf(door));
    }

    void Watch(int room, int port)
    {
        int behind = House.Now.Behind(room, port, out int own), which = NightRing.DoorId(room, port);
        if (shutting.Contains(which))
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
        if (LastDay.Now.IsWayBack) return;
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
        if (Hunter.Now.IsAbout) Look(Hunter.Now.Where);
        if (Maid.Now.State.Mood != MaidMood.Away)
        {
            Look(Maid.Now.State.At);
            Look(Maid.Now.State.Cart);
        }
        // A door falls shut before her, but not through her.
        if (isIn && Bride.Now.State.Mood != BrideMood.Away) Look(Bride.Now.State.At);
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
