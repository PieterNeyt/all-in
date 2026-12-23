using System;

// How a room of the castle looks to the two on the plan of the host.
public enum RoomLook { Unseen, Open, Done, Empty, Friends, Dining }

// What the castle tells about itself: which rooms are done, why a door stays shut, what just changed. No scene, so it can be tried without Unity.
public static class GuideRules
{
    static readonly string[] Names =
    {
        "The great hall", "Your bedroom", "The arched corridor", "The library", "The shrinking corridor", "The bath house", "The chair room", "The bent corridor",
        "The clock room", "The portrait gallery", "Your friends", "The entrance corridor", "The dining hall",
    };
    static readonly string[] Shorts = { "Great hall", "Bedroom", "Arches", "Library", "Shrinking", "Bath house", "Chairs", "Bend", "Clocks", "Portraits", "Friends", "Entrance", "Dining hall" };
    static readonly string[] Numbers = { "no", "one", "two", "three" };
    static readonly string[] Hours = { "Six", "Seven", "Eight", "Nine", "Ten" };

    // On the plan. Nobody writes a name on a room that nobody has seen.
    public static string OnPlan(int room, RoomLook look) => look == RoomLook.Unseen ? "" : Shorts[room];

    static bool Has(int bits, int room) => (bits >> room & 1) == 1;

    // Games: a bit for every room where something can be done.
    public static RoomLook LookOf(CastleState state, int games, int room) =>
        room == CastleRules.Friends ? RoomLook.Friends
        : room == Ring.Dining ? RoomLook.Dining
        : Has(state.Solved, room) ? RoomLook.Done
        : !Has(state.Visited, room) ? RoomLook.Unseen
        : Has(games, room) ? RoomLook.Open : RoomLook.Empty;

    // A ribbon hangs on every door with a finished room behind it.
    public static bool HasRibbon(CastleState state, int room, int port)
    {
        int behind = CastleRules.Behind(room, port, state.Hour, out _);
        return behind != Ring.Stone && Has(state.Solved, behind);
    }

    public static int Missing(CastleState state) => Math.Max(0, state.Needed - CastleRules.Lit(state));

    // What is known about a door somebody looks at. Apart: the two stand on different sides of the door that is open.
    public static string SignOf(CastleState state, int games, int room, int port, bool areApart)
    {
        if (state.Port >= 0)
        {
            bool isThat = room == state.Room && port == state.Port || room == state.Behind && port == state.BehindPort;
            if (isThat) return areApart ? "It waits until you are both on the same side." : "";
            return areApart ? "One door at a time. Your friend is on the other side of the open one." : "One door at a time. The open one has to shut first.";
        }
        int behind = CastleRules.Behind(room, port, state.Hour, out _);
        // The first one is a surprise.
        if (behind == Ring.Stone) return state.NooksMet == 0 || room == Ring.Dining ? "" : "The great hall, at another hour. Now it is a wall.";
        if (behind == Ring.Hall) return "The great hall. The big red doors are there.";
        switch (LookOf(state, games, behind))
        {
            case RoomLook.Friends: return "Your friends are in there. The host has the key.";
            case RoomLook.Dining: return Dinner(state);
            case RoomLook.Unseen: return "You have not been in here yet.";
            case RoomLook.Done: return $"{Names[behind]}. Done.";
            case RoomLook.Open: return $"{Names[behind]}. Not done yet.";
            default: return $"{Names[behind]}. Nothing to do there.";
        }
    }

    static string Dinner(CastleState state)
    {
        int missing = Missing(state);
        return state.Struck >= Ring.Midnight ? "The dining hall. Dinner is served."
            : missing == 0 ? "The dining hall opens at twelve. Wait here together: the clock hurries."
            : $"The dining hall opens at twelve. The table needs {Numbers[missing]} more {(missing == 1 ? "candle" : "candles")}.";
    }

    public static string Solved(CastleState state, int room, bool wasSet)
    {
        int missing = Missing(state);
        return $"{Names[room]} is done. " + (wasSet ? "The table was set already. The host is touched."
            : missing > 0 ? $"A candle burns above every door. {(missing == 1 ? "One" : "Two")} more and the table is set."
            : "That was the last candle. The table is set: follow the flames that lean, to the big red doors.");
    }

    public static string Struck(int hour, bool isFirst, string planKey) =>
        hour >= Ring.Midnight ? "Midnight. Dinner is served, behind the big red doors in the great hall."
        : hour == Ring.Midnight - 1 ? "Eleven. One hour until dinner."
        : isFirst ? $"The clock struck and the rooms have moved. So has the plan: {planKey}."
        : $"{Hours[hour - Ring.Evening]}. The rooms have moved again.";

    // For the first time in a room.
    public static string Entered(int games, int room) =>
        room == Ring.Hall ? "The great hall. Dinner is behind the big red doors. The other ways change every hour."
        : $"{Names[room]}. " + (Has(games, room) ? "Something is not right in here." : "Nothing to do here. Enjoy it.");

    // When nothing has happened for a while.
    public static string Reminder(CastleState state, int games, string focusKey, string planKey) =>
        Missing(state) == 0 ? "The table is set. Wait at the big red doors in the great hall, both of you."
        : LookOf(state, games, state.Room) == RoomLook.Open ? $"Something is still not right in here. Hold {focusKey} and look around."
        : $"Nothing left to do in here. Try another door. {planKey} shows the plan.";

    // The paper that is there when the evening begins.
    public static string Letter(int needed) =>
        "Dear guests,\n\n"
        + "The dining hall is behind the big red doors, on the right of the great hall. It opens at twelve.\n\n"
        + $"In most of my rooms something is not right. Put one right and a candle lights itself above every door. With {Numbers[needed]} the table is set, and the clock hurries for whoever waits at the red doors.\n\n"
        + "When the clock strikes, the rooms move. It is nothing personal. The plan moves along.\n\n"
        + "A ribbon on a door means you are done behind it.\n\n"
        + "Come together. I have seen to that.\n\n"
        + "Your host";
}
