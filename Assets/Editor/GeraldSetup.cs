using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// Editor: Gerald at the window of the bedroom, his tools, the locks on the doors and the front door. For whoever builds the scene.
public static class GeraldSetup
{

    [MenuItem("Hotel/Parts/Gerald models")]
    static void MakeModels() => Debug.Log(Models());

    // Everything he needs in Assets/Models. After this the scene, which points at it.
    public static string Models()
    {
        GameObject[] made = ShopReal.Tools().Concat(ShopOdds.All()).Append(CompassModel.Make()).Append(BodyChartModel.Make()).Concat(KettleModels.All()).Concat(Ingredients.All()).Concat(GeraldShop.All()).Concat(GreatLock.All()).Concat(ToothModel.All()).Concat(GeraldParts.All()).ToArray();
        return string.Join("\n", made.Select(m => Model.Report(m, 40000)));
    }

    static Good GoodOf(string name) => Enumerable.Range(1, Goods.Count - 1).Select(i => (Good)i).First(g => Goods.Of(g).Name == name);

    static GameObject Load(string name)
    {
        var model = AssetDatabase.LoadAssetAtPath<GameObject>($"{Model.Folder}/{name}.prefab");
        return model != null ? model : throw new InvalidOperationException($"There is no model {name}: make the models of Gerald first.");
    }

    static Transform Put(string name, Transform parent)
    {
        var made = (GameObject)PrefabUtility.InstantiatePrefab(Load(name), parent);
        made.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
        return made.transform;
    }

    static Transform Part(Transform root, string name) => root.GetComponentsInChildren<Transform>(true).First(t => t.name == name);

    static BoxCollider Solid(GameObject on, Vector3 middle, Vector3 size)
    {
        var solid = on.AddComponent<BoxCollider>();
        (solid.center, solid.size) = (middle, size);
        return solid;
    }

    static Bounds BoundsOf(Transform root)
    {
        MeshFilter[] parts = root.GetComponentsInChildren<MeshFilter>();
        Bounds all = parts[0].sharedMesh.bounds;
        foreach (MeshFilter part in parts) all.Encapsulate(part.sharedMesh.bounds);
        return all;
    }

    static Light Lamp(string name, Transform parent, Vector3 place, float range, float intensity, Color color)
    {
        var light = new GameObject(name).AddComponent<Light>();
        light.transform.SetParent(parent, false);
        light.transform.localPosition = place;
        (light.type, light.range, light.intensity, light.color, light.shadows) = (LightType.Point, range, intensity, color, LightShadows.None);
        return light;
    }

    static Sparks AddSparks(Transform parent, Transform ground, Vector3 place, int count, float speed, float lasts)
    {
        var sparks = new GameObject("Sparks").AddComponent<Sparks>();
        sparks.transform.SetParent(parent, false);
        sparks.transform.localPosition = place;
        (sparks.One, sparks.Ground, sparks.Count, sparks.Speed, sparks.Lasts) = (Put("Lock spark", sparks.transform), ground, count, speed, lasts);
        return sparks;
    }

    // After LootSetup, because the basket shows the same things as Bags.
    public static void Add(House house, Crew crew)
    {
        AddShop(house.Rooms[NightRing.Bedroom], UnityEngine.Object.FindAnyObjectByType<Bags>().Models);
        var tools = new GameObject("Tools").AddComponent<Tools>();
        tools.transform.SetParent(crew.transform, false);
        tools.Thermal = Thermal();
        ItemsSetup.Add(crew);
        new GameObject("Skills").AddComponent<Skills>().transform.SetParent(crew.transform, false);
        house.gameObject.AddComponent<Locks>();
        var acts = new GameObject("Lock acts").AddComponent<LockActs>();
        acts.transform.SetParent(crew.transform, false);
        (acts.Sparks, acts.Flame) = (AddSparks(acts.transform, acts.transform, Vector3.zero, 44, 2.6f, 0.9f), Put("Lock flame", acts.transform));
        foreach (House.RoomDoor one in house.Doors) AddLock(one.Door.transform, one.Room, one.Port);
        AddMouths(crew);
        AddGreatDoor(house.Rooms[NightRing.Hall].transform);
        GrowthSetup.AddPlaces(house);
    }

