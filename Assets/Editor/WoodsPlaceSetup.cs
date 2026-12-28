using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using static CastleSetup;
using Object = UnityEngine.Object;

// Editor: the place itself, everything that stands in the woods and the light in it. Models first (WoodsLand.All), then WoodsSetup calls Add. Where things stand is in WoodsLand.
public static class WoodsPlaceSetup
{
    // The first mesh gets the name of the file from Unity.
    const string MeshName = "Woods place", MeshPath = "Assets/Models/" + MeshName + ".asset";
    const int Drops = 900;
    // From here on it folds in the chase, so nothing may be drawn with triangles that are longer than a crease is soft.
    const int FoldingLod = 3;

    [MenuItem("Hotel/Woods/The place")]
    static void Again() => WoodsLand.All();

    public static WoodsPart[] Add(Transform woods)
    {
        WoodsPlaceTrees trees = Part<WoodsPlaceTrees>(woods, "Trees");
        (trees.Before, trees.Behind) = (Group("Before the wall", woods), Group("Behind the wall", woods));
        Transform before = trees.Before.transform, behind = trees.Behind.transform;

        var stands = new List<WoodsPlaceTrees.Tree>();
        foreach (float ring in WoodsMap.Rings)
        {
            Put(WoodsLandGround.Ring, before).localPosition = new Vector3(0f, 0f, ring);
            foreach (WoodsLand.Stand stand in WoodsLand.RingOf(ring)) Plant(stand, before, stands);
        }
        Put(WoodsLandGround.Mouth, before);
        Fold(Put(WoodsLandGround.Wall, woods));
        Fold(Put(WoodsLandGround.Far, behind));
        foreach (WoodsLand.Stand stand in WoodsLand.Rest()) Plant(stand, stand.At.z < WoodsMap.HolesTo ? before : behind, stands);
        trees.Trees = stands.ToArray();
        foreach ((Vector3 at, float power, float range) in WoodsLand.Glows()) Lamp(woods, at, power, range);

        Solid(woods);
        var parts = new WoodsPart[] { trees, Guests(woods, before), Wall(woods), Sky(woods), Water(woods, before, behind), Mirror(woods) };
        // These lie flat, or nothing is behind them that a shadow could fall on.
        foreach (Transform part in woods.GetComponentsInChildren<Transform>(true).Where(t => t.name is "Ground" or "Leaves" or "Tops" or "Guest face").ToArray()) Dark(part);
        // Real bark and burned earth on everything that does not live.
        Material bark = WoodsHellSetup.Bark(), earth = WoodsHellSetup.Earth();
        foreach (MeshRenderer part in woods.GetComponentsInChildren<MeshRenderer>(true))
            if (part.name == "Ground") part.sharedMaterial = earth;
            else if (part.name is "Stem" or "Roots" or "High" or "Branches" or "Tree" or "Stems" or "Stump" or "Crown" or "Trunks" or "Tops" or "Shadow") part.sharedMaterial = bark;
        return parts;
    }

    static void Dark(Transform thing)
    {
        foreach (Renderer part in thing.GetComponentsInChildren<Renderer>(true)) part.shadowCastingMode = ShadowCastingMode.Off;
    }

    static T Part<T>(Transform woods, string name) where T : WoodsPart
    {
        var part = new GameObject(name).AddComponent<T>();
        part.transform.SetParent(woods, false);
        return part;
    }

    static GameObject Group(string name, Transform parent)
    {
        var group = new GameObject(name);
        group.transform.SetParent(parent, false);
        return group;
    }

    static void Fold(Transform ground)
    {
        foreach (MeshRenderer part in ground.GetComponentsInChildren<MeshRenderer>().Where(r => r.name == "Ground")) part.forceMeshLod = (short)Mathf.Min(FoldingLod, part.GetComponent<MeshFilter>().sharedMesh.lodCount - 1);
    }

    // ---- Trees

