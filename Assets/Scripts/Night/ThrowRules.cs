using System;
using System.Collections.Generic;
using UnityEngine;

// One stretch through the air without touching anything, in places of the room it is in.
[Serializable]
public struct FlightPart
{
    public int Room;
    public Vector3 From, Speed;
    // Seconds after the throw.
    public float Begins;
    // How hard it hit something right before this, in metres a second. 0 when it only came through a doorway.
    public float Hard;
}

// One thing that was thrown, the whole way at once: the same on every computer.
[Serializable]
public class Flight
{
    // Number: every throw its own. Id: the BagThing.
    public int Number, Id, By;
    public List<FlightPart> Parts = new List<FlightPart>();
    public float Lasts, Hard;
    // The middle of it above the floor when it lies.
    public float Round;
    // The body it hit, or -1.
    public int Struck = -1;
    // It hit one of those who hunt.
    public bool HasStruckHim;
}

// The castle as something in the air meets it. Everything in places of the rooms themselves.
public interface IThrowWorld
{
    NpcGround Ground(int room);
    IReadOnlyList<NpcBox> Solids(int room);
    void Size(int room, out Vector3 low, out Vector3 high);
    // -1 when that door leads nowhere.
    int Behind(int room, int port, out int behindPort);
    bool IsDoorOpen(int room, int port);
    // Nobody may lay anything there himself.
    bool IsForbidden(RoomSpot at);
}

// How far everything can be thrown, how it goes through the air and where it comes to lie. No scene, so it can be tried without Unity (throw-sim.sh).
public static class ThrowRules
{
    // Seconds that the key is down: shorter is putting down.
    public const float Tap = 0.3f;
    public const float Again = 12f;
    // Of whoever is in the way: how wide and how high, and how far below the eyes it leaves the hand.
    public const float HimWide = 0.45f, HimHigh = 2.3f, HerHigh = 1.8f, BelowEyes = 0.12f, Stumbles = 0.5f;
    const float Gravity = 9.81f, Step = 0.05f, Longest = 5f, Weakest = 0.35f;
    const float Lightest = 9f, Halves = 4f, Heaviest = 16f, StrongFrom = 2f, StrongFeels = 0.6f, HandHigh = 1.4f;
    // What is left of the speed after a floor and after a wall: away from it and along it. And from when it lies.
    const float FloorBack = 0.35f, FloorAlong = 0.5f, WallBack = 0.3f, WallAlong = 0.7f, Lies = 1.1f;
    const float IsFloor = 0.7f, Skin = 0.004f, HoleHalf = 1.55f, HoleHigh = 3.85f, Leaf = 0.2f, Past = 0.6f, Touches = 0.01f, Outside = 0.4f;
    // On a table, not on a wardrobe.
    const float Table = 1.35f, Beside = 1.6f, Furthest = 15f, EyeHigh = 1.25f;
    const int MostHits = 10;

    static readonly Vector3 Down = Vector3.down * Gravity;

    public static bool CanThrow(Good what) => what != Good.None && what != Good.Coffin && !Goods.IsBody(what);

    // Everything goes by the real weight. For the strong one what is heavy weighs less.
    static float Felt(Good what, bool isStrong)
    {
        float kilos = Goods.Of(what).Kilos;
        return isStrong && kilos > StrongFrom ? StrongFrom + (kilos - StrongFrom) * StrongFeels : kilos;
    }

    // Metres over a flat floor with the arm all the way back: 9 for a ring, 6 for 2 kilos, 3 for 8, below 2 for what takes two arms.
    public static float Metres(Good what, bool isStrong) => Lightest / (1f + Felt(what, isStrong) / Halves);

    // From 0 for a ring to 1 for the heaviest.
    static float Heavy(Good what) => Mathf.Clamp01(Goods.Of(what).Kilos / Heaviest);

    // Seconds until the arm is all the way back.
    public static float Full(Good what) => Mathf.Lerp(0.95f, 1.8f, Heavy(what));

