using System;
using System.Collections.Generic;
using UnityEngine;
using Random = System.Random;

[Serializable]
public class MaidPatch
{
    // Only goes up.
    public int Id;
    public RoomSpot At, Sign;
    public bool HasSign;
    // Seconds that it stays wet.
    public float Left;
}

[Serializable]
public class MaidFloorState
{
    public List<MaidPatch> Dirt = new List<MaidPatch>(), Wet = new List<MaidPatch>();
    // Only goes up, by body: how often he slipped.
    public int[] Slips = new int[4];
    public int Last;
}

// Where the floor is dirty and where it is wet, without anything of a scene. Only runs where it is decided.
public class MaidFloorRules
{
    // From a doorway, the door of the bedroom, somewhere people hang, a hiding place and another patch: nobody has to slip there.
    const float FromDoor = 2.7f, FromHome = 6f, FromHook = 2.4f, FromHide = 1.6f, Apart = 3f;
    const float Around = 1.05f, Flat = 0.03f, AddsEvery = 15f;
    const int PerRoom = 2, Tries = 60;

    public readonly MaidFloorState State;
    readonly IHunterWorld world;
    readonly Random chance;
    readonly int home;
    readonly IReadOnlyList<RoomSpot> hooks;
    float untilAdds;

    public MaidFloorRules(IHunterWorld world, MaidFloorState state, int home, IReadOnlyList<RoomSpot> hooks, int seed) => (this.world, State, this.home, this.hooks, chance) = (world, state, home, hooks, new Random(seed));

    // She has nothing to do in the bedroom and the witch room, she does not clean up after the Glutton, she stays out of the strange corridors, and she has no keys.
    public bool IsHers(int room) => room >= 0 && room != home && room != NightRing.Ritual && room != NightRing.Glutton && !NightRooms.All[room].Has(RoomIs.Strange) && world.Ground(room) != null && (room == NightRing.Hall || world.Way(NightRing.Hall, room).Count > 0);

    public void Clear()
    {
        State.Dirt.Clear();
        State.Wet.Clear();
    }

    public void Begin()
    {
        Clear();
        for (int i = 0; i < MaidNumbers.Patches; i++) AddDirt(_ => false);
        untilAdds = AddsEvery;
    }

    // True when something changed that the others have to know. They count the seconds along by themselves.
    public bool Step(float delta, Predicate<int> isSomebodyIn)
    {
        foreach (MaidPatch patch in State.Wet) patch.Left -= delta;
        bool hasChanged = State.Wet.RemoveAll(p => p.Left <= 0f) > 0;
        if ((untilAdds -= delta) > 0f) return hasChanged;
        untilAdds = AddsEvery;
        return State.Dirt.Count < MaidNumbers.Patches && AddDirt(isSomebodyIn) || hasChanged;
    }

    public void MakeWet(MaidPatch patch)
    {
        State.Dirt.Remove(patch);
        patch.Left = MaidNumbers.Dries;
        State.Wet.Add(patch);
    }

    // It never appears before somebody's eyes.
    bool AddDirt(Predicate<int> isSomebodyIn)
    {
        var rooms = new List<int>();
        for (int i = 0; i < world.Rooms; i++) if (IsHers(i) && !isSomebodyIn(i) && State.Dirt.FindAll(p => p.At.Room == i).Count < PerRoom) rooms.Add(i);
        if (rooms.Count == 0 || !FindPlace(rooms[chance.Next(rooms.Count)], out RoomSpot at)) return false;
        State.Dirt.Add(new MaidPatch { Id = ++State.Last, At = at });
        return true;
    }

    bool FindPlace(int room, out RoomSpot at)
    {
        NpcGround ground = world.Ground(room);
        world.Size(room, out Vector3 low, out Vector3 high);
        for (int i = 0; i < Tries; i++)
        {
            var place = new Vector3(Between(low.x, high.x), Between(low.y, high.y), Between(low.z, high.z));
            if (!ground.Stands(place, Around, out Vector3 floor) || !IsFlat(ground, floor) || !IsFree(room, ground, floor)) continue;
            at = new RoomSpot(room, floor, Between(0f, 360f));
            return true;
        }
        at = default;
        return false;
    }

    float Between(float a, float b) => a + (b - a) * (float)chance.NextDouble();

    static bool IsFlat(NpcGround ground, Vector3 middle)
    {
        for (int i = 0; i < 8; i++)
            if (!ground.Stands(middle + Quaternion.Euler(0f, i * 45f, 0f) * Vector3.forward * Around, 0f, out Vector3 floor) || Mathf.Abs(floor.y - middle.y) > Flat) return false;
        return true;
    }

    bool IsFree(int room, NpcGround ground, Vector3 at)
    {
        for (int port = 0; port < ground.Ports.Length; port++)
            if (Vector3.Distance(ground.Ports[port], at) < (world.Behind(room, port, out _) == home ? FromHome : FromDoor)) return false;
        foreach (RoomSpot hook in hooks) if (hook.Room == room && Vector3.Distance(hook.At, at) < FromHook) return false;
        foreach (HunterPlace place in world.Places(room)) if (Vector3.Distance(place.Front, at) < FromHide) return false;
        return !State.Dirt.Exists(IsClose) && !State.Wet.Exists(IsClose);

        bool IsClose(MaidPatch other) => other.At.Room == room && Vector3.Distance(other.At.At, at) < Apart;
    }
}