    static VolumeProfile Thermal()
    {
        const string path = "Assets/Settings/Goggles.asset";
        AssetDatabase.DeleteAsset(path);
        var profile = ScriptableObject.CreateInstance<VolumeProfile>();
        AssetDatabase.CreateAsset(profile, path);
        T Effect<T>() where T : VolumeComponent
        {
            var effect = profile.Add<T>();
            AssetDatabase.AddObjectToAsset(effect, profile);
            return effect;
        }
        var color = Effect<ColorAdjustments>();
        // HeatSight makes it blue; this only opens the eyes in the dark.
        color.postExposure.Override(1.8f);
        var ring = Effect<Vignette>();
        ring.intensity.Override(0.52f);
        ring.smoothness.Override(0.35f);
        var grain = Effect<FilmGrain>();
        grain.intensity.Override(0.5f);
        grain.response.Override(0.3f);
        EditorUtility.SetDirty(profile);
        AssetDatabase.SaveAssets();
        return profile;
    }

    static void AddShop(Room bedroom, GameObject[] goods)
    {
        Transform root = new GameObject("Gerald").transform;
        root.SetParent(bedroom.transform, false);
        root.SetLocalPositionAndRotation(GeraldShop.InBedroom, Quaternion.Euler(0f, GeraldShop.TurnInBedroom, 0f));
        Transform he = Put("Gerald at the window", root), stall = Put("Gerald stall", root), night = Put("Gerald night", root);
        var shop = root.gameObject.AddComponent<Shop>();
        (shop.Room, shop.Coins, shop.Tin) = (bedroom, Part(stall, "Money coins"), Part(stall, "Money tin"));
        ShopSetup.Add(shop, goods);
        shop.Wares = GeraldShop.Wares.Select(w =>
        {
            Transform thing = Put(w.name, root);
            thing.SetLocalPositionAndRotation(w.at, Quaternion.Euler(0f, w.turn, 0f));
            Bounds size = BoundsOf(thing);
            Solid(thing.gameObject, size.center, Vector3.Max(size.size, Vector3.one * 0.08f));
            var ware = thing.gameObject.AddComponent<Ware>();
            (ware.Good, ware.Tag) = (GoodOf(w.name), Part(stall, "Tag " + w.name).gameObject);
            return ware;
        }).ToArray();
        Solid(Part(stall, "Plank").gameObject, new Vector3(0.09f, GeraldShop.PlankTop - 0.0125f, 0.25f), new Vector3(1.3f, 0.025f, 0.46f));
        Solid(Part(stall, "Crate").gameObject, new Vector3(-0.1f, GeraldShop.CrateTop / 2f, 0.25f), new Vector3(0.66f, GeraldShop.CrateTop, 0.38f));
        Solid(Part(stall, "Bars").gameObject, new Vector3(0f, 2.2f, 0.03f), new Vector3(0.84f, 2f, 0.04f));

        var rain = Part(night, "Rain").gameObject.AddComponent<Rain>();
        rain.High = GeraldShop.RainHigh;

        var face = he.gameObject.AddComponent<Face>();
        face.Find();
        // From below, a little nearer to the middle than the lantern itself, so that both halves of his face are there.
        GeraldMoves moves = GeraldBuild.Moves(he, face, Lamp("Lantern light", root, new Vector3(-0.05f, 1.36f, -0.02f), 3.2f, 1.6f, new Color(1f, 0.62f, 0.3f)));
        he.gameObject.AddComponent<GeraldSenses>().Moves = moves;
        GrowthSetup.AddGrowth(root, he, stall, moves);
        (shop.Gerald, shop.Models) = (moves, goods);
        // The whole window above the goods.
        var poked = new GameObject("Face to poke");
        // Gone when he is.
        poked.transform.SetParent(he, false);
        Solid(poked, new Vector3(0f, 1.65f, 0.05f), new Vector3(0.8f, 0.7f, 0.03f));
        poked.AddComponent<GeraldFace>();

        var mouth = new GameObject("Voice");
        mouth.transform.SetParent(moves.Head, false);
        var voice = mouth.AddComponent<Voice>();
        (voice.Who, voice.Face, voice.Source) = (Speaker.Gerald, face, StorySetup.Sound(mouth, 1.2f));
        // He whispers.
        voice.Source.volume = 0.6f;
    }

