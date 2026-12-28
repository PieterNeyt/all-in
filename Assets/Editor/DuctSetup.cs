using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

// Editor: finds a place for a hidden entrance in every room, cuts the hole behind it and puts Ducts in the scene of the nights. Called by NightSetup, when everything else has its place.
public static class DuctSetup
{
    const string CutPath = "Assets/Rooms/Secret holes.asset";
    const float FromDoor = 1.5f, FromLoot = 0.45f;
    // How far a cupboard may stand from its wall, and how much of that wall stays when the passage is cut out behind it.
    const float FromWall = 0.3f, WallLeft = 0.1f;

    // What fits the room.
    static readonly (int room, DuctKind kind)[] Wanted =
    {
        (9, DuctKind.Painting), (NightRing.Throne, DuctKind.Painting), (3, DuctKind.Bookcase),
        (5, DuctKind.Grate), (6, DuctKind.Hatch), (NightRing.Clock, DuctKind.Hatch), (NightRing.Crypt, DuctKind.Grate), (NightRing.Drug, DuctKind.Hatch), (NightRing.Dining, DuctKind.Hearth),
        (NightRing.Kitchen, DuctKind.Hearth), (NightRing.Torture, DuctKind.Grate), (NightRing.Cellar, DuctKind.Grate), (NightRooms.NumberOf("Orangery"), DuctKind.Hatch), (NightRooms.NumberOf("Jester theatre"), DuctKind.Painting), (NightRooms.NumberOf("Ballroom"), DuctKind.Painting), (NightRooms.NumberOf("Wedding hall"), DuctKind.Grate), (NightRooms.NumberOf("Armoury"), DuctKind.Grate), (NightRooms.NumberOf(UpsideRoom.Name), DuctKind.Hatch), (NightRooms.NumberOf(GambleRoom.Name), DuctKind.Painting)
    };

    // Where the model of the room itself left a place open for it.
    static readonly Dictionary<(int room, DuctKind kind), Pose> Made = new Dictionary<(int, DuctKind), Pose> { [(3, DuctKind.Bookcase)] = Library.DoorAt, [(9, DuctKind.Painting)] = PortraitGallery.DoorAt, [(NightRing.Dining, DuctKind.Hearth)] = DiningHall.HearthAt, [(NightRooms.NumberOf("Armoury"), DuctKind.Grate)] = new Pose(Armoury.GrateAt, Quaternion.identity) };

    static string ModelOf(DuctKind kind) => kind switch { DuctKind.Grate => "Secret grate", DuctKind.Painting => "Secret painting", DuctKind.Bookcase => "Secret bookcase", DuctKind.Hearth => "Secret hearth", _ => "Secret hatch" };
    // Half of how wide the cover is, and how high.
    static Vector2 SizeOf(DuctKind kind) => kind switch { DuctKind.Grate => new Vector2(0.64f, 1.1f), DuctKind.Painting => new Vector2(0.6f, 2.12f), DuctKind.Hearth => new Vector2(0.9f, 2.15f), _ => new Vector2(0.72f, 0f) };

    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

