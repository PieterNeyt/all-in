using System;
using System.Collections.Generic;
using UnityEngine;

// A simple player: searches rooms, talks, goes home on time or not, runs, shuts doors, hides. Not clever, and it only knows what somebody at a screen could know.
public class Person
{
    enum Doing { Rests, Goes, Searches, Flees, ToHide, Hides, Home }

    public readonly int Body;
    readonly Night night;
    readonly System.Random chance;
    public RoomSpot At;
    public bool IsTied;
    public bool IsOutside => At.Room != World.Bedroom;
    public float Speed, Loudness, Greed;
    // Tied; how often, and when the last time.
    public int Caught;
    public bool HasHorn, HasTorch, IsLow;
    Doing doing = Doing.Rests;
    RoomSpot goal;
    bool hasGoal, isSneaking, runs;
    readonly List<Vector3> way = new List<Vector3>();
    int corner, exit = -1, loot, stops, hide = -1;
    float wait, atDoor, talk, untilTalk, notices, untilThink, lostFor, voice, hiddenFor, untilRescue = -1f;
    public bool IsHunted => night.Hunter.State.Mood == HunterMood.Hunts && night.Hunter.State.Prey == Body;
    public bool IsHidden => night.Hunter.State.Hidden[Body] >= 0;
    public bool IsHeld => night.Hunter.State.Mood == HunterMood.Drags && night.Hunter.State.Prey == Body;
    public int Hides, Found;
    public string HowTaken;
    public float StartsHome, StartsHim;
    public string Now => $"{doing} in {World.All[At.Room].Name}";

    World World => night.World;
    HunterState Him => night.Hunter.State;

    public Person(Night night, int body, System.Random chance)
    {
        (this.night, Body, this.chance) = (night, body, chance);
        At = new RoomSpot(World.Bedroom, new Vector3(0.5f + body * 0.3f, 0f, -3f));
        // Most go home with half a minute to spare; one in five is too greedy.
        Greed = chance.NextDouble() < 0.2 ? Between(-10f, 10f) : Between(12f, 60f);
        (HasHorn, HasTorch, wait, untilTalk) = (chance.NextDouble() < 0.2, chance.NextDouble() < 0.5, Between(0f, 4f), Between(5f, 20f));
    }

    float Between(float a, float b) => a + (b - a) * (float)chance.NextDouble();

    public HunterPrey AsPrey => new HunterPrey { IsLoose = !IsTied, At = At, Eye = 1.6f, Speed = Speed, Loudness = Loudness, IsLow = IsLow, HasLight = HasTorch && IsOutside };

    public void PutHome() => (At, hasGoal, exit, doing, hide, loot, atDoor) = (new RoomSpot(World.Bedroom, new Vector3(0.5f, 0f, -2f)), false, -1, Doing.Rests, -1, 0, 0f);

    // For a try at time-up: somewhere in the castle, on the way home.
    public void PutOutside(RoomSpot at) => (At, doing, hasGoal) = (at, Doing.Home, false);

    public float Far(RoomSpot to) => Length(At, to);

    float Length(RoomSpot from, RoomSpot to)
    {
        if (from.Room == to.Room) return (from.At - to.At).magnitude;
        float length = 0f;
        Vector3 at = from.At;
        List<(int room, int port)> doors = World.Way(from.Room, to.Room);
        if (doors.Count == 0) return 1e9f;
        foreach ((int room, int port) in doors)
        {
            length += (World.All[room].Ground.Ports[port] - at).magnitude;
            at = World.All[World.Behind(room, port, out int behind)].Ground.Ports[behind];
        }
        return length + (to.At - at).magnitude;
    }

    public void Step(float delta)
    {
        (Speed, IsLow) = (0f, false);
        if (IsTied || IsHeld) return;
        Speak(delta);
        Rescue(delta);
        if (IsHidden)
        {
            StayHidden(delta);
            return;
        }
        if (!IsOutside && night.Left < 45f && doing != Doing.Rests) Settle();
        Notice(delta);
        switch (doing)
        {
            case Doing.Rests: Rest(delta); break;
            case Doing.Goes:
                if (Walk(runs ? 4.3f : 2.3f, delta)) (doing, wait) = (Doing.Searches, Between(3f, 8f));
                break;
            case Doing.Searches: Search(delta); break;
            case Doing.Flees: Flee(delta); break;
            case Doing.ToHide: ToHide(delta); break;
            case Doing.Home:
                if (Walk(night.Left < 25f || night.IsDemon || runs ? 4.3f : 2.3f, delta)) Settle();
                break;
        }
    }

