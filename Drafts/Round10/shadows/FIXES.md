# Fewer lamps with a shadow, and less that throws one

Made by make.mjs from the live Assets of 24-12, after castle, reach, dining, portal and people.

# Assets/Editor/CheapShadows.cs

old
```
// so the simplest shape of every large part throws it, and cobwebs throw none.
```
new
```
// so the simplest shape of every large part throws it. What is small, thin as air or flat against wall and floor throws none.
```

old
```
    const string Name = "Shadow";
```
new
```
    const string Name = "Shadow";
    // In metres. Hands and feet of a body are smaller than what counts on a table.
    const float Smallest = 0.3f, SmallestOfBody = 0.1f;
    static readonly string[] Flat = { "Painting", "Banner", "Rug", "Floor", "Ceiling", "Threshold", "Place" }, Thin = { "Cobweb", "Dinner dust" };

    static bool Throws(MeshRenderer part, Mesh mesh)
    {
        if (Flat.Contains(part.name) || part.GetComponentsInParent<Transform>(true).Any(t => Thin.Any(t.name.StartsWith))) return false;
        Vector3 size = Vector3.Scale(mesh.bounds.size, part.transform.lossyScale);
        return Mathf.Max(Mathf.Abs(size.x), Mathf.Abs(size.y), Mathf.Abs(size.z)) >= (part.GetComponentInParent<Walker>(true) != null ? SmallestOfBody : Smallest);
    }

    // Everything in a scene, people too.
    public static string Scene(UnityEngine.SceneManagement.Scene scene) => string.Join("\n", scene.GetRootGameObjects().Select(o => Give(o.transform)));
```

old
```
p.transform.Find(Name) == null && p.shadowCastingMode == ShadowCastingMode.On)
```
new
```
p.transform.Find(Name) == null && p.shadowCastingMode != ShadowCastingMode.Off)
```

old
```
            bool isWeb = part.GetComponentsInParent<Transform>(true).Any(t => t.name.StartsWith("Cobweb"));
            if (isWeb) part.shadowCastingMode = ShadowCastingMode.Off;
            if (isWeb || mesh.lodCount < 2)
            {
                if (!isWeb) after += mesh.GetIndexCount(0) / 3;
                continue;
            }
            part.shadowCastingMode = ShadowCastingMode.Off;
```
new
```
            bool isThrown = Throws(part, mesh);
            if (isThrown && mesh.lodCount < 2)
            {
                after += mesh.GetIndexCount(0) / 3;
                continue;
            }
            // Your own head was only a shadow: OwnBody switches it on when it can be seen.
            if (part.shadowCastingMode == ShadowCastingMode.ShadowsOnly) part.enabled = false;
            part.shadowCastingMode = ShadowCastingMode.Off;
            if (!isThrown) continue;
```

# Assets/Scripts/OwnBody.cs

old
```
        head = Gait.Walker.Head.GetComponentsInChildren<Renderer>(true);
```
new
```
        // What CheapShadows added is only ever a shadow.
        head = System.Array.FindAll(Gait.Walker.Head.GetComponentsInChildren<Renderer>(true), r => r.name != "Shadow");
```

old
```
    void ShowHead(bool isSeen)
```
new
```
    // A camera that looks at you sees your head, also while you look out of it.
    public void Pose(bool isTaken) => ShowHead(isTaken || !isInside);

    void ShowHead(bool isSeen)
```

# Assets/Scripts/Album.cs

old
```
    Renderer[] head;
    ShadowCastingMode[] headWas;
```
new
```

```

old
```
        head = Stage.Chain.Bodies[Me].Gait.Walker.Head.GetComponentsInChildren<Renderer>();
        headWas = Array.ConvertAll(head, r => r.shadowCastingMode);
        foreach (Renderer part in head) part.shadowCastingMode = ShadowCastingMode.On;
```
new
```
        Stage.Chain.Bodies[Me].Pose(true);
```

old
```
        for (int i = 0; i < head.Length; i++) head[i].shadowCastingMode = headWas[i];
```
new
```
        Stage.Chain.Bodies[Me].Pose(false);
```

