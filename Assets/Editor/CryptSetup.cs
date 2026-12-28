using System;
using System.Linq;
using UnityEditor;
using UnityEngine;

// Editor: gives the crypt in the scene its cords, bells and sleepers, and everything of them for when they wake up. Called by NightSetup, after RoomScenery.
public static class CryptSetup
{
    public static void Add(Room room, int number)
    {
        Transform things = room.transform.Find("Things");
        Crypt.Sleeper[] sleepers = Crypt.Sleepers;
        // The sleepers are the first things of the plan.
        Transform[] beds = Enumerable.Range(0, sleepers.Length).Select(things.GetChild).ToArray();
        for (int i = 0; i < beds.Length; i++) if (beds[i].name != CryptThings.SleeperName(sleepers[i].Model)) throw new InvalidOperationException($"{room.Name}: thing {i} is {beds[i].name} and no sleeper. Make the room again.");
        var crypt = room.gameObject.AddComponent<CryptSleepers>();
        (crypt.Number, crypt.Room) = (number, room);
        (crypt.From, crypt.To) = (Array.ConvertAll(sleepers, s => s.From), Array.ConvertAll(sleepers, s => s.To));
        (crypt.Heads, crypt.Blankets) = (Array.ConvertAll(beds, b => CastleSetup.Named(b, "Head")), Array.ConvertAll(beds, b => CastleSetup.Named(b, "Blanket")));
        crypt.Bells = Enumerable.Range(0, sleepers.Length).Select(i => CastleSetup.Named(things, $"Bell {i}")).ToArray();
        crypt.GuestHead = CastleSetup.Named(things, "Guest head");
        crypt.Beds = Array.ConvertAll(sleepers, s => new VampireBed { At = s.At, Turn = s.Turn, Aside = -CryptThings.LidSide(s.Model) });
        crypt.Trays = Array.ConvertAll(sleepers, s => s.Tray);
        crypt.Looks = beds.Select((bed, i) => Awake(crypt, room, bed, i)).ToArray();
        var trail = new GameObject("Blood trail").AddComponent<BloodTrail>();
        trail.Drop = Load("Blood pool small");
        crypt.Shared = room.GetComponentsInChildren<HidePlace>(true).First(h => h.Leaf != null && h.Leaf.IsChildOf(CastleSetup.Named(things, CryptThings.DoubleModel)));
    }

    // Turns of the lid from shut to open.
    const float LidOpens = 104f;

    static GameObject Load(string model) => AssetDatabase.LoadAssetAtPath<GameObject>($"{Model.Folder}/{model}.prefab") ?? throw new InvalidOperationException($"There is no model {model}.");

    static VampireLook Awake(CryptSleepers crypt, Room room, Transform bed, int i)
    {
        Transform rig = CastleSetup.Put(VampireModel.Name, room.transform);
        rig.name = $"Vampire {i}";
        var look = bed.gameObject.AddComponent<VampireLook>();
        (look.Rig, look.Skirt) = (rig, CastleSetup.Named(rig, "Skirt").GetComponent<MeshFilter>());
        look.Asleep = Array.ConvertAll(new[] { "Arm", "Blanket", "Head" }, name => CastleSetup.Named(bed, name).gameObject);
        look.Cast = CastleSetup.Named(bed, "Cast").gameObject;
        look.Drop = Load(VampireModel.DropName);
        // Only the first sleeper of every model has something to say, see RoomScenery.
        look.Poke = bed.GetComponentsInChildren<Collider>(true).FirstOrDefault(c => c.name == "Touch the sleeper");
        look.Lies = Nearest(room, "Sleeper", bed);
        Transform lid = CastleSetup.Named(bed, "Lid");
        Bounds shape = lid.GetComponent<MeshFilter>().sharedMesh.bounds;
        var solid = lid.gameObject.AddComponent<BoxCollider>();
        (solid.center, solid.size) = (shape.center, shape.size);
        look.Lid = lid.gameObject.AddComponent<CoffinLid>();
        (look.Lid.Crypt, look.Lid.Which, look.Lid.Open) = (crypt, i, -CryptThings.LidSide(Crypt.Sleepers[i].Model) * LidOpens);
        lid.localRotation = Quaternion.Euler(0f, 0f, look.Lid.Open);
        rig.gameObject.SetActive(false);
        look.Cast.SetActive(false);
        return look;
    }

    static Collider Nearest(Room room, string name, Transform bed) =>
        room.GetComponentsInChildren<BoxCollider>(true).Where(c => c.name == name).OrderBy(c => (Middle(c) - bed.position).sqrMagnitude).First();
    static Vector3 Middle(BoxCollider box) => box.transform.TransformPoint(box.center);
}