    static void Plant(WoodsLand.Stand stand, Transform parent, List<WoodsPlaceTrees.Tree> stands)
    {
        Transform near = Put(stand.Name, parent);
        near.SetLocalPositionAndRotation(stand.At, Quaternion.Euler(0f, stand.Turn, 0f));
        near.localScale = Vector3.one * stand.Size;
        float radius = stand.Name == WoodsLandGuests.RingTree ? WoodsLand.RingTreeWide : stand.Radius;
        if (radius > 0f)
        {
            var stem = Group("Stem solid", parent).AddComponent<CapsuleCollider>();
            stem.transform.localPosition = stand.At;
            (stem.radius, stem.height, stem.center) = (radius, 6f, Vector3.up * 2f);
        }
        float lightFrom = WoodsLand.LightFrom(stand);
        // The one that comes back is always whole.
        if (lightFrom == 0f) return;
        Transform far = Put(WoodsLandTrees.Far(stand.Name), parent);
        far.SetLocalPositionAndRotation(stand.At, Quaternion.Euler(0f, stand.Turn, 0f));
        far.localScale = Vector3.one * stand.Size;
        // Nobody sees twigs in a shadow: the light version throws that of the near one too.
        Dark(near);
        foreach (MeshRenderer part in far.GetComponentsInChildren<MeshRenderer>())
        {
            Renderer shadow = Film("Shadow", near, part.GetComponent<MeshFilter>().sharedMesh, part.sharedMaterial);
            shadow.shadowCastingMode = ShadowCastingMode.ShadowsOnly;
        }
        stands.Add(new WoodsPlaceTrees.Tree { Near = near.gameObject, Far = far.gameObject, At = stand.At, Size = stand.Size, LightFrom = lightFrom, Swells = near.Cast<Transform>().Where(t => t.name is not ("Roots" or "Shadow")).ToArray() });
    }

    // ---- Guests

    static WoodsPlaceGuests Guests(Transform woods, Transform before)
    {
        var guests = Part<WoodsPlaceGuests>(woods, "Guests");
        var barriers = new List<WoodsPlaceGuests.Barrier>();
        for (int ring = 0; ring < WoodsMap.Rings.Length; ring++)
            for (int number = 0; number <= ring; number++)
            {
                WoodsLand.Barrier at = WoodsLand.BarrierOf(number, WoodsMap.Rings[ring]);
                float z = (at.Right.position.z + at.Left.position.z) / 2f;
                var stop = Group("Arms solid", before).AddComponent<BoxCollider>();
                (stop.center, stop.size) = (new Vector3(0f, 1.1f, z), new Vector3(2f * WoodsLand.RingWide, 2.2f, 0.3f));
                Transform face = Set(Put(WoodsLandGuests.Faces[number], before), at.Face), joint = Named(face, "Guest face");
                barriers.Add(new WoodsPlaceGuests.Barrier
                {
                    Z = z, IsOld = number < ring, Stop = stop,
                    Arms = new[] { Arm(WoodsLandGuests.Arms[0], at.Right, before), Arm(WoodsLandGuests.Arms[1], at.Left, before) },
                    // The model moves as a whole, so its joint may keep its own size.
                    Face = new WoodsPlaceGuests.Face { Joint = face, Eye = face.GetComponentsInChildren<Transform>().FirstOrDefault(t => t.name == "Guest eye"), Skin = Living(Named(joint, "Skin")) },
                });
            }
        guests.Barriers = barriers.ToArray();
        foreach ((string name, Pose at) in WoodsLand.Signs())
        {
            Transform sign = Set(Put(name, before), at);
            if (name == WoodsLandGuests.Hand) (guests.Hand, guests.Wrist) = (sign, Named(sign, "Wrist"));
            if (name == WoodsLandGuests.Standing)
            {
                guests.Head = Named(sign, "Guest head");
                var body = Group("Guest solid", before).AddComponent<CapsuleCollider>();
                body.transform.localPosition = at.position;
                (body.radius, body.height, body.center) = (0.28f, 1.8f, Vector3.up * 0.9f);
            }
        }
        return guests;
    }

    static WoodsPlaceGuests.Arm Arm(string name, Pose at, Transform parent)
    {
        Transform whole = Set(Put(name, parent), at), outer = Named(whole, "Outer"), pool = Put("Blood pool", parent), drop = Put(WoodsLandGuests.Drop, whole);
        Vector3 below = parent.InverseTransformPoint(outer.position);
        pool.SetLocalPositionAndRotation(new Vector3(below.x, 0.03f, below.z), Quaternion.Euler(0f, at.position.z * 97f, 0f));
        drop.gameObject.SetActive(false);
        return new WoodsPlaceGuests.Arm { Whole = whole, Outer = outer, Drop = drop, Pool = pool.GetComponentInChildren<Renderer>() };
    }

