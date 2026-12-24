using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;

// The rooms of Castle.unity with their boxes, ports and doors, and Moving without its sounds: the real rules and the real doors.
public class SimRoom
{
    public string Name;
    public int Number;
    public Transform Root;
    public readonly List<BoxCollider> Boxes = new List<BoxCollider>();
    public readonly List<Transform> Ports = new List<Transform>();
    public readonly List<Door> Doors = new List<Door>();
    public NpcRoomGround Ground;
    public Vector3 Low, High;

    // Where it stands.
    public void Bake()
    {
        foreach (BoxCollider box in Boxes) box.Bake();
        Ground.Move(Root.position, Root.eulerAngles.y);
    }
}

public class World
{
    static readonly string[] Names = { "Hall", "Bedroom", "Arched corridor", "Library", "Shrinking corridor", "BathHouse", null, null, "Clock room", "Portrait gallery", null, "Entrance corridor", null };
    static readonly string[] PortNames = { "Previous", "Next", "Hall" }, HallPorts = { "Door Left", "Door Right", "Door UpperLeft", "Door UpperRight" };

    public readonly SimRoom[] Rooms = new SimRoom[Names.Length];
    public CastleRules Rules;
    public CastleState State => Rules.State;
    // Small furniture stands for what can be discovered.
    public readonly List<Transform> Things = new List<Transform>();
    readonly List<BoxCollider> leaves = new List<BoxCollider>();
    Player[] bodies;
    (int, int, int, int) arranged = (-1, -1, -1, -1);

    static Vector3 V(string[] p, int i) => new Vector3(F(p[i]), F(p[i + 1]), F(p[i + 2]));
    static float F(string s) => float.Parse(s, CultureInfo.InvariantCulture);

    public World(string[] lines)
    {
        for (int i = 0; i < Names.Length; i++) if (Names[i] != null) Rooms[i] = Read(lines, i);
    }

    // Another evening in the same castle.
    public void Begin(Player[] bodies, int start, int hour)
    {
        this.bodies = bodies;
        Physics.Forget();
        foreach (SimRoom room in Rooms)
        {
            if (room == null) continue;
            foreach (Door door in room.Doors) door.Show(default, true);
            room.Root.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        }
        Rules = new CastleRules(new CastleState { IsBegun = true, Room = start, Hour = hour, Struck = hour, Clock = hour, Visited = 1 << start });
        Arrange();
    }

    SimRoom Read(string[] lines, int number)
    {
        string name = Names[number];
        var room = new SimRoom { Name = name, Number = number, Root = new GameObject(name).transform };
        var solids = new List<NpcBox>();
        var leafLines = new List<string[]>();
        var seen = new HashSet<string>();
        int things = 0;
        foreach (string line in lines)
        {
            string[] p = line.Split('|');
            if (p[0] != "box" || p[1] != name || !seen.Add(line)) continue;
            Vector3 x = V(p, 3), y = V(p, 6), z = V(p, 9), at = V(p, 12), middle = V(p, 15), half = V(p, 18);
            if (p[2].StartsWith("Leaf")) { leafLines.Add(p); continue; }
            Vector3 centre = at + x * middle.x + y * middle.y + z * middle.z, size = new Vector3(x.magnitude * half.x, y.magnitude * half.y, z.magnitude * half.z) * 2f;
            var part = new GameObject("Box " + p[2]);
            part.transform.SetParent(room.Root, false);
            part.transform.SetLocalPositionAndRotation(centre, Quaternion.LookRotation(z, y));
            var box = part.AddComponent<BoxCollider>();
            box.size = size;
            room.Boxes.Add(box);
            solids.Add(new NpcBox { Middle = centre, Half = size / 2f, X = x.normalized, Y = y.normalized, Z = z.normalized });
            if (things < 8 && centre.y > 0.3f && centre.y < 1.7f && Mathf.Max(size.x, size.z) < 1.4f && Mathf.Max(size.x, size.z) > 0.25f && p[2] != "Jamb")
            {
                Things.Add(part.transform);
                things++;
            }
            if (size.x > 2f && size.z > 2f) (room.Low, room.High) = (Vector3.Min(room.Low, centre - size / 2f), Vector3.Max(room.High, centre + size / 2f));
        }
        string[] names = number == 0 ? HallPorts : PortNames;
        foreach (string port in names)
        {
            string[] p = Array.Find(lines, l => l.StartsWith($"port|{name}|{port}|")).Split('|');
            float leafIn = number == 0 ? 0.38f : 0.605f;
            Vector3 outwards = V(p, 6), at = V(p, 3) + (number == 0 ? outwards * leafIn : Vector3.zero);
            var here = new GameObject(port).transform;
            here.SetParent(room.Root, false);
            here.SetLocalPositionAndRotation(at, Quaternion.LookRotation(outwards));
            room.Ports.Add(here);

            var door = new GameObject("Door " + port).AddComponent<Door>();
            door.transform.SetParent(room.Root, false);
            door.transform.SetPositionAndRotation(here.TransformPoint(0f, 0f, -leafIn), here.rotation);
            (door.Opening, door.ShutsAfter, door.IsOneWay, door.Decides, door.SwingTime) = (number == 0 ? new Vector2(1.8f, 2.9f) : new Vector2(2.4f, 3f), 0f, true, false, 0.7f);
            door.Voice = door.gameObject.AddComponent<AudioSource>();
            door.Creaks = new AudioClip[1];
            var own = new List<Transform>();
            foreach (string[] l in leafLines)
            {
                if ((V(l, 12) - door.transform.localPosition).magnitude > 1.7f) continue;
                var leaf = new GameObject("Leaf").transform;
                leaf.SetParent(door.transform, false);
                leaf.SetPositionAndRotation(V(l, 12), Quaternion.LookRotation(V(l, 9), V(l, 6)));
                var box = leaf.gameObject.AddComponent<BoxCollider>();
                (box.center, box.size) = (V(l, 15), V(l, 18) * 2f);
                room.Boxes.Add(box);
                leaves.Add(box);
                own.Add(leaf);
            }
            door.Leaves = own.ToArray();
            Life.Wake(door);
            room.Doors.Add(door);
        }
        room.Ground = new NpcRoomGround(name, solids, room.Ports.ConvertAll(p => p.localPosition).ToArray(), room.Ports.ConvertAll(p => p.localRotation * Vector3.forward).ToArray());
        return room;
    }

