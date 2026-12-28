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

// How many pieces lie in every room, over whole games of ten nights, with only the free rooms and with every lock gone.
static class Nights
{
    const int NightsInGame = 10, CorridorPlaces = 6;

    static RoomSpot[][] ports;
    static Bounds[] sizes;
    static Dictionary<string, (int number, Size most, bool isDark)[]> stashes;

    static void Main(string[] args)
    {
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        int nights = int.Parse(args[0]);
        (ports, sizes) = (new RoomSpot[NightRing.Most][], new Bounds[NightRing.Most]);
        foreach (string line in File.ReadAllLines("AgentScripts/web-sim/rooms.txt").Where(l => l != ""))
        {
            float[] n = line.Split(' ').Select(float.Parse).ToArray();
            int room = (int)n[0];
            sizes[room] = new Bounds(new Vector3(n[1], n[2], n[3]), new Vector3(n[4], n[5], n[6]));
            ports[room] = Enumerable.Range(0, (n.Length - 7) / 4).Select(i => new RoomSpot(room, new Vector3(n[7 + 4 * i], n[8 + 4 * i], n[9 + 4 * i]), n[10 + 4 * i])).ToArray();
        }
        stashes = File.ReadAllLines("AgentScripts/loot-sim/places.txt").Select(l => l.Split('|')).ToDictionary(l => l[0], l => l[1].Split(' ').Select(p => p.Split(':')).Select(p => (int.Parse(p[0]), (Size)int.Parse(p[1]), p[2] == "1")).ToArray());
        Tell("free rooms", nights, NightRooms.Free);
        Tell("all rooms open", nights, NightRooms.Every);
    }

    // Rooms that came after places.txt was read get six places like a corridor, one of them large.
    static (int number, Size most, bool isDark)[] PlacesOf(string room) => stashes.TryGetValue(room, out var known) ? known : Enumerable.Range(1, CorridorPlaces).Select(i => (i, i == 1 ? Size.Large : i < 5 ? Size.Medium : Size.Small, false)).ToArray();

    static void Tell(string name, int nights, bool[] opened)
    {
        var byRoom = new Dictionary<string, List<int>>();
        var totals = new List<int>();
        var rooms = new List<int>();
        var wanted = new List<int>();
        int dark = 0, bytes = 0, coins = 0;
        for (int game = 1; totals.Count < nights; game++)
        {
            var plan = new HousePlan(ports, sizes);
            bool[] exists = Array.ConvertAll(NightRooms.All, _ => true);
            exists[NightRing.Mirror] = false;
            int[] met = new int[0], since = new int[NightRooms.All.Length];
            var last = NightEvent.None;
            for (int night = 1; night <= NightsInGame && totals.Count < nights; night++)
            {
                uint seed = EventRules.Mixed(EventRules.Mixed((uint)game * 7919u) + (uint)night);
                bool[] cast = NightCast.Deal(seed, night, exists, opened, new bool[NightRooms.All.Length], since);
                int[] order = NightWeb.Deal(seed, opened, cast, NightRing.HallDoors, new int[0], night, met, plan.FitsAround);
                (met, since) = (NightWeb.Remember(met, night, order), NightCast.Remember(since, night, cast));
                last = EventRules.Deal(seed, night, last);
                var names = Enumerable.Range(0, NightRooms.All.Length).Where(r => LootSpawn.Rooms.ContainsKey(NightRooms.All[r].Name) && NightRing.IsThere(order, r)).ToDictionary(r => r, r => NightRooms.All[r].Name);
                var places = names.SelectMany(r => PlacesOf(r.Value).Select(p => new LootSpawn.Place(r.Key, p.number, p.most, true)));
                int pieces = EventRules.Pieces(last, LootSpawn.Pieces(names.Count));
                var loot = LootSpawn.Deal(new System.Random((int)seed), pieces, names, places, r => NightCast.IsNew(since, night, r), last == NightEvent.Rich ? EventRules.RoomOf(seed, cast) : -1);
                foreach (var room in names)
                {
                    if (!byRoom.TryGetValue(room.Value, out List<int> counts)) byRoom.Add(room.Value, counts = new List<int>());
                    counts.Add(loot.Count(l => l.place.Room == room.Key));
                }
                dark += loot.Count(l => PlacesOf(names[l.place.Room]).Any(p => p.number == l.place.Number && p.isDark));
                coins += loot.Sum(l => Goods.Of(l.what).Coins);
                bytes = Math.Max(bytes, loot.Sum(l => Words(l.place, l.what).Length + 1));
                (int lies, int asked) = (loot.Count, pieces);
                totals.Add(lies);
                rooms.Add(names.Count);
                wanted.Add(asked);
            }
        }
        string Row(IEnumerable<int> of) => $"{of.Min()} / {of.Average():0.0} / {of.Max()}";
        int[] all = byRoom.Values.SelectMany(c => c).ToArray();
        Console.WriteLine($"== {name}, {totals.Count} nights, least / average / most");
        Console.WriteLine($"rooms with loot {Row(rooms)}, asked {Row(wanted)}, pieces {Row(totals)}, in one room {Row(all)}, below two {all.Count(c => c < 2)} of {all.Length} ({all.Count(c => c == 0)} empty)");
        Console.WriteLine($"{100f * dark / totals.Sum():0}% in something shut, {(float)coins / totals.Count:0} coins a night, the longest message about {bytes / 1024f:0.0} kB");
        foreach (var room in byRoom.OrderBy(r => r.Key)) Console.WriteLine($"  {room.Key,-20} {Row(room.Value)}, below two {room.Value.Count(c => c < 2)} of {room.Value.Count}");
    }

    // As JsonUtility writes it: a float with all the figures of a double.
    static string Words(LootSpawn.Place place, Good what)
    {
        string F(double metres) => ((double)(float)metres).ToString("R");
        return $"{{\"Id\":1000,\"What\":{(int)what},\"Body\":-1,\"Slot\":0,\"Other\":-1,\"Extra\":0,\"At\":{{\"Room\":{place.Room},\"At\":{{\"x\":{F(-1.2345)},\"y\":{F(0.8123)},\"z\":{F(4.3217)}}},\"Turn\":{F(123.45)}}},\"Place\":{place.Number},\"HasFallen\":false,\"Plays\":0,\"Stirs\":0,\"HasBitten\":false,\"Used\":0.0}}";
    }
}