    void Speak(float delta)
    {
        untilTalk -= delta;
        voice -= delta;
        if (untilTalk < 0f) (untilTalk, voice, Loudness) = (Between(12f, 45f), Between(1f, 3f), IsHidden ? 0.2f : IsHunted ? 0.8f : Between(0.3f, 0.6f));
        // Nobody tells a joke while he stands before the door.
        if (voice < 0f || IsHidden && chance.NextDouble() < 0.95 && voice > 0f && hiddenFor > 0f && night.Together < 2) Loudness = 0f;
    }

    // Whoever has a horn and is close to somebody he drags.
    void Rescue(float delta)
    {
        if (!HasHorn || Him.Mood != HunterMood.Drags) { untilRescue = -1f; return; }
        if (untilRescue < 0f) untilRescue = Between(1.5f, 6f);
        untilRescue -= delta;
        if (untilRescue > 0f || Far(Him.At) > 8f) return;
        HasHorn = false;
        night.Freed++;
        night.Hunter.Scare(15f);
    }

    void Settle()
    {
        (doing, hasGoal, wait, loot) = (Doing.Rests, false, Between(3f, 9f), 0);
        if (Far(new RoomSpot(World.Bedroom, new Vector3(0.5f, 0f, 0f))) > 2f) Go(new RoomSpot(World.Bedroom, new Vector3(Between(-2f, 2f), 0f, Between(-2f, 1f))));
    }

    void Rest(float delta)
    {
        if (hasGoal && !Walk(2.3f, delta)) return;
        // The last one in shuts the door.
        if (night.IsEverybodyIn && night.Left < 55f && World.IsDoorOpen(World.Bedroom, World.HomePort)) World.Set(World.Bedroom, World.HomePort, false);
        wait -= delta;
        // Nobody walks out of the door while he stands before it.
        if (wait > 0f || night.Left < 70f + Greed || Him.At.Room == World.Hall && Far(Him.At) < 14f) return;
        Leave();
    }

    void Leave()
    {
        int room = World.Accessible[chance.Next(World.Accessible.Count)];
        if (!Somewhere(room, out Vector3 at)) return;
        (doing, stops, runs) = (Doing.Goes, chance.Next(2, 5), chance.NextDouble() < 0.3);
        Go(new RoomSpot(room, at));
    }

    bool Somewhere(int room, out Vector3 at)
    {
        SimRoom one = World.All[room];
        for (int i = 0; i < 200; i++)
        {
            at = new Vector3(Between(one.Low.x, one.High.x), Between(one.Low.y, one.High.y), Between(one.Low.z, one.High.z));
            if (one.Ground.Stands(at, 0.35f, out Vector3 floor)) { at = floor; return true; }
        }
        at = default;
        return false;
    }

    float TimeHome => Far(new RoomSpot(World.Bedroom, new Vector3(0.5f, 0f, -3f))) / 2.6f + 4f;

    void Search(float delta)
    {
        wait -= delta;
        if (wait > 0f) return;
        if (chance.NextDouble() < 0.6) loot++;
        if (chance.NextDouble() < 0.4) night.Hunter.Noise(At, 4f);
        stops--;
        if (loot >= 4 || night.Left < TimeHome + Greed || stops <= 0 && chance.NextDouble() < 0.4)
        {
            (doing, runs) = (Doing.Home, chance.NextDouble() < 0.3);
            Go(HomeSpot);
        }
        else if (stops <= 0) Leave();
        else if (Somewhere(At.Room, out Vector3 at))
        {
            doing = Doing.Goes;
            Go(new RoomSpot(At.Room, at));
        }
    }

    RoomSpot HomeSpot => new RoomSpot(World.Bedroom, new Vector3(0.5f, 0f, -1.5f));

