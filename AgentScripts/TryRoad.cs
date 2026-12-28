using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;
using Object = UnityEngine.Object;

// The road of the last day for thousands of seeds, in the open scene Night and without playing: does it always come to an end, are all rooms on it, and does nothing stand in anything.
//   unity command --project-path . script run --file AgentScripts/TryRoad.cs --entry TryRoad.Run --args "[5000]"
public static class TryRoad
{
    public static string Run(int seeds)
    {
        var house = Object.FindAnyObjectByType<House>();
        Room[] rooms = house.Rooms;
        RoomSpot[][] ports = Enumerable.Range(0, rooms.Length).Select(i => rooms[i] == null ? null : Enumerable.Range(0, NightRing.Ports(i)).Select(port =>
        {
            Transform at = rooms[i].At(NightRing.PortName(i, port));
            return new RoomSpot(i, rooms[i].transform.InverseTransformPoint(at.position), Mathf.Repeat(at.eulerAngles.y - rooms[i].transform.eulerAngles.y, 360f));
        }).ToArray()).ToArray();
        var plan = new HousePlan(ports, Array.ConvertAll(rooms, r => r == null ? default : r.Bounds));
        bool[] all = Array.ConvertAll(rooms, r => r != null);
        var lengths = new int[NightRing.Most + 2];
        var different = new HashSet<string>();
        var first = new int[NightRing.Most];
        var before = new int[NightRing.Most];
        double took = 0, worst = 0;
        var bad = new List<string>();
        for (uint seed = 1; seed <= seeds; seed++)
        {
            var watch = System.Diagnostics.Stopwatch.StartNew();
            int[] order = NightRoad.Deal(seed * 7919u, all, NightRooms.Free, plan.FitsFar);
            double ms = watch.Elapsed.TotalMilliseconds;
            (took, worst) = (took + ms, Math.Max(worst, ms));
            List<int> road = NightRoad.RoomsOf(order);
            void Must(bool isRight, string what) { if (!isRight) bad.Add($"seed {seed}, {string.Join(" ", road)}: {what}"); }
            Must(road.Count > 2 && road[0] == NightRing.Bedroom && road[1] == NightRing.Hall && road[^1] == NightRing.Mirror, "does not go from the bedroom to the mirror");
            Must(road.Count == NightRoad.Long + 3, "not as long as it has to be");
            Must(NightRing.Behind(order, NightRing.Hall, NightRing.Right, out _) == NightRing.Dining, "no dining hall behind the red doors");
            Must(road.Distinct().Count() == road.Count, "a room twice");
            Must(!road.Contains(NightRing.Throne) || NightRing.Behind(order, NightRing.Throne, NightRing.ToHall, out _) == road[road.IndexOf(NightRing.Throne) - 1], "not over the carpet into the throne room");
            Must(order.Length == road.Count - 1, $"{order.Length} doorways for {road.Count} rooms");
            for (int i = 0; i < road.Count; i++)
            {
                int[] behind = Enumerable.Range(0, NightRing.Ports(road[i])).Select(port => NightRing.Behind(order, road[i], port, out _)).Where(b => b != NightRing.Stone && road.Contains(b)).ToArray();
                int[] wanted = new[] { i - 1, i + 1 }.Where(k => k >= 0 && k < road.Count).Select(k => road[k]).ToArray();
                Must(behind.OrderBy(b => b).SequenceEqual(wanted.OrderBy(b => b)), $"room {road[i]} leads to {string.Join(" ", behind)}");
                Must(plan.FitsFar(order, road[i]), $"rooms stand in each other around {road[i]}");
            }
            lengths[road.Count]++;
            first[road[2]]++;
            before[road[^2]]++;
            different.Add(string.Join(" ", order));
        }
        var told = new StringBuilder($"{seeds} seeds, {different.Count} different roads, {took / seeds:0.0} ms each, worst {worst:0} ms, {bad.Count} wrong\n");
        told.AppendLine("rooms from bedroom to mirror: " + string.Join(", ", lengths.Select((count, i) => (count, i)).Where(l => l.count > 0).Select(l => $"{l.i}: {l.count}")));
        told.AppendLine("first room: " + string.Join(", ", first.Select((count, i) => $"{i}: {count}")));
        told.AppendLine("last before the mirror: " + string.Join(", ", before.Select((count, i) => $"{i}: {count}")));
        foreach (string one in bad.Take(8)) told.AppendLine(one);
        return told.ToString();
    }
}
