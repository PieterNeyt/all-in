using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEngine;

// Whole games of the real NightCast, NightWeb, NightRing and HousePlan with the real sizes of the rooms: which rooms are there every night, how they hang together, and does every rule hold.
// Something is left lying in a room now and then, a lock is opened now and then: nothing of it may ever go away.
static class Webs
{
    const int Hall = NightRing.Hall;
    static readonly Dictionary<string, (Bounds size, RoomSpot[] ports)> real = new Dictionary<string, (Bounds, RoomSpot[])>();
    static readonly NightRoom[] now = NightRooms.All;

    // rooms.txt, games, nights a game.
    static void Main(string[] args)
    {
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        int games = int.Parse(args[1]), nights = int.Parse(args[2]);
        foreach (string line in File.ReadAllLines(args[0]).Where(l => l != ""))
        {
            string[] words = line.Split(' ');
            float[] n = words.Skip(1).Select(float.Parse).ToArray();
            int room = int.Parse(words[0]);
            real[now[room].Name] = (new Bounds(new Vector3(n[0], n[1], n[2]), new Vector3(n[3], n[4], n[5])), Enumerable.Range(0, (n.Length - 6) / 4).Select(i => new RoomSpot(room, new Vector3(n[6 + i * 4], n[7 + i * 4], n[8 + i * 4]), n[9 + i * 4])).ToArray());
        }
        Play("the rooms there are now", now, games, nights);
        Play("with everything of 0.9.9", now.Concat(Coming.Rooms).ToArray(), games, nights);
        Play("with 60 made-up rooms", now.Concat(MadeUp(60)).ToArray(), games, nights);
    }

    static IEnumerable<NightRoom> MadeUp(int count)
    {
        var chance = new System.Random(7);
        RoomIs One(params RoomIs[] from) => from[chance.Next(from.Length)];
        for (int i = 0; i < count; i++)
        {
            RoomIs feels = One(RoomIs.None, RoomIs.Warm) | One(RoomIs.None, RoomIs.None, RoomIs.Deep, RoomIs.Tower) | One(RoomIs.None, RoomIs.Vast, RoomIs.Narrow);
            int kind = i % 10;
            yield return kind == 0 ? new NightRoom($"End {i}", 1, RoomIs.End | feels) : kind < 4 ? new NightRoom($"Corridor {i}", 2, feels | One(RoomIs.None, RoomIs.Corridor)) : new NightRoom($"Room {i}", 3, feels, up: kind == 4 ? 1 << NightRing.Next : 0, down: kind == 4 ? 1 << NightRing.ToHall : 0);
        }
    }

    static RoomSpot[] PortsOf(int number, NightRoom room, System.Random chance, out Bounds size)
    {
        if (real.TryGetValue(room.Name, out var known))
        {
            size = known.size;
            return known.ports;
        }
        Vector3 half = room.Ports == 2 ? new Vector3(1.5f, 2f, 5f + chance.Next(4)) : new Vector3(4f + chance.Next(4), 2.5f + chance.Next(4), 4f + chance.Next(5));
        size = new Bounds(new Vector3(0f, half.y, 0f), 2f * half);
        RoomSpot At(float x, float y, float z, float turn) => new RoomSpot(number, new Vector3(x, y, z), turn);
        if (room.Ports == 1) return new[] { At(0f, 0f, -half.z, 180f) };
        if (room.Ports == 2) return new[] { At(0f, 0f, -half.z, 180f), At(0f, 0f, half.z, 0f) };
        return new[] { At(-half.x, 0f, 0f, -90f), At(half.x, 0f, 0f, 90f), At(0f, 0f, -half.z, 180f) };
    }

