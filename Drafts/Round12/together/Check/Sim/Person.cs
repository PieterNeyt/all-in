using System;
using System.Collections.Generic;
using UnityEngine;

// A player with real pockets: looks at the places of the plan, takes what it finds, brings it home, runs, hides. Not clever, and it only knows what somebody at a screen could know.
public class Person
{
    enum Doing { Rests, Goes, Thinks, Flees, ToHide, Hides, Home, Helps }
    enum Aim { None, Room, Look, Take, Lock }

    public readonly int Body;
    readonly Evening night;
    readonly System.Random chance;
    public RoomSpot At;
    public bool IsTied;
    public bool IsOutside => At.Room != World.Bedroom;
    public float Speed, Loudness, Greed;
    public bool IsLow, IsDone;
    readonly float pace;
    Doing doing = Doing.Rests;
    Aim aim;
    // The place, the thing or the room it is going to.
    int target = -1;
    float roomTime, budget, untilSee;
    bool grabsBig;
    RoomSpot goal;
    bool hasGoal, isSneaking, runs;
    readonly List<Vector3> way = new List<Vector3>();
    int corner, exit = -1, hide = -1;
    float wait, atDoor, untilTalk, notices, untilThink, lostFor, voice, hiddenFor, untilBlow = -1f, helps, lockTime;
    public bool IsHunted => night.Hunter.State.Mood == HunterMood.Hunts && night.Hunter.State.Prey == Body;
    public bool IsHidden => night.Hunter.State.Hidden[Body] >= 0;
    public bool IsHeld => night.Hunter.State.Mood == HunterMood.Drags && night.Hunter.State.Prey == Body;
    World World => night.World;
    HunterState Him => night.Hunter.State;

    public Person(Evening night, int body, float pace, System.Random chance)
    {
        (this.night, Body, this.pace, this.chance) = (night, body, pace, chance);
        At = new RoomSpot(World.Bedroom, new Vector3(0.5f + body * 0.3f, 0f, -3f));
        // Most go home with half a minute to spare; one in five is too greedy.
        Greed = chance.NextDouble() < 0.2 ? Between(-10f, 10f) : Between(12f, 60f);
        (wait, untilTalk) = (Between(0f, 4f), Between(5f, 20f));
    }

    BagRules Bags => night.Bags;
    public bool Has(Good good) => Bags.Now.Things.Exists(t => t.Body == Body && t.What == good);
    bool SeesWell => Has(Good.Torch) || Has(Good.Goggles) && night.Battery > 0f;
    int FreeSlots => BagRules.Slots - Bags.Now.Things.FindAll(t => t.Body == Body && t.Slot < BagRules.Slots).Count;
    float Walks => 2.3f * (1f - Bags.Slows(Body));
    float Runs => Bags.IsLaden(Body) ? Walks : 4.3f * (1f - Bags.Slows(Body));

    float Between(float a, float b) => a + (b - a) * (float)chance.NextDouble();

    public HunterPrey AsPrey => new HunterPrey { IsLoose = !IsTied, At = At, Eye = 1.6f, Speed = Speed, Loudness = Loudness, IsLow = IsLow, HasLight = Has(Good.Torch) && IsOutside && !Bags.IsLaden(Body), IsLaden = Bags.IsLaden(Body) };