# Assets/Scripts/CastleLamps.cs

old
```
// The lamps of the rooms that are shown: at most two throw a shadow, and they go out one by one when nobody moves.
```
new
```
// The lamps of the room you are in go out one by one when nobody moves.
```

old
```
    const int Most = 2;
    const float LookEvery = 0.25f, Fade = 2.5f, Glow = 0.12f;

```
new
```
    const float Glow = 0.12f;

```

old
```
    public Transform Viewer;

    class Lamp
    {
        public Room Room;
        public Light Light;
        public bool IsChosen;
        public float Far;
    }

    Lamp[] shadows;
```
new
```
    public Transform Viewer;

```

old
```
    float untilLook;
```
new
```

```

old
```
    void Awake()
    {
        shadows = Castle.Rooms.Where(r => r != null).SelectMany(r => r.Lamps.Where(l => l.shadows != LightShadows.None).Select(l => new Lamp { Room = r, Light = l })).ToArray();
        foreach (Lamp lamp in shadows) lamp.Light.shadows = LightShadows.None;
    }

    void Update()
    {
        Dim();
        untilLook -= Time.deltaTime;
        if (untilLook <= 0f)
        {
            untilLook = LookEvery;
            Choose();
        }
        int going = 0;
        foreach (Lamp lamp in shadows)
        {
            if (lamp.IsChosen || lamp.Light.shadows == LightShadows.None) continue;
            lamp.Light.shadowStrength = Mathf.Max(0f, lamp.Light.shadowStrength - Time.deltaTime * Fade);
            if (lamp.Light.shadowStrength <= 0f || !lamp.Room.IsShown) lamp.Light.shadows = LightShadows.None;
            else going++;
        }
        foreach (Lamp lamp in shadows)
        {
            if (!lamp.IsChosen) continue;
            if (lamp.Light.shadows == LightShadows.None)
            {
                if (going > 0) continue;
                (lamp.Light.shadows, lamp.Light.shadowStrength) = (LightShadows.Soft, 0f);
            }
            lamp.Light.shadowStrength = Mathf.Min(1f, lamp.Light.shadowStrength + Time.deltaTime * Fade);
        }
    }

    // The nearest ones, first those of the room you are in.
    void Choose()
    {
        Room here = Array.Find(Castle.Rooms, r => r != null && r.IsShown && r.Bounds.Contains(r.transform.InverseTransformPoint(Viewer.position)));
        foreach (Lamp lamp in shadows)
        {
            bool isLit = lamp.Room.IsShown && lamp.Light.enabled;
            lamp.Far = !isLit ? float.MaxValue : (lamp.Light.transform.position - Viewer.position).magnitude + (lamp.Room == here ? 0f : 100f);
            lamp.IsChosen = false;
        }
        for (int i = 0; i < Most; i++)
        {
            Lamp best = null;
            foreach (Lamp lamp in shadows) if (!lamp.IsChosen && lamp.Far < float.MaxValue && (best == null || lamp.Far < best.Far)) best = lamp;
            if (best != null) best.IsChosen = true;
        }
    }

    void Dim()
```
new
```
    void Update()
```

# Assets/Editor/CastleSetup.cs

old
```
        (lamps.Castle, lamps.Viewer) = (moving, viewer);
```
new
```
        (lamps.Castle, lamps.Viewer) = (moving, viewer);
        var shadows = moving.gameObject.AddComponent<LampShadows>();
        (shadows.Rooms, shadows.Viewer) = (rooms, viewer);
```

old
```
        stage.Cast = nobody.AddComponent<NpcCast>();
```
new
```
        stage.Cast = nobody.AddComponent<NpcCast>();
        CheapShadows.Scene(scene);
```

# Assets/Editor/HallScene.cs

old
```
        CheapShadows.Give(root);
```
new
```
        CheapShadows.Scene(scene);
        var shadows = way.Castle.gameObject.AddComponent<LampShadows>();
        (shadows.Rooms, shadows.Viewer) = (way.Rooms, partner.View.transform);
```

