using System.Linq;
using UnityEngine;

// Editor: the course of the night in the scene that NightSetup makes: the places of the key, the stare in the hall, the great clock, the ropes on the bed and the words.
// After the doors, the crew and The Demon are there. Places are those of the room, see Bedroom.Plan and HallPlaces.
public static class NightBegin
{
    // By number of the body: the wide ones outside.
    static readonly float[] Across = { -0.92f, -0.22f, 0.22f, 0.92f };
    const float Pillow = 3.9f, Mattress = 0.87f, Chest = 0.45f;

    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

    public static void Add(House house, Crew crew)
    {
        Transform bedroom = house.Rooms[NightRing.Bedroom].transform, hall = house.Rooms[NightRing.Hall].transform;
        var root = new GameObject("Course of the night");
        root.AddComponent<NightWords>();
        root.AddComponent<NightClock>().Clock = CastleSetup.Named(hall, "Great clock").GetComponent<Midnight>();

        var key = Child("Night key", bedroom, Vector3.zero, 0f).gameObject.AddComponent<NightKey>();
        key.Model = Put("Puzzle key", key.transform, Vector3.zero, 0f).gameObject;
        Box(key.Model.transform, V(0f, 0.04f, 0f), V(0.16f, 0.1f, 0.3f));
        key.Spots = Places(bedroom);

        var stare = root.AddComponent<NightStare>();
        (stare.Him, stare.DarkDoor) = (Object.FindAnyObjectByType<DemonLook>(FindObjectsInactive.Include) ?? throw new System.InvalidOperationException("The Demon has to stand in the scene first."), NightRing.Right);
        // In front of the reception desk, and he stands where the big clock on the floor ends, before the red doors.
        stare.Starts = Enumerable.Range(0, Crew.Most).Select(i => Child($"Stare from {i}", hall, V(-4.5f, 0.03f, 6.2f + i * 1.2f), 90f)).ToArray();
        // The planks of GeraldSetup.AddLock hang around this place; DemonWorm is measured from it.
        (stare.Stands, stare.Planks) = (Child("He stands", hall, V(5f, 0f, 8.1f), -90f), Child("The planks", hall, V(12.93f, 0f, 8f), 90f));
        root.AddComponent<NightWorm>().Stare = stare;

        var tied = root.AddComponent<NightTied>();
        tied.Heads = Across.Select((x, i) => Child($"Head {i}", bedroom, V(x, Mattress, Pillow), 180f)).ToArray();
        tied.Beside = Across.Select((x, i) => Child($"Beside the bed {i}", bedroom, V(x * 1.4f, 0.03f, 0.5f), 180f)).ToArray();
        tied.Ropes = Across.Select((x, i) =>
        {
            var rope = Put($"Night ropes {i}", bedroom, V(x, Mattress, Pillow - Chest), 180f).gameObject.AddComponent<TiedRope>();
            rope.Body = i;
            Box(rope.transform, V(0f, 0.18f, 0.25f), V(0.44f, 0.36f, 1f));
            rope.gameObject.SetActive(false);
            return rope;
        }).ToArray();
        root.AddComponent<Knots>().Tied = tied;
        var poses = root.AddComponent<TiedPoses>();
        (poses.Tied, poses.Walkers) = (tied, crew.Bodies.Select(b => b.GetComponentInChildren<Walker>(true)).ToArray());

        // On the inside of the right leaf. They were drawn from 1.01 to 2.24 m on a door in one piece.
        Door scratched = house.Doors.First(d => d.Room == NightRing.Bedroom && d.Port == NightRing.ToHall).Door;
        HalfDoors.Divide(CastleSetup.Named(Put("Night scratches", scratched.Leaves[1], V(-2.245f, 0f, 0f), 0f), "Scratches"), scratched.Folds[1]);
    }