    bool SeesHim => Him.Mood != HunterMood.Away && Him.At.Room == At.Room && (Him.At.At - At.At).magnitude < 14f && World.IsClear(At.Room, At.At + Vector3.up * 1.6f, Him.At.At + Vector3.up * 1.8f);

    public bool CanSeeHim => SeesHim;

    // What somebody sees or hears of him, a moment later.
    void Notice(float delta)
    {
        if (doing == Doing.Flees || doing == Doing.ToHide || !IsOutside || Him.Mood == HunterMood.Away) { notices = 0f; return; }
        float far = Far(Him.At);
        bool isDanger = IsHunted && far < 22f || SeesHim || far < 7f && Him.Mood != HunterMood.Drags;
        notices = isDanger ? notices + delta : 0f;
        if (notices < 0.7f) return;
        notices = 0f;
        // At the very end there is only the way home.
        if (night.Left < 20f && Length(Him.At, HomeSpot) > Far(HomeSpot)) { (doing, runs) = (Doing.Home, true); Go(HomeSpot); return; }
        if (!IsHunted && chance.NextDouble() < 0.5 && FindHide()) return;
        (doing, hasGoal, lostFor) = (Doing.Flees, false, 0f);
    }

    bool FindHide()
    {
        int best = -1;
        float least = 9f;
        IReadOnlyList<HunterPlace> places = World.Places(At.Room);
        for (int i = 0; i < places.Count; i++)
        {
            int whose = World.All[At.Room].Whose[i];
            if (whose == 1 && Body != 0 || whose == 2 && Body != 1 || Array.IndexOf(Him.Hidden, places[i].Code) >= 0) continue;
            float far = (places[i].Front - At.At).magnitude;
            if (Him.At.Room == At.Room && (places[i].Front - Him.At.At).magnitude < far + 2f || far >= least) continue;
            (best, least) = (i, far);
        }
        if (best < 0) return false;
        (doing, hide) = (Doing.ToHide, places[best].Code);
        Go(new RoomSpot(At.Room, places[best].Front));
        return true;
    }

    void ToHide(float delta)
    {
        unseen = SeesHim ? 0f : unseen + delta;
        // He is there already: no use any more.
        if (IsHunted && unseen == 0f) { (doing, hasGoal, untilThink) = (Doing.Flees, false, 0f); return; }
        if (!Walk(IsHunted || Far(Him.At) < 6f ? 4.3f : 2.3f, delta)) return;
        bool isIn = night.Hunter.Hide(Body, hide);
        (doing, hiddenFor, lostFor) = (isIn ? Doing.Hides : Doing.Flees, 0f, 0f);
        if (isIn) { Hides++; night.HideBegins(this); }
    }

    void StayHidden(float delta)
    {
        hiddenFor += delta;
        float far = Far(Him.At);
        lostFor = far > 11f && !IsHunted || far > 5f && Him.At.Room != At.Room && !IsHunted && Him.Mood == HunterMood.Wanders ? lostFor + delta : 0f;
        if (lostFor < 3f && !(night.Left < TimeHome && far > 6f && Him.At.Room != At.Room)) return;
        night.HideEnds(this, false);
        night.Hunter.ComeOut(Body);
        doing = Doing.Home;
        if (night.Left > TimeHome + Greed + 30f && chance.NextDouble() < 0.7) { doing = Doing.Searches; wait = 1f; }
        else Go(HomeSpot);
    }

    float unseen;

    void Flee(float delta)
    {
        unseen = SeesHim ? 0f : unseen + delta;
        float far = Far(Him.At);
        lostFor = IsHunted && (SeesHim || far < 10f) || !IsHunted && far < 9f ? 0f : lostFor + delta;
        if (!IsOutside) { Settle(); return; }
        if (lostFor > 2.5f)
        {
            if (night.Left < TimeHome + Greed) { doing = Doing.Home; Go(HomeSpot); }
            else (doing, wait) = (Doing.Searches, Between(1f, 3f));
            return;
        }
        untilThink -= delta;
        if (!hasGoal || untilThink < 0f)
        {
            untilThink = 1.5f;
            // Out of his sight for a moment: into a cupboard.
            if (unseen > 0.8f && far > 5f && chance.NextDouble() < 0.6 && FindHide()) return;
            Escape();
        }
        // Not everybody runs from somebody who has not seen them.
        if (Walk(IsHunted || far < 5f ? 4.3f : 2.3f, delta)) hasGoal = false;
    }