    // From 0 to 1, for a key that is down this long.
    public static float Power(Good what, float held) => Mathf.Clamp01((held - Tap) / (Full(what) - Tap));

    // What bounces rolls on, so it comes down before its metres are over. As fast as that takes for whoever throws it up at 45 degrees, the furthest.
    public static float Fast(Good what, bool isStrong)
    {
        float far = Metres(what, isStrong) * Mathf.Lerp(0.85f, 1f, Goods.Of(what).Kilos / 6f);
        return Mathf.Sqrt(Gravity * far * far / (far + HandHigh));
    }

    // An egg does not bounce, it breaks.
    static int Bounces(Good what) => what == Good.Egg ? 0 : Goods.Of(what).Kilos < 1f ? 2 : Goods.Of(what).Kilos < 6f ? 1 : 0;
    static float Lively(Good what) => Mathf.Lerp(1f, 0.3f, Heavy(what) * 1.5f);

    // Up is where he looks, in degrees; it leaves the hand higher than that, the heavier the steeper.
    public static Vector3 Speed(Good what, bool isStrong, float turn, float up, float power)
    {
        float high = Mathf.Clamp(up + Mathf.Lerp(18f, 40f, Heavy(what)), -80f, 80f) * Mathf.Deg2Rad, fast = Fast(what, isStrong) * Mathf.Lerp(Weakest, 1f, Mathf.Clamp01(power));
        return new Vector3(Mathf.Sin(turn * Mathf.Deg2Rad) * Mathf.Cos(high), Mathf.Sin(high), Mathf.Cos(turn * Mathf.Deg2Rad) * Mathf.Cos(high)) * fast;
    }

    // Seconds that he lies there, and how far the noise of it goes.
    public static float Dazes(Good what) => Mathf.Lerp(1.5f, 3f, Heavy(what));
    public static float Heard(Good what) => Mathf.Lerp(8f, 20f, Heavy(what));

    // ---- The way

    // Home is where whoever throws stands: there it lies when there is nowhere else. Round is half as thick as the thing, wide is the floor it wants.
    public static Flight Plan(IThrowWorld world, Good what, RoomSpot from, Vector3 speed, float round, float wide, RoomSpot home, out RoomSpot lands)
    {
        var flight = new Flight { Round = round };
        lands = Fly(world, flight, from.Room, from.At, speed, 0f, 0f, Bounces(what), Lively(what), wide, home);
        return flight;
    }

    // It hit somebody after so many seconds: it falls down before him.
    public static void Stop(IThrowWorld world, Flight flight, float after, float wide, RoomSpot home, out RoomSpot lands)
    {
        RoomSpot at = At(flight, after);
        Vector3 speed = SpeedAt(flight, after);
        flight.Parts.RemoveAll(p => p.Begins >= after);
        lands = Fly(world, flight, at.Room, at.At, new Vector3(-speed.x * 0.15f, 0.6f, -speed.z * 0.15f), after, speed.magnitude, 0, 0.5f, wide, home);
    }

    static int PartAt(Flight flight, float after)
    {
        int part = flight.Parts.Count - 1;
        while (part > 0 && flight.Parts[part].Begins > after) part--;
        return part;
    }

    // The middle of it.
    public static RoomSpot At(Flight flight, float after)
    {
        FlightPart part = flight.Parts[PartAt(flight, after)];
        float t = Mathf.Clamp(after, part.Begins, flight.Lasts) - part.Begins;
        return new RoomSpot(part.Room, Place(part.From, part.Speed, t));
    }

    static Vector3 SpeedAt(Flight flight, float after)
    {
        FlightPart part = flight.Parts[PartAt(flight, after)];
        return part.Speed + Down * (after - part.Begins);
    }

    static Vector3 Place(Vector3 from, Vector3 speed, float t) => from + speed * t + Down * (t * t / 2f);