    // What changes its shape while the game runs needs the other kind of renderer.
    static SkinnedMeshRenderer Living(Transform skin)
    {
        Mesh mesh = skin.GetComponent<MeshFilter>().sharedMesh;
        Object.DestroyImmediate(skin.GetComponent<MeshRenderer>());
        Object.DestroyImmediate(skin.GetComponent<MeshFilter>());
        var look = skin.gameObject.AddComponent<SkinnedMeshRenderer>();
        (look.sharedMesh, look.sharedMaterial, look.localBounds) = (mesh, Model.Clay(), mesh.bounds);
        return look;
    }

    static Transform Set(Transform thing, Pose at)
    {
        thing.SetLocalPositionAndRotation(at.position, at.rotation);
        return thing;
    }

    // ---- The wall

    static WoodsPlaceWall Wall(Transform woods)
    {
        var wall = Part<WoodsPlaceWall>(woods, "Wall");
        wall.Clay = Model.Clay();
        wall.Holes = Enumerable.Range(0, Crew.Most).Select(i => Put(WoodsLandWall.Hole((Speaker)i), wall.transform)).ToArray();
        wall.Glows = wall.Holes.Select(h => Lamp(h, WoodsLand.HoleGlow, 1.8f, WoodsLand.HoleGlowRange)).ToArray();
        float deep = WoodsMap.HolesTo - WoodsMap.HolesFrom, half = (WoodsMap.HolesApart - WoodsLandWall.Passes) / 2f;
        wall.Sides = Enumerable.Range(0, Crew.Most + 1).Select(i =>
        {
            Transform side = Put(i == 1 ? WoodsLandWall.SideFace : WoodsLandWall.Side, wall.transform);
            foreach (Transform skin in side.GetComponentsInChildren<Transform>().Where(t => t.name == "Skin").ToArray()) Living(skin).SetBlendShapeWeight(0, 25f);
            Box(side, new Vector3(0f, 2f, deep / 2f), new Vector3(2f * half, 4f, deep));
            return side;
        }).ToArray();
        Put(WoodsLandWall.Roof, wall.transform).localPosition = Vector3.forward * WoodsMap.HolesFrom;
        (wall.Left, wall.Right) = (Beside("Left of the holes", -1f), Beside("Right of the holes", 1f));
        return wall;

        Transform Beside(string name, float way)
        {
            Transform place = Group(name, wall.transform).transform, trunks = Put(WoodsLandWall.Outer, place);
            trunks.localScale = new Vector3(way, 1f, 1f);
            Box(place, new Vector3(way * (half + WoodsLandWall.OuterWide / 2f), 2f, deep / 2f), new Vector3(WoodsLandWall.OuterWide, 4f, deep));
            return place;
        }
    }

    // ---- What nobody walks through

    static void Box(Transform parent, Vector3 middle, Vector3 size)
    {
        var box = parent.gameObject.AddComponent<BoxCollider>();
        (box.center, box.size) = (middle, size);
    }