    public SimRoom Here => Rooms[State.Room];
    public SimRoom Behind => State.Port >= 0 && State.Behind >= 0 ? Rooms[State.Behind] : null;
    public Door Front => State.Port >= 0 ? Here.Doors[State.Port] : null;
    public Door Back => Behind?.Doors[State.BehindPort];

    // A real room behind it, that is in this world.
    public bool Leads(int room, int port)
    {
        int behind = CastleRules.Behind(room, port, State.Hour, out _);
        return behind >= 0 && Rooms[behind] != null && !CastleRules.IsLocked(State, room, port);
    }

    // As Moving.Decide and Moving.Show.
    public void Tick(float delta)
    {
        if (State.Clock > 22.5f && State.Port < 0) (State.Clock, State.Struck, State.Hour) = (Ring.Evening, Ring.Evening, Ring.Evening);
        bool isShut = true, isNear = false, isIn = false, isFirst = false, isSecond = false;
        if (State.Port >= 0)
        {
            Door front = Front, back = Back;
            isShut = front.IsShut && back.IsShut;
            isIn = front.IsSomebodyIn() || back.IsSomebodyIn();
            Transform at = Here.Ports[State.Port];
            (isFirst, isSecond) = (at.InverseTransformPoint(bodies[0].transform.position).z > 0f, at.InverseTransformPoint(bodies[1].transform.position).z > 0f);
            foreach (Player body in bodies) isNear |= Vector3.Distance(body.transform.position, at.position) < 2.5f;
        }
        Rules.Tick(delta, isShut, isNear, isIn, isFirst, isSecond);
        // The hour struck in between: behind it is stone now, which is not in this world.
        if (State.Port >= 0 && Behind == null) State.Port = -1;
        var now = (State.Room, State.Port, State.Behind, State.BehindPort);
        if (now != arranged) Arrange();
        foreach (SimRoom room in new[] { Here, Behind })
            for (int i = 0; room != null && i < room.Doors.Count; i++)
            {
                bool isOpen = State.IsOpen && State.Port >= 0 && (room == Here ? i == State.Port : i == State.BehindPort);
                Door door = room.Doors[i];
                if (door.Now.IsOpen == isOpen) continue;
                if (!isOpen && State.IsSlammed) door.Hurry();
                door.Show(new Door.State { IsOpen = isOpen });
            }
    }

    public void MoveDoors()
    {
        Life.Update(Front);
        Life.Update(Back);
        foreach (Door door in new[] { Front, Back }) if (door != null) foreach (Transform leaf in door.Leaves) leaf.GetComponent<BoxCollider>().Bake();
    }

    void Arrange()
    {
        arranged = (State.Room, State.Port, State.Behind, State.BehindPort);
        SimRoom behind = Behind;
        if (behind != null)
        {
            Transform own = behind.Ports[State.BehindPort], to = Here.Ports[State.Port], room = behind.Root;
            Quaternion turn = to.rotation * Quaternion.Euler(0f, 180f, 0f) * Quaternion.Inverse(Quaternion.Inverse(room.rotation) * own.rotation);
            Vector3 inside = room.InverseTransformPoint(own.position);
            room.SetPositionAndRotation(to.position - turn * inside, turn);
        }
        Physics.All.Clear();
        foreach (SimRoom room in new[] { Here, behind })
        {
            if (room == null) continue;
            room.Bake();
            Physics.All.AddRange(room.Boxes);
        }
        foreach (Player body in bodies) Physics.All.Add(body.GetComponent<CharacterController>());
    }
}
