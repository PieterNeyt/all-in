using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// The order of the ring, where the rooms stand and what is seen of them, for every night there can be.
static class Rules
{
    static readonly int[] ring = { 2, 3, 5, 6, 9 }, rooms = { 0, 1, 2, 3, 5, 6, 9, 12 };
    static int bad;

    static void Say(bool isGood, string what) { Console.WriteLine((isGood ? "ok   " : "BAD  ") + what); if (!isGood) bad++; }
    static RoomSpot P(float x, float y, float z, float turn) => new RoomSpot(0, new Vector3(x, y, z), turn);
    static Bounds B(float x, float y, float z, float a, float b, float c) => new Bounds(new Vector3(x, y, z), new Vector3(a, b, c) * 2f);

    // From RoomPlan of every room and Hall.Plan; the sizes from the prefabs in Assets/Rooms.
    static readonly RoomSpot[][] ports = new RoomSpot[13][];
    static readonly Bounds[] sizes = new Bounds[13];

    static void Fill()
    {
        ports[0] = new[] { P(-13.5f, 0, 8, -90), P(13.5f, 0, 8, 90), P(-5.5f, 5.4f, 27.5f, 0), P(5.5f, 5.4f, 27.5f, 0) };
        ports[1] = new[] { P(-6, 0, -.55f, -90), P(6, 0, -.55f, 90), P(.5f, 0, -5, 180) };
        ports[2] = new[] { P(0, 0, -10, 180), P(0, 0, 10, 0), P(-2.5f, 0, 0, -90) };
        ports[3] = new[] { P(-9, 0, 0, 270), P(9, 0, 0, 90), P(0, 0, -9, 180) };
        ports[5] = new[] { P(-8, 0, -1.5f, 270), P(8, 0, 1.5f, 90), P(-1.875f, 0, -6, 180) };
        ports[6] = new[] { P(-7, 0, -4.6f, 270), P(7, 0, -4.6f, 90), P(-1.5f, 0, -8, 180) };
        ports[9] = new[] { P(0, 0, -12, 180), P(0, 0, 12, 0), P(-4, 0, 0, -90) };
        ports[12] = new[] { P(-9, 0, -7.8f, -90), P(9, 0, 5.4f, 90), P(0, 0, -16, 180) };
        sizes[0] = B(0, 7, 13.5f, 13.5f, 7.2f, 14); sizes[1] = B(0, 2.9f, 0, 6, 3.1f, 5); sizes[2] = B(0, 2.975f, 0, 2.5f, 3.025f, 10); sizes[3] = B(0, 5.985f, 0, 9, 6.015f, 9);
        sizes[5] = B(0, 2.736f, 0, 8, 4.264f, 6); sizes[6] = B(0, 3.985f, 0, 7, 4.015f, 8); sizes[9] = B(0, 4.475f, 0, 4, 4.525f, 12); sizes[12] = B(0, 5.884f, 0, 9, 6.116f, 16);
    }

    static IEnumerable<int[]> Orders(int[] left) => left.Length == 0 ? new[] { new int[0] } : left.SelectMany(first => Orders(left.Where(r => r != first).ToArray()).Select(rest => rest.Prepend(first).ToArray()));

    static Vector3 Turned(Vector3 p, float turn)
    {
        float s = Mathf.Sin(turn * Mathf.Deg2Rad), c = Mathf.Cos(turn * Mathf.Deg2Rad);
        return new Vector3(p.x * c + p.z * s, p.y, p.z * c - p.x * s);
    }