    public static string Add(House house)
    {
        Physics.SyncTransforms();
        AssetDatabase.DeleteAsset(CutPath);
        black = null;
        var report = new List<string>();
        var ends = new List<DuctEnd>();
        var search = new System.Diagnostics.Stopwatch();
        foreach ((int number, DuctKind kind) in Wanted)
        {
            Room room = house.Rooms[number];
            if (room == null)
            {
                report.Add($"{NightRooms.All[number].Name}: not in this castle, no {kind}");
                continue;
            }
            string why = "";
            search.Start();
            bool isFound = Made.TryGetValue((number, kind), out Pose mouth) || Find(room, kind, out mouth, out why);
            search.Stop();
            if (!isFound)
            {
                report.Add($"{room.name}: no place for a {kind}: {why}");
                continue;
            }
            int cut = Cut(room, kind, mouth);
            if (cut == 0)
            {
                report.Add($"{room.name}: no place for a {kind}: nothing to cut at {mouth.position:0.00}");
                continue;
            }
            ends.Add(Put(room, number, kind, mouth));
            report.Add($"{room.name}: {kind} at {mouth.position:0.00}, turned {mouth.rotation.eulerAngles.y:0}, hole in {cut} parts");
        }
        report.Add($"The search for places took {search.Elapsed.TotalSeconds:0.0} s");
        for (int number = 0; number < house.Rooms.Length; number++)
            if (house.Rooms[number] != null && number != NightRing.Bedroom && number != NightRing.Mirror && number != NightRing.Ritual)
                foreach (HidePlace place in house.Rooms[number].GetComponentsInChildren<HidePlace>(true).Where(p => p.Leaf != null && CupboardOf(p) != null)) ends.AddRange(Behind(house.Rooms[number], number, place, report));
        var ducts = new GameObject("The secret ducts").AddComponent<Ducts>();
        ducts.Ends = ends.ToArray();
        ducts.Low = Body("Secret duct", ducts.transform, V(DuctShape.Wide / 2f, 0.2f, DuctShape.Leg + 0.24f), 4.2f);
        ducts.Low.Ceilings = Enumerable.Range(0, 2).Select(i => CastleSetup.Named(ducts.Low.Root, $"Ceiling {i}").gameObject).ToArray();
        ducts.Low.Shafts = Enumerable.Range(0, 2).Select(i => CastleSetup.Named(ducts.Low.Root, $"Shaft {i}").gameObject).ToArray();
        ducts.Tall = Body("Secret passage", ducts.transform, V(DuctShape.Wide / 2f + 0.05f, 1.3f, DuctShape.Leg + 0.35f), 7f);
        return string.Join("\n", report);
    }

    static DuctBody Body(string model, Transform parent, Vector3 flame, float range)
    {
        Transform root = CastleSetup.Put(model, parent);
        Light candle = new GameObject("Candle").AddComponent<Light>();
        candle.transform.SetParent(root, false);
        candle.transform.localPosition = flame;
        (candle.type, candle.range, candle.intensity, candle.color, candle.shadows) = (LightType.Point, range, 0.55f, new Color(1f, 0.62f, 0.3f), LightShadows.None);
        return new DuctBody { Root = root, Candle = candle, Flame = CastleSetup.Named(root, "Flame").gameObject, Ceilings = new GameObject[0], Shafts = new GameObject[0] };
    }

    // ---- Behind a cupboard

    static Transform CupboardOf(HidePlace place)
    {
        for (Transform at = place.Leaf; at != null; at = at.parent) if (at.name.StartsWith("Hideout cupboard")) return at;
        return null;
    }

    // The way through the back of this cupboard, or nothing where it cannot be.
    static IEnumerable<DuctEnd> Behind(Room room, int number, HidePlace place, List<string> report)
    {
        Transform cupboard = CupboardOf(place), root = room.transform;
        var mouth = new Pose(root.InverseTransformPoint(cupboard.position), Quaternion.Inverse(root.rotation) * cupboard.rotation * Quaternion.Euler(0f, 180f, 0f));
        string wrong = WrongBehind(RoomRays.Of(root), mouth, out float wall);
        report.Add($"{room.name}: Cupboard at {mouth.position:0.00}, turned {mouth.rotation.eulerAngles.y:0}: {(wrong == "" ? $"passage, wall at {wall:0.00}" : wrong)}");
        if (wrong != "") yield break;
        Matrix4x4 into = Matrix4x4.TRS(mouth.position, mouth.rotation, Vector3.one).inverse * root.worldToLocalMatrix;
        CutTall(room, into, 0.005f, wall, cupboard);

        Transform back = new GameObject("Secret back").transform;
        back.SetParent(root, false);
        back.SetLocalPositionAndRotation(mouth.position, mouth.rotation);
        var end = back.gameObject.AddComponent<DuctEnd>();
        (end.Room, end.Kind, end.Leaf, end.Cupboard, end.Opens, end.Sound) = (number, DuctKind.Cupboard, CastleSetup.Named(cupboard, "Back"), place, V(0f, 88f, 0f), "Secret back");
        place.Back = end;
        Transform sign = CastleSetup.Put("Secret back sign", back), stone = CastleSetup.Put("Secret passage walled up", back), black = CastleSetup.Put("Secret passage walled up", back);
        foreach (Transform item in new[] { sign, stone, black }) item.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
        (end.Sign, end.Stone, end.Black) = (sign.gameObject, stone.gameObject, black.gameObject);
        yield return end;
    }

