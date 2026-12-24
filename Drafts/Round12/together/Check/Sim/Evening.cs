using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// One group from its first night on, with the real money, bags and ring.
public class Group
{
    public readonly NightState State = new NightState();
    public readonly NightRules Rules;
    public readonly BagRules Bags = new BagRules(new BagsState());
    public readonly System.Random Chance;
    public readonly float[] Paces;
    public readonly int Players;
    // NOCRYPT=1 and NOEVENTS=1: the same games without them.
    static bool Without(string what) => Environment.GetEnvironmentVariable("NO" + what) != null;
    public static readonly int Free = 1 << 2 | 1 << 6 | 1 << 9 | (Without("CRYPT") ? 0 : 1 << NightRing.Crypt);
    public static readonly bool HasEvents = !Without("EVENTS");
    // Two times for every horn, as Tools counts it.
    public int Blows;

    public Group(int players, int seed)
    {
        (Players, Chance) = (players, new System.Random(seed));
        Rules = new NightRules(State, new System.Random(Chance.Next()), NightRing.Deal);
        // From quick to slow; the group has a pace, and everybody a little his own.
        float group = 1.4f * Evening.Slower * Mathf.Exp(0.25f * Normal());
        Paces = Enumerable.Range(0, players).Select(_ => group * Mathf.Exp(0.15f * Normal())).ToArray();
        Rules.Begin(Free);
        State.HasKey = true;
        Rules.Advance(0f, 1, 0, true);
        Rules.Skip();
    }

    float Normal() => MathF.Sqrt(-2f * MathF.Log(1f - (float)Chance.NextDouble())) * MathF.Cos(2f * MathF.PI * (float)Chance.NextDouble());

    public int All => (1 << Players) - 1;

    // The door is opened again.
    public void Begin()
    {
        if (State.Phase != NightPhase.Home) return;
        if (!HasEvents) State.Event = NightEvent.None;
        Rules.Advance(0f, All, All, false);
        Rules.Advance(0f, All, All, true);
    }

    public int Sell()
    {
        int coins = 0;
        foreach (BagThing thing in Bags.Now.Things.FindAll(t => Goods.IsLoot(t.What) && t.At.Room == World.Bedroom))
        {
            coins += Evening.Worth(thing.What);
            Bags.Now.Things.Remove(thing);
        }
        Rules.Earn(coins);
        return coins;
    }

    public int Count(Good good) => Bags.Now.Things.Count(t => t.What == good);
    public void Buy(Good good) => Bags.Lay(good, new RoomSpot(World.Bedroom, new Vector3(0.5f, 0f, 0f)));
}

public class Evening
{
    public const float Delta = 0.05f;
    public static readonly bool Tells = Environment.GetEnvironmentVariable("TELL") != null;
    public static readonly (Good tool, int room, float seconds)[] Locks = { (Good.Spell, 3, 3.5f), (Good.Welder, 5, 4f), (Good.Crowbar, 12, 5f) };
    // Tries with other numbers without touching the files. Empty for the real ones.
    public static readonly Dictionary<Good, int> OtherCoins = new Dictionary<Good, int>();
    public static readonly Dictionary<string, int> OtherCounts = new Dictionary<string, int>();
    public static int Worth(Good good) => OtherCoins.TryGetValue(good, out int coins) ? coins : Goods.Of(good).Coins;

    public static float Slower = 1f;
    public static bool IsPerHead;
#if AFTER
    public static int Price(Good good, int players) => OtherCoins.ContainsKey(good) ? OtherCoins[good] * (Goods.IsPerHead(good) ? players : 1) : Goods.PriceOf(good, players);
#else
    // What opens something is paid by the head, when the change is in.
    public static int Price(Good good, int players) => Worth(good) * (IsPerHead && (good == Good.Dynamite || good is >= Good.Spell and <= Good.Crowbar) ? players : 1);
#endif