    // In the order of NightState.KeyPlace: nightstand, desk drawer, wardrobe, under the rug, under the bed, in the vent.
    static KeySpot[] Places(Transform bedroom)
    {
        Transform stand = Put("Night drawer", bedroom, V(-2f, 0.565f, 4.1f), 0f), drawer = CastleSetup.Named(stand, "Drawer");
        Box(drawer, V(0f, 0f, 0.05f), V(0.29f, 0.11f, 0.16f));
        KeySpot inStand = Spot(stand, 0, "Open", "Wood knock", drawer, V(0f, 0f, -0.17f), Vector3.zero, Child("Key", drawer, V(0f, -0.032f, 0.075f), 90f));

        Transform desk = Put("Night desk drawer", bedroom, V(3.1f, 0.68f, 3.845f), 0f), wide = CastleSetup.Named(desk, "Drawer");
        Box(wide, V(0f, 0f, 0f), V(0.54f, 0.09f, 0.12f));
        KeySpot inDesk = Spot(desk, 1, "Open", "Wood knock", wide, V(0f, 0f, -0.24f), Vector3.zero, Child("Key", wide, V(0f, -0.03f, 0.115f), 90f));

        Transform leaf = CastleSetup.Named(bedroom, "Wardrobe door L");
        // It stands ajar already; its solid goes along now.
        CastleSetup.Named(CastleSetup.Named(bedroom, "Solid"), "Wardrobe door").SetParent(leaf, true);
        KeySpot inWardrobe = Spot(leaf, 2, "Open", "Creak", leaf, Vector3.zero, V(0f, -70f, 0f), Child("Key in the wardrobe", bedroom, V(3.87f, 0.19f, -3.93f), 90f));

        Transform corner = CastleSetup.Named(CastleSetup.Named(bedroom, "Bedroom rug"), "Corner");
        Bounds bounds = corner.GetComponent<MeshFilter>().sharedMesh.bounds;
        Box(corner, bounds.center, Vector3.Max(bounds.size, Vector3.one * 0.05f));
        KeySpot underRug = Spot(corner, 3, "Lift", "Rug lifted", corner, Vector3.zero, V(Bedroom.RugLift, 0f, 0f), Child("Key under the rug", bedroom, V(2.4f, 0.014f, 0.3f), 40f));

        Transform crate = Put("Night box", bedroom, V(-0.5f, 0f, 1.75f), 0f), box = CastleSetup.Named(crate, "Box");
        Box(box, V(0f, 0.1f, -0.3f), V(0.54f, 0.2f, 0.03f));
        KeySpot underBed = Spot(crate, 4, "Pull out", "Crate pushed", box, V(0f, 0f, -0.5f), Vector3.zero, Child("Key", box, V(0f, 0.034f, -0.17f), 60f));

        Transform vent = Put("Vent", bedroom, V(-1.95f, 1.6f, -4.46f), 0f), lid = CastleSetup.Named(vent, "Lid");
        vent.localScale = Vector3.one * 0.55f;
        Box(lid, V(0.485f, 0f, 0f), V(0.95f, 0.95f, 0.06f));
        KeySpot inVent = Spot(vent, 5, "Open", "Vent lid", lid, Vector3.zero, V(0f, -115f, 0f), Child("Key in the vent", bedroom, V(-1.95f, 1.385f, -4.4f), 90f));
        return new[] { inStand, inDesk, inWardrobe, underRug, underBed, inVent };
    }

    static KeySpot Spot(Transform on, int number, string verb, string heard, Transform lid, Vector3 shift, Vector3 turned, Transform rest)
    {
        var spot = on.gameObject.AddComponent<KeySpot>();
        (spot.Number, spot.Verb, spot.Heard, spot.Lid, spot.Shift, spot.Turned, spot.Rest) = (number, verb, heard, lid, shift, turned, rest);
        return spot;
    }

    static Transform Child(string name, Transform parent, Vector3 place, float turn)
    {
        Transform child = new GameObject(name).transform;
        child.SetParent(parent, false);
        child.SetLocalPositionAndRotation(place, Quaternion.Euler(0f, turn, 0f));
        return child;
    }

    static Transform Put(string model, Transform parent, Vector3 place, float turn)
    {
        Transform item = CastleSetup.Put(model, parent);
        item.SetLocalPositionAndRotation(place, Quaternion.Euler(0f, turn, 0f));
        return item;
    }

    static void Box(Transform on, Vector3 middle, Vector3 size)
    {
        var box = on.gameObject.AddComponent<BoxCollider>();
        (box.center, box.size) = (middle, size);
    }
}
