using System;

// The puzzle of a room sits on the room itself or on something in it. The castle counts what is done, on the computer that decides.
public interface IRoomPuzzle
{
    // Stays true. Also right on the computer that joined later.
    bool IsDone { get; }
    // How it is now, in words, for when the night is continued. Put back before its Start.
    string Kept { get; set; }
}

// What a puzzle may know about the walk through the castle, on both computers.
public static class RoomLinks
{
    // The room both players are in. Empty until the walk has begun.
    public static Room Here { get; private set; }
    public static event Action<Room> Entered;

    public static void Enter(Room room)
    {
        if (room == Here) return;
        Here = room;
        if (room != null) Entered?.Invoke(room);
    }
}
