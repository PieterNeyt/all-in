using System.Linq;
using UnityEditor;
using UnityEngine;

// Editor: the course of the night in the scene that NightSetup makes: the places of the key, the stare in the hall, the great clock, whoever is caught, dies and comes back, and the words. The hooks come later, see HookSetup.
// After the doors, the crew and The Demon are there. Places are those of the room, see Bedroom.Plan and HallPlaces.
public static class NightBegin
{
    // By number of the body: the wide ones outside.
    static readonly float[] Across = { -0.92f, -0.22f, 0.22f, 0.92f };
    const float Pillow = 3.9f, Mattress = 0.87f;

    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

    public static void Add(House house, Crew crew)
    {
        Transform bedroom = house.Rooms[NightRing.Bedroom].transform, hall = house.Rooms[NightRing.Hall].transform;
        var root = new GameObject("Course of the night");
        root.AddComponent<NightWords>();
        root.AddComponent<NightClock>().Clock = CastleSetup.Named(hall, "Great clock").GetComponent<Midnight>();
        root.AddComponent<HourClock>();
        root.AddComponent<Spectate>();
        CircleSetup.Add(root.AddComponent<Ritual>(), house.Rooms[NightRing.Ritual]);
        var scene = root.AddComponent<RitualScene>();
        (scene.Bones, scene.Beam, scene.Cloud) = (RitualBones.Make(), RitualBones.Beam(), RitualBones.Cloud());
        scene.Jars = house.Rooms[NightRing.Ritual].GetComponentsInChildren<Transform>(true).Where(t => t.name.StartsWith("Loose jar")).ToArray();
        // It copies him as he stands on The hunter.
        var blow = Object.FindAnyObjectByType<Hunter>(FindObjectsInactive.Include).gameObject.AddComponent<LastBlow>();
        blow.Pool = AssetDatabase.LoadAssetAtPath<GameObject>($"{Model.Folder}/Blood pool.prefab");
        root.AddComponent<Whistles>();
        root.AddComponent<HourScream>().Clips = HourSound.Clips();

        var key = Child("Night key", bedroom, Vector3.zero, 0f).gameObject.AddComponent<NightKey>();
        key.Model = Put("Puzzle key", key.transform, Vector3.zero, 0f).gameObject;
        Box(key.Model.transform, V(0f, 0.04f, 0f), V(0.16f, 0.1f, 0.3f));
        key.Spots = Places(bedroom);

        var stare = root.AddComponent<NightStare>();
        (stare.Him, stare.DarkDoor) = (Object.FindAnyObjectByType<DemonLook>(FindObjectsInactive.Include) ?? throw new System.InvalidOperationException("The Demon has to stand in the scene first."), NightRing.Right);
        // In front of the reception desk, and he stands where the big clock on the floor ends, before the red doors.
        stare.Starts = Enumerable.Range(0, Crew.Most).Select(i => Child($"Stare from {i}", hall, V(-4.5f, 0.03f, 6.2f + i * 1.2f), 90f)).ToArray();
        // The planks of GeraldSetup.AddLock hang around this place; DemonWorm is measured from it.
        (stare.Stands, stare.Planks) = (Child("He stands", hall, V(2f, 0f, 8.1f), -90f), Child("The planks", hall, V(12.93f, 0f, 8f), 90f));
        root.AddComponent<NightWorm>().Stare = stare;

        var tied = root.AddComponent<NightTied>();
        tied.Heads = Across.Select((x, i) => Child($"Head {i}", bedroom, V(x, Mattress, Pillow), 180f)).ToArray();
        tied.Beside = Across.Select((x, i) => Child($"Beside the bed {i}", bedroom, V(x * 1.4f, 0.03f, 0.5f), 180f)).ToArray();
        // Each goes along to the hook where its body hangs.
        tied.Ropes = Enumerable.Range(0, Crew.Most).Select(i =>
        {
            var rope = Child($"Night ropes {i}", bedroom, Vector3.zero, 0f).gameObject.AddComponent<TiedRope>();
            rope.Body = i;
            Box(rope.transform, V(0f, 1.2f, 0f), V(0.5f, 1.8f, 0.5f));
            // Drawn by TiedKnot, in the world.
            var cords = new GameObject("Cords", typeof(MeshFilter), typeof(MeshRenderer));
            cords.transform.SetParent(rope.transform, false);
            rope.Cords = cords.GetComponent<MeshRenderer>();
            rope.Cords.sharedMaterial = Model.Clay();
            return rope;
        }).ToArray();
        var (knots, poses, freer) = (root.AddComponent<Knots>(), root.AddComponent<TiedPoses>(), root.AddComponent<Freer>());
        knots.Tied = tied;
        (poses.Tied, poses.Knots, poses.Freer, poses.Walkers) = (tied, knots, freer, crew.Bodies.Select(b => b.GetComponentInChildren<Walker>(true)).ToArray());
        (freer.Poses, freer.Knots) = (poses, knots);
        foreach (TiedRope rope in tied.Ropes) rope.Freer = freer;

        // On the inside of the right leaf. They were drawn from 1.01 to 2.24 m on a door in one piece.
        Door scratched = house.Doors.First(d => d.Room == NightRing.Bedroom && d.Port == NightRing.ToHall).Door;
        HalfDoors.Divide(CastleSetup.Named(Put("Night scratches", scratched.Leaves[1], V(-2.245f, 0f, 0f), 0f), "Scratches"), scratched.Folds[1]);
    }