    // As wide as somebody in the wall itself, and behind it as wide as the passage.
    static int CutTall(Room room, Matrix4x4 into, float from, float wall, Transform except)
    {
        float half = DuctShape.Tall.GapHalf, wide = DuctShape.Tall.Half + 0.03f;
        return Cut(room, Box(-half, half, -0.1f, DuctShape.Tall.GapHigh, from, wall + WallLeft), into, except) + Cut(room, Box(-wide, wide, -0.1f, DuctShape.Tall.High + 0.05f, wall + WallLeft, 1.05f), into, except);
    }

    static string WrongBehind(RoomRays rays, Pose mouth, out float wall)
    {
        Vector3 At(float x, float y, float z) => mouth.position + mouth.rotation * V(x, y, z);
        Vector3 into = mouth.rotation * Vector3.forward;
        wall = 0f;
        foreach (float side in new[] { -1f, 1f })
            foreach (float y in new[] { 0.4f, 1.1f, 1.8f })
            {
                // It may stand in a niche: then the wall beside it comes further forward than its back.
                if (rays.Shoot(At(side * 0.6f, y, -0.5f), into, 0.52f, out _)) continue;
                if (!rays.Shoot(At(side * 0.35f, y, 0.001f), into, FromWall, out RoomRays.Hit hit) || hit.IsBack) return "it stands free of the wall";
                wall = Mathf.Max(wall, hit.Far);
            }
        return IsRoomIn(rays, mouth, DuctKind.Cupboard) ? "the room itself is behind that wall" : "";
    }

    // Whether somebody in the room could stand where the way lies: then nobody knows in which of the two he is.
    static bool IsRoomIn(RoomRays rays, Pose mouth, DuctKind kind)
    {
        Pose duct = DuctShape.In(mouth, kind, 0);
        DuctShape shape = DuctShape.Of(kind);
        for (float x = -0.6f; x < DuctShape.Wide + 0.7f; x += 0.2f)
            for (float z = 0.5f; z < 2f * DuctShape.Leg; z += 0.2f)
                if (shape.Has(V(x, 0.1f, z), 0f) && IsStandable(rays, duct.position + duct.rotation * V(x, 1.1f, z))) return true;
        return false;
    }

    // A floor below, and no wall seen from behind: that is how it looks outside of the room.
    static bool IsStandable(RoomRays rays, Vector3 eye)
    {
        if (!rays.Shoot(eye, Vector3.down, 1.3f, out RoomRays.Hit floor) || floor.IsBack) return false;
        for (int i = 0; i < 8; i++)
            if (!rays.Shoot(eye, Quaternion.Euler(0f, 45f * i + 11f, 0f) * Vector3.forward, 60f, out RoomRays.Hit wall) || wall.IsBack) return false;
        return true;
    }

    static Bounds Box(float x0, float x1, float y0, float y1, float z0, float z1)
    {
        var box = new Bounds();
        box.SetMinMax(V(x0, y0, z0), V(x1, y1, z1));
        return box;
    }

    // ---- Where

