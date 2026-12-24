// Fills the six rooms with the places of the plan, thousands of nights, and tells what they are worth. Spawn <MASTERPLAN.md> [Room+Good,Good ...] adds kinds for a try.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

public enum StashKind : byte { Open, Inside, Below, Behind }

static class Spawn
{
    const int Nights = 40000;

    static void Main(string[] a)
    {
        var titles = new Dictionary<string, string> { ["Arched corridor"] = "Arched corridor", ["Portrait gallery"] = "Portrait gallery", ["Chair room"] = "Chair room", ["Library"] = "Library", ["Bath house"] = "BathHouse", ["Dining hall"] = "Dining hall" };
        var places = titles.Values.ToDictionary(t => t, _ => new List<(int, StashKind, Size)>());
        string room = null;
        foreach (string line in File.ReadLines(a[0]))
        {
            if (line.StartsWith("# ")) room = titles.FirstOrDefault(t => line.StartsWith("# " + t.Key)).Value;
            Match m = Regex.Match(line, @"^\| (\d\d) \|.*\| (open|in|onder|achter) \| ([KMG]) \|$");
            if (m.Success && room != null) places[room].Add((int.Parse(m.Groups[1].Value), m.Groups[2].Value switch { "open" => StashKind.Open, "in" => StashKind.Inside, "onder" => StashKind.Below, _ => StashKind.Behind }, m.Groups[3].Value switch { "K" => Size.Small, "M" => Size.Medium, _ => Size.Large }));
        }
        var more = a.Skip(1).Select(x => x.Split('+')).ToDictionary(x => x[0], x => x[1].Split(',').Select(g => Enum.Parse<Good>(g)));
        foreach (var r in LootSpawn.Rooms)
        {
            Good[] kinds = more.TryGetValue(r.Key, out var extra) ? r.Value.kinds.Concat(extra).ToArray() : r.Value.kinds;
            double coins = 0, kindsSeen = 0, same = 0, heavies = 0;
            int least = int.MaxValue, most = 0;
            for (int n = 0; n < Nights; n++)
            {
                var found = LootSpawn.Fill(new Random(n), r.Value.count, kinds, places[r.Key]);
                int worth = found.Sum(f => Goods.Of(f.what).Coins), heavy = found.Count(f => Goods.Of(f.what).Size == Size.Large), rare = found.Count(f => Goods.IsRare(f.what));
                if (found.Count != r.Value.count || heavy > 1 || rare * 4 > found.Count || found.Select(f => f.place).Distinct().Count() != found.Count || found.Count(f => places[r.Key].First(p => p.Item1 == f.place).Item2 == StashKind.Open) < 3 || found.Any(f => Goods.Of(f.what).Size > places[r.Key].First(p => p.Item1 == f.place).Item3)) throw new Exception("A rule is broken in " + r.Key);
                (coins, kindsSeen, heavies, least, most) = (coins + worth, kindsSeen + found.Select(f => f.what).Distinct().Count(), heavies + heavy, Math.Min(least, worth), Math.Max(most, worth));
                same += found.GroupBy(f => f.what).Max(g => g.Count()) >= 5 ? 1 : 0;
            }
            Console.WriteLine($"{r.Key,-17} {places[r.Key].Count} places, {kinds.Length} kinds, {r.Value.count} pieces: {coins / Nights:0.0} coins ({least} to {most}), {kindsSeen / Nights:0.0} kinds a night, 5 or more the same {same / Nights:0%}, heavy {heavies / Nights:0%}");
        }
    }
}
