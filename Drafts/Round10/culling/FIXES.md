# Drawing only what can be seen

New files: `Assets/Scripts/Drawn.cs`, `Assets/Scripts/Doorways.cs`. Goes in after `shadows` and `triangles`; NEEDS.md has the order.

## Assets/Scripts/Room.cs

OLD
```
    public bool IsBeside { get; set; }

    readonly HashSet<Renderer> lent = new HashSet<Renderer>();
```
NEW
```
    public bool IsBeside { get; set; }
    // Its ports with an open door and another room behind it: only through these can somebody outside look in.
    public readonly List<Transform> Openings = new List<Transform>();

    static readonly List<Renderer> looks = new List<Renderer>();
    readonly HashSet<Renderer> lent = new HashSet<Renderer>();
```
OLD
```
        foreach (Renderer part in GetComponentsInChildren<Renderer>(true))
            if (isShown
```
NEW
```
        GetComponentsInChildren(true, looks);
        foreach (Renderer part in looks)
            if (isShown
```

## Assets/Scripts/Moving.cs

OLD
```
            Rooms[i].Show(isShown);
        }
```
NEW
```
            Rooms[i].Show(isShown);
            Rooms[i].Openings.Clear();
        }
```
OLD
```
        if (behind != null) Join(behind, PortOf(State.Behind, State.BehindPort), port);
```
NEW
```
        if (behind != null)
        {
            Join(behind, PortOf(State.Behind, State.BehindPort), port);
            behind.Openings.Add(PortOf(State.Behind, State.BehindPort));
            here.Openings.Add(port);
        }
```

## Assets/Scripts/Fixed.cs

OLD
```
    Renderer[][] between;

```
NEW
```
    Renderer[][] between;
    (Transform a, Transform b)[] ends;

```
OLD
```
        between = new Renderer[Links.Length][];
```
NEW
```
        between = new Renderer[Links.Length][];
        ends = Array.ConvertAll(Links, l => (l.A.At(l.PortA), l.B.At(l.PortB)));
```
OLD
```
            room.IsBeside = false;
        }
```
NEW
```
            room.IsBeside = false;
            room.Openings.Clear();
        }
```
OLD
```
            if (isSeen) Links[i].A.IsBeside = Links[i].B.IsBeside = true;
```
NEW
```
            if (isSeen) Links[i].A.IsBeside = Links[i].B.IsBeside = true;
            if (showsAll || Links[i].Door != null && Links[i].Door.IsShut) continue;
            Links[i].A.Openings.Add(ends[i].a);
            Links[i].B.Openings.Add(ends[i].b);
```

## Assets/Scripts/Passage.cs

OLD
```
        // The first frames of a scene are slow.
```
NEW
```
        var drawn = FindAnyObjectByType<Drawn>();
        if (drawn != null)
            foreach (Room room in drawn.Rooms)
            {
                if (room == null) continue;
                drawn.Warm(room);
                yield return Still();
                longest = Mathf.Max(longest, Time.unscaledDeltaTime);
            }
        // The first frames of a scene are slow.
```

## Assets/Scripts/Flicker.cs

OLD
```
    float full;

    void Awake() => full = Lamp.intensity;

    void Update()
    {
```
NEW
```
    float full;
    Room room;

    void Awake() => (full, room) = (Lamp.intensity, GetComponentInParent<Room>(true));

    void Update()
    {
        if (room != null && !room.IsShown) return;
```

## Assets/Scripts/RoomLight.cs

OLD
```
        if (atlas == null || pages.Any(p => p == null) || rooms.Any(r => !first.ContainsKey(r.Grid))) Gather();
```
NEW
```
        if (!IsGathered()) Gather();
```
OLD
```
    float Far(Vector3 eye)
```
NEW
```
    static bool IsGathered()
    {
        foreach (Texture3D page in pages) if (page == null) return false;
        foreach (RoomLight own in rooms) if (!first.ContainsKey(own.Grid)) return false;
        return atlas != null;
    }

    float Far(Vector3 eye)
```

## Assets/Scripts/Door.cs

OLD
```
    static readonly Collider[] found = new Collider[64];
```
NEW
```
    static readonly Collider[] found = new Collider[64];
    static readonly List<CharacterController> gone = new List<CharacterController>();
```
OLD
```
        passing.RemoveWhere(p => p == null);
        var gone = new List<CharacterController>(passing);
```
NEW
```
        passing.RemoveWhere(p => p == null);
        gone.Clear();
        gone.AddRange(passing);
```

## Assets/Scripts/PerfTour.cs

OLD
```
        yield return Against(scene, "size 0.67",
```
NEW
```
        foreach (Drawn culler in UnityEngine.Object.FindObjectsByType<Drawn>()) yield return Against(scene, "unseen parts drawn too", () => culler.enabled = false, () => culler.enabled = true);
        yield return Against(scene, "size 0.67",
```

## Assets/Editor/Models/Model.cs

