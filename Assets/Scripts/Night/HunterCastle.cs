using System;
using System.Collections.Generic;
using UnityEngine;

// The castle as the rules of the hunter see it. Everything in places of the rooms themselves, because they stand elsewhere on every computer.
public class HunterCastle : IHunterWorld
{
    // How far before a place he stands, and the part of the range of a lamp where somebody is well lit.
    const float Before = 0.85f, WellLit = 0.4f;

    readonly House house;
    readonly HunterSight[] sights;
    readonly HidePlace[][] hides;
    readonly HunterPlace[][] places;
    readonly (Vector3 at, float range)[][] lamps;

    public HunterCastle(House house)
    {
        this.house = house;
        (sights, hides, places, lamps) = (new HunterSight[Rooms], new HidePlace[Rooms][], new HunterPlace[Rooms][], new (Vector3, float)[Rooms][]);
        for (int i = 0; i < Rooms; i++)
        {
            Room room = house.Rooms[i];
            // Before any loot lies there or a dark curtain hangs in a door.
            if (room != null) sights[i] = new HunterSight(Solids(room));
            hides[i] = room == null ? Array.Empty<HidePlace>() : room.GetComponentsInChildren<HidePlace>(true);
            places[i] = new HunterPlace[hides[i].Length];
            for (int k = 0; k < places[i].Length; k++)
            {
                Transform at = hides[i][k].transform;
                places[i][k] = new HunterPlace { Code = HunterPlace.CodeOf(i, k), OneIn = hides[i][k].OneIn, Front = room.transform.InverseTransformPoint(at.TransformPoint(Vector3.forward * Before)), Middle = room.transform.InverseTransformPoint(at.position) };
            }
            Light[] lights = room == null ? Array.Empty<Light>() : Array.FindAll(room.GetComponentsInChildren<Light>(true), l => l.type != LightType.Directional);
            lamps[i] = Array.ConvertAll(lights, l => (room.transform.InverseTransformPoint(l.transform.position), l.range));
        }
    }

    public int CodeOf(HidePlace hide)
    {
        for (int i = 0; i < Rooms; i++)
        {
            int which = Array.IndexOf(hides[i], hide);
            if (which >= 0) return HunterPlace.CodeOf(i, which);
        }
        throw new ArgumentException($"{hide.name} is in no room of the castle.");
    }

    public HidePlace HideOf(int code) => hides[HunterPlace.RoomOf(code)][code % HunterPlace.PerRoom];
    public RoomSpot FrontOf(int code) => new RoomSpot(HunterPlace.RoomOf(code), places[HunterPlace.RoomOf(code)][code % HunterPlace.PerRoom].Front);

    public int Rooms => house.Rooms.Length;
    public NpcGround Ground(int room) => house.Rooms[room] == null ? null : house.Ground(room);
    public void Size(int room, out Vector3 low, out Vector3 high) => (low, high) = (house.Rooms[room].Bounds.min, house.Rooms[room].Bounds.max);
    public int Behind(int room, int port, out int behindPort) => house.Behind(room, port, out behindPort);
    public bool IsDoorOpen(int room, int port) => house.IsDoorOpen(room, port);
    public void Open(int room, int port) => house.Open(room, port, true);
    public List<(int room, int port)> Way(int from, int to) => house.Way(from, to);
    public bool IsClear(int room, Vector3 a, Vector3 b) => sights[room].IsClear(a, b);
    public IReadOnlyList<NpcBox> Solids(int room) => sights[room].Boxes;
    public IReadOnlyList<HunterPlace> Places(int room) => places[room];

    // The candles are out in the last minute, and on a dark night always.
    public bool IsLit(int room, Vector3 at) => Night.Now.State.Left > DialRules.Last && !Night.Now.IsNow(NightEvent.Dark) && Array.Exists(lamps[room], l => (l.at - at).magnitude < l.range * WellLit);

    static IEnumerable<NpcBox> Solids(Room room)
    {
        Transform inside = room.transform;
        foreach (BoxCollider box in inside.GetComponentsInChildren<BoxCollider>())
            if (!box.isTrigger && box.GetComponentInParent<Door>() == null)
                yield return new NpcBox
                {
                    Middle = inside.InverseTransformPoint(box.transform.TransformPoint(box.center)), Half = Vector3.Scale(box.size, box.transform.lossyScale) / 2f,
                    X = inside.InverseTransformDirection(box.transform.right), Y = inside.InverseTransformDirection(box.transform.up), Z = inside.InverseTransformDirection(box.transform.forward),
                };
    }
}
