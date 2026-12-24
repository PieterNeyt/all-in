using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

// One night with one hunter. Counts what the report needs.
public class Night
{
    public const float Length = 300f, Delta = 0.05f;
    public Action<float> Tick = _ => { };
    public readonly World World;
    public HunterRules Hunter;
    public readonly List<Person> People = new List<Person>();
    public float Left = Length;
    public int Lost, Freed, Together;
    public bool IsDemon => Left <= 0f;
    public bool IsEverybodyIn => People.TrueForAll(p => p.IsTied || !p.IsOutside);

    // What happened, by minute; the last one is overtime.
    public readonly int[] CaughtAt = new int[6], HuntsAt = new int[6];
    public readonly List<float> Hunts = new List<float>(), DoorBlocked = new List<float>();
    public int HidesHunted, FoundHunted, HidesCalm, FoundCalm, Meetings, OutsideAtEnd, SavedAfterEnd, Doors;
    public float Overtime, Nearest = 1e9f, LongestStill, LongestTrapped, NearSeconds, FirstHunt = -1f;
    readonly Dictionary<Person, bool> hidden = new Dictionary<Person, bool>();
    readonly bool[] wasOutside = new bool[4];
    float hunt, blocked, still, trapped;
    bool wasNear;
    // For the table: seconds somebody loose is outside, by minute; and hunts that ended in a catch, by the minute they began.
    public readonly float[] OutsideFor = new float[6];
    public readonly int[] Taken = new int[6];
    public float FirstMeeting = -1f, LongestFrozen, LongestCamp;
    int huntBegan;
    float frozen, camp;
    string frozenAs = "";
    public string FrozenAs = "";
    public readonly Dictionary<string, int> How = new Dictionary<string, int>();
    Vector3 before;

    public Night(World world, int players, int unlocked, int seed, bool startsLate = false)
    {
        World = world;
        var chance = new System.Random(seed);
        World.Deal(chance, unlocked);
        Together = players;
        Hunter = new HunterRules(world, new HunterState(), World.Bedroom, World.HomePort, chance.Next());
        for (int i = 0; i < players; i++) People.Add(new Person(this, i, new System.Random(chance.Next())));
        World.Set(World.Bedroom, World.HomePort, true);
        if (startsLate) foreach (Person person in People) do person.PutOutside(Somewhere(chance)); while (person.At.Room == World.Hall);
        Hunter.Took = body =>
        {
            Person person = People[body];
            (person.IsTied, person.Caught) = (true, person.Caught + 1);
            CaughtAt[Minute]++;
            Taken[huntBegan]++;
            How[person.HowTaken] = How.GetValueOrDefault(person.HowTaken) + 1;
            person.PutHome();
        };
        Hunter.Grabbed = body =>
        {
            People[body].HowTaken = hidden.ContainsKey(People[body]) ? "in a hiding place" : $"{People[body].Now}";
            HideEnds(People[body], true);
        };
        Hunter.Begin(Prey());
        Nearest = People.Min(p => p.Far(Hunter.State.At));
        if (!startsLate) return;
        // His first quiet seconds are long over.
        for (float t = 0f; t < 46f; t += Delta) Hunter.Step(Delta, 0.95f, new HunterPrey[4]);
        foreach (Person person in People) while (person.At.Room == World.Hall || person.Far(Hunter.State.At) < 10f) person.PutOutside(Somewhere(chance));
        Nearest = People.Min(p => p.Far(Hunter.State.At));
        foreach (Person person in People) (person.StartsHome, person.StartsHim) = (person.Far(new RoomSpot(World.Hall, World.All[World.Hall].Ground.Ports[0])), person.Far(Hunter.State.At));
        Left = 0f;
    }

    RoomSpot Somewhere(System.Random chance)
    {
        while (true)
        {
            int room = World.Accessible[chance.Next(World.Accessible.Count)];
            SimRoom one = World.All[room];
            var at = new Vector3(one.Low.x + (one.High.x - one.Low.x) * (float)chance.NextDouble(), (float)chance.NextDouble() * one.High.y, one.Low.z + (one.High.z - one.Low.z) * (float)chance.NextDouble());
            if (one.Ground.Stands(at, 0.35f, out Vector3 floor)) return new RoomSpot(room, floor);
        }
    }

    int Minute => IsDemon ? 5 : Math.Min(4, (int)((Length - Left) / 60f));

    HunterPrey[] Prey()
    {
        var prey = new HunterPrey[4];
        foreach (Person person in People) prey[person.Body] = person.AsPrey;
        return prey;
    }

    public void HideBegins(Person who) => hidden[who] = who.IsHunted;

    public void HideEnds(Person who, bool isFound)
    {
        if (!hidden.Remove(who, out bool wasHunted)) return;
        if (wasHunted) { HidesHunted++; if (isFound) FoundHunted++; }
        else { HidesCalm++; if (isFound) FoundCalm++; }
    }