OLD
```
    const float SmallestShadow = 0.05f;
```
NEW
```
    const float SmallestShadow = 0.05f;
    // In metres. Of a wall as long as a room everything is drawn as soon as one end is in view, so what is larger falls apart.
    const float Block = 8f;
```
OLD
```
        if (!ForFilm) Sculpt.Lighten(Worth, sculpt);
        Mesh mesh = sculpt.ToMesh(name);
```
NEW
```
        if (!ForFilm) Sculpt.Lighten(Worth, sculpt);
        Sculpt[] pieces = ForFilm ? new[] { sculpt } : sculpt.Pieces(Block);
        if (pieces.Length == 1) Skin(joint, name, sculpt);
        else foreach (Sculpt piece in pieces) Skin(Joint(name, joint, Vector3.zero), name, piece);
        return joint;
    }

    void Skin(Transform joint, string name, Sculpt sculpt)
    {
        Mesh mesh = sculpt.ToMesh(name);
```
OLD
```
        if (Mathf.Max(size.x, Mathf.Max(size.y, size.z)) < SmallestShadow) renderer.shadowCastingMode = ShadowCastingMode.Off;
        return joint;
```
NEW
```
        if (Mathf.Max(size.x, Mathf.Max(size.y, size.z)) < SmallestShadow) renderer.shadowCastingMode = ShadowCastingMode.Off;
```

## Assets/Editor/Models/Sculpt.cs

OLD
```
    public Mesh ToMesh(string name)
```
NEW
```
    // Pieces of about this size. What hangs together stays together, so no seam can open between two of them.
    public Sculpt[] Pieces(float block)
    {
        const int Few = 1500;
        if (triangles.Count < Few * 3) return new[] { this };
        var places = new Dictionary<Vector3Int, int>();
        int[] place = new int[points.Count];
        for (int i = 0; i < place.Length; i++)
        {
            Vector3Int at = Vector3Int.RoundToInt(points[i] * 2000f);
            if (!places.TryGetValue(at, out place[i])) places[at] = place[i] = places.Count;
        }
        int[] next = new int[places.Count];
        for (int i = 0; i < next.Length; i++) next[i] = i;
        int First(int i)
        {
            while (next[i] != i) i = next[i] = next[next[i]];
            return i;
        }
        for (int i = 0; i < triangles.Count; i += 3)
        {
            next[First(place[triangles[i]])] = First(place[triangles[i + 1]]);
            next[First(place[triangles[i + 1]])] = First(place[triangles[i + 2]]);
        }
        var bounds = new Dictionary<int, Bounds>();
        foreach (int i in triangles)
        {
            int whole = First(place[i]);
            if (!bounds.TryGetValue(whole, out Bounds all)) all = new Bounds(points[i], Vector3.zero);
            all.Encapsulate(points[i]);
            bounds[whole] = all;
        }
        var pieces = new Dictionary<(Vector3Int, int), Sculpt>();
        var moved = new Dictionary<(Sculpt, int), int>();
        for (int i = 0; i < triangles.Count; i += 3)
        {
            int whole = First(place[triangles[i]]);
            Bounds all = bounds[whole];
            bool isLarge = Mathf.Max(all.size.x, Mathf.Max(all.size.y, all.size.z)) > block;
            var key = isLarge ? (Vector3Int.zero, whole) : (Vector3Int.FloorToInt(all.center / block), -1);
            if (!pieces.TryGetValue(key, out Sculpt piece)) pieces[key] = piece = new Sculpt();
            for (int k = i; k < i + 3; k++)
            {
                int from = triangles[k];
                if (!moved.TryGetValue((piece, from), out int to))
                {
                    moved[(piece, from)] = to = piece.points.Count;
                    piece.points.Add(points[from]);
                    piece.normals.Add(normals[from]);
                    piece.colors.Add(colors[from]);
                    piece.surfaces.Add(surfaces[from]);
                    piece.seconds.Add(seconds[from]);
                }
                piece.triangles.Add(to);
            }
        }
        var found = new Sculpt[pieces.Count];
        pieces.Values.CopyTo(found, 0);
        return found;
    }

    public Mesh ToMesh(string name)
```

## Assets/Editor/HallPlaces.cs

OLD
```
        foreach (string part in new[] { "Walls", "Room doors" })
        {
            Transform wall = All(hall, n => n == part)[0];
            var skin = wall.gameObject.AddComponent<MeshCollider>();
            skin.sharedMesh = wall.GetComponent<MeshFilter>().sharedMesh;
            walls.Add(skin);
        }
```
NEW
```
        foreach (MeshFilter wall in hall.GetComponentsInChildren<MeshFilter>().Where(f => f.name == "Walls" || f.name == "Room doors"))
        {
            var skin = wall.gameObject.AddComponent<MeshCollider>();
            skin.sharedMesh = wall.sharedMesh;
            walls.Add(skin);
        }
```

## Assets/Editor/Ending/EscapeSetup.cs

OLD
```
        show.Windows = parts.Where(t => t != null && t.name == "Windows").Select
```
NEW
```
        show.Windows = parts.Where(t => t != null && t.name == "Windows" && t.GetComponent<MeshFilter>() != null).Select
```

## Assets/Editor/CastleSetup.cs

OLD
```
        (shadows.Rooms, shadows.Viewer) = (rooms, viewer);
```
NEW
```
        (shadows.Rooms, shadows.Viewer) = (rooms, viewer);
        moving.gameObject.AddComponent<Drawn>().Rooms = rooms;
```

## Assets/Editor/HallScene.cs

OLD
```
        (shadows.Rooms, shadows.Viewer) = (way.Rooms, partner.View.transform);
```
NEW
```
        (shadows.Rooms, shadows.Viewer) = (way.Rooms, partner.View.transform);
        way.Castle.gameObject.AddComponent<Drawn>().Rooms = way.Rooms;
```

## Assets/Editor/DinnerSetup.cs

OLD
```
        (shadows.Rooms, shadows.Viewer) = (way.Rooms, partner.View.transform);
```
NEW
```
        (shadows.Rooms, shadows.Viewer) = (way.Rooms, partner.View.transform);
        way.Castle.gameObject.AddComponent<Drawn>().Rooms = way.Rooms;
```
