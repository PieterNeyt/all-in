using System;
using System.Collections.Generic;
using System.Linq;

// What lies where in one night. Without the scene, so it can be tried without Unity.
public static class LootSpawn
{
    public const int Opens = 3, PiecesPerRare = 4;

    // By the name of the room: how many pieces a night, and which.
    public static readonly Dictionary<string, (int count, Good[] kinds)> Rooms = new Dictionary<string, (int, Good[])>
    {
        ["Arched corridor"] = (9, new[] { Good.PocketWatch, Good.Receiver, Good.RoomKeys, Good.Suitcase, Good.Helmet, Good.Coffin }),
        ["Portrait gallery"] = (10, new[] { Good.PocketWatch, Good.MusicBox, Good.GoldFrame, Good.GoldClock, Good.Bust, Good.Mask }),
        ["Chair room"] = (10, new[] { Good.PocketWatch, Good.Doll, Good.GoldChair, Good.Suitcase, Good.MusicBox, Good.Egg }),
        ["BathHouse"] = (10, new[] { Good.PocketWatch, Good.Dentures, Good.Basin, Good.Skeleton, Good.Doll, Good.Coffin }),
        ["Library"] = (11, new[] { Good.PocketWatch, Good.Crow, Good.Candlestick, Good.EyeJar, Good.GoldClock, Good.Egg, Good.Mask }),
        ["Crypt"] = (10, new[] { Good.PocketWatch, Good.Dentures, Good.MusicBox, Good.EyeJar, Good.GoldFrame, Good.Skeleton, Good.Bust, Good.GoldClock }),
        ["Drug room"] = (9, new[] { Good.PocketWatch, Good.Dentures, Good.Basin, Good.EyeJar, Good.Candlestick, Good.Skeleton, Good.GoldClock, Good.Egg }),
        ["Clock room"] = (10, new[] { Good.PocketWatch, Good.Dentures, Good.MusicBox, Good.Crow, Good.Candlestick, Good.EyeJar, Good.Bust, Good.GoldClock }),
        ["Shrinking corridor"] = (9, new[] { Good.PocketWatch, Good.RoomKeys, Good.Receiver, Good.Doll, Good.Suitcase, Good.GoldFrame, Good.GoldChair }),
        // Behind the last lock: the richest of all, about twice what any other room is worth.
        ["Dining hall"] = (16, new[] { Good.Cutlery, Good.Teapot, Good.Candlestick, Good.Helmet, Good.Bust, Good.EyeJar, Good.GoldFrame, Good.Heart }),
    };

    // First the places, at least three and at least a third of them in sight, then for each something that fits. Gives the number of the place and what lies there.
    public static List<(int place, Good what)> Fill(Random chance, int count, Good[] kinds, IReadOnlyList<(int number, StashKind kind, Size most)> places)
    {
        var left = places.ToList();
        var chosen = new List<(int number, StashKind kind, Size most)>();
        void Choose(int some, Func<(int number, StashKind kind, Size most), bool> isRight)
        {
            for (; some > 0; some--)
            {
                var right = left.Where(isRight).ToList();
                if (right.Count == 0) throw new InvalidOperationException("Too few places for the loot.");
                var place = right[chance.Next(right.Count)];
                left.Remove(place);
                chosen.Insert(chance.Next(chosen.Count + 1), place);
            }
        }
        int opens = Math.Max(Opens, count / 3);
        Choose(opens, p => p.kind == StashKind.Open);
        Choose(count - opens, _ => true);

        var found = new List<(int, Good)>();
        int rare = 0;
        bool hasHeavy = false;
        foreach (var place in chosen)
        {
            Good[] fits = kinds.Where(k => Goods.Of(k).Size <= place.most && !(Goods.IsOdd(k) && found.Exists(f => f.Item2 == k)) && !(hasHeavy && Goods.Of(k).Size == Size.Large) && !(rare == count / PiecesPerRare && Goods.IsRare(k))).ToArray();
            Good what = fits[chance.Next(fits.Length)];
            if (Goods.IsRare(what)) rare++;
            hasHeavy |= Goods.Of(what).Size == Size.Large;
            found.Add((place.number, what));
        }
        return found;
    }
}
