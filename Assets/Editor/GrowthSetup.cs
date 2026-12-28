using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

// Editor: the parts of Gerald: where they lie in the rooms, how he wears them, and the few things in the castle that know more about him.
public static class GrowthSetup
{
    static readonly Good[] Parts = { Good.Brain, Good.Leg, Good.GeraldHeart, Good.Behind };

    // In the space of the room.
    static readonly (Good what, int room, Vector3 at, float turn)[] Places =
    {
        (Good.Brain, 3, new Vector3(-2.56f, 1.08f, -2.56f), 135f),
        (Good.Leg, 5, new Vector3(1.3f, -1.5f, -0.55f), 60f),
        (Good.GeraldHeart, NightRing.Dining, new Vector3(0f, 1f, 0.52f), 0f),
    };

    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
    static Transform Part(Transform root, string name) => root.GetComponentsInChildren<Transform>(true).First(t => t.name == name);

    static Transform Put(string name, Transform parent, Vector3 at, Quaternion turn)
    {
        Transform made = CastleSetup.Put(name, parent);
        if (PrefabUtility.IsPartOfPrefabInstance(made)) PrefabUtility.UnpackPrefabInstance(made.gameObject, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        made.SetLocalPositionAndRotation(at, turn);
        return made;
    }

    // The same thing that they brought, as large as it has to be on him, with its middle on a place of him. Only what is named is worn.
    static GameObject Wear(Good what, Transform parent, Vector3 at, Quaternion turn, float size, params string[] only)
    {
        Transform holder = new GameObject("Worn " + what).transform;
        holder.SetParent(parent, false);
        Transform made = Put(Goods.Of(what).Name, holder, Vector3.zero, Quaternion.identity);
        Object.DestroyImmediate(made.GetComponent<BehindLook>());
        Renderer[] parts = made.GetComponentsInChildren<Renderer>(true);
        if (only.Length > 0)
        {
            Renderer[] worn = only.SelectMany(name => Part(made, name).GetComponentsInChildren<Renderer>(true)).ToArray();
            foreach (Renderer part in parts.Except(worn)) part.enabled = false;
            parts = worn;
        }
        Bounds all = parts[0].bounds;
        foreach (Renderer part in parts) all.Encapsulate(part.bounds);
        Vector3 middle = holder.InverseTransformPoint(all.center);
        // The holder may stand turned in the world: its longest side is what counts.
        float scale = size / Mathf.Max(all.size.x, all.size.y, all.size.z);
        made.localScale = Vector3.one * scale;
        made.localPosition = -middle * scale;
        holder.SetLocalPositionAndRotation(at, turn);
        made.gameObject.AddComponent<PartLook>().What = what;
        holder.gameObject.SetActive(false);
        return holder.gameObject;
    }

    public static void AddGrowth(Transform root, Transform he, Transform stall, GeraldMoves moves)
    {
        var growth = he.gameObject.AddComponent<GeraldGrowth>();
        (growth.Moves, moves.Growth) = (moves, growth);
        growth.Dress = Enumerable.Range(0, GeraldShape.Stages).Select(k => new GeraldGrowth.Clothes { Chest = Part(he, "Dress " + k), Head = Part(he, "Head dress " + k), Beat = Part(he, "Beat " + k), Cloth = GeraldBuild.Shape(Part(he, "Cloth " + k)), Veins = GeraldBuild.Shape(Part(he, "Veins " + k)), HeadVeins = Part(he, "Head veins " + k) }).ToArray();
        growth.Arms = new[] { "Upper arm L", "Lower arm L", "Upper arm R", "Lower arm R" }.Select(name => GeraldBuild.Shape(Part(he, name))).ToArray();
        growth.Beard = GeraldBuild.Shape(Part(he, "Beard"));
        (growth.BarL, growth.BarR) = (GeraldBuild.Shape(Part(stall, "Bar L")), GeraldBuild.Shape(Part(stall, "Bar R")));
        growth.Flower = Part(he, "Hat flower").gameObject;
        Transform looks = Part(he, "Eye looks");
        growth.EyeLooks = Enumerable.Range(0, 3).Select(i => Part(looks, "Look " + i).GetComponent<MeshFilter>().sharedMesh).ToArray();
        Object.DestroyImmediate(looks.gameObject);
        growth.Crutch = Put("Gerald crutch", he, Vector3.zero, Quaternion.Euler(0f, 0f, -4f));
        growth.Chair = Put("Gerald chair", he, Vector3.zero, Quaternion.identity);
        growth.Shadow = Shadow(root);
        // Until somebody knows better he has nothing.
        foreach (GeraldGrowth.Clothes clothes in growth.Dress)
        {
            foreach (Transform one in new[] { clothes.Beat, clothes.Veins.Filter.transform, clothes.HeadVeins }) one.gameObject.SetActive(false);
            foreach (Transform one in new[] { clothes.Chest, clothes.Head }) one.gameObject.SetActive(clothes == growth.Dress[0]);
        }
        foreach (GameObject one in new[] { growth.Flower, growth.Crutch.gameObject, growth.Chair.gameObject }) one.SetActive(false);
        AddGift(root, he, stall, moves);
    }

    static void AddGift(Transform root, Transform he, Transform stall, GeraldMoves moves)
    {
        var gift = root.gameObject.AddComponent<GeraldGift>();
        (gift.Moves, gift.Stall, moves.Gift) = (moves, stall, gift);
        gift.Parts = new[]
        {
            Wear(Good.Brain, he, Vector3.zero, Quaternion.identity, 0.26f, "Brain", "Glass"),
            Wear(Good.Leg, he, Vector3.zero, Quaternion.identity, 0.62f),
            Wear(Good.GeraldHeart, he, Vector3.zero, Quaternion.identity, 0.17f, "Heart"),
            Wear(Good.Behind, he, Vector3.zero, Quaternion.identity, 0.36f, "Buttocks"),
        };
        // Mortar and rust out of the top of the window.
        var crumbs = gift.Crumbs = new GameObject("Crumbs").AddComponent<Sparks>();
        crumbs.transform.SetParent(root, false);
        crumbs.transform.localPosition = V(0f, 2.55f, 0.02f);
        (crumbs.One, crumbs.Ground, crumbs.Count, crumbs.Speed, crumbs.Lasts) = (Put("Gerald crumb", crumbs.transform, Vector3.zero, Quaternion.identity), root, 40, 0.55f, 1.1f);
    }

    // Behind him, against the night: far too large for him, and with one hand up. Of soft dark patches.
    static Transform Shadow(Transform root)
    {
        var shadow = new GameObject("Gerald shadow").transform;
        shadow.SetParent(root, false);
        shadow.localPosition = V(0f, 1.2f, -0.95f);
        Material dark = AssetDatabase.LoadAssetAtPath<Material>("Assets/Models/Shade.mat");
        foreach ((float x, float y, float wide, float high, float turn) in new[] { (0f, 0.65f, 1.3f, 1.5f, 0f), (-0.08f, 1.68f, 0.5f, 0.66f, 6f), (0.62f, 1.35f, 0.26f, 0.95f, -16f), (0.8f, 2f, 0.09f, 0.42f, -34f), (0.72f, 2.06f, 0.09f, 0.46f, -12f), (0.62f, 2.05f, 0.09f, 0.42f, 10f), (0.5f, 1.95f, 0.09f, 0.36f, 34f) })
        {
            GameObject patch = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Object.DestroyImmediate(patch.GetComponent<Collider>());
            patch.name = "Patch";
            patch.transform.SetParent(shadow, false);
            patch.transform.SetLocalPositionAndRotation(V(x, y, 0f), Quaternion.Euler(0f, 180f, turn));
            patch.transform.localScale = V(wide, high, 1f);
            var look = patch.GetComponent<MeshRenderer>();
            (look.sharedMaterial, look.shadowCastingMode, look.receiveShadows) = (dark, ShadowCastingMode.Off, false);
        }
        shadow.gameObject.SetActive(false);
        return shadow;
    }

    public static void AddPlaces(House house)
    {
        foreach ((Good what, int room, Vector3 at, float turn) in Places)
        {
            var spot = new GameObject("Place of " + Goods.Of(what).Name).AddComponent<PartSpot>();
            spot.transform.SetParent(house.Rooms[room].transform, false);
            spot.transform.SetLocalPositionAndRotation(at, Quaternion.Euler(0f, turn, 0f));
            (spot.What, spot.Room) = (what, room);
        }
        // Two things that know more, for whoever looks: over the coffins, and beside the door of the hall where he once sat at the table.
        OnWall("Scratched words", house.Rooms[NightRing.Crypt].transform, V(-0.35f, 1.95f, 0f), Vector3.forward);
        OnWall("Gerald portrait", house.Rooms[NightRing.Dining].transform, V(2.9f, 2.7f, -12f), Vector3.back);
    }

    static void OnWall(string name, Transform room, Vector3 from, Vector3 way)
    {
        if (!Physics.Raycast(room.TransformPoint(from), room.TransformDirection(way), out RaycastHit wall, 12f)) throw new InvalidOperationException($"No wall for {name}.");
        Put(name, room, room.InverseTransformPoint(wall.point) - way * 0.015f, Quaternion.LookRotation(-way));
    }
}