    static void Play(string name, NightRoom[] rooms, int games, int nights)
    {
        NightRooms.Try(rooms);
        var chance = new System.Random(3);
        var sizes = new Bounds[rooms.Length];
        RoomSpot[][] ports = rooms.Select((room, i) => PortsOf(i, room, chance, out sizes[i])).ToArray();
        var plan = new HousePlan(ports, sizes);
        bool[] exists = Array.ConvertAll(rooms, _ => true);
        exists[NightRing.Mirror] = false;
        int all = 0, asked = 0, few = 0, loops = 0, stones = 0, most = 0, fewest = 99, left = 0, slots = 0;
        var odds = new int[12];
        var far = new int[20];
        var fewAt = new int[nights + 1];
        var here = new int[nights + 1];
        var again = new int[4];
        var been = new List<int>();
        // The secret ways and the tasks: a hatch and two tasks in every room with three doors that is not strange, and in the upside room.
        int upside = Array.FindIndex(rooms, r => r.Name == "Upside room"), isThere = 0, isEntered = 0, crept = 0, asks = 0;
        int[] full = Enumerable.Range(2, rooms.Length - 2).Where(r => r == upside || rooms[r].Ports == 3 && !rooms[r].Has(RoomIs.Strange | RoomIs.Fixed)).ToArray();
        DuctKind[] hatches = Array.ConvertAll(full, _ => DuctKind.Hatch);
        double worst = 0, took = 0;
        for (int game = 1; game <= games; game++)
        {
            bool[] opened = NightRooms.Free;
            bool hasEntered = false;
            int[] met = new int[0], since = new int[rooms.Length], before = null;
            var lies = new List<(int room, int until)>();
            var seen = new HashSet<int>();
            var tasked = new List<int>();
            var pairs = new List<HashSet<(int, int)>>();
            for (int number = 1; number <= nights; number++)
            {
                // As NightState.Known.
                bool[] known = hasEntered ? opened : NightRing.Without(opened, NightRing.Throne);
                uint seed = (uint)game * 1000003u + (uint)number;
                // Whatever was left somewhere last night. Nothing can be left in a room that is not there.
                lies.RemoveAll(l => l.until < number);
                if (before != null && chance.Next(3) == 0)
                {
                    int[] walked = Enumerable.Range(0, rooms.Length).Where(r => NightRing.IsThere(before, r) && NightRing.IsOpened(opened, r) && r > NightRing.Bedroom).ToArray();
                    lies.Add((walked[chance.Next(walked.Length)], number + chance.Next(3)));
                    left++;
                }
                var stays = new bool[rooms.Length];
                foreach ((int room, _) in lies) stays[room] = true;
                if (number == 1) stays[NightRing.Dining] = true;
                bool[] was = Array.ConvertAll(stays, s => s);
                var watch = System.Diagnostics.Stopwatch.StartNew();
                bool[] cast = NightCast.Deal(seed, number, exists, known, stays, since);
                int[] begins = number == 1 ? new[] { NightRing.Join(NightRing.DoorId(NightRing.Dining, NightRing.ToHall), NightRing.DoorId(Hall, NightRing.Right)) } : new int[0];
                int[] order = NightWeb.Deal(seed, known, cast, NightRing.HallDoors, begins, number, met, (doors, room) => { asked++; return plan.FitsAround(doors, room); });
                double ms = watch.Elapsed.TotalMilliseconds;
                (took, worst) = (took + ms, all == 0 ? 0 : Math.Max(worst, ms));
                Must(order.SequenceEqual(NightWeb.Deal(seed, known, cast, NightRing.HallDoors, begins, number, met, plan.FitsAround)), "not the same twice");
                since = NightCast.Remember(since, number, cast);
                met = NightWeb.Remember(met, number, order);
                foreach ((int room, _) in lies) Must(NightRing.IsThere(order, room), $"something lies in {room} and it is gone");
                Must(number > 1 || NightRing.Behind(order, Hall, NightRing.Right, out _) == NightRing.Dining, "the dining hall is not behind the red doors");
                Check(plan, order, known, cast, stays, ref stones);
                for (int room = 0; room < rooms.Length; room++)
                {
                    if (!NightRing.IsThere(order, room)) continue;
                    plan.Make(room, order, (_, _) => true);
                    slots = Math.Max(slots, plan.Places.Count);
                }
                int[] ways = Array.ConvertAll(DuctRules.Deal(seed, order, known, full, hatches), end => full[end]);
                foreach (int end in ways) Must(NightRing.IsThere(order, end) && NightRing.IsOpened(known, end), $"a secret way to {end}, that is locked or not there");
                for (int way = 0; way < ways.Length; way += 2) Must(ways[way] != ways[way + 1], "a secret way to itself");
                ChoreDeal[] open = full.Where(r => NightRing.IsThere(order, r) && NightRing.IsOpened(known, r)).SelectMany(r => new[] { new ChoreDeal { Task = r * 2, Room = r }, new ChoreDeal { Task = r * 2 + 1, Room = r, IsTogether = true } }).ToArray();
                List<ChoreDeal> tasks = ChoreRules.Deal(open, tasked, 1 + game % 4, 1 + game % 4, chance);
                foreach (ChoreDeal task in tasks) Must(cast[task.Room] && NightRing.IsOpened(known, task.Room), $"a task in {task.Room}, that is locked or not there");
                tasked.AddRange(tasks.Select(t => t.Task));
                if (upside >= 0 && cast[upside])
                {
                    isThere++;
                    if (NightRing.IsOpened(known, upside)) isEntered++;
                    if (ways.Contains(upside)) crept++;
                    if (tasks.Exists(t => t.Room == upside)) asks++;
                }
                int odd = NightWeb.CountOdd(order);
                odds[Math.Min(odd, odds.Length - 1)]++;
                if (odd < NightWeb.Odd) { few++; fewAt[number]++; }
                if (NightWeb.LoopOf(order) != NightRing.Stone) loops++;
                int[] depths = NightWeb.Depths(order);
                for (int room = 2; room < rooms.Length; room++) if (cast[room]) { far[depths[room]]++; seen.Add(room); }
                int count = cast.Count(c => c);
                here[number] += count;
                (most, fewest) = (Math.Max(most, count), Math.Min(fewest, count));
                var together = order.Select(j => (NightRing.RoomOf(NightRing.Own(j)), NightRing.RoomOf(NightRing.Against(j)))).Select(p => (Math.Min(p.Item1, p.Item2), Math.Max(p.Item1, p.Item2))).ToHashSet();
                for (int ago = 1; ago <= 3 && ago <= pairs.Count; ago++) again[ago] += together.Count(pairs[^ago].Contains);
                pairs.Add(together);
                // Its lock can be off for nights before anybody goes in.
                if (opened[NightRing.Throne] && cast[NightRing.Throne] && chance.Next(2) == 0) hasEntered = true;
                // Every other night they open something that is locked and there.
                if (number % 2 == 0)
                {
                    int[] locks = Enumerable.Range(0, rooms.Length).Where(r => cast[r] && !opened[r]).ToArray();
                    int locked = locks.Length > 0 ? locks[chance.Next(locks.Length)] : 0;
                    if (locked > 0) opened = opened.Select((o, r) => o || r == locked).ToArray();
                }
                before = order;
                all++;

                void Must(bool isRight, string what)
                {
                    if (!isRight) throw new InvalidOperationException($"{name}, game {game} night {number}: {what}");
                }
            }
            been.Add(seen.Count);
        }
        int[] some = { 1, 2, 3, 4, 5, 10 };
        int placed = far.Sum();
        Console.WriteLine($"{name}: {games} games of {nights} nights, {rooms.Count(r => !r.Has(RoomIs.Fixed))} rooms that can be dealt; every rule holds, {left} times something was left lying");
        Console.WriteLine($"  rooms on night {string.Join(", ", some.Where(n => n <= nights).Select(n => $"{n}: {here[n] / (float)games:0.0}"))} ({fewest} to {most}); a game shows {been.Average():0.0} of them");
        Console.WriteLine($"  impossible doorways: {string.Join(", ", odds.Select((c, i) => (c, i)).Where(o => o.c > 0).Select(o => $"{o.i}: {100f * o.c / all:0.0}%"))}; {100f * few / all:0.0}% of the nights have too few (by night {string.Join(" ", fewAt.Skip(1))}); {100f * loops / all:0}% have a corridor back to the hall");
        Console.WriteLine($"  doors from the hall: {string.Join(", ", far.Select((c, i) => (c, i)).Where(o => o.c > 0).Select(o => $"{o.i}: {100f * o.c / placed:0.0}%"))}");
        Console.WriteLine($"  the upside room: there on {100f * isThere / all:0.0}% of the nights, open on {100f * isEntered / all:0.0}%, with a secret way on {100f * crept / all:0.0}%, with a task on {100f * asks / all:0.0}%");
        Console.WriteLine($"  pairs a night that hung together 1, 2, 3 nights ago: {again[1] / (float)all:0.00} {again[2] / (float)all:0.00} {again[3] / (float)all:0.00}; {stones / (float)all:0.0} doors with stone in rooms one goes through; at most {slots} rooms stand at once; {took / all:0} ms a night, {worst:0} at most, asked {asked / all}");
    }