    static void Solid(Transform woods)
    {
        const float Deep = 0.5f, High = 4f, Front = 4.6f, Slab = 1.5f, Wide = 40f, Outside = 3.3f;
        Transform solid = Group("Solid", woods).transform;
        float ringsEnd = WoodsMap.Rings[2] + WoodsMap.RingLong / 2f;
        // Past the edge there is no ground.
        const float End = WoodsMap.RimX - 0.4f, Right = 35f;
        Box(solid, new Vector3((End + Right) / 2f, -0.5f, (WoodsMap.Long - WoodsMap.ThroatLong) / 2f), new Vector3(Right - End, 1f, WoodsMap.Long + WoodsMap.ThroatLong + 6f));
        Grounds(solid);
        foreach (float side in new[] { -1f, 1f })
        {
            Box(solid, new Vector3(side * (WoodsLand.RingWide + Deep / 2f), High / 2f, (ringsEnd - 1f) / 2f), new Vector3(Deep, High, ringsEnd + 1f));
            // Before the wall it opens up.
            Box(solid, new Vector3(side * (WoodsLand.RingWide + Front) / 2f, High / 2f, ringsEnd - Deep / 2f), new Vector3(Front - WoodsLand.RingWide, High, Deep));
            Box(solid, new Vector3(side * (Front + Deep / 2f), High / 2f, (ringsEnd + WoodsMap.HolesFrom) / 2f), new Vector3(Deep, High, WoodsMap.HolesFrom - ringsEnd));
        }
        // Behind it: along the path and around both clearings, a slab at a time. The edge lies where the trees begin.
        float end = WoodsMap.Trunk.z + WoodsMap.TrunkClearing;
        for (float z = WoodsMap.HolesTo + Slab / 2f; z < end; z += Slab)
        {
            // Everybody comes out next to each other, and only after that it narrows to the path.
            float half = Mathf.Lerp(Outside, 0f, (z - WoodsMap.HolesTo - 4f) / 4f), left = -half, right = half;
            for (float x = -35f; x <= 35f; x += 0.1f) if (WoodsLandGround.Beside(x, z) < 0.9f) (left, right) = (Mathf.Min(left, x), Mathf.Max(right, x));
            left = Mathf.Max(left, End + 0.6f);
            // What bars the gate itself is in WoodsHellSetup.
            if (Mathf.Abs(z - WoodsMap.Gate.z) > WoodsMap.GateHalf + Slab / 2f) Box(solid, new Vector3((left + End - 0.4f) / 2f, High / 2f, z), new Vector3(left - End + 0.4f, High, Slab));
            Box(solid, new Vector3(right + Wide / 2f, High / 2f, z), new Vector3(Wide, High, Slab));
        }
        Box(solid, new Vector3(0f, High / 2f, end + Slab), new Vector3(70f, High, Slab));
    }

    // What the steps sound like: ash, and what is wet lies over it. The gate and the islands have their own (WoodsHellSetup).
    static void Grounds(Transform solid)
    {
        solid.gameObject.AddComponent<Ground>().Floor = Floor.Ash;
        void Wet(Vector3 middle, float wide, float deep)
        {
            var wet = Group("Wet", solid);
            wet.AddComponent<Ground>().Floor = Floor.Flesh;
            var box = wet.AddComponent<BoxCollider>();
            (box.isTrigger, box.center, box.size) = (true, middle, new Vector3(wide, 0.4f, deep));
        }
        Wet(new Vector3(0f, 0f, -WoodsMap.ThroatLong / 2f), 4f, WoodsMap.ThroatLong + 2f);
        Wet(new Vector3((WoodsMap.RimX + WoodsMap.Altar.x) / 2f, 0f, WoodsMap.Gate.z), WoodsMap.Altar.x - WoodsMap.RimX, 9f);
        Wet(WoodsMap.Trunk + WoodsMap.Face * 4f, 9f, 8f);
        foreach (float ring in WoodsMap.Rings) foreach (Vector3 p in WoodsLandGround.RingPools) Wet(new Vector3(p.x, 0f, ring + p.y), 2f * p.z, 2f * p.z);
        foreach (Vector3 p in WoodsLandGround.FarPools) Wet(new Vector3(p.x, 0f, p.y), 2f * p.z, 2f * p.z);
    }

    // ---- Light

    static Light Lamp(Transform parent, Vector3 at, float power, float range)
    {
        var lamp = Group("Glow", parent).AddComponent<Light>();
        lamp.transform.localPosition = at;
        (lamp.type, lamp.color, lamp.intensity, lamp.range, lamp.shadows) = (LightType.Point, new Color(1f, 0.3f, 0.2f).gamma, power, range, LightShadows.None);
        return lamp;
    }

    static WoodsPlaceSky Sky(Transform woods)
    {
        var sky = Part<WoodsPlaceSky>(woods, "Sky");
        sky.Sky = Look("Woods sky", "All In/Woods Sky");
        sky.Follower = Lamp(sky.transform, Vector3.zero, 1f, 9f);
        sky.Moon = Group("Moon", sky.transform).AddComponent<Light>();
        sky.Moon.transform.localRotation = Quaternion.LookRotation(-WoodsPlaceSky.MoonWay);
        (sky.Moon.type, sky.Moon.shadows, sky.Moon.shadowStrength) = (LightType.Directional, LightShadows.Soft, 1f);
        sky.Moon.enabled = sky.Follower.enabled = false;
        return sky;
    }