# Assets/Editor/HuntSetup.cs

old
```
        ClearScreen(Root("Screen"));
```
new
```
        ClearScreen(Root("Screen"));
        var shadows = hall.gameObject.AddComponent<LampShadows>();
        (shadows.Rooms, shadows.Viewer) = (new[] { hall.GetComponent<Room>() }, Root("Partner").GetComponent<Partner>().View.transform);
```

# Assets/Editor/DinnerSetup.cs

old
```
        net.Cast = NpcSetup.AddCast(new[] { tourist, bro }, partner, host.transform, way.Rooms, way.Doors, null, 19);
```
new
```
        net.Cast = NpcSetup.AddCast(new[] { tourist, bro }, partner, host.transform, way.Rooms, way.Doors, null, 19);
        CheapShadows.Scene(scene);
        var shadows = way.Castle.gameObject.AddComponent<LampShadows>();
        (shadows.Rooms, shadows.Viewer) = (way.Rooms, partner.View.transform);
```

# Assets/Editor/Models/RoomPlan.cs

old
```
        public readonly bool HasShadow;
        public Lamp(string name, string color, Vector3 at, float range, float power, bool hasShadow = false) => (Name, Color, At, Range, Power, HasShadow) = (name, color, at, range, power, hasShadow);
```
new
```
        public readonly bool HasShadow;
        // Degrees, and where it points. Without them it shines all around, which costs six times the shadow.
        public readonly float Wide;
        public readonly Vector3 To;
        public Lamp(string name, string color, Vector3 at, float range, float power, bool hasShadow = false, float wide = 0f, Vector3 to = default) => (Name, Color, At, Range, Power, HasShadow, Wide, To) = (name, color, at, range, power, hasShadow, wide, to);
```

# Assets/Editor/Models/RoomMaker.cs

old
```
        light.shadows = lamp.HasShadow ? LightShadows.Soft : LightShadows.None;
```
new
```
        light.shadows = lamp.HasShadow ? LightShadows.Soft : LightShadows.None;
        if (lamp.Wide == 0f) return;
        (light.type, light.spotAngle, light.innerSpotAngle) = (LightType.Spot, lamp.Wide, lamp.Wide * 0.7f);
        light.transform.localRotation = Quaternion.FromToRotation(Vector3.forward, lamp.To - lamp.At);
```

old
```
            Flames(placed, lamps.GetComponentsInChildren<Light>());
```
new
```
            HallScene.SizeShadows(lamps);
            Flames(placed, lamps.GetComponentsInChildren<Light>());
```

# Assets/Editor/HallPlaces.cs

old
```
        Glow("Lamp light", parent, V(-9.6f, 1.75f, 2.1f), 9f, 16f, Candle);
```
new
```
        Glow("Lamp light", parent, V(-9.6f, 1.75f, 2.1f), 7.5f, 16f, Candle);
```

old
```
        Glow("Lamp light", parent, V(9.8f, 1.75f, 2.3f), 9f, 16f, Candle);
```
new
```
        Glow("Lamp light", parent, V(9.8f, 1.75f, 2.3f), 7.5f, 16f, Candle);
```

old
```
        Glow("Fire light", parent, V(-11.7f, 0.9f, 15f), 9f, 22f, Ember);
```
new
```
        Glow("Fire light", parent, V(-11.7f, 0.9f, 15f), 8f, 22f, Ember);
```

old
```
        Glow("Clock light", parent, V(11.6f, 2.6f, 14.6f), 5f, 5f, Candle);
```
new
```
        Glow("Clock light", parent, V(11.6f, 2.6f, 14.6f), 4f, 5f, Candle);
```

old
```
                Glow("Wall light", parent, V(side * 12.4f, 2.2f, z), 6f, 5f, Candle);
```
new
```
                Glow("Wall light", parent, V(side * 12.4f, 2.2f, z), 5f, 5f, Candle);
```

