using System;
using System.Collections.Generic;
using UnityEngine;

// Which rooms stand around the one somebody is in, against which door, and where. Knows no scene, only the doorways and the size of every room.
// First what can be seen: through open doors, at most two in a row. Then the rooms behind the shut doors, so that they can be heard.
public class HousePlan
{
    public const int Deepest = 2;
    // Rooms that only touch do not stand in each other, and neither do two that share the half metre of their outer walls.
    const float Touching = 0.05f, Walls = 0.55f;

    public struct Place
    {
        // Its own door stands against that door of From. For the room itself From is -1.
        public int Room, Port, From, FromPort, Deep;
        public bool IsShown;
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
    }

    // This room and everything behind its doors, none of it in another one; what lies behind two of them only stands at one at a time. Further on rooms may stand in each other: no eye sees both.
    public bool FitsAround(int[] order, int room)
    {
        Places.Clear();
        Places.Add(new Place { Room = room, Port = -1, From = -1, FromPort = -1 });
        for (int port = 0; port < NightRing.Ports(room); port++)
        {
            int behind = NightRing.Behind(order, room, port, out int own);
            if (behind == NightRing.Stone) continue;
            Place place = Joined(Places[0], port, behind, own);
            foreach (Place other in Places) if (other.Room != behind && Overlap(place, other)) return false;
            Places.Add(place);
        }
        return true;
    }

    // The same for everything that can stand here at all, up to two doors away: on the way back all doors of the road are open at once.
    public bool FitsFar(int[] order, int room)
    {
        Make(room, order, (_, _) => true);
        for (int i = 0; i < Places.Count; i++) for (int k = 0; k < i; k++) if (Overlap(Places[i], Places[k])) return false;
        return true;
    }

    void Add(Place from, int[] order, Func<int, int, bool> isOpen, bool isShown)
    {
        for (int port = 0; port < NightRing.Ports(from.Room); port++)
        {
            int room = NightRing.Behind(order, from.Room, port, out int own);
            if (room == NightRing.Stone || isOpen(from.Room, port) != isShown || IndexOf(room) >= 0) continue;
            Place place = Joined(from, port, room, own);
            place.IsShown = isShown;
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

    Bounds SizeOf(Place place)
    {
        Bounds own = sizes[place.Room];
        bool isAcross = Mathf.Abs(Mathf.DeltaAngle(place.Turn, 0f)) is > 45f and < 135f;
        return new Bounds(place.At + Turned(own.center, place.Turn), isAcross ? new Vector3(own.size.z, own.size.y, own.size.x) : own.size);
    }

    // Two doors away, in the room behind another door of the room somebody is in.
    public bool IsInTheWay(int room)
    {
        int at = IndexOf(room);
        return at >= 0 && Places[at].Deep == Deepest && Places.Exists(other => other.Deep == 1 && Overlap(Places[at], other));
    }

    // Nothing stands on this ground any more, and neither does what is behind it. Seen from the room somebody is in.
    public void Clear(Bounds ground)
    {
        for (int i = Places.Count - 1; i > 0; i--)
            if (Places[i].Room != NightRing.Ritual && SizeOf(Places[i]).Intersects(ground)) Places.RemoveAt(i);
        for (int i = 1; i < Places.Count; i++)
            if (IndexOf(Places[i].From) < 0) Places.RemoveAt(i--);
    }

    // The box of the witch room comes up in that of the hall, the room itself does not.
    bool Overlap(Place a, Place b)
    {
        if (a.Room == NightRing.Ritual || b.Room == NightRing.Ritual) return false;
        Bounds first = SizeOf(a);
        first.Expand(-2f * new Vector3(Walls, Touching, Walls));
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
