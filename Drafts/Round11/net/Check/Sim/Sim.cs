using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public enum Speaker { Driver, Nerd, Tourist, Bro, Host, Guest, Gerald }
public static class Tune { public static void Slider(string n, Func<float> g, Action<float> s, float a, float b) { } }
public struct Moved { public float At; public int Scene, Room; public BodyState Body; }

// Rooms with a place and a turn of their own, as every computer has them.
public class House
{
    public static House Now;
    public Dictionary<int, (Vector3 at, float turn)> Placed = new();
    public Vector3 World(RoomSpot s) => Placed[s.Room].at + Quaternion.Euler(0f, Placed[s.Room].turn, 0f) * s.At;
    public bool IsPlaced(int room) => Placed.ContainsKey(room);
    // Rooms are 10 wide and long here.
    public RoomSpot SpotOf(Vector3 place, float turn = 0f)
    {
        foreach (var (room, (at, own)) in Placed)
        {
            Vector3 inside = Quaternion.Inverse(Quaternion.Euler(0f, own, 0f)) * (place - at);
            if (Mathf.Abs(inside.x) <= 5.001f && Mathf.Abs(inside.z) <= 5.001f) return new RoomSpot(room, inside, turn - own);
        }
        throw new Exception("nowhere");
    }
}

static class Sim
{
    static int wrong;
    static void Must(bool isRight, string what) { if (!isRight && wrong++ < 10) Console.WriteLine("WRONG " + what); }

    static void Main()
    {
        People();
        Line();
        Reach();
        Console.WriteLine(wrong == 0 ? "ALL RIGHT" : wrong + " WRONG");
    }

    class Person { public string Name; public ulong Id; public bool IsHere, IsReady; public int Body = -1; }

    // Thousands of evenings: come, choose, be ready, begin, leave, stop without a word, come back. The gate is as in Session.Answer.
    static void People()
    {
        var chance = new Random(1);
        int came = 0, back = 0, own = 0, refused = 0, swaps = 0, stopped = 0;
        for (int game = 0; game < 20000; game++)
        {
            var roster = new Roster(4);
            Person[] all = Enumerable.Range(0, 7).Select(i => new Person { Name = "p" + i }).ToArray();
            ulong next = 0;
            bool isPlaying = false;
            // Who was the last in every body during the night.
            var last = new string[4];
            all[0].Id = next++;
            (all[0].IsHere, all[0].Body) = (true, roster.Enter(all[0].Id, all[0].Name));
            for (int step = 0; step < 60; step++)
            {
                Person who = all[chance.Next(1, all.Length)];
                int count = all.Count(p => p.IsHere);
                switch (chance.Next(6))
                {
                    case 0 or 1:
                        // The same person knocks while the old line still counts: their game stopped.
                        bool isGhost = who.IsHere;
                        if (isGhost) { roster.Leave(who.Id, true); count--; stopped++; }
                        if (count >= 4) { refused++; Must(!isGhost, "somebody who was in is refused"); break; }
                        bool isWaiting = isPlaying && who.Body >= 0 && last[who.Body] == who.Name;
                        int had = who.Body;
                        who.Id = next++;
                        (who.IsHere, who.IsReady, who.Body) = (true, false, roster.Enter(who.Id, who.Name));
                        came++;
                        if (isWaiting) { back++; if (who.Body == had) own++; }
                        Must(!isWaiting || who.Body == had, "back in another body while his own was waiting");
                        break;
                    case 2:
                        if (!who.IsHere) break;
                        roster.Leave(who.Id, isPlaying);
                        who.IsHere = false;
                        if (!isPlaying) who.Body = -1;
                        break;
                    case 3:
                        Person chooser = all[chance.Next(all.Length)];
                        if (!chooser.IsHere || isPlaying) break;
                        int wanted = chance.Next(-1, 6);
                        Person other = all.FirstOrDefault(p => p.IsHere && p != chooser && p.Body == wanted);
                        int mine = chooser.Body;
                        bool may = wanted is >= 0 and < 4 && wanted != mine && !chooser.IsReady && (other == null || !other.IsReady);
                        Must(roster.Choose(chooser.Id, wanted, id => all.Any(p => p.IsHere && p.Id == id && p.IsReady)) == may, "choosing");
                        if (!may) break;
                        chooser.Body = wanted;
                        if (other != null) { other.Body = mine; swaps++; }
                        break;
                    case 4: if (who.IsHere && !isPlaying) who.IsReady = !who.IsReady; break;
                    case 5: if (!isPlaying && all.All(p => !p.IsHere || p == all[0] || p.IsReady) && chance.Next(3) == 0) isPlaying = true; break;
                }
                foreach (Person p in all) if (p.IsHere) last[p.Body] = p.Name;
                Person[] here = all.Where(p => p.IsHere).ToArray();
                Must(here.Length <= 4, "more than four");
                Must(here.All(p => roster.BodyOf(p.Id) == p.Body && p.Body is >= 0 and < 4), "a body that is not what the roster says");
                Must(here.Select(p => p.Body).Distinct().Count() == here.Length, "somebody twice");
            }
        }
        Console.WriteLine($"roster: 20000 evenings, came {came}, refused {refused}, swaps {swaps}, stopped without a word {stopped}, came back {back} of which in the own body {own}");
        // One evening by hand.
        var r = new Roster(4);
        r.Enter(0, "host"); r.Enter(1, "a"); r.Enter(2, "b");
        r.Leave(1, true);
        Must(r.Enter(3, "c") == 3, "a new one takes what nobody had");
        Must(r.Enter(4, "a") == 1, "back in the own body");
        r.Leave(2, true); r.Leave(3, true);
        Must(r.Enter(5, "d") == 2, "a stranger gets that of who is away longest");
        Must(r.Enter(6, "b") == 3, "whose body is taken gets the free one");
    }

