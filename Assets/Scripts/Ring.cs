// The order of the castle, without anything of Unity. Rooms are 1 to 12 (I to XII), 0 is the great hall.
// Seen from above the ring lies around the hall like a clock with XII below the great clock and VI at the front door.
// It turns one place an hour. Only the dining hall stands still: it is always behind the big doors on the right of the great hall, and the ring goes past it.
// Who stands in a room or corridor turns along with it: its neighbours never change, only where its hall door leads.
public class Ring
{
    public const int Rooms = 12, Hall = 0, Stone = -1, Dining = 12, Evening = 18, Midnight = 24;

    public enum HallDoor { Left, Right, UpperLeft, UpperRight }

    // Each door opens to the place it really faces, except the one on the right.
    static readonly int[] places = { 9, 3, 11, 12 };

    readonly bool[] hasHallDoor;

    // The hour the castle stands at. Runs behind the clock when somebody keeps a hall door from changing.
    public int Hour { get; private set; }

    // For every room, I first, whether it has a port to the hall.
    public Ring(bool[] hasHallDoor, int hour = Evening) => (this.hasHallDoor, Hour) = (hasHallDoor, hour);

    static int Wrap(int n) => ((n - 1) % Rooms + Rooms) % Rooms + 1;

    public static int Previous(int room) => Wrap(room - 1);
    public static int Next(int room) => Wrap(room + 1);

    public int PlaceOf(int room) => Wrap(room + Hour);

    // A corridor without a hall port leaves stone behind the door.
    public int Behind(HallDoor door)
    {
        if (door == HallDoor.Right) return Dining;
        int room = Wrap(places[(int)door] - Hour);
        return room != Dining && hasHallDoor[room - 1] ? room : Stone;
    }

    // Where the hall door of a room leads: back through the same door, or to stone when none faces it.
    public bool LeadsToHall(int room, out HallDoor door)
    {
        for (door = HallDoor.Left; door <= HallDoor.UpperRight; door++)
            if (Behind(door) == room) return true;
        return false;
    }

    // Only while all hall doors are shut, out of sight and free. One place at a time.
    public void Turn()
    {
        if (Hour < Midnight) Hour++;
    }
}
