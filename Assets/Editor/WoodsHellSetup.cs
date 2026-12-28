using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using static WoodsHellModels;

// Editor: hell behind the edge of the woods. All makes every model and material, Add puts them into the scene, after the tree. Meshes: WoodsHellModels, places of the way back: WoodsChase.
public static class WoodsHellSetup
{
    const string Textures = "Assets/Textures/Woods/";
    const float GiantSize = 66f;

    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

    [MenuItem("Hotel/Woods/Hell")]
    static void Again() => Debug.Log(All());

    // ---- What it is made of

    static Material rock, skin, gate, plain, giant, wood, sea, mark, ghost;

    public static string All()
    {
        string said = WoodsHellModels.All();
        Looks();
        AssetDatabase.SaveAssets();
        return said;
    }

    static void Looks()
    {
        rock = Look("Hell rock", "Woods hell", "Dark rock", ("_Size", 0.16f), ("_Bright", 3.2f), ("_World", 1f), ("_Rough", 0.3f), ("_Wet", 0.35f), ("_Haze", 0.0036f));
        skin = Look("Hell skin", "Woods hell", "Flayed", ("_Size", 0.9f), ("_Bright", 3f), ("_Rough", 0.012f), ("_Wet", 0.75f), ("_Haze", 0.0035f), ("_Moves", 1f));
        gate = Look("Hell gate", "Woods hell", "Flayed", ("_Size", 0.28f), ("_Bright", 3f), ("_Rough", 0.05f), ("_Wet", 0.8f), ("_Haze", 0.0035f), ("_Breathes", 0.03f));
        plain = Look("Hell plain", "Woods hell", null, ("_Bright", 0.5f), ("_Rough", 0f), ("_Wet", 0.9f), ("_Haze", 0.0035f));
        giant = Look("Hell giant", "Woods hell", "Dark rock", ("_Size", 0.045f), ("_Bright", 3f), ("_Rough", 1.2f), ("_Wet", 0.5f), ("_Hot", 0.55f), ("_Breathes", 0.5f), ("_Haze", 0.0011f), ("_Under", 0.55f), ("_RunsDown", 16f));
        wood = Look("Hell wood", "Woods hell", "Bark", ("_Size", 1.6f), ("_Bright", 2.6f), ("_Rough", 0.008f), ("_Wet", 0.6f), ("_Haze", 0.006f));
        sea = Look("Hell sea", "Woods lava", "Lava");
        mark = Look("Hell mark", "Woods lava", "Lava", ("_IsMark", 1f), ("_To", 1f), ("_Write", 0f));
        mark.renderQueue = (int)RenderQueue.Transparent;
        ghost = Look("Hell ghost", "Woods ghost", null);
    }

    // The trees and the ground of the woods themselves: they stay in the mist of the woods, and fold with them.
    public static Material Bark() => Look("Hell bark", "Woods hell", "Bark", ("_Size", 0.55f), ("_Bright", 11f), ("_Woods", 1f), ("_Rough", 0.05f), ("_Wet", 0.4f), ("_Under", 0.8f));
    public static Material Earth() => Look("Hell earth", "Woods hell", "Burned ground", ("_Size", 0.4f), ("_Bright", 3.4f), ("_Woods", 1f), ("_Rough", 0.06f), ("_Wet", 0.45f), ("_Under", 0.8f));

    static Material Look(string name, string shader, string picture, params (string name, float value)[] numbers)
    {
        Material look = WoodsPlaceSetup.Look(name, "All In/" + shader);
        if (picture != null) look.SetTexture("_MainTex", AssetDatabase.LoadAssetAtPath<Texture2D>($"{Textures}{picture}.jpg"));
        foreach ((string number, float value) in numbers) look.SetFloat(number, value);
        EditorUtility.SetDirty(look);
        return look;
    }

    // ---- Into the scene

    public static WoodsPart[] Add(Transform woods)
    {
        Looks();
        return new WoodsPart[] { Hell(woods), Gate(woods), Demons(woods), Way(woods), Man(woods) };
    }

    static T Part<T>(Transform woods, string name, bool isWhole) where T : WoodsPart
    {
        var part = new GameObject(name).AddComponent<T>();
        part.transform.SetParent(woods, false);
        if (isWhole) part.gameObject.AddComponent<WoodsWhole>();
        return part;
    }

    static Transform Joint(string name, Transform parent, Vector3 at, Quaternion? turn = null, float size = 1f)
    {
        Transform joint = new GameObject(name).transform;
        joint.SetParent(parent, false);
        joint.SetLocalPositionAndRotation(at, turn ?? Quaternion.identity);
        joint.localScale = Vector3.one * size;
        return joint;
    }