    // Somebody walks from room 1 into room 2 on his computer, where the rooms lie otherwise than here.
    static void Line()
    {
        var his = new House { Placed = { [1] = (new Vector3(0f, 0f, 0f), 0f), [2] = (new Vector3(0f, 0f, 10f), 90f) } };
        // Here the pair lies elsewhere and turned: room 2 has the same turn towards 1.
        House Mine(float turn, Vector3 at) => new House { Placed = { [1] = (at, turn), [2] = (at + Quaternion.Euler(0f, turn, 0f) * new Vector3(0f, 0f, 10f), 90f + turn) } };
        House here = Mine(180f, new Vector3(50f, 0f, 20f));
        var far = new FarBody();
        var chance = new Random(2);
        var way = new List<(float when, Moved what)>();
        float clock = 1000f;
        for (float t = 0f; t < 6f; t += 0.05f)
        {
            House.Now = his;
            var world = new BodyState { Place = new Vector3(1f, 0f, -4f + 2.3f * t), Speed = new Vector3(0f, 0f, 2.3f), Turn = 10f };
            BodyState inside = RoomBody.InRoom(world, out int room);
            if (chance.NextDouble() < 0.02) continue;
            way.Add((t + 0.04f + 0.03f * (float)chance.NextDouble(), new Moved { At = clock + t, Room = room, Body = inside }));
        }
        way.Sort((a, b) => a.when.CompareTo(b.when));
        Vector3? last = null;
        float worst = 0f, off = 0f, wrongTurn = 0f, wrongWay = 0f;
        bool isMoved = false;
        int k = 0;
        for (float t = 0f; t < 5.9f; t += 1f / 120f)
        {
            House.Now = here;
            // The rooms are laid anew here, in the middle of it.
            if (t > 3f && !isMoved) { (isMoved, last) = (true, null); House.Now = here = Mine(-90f, new Vector3(-30f, 0f, 5f)); }
            for (; k < way.Count && way[k].when <= t; k++) far.Hear(7, way[k].what, t);
            if (!far.Look(t, out BodyState shown)) continue;
            if (last != null) worst = Mathf.Max(worst, (shown.Place - last.Value).magnitude * 120f);
            last = shown.Place;
            float turn = here.Placed[1].turn;
            Vector3 ahead = Quaternion.Euler(0f, turn, 0f) * Vector3.forward;
            wrongTurn = Mathf.Max(wrongTurn, Mathf.Abs(Mathf.DeltaAngle(shown.Turn, turn + 10f)));
            wrongWay = Mathf.Max(wrongWay, Vector3.Angle(shown.Speed, ahead));
            Vector3 was = here.Placed[1].at + Quaternion.Euler(0f, turn, 0f) * new Vector3(1f, 0f, -4f + 2.3f * t);
            if (t > 0.5f) off = Mathf.Max(off, (shown.Place - was).magnitude);
        }
        Must(worst < 5f, "a jump while walking");
        Must(off < 0.6f && wrongTurn < 0.1f && wrongWay < 0.1f, "not where he is");
        House.Now = new House { Placed = { [1] = (Vector3.zero, 0f) } };
        Must(!far.Look(6f, out _), "seen in a room that is not here");
        Must(far.Last.Room == 2, "still known where he is");
        // Back in the same body with a clock that starts again.
        far.Hear(9, new Moved { At = 3f, Room = 1 }, 10f);
        Must(far.Look(10f, out _) && far.Last.Room == 1, "back with another clock");
        Console.WriteLine($"line: fastest shown {worst:0.00} m/s for 2.30 walked, at most {off:0.00} m behind, turn off by {wrongTurn:0.00} degrees, 2% lost, rooms laid anew once");
    }

    static void Reach()
    {
        foreach (Speaker who in new[] { Speaker.Driver, Speaker.Nerd, Speaker.Tourist, Speaker.Bro })
        {
            Physique p = Physique.Of(who);
            int all = 0, can = 0;
            for (float high = 0f; high <= 2.9f; high += 0.05f)
                for (float away = p.Radius + 0.1f; away <= 2.15f; away += 0.05f)
                {
                    all++;
                    float up = Mathf.Clamp(Mathf.Atan2(high - p.Eye, away) * Mathf.Rad2Deg, -85f, 85f);
                    Vector3 seen = Quaternion.Inverse(Quaternion.Euler(-up, 0f, 0f)) * new Vector3(0f, high - p.Eye, away);
                    if (TouchRules.IsInReach(Vector3.zero, new Vector3(0f, high, away)) && TouchRules.Off(seen) < TouchRules.Wide) can++;
                }
            Must(all == can, who + " cannot reach something standing");
            // A thing 10 cm high on a shelf: how far from the edge it may lie to be seen from 2 m away.
            string Shelf(float high) => high <= p.Eye ? "any" : $"{0.1f * 2f / (high - p.Eye + 0.1f):0.00}";
            Console.WriteLine($"{who}: eye {p.Eye}, tall {p.Tall}, low {p.Low}; {can} of {all} places reached standing; 10 cm thing seen on a shelf of 1.3/1.6/2.0/2.3 m when within {Shelf(1.3f)}/{Shelf(1.6f)}/{Shelf(2f)}/{Shelf(2.3f)} m of the edge");
        }
    }
}