    public readonly World World;
    public readonly Group Group;
    public readonly HunterRules Hunter;
    public readonly List<Person> People = new List<Person>();
    public BagRules Bags => Group.Bags;
    public float Left => Group.State.Left;
    public bool IsDemon => Group.State.Phase == NightPhase.Demon;
    public bool WentOut => Group.State.WentOut;
    public bool IsEverybodyIn => People.TrueForAll(p => p.IsTied || !p.IsOutside);
    public readonly int Seed;
    // Only when a trial wants everybody in one room.
    public int Only;
    public float Battery = 90f, Length;
    public int NoWay, Freed, Blown, Taken, Trips, Catches, LostCoins, Laid, LostTools;
    public bool IsAllCaught;
    public readonly HashSet<int> Seen = new HashSet<int>();
    public readonly HashSet<(int room, int spot)> Looked = new HashSet<(int, int)>();
    public readonly float[] InRoom = new float[13];
    public readonly int[] CoinsFrom = new int[13], LaidIn = new int[13], CatchesIn = new int[13];
    readonly Dictionary<int, int> from = new Dictionary<int, int>();
    readonly Dictionary<Person, float> untying = new Dictionary<Person, float>();

    public Evening(World world, Group group)
    {
        (World, Group, Seed) = (world, group, group.Chance.Next(1 << 24));
        group.Begin();
        World.Deal(group.State.Order, group.State.Opened);
        Bags.Clear(group.State.Seed, World.Bedroom);
        for (int room = 2; room < World.All.Length; room++) if (World.All[room] != null) Fill(room);
        Hunter = new HunterRules(world, new HunterState(), World.Bedroom, World.HomePort, group.Chance.Next());
        // The first night everything is new.
        float slow = group.State.Number == 1 ? 1.5f : group.State.Number == 2 ? 1.2f : 1f;
        for (int i = 0; i < group.Players; i++) People.Add(new Person(this, i, group.Paces[i] * slow, new System.Random(group.Chance.Next())));
        World.Set(World.Bedroom, World.HomePort, true);
        Hunter.Grabbed = body =>
        {
            CatchesIn[People[body].At.Room]++;
            foreach (BagThing thing in Bags.Now.Things)
            {
                if (thing.Body != body) continue;
                if (Goods.IsLoot(thing.What)) LostCoins += Worth(thing.What);
                else LostTools++;
                Seen.Add(thing.Id);
            }
            Bags.DropAll(body, _ => People[body].At);
        };
        Hunter.Took = body =>
        {
            Catches++;
            People[body].IsTied = true;
            Group.Rules.Tie(body);
            People[body].PutHome();
        };
        if (group.State.Event == NightEvent.Rich) Hunter.BeginIn(EventRules.RoomOf(group.State.Seed, Group.Free), Prey());
        else Hunter.Begin(Prey());
    }

    // As Bags does it, also behind the locks.
    void Fill(int room)
    {
        SimRoom one = World.All[room];
        (int count, Good[] kinds) = LootSpawn.Rooms[one.Name];
        if (OtherCounts.TryGetValue(one.Name, out int other)) count = other;
        foreach ((int number, Good drawn) in LootSpawn.Fill(new System.Random(unchecked((int)Group.State.Seed * 31 + room)), EventRules.Pieces(Group.State.Event, count, room == EventRules.RoomOf(Group.State.Seed, Group.Free)), kinds, one.Spots.ConvertAll(s => (s.Number, s.Kind, s.Most))))
        {
            // These people do not carry together.
            Good what = drawn == Good.Coffin ? Good.Skeleton : drawn;
            Bags.Lay(what, new RoomSpot(room, one.Spots.Find(s => s.Number == number).At), number);
            from[Bags.Now.Last] = room;
            LaidIn[room] += Worth(what);
            if (NightRing.IsOpened(Group.State.Opened, room)) Laid += Worth(what);
        }
    }

    public Spot SpotOf(BagThing thing) => World.All[thing.At.Room].Spots.Find(s => s.Number == thing.Place);
    // Where somebody stands to take it.
    public RoomSpot Before(BagThing thing) => thing.Place == 0 ? thing.At : new RoomSpot(thing.At.Room, SpotOf(thing).Front);
    public bool IsFree(Person me, int id) => !People.Exists(p => p != me && p.IsAfter(id));
    public void Brought(BagThing thing)
    {
        if (from.TryGetValue(thing.Id, out int room)) CoinsFrom[room] += Worth(thing.What);
    }

