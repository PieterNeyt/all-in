using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEngine;

// What EventRules asks of the scene.
static class Night
{
    public const float Length = 540f;
}

// Whole games for the money: everybody walks to the nearest room that nobody searched yet, fills his slots, brings it home, and Gerald buys it.
static class Coins
{
    class Style
    {
        public string Name;
        // Metres a second with looking around, seconds in a room, what part of the loot there is found, tasks that get done.
        public float Pace, Search, Finds, Task;
        // As in nights-sim: caught a night, and dead by it.
        public float Caught, Dies;
        // Seconds before midnight that they turn back.
        public float Margin;
    }

    static readonly Style[] Styles =
    {
        new Style { Name = "weak", Pace = 2f, Search = 45f, Finds = 0.45f, Task = 0.6f, Caught = 1.7f, Dies = 0.23f, Margin = 90f },
        new Style { Name = "average", Pace = 2.7f, Search = 35f, Finds = 0.65f, Task = 0.85f, Caught = 0.9f, Dies = 0.06f, Margin = 60f },
        new Style { Name = "good", Pace = 3.5f, Search = 28f, Finds = 0.85f, Task = 1f, Caught = 0.7f, Dies = 0.01f, Margin = 30f },
    };

    const float RoomLong = 15f, TaskTakes = 75f, CaughtTakes = 70f, FirstNight = 360f, OtherNights = 540f;
    const int Most = 14, Shown = 8, PlacesInRoom = 30;
    static readonly (Good tool, int room)[] Doors = { (Good.Spell, 3), (Good.Welder, 5), (Good.Crowbar, 12), (Good.GoldTooth, NightRing.Throne) };
    static readonly Good[] Used = { Good.Chalk, Good.Broom, Good.Rope, Good.Mouse, Good.Yarn, Good.Wedge, Good.Tonic, Good.Horn, Good.LonelyHeart, Good.Goggles };

    static RoomSpot[][] ports;
    static Bounds[] sizes;

    class Told
    {
        // By night: earned that night, and in the purse after buying.
        public float[] Earned = new float[Most + 1], After = new float[Most + 1];
        public int Last;
        // The night in which it was bought first.
        public Dictionary<Good, int> When = new Dictionary<Good, int>();
        public int Poor;
    }

    static void Main(string[] args)
    {
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        int games = int.Parse(args[0]);
        (ports, sizes) = (new RoomSpot[NightRing.Most][], new Bounds[NightRing.Most]);
        foreach (string line in File.ReadAllLines("AgentScripts/web-sim/rooms.txt").Where(l => l != ""))
        {
            float[] n = line.Split(' ').Select(float.Parse).ToArray();
            int room = (int)n[0];
            sizes[room] = new Bounds(new Vector3(n[1], n[2], n[3]), new Vector3(n[4], n[5], n[6]));
            ports[room] = Enumerable.Range(0, (n.Length - 7) / 4).Select(i => new RoomSpot(room, new Vector3(n[7 + 4 * i], n[8 + 4 * i], n[9 + 4 * i]), n[10 + 4 * i])).ToArray();
        }
        Console.WriteLine($"Earned in a night | in the purse when the shop shuts, nights 1 to {Shown} | how many nights they save for something of 20, 40 and 90 when they buy nothing else | half of the games has had these doors after night so many, and how many games ever");
        for (int players = 1; players <= 4; players++)
            foreach (Style style in Styles)
            {
                Told[] all = Enumerable.Range(1, games).AsParallel().AsOrdered().Select(g => Play(g, players, style)).ToArray();
                float Mean(Func<Told, float> of, int night) { Told[] still = Array.FindAll(all, t => t.Last >= night); return still.Length < games / 10 ? 0f : still.Average(of); }
                string Row(Func<Told, float[]> of) => string.Join(" ", Enumerable.Range(1, Shown).Select(n => $"{Mean(t => of(t)[n], n),3:0}"));
                string When(Good good) { int[] had = all.Where(t => t.When.ContainsKey(good)).Select(t => t.When[good]).OrderBy(n => n).ToArray(); return had.Length == 0 ? $"{good} never" : $"{good} {had[had.Length / 2]} ({had.Length * 100 / games}%)"; }
                int Saves(int price) { float sum = 0f; int night = 0; while (sum < price && night < Most) { night++; sum += all.Average(t => t.Earned[Math.Min(night, t.Last)]); } return night; }
                Console.WriteLine($"{players} {style.Name,-8}| {Row(t => t.Earned)} | {Row(t => t.After)} | {Saves(20)} {Saves(40)} {Saves(90)} | {string.Join(", ", Doors.Select(d => When(d.tool)).Append(When(Good.Compass)))} | last day after {all.Average(t => t.Last):0.0}, then {all.Average(t => t.After[t.Last]):0} left; {all.Sum(t => t.Poor) * 100f / all.Sum(t => t.Last):0}% of the nights too poor for a broom");
            }
    }

