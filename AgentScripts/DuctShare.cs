using System;
using System.Linq;
using UnityEngine;

// How often every kind of secret entrance is there over the nights of the real rules with the entrances of the open Night scene, and how many ends lie in a room that is locked or not there: has to be 0.
//   unity command --project-path . script run --file AgentScripts/DuctShare.cs --entry DuctShare.Of --args '[200]'
public static class DuctShare
{
    public static string Of(int nights)
    {
        DuctEnd[] ends = UnityEngine.Object.FindFirstObjectByType<Ducts>().Ends;
        House house = UnityEngine.Object.FindFirstObjectByType<House>();
        bool[] exists = Enumerable.Range(0, NightRing.Most).Select(i => i < house.Rooms.Length && house.Rooms[i] != null).ToArray(), all = Enumerable.Repeat(true, NightRing.Most).ToArray();
        string said = "";
        foreach ((string name, bool[] opened) in new[] { ("everything open", all), ("the throne room not entered yet", NightRing.Without(all, NightRing.Throne)), ("the locked rooms still shut", NightRooms.Free) })
        {
            var there = new int[Enum.GetValues(typeof(DuctKind)).Length];
            int ways = 0, none = 0, wrong = 0;
            for (uint night = 1; night <= nights; night++)
            {
                uint seed = night * 1000003u;
                int number = 2 + (int)night % 8;
                bool[] cast = NightCast.Deal(seed, number, exists, opened, new bool[NightRing.Most], new int[NightRing.Most]);
                int[] order = NightWeb.Deal(seed, opened, cast, NightRing.HallDoors, new int[0], number, new int[0], (now, room) => true);
                int[] dealt = DuctRules.Deal(seed, order, opened, Array.ConvertAll(ends, e => e.Room), Array.ConvertAll(ends, e => e.Kind));
                ways += dealt.Length / 2;
                wrong += dealt.Count(e => !NightRing.IsOpened(opened, ends[e].Room) || !NightRing.IsThere(order, ends[e].Room));
                if (dealt.Length == 0) none++;
                foreach (DuctKind kind in dealt.Select(e => ends[e].Kind).Distinct()) there[(int)kind]++;
            }
            said += $"\n{name}: {ways / (float)nights:0.00} ways a night, {none} nights without, {wrong} ends in a locked or absent room; nights with " + string.Join(", ", there.Select((n, i) => $"{(DuctKind)i} {n}"));
        }
        return said;
    }
}
