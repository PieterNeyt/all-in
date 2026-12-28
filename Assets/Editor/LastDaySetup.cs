using System.Linq;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

// Editor: the mirrored bedroom at the end of the last day, with doors of its own, and what runs that day. Called last by NightSetup, so that nothing of an ordinary night looks for a place in there.
public static class LastDaySetup
{
    // In the mirrored room itself: the soul cage, with its front to the middle of the room.
    static readonly Vector3 CagePlace = new Vector3(3.9f, 0f, 3.1f);
    const float CageTurn = 225f;

    public static void Add(House house, Mesh dark)
    {
        Room bedroom = house.Rooms[NightRing.Bedroom], room = Mirrored(bedroom);
        house.Rooms[NightRing.Mirror] = room;
        house.Doors = house.Doors.Concat(Enumerable.Range(0, NightRing.Ports(NightRing.Mirror)).Select(port => NightSetup.NewDoor(room, NightRing.Mirror, port, dark))).ToArray();
        room.transform.position = Vector3.down * (1000f + 100f * NightRing.Mirror);

        var day = new GameObject("The last day");
        day.AddComponent<LastDay>();
        day.AddComponent<LastDayMood>();
        day.AddComponent<LastDayMusic>();
        Transform maid = CastleSetup.Put("Cleaning lady", day.transform);
        maid.name = "Cleaning lady of the road";
        maid.gameObject.SetActive(false);
        MirrorDoorSetup.Add(day);
        Object.FindAnyObjectByType<LordTurning>().Hole = WindowHole.Prefab;
        day.AddComponent<RoadSights>().Maid = maid.GetComponent<MaidLook>();
    }

    // Out of the room as it was made: its doorways, its collision and its light. All that is seen is copied when the day begins.
    static Room Mirrored(Room bedroom)
    {
        Room room = CastleSetup.Load("Bedroom");
        Transform root = room.transform, solid = root.Find("Solid"), ports = root.Find("Ports");
        (room.name, room.Name) = ("Mirrored bedroom", "Mirrored bedroom");
        foreach (Transform port in ports) port.SetLocalPositionAndRotation(MirrorRoom.Mirrored(port.localPosition), MirrorRoom.Mirrored(port.localRotation));
        BoxCollider[] boxes = solid.GetComponentsInChildren<BoxCollider>();
        foreach (BoxCollider box in boxes) MirrorRoom.Mirrored(box, root, root).transform.SetParent(solid, true);
        foreach (BoxCollider box in boxes) Object.DestroyImmediate(box.gameObject);
        foreach (Transform part in root.Cast<Transform>().Where(t => t != solid && t != ports).ToArray()) Object.DestroyImmediate(part.gameObject);

        var light = room.GetComponent<RoomLight>();
        var bounced = bedroom.GetComponent<RoomLight>();
        (light.IsMirrored, light.Gain, light.Least) = (true, bounced.Gain, bounced.Least);
        Light moon = bedroom.Lamps.First(l => l.name == "Moon");
        var made = Object.Instantiate(moon, root);
        made.name = "Moon";
        made.transform.SetLocalPositionAndRotation(MirrorRoom.Mirrored(bedroom.transform.InverseTransformPoint(moon.transform.position)), MirrorRoom.Mirrored(Quaternion.Inverse(bedroom.transform.rotation) * moon.transform.rotation));
        room.Lamps = new[] { made };

        var mirror = room.gameObject.AddComponent<MirrorRoom>();
        (mirror.Room, mirror.Bedroom, mirror.Glass, mirror.Bomb, mirror.Cage) = (room, bedroom, Point("Glass", root), Point("Mirrored bomb", root), Point("Soul cage", root));
        mirror.Glass.localScale = new Vector3(-1f, 1f, 1f);
        mirror.Cage.SetLocalPositionAndRotation(CagePlace, Quaternion.Euler(0f, CageTurn, 0f));
        Transform bomb = CastleSetup.Named(bedroom.transform, MirrorRoom.BombName);
        mirror.Bomb.SetLocalPositionAndRotation(MirrorRoom.Mirrored(bedroom.transform.InverseTransformPoint(bomb.position)), MirrorRoom.Mirrored(Quaternion.Inverse(bedroom.transform.rotation) * bomb.rotation));
        return room;
    }

    static Transform Point(string name, Transform parent)
    {
        Transform point = new GameObject(name).transform;
        point.SetParent(parent, false);
        return point;
    }
}
