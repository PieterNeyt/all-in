using System;

// The order of the castle, without anything of Unity. The rooms lie in a ring around the great hall and all turn one place an hour.
// Only the dining hall stands still: it is always behind the big doors on the right of the great hall, and the ring goes past it.
// Who stands in a room or corridor turns along with it: its neighbours never change, only where its hall door leads.
public static class Ring
{
    public const int Hall = 0, Stone = -1, Friends = 10, Dining = 12, Evening = 18, Midnight = 24;

    public enum HallDoor { Left, Right, UpperLeft, UpperRight }

    // Every room keeps its own number. 6 and 7, the chairs and the bent corridor, are not in the castle now.
    public static readonly int[] Order = { 1, 2, 3, 4, 5, 8, 9, Friends, 11 };

    // The place of the ring that each hall door opens to. Chosen so that the friends only come past the left one, at eleven.
    static readonly int[] places = { 3, -1, 5, 6 };

    // For the nights: see NightRing.
    public static int[] Deal(uint seed, int opened) => NightRing.Deal(seed, opened);

    static int Wrap(int place) => (place % Order.Length + Order.Length) % Order.Length;
    static int Beside(int room, int step) => Order[Wrap(Array.IndexOf(Order, room) + step)];

    public static int Previous(int room) => Beside(room, -1);
    public static int Next(int room) => Beside(room, 1);

    // Clockwise, from 0.
    public static int PlaceOf(int room, int hour) => Wrap(Array.IndexOf(Order, room) + hour);
    public static int PlaceOf(HallDoor door) => places[(int)door];

    public static int Behind(HallDoor door, int hour) => door == HallDoor.Right ? Dining : Order[Wrap(PlaceOf(door) - hour)];

    // Where the hall door of a room leads: back through the same door, or to stone when none faces it.
    public static bool LeadsToHall(int room, int hour, out HallDoor door)
    {
        for (door = HallDoor.Left; door <= HallDoor.UpperRight; door++)
            if (Behind(door, hour) == room) return true;
        return false;
    }

}