    static Renderer Shown(string mesh, Transform parent, Material look, Vector3 at = default, Quaternion? turn = null, float size = 1f, bool hasShadow = false)
    {
        Transform thing = Joint(mesh, parent, at, turn, size);
        thing.gameObject.AddComponent<MeshFilter>().sharedMesh = Get(mesh);
        var drawn = thing.gameObject.AddComponent<MeshRenderer>();
        (drawn.sharedMaterial, drawn.shadowCastingMode, drawn.receiveShadows) = (look, hasShadow ? ShadowCastingMode.On : ShadowCastingMode.Off, hasShadow);
        return drawn;
    }

    static Light Lamp(string name, Transform parent, Vector3 at, Color color, float range)
    {
        var lamp = Joint(name, parent, at).gameObject.AddComponent<Light>();
        (lamp.type, lamp.color, lamp.range, lamp.intensity, lamp.shadows) = (LightType.Point, color, range, 0f, LightShadows.None);
        return lamp;
    }

    static WoodsHell Hell(Transform woods)
    {
        var hell = Part<WoodsHell>(woods, "Hell", true);
        Transform world = Joint("World", hell.transform, Vector3.zero);
        hell.World = world.gameObject;
        Shown(Sea, world, sea);
        foreach (string name in new[] { WoodsHellModels.Cliff, CliffRocks, RimRock, Heads }) Shown(name, world, rock);
        foreach (string name in new[] { Damned, Machines }) Shown(name, world, skin);
        Transform bridge = Joint("Bridge", world, V(-31f, 1.2f, 102.5f), Quaternion.LookRotation(V(17f, 0f, -25f)));
        Shown(Bridge, bridge, rock);
        Shown(Row, bridge, skin, V(0f, 0f, -0.8f));

        hell.Giant = Joint("Giant", world, WoodsMap.Giant, Quaternion.LookRotation(V(165f, 0f, 116f)), GiantSize);
        Shown(GiantTorso, hell.Giant, giant);
        hell.Head = Joint("Head", hell.Giant, GiantNeck);
        Shown(WoodsHellModels.GiantHead, hell.Head, giant);
        hell.Jaw = Joint("Jaw", hell.Head, GiantHinge);
        Shown(GiantJaw, hell.Jaw, giant);
        hell.Strands = Joint("Strands", hell.Giant, V(0f, 0.42f, 0f));
        Shown(GiantStrands, hell.Strands, giant);
        hell.Hand = Joint("Hand", world, V(-50f, -38f, 78f), Quaternion.Euler(0f, 90f, 0f));
        Shown(WoodsHellModels.GiantHand, hell.Hand, giant);

        hell.Beside = Lamp("Glow of the sea", world, V(-52f, 15f, 92f), new Color(1f, 0.36f, 0.12f), 95f);
        hell.Beside.type = LightType.Spot;
        (hell.Beside.spotAngle, hell.Beside.innerSpotAngle) = (125f, 90f);
        hell.Beside.transform.localRotation = Quaternion.LookRotation(V(1f, -0.12f, 0.1f));

        // They come up out of the sea and go straight on, over the ground and through you.
        hell.Ghosts = new[] { V(-48f, 1.6f, 74f), V(-46f, 2.2f, 83f), V(-50f, 1.2f, 95f), V(-44f, 2.6f, 101f), V(-52f, 1.4f, 109f), V(-47f, 3.2f, 88f), V(-45f, 1.8f, 116f) }.Select((at, i) => Shown(Ghost, world, ghost, at, null, 1.25f + 0.1f * (i % 3)).transform).ToArray();

        // What lies beside the way: roots that came up, and who was here before.
        for (int i = 0; i < 9; i++)
        {
            float z = 72f + 5.6f * i, side = i % 2 == 0 ? 1f : -1f, x = WoodsLandGround.Middle(z);
            while (WoodsLandGround.Beside(x, z) < 1.3f) x += side * 0.1f;
            if (x < WoodsLandGround.Edge(z) + 1f) continue;
            Shown(i % 3 == 2 ? Roots : Bones, world, i % 3 == 2 ? wood : plain, V(x, -0.04f, z), Quaternion.Euler(0f, i * 77f, 0f), i % 3 == 2 ? 0.7f : 1.3f);
        }
        return hell;
    }