    static RoomSpot Fly(IThrowWorld world, Flight flight, int room, Vector3 at, Vector3 speed, float time, float hard, int bounces, float lively, float wide, RoomSpot home)
    {
        float round = flight.Round, t = 0f;
        int hits = 0;
        Vector3 from = at;
        Begin();
        while (time + t < Longest)
        {
            Vector3 to = Place(from, speed, t + Step);
            float part = Meets(world, room, at, to, round, out Vector3 normal, out int port);
            if (part >= 1f)
            {
                (at, t) = (to, t + Step);
                continue;
            }
            t += Step * part;
            at = Place(from, speed, t);
            Vector3 now = speed + Down * t;
            if (port >= 0)
            {
                int behind = world.Behind(room, port, out int other);
                NpcGround here = world.Ground(room), there = world.Ground(behind);
                Vector3 inside = HunterRules.Through(there, other, here, port, at);
                (speed, at, room, hard) = (HunterRules.Through(there, other, here, port, at + now) - inside, inside, behind, 0f);
                Next();
                continue;
            }
            float into = -Vector3.Dot(now, normal);
            hard = Mathf.Max(0f, into);
            if (++hits > MostHits) break;
            Vector3 along = now + normal * into;
            at += normal * Skin;
            if (normal.y > IsFloor)
            {
                if (bounces-- <= 0 || into < Lies) break;
                speed = along * FloorAlong + normal * (into * FloorBack * lively);
            }
            else speed = along * WallAlong + normal * (Mathf.Max(into * lively, 0.3f) * WallBack);
            Next();
        }
        time += t;
        Vector3 low = at + Vector3.down * round;
        if (!Rests(world, room, at, round, wide, out Vector3 floor))
        {
            // It rolls off, to where somebody can take it.
            if (!NearestFloor(world, room, at, round, wide, out floor))
            {
                if (room != home.Room)
                {
                    // Nowhere in that room: it never came there.
                    flight.Parts.Clear();
                    (room, from, time) = (home.Room, home.At + Vector3.up * (EyeHigh * 0.8f), 0f);
                    at = from;
                }
                floor = home.At;
            }
            Vector3 end = floor + Vector3.up * round;
            float takes = Mathf.Clamp(0.25f + 0.16f * (end - at).magnitude, 0.25f, 1.2f);
            (from, speed, hard) = (at, (end - at) / takes - Down * (takes / 2f), Mathf.Min(hard, 1f));
            Begin();
            time += takes;
            hard = 1.5f;
        }
        else if ((floor - low).magnitude > 0.005f)
        {
            // The last centimetres.
            (from, speed, hard) = (at, (floor - low) / 0.1f - Down * 0.05f, 0f);
            Begin();
            time += 0.1f;
        }
        (flight.Lasts, flight.Hard) = (time, hard);
        return new RoomSpot(room, floor);

        void Begin() => flight.Parts.Add(new FlightPart { Room = room, From = from, Speed = speed, Begins = time, Hard = hard });

        void Next()
        {
            time += t;
            (from, t) = (at, 0f);
            Begin();
        }
    }