    public void Unlock(int room)
    {
        Group.Rules.Unlock(room);
        World.Unlock(Group.State.Opened);
    }

    // What a room is worth in the eyes of whoever chooses: after two nights they know the rich ones.
    public double Promise(Person who, int room)
    {
        if (Only > 0 && room != Only) return 0;
        int all = 0, open = 0;
        foreach (Spot spot in World.All[room].Spots)
        {
            if (spot.Kind == StashKind.Open || !who.Notices(room, spot.Number)) continue;
            all++;
            if (!Looked.Contains((room, spot.Number))) open++;
        }
        double left = all == 0 ? 0 : (double)open / all, known = 0;
        foreach (BagThing thing in Bags.Now.Things) if (!thing.IsCarried && thing.At.Room == room && Seen.Contains(thing.Id) && Goods.IsLoot(thing.What)) known += Worth(thing.What);
        return (left < 0.25 ? 0 : left * (Group.State.Number <= 2 ? 40 : Known[room])) + known;
    }

    static readonly double[] Known = { 0, 0, 19, 48, 0, 28, 34, 0, 0, 46, 47, 0, 52 };

    // Whoever goes out takes what he should: what opens a lock goes to the first, the rest is shared. Nobody fills his pockets with tools.
    public void Equip(int body)
    {
        foreach (BagThing thing in Bags.Now.Things.FindAll(t => !t.IsCarried && t.At.Room == World.Bedroom && !Goods.IsLoot(t.What) && t.What != Good.Dynamite))
        {
            bool isLock = thing.What is >= Good.Spell and <= Good.Crowbar;
            if (!isLock && (People[body].Has(thing.What) || Bags.Now.Things.Count(t => t.Body == body) >= (Group.Players == 1 ? 2 : 1))) continue;
            Bags.Take(body, thing.Id);
        }
    }

    HunterPrey[] Prey()
    {
        var prey = new HunterPrey[4];
        foreach (Person person in People) prey[person.Body] = person.AsPrey;
        return prey;
    }

    public void Play()
    {
        for (; ; Length += Delta)
        {
            if (Length > 900f) throw new Exception("This night does not end.");
            World.AreCandlesOut = Left < 60f || Group.State.Event == NightEvent.Dark;
            Hunter.IsDeaf = Group.State.Event == NightEvent.Thunder && EventRules.IsRolling(Group.State.Seed, Left);
            foreach (Person person in People)
            {
                if (person.IsCrossing(Delta)) continue;
                person.Step(Delta);
                if (person.Has(Good.Goggles) && person.IsOutside) Battery -= Delta;
                // A friend at the bed: three seconds, and the way to it.
                if (!person.IsTied && !person.IsOutside) foreach (Person tied in People) if (tied.IsTied && !untying.ContainsKey(tied)) untying[tied] = 6f;
            }
            foreach (Person tied in untying.Keys.ToArray())
                if ((untying[tied] -= Delta) <= 0f) { tied.IsTied = false; Group.Rules.Untie(tied.Body); untying.Remove(tied); }
            Hunter.Step(Delta, 1f - Left / Night.Length, Prey());
            World.Tick(Delta, People.Where(p => !p.IsTied).Select(p => p.At).Append(Hunter.State.At).ToList());
            IsAllCaught = People.TrueForAll(p => p.IsTied);
            if (IsEverybodyIn && IsDemon) World.Set(World.Bedroom, World.HomePort, false);
            int inside = 0;
            foreach (Person person in People) if (!person.IsOutside) inside |= 1 << person.Body;
            Group.Rules.Advance(Delta, Group.All, inside, World.IsDoorOpen(World.Bedroom, World.HomePort));
            if (Group.State.Phase == NightPhase.Home) break;
        }
        // Whoever is home puts his things down.
        foreach (BagThing thing in Bags.Now.Things) if (thing.IsCarried) (thing.Body, thing.Slot, thing.At) = (-1, 0, new RoomSpot(World.Bedroom, new Vector3(0.5f, 0f, 0f)));
    }
}