    // In the order of NightState.KeyPlace: nightstand, desk drawer, wardrobe, under the rug, under the bed, in the vent, in a pillow, behind a painting, in a coat, in a shoe, under a plank, in a box on the cabinet.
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

        Transform pillow = Put("Night pillow", bedroom, V(-3.5f, 0.56f, 3.02f), 78f), sack = CastleSetup.Named(pillow, "Pillow");
        Box(sack, Vector3.zero, V(0.56f, 0.16f, 0.32f));
        KeySpot inPillow = Spot(pillow, 6, "Shake", "Cloth slides", sack, V(0f, 0.1f, -0.1f), V(-65f, 0f, 0f), Child("Key in the pillow", bedroom, V(-3.36f, 0.5f, 3.05f), 10f));

        Transform painting = Put("Night painting", bedroom, V(2.75f, 1.65f, -4.46f), 0f), frame = CastleSetup.Named(painting, "Frame");
        Box(frame, V(0.25f, 0f, 0.02f), V(0.5f, 0.64f, 0.05f));
        KeySpot behindPainting = Spot(painting, 7, "Look behind", "Creak", frame, Vector3.zero, V(0f, -110f, 0f), Hung("Key behind the painting", bedroom, V(2.75f, 1.62f, -4.44f)));

        Transform coat = Put("Hideout coat", bedroom, V(-2.85f, 0f, -4.46f), 0f), front = CastleSetup.Named(coat, "Flap");
        Box(front, V(-0.27f, 1.15f, 0.06f), V(0.5f, 1.1f, 0.14f));
        KeySpot inCoat = Spot(coat, 8, "Search", "Cloth slides", front, Vector3.zero, V(0f, 115f, 0f), Hung("Key in the coat", bedroom, V(-2.89f, 1.15f, -4.375f)));

        Transform shoe = CastleSetup.Named(bedroom, "Bedroom shoe"), sneaker = CastleSetup.Named(shoe, "Shoe");
        Box(sneaker, V(0f, 0.06f, 0f), V(0.14f, 0.14f, 0.3f));
        KeySpot inShoe = Spot(shoe, 9, "Shake", "Shoe pat", sneaker, V(0.1f, 0.05f, 0f), V(0f, 0f, -100f), Child("Key in the shoe", bedroom, V(0.62f, 0.01f, 1.58f), 120f));

        Transform planks = Put("Night planks", bedroom, V(-2.1f, 0f, -2.3f), 24f), loose = CastleSetup.Named(planks, "Loose");
        Box(loose, V(0f, 0.012f, 0.35f), V(0.18f, 0.04f, 0.7f));
        KeySpot underPlank = Spot(planks, 10, "Lift", "Wood knock", loose, Vector3.zero, V(-75f, 0f, 0f), Child("Key under the plank", planks, V(0f, 0.008f, 0.02f), 0f));

        // Only to stand below the box.
        Transform cabinet = Put("Hideout low cabinet", bedroom, V(5.46f, 0f, -2.75f), 270f);
        Box(cabinet, V(0f, 0.36f, 0.25f), V(0.82f, 0.72f, 0.5f));
        Transform chest = Put("Hideout box", bedroom, V(5.36f, 0.72f, -2.75f), 262f), cover = CastleSetup.Named(chest, "Lid");
        Box(chest, V(0f, 0.1f, 0.13f), V(0.38f, 0.2f, 0.26f));
        KeySpot inBox = Spot(chest, 11, "Open", "Wood knock", cover, Vector3.zero, V(-95f, 0f, 0f), Child("Key in the box", chest, V(0f, 0.03f, 0.13f), 90f));
        return new[] { inStand, inDesk, inWardrobe, underRug, underBed, inVent, inPillow, behindPainting, inCoat, inShoe, underPlank, inBox };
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

    // Against a wall that looks along +z, the bow up.
    static Transform Hung(string name, Transform parent, Vector3 place)
    {
        Transform child = Child(name, parent, place, 0f);
        child.localRotation = Quaternion.Euler(90f, 0f, 0f);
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