    static void Ring()
    {
        List<int[]> orders = Orders(ring).ToList();
        int wrong = 0, different = 0, broken = 0, unreached = 0, few = 0, stuck = 0;
        foreach (int[] order in orders)
            foreach (int room in rooms)
                for (int port = 0; port < NightRing.Ports(room); port++)
                {
                    int behind = NightRing.Behind(order, room, port, out int own);
                    if (behind != -1 && (NightRing.Behind(order, behind, own, out int back) != room || back != port)) wrong++;
                }
        Say(wrong == 0 && orders.Count == 120, "in all 120 orders every door leads back through the same door");
        int Bits(int set) => Enumerable.Range(0, 5).Where(i => (set >> i & 1) != 0).Sum(i => 1 << ring[i]);
        // The same question by hand: spread out from the hall over opened rooms.
        foreach (int[] order in orders)
            for (int set = 0; set < 32; set++)
            {
                bool[] isOpen = order.Select(r => (Bits(set) >> r & 1) != 0).ToArray(), isIn = { isOpen[0], false, isOpen[2], false, false };
                for (int round = 0; round < 5; round++) for (int i = 0; i < 5; i++) if (isOpen[i] && (isIn[(i + 1) % 5] || isIn[(i + 4) % 5])) isIn[i] = true;
                if (Enumerable.Range(0, 5).All(i => !isOpen[i] || isIn[i]) != NightRing.AreReached(order, Bits(set))) different++;
            }
        Say(different == 0, "AreReached agrees with a second way of counting in 3840 cases");
        for (int set = 0; set < 32; set++)
        {
            int opened = Bits(set);
            var seen = new HashSet<string>();
            for (uint seed = 0; seed < 20000; seed++)
            {
                int[] order = NightRing.Deal(seed, opened);
                if (!order.OrderBy(r => r).SequenceEqual(ring) || !order.SequenceEqual(NightRing.Deal(seed, opened))) broken++;
                seen.Add(string.Join(" ", order));
                foreach (int from in rooms.Where(r => NightRing.IsOpened(opened, r)))
                    foreach (int to in rooms.Where(r => r != from && NightRing.IsOpened(opened, r)))
                    {
                        int at = from;
                        foreach ((int room, int port) in NightRing.Way(order, opened, from, to)) { if (room != at || NightRing.IsLocked(order, opened, room, port)) broken++; at = NightRing.Behind(order, room, port, out _); }
                        if (at != to) unreached++;
                    }
            }
            if (seen.Count != orders.Count(o => NightRing.AreReached(o, opened))) few++;
        }
        Say(unreached == 0 && broken == 0 && few == 0, "Deal: 20,000 seeds for all 32 sets, every opened room reaches every other one through opened rooms only, and every good order comes up");
        // Opened during the night, in both orders of buying.
        foreach (int[] first in Orders(new[] { 3, 5 }))
            for (uint seed = 0; seed < 20000; seed++)
            {
                int opened = 1 << 2 | 1 << 6 | 1 << 9;
                int[] order = NightRing.Deal(seed, opened);
                foreach (int next in first)
                {
                    if (!Enumerable.Range(0, 3).Any(p => { int b = NightRing.Behind(order, next, p, out _); return b != -1 && NightRing.IsOpened(opened, b); })) stuck++;
                    opened |= 1 << next;
                    if (!NightRing.AreReached(order, opened)) stuck++;
                }
            }
        Say(stuck == 0, "library and bath house can always be reached and opened during one night, in both orders");
    }

    static bool IsIn(Bounds size, Vector3 p) => Mathf.Abs(p.x - size.center.x) < size.extents.x && Mathf.Abs(p.y - size.center.y) < size.extents.y && Mathf.Abs(p.z - size.center.z) < size.extents.z;

