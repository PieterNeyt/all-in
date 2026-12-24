using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

// game <groups> <players: 1234> <orders, with commas> [Name=coins] [Room name=pieces] [PerHead=1] [Slower=1.5]: whole games from the first night to the front door.
//   An order is what a group buys, one after the other, with + between: Torch+Spell+Welder+Crowbar+Dynamite. Torch*2 is two of them, Torch*n one for everybody.
// rooms <nights> <players> [the same changes]: everybody only goes to one room, all rooms open.
class Story
{
    public int Players, End = -1;
    // The night in which each lock was opened, or -1.
    public readonly int[] Opened = { -1, -1, -1 };
    public readonly List<(int opened, int coins, int laid, int lost, int catches, int freed, int blown, bool all, float length, int trips, int taken)> Nights = new List<(int, int, int, int, int, int, int, bool, float, int, int)>();
    public readonly double[] InRoom = new double[13], CoinsFrom = new double[13], CatchesIn = new double[13], OpenNights = new double[13];
    public int NoWay;
    public float Minutes => Nights.Sum(n => n.length) / 60f + Nights.Count * 1.5f;
}

static class Program
{
    const int Longest = 60;
    static string[] lines;
    static readonly System.Collections.Concurrent.ConcurrentBag<World> worlds = new System.Collections.Concurrent.ConcurrentBag<World>();

    static void Main(string[] args)
    {
        lines = File.ReadAllLines(args[0]).Where(l => l != "").ToArray();
        foreach (string change in args.Skip(args[1] == "game" ? 5 : 4))
        {
            string[] p = change.Split('=');
            if (p[0] == "PerHead") Evening.IsPerHead = p[1] == "1";
            else if (p[0] == "Slower") Evening.Slower = float.Parse(p[1]);
            else if (Enum.TryParse(p[0], out Good good)) Evening.OtherCoins[good] = int.Parse(p[1]);
            else if (LootSpawn.Rooms.ContainsKey(p[0])) Evening.OtherCounts[p[0]] = int.Parse(p[1]);
            else throw new ArgumentException(change);
        }
        int count = int.Parse(args[2]);
        worlds.Add(new World(lines));
        if (World.Unreached.Count > 0) Console.WriteLine("Places nobody gets to: " + string.Join(", ", World.Unreached));
        foreach (char players in args[3])
            if (args[1] == "game") foreach (string order in args[4].Split(',')) Tell(order, All(count, i => Play(players - '0', i + 1, order)));
            else Rooms(players - '0', count);
    }

    static List<T> All<T>(int count, Func<int, T> one)
    {
        var all = new T[count];
        Parallel.For(0, count, new ParallelOptions { MaxDegreeOfParallelism = 7 }, i => all[i] = one(i));
        return all.ToList();
    }

    static T With<T>(Func<World, T> what)
    {
        if (!worlds.TryTake(out World world)) world = new World(lines);
        T result = what(world);
        worlds.Add(world);
        return result;
    }

    static Story Play(int players, int seed, string order) => With(world =>
    {
        var group = new Group(players, seed);
        var story = new Story { Players = players };
        (Good what, int wanted)[] list = order.Split('+').Select(x => x.Split('*')).Select(p => (Enum.Parse<Good>(p[0]), p.Length == 1 ? 1 : p[1] == "n" ? players : int.Parse(p[1]))).ToArray();
        while (story.End < 0 && group.State.Number <= Longest)
        {
            int before = group.State.Opened;
            var night = new Evening(world, group);
            int number = group.State.Number, open = Enumerable.Range(0, 3).Count(i => NightRing.IsOpened(before, Evening.Locks[i].room));
            night.Play();
            for (int i = 0; i < 3; i++) if (story.Opened[i] < 0 && NightRing.IsOpened(group.State.Opened, Evening.Locks[i].room)) story.Opened[i] = number;
            int coins = group.Sell();
            story.Nights.Add((open, coins, night.Laid, night.LostCoins, night.Catches, night.Freed, night.Blown, night.IsAllCaught, night.Length, night.Trips, night.Taken));
            story.NoWay += night.NoWay;
            for (int room = 0; room < 13; room++)
            {
                story.InRoom[room] += night.InRoom[room];
                story.CoinsFrom[room] += night.CoinsFrom[room];
                story.CatchesIn[room] += night.CatchesIn[room];
            }
            foreach ((Good what, int wanted) in list)
            {
                int room = Array.Find(Evening.Locks, l => l.tool == what).room;
                bool isShort = false;
                while (!isShort && group.Count(what) < wanted && !(room > 0 && NightRing.IsOpened(group.State.Opened, room)))
                    if (group.Rules.Pay(Evening.Price(what, players))) group.Buy(what);
                    else isShort = true;
                // First this, then the next.
                if (isShort) break;
            }
            // It burns in the first half minute of the next night.
            if (group.Count(Good.Dynamite) > 0) story.End = number + 1;
        }
        return story;
    });