    static bool Find(Room room, DuctKind kind, out Pose mouth, out string why)
    {
        Transform root = room.transform;
        RoomRays rays = RoomRays.Of(root);
        Vector3[] keepsFrom = room.GetComponentsInChildren<MonoBehaviour>(true).Where(b => b is Stash || b is HidePlace || b is Hook).Select(b => root.InverseTransformPoint(b.transform.position)).ToArray();
        Pose[] doors = room.Ports.Select(p => new Pose(root.InverseTransformPoint(p.At.position), Quaternion.Inverse(root.rotation) * p.At.rotation)).ToArray();
        var tried = new Dictionary<string, int>();
        (float worth, Pose at) best = (float.NegativeInfinity, default);
        foreach (float turn in new[] { 0f, 90f, 180f, 270f })
        {
            Quaternion way = Quaternion.Euler(0f, turn, 0f);
            foreach (Pose at in kind == DuctKind.Hatch ? Floors(room, way) : Walls(room, rays, way))
            {
                string wrong = Wrong(room, rays, kind, at, doors, keepsFrom);
                if (wrong != "")
                {
                    tried[wrong] = tried.TryGetValue(wrong, out int before) ? before + 1 : 1;
                    continue;
                }
                // Out of the way: far from every door.
                float worth = doors.Min(d => Vector3.ProjectOnPlane(d.position - at.position, Vector3.up).magnitude);
                if (worth > best.worth) best = (worth, at);
            }
        }
        mouth = best.at;
        why = string.Join(", ", tried.Select(t => $"{t.Value} x {t.Key}"));
        return !float.IsNegativeInfinity(best.worth);
    }

    static float Floor(Room room) => room.Ports.Min(p => room.transform.InverseTransformPoint(p.At.position).y);

    // Every place along the walls, seen from this way.
    static IEnumerable<Pose> Walls(Room room, RoomRays rays, Quaternion way)
    {
        Vector3 into = way * Vector3.forward, right = way * Vector3.right;
        Bounds all = room.Bounds;
        float half = Mathf.Abs(Vector3.Dot(all.extents, right)), deep = Mathf.Abs(Vector3.Dot(all.extents, into));
        Vector3 middle = V(all.center.x, Floor(room), all.center.z);
        for (float x = -half + 1f; x <= half - 1f; x += 0.1f)
        {
            Vector3 from = middle + right * x + into * (deep - 3f) + Vector3.up * 0.75f;
            if (rays.Shoot(from, into, 3f, out RoomRays.Hit hit) && !hit.IsBack) yield return new Pose(from + into * hit.Far - Vector3.up * 0.75f, way);
        }
    }

    static IEnumerable<Pose> Floors(Room room, Quaternion way)
    {
        Bounds all = room.Bounds;
        for (float x = all.min.x + 1.2f; x < all.max.x - 1.2f; x += 0.25f)
            for (float z = all.min.z + 1.2f; z < all.max.z - 1.2f; z += 0.25f) yield return new Pose(V(x, Floor(room), z), way);
    }