    static void Places()
    {
        var plan = new HousePlan(ports, sizes);
        // A door between two rooms once: the bedroom, the dining hall, two upstairs, five in the ring.
        long cases = 0, apart = 0, inHere = 0, twice = 0, overlaps = 0, dark = 0, ownDark = 0, crossed = 0, blocked = 0;
        int most = 0;
        double furthest = 0;
        foreach (int[] order in Orders(ring))
        {
            var links = rooms.SelectMany(r => Enumerable.Range(0, NightRing.Ports(r)).Select(p => (r, p, b: NightRing.Behind(order, r, p, out int o), o))).Where(l => l.b != -1 && (l.r < l.b)).ToArray();
            if (links.Length != 9) Say(false, "links");
            foreach (int here in rooms)
                for (int set = 0; set < 1 << links.Length; set++)
                {
                    bool IsOpen(int r, int p) { for (int i = 0; i < links.Length; i++) if ((set >> i & 1) != 0 && (links[i].r == r && links[i].p == p || links[i].b == r && links[i].o == p)) return true; return false; }
                    plan.Make(here, order, IsOpen);
                    cases++;
                    foreach (HousePlan.Place place in plan.Places)
                    {
                        if (place.From < 0) continue;
                        HousePlan.Place from = plan.Places[plan.IndexOf(place.From)];
                        RoomSpot a = ports[place.From][place.FromPort], b = ports[place.Room][place.Port];
                        Vector3 one = from.At + Turned(a.At, from.Turn), two = place.At + Turned(b.At, place.Turn);
                        float facing = Mathf.Repeat(from.Turn + a.Turn + 180f - place.Turn - b.Turn + 0.5f, 360f) - 0.5f;
                        furthest = Math.Max(furthest, (one - two).magnitude);
                        if ((one - two).magnitude > 0.001f || Mathf.Abs(facing) > 0.01f) apart++;
                        if (plan.Overlap(place, plan.Places[0])) inHere++;
                        if (IsOpen(place.From, place.FromPort) != place.IsShown) twice++;
                        // Counted again here from the corners: solid in somebody else's doorway?
                        for (int port = 0; port < NightRing.Ports(here); port++)
                        {
                            if (!IsOpen(here, port) || place.From == here && place.FromPort == port) continue;
                            bool isIn = false;
                            for (float x = -0.95f; x <= 0.96f; x += 0.19f) for (float z = 0.1f; z < 1f; z += 0.2f) isIn |= IsIn(plan.SizeOf(place), ports[here][port].At + Turned(new Vector3(x, 1f, z), ports[here][port].Turn));
                            if (!isIn) continue;
                            crossed++;
                            if (!place.IsInTheWay) blocked++;
                        }
                    }
                    if (plan.Places.Select(p => p.Room).Distinct().Count() != plan.Places.Count) twice++;
                    HousePlan.Place[] shown = plan.Places.Where(p => p.IsShown).ToArray();
                    most = Math.Max(most, shown.Length);
                    if (shown.Skip(1).Any(p => shown.Skip(1).Any(q => q.Room > p.Room && plan.Overlap(p, q)))) overlaps++;
                    foreach (HousePlan.Place place in shown)
                        for (int port = 0; port < NightRing.Ports(place.Room); port++)
                            if (IsOpen(place.Room, port) && !plan.IsJoined(place.Room, port)) { dark++; if (place.Room == here) ownDark++; }
                }
        }
        Say(apart == 0 && twice == 0, $"{cases:N0} cases (all orders, rooms and sets of open doors): every two doors stand face to face, at most {furthest * 1000:0.00} mm apart, no room stands twice");
        Say(inHere == 0, "no room ever stands inside the one somebody is in");
        Say(ownDark == 0, "no open door of the room somebody is in ends in the dark");
        Say(blocked == 0, $"{crossed:N0} times a room stands across another open door, and every time it is not solid");
        Console.WriteLine($"     two rooms that are both seen stand in the same place in {100.0 * overlaps / cases:0} % of the cases; doors two rooms away that end in the dark: {(double)dark / cases:0.00} on average; at most {most} rooms are drawn");
    }