    static double At(IEnumerable<double> all, double part)
    {
        double[] sorted = all.OrderBy(x => x).ToArray();
        return sorted.Length == 0 ? double.NaN : sorted[(int)((sorted.Length - 1) * part + 0.5)];
    }

    static void Tell(string order, List<Story> all)
    {
        double n = all.Count;
        var nights = all.SelectMany(s => s.Nights).ToList();
        string Of(Func<Story, int> what) => string.Join("/", new[] { 0.1, 0.5, 0.9 }.Select(p => At(all.Select(s => what(s) < 0 ? 999.0 : what(s)), p)).Select(x => x > 900 ? "never" : $"{x:0}"));
        Console.WriteLine($"\n== {all[0].Players} players, {order} ({n} groups)");
        Console.WriteLine($"night of  Library {Of(s => s.Opened[0])}  Bath {Of(s => s.Opened[1])}  Dining {Of(s => s.Opened[2])}  END {Of(s => s.End)}  (quick/middle/slow group); mean end {all.Where(s => s.End > 0).Select(s => (double)s.End).DefaultIfEmpty().Average():0.0}; minutes {At(all.Select(s => (double)s.Minutes), 0.1):0}/{At(all.Select(s => (double)s.Minutes), 0.5):0}/{At(all.Select(s => (double)s.Minutes), 0.9):0}");
        Console.WriteLine($"not done after 10 nights {all.Count(s => s.End < 0 || s.End > 10) / n:0%}, 15 nights {all.Count(s => s.End < 0 || s.End > 15) / n:0%}, never ({Longest}) {all.Count(s => s.End < 0) / n:0%}");
        Console.WriteLine("coins a night by rooms opened  " + string.Join("  ", nights.GroupBy(x => x.opened).OrderBy(g => g.Key).Select(g => $"{g.Key}: {g.Average(x => x.coins):0.0} of {g.Average(x => x.laid):0}")) + $";  first night {all.Average(s => s.Nights[0].coins):0.0}, second {all.Where(s => s.Nights.Count > 1).Select(s => s.Nights[1].coins).DefaultIfEmpty().Average():0.0}; a night with nothing {nights.Count(x => x.coins == 0) / (double)nights.Count:0%}");
        double played = nights.Count;
        Console.WriteLine($"somebody caught {nights.Count(x => x.catches > 0) / played:0%} of nights, {nights.Sum(x => x.catches) / played / all[0].Players:0.00} a player a night, all caught {nights.Count(x => x.all) / played:0%}; dropped {nights.Sum(x => x.lost) / Math.Max(1.0, nights.Sum(x => x.catches + x.freed)):0.0} coins a catch; freed {nights.Sum(x => x.freed) / played:0.00}, scared off {nights.Sum(x => x.blown) / played:0.00} a night; night lasts {nights.Average(x => x.length):0} s, trips home {nights.Average(x => x.trips) / all[0].Players:0.0} and pieces {nights.Average(x => x.taken) / all[0].Players:0.0} a player; no way {all.Sum(s => s.NoWay) / played:0.00}");
        Console.WriteLine("in play, coins a minute of one player: " + string.Join("  ", Enumerable.Range(0, 13).Where(r => all.Sum(s => s.CoinsFrom[r]) > 0).Select(r => $"{worlds.First().All[r].Name} {all.Sum(s => s.CoinsFrom[r]) / all.Sum(s => s.InRoom[r]) * 60:0.0}")));
    }

    static void Rooms(int players, int count)
    {
        Console.WriteLine($"\n== {players} players, everybody to one room, all rooms open, {count} nights each\nroom               lies there  brought  part  a player  caught a player  min in room a player  nights with nothing");
        foreach (int room in new[] { 2, 9, 6, 10, 3, 5, 12 })
        {
            var all = All(count, i => With(world =>
            {
                var group = new Group(players, i + 1);
                // The third night: they know the way.
                (group.State.Number, group.State.Opened) = (3, 1 << 2 | 1 << 6 | 1 << 9 | 1 << 10 | 1 << 3 | 1 << 5 | 1 << 12);
                group.State.Order = NightRing.Deal((uint)group.Chance.Next(), group.State.Opened);
                var night = new Evening(world, group) { Only = room };
                night.Play();
                return (night, coins: night.CoinsFrom[room]);
            }));
            double laid = all.Average(x => x.night.LaidIn[room]), coins = all.Average(x => x.coins);
            Console.WriteLine($"{worlds.First().All[room].Name,-18} {laid,9:0.0} {coins,8:0.0} {coins / laid,5:0%} {coins / players,9:0.0} {all.Average(x => x.night.Catches) / players,16:0.00} {all.Average(x => x.night.InRoom[room]) / 60 / players,21:0.0} {all.Count(x => x.coins == 0) / (double)count,19:0%}");
        }
    }
}