    // The door that is closer to me than to him, by preference towards home when that is near.
    void Escape()
    {
        int best = -1;
        float most = -1e9f;
        NpcGround ground = World.All[At.Room].Ground;
        for (int port = 0; port < ground.Ports.Length; port++)
        {
            int behind = World.Behind(At.Room, port, out int own);
            if (behind < 0) continue;
            float mine = (ground.Ports[port] - At.At).magnitude, his = Length(Him.At, new RoomSpot(At.Room, ground.Ports[port]));
            // Whoever comes back through that door meets him.
            float worth = Mathf.Min(his - mine, 10f) - mine * 0.3f + (behind == World.Bedroom ? 6f : 0f) + (Him.At.Room == behind ? -30f : 0f) + (World.All[behind].Ground == null ? -50f : 0f);
            if (worth > most) (best, most) = (port, worth);
        }
        if (best < 0) return;
        int next = World.Behind(At.Room, best, out int entry);
        NpcGround there = World.All[next].Ground;
        Go(next == World.Bedroom ? HomeSpot : new RoomSpot(next, there.Ports[entry] - there.PortsOut[entry] * 3f));
    }

    // ---- Walking

    void Go(RoomSpot to)
    {
        (goal, hasGoal, exit, corner, atDoor) = (to, true, -1, 0, 0f);
        way.Clear();
    }

    bool Plan()
    {
        way.Clear();
        (corner, exit) = (0, -1);
        NpcGround ground = World.All[At.Room].Ground;
        Vector3 to = goal.At;
        if (goal.Room != At.Room)
        {
            List<(int room, int port)> doors = World.Way(At.Room, goal.Room);
            if (doors.Count == 0) return false;
            exit = doors[0].port;
            to = ground.Ports[exit] - ground.PortsOut[exit] * 0.9f;
        }
        if (ground.Route(At.At, to, way)) return true;
        // Into the room itself, for whoever was put against a wall.
        for (float far = 0.5f; far < 3f; far += 0.5f)
            for (int i = 0; i < 12; i++)
                if (ground.Stands(to + Quaternion.Euler(0f, i * 30f, 0f) * Vector3.forward * far, 0.3f, out Vector3 floor) && ground.Route(At.At, floor, way)) return true;
        return false;
    }

    bool Walk(float speed, float delta)
    {
        if (!hasGoal) return true;
        if (way.Count == 0 && !Plan()) { night.Lost++; hasGoal = false; return true; }
        float left = speed * delta;
        Vector3 before = At.At;
        while (corner < way.Count && left > 0f)
        {
            Vector3 to = way[corner] - At.At;
            to.y = 0f;
            if (to.magnitude > left)
            {
                Vector3 step = At.At + to.normalized * left;
                At.At = World.All[At.Room].Ground.Stands(step, 0f, out Vector3 under) ? under : step;
                left = 0f;
                break;
            }
            left -= to.magnitude;
            At.At = way[corner++];
        }
        Speed = (At.At - before).magnitude / delta;
        if (corner < way.Count) return false;
        if (exit < 0) { hasGoal = false; return true; }
        // A click, and the leaf needs half a second.
        if (!World.IsDoorOpen(At.Room, exit)) { World.Set(At.Room, exit, true); atDoor = 0.4f; }
        atDoor -= delta;
        if (atDoor > 0f) return false;
        int room = At.Room, port = exit, next = World.Behind(room, port, out int entry);
        NpcGround there = World.All[next].Ground;
        there.Stands(there.Ports[entry] - there.PortsOut[entry] * 0.9f, 0.1f, out Vector3 floor);
        At = new RoomSpot(next, floor);
        // Through the hole takes the time of two metres.
        atDoor = 0f;
        way.Clear();
        crossing = 1.8f / speed;
        bool isLast = next == World.Bedroom && night.IsEverybodyIn;
        if (next == World.Bedroom ? isLast && night.Left < 60f : doing == Doing.Flees && chance.NextDouble() < 0.6) World.Set(room, port, false);
        return false;
    }

    float crossing;
    public bool IsCrossing(float delta) => (crossing -= delta) > 0f;
}
