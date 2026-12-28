using System;

// What a room is in the web of the night. End: one way in and out. Always: there every night. Alone: at most one of its kind a night. Fixed: never dealt, it has a place of its own.
// LowDoor: a small door with something enormous behind it.
// Strange: a corridor or a room that cannot be. The maid never comes there and the demon only for whoever stays too long, only the upside room has tasks, and there is always another way. Slim: too narrow to hang somebody.
// Corridor: both its ends can lead back to the hall. Deep, Tower, Vast, Narrow and Warm: what it feels like, so that neighbours differ and some doors are impossible.
[Flags]
public enum RoomIs { None = 0, Fixed = 1, End = 2, Always = 4, Alone = 8, Corridor = 16, Deep = 32, Tower = 64, Vast = 128, Narrow = 256, Warm = 512, Locked = 1024, LowDoor = 2048, Strange = 4096, Slim = 8192 }

public class NightRoom
{
    // Of the room and of its prefab. Saves go by it, so it never changes.
    public readonly string Name;
    public readonly int Ports;
    public readonly RoomIs Is;
    // The doors at the top of a stair and those at the foot of one, a bit for each.
    public readonly int Up, Down;
    // The only door it has until somebody has been inside, see NightState.Known; -1 when any will do.
    public readonly int First;
    public NightRoom(string name, int ports, RoomIs what, int up = 0, int down = 0, int first = -1) => (Name, Ports, Is, Up, Down, First) = (name, ports, what, up, down, first);
    public bool Has(RoomIs what) => (Is & what) != 0;
}

// Every room of the nights, by number. A new room is one line at the end, and the only limit is NightRing.Numbers.
public static class NightRooms
{
    public static NightRoom[] All { get; private set; } =
    {
        new NightRoom("Hall", 7, RoomIs.Fixed | RoomIs.Vast | RoomIs.Warm, up: 1 << NightRing.UpperLeft | 1 << NightRing.UpperRight | 1 << NightRing.FrontLeft),
        new NightRoom("Bedroom", 3, RoomIs.Fixed),
        new NightRoom("Arched corridor", 3, RoomIs.Corridor),
        new NightRoom("Library", 3, RoomIs.Locked | RoomIs.Vast | RoomIs.Warm),
        new NightRoom("Shrinking corridor", 3, RoomIs.Narrow | RoomIs.Warm),
        new NightRoom("BathHouse", 3, RoomIs.Locked),
        new NightRoom("Chair room", 3, RoomIs.None),
        new NightRoom("Mirrored bedroom", 3, RoomIs.Fixed),
        new NightRoom("Clock room", 3, RoomIs.Tower),
        new NightRoom("Portrait gallery", 3, RoomIs.Warm),
        new NightRoom("Crypt", 2, RoomIs.Deep),
        new NightRoom("Drug room", 3, RoomIs.Warm),
        new NightRoom("Dining hall", 3, RoomIs.Locked | RoomIs.Vast | RoomIs.Warm),
        new NightRoom("Witch room", 1, RoomIs.Fixed | RoomIs.Deep),
        // Over the red carpet, straight at the throne.
        new NightRoom("Throne room", 3, RoomIs.Locked | RoomIs.Vast, first: NightRing.ToHall),
        new NightRoom("Glutton room", 1, RoomIs.End | RoomIs.Always | RoomIs.Vast | RoomIs.LowDoor),
        new NightRoom("Gullet", 3, RoomIs.Alone | RoomIs.Strange | RoomIs.Warm),
        new NightRoom("Corkscrew", 3, RoomIs.Alone | RoomIs.Strange),
        new NightRoom("Cliff", 3, RoomIs.Alone | RoomIs.Strange),
        new NightRoom("Split stairs", 3, RoomIs.Narrow | RoomIs.Slim, up: 1 << NightRing.Next, down: 1 << NightRing.ToHall),
        new NightRoom("Laundry corridor", 3, RoomIs.Corridor | RoomIs.Slim),
        new NightRoom("Boot corridor", 3, RoomIs.Corridor | RoomIs.Warm | RoomIs.Slim),
        new NightRoom("Dungeon corridor", 3, RoomIs.Deep | RoomIs.Narrow | RoomIs.Slim),
        new NightRoom("Breathing corridor", 3, RoomIs.Warm | RoomIs.Slim),
        new NightRoom("Mirror corridor", 3, RoomIs.Slim),
        new NightRoom("Bent corridor", 3, RoomIs.None),
        new NightRoom("Entrance corridor", 3, RoomIs.Corridor | RoomIs.Warm),
        new NightRoom("Orangery", 3, RoomIs.Vast),
        new NightRoom("Jester theatre", 3, RoomIs.Vast | RoomIs.Warm),
        new NightRoom("TortureRoom", 3, RoomIs.Deep),
        new NightRoom("Cellar", 2, RoomIs.Deep),
        new NightRoom("Kitchen", 3, RoomIs.Warm),
        new NightRoom("Ballroom", 3, RoomIs.Vast),
        new NightRoom("Wedding hall", 1, RoomIs.End | RoomIs.Vast | RoomIs.Warm),
        new NightRoom("Armoury", 3, RoomIs.Deep),
        new NightRoom("Upside room", 3, RoomIs.Alone | RoomIs.Strange | RoomIs.Warm),
        new NightRoom("Gambling room", 3, RoomIs.Warm),
    };

    // For trials with made-up rooms, before the scene is loaded.
    public static void Try(NightRoom[] rooms) => All = rooms;

    public static int NumberOf(string name)
    {
        int number = Array.FindIndex(All, r => r.Name == name);
        return number >= 0 ? number : throw new ArgumentException($"There is no room {name} in NightRooms.");
    }

    public static bool Has(string name) => Array.Exists(All, r => r.Name == name);

    // Those that have no lock.
    public static bool[] Free => Array.ConvertAll(All, r => !r.Has(RoomIs.Locked | RoomIs.Fixed));
    public static bool[] Every => Array.ConvertAll(All, _ => true);
    public static string[] NamesOf(bool[] rooms) => Array.ConvertAll(Array.FindAll(All, r => rooms[NumberOf(r.Name)]), r => r.Name);
    public static bool[] Of(string[] names)
    {
        var rooms = new bool[All.Length];
        foreach (string name in names) if (Has(name)) rooms[NumberOf(name)] = true;
        return rooms;
    }
}