    public void Play()
    {
        for (float late = 0f; late < 240f;)
        {
            bool wasDemon = IsDemon;
            Left = Math.Max(0f, Left - Delta);
            if (IsDemon)
            {
                late += Delta;
                if (!wasDemon) foreach (Person p in People) if (!p.IsTied && p.IsOutside) { OutsideAtEnd++; wasOutside[p.Body] = true; }
            }
            World.AreCandlesOut = Left < 60f;
            foreach (Person person in People)
            {
                if (person.IsCrossing(Delta)) continue;
                person.Step(Delta);
                // A friend at the bed: three seconds.
                if (!person.IsTied && !person.IsOutside) foreach (Person tied in People) if (tied.IsTied && !untying.ContainsKey(tied)) untying[tied] = 6f;
            }
            foreach (Person tied in untying.Keys.ToArray())
                if ((untying[tied] -= Delta) <= 0f) { tied.IsTied = false; untying.Remove(tied); }
            Hunter.Step(Delta, 1f - Left / Length, Prey());
            World.Tick(Delta, People.Where(p => !p.IsTied).Select(p => p.At).Append(Hunter.State.At).ToList());
            Watch();
            Tick(Delta);
            if (People.TrueForAll(p => p.IsTied)) break;
            if (IsEverybodyIn && !World.IsDoorOpen(World.Bedroom, World.HomePort)) break;
            if (IsEverybodyIn && IsDemon) World.Set(World.Bedroom, World.HomePort, false);
        }
        Overtime = OutsideAtEnd > 0 ? 1f : 0f;
        foreach (Person p in People) if (wasOutside[p.Body] && !p.IsTied && !p.IsOutside) SavedAfterEnd++;
        Doors = World.DoorsByHim;
        EndHunt();
        EndBlock();
    }

    readonly Dictionary<Person, float> untying = new Dictionary<Person, float>();

    void Watch()
    {
        HunterState him = Hunter.State;
        if (him.Mood == HunterMood.Hunts)
        {
            if (hunt == 0f) { huntBegan = Minute; HuntsAt[Minute]++; if (FirstHunt < 0f) FirstHunt = Length - Left; }
            hunt += Delta;
        }
        else if (him.Mood != HunterMood.Searches && him.Mood != HunterMood.Waits) EndHunt();
        bool isNear = People.Exists(p => !p.IsTied && p.IsOutside && p.Far(him.At) < 12f);
        if (isNear) NearSeconds += Delta;
        foreach (Person p in People) if (!p.IsTied && p.IsOutside) OutsideFor[Minute] += Delta;
        if (FirstMeeting < 0f && People.Exists(p => !p.IsTied && p.IsOutside && p.CanSeeHim)) FirstMeeting = Length - Left;
        // Not a step while he has no reason to stand: not before a hiding place, not dragging, not staring.
        bool mayStand = him.Mood is HunterMood.Drags or HunterMood.Stares or HunterMood.Waits;
        frozen = mayStand || (him.At.At - before).magnitude >= 0.001f ? 0f : frozen + Delta;
        if (frozen == 0f) frozenAs = "";
        else if (!frozenAs.EndsWith($"{him.Mood} ")) frozenAs += $"{him.Mood} ";
        if (frozen > LongestFrozen) (LongestFrozen, FrozenAs) = (frozen, $"{frozenAs}in {World.All[him.At.Room].Name} at {him.At.At}");
        // Within 4 m of somebody who hides, without a break.
        camp = him.Mood != HunterMood.Drags && People.Exists(p => p.IsHidden && p.Far(him.At) < 4f) ? camp + Delta : 0f;
        LongestCamp = Math.Max(LongestCamp, camp);
        if (isNear && !wasNear) Meetings++;
        wasNear = isNear;
        // Standing before the door they have to go home through, while somebody is still out there and is not the one he hunts.
        bool isAtHome = him.At.Room == World.Hall && (him.At.At - World.All[World.Hall].Ground.Ports[0]).magnitude < 5f && People.Exists(p => !p.IsTied && p.IsOutside && !p.IsHunted);
        if (isAtHome) blocked += Delta;
        else EndBlock();
        // Not moving at all, whatever the reason.
        still = (him.At.At - before).magnitude < 0.001f ? still + Delta : 0f;
        before = him.At.At;
        LongestStill = Math.Max(LongestStill, still);
        // Somebody in a room with one door, and he in there too or right before it.
        bool isTrapped = People.Exists(p => !p.IsTied && p.At.Room == World.Dining && (him.At.Room == World.Dining || him.At.Room == World.Hall && (him.At.At - World.All[World.Hall].Ground.Ports[1]).magnitude < 4f));
        trapped = isTrapped ? trapped + Delta : 0f;
        LongestTrapped = Math.Max(LongestTrapped, trapped);
    }

    void EndHunt()
    {
        if (hunt > 0f) Hunts.Add(hunt);
        hunt = 0f;
    }

    void EndBlock()
    {
        if (blocked > 0f) DoorBlocked.Add(blocked);
        blocked = 0f;
    }
}

