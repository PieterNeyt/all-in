using System;
using System.Collections.Generic;
using System.Linq;

// To which hook or cross the minion takes somebody, apart from the scene.
public static class HookRules
{
    // In doors on the way there; how often after each other the same kind; and how often of ten it is a cross.
    const int Far = 2, SameKind = 2, Crosses = 4;

    // Row is how many crosses he had after each other, or below 0 how many hooks.
    public static bool WantsCross(int row, int chance) => row <= -SameKind || row < SameKind && chance % 10 < Crosses;
    public static int Next(int row, bool isCross) => isCross ? Math.Max(0, row) + 1 : Math.Min(0, row) - 1;

    // Rooms and crosses: of every place the room it is in, and whether it is a cross. Never where he was caught, never in the great hall beside the bedroom, never down in the cellar where he does not come, and never behind a lock.
    public static int Pick(int[] order, bool[] opened, int from, int[] rooms, bool[] crosses, bool wantsCross, Func<int, bool> isTaken, int chance)
    {
        List<int> places = PlacesOf(order, opened, from, rooms, place => crosses[place] == wantsCross && !isTaken(place));
        // Not every room has a wall for a cross.
        if (places.Count == 0) places = PlacesOf(order, opened, from, rooms, place => !isTaken(place));
        if (places.Count == 0) throw new InvalidOperationException($"No hook to go to from room {from}.");
        var random = new Random(chance);
        int[] choice = places.Select(place => rooms[place]).Distinct().ToArray();
        int room = choice[random.Next(choice.Length)];
        places.RemoveAll(place => rooms[place] != room);
        return places[random.Next(places.Count)];
    }

    // All that are far enough, or else those that are near.
    static List<int> PlacesOf(int[] order, bool[] opened, int from, int[] rooms, Predicate<int> isRight)
    {
        var (far, near) = (new List<int>(), new List<int>());
        for (int place = 0; place < rooms.Length; place++)
        {
            int room = rooms[place];
            if (room == from || room == NightRing.Hall || room == NightRing.Bedroom || room == NightRing.Ritual || !isRight(place)) continue;
            int doors = NightRing.Way(order, opened, from, room).Count;
            if (doors > 0) (doors >= Far ? far : near).Add(place);
        }
        return far.Count > 0 ? far : near;
    }
}