    static WoodsHellGate Gate(Transform woods)
    {
        var gate = Part<WoodsHellGate>(woods, "Gate", true);
        Material flesh = WoodsHellSetup.gate;
        gate.transform.SetLocalPositionAndRotation(WoodsMap.Gate, Quaternion.Euler(0f, 90f, 0f));
        Shown(GateLower, gate.transform, flesh);
        Shown(GateTongue, gate.transform, flesh);
        Shown(GatePeople, gate.transform, skin);
        gate.Upper = Joint("Upper", gate.transform, Vector3.zero);
        Shown(GateUpper, gate.Upper, flesh);
        Shown(GateUpperPeople, gate.Upper, skin);
        gate.Eyes = GateEyes.Select(at => Shown(GateEye, gate.Upper, plain, at).transform).ToArray();
        gate.Lids = GateEyes.Select(at => Shown(GateLid, gate.Upper, flesh, at).transform).ToArray();
        gate.Throat = Lamp("Throat", gate.transform, V(0f, 2.2f, -2.5f), new Color(1f, 0.33f, 0.08f), 16f);

        // Nobody walks through its cheeks. The bridge is its tongue.
        gate.gameObject.AddComponent<Ground>().Floor = Floor.Flesh;
        void Box(Vector3 middle, Vector3 size)
        {
            var box = gate.gameObject.AddComponent<BoxCollider>();
            (box.center, box.size) = (middle, size);
        }
        foreach (float side in new[] { -1f, 1f }) Box(V(side * (WoodsMap.GateHalf + 0.9f), 2f, 0.4f), V(1.8f, 4f, 7.4f));
        float from = WoodsMap.Gate.x - (WoodsMap.RimX - 0.4f), to = WoodsMap.Gate.x - WoodsChase.TongueEnd.x;
        Box(V(0f, -0.35f, -(from + to) / 2f), V(3f, 0.7f, to - from));
        var bars = Joint("Teeth solid", gate.transform, V(0f, 2f, 2.6f)).gameObject.AddComponent<BoxCollider>();
        bars.size = V(2f * WoodsMap.GateHalf + 0.6f, 4f, 0.6f);
        Object.FindAnyObjectByType<Woods>().Gate = bars;
        return gate;
    }

    static WoodsHellDemons Demons(Transform woods)
    {
        var demons = Part<WoodsHellDemons>(woods, "Demons", false);
        demons.All = DemonsAt.Select(d =>
        {
            Transform whole = Joint("Demon", demons.transform, d.at, Quaternion.Euler(0f, d.turn, 0f), d.size), head = Joint("Head", whole, DemonNeck), jaw = Joint("Jaw", head, DemonHinge);
            Shown(WoodsHellModels.DemonBody, whole, skin, hasShadow: true);
            Shown(WoodsHellModels.DemonHead, head, skin, hasShadow: true);
            Shown(DemonJaw, jaw, skin);
            return new WoodsHellDemons.Demon { Whole = whole, Head = head, Jaw = jaw };
        }).ToArray();
        return demons;
    }

    static WoodsHellWay Way(Transform woods)
    {
        var way = Part<WoodsHellWay>(woods, "Way back", true);
        Mesh flat = Get(Solid);
        way.Slabs = WoodsChase.Slabs.Select((slab, i) =>
        {
            Transform one = Joint("Slab", way.transform, slab.At);
            Shown(Slab(i % Slabs), one, rock, Vector3.zero, Quaternion.Euler(0f, i * 67f, 0f), slab.Wide);
            one.gameObject.AddComponent<Ground>().Floor = Floor.Bone;
            var solid = one.gameObject.AddComponent<MeshCollider>();
            (solid.convex, solid.sharedMesh) = (true, WideOf(flat, slab.Wide, i));
            return one;
        }).ToArray();
        way.Solids = way.Slabs.Select(s => (Collider)s.GetComponent<MeshCollider>()).ToArray();
        way.Rocks = WoodsChase.Strikes.Select(s =>
        {
            Transform rocks = Joint("Falls", way.transform, s.at);
            Shown(Slab(1), rocks, rock, V(0f, 0.6f, 0f), Quaternion.Euler(168f, 0f, 0f), 1.5f);
            return rocks;
        }).ToArray();
        way.Marks = WoodsChase.Strikes.Select(s => Shown(Card, way.transform, mark, s.at + Vector3.up * 0.12f, null, WoodsChase.HitWide)).ToArray();
        way.Islands = new[] { (V(-35f, 11f, 106f), 0.9f), (V(-46f, 25f, 93f), 1.2f), (V(-52f, 11f, 12f), 1.5f), (V(-62f, -1f, 58f), 1f), (V(-70f, 34f, 0f), 2f), (V(-90f, -2f, 40f), 1.4f), (V(-24f, 17f, 40f), 1f) }.Select(((Vector3 at, float size) island, int i) =>
        {
            Transform one = Joint("Island", way.transform, island.at, null, island.size);
            Shown(Island(i % Islands), one, rock);
            Shown(IslandPeople(i % Islands), one, skin);
            return one;
        }).ToArray();
        way.Flash = Lamp("Flash", way.transform, Vector3.zero, new Color(1f, 0.5f, 0.2f), 14f);
        return way;
    }

