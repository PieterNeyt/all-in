
// How a room of the castle looks to the two on the plan of the host.
public enum RoomLook { Unseen, Seen, Friends, Dining }

// What the castle tells about itself: what is behind a door, why it stays shut, what just changed. No scene, so it can be tried without Unity.
public static class GuideRules
{
    static readonly string[] Names =
    {
        "The great hall", "Your bedroom", "The arched corridor", "The library", "The shrinking corridor", "The bath house", "", "",
        "The clock room", "The portrait gallery", "Your friends", "The entrance corridor", "The dining hall",
    };
    static readonly string[] Shorts = { "Great hall", "Bedroom", "Arches", "Library", "Shrinking", "Bath house", "", "", "Clocks", "Portraits", "Friends", "Entrance", "Dining hall" };

    // On the plan. Nobody writes a name on a room that nobody has seen.
    public static string OnPlan(int room, RoomLook look) => look == RoomLook.Unseen ? "" : Shorts[room];

    public static RoomLook LookOf(CastleState state, int room) =>
        room == Ring.Friends ? RoomLook.Friends
        : room == Ring.Dining ? RoomLook.Dining
        : (state.Visited >> room & 1) == 1 ? RoomLook.Seen : RoomLook.Unseen;

    // What is known about a door somebody looks at. Apart: the two stand on different sides of the door that is open.
    public static string SignOf(CastleState state, int room, int port, bool areApart)
    {
        // Another door only waits for a friend who is still behind the open one.
        if (areApart) return "It waits until you are both on the same side.";
        if (state.Port >= 0 && (room == state.Room && port == state.Port || room == state.Behind && port == state.BehindPort)) return "";
        int behind = CastleRules.Behind(room, port, state.Hour, out _);
        // The first one is a surprise.
        if (behind == Ring.Stone) return state.NooksMet == 0 || room == Ring.Dining ? "" : "The great hall, at another hour. Now it is a wall.";
        if (behind == Ring.Hall) return "The great hall. The big red doors are there.";
        switch (LookOf(state, behind))
        {
            case RoomLook.Friends: return "Your friends are in there. The host has the key.";
            case RoomLook.Dining: return CastleRules.IsServed(state) ? "The dining hall. Dinner is served." : "The dining hall. It opens at twelve.";
            case RoomLook.Unseen: return "You have not been in here yet.";
            default: return $"{Names[behind]}.";
        }
    }

    // Not every hour has news: "".
    public static string Struck(int hour, bool isFirst, string planKey) =>
        hour >= Ring.Midnight ? "Midnight. Dinner is served. Take the doors with the candles above them."
        : hour == Ring.Midnight - 1 ? "Eleven. One hour until dinner."
        : isFirst ? $"The clock struck and the rooms have moved. So has the plan: {planKey}."
        : "";

    public const string EnteredHall = "The great hall. Dinner is behind the big red doors. The other ways change every hour.";

    // The paper that is there when the evening begins.
    public const string Letter =
        "Dear guests,\n\n"
        + "Dinner is at twelve, behind the big red doors on the right of the great hall.\n\n"
        + "Until then, do look around. There is nothing you have to do.\n\n"
        + "When the clock strikes, the rooms move. It is nothing personal. The plan moves along.\n\n"
        + "At twelve candles burn above the doors to the table. Follow them.\n\n"
        + "Come together. I have seen to that.\n\n"
        + "Your host";
}
