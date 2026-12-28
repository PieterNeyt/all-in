using System;
using System.Collections.Generic;
using System.Linq;

// What lies where in one night. Without the scene, so it can be tried without Unity.
public static class LootSpawn
{
    public readonly struct Place
    {
        public readonly int Room, Number;
        public readonly Size Most;
        public readonly bool IsInSight;
        public Place(int room, int number, Size most, bool isInSight) => (Room, Number, Most, IsInSight) = (room, number, most, isInSight);
    }

    public const int PerRoom = 6;
    // In the middle of all rooms. No room is empty.
    const int Usual = 4, Least = 2;
    // In a hundred, by TierOf: common, less common and rare.
    static readonly int[] Chances = { 78, 18, 4 };
    const int UncommonFrom = 6;
    // More in a room that was not there the night before, so that they want to see it.
    const double NewMore = 0.5;

    // By the name of the room. The last ones of every row lie nowhere else.
    public static readonly Dictionary<string, Good[]> Rooms = new Dictionary<string, Good[]>
    {
        ["Library"] = new[] { Good.Crow, Good.Candlestick, Good.EyePen, Good.FingerInkpot, Good.Spectacles, Good.EyeBook },
        ["Portrait gallery"] = new[] { Good.Candlestick, Good.Paintbox, Good.HandMirror, Good.Bust, Good.Mask, Good.GoldFrame, Good.Portrait },
        ["Chair room"] = new[] { Good.Suitcase, Good.Doll, Good.Gavel, Good.GoldChair, Good.Wig },
        ["BathHouse"] = new[] { Good.Basin, Good.Dentures, Good.HairySoap, Good.Razor, Good.EyeJar, Good.Perfume },
        ["Clock room"] = new[] { Good.PocketWatch, Good.MusicBox, Good.Cogwheel, Good.GoldClock, Good.Hourglass },
        ["Crypt"] = new[] { Good.Candlestick, Good.Rat, Good.Urn, Good.RingFinger, Good.Skeleton, Good.Coffin, Good.GraveCrown },
        ["Drug room"] = new[] { Good.Dentures, Good.Mortar, Good.Toad, Good.Egg, Good.EyeJar, Good.RestlessBottle },
        ["Dining hall"] = new[] { Good.Cutlery, Good.Teapot, Good.Candlestick, Good.ServedHand, Good.Goblet },
        ["Throne room"] = new[] { Good.Helmet, Good.Medal, Good.Signet, Good.Bust, Good.GoldChair, Good.Sceptre },
        ["Arched corridor"] = new[] { Good.RoomKeys, Good.Receiver, Good.Doll, Good.HandMirror, Good.BabyShoe },
        ["Shrinking corridor"] = new[] { Good.RoomKeys, Good.Receiver, Good.Suitcase, Good.Doll, Good.HandMirror, Good.Cane },
        // Corridors: nothing heavy, and nothing that lies only there.
        ["Gullet"] = new[] { Good.Dentures, Good.Doll, Good.PocketWatch, Good.EyeJar },
        ["Corkscrew"] = new[] { Good.PocketWatch, Good.RoomKeys, Good.MusicBox, Good.Crow, Good.Candlestick },
        ["Cliff"] = new[] { Good.Receiver, Good.Suitcase, Good.Doll, Good.HandMirror, Good.GoldFrame },
        ["Split stairs"] = new[] { Good.RoomKeys, Good.Candlestick, Good.Helmet, Good.Suitcase, Good.Receiver },
        ["Laundry corridor"] = new[] { Good.Dentures, Good.Basin, Good.Suitcase, Good.Doll, Good.RoomKeys },
        ["Boot corridor"] = new[] { Good.RoomKeys, Good.Helmet, Good.Suitcase, Good.Receiver, Good.PocketWatch },
        ["Dungeon corridor"] = new[] { Good.Dentures, Good.PocketWatch, Good.Suitcase, Good.RoomKeys, Good.EyeJar },
        ["Breathing corridor"] = new[] { Good.MusicBox, Good.Doll, Good.Candlestick, Good.Crow },
        ["Mirror corridor"] = new[] { Good.Doll, Good.HandMirror, Good.MusicBox, Good.PocketWatch, Good.Candlestick },
        ["Bent corridor"] = new[] { Good.PocketWatch, Good.Receiver, Good.RoomKeys, Good.Suitcase, Good.GoldFrame },
        ["Entrance corridor"] = new[] { Good.Cutlery, Good.Teapot, Good.Candlestick, Good.Helmet, Good.Suitcase },
        ["Orangery"] = new[] { Good.Crow, Good.Toad, Good.Rat, Good.Basin, Good.Urn, Good.Lantern, Good.EyeJar, Good.Egg, Good.GoldOrange },
        ["Jester theatre"] = new[] { Good.Doll, Good.HandMirror, Good.Suitcase, Good.Spectacles, Good.Candlestick, Good.MusicBox, Good.Mask, Good.GoldFrame, Good.Collar },
        ["Ballroom"] = new[] { Good.PocketWatch, Good.Spectacles, Good.HandMirror, Good.Candlestick, Good.MusicBox, Good.Suitcase, Good.GoldFrame, Good.Mask, Good.Violin },
        ["Wedding hall"] = new[] { Good.Cutlery, Good.Candlestick, Good.MusicBox, Good.HandMirror, Good.Doll, Good.Suitcase, Good.Dentures, Good.PocketWatch, Good.GoldFrame },
        ["TortureRoom"] = new[] { Good.Dentures, Good.Thumbscrew, Good.Helmet, Good.Axe, Good.IronMask },
        ["Cellar"] = new[] { Good.RoomKeys, Good.Rat, Good.Candlestick, Good.Lantern, Good.Wine },
        ["Upside room"] = new[] { Good.Cutlery, Good.Goblet, Good.Spectacles, Good.PocketWatch, Good.HandMirror, Good.Teapot, Good.MusicBox, Good.Candlestick },
        ["Kitchen"] = new[] { Good.Cutlery, Good.Teapot, Good.Basin, Good.Mortar, Good.Egg, Good.Heart },
        ["Armoury"] = new[] { Good.Medal, Good.Signet, Good.Helmet, Good.Candlestick, Good.Urn, Good.Suitcase, Good.Goblet, Good.Bust },
        ["Gambling room"] = new[] { Good.PocketWatch, Good.Signet, Good.Goblet, Good.Wine, Good.Dentures, Good.Spectacles, Good.Suitcase, Good.Candlestick, Good.GoldFrame },
    };