old
```
            Glow("Wall light", parent, V(side * 4f, Upstairs + 2.2f, 26.3f), 7f, 6f, Candle);
```
new
```
            Glow("Wall light", parent, V(side * 4f, Upstairs + 2.2f, 26.3f), 5.5f, 6f, Candle);
```

old
```
            Glow("Window light", parent, V(side * 2.6f, 9.6f, 25.6f), 12f, 22f, Amber);
```
new
```
            Glow("Window light", parent, V(side * 2.6f, 9.6f, 25.6f), 9f, 22f, Amber);
```

old
```
            Glow("Candle light", parent, V(side * 2.9f, 0.8f, 1.2f), 5f, 4f, Candle);
```
new
```
            Glow("Candle light", parent, V(side * 2.9f, 0.8f, 1.2f), 4f, 4f, Candle);
```

old
```
            Glow("Candle light", parent, V(side * 5.9f, 0.8f, 12.3f), 5f, 4f, Candle);
```
new
```
            Glow("Candle light", parent, V(side * 5.9f, 0.8f, 12.3f), 4f, 4f, Candle);
```

old
```
            foreach (float z in new[] { 1.75f, 7.75f, 15f }) Glow("Moon window", parent, V(side * 12f, Upstairs + 2.2f, z), 5f, 5f, Moon);
```
new
```
            foreach (float z in new[] { 1.75f, 7.75f, 15f }) Glow("Moon window", parent, V(side * 12f, Upstairs + 2.2f, z), 4f, 5f, Moon);
```

old
```
        // A lamp that shines all around draws everything six times for its shadows, so only the large ones do.
```
new
```
        // LampShadows lets one of these three throw its shadow at a time.
```

old
```
    // 14 maps of 512 and 6 of 256 just fit in the atlas of 2048. One larger and URP halves them all. The clock hangs high, so it gets the small ones.
```
new
```
    // Two spots of 1024 and six sides of 512 fit in the atlas of 2048. More, and URP halves them all.
```

old
```
light.name == "Great clock light" ? UniversalAdditionalLightData.AdditionalLightsShadowResolutionTierLow :
```
new
```
light.type == LightType.Spot ? UniversalAdditionalLightData.AdditionalLightsShadowResolutionTierHigh :
```

# Assets/Editor/Models/Library.cs

old
```
V(0f, 12.2f, 0f), 17f, 420f, true)
```
new
```
V(0f, 12.2f, 0f), 17f, 420f, true, 130f, V(0f, 0f, 0f))
```

# Assets/Editor/Models/PortraitGallery.cs

old
```
V(1.2f, 7.7f, -5.5f), 16f, 60f, true)
```
new
```
V(1.2f, 7.7f, -5.5f), 16f, 60f, true, 140f, V(0f, 0f, -5.5f))
```

old
```
V(-1.2f, 7.7f, 5.5f), 16f, 60f, true)
```
new
```
V(-1.2f, 7.7f, 5.5f), 16f, 60f, true, 140f, V(0f, 0f, 5.5f))
```

old
```
V(2.8f, 2.35f, -5.55f), 6.5f, 9f)
```
new
```
V(2.8f, 2.35f, -5.55f), 5.5f, 9f)
```

old
```
V(2.8f, 2.35f, 5.55f), 6.5f, 9f)
```
new
```
V(2.8f, 2.35f, 5.55f), 5.5f, 9f)
```

old
```
V(-2.8f, 2.35f, -5.55f), 6.5f, 9f)
```
new
```
V(-2.8f, 2.35f, -5.55f), 5.5f, 9f)
```

old
```
V(-2.8f, 2.35f, 5.55f), 6.5f, 9f)
```
new
```
V(-2.8f, 2.35f, 5.55f), 5.5f, 9f)
```

# Assets/Editor/Models/BathHouse.cs

old
```
V(0f, 6f, 0f), 14f, 34f, true)
```
new
```
V(0f, 6f, 0f), 14f, 34f, true, 140f, V(0f, 0f, 0f))
```

old
```
V(-3.4f, 5.7f, 0f), 10f, 11f)
```
new
```
V(-3.4f, 5.7f, 0f), 8f, 11f)
```

