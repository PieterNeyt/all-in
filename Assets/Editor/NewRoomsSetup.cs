using System.Linq;
using UnityEditor;
using UnityEngine;
using static RoomPuzzleSetup;

// Editor: what lives in the orangery, in the theatre and in the wedding hall, and the mirror on the floor of the ballroom. Called by NightSetup.
public static class NewRoomsSetup
{
    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

    public static void Add(Room[] rooms)
    {
        Roots(rooms[NightRooms.NumberOf(Orangery.Name)]);
        Trap(rooms[NightRooms.NumberOf(Orangery.Name)]);
        Curtain(rooms[NightRooms.NumberOf(JesterTheatre.Name)]);
        Polish(rooms[NightRooms.NumberOf(Ballroom.Name)]);
        Guests(rooms[NightRooms.NumberOf(WeddingHall.Name)]);
        Guest(rooms[NightRooms.NumberOf(JesterTheatre.Name)]);
    }

    static void Roots(Room room)
    {
        var roots = Place(room.transform, "Roots", Orangery.Tree, Quaternion.identity).gameObject.AddComponent<OrangeryRoots>();
        Transform root = Place(roots.transform, "Root", Vector3.zero, Quaternion.identity);
        root.gameObject.AddComponent<MeshRenderer>().sharedMaterial = Model.Clay();
        (roots.Room, roots.Tree, roots.Edge, roots.Root) = (room, roots.transform, Orangery.BedHalf, root.gameObject.AddComponent<MeshFilter>());
    }

    static void Trap(Room room)
    {
        Transform plant = Put(OrangeryBeds.TrapName, room.transform, Orangery.EastBed + OrangeryBeds.TrapAt, Quaternion.identity);
        var trap = plant.gameObject.AddComponent<SlowTrap>();
        (trap.Room, trap.Left, trap.Right) = (room, Of(plant, OrangeryBeds.LeftLobe), Of(plant, OrangeryBeds.RightLobe));
    }

    static void Curtain(Room room)
    {
        var curtain = Place(room.transform, "Curtain", Vector3.zero, Quaternion.identity).gameObject.AddComponent<TheatreCurtain>();
        curtain.Room = room;
        curtain.Halves = new[] { -1f, 1f }.Select(side => Put(TheatreThings.CurtainName, curtain.transform, V(side * (TheatreThings.CurtainWide + 0.3f), JesterTheatre.StageHigh + JesterTheatre.OpenHigh - 0.12f, JesterTheatre.FrameZ + JesterTheatre.FrameDeep + 0.16f), Quaternion.Euler(0f, side < 0f ? 0f : 180f, 0f))).ToArray();
        Transform mirror = Put(TheatreThings.MirrorName, curtain.transform, V(0f, JesterTheatre.StageHigh, 7.1f), Quaternion.Euler(0f, 180f, 0f));
        (curtain.Head, curtain.Shine) = (Of(mirror, TheatreThings.HeadPart), Of(mirror, TheatreThings.ShinePart));
        curtain.Beam = Beam(curtain.Head);
        Box(Group(room, "Solid"), "Mirror on the stage", mirror.localPosition + V(0f, 0.7f, 0f), V(0.45f, 1.4f, 0.45f), Quaternion.identity);
    }

    static void Polish(Room room)
    {
        const string path = Model.Folder + "/Polish.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null) AssetDatabase.CreateAsset(material = new Material(Shader.Find("All In/Polish")) { enableInstancing = true }, path);
        var film = Put(BallroomThings.PolishName, room.transform, V(0f, 0.004f, 0f), Quaternion.identity).GetComponentInChildren<MeshRenderer>();
        (film.sharedMaterial, film.shadowCastingMode) = (material, UnityEngine.Rendering.ShadowCastingMode.Off);
    }

    static void Guests(Room room)
    {
        var guests = Place(room.transform, "Wax guests", Vector3.zero, Quaternion.identity).gameObject.AddComponent<WaxGuests>();
        Transform things = Group(room, "Things");
        guests.Room = room;
        guests.Heads = things.GetComponentsInChildren<Transform>(true).Where(t => t.name == WeddingThings.HeadPart).ToArray();
        guests.Cake = Of(things, WeddingThings.CakePart);
    }

    static void Guest(Room room)
    {
        (Vector3 at, float turn)[] seats = TheatreCrowd.LooseSeats;
        var guest = Put(TheatreCrowd.Loose, room.transform, seats[0].at, Quaternion.Euler(0f, seats[0].turn, 0f)).gameObject.AddComponent<TheatreGuest>();
        Transform all = Place(room.transform, "Seats of the loose guest", Vector3.zero, Quaternion.identity);
        (guest.Room, guest.Seats) = (room, seats.Select((s, i) => Place(all, "Seat " + (i + 1), s.at, Quaternion.Euler(0f, s.turn, 0f))).ToArray());
    }

    // What a candle mirror throws; whoever turns it switches it on.
    public static Light Beam(Transform head)
    {
        var beam = Place(head, "Beam", V(0f, 0f, 0.16f), Quaternion.identity).gameObject.AddComponent<Light>();
        (beam.type, beam.range, beam.spotAngle, beam.innerSpotAngle, beam.color, beam.intensity, beam.shadows, beam.enabled) = (LightType.Spot, 16f, 17f, 11f, new Color(1f, 0.8f, 0.52f), 60f, LightShadows.None, false);
        return beam;
    }
}