    // Empty when an entrance can be here.
    static string Wrong(Room room, RoomRays rays, DuctKind kind, Pose at, Pose[] doors, Vector3[] keepsFrom)
    {
        bool isHatch = kind == DuctKind.Hatch;
        Vector2 size = SizeOf(kind);
        Vector3 into = at.rotation * Vector3.forward;
        Vector3 At(float x, float y, float z) => at.position + at.rotation * V(x, y, z);
        foreach (Pose door in doors)
        {
            Vector3 to = Quaternion.Inverse(door.rotation) * (at.position - door.position);
            if (Mathf.Abs(to.x) < FromDoor + size.x && Mathf.Abs(to.z) < 2.2f) return "at a door";
        }
        foreach (Vector3 place in keepsFrom)
        {
            Vector3 to = Quaternion.Inverse(at.rotation) * (place - at.position);
            if (Mathf.Abs(to.x) < size.x + FromLoot && Mathf.Abs(to.z) < 1.5f && Mathf.Abs(to.y) < 2.5f) return "at loot, a hiding place or a hook";
        }
        // The floor where he lies and stands. A hearth stands over the plinth itself.
        float from = isHatch ? -1.45f : -1.5f, upTo = isHatch ? 0.7f : kind == DuctKind.Hearth ? -0.36f : -0.1f;
        for (int i = -2; i <= 2; i++)
            for (int k = 0; k <= 6; k++)
            {
                float x = size.x * i / 2f, z = Mathf.Lerp(from, upTo, k / 6f);
                if (!rays.Shoot(At(x, 1.2f, z), Vector3.down, 1.6f, out RoomRays.Hit floor) || Mathf.Abs(floor.Far - 1.2f) > 0.05f) return "no flat floor";
                if (isHatch && rays.Shoot(At(x, 0.1f, z), Vector3.up, 1.9f, out _)) return "something over it";
            }
        if (!isHatch)
        {
            float near = 9f, far = 0f;
            for (int i = -3; i <= 3; i++)
                for (int k = 0; k <= 6; k++)
                {
                    if (!rays.Shoot(At(size.x * i / 3f, Mathf.Lerp(0.12f, size.y, k / 6f), -1.3f), into, 2f, out RoomRays.Hit hit) || hit.IsBack) return "no wall";
                    (near, far) = (Mathf.Min(near, hit.Far), Mathf.Max(far, hit.Far));
                }
            if (far - near > 0.16f || near < 1.16f) return "no flat wall";
        }
        // Nobody bumps into anything, also not where a thing has only a solid shape.
        Vector3 middle = room.transform.TransformPoint(At(0f, 1.05f, isHatch ? -0.3f : -0.75f));
        foreach (Collider solid in Physics.OverlapBox(middle, V(size.x, 0.8f, isHatch ? 1.1f : 0.6f), room.transform.rotation * at.rotation)) if (solid.GetComponentInParent<Room>() == room && !solid.isTrigger) return "something solid";
        return IsRoomIn(rays, at, kind) ? "the room itself is behind it" : "";
    }

    // ---- The entrance itself

    static DuctEnd Put(Room room, int number, DuctKind kind, Pose mouth)
    {
        bool isHatch = kind == DuctKind.Hatch;
        Transform cover = CastleSetup.Put(ModelOf(kind), room.transform);
        cover.SetLocalPositionAndRotation(mouth.position, mouth.rotation);
        var end = cover.gameObject.AddComponent<DuctEnd>();
        (end.Room, end.Kind, end.Leaf, end.Sign) = (number, kind, CastleSetup.Named(cover, "Leaf"), CastleSetup.Named(cover, "Sign").gameObject);
        if (kind is DuctKind.Painting or DuctKind.Bookcase or DuctKind.Hearth) end.Slit = CastleSetup.Named(cover, "Slit").gameObject;
        end.Opens = isHatch ? V(104f, 0f, 0f) : V(0f, kind == DuctKind.Bookcase ? 92f : 106f, 0f);
        end.Sound = kind switch { DuctKind.Painting => "Secret painting", DuctKind.Bookcase => "Secret back", DuctKind.Hatch => "Secret hatch", _ => "Secret grate" };
        Bounds bounds = end.Leaf.GetComponentInChildren<MeshFilter>().sharedMesh.bounds;
        var hand = end.Leaf.gameObject.AddComponent<BoxCollider>();
        (hand.center, hand.size) = (bounds.center, Vector3.Max(bounds.size, Vector3.one * 0.03f));

        if (DuctShape.Of(kind) == DuctShape.Tall)
        {
            Transform wall = CastleSetup.Put("Secret passage walled up", cover), dark = CastleSetup.Put("Secret passage walled up", cover);
            foreach (Transform item in new[] { wall, dark }) item.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            (end.Stone, end.Black) = (wall.gameObject, dark.gameObject);
            return end;
        }

        // Both lie behind the cover: into the wall, or down.
        Pose behind = isHatch ? new Pose(V(0f, 0f, -DuctShape.Low.Half), Quaternion.Euler(90f, 0f, 0f)) : Pose.identity;
        Transform stone = CastleSetup.Put("Secret duct walled up", cover);
        stone.SetLocalPositionAndRotation(behind.position, behind.rotation);
        end.Stone = stone.gameObject;
        end.Black = new GameObject("Black", typeof(MeshFilter), typeof(MeshRenderer));
        end.Black.transform.SetParent(cover, false);
        end.Black.transform.SetLocalPositionAndRotation(behind.position, behind.rotation);
        end.Black.GetComponent<MeshFilter>().sharedMesh = Black();
        end.Black.GetComponent<MeshRenderer>().sharedMaterial = stone.GetComponentInChildren<MeshRenderer>().sharedMaterial;

        if (kind != DuctKind.Hearth) return end;
        foreach (float side in new[] { -1f, 1f })
        {
            var box = new GameObject("Hearth").AddComponent<BoxCollider>();
            box.transform.SetParent(room.transform.Find("Solid"), false);
            box.transform.SetPositionAndRotation(cover.TransformPoint(side * 0.65f, 0.6f, -0.17f), cover.rotation);
            box.size = V(0.22f, 1.2f, 0.36f);
        }
        return end;
    }