    // The first thing on this short way, as a part of it; 1 when there is nothing. With port when it is an open doorway.
    static float Meets(IThrowWorld world, int room, Vector3 a, Vector3 b, float round, out Vector3 normal, out int port)
    {
        float first = 1f;
        (normal, port) = (Vector3.up, -1);
        Vector3 way = b - a;
        float length = way.magnitude;
        foreach (NpcBox box in world.Solids(room))
        {
            // Far away: most of them.
            float reach = box.Half.x + box.Half.y + box.Half.z + round * 2f + length;
            if ((box.Middle - a).sqrMagnitude > reach * reach || !Cuts(box, a, way, round, out float part, out Vector3 side) || part >= first) continue;
            (first, normal) = (part, side);
        }
        NpcGround ground = world.Ground(room);
        for (int i = 0; i < ground.Ports.Length; i++)
        {
            Vector3 outward = ground.PortsOut[i];
            float going = Vector3.Dot(way, outward);
            if (going <= 0f) continue;
            float from = Vector3.Dot(a - ground.Ports[i], outward);
            if (from > Past) continue;
            bool isOpen = world.Behind(room, i, out _) >= 0 && world.IsDoorOpen(room, i);
            float part = Mathf.Max(0f, ((isOpen ? 0f : -Leaf - round) - from) / going);
            // Somebody stands against the shut door.
            if (part >= first) continue;
            Vector3 off = a + way * part - ground.Ports[i];
            if (Mathf.Abs(off.x * outward.z - off.z * outward.x) > HoleHalf || off.y < -0.3f || off.y > HoleHigh) continue;
            (first, normal, port) = (part, -outward, isOpen ? i : -1);
        }
        // Never further than the room goes, also where a wall is missing.
        world.Size(room, out Vector3 low, out Vector3 high);
        for (int i = 0; i < 3; i++)
        {
            if (Mathf.Abs(way[i]) < 1e-6f) continue;
            float part = Mathf.Max(0f, ((way[i] > 0f ? high[i] + Outside : low[i] - Outside) - a[i]) / way[i]);
            if (part >= first) continue;
            Vector3 side = Vector3.zero;
            side[i] = way[i] > 0f ? -1f : 1f;
            (first, normal, port) = (part, side, -1);
        }
        return first;
    }

    // A box that is so much thicker on all sides. From inside it one only comes out.
    static bool Cuts(NpcBox box, Vector3 from, Vector3 way, float round, out float part, out Vector3 side)
    {
        (part, side) = (0f, Vector3.up);
        Vector3 start = from - box.Middle;
        float first = float.NegativeInfinity, last = 1f, deep = float.PositiveInfinity;
        Vector3 nearest = Vector3.up, enters = Vector3.up;
        bool isInside = true;
        if (!Slab(box.X, box.Half.x + round) || !Slab(box.Y, box.Half.y + round) || !Slab(box.Z, box.Half.z + round)) return false;
        if (isInside)
        {
            // It leaves by the nearest side, and stops when it goes deeper.
            (part, side) = (0f, nearest);
            return Vector3.Dot(way, nearest) < 0f;
        }
        (part, side) = (first, enters);
        return first >= 0f && first <= last;

        bool Slab(Vector3 axis, float half)
        {
            float at = Vector3.Dot(start, axis), go = Vector3.Dot(way, axis);
            if (Mathf.Abs(at) > half) isInside = false;
            else
            {
                // Of a side that it only just touches it never goes in, also not at a corner.
                float inside = half - Mathf.Abs(at) - (at * go < 0f && half - Mathf.Abs(at) < Touches ? 1000f : 0f);
                if (inside < deep) (deep, nearest) = (inside, at < 0f ? -axis : axis);
            }
            if (Mathf.Abs(go) < 1e-7f) return Mathf.Abs(at) <= half;
            float a = (-half - at) / go, b = (half - at) / go;
            if (Mathf.Min(a, b) > first) (first, enters) = (Mathf.Min(a, b), go > 0f ? -axis : axis);
            last = Mathf.Min(last, Mathf.Max(a, b));
            return first <= last;
        }
    }

    // ---- Where it lies

    // Nothing in between.
    public static bool IsClear(IThrowWorld world, int room, Vector3 a, Vector3 b)
    {
        foreach (NpcBox box in world.Solids(room)) if (Cuts(box, a, b - a, 0f, out float part, out _) && part < 1f) return false;
        return true;
    }

    static bool IsInside(IThrowWorld world, int room, Vector3 place)
    {
        foreach (NpcBox box in world.Solids(room))
        {
            Vector3 off = place - box.Middle;
            if (Mathf.Abs(Vector3.Dot(off, box.X)) < box.Half.x && Mathf.Abs(Vector3.Dot(off, box.Y)) < box.Half.y && Mathf.Abs(Vector3.Dot(off, box.Z)) < box.Half.z) return true;
        }
        return false;
    }