    public void PutHome() => (At, hasGoal, exit, doing, hide, aim, target, atDoor) = (new RoomSpot(World.Bedroom, new Vector3(0.5f, 0f, -2f)), false, -1, Doing.Rests, -1, Aim.None, -1, 0f);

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
        Blow(delta);
        if (IsOutside) night.InRoom[At.Room] += delta;
        if (!IsHidden && IsOutside && (untilSee -= delta) < 0f) Look();
        if (IsHidden)
        {
            StayHidden(delta);
            return;
        }
        if (!IsOutside && night.Left < 45f && doing != Doing.Rests) Settle();
        Notice(delta);
        roomTime += delta;
        switch (doing)
        {
            case Doing.Rests: Rest(delta); break;
            case Doing.Goes: if (Walk(runs ? Runs : Walks, delta)) Arrive(); break;
            case Doing.Thinks: if ((wait -= delta) <= 0f) Think(); break;
            case Doing.Flees: Flee(delta); break;
            case Doing.ToHide: ToHide(delta); break;
            case Doing.Helps: Help(delta); break;
            case Doing.Home: if (Walk(night.Left < TimeHome + 12f || night.IsDemon || runs ? Runs : Walks, delta)) Settle(); break;
        }
    }

    void Speak(float delta)
    {
        untilTalk -= delta;
        voice -= delta;
        if (untilTalk < 0f) (untilTalk, voice, Loudness) = (Between(12f, 45f), Between(1f, 3f), IsHidden ? 0.2f : IsHunted ? 0.8f : Between(0.3f, 0.6f));
        // Nobody tells a joke while he stands before the door.
        if (voice < 0f || IsHidden && chance.NextDouble() < 0.95 && voice > 0f && hiddenFor > 0f && night.People.Count < 2) Loudness = 0f;
    }

    // The horn and the broom: for a friend he drags, and for oneself when he is close behind.
    void Blow(float delta)
    {
        bool isFriend = Him.Mood == HunterMood.Drags && Him.Prey != Body, hasHorn = Has(Good.Horn), hasBroom = Has(Good.Broom);
        if (!hasHorn && !hasBroom || Bags.IsLaden(Body) || !isFriend && !IsHunted || IsHidden) { untilBlow = -1f; return; }
        float far = Far(Him.At);
        if (untilBlow < 0f) untilBlow = Between(0.6f, 2.2f);
        // Not everybody goes towards him.
        if (isFriend && untilBlow > 0f && untilBlow - delta <= 0f && doing != Doing.Helps && far > (hasHorn ? 8f : 1.9f) && far < 24f && chance.NextDouble() < 0.6) (doing, hasGoal, helps) = (Doing.Helps, false, 7f);
        untilBlow = Mathf.Max(0f, untilBlow - delta);
        if (untilBlow > 0f) return;
        if (hasHorn && far <= (isFriend ? 8f : 6f))
        {
            if (isFriend) night.Freed++;
            else night.Blown++;
            night.Hunter.Scare(15f);
            if (++night.Group.Blows % 2 == 0) Spend(Good.Horn);
            untilBlow = -1f;
        }
        // Whoever runs has to turn around for it, and most do not dare.
        else if (hasBroom && far < 1.9f && At.Room == Him.At.Room && (isFriend || chance.NextDouble() < 0.02))
        {
            if (isFriend) night.Freed++;
            else night.Blown++;
            night.Hunter.Daze(2f);
            Spend(Good.Broom);
            untilBlow = -1f;
        }
    }

    void Spend(Good good) => Bags.Now.Things.Remove(Bags.Now.Things.Find(t => t.Body == Body && t.What == good));

    void Help(float delta)
    {
        helps -= delta;
        if (helps < 0f || Him.Mood != HunterMood.Drags) { Pause(0.5f); return; }
        if (!hasGoal || goal.Room != Him.At.Room || (goal.At - Him.At.At).magnitude > 1f) Go(Him.At);
        Walk(Runs, delta);
    }

    void Pause(float seconds) => (doing, hasGoal, wait, aim, target) = (Doing.Thinks, false, seconds, Aim.None, -1);

    // At home everything goes on the floor by the window.
    void Settle()
    {
        int pieces = 0;
        while (Bags.Now.Things.Find(t => t.Body == Body && Goods.IsLoot(t.What) && (t.Slot == BagRules.Arms || !Bags.IsLaden(Body))) is BagThing thing)
        {
            Bags.Choose(Body, thing.Slot);
            Bags.Put(Body, new RoomSpot(World.Bedroom, At.At), false);
            night.Brought(thing);
            pieces++;
        }
        if (pieces > 0) night.Trips++;
        (doing, hasGoal, wait, aim, target) = (Doing.Rests, false, Between(2f, 6f) + pieces * 0.7f, Aim.None, -1);
        if (Far(new RoomSpot(World.Bedroom, new Vector3(0.5f, 0f, 0f))) > 2f) Go(new RoomSpot(World.Bedroom, new Vector3(Between(-2f, 2f), 0f, Between(-2f, 1f))));
    }

    void Rest(float delta)
    {
        if (hasGoal && !Walk(2.3f, delta)) return;
        IsDone |= night.Left < 70f + Greed;
        // The last one in shuts the door.
        if (night.IsEverybodyIn && (night.Left < 55f || night.WentOut && night.People.TrueForAll(p => p.IsDone || p.IsTied)) && World.IsDoorOpen(World.Bedroom, World.HomePort)) World.Set(World.Bedroom, World.HomePort, false);
        wait -= delta;
        // Nobody walks out of the door while he stands before it.
        if (wait > 0f || IsDone || Him.At.Room == World.Hall && Far(Him.At) < 14f) return;
        night.Equip(Body);
        if (!Leave()) IsDone = true;
    }

    // First what somebody lost, then the lock, then a room that seems worth it.
    bool Leave()
    {
        BagThing lost = Bags.Now.Things.Find(t => !t.IsCarried && !Goods.IsLoot(t.What) && t.At.Room != World.Bedroom && t.At.Room != At.Room && night.IsFree(this, t.Id) && World.Way(At.Room, t.At.Room).Count > 0);
        if (lost != null && FreeSlots > 0) return GoTo(Aim.Take, lost.Id, night.Before(lost));
        if (ToLock()) return true;
        double all = 0;
        var worth = new double[World.Rooms];
        foreach (int room in World.Accessible) if (room != At.Room) all += worth[room] = night.Promise(this, room) / (25f + Far(new RoomSpot(room, World.All[room].Ground.Ports[NightRing.Front(room)])));
        if (all <= 0) return false;
        double pick = chance.NextDouble() * all;
        foreach (int room in World.Accessible)
        {
            if (worth[room] <= 0 || (pick -= worth[room]) > 0) continue;
            (runs, grabsBig) = (chance.NextDouble() < 0.3, chance.NextDouble() < 0.5);
            if (!Somewhere(room, out Vector3 at)) at = World.All[room].Ground.Ports[NightRing.Front(room)] - World.All[room].Ground.PortsOut[NightRing.Front(room)] * 2f;
            return GoTo(Aim.Room, room, new RoomSpot(room, at));
        }
        return false;
    }

    bool ToLock()
    {
        foreach ((Good tool, int room, float _) in Evening.Locks)
        {
            if (!Has(tool) || NightRing.IsOpened(World.Opened, room)) continue;
            var best = default(RoomSpot);
            float least = 1e8f;
            foreach ((int from, int port) in World.DoorsTo(room))
            {
                NpcGround ground = World.All[from].Ground;
                var spot = new RoomSpot(from, ground.Ports[port] - ground.PortsOut[port] * 0.9f);
                if (Far(spot) < least) (least, best) = (Far(spot), spot);
            }
            if (least < 1e8f) return GoTo(Aim.Lock, room, best);
        }
        return false;
    }

    bool GoTo(Aim what, int which, RoomSpot at)
    {
        (doing, aim, target, lockTime) = (Doing.Goes, what, which, 0f);
        Go(at);
        return true;
    }

    public bool IsAfter(int id) => aim == Aim.Take && target == id;
    bool IsLookingAt(int room, int spot) => aim == Aim.Look && target == spot && At.Room == room;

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

    float TimeHome => Far(new RoomSpot(World.Bedroom, new Vector3(0.5f, 0f, -3f))) / ((Walks + Runs) / 2f) + 6f;

    // What lies in sight. The dark takes everything further away than a few metres.
    void Look()
    {
        untilSee = 0.4f;
        foreach (BagThing thing in Bags.Now.Things)
        {
            if (thing.IsCarried || thing.At.Room != At.Room || night.Seen.Contains(thing.Id)) continue;
            if (thing.Place > 0 && night.SpotOf(thing).Kind != StashKind.Open && !night.Looked.Contains((At.Room, thing.Place))) continue;
            float far = (thing.At.At - At.At).magnitude;
            if (far > 1.8f && (far > (SeesWell ? 10f : World.IsLit(At.Room, thing.At.At) ? 9f : 5f) || !World.IsClear(At.Room, At.At + Vector3.up * 1.6f, thing.At.At + Vector3.up * 0.2f))) continue;
            night.Seen.Add(thing.Id);
        }
    }

    void Arrive()
    {
        float slow = pace * (SeesWell ? 0.8f : 1f);
        switch (aim)
        {
            case Aim.Lock:
                (Good tool, int locked, float seconds) = Array.Find(Evening.Locks, l => l.room == target);
                if (lockTime == 0f && locked != 3) night.Hunter.Noise(At, 12f);
                if ((lockTime += Evening.Delta) < seconds) return;
                Spend(tool);
                night.Unlock(locked);
                GoTo(Aim.Room, locked, new RoomSpot(locked, World.All[locked].Ground.Ports[NightRing.Front(locked)] - World.All[locked].Ground.PortsOut[NightRing.Front(locked)] * 2f));
                return;
            case Aim.Look:
                Spot spot = World.All[At.Room].Spots.Find(s => s.Number == target);
                night.Looked.Add((At.Room, target));
                // A guess: one in ten times that somebody looks for something here, he walks into a cord.
                if (At.Room == NightRing.Crypt && chance.NextDouble() < 0.1) night.Hunter.Noise(At, 22f);
                if (spot.Kind == StashKind.Inside && chance.NextDouble() < 0.5) night.Hunter.Noise(At, 4f);
                Pause(((spot.Kind == StashKind.Inside ? 1.5f : spot.Kind == StashKind.Below ? 1.8f : 0.8f) + Between(0.3f, 1.5f)) * slow);
                Look();
                return;
            case Aim.Take:
                BagThing thing = Bags.Find(target);
                if (thing != null && !thing.IsCarried && thing.At.Room == At.Room)
                {
                    if (FreeSlots == 0 && Goods.Of(thing.What).Size != Size.Large && Least() is BagThing least && Worth(least) < Worth(thing))
                    {
                        Bags.Choose(Body, least.Slot);
                        Bags.Put(Body, At, false);
                        night.Seen.Add(least.Id);
                    }
                    if (Bags.Take(Body, thing.Id)) night.Taken++;
                    // The lightest in the hand, or nothing at all.
                    int hand = 0;
                    for (int i = 1; i < BagRules.Slots; i++) if (Kilos(i) < Kilos(hand)) hand = i;
                    Bags.Choose(Body, hand);
                }
                Pause(Between(0.4f, 1.2f) * slow);
                if (Bags.IsLaden(Body)) GoHome();
                return;
            case Aim.Room:
                // How long they stay before they have seen enough of it.
                (roomTime, budget) = (0f, Between(45f, 110f));
                break;
        }
        Pause(Between(0.3f, 1f) * slow);
    }

    float Kilos(int slot) => Bags.In(Body, slot) is BagThing thing ? Goods.Of(thing.What).Kilos : 0f;
    static int Worth(BagThing thing) => Goods.IsLoot(thing.What) ? Evening.Worth(thing.What) : 1000;
    BagThing Least()
    {
        BagThing least = null;
        foreach (BagThing thing in Bags.Now.Things) if (thing.Body == Body && thing.Slot < BagRules.Slots && Goods.IsLoot(thing.What) && (least == null || Worth(thing) < Worth(least))) least = thing;
        return least;
    }

    void GoHome()
    {
        (doing, runs, aim, target) = (Doing.Home, chance.NextDouble() < 0.4, Aim.None, -1);
        Go(HomeSpot);
    }

    // What somebody does next who has a moment.
    void Think()
    {
        if (!IsOutside) { Settle(); return; }
        if (Bags.IsLaden(Body)) { GoHome(); return; }
        BagThing best = null, big = null;
        float most = 0f, bigFar = 1e9f;
        foreach (BagThing thing in Bags.Now.Things)
        {
            if (thing.IsCarried || thing.At.Room != At.Room || !night.Seen.Contains(thing.Id) || !night.IsFree(this, thing.Id)) continue;
            float far = (thing.At.At - At.At).magnitude;
            if (Goods.Of(thing.What).Size == Size.Large) { if (far < bigFar) (big, bigFar) = (thing, far); continue; }
            if (FreeSlots == 0 && (Least() is not BagThing least || Worth(thing) - Worth(least) < 3)) continue;
            float worth = Mathf.Min(30f, Worth(thing)) / (far + 3f);
            if (worth > most) (best, most) = (thing, worth);
        }
        if (night.Left < TimeHome + Greed)
        {
            // With a few seconds to spare the last thing within reach comes along.
            if (best != null && night.Left > TimeHome + 10f && (best.At.At - At.At).magnitude < 5f) GoTo(Aim.Take, best.Id, night.Before(best));
            else if (big != null && night.Left > TimeHome * 1.5f + 15f) GoTo(Aim.Take, big.Id, night.Before(big));
            else GoHome();
            return;
        }
        if (big != null && grabsBig) { GoTo(Aim.Take, big.Id, night.Before(big)); return; }
        if (best != null) { GoTo(Aim.Take, best.Id, night.Before(best)); return; }
        Spot next = FreeSlots == 0 || roomTime > budget || At.Room == World.Hall ? null : NextSpot();
        if (next != null) { GoTo(Aim.Look, next.Number, new RoomSpot(At.Room, next.Front)); return; }
        if (big != null) { GoTo(Aim.Take, big.Id, night.Before(big)); return; }
        if (FreeSlots == 0 || !Leave()) GoHome();
    }

    // The nearest place nobody looked at. Not everything is noticed by everybody.
    Spot NextSpot()
    {
        Spot best = null;
        float least = 1e9f;
        foreach (Spot spot in World.All[At.Room].Spots)
        {
            float far = (spot.Front - At.At).magnitude;
            if (far >= least || spot.Kind == StashKind.Open || night.Looked.Contains((At.Room, spot.Number)) || !Notices(At.Room, spot.Number) || night.People.Exists(p => p != this && p.IsLookingAt(At.Room, spot.Number))) continue;
            (best, least) = (spot, far);
        }
        return best;
    }

    // Always the same answer within one night.
    public bool Notices(int room, int spot) => ((uint)(night.Seed * 31 + Body * 1009 + room * 131 + spot) * 2654435761u >> 8) % 10 < 7;

    RoomSpot HomeSpot => new RoomSpot(World.Bedroom, new Vector3(0.5f, 0f, -1.5f));

    bool SeesHim => Him.Mood != HunterMood.Away && Him.At.Room == At.Room && (Him.At.At - At.At).magnitude < 14f && World.IsClear(At.Room, At.At + Vector3.up * 1.6f, Him.At.At + Vector3.up * 1.8f);

    // What somebody sees or hears of him, a moment later.
    void Notice(float delta)
    {
        if (doing == Doing.Flees || doing == Doing.ToHide || doing == Doing.Helps || !IsOutside || Him.Mood == HunterMood.Away) { notices = 0f; return; }
        float far = Far(Him.At);
        bool isDanger = IsHunted && far < 22f || SeesHim || far < 7f && Him.Mood != HunterMood.Drags;
        notices = isDanger ? notices + delta : 0f;
        if (notices < 0.7f) return;
        notices = 0f;
        // Danger with full arms: the big thing goes down first.
        if (Bags.IsLaden(Body) && (IsHunted || SeesHim && far < 9f))
        {
            BagThing big = Bags.Held(Body);
            Bags.Put(Body, At, true);
            night.Hunter.Noise(At, 8f);
            night.Seen.Add(big.Id);
        }
        (aim, target) = (Aim.None, -1);
        // At the very end there is only the way home.
        if (night.Left < 20f && Length(Him.At, HomeSpot) > Far(HomeSpot)) { (doing, runs) = (Doing.Home, true); Go(HomeSpot); return; }
        if (!IsHunted && chance.NextDouble() < 0.5 && FindHide()) return;
        (doing, hasGoal, lostFor) = (Doing.Flees, false, 0f);
    }

    bool FindHide()
    {
        if (Bags.IsLaden(Body)) return false;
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
        if (!Walk(IsHunted || Far(Him.At) < 6f ? Runs : Walks, delta)) return;
        bool isIn = night.Hunter.Hide(Body, hide);
        (doing, hiddenFor, lostFor) = (isIn ? Doing.Hides : Doing.Flees, 0f, 0f);
    }

    void StayHidden(float delta)
    {
        hiddenFor += delta;
        float far = Far(Him.At);
        lostFor = far > 11f && !IsHunted || far > 5f && Him.At.Room != At.Room && !IsHunted && Him.Mood == HunterMood.Wanders ? lostFor + delta : 0f;
        if (lostFor < 3f && !(night.Left < TimeHome && far > 6f && Him.At.Room != At.Room)) return;
        night.Hunter.ComeOut(Body);
        if (night.Left > TimeHome + Greed + 30f && chance.NextDouble() < 0.7) Pause(1f);
        else GoHome();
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
            else Pause(Between(1f, 3f));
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
        if (Walk(IsHunted || far < 5f ? Runs : Walks, delta)) hasGoal = false;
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
        if (way.Count == 0 && !Plan()) { night.NoWay++; if (Evening.Tells) Console.WriteLine($"{doing} {aim} {target} {World.All[At.Room].Name} {At.At.x:0.0} {At.At.y:0.0} {At.At.z:0.0} -> {World.All[goal.Room].Name} {goal.At.x:0.0} {goal.At.y:0.0} {goal.At.z:0.0}"); hasGoal = false; return true; }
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
