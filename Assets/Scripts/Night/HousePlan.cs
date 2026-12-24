using System;
using System.Collections.Generic;
using UnityEngine;

// Which rooms stand around the one somebody is in, against which door, and where. Knows no scene, only the doorways and the size of every room.
// First what can be seen: through open doors, at most two in a row. Then the rooms behind the shut doors, so that they can be heard.
public class HousePlan
{
    const int Deepest = 2;
    // Walls that only touch do not stand in the way.
    const float Touching = 0.3f;
    // Whoever goes through a door reaches this far past it before the room there is his.
    static readonly Vector3 Passing = new Vector3(2.6f, 2.2f, 1.2f);

    public struct Place
    {
        // Its own door stands against that door of From. For the room itself From is -1.
        public int Room, Port, From, FromPort, Deep;
        public bool IsShown;
        // It stands across another open door of the room somebody is in: unseen, but he would walk against it.
        public bool IsInTheWay;
        // Seen from the room somebody is in.
        public Vector3 At;
        public float Turn;
    }

    public readonly List<Place> Places = new List<Place>();
    readonly RoomSpot[][] ports;
    readonly Bounds[] sizes;

    // By number, in the room itself.
    public HousePlan(RoomSpot[][] ports, Bounds[] sizes) => (this.ports, this.sizes) = (ports, sizes);

    public int IndexOf(int room)
    {
        for (int i = 0; i < Places.Count; i++) if (Places[i].Room == room) return i;
        return -1;
    }

    public void Make(int here, int[] order, Func<int, int, bool> isOpen)
    {
        Places.Clear();
        Places.Add(new Place { Room = here, Port = -1, From = -1, FromPort = -1, IsShown = true });
        for (int i = 0; i < Places.Count; i++)
            if (Places[i].Deep < Deepest) Add(Places[i], order, isOpen, true);
        Add(Places[0], order, isOpen, false);
        for (int i = 1; i < Places.Count; i++)
        {
            Place place = Places[i];
            for (int port = 0; port < NightRing.Ports(here); port++)
                if (isOpen(here, port) && (place.From != here || place.FromPort != port) && SizeOf(place).Intersects(Way(port))) place.IsInTheWay = true;
            Places[i] = place;
        }
    }

    // Right behind a door of the room somebody is in.
    public Bounds Way(int port)
    {
        RoomSpot at = ports[Places[0].Room][port];
        bool isAcross = Mathf.Abs(Mathf.Sin(at.Turn * Mathf.Deg2Rad)) > 0.5f;
        return new Bounds(at.At + Turned(new Vector3(0f, Passing.y / 2f + 0.1f, Passing.z / 2f + 0.02f), at.Turn), isAcross ? new Vector3(Passing.z, Passing.y, Passing.x) : Passing);
    }

    void Add(Place from, int[] order, Func<int, int, bool> isOpen, bool isShown)
    {
        for (int port = 0; port < NightRing.Ports(from.Room); port++)
        {
            int room = NightRing.Behind(order, from.Room, port, out int own);
            if (room == NightRing.Stone || isOpen(from.Room, port) != isShown || IndexOf(room) >= 0) continue;
            Place place = Joined(from, port, room, own);
            place.IsShown = isShown;
            // Its walls would stand unseen in the way of whoever walks here. What is right behind a door never does.
            if (place.Deep > 1 && Overlap(place, Places[0])) continue;
            Places.Add(place);
        }
    }

    // Port against port, face to face.
    Place Joined(Place from, int port, int room, int own)
    {
        RoomSpot to = ports[from.Room][port], inside = ports[room][own];
        float turn = Mathf.Repeat(from.Turn + to.Turn + 180f - inside.Turn, 360f);
        return new Place { Room = room, Port = own, From = from.Room, FromPort = port, Deep = from.Deep + 1, Turn = turn, At = from.At + Turned(to.At, from.Turn) - Turned(inside.At, turn) };
    }

    // Without Unity itself, so that it can be checked outside it.
    static Vector3 Turned(Vector3 place, float turn)
    {
        float sin = Mathf.Sin(turn * Mathf.Deg2Rad), cos = Mathf.Cos(turn * Mathf.Deg2Rad);
        return new Vector3(place.x * cos + place.z * sin, place.y, place.z * cos - place.x * sin);
    }

    public Bounds SizeOf(Place place)
    {
        Bounds own = sizes[place.Room];
        bool isAcross = Mathf.Abs(Mathf.DeltaAngle(place.Turn, 0f)) is > 45f and < 135f;
        return new Bounds(place.At + Turned(own.center, place.Turn), isAcross ? new Vector3(own.size.z, own.size.y, own.size.x) : own.size);
    }

    public bool Overlap(Place a, Place b)
    {
        Bounds first = SizeOf(a);
        first.Expand(-2f * Touching);
        return first.Intersects(SizeOf(b));
    }

    // What is behind this door of a room that stands here really stands against it.
    public bool IsJoined(int room, int port)
    {
        foreach (Place place in Places)
            if (place.Room == room && place.Port == port || place.From == room && place.FromPort == port) return true;
        return false;
    }
}