    // A collider that is not round cannot be made larger, so every island has its own.
    static Mesh WideOf(Mesh flat, float wide, int number)
    {
        var mesh = new Mesh { name = "Slab solid " + number, vertices = flat.vertices.Select(p => V(p.x * wide, p.y, p.z * wide)).ToArray(), triangles = flat.triangles };
        string path = $"{Model.Folder}/Hell slab solids.asset";
        foreach (Object old in AssetDatabase.LoadAllAssetsAtPath(path).Where(o => o.name == mesh.name)) Object.DestroyImmediate(old, true);
        if (AssetDatabase.LoadMainAssetAtPath(path) == null) AssetDatabase.CreateAsset(mesh, path);
        else AssetDatabase.AddObjectToAsset(mesh, path);
        return mesh;
    }

    static WoodsHellMan Man(Transform woods)
    {
        var man = Part<WoodsHellMan>(woods, "Man", true);
        man.Trunk = woods.GetComponentInChildren<WoodsTrunk>(true);
        man.Hole = Joint("Hole", man.Trunk.Whole.transform, V(0f, 1.37f, WoodsTrunkWood.Front));
        Shown(ManHole, man.Hole, wood);
        man.Loose = Joint("Loose", man.transform, Vector3.zero);
        Renderer Bone(string mesh, Transform at) => Shown(mesh, at, wood, hasShadow: true);

        Transform hips = Joint("Hips", man.Loose, Vector3.up), chest = Joint("Chest", hips, V(0f, 0.24f, 0f)), head = Joint("Head", chest, V(0f, 0.56f, 0.03f));
        Bone(ManHips, hips);
        Bone(ManChest, chest);
        foreach (string name in new[] { "Jaw", "Tail", "Eye L", "Eye R" }) Joint(name, head, Vector3.zero);
        foreach ((string own, float side) in new[] { (" L", -1f), (" R", 1f) })
        {
            Transform thigh = Joint("Upper leg" + own, hips, V(side * 0.12f, -0.03f, 0f)), shin = Joint("Lower leg" + own, thigh, V(0f, -ManLeg, 0f)), foot = Joint("Foot" + own, shin, V(0f, -ManLeg, 0f));
            Bone(ManThigh, thigh);
            Bone(ManShin, shin);
            Bone(ManFoot, foot);
            Transform upper = Joint("Upper arm" + own, chest, V(side * 0.26f, 0.42f, 0f)), lower = Joint("Lower arm" + own, upper, V(0f, -ManArm, 0f)), hand = Joint("Hand" + own, lower, V(0f, -ManArm, 0f));
            Bone(ManUpper, upper);
            Bone(ManLower, lower);
            Bone(ManHand, hand);
            Transform fingers = Joint("Fingers" + own, hand, V(0f, -0.12f, 0f)), tips = Joint("Fingertips" + own, fingers, V(0f, -0.12f, 0f)), thumb = Joint("Thumb" + own, hand, V(0f, -0.04f, 0.045f));
            Bone(ManFinger, fingers);
            Bone(ManTip, tips);
            Shown(ManFinger, thumb, wood, size: 0.7f).transform.localScale = V(0.8f, 0.8f, 0.3f);
        }
        man.Trails = new[] { V(-0.12f, 0.34f, -0.08f), V(-0.04f, 0.12f, -0.09f), V(0.05f, 0.22f, -0.09f), V(0.14f, 0.36f, -0.08f) }.Select((at, i) =>
        {
            Transform trail = Joint("Trail", chest, at);
            Shown(ManTrail, trail, wood, Vector3.zero, Quaternion.Euler(0f, 0f, 90f * i));
            return trail;
        }).ToArray();
        man.Eyeshine = Lamp("Eyeshine", man.Loose, Vector3.zero, new Color(1f, 0.42f, 0.2f), 4.5f);
        return man;
    }
}