    static Told Play(int game, int players, Style style)
    {
        var chance = new System.Random(game * 31 + players);
        var told = new Told();
        // Every game its own: it remembers while it looks.
        var plan = new HousePlan(ports, sizes);
        uint gameSeed = (uint)game * 7919u;
        bool[] opened = NightRooms.Free, exists = Array.ConvertAll(NightRooms.All, _ => true);
        exists[NightRing.Mirror] = false;
        int[] met = new int[0], since = new int[NightRooms.All.Length], bodies = Enumerable.Range(0, 4).OrderBy(_ => chance.Next()).Take(players).ToArray();
        var before = new List<int>();
        int parts = 0, torches = 0;
        float money = 0f;
        var last = NightEvent.None;
        for (int night = 1; night <= Most; night++)
        {
            uint seed = EventRules.Mixed(EventRules.Mixed(gameSeed) + (uint)night);
            var stays = new bool[NightRooms.All.Length];
            if (night == 1) stays[NightRing.Dining] = true;
            bool[] cast = NightCast.Deal(seed, night, exists, opened, stays, since);
            int[] begins = night == 1 ? new[] { NightRing.Join(NightRing.DoorId(NightRing.Dining, NightRing.ToHall), NightRing.DoorId(NightRing.Hall, NightRing.Right)) } : new int[0];
            int[] order = NightWeb.Deal(seed, opened, cast, NightRing.HallDoors, begins, night, met, plan.FitsAround);
            (met, since) = (NightWeb.Remember(met, night, order), NightCast.Remember(since, night, cast));
            last = EventRules.Deal(seed, night, last);

            var names = Enumerable.Range(0, NightRooms.All.Length).Where(r => LootSpawn.Rooms.ContainsKey(NightRooms.All[r].Name) && NightRing.IsThere(order, r)).ToDictionary(r => r, r => NightRooms.All[r].Name);
            var places = names.Keys.SelectMany(r => Enumerable.Range(0, PlacesInRoom).Select(p => new LootSpawn.Place(r, p, (Size)(p % 3), true)));
            var loot = LootSpawn.Deal(new System.Random((int)seed), EventRules.Pieces(last, LootSpawn.Pieces(names.Count)), names, places, r => NightCast.IsNew(since, night, r), last == NightEvent.Rich ? EventRules.RoomOf(seed, cast) : -1);
            var lies = loot.GroupBy(l => l.place.Room).ToDictionary(g => g.Key, g => g.Select(l => l.what).ToList());

            float home = 0f;
            ChoreDeal[] open = Enumerable.Range(0, NightRooms.All.Length).Where(r => cast[r] && opened[r] && r != NightRing.Glutton && !NightRooms.All[r].Has(RoomIs.Fixed) && (!NightRooms.All[r].Has(RoomIs.Strange) || NightRooms.All[r].Name == "Upside room")).SelectMany(r => new[] { new ChoreDeal { Task = r * 2, Room = r }, new ChoreDeal { Task = r * 2 + 1, Room = r, IsTogether = true } }).ToArray();
            List<ChoreDeal> tasks = ChoreRules.Deal(open, before, players, players, chance);
            ChoreRules.Promise(tasks, ChoreRules.PartsFor(players) - parts, 0, new[] { Good.Horn, Good.Goggles, Good.SoulWick }, Doors.Take(3).Select(d => d.room).Where(r => !opened[r]).ToArray(), chance);
            before.AddRange(tasks.Select(t => t.Task));
            foreach (ChoreDeal task in tasks.Where(_ => chance.NextDouble() < style.Task))
            {
                if (task.Gift == ChoreGift.Part) parts++;
                else if (task.Gift == ChoreGift.Coins) home += task.With;
                else if (task.Gift == ChoreGift.Door) opened = NightRing.With(opened, task.With);
            }

            bool[] isDead = bodies.Select(_ => chance.NextDouble() < style.Dies).ToArray();
            float length = (night == 1 ? FirstNight : OtherNights) / EventRules.Pace(last);
            home += Fetch(order, opened, lies, bodies, isDead, length, torches > 0 || night > 1 ? 1 : 0, style, chance);
            if (isDead.All(d => d)) money -= (int)((money + 1) / 2);

            // What he does not get now, they sell him the next day.
            told.Earned[night] = home;
            money += home;
            if (!AwayRules.IsAway(gameSeed, night))
            {
                if (money < Goods.Of(Good.Broom).Coins) told.Poor++;
                money = Shop(money, players, isDead.All(d => d) ? 0 : isDead.Count(d => d), night, ref torches, ref opened, told, chance);
            }
            told.After[night] = money;
            told.Last = night;
            if (parts >= ChoreRules.PartsFor(players)) break;
        }
        return told;
    }