    static Mesh black;

    static Mesh Black()
    {
        if (black != null) return black;
        var s = new Sculpt();
        s.Box(Paint.Of("#000000", 0f), V(0f, DuctShape.Low.High / 2f, 0.14f), V(DuctShape.Low.Half + 0.03f, DuctShape.Low.High / 2f + 0.03f, 0.01f), 0f, null, 1);
        black = s.ToMesh("Secret black");
        Keep(black);
        return black;
    }

    static void Keep(Mesh mesh)
    {
        if (AssetDatabase.LoadMainAssetAtPath(CutPath) == null) AssetDatabase.CreateAsset(mesh, CutPath);
        else AssetDatabase.AddObjectToAsset(mesh, CutPath);
    }

    // Takes the wall or the floor away behind the cover, out of everything that is there.
    static int Cut(Room room, DuctKind kind, Pose mouth)
    {
        if (DuctShape.Of(kind) == DuctShape.Tall) return CutTall(room, Matrix4x4.TRS(mouth.position, mouth.rotation, Vector3.one).inverse * room.transform.worldToLocalMatrix, -0.2f, 0f, null);
        const float half = 0.465f;
        bool isHatch = kind == DuctKind.Hatch;
        // MeshPile leaves a floor whole, so the hole of a hatch is measured from a metre lower.
        var hole = new Bounds();
        if (isHatch) hole.SetMinMax(V(-half, 0.3f, -half), V(half, 1.2f, half));
        else hole.SetMinMax(V(-half, -0.1f, -0.2f), V(half, DuctShape.Low.High, 1.05f));
        Matrix4x4 toHole = Matrix4x4.TRS(mouth.position - (isHatch ? Vector3.up : Vector3.zero), mouth.rotation, Vector3.one).inverse * room.transform.worldToLocalMatrix;
        return Cut(room, hole, toHole, null);
    }

    static int Cut(Room room, Bounds hole, Matrix4x4 toHole, Transform except)
    {
        int count = 0;
        foreach (MeshFilter part in room.GetComponentsInChildren<MeshFilter>(true))
        {
            Mesh mesh = part.sharedMesh;
            // Not out of a Sculpt: the dark in a doorway, stained glass.
            if (mesh == null || !mesh.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.TexCoord2) || except != null && part.transform.IsChildOf(except)) continue;
            Matrix4x4 into = toHole * part.transform.localToWorldMatrix;
            if (!Around(mesh.bounds, into).Intersects(hole)) continue;
            var pile = new MeshPile();
            pile.Add(mesh, 0, Matrix4x4.identity);
            if (!pile.Cut(hole, into)) continue;
            Mesh made = pile.ToMesh($"{room.name} {part.name} {count++}");
            Keep(made);
            part.sharedMesh = made;
        }
        return count;
    }

    static Bounds Around(Bounds own, Matrix4x4 into)
    {
        var all = new Bounds(into.MultiplyPoint3x4(own.center), Vector3.zero);
        for (int i = 0; i < 8; i++) all.Encapsulate(into.MultiplyPoint3x4(own.center + Vector3.Scale(own.extents, V((i & 1) * 2 - 1, (i >> 1 & 1) * 2 - 1, (i >> 2) * 2 - 1))));
        return all;
    }
}
