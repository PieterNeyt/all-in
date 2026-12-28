using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

// Hangs the tiny rooms of TinyRooms on the rooms of the castle that stand in a scene, cuts their doorways, and puts down what there is to discover.
// Everything is measured in the room itself, so it does not matter where that stands.
public static class SmallRoomsSetup
{
    const string MeshPath = "Assets/Rooms/Small rooms.asset", ShadowName = "Shadow";
    // How far in front of its wall a doorway still takes away what is solid: pilasters, not furniture.
    const float InFront = 0.12f, Least = 0.01f, CaseWide = 2.28f, CaseDeep = 0.43f;

    static readonly List<Discovery> discoveries = new List<Discovery>();
    static readonly List<string> report = new List<string>();
    static SmallRooms small;
    static Room[] castle;
    static bool hasFile;

    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
    static Quaternion Around(float turn) => Quaternion.Euler(0f, turn, 0f);

    public static string Add(Room[] rooms, Transform viewer)
    {
        TinyRooms.MakeAll();
        AssetDatabase.DeleteAsset(MeshPath);
        hasFile = false;
        discoveries.Clear();
        report.Clear();
        castle = rooms;
        small = new GameObject("Small rooms").AddComponent<SmallRooms>();
        small.Viewer = viewer;
        MakeWay();
        var doors = new List<SmallDoor>();
        foreach (TinyRoom plan in TinyRooms.All) doors.Add(Build(plan));
        Nook();
        small.Doors = doors.ToArray();
        for (int i = 0; i < doors.Count; i++) Touch(doors[i].Solid.gameObject, i);
        Discover();
        small.Discoveries = discoveries.ToArray();
        return string.Join("\n", report);
    }

    // ---- Finding

    static Room RoomOf(string name) => castle.First(r => r != null && r.name == name);