    // Coins that come home in one night.
    static float Fetch(int[] order, bool[] opened, Dictionary<int, List<Good>> lies, int[] bodies, bool[] isDead, float length, int tools, Style style, System.Random chance)
    {
        var searched = new HashSet<int>();
        float coins = 0f;
        var free = new float[bodies.Length];
        var at = Enumerable.Repeat(NightRing.Bedroom, bodies.Length).ToArray();
        var bags = bodies.Select(_ => new List<Good>()).ToArray();
        var isIn = new bool[bodies.Length];
        // Half of the time that he takes is before the first trip is over.
        for (int i = 0; i < bodies.Length; i++) free[i] = TaskTakes * (float)chance.NextDouble() * 2f + CaughtTakes * style.Caught;
        int Slots(int i) => 3 + (bodies[i] == 1 ? 1 : 0) - tools;
        float Walk(int steps) => steps * RoomLong / style.Pace;
        while (isIn.Contains(false))
        {
            int i = Enumerable.Range(0, bodies.Length).Where(n => !isIn[n]).OrderBy(n => free[n]).First();
            int[] far = Steps(order, opened, at[i]), back = Steps(order, opened, NightRing.Bedroom);
            List<Good> bag = bags[i];
            int next = Enumerable.Range(0, far.Length).Where(r => far[r] >= 0 && !searched.Contains(r) && lies.ContainsKey(r)).OrderBy(r => far[r]).ThenBy(r => back[r]).DefaultIfEmpty(-1).First();
            bool isLate = next < 0 || free[i] + Walk(far[next]) + style.Search + Walk(back[next]) > length - style.Margin, isFull = bag.Count(g => Goods.Of(g).Size != Size.Large) >= Slots(i) || bag.Exists(g => Goods.Of(g).Size == Size.Large);
            if (isLate || isFull)
            {
                free[i] += Walk(back[at[i]]) + 8f;
                // Whoever is caught for the last time leaves what he had there; the other times half of it is found again.
                float share = isDead[i] ? 0.5f : 1f - 0.5f * Math.Min(1f, style.Caught / 3f);
                coins += share * bag.Sum(g => Goods.Of(g).Coins + (g == Good.Egg ? 10 : 0));
                bag.Clear();
                at[i] = NightRing.Bedroom;
                isIn[i] = isLate;
                continue;
            }
            searched.Add(next);
            free[i] += Walk(far[next]) + style.Search;
            at[i] = next;
            foreach (Good good in lies[next].Where(_ => chance.NextDouble() < style.Finds).OrderByDescending(g => Goods.Of(g).Size != Size.Large).ThenByDescending(g => Goods.Of(g).Coins).ToArray())
            {
                if (bag.Exists(g => Goods.Of(g).Size == Size.Large)) break;
                if (Goods.Of(good).Size == Size.Large) { if (good != Good.Coffin || bodies.Length > 1) bag.Add(good); continue; }
                if (bag.Count >= Slots(i))
                {
                    Good least = bag.OrderBy(g => Goods.Of(g).Coins).First();
                    if (Goods.Of(least).Coins >= Goods.Of(good).Coins) continue;
                    bag.Remove(least);
                }
                bag.Add(good);
            }
        }
        return coins;
    }

    // Doors from one room to every other; -1 where nobody can come.
    static int[] Steps(int[] order, bool[] opened, int from)
    {
        var far = Enumerable.Repeat(-1, NightRooms.All.Length).ToArray();
        far[from] = 0;
        var next = new Queue<int>(new[] { from });
        while (next.Count > 0)
        {
            int room = next.Dequeue();
            for (int port = 0; port < NightRing.Ports(room); port++)
            {
                int behind = NightRing.Behind(order, room, port, out _);
                if (behind < 0 || behind >= far.Length || far[behind] >= 0 || behind != NightRing.Bedroom && !NightRooms.All[behind].Has(RoomIs.Fixed) && !opened[behind]) continue;
                far[behind] = far[room] + 1;
                next.Enqueue(behind);
            }
        }
        return far;
    }

    // First whoever is dead, then light for everybody, then the next door, then one thing for everybody of what is left: never more than half of what they save for a door.
    static float Shop(float money, int players, int dead, int night, ref int torches, ref bool[] opened, Told told, System.Random chance)
    {
        bool Buy(Good good, ref float purse, float keep = 0f)
        {
            if (purse - keep < Goods.PriceFor(good, players)) return false;
            purse -= Goods.PriceFor(good, players);
            if (!told.When.ContainsKey(good)) told.When[good] = night;
            return true;
        }
        for (int i = 0; i < dead; i++) if (!Buy(Good.SoulWick, ref money)) money = 0f;
        torches = Math.Max(0, torches - dead);
        while (torches < players && Buy(Good.Torch, ref money)) torches++;
        bool isSaving = false;
        foreach ((Good tool, int room) in Doors)
        {
            if (opened[room]) continue;
            if (!(isSaving = !Buy(tool, ref money))) opened = NightRing.With(opened, room);
            break;
        }
        if (!isSaving && !told.When.ContainsKey(Good.Compass)) Buy(Good.Compass, ref money);
        float keep = isSaving ? money / 2f : 0f;
        for (int i = 0; i < players; i++) Buy(Used[chance.Next(Used.Length)], ref money, keep);
        return money;
    }
}