    public static Material Look(string name, string shader)
    {
        string path = $"{Model.Folder}/{name}.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material != null) return material;
        material = new Material(Shader.Find(shader)) { enableInstancing = true };
        AssetDatabase.CreateAsset(material, path);
        return material;
    }

    // ---- Water and mist

    static WoodsPlaceWater Water(Transform woods, Transform before, Transform behind)
    {
        var water = Part<WoodsPlaceWater>(woods, "Water");
        water.Rain = Film("Rain", water.transform, Keep(Rain()), Look("Woods rain", "All In/Woods Rain"));
        Mesh flat = Keep(Flat());
        Material pool = Look("Woods pool", "All In/Woods Pool");
        for (int ring = 0; ring < WoodsMap.Rings.Length; ring++) foreach (Vector3 p in WoodsLandGround.RingPools) Pool(p + new Vector3(0f, WoodsMap.Rings[ring], 0f), before);
        foreach (Vector3 p in WoodsLandGround.FarPools) Pool(p, p.y < WoodsMap.HolesFrom ? before : behind);

        Mesh card = Keep(Card());
        Material mist = Haze("Woods mist", new Color(0.13f, 0.018f, 0.011f), 0.3f, 0f), beam = Haze("Woods beam", new Color(0.42f, 0.062f, 0.03f), 0f, 1f);
        var mists = new List<Renderer>();
        var strengths = new List<float>();
        foreach (float z in new[] { 7f, 15f, 24f, 33f, 44f, 55f, 76f, 88f, 101f, 113f }) Hang(mist, new Vector3(WoodsLandGround.Middle(z) + Mathf.Sin(z), 0.7f, z), Quaternion.identity, new Vector3(13f, 2.6f, 1f), 0.8f, z < WoodsMap.HolesFrom ? before : behind);
        // Between the stems, along the light.
        foreach ((float x, float z) in new[] { (-1.6f, 12.5f), (1.3f, 21f), (-1.2f, 30f), (1.7f, 38f), (0.4f, 57f), (2.5f, 82f), (5f, 98f) })
            Hang(beam, new Vector3(WoodsLandGround.Middle(z) + x, 0f, z) + WoodsPlaceSky.MoonWay * 6f, Quaternion.LookRotation(Vector3.Cross(Vector3.right, WoodsPlaceSky.MoonWay), WoodsPlaceSky.MoonWay), new Vector3(1.9f, 15f, 1f), 0.45f, z < WoodsMap.HolesFrom ? before : behind);
        (water.Mists, water.Strengths) = (mists.ToArray(), strengths.ToArray());
        return water;

        void Pool(Vector3 p, Transform parent)
        {
            Renderer film = Film("Pool", parent, flat, pool);
            film.transform.localPosition = new Vector3(p.x, -0.02f, p.y);
            film.transform.localRotation = Quaternion.Euler(0f, p.y * 53f, 0f);
            film.transform.localScale = new Vector3(p.z * 1.35f, 1f, p.z * 1.35f);
        }

        void Hang(Material look, Vector3 at, Quaternion turn, Vector3 size, float strong, Transform parent)
        {
            Renderer film = Film("Mist", parent, card, look);
            film.transform.SetLocalPositionAndRotation(at, turn);
            film.transform.localScale = size;
            mists.Add(film);
            strengths.Add(strong);
        }
    }

    static Renderer Film(string name, Transform parent, Mesh mesh, Material look)
    {
        GameObject film = Group(name, parent);
        film.AddComponent<MeshFilter>().sharedMesh = mesh;
        var drawn = film.AddComponent<MeshRenderer>();
        (drawn.sharedMaterial, drawn.shadowCastingMode, drawn.receiveShadows) = (look, ShadowCastingMode.Off, false);
        return drawn;
    }

    static Material Haze(string name, Color color, float thick, float beam)
    {
        Material material = Look(name, "All In/Haze");
        material.SetColor("_Color", color);
        material.SetFloat("_Thick", thick);
        material.SetFloat("_Beam", beam);
        EditorUtility.SetDirty(material);
        return material;
    }