    // Through every hole only the room behind it: a ray from an eye, and which rooms the shader would draw at every step of it.
    static void Sight()
    {
        var plan = new HousePlan(ports, sizes);
        var chance = new System.Random(4);
        var planes = new Vector4[14 * 8];
        var kinds = new SortedDictionary<string, long>();
        long rays = 0, strange = 0, missing = 0, two = 0;
        foreach (int[] order in Orders(ring))
            foreach (int here in rooms)
                for (int round = 0; round < 60; round++)
                {
                    int bits = chance.Next(512);
                    var open = new HashSet<(int, int)>();
                    int link = 0;
                    foreach (int r in rooms) for (int p = 0; p < NightRing.Ports(r); p++) { int b = NightRing.Behind(order, r, p, out int o); if (b > r && (bits >> link++ & 1) != 0) { open.Add((r, p)); open.Add((b, o)); } }
                    plan.Make(here, order, (r, p) => open.Contains((r, p)));
                    if (plan.Places.Count(p => p.IsShown) < 2) continue;
                    Bounds own = sizes[here];
                    // Upstairs too, where the hall has its other doors.
                    var eye = new Vector3(own.center.x + (float)(chance.NextDouble() - 0.5) * (own.size.x - 1.6f), (here == 0 && chance.Next(2) == 0 ? 5.4f : 0f) + 0.6f + (float)chance.NextDouble() * 1.3f, own.center.z + (float)(chance.NextDouble() - 0.5) * (own.size.z - 1.6f));
                    Aim(plan, eye, planes);
                    var shown = plan.Places.Where(p => p.IsShown && p.From >= 0).ToArray();
                    for (int k = 0; k < 40; k++)
                    {
                        HousePlan.Place first = shown.Where(p => p.Deep == 1).ElementAt(chance.Next(shown.Count(p => p.Deep == 1)));
                        (Vector3 hole, Vector3 right, Vector3 outwards) = Hole(plan, first);
                        Vector3 to = hole + right * (float)(chance.NextDouble() * 2 - 1) * 1.5f + Vector3.up * (float)chance.NextDouble() * 3.8f, way = to - eye;
                        if (Vector3.Dot(way, outwards) < 0.01f) continue;
                        rays++;
                        for (float t = 1.001f; t < 12f; t += 0.13f)
                        {
                            Vector3 at = eye + way * t;
                            // Which rooms really are on this line of sight: the first, and those through a second hole after it.
                            foreach (HousePlan.Place place in shown)
                            {
                                bool isRight = place.Room == first.Room;
                                if (place.Deep == 2 && place.From == first.Room)
                                {
                                    (Vector3 h2, Vector3 r2, Vector3 o2) = Hole(plan, place);
                                    float along = Vector3.Dot(way, o2), s = Vector3.Dot(h2 - eye, o2) / along;
                                    Vector3 off = eye + way * s - h2;
                                    if (along > 0.001f && Mathf.Abs(Vector3.Dot(off, r2)) < 1.5f && off.y > 0f && off.y < 3.8f) isRight = true;
                                    // Between the hole of the wall and what we leave as a margin, or right before it: only the walls decide there.
                                    else if (along > 0.001f && Mathf.Abs(Vector3.Dot(off, r2)) < 1.6f && off.y > -0.35f && off.y < 3.9f) continue;
                                    else if ((h2 - eye).magnitude < 3f) continue;
                                }
                                bool isDrawn = Sightlines.Shows(planes, (place.Room + 1) * 8, at);
                                if (isDrawn && !isRight)
                                {
                                    strange++;
                                    string kind = $"here {here} deep {place.Deep} {(place.From == first.Room ? "behind the first" : "elsewhere")}";
                                    if (place.Deep == 2)
                                    {
                                        (Vector3 h, Vector3 r, Vector3 o) = Hole(plan, place);
                                        kind += Vector3.Dot(h - eye, o) <= 0.7f ? ", eye past or near that hole" : Vector3.Dot(way, o) <= 0.001f ? ", looking away from it" : ", in front";
                                    }
                                    kinds[kind] = kinds.GetValueOrDefault(kind) + 1;
                                }
                                if (!isDrawn && isRight) missing++;
                                if (place.Deep == 2 && isRight) two++;
                            }
                        }
                    }
                }
        foreach (var kind in kinds) Console.WriteLine($"     {kind.Value} {kind.Key}");
        Say(strange == 0, $"{rays:N0} lines of sight through an open door: {strange} times a room that is not behind that door ({two:N0} steps through two doors)");
        Say(missing == 0, $"and {missing} times a room is cut off that should be seen");
    }

    static (Vector3, Vector3, Vector3) Hole(HousePlan plan, HousePlan.Place place)
    {
        HousePlan.Place from = plan.Places[plan.IndexOf(place.From)];
        RoomSpot port = ports[place.From][place.FromPort];
        return (from.At + Turned(port.At, from.Turn), Turned(Vector3.right, from.Turn + port.Turn), Turned(Vector3.forward, from.Turn + port.Turn));
    }

    // The same as House.Cut.
    static void Aim(HousePlan plan, Vector3 eye, Vector4[] planes)
    {
        Sightlines.All(planes, 0, planes.Length);
        foreach (HousePlan.Place place in plan.Places)
        {
            if (place.From < 0) continue;
            int own = (place.Room + 1) * 8;
            if (!place.IsShown) { Sightlines.Nothing(planes, own); continue; }
            (Vector3 hole, Vector3 right, Vector3 outwards) = Hole(plan, place);
            if (place.Deep == 1)
            {
                Sightlines.Through(eye, hole, right, outwards, planes, own);
                planes[own + 4] = Sightlines.Past(hole - outwards * 0.6f, outwards);
                continue;
            }
            for (int i = 0; i < 4; i++) planes[own + i] = planes[(place.From + 1) * 8 + i];
            Sightlines.Through(eye, hole, right, outwards, planes, own + 4);
        }
    }

    static int Main()
    {
        Fill();
        Ring();
        Places();
        Sight();
        Console.WriteLine(bad == 0 ? "ALL GOOD" : bad + " BAD");
        return bad;
    }
}