old
```
V(3.4f, 5.7f, 0f), 10f, 11f)
```
new
```
V(3.4f, 5.7f, 0f), 8f, 11f)
```

# Assets/Editor/Models/Bedroom.cs

old
```
new Vector3(-6.2f, 2.9f, 3.12f), 13f, 26f, true)
```
new
```
new Vector3(-6.2f, 2.9f, 3.12f), 13f, 26f, true, 130f, new Vector3(0f, 0.6f, 0.8f))
```

old
```
new Vector3(2.4f, 2f, -1.3f), 11f, 22f)
```
new
```
new Vector3(2.4f, 2f, -1.3f), 9f, 22f)
```

# Assets/Editor/Models/DiningHall.cs

old
```
V(0f, 4.6f, 14.6f), 13f, 24f, true)
```
new
```
V(0f, 4.6f, 14.6f), 13f, 24f, true, 130f, V(0f, 0.8f, 6f))
```

old
```
V(-4.25f, 1.35f, -10f), 9f, 22f)
```
new
```
V(-4.25f, 1.35f, -10f), 7.5f, 22f)
```

old
```
V(4.25f, 1.35f, -10f), 9f, 22f)
```
new
```
V(4.25f, 1.35f, -10f), 7.5f, 22f)
```

old
```
V(-4.25f, 1.35f, 7.6f), 9f, 22f)
```
new
```
V(-4.25f, 1.35f, 7.6f), 7.5f, 22f)
```

old
```
V(4.25f, 1.35f, 7.6f), 9f, 22f)
```
new
```
V(4.25f, 1.35f, 7.6f), 7.5f, 22f)
```

old
```
V(-7.3f, 5f, 1f), 11f, 10f)
```
new
```
V(-7.3f, 5f, 1f), 9f, 10f)
```

old
```
V(7.3f, 5f, -3.4f), 11f, 10f)
```
new
```
V(7.3f, 5f, -3.4f), 9f, 10f)
```

old
```
V(0f, 7.6f, -14.2f), 13f, 16f)
```
new
```
V(0f, 7.6f, -14.2f), 11f, 16f)
```

# Assets/Scripts/PerfTour.cs

old
```
        Renderer[] drawn = UnityEngine.Object.FindObjectsByType<Renderer>().Where(r => r.enabled).ToArray();
```
new
```
        // It would switch the shadows on again halfway through a measurement.
        foreach (LampShadows chooser in UnityEngine.Object.FindObjectsByType<LampShadows>()) chooser.enabled = false;
        Renderer[] drawn = UnityEngine.Object.FindObjectsByType<Renderer>().Where(r => r.enabled).ToArray();
```

old
```
        yield return Against(scene, "hard shadows",
```
new
```
        void Shadows(Func<Light, bool> stays) { for (int i = 0; i < lamps.Length; i++) lamps[i].shadows = stays(lamps[i]) ? shadows[i] : LightShadows.None; }
        yield return Against(scene, "no shadow all around", () => Shadows(l => l.type != LightType.Point), () => Shadows(l => true));
        yield return Against(scene, "no shadow of spots", () => Shadows(l => l.type != LightType.Spot), () => Shadows(l => true));
        Renderer[] shapes = drawn.Where(r => r.shadowCastingMode != ShadowCastingMode.Off).ToArray();
        ShadowCastingMode[] modes = shapes.Select(r => r.shadowCastingMode).ToArray();
        // What is left then is only the reading of the maps.
        yield return Against(scene, "nothing throws a shadow", () => { foreach (Renderer r in shapes) if (r.shadowCastingMode == ShadowCastingMode.On) r.shadowCastingMode = ShadowCastingMode.Off; else r.enabled = false; }, () => { for (int i = 0; i < shapes.Length; i++) (shapes[i].shadowCastingMode, shapes[i].enabled) = (modes[i], true); });
        yield return Against(scene, "soft shadows high", () => Soft(3), () => Soft(0));
        yield return Against(scene, "hard shadows",
```