    // A place from 0 to 1 for every drop, four times, with its corner. The shader puts them around the eye, so the bounds are only large enough.
    static Mesh Rain()
    {
        var random = new System.Random(12);
        var points = new List<Vector3>();
        var corners = new List<Vector2>();
        var triangles = new List<int>();
        for (int i = 0; i < Drops; i++)
        {
            var at = new Vector3((float)random.NextDouble(), (float)random.NextDouble(), (float)random.NextDouble());
            int first = points.Count;
            foreach (Vector2 corner in new[] { new Vector2(-1f, -1f), new Vector2(1f, -1f), new Vector2(-1f, 1f), new Vector2(1f, 1f) }) { points.Add(at); corners.Add(corner); }
            triangles.AddRange(new[] { first, first + 2, first + 1, first + 1, first + 2, first + 3 });
        }
        return new Mesh { name = MeshName, vertices = points.ToArray(), uv = corners.ToArray(), triangles = triangles.ToArray(), bounds = new Bounds(Vector3.zero, new Vector3(15f, 9f, 15f)) };
    }

    // From -1 to 1 in small squares, so that it can fold.
    static Mesh Flat()
    {
        const int Side = 6;
        var points = new List<Vector3>();
        var triangles = new List<int>();
        for (int i = 0; i <= Side; i++) for (int k = 0; k <= Side; k++) points.Add(new Vector3(2f * k / Side - 1f, 0f, 2f * i / Side - 1f));
        for (int i = 0; i < Side; i++) for (int k = 0; k < Side; k++)
            {
                int a = i * (Side + 1) + k, b = a + Side + 1;
                triangles.AddRange(new[] { a, b, b + 1, a, b + 1, a + 1 });
            }
        return new Mesh { name = "Woods pool", vertices = points.ToArray(), triangles = triangles.ToArray() };
    }

    static Mesh Card() => new Mesh { name = "Woods card", vertices = new[] { new Vector3(-0.5f, -0.5f), new Vector3(0.5f, -0.5f), new Vector3(-0.5f, 0.5f), new Vector3(0.5f, 0.5f) }, uv = new[] { Vector2.zero, Vector2.right, Vector2.up, Vector2.one }, triangles = new[] { 0, 2, 1, 1, 2, 3 } };

    static Mesh Keep(Mesh made)
    {
        Mesh kept = AssetDatabase.LoadAllAssetsAtPath(MeshPath).OfType<Mesh>().FirstOrDefault(m => m.name == made.name);
        if (kept != null)
        {
            EditorUtility.CopySerialized(made, kept);
            Object.DestroyImmediate(made);
            return kept;
        }
        if (AssetDatabase.LoadMainAssetAtPath(MeshPath) == null) AssetDatabase.CreateAsset(made, MeshPath);
        else AssetDatabase.AddObjectToAsset(made, MeshPath);
        return made;
    }

    // ---- Yourself in the water

    static WoodsPlaceMirror Mirror(Transform woods)
    {
        var mirror = Part<WoodsPlaceMirror>(woods, "Mirror");
        mirror.Pools = WoodsLandGround.FarPools.Where(p => p.y > WoodsMap.HolesTo).Select(p => new Vector3(p.x, 0f, p.y)).ToArray();
        mirror.Eye = Group("Eye below the water", mirror.transform).AddComponent<Camera>();
        (mirror.Eye.clearFlags, mirror.Eye.backgroundColor, mirror.Eye.nearClipPlane, mirror.Eye.farClipPlane, mirror.Eye.enabled) = (CameraClearFlags.SolidColor, Color.clear, 0.1f, 9f, false);
        // Where he is not, the picture has to stay empty.
        mirror.Eye.allowHDR = false;
        // Before the view itself, that shows the picture.
        mirror.Eye.depth = -50f;
        UniversalAdditionalCameraData data = mirror.Eye.GetUniversalAdditionalCameraData();
        (data.renderPostProcessing, data.renderShadows, data.requiresColorOption, data.requiresDepthOption) = (false, false, CameraOverrideOption.Off, CameraOverrideOption.Off);
        return mirror;
    }
}