    static Transform Of(Component root, string name) => root.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == name) ?? throw new InvalidOperationException($"{root.name} has no {name}.");

    static Transform Group(Room room, string name) => room.transform.Find(name) ?? throw new InvalidOperationException($"{room.name} has no {name}.");

    static Transform Nearest(Room room, string name, Vector3 place) => Group(room, "Things").GetComponentsInChildren<Transform>(true).Where(t => t.name == name).OrderBy(t => (room.transform.InverseTransformPoint(t.position) - place).sqrMagnitude).First();

    static int Number(string name) => Array.FindIndex(TinyRooms.All, p => p.Name == name);

    // From the plan of a tiny room to the room of the castle.
    static Vector3 In(string tiny, Vector3 place)
    {
        TinyRoom plan = TinyRooms.All[Number(tiny)];
        return plan.At + Around(plan.Yaw) * place;
    }

    // ---- Making

    static Transform Place(Transform parent, string name, Vector3 at, Quaternion turn)
    {
        Transform item = new GameObject(name).transform;
        item.SetParent(parent, false);
        item.SetLocalPositionAndRotation(at, turn);
        return item;
    }

    static GameObject Load(string model) => AssetDatabase.LoadAssetAtPath<GameObject>($"{Model.Folder}/{model}.prefab") ?? throw new FileNotFoundException($"There is no model {model}.");

    static Transform Put(string model, Transform parent, Vector3 at, Quaternion turn)
    {
        Transform item = ((GameObject)PrefabUtility.InstantiatePrefab(Load(model))).transform;
        PrefabUtility.UnpackPrefabInstance(item.gameObject, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        item.SetParent(parent, false);
        item.SetLocalPositionAndRotation(at, turn);
        return item;
    }

    static void Touch(GameObject thing, int number)
    {
        var handle = thing.AddComponent<Handle>();
        (handle.Owner, handle.Number) = (small, number);
    }

    static BoxCollider Box(Transform parent, string name, Bounds bounds)
    {
        var box = Place(parent, name, Vector3.zero, Quaternion.identity).gameObject.AddComponent<BoxCollider>();
        (box.center, box.size) = (bounds.center, bounds.size);
        return box;
    }

    static Mesh Keep(Mesh mesh)
    {
        if (hasFile) AssetDatabase.AddObjectToAsset(mesh, MeshPath);
        else AssetDatabase.CreateAsset(mesh, MeshPath);
        hasFile = true;
        return mesh;
    }

    static void Still(Transform thing)
    {
        foreach (Renderer part in thing.GetComponentsInChildren<Renderer>(true)) part.shadowCastingMode = ShadowCastingMode.Off;
    }

    // ---- What stood where a door comes

    static void MakeWay()
    {
        Room bedroom = RoomOf("Bedroom"), bath = RoomOf("BathHouse"), entrance = RoomOf("Entrance corridor"), gallery = RoomOf("Portrait gallery");
        // Between the stool and the desk.
        Shift(bedroom, "Old books", V(4.97f, 0f, 0.05f));
        Of(Group(bedroom, "Things"), "Old books").localPosition += V(4.97f, 0f, 0.05f);
        // Against the last cubicle.
        Shift(bath, "Basket", V(-0.9f, 0f, 0f));
        Of(Group(bath, "Things"), "BathHouse basket").localPosition += V(-0.9f, 0f, 0f);
        Object.DestroyImmediate(Nearest(entrance, "Entrance corridor banner", V(2.38f, 3.68f, 0f)).gameObject);
        // The leaf hangs in the frame, with its plate on it.
        Transform plate = Of(gallery, "Name plate");
        plate.localPosition += V(0f, 0.32f, 0f);
    }

    static void Shift(Room room, string solid, Vector3 by) => Of(Group(room, "Solid"), solid).localPosition += by;

    // ---- One tiny room

    static SmallDoor Build(TinyRoom plan)
    {
        Room room = RoomOf(plan.Room);
        Transform root = room.transform, own = Place(root, "Small room", plan.At, Around(plan.Yaw)), model = Load(plan.Model).transform;
        foreach (string group in new[] { "Shell", "Hall" }) if (root.Find(group) != null) Cut(root.Find(group), own, plan.Doorway);
        if (plan.Room == "Portrait gallery") Cut(Of(room, "Portrait gallery empty frame"), own, plan.Doorway);
        Bounds way = plan.Doorway;
        way.SetMinMax(V(way.min.x, way.min.y, -InFront), way.max);
        Open(root, own, way);
        Open(root, own, plan.Inside);

        Transform solids = Place(own, "Solid", Vector3.zero, Quaternion.identity);
        foreach (Bounds wall in plan.Shell().Concat(plan.Solids)) Box(solids, "Small wall", wall);
        solids.gameObject.AddComponent<Ground>().Floor = plan.Floor;
        if (plan.Name == "Dead stairs") Ramp(solids, plan);

        MeshPile pile = new MeshPile().Add(MeshOf(model, "Inside"), 0, Matrix4x4.identity);
        foreach (TinyRoom.Prop prop in plan.Props) Melt(pile, prop);
        if (plan.Name == "Watching room") Peephole(room, own, plan, pile);
        Transform inside = Place(own, "Inside", Vector3.zero, Quaternion.identity);
        inside.gameObject.AddComponent<MeshFilter>().sharedMesh = Keep(pile.ToMesh(plan.Name));
        inside.gameObject.AddComponent<MeshRenderer>().sharedMaterial = Model.Clay();
        Still(inside);
        var lamp = Place(inside, "Small lamp", plan.Lamp, Quaternion.identity).gameObject.AddComponent<Light>();
        (lamp.type, lamp.color, lamp.range, lamp.intensity, lamp.shadows) = (LightType.Point, plan.Light, plan.Reach, plan.Power, LightShadows.None);
        foreach (TinyRoom.Line line in plan.Lines)
        {
            var words = Place(inside, "Words", line.At, Around(line.Turn)).gameObject.AddComponent<Written>();
            (words.What, words.By, words.Words, words.Size, words.Wide, words.Clay) = (Drawing.Words, line.By, line.Words, line.Size, line.Wide, Model.Clay());
        }

        Transform frame = Object.Instantiate(Of(model, "Frame").gameObject, own, false).transform, leaf = Object.Instantiate(Of(model, "Leaf").gameObject, own, false).transform;
        (frame.name, leaf.name) = ("Small frame", "Small leaf");
        Still(frame);
        Bounds shape = leaf.GetComponent<MeshFilter>().sharedMesh.bounds;
        var solid = leaf.gameObject.AddComponent<BoxCollider>();
        (solid.center, solid.size) = (shape.center, V(shape.size.x, shape.size.y, 0.06f));
        if (plan.Room == "Portrait gallery") Of(room, "Name plate").SetParent(leaf, true);

        // The sounds and the eyes of the castle know a room by its size.
        Bounds all = room.Bounds;
        foreach (float x in new[] { plan.X0, plan.X1 }) foreach (float z in new[] { plan.Wall, plan.Z1 }) all.Encapsulate(plan.At + Around(plan.Yaw) * V(x, plan.Top, z));
        room.Bounds = all;
        report.Add($"{plan.Name}: {pile.Triangles} triangles, {inside.GetComponentsInChildren<Written>(true).Length} notes, 1 lamp");
        Bounds within = TinyRoom.Box(plan.X0, plan.X1, -0.3f, plan.Top + 0.3f, 0f, plan.Z1 - plan.Leaf);
        return new SmallDoor
        {
            Name = plan.Name, Prompt = plan.Prompt, Way = Place(own, "Small way", V(0f, 0f, plan.Leaf), Quaternion.identity), Half = plan.Half, Turn = plan.Hinge * plan.Opens, Time = plan.Takes, Thick = 0.03f,
            Inside = within, Leaf = leaf, Solid = solid, Contents = new[] { inside.gameObject }, Hum = plan.Hum,
        };
    }

    static Mesh MeshOf(Component root, string part) => Of(root, part).GetComponent<MeshFilter>().sharedMesh;

    static void Melt(MeshPile pile, TinyRoom.Prop prop)
    {
        Transform model = Load(prop.Model).transform;
        Matrix4x4 to = Matrix4x4.TRS(prop.At, Around(prop.Turn), Vector3.one * prop.Size) * model.worldToLocalMatrix;
        bool isAny = false;
        foreach (MeshFilter part in model.GetComponentsInChildren<MeshFilter>())
        {
            if (part.name == ShadowName || prop.Part != null && part.name != prop.Part) continue;
            pile.Add(part.sharedMesh, prop.Lod, to * part.transform.localToWorldMatrix);
            isAny = true;
        }
        if (!isAny) throw new InvalidOperationException($"{prop.Model} has no {prop.Part}.");
    }

    // The steps are only drawn: whoever walks goes up a slope, as in the hall.
    static void Ramp(Transform solids, TinyRoom plan)
    {
        const float thick = 0.1f;
        Vector3 low = V(TinyRooms.StepsFrom, 0f, 0f), rise = V(TinyRooms.StairEnd, TinyRooms.StairTop, 0f) - low;
        float angle = Mathf.Atan2(rise.y, rise.x) * Mathf.Rad2Deg;
        var box = Place(solids, "Slope", low + rise / 2f + V(0f, 0f, (plan.Wall + plan.Z1) / 2f), Quaternion.Euler(0f, 0f, angle)).gameObject.AddComponent<BoxCollider>();
        (box.center, box.size) = (V(0f, -thick / 2f, 0f), V(rise.magnitude, thick, plan.Z1 - plan.Wall));
    }

    // From the chair behind the wall you look over the pillows into your own room.
    static void Peephole(Room room, Transform own, TinyRoom plan, MeshPile pile)
    {
        Vector2 at = TinyRooms.Peep;
        const float half = TinyRooms.PeepHalf;
        Bounds hole = TinyRoom.Box(at.x - half, at.x + half, at.y - half, at.y + half, -0.6f, plan.Wall + 0.1f);
        Cut(room.transform.Find("Shell"), own, hole);
        Cut(Of(room, "Bedroom bed"), own, hole);
        pile.Cut(hole, Matrix4x4.identity);
    }

    // ---- Holes

    static void Cut(Transform group, Transform own, Bounds hole)
    {
        foreach (MeshFilter part in group.GetComponentsInChildren<MeshFilter>(true))
        {
            if (part.name == ShadowName || part.sharedMesh == null) continue;
            Matrix4x4 toHole = own.worldToLocalMatrix * part.transform.localToWorldMatrix;
            if (!Turned(part.sharedMesh.bounds, toHole).Intersects(hole)) continue;
            MeshPile pile = new MeshPile().Add(part.sharedMesh, 0, Matrix4x4.identity);
            if (!pile.Cut(hole, toHole)) continue;
            Mesh mesh = part.sharedMesh = Keep(pile.ToMesh(part.name));
            Transform shadow = part.transform.Find(ShadowName);
            if (shadow == null) continue;
            shadow.GetComponent<MeshFilter>().sharedMesh = mesh;
            shadow.GetComponent<MeshRenderer>().forceMeshLod = (short)(mesh.lodCount - 1);
        }
    }

    static Bounds Turned(Bounds bounds, Matrix4x4 to)
    {
        var all = new Bounds(to.MultiplyPoint3x4(bounds.center), Vector3.zero);
        for (int i = 0; i < 8; i++) all.Encapsulate(to.MultiplyPoint3x4(bounds.center + Vector3.Scale(bounds.extents, V(i % 2 * 2 - 1, i / 2 % 2 * 2 - 1, i / 4 * 2 - 1))));
        return all;
    }

    // The same hole in the boxes that are solid: what is left of a box are at most six others.
    static void Open(Transform root, Transform own, Bounds hole)
    {
        foreach (BoxCollider box in root.GetComponentsInChildren<BoxCollider>(true))
        {
            if (box.isTrigger || box.transform.IsChildOf(own)) continue;
            Bounds inBox = Turned(hole, box.transform.worldToLocalMatrix * own.localToWorldMatrix), whole = new Bounds(box.center, box.size);
            Vector3 low = Vector3.Max(inBox.min, whole.min), high = Vector3.Min(inBox.max, whole.max);
            if (high.x - low.x < Least || high.y - low.y < Least || high.z - low.z < Least) continue;
            float askew = Quaternion.Angle(box.transform.rotation, own.rotation) % 90f;
            if (Mathf.Min(askew, 90f - askew) > 0.1f)
            {
                // A slope or a wall at an angle: only when it really comes into the hole that is a mistake in the plan.
                if (Turned(whole, own.worldToLocalMatrix * box.transform.localToWorldMatrix).Intersects(hole)) report.Add($"  {root.name}: {box.name} stands askew at a small door");
                continue;
            }
            for (int axis = 0; axis < 3; axis++)
            {
                Rest(box, whole, axis, whole.min[axis], low[axis]);
                Rest(box, whole, axis, high[axis], whole.max[axis]);
                Vector3 min = whole.min, max = whole.max;
                (min[axis], max[axis]) = (low[axis], high[axis]);
                whole.SetMinMax(min, max);
            }
            Object.DestroyImmediate(box);
        }
    }

    static void Rest(BoxCollider of, Bounds whole, int axis, float from, float to)
    {
        if (to - from < Least) return;
        Vector3 min = whole.min, max = whole.max;
        (min[axis], max[axis]) = (from, to);
        var piece = of.gameObject.AddComponent<BoxCollider>();
        (piece.center, piece.size) = ((min + max) / 2f, max - min);
    }

    // ---- The nook behind the case in the library, which LibraryThings opens

    static void Nook()
    {
        Transform secret = Of(Group(RoomOf("Library"), "Things"), "Library secret case");
        Transform nook = Place(secret, "Small nook", V(-CaseWide / 2f, 0f, -CaseDeep / 2f), Around(180f));
        var words = Place(nook, "Words", V(1.1f, 1.45f, 2.87f), Quaternion.identity).gameObject.AddComponent<Written>();
        (words.What, words.By, words.Words, words.Size, words.Wide, words.Clay) = (Drawing.Words, Written.Hand.Neat, "On loan: 2 guests. Due back: never.", 0.0075f, 0.75f, Model.Clay());
    }

    // ---- To discover

    static void Discover()
    {
        Room hall = RoomOf("Hall"), bedroom = RoomOf("Bedroom"), arched = RoomOf("Arched corridor"), library = RoomOf("Library"), shrinking = RoomOf("Shrinking corridor"), bath = RoomOf("BathHouse"), clock = RoomOf("Clock room"), gallery = RoomOf("Portrait gallery"), entrance = RoomOf("Entrance corridor");
        Transform InsideOf(string name) => small.Doors[Number(name)].Contents[0].transform;
        Transform Thing(string model, Transform parent, Vector3 at, Quaternion turn)
        {
            Transform thing = Put(model, parent, at, turn);
            Still(thing);
            return thing;
        }
        void ByHand(Discovery thing, Transform parent, Bounds touch)
        {
            Touch(Box(parent, "Touch " + thing.Name.ToLowerInvariant(), touch).gameObject, small.Doors.Length + discoveries.Count);
            discoveries.Add(thing);
        }
        // Only words, as often as somebody asks.
        void Says(Room room, string tiny, string name, string prompt, string words, Bounds touch) =>
            ByHand(new Discovery { Name = name, Room = room, At = In(tiny, touch.center), Prompt = prompt, Back = prompt, Says = words, Sound = "Cloth slides", Loud = 0.3f }, InsideOf(tiny), touch);
        void Unseen(Discovery thing)
        {
            thing.When = Happens.Unseen;
            discoveries.Add(thing);
        }

        // The shoes of all guests point at the door, until you look again.
        Transform row = Of(hall, "Shoe row");
        Unseen(new Discovery { Name = "Shoes turn round", Room = hall, At = V(5.35f, 0.2f, 26.6f), What = row, Place = V(5.25f, 0f, 26.4f), Turn = Around(0f), Time = 0.01f, Sound = "Shoe pat", Loud = 0.5f });
        // He came to fetch something: his shoes stand outside now, to be polished.
        Transform host = InsideOf("Host's room");
        Unseen(new Discovery
        {
            Name = "Shoes outside", Room = hall, At = In("Host's room", V(0f, 0.1f, -0.35f)), Behind = Number("Host's room"), Sound = "Shoe pat",
            Off = new[] { Thing("Tiny host shoes", host, V(0.72f, 0f, 1.62f), Around(172f)).gameObject }, On = new[] { Thing("Tiny host shoes", Of(hall, "Small room"), V(0f, 0f, -0.35f), Around(4f)).gameObject },
        });
        Says(hall, "Host's room", "Pillow", "Feel the pillow", "Cold. Nobody has ever slept here.", TinyRoom.Box(1.6f, 2.24f, 0.45f, 0.75f, 2.08f, 2.7f));

        // Behind the hanging in your own bedroom.
        // The touch reaches the floor: whoever aims at the door below it pulls first.
        Transform hanging = Of(bedroom, "Tapestry"), rail = Place(bedroom.transform, "Tapestry rail", V(-3.14f, 0f, 0f), Quaternion.identity);
        hanging.SetParent(rail, true);
        ByHand(new Discovery { Name = "Tapestry", Room = bedroom, At = V(-2.5f, 1.8f, 4.3f), What = rail, Place = V(-3.4f, 0f, 0f), Size = V(0.24f, 1f, 1f), Time = 0.7f, Prompt = "Pull it aside", Sound = "Cloth slides" }, rail, TinyRoom.Box(0f, 1.28f, 0f, 3.3f, 4.35f, 4.44f));
        Says(bedroom, "Watching room", "Last cup", "Feel the last cup", "Still warm.", TinyRoom.Box(2.52f, 2.72f, 0.7f, 0.85f, 1.1f, 1.3f));
        // It stood at the desk when you woke up. The one at the window is for the host.
        Transform chair = Of(Group(bedroom, "Things"), "Bedroom chair");
        foreach (string solid in new[] { "Chair", "Chair back" }) Of(Group(bedroom, "Solid"), solid).SetParent(chair, true);
        Unseen(new Discovery { Name = "Chair at the bed", Room = bedroom, At = V(3.05f, 0.7f, 3.36f), What = chair, Place = V(1.95f, 0f, 2.3f), Turn = Around(-97f), Time = 0.01f, Sound = "Creak", Loud = 0.35f });

        // Every hook is taken when you come back.
        Unseen(new Discovery { Name = "Two more coats", Room = entrance, At = In("Cloakroom", V(1.5f, 1.4f, 2.3f)), Behind = Number("Cloakroom"), Sound = "Hook rail", Loud = 0.4f, On = new[] { Thing("Tiny coats", InsideOf("Cloakroom"), Vector3.zero, Quaternion.identity).gameObject } });

        Transform stairs = InsideOf("Dead stairs"), dome = Thing("Tiny dome", stairs, TinyRooms.Tray + V(0f, 0.018f, 0f), Quaternion.identity);
        ByHand(new Discovery
        {
            Name = "Tray", Room = arched, At = In("Dead stairs", TinyRooms.Tray), What = dome, Place = TinyRooms.Tray + V(-0.05f, 0.004f, -0.52f), Turn = Around(40f), Time = 0.6f, Prompt = "Lift the lid", Back = "Read the card", Says = "\"For two. Later.\" The plate is still warm.", Sound = "Dome lifted",
        }, stairs, new Bounds(TinyRooms.Tray + V(0f, 0.12f, 0f), V(0.36f, 0.24f, 0.36f)));
        float end = TinyRooms.StairEnd + 1.2f, landing = TinyRooms.StairTop;
        ByHand(new Discovery { Name = "Knock on the wall", Room = arched, At = In("Dead stairs", V(end, landing + 1.3f, 1.1f)), Prompt = "Knock", Back = "Knock", Sound = "Wood knock", Answer = "Wood knock", AnswerAfter = 2.4f, AnswerAt = In("Dead stairs", V(end + 0.8f, landing + 0.6f, 1.1f)) }, stairs, TinyRoom.Box(end - 0.04f, end, landing + 0.6f, landing + 1.8f, 0.75f, 1.5f));
        // Somebody small lives in the wall as well.
        var hole = Place(arched.transform, "Mouse hole", V(2f, 0f, 4.075f), Around(90f));
        Cut(Group(arched, "Shell"), hole, TinyRooms.MouseCut);
        Transform mouse = Thing("Tiny mouse door", hole, Vector3.zero, Quaternion.identity), flap = Of(mouse, "Leaf");
        ByHand(new Discovery { Name = "Mouse door", Room = arched, At = V(1.9f, 0.2f, 4.075f), What = flap, Place = flap.localPosition, Turn = Around(112f), Time = 0.5f, CanGoBack = true, Prompt = "Open the very small door", Back = "Shut it", Sound = "Creak", Loud = 0.4f }, flap, TinyRoom.Box(0f, TinyRooms.MouseHalf * 2f, 0f, TinyRooms.MouseHigh, -0.02f, 0.02f));

        // Somebody got up from the table.
        Transform seat = Nearest(library, "Library chair", V(3.28f, 0f, -1.94f));
        Solids(library, "Chair", V(3.28f, 0f, -1.94f)).SetParent(seat, true);
        Unseen(new Discovery { Name = "Library chair", Room = library, At = V(3.28f, 0.8f, -1.94f), What = seat, Place = V(3.75f, 0f, -1.4f), Turn = Around(262f), Time = 0.01f, Sound = "Crate pushed", Loud = 0.35f });

        // Two small guests in the small bed.
        Unseen(new Discovery { Name = "Two dolls", Room = shrinking, At = In("Smaller bedroom", V(0.85f, 0.4f, 3.6f)), Behind = Number("Smaller bedroom"), Sound = "Cloth slides", Loud = 0.4f, On = new[] { Thing("Tiny dolls", InsideOf("Smaller bedroom"), V(0.85f, 0.345f, 3.56f), Quaternion.identity).gameObject } });

        // The feet below the door of the first cubicle are in the third one now.
        Unseen(new Discovery { Name = "Shoes move on", Room = bath, At = V(-2.15f, 0.2f, 4.4f), What = Of(bath, "BathHouse shoes"), Place = V(0.45f, 0f, 4.5f), Time = 0.01f, Sound = "Step tiles", Loud = 0.5f });
        Transform lid = Thing("Tiny lid", InsideOf("Room for two"), V(1.04f, 0f, 1.75f) + Around(-90f) * V(0f, 0.475f, -0.095f), Around(-90f));
        Unseen(new Discovery { Name = "Lid shuts", Room = bath, At = In("Room for two", V(1.1f, 0.6f, 1.75f)), What = lid, Place = lid.localPosition, Turn = Around(-90f) * Quaternion.Euler(89f, 0f, 0f), Time = 0.18f, Sound = "Lid shuts", Loud = 0.8f });

        Says(clock, "Closet of watches", "Free nail", "Hang up your watch", "It is gone. You had it on this morning.", TinyRoom.Box(0.2f, 0.76f, 1.1f, 1.45f, 2.14f, 2.2f));

        // One of the portraits does not like it when nobody looks.
        Transform sitter = Nearest(gallery, "Portrait gallery sitter 6", V(3.46f, 2.45f, -1.32f));
        Unseen(new Discovery { Name = "Upside down", Room = gallery, At = V(3.4f, 2.45f, -1.32f), What = sitter, Place = sitter.localPosition + V(0f, 0.15f, 0f), Turn = sitter.localRotation * Quaternion.Euler(0f, 0f, 180f), Time = 0.01f, Sound = "Canvas creaks", Loud = 0.5f });
        Says(gallery, "Drying room", "Wet paint", "Touch the paint", "Still wet.", TinyRoom.Box(-0.4f, 2f, 1.55f, 2.02f, 1.62f, 1.7f));
        // Only the hanging changes its size.
        foreach (Discovery thing in discoveries) if (thing.What != null && thing.What != rail) thing.Size = thing.What.localScale;
        report.Add($"{discoveries.Count} discoveries: {string.Join(", ", discoveries.Select(d => d.Name))}");
    }

    static Transform Solids(Room room, string name, Vector3 place) => Group(room, "Solid").GetComponentsInChildren<Transform>(true).Where(t => t.name == name).OrderBy(t => Flat(room.transform.InverseTransformPoint(t.position) - place)).First();

    static float Flat(Vector3 way) => way.x * way.x + way.z * way.z;
}
