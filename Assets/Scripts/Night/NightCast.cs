using System;
using System.Collections.Generic;
using System.Linq;

// Which rooms are in the castle on a night, without anything of Unity. It grows every night until it is full, and from then on some go and others come: who was away longest comes first, who was there longest goes first.
public static class NightCast
{
    // Rooms and corridors on the first night, how many more every night, when it is full, and how many change after that.
    public const int Begins = 12, Grows = 4, Full = 24, Changes = 6;
    // Rooms with one way in and out, and those of which there may be only one.
    public const int Ends = 3, Alone = 1;

    public static bool IsEnd(bool[] opened, int room) => NightRooms.All[room].Has(RoomIs.End) || !NightRing.IsOpened(opened, room);

    // Since: by room, the night from which it was there every night, below 0 the one from which it was away, 0 when it never was there; as it was before this night.
    // Exists: the rooms there are. Stays: something lies there that may not go away; that counts more than any number.
    public static bool[] Deal(uint seed, int number, bool[] exists, bool[] opened, bool[] stays, int[] since)
    {
        uint chance = seed;
        var cast = new bool[NightRing.Most];
        List<int> all = Enumerable.Range(0, NightRing.Most).Where(room => exists[room] && !NightRooms.All[room].Has(RoomIs.Fixed)).ToList();
        bool IsSure(int room) => stays[room] || NightRooms.All[room].Has(RoomIs.Always);
        List<int> ends = all.FindAll(room => IsEnd(opened, room)), alone = all.FindAll(room => !IsEnd(opened, room) && NightRooms.All[room].Has(RoomIs.Alone)), others = all.Except(ends).Except(alone).ToList();
        int places = Math.Min(Full, Begins + Grows * (number - 1));
        places -= Choose(ref chance, ends, Ends, 1) + Choose(ref chance, alone, Alone, 1);
        // Corridors with two doors use up as many as they bring: at most half, or the ends find no door.
        List<int> narrow = others.FindAll(room => NightRing.Ports(room) < 3), wide = others.Except(narrow).ToList();
        places -= Choose(ref chance, narrow, Math.Max(places / 2, places - wide.Count), (Changes - 1) / 2);
        Choose(ref chance, wide, places, Changes / 2);
        return cast;

        // Gives how many there are now.
        int Choose(ref uint left, List<int> from, int most, int changes)
        {
            Shuffle(ref left, from);
            List<int> sure = from.FindAll(IsSure), here = from.Where(room => !IsSure(room) && since[room] > 0).OrderBy(room => since[room]).ToList(), away = from.Where(room => !IsSure(room) && since[room] <= 0).OrderBy(room => since[room] == 0 ? int.MinValue : -since[room]).ToList();
            int free = Math.Max(0, most - sure.Count);
            // As many go as have to make room for those that wait.
            int go = Math.Max(here.Count - free, Math.Min(Math.Min(changes, away.Count) - (free - here.Count), here.Count));
            if (go > 0) here.RemoveRange(0, go);
            foreach (int room in sure.Concat(here).Concat(away.Take(free - here.Count))) cast[room] = true;
            return Math.Max(sure.Count, sure.Count + here.Count + Math.Min(away.Count, free - here.Count));
        }
    }

    // After the night with this number was dealt.
    public static int[] Remember(int[] since, int number, bool[] cast)
    {
        var next = new int[NightRing.Most];
        for (int room = 0; room < next.Length; room++)
        {
            int before = since[room];
            next[room] = cast[room] ? before > 0 ? before : number : before > 0 ? -number : before;
        }
        return next;
    }

    // Came into the castle tonight. On the first night everything is new, so nothing is.
    public static bool IsNew(int[] since, int number, int room) => number > 1 && since[room] == number;

    static void Shuffle(ref uint chance, List<int> rooms)
    {
        rooms.Sort();
        for (int i = rooms.Count - 1; i > 0; i--)
        {
            int other = NightWeb.Roll(ref chance, i + 1);
            (rooms[i], rooms[other]) = (rooms[other], rooms[i]);
        }
    }
}