    // How high the floor really is here; the ground only knows it every 25 cm. False when there is nothing below it.
    static bool Lowered(IThrowWorld world, int room, ref Vector3 floor)
    {
        Vector3 above = floor + Vector3.up * 0.5f, way = Vector3.down * 0.9f;
        float first = 1f;
        foreach (NpcBox box in world.Solids(room)) if (Cuts(box, above, way, 0f, out float part, out Vector3 side) && side.y > IsFloor && part > 0f && part < first) first = part;
        if (first >= 1f) return false;
        floor = above + way * first;
        return true;
    }

    // Where it stopped, when that is a floor, or something as high as a table that somebody can get at.
    static bool Rests(IThrowWorld world, int room, Vector3 at, float round, float wide, out Vector3 floor)
    {
        Vector3 low = at + Vector3.down * round;
        NpcGround ground = world.Ground(room);
        floor = low;
        if (world.IsForbidden(new RoomSpot(room, low))) return false;
        if (ground.Stands(low, Mathf.Clamp(wide, 0.12f, 0.3f), out Vector3 stands) && Mathf.Abs(stands.y - low.y) < 0.25f)
        {
            floor = new Vector3(low.x, stands.y, low.z);
            return Lowered(world, room, ref floor) && Mathf.Abs(floor.y - low.y) < 0.3f && !IsInside(world, room, floor + Vector3.up * (round + 0.02f));
        }
        // Really on it, and not past its edge.
        return Lowered(world, room, ref floor) && Mathf.Abs(floor.y - low.y) < 0.08f && IsAtHand(world, room, floor, round);
    }

    // Somebody who stands on the floor sees it and gets to it.
    public static bool IsAtHand(IThrowWorld world, int room, Vector3 place, float round)
    {
        NpcGround ground = world.Ground(room);
        for (float far = 0.4f; far <= Beside; far += 0.3f)
            for (int i = 0; i < 12; i++)
                for (float down = 0.3f; down <= Table; down += 0.7f)
                {
                    float turn = i * 30f * Mathf.Deg2Rad;
                    if (!ground.Stands(place + new Vector3(Mathf.Sin(turn) * far, -down, Mathf.Cos(turn) * far), 0.3f, out Vector3 feet)) continue;
                    if (place.y - feet.y > Table || place.y < feet.y - 0.5f) continue;
                    if (IsClear(world, room, feet + Vector3.up * EyeHigh, place + Vector3.up * (round + 0.05f))) return true;
                }
        return false;
    }

    // First a floor with nothing in between, else any floor of this room where somebody can come.
    static bool NearestFloor(IThrowWorld world, int room, Vector3 at, float round, float wide, out Vector3 floor)
    {
        NpcGround ground = world.Ground(room);
        floor = at;
        for (int pass = 0; pass < 2; pass++)
            for (float far = 0f; far < (pass == 0 ? 4f : Furthest); far += 0.25f)
                for (int i = 0; i < (far == 0f ? 1 : 16); i++)
                    for (float down = 0f; down < 5f; down += 0.7f)
                    {
                        float turn = i * 22.5f * Mathf.Deg2Rad;
                        if (!ground.Stands(at + new Vector3(Mathf.Sin(turn) * far, -down, Mathf.Cos(turn) * far), Mathf.Clamp(wide, 0.2f, 0.3f), out Vector3 found)) continue;
                        if (world.IsForbidden(new RoomSpot(room, found)) || !Lowered(world, room, ref found) || IsInside(world, room, found + Vector3.up * (round + 0.02f))) continue;
                        if (pass == 0 && !IsClear(world, room, at, found + Vector3.up * (round + 0.1f))) continue;
                        floor = found;
                        return true;
                    }
        return false;
    }

    // ---- Who is hit

    // The middle of the thing against somebody who stands on these feet.
    public static bool IsHit(RoomSpot thing, float round, RoomSpot feet, float wide, float high)
    {
        if (thing.Room != feet.Room) return false;
        Vector3 off = thing.At - feet.At;
        return off.y > -round && off.y < high + round && new Vector2(off.x, off.z).magnitude < wide + round;
    }
}