    static void Check(HousePlan plan, int[] order, bool[] opened, bool[] cast, bool[] stays, ref int stones)
    {
        void Must(bool isRight, string what)
        {
            if (!isRight) throw new InvalidOperationException($"{what}: {string.Join(" ", order.Select(j => $"{NightRing.RoomOf(NightRing.Own(j))}.{NightRing.PortOf(NightRing.Own(j))}-{NightRing.RoomOf(NightRing.Against(j))}.{NightRing.PortOf(NightRing.Against(j))}"))}");
        }
        int most = NightRing.Most, loop = NightWeb.LoopOf(order);
        List<int> Behind(int room) => Enumerable.Range(0, NightRing.Ports(room)).Select(port => NightRing.Behind(order, room, port, out _)).Where(b => b != NightRing.Stone && b != NightRing.Bedroom && b != NightRing.Ritual).ToList();
        foreach (int port in NightRing.HallDoors) Must(NightRing.Behind(order, Hall, port, out _) != NightRing.Stone, $"door {port} of the hall leads nowhere");
        int ends = 0, sure = 0;
        for (int room = 0; room < most; room++)
        {
            if (room == NightRing.Bedroom || room == NightRing.Ritual) continue;
            Must(room == Hall || cast[room] == NightRing.IsThere(order, room), $"{room} is there and should not, or the other way");
            if (room != Hall && !cast[room]) continue;
            List<int> behind = Behind(room);
            Must(plan.FitsAround(order, room), $"{room} does not fit");
            for (int port = 0; port < NightRing.Ports(room); port++) if (NightRing.Behind(order, room, port, out int own) is int there and >= 0) Must(NightRing.Behind(order, there, own, out int back) == room && back == port, $"no way back from {room}");
            foreach (var twice in behind.GroupBy(b => b).Where(g => g.Count() > 1)) Must(room == loop && twice.Key == Hall || room == Hall && twice.Key == loop, $"{room} and {twice.Key} hang together twice");
            foreach (int one in behind) foreach (int other in behind) if (one != other) Must(!Behind(one).Contains(other), $"{room}, {one} and {other} stand in a ring");
            int strange = Enumerable.Range(0, NightRing.Ports(room)).Count(port => NightRing.Behind(order, room, port, out int own) is int b and >= 0 && b != NightRing.Bedroom && b != NightRing.Ritual && NightWeb.IsOdd(NightRing.DoorId(room, port), NightRing.DoorId(b, own)));
            if (room == Hall) continue;
            Must(strange + (room == loop ? 1 : 0) <= 1, $"{room} has two impossible doorways");
            // Way goes around the strange ones.
            if (Enumerable.Range(0, most).Count(r => cast[r] && NightRooms.All[r].Has(RoomIs.Strange)) <= 1) Must(!NightRing.IsOpened(opened, room) || NightRing.Way(order, opened, Hall, room).Count > 0, $"only through a strange corridor to {room}");
            bool isEnd = NightCast.IsEnd(opened, room);
            if (room == NightRing.Throne && !opened[room]) Must(NightRing.Behind(order, room, NightRing.ToHall, out _) != NightRing.Stone && behind.Count == 1, "nobody was in the throne room yet: only the door of the carpet");
            if (isEnd)
            {
                ends++;
                if (stays[room] || NightRooms.All[room].Has(RoomIs.Always)) sure++;
                Must(behind.Count == 1 && (behind[0] == Hall || !NightCast.IsEnd(opened, behind[0])), $"{room} is an end with {behind.Count} doors");
                continue;
            }
            stones += NightRing.Ports(room) - behind.Count;
            Must(behind.Count >= 2, $"{room} is a dead end");
            // Take away any other room: there still is a way.
            for (int gone = -1; gone < most; gone++)
            {
                if (gone == room || gone == Hall || gone >= 0 && !cast[gone]) continue;
                int[] rest = Array.FindAll(order, j => NightRing.RoomOf(NightRing.Own(j)) != gone && NightRing.RoomOf(NightRing.Against(j)) != gone);
                Must(NightWeb.Depths(rest)[room] > 0, $"only one way to {room}, through {gone}");
            }
        }
        Must(ends <= Math.Max(NightCast.Ends, sure), $"{ends} ends");
        Must(Enumerable.Range(0, most).Count(r => cast[r] && NightRooms.All[r].Has(RoomIs.Alone) && !stays[r]) <= NightCast.Alone, "two of a kind there may be one of");
    }
}
