using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// What lies in the castle in a night, over many seeds: for 1 to 4 players and nights 1 to 6. With Night open, not in Play.
public static class LootWorth
{
    const int Seeds = 400;

    public static string Run()
    {
        House house = Object.FindAnyObjectByType<House>(FindObjectsInactive.Include);
        int[] locked = Locks.All.Select(l => l.Room).ToArray();
        var names = house.Rooms.Select((r, i) => (r, i)).Where(r => r.r != null && LootSpawn.Rooms.ContainsKey(r.r.Name)).ToDictionary(r => r.i, r => r.r.Name);
        LootSpawn.Place[] places = names.Keys.OrderBy(r => r).SelectMany(r => house.Rooms[r].GetComponentsInChildren<Stash>(true).OrderBy(s => s.Number).Select(s => new LootSpawn.Place(r, s.Number, s.Most, s.Kind == StashKind.Open))).ToArray();
        var said = new List<string> { $"{places.Length} places. All rooms, then only those without a lock: pieces, coins (10 to 90 percent of the nights)" };
        var kinds = new Dictionary<(string, Good), int>();
        for (int players = 1; players <= 4; players++)
            for (int night = 1; night <= 6; night++)
            {
                var all = new List<int>();
                var free = new List<int>();
                int laid = 0, open = 0, empty = 0, most = 0;
                var tiers = new int[3];
                for (int seed = 1; seed <= Seeds; seed++)
                {
                    var deal = LootSpawn.Deal(new System.Random(seed * 7919), LootSpawn.Pieces(names.Count), names, places, _ => false);
                    all.Add(deal.Sum(l => Goods.Of(l.what).Coins));
                    var near = deal.Where(l => !locked.Contains(l.place.Room)).ToArray();
                    free.Add(near.Sum(l => Goods.Of(l.what).Coins));
                    (laid, open) = (laid + deal.Count, open + near.Length);
                    int[] counts = names.Keys.Select(r => deal.Count(l => l.place.Room == r)).ToArray();
                    (empty, most) = (empty + counts.Count(c => c == 0), Mathf.Max(most, counts.Max()));
                    foreach (var (place, what) in deal)
                    {
                        tiers[Goods.IsRare(what) ? 2 : Goods.Of(what).Coins >= 6 ? 1 : 0]++;
                        kinds[(names[place.Room], what)] = kinds.GetValueOrDefault((names[place.Room], what)) + 1;
                    }
                }
                all.Sort();
                free.Sort();
                string Coins(List<int> of) => $"{of.Average():0} ({of[Seeds / 10]} to {of[Seeds * 9 / 10]})";
                said.Add($"{players} players, night {night}: {laid / (float)Seeds:0.0} pieces {Coins(all)} | {open / (float)Seeds:0.0} pieces {Coins(free)} | {empty / (float)Seeds:0.0} rooms empty, most {most}, {string.Join("/", tiers.Select(t => $"{100f * t / laid:0}"))} percent");
            }
        foreach (string room in LootSpawn.Rooms.Keys) said.Add($"{room}: {string.Join(", ", LootSpawn.Rooms[room].Select(g => $"{Goods.Of(g).Name} {100f * kinds.GetValueOrDefault((room, g)) / (Seeds * 24):0}"))}");
        return string.Join("\n", said);
    }
}