    public static int Pieces(int rooms) => Usual * rooms;

    static int TierOf(Good good) => Goods.IsRare(good) ? 2 : Goods.Of(good).Coins >= UncommonFrom ? 1 : 0;

    // What a guest can have left behind in a room: not heavy and not rare.
    public static Good Lost(Random chance, string room)
    {
        Good[] light = Rooms[room].Where(g => Goods.Of(g).Size != Size.Large && !Goods.IsRare(g)).ToArray();
        return light[chance.Next(light.Length)];
    }

    // Lost has to lie in its room, and the full room gets as much as a room can have on top of the rest; -1 for none.
    public static List<(Place place, Good what)> Deal(Random chance, int pieces, IReadOnlyDictionary<int, string> names, IEnumerable<Place> places, Func<int, bool> isNew, int full = -1, (int room, Good what)? lost = null)
    {
        var free = places.ToList();
        var laid = new List<(Place place, Good what)>();
        // Not every room is as rich every night.
        var shares = names.Keys.OrderBy(r => r).ToDictionary(r => r, r => chance.NextDouble() * chance.NextDouble() + (isNew(r) ? NewMore : 0));

        bool Fits(int room, Good what)
        {
            var here = laid.Where(l => l.place.Room == room).ToArray();
            if (here.Length == PerRoom || !free.Exists(p => p.Room == room && p.Most >= Goods.Of(what).Size)) return false;
            if (Goods.Of(what).Size == Size.Large && here.Any(l => Goods.Of(l.what).Size == Size.Large)) return false;
            return TierOf(what) == 0 || !(Goods.IsRare(what) ? laid : here.ToList()).Exists(l => l.what == what);
        }

        void Lay(int room, Good what)
        {
            Place[] fits = free.Where(p => p.Room == room && p.Most >= Goods.Of(what).Size).ToArray();
            // What a room usually has can be seen without a search; only what a rich room has on top can be hidden.
            Place[] seen = laid.Count(l => l.place.Room == room) < Usual ? fits.Where(p => p.IsInSight).ToArray() : fits;
            if (seen.Length > 0) fits = seen;
            Place place = fits[chance.Next(fits.Length)];
            free.Remove(place);
            laid.Add((place, what));
        }

        void LayOne(IEnumerable<int> rooms)
        {
            var open = rooms.SelectMany(r => Rooms[names[r]].Where(g => Fits(r, g)).Select(g => (room: r, what: g))).ToArray();
            if (open.Length == 0) return;
            // Only out of what these rooms have: most corridors have nothing rare.
            int[] tiers = open.Select(o => TierOf(o.what)).Distinct().OrderBy(t => t).ToArray();
            int rolled = chance.Next(tiers.Sum(t => Chances[t])), one = 0;
            while ((rolled -= Chances[tiers[one]]) >= 0) one++;
            var fits = open.Where(o => TierOf(o.what) == tiers[one]).GroupBy(o => o.room).Select(g => (room: g.Key, kinds: g.Select(o => o.what).ToArray())).ToArray();
            double at = chance.NextDouble() * fits.Sum(r => shares[r.room]);
            int which = 0;
            while (which < fits.Length - 1 && (at -= shares[fits[which].room]) > 0) which++;
            Lay(fits[which].room, fits[which].kinds[chance.Next(fits[which].kinds.Length)]);
        }

        if (lost is (int, Good) one) Lay(one.room, one.what);
        foreach (int room in shares.Keys) for (int i = laid.Count(l => l.place.Room == room); i < Least; i++) LayOne(new[] { room });
        for (int i = laid.Count; i < pieces; i++) LayOne(shares.Keys);
        if (full >= 0) for (int i = laid.Count(l => l.place.Room == full); i < PerRoom; i++) LayOne(new[] { full });
        return laid;
    }
}