    // On every door of every room and of the hall, seen from that room. The place of the door has its z out of the room, as Room.Port has.
    // Any room can lie behind any of them, so all locks hang on all doors.
    static void AddLock(Transform door, int room, int port)
    {
        if (room == NightRing.Bedroom || room == NightRing.Ritual || room == NightRing.Hall && (port == NightRing.Left || port == NightRing.Under)) return;
        var hung = new GameObject("Room lock").AddComponent<RoomLock>();
        hung.transform.SetParent(door, false);
        // Just before the leaves.
        hung.transform.SetLocalPositionAndRotation(Vector3.back * 0.1f, Quaternion.Euler(0f, 180f, 0f));
        (hung.Room, hung.Port) = (room, port);
        hung.Glow = Lamp("Glow", hung.transform, new Vector3(0f, 1.5f, 0.5f), 5f, 0f, Color.white);
        hung.Glow.enabled = false;
        Transform seal = Put("Lock seal", hung.transform), weld = Put("Lock weld", hung.transform), planks = Put("Lock planks", hung.transform);
        (hung.Hangs[0], hung.Hangs[1], hung.Hangs[2], hung.Signs) = (seal.gameObject, weld.gameObject, planks.gameObject, Part(seal, "Signs lit"));
        Solid(planks.gameObject, new Vector3(0f, 1.6f, 0.1f), new Vector3(2.7f, 3.2f, 0.14f));
        hung.Hangs[Locks.Mouth] = new GameObject("Mouth to feed");
        hung.Hangs[Locks.Mouth].transform.SetParent(hung.transform, false);
        Solid(hung.Hangs[Locks.Mouth], new Vector3(0f, 1.45f, 0.12f), new Vector3(2.9f, 2.9f, 0.36f));
        foreach (Transform one in new[] { seal, weld }) Solid(one.gameObject, new Vector3(0f, 1.45f, 0.03f), new Vector3(1.9f, 2.9f, 0.06f));
    }

    // One for every door that its room can have.
    static void AddMouths(Crew crew)
    {
        var all = new GameObject("Tooth mouths").AddComponent<ToothMouths>();
        all.transform.SetParent(crew.transform, false);
        all.Mouths = Enumerable.Range(0, NightRing.Ports(Locks.MouthRoom)).Select(_ => Put(ToothModel.Name, all.transform).GetComponent<ToothMouth>()).ToArray();
    }

    // On the front door of the great hall. Hall: the room itself, with its model below it.
    static void AddGreatDoor(Transform hall)
    {
        // The old game says there that it does not move, and has a wall in it.
        Transform old = hall.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "Front door");
        if (old != null) UnityEngine.Object.DestroyImmediate(old.gameObject);
        BoxCollider wall = hall.GetComponentsInChildren<BoxCollider>(true).First(b => b.name == "Wall" && Mathf.Abs(b.transform.localPosition.z) < 0.1f && Mathf.Abs(b.transform.localPosition.x) < b.size.z / 2f);
        // As far as the ways out beside it.
        const float DoorHalf = 2.2f;
        float middle = wall.transform.localPosition.x;
        foreach (float side in new[] { -1f, 1f })
        {
            BoxCollider beside = UnityEngine.Object.Instantiate(wall, wall.transform.parent);
            beside.name = "Wall";
            float end = wall.size.z / 2f + side * middle;
            beside.transform.localPosition += Vector3.right * (side * (end + DoorHalf) / 2f - middle);
            beside.size = new Vector3(wall.size.x, wall.size.y, end - DoorHalf);
        }
        UnityEngine.Object.DestroyImmediate(wall.gameObject);
        var front = new GameObject("Great door").AddComponent<GreatDoor>();
        front.transform.SetParent(hall, false);
        Transform porch = Put("Great door porch", front.transform);
        front.PorchSolid = new GameObject("Porch solid");
        front.PorchSolid.transform.SetParent(porch, false);
        Solid(front.PorchSolid, new Vector3(0f, -0.06f, -1.9f), new Vector3(5.8f, 0.12f, 3.8f));
        Solid(front.PorchSolid, new Vector3(0f, 2f, -3.8f), new Vector3(5.8f, 4f, 0.2f));
        // Up to the leaves that stand open there: nobody gets his eyes in one.
        foreach (float side in new[] { -1f, 1f }) Solid(front.PorchSolid, new Vector3(side * 2.5f, 2f, -1.95f), new Vector3(0.9f, 4f, 3.7f));
        front.PorchSolid.SetActive(false);
        front.Ties = Put("Great door ties", front.transform);
        (front.LeafL, front.LeafR) = (Part(hall, "Door L"), Part(hall, "Door R"));
        front.Bomb = new GameObject("Bomb at the door").transform;
        front.Bomb.SetParent(front.transform, false);
        front.Bomb.localPosition = BombRun.AtDoor + Vector3.up * 0.9f;
        front.Solid = Solid(front.gameObject, new Vector3(0f, 2f, 0.2f), new Vector3(4.4f, 4f, 0.44f));
        front.FuseSparks = AddSparks(front.Bomb, front.transform, Vector3.zero, 10, 0.9f, 0.3f);
        front.Sparks = AddSparks(front.transform, front.transform, new Vector3(0f, 1.3f, 0.5f), 60, 11f, 1.1f);
        front.Flash = Lamp("Flash", front.transform, new Vector3(0f, 1.6f, 0.9f), 26f, 0f, new Color(1f, 0.74f, 0.42f));
        front.Flash.enabled = false;
    }
}
